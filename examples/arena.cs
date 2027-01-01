// A small game with the parts that most games need: shots, health, monsters in waves, items, a locked door, points and a new try after death.
// Each part is a few lines of plain game code. The recipes guide explains them one by one.
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static Mantis.Game.PlayerButtons;

namespace MantisProject;

public sealed class ProjectGame : CommandGame, IProfileGame
{
    private const int MaxHealth = 5, SafeTicks = 45, ShotPause = 12, LastWave = 3;
    private static readonly CapsuleSettings Person = new() { Radius = .4f, Height = 1.6f };
    private static readonly Vector3 Start = new(0, 0, 6);

    private enum Phase { Playing, Dead, Won }
    private sealed class Monster(int id, CharacterCapsule body) { public int Id = id, Health = 2; public CharacterCapsule Body = body; public Vector3 Before = body.Feet; }
    private sealed record Item(string Kind, Vector3 At);
    private record struct Shot(Vector3 Before, Vector3 At, Vector3 Way, int Left);

    private RigidWorld _world = null!;
    private SeededRandom _random = null!;
    private CharacterCapsule _hero = null!;
    private Vector3 _before, _facing;
    private int _health, _safe, _wait, _score, _best, _wave, _nextId, _door;
    private Phase _phase;
    private int _phaseTicks;
    private readonly List<Monster> _monsters = [];
    private readonly List<Shot> _shots = [];
    private readonly List<Item> _items = [];
    private readonly SortedDictionary<string, int> _bag = new(StringComparer.Ordinal);

    public override string Title => "Arena";
    // The line and the marker in the picture come from here, and the players of a playtest know nothing else.
    public override PlayerGoal? CurrentGoal => _phase switch
    {
        Phase.Won => null,
        Phase.Dead => new("Jump to try again", Press: Jump),
        _ when _door < 0 => new("Leave through the door", DoorAt with { Y = 0, Z = DoorAt.Z - 2 }, Reach: .5f),
        _ when _bag.ContainsKey("key") => new("Open the door", DoorAt with { Y = 0 }, Interact, 1.8f),
        _ when _items.Find(i => i.Kind == "key") is { } key => new("Take the key", key.At, Reach: .5f),
        _ when _monsters.MinBy(m => Vector3.DistanceSquared(m.Body.Feet, _hero.Feet)) is { } near =>
            new($"Shoot them, wave {_wave} of {LastWave}: {_monsters.Count} left", near.Body.Feet, Fire, 6),
        _ => null
    };
    public override string ActionLabel => "Shoot";
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => _phase == Phase.Won && _phaseTicks == 60;
    public GameProfile Profile { get; } = new("example-arena", version: 1);

