using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>Start the engine by its flywheel. The crank comes round, and a pull helps only while it rises. A pull at the wrong time meets the cylinder and kicks.</summary>
internal sealed class Crank(Derrick rig) : Handwork(rig.Hub, "Swing the flywheel")
{
    private float _speed, _kicked; private int _wait, _pull; private int _caught;
    protected override float Near => .72f; protected override float Bows => .8f;
    /// <summary>The crank comes from below: now.</summary>
    public bool Rises { get { float a = rig.Wheel % MathF.Tau; return _speed < .012f || a is > 2.7f and < 4.9f; } }
    private Vector3 Knob { get { var (s, c) = Exact.SinCos(rig.Wheel); return rig.Hub + new Vector3((float)s * .30f, (float)c * .30f, .10f); } }
    protected override void Work(World world, in PlayerCommand command)
    {
        if (_caught > 0) { rig.Rev = MathF.Min(1, rig.Rev + .014f); Share = MathF.Min(1, ++_caught / 70f); return; }
        if (_wait > 0) _wait--; if (_pull > 0) _pull--; float a = rig.Wheel % MathF.Tau; _kicked *= .9f;
        // The piston: it holds against the wheel just before the top, and pushes after it.
        _speed += -.0005f * MathF.Sin(a * 1 + .5f) * (_speed > .02f ? 1 : 0); _speed *= .9965f; if (_speed < .004f && _pull == 0) _speed = 0; rig.Wheel += _speed;
        if (Pressed(command, PlayerButtons.Fire) && _wait == 0)
        {
            _wait = 14; if (Rises) { _speed = MathF.Min(.30f, _speed + .058f); _pull = 16; world.Say("heave", Knob, Vector3.UnitY, .5f + _speed * 2, "hero", "crank"); world.Hero.Feel.Push(new(0, .015f, -.01f), new(.03f, 0, 0)); if (_speed < .16f) world.Say("engine-cough", rig.Engine, Vector3.UnitY, _speed * 4, "drill"); }
            else { _speed *= .45f; _kicked = 1; Flaw(world, "kick", Knob); world.Say("bump", Knob, Vector3.UnitY, 1, "hero", "crank"); }
        }
        if (_speed > .185f) { _caught = 1; rig.Rev = .35f; rig.Shakes = 1; rig.Starts(world); rig.Rattle(world); for (int i = 0; i < 3; i++) world.Say("bump", rig.Engine, Vector3.UnitY, .6f, "drill", "engine"); }
        Share = _caught > 0 ? .02f : 0;
    }
    protected override void Arms(World world, Limbs limbs) { if (_caught > 0) return; var on = _kicked > .3f ? Knob + new Vector3(.10f, .12f, .14f) * _kicked : Knob; limbs.GripWorld(world, false, on, new(0, 0, 1), new(.5f, .8f, .2f), "stick", 6); limbs.GripWorld(world, true, rig.Engine + new Vector3(.10f, .72f, .10f), new(1, 0, 0), new(0, 1, .2f), "loose", 3); }
    public override IEnumerable<(string, string)> Prompts(World world) { if (_caught == 0 && Age > 20) yield return ("fire", _speed < .012f ? "Swing her over" : "Pull while the crank rises"); }
    public override PlayerCommand Guide(World world) => Walk.Toward(world, At) with { Pressed = Age > 40 && _wait == 0 && _pull == 0 && Rises && (_speed < .012f || rig.Wheel % MathF.Tau is > 2.9f and < 4.3f) ? PlayerButtons.Fire : 0 };
}

