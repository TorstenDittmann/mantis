using System.Diagnostics;
using System.Net.WebSockets;
using System.Threading.Channels;
using Mantis.Game;

namespace Mantis.Transport;

/// <summary>
/// A player's side of a <see cref="WebAuthority{T}"/>, in a browser or on the desktop. Call Step once per game tick.
/// It never waits for the network. It predicts ahead of the authority just far enough that commands arrive in time,
/// and it joins again after a dropped connection.
/// </summary>
public sealed class RoomClient<T> : IDisposable where T : struct
{
    // The newest unread state is enough, because each one is complete. Nothing piles up while a page sleeps.
    private sealed class Link(NetworkSnapshot<T> welcome, long asked)
    {
        public readonly NetworkSnapshot<T> Welcome = welcome;
        /// <summary>When this client said hello.</summary>
        public readonly long Asked = asked;
        public readonly Channel<NetworkCommand> Outgoing = Channel.CreateBounded<NetworkCommand>(
            new BoundedChannelOptions(NetworkLimits.MaxWindow) { SingleReader = true, SingleWriter = true });
        public NetworkSnapshot<T>? Latest;
        public int Seen, Margin = WebFrames.NoMargin;
    }

    private const int MaxAttempts = 8;
    private readonly Invitation _invitation;
    private readonly TransportPolicy _policy;
    private readonly IStateCodec<T> _codec;
    private readonly NetworkStep<T> _step;
    private readonly NetworkGuess<T>? _guess;
    private readonly int _lead;
    private readonly bool _needsView;
    private readonly CancellationTokenSource _closed = new();
    private readonly SemaphoreSlim _ticked = new(0, 1);
    private readonly object _gate = new();

    // Written by the connection, read by the game under the gate.
    private Link? _link;
    private RoomStatus _status = RoomStatus.Connecting;
    private string? _problem;

    // Owned by the game's thread.
    private Link? _joined;
    private NetworkPrediction<T>? _prediction;
    private PlayerCommand _carried;
    private int _moved, _extra, _skip, _calm, _spare;

    /// <param name="lead">Ticks that commands should arrive before their deadline. More hides more jitter and shows corrections later.</param>
    /// <param name="needsView">Refuse a room whose authority has no view and so sends every player the whole state.</param>
    public RoomClient(Invitation invitation, TransportPolicy policy, IStateCodec<T> codec, NetworkStep<T> step,
        NetworkGuess<T>? guess = null, int lead = 3, bool needsView = false)
        : this(invitation, policy, codec, step, guess, lead, Task.Delay, needsView) { }

    internal RoomClient(Invitation invitation, TransportPolicy policy, IStateCodec<T> codec, NetworkStep<T> step,
        NetworkGuess<T>? guess, int lead, Func<int, CancellationToken, Task> retryDelay, bool needsView = false)
    {
        policy.Validate();
        if (lead is < 1 or > 30) throw new ArgumentOutOfRangeException(nameof(lead));
        _invitation = invitation ?? throw new ArgumentNullException(nameof(invitation));
        _policy = policy;
        _codec = codec ?? throw new ArgumentNullException(nameof(codec));
        _step = step ?? throw new ArgumentNullException(nameof(step));
        _guess = guess;
        _lead = lead;
        _needsView = needsView;
        Completion = ConnectAsync(retryDelay);
    }

    public RoomStatus Status { get { lock (_gate) return _status; } }
    /// <summary>Why the room refused this player, or what the last failed connection reported.</summary>
    public string? Problem { get { lock (_gate) return _problem; } }
    /// <summary>Ends after Dispose, a refusal or too many failed attempts.</summary>
    public Task Completion { get; }
    /// <summary>Whether State and Confirmed hold a world yet. They keep the last one while reconnecting.</summary>
    public bool HasState => _prediction != null;
    /// <summary>The predicted world, including this player's newest input.</summary>
    public T State => _prediction?.State ?? default;
    /// <summary>The newest world from the authority. It never contains a prediction, so judge results by it.</summary>
    public T Confirmed { get; private set; }
    public int Tick => _prediction?.Tick ?? 0;
    public int ConfirmedTick => _prediction?.ConfirmedTick ?? 0;
    public int Slot => _prediction?.Peer.Slot ?? -1;
    /// <summary>Connections so far that reached the room. Two or more mean that this player came back.</summary>
    public int Joins { get; private set; }
    public NetworkPredictionStats Stats => _prediction?.Stats ?? default;

