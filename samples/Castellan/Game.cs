using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Someone on their feet: where they stand, where they look and how far they have walked.</summary>
public readonly record struct Stance(Vector3 Position, Vector3 Facing, float Speed, float Walked)
{
    public Stance Move(Vector3 to)
    {
        var step = (to - Position) with { Y = 0 };
        float length = step.Length();
        var facing = length > .004f ? Vector3.Normalize(Vector3.Lerp(Facing, step / length, .16f) + new Vector3(1e-4f, 0, 0)) : Facing;
        return new(to, facing, float.Lerp(Speed, length * 60, .2f), Walked + length);
    }

    public static Stance Lerp(in Stance a, in Stance b, float t) => new(Vector3.Lerp(a.Position, b.Position, t),
        Vector3.Normalize(Vector3.Lerp(a.Facing, b.Facing, t)), float.Lerp(a.Speed, b.Speed, t), float.Lerp(a.Walked, b.Walked, t));
}

/// <summary>The camera, looking at a point from a distance.</summary>
public readonly record struct Shot(Vector3 Focus, float Yaw, float Pitch, float Distance)
{
    public static Shot Lerp(in Shot a, in Shot b, float t) => new(Vector3.Lerp(a.Focus, b.Focus, t), float.Lerp(a.Yaw, b.Yaw, t), float.Lerp(a.Pitch, b.Pitch, t), float.Lerp(a.Distance, b.Distance, t));
    public CameraPose Pose => new(Focus + new Vector3(Sin(Yaw) * Cos(Pitch), Sin(Pitch), Cos(Yaw) * Cos(Pitch)) * Distance, Focus, .75f);
}

/// <summary>
/// A new castle for every seed. A knight walks through its village and its gate, finds the keys in the keep and takes
/// the crown. They know the way, because the navigation mesh does, until the player takes over.
/// </summary>
public sealed class ProjectGame : CommandGame, IProfileGame
{
    public const int Rise = 200, Fall = 50, Villagers = 22;
    private const float Pace = 5.2f;

    private Castle _castle = null!;
    private NavCrowd _crowd = null!;
    private SeededRandom _random = null!;
    private int _number, _knight, _born, _leaving, _byHand, _crowned, _crowns, _openings;
    private bool[] _held = [];
    private int[] _opened = [];
    private Stance[] _before = [], _now = [];
    private Shot _shotBefore, _shot;
    private float _cutBefore, _cut;

    public override string Title => "Castellan";
    public override bool SupportsViewSwitch => false;
    public override string BindingId => "mantis.castellan";
    public override string ActionLabel => "New castle";
    public GameProfile Profile { get; } = new("mantis-castellan", version: 1);
    // A complete game stops. With a player there is always another castle.
    public override bool IsComplete => !Profile.Enabled && _crowns > 0 && _crowned > 0 && Tick >= _crowned + 170;

    /// <summary>Look at two castles, then let the knight take the crown of the third.</summary>
    public override Replay<PlayerCommand> CommandReplay { get; } = new([
        new(270, new(Pressed: PlayerButtons.Jump)), new(560, new(Pressed: PlayerButtons.Jump)), new(9000, new())]);

    public Castle Castle => _castle;
    public IReadOnlyList<bool> Held => _held;
    /// <summary>Ticks since the castle began to rise.</summary>
    public int Age => Tick - _born;
    /// <summary>1 while the castle stands, down to 0 as it sinks for the next one.</summary>
    public float Standing(float blend) => _leaving == 0 ? 1 : Math.Clamp((_leaving - blend) / Fall, 0, 1);
    public bool ByHand => _byHand > 0;
    public int CrownedAt => _crowned;
    public int Crowns => _crowns;
    /// <summary>When a door opened, or 0.</summary>
    public int OpenedAt(int door) => _opened[door];
    public Stance Knight(float blend) => Stance.Lerp(_before[0], _now[0], blend);
    public Stance Villager(int i, float blend) => Stance.Lerp(_before[i + 1], _now[i + 1], blend);
    public Shot Shot(float blend) => MantisProject.Shot.Lerp(_shotBefore, _shot, blend);
    /// <summary>The keep is drawn up to this height, so that one can see the knight inside.</summary>
    public float Cut(float blend) => float.Lerp(_cutBefore, _cut, blend);
    /// <summary>The key that comes next, or the number of keys when the crown is next.</summary>
    public int Next => Array.IndexOf(_held, false) is >= 0 and var i ? i : _held.Length;
    public Vector3 Goal => Next < _held.Length ? _castle.Keys[Next] : _castle.Crown;

