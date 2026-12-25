using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Hounds.CatBody;
using static MantisProject.Hounds.Grain;

namespace MantisProject.Hounds;

using Bone = Mantis.Rendering.Bone;

/// <summary>What a cat can be busy with. Sleeps: folded up like a loaf, its chin on its paws. Rests: the same, but it has heard something. Sits. Washes: a paw goes to its tongue and behind the ear.
/// Stares: it sits stiff and looks at something that you do not see. Goes: it walks, trots or runs, as fast as it moves. Begs: it sits, looks up and says what it wants. Eats: it crouches over what lies before it. Arches: a dog is too near.</summary>
internal enum CatAct { Sleeps, Rests, Sits, Washes, Stares, Goes, Begs, Eats, Arches }

/// <summary>Moves the bones of a cat, one tick after the other. Nothing here reaches the rules.</summary>
/// <param name="tail">1 for a long tail. The cats of this coast have .2: a pompon.</param>
internal sealed class CatMotion(float tail = .2f, int seed = 0)
{
    public readonly Bone[] Before = [.. CatBody.Frame.Rest], Bones = [.. CatBody.Frame.Rest];
    public (Vector3 At, float Turn, float Slope) Place { get; private set; }
    public (Vector3 At, float Turn, float Slope) PlaceBefore { get; private set; }

    /// <summary>A way to be: the rump, how steep the back is, joint by joint, and where the feet are.</summary>
    private struct Pose
    {
        public Vector3 Root, Wrist, Hock; public float A, B, C, D, E, Fold, Flat, Tuck; public readonly float Back(int i) => i switch { 0 => A, 1 => B, 2 => C, 3 => D, _ => E };
        public static Pose Mix(in Pose a, in Pose b, float t) => new() { Root = Vector3.Lerp(a.Root, b.Root, t), Wrist = Vector3.Lerp(a.Wrist, b.Wrist, t), Hock = Vector3.Lerp(a.Hock, b.Hock, t), A = F(t, a.A, b.A), B = F(t, a.B, b.B), C = F(t, a.C, b.C), D = F(t, a.D, b.D), E = F(t, a.E, b.E), Fold = F(t, a.Fold, b.Fold), Flat = F(t, a.Flat, b.Flat), Tuck = F(t, a.Tuck, b.Tuck) };
    }
    private static float F(float t, float a, float b) => a + (b - a) * t;

    // Fold: the hands point back under the chest. Flat: the hocks lie on the ground. Tuck: how much it all is on the belly.
    private static readonly Pose Stand = new() { Root = Spine[0], Wrist = Fores[2], Hock = Legs[2], A = Up(0), B = Up(1), C = Up(2), D = Up(3), E = Up(4) },
        Sit = new() { Root = new(0, .062f, .098f), Wrist = new(.021f, .048f, -.080f), Hock = new(.050f, .019f, .096f), A = .88f, B = 1.02f, C = .92f, D = .66f, E = .98f, Flat = 1 },
        Loaf = new() { Root = new(0, .082f, .112f), Wrist = new(.024f, .017f, -.078f), Hock = new(.040f, .018f, .080f), A = .50f, B = .28f, C = -.02f, D = -.22f, E = .85f, Fold = 1, Flat = 1, Tuck = 1 },
        Crouch = new() { Root = new(0, .135f, .150f), Wrist = new(.034f, .030f, -.098f), Hock = new(.046f, .046f, .160f), A = .02f, B = -.06f, C = -.12f, D = -.16f, E = -.30f, Flat = .4f },
        Arch = new() { Root = Spine[0] + new Vector3(0, .022f, -.030f), Wrist = Fores[2] + new Vector3(0, .004f, .016f), Hock = Legs[2] + new Vector3(0, .012f, -.026f), A = .78f, B = .42f, C = -.36f, D = -.70f, E = .40f };
    private static float Up(int i) => Atan2(Spine[i + 1].Y - Spine[i].Y, Spine[i].Z - Spine[i + 1].Z);
    private static readonly float[] Long = [.. Enumerable.Range(0, 6).Select(i => Vector3.Distance(Spine[i], Spine[i + 1]))];

