namespace Mantis.Game;

/// <summary>Run one deterministic tick, 1/60 second. States must be immutable, including nested references.</summary>
public delegate TState NetworkStep<TState>(TState state, int tick, ReadOnlySpan<PlayerCommand> inputs)
    where TState : struct;

/// <summary>
/// The input a client expects from another slot on a tick it predicts, such as the steering that the state remembers from
/// that player's last command. It must depend on its arguments only.
/// </summary>
public delegate PlayerCommand NetworkGuess<TState>(in TState state, int tick, int slot) where TState : struct;

/// <summary>
/// What the player in a slot may know of the state after a tick. Blank the rest, and everything that gives it away, such as
/// a random generator. The result must be a state that the rule can step, because clients predict from it. It must depend
/// on its arguments only.
/// </summary>
public delegate TState NetworkView<TState>(in TState state, int tick, int slot) where TState : struct;

/// <summary>State after Tick, as far as the peer may know it. All input through that tick is final, including missing commands.</summary>
public readonly record struct NetworkSnapshot<TState>(NetworkPeer Peer, int Slots, int Window, int Tick, TState State)
    where TState : struct;

public enum CommandReceipt { Accepted, WrongPeer, Late, TooEarly, Invalid, Duplicate }

/// <summary>Cumulative per-room receipts and queue occupancy. Missing counts connected player-ticks only.</summary>
public readonly record struct NetworkAuthorityStats(long Accepted, long WrongPeer, long Late, long TooEarly,
    long Invalid, long Duplicate, long Missing, long DiscardedOnLeave, int Queued, int PeakQueued, int Capacity)
{
    public long Rejected => WrongPeer + Late + TooEarly + Invalid + Duplicate;
}

/// <summary>Cumulative per-connection recovery work and outstanding input history.</summary>
public readonly record struct NetworkPredictionStats(int Pending, int PeakPending, int Capacity,
    long Blocked, long Invalid, long AppliedSnapshots, long IgnoredSnapshots, long ReplayedTicks);

public static class NetworkLimits
{
    public const int MaxSlots = 64;
    public const int MaxWindow = 256;

    internal static void Check(int slots, int window)
    {
        if (slots is < 1 or > MaxSlots) throw new ArgumentOutOfRangeException(nameof(slots));
        if (window is < 1 or > MaxWindow) throw new ArgumentOutOfRangeException(nameof(window));
    }
}

/// <summary>Single-threaded authority. The host decides when to accept messages and advance the clock.</summary>
public sealed class NetworkAuthority<TState> where TState : struct
{
    private readonly NetworkStep<TState> _step;
    private readonly NetworkView<TState>? _view;
    private readonly Guid[] _peers;
    private readonly NetworkCommand[] _queue;
    private readonly PlayerCommand[] _inputs;
    private readonly PlayerCommand[]? _carried;
    private readonly int[] _newest;
    private int _queued, _peak;
    private long _accepted, _wrongPeer, _late, _early, _invalid, _duplicates, _missing, _discarded;
    public int Slots => _peers.Length;
    public int Window { get; }
    public int Tick { get; private set; }
    /// <summary>Everything, including what no player may know. Send players a <see cref="Snapshot"/> instead.</summary>
    public TState State { get; private set; }
    public ulong MissingMask { get; private set; }
    public ReadOnlySpan<PlayerCommand> LastInputs => _inputs;
    public NetworkAuthorityStats Stats => new(_accepted, _wrongPeer, _late, _early, _invalid,
        _duplicates, _missing, _discarded, _queued, _peak, _queue.Length);

    /// <param name="carryLate">
    /// Apply button presses, releases and relative look of commands that arrive too late together with the player's next
    /// command. Without it they are lost. Movement and held buttons of a late command never count.
    /// </param>
    /// <param name="view">What each player may know. Without it every snapshot holds the whole state.</param>
    public NetworkAuthority(TState initial, int slots, NetworkStep<TState> step, int window = 32, bool carryLate = false,
        NetworkView<TState>? view = null)
    {
        NetworkLimits.Check(slots, window);
        _step = step ?? throw new ArgumentNullException(nameof(step));
        _view = view;
        State = initial;
        Window = window;
        _peers = new Guid[slots];
        _queue = new NetworkCommand[slots * window];
        _inputs = new PlayerCommand[slots];
        _newest = new int[slots];
        if (carryLate) _carried = new PlayerCommand[slots];
    }