    // The first life ends early. The second one clears the waves, drinks, opens the door and leaves.
    public override Replay<PlayerCommand> CommandReplay { get; } = Route(
        (501, default), (2, new(Pressed: Jump)), (60, new(MoveY: 1, Held: Fire)), (24, new(MoveX: -1, MoveY: 1, Held: Fire)), (10, new(MoveY: 1, Held: Fire)), (72, new(MoveY: -1)),
        (35, new(MoveY: 1, Held: Fire)), (72, new(MoveY: -1)), (10, new(MoveY: 1, Held: Fire)), (60, new(MoveX: -1, MoveY: 1)), (15, new(MoveX: -1)),
        (6, new(MoveY: 1, Held: Fire, Pressed: Use)), (45, new(MoveY: 1, Held: Fire)), (72, new(MoveY: -1)), (30, new(MoveY: 1, Held: Fire)), (48, new(MoveY: -1)),
        (20, new(MoveY: 1, Held: Fire)), (24, new(MoveX: 1, MoveY: 1)), (72, new(MoveX: 1)), (45, new(MoveX: -1, MoveY: 1)), (48, new(MoveX: 1, MoveY: 1)),
        (5, new(MoveX: -1, MoveY: -1, Held: Fire)), (30, new(MoveX: -1)), (48, new(MoveY: 1)), (30, new(MoveX: -1, MoveY: -1)), (5, new(MoveY: -1, Held: Fire)), (48, new(MoveX: -1, MoveY: 1)),
        (15, new(MoveX: -1, MoveY: -1)), (15, new(MoveY: -1)), (5, new(MoveX: 1, MoveY: -1, Held: Fire)), (5, new(MoveX: 1, Held: Fire)), (24, new(MoveX: -1)), (24, new(MoveX: -1, MoveY: -1)),
        (5, new(MoveX: 1, Held: Fire)), (20, new(MoveX: 1, MoveY: 1, Held: Fire)), (48, new(MoveY: -1)), (20, new(MoveY: 1, Held: Fire)), (24, new(MoveY: -1)), (10, new(MoveY: 1, Held: Fire)),
        (30, new(MoveY: 1)), (15, new(MoveX: 1, MoveY: 1)), (6, new(MoveY: 1, Held: Fire, Pressed: Use)), (28, new(MoveY: 1, Held: Fire)), (72, new(MoveY: -1)),
        (35, new(MoveY: 1, Held: Fire)), (72, new(MoveY: -1)), (20, new(MoveY: 1, Held: Fire)), (15, new(MoveY: 1)), (24, new(MoveX: 1)), (24, new(MoveX: 1, MoveY: -1)), (24, new(MoveX: 1)),
        (5, new(MoveX: -1, MoveY: 1, Held: Fire)), (15, new(MoveX: -1, Held: Fire)), (24, new(MoveX: 1)), (25, new(MoveX: -1, Held: Fire)), (5, new(MoveX: -1, MoveY: 1, Held: Fire)),
        (48, new(MoveX: 1)), (5, new(MoveX: -1, Held: Fire)), (60, new(MoveX: -1, MoveY: 1)), (24, new(MoveX: -1)), (24, new(MoveX: -1, MoveY: 1)), (24, new(MoveX: -1)),
        (24, new(MoveX: -1, MoveY: 1)), (60, new(MoveY: -1)), (48, new(MoveX: 1)), (18, new(MoveX: 1, MoveY: -1)), (18, new(MoveX: 1)), (12, new(MoveX: 1, MoveY: -1)), (90, new(MoveY: 1)),
        (8, new(MoveX: -1)), (80, new(MoveY: 1)), (2, new(Pressed: Interact)), (45, new(MoveY: 1)), (70, default));

    private static Replay<PlayerCommand> Route(params (int Ticks, PlayerCommand Input)[] parts)
    {
        var inputs = new List<ScheduledInput<PlayerCommand>>();
        foreach (var (ticks, input) in parts)
            for (int i = 0; i < ticks; i++) inputs.Add(new(inputs.Count + 1, i == 0 ? input : input with { Pressed = None }));
        return new([.. inputs]);
    }

    protected override void OnReset()
    {
        _best = (int?)Profile.Current?.Data["best"] ?? 0;
        Begin();
    }

    // One place that sets everything. The first try and every later one start here, so nothing is left over from the last.
    private void Begin()
    {
        _world = new();
        _random = new(Seed);
        foreach (var (center, size) in Walls) _world.Add(RigidMotion.Static, [RigidShape.Box(size / 2)], center);
        _door = _world.Add(RigidMotion.Static, [RigidShape.Box(DoorSize / 2)], DoorAt);
        _hero = Walker(Start);
        (_before, _facing) = (_hero.Feet, new(0, 0, -1));
        (_health, _safe, _wait, _score, _wave, _nextId) = (MaxHealth, 0, 0, 0, 0, 0);
        _monsters.Clear();
        _shots.Clear();
        _bag.Clear();
        _items.Clear();
        _items.Add(new("potion", new(-6, 0, 4)));
        Enter(Phase.Playing);
    }

    // The body lets shots and other characters find a walker. Layer 1 keeps it out of the way of loose things.
    private CharacterCapsule Walker(Vector3 feet)
    {
        int body = _world.Add(RigidMotion.Kinematic, [RigidShape.Capsule(Person.Height / 2 - Person.Radius, Person.Radius)], feet + new Vector3(0, Person.Height / 2, 0), layer: 1);
        return new(_world, feet, Person) { Body = body };
    }

    private void Enter(Phase phase) => (_phase, _phaseTicks) = (phase, 0);

    protected override void OnCommand(PlayerCommand input)
    {
        _phaseTicks++;
        if (_phase == Phase.Playing) Play(input);
        // A short wait, so that a button that was still held in the fight does not skip the message.
        else if (_phase == Phase.Dead && _phaseTicks > 30 && (input.Pressed & (Jump | Fire)) != 0)
        {
            Begin();
            Emit(new("restarted", "hero"));
        }
    }

