using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject.Yokai;

internal enum SpiritMood { Lead, Wait, Stalk, Snap, Spit, Swallow, Laugh, Hurt, Gutter, Fallen, Out, Lodge, Plead, Gone }

/// <summary>
/// The sending lantern of the mill road. It goes ahead of you and keeps its distance, as long as you have a light of your own: then nobody needs it. It lives from light. Yours feeds it, and without any
/// it gutters. When the paper is cut to pieces it goes out, and the next lantern that opens its eyes is the one at your hip.
/// </summary>
internal sealed class Spirit : Foe
{
    public const float Small = .62f;
    private readonly ProjectGame _w; private readonly SeededRandom _dice; private readonly LanternMotion _motion = new();
    public LanternJoints Joints, Earlier;
    public SpiritMood Mood { get; private set; } public int Ticks { get; private set; } public int Age { get; private set; }
    /// <summary>How much light is in it, from 0 to 1. Its blows are as strong as that.</summary>
    public float Glow = .8f; public float Fury = 1;
    /// <summary>It has left the old paper and sits in your lantern.</summary>
    public bool Lodged { get; private set; }
    /// <summary>How far you have followed it without a light of your own.</summary>
    public float Followed { get; private set; }
    public float Size => Lodged ? Small : 1;
    /// <summary>Where the hand is that carries it.</summary>
    public Vector3 Hook { get; private set; }
    /// <summary>The old lantern lies here, once it is empty.</summary>
    public (LanternJoints Joints, bool Lies) Husk;
    /// <summary>Its bite was turned away, or went past and it was cut for it. Now it knows the blade, and wants to have it.</summary>
    private bool _turned; private int _wait = 40, _side = 1, _glared; private bool _hit; private string _last = ""; private float _up = 1.15f, _held; private Vector3 _way;

    public Spirit(ProjectGame w, int seed) : base(3) { _w = w; _dice = new SeededRandom(seed, 21); Health = 100; }

    private HandLamp Yours => _w.Hunter.Lamp;
    public override Vector3 Ink => new(.94f, .42f, .06f); public override bool Here => Mood != SpiritMood.Gone;
    public override bool Hostile => Mood is not (SpiritMood.Gone or SpiritMood.Lead or SpiritMood.Wait or SpiritMood.Plead);
    public override bool Open => Mood is SpiritMood.Gutter or SpiritMood.Fallen or SpiritMood.Laugh || Mood == SpiritMood.Snap && Ticks > 64 || Unguarded > 0;
    public override bool Dry => true;
    public override bool Treads => false;
    public override bool Reachable => Hostile && Mood is not (SpiritMood.Out or SpiritMood.Lodge);
    public override float Force => (.6f + .5f * Glow) * Fury;
    /// <summary>It lives from light. Without yours it gutters.</summary>
    public override (string Do, Vector3 At)? Helps => Mood is SpiritMood.Out ? null : Mood == SpiritMood.Lodge ? ("It sits in your lantern. Hold it up [lamp] and throw it [fire]", Yours.At) : !Lodged && Yours.Lit && Yours.Yours && !Yours.Taken ? ("[lamp] It feeds on your light. Put your lantern out", Heart)
        : Open ? ("[fire] Cut now, it is weak", Heart) : ("[guard] Turn its bite away, then cut", Heart);
    public override Vector3 Head => Body[Mouth].B; public override Vector3 Heart => Mix(Body[Mouth].A, Body[Mouth].B, .4f);
    public const int Foot = 0, Mouth = 1, Lid = 2;
    public override string ToString() => $"{Mood} {Ticks} health {Health:F0} glow {Glow:F2} far {Far(Feet, _w.Hunter.Feet):F1}{(Lodged ? " in yours" : "")}";

    public void Go(SpiritMood mood) { (Mood, Ticks, _hit) = (mood, 0, false); }
    public void Place(Vector3 at, Vector3 ahead, SpiritMood mood) { Feet = Ground.On(at); Ahead = Unit(Flat(ahead)); Go(mood); Stand(); Array.Copy(Body, Before, Body.Length); Earlier = Joints; }

