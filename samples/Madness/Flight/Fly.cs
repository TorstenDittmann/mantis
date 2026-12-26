using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// In the pilot's seat of one of the big planes, or in the passenger's. The route says where the flight goes. A first or last point within 12 metres of the
/// ground means that it takes off or lands there. The plane is a <see cref="Plane"/> in the air of <see cref="Aloft"/>, so the player may leave the route,
/// fall behind the mountains' wind, ice up, stall and crash. The role ends in <see cref="Walk"/> next to the last point.
/// </summary>
/// <param name="speed">Metres per second at which it cruises. Everything else, such as the speed at which it stalls, follows from it. The real plane has 60.</param>
/// <param name="pilot">Whether the player has the controls. Otherwise somebody else flies the route, and the player has the cabin and the window.</param>
internal sealed partial class Fly(Vector3[] route, float speed = 60, bool pilot = true) : Role
{
    private Vector3[] _route = route;
    // ---- What a chapter may set

    /// <summary>Metres above the sea of the height zero of this land.</summary>
    public float Sea { get; init; } = Range.Sea;
    /// <summary>Metres above the sea at which full power just keeps it level. The lightened plane reaches 7,600.</summary>
    public float Ceiling { get; init; } = 8000;
    /// <summary>From 0 to 1, and the seconds that a full tank lasts at cruise.</summary>
    public float Fuel { get; init; } = 1; public float Endurance { get; init; } = 1800;
    /// <summary>How close to a last point in the air counts as there, in metres.</summary>
    public float Near { get; set; } = 260;
    /// <summary>How far below a last point in the air still counts as there, in metres.</summary>
    public float Low { get; set; } = 140;
    /// <summary>How much ice the air puts on the wings, as a share of all they can carry in a second. A cloud has .02.</summary>
    public float Icing { get; set; }
    /// <summary>Somebody else flies as long as this is false, for example Danforth before he lets go.</summary>
    public bool Yours { get; set; } = pilot;
    /// <summary>The guest in the right seat lends a hand: he rubs his glass clear and pumps fuel to a dead engine, while another man flies.</summary>
    public bool Helps { get; init; }
    /// <summary>What happens on the way, each once, when that share of the route is behind the plane. A story can also wait with <see cref="Past"/>.</summary>
    public (float Share, Action<World, Fly> Do)[] Along { get; init; } = [];

    // ---- What a chapter may ask

    /// <summary>How much of the route is behind the plane, from 0 to 1.</summary>
    public float Share => _long > 0 ? _along / _long : 1;
    public bool Pilot { get; } = pilot;
    /// <summary>Who sits in the other seat.</summary>
    public string Mate { get; init; } = "danforth";
    public Plane Plane { get; private set; } = null!;
    public Aloft Air { get; private set; } = null!;
    public Vector3 At => Plane?.At ?? _route[0];
    /// <summary>Snow in the air that shows what it does.</summary>
    public Plumes Plumes { get; } = new();
    public Cockpit Cockpit { get; } = new();
    /// <summary>Called every tick, for what the pilot hears on this stretch.</summary>
    public Action<World>? Hears { get; set; }
    public bool Landed { get; private set; }
    /// <summary>Metres of the route that are left.</summary>
    public float Left => _long - _along;
    public Func<bool> Past(float share) => () => Share >= share || _over;
    /// <summary>Stop an engine: 0 in the nose, 1 left, 2 right. It can be started again unless its health is gone.</summary>
    public void Fail(World world, int engine, float health = .8f) { var e = Plane.Engines[engine]; (e.Runs, e.Health, e.Cough) = (false, MathF.Min(e.Health, health), 0); world.Say("engine-fail", Plane.At, who: "plane", what: engine.ToString()); }

    // ---- What a flight can play with

