using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

internal enum Phase { Play, Walk, Over }

/// <summary>Something to cut in half. Only the first cut counts.</summary>
internal sealed class Target(int source, string name, Course course, int born)
{
    public readonly int Source = source, Born = born;
    public readonly string Name = name;
    public readonly Course Course = course;
    public bool Judged, Missed;
    /// <summary>The share of the smaller side, from 0 to .5.</summary>
    public float Share;
}

/// <summary>What the presentation needs of a cut or a break.</summary>
internal readonly record struct Slash(int Tick, double Time, Vector3 Point, Vector3 Normal, int Source, bool Fruit, bool Broke, float Size);
/// <summary>A result that floats up from where it happened.</summary>
internal readonly record struct Note(int Tick, Vector3 Point, float Share, int Points, int Chain);

/// <summary>
/// One blade against fruit in the air, statues and a stone gate. Everything wants to be cut exactly in half, and the
/// volumes of the pieces decide.
/// </summary>
public sealed partial class ProjectGame : CommandGame, IProfileGame
{
    private const PlayerButtons Swing = PlayerButtons.Fire | PlayerButtons.Jump;
    private const int WalkTicks = 130, Room = 240, Curtain = 240, Whole = 1, Slices = 2;
    /// <summary>A share this close to a half is perfect.</summary>
    internal const float Perfect = .485f;
    // The blade follows the hand in steps. A shorter step has no clear direction yet.
    private const float Edge = .03f, ReachX = .78f, ReachY = .42f;

    private readonly GameClock _clock = new();
    private RigidWorld _world = null!;
    private Breakables _solids = null!;
    private Blade _blade = null!;
    private SeededRandom _dice = null!;
    private readonly List<Target> _targets = [];
    private readonly Dictionary<int, int> _ages = [];
    private readonly List<Slash> _slashes = [];
    private readonly List<Note> _notes = [];
    private Phase _phase;
    private int _course, _steps, _tossed, _chain, _score, _best, _perfects, _overAt, _quiet;
    private bool _swinging, _record;
    private Vector2 _aim, _edge;

    public override string Title => "Halves";
    public GameProfile Profile { get; } = new("mantis-halves", version: 1);
    public override bool SupportsViewSwitch => false;
    public override string ActionLabel => "Cut";
    // A complete game stops, so only a run without a player completes. A player may try again.
    public override bool IsComplete => !Profile.Enabled && _phase == Phase.Over && Tick >= _overAt + Curtain;
    public override bool Succeeded => IsComplete;

    internal GameClock Clock => _clock;
    internal Breakables Solids => _solids;
    internal IReadOnlyList<Target> Targets => _targets;
    internal IReadOnlyList<Slash> Slashes => _slashes;
    internal IReadOnlyList<Note> Notes => _notes;
    internal Course Here => Yard.Courses[_course];
    internal Phase Now => _phase;
    internal int CourseIndex => _course;
    internal int Score => _score;
    internal int Best => _best;
    internal int Perfects => _perfects;
    internal bool Record => _record;
    internal int Since => Tick - _overAt;
    internal Vector2 AimPoint => _aim;
    internal bool Swinging => _swinging;
    /// <summary>Ticks left for the statues and the gate, or -1 while fruit flies.</summary>
    internal int Left => _phase != Phase.Play || Here.Time == 0 ? -1 : Math.Max(0, Here.Time - _steps);
    internal int StepsHere => _steps;
    /// <summary>Counts runs, so the presentation knows when its pieces belong to an older one.</summary>
    internal int Run { get; private set; }
    /// <summary>The mean over everything there was to cut: 100 is a perfect half every time.</summary>
    internal int Evenness => _targets.Count == 0 ? 0 : (int)MathF.Round(_targets.Sum(t => t.Share) * 200 / Math.Max(Yard.Count, _targets.Count));

    protected override void OnReset()
    {
        _best = Math.Max(0, (int?)Profile.Current?.Data["best"] ?? 0);
        Begin();
    }