/// <summary>
/// Lean on Pabodie's drill. Fire puts weight on the bit, aim lifts it. Every layer takes another weight: too little polishes, too much binds, and one feels it
/// in the bar before one hears it. A bit that binds long stops the engine. When a rod is down, the next one goes on.
/// </summary>
internal sealed class Boring(Derrick rig, int rods = 3) : Role
{
    internal enum Phase { Down, Raise, Core, Take, Screw, Stuck, Through }
    public override bool Stands => true;
    public Phase Now { get; private set; } public int Rod { get; private set; }
    /// <summary>From 0 to 1: how far this rod is down, how much the bit binds. And the weight on it, from -.6 to 1.</summary>
    public float Share { get; private set; } public float Bind { get; private set; } public float Weight { get; private set; }
    /// <summary>How often the engine stopped, and whether the bit fell through.</summary>
    public int Stalls { get; private set; } public bool Fell => Now == Phase.Through; public bool Sings => Bind > .45f;
    /// <summary>The core of the second rod is stone. He knocks it out of its tube, turns it in the light, and gives it away: whether he holds it, whether he has seen what is in it, and whether it is gone.</summary>
    public bool Holds { get; private set; } public bool Seen { get; private set; } public bool Gave { get; private set; }
    /// <summary>Somebody stands there and waits for it.</summary>
    public bool Wanted { get; set; }
    private float _roll = 1.9f, _rolled = 1.9f; private int _seen; private static readonly Vector3 Lap = new(0, -.10f, -.47f);
    // The side with the marks is toward his eyes.
    private bool Shows { get { double off = _roll + Derrick.Marks - 1.2; off -= Math.Round(off / Math.Tau) * Math.Tau; return Math.Abs(off) < .4; } }
    private int _tick, _in, _turns, _wait; private Vector3 _from; private float _give; private double _low;

    /// <summary>How much weight the ice takes at a depth before the bit binds.</summary>
    public static float Takes(int rod, float share) => rod switch { 0 => South.Smooth(.52f, .58f, share) * South.Smooth(.80f, .74f, share) is var a ? .96f - .42f * a : 1, 1 => .84f - .48f * MathF.Max(South.Smooth(.22f, .27f, share) * South.Smooth(.42f, .37f, share), South.Smooth(.60f, .65f, share) * South.Smooth(.84f, .79f, share)), _ => .50f - .24f * South.Smooth(.34f, .40f, share) * South.Smooth(.62f, .56f, share) };
    private static readonly float[] Quick = [.125f, .15f, .19f];

    public override void Begin(World world) { var hero = world.Hero; _from = hero.Eye; (hero.Pace, hero.Speed, hero.Crouched) = (default, 0, false); world.Say("grip", rig.At(0, rig.Yoke, 0), default, 1, "hero", "bar"); }
    private void Go(Phase phase) { Now = phase; _in = 0; }