    /// <summary>What may be thrown out to climb higher, in the order in which Danforth hands it out. The fact says later that it is gone.</summary>
    public (string Fact, string Name)[] Loose { get; set; } = [];
    /// <summary>How many of them are out.</summary>
    public int Thrown { get; private set; }
    /// <summary>What there is to photograph: the place, how large it is, and what the notebook calls it.</summary>
    public (Vector3 At, float Size, string Name)[] Sights { get; set; } = [];
    /// <summary>The best plate of each sight so far, from 0 to 1.</summary>
    public float[] Plates { get; private set; } = [];
    /// <summary>What clings to the wings is black and alive, not ice. The wheel throws it off all the same.</summary>
    public bool Black { get; set; }
    /// <summary>What runs beside the plane on the snow and throws itself at it.</summary>
    public Racer? Racer { get; set; }
    /// <summary>What has crept onto the plane while it stood, and holds it.</summary>
    public Clings? Clings { get; set; }
    /// <summary>The round mirror at the frame of the left window.</summary>
    public Mirror Mirror { get; } = new();
    /// <summary>How far the head is turned to the side, in radians: 0 ahead, below 0 to the left.</summary>
    public float Turned => (float)_yaw;
    /// <summary>How hard somebody else pulls at the wheel, from 0 to 1. A hand on him pushes him off, and then only one is left for the wheel.</summary>
    public float Grab { get; private set; }
    /// <summary>He throws his weight on it now. In between he draws breath, and that is the time to push.</summary>
    public bool Heaves => Grab > 0 && _tugs % Tug < 62;
    /// <summary>The right hand has left the wheel and pushes him.</summary>
    public bool Shoves { get; private set; }
    private const int Tug = 104; private float _side; private int _shutter, _tugs;
    /// <summary>How far frost has closed over the glass, from 0 to 1. Breath makes it grow, and it stays.</summary>
    public float Rime { get; set; } = .2f;
    /// <summary>The hole that a mitten has rubbed into it before the pilot. It closes again in a good minute.</summary>
    public float Hole { get; private set; }
    /// <summary>How strongly the sun comes in from ahead and melts the frost, from 0 to 1.</summary>
    public float Sun { get; set; }
    /// <summary>How deep the plane is in a cloud, from 0 to 1. Then frost comes only out of clouds and leaves behind them. Null for frost that always grows.</summary>
    public float? Cloud { get; set; }
    /// <summary>The way itself is a steady climb along rising air, and nobody has to circle on it.</summary>
    public bool Straight { get; set; }
    /// <summary>How far below its way a climbing plane is, in metres. Then something has to go overboard.</summary>
    public Func<Vector3, float>? Lags { get; set; }
    /// <summary>Something else to draw on this stretch.</summary>
    public Action<Scene, Sight>? Shows { get; set; }
    /// <summary>Rock that is not part of the ground, asked for a point.</summary>
    public Func<Vector3, bool>? Rock { get; set; }
    private float Blind => Rime * (1 - Hole);
    /// <summary>The right hand is at the glass now, from 0 to 1.</summary>
    public float Rubs { get; private set; }
    private void Rub(World world, bool holds)
    {
        bool rubs = holds && Hole < .98f && Rime > .3f; Rubs += Math.Clamp((rubs ? 1 : 0) - Rubs, -.06f, .06f); var plane = Plane; float cold = plane.Grounded ? .3f : 1 + plane.Ice; Rime = Cloud is { } cloud ? cloud > .15f ? MathF.Min(1, Rime + World.Dt / 11 * cloud) : MathF.Max(Sun > 0 ? .10f : .26f, Rime - World.Dt * (Sun > 0 ? .12f : Rubs > .8f ? .24f : .07f)) : Sun > 0 ? MathF.Max(.10f, Rime - World.Dt * Sun / 9) : MathF.Min(1, Rime + World.Dt / 150 * cold);
        if (Rubs < .8f) Hole = MathF.Max(0, Hole - World.Dt / 80 * cold); else { Hole = MathF.Min(1, Hole + World.Dt / 2.4f); if (world.Tick % 22 == 0) world.Say("rub", world.Hero.Eye, strength: .5f, who: "hero", what: "glass"); }
        // One hand holds only half as well, and the wheel wants to go where the air pushes it.
        if (Rubs > .3f && Yours) { plane.Bank = Math.Clamp(plane.Bank * .62f + Math.Clamp(plane.Twist * .05f, -.3f, .3f), -1, 1); plane.Pull *= .7f; }
    }
    /// <summary>He takes hold of the wheel and tears it to a side: -1 left, 1 right.</summary>
    public void Seize(World world, float side) { (Grab, _side, _tugs) = (1, side, 0); world.Say("grab", Plane.At, strength: 1, who: "danforth"); }

    private void Struggle(World world, in PlayerCommand command)
    {
        // Who pushes against his whole weight gets nowhere and steers with one hand. Between two pulls it takes little.
        Shoves = false; if (Grab <= 0) return; var plane = Plane; bool pushes = Shoves = (command.Held & PlayerButtons.Interact) != 0, heaves = Heaves; if (_tugs > 0 && _tugs % Tug == 0) world.Say("grab", plane.At, strength: Grab, who: "danforth"); _tugs++; Grab = MathF.Max(0, Grab - World.Dt / (!pushes ? 14 : heaves ? 5 : 1.0f));
        float pull = _side * (heaves ? .62f + .25f * Aloft.Noise(world.Tick * .05f, 5, 0) : .12f) * MathF.Min(1, Grab * 3); plane.Bank = Math.Clamp(plane.Bank * (pushes ? .55f : .8f) + pull, -1, 1); plane.Pull = Math.Clamp(plane.Pull * (pushes ? .6f : .85f) - .12f * MathF.Min(1, Grab * 3), -1, 1);
        if (Grab <= 0) { Shoves = false; world.Say("let-go", plane.At, who: "danforth"); }
    }

    private readonly Freight _freight = new(); private int _throws;
    private bool Heavy => Thrown < Loose.Length && (Lags != null ? Lags(Plane.At) > 25 : Plane.At.Y < _route[^1].Y - 60 && Plane.At.Z - _route[^1].Z is < 4500);
    private void Throw(World world)
    {
        if (Thrown >= Loose.Length) return; var (fact, name) = Loose[Thrown++]; world.Know(fact); Plane.Ceiling += 170; Plane.Velocity += new Vector3(0, 1.8f, 0); _freight.Throw(name, Plane); _throws = 70; world.Say("throw", Plane.At, -Vector3.UnitY, 1, "plane", name);
    }

    // A plate is good when the thing fills it and the plane is still: low, slow and level, over roofs that nobody knows.
    private void Expose(World world)
    {
        if (_shutter > 0) return; _shutter = 100; var hero = world.Hero; if (Plates.Length != Sights.Length) Plates = new float[Sights.Length]; int best = -1; float good = 0;
        for (int i = 0; i < Sights.Length; i++)
        {
            var way = Sights[i].At - hero.Eye; float far = Exact.Length(way); if (Exact.Dot(way, hero.Forward) < far * .86f) continue;
            float near = Math.Clamp(1.45f - far / (Sights[i].Size * 3.2f), 0, 1), still = 1 - .6f * MathF.Min(1, Exact.Length(Plane.Spin) * 2.2f + Plane.Shudder), it = near * still; if (it > good) (best, good) = (i, it);
        }
        if (best >= 0 && good > Plates[best]) Plates[best] = good; world.Say("plate", hero.Eye, hero.Forward, good, "hero", best < 0 ? null : Sights[best].Name);
    }

    private float _long, _along; private bool _lands, _flew, _over; private int _done, _still;
    /// <summary>The role goes on after the last point, so that the next beat can <see cref="Send"/> the same plane somewhere else.</summary>
    public bool Stays { get; init; }
    /// <summary>The flight has arrived.</summary>
    public Func<bool> There() => () => _over;
    /// <summary>Metres of the field on which it lands, if it begins with an edge, or zero.</summary>
    public float Strip { get; set; }
    /// <summary>Whoever flies by himself has to come down, does not see the ground, and falls onto it at this speed, in metres per second.</summary>
    public float Drops { get; set; }
    /// <summary>Go on along another route with the same plane, as it is.</summary>
    public void Send(World world, params Vector3[] way) { _route = way; (_along, _done, _over, _still) = (0, 0, false, 0); Measure(world); }
    private void Measure(World world) { _long = 0; for (int i = 1; i < _route.Length; i++) _long += Exact.Length(_route[i] - _route[i - 1]); var ground = world.Level.Ground; _lands = ground != null && _route[^1].Y - ground.Height(_route[^1].X, _route[^1].Z) < 12; }
    private Vector3 _wasAt; private Quaternion _wasTurn = Quaternion.Identity;