    private void Begin()
    {
        _clock.Reset();
        _world = new(new(0, -7, 0));
        _world.SetLayersMeet(Whole, Slices, false);
        _solids = new(_world, 230) { Defaults = new() { Smallest = 2.5e-4f } };
        _blade = new(_solids) { Push = .75f };
        _dice = new(Seed, 3);
        _targets.Clear();
        _ages.Clear();
        _slashes.Clear();
        _notes.Clear();
        (_phase, _course, _steps, _tossed, _chain, _score, _perfects, _overAt, _quiet) = (Phase.Play, 0, 0, 0, 0, 0, 0, 0, 0);
        (_swinging, _record, _aim, _edge) = (false, false, default, default);
        Yard.Build(_world);
        foreach (var (name, parts, at, course) in Yard.Stones)
        {
            // Polished stone slides on its cut. A long fall breaks it.
            int source = _solids.Add(name is "beam" or "gable" ? RigidMotion.Dynamic : RigidMotion.Static, [.. parts.Select(p => p.Shape)], at,
                settings: new() { Toughness = 11, Shards = 5, Smallest = 4e-3f, Friction = .32f, Anchors = [new(0, .05f, 0)] });
            if (name is not ("beam" or "gable")) _targets.Add(new(source, name, Yard.Courses[course], 0));
        }
        // The beams rest on their pillars from the start.
        foreach (var piece in _solids.Pieces)
            if (_world[piece.Body].Motion == RigidMotion.Dynamic) _world.Sleep(piece.Body);
        Run++;
        ResetView();
    }

    protected override void OnCommand(PlayerCommand input)
    {
        _clock.Advance();
        Audio.Speed = _clock.SoundSpeed;
        if ((input.Pressed & PlayerButtons.Reload) != 0 || _phase == Phase.Over && Since > 60 && (input.Pressed & Swing) != 0)
        {
            Begin();
            Emit(new("started", "run"));
            TickView();
            return;
        }
        _aimBefore = _aim;
        double x = (input.AbsoluteLook ? 0 : _aim.X) + input.LookX + input.MoveX * .016, y = (input.AbsoluteLook ? 0 : _aim.Y) + input.LookY + input.MoveY * .016;
        _aim = new((float)Math.Clamp(x, -ReachX, ReachX), (float)Math.Clamp(y, -ReachY, ReachY));
        Cut(input);
        for (int i = 0; i < _clock.Ticks; i++) Step();
        TickView();
    }

    /// <summary>The edge lies along the line of sight. Holding the button draws it through the scene.</summary>
    private void Cut(PlayerCommand input)
    {
        bool held = (input.Held & Swing) != 0 && _phase == Phase.Play;
        if (held && !_swinging)
        {
            _swinging = true;
            _trail.Clear();
            _chain = 0;
            _edge = _aim;
            Sweep(false);
            Emit(new("swing", "blade"));
        }
        else if (_swinging)
        {
            float dx = _aim.X - _edge.X, dy = _aim.Y - _edge.Y;
            if (dx * dx + dy * dy >= Edge * Edge) Sweep(true);
            if (held) return;
            _blade.Lift();
            _swinging = false;
        }
    }

