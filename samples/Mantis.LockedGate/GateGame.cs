using Mantis.Core;

namespace Mantis.LockedGate;

public enum GateInput { None, North, East, South, West, Use }
public enum GatePhase { Locked, Opening, Open }
public enum KeyStatus { OnFloor, Held, Consumed }

public readonly record struct GateState(
    int X, int Y, KeyStatus Key, GatePhase Gate, int? OpensAt, bool Completed);

public readonly record struct GateEvent(string Kind, string ObjectId, string? Reason = null);

public sealed class GateGame : Simulation<GateInput, GateState, GateEvent>
{
    public const int DefaultDelay = 15;

    private GateState _state;

    // A scheduled change, a move and a tile interaction can share a tick.
    public GateGame(int delay = DefaultDelay) : base(eventCapacity: 3)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(delay, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(delay, 1_000_000);
        Delay = delay;
        Reset();
    }

    public int Delay { get; }
    public override GateState State => _state;
    public override bool IsComplete => _state.Completed;

    protected override void OnReset()
    {
        var (x, y) = GateMap.Start;
        _state = new GateState(x, y, KeyStatus.OnFloor, GatePhase.Locked, null, false);
    }

    protected override void OnTick(GateInput input)
    {
        // A move on the opening tick must see the passage as clear.
        if (_state.Gate == GatePhase.Opening && Tick == _state.OpensAt)
        {
            _state = _state with { Gate = GatePhase.Open };
            Emit(new GateEvent("gate-opened", "gate"));
        }

        switch (input)
        {
            case GateInput.None: break;
            case GateInput.North: Move(0, -1); break;
            case GateInput.East: Move(1, 0); break;
            case GateInput.South: Move(0, 1); break;
            case GateInput.West: Move(-1, 0); break;
            case GateInput.Use: UseGate(); break;
            default: throw new ArgumentOutOfRangeException(nameof(input));
        }
    }

    private void UseGate()
    {
        var (gx, gy) = GateMap.Gate;
        int distance = Math.Abs(gx - _state.X) + Math.Abs(gy - _state.Y);
        string? reason = _state.Gate switch
        {
            _ when distance != 1 => "not-adjacent",
            GatePhase.Open => "open",
            GatePhase.Opening => "opening",
            _ when _state.Key != KeyStatus.Held => "missing-key",
            _ => null
        };

        if (reason is not null)
        {
            Emit(new GateEvent("use-rejected", "gate", reason));
            return;
        }

        _state = _state with
        {
            Key = KeyStatus.Consumed,
            Gate = GatePhase.Opening,
            OpensAt = checked(Tick + Delay)
        };
        Emit(new GateEvent("key-consumed", "key"));
        Emit(new GateEvent("gate-opening", "gate"));
    }

    private void Move(int dx, int dy)
    {
        int x = _state.X + dx;
        int y = _state.Y + dy;
        char tile = GateMap.TileAt(x, y);
        if (tile == '#')
        {
            Emit(new GateEvent("move-blocked", "wall", "solid"));
            return;
        }
        if (tile == 'G' && _state.Gate != GatePhase.Open)
        {
            Emit(new GateEvent("move-blocked", "gate", _state.Gate == GatePhase.Locked ? "locked" : "opening"));
            return;
        }

        _state = _state with { X = x, Y = y };
        Emit(new GateEvent("moved", "player"));
        if (tile == 'K' && _state.Key == KeyStatus.OnFloor)
        {
            _state = _state with { Key = KeyStatus.Held };
            Emit(new GateEvent("key-collected", "key"));
        }
        else if (tile == 'E')
        {
            _state = _state with { Completed = true };
            Emit(new GateEvent("completed", "exit"));
        }
    }
}