    public override void Begin(World world)
    {
        var ground = world.Level.Ground; Air = new(Sea); Plane = new(new(speed), Air) { Ceiling = Ceiling, Fuel = Fuel, Endurance = Endurance }; bool stands = ground != null && _route[0].Y - ground.Height(_route[0].X, _route[0].Z) < 12;
        Measure(world);
        var way = Point(stands ? 200 : 60) - _route[0]; float flat = MathF.Sqrt(way.X * way.X + way.Z * way.Z); Plane.Place(_route[0], Aloft.Arc(way.X, -way.Z), stands ? 0 : speed, stands ? 0 : Math.Clamp(way.Y / MathF.Max(1, flat), -.3f, .3f), ground); Plane.Throttle = stands ? .1f : .62f; _flew = !stands;
        (_wasAt, _wasTurn) = (Plane.At, Plane.Turn); (_yaw, _pitch) = (0, -.12); See(world); world.Cut = true; world.Say("engine", At, who: "plane");
    }

    public override void Tick(World world, in PlayerCommand command)
    {
        var plane = Plane; var ground = world.Level.Ground; Air.Tick(world); (_wasAt, _wasTurn) = (plane.At, plane.Turn);
        if (Yours) Hold(world, command); else { Lead(world); if (Helps) { Start(world, command); Rub(world, Dead < 0 && (command.Held & PlayerButtons.Interact) != 0); } }
        plane.Tick(ground, !Yours); Plumes.Tick(world, Air, plane.At); _shreds.Tick(); _freight.Tick(); if (_throws > 0) _throws--; Cockpit.Tick(world, this); Follow(); Weather(world); Clings?.Tick(world, plane); Mirror.Tick(this); Hears?.Invoke(world); Racer?.Tick(world, this); if (!ReferenceEquals(world.Role, this)) return;
        // A hose from the engines keeps the cabin just warm enough, as long as they run.
        world.Needs.Warm(.22f * plane.Give);
        // The head turns in the cabin, and the cabin turns in the world.
        _yaw = Math.Clamp(command.AbsoluteLook ? command.LookX - plane.Heading : _yaw + command.LookX, -2.6, 2.6); _pitch = Math.Clamp(command.AbsoluteLook ? command.LookY : _pitch + command.LookY, -1.2, 1.2); See(world);
        while (_done < Along.Length && Share >= Along[_done].Share) Along[_done++].Do(world, this);
        if (!ReferenceEquals(world.Role, this)) return;
        if (Yours) for (int s = 0; s < 2; s++) if (plane.Skis[s] > _bent[s] + .12f) { _bent[s] = plane.Skis[s]; world.Say("ski", plane.At, Vector3.UnitY, .5f + plane.Skis[s], "plane", s == 0 ? "left" : "right"); }
        if (plane.Knock > .8f) world.Say("touch", plane.At, Vector3.UnitY, plane.Knock / 5, "plane"); if (Yours) { Scrape(world, ground); Crash(world, ground); }
        if (!plane.Grounded && plane.Over > 6) _flew = true; bool stands = plane.Grounded && Exact.Length(plane.Velocity) < 1.6f; _still = stands && _flew ? _still + 1 : 0; float far = Flat(plane.At, _route[^1]);
        bool there = _lands ? _still > 40 && (Share > .9f || far < 900) || !Yours && Share >= .999f && plane.Over < 40 : plane.At.Y > _route[^1].Y - Low && (Share > .5f && far < Near || Share >= .999f);
        if (there && !_over) { _over = true; Landed = _lands; if (Stays) return; world.Veil(() => { if (!ReferenceEquals(world.Role, this)) return; var hero = world.Hero; hero.Feet = _route[^1]; hero.Yaw = plane.Heading; hero.Roll = 0; world.Be(new Walk(), cut: true); }); }
    }
    private readonly float[] _bent = [0, 0];
    /// <summary>The left ski is bent from an earlier landing.</summary>
    public void Bend(float much) => _bent[0] = Plane.Skis[0] = much;
    public override void End(World world) => world.Say("engine-off", At, who: "plane");

    private static float Flat(Vector3 a, Vector3 b) { float x = a.X - b.X, z = a.Z - b.Z; return MathF.Sqrt(x * x + z * z); }