    public override void Tick()
    {
        Array.Copy(Body, Before, Body.Length); Earlier = Joints; Ticks++; Age++; if (Mood == SpiritMood.Gone) return;
        var h = _w.Hunter; var to = Flat(h.Feet - Feet); float far = Length(to), speed = 0, up = Lodged ? .56f : 1.15f; var toward = Unit(to); var way = toward; bool face = true; bool light = Yours.Lit && !Yours.Taken;
        // Light is what it eats.
        if (Hostile && !Lodged) Glow = Math.Clamp(Glow + (light && Far(Yours.At, Feet) < 6 ? 1 / 1000f : -1 / 1900f), 0, 1);
        switch (Mood)
        {
            case SpiritMood.Lead:
                // With a light of your own nobody can come near it. In the dark it waits, and lights the road for you.
                bool lit = light && Yours.Yours; float keep = lit ? 10 : 3.6f, left = Far(Feet, Teahouse.Goal(_w)); speed = lit ? Math.Clamp((keep - far) * 1.3f, 0, 6) : far < 5 ? 1.7f : 0; way = Unit(Flat(Teahouse.Ahead(_w, Feet) - Feet)); face = false; Ahead = Turn(Ahead, speed > .1f ? way : toward, .06f);
                if (!lit) Followed += speed / 60; if (left < 1) Go(SpiritMood.Wait);
                break;
            case SpiritMood.Wait:
                up = 1.75f; if (Far(Feet, Teahouse.Goal(_w)) > .15f) { way = Unit(Flat(Teahouse.Goal(_w) - Feet)); speed = .8f; }
                // Two lights before one door. It has seen that once.
                _glared = light && Yours.Yours && far < 6.5f ? _glared + 1 : Math.Max(0, _glared - 2); if (_glared == 90) _w.Cue("ring-stretch", Head, 1); if (_glared > 200 && Teahouse.Goal(_w) == Teahouse.Door) Anger();
                break;
            case SpiritMood.Stalk:
                if (Glow < .15f) { Go(SpiritMood.Gutter); break; }
                if (Ticks % 110 == 0 && _dice.Chance(.5f)) _side = -_side; way = Unit(Scale(Right(toward), .9f * _side) + Scale(toward, far > 3.6f ? 1.2f : far < 2.4f ? -1.1f : 0)); speed = far > 6 ? 3.4f : 1.7f;
                if (Lodged) { int hop = Ticks % 34; speed = hop < 16 ? 3.2f : 0; up += hop < 16 ? .5f * (hop / 16f) * (1 - hop / 16f) * 2 : 0; if (hop == 16) _w.Cue("wood", Feet, .5f); }
                if (--_wait <= 0) Choose(far);
                break;
            case SpiritMood.Snap:
                if (Ticks == 3) _w.Teach("lantern-snap"); if (Ticks < 40) { speed = far > 1.9f ? 4.6f : 0; } face = Ticks < 44; if (Ticks == 46) { _way = toward; _w.Cue("ring-snap", Head, 1); } if (Lodged && Ticks is > 46 and < 60 && far > .8f) { way = _way; speed = 7; }
                if (Ticks > 112) Rest(18);
                break;
            case SpiritMood.Spit:
                if (Ticks == 3) _w.Teach("lantern-spit"); if (Ticks < 34) { speed = far > 4 ? 2.5f : 0; } else { face = false; Ahead = Turn(Ahead, toward, .011f); } if (Ticks == 40) _w.Cue("burn", Head, 1.2f); if (Ticks is > 40 and < 70) Glow = Math.Max(.05f, Glow - .0045f); if (Ticks > 96) Rest(26);
                break;
            case SpiritMood.Swallow:
                // It opens as wide as it can and breathes in, and its own fire flutters in the breath. A blade that is held before it goes in as well. Whoever cuts into the open mouth meanwhile cuts the breath.
                if (Ticks == 1) _w.Unsay(Teach("lantern-snap")); up = Ticks < Shuts ? 1.62f : 1.2f; if (Ticks < 52) speed = far > 1.5f ? 3.2f : 0; if (Ticks is 1 or 26) _w.Cue("breath", Head, Ticks == 1 ? 1.3f : 1); if (Ticks == 14) _w.Cue("ring-stretch", Head, 1); if (Ticks is > 14 and < Shuts && far is > 1.1f and < 4.5f) h.Shove(Scale(toward, -.006f)); if (Ticks == Shuts) _w.Cue("ring-snap", Head, 1);
                if (Ticks > 104) Rest(16); break;
            case SpiritMood.Laugh: if (Ticks == 2) _w.Cue("ring-laugh", Head, 1.2f); if (Ticks > 125) Rest(10); break;
            case SpiritMood.Hurt: way = Scale(toward, -1); speed = Ticks < 14 ? 2.6f : 0; if (Ticks > 40) After(); break;
            case SpiritMood.Fallen: up = Lodged ? .5f : .80f; face = false; if (Ticks > 95) After(); break;
            case SpiritMood.Gutter:
                up = Lodged ? .48f : .86f; if (Ticks == 1) { _w.Cue("breath", Head, .8f); if (!Lodged) _w.Teach("lantern-gutter"); }
                // Nearly out it creeps to any light there is.
                if (!Lodged && light && Far(Yours.At, Feet) < 9) { way = Unit(Flat(Yours.At - Feet)); speed = 1.5f; if (Far(Yours.At, Feet) < 1.1f && Ticks > 50) { Glow = .85f; _w.Cue("burn", Head, .8f); Go(SpiritMood.Laugh); } }
                if (Ticks > 270) { Glow = Lodged ? .6f : .45f; Rest(10); }
                break;
            case SpiritMood.Out:
                // It takes your light along. For two seconds there is none, and the dog finds out before you do where it went.
                up = .68f; face = false; if (Ticks == 1) { _w.Cue("breath", Head, 1.2f); if (Yours.Lit) { Yours.Lit = false; _w.Cue("blow", Yours.At, 1); } }
                if (Ticks == 70 && _w.Dog.Mood == Dogs.Fight) _w.Cue("whine", _w.Dog.Feet, .8f); if (Ticks is 128 or 150 && _w.Dog.Mood == Dogs.Fight) _w.Cue("bark", _w.Dog.Feet, 1);
                if (Ticks > 170) { Husk = (Joints, true); Lodged = true; Yours.Taken = true; Yours.Lit = true; Glow = .5f; Go(SpiritMood.Lodge); _w.Cue("breath", Yours.At, 1); }
                break;
            case SpiritMood.Lodge: Lodging(h); break;
            case SpiritMood.Plead:
                // The light is gone. When all is dark again there is still an ember, and it opens its eyes once more.
                up = .44f; Glow = Ticks < LastFlame.Over - 30 ? 0 : Glow + (.45f - Glow) * .05f; if (Ticks == LastFlame.Leaps) _w.Cue("burn", Head, 1); if (Ticks == 20) _w.Cue("paper", Heart, 1.2f); if (Ticks == LastFlame.Lands && Husk.Lies) _w.Cue("burn", Husk.Joints.Fire, 1.4f); if (Ticks == LastFlame.Over - 26) _w.Cue("breath", Head, .9f);
                break;
        }
        if (Mood == SpiritMood.Lodge) { Stand(); return; }
        if (face && far > .2f) Ahead = Turn(Ahead, toward, .08f); if (speed > 0) { var old = Feet; Feet = Ground.Walk(Feet, Scale(way, speed / 60), .22f); if (Far(old, Feet) < .002f && Ticks % 40 == 39) _side = -_side; }
        if (Hostile && far < .7f) { var apart = far > .01f ? Scale(toward, -1) : Ahead; Feet = Ground.Walk(Feet, Scale(apart, (.75f - far) * .6f), .22f); }
        _up = Mix(_up, up, .09f); Stand(); if (_motion.Snaps > 0 && Hostile) _w.Cue("ring-flap", Heart, .35f + .12f * _motion.Snaps);
    }