    public NetworkPeer Join(int slot)
    {
        if ((uint)slot >= Slots) throw new ArgumentOutOfRangeException(nameof(slot));
        if (_peers[slot] != Guid.Empty) throw new InvalidOperationException($"Slot {slot} is occupied.");
        return new(slot, _peers[slot] = Guid.NewGuid());
    }

    private bool Active(NetworkPeer peer) => peer.Valid(Slots) && _peers[peer.Slot] == peer.Connection;

    public bool Leave(NetworkPeer peer)
    {
        if (!Active(peer)) return false;
        _peers[peer.Slot] = Guid.Empty;
        var entries = _queue.AsSpan(peer.Slot * Window, Window);
        foreach (ref readonly var entry in entries)
            if (entry.Tick > Tick) { _queued--; _discarded++; }
        entries.Clear();
        _newest[peer.Slot] = 0;
        if (_carried != null) _carried[peer.Slot] = default;
        return true;
    }

    /// <summary>Count malformed wire commands as invalid. The transport still owns sender authentication.</summary>
    public CommandReceipt SubmitPacket(NetworkPeer sender, ReadOnlySpan<byte> packet)
    {
        if (NetworkCommand.TryRead(packet, out var command)) return Submit(sender, command);
        _invalid++;
        return CommandReceipt.Invalid;
    }

    /// <summary>Supply the sender from a trusted transport binding, independently of command.Peer.</summary>
    public CommandReceipt Submit(NetworkPeer sender, in NetworkCommand command)
    {
        if (!Active(sender) || command.Peer != sender) { _wrongPeer++; return CommandReceipt.WrongPeer; }
        if (command.Tick <= Tick)
        {
            _late++;
            // Only a tick that this player never sent before, so that nothing counts twice.
            if (_carried != null && command.Tick > _newest[sender.Slot] && NetworkCommand.Valid(command.Input))
            {
                _newest[sender.Slot] = command.Tick;
                _carried[sender.Slot] = Once(_carried[sender.Slot], command.Input, default);
            }
            return CommandReceipt.Late;
        }
        if (command.Tick - Tick > Window) { _early++; return CommandReceipt.TooEarly; }
        if (!NetworkCommand.Valid(command.Input)) { _invalid++; return CommandReceipt.Invalid; }
        ref var slot = ref _queue[sender.Slot * Window + command.Tick % Window];
        if (slot.Tick == command.Tick) { _duplicates++; return CommandReceipt.Duplicate; }
        slot = command;
        _newest[sender.Slot] = Math.Max(_newest[sender.Slot], command.Tick);
        _accepted++;
        _peak = Math.Max(_peak, ++_queued);
        return CommandReceipt.Accepted;
    }

    // What counts once of both commands, on top of the rest of a third.
    private static PlayerCommand Once(in PlayerCommand a, in PlayerCommand b, in PlayerCommand rest)
    {
        var sum = rest with { Pressed = a.Pressed | b.Pressed, Released = a.Released | b.Released };
        // An absolute direction replaces every movement before it.
        if (rest.AbsoluteLook) return sum;
        double x = (a.AbsoluteLook ? 0 : a.LookX) + (b.AbsoluteLook ? 0 : b.LookX);
        double y = (a.AbsoluteLook ? 0 : a.LookY) + (b.AbsoluteLook ? 0 : b.LookY);
        return sum with { LookX = Math.Clamp(x, -Math.Tau, Math.Tau), LookY = Math.Clamp(y, -Math.Tau, Math.Tau) };
    }

    /// <summary>First accepted command wins. Missing and disconnected slots are neutral, in fixed slot order.</summary>
    public void Step()
    {
        int next = checked(Tick + 1);
        ulong missing = 0;
        int consumed = 0;
        for (int i = 0; i < Slots; i++)
        {
            ref var queued = ref _queue[i * Window + next % Window];
            _inputs[i] = queued.Tick == next ? queued.Input : default;
            if (queued.Tick == next)
            {
                consumed++;
                if (_carried != null)
                {
                    _inputs[i] = Once(_carried[i], queued.Input, queued.Input);
                    _carried[i] = default;
                }
            }
            else if (_peers[i] != Guid.Empty) missing |= 1UL << i;
        }
        State = _step(State, next, _inputs);
        _queued -= consumed;
        _missing += System.Numerics.BitOperations.PopCount(missing);
        Tick = next;
        MissingMask = missing;
    }