    public override void Tick(World world, in PlayerCommand command)
    {
        var hero = world.Hero; const float dt = World.Dt; _tick++; _in++; float come = Math.Clamp(_tick / 40f, 0, 1); come = come * come * (3 - 2 * come); Turn(world, command, -1.35f, 1.0f, 0, 1.7f); if (_tick < 40 && !command.AbsoluteLook) { double off = -hero.Yaw; off -= Math.Round(off / Math.Tau) * Math.Tau; hero.Yaw += off * .12; hero.Pitch += (-.22 - hero.Pitch) * .08; }
        // The eyes follow the bar down, to where the rod goes into the ice. Whoever looks elsewhere keeps his own way.
        double low = Now is Phase.Take or Phase.Screw ? -.42 : Now == Phase.Core ? -.16 : Now == Phase.Through ? -.75 : -.62 - .34 * Math.Clamp((Derrick.Top - rig.Yoke) / Derrick.Rod, 0, 1); if (_tick == 1) _low = -.22; double was = _low; _low += (low - _low) * .05; if (!command.AbsoluteLook) hero.Pitch += _low - was;
        var bar = rig.At(0, rig.Yoke, 0); bool fire = (command.Held & PlayerButtons.Fire) != 0 && _tick > 34, lift = (command.Held & PlayerButtons.Aim) != 0, use = (command.Pressed & PlayerButtons.Interact) != 0; float want = lift ? -.6f : fire ? 1 : .20f; if (_wait > 0) _wait--;
        switch (Now)
        {
            case Phase.Down:
                Weight += (want - Weight) * (fire ? .035f : .07f); float takes = Takes(Rod, Share), over = Weight - takes; Bind = Math.Clamp(Bind + (over > 0 ? .22f + over * 1.0f : Weight < 0 ? -1.3f : -.5f) * dt, 0, 1);
                float eats = MathF.Max(0, Weight) * (over > 0 ? .55f : 1) * (1 - .6f * Bind) * MathF.Min(1, rig.Rev); Share += Quick[Rod] * eats * dt; rig.Yoke = Derrick.Top - Derrick.Rod * MathF.Min(1, Share) + (Weight < 0 ? .05f * -Weight : 0);
                rig.Rev += (1 - .22f * MathF.Max(0, Weight) - .55f * Bind - rig.Rev) * .08f; rig.Shakes = MathF.Max(rig.Shakes, .10f + .12f * MathF.Max(0, Weight) + .95f * Bind * Bind);
                if (_tick % 5 == 0) { world.Say("drill", rig.At(0, .2f, 0), Vector3.UnitY, .25f + .75f * Bind, "hero", Bind > .3f ? "binds" : "bites"); hero.Feel.Push(new(.002f * MathF.Sin(_tick), .003f + .010f * Bind, .002f), new(.003f + .016f * Bind, .010f * Bind * MathF.Sin(_tick * 1.7f), .012f * Bind * MathF.Cos(_tick))); hero.Noise = MathF.Max(hero.Noise, 40); }
                if (eats > .12f && _tick % 6 == 0) rig.Chips(world, Rod == 0 ? Share > .5f ? 1 : 0 : Rod == 1 ? 1 : 2, eats); if (_tick % 21 == 0 && Bind > .3f) world.Say("creak", bar, Vector3.UnitY, Bind, "drill", "steel");
                if (Bind >= 1) { Stalls++; Weight = 0; rig.Rev = 0; rig.Shakes = 2.4f; world.Say("stall", bar, Vector3.UnitY, 1, "hero", "drill"); rig.Dies(world); world.Say("wrench", bar, Vector3.UnitY, 1, "hero", "bar"); rig.Rattle(world); hero.Stumble(.7f, .9f); hero.Feel.Push(new(.06f, -.03f, .03f), new(.03f, -.16f, .16f)); _give = 0; Go(Phase.Stuck); break; }
                if (Rod == rods - 1 && Share > .88f) { rig.Rev = 1.7f; rig.Shakes = 1.6f; world.Say("drop", rig.At(0, .1f, 0), -Vector3.UnitY, 1.4f, "drill", "hollow"); world.Say("clatter", rig.At(0, .2f, 0), Vector3.UnitY, 1, "drill", "steel"); hero.Feel.Push(new(0, -.12f, -.05f), new(-.16f, .02f, .03f)); hero.Stumble(.5f, .6f); Go(Phase.Through); break; }
                if (Weight > .05f && _tick % 6 == 0) world.Say("bores", rig.At(0, .2f, 0), Vector3.UnitY, Weight, "drill");
                if (Share >= 1) { Rod++; Weight = Bind = 0; world.Say("click", bar, Vector3.UnitY, 1, "hero", "clutch"); Go(Phase.Raise); }
                break;
            case Phase.Stuck:
                // Take the weight off, and she frees herself. Then somebody has to swing the wheel again, and that is Pabodie.
                _give = lift ? _give + dt : MathF.Max(0, _give - dt * .5f); if (_give > 0 && _in % 14 == 0) { world.Say("strain", bar, Vector3.UnitY, .7f, "hero", "bar"); rig.Shakes = .4f; } if (_give < .8f) { _in = 0; break; }
                Bind = MathF.Max(0, Bind - dt); if (_in == 40) { rig.Starts(world); rig.Shakes = .8f; } if (_in > 40) rig.Rev = MathF.Min(1, rig.Rev + .012f); if (_in > 110) { Bind = 0; Go(Phase.Down); } break;
            case Phase.Raise:
                rig.Next = 0; rig.Rev += (.45f - rig.Rev) * .05f; float up = Math.Clamp((_in - 12) / 74f, 0, 1); up = up * up * (3 - 2 * up); rig.Yoke = Derrick.Top - Derrick.Rod * (1 - up); if (_in % 24 == 12) world.Say("rope", rig.At(0, 3, 0), Vector3.UnitY, .7f, "drill", "creak"); if (_in == 60) rig.Rev = 0.0f; if (_in == 58) { world.Say("click", rig.Engine, Vector3.UnitY, 1, "drill", "clutch"); } if (_in > 60) { rig.Next = 1; rig.Rev = 0; } if (_in == 62 && Rod == 2) rig.Tube = true; if (_in > 90) { Share = 0; Go(Rod == 2 ? Phase.Core : Phase.Take); } break;
            case Phase.Core:
                _rolled = _roll; if (!Holds && !Gave) { if (use) { Holds = true; rig.Tube = false; _in = 0; world.Say("knock", rig.At(0, 1.2f, 0), Vector3.UnitY, 1, "hero", "steel"); world.Say("take", rig.At(0, 1.0f, .1f), Vector3.UnitY, 1, "hero", "stone"); } break; }
                if (Holds) { if (fire) { _roll += .021f; if (_tick % 26 == 0) world.Say("scrape", hero.Eye, -Vector3.UnitY, .12f, "hero", "stone"); } if (Shows && ++_seen > 34) Seen = true; if (use && Wanted && _in > 50) { Holds = false; Gave = true; _in = 0; world.Say("set", hero.Eye, Vector3.UnitY, .5f, "hero", "stone"); } } else if (_in > 95) Go(Phase.Take); break;
            case Phase.Take:
                if (rig.Next <= 1 && !use) break; if (rig.Next <= 1) { world.Say("take", rig.At(-.62f, 1.1f, .18f), Vector3.UnitY, 1, "hero", "steel"); _in = 0; } rig.Next = MathF.Min(2, 1.001f + _in / 34f); if (rig.Next >= 2) { world.Say("clatter", rig.At(0, Derrick.Top - Derrick.Rod, 0), Vector3.UnitY, .7f, "hero", "steel"); _turns = 0; _wait = 0; Go(Phase.Screw); } break;
            case Phase.Screw:
                if (use && _wait == 0 && _turns < 4) { _turns++; _wait = 20; world.Say("scrape", rig.At(0, Derrick.Top - Derrick.Rod, 0), Vector3.UnitY, .35f, "hero", "thread"); hero.Feel.Push(new(.01f, 0, 0), new(0, .03f, -.03f)); } rig.Next = MathF.Min(2.99f, 2 + (_turns - _wait / 20f) / 4);
                if (_turns == 4 && _wait == 0) { rig.Next = 3; rig.Rods++; world.Say("knock", bar, Vector3.UnitY, 1, "hero", "steel"); world.Say("engine", rig.Engine, Vector3.UnitY, 1, "drill"); rig.Rev = .3f; rig.Shakes = .6f; Go(Phase.Down); } break;
            case Phase.Through:
                // It fell into nothing. The engine races until Pabodie closes the cock, and then one hears how quiet it is.
                rig.Yoke += (Derrick.Top - Derrick.Rod - rig.Yoke) * .3f; Weight = 0; Bind = 0; if (_in == 75) rig.Dies(world); if (_in > 75) rig.Rev = MathF.Max(0, rig.Rev - .016f); if (_in > 190) { world.Say("release", bar, default, .6f, "hero", "bar"); world.Be(new Walk()); } break;
        }
        var stand = rig.Stand; float bow = Math.Clamp((Derrick.Top - rig.Yoke) * .42f, 0, .5f); var eye = stand + new Vector3(0, Hero.EyeHeight - bow, -.10f * bow); hero.Eye = Lerp(_from, eye, come) + new Vector3(0, .0015f * rig.Shakes * MathF.Sin(_tick * 2.3f), 0); hero.Feet = stand; hero.Speed = 0; Hands(world);
    }
    private void Hands(World world)
    {
        var limbs = world.Hero.Limbs; if (Now == Phase.Core) { if (Holds) foreach (bool left in (bool[])[true, false]) { float m = left ? -1 : 1; limbs.Reach(left, Lap + new Vector3(m * .19f, -.054f, .03f), new(-.35f * m, .15f, -1), new(m * .15f, -1, .1f), "flat", 3); } else if (!Gave) limbs.GripWorld(world, false, rig.At(.05f, 1.02f, .02f), Vector3.UnitY, new(.5f, 0, .8f), "loose", 4); return; }
        bool off = Now is Phase.Take or Phase.Screw || Now == Phase.Through && _in > 150; if (Now == Phase.Take && rig.Next <= 1) { limbs.GripWorld(world, true, rig.At(-.56f, 1.38f, .20f), Vector3.UnitY, new(-.3f, 0, .9f), "loose", 3); return; }
        if (off && Now != Phase.Through) { float t = Now == Phase.Screw ? 1 : rig.Next - 1, y = Derrick.Top - .13f + (t < 1 ? .05f : 0); var low = rig.At(-.62f * (1 - t), y - .82f, .18f * (1 - t)); float swing = Now == Phase.Screw && _wait > 0 ? 1.2f - 2.4f * _wait / 20f : -1.2f; var (s, c) = Exact.SinCos(swing); limbs.GripWorld(world, true, low + new Vector3(0, .42f, 0), Vector3.UnitY, new(-.5f, 0, .8f), "stick", 4); limbs.GripWorld(world, false, low + new Vector3(.045f, 0, .03f), Vector3.UnitY, new((float)s, 0, (float)c), "stick", 5); return; }
        if (off) return; foreach (bool left in (bool[])[true, false]) { float m = left ? -1 : 1; limbs.GripWorld(world, left, rig.At(m * .40f, rig.Yoke + .024f, .026f) + new Vector3(0, .008f * rig.Shakes * MathF.Sin(_tick * 1.9f), .008f * rig.Shakes * MathF.Cos(_tick * 2.6f)), new(-m, 0, 0), new(0, .75f, .6f), "stick", 6); }
    }
    public override void Draw(Scene scene, World world, in Sight sight) { world.Hero.Limbs.Draw(scene, world, sight); if (Holds) Derrick.DrawCore(scene, 2, Matrix4x4.CreateRotationX(float.Lerp(_rolled, _roll, sight.Blend)) * Matrix4x4.CreateTranslation(Lap) * world.Hero.Sway(sight), true); }
    public override IEnumerable<(string, string)> Prompts(World world)
    {
        if (_tick < 34) yield break; switch (Now)
        {
            case Phase.Down: if (Bind > .45f) yield return ("aim", "She binds. Lift!"); else if (Rod == 0 && Share < .5f || Weight < .3f && _tick % 600 > 420) yield return ("fire", "Lean on her"); break;
            case Phase.Core: if (Gave) break; if (!Holds) yield return ("interact", "Knock the core out"); else { if (!Seen) yield return ("fire", "Turn it in the light"); if (Wanted && _in > 50) yield return ("interact", "Give it to Atwood"); } break;
            case Phase.Stuck: if (_give < .8f) yield return ("aim", "Stuck. Lift with both hands"); break; case Phase.Take: if (rig.Next <= 1) yield return ("interact", "Take the rod"); break; case Phase.Screw: if (_turns < 4) yield return ("interact", "Screw it on"); break;
        }
    }
    public override PlayerCommand Guide(World world)
    {
        var look = Walk.Toward(world, rig.At(0, .25f, .05f)); if (_tick < 40) return look; return Now switch { Phase.Down => look with { Held = Bind > .35f ? PlayerButtons.Aim : Weight < Takes(Rod, Share + .03f) - .10f ? PlayerButtons.Fire : 0 }, Phase.Stuck => look with { Held = PlayerButtons.Aim }, Phase.Core => Walk.Toward(world, rig.At(.8f, 1.15f, -3)) with { Held = Holds && !Seen ? PlayerButtons.Fire : 0, Pressed = _tick % 12 == 0 && (!Holds && _in > 40 || Seen && Wanted) ? PlayerButtons.Interact : 0 }, Phase.Take or Phase.Screw => look with { Pressed = _tick % 12 == 0 ? PlayerButtons.Interact : 0 }, _ => look };
    }
}