    /// <summary>It is in your lantern, and that hangs at your hip. Get rid of it.</summary>
    private void Lodging(Hunter h)
    {
        var lamp = Yours; Feet = Ground.On(lamp.At); Ahead = Turn(Ahead, Unit(Flat(h.Eyes - lamp.At)), .2f);
        // Something pulls your arm up. Then it looks at you, from as near as you hold it.
        if (Ticks == 24 && lamp.Yours) { lamp.Lifts = 150; _w.Cue("wood", lamp.At, .5f); }
        if (Ticks == 60) { _w.Cue("ring-stretch", lamp.At, 1.2f); _w.Tell("Your own lantern opens its eyes. Hold it up [lamp] and throw it. [fire]", 220); }
        if (lamp.Yours)
        {
            if (Ticks > 130 && (Ticks - 130) % 95 == 0) { h.Bitten(11, Feet); _w.Cue("burn", lamp.At, .7f); }
            // Nobody has to carry it for ever: when it has bitten enough it jumps down.
            if (Ticks > 440) lamp.Leave(Ground.On(h.Feet + Scale(h.Ahead, 1.3f)));
        }
        else if (lamp.Where == LampAt.Ground && Ticks > 60 && ++_held > 45) { bool thrown = lamp.Burns > 0 || Ticks < 440; Feet = Ground.On(lamp.At); _up = .45f; if (thrown) { Health -= 6; Go(SpiritMood.Fallen); } else Rest(20); }
    }