    private bool _started; private int _tick; private Pose _pose; private CatAct _act = (CatAct)(-1); private Pose _from; private int _since; private float _speed, _phase, _go, _look, _nod, _turning, _shut, _wash, _jaw, _ear, _lay, _high, _coil, _bush, _lick; private bool _wipes; private readonly float[] _sway = new float[5];
    private static float Turned(float a) => a - Round(a / Tau) * Tau;
    private static Vector3 Way(float yaw, float up) { var (s, c) = SinCos(yaw); var (h, f) = SinCos(up); return new(s * f, h, -c * f); }
    /// <summary>How wide its pupils are, from a slit to black pools.</summary>
    public float Pupil { get; private set; } = .3f;
    /// <summary>How far its hair stands on end.</summary>
    public float Bristles => _bush;

    /// <param name="ticks">For how many ticks it has been doing this.</param>
    /// <param name="watch">What it looks at, if anything.</param>
    /// <param name="dark">0 at noon and 1 in the night.</param>
    public void Tick(Vector3 feet, float yaw, CatAct act, int ticks, Vector3? watch = null, float dark = 0, float slope = 0)
    {
        _tick++; Bones.CopyTo(Before.AsSpan()); PlaceBefore = Place; bool jumped = !_started || Vector3.Distance(feet, Place.At) > 1.5f; _started = true; void To(ref float x, float want, float share) => x = jumped ? want : x + (want - x) * share;
        var moved = jumped ? default : feet - Place.At; float turned = jumped ? 0 : Turned(yaw - Place.Turn), pace = new Vector2(moved.X, moved.Z).Length() * 60 / Size, time = _tick / 60f + seed * 7.3f; Place = (feet, yaw, jumped ? slope : Place.Slope + (slope - Place.Slope) * .2f); if (jumped) PlaceBefore = Place;
        var want = act switch { CatAct.Sleeps or CatAct.Rests => Loaf, CatAct.Goes => Stand, CatAct.Eats => Crouch, CatAct.Arches => Arch, _ => Sit };
        if (act != _act) { _from = _pose; _since = 0; _act = act; } _since++; float over = act == CatAct.Arches ? 12 : act == CatAct.Goes ? 16 : 34; _pose = jumped ? want : Pose.Mix(_from, want, Smooth(0, over, _since));
        To(ref _speed, pace, .2f); To(ref _go, pace > .06f ? 1 : 0, .16f); To(ref _turning, turned * 60, .12f); To(ref _coil, act is CatAct.Goes or CatAct.Arches ? 0 : 1, .07f); To(ref _bush, act == CatAct.Arches ? 1 : 0, act == CatAct.Arches ? .25f : .03f);
        // A tail that stands straight up says good day.
        To(ref _high, act == CatAct.Goes ? watch != null && pace < 2.6f ? 1 : .15f : act == CatAct.Arches ? .95f : act == CatAct.Eats ? .3f : 0, .06f);
        float look = 0, nod = 0; if (watch is { } what) { var way = what - feet - new Vector3(0, _pose.Root.Y + .16f, 0); float far = new Vector2(way.X, way.Z).Length(); look = Math.Clamp(Turned(Atan2(way.X, -way.Z) - yaw), -1.25f, 1.25f); nod = Math.Clamp(Atan2(way.Y, far), -.7f, .85f); }
        if (act == CatAct.Sleeps) (look, nod) = (.12f, -.34f + .03f * Sin(time * 1.4f)); if (act == CatAct.Eats) (look, nod) = (.10f * Sin(time * 1.1f), -.95f + .08f * Sin(time * 9)); if (act == CatAct.Arches) nod -= .25f;
        // It licks its paw four times, and then wipes the ear with it, twice.
        int turn = ticks % 300; bool wipes = _wipes = act == CatAct.Washes && turn is > 150 and < 250; To(ref _wash, act == CatAct.Washes && ticks % 900 < 600 ? 1 : 0, .09f); _lick = wipes ? Sin((turn - 150) * Tau / 50) : Sin(turn * Tau / 34);
        if (_wash > .1f) { look = float.Lerp(look, wipes ? .35f : .18f, _wash); nod = float.Lerp(nod, wipes ? -.55f - .12f * _lick : -.60f + .13f * _lick, _wash); }
        To(ref _look, look, act == CatAct.Goes ? .10f : .075f); To(ref _nod, nod, .10f);
        // It shuts its eyes slowly at whom it trusts.
        float blink = (time + 1.3f) % 5.7f, slowly = act == CatAct.Sits ? Smooth(3.0f, 3.6f, blink) * Smooth(4.6f, 4.1f, blink) * .85f : 0, shut = act switch { CatAct.Sleeps => 1, CatAct.Rests => .42f, CatAct.Washes => .80f, CatAct.Stares or CatAct.Arches => -.10f, CatAct.Begs => 0, _ => .24f }; if (act != CatAct.Sleeps && blink < .15f) shut = Max(shut, Sin(blink / .15f * PI)); To(ref _shut, Max(shut, slowly), act is CatAct.Sleeps or CatAct.Rests ? .06f : .5f);
        float call = act == CatAct.Begs && ticks % 260 is > 20 and < 58 ? Sin((ticks % 260 - 20) * PI / 38) : 0; To(ref _jaw, act == CatAct.Eats ? .12f + .12f * Sin(time * 17) : act == CatAct.Arches ? .55f : _wash > .5f && !wipes ? .20f + .10f * _lick : call * .62f, .4f); if (call > .2f) _shut = Max(_shut, call * .5f);
        To(ref _lay, act == CatAct.Arches ? 1 : 0, .2f); To(ref _ear, act is CatAct.Stares or CatAct.Begs ? .5f : act == CatAct.Sleeps ? -.25f : 0, .1f); float wide = act is CatAct.Stares or CatAct.Arches ? .45f + .5f * dark : .16f + .68f * dark; Pupil += (wide - Pupil) * .03f; if (jumped) Pupil = wide;
        float reach = _speed < 1.1f ? .34f : _speed < 2.6f ? .34f + (_speed - 1.1f) * .13f : .54f + (_speed - 2.6f) * .16f; if (jumped) _footing.Clear(); _phase = (_phase + (jumped ? 0 : pace / reach / 60)) % 1; Solve(time, reach); if (jumped) Bones.CopyTo(Before.AsSpan());
    }

