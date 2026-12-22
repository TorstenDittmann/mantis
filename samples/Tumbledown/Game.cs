using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static Mantis.Game.PlayerButtons;

namespace MantisProject;

internal enum Ammo { Iron, Powder }
internal enum Verdict { None, Won, BlueFell, OutOfShots }

/// <summary>Eight short demolition puzzles. Bring down what flies a red banner and spare what flies a blue one.</summary>
public sealed partial class ProjectGame : CommandGame, IProfileGame
{
    private const int ChargeTicks = 70, TapTicks = 8, ReloadTicks = 45, FuseTicks = 420, Curtain = 150, Patience = 600;
    private const int Settling = 90, Hold = 60, SlowTicks = 45, OpenAtStart = 3;
    private const float SlowShot = 20, FastShot = 52, BallRadius = .45f, Rail = 9;
    private const double Grain = 1.0 / 4096, MaxYaw = .85, MinPitch = -.45, MaxPitch = .6;
    internal static readonly Vector3 Battery = new(0, 8.2f, 30);

    internal sealed class Shot(int id, Ammo ammo, int fired)
    {
        public readonly int Id = id, Fired = fired;
        public readonly Ammo Ammo = ammo;
        public int Hit;
        public bool Spent;
        public readonly List<Vector3> Path = [];
    }

    private readonly byte[]?[] _settled = new byte[Level.Levels][];
    private readonly int[] _best = new int[Level.Levels];
    private Level _level = null!;
    private Blows _blows = null!;
    private readonly List<Shot> _shots = [];
    private readonly List<(int Tick, int Keg)> _fuses = [];
    private readonly List<Blow> _history = [];
    private IReadOnlyList<Vector3> _ghost = [];
    private double _yaw, _pitch;
    private float _slide, _slideSpeed;
    private int _iron, _powder, _charge, _loadedAt, _calm, _held, _slow, _decided, _leaned, _started;
    private bool _cleared, _finished;
    private Ammo _ammo;
    private Verdict _verdict;

    public override string Title => "Tumbledown";
    public GameProfile Profile { get; } = new("mantis-tumbledown", version: 1);
    public override bool SupportsViewSwitch => false;
    public override string ActionLabel => "Fire";
    /// <summary>The run ends once every level has been cleared.</summary>
    // A complete game stops, so only a run without a player completes. A player may go back for more medals.
    public override bool IsComplete => !Profile.Enabled && _finished && Tick >= _decided + Curtain;
    public override bool Succeeded => IsComplete;

    internal Level Current => _level;
    internal IReadOnlyList<Blow> History => _history;
    internal IReadOnlyList<Shot> Fired => _shots;
    /// <summary>The path of the shot before the next one, so a miss can be corrected.</summary>
    internal IReadOnlyList<Vector3> Ghost => _ghost;
    internal IReadOnlyList<int> Medals => _best;
    internal (int Iron, int Powder, Ammo Loaded) Magazine => (_iron, _powder, _ammo);
    internal Verdict Outcome => _verdict;
    internal int Since => Tick - _decided;
    internal int Age => Tick - _started;
    /// <summary>Counts fresh starts of a level, so the presentation knows when recorded blows belong to an older one.</summary>
    internal int Run { get; private set; }
    internal int Left => _iron + _powder;
    internal float Power => Math.Min(1, _charge / (float)ChargeTicks);
    internal bool Ready => Tick >= _loadedAt && Left > 0 && _verdict == Verdict.None;
    internal Vector3 Aimed => Exact.Direction(Snap(_yaw), Snap(_pitch));
    internal Vector3 Pivot => Battery + new Vector3(_slide, 0, 0);
    internal Vector3 Muzzle => Pivot + Aimed * 2.1f;
    internal static float Speed(float power) => SlowShot + (FastShot - SlowShot) * power;
    /// <summary>3 for gold, 2 for silver with one shot more, 1 for bronze.</summary>
    internal int Medal => _shots.Count <= _level.Gold ? 3 : _shots.Count == _level.Gold + 1 ? 2 : 1;
    internal static string MedalName(int medal) => medal switch { 3 => "gold", 2 => "silver", 1 => "bronze", _ => "none" };
    internal bool Open(int level) => level < OpenAtStart || _best[level] > 0 || _best[level - 1] > 0;

    private static double Snap(double angle) => Math.Round(angle / Grain) * Grain;

