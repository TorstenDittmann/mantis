using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

public enum GatePhase { Locked, Opening, Open }
public enum KeyStatus { OnFloor, Held, Consumed }

/// <summary>Everything that changes in the room.</summary>
public readonly record struct GateState(int X, int Y, KeyStatus Key, GatePhase Gate, int? OpensAt, bool Completed);

/// <summary>
/// Fetch the key, use it beside the gate and walk through once the gate is open. Change <see cref="OpeningTicks"/> and
/// the bundled replay arrives too early. docs/replay.md finds out why.
/// </summary>
public sealed class ProjectGame(int openingTicks) : Game
{
    /// <summary>From using the key until the way is clear.</summary>
    public const int OpeningTicks = 15;

    private GateState _room;
    private GateView? _view;
    private string? _reason;
    private int _reasonUntil;

    public ProjectGame() : this(OpeningTicks) { }

    public override string Title => "The Locked Gate";
    public override string ActionLabel => "Use gate";
    public override bool IsComplete => _room.Completed;
    public int Delay => openingTicks;
    public GateState Room => _room;
    /// <summary>Why the last action was refused, for a moment.</summary>
    public string? Feedback => Tick < _reasonUntil ? _reason : null;

    public override Replay<GameInput> Replay { get; } = new([
        new(30, GameInput.Use), new(60, GameInput.East), new(90, GameInput.South), new(120, GameInput.North), new(150, GameInput.Use),
        new(164, GameInput.East), new(165, GameInput.East), new(195, GameInput.East), new(225, GameInput.East)
    ]);

    protected override void OnReset()
    {
        var (x, y) = GateMap.Start;
        _room = new(x, y, KeyStatus.OnFloor, GatePhase.Locked, null, false);
        _reasonUntil = 0;
    }

    protected override void OnTick(GameInput input)
    {
        // A move on the opening tick must see the passage as clear.
        if (_room.Gate == GatePhase.Opening && Tick == _room.OpensAt)
        {
            _room = _room with { Gate = GatePhase.Open };
            Emit(new("gate-opened", "gate"));
        }

        switch (input)
        {
            case GameInput.None: break;
            case GameInput.North: Move(0, -1); break;
            case GameInput.East: Move(1, 0); break;
            case GameInput.South: Move(0, 1); break;
            case GameInput.West: Move(-1, 0); break;
            case GameInput.Use: UseGate(); break;
            default: throw new ArgumentOutOfRangeException(nameof(input));
        }
    }

    private void UseGate()
    {
        var (gx, gy) = GateMap.Gate;
        int distance = Math.Abs(gx - _room.X) + Math.Abs(gy - _room.Y);
        string? reason = _room.Gate switch
        {
            _ when distance != 1 => "not-adjacent",
            GatePhase.Open => "open",
            GatePhase.Opening => "opening",
            _ when _room.Key != KeyStatus.Held => "missing-key",
            _ => null
        };
        if (reason != null)
        {
            Refuse("use-rejected", "gate", reason);
            return;
        }

        _room = _room with { Key = KeyStatus.Consumed, Gate = GatePhase.Opening, OpensAt = Tick + openingTicks };
        _reasonUntil = 0;
        Emit(new("key-consumed", "key"));
        Emit(new("gate-opening", "gate"));
    }

    private void Move(int dx, int dy)
    {
        int x = _room.X + dx, y = _room.Y + dy;
        char tile = GateMap.TileAt(x, y);
        if (tile == '#')
        {
            Refuse("move-blocked", "wall", "solid");
            return;
        }
        if (tile == 'G' && _room.Gate != GatePhase.Open)
        {
            Refuse("move-blocked", "gate", _room.Gate == GatePhase.Locked ? "locked" : "opening");
            return;
        }

        _room = _room with { X = x, Y = y };
        _reasonUntil = 0;
        Emit(new("moved", "player"));
        if (tile == 'K' && _room.Key == KeyStatus.OnFloor)
        {
            _room = _room with { Key = KeyStatus.Held };
            Emit(new("key-collected", "key"));
        }
        else if (tile == 'E')
        {
            _room = _room with { Completed = true };
            Emit(new("completed", "exit"));
        }
    }

    private void Refuse(string kind, string id, string reason)
    {
        Emit(new(kind, id, reason));
        _reason = reason;
        _reasonUntil = Tick + 24;
    }

    public override JsonObject State => new()
    {
        ["player"] = new JsonObject { ["x"] = _room.X, ["y"] = _room.Y },
        ["key"] = new JsonObject { ["status"] = Name(_room.Key) },
        ["gate"] = new JsonObject { ["phase"] = Name(_room.Gate), ["opensAt"] = _room.OpensAt },
        ["exit"] = new JsonObject { ["reached"] = _room.Completed }
    };

    private static string Name<T>(T value) where T : struct, Enum => JsonNamingPolicy.KebabCaseLower.ConvertName(value.ToString());

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_view ??= new()).Draw(this, TickAt(blend), is3D, aspect, yaw);
}