    private readonly Footing _footing = new(Size, .040f);
    private void Solve(float time, float reach)
    {
        void Set(int i, (Vector3 At, Quaternion Turn) f, Vector3 scale) => Bones[i] = Bones[i] with { Translation = f.At, Rotation = Quaternion.Normalize(f.Turn), Scale = scale };
        float walk = _go * Smooth(1.6f, 1.1f, _speed), leap = _go * Smooth(2.5f, 3.3f, _speed), angle = Tau * _phase, spring = leap * Sin(angle), asleep = _act == CatAct.Sleeps ? 1 : 0, breath = Sin(time * (_act switch { CatAct.Sleeps => 2.1f, CatAct.Stares => 1.2f, CatAct.Arches => 9, _ => 3 })), bend = Math.Clamp(_turning * .09f, -.42f, .42f) * (1 - _coil * .6f), low = Smooth(1.2f, 3, _speed) * _go * .022f;
        var at = new Vector3[7]; at[0] = _pose.Root + new Vector3(walk * .006f * Sin(angle), -low + _go * .005f * Sin(angle * 2) + leap * .030f * Max(0, Cos(angle)), 0); var yaws = new float[6]; float shift = walk * .10f * Sin(angle);
        for (int i = 0; i < 6; i++)
        {
            float a = i < 5 ? _pose.Back(i) + spring * (i switch { 0 => .55f, 1 => .30f, 2 => -.10f, 3 => -.42f, _ => -.2f }) : Up(5) * .5f + _nod; if (i == 4) a += _nod * .28f - leap * .25f - _go * .10f; if (i == 4 && _act == CatAct.Sleeps) a -= .38f * Smooth(0, 60, _since); yaws[i] = i switch { 5 => _look, 4 => _look * .55f, 3 => _look * .10f, _ => 0 } + bend * (i - 1) * .55f;
            at[i + 1] = at[i] + Way(yaws[i] * (i == 5 ? 1 : .8f), a) * Long[i] * Short(i);
        }
        // Its neck is longer than one thinks, and only seen when it wants to look over something.
        float Short(int i) => i == 5 ? 1 : i == 4 ? 1 - .16f * (1 - _go) - .16f * Max(_pose.Flat, _pose.Tuck) * (_act == CatAct.Stares ? .4f : 1) : 1 - .13f * _pose.Tuck - .05f * _pose.Flat;
        Vector3 Right(int i, float roll) => new(Cos(yaws[i]) * Cos(roll), Sin(roll), Sin(yaws[i])); float tilt = _wash * .20f * (_nod < -.3f ? 1 : 0) + (_act == CatAct.Begs ? .10f * Sin(time * .9f) : 0);
        for (int i = 0; i < 5; i++) { float fat = 1 + (i is 1 or 2 ? .030f : .012f) * breath + .13f * _pose.Tuck * (i < 4 ? 1 : 0) + .04f * _pose.Flat * (1 - _pose.Tuck) * (i < 2 ? 1 : 0); Set(i, DogBody.Frame(at[i], at[i + 1], Right(i, i switch { 0 => shift, 1 => shift * .5f, 3 => -shift, _ => 0 })), new(fat, Short(i), fat)); }
        var skull = DogBody.Frame(at[5], at[6], Right(5, tilt)); Set(Skull, skull, Vector3.One); var turn = Quaternion.Normalize(skull.Turn * Quaternion.Conjugate(Bind[Skull].Turn)); Vector3 On(Vector3 p) => skull.At + Vector3.Transform(p - Bind[Skull].At, turn);
        Set(Jaw, (On(Hinge), turn * Quaternion.CreateFromAxisAngle(Vector3.UnitX, .11f - _jaw * 1.1f) * Bind[Jaw].Turn), Vector3.One);
        for (int s = 0; s < 2; s++)
        {
            // The ears are never quite still, each by itself, not even in sleep.
            float to = s == 0 ? -1 : 1, t = (time * .61f + s * .37f) % 1, flick = t < .06f ? Sin(t / .06f * PI) * .5f : 0, away = .22f * Sin(time * .7f + s * 2.4f) * (1 - _ear) - _ear * .28f + flick + 1.05f * _lay; Set(Ear + s, (On(DogBody.Side(EarAt, s)), turn * Quaternion.CreateFromYawPitchRoll(-to * away, _lay * .35f, -to * (.75f * _lay - .10f * _ear))), Vector3.One);
            var eye = On(DogBody.Side(EyeAt, s)); var hinge = Vector3.Normalize(new Vector3(1, 0, to * .46f)); Set(Lid + s, (eye, turn * Quaternion.CreateFromAxisAngle(hinge, 1.05f - _shut * 1.75f)), Vector3.One); Set(Eye + s, (eye, turn), Vector3.One);
        }

        // ---- The tail: straight up, or around the feet
        var hip = (At: Bones[Pelvis].Translation, Turn: Bones[Pelvis].Rotation); var chest = (At: Bones[Chest].Translation, Turn: Bones[Chest].Rotation); Vector3 From((Vector3 At, Quaternion Turn) hub, int bone, Vector3 p) => hub.At + Vector3.Transform(Vector3.Transform(p - Bind[bone].At, Quaternion.Conjugate(Bind[bone].Turn)), hub.Turn);
        var end = From(hip, Pelvis, Tails[0]); float side = 0, size = tail < .5f ? .92f : 1;
        for (int k = 0; k < 5; k++)
        {
            float long_ = Vector3.Distance(Tails[k], Tails[k + 1]) * tail, sway = (_act == CatAct.Stares ? .55f * Max(0, k - 2) * Sin(time * 3.1f) : .10f * Sin(time * 1.5f - k * .7f)) + _go * .12f * Sin(angle - k * .8f); _sway[k] += (sway - _sway[k]) * .2f;
            float up = float.Lerp(-.35f + .16f * k, k == 0 ? 1.05f : 1.50f - .10f * k * (1 - _bush), _high); up = float.Lerp(up, -.9f, _coil * (tail < .5f ? .25f : 1)); side += _coil * (tail < .5f ? 0 : k switch { 0 => .55f, 1 => .75f, 2 => .70f, 3 => .55f, _ => .45f }) + _sway[k] * .6f - bend * .3f;
            var way = new Vector3(Sin(side) * Cos(up), Sin(up), Cos(side) * Cos(up)); var next = end + way * long_; float floor = .015f; if (next.Y < floor && way.Y < 0) { float down = Math.Clamp((floor - end.Y) / long_, -1, 1); float flat = Sqrt(Max(0, 1 - down * down)); next = end + new Vector3(Sin(side) * flat, down, Cos(side) * flat) * long_; }
            Set(Tail + k, DogBody.Frame(end, next, new(Cos(side), 0, -Sin(side))), new(size + .5f * _bush, tail, size + .5f * _bush)); end = next;
        }

        // ---- Feet
        bool stands = _act is not (CatAct.Sleeps or CatAct.Rests);
        for (int s = 0; s < 2; s++)
        {
            float to = s == 0 ? -1 : 1; Vector3 J(Vector3 v) => DogBody.Side(v, s);
            float duty = Min(float.Lerp(float.Lerp(.46f, .62f, walk), .34f, leap), .21f / reach), stance = reach * duty;
            // One side after the other when it walks, crosswise when it trots, both together when it runs.
            float hind = float.Lerp(float.Lerp(s * .5f, s * .5f, walk), .55f + s * .08f, leap), fore = float.Lerp(float.Lerp(s * .5f + .5f, s * .5f + .25f, walk), .10f + s * .12f, leap);
            (float Along, float High) Step(float phase, float lift) { phase += _phase; phase -= Floor(phase); return phase < duty ? (stance * (phase / duty - .5f), 0) : (stance * (.5f - Smooth(0, 1, (phase - duty) / (1 - duty))), lift * Sin(PI * (phase - duty) / (1 - duty))); }
            var h = Step(hind, .030f + .03f * leap); var f = Step(fore, .036f + .03f * leap); float narrow = 1 - .35f * _go;
            // Hind leg
            var hock = J(_pose.Hock with { X = _pose.Hock.X * narrow }) + new Vector3(0, h.High * _go, h.Along * _go); hock = _footing.Hold(2 + s, hock, h.High == 0 || _go < .1f, stands, _go, Place.At, Place.Turn); float roll = _go * (h.High > 0 ? -.55f * h.High / .03f : .35f * Smooth(0, .1f, h.Along)); if (roll > 0) hock.Y += roll * .03f;
            var flat_ = Vector3.Normalize(Vector3.Lerp(Vector3.Normalize(Legs[3] - Legs[2]), new(0, -.12f, -1), _pose.Flat)); flat_ = Vector3.Transform(flat_, Quaternion.CreateFromAxisAngle(Vector3.UnitX, roll > 0 ? -roll * .7f : roll)); float bone = Vector3.Distance(Legs[2], Legs[3]); var foot = hock + flat_ * bone; if (foot.Y < .016f) { float up = .016f - foot.Y; foot.Y += up; if (_pose.Flat < .5f) hock.Y += up; }
            int b = Leg + s * 4; var from = From(hip, Pelvis, J(Legs[0])); Two(b, from, ref hock, Legs, new Vector3(to * (.10f + .10f * _pose.Flat), .15f + .8f * _pose.Flat, -1)); Set(b + 2, DogBody.Frame(hock, foot, Vector3.UnitX), new(1, Vector3.Distance(hock, foot) / bone, 1)); var toe = foot + Vector3.Transform(J(Legs[4]) - J(Legs[3]), Quaternion.CreateFromAxisAngle(Vector3.UnitX, h.High > 0 ? -_go * h.High * 22 : 0)); Set(b + 3, DogBody.Frame(foot, toe, Vector3.UnitX), Vector3.One);
            // Foreleg
            var wrist = J(_pose.Wrist with { X = _pose.Wrist.X * narrow }) + new Vector3(0, f.High * _go, f.Along * _go); wrist = _footing.Hold(s, wrist, f.High == 0 || _go < .1f, stands, _go, Place.At, Place.Turn); var palm = Vector3.Normalize(Vector3.Lerp(Vector3.Normalize(Fores[3] - Fores[2]), new(-to * .55f, -.10f, .8f), _pose.Fold)); float drop = f.High > 0 ? _go * f.High * 26 : 0; palm = Vector3.Transform(palm, Quaternion.CreateFromAxisAngle(Vector3.UnitX, -drop)); var tip = Vector3.Normalize(Vector3.Lerp(J(Fores[4]) - J(Fores[3]), new Vector3(-to * .6f, -.05f, .7f) * .02f, _pose.Fold)); tip = Vector3.Transform(tip, Quaternion.CreateFromAxisAngle(Vector3.UnitX, -drop * 1.2f)); var pole = new Vector3(to * .15f, 0, 1);
            if (s == 1 && _wash > .01f)
            {
                // To the tongue, or over the ear and down to the cheek.
                var goal = _wipes ? On(new(.036f, .335f + .012f * _lick, -.205f - .030f * (.5f - .5f * _lick))) : On(new(.004f, .266f, -.268f)) + new Vector3(0, -.010f * _lick, 0); wrist = Vector3.Lerp(wrist, goal + new Vector3(.016f, -.022f, .004f), Smooth(0, 1, _wash)); palm = Vector3.Normalize(Vector3.Lerp(palm, new(-.45f, .75f, -.25f), _wash)); tip = Vector3.Normalize(Vector3.Lerp(tip, new(-.75f, .25f, .45f), _wash)); pole = Vector3.Lerp(pole, new(.8f, -.7f, .4f), _wash);
            }
            b = Arm + s * 4; from = From(chest, Chest, J(Fores[0])); Two(b, from, ref wrist, Fores, pole); var knuckles = wrist + palm * Vector3.Distance(Fores[2], Fores[3]); if (knuckles.Y < .013f && _pose.Fold < .5f) { wrist.Y += .013f - knuckles.Y; knuckles.Y = .013f; } Set(b + 2, DogBody.Frame(wrist, knuckles, Vector3.UnitX), Vector3.One); Set(b + 3, DogBody.Frame(knuckles, knuckles + tip * .03f, Vector3.UnitX), Vector3.One);
        }
        void Two(int bone, Vector3 from, ref Vector3 to, Vector3[] j, Vector3 pole)
        {
            float one = Vector3.Distance(j[0], j[1]), two = Vector3.Distance(j[1], j[2]); var way = to - from; float far = way.Length(), most = (one + two) * 1.14f; if (far > most) to = from + way * (most / far); far = Min(far, most); float grow = Max(1, far / ((one + two) * .985f));
            var knee = HindMotion.Knee(from, to, one * grow, two * grow, pole); knee.Y = Max(knee.Y, .022f); Set(bone, DogBody.Frame(from, knee, Vector3.UnitX), new(1, Vector3.Distance(from, knee) / one, 1)); Set(bone + 1, DogBody.Frame(knee, to, Vector3.UnitX), new(1, Vector3.Distance(knee, to) / two, 1));
        }
    }