    private void Rest(int ticks) { Go(SpiritMood.Stalk); _wait = (int)(ticks * (Lodged ? .7f : 1)); }
    private void After() { if (Health <= 0) Fall(); else Rest(12); }
    private void Fall(bool cut = false) { Health = 0; LastFlame.Begin(_w, this, cut); Go(SpiritMood.Plead); _w.Cue("ring-fall", Head, 1); }
    public void Anger() { _w.Cue("burn", Head, .8f); Go(SpiritMood.Laugh); }

    /// <summary>When the mouth shuts again.</summary>
    public const int Shuts = 58;
    private void Choose(float far)
    {
        if (_turned) { if (far > 4.2f) { _wait = 12; return; } _turned = false; Go(SpiritMood.Swallow); return; }
        string next = far > 7 ? "" : far > 3.4f ? "spit" : _dice.Value() is var f && f < .58f ? "snap" : f < .88f ? "spit" : "laugh"; if (next == "") { _wait = 20; return; }
        if (next == _last) next = next == "snap" ? "spit" : "snap"; if (next == "spit" && Glow < .28f) next = "snap"; _last = next; Go(next switch { "snap" => SpiritMood.Snap, "spit" => SpiritMood.Spit, _ => SpiritMood.Laugh }); _w.Cue(next == "spit" ? "breath" : "paper", Head, .9f);
    }

    private (string Act, int Since) Pose() => Mood switch
    {
        SpiritMood.Lead => ("carried", Ticks), SpiritMood.Wait or SpiritMood.Stalk => ("still", 200), SpiritMood.Snap => ("spring", Ticks), SpiritMood.Spit => ("spit", Ticks), SpiritMood.Swallow => ("swallow", Ticks), SpiritMood.Laugh => ("laugh", Ticks), SpiritMood.Hurt => ("hurt", Ticks),
        SpiritMood.Out => ("dark", Ticks), SpiritMood.Plead => (Ticks < LastFlame.Over - 30 ? "spent" : "ember", Ticks), SpiritMood.Lodge => Ticks > 60 ? ("gape", Ticks - 60) : ("still", Ticks), _ => ("gutter", Ticks)
    };

    private void Stand()
    {
        float bob = Mood is SpiritMood.Lead ? .030f * Math.Abs(SinCos(Age * .115f).Cos) : Lodged ? 0 : .035f * SinCos(Age * .05f).Sin, floor = Ground.Floor(Feet); Feet.Y = floor; var side = Right(Ahead);
        Hook = Mood == SpiritMood.Lodge ? Yours.At : new Vector3(Feet.X, floor + _up + bob, Feet.Z) + Scale(side, Mood == SpiritMood.Lead ? .05f * SinCos(Age * .115f).Sin : 0); if (Lodged && Mood != SpiritMood.Lodge) Yours.Carry(Hook);
        var (act, since) = Pose(); float low = floor - (1 - Size) * .62f * Math.Max(.2f, _motion.Now.Long); _motion.Tick(Hook, Ahead, act, since, _w.Hunter.Eyes, low); Joints = _motion.Now; if (Mood is not (SpiritMood.Out or SpiritMood.Lead or SpiritMood.Wait)) Joints.Flame *= .35f + .75f * Glow;
        Body[Foot] = new(On(Joints.Hoop[0].At), On(Joints.Hoop[LanternBody.Tear].At), .15f * Size + .02f); Body[Mouth] = new(On(Joints.Hoop[LanternBody.Tear + 1].At), On(Joints.Hoop[LanternBody.Gaps].At), .15f * Size + .02f); Body[Lid] = new(On(Joints.Hoop[LanternBody.Gaps].At), On(Joints.HandleAt.At), .10f * Size + .02f);
    }
    // A small one is the same one, drawn together about its grip. The picture does the same.
    private Vector3 On(Vector3 p) { var about = Joints.HandleAt.At + Scale(Joints.HandleAt.Up, .118f); return about + Scale(p - about, Size); }

