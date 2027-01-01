using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Skies;
using static MantisProject.Exact;

namespace MantisProject.Blade;

internal enum Rolls { Away, Comes, Passes, Turns, Falls, Lies, Rises, Goes, Out }

/// <summary>How the wheel stands at a moment: where it touches the ground, where it rolls, how far it has rolled and how far it leans to its right side.</summary>
/// <param name="Sky">What is up for it: the sky while it rolls, and across the slope when it lies.</param>
internal readonly record struct WheelPose(Vector3 Feet, Vector3 Ahead, float Roll, float Lean, Vector3 Sky)
{
    private Vector3 Side { get { var r = Right(Ahead); return Unit(r - Scale(Sky, Dot(r, Sky))); } }
    public Vector3 Axis { get { var (s, c) = SinCos(Lean); return Unit(Scale(Side, c) - Scale(Sky, s)); } }
    public Vector3 Up { get { var (s, c) = SinCos(Lean); return Unit(Scale(Side, s) + Scale(Sky, c)); } }
    public Vector3 Hub => Feet + Scale(Up, Wheel.Radius) + Scale(Sky, Wheel.Thick * MathF.Abs(SinCos(Lean).Sin));
    public static WheelPose Between(in WheelPose a, in WheelPose b, float t) { var w = Vector3.Lerp(a.Ahead, b.Ahead, t); return new(Vector3.Lerp(a.Feet, b.Feet, t), w.LengthSquared() > 1e-4f ? Vector3.Normalize(w) : b.Ahead, float.Lerp(a.Roll, b.Roll, t), float.Lerp(a.Lean, b.Lean, t), Vector3.Normalize(Vector3.Lerp(a.Sky, b.Sky, t))); }
}

/// <summary>
/// A burning wheel on the pass road by night, with a face in its hub. It has somebody to fetch. Its iron rim turns every blade, but a wheel can fall over: a parry knocks it out of its line, and where it turns round it is slow.
/// It needs a road. Whoever steps off lets it pass, and after two times it does not come back.
/// </summary>
internal sealed class Wheel(ProjectGame w) : Foe(3)
{
    public const float Radius = .92f, Thick = .085f; private const int Rim = 0, Spokes = 1, Hub = 2; private const float Flat_ = 1.5708f;
    public Rolls Mood { get; private set; } = Rolls.Away; public int Ticks { get; private set; } public int Age { get; private set; }
    public WheelPose Pose, Was; public float Speed { get; private set; }
    /// <summary>How far it is out of balance. At one it falls.</summary>
    public float Tip { get; private set; } public int Passes { get; private set; } public int Missed { get; private set; } public (int Age, Vector3 At) Struck_ = (-999, default);
    private float _lean, _side = 1, _spin; private bool _hit; private Vector3 _from;

    public bool Stands => Mood != Rolls.Away; public override Vector3 Ink => new(.92f, .30f, .03f); public override bool Here => Stands; public override bool Hostile => Mood is Rolls.Comes or Rolls.Passes or Rolls.Turns; public override bool Reachable => false; public override bool Treads => false;
    public override bool Dry => true; public override bool Hard(int part) => true; public override bool Open => Mood == Rolls.Turns; public override Vector3 Head => Pose.Hub; public override Vector3 Heart => Pose.Hub;
    public override string ToString() => $"{Mood} {Ticks} tip {Tip:F2} passes {Passes} missed {Missed} speed {Speed:F1} at {Feet:F1}";

    private static readonly string[] Says = ["“So that is the sky,” says the wheel. “I have only ever seen it go round.”", "“I have somebody to fetch,” says the wheel. “He has had his shoes on since the autumn.”", "“By the rim. Not by the spokes.”"];
    public static bool Said(string text) => Says.Contains(text);
    public void Go(Rolls mood) { (Mood, Ticks) = (mood, 0); if (mood == Rolls.Comes) _hit = false; }
    public void Place(Vector3 at, Vector3 ahead, Rolls mood) { Feet = Ground.On(at); Ahead = Unit(Flat(ahead)); Health = 30; (Speed, Tip, Passes, Missed, _lean, _spin) = (mood == Rolls.Comes ? 7 : 0, 0, 0, 0, mood == Rolls.Lies ? Flat_ : 0, 0); Go(mood); Set(); Was = Pose; Array.Copy(Body, Before, Body.Length); if (!w.Foes.Contains(this)) w.Foes.Add(this); }
    public void Leave() { Go(Rolls.Away); w.Foes.Remove(this); }

