using System.Security.Cryptography;
using Mantis.Game;

namespace Mantis.Transport;

/// <summary>
/// A command game whose rules run as one <see cref="NetworkStep{T}"/> over an immutable state. Alone it steps that rule
/// itself, with <see cref="Companion"/> playing the other slots. After <see cref="Join"/> an authority owns the state
/// and this game predicts it. Arrival times then decide what each tick shows, so an online session is not a replay.
/// </summary>
public abstract class OnlineGame<T>(int eventCapacity = 32) : CommandGame(eventCapacity), IOnlineGame where T : struct
{
    private RoomClient<T>? _room;
    // Everything that happened in an offline game, before View hides part of it.
    private T _truth;
    private T _confirmed;
    private byte[]? _encoded;

    public abstract int Slots { get; }
    /// <summary>The build ID and limits, shared with the authority.</summary>
    public abstract TransportPolicy Policy { get; }
    public abstract IStateCodec<T> Codec { get; }
    /// <summary>The state at tick 0. An authority passes the same seed and sends the result to each player.</summary>
    public abstract T Start(int seed);
    /// <summary>One tick for every host and the authority. Return a finished state unchanged, so that all players end on it.</summary>
    public abstract T Rule(T state, int tick, ReadOnlySpan<PlayerCommand> inputs);
    /// <summary>A view must not hide whether the game is over, or its players never stop.</summary>
    public abstract bool Finished(in T state);
    /// <summary>
    /// What each player may know, such as no cards in other hands and no enemies behind walls. Null shows everything. Give the
    /// same function to the authority, which then sends nothing else. An authority without it turns this game away. Offline,
    /// World and Confirmed show what slot 0 may know, and <see cref="Companion"/> gets what its own slot may know.
    /// </summary>
    public virtual NetworkView<T>? View => null;
    /// <summary>What the other slots do offline. Depend on the arguments only.</summary>
    protected virtual PlayerCommand Companion(in T state, int tick, int slot) => default;
    /// <summary>What another player probably does next, for prediction. See <see cref="NetworkGuess{T}"/>.</summary>
    protected virtual PlayerCommand Guess(in T state, int tick, int slot) => default;
    /// <summary>
    /// The confirmed state changed. Compare both to emit events and feedback. Online this can span several ticks, and it
    /// never contains a prediction.
    /// </summary>
    protected virtual void OnConfirmed(in T before, in T after) { }

    /// <summary>The state to draw, with this player's input applied at once.</summary>
    public T World { get; private set; }
    /// <summary>The state to judge: what the authority confirmed, or the same as World offline. Both hold only what <see cref="View"/> shows this player.</summary>
    public T Confirmed => _confirmed;
    /// <summary>The slot this player controls.</summary>
    public int Slot { get; private set; }
    public bool Online => _room != null;

    public RoomInfo? Room => _room == null ? null : new(_room.Status, _room.Slot, _room.Tick, _room.ConfirmedTick,
        _room.Joins, Hash(_confirmed), _room.Problem);

    public sealed override bool IsComplete => Finished(_room == null ? _truth : _confirmed);

    /// <summary>SHA-256 of a state as the codec writes it, to compare players with their authority.</summary>
    public string Hash(in T state)
    {
        _encoded ??= new byte[Policy.MaxStateBytes];
        return Convert.ToHexStringLower(SHA256.HashData(_encoded.AsSpan(0, Codec.Write(state, _encoded))));
    }

    /// <summary>What goes wrong when the codec writes the current state and a player reads it, or null.</summary>
    public string? Unsendable
    {
        get
        {
            _encoded ??= new byte[Policy.MaxStateBytes];
            try { return Codec.TryRead(_encoded.AsSpan(0, Codec.Write(_confirmed, _encoded)), out _) ? null : "The codec writes this state but refuses to read it, so every player loses the connection."; }
            catch (Exception e) { return $"The codec cannot write this state ({e.GetType().Name}: {e.Message}), so no player gets it."; }
        }
    }

    public void Join(string invitation)
    {
        if (_room != null) throw new InvalidOperationException("This game already joined a room.");
        _room = new(Invitation.Parse(invitation), Policy, Codec, Rule, (in state, tick, slot) => Guess(state, tick, slot),
            needsView: View != null);
    }

    public void Leave() => _room?.Dispose();

    protected override void OnReset()
    {
        // Online, only the authority can start over. A new page or window keeps showing its state.
        if (_room is { HasState: true }) return;
        _truth = Start(Seed);
        World = _confirmed = Seen(View, 0, 0);
        Slot = 0;
    }

    private T Seen(NetworkView<T>? view, int tick, int slot) => view == null ? _truth : view(_truth, tick, slot);

    protected override void OnCommand(PlayerCommand command)
    {
        var before = _confirmed;
        if (_room == null)
        {
            var view = View;
            Span<PlayerCommand> inputs = stackalloc PlayerCommand[Slots];
            inputs[0] = command;
            for (int i = 1; i < inputs.Length; i++) inputs[i] = Companion(Seen(view, Tick - 1, i), Tick, i);
            _truth = Rule(_truth, Tick, inputs);
            World = _confirmed = Seen(view, Tick, 0);
        }
        else
        {
            _room.Step(command);
            if (!_room.HasState) return;
            World = _room.State;
            _confirmed = _room.Confirmed;
            Slot = _room.Slot;
            // Hosts stop ticking a finished game. Free the slot at once instead of timing out.
            if (Finished(_confirmed)) _room.Dispose();
        }
        OnConfirmed(before, _confirmed);
    }
}