    // Rock, houses and snow break a plane that meets them too hard.
    private void Crash(World world, Terrain? ground)
    {
        var plane = Plane; bool hits = plane.Knock > (Racer != null ? 9 : 6.5f) || plane.Grounded && (MathF.Abs(plane.Roll) > .5f || plane.Nose < -.35f) || ground != null && plane.Over < (plane.Snow == null ? .6f : .1f);
        if (!hits && _flew && !plane.Grounded) { var lift = new Vector3(0, plane.Over < 6 ? 1.2f : 0, 0); hits = Meets(world, _wasAt + lift, plane.At + lift + Exact.Scale(plane.Velocity, World.Dt * 2) + Exact.Scale(plane.Ahead, plane.Over < 6 ? 2 : 5)) || Rock?.Invoke(plane.At) == true; } if (hits) { world.Say("crash", plane.At, Vector3.UnitY, 3, "plane"); world.Lose("crashed"); }
    }
    // The ends of the wing are eleven metres away, and rock takes hold of them. Once is a scar, twice is the end.
    private void Scrape(World world, Terrain? ground)
    {
        var plane = Plane; if (plane.Grounded || !_flew) return; for (int s = 0; s < 2; s++)
        {
            float side = s * 2 - 1; var way = Exact.Rotate(new Vector3(side, 0, 0), plane.Turn); var tip = plane.At + Exact.Scale(way, 11.4f); bool hits = ground != null && plane.High(ground, tip.X, tip.Z) > tip.Y || Meets(world, plane.At + Exact.Scale(way, 3), tip) || Rock?.Invoke(tip) == true; if (!hits) continue; _shreds.Strike(plane.At + Exact.Rotate(new Vector3(side * 11.4f, 1.42f, -1), plane.Turn), plane.Velocity, Exact.Scale(way, -1));
            plane.Scars[s] += .020f; plane.Velocity -= Exact.Scale(way, .85f); plane.Spin += new Vector3(0, -side * .012f, side * .035f); if (world.Tick % 5 == 0) world.Say("scrape", tip, Exact.Scale(way, -1), MathF.Min(1, plane.Scars[s]), "plane", s == 0 ? "left" : "right"); if (plane.Scars[s] >= 1) { world.Say("crash", tip, Vector3.UnitY, 3, "plane"); world.Lose("crashed"); }
        }
    }
    // Something solid stands between two points. Where the snow is known better than the coarse ground knows it, the ground alone does not count.
    private bool Meets(World world, Vector3 from, Vector3 to) => world.Level.Rigid.CastRay(from, to, out var hit, Still) && (Plane.Snow == null || world.Level.Ground is { } g && MathF.Abs(hit.Point.Y - g.Height(hit.Point.X, hit.Point.Z)) > .3f);
    private static readonly RigidFilter Still = new() { Dynamic = false };

    // ---- The controls

    /// <summary>A wind from below carries the plane: its nose goes up by itself, the engines fall back, and nothing is asked of the pilot.</summary>
    public bool Carried { get; set; }
    /// <summary>Whether no hint is on the screen for a while.</summary>
    public bool Quiet { get; set; }

    private int _rock, _since; private float _stickX, _stickY, _prime; private bool _primes; private int _coughs;
    /// <summary>How full the pump of a dead engine is, from 0 to 1, while the player works it. Between .55 and .8 the engine starts, and each try that fails warms it and makes that easier.</summary>
    public float Prime => _prime;
    /// <summary>The engine that can be started now, or -1.</summary>
    public int Dead { get { if (Rests) return -1; for (int i = 0; i < 3; i++) if (!Plane.Engines[i].Runs && Plane.Engines[i].Health > 0 && Plane.Fuel > 0) return i; return -1; } }

    /// <summary>It stands after its landing, and the pilot switches the engines off, one after the other.</summary>
    public bool Rests { get; set; }
    /// <summary>The engines still run.</summary>
    public bool Loud => Plane.Engines.Any(e => e.Runs);
    private void Switch(World world, in PlayerCommand command)
    {
        if ((command.Pressed & PlayerButtons.Interact) == 0 || !Loud) return; int e = Array.FindLastIndex(Plane.Engines, x => x.Runs); (Plane.Engines[e].Runs, Plane.Engines[e].Cough) = (false, 0); world.Say(Loud ? "engine-fail" : "engine-off", Plane.At, who: "plane", what: e.ToString());
    }
    /// <summary>The first flight of the player: he is told how to turn and what the engines can bear, each until he has done it.</summary>
    public bool Teaches { get; init; }
    private (string, string)? _lesson; private int _lasts, _leans; private bool _walks;
    private void Learn(World world)
    {
        var p = Plane; bool lands = _lands && _long - _along < 1500; if ((MathF.Abs(p.Roll) > .20f || p.Over < 300 && _leans > 0) && !p.Grounded && _flew) _leans++; if (--_lasts > 0 && !(_lesson?.Item1 == "less" && p.Throttle < .72f)) return; (_lesson, _lasts) = (null, 10); if (Racer != null && p.Grounded) return;
        var (back, forward) = world.Settings.Upside ? ("forward", "back") : ("back", "forward");
        if (_lands && _flew && Strip > 0 && _long - _along < Strip) { if (p.Throttle > .15f) _lesson = ("less", p.Grounded ? "Less power, she slides far" : "Less power, let her sink"); return; }
        if (p.Grounded || !_flew) { if (!_flew && p.Grounded) _lesson = p.Throttle < .85f ? ("more", "Full power") : p.Speed > p.Slowest * 1.05f ? (back, "Pull her up") : null; return; }
        // Rough air alone is no reason to say anything, but a wing that gives up or snow that comes closer is.
        bool rises = !lands && p.Velocity.Y < 12 && world.Level.Ground is { } g && p.At.Y + p.Velocity.Y * 2.5f < p.High(g, p.At.X + p.Velocity.X * 2.5f, p.At.Z + p.Velocity.Z * 2.5f);
        if (rises || !lands && p.Velocity.Y < -3 && p.Over < -p.Velocity.Y * 5) (_lesson, _lasts) = ((back, "Pull her up"), 50);
        else if (p.Stalled) (_lesson, _lasts) = (p.Pull > .3f ? (back, "Too steep. Let go of the wheel") : p.Throttle < .85f ? ("more", "More power") : (forward, "Too slow. Push the nose down"), 70);
        else if (p.Engines.Any(e => e.Runs && e.Heat > .99f)) (_lesson, _lasts) = (("less", "Less power, before the engines burn"), 90); else if (Teaches && p.Over > 25 && _leans < 240) _lesson = ("lean", "Lean to turn");
    }
    // A key knows only all or nothing. A tap leans a little, and only who holds on throws the whole weight into it.
    private static float Leans(float now, float to, float step, float soft)
    {
        bool key = MathF.Abs(to) is > .999f or > .7071f and < .7072f, beyond = key && now * to >= 0 && MathF.Abs(now) >= soft && MathF.Abs(now) < MathF.Abs(to); if (key && now * to >= 0 && MathF.Abs(now) < soft) return MathF.CopySign(MathF.Min(soft, MathF.Abs(now) + step), to); return now + Math.Clamp(to - now, beyond ? -.010f : -step, beyond ? .010f : step);
    }
    private void Hold(World world, in PlayerCommand command)
    {
        if (Rests) { Switch(world, command); (Plane.Throttle, Plane.Bank, Plane.Pull, Plane.Against) = (0, 0, 0, 0); return; }
        var plane = Plane; float x = (float)command.MoveX, y = -(float)command.MoveY; if (world.Settings.Upside) y = -y;
        // Whoever comes from walking holds forward to go. On the snow that means power, and it does not press the nose down before he has let go of it.
        bool goes = command.MoveY > .3; if (goes && plane.Grounded && !_flew) _walks = true; else if (!goes) _walks = false; if (_walks) y = MathF.Max(0, y); Learn(world);
        // Hands move a heavy wheel, not a switch.
        _stickX = Leans(_stickX, x, .07f, .55f); _stickY = Leans(_stickY, y, .06f, .42f); plane.Bank = _stickX; plane.Pull = _stickY;
        bool more = (command.Held & (PlayerButtons.Sprint | PlayerButtons.Fire)) != 0 || _walks && plane.Grounded, less = (command.Held & (PlayerButtons.Crouch | PlayerButtons.Aim)) != 0; // With a soft rudder the outer engine is the rudder: power and a lean push her around.
        float lack = (_stickX * .98f - plane.Roll) * 1.8f; bool turns = plane.Soft > .3f && more && MathF.Abs(lack) > .18f; plane.Against += Math.Clamp((turns ? Math.Clamp(lack, -1, 1) : 0) - plane.Against, -.09f, .09f); if (!turns) plane.Throttle = Math.Clamp(plane.Throttle + (more ? .010f : 0) - (less ? .010f : 0), 0, 1);
        if (Carried) { plane.Throttle += Math.Clamp(.24f - plane.Throttle, -.012f, .012f); plane.Pull = Math.Clamp((.20f - plane.Nose) * 3.2f - plane.Spin.X * 1.5f + _stickY * .25f, -.6f, .6f); plane.Bank = _stickX * .4f; } Shake(world, x, y); if (Grab > 0) Struggle(world, command); else Start(world, command); Rub(world, Grab <= 0 && Dead < 0 && (command.Held & PlayerButtons.Interact) != 0);
        if (_shutter > 0) _shutter--; if ((command.Pressed & PlayerButtons.Use) != 0) { if (Sights.Length > 0) Expose(world); else Throw(world); }
    }

