using System.Buffers.Binary;
using System.Diagnostics;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Mantis.Game;

namespace Mantis.Transport;

/// <summary>What one tick applied, in slot order. Record the inputs to replay a room. The span is only valid during the call.</summary>
public delegate void NetworkStepped<T>(int tick, in T state, ReadOnlySpan<PlayerCommand> inputs) where T : struct;

/// <summary>
/// Bounded WebSocket ingress for browsers and desktop players, over TLS 1.3. The authority ticks on its own clock and
/// sends each player the newest state every few ticks. A slow connection skips states and never queues them.
/// </summary>
public sealed class WebAuthority<T> : IAsyncDisposable where T : struct
{
    private sealed class Session(NetworkPeer peer)
    {
        public readonly NetworkPeer Peer = peer;
        public readonly SemaphoreSlim Due = new(1, 1);
        public int Seen, Margin = WebFrames.NoMargin;
    }

    private readonly NetworkAuthority<T> _room;
    private readonly object _gate = new();
    private readonly TransportPolicy _policy;
    private readonly IStateCodec<T> _codec;
    private readonly X509Certificate2? _identity;
    private readonly HashSet<string> _origins;
    private readonly Dictionary<string, int> _grants = [];
    private readonly Session?[] _sessions;
    private readonly TokenBucket[] _requests;
    private readonly byte[] _hello, _viewHello;
    private readonly bool _views;
    private readonly int _interval;
    private readonly Ingress _ingress;
    private long _auth, _denied, _busy, _protocol, _limited, _timeouts, _disconnects;

    /// <param name="identity">
    /// The certificate browsers check for the host name in the invitation. Null serves unencrypted sockets and needs a
    /// loopback address, for development or behind a TLS proxy on the same machine.
    /// </param>
    /// <param name="origins">Where the game's pages are served, such as https://play.example. Players' browsers send it.</param>
    /// <param name="window">Ticks a command may be early. It also bounds how far a client predicts, so it must exceed the round trip.</param>
    /// <param name="snapshotTicks">Ticks between states. Three sends 20 per second.</param>
    /// <param name="view">
    /// What each player may know, the same as <see cref="OnlineGame{T}.View"/>. Nothing else leaves the authority. Without it
    /// every player receives the whole state. It runs between ticks for each state that is sent, so keep it short.
    /// </param>
    public WebAuthority(IPEndPoint bind, TransportPolicy policy, X509Certificate2? identity, IEnumerable<string> origins,
        IEnumerable<TicketGrant> grants, T initial, int slots, NetworkStep<T> step, IStateCodec<T> codec,
        int window = 64, int snapshotTicks = 3, NetworkView<T>? view = null)
    {
        policy.Validate();
        if (identity == null && !IPAddress.IsLoopback(bind.Address))
            throw new ArgumentException("Only a loopback address can serve without a certificate.", nameof(identity));
        if (identity is { HasPrivateKey: false }) throw new ArgumentException("The server identity needs its private key.");
        if (snapshotTicks is < 1 or > 60) throw new ArgumentOutOfRangeException(nameof(snapshotTicks));
        _policy = policy;
        _identity = identity;
        _codec = codec ?? throw new ArgumentNullException(nameof(codec));
        _interval = snapshotTicks;
        _origins = [.. origins];
        foreach (string origin in _origins)
            if (!Uri.TryCreate(origin, UriKind.Absolute, out var page) || page.GetLeftPart(UriPartial.Authority) != origin)
                throw new ArgumentException($"Expected an origin such as https://play.example instead of '{origin}'.", nameof(origins));
        _room = new(initial, slots, step, window, carryLate: true, view);
        _sessions = new Session?[slots];
        _requests = new TokenBucket[slots];
        for (int i = 0; i < slots; i++) _requests[i] = new(policy.RequestsPerSecond);
        foreach (var grant in grants)
            if (!Invitation.TryDecode(grant.Ticket, out var secret) || (uint)grant.Slot >= slots ||
                !_grants.TryAdd(Fingerprint(secret), grant.Slot))
                throw new ArgumentException("Invalid ticket or slot, or a repeated ticket.", nameof(grants));
        if (_grants.Count == 0) throw new ArgumentException("No tickets.", nameof(grants));
        _hello = WebFrames.WriteHello(policy.BuildId, new byte[Invitation.TicketSize], view: false)[..22];
        _viewHello = WebFrames.WriteHello(policy.BuildId, new byte[Invitation.TicketSize], view: true)[..22];
        _views = view != null;
        _ingress = new(bind, policy, ServeAsync);
        _ingress.Start();
    }