    private void Set()
    {
        var (tilt, _) = SinCos(_lean); float lies = MathF.Abs(tilt); lies *= lies; var on = Feet + Scale(Right(Ahead), Radius * tilt); float H(float x, float z) => Ground.Height(on.X + x, on.Z + z); var sky = lies < .02f ? new Vector3(0, 1, 0) : Unit(new Vector3((H(-.8f, 0) - H(.8f, 0)) / 1.6f * lies, 1, (H(0, -.8f) - H(0, .8f)) / 1.6f * lies));
        Pose = new(Feet, Ahead, _spin, _lean, sky); var hub = Pose.Hub; var axis = Pose.Axis; var up = Pose.Up; Body[Hub] = new(hub - Scale(axis, .12f), hub + Scale(axis, .12f), .20f);
        // The rim stands where the hunter is: the side of the ring that is nearest to them.
        var to = w.Hunter.Eyes - new Vector3(0, .5f, 0) - hub; to -= Scale(axis, Dot(to, axis)); var near = Length(to) > .1f ? Unit(to) : up; var along = Cross(axis, near); Body[Rim] = new(hub + Scale(near, Radius - .05f) - Scale(along, .35f), hub + Scale(near, Radius - .05f) + Scale(along, .35f), Thick + .03f); Body[Spokes] = new(hub + Scale(near, .2f), hub + Scale(near, Radius - .1f), Thick);
    }
    private static Vector3 Cross(Vector3 a, Vector3 b) => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);

    /// <summary>So far from the middle of the road, and the middle itself, a few metres on.</summary>
    private (float Off, Vector3 On) Road(Vector3 at, float on) { var (s, off) = Hounds.Roadside.Along(Hounds.Roadside.Pass, at); var way = Flat(Hounds.Roadside.On(Hounds.Roadside.Pass, s + 3) - Hounds.Roadside.On(Hounds.Roadside.Pass, s)); return (off, Hounds.Roadside.On(Hounds.Roadside.Pass, s + (Dot(way, Ahead) < 0 ? -on : on))); }

    public override void Tick()
    {
        Array.Copy(Body, Before, Body.Length); Was = Pose; Ticks++; Age++; if (!Stands) return; var h = w.Hunter; var to = Flat(h.Feet - Feet); float far = Length(to), wants = Speed, turns = 0, lean = 0; var goal = Ahead; var old = Feet;
        switch (Mood)
        {
            case Rolls.Comes:
            {
                var (_, ahead) = Road(Feet, 7); var (off, _) = Road(h.Feet, 0); bool onRoad = off < 3.0f; goal = Unit(Flat(onRoad && far < 34 ? h.Feet - Feet : ahead - Feet)); turns = far < 6 ? .006f : .028f; wants = MathF.Min(14, 9.5f + 1.3f * Passes);
                bool past = far < 40 && Dot(to, Ahead) < -.6f; if (past) { if (!_hit && off >= 3.4f) Missed++; Passes++; Go(Rolls.Passes); } else if (Ticks > 1500 || far > 170) Leave(); break;
            }
            case Rolls.Passes:
            {
                var (off, ahead) = Road(Feet, 6); goal = Unit(Flat(ahead - Feet)); turns = .035f; if (Missed >= 2 || Passes >= 7) { /* it is late already */ wants = 12; lean = 0; if (far > 130) { w.Facts["road.wheel"] = "passed"; Leave(); } break; }
                wants = far < (Tip > .4f ? 3 : 6) ? Speed : MathF.Max(0, Speed - .32f); if (Speed < .7f) { Go(Rolls.Turns); _from = Ahead; _side = Dot(Right(Ahead), to) > 0 ? 1 : -1; w.Cue("wheel-turn", Feet, .8f); } lean = Tip * .30f * SinCos(Ticks * .23).Sin; break;
            }
            case Rolls.Turns:
            {
                // It has to come round on the spot, and for that it leans over like a coin. That is the moment.
                float t = Math.Clamp(Ticks / 105f, 0, 1); var (s, c) = SinCos(_side * 3.1416 * Easing.Smooth(t)); var r = Right(_from); Ahead = Unit(Scale(_from, c) + Scale(r, s)); wants = .8f * (1 - t); lean = (.30f + .25f * Tip) * SinCos(t * 3.1416).Sin * _side + .05f * SinCos(Ticks * .3).Sin; goal = Ahead; if (Ticks > 118) { Tip = MathF.Max(0, Tip - .15f); Go(Rolls.Comes); w.Cue("wheel-comes", Feet, 1); } break;
            }
            case Rolls.Falls:
            {
                wants = MathF.Max(0, Speed - .2f); float t = Ticks; float drop = Math.Clamp(t / 26, 0, 1); drop *= drop; float rings = t > 26 ? .30f * MathF.Max(0, 1 - (t - 26) / 74) * MathF.Abs(SinCos((t - 26) * (.16 + .0024 * (t - 26))).Sin) : 0; _lean = _side * (Flat_ * drop - rings); _spin += .02f * MathF.Max(0, 1 - t / 100);
                if (Ticks is 26 or 45 or 61 or 74 or 85) { w.Cue("wheel-falls", Feet, 1.1f - .009f * Ticks); if (Ticks == 26) h.Shake = MathF.Max(h.Shake, .5f); } if (Ticks > 104) { _lean = _side * Flat_; Go(Rolls.Lies); w.Hush(); } break;
            }
            case Rolls.Lies:
                wants = 0; if (Ticks == 50) w.Speak(Says[0], 200); if (Ticks == 420 && far < 7) w.Speak(Says[1], 230); if (Ticks == 900 && far < 7) w.Speak(Says[2], 170); if (!Air.Dark(w) || far > 60) { w.Facts["road.wheel"] = "left"; Leave(); } break;
            case Rolls.Rises: { wants = 0; float t = Easing.Smooth(Math.Clamp((Ticks - 14) / 74f, 0, 1)); _lean = _side * Flat_ * (1 - t) + .10f * SinCos(Ticks * .21).Sin * (Ticks > 88 ? MathF.Max(0, 1 - (Ticks - 88) / 60f) : 0); if (Ticks == 14) w.Cue("wheel-turn", Feet, .7f); if (Ticks > 150) { Go(Rolls.Goes); w.Cue("wheel-comes", Feet, .7f); } break; }
            case Rolls.Goes: { var (_, ahead) = Road(Feet, 6); goal = Unit(Flat(ahead - Feet)); turns = .035f; wants = MathF.Min(11, Ticks * .03f); if (far > 130) { w.Facts["road.wheel"] = "up"; Leave(); } break; }
            case Rolls.Out: wants = 0; if (far > 90 || !Air.Dark(w)) { w.Facts["road.wheel"] = "out"; Leave(); } break;
        }
        if (!Stands) return; Speed += Math.Clamp(wants - Speed, -.35f, .14f); if (turns > 0) { float side = Dot(Right(Ahead), goal), more = Dot(Ahead, goal) < 0 ? (side < 0 ? -1 : 1) : side; Ahead = Unit(Ahead + Scale(Right(Ahead), Math.Clamp(more, -turns * 1.0f, turns))); lean += Math.Clamp(more * 1.6f, -.14f, .14f); }
        Feet += Scale(Ahead, Speed / 60); Feet.Y = Ground.Floor(Feet); _spin += Far(old, Feet) / Radius; if (Mood is Rolls.Comes or Rolls.Passes or Rolls.Turns or Rolls.Goes) _lean += (lean - _lean) * .12f; Set();
        if (Speed > 2 && Age % 22 == 0) w.Cue("wheel-rolls", Pose.Hub, MathF.Min(1, Speed / 10));
    }

    /// <summary>Ticks until it is there.</summary>
    public override int Soon { get { if (Mood != Rolls.Comes || _hit || Speed < 3) return -1; float ahead = Dot(Flat(w.Hunter.Feet - Feet), Ahead) - .95f; return ahead < 0 ? -1 : (int)(ahead / Speed * 60); } }
    public override void Touch()
    {
        var h = w.Hunter; if (Mood != Rolls.Comes || _hit || Speed < 3 || h.Act is Act.Down or Act.Held) return; var to = Flat(h.Feet - Feet); float ahead = Dot(to, Ahead), side = Dot(to, Right(Ahead)); if (ahead is > .95f or < -.4f || MathF.Abs(side) > .46f) return;
        _hit = true; var answer = h.Struck(17, Feet, true, "slam"); var on = h.Eyes + Scale(h.Ahead, .7f); _side = side > 0 ? -1 : 1;
        if (answer == Answer.Parried) { Sparks(on); w.Cue("wheel-rings", on, 1); Off(.62f, 1.0f); } else if (answer == Answer.Blocked) { Sparks(on); w.Cue("wheel-rings", on, .6f); Off(.30f, .6f); } else if (answer == Answer.Hit) w.Cue("wheel-rings", on, .4f); else _hit = false;
    }
    /// <summary>It is knocked out of its line and rolls past, wobbling.</summary>
    private void Off(float tip, float aside) { Tip += tip; Feet = Feet + Scale(Right(Ahead), _side * aside); Ahead = Unit(Ahead + Scale(Right(Ahead), _side * .35f)); Speed *= .55f; Passes++; if (Tip >= 1) Go(Rolls.Falls); else Go(Rolls.Passes); }
    private void Sparks(Vector3 at) => Struck_ = (Age, at);

    public override Blade.Coat Wears(int part) => Blade.Coat.Wood; public override float Recoils => .5f;
    public override float Wound(int part, float force, Vector3 at, string how)
    {
        if (!Stands) return 0; Sparks(at);
        if (Mood is Rolls.Lies or Rolls.Rises) { if (Mood == Rolls.Lies && Ticks > 40 && part == Hub) { Go(Rolls.Out); w.Facts["road.wheel"] = "out"; w.Cue("breath", at, .8f); w.Hush(); } else w.Cue("wheel-rings", at, .5f); return 0; }
        w.Cue("wheel-rings", at, .7f); if (Mood == Rolls.Turns || Mood == Rolls.Passes && Speed < 5) { _side = Dot(Right(Ahead), Flat(w.Hunter.Feet - Feet)) > 0 ? -1 : 1; Tip += MathF.Min(.75f, .40f + force * .02f); _lean += _side * .22f; if (Tip >= 1) Go(Rolls.Falls); } return 0;
    }
    /// <summary>What the hands can do when it lies there.</summary>
    public IEnumerable<Handle> Handles() { if (Mood == Rolls.Lies && Ticks > 30) yield return new("wheel", Pose.Hub + Scale(Unit(Flat(w.Hunter.Feet - Feet)), .5f), "Put the wheel up", g => { Go(Rolls.Rises); g.Cue("cloth", g.Hunter.Eyes, .8f); g.Cue("wood", Pose.Hub, .8f); }) { Reach = 2.6f }; }
}