    protected override void OnReset()
    {
        Array.Clear(_best);
        if (Profile.Current?.Data["medals"] is JsonArray saved)
            for (int i = 0; i < Math.Min(saved.Count, _best.Length); i++) _best[i] = Math.Clamp((int?)saved[i] ?? 0, 0, 3);
        _finished = false;
        _slide = _slideSpeed = 0;
        _leaned = 0;
        // Start at the first level that is still to be cleared.
        Begin(Math.Max(0, Array.IndexOf(_best, 0)));
    }

    private void Begin(int index)
    {
        bool same = _level?.Index == index && Tick > 0;
        // Building again and loading the settled state is instant, and it gives the same bits every time.
        _level = new(index);
        if (_settled[index] is { } settled) _level.World.Restore(settled);
        else
        {
            for (int i = 0; i < Settling; i++) _level.World.Step();
            // A hanging weight would sway for minutes. Everything rests until something touches it.
            foreach (var piece in _level.Pieces) _level.World.Sleep(piece.Id);
            _settled[index] = _level.World.Save();
        }
        _blows = new(_level);
        _shots.Clear();
        _fuses.Clear();
        _history.Clear();
        (_iron, _powder) = (_level.Iron, _level.Powder);
        _charge = _loadedAt = _calm = _held = _slow = _decided = 0;
        _cleared = _finished = false;
        _started = Tick;
        _ammo = _iron > 0 ? Ammo.Iron : Ammo.Powder;
        _verdict = Verdict.None;
        if (!same)
        {
            _ghost = [];
            _yaw = 0;
            _pitch = -.1;
        }
        Run++;
        ResetView(same);
    }

    protected override void OnCommand(PlayerCommand input)
    {
        if (!Choose(input))
        {
            if (_verdict == Verdict.None) Serve(input);
            else _charge = 0;
        }

        var world = _level.World;
        for (int i = 0; i < _fuses.Count; i++)
            if (_fuses[i].Tick == Tick) Detonate(_fuses[i].Keg, "keg");
        _fuses.RemoveAll(f => f.Tick <= Tick);

        // Time slows for a moment when the last red banner falls.
        if (_slow > 0) _slow--;
        world.Step(_slow > 0 ? Physics3D.TickSeconds / 3 : Physics3D.TickSeconds);
        ReadContacts(world);
        ReadShots(world);
        foreach (var (id, force, point, normal) in _blows.Loudest(Tick))
        {
            _history.Add(new(Tick, id, Struck.Stone, point, normal, force));
            Emit(new("knock", $"stone-{id}"));
        }
        Judge(world);
        TickView(input);
    }

    /// <summary>Retry, change level or go on. Returns true when a level has just begun.</summary>
    private bool Choose(PlayerCommand input)
    {
        int turn = Math.Sign(input.Lean), before = _leaned;
        _leaned = turn;
        bool go = (input.Pressed & (PlayerButtons.Fire | Jump)) != 0 && Since > 40;
        int next = _level.Index;
        if ((input.Pressed & Reload) != 0 || _verdict is Verdict.BlueFell or Verdict.OutOfShots && go)
        {
            Begin(next);
            Emit(new("retried", $"level-{next + 1}"));
            return true;
        }
        if (turn != 0 && turn != before) next += turn;
        else if (_verdict == Verdict.Won && go && next < Level.Levels - 1) next++;
        else return false;
        if (next < 0 || next >= Level.Levels || !Open(next))
        {
            Emit(new("rejected", "level", "locked"));
            return false;
        }
        Begin(next);
        Emit(new("entered", $"level-{next + 1}"));
        return true;
    }

    /// <summary>Lay, load and fire the gun.</summary>
    private void Serve(PlayerCommand input)
    {
        double fine = (input.Held & Aim) != 0 ? .4 : 1;
        _yaw = Math.Clamp((input.AbsoluteLook ? 0 : _yaw) + input.LookX * (input.AbsoluteLook ? 1 : fine), -MaxYaw, MaxYaw);
        _pitch = Math.Clamp((input.AbsoluteLook ? 0 : _pitch) + input.LookY * (input.AbsoluteLook ? 1 : fine), MinPitch, MaxPitch);
        _slideSpeed += ((float)input.MoveX * 7 - _slideSpeed) * .14f;
        if (MathF.Abs(_slideSpeed) < .001f) _slideSpeed = 0;
        _slide = Math.Clamp(_slide + _slideSpeed * Physics3D.TickSeconds, -Rail, Rail);

        if ((input.Pressed & (Interact | Use)) != 0) Load(_ammo == Ammo.Iron ? Ammo.Powder : Ammo.Iron);
        if (!Ready)
        {
            _charge = 0;
            return;
        }
        bool held = (input.Held & (PlayerButtons.Fire | Jump)) != 0, pressed = (input.Pressed & (PlayerButtons.Fire | Jump)) != 0;
        if (held && (_charge > 0 || pressed)) _charge = Math.Min(_charge + 1, ChargeTicks);
        // A tap cancels, so the click that captures the mouse never costs a shot.
        else if (_charge >= TapTicks) Shoot();
        else _charge = 0;
    }