/// <summary>Three cores lie in the trough and belong into the box in their order, the highest first: snow, old ice, stone.</summary>
internal sealed class Cores(Derrick rig) : Handwork(rig.Bench + new Vector3(0, .70f, 0), "Lay the cores into the box")
{
    private int _has = -1, _wait; protected override float Near => .80f; protected override float Reach => 1.2f;
    public override void Begin(World world) { base.Begin(world); rig.Cores ??= [1, 2, 0]; }
    protected override void Work(World world, in PlayerCommand command)
    {
        if (_wait > 0) { _wait--; return; } var cores = rig.Cores!; if (!(Pressed(command, PlayerButtons.Interact) || Pressed(command, PlayerButtons.Fire))) return; if (_has < 0) { int pick = -1; float near = .30f; for (int i = 0; i < 3; i++) if (cores[i] is >= 0 and < 10 && Off(world, rig.Lies(cores[i])) is var o && o < near) (pick, near) = (i, o); if (pick < 0) return; world.Say("take", rig.Lies(cores[pick]), Vector3.UnitY, 1, "hero", pick == 2 ? "stone" : "ice"); _has = pick; cores[pick] = -1; _wait = 16; return; }
        int slot = -1; float best = .30f; for (int k = 0; k < 3; k++) if (!cores.Contains(10 + k) && Off(world, rig.Lies(10 + k)) is var o && o < best) (slot, best) = (k, o); if (slot < 0) return;
        if (slot != _has) { Flaw(world, "knock", rig.Lies(10 + slot)); _wait = 26; return; } cores[_has] = 10 + slot; world.Say("set", rig.Lies(10 + slot), Vector3.UnitY, 1, "hero", _has == 2 ? "stone" : "ice"); _has = -1; _wait = 14; Share = cores.Count(c => c >= 10) / 3f;
    }
    private static readonly Vector3 Load = new(0, -.20f, -.52f);
    protected override void Arms(World world, Limbs limbs) { if (_has < 0) return; foreach (bool left in (bool[])[true, false]) { float m = left ? -1 : 1; limbs.Reach(left, Load + new Vector3(m * .17f, -.052f, .03f), new(-.35f * m, .15f, -1), new(m * .15f, -1, .1f), "flat", 3); } }
    public override void Draw(Scene scene, World world, in Sight sight) { base.Draw(scene, world, sight); if (_has >= 0) Derrick.DrawCore(scene, _has, Matrix4x4.CreateRotationX(sight.Tick * .006f) * Matrix4x4.CreateTranslation(Load) * world.Hero.Sway(sight), true); }
    public override IEnumerable<(string, string)> Prompts(World world) => Share >= 1 ? [] : [("interact", _has < 0 ? "Lift a core" : Flaws > 0 ? "What lay deeper goes further down" : "The highest belongs on top")];
    public override PlayerCommand Guide(World world) { var cores = rig.Cores!; int next = _has >= 0 ? _has : Array.FindIndex(cores, c => c is >= 0 and < 10); if (next < 0) return default; var to = _has >= 0 ? rig.Lies(10 + _has) : rig.Lies(cores[next]); return Walk.Toward(world, to) with { Pressed = Off(world, to) < .05f && Age % 7 == 0 ? PlayerButtons.Interact : 0 }; }
}