/// <summary>The picture of it: an old cart wheel with an iron tyre, seven felloes, twenty-one spokes, a head where the hub was, and fire on everything that is wood.</summary>
internal static class WheelShape
{
    private static float Dice(int k, uint s = 0) => Maker.Dice(k, 2700 + s);
    private static readonly Look Iron = new("castiron", new Wear(.8f, .5f, 0, 0) { Uneven = 1, Relief = 1, Both = true, Tint = new(.10f, .085f, .075f, .8f) }), Burnt = new("cedar", new Wear(.35f, .1f, 0, 0) { Uneven = 1, Relief = 2.4f, Tint = new(.060f, .050f, .045f, .75f) });
    private static readonly Lazy<Mesh[]> Near = new(() => Cut().Done()), Far = new(() => Cut(true).Done(true));
    public static void Make() { _ = Near.Value; _ = Far.Value; _ = Glows.Value; _ = Tread.Value; foreach (var one in Pair) _ = one.Value; }
    public static IEnumerable<Mesh> Meshes => [.. Near.Value, .. Far.Value, .. Glows.Value, .. Tread.Value];
    private static Maker Cut(bool plain = false)
    {
        // It rolls about X. The tyre is iron, worn bright where it meets the road.
        const float R = Wheel.Radius, T = Wheel.Thick; var m = new Maker { Spare = plain }; Vector3 On(float a, float r, float x) { var (s, c) = MathF.SinCos(a); return new(x, c * r, s * r); }
        void Ring(Look look, float inner, float outer, float half, int around, float wander) { foreach (var (r0, x0, r1, x1, n) in ((float, float, float, float, Vector3)[])[(outer, -half, outer, half, new(0, 1, 0)), (inner, half, inner, -half, new(0, -1, 0)), (inner, -half, outer, -half, new(-1, 0, 0)), (outer, half, inner, half, new(1, 0, 0))]) m.Sheet(look, (u, v) => { float a = u * MathF.Tau; return On(a, float.Lerp(r0, r1, v) + wander * Maker.Wave(MathF.Sin(a) * 3, MathF.Cos(a) * 3, 2701), float.Lerp(x0, x1, v)); }, plain ? 36 : 84, 1, Vector3.UnitX, (u, v) => new(u * 5.8f, v * .14f), null, (u, v, _) => { var (s, c) = MathF.SinCos(u * MathF.Tau); return new(n.X, n.Y * c, n.Y * s); }); }
        Ring(Iron, R - .022f, R, T * .62f, 84, .003f); Ring(Burnt, R - .125f, R - .022f, T * .72f, 84, .006f);
        for (int k = 0; k < 21; k++) { float a = (k + .12f * (Dice(k) - .5f)) / 21 * MathF.Tau; if (k == 13) { m.Timber(Burnt, On(a, .21f, 0), On(a + .03f, .43f, .01f), .046f, .040f, Vector3.UnitX, hewn: .004f); continue; } m.Timber(Burnt, On(a, .20f, (k % 2 * 2 - 1) * .018f), On(a, R - .10f, 0), .050f, .040f, Vector3.UnitX, hewn: plain ? .0005f : .004f); }
        // Seven joints with iron cramps, and nails with large heads.
        for (int k = 0; k < 7; k++) { float a = (k + .5f) / 7 * MathF.Tau; foreach (int s in (int[])[-1, 1]) { m.Tube(Iron, [On(a - .11f, R - .07f, s * (T * .72f + .006f)), On(a, R - .07f, s * (T * .72f + .010f)), On(a + .11f, R - .07f, s * (T * .72f + .006f))], _ => .011f, null, 6); if (!plain) foreach (float d in (float[])[-.09f, .09f, .28f, -.28f]) m.Tube(Iron, [On(a + d, R - .07f, s * T * .70f), On(a + d, R - .07f, s * (T * .72f + .012f))], t => .013f * (1 - .5f * t), null, 7, caps: true); } }
        // The nave has burst open, and what is left of it stands round the head like a collar.
        for (int k = 0; k < 12; k++) { float a = (k + .3f * Dice(k, 3)) / 12 * MathF.Tau; float long_ = .055f + .04f * Dice(k, 4); m.Timber(Burnt, On(a, .200f, -long_), On(a, .210f, long_ * .9f), .098f, .028f, On(a, 1, 0) is var o ? Vector3.Cross(Vector3.UnitX, o) : default, hewn: .003f); } Ring(Iron, .219f, .234f, .020f, 40, .002f);
        return m;
    }