    public IPEndPoint EndPoint => _ingress.EndPoint;
    /// <summary>Faults when the listener or the game's codec fails.</summary>
    public Task Completion => _ingress.Completion;
    public int Tick { get { lock (_gate) return _room.Tick; } }
    /// <summary>Everything, including what no player may know.</summary>
    public T State { get { lock (_gate) return _room.State; } }
    /// <summary>The state as the player in a slot may know it. That player's last confirmed state equals this at the end.</summary>
    public T ViewFor(int slot) { lock (_gate) return _room.ViewFor(slot); }
    /// <summary>Called on the simulation thread after each tick. Set it before the first Step and keep it short.</summary>
    public NetworkStepped<T>? Stepped { get; set; }

    public TransportStats Stats
    {
        get
        {
            lock (_gate)
                return new(_sessions.Count(x => x != null), _ingress.Full, _ingress.Throttled, Interlocked.Read(ref _auth),
                    Interlocked.Read(ref _denied), _busy, Interlocked.Read(ref _protocol), Interlocked.Read(ref _limited),
                    Interlocked.Read(ref _timeouts), _disconnects, _room.Stats);
        }
    }

    public void Step()
    {
        ObjectDisposedException.ThrowIf(_ingress.Disposed, this);
        lock (_gate)
        {
            _room.Step();
            Stepped?.Invoke(_room.Tick, _room.State, _room.LastInputs);
            if (_room.Tick % _interval != 0) return;
            foreach (var session in _sessions)
                if (session is { Due.CurrentCount: 0 }) session.Due.Release();
        }
    }

