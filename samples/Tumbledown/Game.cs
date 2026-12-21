using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static Mantis.Game.PlayerButtons;

namespace MantisProject;

internal enum Ammo { Iron, Powder }
internal enum Verdict { None, Won, BellFell, OutOfShots }

/// <summary>
/// Bring down a condemned viaduct with five shots and leave the chapel behind it standing.
/// </summary>
public sealed partial class ProjectGame : CommandGame
{
    public const int Goal = 70;
    private const int ChargeTicks = 80, TapTicks = 10, ReloadTicks = 70, FuseTicks = 420, Curtain = 200;
    private const float SlowShot = 20, FastShot = 52, BallRadius = .45f, Rail = 9;
    private const double Grain = 1.0 / 4096, MaxYaw = .85, MinPitch = -.3, MaxPitch = .8;
    internal static readonly Vector3 Battery = new(0, 8.2f, 30);

    internal sealed class Shot(int id, Ammo ammo, int fired)
    {
        public readonly int Id = id, Fired = fired;
        public readonly Ammo Ammo = ammo;
        public int Hit;
        public bool Spent;
    }

    private Viaduct _gorge = null!;
    private Blows _blows = null!;
    private readonly List<Shot> _shots = [];
    private readonly List<(int Tick, int Keg)> _fuses = [];
    private readonly List<Blow> _history = [];
    private double _yaw, _pitch;
    private float _slide, _slideSpeed;
    private int _iron, _powder, _charge, _loadedAt, _down, _calm, _decided, _kegs;
    private Ammo _ammo;
    private Verdict _verdict;

    public override string Title => "Tumbledown";
    public override bool SupportsViewSwitch => false;
    public override bool Interpolates => true;
    public override string ActionLabel => "Fire";
    public override bool IsComplete => _verdict != Verdict.None && Tick >= _decided + Curtain;
    public override bool Succeeded => IsComplete && _verdict == Verdict.Won;

    internal Viaduct Gorge => _gorge;
    internal IReadOnlyList<Blow> History => _history;
    internal IReadOnlyList<int> KegIds => _gorge.KegIds;
    internal IReadOnlyList<Shot> Fired => _shots;
    internal (int Iron, int Powder, Ammo Loaded) Magazine => (_iron, _powder, _ammo);
    internal Verdict Outcome => _verdict;
    internal int Since => Tick - _decided;
    /// <summary>Counts resets, so the presentation knows when recorded blows belong to an older run.</summary>
    internal int Run { get; private set; }
    internal int Percent => 100 * _down / _gorge.Counted;
    internal int Left => _iron + _powder;
    internal float Power => Math.Min(1, _charge / (float)ChargeTicks);
    internal bool Ready => Tick >= _loadedAt && Left > 0 && _verdict == Verdict.None;
    internal Vector3 Aimed => Exact.Direction(Snap(_yaw), Snap(_pitch));
    internal Vector3 Pivot => Battery + new Vector3(_slide, 0, 0);
    internal Vector3 Muzzle => Pivot + Aimed * 2.1f;
    internal static float Speed(float power) => SlowShot + (FastShot - SlowShot) * power;
    internal string Medal => _shots.Count switch { <= 2 => "gold", 3 => "silver", _ => "bronze" };

    private static double Snap(double angle) => Math.Round(angle / Grain) * Grain;

    protected override void OnReset()
    {
        _gorge = new();
        _blows = new(_gorge.World);
        _shots.Clear();
        _fuses.Clear();
        _history.Clear();
        _yaw = 0;
        _pitch = .12;
        _slide = _slideSpeed = 0;
        (_iron, _powder) = (3, 2);
        _charge = _loadedAt = _down = _calm = _decided = 0;
        _kegs = _gorge.Kegs.Count;
        _ammo = Ammo.Iron;
        _verdict = Verdict.None;
        Run++;
        ResetView();
    }