    // Ice breaks off when the stick is thrown from one side to the other.
    private void Shake(World world, float x, float y)
    {
        _since++; int now = MathF.Abs(x) > .6f ? x > 0 ? 1 : 2 : 0; if (now == 0 || now == _rock) return;
        if (Clings is { } clings && _rock != 0 && _since < 60 && clings.Skis + clings.Wings > 0) { clings.Rock(world, Plane, now == 1 ? 1 : -1); if (Plane.Grounded) { Plane.Spin += new Vector3(0, 0, x > 0 ? -.55f : .55f); world.Hero.Shake = MathF.Max(world.Hero.Shake, .2f); world.Say("touch", Plane.At, Vector3.UnitY, .4f, "plane"); } }
        if (_rock != 0 && _since < 45 && Plane.Ice > .02f) { float off = MathF.Min(Plane.Ice, .05f + Plane.Ice * .16f); Plane.Ice -= off; _shreds.Break(Plane, off); Plane.Spin += new Vector3(.03f, 0, x > 0 ? -.06f : .06f); world.Say("ice-off", Plane.At, Vector3.UnitY, off * 6, "plane"); }
        (_rock, _since) = (now, 0);
    }

    private void Start(World world, in PlayerCommand command)
    {
        int dead = Dead; bool holds = (command.Held & PlayerButtons.Interact) != 0; if (dead < 0) { (_prime, _primes) = (0, false); return; }
        if (holds) { if (!_primes && _prime > .02f) return; _primes = true; _prime = MathF.Min(1, _prime + World.Dt / 1.7f); if (world.Tick % 12 == 0) world.Say("prime", Plane.At, strength: _prime, who: "plane", what: dead.ToString()); return; }
        if (_primes) { _primes = false; var e = Plane.Engines[dead]; float warm = .05f * Math.Min(3, _coughs); if (_prime >= .55f - warm && _prime <= .8f + warm) { _coughs = 0; (e.Runs, e.Cough, _prime) = (true, 70, 0); e.Heat = MathF.Max(.2f, e.Heat); world.Say("engine-start", Plane.At, who: "plane", what: dead.ToString()); } else { _coughs++; world.Say("engine-cough", Plane.At, who: "plane", what: dead.ToString()); } }
        _prime = MathF.Max(0, _prime - World.Dt / 1.2f);
    }

    private void Weather(World world)
    {
        var plane = Plane; if (Icing > 0 && !plane.Grounded) plane.Ice = MathF.Min(1, plane.Ice + Icing * World.Dt); else plane.Ice = MathF.Max(0, plane.Ice - World.Dt * .002f);
        if (!Yours && !Helps && plane.Ice > .5f) plane.Ice = .1f; if (plane.Stalled && world.Tick % 40 == 0) world.Say("stall", plane.At, who: "plane"); if (plane.Shudder > .3f && world.Tick % 6 == 0) world.Say("shudder", plane.At, strength: plane.Shudder, who: "plane");
    }

    // ---- The eyes

    /// <summary>Where the head of the one who looks is, from the middle of the plane's weight. The pilot sits left, a guest right.</summary>
    public static readonly Vector3 Seat = new(-.56f, .62f, -4.15f);
    private double _yaw, _pitch; private Vector3 _head; private CameraPose _pose;