    /// <summary>
    /// Step 60 times per second until the token cancels. After a stall of more than a quarter second the room drops the
    /// lost time, so it never races ahead of its players.
    /// </summary>
    public async Task RunAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(4));
        long start = Stopwatch.GetTimestamp(), done = 0;
        try
        {
            while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
            {
                long due = (long)(Stopwatch.GetElapsedTime(start).TotalSeconds * Game.Game.TicksPerSecond);
                if (due - done > Game.Game.TicksPerSecond / 4) done = due - 1;
                for (; done < due; done++) Step();
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }

    private static string Fingerprint(ReadOnlySpan<byte> ticket) => Convert.ToHexString(SHA256.HashData(ticket));

    private async Task ServeAsync(TcpClient tcp)
    {
        using var owned = tcp;
        using var lifetime = new CancellationTokenSource();
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(_ingress.Shutdown, lifetime.Token);
        var token = limit.Token;
        try
        {
            limit.CancelAfter(_policy.HandshakeMs);
            lifetime.CancelAfter(TimeSpan.FromSeconds(_policy.MaxSessionSeconds));
            tcp.NoDelay = true;
            await using Stream stream = _identity == null ? tcp.GetStream() : new SslStream(tcp.GetStream());
            if (stream is SslStream tls)
                await tls.AuthenticateAsServerAsync(new SslServerAuthenticationOptions
                {
                    ServerCertificate = _identity, EnabledSslProtocols = SslProtocols.Tls13,
                    ApplicationProtocols = [SslApplicationProtocol.Http11], AllowRenegotiation = false, AllowTlsResume = false
                }, token).ConfigureAwait(false);
            // A refusal is counted before its answer leaves, so whoever reads the answer also finds it in the statistics.
            var opened = await WebHandshake.AcceptAsync(stream, _origins, why => Interlocked.Increment(
                ref why == WebHandshake.Result.ForbiddenOrigin ? ref _denied : ref _protocol), token).ConfigureAwait(false);
            if (opened != WebHandshake.Result.Accepted) return;
            using var socket = WebSocket.CreateFromStream(stream, new WebSocketCreationOptions
            {
                IsServer = true, SubProtocol = WebHandshake.Protocol, KeepAliveInterval = Timeout.InfiniteTimeSpan
            });
            var refusal = await PlayAsync(socket, limit, token).ConfigureAwait(false);
            if (refusal == RoomRefusal.None) return;
            // Wait briefly for the peer's own close, or the reset of an early exit could overtake the reason.
            limit.CancelAfter(1000);
            await socket.CloseAsync((WebSocketCloseStatus)refusal, refusal.ToString(), token).ConfigureAwait(false);
        }
        catch (AuthenticationException) { Interlocked.Increment(ref _auth); }
        catch (OperationCanceledException)
        {
            if (!_ingress.Shutdown.IsCancellationRequested) Interlocked.Increment(ref _timeouts);
        }
        catch (Exception e) when (e is WebSocketException or IOException or SocketException) { } // The peer closed or reset the stream.
    }

    private async Task<RoomRefusal> PlayAsync(WebSocket socket, CancellationTokenSource limit, CancellationToken token)
    {
        // One byte more than the largest message, so a longer one shows.
        var buffer = new byte[WebFrames.MaxBatch * NetworkCommand.Size + 1];
        int size = await WebFrames.ReceiveAsync(socket, buffer, token).ConfigureAwait(false);
        if (size != WebFrames.Hello)
        {
            Interlocked.Increment(ref _protocol);
            return RoomRefusal.Protocol;
        }
        bool wantsView = buffer.AsSpan(0, _viewHello.Length).SequenceEqual(_viewHello);
        if (wantsView && !_views)
        {
            Interlocked.Increment(ref _protocol);
            return RoomRefusal.NoView;
        }
        if (!wantsView && !buffer.AsSpan(0, _hello.Length).SequenceEqual(_hello))
        {
            Interlocked.Increment(ref _protocol);
            return RoomRefusal.Incompatible;
        }
        if (!_grants.TryGetValue(Fingerprint(buffer.AsSpan(_hello.Length, Invitation.TicketSize)), out int slot))
        {
            Interlocked.Increment(ref _denied);
            return RoomRefusal.Unauthorized;
        }
        Session session;
        lock (_gate)
        {
            token.ThrowIfCancellationRequested();
            if (_sessions[slot] != null) { _busy++; return RoomRefusal.Busy; }
            _sessions[slot] = session = new(_room.Join(slot));
        }
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(token);
        using var slow = CancellationTokenSource.CreateLinkedTokenSource(token);
        var sending = SendAsync(socket, session, stop.Token, slow);
        // The token is set a moment before the sources that are linked to it.
        bool gone = false;
        bool Late() => token.IsCancellationRequested || slow.IsCancellationRequested;
        try
        {
            var receiving = ReceiveAsync(socket, session, buffer, limit, token);
            // A failed send means that the peer is gone or too slow. Free its slot without waiting for a command.
            if (await Task.WhenAny(receiving, sending).ConfigureAwait(false) == sending)
            {
                gone = !Late();
                limit.Cancel();
                try { await receiving.ConfigureAwait(false); }
                catch (Exception e) when (e is OperationCanceledException or WebSocketException or IOException) { }
                await sending.ConfigureAwait(false);
            }
            return await receiving.ConfigureAwait(false);
        }
        // A deadline breaks the socket, and whichever half notices first may name that as a fault of the stream.
        catch (Exception e) when (!gone && Late() && (e is WebSocketException or IOException))
        {
            throw new OperationCanceledException("The player was too slow.", e, token);
        }
        finally
        {
            lock (_gate)
            {
                _room.Leave(session.Peer);
                _sessions[slot] = null;
                _disconnects++;
            }
            // Finish a message on its way before the caller sends a close.
            stop.Cancel();
            await sending.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    private async Task<RoomRefusal> ReceiveAsync(WebSocket socket, Session session, byte[] buffer,
        CancellationTokenSource limit, CancellationToken token)
    {
        while (true)
        {
            // The deadline covers a whole message. Partial progress cannot extend it.
            limit.CancelAfter(_policy.FrameMs);
            int size = await WebFrames.ReceiveAsync(socket, buffer, token).ConfigureAwait(false);
            if (socket.State == WebSocketState.CloseReceived) return RoomRefusal.None;
            if (size <= 0 || size % NetworkCommand.Size != 0)
            {
                Interlocked.Increment(ref _protocol);
                return RoomRefusal.Protocol;
            }
            if (!_requests[session.Peer.Slot].Take())
            {
                Interlocked.Increment(ref _limited);
                return RoomRefusal.RateLimited;
            }
            lock (_gate)
            {
                token.ThrowIfCancellationRequested();
                for (int at = 0; at < size; at += NetworkCommand.Size)
                {
                    var packet = buffer.AsSpan(at, NetworkCommand.Size);
                    if (_room.SubmitPacket(session.Peer, packet) is CommandReceipt.Invalid or CommandReceipt.WrongPeer) continue;
                    int tick = BinaryPrimitives.ReadInt32LittleEndian(packet[12..]);
                    if (tick - _room.Tick < session.Margin) (session.Seen, session.Margin) = (tick, tick - _room.Tick);
                }
            }
        }
    }

    // Stop ends the wait between states. The limit also ends a send, which breaks the socket.
    private async Task SendAsync(WebSocket socket, Session session, CancellationToken stop, CancellationTokenSource limit)
    {
        var buffer = new byte[WebFrames.Header + _policy.MaxStateBytes];
        while (true)
        {
            await session.Due.WaitAsync(stop).ConfigureAwait(false);
            NetworkSnapshot<T> frame;
            int seen, margin;
            lock (_gate)
            {
                if (_sessions[session.Peer.Slot] != session) return;
                frame = _room.Snapshot(session.Peer);
                (seen, margin) = (session.Seen, session.Margin);
                session.Margin = WebFrames.NoMargin;
            }
            int size = WebFrames.WriteSnapshot(frame, seen, margin, _codec, buffer);
            limit.CancelAfter(_policy.FrameMs);
            await socket.SendAsync(buffer.AsMemory(0, size), WebSocketMessageType.Binary, true, limit.Token).ConfigureAwait(false);
            limit.CancelAfter(Timeout.Infinite);
        }
    }

    public ValueTask DisposeAsync() => _ingress.DisposeAsync();
}
