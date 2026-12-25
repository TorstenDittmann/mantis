using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// What the lumps do when too few of them are left: they flow together and stand up. It is twice as tall as a man and has the form of one, because it has seen men,
/// and only from afar. Bullets hardly hurt it, fire holds it up, and it swallows what is thrown at it, also a stick of dynamite.
/// </summary>
internal sealed class Risen(string id, Vector3 feet, float yaw = 0) : Being(id, feet, yaw)
{
    public const int Rising = 280; private const int Windup = 54, Strike = 11, Rest = 105;
    private int _kneels, _age, _blow = -Rest, _halt, _fallen; private Vector3 _reach; private readonly List<Missile> _in = []; private bool _burst; private float _torn, _went, _up, _aims, _raised, _bows, _pain; private int _arm, _side = 1;
    public override Style Style => Style.Shed; public override float Tall => .7f + 4.4f * _up; public override float Girth => .75f;
    /// <summary>It lifts an arm and is about to bring it down. From 0 to 1, or below zero while it does not.</summary>
    public float Threat => _blow is >= 0 and < Windup + Strike ? Math.Min(1, _blow / (float)Windup) : -1;
    /// <summary>How often it has struck.</summary>
    public int Blows { get; private set; }
    /// <summary>It stands and can walk.</summary>
    public bool Up => _age >= Rising;
    private static float Soft(float a, float b, float t) { t = Math.Clamp((t - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }

    public override void Tick(World world)
    {
        _was = _is; base.Tick(world); var hero = world.Hero; if (_age < Rising) _age++; if (Dead) _fallen++; if (_kneels > 0) _kneels--; _torn += ((_kneels > 60 ? 1 : 0) - _torn) * (_kneels > 60 ? .2f : .035f); _up = Soft(0, 1, _age / (float)Rising) * (1 - .48f * _torn) * (1 - Soft(0, 1, _fallen / (_burst ? 16f : 110f)));
        float near = hero.Flat(Feet); _aims += ((!Dead && Up && _blow < 0 && world.Arms.Aimed > .5f && near < 30 ? 1 : 0) - _aims) * .05f; _bows += ((_in.Count > 0 && !Dead ? 1 : 0) - _bows) * .12f; _pain = MathF.Max(Burning > 0 ? .7f : 0, _pain * .95f);
        float raise = Threat < 0 ? 0 : _blow < Windup ? Soft(0, .8f, Threat) : 1 - 2 * Soft(0, 1, (_blow - Windup) / (float)Strike); _raised += (raise - _raised) * (raise < _raised ? .6f : .25f); if (_blow < 0 && _blow > -Rest) _raised *= .94f;
        _is = new(Feet, Yaw, _up, _went, Speed, _aims, _raised, _bows, _pain, Dead ? Soft(0, 1, _fallen / 60f) : 0, _in.Count > 0 ? 1 - _in[0].Left / (float)Arms.Fuse : 0); if (!_drawn) (_was, _drawn) = (_is, true);
    }

    protected override void Hunt(World world)
    {
        var hero = world.Hero; if (_age == 1) { world.Say("slam", Feet, Vector3.UnitY, .5f, Id, "snow"); world.Say("piping", Head, default, 1.2f, Id, "shed"); } if (_age == Rising - 20) world.Say("piping", Head, default, 2, Id, "shed");
        if (_age < Rising) { if (_age % 45 == 20) world.Say("creak", Head, default, 1, Id); Speed = 0; return; }
        // Whatever hisses and comes near it goes in, and it stops to look at the light in its own body.
        foreach (var it in world.Fray.Missiles) if (it.Kind == "dynamite" && !_in.Contains(it)) { var off = it.At - Feet; float high = off.Y; off.Y = 0; if (high is > -.3f and < 5 && Length(off) < 1.25f) { _in.Add(it); world.Say("swallow", it.At, Vector3.UnitY, 1, Id, "slime"); world.Say("impact", it.At, Vector3.UnitY, .5f, Id, "slime"); _blow = -Rest / 2; } }
        _in.RemoveAll(it => !world.Fray.Missiles.Contains(it)); foreach (var it in _in) (it.At, it.Speed, it.Lies) = (Feet + new Vector3(0, 3.05f * _up, 0), default, true);
        var way = hero.Feet - Feet; way.Y = 0; float far = Length(way); Speed = 0; if (_halt > 0) _halt--;
        if (_blow >= 0)
        {
            if (_blow < Windup - 14) { _reach = hero.Feet; Look(way, .08); }
            if (++_blow == Windup) world.Say("claw", Head, way, 1, Id, "slam");
            if (_blow == Windup + Strike)
            {
                world.Say("slam", _reach, Vector3.UnitY, 1.4f, Id, "snow"); world.Say("impact", _reach, Vector3.UnitY, 1, Id, "snow");
                if (!world.Arms.Slips && hero.Flat(_reach) < 1.1f && MathF.Abs(hero.Feet.Y - _reach.Y) < 1.6f) world.Wound(Fierce.Blow, Feet + new Vector3(0, 2, 0), 8); _blow = -Rest; _arm = 1 - _arm;
            }
            return;
        }
        if (_blow < -1) _blow++; Look(way, .05); if (_in.Count > 0 || _halt > 0 || far < .1f) return;
        if (far < 3.5f && _blow >= -1) { _blow = 0; Blows++; world.Say("windup", Head, default, 1, Id, "slam"); return; } if (far < 2.4f) return;
        // It walks as it has seen it done, slowly and without a pause, around what stands in the way.
        float pace = Fierce.Pace * (Burning > 0 ? .45f : Life < Whole * .5f ? 1.5f : 1); var ahead = Scale(way, 1 / far); var from = Feet + new Vector3(0, 1.1f, 0); if (Fires(world, ahead)) pace = 0;
        for (int i = 0; i < 7; i++) { var (s, c) = SinCos((i + 1) / 2 * .4f * (i % 2 == 0 ? _side : -_side)); var to = new Vector3(ahead.X * c - ahead.Z * s, 0, ahead.X * s + ahead.Z * c); if (i < 6 && world.Level.Rigid.CastRay(from, from + Scale(to, 2.1f), out _, Still)) continue; if (i > 0) _side = i % 2 == 0 ? _side : -_side; ahead = to; break; }
        float before = _went; Feet = Settle(world, Feet + Scale(ahead, pace * World.Dt)); Speed = pace; _went += pace * World.Dt; if ((int)(before / Stride) != (int)(_went / Stride)) world.Say("slam", Feet, Vector3.UnitY, .28f, Id, "snow");
    }
    private const float Stride = 1.35f; private static readonly RigidFilter Still = new() { Dynamic = false };
    private bool Fires(World world, Vector3 ahead) => Burning <= 0 && world.Fray.Fire(Feet + Scale(ahead, 1.4f), .5f) != null && world.Tick / 150 % 3 != 0;

    public override bool Meets(Vector3 from, Vector3 way, float far, float wide, out float along, out string part)
    {
        float best = float.PositiveInfinity; string name = "body"; void Try(string what, float a, float b, float r) { float at = Bodies.Capsule(from, way, far, Feet + new Vector3(0, a, 0), Feet + new Vector3(0, b, 0), r + wide); if (at < best) (best, name) = (at, what); }
        Try("legs", .3f, 2.2f * _up, .42f); Try("body", .4f + 1.8f * _up, .5f + 3.4f * _up, .60f); Try("head", .6f + 3.9f * _up, .6f + 4.3f * _up, .32f); along = MathF.Max(0, best); part = name; return best < float.PositiveInfinity;
    }

    public override float Hurt(World world, in Hit hit)
    {
        if (Dead) return 0; _burst = hit.Kind == "blast" && _in.Count > 0;
        float harm = _burst ? 3.2f : hit.Harm * hit.Kind switch { "bullet" => hit.Part == "head" ? .30f : .16f, "axe" => .30f, "fire" => .35f, "burn" => .15f, "blast" => .55f, "disturb" => 1, _ => .2f } * (Up || _burst ? 1 : .4f); Life -= harm; Harms[hit.Part] = Harms.GetValueOrDefault(hit.Part) + harm; _pain = 1;
        world.Say(Dead ? "dies" : "hurt", hit.At, hit.Way, harm, Id, hit.Kind + " " + hit.Part); if (Dead) { Foe = false; Stop(); Act("dead"); world.Say("piping", Head, default, 2, Id, "shed"); return harm; }
        // A bullet through what is meant to be the head makes it stop for a moment. So does fire.
        if (_burst) _kneels = 170; if (hit.Kind == "fire" || hit.Kind == "blast") { _halt = _burst ? 170 : 75; if (_blow >= 0) _blow = -Rest / 2; } else if (hit is { Kind: "bullet", Part: "head" }) _halt = Math.Max(_halt, 26); return harm;
    }

    // ---- What one sees

    private readonly record struct Pose(Vector3 Feet, float Yaw, float Up, float Went, float Speed, float Aims, float Raised, float Bows, float Pain, float Flat, float Fuse);
    private Pose _was, _is; private bool _drawn; private readonly ShoggothFlesh _flesh = new() { Shape = new(1, 1, 2, 0) }; private readonly float _own = id.Length * .37f % 1;

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (!_drawn) return; float k = sight.Blend, t = sight.Seconds; float F(float a, float b) => a + (b - a) * k; float turn = _is.Yaw - _was.Yaw; turn = _was.Yaw + (turn - MathF.Round(turn / MathF.Tau) * MathF.Tau) * k; var (sin, cos) = MathF.SinCos(turn); Vector3 ahead = new(sin, 0, -cos), right = new(cos, 0, sin), up = Vector3.UnitY, feet = Vector3.Lerp(_was.Feet, _is.Feet, k);
        float u = F(_was.Up, _is.Up), walks = Math.Clamp(F(_was.Speed, _is.Speed), 0, 1), went = F(_was.Went, _is.Went), aims = F(_was.Aims, _is.Aims), raised = F(_was.Raised, _is.Raised), bows = F(_was.Bows, _is.Bows), pain = F(_was.Pain, _is.Pain), flat = F(_was.Flat, _is.Flat), fuse = F(_was.Fuse, _is.Fuse);
        _flesh.Flow = t * .4f + _own * 7; _flesh.Look = new(.30f * (1 - flat), 1.1f * (1 - .9f * flat) + .5f * bows); _flesh.Pain = new(Math.Clamp(pain, 0, 1) * .8f, 0); _flesh.Gaze = new(sight.Eye, .9f); _flesh.Slip = feet; _flesh.Begin();
        void Round(Vector3 at, Vector3 way, float wide, float half, float bubbles) { way = Vector3.Normalize(way); _flesh.Limb(new(at - way * half * .18f, way, default, half * 1.18f, wide, wide), true, bubbles); _flesh.Limb(new(at + way * half * .18f, -way, default, half * 1.18f, wide, wide), true, bubbles); }
        // First the back rises out of the heap, then the arms push, and the legs come last.
        float legs = Soft(.35f, 1, u), back = Soft(.08f, .72f, u), neck = Soft(.5f, 1, u), hang = Soft(.45f, .95f, u), stoop = 1 - Soft(.4f, 1, u), swell = 1 + .55f * (1 - legs) + .35f * flat, breath = MathF.Sin(t * 1.7f) * .03f, sway = MathF.Sin(went / Stride * MathF.PI) * walks;
        var hip = feet + up * (.38f + 1.98f * legs + .05f * MathF.Abs(sway)) + right * sway * .10f - ahead * .10f * stoop; var chest = hip + up * (.18f + 1.42f * back + breath) + ahead * (.75f * stoop * back + .16f + .25f * bows) + right * (.06f * MathF.Sin(t * .8f) - sway * .05f); var spine = Vector3.Normalize(chest - hip + up * .01f);
        Round(hip, spine + right * .15f, .40f * swell, .52f, .30f); Round(Vector3.Lerp(hip, chest, .5f) + ahead * .06f, spine, .35f * swell, .78f, .32f); Round(chest, spine - ahead * .2f, .50f * MathF.Sqrt(swell), .60f, .32f);
        // Lumps that have not found out yet which part they are.
        for (int i = 0; i < 6; i++) { float a = i * 2.4f + .2f * MathF.Sin(t * .7f + i), h = i / 5f; var o = right * MathF.Cos(a) + ahead * MathF.Sin(a); Round(Vector3.Lerp(hip, chest, h * 1.1f) + o * (.40f + .05f * MathF.Sin(t * 1.3f + i * 2)) * swell, o + up * .4f, .17f + .07f * MathF.Abs(MathF.Sin(i * 3.1f)), .24f, .20f); }
        // What is meant to be a head sits a little beside the middle, and is too small.
        if (neck > .05f)
        {
            var foot = chest + up * .35f; var chin = foot + (up * .42f + ahead * (.06f + .34f * bows) + right * (.10f + .05f * MathF.Sin(t * .9f))) * neck; var tilt = Vector3.Normalize(up * (1 - .7f * bows) + right * .34f + ahead * (.15f + 1.1f * bows)); _flesh.Limb(ShoggothFlesh.Arc(foot, up + ahead * .1f, chin, .24f * neck + .03f, .13f * neck + .02f, out _), false, .2f);
            Round(chin + tilt * .20f * neck, tilt, .19f * neck + .02f, .27f * neck + .02f, .17f); Round(chin + tilt * .34f * neck - right * .06f, tilt + ahead * .4f, .14f * neck + .02f, .16f * neck + .02f, .13f);
        }
        Span<Vector3> shade = stackalloc Vector3[8]; int n = 0; float cycle = went / (2 * Stride);
        for (int s = 0; s < 2; s++)
        {
            float side = s == 0 ? -1 : 1; float p = cycle + s * .5f; p -= MathF.Floor(p); float on = p < .6f ? 1 - 2 * p / .6f : -1 + 2 * Soft(0, 1, (p - .6f) / .4f), lift = p < .6f ? 0 : MathF.Sin((p - .6f) / .4f * MathF.PI);
            var ankle = feet + right * side * (.34f + .5f * (1 - legs)) + ahead * (on * .68f * walks + .12f * side * (1 - walks)); ankle.Y = world.Level.Floor(ankle, 1, 3).Y + .16f + .42f * lift * walks; var root = hip + right * side * .24f - up * .1f; var thigh = ankle - root; float bend = MathF.Sqrt(MathF.Max(.02f, 1.25f - thigh.LengthSquared() * .235f)); var knee = (root + ankle) * .5f + (ahead * .55f + right * side * .22f) * bend * (.35f + .65f * legs);
            _flesh.Limb(ShoggothFlesh.Arc(root + up * .12f, Vector3.Normalize(knee - root - up * .2f), knee, .30f, .19f, out var down), false, .26f); Round(knee, down, .20f, .26f, .2f); _flesh.Limb(ShoggothFlesh.Arc(knee, down, ankle, .19f, .13f, out _), false, .2f); Round(ankle + ahead * .12f - up * .02f, ahead + right * side * .25f, .15f, .26f, .17f);
            // It stands on something that runs apart like a dropped sack, and draws threads when it is lifted.
            for (int f = 0; f < 7; f++) { var (fs, fc) = MathF.SinCos(f * .9f + s + .15f * MathF.Sin(t * .9f + f)); var to = ahead * fc + right * fs; float length = (.34f + .20f * MathF.Abs(MathF.Sin(f * 2.3f + s))) * (1 - .6f * lift * walks) * (fc > 0 ? 1.25f : 1); var tip = ankle + to * length; tip.Y = ankle.Y - .13f - .10f * lift * walks; _flesh.Limb(ShoggothFlesh.Arc(ankle + to * .05f + up * .03f, to + up * .25f, tip, .105f, .035f, out _), true, .10f); } shade[n++] = knee; shade[n++] = (knee + ankle) * .5f;
            // An arm hangs down to the knee. One of them does what the player does with his: it points.
            bool strikes = s == _arm; float lifts = strikes ? MathF.Max(0, raised) : 0, falls = strikes ? MathF.Max(0, -raised) : 0, points = !strikes ? aims : 0; var shoulder = chest + right * side * .58f * (.6f + .4f * back) + up * .12f; var ground = feet + right * side * .95f + ahead * .9f; ground.Y = world.Level.Floor(ground, 1, 3).Y + .1f;
            var rest = shoulder + right * side * .30f - up * 2.55f + ahead * (.22f - .50f * on * walks + .06f * MathF.Sin(t * 1.1f + s)); var hand = Vector3.Lerp(ground, rest, hang); hand = Vector3.Lerp(hand, chest + ahead * .35f + right * side * .2f - up * .1f, .8f * bows); hand = Vector3.Lerp(hand, shoulder + Vector3.Normalize(sight.Eye - shoulder) * 2.75f, points); hand = Vector3.Lerp(hand, shoulder + up * 2.3f - ahead * .5f + right * side * .25f, lifts); if (falls > 0) { var low = Vector3.Distance(_reach, feet) < 5 ? _reach + up * .15f : ground; hand = Vector3.Lerp(hand, low, falls); }
            var arm = hand - shoulder; if (arm.Length() > 3.2f) { hand = shoulder + arm * (3.2f / arm.Length()); arm = hand - shoulder; } var elbow = (shoulder + hand) * .5f + Vector3.Normalize(right * side * (.7f - .25f * bows) - ahead * .55f + up * (.15f - .8f * bows)) * MathF.Sqrt(MathF.Max(.012f, 1.0f - arm.LengthSquared() * .098f)) * .75f;
            Round(shoulder, right * side + up * .2f, .27f, .30f, .24f); _flesh.Limb(ShoggothFlesh.Arc(shoulder, Vector3.Normalize(elbow - shoulder + right * side * .06f), elbow, .185f, .12f, out var out_), false, .2f); Round(elbow, out_, .13f, .18f, .16f); out_ = Vector3.Normalize(Vector3.Normalize(hand - elbow) + out_ * .22f); _flesh.Limb(ShoggothFlesh.Arc(elbow, out_, hand, .12f, .075f, out var on_), false, .16f); Round(hand + on_ * .09f, on_, .115f, .18f, .12f); shade[n++] = elbow; shade[n++] = (elbow + hand) * .5f;
            // Fingers as long as a forearm. It has counted them, but not measured.
            var over = Vector3.Normalize(Vector3.Cross(on_, MathF.Abs(on_.Y) > .9f ? ahead : up)); for (int f = 0; f < 5; f++) { float fan = (f - 2) * (.24f + .16f * lifts); var to = Vector3.Normalize(on_ * MathF.Cos(fan) + over * MathF.Sin(fan)); float length = f == 4 ? .30f : .46f + .08f * MathF.Sin(f * 2.1f); var from = hand + on_ * .16f + over * (f - 2) * .045f; _flesh.Limb(ShoggothFlesh.Arc(from, on_, from + to * length + ahead * .06f * MathF.Sin(t * 2.2f + f * 1.7f + s), .040f, .016f, out _), true, .05f); }
        }
        // Strings hang from it that belong to nothing yet.
        for (int i = 0; i < 7; i++) { float a = i * 2.1f + 1, long_ = (.35f + .45f * MathF.Abs(MathF.Sin(i * 1.7f))) * back * (1 - flat); var o = right * MathF.Cos(a) * .36f + ahead * MathF.Sin(a) * .34f; var top = Vector3.Lerp(hip, chest, .15f + .13f * i) + o * swell; _flesh.Limb(ShoggothFlesh.Arc(top, o - up * .3f, top + o * .35f - up * long_ + right * (.10f * MathF.Sin(t * 1.9f + i * 1.3f) - .12f * sway) - ahead * .12f * walks, .055f, .018f, out _), true, .06f); }
        _flesh.Draw(scene, Id); static Matrix4x4 Ball(Vector3 at, float wide, float high) => Matrix4x4.CreateScale(wide, high, wide) * Matrix4x4.CreateTranslation(at); var lumps = new List<Instance> { new(Ball(hip, .5f * swell, .55f), Vector4.One), new(Ball((hip + chest) * .5f, .46f * swell, .6f), Vector4.One), new(Ball(chest, .6f, .55f), Vector4.One), new(Ball(chest + up * .85f * neck, .2f, .32f), Vector4.One) }; for (int i = 0; i < n; i++) lumps.Add(new(Ball(shade[i], .19f, .52f), Vector4.One));
        scene.Batches.Add(new(ShedMotion.Shade, [.. lumps]) { Passes = RenderPass.Shadow, Id = Id + "-shade" }); if (flat > .9f) return;
        sight.Lights.Add(LocalLight.Point(chest + ahead * .9f, new Vector3(.25f, .8f, .22f) * 1.1f * (1 - flat) * (.8f + .2f * MathF.Sin(t * 3)), 6) with { Specular = .5f });
        // The burning fuse shines through its flesh.
        if (bows > .1f) sight.Lights.Add(LocalLight.Point(chest + ahead * .72f - up * .1f, new Vector3(1, .42f, .12f) * bows * (5 + 9 * fuse) * (1 + .3f * MathF.Sin(t * 41) * MathF.Sin(t * 23)), 7));
    }
}