    protected override void OnReset()
    {
        (_number, _crowns, _openings) = (0, 0, 0);
        _shot = new(new(0, 0, -10), .5f, .62f, 128);
        Raise();
        _shotBefore = _shot;
    }

    private void Raise()
    {
        _castle?.Dispose();
        _castle = new(Seed + _number);
        _random = new(_castle.Seed, 5);
        _held = new bool[_castle.Keys.Count];
        _opened = new int[_castle.Locks.Length];
        (_born, _leaving, _byHand, _crowned) = (Tick, 0, 0, 0);
        _cut = _cutBefore = 40;

        _crowd = new(_castle.Mesh) { LookInterval = 3 };
        _knight = _crowd.Add(_castle.Start, Pace, .4f);
        _now = new Stance[Villagers + 1];
        _now[0] = new(_castle.Start, -Vector3.UnitZ, 0, 0);
        for (int i = 1; i <= Villagers; i++)
        {
            int id = _crowd.Add(Errand(), 1.1f + .5f * _random.Value());
            _crowd.SetGoal(id, Errand());
            _now[i] = new(_crowd[id].Position, Vector3.UnitZ, 0, i);
        }
        _before = [.. _now];
        Emit(new("raised", _castle.Name));
    }

    private Vector3 Errand() => _castle.Errands[_random.Next(_castle.Errands.Count)];

    protected override void OnCommand(PlayerCommand input)
    {
        (_shotBefore, _cutBefore) = (_shot, _cut);
        if (_leaving > 0 && --_leaving == 0)
        {
            _number++;
            Raise();
        }
        else if (_leaving == 0 && Age > 60 && (input.Pressed & (PlayerButtons.Jump | PlayerButtons.Use | PlayerButtons.Interact)) != 0) Leave();
        if (_crowned > 0 && _leaving == 0 && Tick >= _crowned + 300) Leave();

        (_before, _now) = (_now, _before);
        bool walking = Age > Rise && _leaving == 0;
        Walk(input, walking);
        _crowd.Step();
        for (int i = 0; i <= Villagers; i++)
        {
            _now[i] = _before[i].Move(_crowd[i].Position);
            if (i > 0 && _crowd[i].Arrived) _crowd.SetGoal(i, Errand());
        }
        if (walking) Find();
        Film(input);
    }

    private void Leave()
    {
        _leaving = Fall;
        Emit(new("left", _castle.Name));
    }

    private void Walk(PlayerCommand input, bool walking)
    {
        var wish = new Vector2((float)input.MoveX, -(float)input.MoveY);
        if (wish.LengthSquared() > 1) wish = Vector2.Normalize(wish);
        if (wish.LengthSquared() > .02f) _byHand = 420;
        else if (_byHand > 0) _byHand--;
        if (!walking || _crowned > 0) _crowd.ClearGoal(_knight);
        else if (_byHand == 0) _crowd.SetGoal(_knight, Goal);
        else
        {
            // Up on the stick is away from the camera.
            float sin = Sin(_shot.Yaw), cos = Cos(_shot.Yaw);
            wish = new(wish.X * cos + wish.Y * sin, wish.Y * cos - wish.X * sin);
            var to = _castle.Mesh.Slide(_crowd[_knight].Position, wish * (Pace / 60));
            _crowd.Place(_knight, to);
            _crowd.ClearGoal(_knight);
        }
    }

    // Take what lies here, and open the doors of a key at once: from now on the way leads through them.
    private void Find()
    {
        var at = _now[0].Position;
        for (int key = 0; key < _held.Length; key++)
        {
            if (_held[key] || !Near(_castle.Keys[key])) continue;
            _held[key] = true;
            Emit(new("found", $"key-{key}"));
            for (int i = 0; i < _castle.Locks.Length; i++)
                if (_castle.Keep.Doors[i].Lock == key) _castle.Mesh.RemoveObstacle(_castle.Locks[i]);
        }
        for (int i = 0; i < _opened.Length; i++)
        {
            int key = _castle.Keep.Doors[i].Lock;
            if (_opened[i] > 0 || key < 0 || !_held[key] || Vector3.Distance(at + new Vector3(0, 1, 0), _castle.KeepShell.Doors[i].Center) > 2.6f) continue;
            _opened[i] = Tick;
            _openings++;
            Emit(new("opened", $"door-{i}"));
        }
        if (_crowned > 0 || !_held.All(h => h) || !Near(_castle.Crown)) return;
        _crowned = Tick;
        _crowns++;
        Emit(new("crowned", _castle.Name));

        bool Near(Vector3 thing) => Vector3.DistanceSquared(at, thing) < .8f;
    }