    private void Sweep(bool cuts)
    {
        var course = Here;
        Vector3 before = course.Ray(_edge), now = course.Ray(_aim);
        _edge = _aim;
        var made = _blade.Sweep(course.Eye + now * course.Near, course.Eye + now * course.Far);
        if (!cuts || made.Count == 0) return;
        _quiet = 0;
        var normal = Shapes.Unit(Shapes.Cross(before, now));
        bool stone = false, perfect = false;
        foreach (var group in made.Select(id => _solids[id]).GroupBy(p => p.Source))
        {
            var target = _targets.Find(t => t.Source == group.Key);
            bool fruit = target?.Course.Time == 0;
            stone |= !fruit;
            // The volumes on either side of the blade.
            float one = 0, other = 0, size = 0;
            var middle = Vector3.Zero;
            foreach (var piece in group)
            {
                _ages[piece.Id] = 0;
                var center = _world[piece.Body].CenterOfMass;
                if (Shapes.Dot(center - course.Eye, normal) > 0) one += piece.Volume;
                else other += piece.Volume;
                middle += center * piece.Volume;
                size += piece.Volume;
            }
            middle /= size;
            // Turn the fresh faces toward the camera. Whole fruit flies up through the slices of others.
            foreach (var piece in group)
            {
                var body = _world[piece.Body];
                if (fruit) _world.SetLayer(piece.Body, Slices);
                if (body.Motion != RigidMotion.Dynamic) continue;
                float turn = (Shapes.Dot(body.CenterOfMass - course.Eye, normal) > 0 ? 1 : -1) * (fruit ? 3.6f : .5f);
                _world.SetVelocity(piece.Body, body.Velocity, body.AngularVelocity * .4f + Shapes.Cross(normal, course.Ahead) * turn);
            }
            _slashes.Add(new(Tick, _clock.Time, middle, normal, group.Key, fruit, false, size));
            Emit(new("cut", fruit ? "fruit" : "stone", target?.Name ?? "gate"));
            if (target is null || target.Judged || target.Missed) continue;
            target.Judged = true;
            target.Share = MathF.Min(one, other) / size;
            int points = Points(target.Share) + 25 * _chain++;
            _score += points;
            _notes.Add(new(Tick, middle, target.Share, points, _chain));
            Emit(new("halved", target.Name, target.Share >= Perfect ? "perfect" : null));
            if (target.Share < Perfect) continue;
            _perfects++;
            perfect = true;
        }
        _clock.HitStop(stone ? 4 : 2, .05f);
        if (perfect) _clock.SlowMotion(.3f, hold: 16, enter: 2, leave: 16);
        Struck(stone, now - before);
    }

    /// <summary>100 for a perfect half, and less the more the sides differ.</summary>
    internal static int Points(float share) => share >= Perfect ? 100 : (int)(400 * share * share);

    private void Step()
    {
        _steps++;
        var course = Here;
        if (_phase == Phase.Play && course.Time == 0)
            while (_tossed < Yard.Tosses.Length && Yard.Tosses[_tossed].Step <= _steps) Toss(Yard.Tosses[_tossed++]);
        _world.Step();
        _solids.Step();
        foreach (var e in _solids.Events)
        {
            if (_solids.Contains(e.Piece)) _ages.TryAdd(e.Piece, 0);
            if (e.Kind != BreakableEventKind.Broke) continue;
            // One break makes several events, one for each shard.
            if (_slashes.Count > 0 && _slashes[^1] is { Broke: true } last && last.Tick == Tick && last.Source == e.Source) continue;
            _slashes.Add(new(Tick, _clock.Time, e.Point, e.Normal, e.Source, false, true, .05f));
            Emit(new("broke", $"stone-{e.Source}"));
        }
        foreach (var piece in _solids.Pieces) _ages[piece.Id] = _ages.GetValueOrDefault(piece.Id) + 1;
        Tidy();
        Judge(course);
    }

    private void Toss(Toss toss)
    {
        var fruit = Yard.Fruits[toss.Fruit];
        float side = _dice.Range(-.12f, .12f);
        int source = _solids.Add(RigidMotion.Dynamic, [fruit.Shape], new(toss.X, .35f, side), settings: new() { Friction = .5f, Smallest = 2.5e-4f, Restitution = .1f, Layer = Whole });
        _world.SetVelocity(_solids[source].Body, new(toss.Aside, toss.Up, 0), new(_dice.Range(-2, 2), _dice.Range(-2, 2), _dice.Range(-2, 2)));
        _targets.Add(new(source, fruit.Name, Yard.Courses[0], _steps));
        Emit(new("tossed", fruit.Name));
    }