    /// <summary>Ticks until the blow is there.</summary>
    public override int Soon => Mood == SpiritMood.Snap && !_hit && Ticks <= 52 ? 52 - Ticks : Mood == SpiritMood.Spit && Ticks <= 41 ? 41 - Ticks : Mood == SpiritMood.Swallow && !_hit && Ticks <= Shuts ? Shuts - Ticks : -1;
    public override Lands? Marks => Mood == SpiritMood.Spit ? Blade.Lands.Fan(Feet, Ahead, 4.4f, .90f, 41 - Ticks, 40, Tone.Fire, 30) : Mood == SpiritMood.Swallow && !_hit ? Blade.Lands.Fan(Feet, Ahead, 1.9f, .4f, Shuts - Ticks, Shuts, Tone.Fire, 4) : null;
    public override void Touch()
    {
        var h = _w.Hunter; if (h.Act is Act.Down or Act.Held) return; var to = Flat(h.Feet - Feet); float far = Length(to);
        if (Mood == SpiritMood.Spit && Ticks is > 40 and < 72 && Ticks % 10 == 1 && far < 4.4f && Dot(Ahead, Unit(to)) > (far < 1.2f ? .5f : .90f)) { if (h.Struck(9 * Force, Feet, false, "fire") == Answer.Hit) _w.Cue("burn", h.Feet, .8f); return; }
        if (Mood == SpiritMood.Swallow && !_hit && Ticks is >= Shuts and < Shuts + 5 && far < 1.9f && Dot(Ahead, Unit(to)) > .4f)
        {
            if (h.Struck(12, Feet, false, "swallow") == Answer.Miss) return; _hit = true; Glow = Math.Min(1, Glow + .3f); Health = Math.Min(Lodged ? 50 : 100, Health + 7); _w.Cue("burn", Head, 1); return;
        }
        if (Mood != SpiritMood.Snap || _hit || Ticks is < 48 or > 66) return; bool near = false; foreach (var b in Body) near |= Closest(b.A, b.B, h.Feet + new Vector3(0, .2f, 0), h.Eyes).Distance < b.Radius + .30f; if (!near) return;
        var answer = h.Struck(24, Feet, true, "snap"); if (answer == Answer.Miss) return; _hit = true; if (answer == Answer.Parried) { _turned = true; Glow = Math.Max(.05f, Glow - .22f); _motion.Push(Scale(Ahead, -2.5f)); Go(SpiritMood.Fallen); _w.Cue("paper", Heart, 1.2f); } else if (answer == Answer.Hit) _w.Cue("flesh", h.Feet, .8f);
    }

    public override Blade.Coat Wears(int part) => part == Lid ? Blade.Coat.Wood : Blade.Coat.Paper; public override Blade.Drift? Drifts => Blade.Drift.Ash; public override float Recoils => .5f;
    public override void Topples(Vector3 at) { if (Mood is SpiritMood.Stalk or SpiritMood.Snap or SpiritMood.Spit or SpiritMood.Swallow) Go(SpiritMood.Fallen); }
    public override void Anew(int ticks) { if (Open) Ticks = Math.Max(2, Ticks - ticks); }
    public override float Wound(int part, float force, Vector3 at, string how)
    {
        if (Mood is SpiritMood.Out or SpiritMood.Lodge or SpiritMood.Plead or SpiritMood.Gone) return 0; if (Mood is SpiritMood.Lead or SpiritMood.Wait) { Anger(); }
        // Fire is no wound for a flame. It is a meal.
        if (how == "fire") { if (!Lodged) { Glow = Math.Min(1, Glow + .5f); _w.Teach("lantern-fire"); } return 0; }
        bool open = Open; var push = Unit(Flat(Feet - _w.Hunter.Feet)); float cost = force * (open ? .95f : .20f) * (part == Lid ? .5f : part == Mouth ? 1.15f : 1); Health -= cost; Hurt[part] += cost; _motion.Push(Scale(push, .8f + .06f * force)); Glow = Math.Max(.02f, Glow - (open ? .04f : .025f)); _w.Cue("paper", at, 1.2f); _w.Cue("cut", at, .6f); if (part == Lid) _w.Cue("wood", at, .8f);
        if (Mood == SpiritMood.Swallow && Ticks is > 22 and < Shuts) { float more = force * .5f; Health -= more; cost += more; Glow = .12f; _w.Cue("burn", Head, 1.2f); _w.Cue("paper", at, 1.2f); Go(SpiritMood.Fallen); } else if (Mood == SpiritMood.Snap && open && !_hit) _turned = true;
        if (!open && Mood == SpiritMood.Stalk && cost > 2.4f) Go(SpiritMood.Hurt);
        if (!Lodged && Health <= 50) { Health = 50; Go(SpiritMood.Out); _w.Stop(6); } else if (Health <= 0) Fall(true); return cost;
    }
    /// <summary>Its own name lets it forget for a moment what it wanted. A strange one makes it blaze.</summary>
    public override bool HeedsPaper => _w.Fact("lantern.name") != "" && Mood == SpiritMood.Stalk;
    public override void Named(bool right) { if (right) { Glow = .1f; Go(SpiritMood.Gutter); } else { Glow = 1; Fury += .3f; Anger(); } }
    public override bool Bite() => false;