    /// <summary>A pair of straw shoes for the door of whoever builds a house on the pass road: he has had them on since the autumn. If the wheel was put up again they are gone the next morning. If it was left lying there, snow lies in them. No text belongs to them.</summary>
    private static readonly Lazy<Mesh[]>[] Pair = [.. new[] { false, true }.Select(snow => new Lazy<Mesh[]>(() =>
    {
        var m = new Maker(); foreach (int s in (int[])[-1, 1]) { var one = new Maker(); Things.Sandal(one, .235f); if (snow) one.Stone(Looks.White, new(-.01f, .012f, 0), new(.20f, .055f, .085f), .2f * s, .05f, null, 18); m.Join(one, Matrix4x4.CreateRotationY(-MathF.PI / 2 + .07f * s) * Matrix4x4.CreateTranslation(s * .065f, 0, .012f * s)); } return m.Done();
    }))];
    /// <param name="place">Where they stand on a floor, toes along Z.</param>
    public static void Shoes(Canvas canvas, ProjectGame w, in Matrix4x4 place)
    {
        if (w.Fact("road.shoes") == "gone" || Vector3.Distance(canvas.Eye, place.Translation) > 45) return; int n = 0;
        foreach (var mesh in Pair[w.Fact("road.wheel") is "left" or "out" ? 1 : 0].Value) canvas.Scene.Batches.Add(new(mesh, [new(place, Vector4.One)]) { StaticTransforms = true, Id = "road-shoes-" + n++, ShadowCascades = 1 });
    }