    private void Load(Ammo wanted)
    {
        if ((wanted == Ammo.Iron ? _iron : _powder) == 0)
        {
            Emit(new("rejected", "cannon", "none-left"));
            return;
        }
        _ammo = wanted;
        Emit(new("loaded", "cannon", wanted == Ammo.Iron ? "iron" : "powder"));
    }

    private void Shoot()
    {
        var world = _level.World;
        float power = Power;
        var direction = Aimed;
        int id = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(BallRadius, density: _ammo == Ammo.Iron ? 6 : 3)], Muzzle, friction: .5f);
        world.SetVelocity(id, direction * Speed(power));
        var shot = new Shot(id, _ammo, Tick);
        _shots.Add(shot);
        _ghost = shot.Path;
        if (_ammo == Ammo.Iron) _iron--;
        else _powder--;
        _charge = _calm = 0;
        _loadedAt = Tick + ReloadTicks;
        _history.Add(new(Tick, id, Struck.Muzzle, Muzzle, direction, 40 + 40 * power));
        Emit(new("fired", "cannon", _ammo == Ammo.Iron ? "iron" : "powder"));
        if (_iron == 0) _ammo = Ammo.Powder;
        if (_powder == 0) _ammo = Ammo.Iron;
    }

    /// <summary>Balls land, kegs light and ropes part when something hits them hard enough.</summary>
    private void ReadContacts(RigidWorld world)
    {
        for (int i = 0; i < world.ContactCount; i++)
        {
            var contact = world.Contact(i);
            if (contact.Speed < 2) continue;
            foreach (int body in (ReadOnlySpan<int>)[contact.BodyA, contact.BodyB])
            {
                int other = body == contact.BodyA ? contact.BodyB : contact.BodyA;
                if (contact.Speed > 4 && _level.Kegs.Contains(body)) Light(body, 2);
                foreach (var shot in _shots)
                {
                    if (shot.Id != body || shot.Spent) continue;
                    if (_level.Links.Contains(other)) _level.Cut(other);
                    if (shot.Hit != 0) continue;
                    shot.Hit = Tick;
                    _history.Add(new(Tick, body, Struck.Ball, contact.Point, body == contact.BodyB ? contact.Normal : -contact.Normal, contact.Impulse));
                    Emit(new("struck", "shot"));
                }
            }
        }
    }

    private void ReadShots(RigidWorld world)
    {
        foreach (var shot in _shots)
        {
            if (shot.Spent) continue;
            if (shot.Hit == 0 && (Tick - shot.Fired) % 3 == 0 || shot.Hit == Tick) shot.Path.Add(world[shot.Id].Position);
            if (shot.Ammo == Ammo.Powder && (shot.Hit != 0 || Tick - shot.Fired >= FuseTicks))
            {
                shot.Spent = true;
                Detonate(shot.Id, "shell");
            }
            else if (Tick - shot.Fired >= FuseTicks) shot.Spent = true;
        }
    }

    private void Light(int keg, int delay)
    {
        foreach (var fuse in _fuses)
            if (fuse.Keg == keg) return;
        _fuses.Add((Tick + delay, keg));
    }

    private void Detonate(int id, string kind)
    {
        var world = _level.World;
        var center = world[id].CenterOfMass;
        bool keg = kind == "keg";
        if (keg) _level.Kegs.Remove(id);
        world.Remove(id);
        float radius = keg ? 5.5f : 4.6f;
        Blows.Explode(world, center, radius, keg ? 46 : 40);
        _history.Add(new(Tick, id, Struck.Powder, center, Vector3.UnitY, keg ? 90 : 70));
        Emit(new("exploded", kind));
        for (int i = 0; i < _level.Kegs.Count; i++)
            if (Vector3.DistanceSquared(world[_level.Kegs[i]].CenterOfMass, center) < radius * radius) Light(_level.Kegs[i], 9 + 5 * i);
        foreach (int link in _level.Links)
            if (Vector3.DistanceSquared(world[link].CenterOfMass, center) < radius * radius / 2) _level.Cut(link);
        _calm = 0;
    }

    private void Judge(RigidWorld world)
    {
        if (_verdict != Verdict.None) return;
        // Calm means that nothing loose moves fast. A ball rolling away in the grass does not hold up the verdict.
        bool moving = _fuses.Count > 0;
        foreach (var piece in _level.Pieces)
        {
            if (!piece.Loose || !world.Contains(piece.Id)) continue;
            var body = world[piece.Id];
            if (!body.Sleeping && body.Velocity.LengthSquared() > .25f) { moving = true; break; }
        }
        foreach (var shot in _shots) moving |= !shot.Spent && shot.Hit == 0;
        _calm = moving ? 0 : _calm + 1;

        var blue = _level.Count(Banner.Blue);
        if (blue.Left < blue.All)
        {
            Decide(Verdict.BlueFell, "blue-fell");
            return;
        }
        if (_level.Cleared)
        {
            if (!_cleared)
            {
                _slow = SlowTicks;
                Emit(new("cleared", $"level-{_level.Index + 1}"));
            }
            _cleared = true;
            if (++_held < Hold) return;
            int index = _level.Index;
            _best[index] = Math.Max(_best[index], Medal);
            _finished = Array.IndexOf(_best, 0) < 0 && index == Level.Levels - 1;
            Decide(Verdict.Won, MedalName(Medal));
            Keep();
        }
        else if (Left == 0 && (_calm >= 40 || Tick - _shots[^1].Fired >= Patience)) Decide(Verdict.OutOfShots, "out-of-shots");
    }

    private void Decide(Verdict verdict, string reason)
    {
        _verdict = verdict;
        _decided = Tick;
        Emit(new(verdict == Verdict.Won ? "won" : "lost", $"level-{_level.Index + 1}", reason));
    }

    private void Keep()
    {
        if (!Profile.Enabled) return;
        try
        {
            Profile.Save(new() { ["medals"] = new JsonArray([.. _best.Select(m => (JsonNode)m)]) });
        }
        catch (Exception)
        {
            // Each host throws its own error: a full browser store raises a JSException, a disk an IOException.
            // The medals then last for this session only. Losing them must not stop the game.
            Emit(new("rejected", "profile", "not-saved"));
        }
    }

    private static double Q(double n) => Math.Round(n, 3);

    // The digest covers every pose and velocity, so a comparison still finds the first tick at which any stone differs.
    public override JsonObject State
    {
        get
        {
            var world = _level.World;
            var last = _shots.Count > 0 && !_shots[^1].Spent ? world[_shots[^1].Id] : default;
            var (red, blue) = (_level.Count(Banner.Red), _level.Count(Banner.Blue));
            return new()
            {
                ["level"] = new JsonObject
                {
                    ["number"] = _level.Index + 1, ["percent"] = _level.Percent, ["kegs"] = _level.Kegs.Count, ["calm"] = _calm >= 40
                },
                ["cannon"] = new JsonObject
                {
                    ["x"] = Q(_slide), ["yaw"] = Q(Snap(_yaw)), ["pitch"] = Q(Snap(_pitch)), ["power"] = Q(Power),
                    ["ammo"] = _ammo == Ammo.Iron ? "iron" : "powder", ["ready"] = Ready
                },
                ["ammunition"] = new JsonObject { ["iron"] = _iron, ["powder"] = _powder, ["fired"] = _shots.Count },
                ["shot"] = new JsonObject
                {
                    ["flying"] = _shots.Count > 0 && !_shots[^1].Spent && _shots[^1].Hit == 0,
                    ["x"] = Q(last.Position.X), ["y"] = Q(last.Position.Y), ["z"] = Q(last.Position.Z)
                },
                ["banners"] = new JsonObject { ["red"] = red.Left, ["blue"] = blue.Left },
                ["result"] = new JsonObject
                {
                    ["verdict"] = _verdict switch
                    {
                        Verdict.Won => "won", Verdict.BlueFell => "blue-fell", Verdict.OutOfShots => "out-of-shots", _ => "none"
                    },
                    ["medal"] = _verdict == Verdict.Won ? MedalName(Medal) : null
                },
                ["medals"] = new JsonObject(_best.Select((m, i) => KeyValuePair.Create($"level-{i + 1}", (JsonNode?)m))),
                ["world"] = new JsonObject { ["digest"] = world.Digest().ToString("x16") }
            };
        }
    }
}