    /// <summary>Slices of fruit sink away after a while. What fell out of the world goes too.</summary>
    private void Tidy()
    {
        foreach (var piece in _solids.Pieces.ToArray())
        {
            int age = _ages[piece.Id];
            bool fruit = piece.Source >= Yard.Stones.Length;
            if (fruit && age >= FruitLife + SinkTicks || _world[piece.Body].Position.Y < -5)
            {
                _solids.Remove(piece.Id);
                _ages.Remove(piece.Id);
            }
        }
    }

    private void Judge(Course course)
    {
        if (_phase == Phase.Over) return;
        if (_phase == Phase.Walk)
        {
            if (_steps < WalkTicks) return;
            (_phase, _steps, _quiet) = (Phase.Play, 0, 0);
            Emit(new("arrived", course.Name));
            return;
        }
        bool open = course.Time == 0 && _tossed < Yard.Tosses.Length;
        foreach (var target in _targets)
        {
            if (target.Course != course || target.Judged || target.Missed) continue;
            bool lost = course.Time > 0 ? _steps >= course.Time
                : _steps - target.Born > 30 && _world[_solids[target.Source].Body] is { Position.Y: < .6f, Velocity.Y: < 0 };
            if (!lost)
            {
                open = true;
                continue;
            }
            target.Missed = true;
            Emit(new("missed", target.Name));
        }
        // A little time to look at the damage.
        if (open || ++_quiet < Room) return;
        if (_swinging)
        {
            _blade.Lift();
            _swinging = false;
        }
        if (_course + 1 < Yard.Courses.Length)
        {
            _course++;
            (_phase, _steps) = (Phase.Walk, 0);
            _aim = default;
            Emit(new("walked", Here.Name));
            return;
        }
        (_phase, _overAt) = (Phase.Over, Tick);
        _record = _score > _best;
        Emit(new("finished", "run", _record ? "record" : null));
        if (!_record) return;
        _best = _score;
        Keep();
    }

    private void Keep()
    {
        if (!Profile.Enabled) return;
        try
        {
            Profile.Save(new() { ["best"] = _best });
        }
        catch (Exception)
        {
            // Each host throws its own error: a full browser store raises a JSException, a disk an IOException.
            // The score then lasts for this session only. Losing it must not stop the game.
            Emit(new("rejected", "profile", "not-saved"));
        }
    }

    private static double Q(double n) => Math.Round(n, 3);

    // The digest covers every shape, pose and velocity, so a comparison finds the first tick at which any piece differs.
    public override JsonObject State => new()
    {
        ["course"] = new JsonObject { ["name"] = Here.Name, ["phase"] = _phase.ToString().ToLowerInvariant(), ["step"] = _steps, ["tossed"] = _tossed },
        ["blade"] = new JsonObject { ["x"] = Q(_aim.X), ["y"] = Q(_aim.Y), ["cutting"] = _swinging },
        ["result"] = new JsonObject
        {
            ["score"] = _score, ["best"] = _best, ["perfect"] = _perfects, ["halved"] = _targets.Count(t => t.Judged), ["missed"] = _targets.Count(t => t.Missed),
            ["evenness"] = Evenness, ["last"] = _notes.Count > 0 ? Q(_notes[^1].Share) : null
        },
        ["flying"] = new JsonObject(_targets.Where(t => t is { Judged: false, Missed: false } && t.Course == Here && _solids.Contains(t.Source)).Select(t =>
        {
            var seen = Here.Seen(_world[_solids[t.Source].Body].CenterOfMass);
            return KeyValuePair.Create(t.Name + "-" + t.Source, (JsonNode?)new JsonArray(Q(seen.X), Q(seen.Y)));
        })),
        ["pieces"] = new JsonObject { ["count"] = _solids.Pieces.Count, ["digest"] = _solids.Digest().ToString("x16") }
    };
}