    // Fire that hangs behind the wheel in rags. It is orange at the edge and never whiter than a candle, or nobody would see who looks out of it.
    private static readonly ParticleEffect Tongue = EffectLibrary.Flames(.42f) with { Rate = 92, Lifetime = new(.30f, .80f), ShapeSize = new(.075f), Speed = new(.15f, .7f), Size = new(.13f, .27f), SizeCurve = new(.7f, 1, .75f, .25f), Heat = new(.78f, .64f, .50f, .34f), HeatColor = new(1.5f), Opacity = new(0, .62f, .5f, 0), Drag = 2.2f };
    // What is left in the joints when it lies: two still burn, the third is nearly out, and the others only smoke.
    private static ParticleEffect Remnant(int k) => k switch { 1 => EffectLibrary.Flames(.17f) with { Heat = new(.80f, .66f, .52f, .36f), HeatColor = new(1.6f) }, 4 => EffectLibrary.Flames(.12f) with { Heat = new(.76f, .62f, .48f, .34f), HeatColor = new(1.5f) }, 5 => EffectLibrary.Flames(.045f) with { Heat = new(.66f, .5f, .4f, .3f), HeatColor = new(1.2f) },
        _ => new() { Capacity = 40, Rate = k % 2 == 0 ? 7 : 4, Lifetime = new(2.2f, 3.8f), Shape = ParticleShape.Disc, ShapeSize = new(.03f), Spread = .22f, Speed = new(.16f, .34f), Gravity = new(0, .22f, 0), Drag = .7f, Size = new(.06f, .10f), SizeCurve = new(.6f, 1.6f, 3.0f, 4.4f), Opacity = new(0, .46f, .28f, 0), StartColor = new(.17f, .16f, .15f), EndColor = new(.26f, .25f, .24f), Look = ParticleLook.Puff, Erosion = .8f, Billows = 1.8f } };
    private static readonly Look Coal_ = new("ash", default) { Plain = new(new(.05f, .015f, .010f, 1), 0, 1, new(.17f, .019f, .0016f)) }, Dull = new("ash", default) { Plain = new(new(.04f, .018f, .014f, 1), 0, 1, new(.050f, .0045f, .0005f)) };
    /// <summary>Cracks along the inner edge of the rim and in the joints, in which it still glows. They are there while it rolls too, but then nobody sees them for the fire.</summary>
    private static readonly Lazy<Mesh[]> Glows = new(() =>
    {
        var m = new Maker { Spare = true }; const float R = Wheel.Radius, T = Wheel.Thick; Vector3 On(float a, float r, float x) { var (s, c) = MathF.SinCos(a); return new(x, c * r, s * r); }
        for (int k = 0; k < 7; k++)
        {
            float mid = (k + .5f) / 7 * MathF.Tau, wide = .10f + .16f * Dice(k, 11); int many = k is 0 or 3 ? 4 : 11;
            for (int i = 0; i < many; i++) { float a = mid + wide * (2 * Dice(k * 20 + i, 12) - 1), r = R - .040f - .082f * Dice(k * 20 + i, 13), long_ = .012f + .030f * Dice(k * 20 + i, 14); int side = i % 2 * 2 - 1; bool hot = MathF.Abs(a - mid) < wide * .45f; float bent = (Dice(k * 20 + i, 15) - .5f) * .03f; m.Tube(hot ? Coal_ : Dull, [On(a - long_ / R, r, side * T * .715f), On(a, r + bent * .4f, side * (T * .72f + .0012f)), On(a + long_ / R, r + bent, side * T * .715f)], t => .0075f * MathF.Sin(MathF.PI * (.1f + .8f * t)) + .0006f, null, 5); }
        }
        return m.Done(true);
    });
    private static readonly Look Hot = new("ash", default) { Plain = new(new(.012f, .003f, .001f, 1), 0, 1, new(.24f, .044f, .0045f)) }, Red = new("ash", default) { Plain = new(new(.010f, .002f, .001f, 1), 0, 1, new(.10f, .011f, .0011f)) };
    /// <summary>The tyre while it rolls: hot iron in broken strokes round both edges and across the tread. The flames hang behind it, so from the front this is what one sees come.</summary>
    private static readonly Lazy<Mesh[]> Tread = new(() =>
    {
        var m = new Maker { Spare = true }; const float R = Wheel.Radius, T = Wheel.Thick; Vector3 On(float a, float r, float x) { var (s, c) = MathF.SinCos(a); return new(x, c * r, s * r); }
        const int Many = 24; for (int i = 0; i < Many; i++) foreach (int side in (int[])[-1, 0, 1])
        {
            int k = i * 3 + side + 1; float mid = (i + .5f * Dice(k, 21) + .33f * side) / Many * MathF.Tau, half = MathF.Tau / Many * (.34f + .34f * Dice(k, 22)), x = side * T * .58f, slant = (Dice(k, 23) - .5f) * T * .5f; if (Dice(k, 24) < .12f) continue;
            m.Tube(Dice(k, 25) < .62f ? Hot : Red, [.. Enumerable.Range(0, 6).Select(j => { float t = j / 5f * 2 - 1; return On(mid + half * t, R + .001f, x + slant * t * (side == 0 ? 1 : .2f)); })], t => (side == 0 ? .013f : .019f) * MathF.Sqrt(MathF.Sin(MathF.PI * (.04f + .92f * t))), null, 5);
        }
        return m.Done(true);
    });
    private static ParticleEmitter[]? _fire, _low; private static ParticleEmitter? _embers; private static float _last = -1; private static Vector3 _at; private static Folk.Likeness? _face;
    public static void Draw(Canvas canvas, Wheel m)
    {
        if (!m.Stands) return; var p = WheelPose.Between(m.Was, m.Pose, canvas.Blend); var hub = p.Hub; float away = Vector3.Distance(canvas.Eye, hub), time = canvas.Time; if (away > 260) return;
        var axis = p.Axis; var up = p.Up; var z = Vector3.Normalize(Vector3.Cross(axis, up)); var frame = new Matrix4x4(axis.X, axis.Y, axis.Z, 0, up.X, up.Y, up.Z, 0, z.X, z.Y, z.Z, 0, hub.X, hub.Y, hub.Z, 1); float sense = Vector3.Dot(z, p.Ahead) > 0 ? 1 : -1; var place = Matrix4x4.CreateRotationX(p.Roll * sense) * frame;
        float burns = m.Mood switch { Rolls.Out => MathF.Max(0, 1 - m.Ticks / 60f), Rolls.Lies => .28f, Rolls.Falls => float.Lerp(1, .28f, Math.Clamp((m.Ticks - 20) / 70f, 0, 1)), Rolls.Rises => float.Lerp(.28f, 1, Math.Clamp((m.Ticks - 40) / 90f, 0, 1)), _ => 1 };
        // While it burns the light is inside it and below the head, which would lay a round spot on the road. Its spokes would cut the pool there into pieces with corners. So it casts no shadow then.
        Instance[] at = [new(place, Vector4.One)]; int n = 0; foreach (var mesh in (away < 22 ? Near : Far).Value) canvas.Scene.Batches.Add(new(mesh, at) { Id = $"road-wheel-{(away < 22 ? 0 : 1)}-{n++}", Passes = burns > .5f ? RenderPass.Color : RenderPass.Both });
        if (burns > .1f && away < 30) foreach (var mesh in Glows.Value) canvas.Scene.Batches.Add(new(mesh, at) { Id = $"road-wheel-glows-{n++}", Passes = RenderPass.Color });
        if (burns > .5f && away < 120) foreach (var mesh in Tread.Value) canvas.Scene.Batches.Add(new(mesh, at) { Id = $"road-wheel-tread-{n++}", Passes = RenderPass.Color });
        // Seven fires sit in the joints and go round with it. What has left them stays where it was, so it draws its way behind itself.
        Vector3 Joint(int k) { var (s, c) = MathF.SinCos((k + .5f) / 7 * MathF.Tau); return Vector3.Transform(new Vector3(0, c, s) * (Wheel.Radius - .08f), place); }
        if (_fire == null || _low == null || time < _last || time > _last + .5f || Vector3.Distance(_at, hub) > 6) { ParticleEmitter[] All(float size, uint seed) => [.. Enumerable.Range(0, 7).Select(k => new ParticleEmitter(size > .3f ? Tongue : Remnant(k), seed + (uint)k, Joint(k), time - 1.5f))]; _fire = All(.42f, 2710); _low = All(.15f, 2730); _embers = new(EffectLibrary.Embers(.5f), 2720, hub, time - 1.5f); } _last = time; _at = hub;
        for (int k = 0; k < 7; k++) { foreach (var one in (ParticleEmitter[])[_fire[k], _low[k]]) { one.Position = Joint(k); one.Advance(time); } if (burns > .5f) _fire[k].Draw(canvas.Scene); if (burns is > .05f and < .75f) _low[k].Draw(canvas.Scene); } if (burns > .4f && _embers != null) { _embers.Position = hub; _embers.Advance(time); _embers.Draw(canvas.Scene); }
        float flicker = Candle.Flicker(time * 1.6f, 27); bool flat = MathF.Abs(p.Lean) > .9f; if (burns > 0) canvas.Lights.Add(LocalLight.Point(hub + new Vector3(0, flat ? 1.0f : burns > .5f ? -.42f : .35f, 0), new Vector3(1, .46f, .15f) * (2.1f * burns * flicker), 20, true) with { Scatter = .16f, Falloff = 1.2f }); /* The fire on the tyre itself lights the road before it, which the light in the hub does not reach. */ if (burns > .5f) canvas.Lights.Add(LocalLight.Point(hub + Vector3.Normalize(canvas.Eye - hub) * 1.05f, new Vector3(1, .44f, .14f) * (.85f * burns * flicker), 13));
        float hit = m.Age - m.Struck_.Age + canvas.Blend; if (hit < 9) canvas.Lights.Add(LocalLight.Point(m.Struck_.At, new Vector3(1, .75f, .4f) * (1.4f * (1 - hit / 9)), 6));
        if (away > 40 || !Folk.Likeness.Here("wheel")) return;
        // The head does not turn with the wheel. It looks out on the side where the hunter is, and when the wheel lies on the road it looks up.
        var toward = canvas.Eye - hub; float which = Vector3.Dot(toward, axis) >= 0 ? 1 : -1; if (MathF.Abs(m.Pose.Lean) > .9f) which = axis.Y > 0 ? 1 : -1; var out_ = axis * which; var crown = MathF.Abs(out_.Y) > .8f ? Vector3.Normalize(-(toward with { Y = 0 }) + new Vector3(1e-4f, 0, 0)) : Vector3.UnitY; crown = Vector3.Normalize(crown - out_ * Vector3.Dot(crown, out_)); var side = Vector3.Cross(crown, out_);
        var look = Vector3.Normalize(toward); var face = _face ??= new("wheel"); bool lies = m.Mood is Rolls.Lies or Rolls.Rises; bool gone = m.Mood == Rolls.Out; bool says = lies && m.Ticks is > 50 and < 210 or > 420 and < 600 or > 900 and < 1020; float mouth = says ? .16f + .16f * MathF.Sin(time * 13) * MathF.Sin(time * 4.1f) : 0, rage = m.Mood is Rolls.Comes or Rolls.Passes ? 1 : m.Mood == Rolls.Turns ? .5f : 0;
        face["jawOpen"] = MathF.Max(mouth, .62f * rage); face["eyeWideLeft"] = face["eyeWideRight"] = .8f * rage; face["browDownLeft"] = face["browDownRight"] = .9f * rage; face["browInnerUp"] = lies ? .55f : 0; face["mouthFrownLeft"] = face["mouthFrownRight"] = lies ? .4f : .2f * rage; face["noseSneerLeft"] = face["noseSneerRight"] = .7f * rage;
        float blink = gone ? 1 : MathF.Max(0, 1 - MathF.Abs(time % 3.7f - 3.6f) * 14); face["eyeBlinkLeft"] = face["eyeBlinkRight"] = blink; face.Gaze = new(Math.Clamp(Vector3.Dot(look, side) * .6f, -.4f, .4f), Math.Clamp(Vector3.Dot(look, crown) * .6f, -.3f, .3f)); face.Turn = default;
        const float Large = 1.9f; var head = hub - out_ * .045f; /* its middle is a metre and a half above where such a person would stand */ face.Alone(canvas, Matrix4x4.CreateTranslation(0, -1.41f, -.03f) * Matrix4x4.CreateScale(Large) * new Matrix4x4(side.X, side.Y, side.Z, 0, crown.X, crown.Y, crown.Z, 0, out_.X, out_.Y, out_.Z, 0, head.X, head.Y, head.Z, 1));
        if (away < 14 && burns > 0) canvas.Lights.Add(LocalLight.Point(hub + out_ * .75f + crown * .2f, new Vector3(1, .5f, .2f) * ((flat ? .035f : .12f) * flicker), 2.2f));
    }
}
