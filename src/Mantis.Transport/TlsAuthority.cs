using System.Buffers.Binary;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using Mantis.Game;

namespace Mantis.Transport;

public readonly record struct TransportStats(int Connected, long Full, long AdmissionLimited, long AuthenticationFailed,
    long Unauthorized, long BusySlot, long ProtocolRejected, long RequestLimited, long TimedOut,
    long Disconnected, NetworkAuthorityStats Inputs);

/// <summary>Bounded mutual-TLS ingress. The host drives Step at the game tick rate, independent of network reads.</summary>
public sealed class TlsAuthority<T> : IAsyncDisposable where T : struct
{
    private readonly NetworkAuthority<T> _room;
    private readonly object _gate = new();
    private readonly TransportPolicy _policy;
    private readonly IStateCodec<T> _codec;
    private readonly X509Certificate2 _identity, _root;
    private readonly Dictionary<string, int> _grants = [];
    private readonly bool[] _active;
    private readonly TokenBucket[] _requests;
    private readonly byte[] _hello;
    private readonly TcpListener _listener;
    private readonly CancellationTokenSource _shutdown = new();
    private readonly Task _run;
    private int _disposed;
    private long _full, _throttled, _auth, _denied, _busy, _protocol, _limited, _timeouts, _disconnects;

    public TlsAuthority(IPEndPoint bind, TransportPolicy policy, X509Certificate2 identity, X509Certificate2 trustedRoot,
        IEnumerable<ClientGrant> grants, T initial, int slots, NetworkStep<T> step, IStateCodec<T> codec, int window = 32)
    {
        policy.Validate();
        if (!identity.HasPrivateKey) throw new ArgumentException("The server identity needs its private key.");
        _policy = policy;
        _identity = identity;
        _root = trustedRoot;
        _codec = codec ?? throw new ArgumentNullException(nameof(codec));
        _room = new(initial, slots, step, window);
        _active = new bool[slots];
        _requests = new TokenBucket[slots];
        for (int i = 0; i < slots; i++) _requests[i] = new(policy.RequestsPerSecond);
        foreach (var grant in grants)
        {
            if ((uint)grant.Slot >= slots || !_grants.TryAdd(MutualTls.Fingerprint(grant.Certificate), grant.Slot))
                throw new ArgumentException("Invalid slot or duplicate certificate.", nameof(grants));
        }
        if (_grants.Count == 0) throw new ArgumentException("No client grants.", nameof(grants));
        _hello = Frames.Hello(policy.BuildId);
        _listener = new(bind);
        _listener.Start(policy.MaxSessions);
        EndPoint = (IPEndPoint)_listener.LocalEndpoint;
        _run = AcceptAsync();
    }

    public IPEndPoint EndPoint { get; }
    public Task Completion => _run;
    public int Tick { get { lock (_gate) return _room.Tick; } }
    public T State { get { lock (_gate) return _room.State; } }

    public TransportStats Stats
    {
        get
        {
            lock (_gate)
                return new(_active.Count(x => x), Interlocked.Read(ref _full), Interlocked.Read(ref _throttled),
                    Interlocked.Read(ref _auth), Interlocked.Read(ref _denied), _busy, Interlocked.Read(ref _protocol),
                    Interlocked.Read(ref _limited), Interlocked.Read(ref _timeouts), _disconnects, _room.Stats);
        }
    }

    public void Step()
    {
        ObjectDisposedException.ThrowIf(_disposed != 0, this);
        lock (_gate) _room.Step();
    }

    private async Task AcceptAsync()
    {
        var tasks = new Task[_policy.MaxSessions];
        Array.Fill(tasks, Task.CompletedTask);
        var admissions = new TokenBucket(_policy.AdmissionsPerSecond);
        try
        {
            while (!_shutdown.IsCancellationRequested)
            {
                var socket = await _listener.AcceptTcpClientAsync(_shutdown.Token).ConfigureAwait(false);
                int free = Array.FindIndex(tasks, task => task.IsCompleted);
                if (free < 0 || !admissions.Take())
                {
                    if (free < 0) Interlocked.Increment(ref _full);
                    else Interlocked.Increment(ref _throttled);
                    socket.Dispose();
                    continue;
                }
                if (tasks[free].IsFaulted)
                {
                    socket.Dispose();
                    await tasks[free].ConfigureAwait(false);
                }
                tasks[free] = ServeAsync(socket);
            }
        }
        catch (OperationCanceledException) when (_shutdown.IsCancellationRequested) { }
        finally
        {
            _shutdown.Cancel();
            _listener.Stop();
            await Task.WhenAll(tasks).ConfigureAwait(false);
        }
    }