    private void Play(PlayerCommand input)
    {
        _before = _hero.Feet;
        var way = new Vector3((float)input.MoveX, 0, -(float)input.MoveY);
        if (way.LengthSquared() > 1) way = Vector3.Normalize(way);
        if (way.LengthSquared() > .01f) _facing = Vector3.Normalize(way);
        _hero.Move(new(new Vector2(way.X, way.Z) * 5));

        if ((input.Held & Fire) != 0 && _wait == 0) Shoot();
        if ((input.Pressed & Use) != 0) Drink();
        if ((input.Pressed & Interact) != 0) Unlock();
        _wait = Math.Max(0, _wait - 1);
        _safe = Math.Max(0, _safe - 1);
        MoveMonsters();
        _world.Step();
        MoveShots();
        PickUp();
        NextWave();
        if (_health > 0 && _hero.Feet.Z < DoorAt.Z - 1.5f) End(Phase.Won, "won");
    }

    private void Shoot()
    {
        _wait = ShotPause;
        var from = _hero.Center + _facing * .5f;
        _shots.Add(new(from, from, _facing * (20 / 60f), 60));
        Emit(new("shot", "hero"));
    }

    // A shot covers its whole way in a tick with a ray, so it cannot pass through anything thin.
    private void MoveShots()
    {
        for (int i = _shots.Count - 1; i >= 0; i--)
        {
            var shot = _shots[i];
            bool struck = _world.CastRay(shot.At, shot.At + shot.Way, out var hit, new() { Except = _hero.Body });
            if (struck && _monsters.Find(m => m.Body.Body == hit.Body) is { } monster) Hurt(monster);
            if (struck || shot.Left == 0) _shots.RemoveAt(i);
            else _shots[i] = shot with { Before = shot.At, At = shot.At + shot.Way, Left = shot.Left - 1 };
        }
    }

    private void Hurt(Monster monster)
    {
        Emit(new("hit", $"monster{monster.Id}"));
        if (--monster.Health > 0) return;
        _score += 10;
        Emit(new("killed", $"monster{monster.Id}"));
        // The last one of all carries the key. Others sometimes leave a potion.
        if (_wave == LastWave && _monsters.Count == 1) _items.Add(new("key", monster.Body.Feet));
        else if (_random.Chance(.25f)) _items.Add(new("potion", monster.Body.Feet));
        _world.Remove(monster.Body.Body);
        _monsters.Remove(monster);
    }

    private void MoveMonsters()
    {
        foreach (var monster in _monsters)
        {
            monster.Before = monster.Body.Feet;
            var way = _hero.Feet - monster.Body.Feet;
            float far = MathF.Sqrt(way.X * way.X + way.Z * way.Z);
            // Straight at the hero. In a level with walls ask a NavMesh for the way, as the enemy example does.
            monster.Body.Move(new(far > .95f ? new Vector2(way.X, way.Z) / far * 2.4f : default));
            // After a hit the hero is safe for a moment. Without that a touch would take all health within a few ticks.
            if (far > 1.1f || _safe > 0) continue;
            _safe = SafeTicks;
            _health--;
            Emit(new("hurt", "hero"));
            if (_health == 0) { End(Phase.Dead, "died"); return; }
        }
    }

    private void End(Phase phase, string kind)
    {
        Enter(phase);
        Emit(new(kind, "hero"));
        if (_score <= _best) return;
        _best = _score;
        // The profile is off in recorded runs, so a test never depends on an old score.
        if (Profile.Enabled) Profile.SaveInBackground(new() { ["best"] = _best });
    }

    private void PickUp()
    {
        for (int i = _items.Count - 1; i >= 0; i--)
        {
            if (Vector3.DistanceSquared(_items[i].At, _hero.Feet) > 1) continue;
            string kind = _items[i].Kind;
            _bag[kind] = _bag.GetValueOrDefault(kind) + 1;
            _items.RemoveAt(i);
            Emit(new("picked-up", kind));
        }
    }

    // Take one thing out of the bag. False if there is none.
    private bool Spend(string kind)
    {
        if (_bag.GetValueOrDefault(kind) == 0) return false;
        if (--_bag[kind] == 0) _bag.Remove(kind);
        return true;
    }

    private void Drink()
    {
        if (_health == MaxHealth || !Spend("potion")) return;
        _health = Math.Min(MaxHealth, _health + 2);
        Emit(new("drank", "hero"));
    }