    private Vector3 _neck, _necks; private float _peers;
    private void See(World world)
    {
        var plane = Plane; var hero = world.Hero;
        // The body gives way to every push, and the neck keeps the eyes a little more level than the cabin.
        var push = new Vector3(Math.Clamp(-plane.Load.X, -1, 1) * .05f, Math.Clamp(1 - plane.Load.Y, -1.4f, 1.4f) * .035f, Math.Clamp(-plane.Load.Z, -1, 1) * .05f); _head += (push - _head) * .12f;
        float shake = plane.Shudder * .008f + (plane.Grounded ? MathF.Min(1, plane.Speed / 30) * .005f : 0) + plane.Give * .0006f, t = world.Tick; var jitter = new Vector3(Aloft.Noise(t * .37f, 3, 0), Aloft.Noise(t * .41f, 9, 0), 0) * shake;
        // Whoever looks into the mirror leans toward it.
        float close = Pilot && Yours ? Range.Smooth(.20f, .07f, MathF.Sqrt((float)((_yaw - Mirror.Aside) * (_yaw - Mirror.Aside) + (_pitch - Mirror.Above) * (_pitch - Mirror.Above)))) : 0; _peers += Math.Clamp(close - _peers, -.03f, .03f); float peers = _peers * _peers * (3 - 2 * _peers);
        // The neck comes after the cabin: a gust throws the horizon first, and the eyes catch it.
        var lag = new Vector3((float)Math.Clamp(-plane.Spin.X * .055, -.05, .05), (float)Math.Clamp(-plane.Spin.Y * .05, -.05, .05), (float)Math.Clamp(-plane.Spin.Z * .10, -.09, .09)); _necks += ((lag - _neck) * 150 - _necks * 15) * World.Dt; _neck += _necks * World.Dt;
        var cabin = Exact.Mul(plane.Turn, Exact.Turn(Vector3.UnitZ, plane.Roll * .22 + _neck.Z)); var ahead = Exact.Rotate(Exact.Direction(_yaw + _neck.Y, _pitch + _neck.X), cabin); var (s, c) = Exact.SinCos(_yaw); var right = Exact.Rotate(new Vector3(c, 0, s), cabin);
        hero.Eye = plane.At + Exact.Rotate(Seat with { X = Pilot ? Seat.X : -Seat.X } + _head + new Vector3(0, -.02f, -.13f) * Rubs + Exact.Scale(Mirror.Middle - Seat, .40f * peers) + jitter, plane.Turn); hero.Feet = plane.At; hero.Speed = 0; float flat = MathF.Max(1e-4f, MathF.Sqrt(ahead.X * ahead.X + ahead.Z * ahead.Z)); hero.Yaw = Aloft.Arc(ahead.X, -ahead.Z); hero.Pitch = Aloft.Arc(ahead.Y, flat);
        var level = new Vector3(-ahead.Z / flat, 0, ahead.X / flat); var up = new Vector3(level.Y * ahead.Z - level.Z * ahead.Y, level.Z * ahead.X - level.X * ahead.Z, level.X * ahead.Y - level.Y * ahead.X); hero.Roll = (float)Aloft.Arc(-Exact.Dot(right, up), Exact.Dot(right, level));
        _pose = new(hero.Eye, hero.Eye + ahead, 1.15f - .20f * peers, hero.Roll);
    }
    public override CameraPose Eyes(World world) => _pose;

    /// <summary>The plane between the last two ticks.</summary>
    public Matrix4x4 Frame(float blend) => Matrix4x4.CreateFromQuaternion(Exact.Lerp(_wasTurn, Plane.Turn, blend)) * Matrix4x4.CreateTranslation(Vector3.Lerp(_wasAt, Plane.At, blend));
    private readonly Shreds _shreds = new();
    public override void Draw(Scene scene, World world, in Sight sight) { Outlook.Cut(scene, world, Frame(sight.Blend), sight); _shreds.Draw(scene, sight); _freight.Draw(scene, sight); Shows?.Invoke(scene, sight); Clings?.Draw(scene, Frame(sight.Blend), sight.Eye, sight); Racer?.Draw(scene, world, sight); Plumes.Draw(scene, sight, world, MathF.Max(world.Air.Snow, Icing * 20)); float back = (1 - sight.Blend) * World.Dt; var at = Frame(sight.Blend); Planes.Draw(scene, at, PlaneLook.Flown, [.. Plane.Engines.Select(e => e.Turns - e.Rate * back)], [.. Plane.Engines.Select(e => e.Rate)], false, Plane.Scars, (world.Tick + sight.Blend) / 60); Cockpit.Draw(scene, world, this, at, sight); Outlook.Sleeves(scene); }

    // The word comes a moment before the pump is full enough, because a hand needs that moment.
    private string Pumping { get { float warm = .05f * Math.Min(3, _coughs); return !_primes ? "Hold to pump fuel to the dead engine" : _prime < .48f - warm ? "Pump" : _prime <= .8f + warm ? "Let go now" : "Too much. Let go, and once more"; } }
    public override IEnumerable<(string, string)> Prompts(World world)
    {
        if (Carried || Quiet) yield break; if (!Yours) { if (Helps && Dead >= 0) yield return ("interact", Pumping); else if (Helps && (Blind > .5f || Rubs > .5f)) yield return ("interact", "Rub the glass clear"); yield break; } if (Grab > 0) { yield return Heaves ? ("move", "Hold the wheel against him") : ("interact", "Push him off, now"); yield break; }
        if (Rests) { if (Loud) yield return ("interact", $"Switch off the {(Plane.Engines[2].Runs ? "right" : Plane.Engines[1].Runs ? "left" : "middle")} engine"); yield break; }
        if (Sights.Length > 0) yield return ("use", _shutter > 0 ? "Wind the plate on" : "Take a photograph"); else if (Heavy) yield return ("use", $"Throw out {Loose[Thrown].Name}, to fly higher");
        if (Dead >= 0) yield return ("interact", Pumping); else if (Plane.Held > 0) yield return Plane.Throttle < .6f ? ("more", "Full power") : ("move", "Throw the wheel left and right to rock her loose"); else if (Plane.Ice > .3f || Clings?.Wings > 0 && Plane.Over > 20) yield return ("move", Black ? "Throw the wheel left and right to shake it off" : "Throw the wheel left and right to break the ice off");
        else if (Plane.Soft > .3f && MathF.Abs(Plane.Against) < .3f && MathF.Abs(Plane.Roll) > .35f) yield return ("more", "Lean and push with the outer engine");
        else if (Blind > .5f && !(Cloud > .3f)) yield return ("interact", "Rub the glass clear with one hand");
        // What the hands have to do now, until they have done it.
        else if (_lesson is { } lesson) yield return lesson;
    }