    /// <summary>The state as the player in a slot may know it, or all of it without a view.</summary>
    public TState ViewFor(int slot)
    {
        if ((uint)slot >= Slots) throw new ArgumentOutOfRangeException(nameof(slot));
        return _view == null ? State : _view(State, Tick, slot);
    }

    public NetworkSnapshot<TState> Snapshot(NetworkPeer peer)
    {
        if (!Active(peer)) throw new InvalidOperationException("Peer is disconnected.");
        return new(peer, Slots, Window, Tick, ViewFor(peer.Slot));
    }
}

/// <summary>Predict local inputs immediately. On each newer snapshot restore the world and replay unconfirmed ticks.</summary>
public sealed class NetworkPrediction<TState> where TState : struct
{
    private readonly NetworkStep<TState> _step;
    private readonly NetworkGuess<TState>? _guess;
    private readonly PlayerCommand[] _pending;
    private readonly PlayerCommand[] _inputs;
    private int _peak;
    private long _blocked, _invalid, _applied, _ignored, _replayed;
    public NetworkPeer Peer { get; }
    public int Tick { get; private set; }
    public int ConfirmedTick { get; private set; }
    public int PendingCount => Tick - ConfirmedTick;
    public NetworkPredictionStats Stats => new(PendingCount, _peak, _pending.Length, _blocked, _invalid,
        _applied, _ignored, _replayed);
    public TState State { get; private set; }

    /// <summary>Without a guess, prediction gives the other slots neutral input.</summary>
    public NetworkPrediction(NetworkSnapshot<TState> initial, NetworkStep<TState> step, NetworkGuess<TState>? guess = null)
    {
        NetworkLimits.Check(initial.Slots, initial.Window);
        if (!initial.Peer.Valid(initial.Slots) || initial.Tick < 0)
            throw new ArgumentException("Invalid initial snapshot.", nameof(initial));
        _step = step ?? throw new ArgumentNullException(nameof(step));
        _guess = guess;
        _inputs = new PlayerCommand[initial.Slots];
        _pending = new PlayerCommand[initial.Window];
        Peer = initial.Peer;
        State = initial.State;
        Tick = ConfirmedTick = initial.Tick;
    }

    /// <summary>False means backpressure or an invalid command. No tick or history entry was consumed.</summary>
    public bool TryPredict(PlayerCommand input, out NetworkCommand command)
    {
        command = default;
        if (!NetworkCommand.Valid(input)) { _invalid++; return false; }
        if (PendingCount == _pending.Length || Tick == int.MaxValue) { _blocked++; return false; }
        int next = Tick + 1;
        State = Simulate(State, next, input);
        _pending[next % _pending.Length] = input;
        Tick = next;
        _peak = Math.Max(_peak, PendingCount);
        command = new(Peer, next, input);
        return true;
    }

    private TState Simulate(in TState state, int tick, PlayerCommand local)
    {
        if (_guess != null)
            for (int i = 0; i < _inputs.Length; i++)
                if (i != Peer.Slot) _inputs[i] = _guess(state, tick, i);
        _inputs[Peer.Slot] = local;
        return _step(state, tick, _inputs);
    }

    /// <summary>Copy the newest pending commands in ascending tick order for redundant sends.</summary>
    public int CopyPending(Span<NetworkCommand> destination)
    {
        int count = Math.Min(destination.Length, PendingCount);
        for (int i = 0; i < count; i++)
        {
            int tick = Tick - count + 1 + i;
            destination[i] = new(Peer, tick, _pending[tick % _pending.Length]);
        }
        return count;
    }

    /// <summary>Accept only trusted snapshots from this connection. A server ahead of prediction snaps forward.</summary>
    public bool Reconcile(in NetworkSnapshot<TState> snapshot)
    {
        if (snapshot.Peer != Peer || snapshot.Tick <= ConfirmedTick ||
            snapshot.Slots != _inputs.Length || snapshot.Window != _pending.Length)
        {
            _ignored++;
            return false;
        }
        var state = snapshot.State;
        for (int tick = snapshot.Tick; tick < Tick;)
        {
            tick++;
            state = Simulate(state, tick, _pending[tick % _pending.Length]);
        }
        _applied++;
        _replayed += Math.Max(0, Tick - snapshot.Tick);
        State = state;
        ConfirmedTick = snapshot.Tick;
        Tick = Math.Max(Tick, ConfirmedTick);
        return true;
    }
}