    /// <summary>
    /// Take the newest state from the authority, then predict and send this tick's input. Returns whether the room is
    /// connected. While it is not, the world stands still.
    /// </summary>
    public bool Step(PlayerCommand input)
    {
        if (_ticked.CurrentCount == 0) _ticked.Release();
        NetworkSnapshot<T>? latest = null;
        int seen = 0, margin = WebFrames.NoMargin;
        Link? link;
        lock (_gate)
        {
            link = _link;
            if (link != null)
            {
                (latest, seen, margin) = (link.Latest, link.Seen, link.Margin);
                (link.Latest, link.Margin) = (null, WebFrames.NoMargin);
            }
        }
        if (link == null)
        {
            _carried = default;
            return false;
        }
        bool joining = link != _joined;
        if (joining)
        {
            _joined = link;
            _prediction = new(link.Welcome, _step, _guess);
            Confirmed = link.Welcome.State;
            _skip = 0;
            Moved();
            _carried = default;
            Joins++;
        }
        var prediction = _prediction!;
        if (latest is { } frame)
        {
            int before = prediction.Tick;
            if (prediction.Reconcile(frame)) Confirmed = frame.State;
            // The authority overtook this client, which moves its clock.
            if (prediction.Tick != before) Moved();
            Pace(seen, margin);
        }
        if (joining)
        {
            // The room ticked on while the welcome traveled, and it will again until this command arrives. Together that is
            // the time since the hello. Without this start every input of the first round trip would be late.
            double passed = Stopwatch.GetElapsedTime(link.Asked).TotalSeconds * Game.Game.TicksPerSecond;
            int due = link.Welcome.Tick + (int)Math.Min(passed, link.Welcome.Window / 2) + _lead;
            _extra = Math.Max(0, due - prediction.Tick);
        }

        Carry(input);
        if (_skip > 0)
        {
            _skip--;
            Moved();
            return true;
        }
        for (int count = 1 + _extra; count > 0; count--)
        {
            // A full window means that the authority has not answered for a while. Keep the input for the next tick.
            if (!prediction.TryPredict(_carried, out var command))
            {
                Moved();
                break;
            }
            link.Outgoing.Writer.TryWrite(command);
            // Buttons that went down and mouse movement count once. Held buttons and sticks carry on.
            _carried = _carried with { Pressed = 0, Released = 0, LookX = Look(_carried.LookX), LookY = Look(_carried.LookY) };
        }
        if (_extra > 0) Moved();
        _extra = 0;
        return true;

        double Look(double angle) => _carried.AbsoluteLook ? angle : 0;
    }

    // Reports about commands sent before the last change of pace say nothing about the new one.
    private void Moved()
    {
        _moved = _prediction!.Tick;
        _calm = 0;
        _spare = int.MaxValue;
    }

    // Arriving late costs input, so catch up at once. Being too early only delays corrections, so slow down gently.
    private void Pace(int seen, int margin)
    {
        if (margin == WebFrames.NoMargin || seen <= _moved) return;
        if (margin < 1)
        {
            _extra = _lead - margin;
            return;
        }
        _spare = Math.Min(_spare, margin);
        if (++_calm < 30) return;
        if (_spare > _lead + 1) _skip = Math.Max(1, (_spare - _lead) / 2);
        _calm = 0;
        _spare = int.MaxValue;
    }

    private void Carry(PlayerCommand input)
    {
        double x = input.LookX, y = input.LookY;
        if (!input.AbsoluteLook && !_carried.AbsoluteLook) (x, y) = (x + _carried.LookX, y + _carried.LookY);
        _carried = input with
        {
            Text = default, Pressed = input.Pressed | _carried.Pressed, Released = input.Released | _carried.Released,
            LookX = Math.Clamp(x, -Math.Tau, Math.Tau), LookY = Math.Clamp(y, -Math.Tau, Math.Tau)
        };
    }