/// <summary>Let the charge down into the bore on its wire. Hold use to let the wire run, let go to brake it. A red rag on the wire says when it is deep enough, and it must not land hard.</summary>
internal sealed class Lower(Derrick rig, float deep = 7) : Handwork(rig.At(0, .15f, 0), "Let the charge down")
{
    /// <summary>Metres that are down, and how fast it runs.</summary>
    public float Out { get; private set; } public float Runs { get; private set; } private int _hard;
    protected override float Near => .95f; protected override float Bows => .95f;
    protected override void Work(World world, in PlayerCommand command)
    {
        bool lets = Held(command, PlayerButtons.Interact); Runs = Math.Clamp(Runs + (lets ? .95f : -2.6f) * World.Dt, 0, 2.4f); Out += Runs * World.Dt; if (Runs > .1f && Age % Math.Max(5, (int)(16 - 5 * Runs)) == 0) world.Say("rope", At, -Vector3.UnitY, .15f + .25f * Runs, "hero", "wire"); if (Runs > 1.7f && _hard == 0) { _hard = 90; Flaw(world, "knock", rig.At(0, -.4f, 0)); world.Say("rubble", rig.At(0, -1, 0), Vector3.UnitY, .5f, "charge", "ice"); } if (_hard > 0) _hard--;
        if (Out >= deep) { if (Runs > .75f) { Flaw(world, "thud", rig.At(0, -1, 0)); foreach (var man in world.Beings.OfType<Person>()) man.Act("flinch"); } else world.Say("land", rig.At(0, -1, 0), Vector3.UnitY, .3f, "charge", "ice"); Runs = 0; Share = 1; } else Share = MathF.Min(.99f, Out / deep);
    }
    protected override void Arms(World world, Limbs limbs) { float y = .05f * MathF.Sin(Out * 9); limbs.GripWorld(world, false, Low(y), Vector3.UnitY, new(.7f, 0, .7f), Runs > .05f ? "loose" : "stick", 5); limbs.GripWorld(world, true, Up(y), new(.3f, 1, .4f), new(-.7f, 0, .7f), "stick", 5); }
    // Both hands are on this side of the bore, so that one sees where the wire goes.
    private Vector3 Low(float y) => rig.At(.07f, .40f + y, .30f); private Vector3 Up(float y) => rig.At(-.12f, .52f + y, .40f);
    private static readonly Mesh Rag = Solid.RoundedBox(new(.05f, .035f, .012f), .004f, 2).With(new PbrMaterial(new(.55f, .04f, .03f, 1), 0, .9f));
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        base.Draw(scene, world, sight); float y = .05f * MathF.Sin(Out * 9); Cord.Draw(scene, [rig.At(0, .05f, 0), Low(y), Up(y), rig.At(-.34f, .34f, .46f), rig.At(-.48f, .06f, .52f)], .0045f, -Out);
        // The rag comes up from the coil, through both hands, and is at the mouth when the charge is on the ground.
        float left = deep - Out; if (left is > -.05f and < 1.1f) { var at = left > .62f ? Vector3.Lerp(Up(y), rig.At(-.45f, .06f, .60f), (left - .62f) / .48f) : Vector3.Lerp(rig.At(0, .07f, 0), Up(y), MathF.Max(0, left) / .62f); scene.Batches.Add(new(Rag, [new(Matrix4x4.CreateRotationY(Out * 3) * Matrix4x4.CreateTranslation(at), Vector4.One)]) { Id = "work" }); }
        if (Out < .5f) for (int i = 0; i < 3; i++) { var (s, c) = SinCos(i * Math.Tau / 3); Bar(scene, Stick, rig.At((float)s * .019f, .12f - Out, (float)c * .019f), rig.At((float)s * .019f, .34f - Out, (float)c * .019f), .016f); }
    }
    private static readonly Mesh Stick = Solid.Cylinder(1, 1, 14).With(new PbrMaterial(new(.45f, .16f, .09f, 1), 0, .8f));
    public override IEnumerable<(string, string)> Prompts(World world) { if (Out < 2 || Runs == 0) yield return ("interact", Out < .1f ? "Let the wire run" : "Gently"); }
    public override PlayerCommand Guide(World world) => Walk.Toward(world, At) with { Held = Runs < (deep - Out < 1 ? .5f : 1.1f) ? PlayerButtons.Interact : 0 };
}