    public static string Teach(string what) => what switch
    {
        "lantern-snap" => "[guard] Turn it away, when it has folded flat", "lantern-spit" => "[step] Out of its breath", "lantern-gutter" => "It is nearly out. It looks for a light.", "lantern-fire" => "It drinks the fire.", _ => ""
    };
    public override void Draw(Canvas canvas) { if (canvas.Sees(Feet, 2, 160)) SpiritPicture.Of(this).Draw(canvas, this, _w); Scraps.Draw(canvas, _w, this); }
}

/// <summary>The picture of one of them, and of the empty paper that it leaves.</summary>
internal sealed class SpiritPicture
{
    private static readonly ConditionalWeakTable<Spirit, SpiritPicture> All = []; public static SpiritPicture Of(Spirit s) => All.GetValue(s, _ => new());
    private readonly LanternShape _shape = new(), _husk = new(); private readonly Mesh _face = LastFlame.Sheet;
    public void Draw(Canvas canvas, Spirit s, ProjectGame w) { _shape.Draw(canvas, s.Earlier, s.Joints, s.Lodged ? .37f : .3f, false, s.Size); if (s.Husk.Lies) { var j = s.Husk.Joints; float back = LastFlame.Back(canvas, w); j.Flame = 2.6f * back; j.Awake = j.Shade = back; j.Reach = back; _husk.Draw(canvas, j, j, .3f); } }
}