    private void Unlock()
    {
        if (_door < 0 || Vector3.Distance(_hero.Feet, DoorAt with { Y = 0 }) > 2) return;
        if (!Spend("key")) { Emit(new("locked", "door")); return; }
        _world.Remove(_door);
        _door = -1;
        Emit(new("opened", "door"));
    }

    private void NextWave()
    {
        if (_monsters.Count > 0 || _wave == LastWave) return;
        _wave++;
        for (int i = 0; i < _wave + 1; i++)
        {
            // Along the far wall, one next to the other, so that they never start inside each other or the hero.
            var at = new Vector3(-6 + 3 * i + _random.Range(-.5f, .5f), 0, -6);
            _monsters.Add(new(_nextId++, Walker(at)));
        }
        Emit(new("wave", "game"));
    }

    public override JsonObject State
    {
        get
        {
            var state = new JsonObject
            {
                ["hero"] = new JsonObject { ["x"] = Math.Round(_hero.Feet.X, 3), ["y"] = Math.Round(_hero.Feet.Y, 3), ["z"] = Math.Round(_hero.Feet.Z, 3), ["health"] = _health, ["bag"] = string.Join(", ", _bag.Select(b => $"{b.Value} {b.Key}")) },
                ["game"] = new JsonObject { ["phase"] = _phase.ToString(), ["wave"] = _wave, ["score"] = _score, ["best"] = _best },
                ["door"] = new JsonObject { ["x"] = DoorAt.X, ["y"] = 0, ["z"] = DoorAt.Z, ["open"] = _door < 0 }
            };
            foreach (var m in _monsters) state[$"monster{m.Id}"] = new JsonObject { ["x"] = Math.Round(m.Body.Feet.X, 3), ["y"] = 0, ["z"] = Math.Round(m.Body.Feet.Z, 3), ["health"] = m.Health };
            foreach (var (i, item) in _items.Index()) state[$"item{i}"] = new JsonObject { ["x"] = Math.Round(item.At.X, 3), ["y"] = 0, ["z"] = Math.Round(item.At.Z, 3), ["kind"] = item.Kind };
            return state;
        }
    }

    public override SoundClip? SoundFor(GameEvent item) => item.Kind switch
    {
        "shot" => Sounds.Shot, "hit" => Sounds.Hit, "hurt" or "died" => Sounds.Hurt, "locked" => Sounds.Locked,
        "picked-up" or "drank" or "opened" or "won" => Sounds.Good, _ => null
    };
    private static class Sounds
    {
        public static readonly SoundClip Shot = SoundClip.Sweep(80, 800, 300, .3f), Hit = SoundClip.Sweep(80, 220, 90, .4f), Hurt = SoundClip.Sweep(220, 200, 60, .5f, .3f),
            Locked = SoundClip.Notes(60, 200, 160), Good = SoundClip.Notes(80, 520, 660, 880);
    }

    // ---------------------------------------------------------------- the picture

    private static readonly Vector3 DoorAt = new(0, 1, -8), DoorSize = new(2, 2, .4f);
    private static readonly (Vector3 Center, Vector3 Size)[] Walls =
    [
        (new(0, -.5f, -2), new(18, 1, 24)), (new(-9, 1, 0), new(.6f, 2, 16.6f)), (new(9, 1, 0), new(.6f, 2, 16.6f)),
        (new(0, 1, 8), new(18, 2, .6f)), (new(-5, 1, -8), new(8, 2, .6f)), (new(5, 1, -8), new(8, 2, .6f))
    ];
    private readonly Mesh _stone = Solid.Box(Vector3.One).With(new(Vector4.One, 0, .9f)), _figure = Solid.Capsule(Person.Radius, Person.Height).With(new(Vector4.One, 0, .6f)),
        _face = Solid.Box(new(.34f, .14f, .2f)).With(new(Vector4.One, 0, .4f)), _gem = Solid.Icosphere(.28f).With(new(Vector4.One, .2f, .3f)), _spark = Solid.Sphere(.09f).With(new(new(1, .7f, .2f, 1), 0, .5f));
    private readonly DaySky _sky = new();
    private readonly Hud _hud = new(640, 360);

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        if (_phase != Phase.Playing) blend = 1;
        var feet = Vector3.Lerp(_before, _hero.Feet, blend);
        var camera = new CameraPose(new(feet.X * .4f, 15, feet.Z * .4f + 9), new(feet.X * .4f, 0, feet.Z * .4f - .5f), .75f);
        var scene = new Scene { ViewProjection = camera.ViewProjection(aspect), SunShadows = new() { Distance = 40 }, AmbientOcclusion = new() };
        var sky = _sky.At(16);
        scene.Lighting = new(Lighting.DirectionalShadow(default, sky.LightDirection, 28), new(camera.Eye, (float)TickAt(blend) / 60), new(0, 1, 0, 1), default, default);
        sky.Apply(scene);