    private void Film(PlayerCommand input)
    {
        var knight = _now[0].Position;
        bool inside = _castle.Inside(knight) != null;
        bool wide = Age < Rise + 10 || _leaving > 0;
        float ease = wide ? .035f : .03f;
        Shot to = wide ? new(new(0, 0, -12), _shot.Yaw + .02f, .6f, 122)
            : _crowned > 0 ? new(knight + new Vector3(0, 1, 0), _shot.Yaw + .35f, .8f, 11)
            : inside ? new(knight + new Vector3(0, .6f, 0), Settle(), 1.02f, 19)
            : new(knight + new Vector3(0, 1, -2), Settle(), 1.02f, 29);
        _shot = MantisProject.Shot.Lerp(_shot, to, ease);
        if (!wide) _shot = _shot with { Focus = Vector3.Lerp(_shot.Focus, to.Focus, .05f) };
        _shot = _shot with { Yaw = _shot.Yaw - (float)Math.Clamp(input.LookX, -.2, .2) };

        // The keep opens above the head of the knight, floor by floor.
        float cut = inside && _leaving == 0 ? knight.Y + 1.45f : _castle.KeepShape.Origin.Y + _castle.Keep.Floors * _castle.KeepShape.FloorHeight + 2;
        _cut = _cut > 39 && !inside ? _cut : float.Lerp(_cut, cut, .07f);

        // Come back to a view over the south wall, from the nearest turn.
        float Settle() => ByHand || input.LookX != 0 ? _shot.Yaw : .32f + Tau * Round((_shot.Yaw - .32f) / Tau);
    }

    private static float Q(float v) => Round(v, 3);

    public override JsonObject State => new()
    {
        ["castle"] = new JsonObject
        {
            ["name"] = _castle.Name, ["seed"] = _castle.Seed, ["rooms"] = _castle.Keep.Rooms.Count(), ["floors"] = _castle.Keep.Floors,
            ["towers"] = _castle.Walls.Pieces.Count(p => p.Piece.Name is "turret" or "corner" or "notch"), ["houses"] = _castle.Village.Lots.Count(l => l.Building != null),
        },
        ["knight"] = new JsonObject
        {
            ["x"] = Q(_now[0].Position.X), ["y"] = Q(_now[0].Position.Y), ["z"] = Q(_now[0].Position.Z), ["walked"] = Q(_now[0].Walked),
            ["place"] = _castle.Inside(_now[0].Position)?.ToString() ?? "outdoors", ["byHand"] = ByHand,
        },
        ["quest"] = new JsonObject { ["keys"] = _held.Count(h => h), ["of"] = _held.Length, ["doors"] = _openings, ["crowns"] = _crowns },
        ["village"] = new JsonObject { ["walked"] = Q(_now.Skip(1).Select((p, i) => p.Walked - i - 1).Sum()) },
    };

    // ---- Sound, made from sweeps and notes.

    private static readonly SoundClip Rumble = SoundClip.Sweep(2600, 70, 38, .8f, .45f), Sink = SoundClip.Sweep(800, 60, 30, .8f, .4f), Chime = SoundClip.Notes(110, 659, 880, 1319),
        Creak = SoundClip.Sweep(420, 260, 140, .55f, .25f), Fanfare = SoundClip.Notes(180, 392, 523, 659, 784, 1047);

    public override AudioListener Listener => new(_now[0].Position + new Vector3(0, 6, 6), new(Cos(_shot.Yaw), 0, -Sin(_shot.Yaw)));
    public override SpatialSound? SpatialSoundFor(GameEvent item)
    {
        var at = _now[0].Position;
        (SoundClip Clip, float Volume)? sound = item.Kind switch
        {
            "raised" => (Rumble, .8f), "left" => (Sink, .7f), "found" => (Chime, .7f), "opened" => (Creak, .7f), "crowned" => (Fanfare, .85f), _ => null
        };
        return sound is var (clip, volume) ? new(clip, at, volume, ReferenceDistance: 12, MaxDistance: 80) : null;
    }

    private View? _view;
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_view ??= new()).Draw(this, blend, aspect);
}