/// <summary>What flies from paper when it is cut: scraps that sail down and stay, and sparks that go up and are gone.</summary>
internal static class Scraps
{
    private static Mesh Scrap => field ??= Make();
    private static Mesh Make()
    {
        var flesh = new Flesh(); for (int side = 0; side < 2; side++) flesh.Sheet(6, 5, (u, v) => { float x = u - .5f, z = v - .5f, torn = 1 - .45f * Noise.Dice((int)(u * 6), (int)(v * 5), 9) * (Math.Abs(x) + Math.Abs(z)); return new(x * torn, .16f * MathF.Sin(u * 4) * v, z * .7f * torn); }, (_, _) => new(0, 1), (u, v, _) => new(.4f + .02f * u, .16f + .02f * v, .5f, LanternBody.Paper), (_, _) => new(1, 1), side == 1);
        return flesh.Net(LanternLook.Wood);
    }
    public static void Draw(Canvas canvas, ProjectGame w, Spirit s)
    {
        var scraps = new List<Instance>(); var sparks = new List<Instance>();
        // While it breathes in, whatever lies before it goes up into its mouth: old paper and the sparks of its own fire.
        if (s.Mood == SpiritMood.Swallow && s.Ticks is > 10 and < Spirit.Shuts)
        {
            float age = s.Ticks + canvas.Turns; var mouth = Vector3.Lerp(s.Earlier.Fire, s.Joints.Fire, canvas.Blend); var ahead = Vector3.Normalize(s.Ahead); var beside = new Vector3(ahead.Z, 0, -ahead.X);
            for (int i = 0; i < 26; i++)
            {
                float R(int k) => Noise.Dice(i, k, 67); float born = 8 + 30 * R(1), lasts = 13 + 9 * R(2), u = (age - born) / lasts; if (u is < 0 or > 1) continue;
                var from = Ground.On(mouth + ahead * (.25f + 1.0f * R(3)) + beside * (1.5f * (R(4) - .5f))) + new Vector3(0, .01f, 0); float go = u * u, a = u * 5 + i; var p = Vector3.Lerp(from, mouth, go) + (beside * MathF.Sin(a) + Vector3.UnitY * MathF.Cos(a)) * .09f * u * (1 - u) * 4;
                if (i % 2 == 0) { float size = (.030f + .035f * R(5)) * (1 - .6f * go); scraps.Add(new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationX(a * 1.7f) * Matrix4x4.CreateRotationY(a) * Matrix4x4.CreateTranslation(p), new(0, 0, 0, 0))); }
                else { var to = Vector3.Normalize(canvas.Eye - p); var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, to)); var up = Vector3.Cross(to, side); float size = .012f + .008f * R(5); sparks.Add(new(new(side.X * size, side.Y * size, side.Z * size, 0, up.X * size, up.Y * size, up.Z * size, 0, to.X, to.Y, to.Z, 0, p.X, p.Y, p.Z, 1), new(1.5f, i, 0, 0))); }
            }
        }
        foreach (var b in w.Hunter.Felt)
        {
            float t = (w.Tick - b.Tick + canvas.Turns) / 60; if (!b.Dry || t is < 0 or > 40) continue; int seed = (int)(b.Tick % 9973); float R(int i, int k) => Noise.Dice(seed + i, k, 61);
            for (int i = 0; i < (b.Heavy ? 15 : 9); i++)
            {
                // The blow throws them, the air stops them at once, and then they sail.
                float far = (1 - MathF.Exp(-t * 5)) * (.15f + .45f * R(i, 1)), fall = .45f + .5f * R(i, 2); var round = new Vector3(R(i, 3) - .5f, R(i, 4) * .7f, R(i, 5) - .5f); var p = b.At + (b.Way + round * 1.2f) * far; float down = Math.Max(0, t - .12f) * fall, land = Ground.Height(p.X, p.Z) + .006f; bool lies = p.Y - down <= land;
                float when = lies ? Math.Max(0, (p.Y - land) / fall + .12f) : t; p += new Vector3(MathF.Sin(when * 3.1f + i), 0, MathF.Cos(when * 2.7f + i * 2)) * .10f * Math.Min(1, when); p.Y = lies ? Ground.Height(p.X, p.Z) + .006f : p.Y - down; float size = .018f + .040f * R(i, 6) * R(i, 7);
                var turn = lies ? Matrix4x4.CreateRotationY(i * 2.1f) : Matrix4x4.CreateRotationX(.7f * MathF.Sin(t * 5 + i)) * Matrix4x4.CreateRotationZ(.8f * MathF.Cos(t * 4.3f + i * 3)) * Matrix4x4.CreateRotationY(i * 2.1f + t); scraps.Add(new(Matrix4x4.CreateScale(size, size, size) * turn * Matrix4x4.CreateTranslation(p), new(0, 0, 0, 0)));
            }
            if (t < .9f) for (int i = 0; i < 12; i++)
            {
                float life = .3f + .6f * R(i, 8); if (t > life) continue; var way = b.Way * (.8f + 1.8f * R(i, 9)) + new Vector3(R(i, 10) - .5f, .4f + R(i, 11), R(i, 12) - .5f) * 1.3f; var p = b.At + way * (1 - MathF.Exp(-t * 3)) / 3 + new Vector3(0, .5f * t * t, 0); var to = Vector3.Normalize(canvas.Eye - p); var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, to)); var up = Vector3.Cross(to, side); float size = .016f * (1 - t / life) + .003f;
                sparks.Add(new(new(side.X * size, side.Y * size, side.Z * size, 0, up.X * size, up.Y * size, up.Z * size, 0, to.X, to.Y, to.Z, 0, p.X, p.Y, p.Z, 1), new(1.5f, i, 0, 0)));
            }
        }
        if (scraps.Count > 0) canvas.Scene.Batches.Add(new(Scrap, [.. scraps])); if (sparks.Count > 0) canvas.Scene.Batches.Add(new(LanternLook.Flame, [.. sparks]) { Passes = RenderPass.Transparent });
    }
}