        List<Instance> stones = [.. Walls.Select((w, i) => Box(w.Center, w.Size, i == 0 ? new(.1f, .11f, .1f) : new(.2f, .19f, .18f)))];
        if (_door >= 0) stones.Add(Box(DoorAt, DoorSize, new(.25f, .13f, .05f)));
        scene.Batches.Add(new(_stone, [.. stones]));
        // The hero blinks while nothing can hurt it.
        var people = _monsters.Select(m => Figure(Vector3.Lerp(m.Before, m.Body.Feet, blend), m.Health == 1 ? new(.45f, .08f, .04f) : new(.22f, .05f, .1f))).ToList();
        if (_phase != Phase.Dead && _safe / 4 % 2 == 0)
        {
            people.Add(Figure(feet, new(.05f, .16f, .32f)));
            scene.Batches.Add(new(_face, [new(Matrix4x4.CreateTranslation(0, 1.25f, .36f) * Matrix4x4.CreateRotationY(MathF.Atan2(_facing.X, _facing.Z)) * Matrix4x4.CreateTranslation(feet), new(.6f, .55f, .45f, 1))]));
        }
        if (people.Count > 0) scene.Batches.Add(new(_figure, [.. people]));
        if (_shots.Count > 0) scene.Batches.Add(new(_spark, [.. _shots.Select(s => new Instance(Matrix4x4.CreateTranslation(Vector3.Lerp(s.Before, s.At, blend)), Vector4.One))]));
        if (_items.Count > 0) scene.Batches.Add(new(_gem, [.. _items.Select(i => new Instance(Matrix4x4.CreateTranslation(i.At + new Vector3(0, .5f, 0)), i.Kind == "key" ? new(.6f, .4f, .05f, 1) : new(.05f, .4f, .15f, 1)))]));
        // A small light floats over the place where the goal is done.
        if (CurrentGoal?.At is { } mark && _phase == Phase.Playing) scene.Batches.Add(new(_spark, [new(Matrix4x4.CreateScale(2) * Matrix4x4.CreateTranslation(mark + new Vector3(0, 2.4f, 0)), Vector4.One)]));
        DrawHud(aspect);
        _hud.AppendTo(scene);
        return scene;

        static Instance Box(Vector3 center, Vector3 size, Vector3 color) => new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(center), new(color, 1));
        static Instance Figure(Vector3 at, Vector3 color) => new(Matrix4x4.CreateTranslation(at + new Vector3(0, Person.Height / 2, 0)), new(color, 1));
    }

    private void DrawHud(float aspect)
    {
        Vector4 white = Vector4.One, back = new(.05f, .05f, .07f, .8f);
        _hud.Begin(aspect);
        _hud.Meter(new(16, 16, 120, 12), (float)_health / MaxHealth, back, new(.75f, .15f, .12f, 1));
        _hud.Text(16, 36, string.Join("  ", _bag.Select(b => $"{b.Value} {b.Key}")), white, 2);
        _hud.Text(_hud.Width - 16, 16, $"{_score}  best {_best}", white, 2, TextAlign.Right);
        if (_phase == Phase.Playing)
        {
            _hud.Text(_hud.Width / 2, _hud.Height - 28, CurrentGoal?.Text ?? "", white, 2, TextAlign.Center);
            return;
        }
        _hud.Fill(new(0, 0, _hud.Width, _hud.Height), new(.02f, .02f, .03f, .6f));
        _hud.Text(_hud.Width / 2, 140, _phase == Phase.Dead ? "You died" : "You got out", white, 4, TextAlign.Center);
        if (_phase == Phase.Dead) _hud.Text(_hud.Width / 2, 190, CurrentGoal!.Text, white, 2, TextAlign.Center);
    }
}