    // ---- The way

    private Vector3 Point(float along)
    {
        for (int i = 1; i < _route.Length; i++) { float leg = Exact.Length(_route[i] - _route[i - 1]); if (along <= leg || i == _route.Length - 1) return Exact.Lerp(_route[i - 1], _route[i], Math.Clamp(along / leg, 0, 1)); along -= leg; }
        return _route[^1];
    }
    // The nearest place on the route ahead of the last one.
    private void Follow()
    {
        float best = float.MaxValue, at = _along, base1 = 0; for (int i = 1; i < _route.Length; i++)
        {
            var leg = _route[i] - _route[i - 1]; float long1 = Exact.Length(leg), t = Math.Clamp(((Plane.At.X - _route[i - 1].X) * leg.X + (Plane.At.Z - _route[i - 1].Z) * leg.Z) / MathF.Max(1, leg.X * leg.X + leg.Z * leg.Z), 0, 1), along = base1 + t * long1; base1 += long1;
            if (along < _along || along > _along + 1500) continue; float far = Flat(_route[i - 1] + leg * t, Plane.At); if (far < best) (best, at) = (far, along);
        }
        _along = at;
    }

    // ---- Whoever flies by himself

    /// <summary>Fly the route with the same stick, throttle and wings as the player.</summary>
    private void Lead(World world) { var (x, y, power) = Steer(world); Plane.Bank += Math.Clamp(x - Plane.Bank, -.07f, .07f); Plane.Pull += Math.Clamp(y - Plane.Pull, -.06f, .06f); Plane.Throttle += Math.Clamp(power - Plane.Throttle, -.01f, .01f); }

    private Aloft.Column? _lift;
    // The bank, the pull and the power that somebody who knows the way would choose now.
    private (float Bank, float Pull, float Power) Steer(World world)
    {
        var plane = Plane; var v = plane.Velocity; var ground = world.Level.Ground; float pace = MathF.Max(speed * .3f, MathF.Sqrt(v.X * v.X + v.Z * v.Z)), ahead = MathF.Max(120, pace * 4.5f), left = _long - _along; bool starts = !_flew || plane.Grounded && Share < .5f, down = _lands && !starts && (left < (Strip > 0 ? Strip : pace * 9) && plane.Over < 60 || plane.Grounded), hot = plane.Engines.Max(e => e.Heat) > .9f;
        var aim = Point(_along + ahead); if (_along + ahead > _long) aim = _route[^1] + Vector3.Normalize((_route[^1] - _route[^2]) with { Y = _lands ? 0 : _route[^1].Y - _route[^2].Y }) * (_along + ahead - _long); float high = aim.Y - plane.At.Y; if (!_lands && _route[^1].Y > aim.Y) high = MathF.Max(high, MathF.Min(0, _route[^1].Y + 60 - plane.At.Y));
        // Too steep for the engines: find air that rises, and circle in it.
        float need = _route[^1].Y - plane.At.Y; if (_lift == null && !Straight && !starts && !_lands && need > 170 && need > left * .05f) foreach (var c in Air.Columns) if (c.Speed > 2 && Flat(c.Foot, plane.At) < 7000 && (_lift == null || Flat(c.Foot, plane.At) < Flat(_lift.Value.Foot, plane.At))) _lift = c;
        if (_lift is { } lift) { if (need < 15 || need < left * .008f) _lift = null; else { float x = plane.At.X - lift.Foot.X, z = plane.At.Z - lift.Foot.Z, r = MathF.Max(1, MathF.Sqrt(x * x + z * z)), wide = lift.Radius * .55f; if (r > wide * 2.5f) aim = lift.Foot; else { float k = wide / r; aim = new(lift.Foot.X + (x * .55f - z * .84f) * k, 0, lift.Foot.Z + (z * .55f + x * .84f) * k); } high = 200; } }
        var way = aim - plane.At; float flat = MathF.Max(1, MathF.Sqrt(way.X * way.X + way.Z * way.Z));
        // Turn the way over the ground, not the nose, toward the aim. That holds against wind from the side.
        var nose = plane.Ahead; float vx = v.X / pace, vz = v.Z / pace; if (pace < 12) (vx, vz) = (nose.X, nose.Z); float turn = (vx * way.Z - vz * way.X) / flat, same = (vx * way.X + vz * way.Z) / flat; if (same < 0) turn = turn < 0 ? -1 : 1; float bank = Math.Clamp(turn * (plane.Grounded ? 2.5f : 2.2f), -.75f, .75f);
        // Close to the snow a wing that hangs down would touch it.
        if (_lands && !plane.Grounded) { float most = Math.Clamp((plane.Over - 3) / 22, .06f, .75f); bank = Math.Clamp(bank, -most, most); }
        float slow = plane.Slowest; if (starts) return (bank, plane.Speed > slow * 1.12f ? .3f : 0, hot ? .8f : 1);
        // Slower toward a landing. A climb never costs more speed than there is to spare.
        float cruise = _lands ? float.Lerp(MathF.Min(speed, slow * 1.35f), speed, Math.Clamp((left - pace * 26) / (pace * 20), 0, 1)) : speed, wish = Math.Clamp(high / flat * pace, -.22f * pace, MathF.Max(0, (plane.Speed - slow * 1.25f) * .8f)), power = .6f + (cruise - plane.Speed) / speed * 1.8f + (high > 0 ? Math.Clamp(high / flat * pace, 0, 9) * .05f : high / flat * 1.5f);
        if (Drops > 0 && _lands && !starts && !plane.Grounded && Share > .43f) (wish, power) = (plane.Over > 22 ? -14 : -Drops, 0);
        else if (down) { float rises = ground == null ? 0 : plane.High(ground, plane.At.X + v.X, plane.At.Z + v.Z) - plane.High(ground, plane.At.X, plane.At.Z); wish = rises - .6f - (Strip > 0 ? .17f : .11f) * MathF.Max(0, plane.Over - 3); power = plane.Grounded ? 0 : plane.Speed < slow * 1.12f ? .5f : 0; if (left < pace * 2) bank = Math.Clamp(-plane.Roll, -.2f, .2f); if (plane.Grounded) return (bank * .5f, .3f, 0); }
        // Never lower than the ground ahead allows.
        else if (ground != null) for (int i = 1; i <= 3; i++) { float x = plane.At.X + v.X * i * 2.5f, z = plane.At.Z + v.Z * i * 2.5f, least = MathF.Min(70, _lands ? left * .08f : 70) * (_lands && Strip > 0 && left < Strip + 1400 ? .25f : 1) + plane.High(ground, x, z); if (plane.At.Y + v.Y * i * 2.5f < least) { wish = MathF.Max(wish, (least - plane.At.Y) / (i * 2.5f) + 2); power = 1; } }
        float pull = Math.Clamp((wish - v.Y) / pace * 4.2f, -.8f, .9f); if (plane.Speed < slow * 1.12f && !down) (pull, power) = (MathF.Min(pull, -.25f), 1); else if (!down) pull = MathF.Min(pull, (plane.Speed / slow - 1.05f) * 2.2f); return (bank, pull, Math.Clamp(power, 0, hot ? .8f : 1));
    }