    /// <summary>They have been fed well. The bones were built for a small one.</summary>
    private const float Size = 1.12f;
    /// <summary>The way from the cat's own space into the world, between two ticks.</summary>
    public Matrix4x4 Set_(float blend) { var (a, b) = (PlaceBefore, Place); return Matrix4x4.CreateScale(Size) * Matrix4x4.CreateRotationX(float.Lerp(a.Slope, b.Slope, blend)) * Matrix4x4.CreateRotationY(-(a.Turn + Turned(b.Turn - a.Turn) * blend)) * Matrix4x4.CreateTranslation(Vector3.Lerp(a.At, b.At, blend)); }
}

/// <summary>Draws a cat between two ticks.</summary>
internal sealed class CatSight(CatMotion motion, CatCoat coat)
{
    private static readonly SkinnedModel?[,] Models = new SkinnedModel?[Enum.GetValues<CatCoat>().Length, Levels.Length];
    private static SkinnedModel Model(CatCoat coat, int level) => Models[(int)coat, level] ??= DogCoat.Grow(Painted(p => Paint(coat, p), Kept.Load("cat-" + Levels[level].Name)), Levels[level].Detail.Shells, DogLook.Skin, DogLook.Fur, DogLook.Hair, CatBody.Frame);
    /// <summary>What is skin or hair gets the color of its place. A hair has the color of its root.</summary>
    internal static SkinPart[] Painted(Func<Vector3, Vector2> paint, SkinPart[] cast) => [.. cast.Select(part =>
    {
        var v = part.Mesh.Vertices.ToArray(); bool hairs = part.Name == "hairs", body = part.Name == "body"; for (int i = 0; i < v.Length; i++) { if (body && v[i].Color.Z * 16 is > .5f and < 8.5f) continue; if (hairs && v[i].Color.Y > .5f) continue; if (hairs && v[i].Color.X > .5f) { v[i] = v[i] with { Color = v[i].Color with { X = 0, Y = 0 } }; continue; } var c = paint(v[hairs ? i - i % 3 : i].Position); v[i] = v[i] with { Color = v[i].Color with { X = c.X, Y = c.Y } }; }
        return new SkinPart(part.Name, new Mesh(v, part.Mesh.Indices), [.. part.Palette], [.. part.Palette.Select(_ => Matrix4x4.Identity)], [.. part.Influences]);
    })];
    private readonly SkinPose?[] _poses = new SkinPose?[Levels.Length];

    public void Draw(Scene scene, Vector3 eye, float blend, int level = -1)
    {
        var place = motion.Set_(blend); Add(level >= 0 ? level : Vector3.Distance(place.Translation, eye) < 4 ? 0 : 1, false); Add(2, true);
        void Add(int model, bool shadow)
        {
            var pose = _poses[model] ??= Model(coat, model).CreatePose(SkinningMode.Gpu); pose.Blend(motion.Before, motion.Bones, blend); int first = scene.Batches.Count; pose.AddTo(scene, place, new(2 + (int)coat, 0, motion.Pupil, motion.Bristles));
            for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Id = shadow ? "cat-shade" : "cat", Passes = shadow ? scene.Batches[i].Passes & RenderPass.Shadow : scene.Batches[i].Passes & ~RenderPass.Shadow };
        }
    }
}