    private async Task ServeAsync(TcpClient socket)
    {
        NetworkPeer peer = default;
        using var owned = socket;
        using var lifetime = new CancellationTokenSource();
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(_shutdown.Token, lifetime.Token);
        var token = limit.Token;
        try
        {
            limit.CancelAfter(_policy.HandshakeMs);
            socket.NoDelay = true;
            using var tls = new SslStream(socket.GetStream());
            await tls.AuthenticateAsServerAsync(MutualTls.Server(_identity, _root), token).ConfigureAwait(false);
            MutualTls.Check(tls);
            if (tls.RemoteCertificate is not X509Certificate2 client ||
                !_grants.TryGetValue(MutualTls.Fingerprint(client), out int slot))
            {
                Interlocked.Increment(ref _denied);
                return;
            }
            // Keep a busy peer from holding its slot beyond the lifetime of either identity.
            long expires = Math.Min(_identity.NotAfter.ToUniversalTime().Ticks, client.NotAfter.ToUniversalTime().Ticks);
            long remaining = Math.Min(expires, _root.NotAfter.ToUniversalTime().Ticks) - DateTime.UtcNow.Ticks;
            if (remaining <= 0) throw new AuthenticationException("Certificate expired.");
            lifetime.CancelAfter(TimeSpan.FromTicks(Math.Min(remaining, TimeSpan.FromSeconds(_policy.MaxSessionSeconds).Ticks)));
            byte[] request = new byte[Frames.Request];
            await tls.ReadExactlyAsync(request.AsMemory(0, _hello.Length), token).ConfigureAwait(false);
            if (!request.AsSpan(0, _hello.Length).SequenceEqual(_hello))
            {
                Interlocked.Increment(ref _protocol);
                return;
            }
            NetworkSnapshot<T> snapshot;
            lock (_gate)
            {
                token.ThrowIfCancellationRequested();
                if (_active[slot]) { _busy++; return; }
                peer = _room.Join(slot);
                _active[slot] = true;
                snapshot = _room.Snapshot(peer);
            }

            byte[] reply = new byte[Frames.Header + _policy.MaxStateBytes];
            await Frames.WriteAsync(tls, new(null, snapshot), _codec, reply, token).ConfigureAwait(false);
            while (true)
            {
                // One deadline spans header, body and response. Partial progress cannot extend it.
                limit.CancelAfter(_policy.FrameMs);
                await tls.ReadExactlyAsync(request.AsMemory(0, 4), token).ConfigureAwait(false);
                int size = BinaryPrimitives.ReadInt32LittleEndian(request);
                if (size is not (0 or NetworkCommand.Size))
                {
                    Interlocked.Increment(ref _protocol);
                    return;
                }
                if (!_requests[slot].Take())
                {
                    Interlocked.Increment(ref _limited);
                    return;
                }
                if (size != 0) await tls.ReadExactlyAsync(request.AsMemory(4, size), token).ConfigureAwait(false);
                CommandReceipt? status = null;
                lock (_gate)
                {
                    token.ThrowIfCancellationRequested();
                    if (size != 0) status = _room.SubmitPacket(peer, request.AsSpan(4, size));
                    snapshot = _room.Snapshot(peer);
                }
                // Encode and await the write outside the simulation lock. No unbounded outgoing queue.
                await Frames.WriteAsync(tls, new(status, snapshot), _codec, reply, token).ConfigureAwait(false);
            }
        }
        catch (AuthenticationException) { Interlocked.Increment(ref _auth); }
        catch (OperationCanceledException)
        {
            if (!_shutdown.IsCancellationRequested) Interlocked.Increment(ref _timeouts);
        }
        catch (IOException) { } // A peer closed or reset the stream.
        catch (SocketException) { }
        finally
        {
            if (peer.Connection != Guid.Empty)
                lock (_gate)
                {
                    _room.Leave(peer);
                    _active[peer.Slot] = false;
                    _disconnects++;
                }
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            await _run.ConfigureAwait(false);
            return;
        }
        _shutdown.Cancel();
        try { await _run.ConfigureAwait(false); }
        finally { _shutdown.Dispose(); }
    }
}