    private bool Glances(World world) => Yours && Mirror.Beckons && Grab <= 0 && Rubs <= 0 && world.Talk.Now == null;
    // What has not been photographed yet, or else the next turn of the way.
    public override IEnumerable<Vector3> Marks(World world) => Sights.Length > 0 ? Sights.Where((_, i) => i >= Plates.Length || Plates[i] <= .3f).Select(s => s.At) : _over || Plane == null ? [] : [Point(_along + 900)];
    public override PlayerCommand Guide(World world)
    {
        // Look where it goes, or at the other man while he speaks.
        double look = Math.Clamp(((Glances(world) ? Mirror.Aside : Plane.Held > 0 ? -.10 : Grab > 0 ? .72 : _throws > 20 ? .75 : world.Talk.Now?.Who == Mate && Cloud == null ? .85 : 0) - _yaw) * .1, -.05, .05), tilt = Math.Clamp(((Glances(world) ? Mirror.Above : -.12) - _pitch) * .1, -.05, .05); if (!Yours) return new(LookX: Math.Round(look, 4), LookY: Math.Round(tilt, 4), Held: Helps && (Dead >= 0 ? _primes ? _prime < .66f : _prime < .02f : Rubs > 0 ? Hole < .97f : Blind > .58f) ? PlayerButtons.Interact : 0);
        if (Rests) return new(LookX: Math.Round(look, 4), LookY: Math.Round(tilt, 4), Pressed: Loud && world.Tick % 80 == 0 ? PlayerButtons.Interact : 0);
        var (x, y, power) = Steer(world); var held = power > Plane.Throttle + .02f ? PlayerButtons.Sprint : power < Plane.Throttle - .02f ? PlayerButtons.Crouch : 0; if (Plane.Held > 0 || Clings?.Wings > 0 && Plane.Over > 55) x = world.Tick / 26 % 2 == 0 ? .9f : -.9f; else if (Racer is { Away: not 0 } racer && Plane.Over < 6) x = racer.Away; else if (Plane.Ice > .3f && (!(Cloud > .3f) || Plane.Ice > .4f) && (Plane.Over > 80 || Racer != null && Plane.Grounded && Plane.Speed > 14)) x = world.Tick / 24 % 2 == 0 ? .8f : -.8f;
        if (Plane.Soft > .3f) held = MathF.Abs(x * .98f - Plane.Roll) > .16f ? PlayerButtons.Sprint : held; if (Dead >= 0 && (_primes ? _prime < .66f : _prime < .02f)) held |= PlayerButtons.Interact; if (Grab > 0 && !Heaves) held |= PlayerButtons.Interact; if (Dead < 0 && Grab <= 0 && (Rubs > 0 ? Hole < .97f : Blind > .58f && !(Cloud > .3f)) && (Rubs > 0 || MathF.Abs(x) < .3f)) held |= PlayerButtons.Interact; if (world.Settings.Upside) y = -y; PlayerButtons pressed = (Lags != null ? Heavy && world.Tick % 420 == 0 : _lift != null && Thrown == 0 && world.Tick % 600 == 0) ? PlayerButtons.Use : 0;
        // Look at the next sight and take it when it is close.
        for (int i = 0; i < Sights.Length; i++) { if (i < Plates.Length && Plates[i] > .3f) continue; var there = Sights[i].At - world.Hero.Eye; float far = Exact.Length(there); if (far > Sights[i].Size * 6) continue; var seen = Exact.Rotate(there, Exact.Back(Plane.Turn)); if (seen.Z > far * .6f) continue; look = Math.Clamp((Aloft.Arc(seen.X, -seen.Z) - _yaw) * .15, -.05, .05); tilt = Math.Clamp((Aloft.Arc(seen.Y, MathF.Sqrt(seen.X * seen.X + seen.Z * seen.Z)) - _pitch) * .15, -.05, .05); if (far < Sights[i].Size * 3 && _shutter == 0 && world.Tick % 10 == 0) pressed = PlayerButtons.Use; break; }
        return new(MoveX: Math.Round(x, 3), MoveY: Math.Round(-y, 3), LookX: Math.Round(look, 4), LookY: Math.Round(tilt, 4), Held: held, Pressed: pressed);
    }
}