    private async Task ConnectAsync(Func<int, CancellationToken, Task> retryDelay)
    {
        var token = _closed.Token;
        int failures = 0;
        while (!token.IsCancellationRequested)
        {
            var refusal = RoomRefusal.None;
            string? problem = null;
            bool joined = false;
            try { refusal = await PlayAsync(() => joined = true, token).ConfigureAwait(false); }
            catch (OperationCanceledException) { problem = "The room did not answer in time."; }
            // Every failure of a connection ends here, from a DNS error to a frame that makes no sense. Attempts are limited.
            catch (Exception e) { problem = e.GetBaseException().Message; }
            failures = joined ? 1 : failures + 1;
            bool final = refusal is RoomRefusal.Protocol or RoomRefusal.Incompatible or RoomRefusal.NoView or RoomRefusal.Unauthorized;
            lock (_gate)
            {
                if (token.IsCancellationRequested) return;
                _link = null;
                _problem = refusal switch
                {
                    RoomRefusal.None => problem ?? "The connection closed.",
                    RoomRefusal.Incompatible => "The room runs another version of this game.",
                    RoomRefusal.NoView => "The room would send hidden information to every player. Its authority needs the View of this game.",
                    RoomRefusal.Unauthorized => "The room does not know this invitation.",
                    RoomRefusal.Busy => "This invitation is already in use.",
                    RoomRefusal.RateLimited => "This player sent too much.",
                    _ => "The room could not read this player's messages."
                };
                _status = final ? RoomStatus.Refused : failures >= MaxAttempts ? RoomStatus.Lost :
                    joined || _status == RoomStatus.Reconnecting ? RoomStatus.Reconnecting : RoomStatus.Connecting;
                if (_status is RoomStatus.Refused or RoomStatus.Lost) return;
            }
            try
            {
                await retryDelay(Math.Min(4000, 125 << failures), token).ConfigureAwait(false);
                // A page in the background does not tick and would only time out again. Join once the game runs.
                await _ticked.WaitAsync(0, token).ConfigureAwait(false);
                await _ticked.WaitAsync(token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) { return; }
        }
    }

    private async Task<RoomRefusal> PlayAsync(Action joined, CancellationToken closed)
    {
        using var limit = new CancellationTokenSource();
        var token = limit.Token;
        limit.CancelAfter(_policy.HandshakeMs);
        Link? link = null;
        // Say goodbye behind the last command, so that the room frees the slot at once. Before the welcome just stop.
        using var leaving = closed.Register(() =>
        {
            if (Volatile.Read(ref link) is not { } open) limit.Cancel();
            else if (open.Outgoing.Writer.TryComplete()) limit.CancelAfter(1000);
        });
        using var socket = new ClientWebSocket();
        socket.Options.AddSubProtocol(WebHandshake.Protocol);
        await socket.ConnectAsync(_invitation.Address, token).ConfigureAwait(false);
        if (!Invitation.TryDecode(_invitation.Ticket, out var ticket)) throw new FormatException("Invalid ticket.");
        long asked = Stopwatch.GetTimestamp();
        await socket.SendAsync(WebFrames.WriteHello(_policy.BuildId, ticket, _needsView), WebSocketMessageType.Binary, true, token).ConfigureAwait(false);

        var buffer = new byte[WebFrames.Header + _policy.MaxStateBytes + 1];
        var sending = Task.CompletedTask;
        try
        {
            while (true)
            {
                int size = await WebFrames.ReceiveAsync(socket, buffer, token).ConfigureAwait(false);
                if (size < 0)
                {
                    if (socket.CloseStatus == null && socket.State == WebSocketState.Open) throw new InvalidDataException("Unexpected message from the room.");
                    return Refusal(socket);
                }
                var frame = WebFrames.ReadSnapshot(buffer.AsSpan(0, size), _codec, out int seen, out int margin);
                if (link == null)
                {
                    Volatile.Write(ref link, new(frame, asked));
                    sending = SendAsync(socket, link, limit);
                    lock (_gate)
                    {
                        closed.ThrowIfCancellationRequested();
                        (_link, _status, _problem) = (link, RoomStatus.Playing, null);
                    }
                    joined();
                }
                else
                {
                    if (frame.Peer != link.Welcome.Peer || frame.Slots != link.Welcome.Slots || frame.Window != link.Welcome.Window)
                        throw new InvalidDataException("Unexpected snapshot from the room.");
                    lock (_gate)
                    {
                        link.Latest = frame;
                        if (margin < link.Margin) (link.Seen, link.Margin) = (seen, margin);
                    }
                }
                if (!closed.IsCancellationRequested) limit.CancelAfter(_policy.FrameMs);
            }
        }
        // In a browser, a close that arrives before the first message fails the read instead of ending it.
        catch (WebSocketException) when (Refusal(socket) != RoomRefusal.None) { return Refusal(socket); }
        finally
        {
            limit.Cancel();
            link?.Outgoing.Writer.TryComplete();
            await sending.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    private static RoomRefusal Refusal(ClientWebSocket socket) =>
        socket.CloseStatus is { } code && Enum.IsDefined((RoomRefusal)code) ? (RoomRefusal)code : RoomRefusal.None;

    private static async Task SendAsync(ClientWebSocket socket, Link link, CancellationTokenSource limit)
    {
        var buffer = new byte[WebFrames.MaxBatch * NetworkCommand.Size];
        var commands = link.Outgoing.Reader;
        try
        {
            while (await commands.WaitToReadAsync(limit.Token).ConfigureAwait(false))
            {
                int size = 0;
                for (; size < buffer.Length && commands.TryRead(out var command); size += NetworkCommand.Size)
                    command.Write(buffer.AsSpan(size, NetworkCommand.Size));
                await socket.SendAsync(buffer.AsMemory(0, size), WebSocketMessageType.Binary, true, limit.Token).ConfigureAwait(false);
            }
            if (!limit.IsCancellationRequested) await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, limit.Token).ConfigureAwait(false);
        }
        catch when (!limit.IsCancellationRequested)
        {
            // The receiving side reports the failure. A close from the room may still be on its way.
        }
    }

    public void Dispose()
    {
        if (_closed.IsCancellationRequested) return;
        lock (_gate) (_link, _status, _problem) = (null, RoomStatus.Left, null);
        _closed.Cancel();
    }
}