    protected override void OnCommand(PlayerCommand input)
    {
        if (_verdict == Verdict.None) Serve(input);
        else _charge = 0;

        var world = _gorge.World;
        for (int i = 0; i < _fuses.Count; i++)
            if (_fuses[i].Tick == Tick) Detonate(_fuses[i].Keg, "keg");
        _fuses.RemoveAll(f => f.Tick <= Tick);

        _blows.Remember();
        world.Step();
        ReadShots(world);
        ReadKegs();
        ReadMasonry(world);
        Judge(world);
        TickView(input);
    }

    /// <summary>Lay, load and fire the gun.</summary>
    private void Serve(PlayerCommand input)
    {
        double fine = (input.Held & Aim) != 0 ? .4 : 1;
        _yaw = Math.Clamp((input.AbsoluteLook ? 0 : _yaw) + input.LookX * (input.AbsoluteLook ? 1 : fine), -MaxYaw, MaxYaw);
        _pitch = Math.Clamp((input.AbsoluteLook ? 0 : _pitch) + input.LookY * (input.AbsoluteLook ? 1 : fine), MinPitch, MaxPitch);
        _slideSpeed += ((float)input.MoveX * 5 - _slideSpeed) * .12f;
        if (MathF.Abs(_slideSpeed) < .001f) _slideSpeed = 0;
        _slide = Math.Clamp(_slide + _slideSpeed * Physics3D.TickSeconds, -Rail, Rail);

        if ((input.Pressed & (Reload | Interact)) != 0) Load(_ammo == Ammo.Iron ? Ammo.Powder : Ammo.Iron);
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
        if (wanted == _ammo) return;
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
        var world = _gorge.World;
        float power = Power, speed = Speed(power);
        var direction = Aimed;
        int id = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(BallRadius, density: _ammo == Ammo.Iron ? 6 : 3)], Muzzle, friction: .5f);
        world.SetVelocity(id, direction * speed);
        _shots.Add(new(id, _ammo, Tick));
        if (_ammo == Ammo.Iron) _iron--;
        else _powder--;
        _charge = 0;
        _loadedAt = Tick + ReloadTicks;
        _calm = 0;
        Record(new(Tick, id, Struck.Muzzle, Muzzle, direction, default, 40 + 40 * power));
        Emit(new("fired", "cannon", _ammo == Ammo.Iron ? "iron" : "powder"));
        if (_iron == 0) _ammo = Ammo.Powder;
        if (_powder == 0) _ammo = Ammo.Iron;
    }

    private void ReadShots(RigidWorld world)
    {
        foreach (var shot in _shots)
        {
            if (shot.Spent) continue;
            var change = shot.Fired == Tick ? default : _blows.Change(shot.Id);
            bool struck = change.LengthSquared() > 4;
            if (struck && shot.Hit == 0)
            {
                shot.Hit = Tick;
                var body = world[shot.Id];
                var normal = Vector3.Normalize(change);
                Record(new(Tick, shot.Id, Struck.Ball, body.Position - normal * BallRadius, normal, _blows.Before(shot.Id),
                    change.Length() * body.Mass));
                Emit(new("struck", "shot"));
            }
            if (shot.Ammo == Ammo.Powder && (shot.Hit != 0 || Tick - shot.Fired >= FuseTicks))
            {
                shot.Spent = true;
                Detonate(shot.Id, "shell");
            }
            else if (shot.Ammo == Ammo.Iron && Tick - shot.Fired >= FuseTicks) shot.Spent = true;
        }
    }

    /// <summary>A keg goes off when it is hit hard. A nearby blast lights it a moment later.</summary>
    private void ReadKegs()
    {
        for (int i = _gorge.Kegs.Count - 1; i >= 0; i--)
            if (_blows.Change(_gorge.Kegs[i]).LengthSquared() > 16) Light(_gorge.Kegs[i], 2);
    }

    private void Light(int keg, int delay)
    {
        foreach (var fuse in _fuses)
            if (fuse.Keg == keg) return;
        _fuses.Add((Tick + delay, keg));
    }

    private void Detonate(int id, string kind)
    {
        var world = _gorge.World;
        var center = world[id].CenterOfMass;
        bool keg = kind == "keg";
        if (keg)
        {
            _gorge.Kegs.Remove(id);
            _kegs--;
        }
        _gorge.Retire(id);
        float radius = keg ? 5.5f : 4.6f;
        Blows.Explode(world, center, radius, keg ? 46 : 40);
        Record(new(Tick, id, Struck.Powder, center, Vector3.UnitY, default, keg ? 90 : 70));
        Emit(new("exploded", kind));
        for (int i = 0; i < _gorge.Kegs.Count; i++)
            if (Vector3.DistanceSquared(world[_gorge.Kegs[i]].CenterOfMass, center) < radius * radius) Light(_gorge.Kegs[i], 9 + 5 * i);
        _calm = 0;
    }

    private void ReadMasonry(RigidWorld world)
    {
        Span<(int Id, float Force)> loud = stackalloc (int, float)[Blows.PerTick];
        int count = _blows.Loudest(Tick, _gorge.Stones, loud);
        for (int i = 0; i < count; i++)
        {
            var (id, force) = loud[i];
            var change = Vector3.Normalize(_blows.Change(id));
            Record(new(Tick, id, Struck.Stone, world[id].CenterOfMass - change * .5f, change, default, force));
            Emit(new("knock", $"stone-{id}"));
        }
        _down = _gorge.Down();
    }

    private void Record(Blow blow) => _history.Add(blow);

    private void Judge(RigidWorld world)
    {
        // Calm means no masonry is moving fast. A ball rolling away in the grass does not hold up the verdict.
        bool moving = _fuses.Count > 0;
        foreach (var stone in _gorge.Stones)
        {
            var body = world[stone.Id];
            if (!body.Sleeping && body.Velocity.LengthSquared() > .25f) { moving = true; break; }
        }
        foreach (var shot in _shots) moving |= !shot.Spent && shot.Hit == 0;
        _calm = moving ? 0 : _calm + 1;
        if (_verdict != Verdict.None) return;

        if (_gorge.BellFallen) Decide(Verdict.BellFell, "chapel", "bell-fell");
        else if (_calm >= 45 && Percent >= Goal) Decide(Verdict.Won, "viaduct", Medal);
        else if (_calm >= 90 && Left == 0) Decide(Verdict.OutOfShots, "viaduct", "still-standing");
    }

    private void Decide(Verdict verdict, string subject, string reason)
    {
        _verdict = verdict;
        _decided = Tick;
        Emit(new(verdict == Verdict.Won ? "won" : "lost", subject, reason));
    }

    private static double Q(double n) => Math.Round(n, 3);

    // The digest covers every pose and velocity, so a comparison still finds the first tick at which any stone differs.
    public override JsonObject State
    {
        get
        {
            var world = _gorge.World;
            var last = _shots.Count > 0 && !_shots[^1].Spent ? world[_shots[^1].Id] : default;
            var key = world[_gorge.Stones.Find(s => s.Part == Part.Keystone).Id];
            return new()
            {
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
                ["viaduct"] = new JsonObject
                {
                    ["down"] = _down, ["of"] = _gorge.Counted, ["percent"] = Percent, ["calm"] = _calm >= 45,
                    ["firstKeystoneY"] = Q(key.Position.Y)
                },
                ["kegs"] = new JsonObject { ["left"] = _kegs },
                ["chapel"] = new JsonObject { ["standing"] = !_gorge.BellFallen, ["bellY"] = Q(world[_gorge.BellId].Position.Y) },
                ["result"] = new JsonObject
                {
                    ["verdict"] = _verdict switch
                    {
                        Verdict.Won => "won", Verdict.BellFell => "bell-fell", Verdict.OutOfShots => "out-of-shots", _ => "none"
                    },
                    ["medal"] = _verdict == Verdict.Won ? Medal : null
                },
                ["world"] = new JsonObject { ["digest"] = world.Digest().ToString("x16") }
            };
        }
    }
}
