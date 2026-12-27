using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Hounds.FoxBody;
using static MantisProject.Hounds.Grain;

namespace MantisProject.Hounds;

using Bone = Mantis.Rendering.Bone;

/// <summary>What a fox can be busy with. Stands. Sits. Goes: it walks, trots or runs, as fast as it moves. Listens: something runs under the snow. Leaps: up, over, and headfirst into it, see <see cref="FoxMotion.Up"/>.
/// Curls: it sleeps as a ring, with its nose under its tail. Drums and Begs belong to the tanuki, who has the same bones: it sits up like a person and beats its belly, or holds its paws before it.</summary>
internal enum FoxAct { Stands, Sits, Goes, Listens, Leaps, Curls, Drums, Begs }

/// <summary>Moves the bones of a fox, one tick after the other. Nothing here reaches the rules.</summary>
internal sealed class FoxMotion(int seed = 0)
{
    /// <summary>The ticks of a leap at which it leaves the ground and at which its paws come down. Whoever moves it moves it between these two.</summary>
    public const int Up = 18, Down = 50;
    /// <summary>How far one print lies from the next when it trots. The hind foot goes into the print of the forefoot, so there is one line and not two.</summary>
    public const float Stride = .40f;

    public readonly Bone[] Before = [.. FoxBody.Frame.Rest], Bones = [.. FoxBody.Frame.Rest];
    public (Vector3 At, float Turn, float Slope, float Air, float Pitch) Place { get; private set; }
    public (Vector3 At, float Turn, float Slope, float Air, float Pitch) PlaceBefore { get; private set; }

    private struct Pose
    {
        public Vector3 Root, Wrist, Hock; public float A, B, C, D, E, Flat, Curl; public readonly float Back(int i) => i switch { 0 => A, 1 => B, 2 => C, 3 => D, _ => E };
        public static Pose Mix(in Pose a, in Pose b, float t) => new() { Root = Vector3.Lerp(a.Root, b.Root, t), Wrist = Vector3.Lerp(a.Wrist, b.Wrist, t), Hock = Vector3.Lerp(a.Hock, b.Hock, t), A = F(t, a.A, b.A), B = F(t, a.B, b.B), C = F(t, a.C, b.C), D = F(t, a.D, b.D), E = F(t, a.E, b.E), Flat = F(t, a.Flat, b.Flat), Curl = F(t, a.Curl, b.Curl) };
        private static float F(float t, float a, float b) => a + (b - a) * t;
    }
    private static readonly Pose Stand = new() { Root = Spine[0], Wrist = Fores[2], Hock = Legs[2], A = Rise(0), B = Rise(1), C = Rise(2), D = Rise(3), E = .50f },
        Sit = new() { Root = new(0, .098f, .150f), Wrist = new(.026f, .082f, -.078f), Hock = new(.050f, .026f, .140f), A = .92f, B = 1.06f, C = .98f, D = .80f, E = 1.05f, Flat = 1 },
        // Its weight is on the hind legs, its neck low and its nose at the snow.
        Listen = new() { Root = Spine[0] + new Vector3(0, -.030f, .030f), Wrist = Fores[2] + new Vector3(0, .004f, .012f), Hock = Legs[2] + new Vector3(0, -.014f, .016f), A = .02f, B = -.02f, C = -.10f, D = -.12f, E = .20f },
        Gather = new() { Root = Spine[0] + new Vector3(0, -.115f, .010f), Wrist = Fores[2] + new Vector3(0, .004f, .030f), Hock = Legs[2] + new Vector3(.006f, -.040f, -.020f), A = .30f, B = .22f, C = .06f, D = .04f, E = .72f },
        Fly = new() { Root = Spine[0], Wrist = new(.030f, .150f, -.215f), Hock = new(.046f, .175f, .375f), A = .16f, B = .06f, C = -.12f, D = -.28f, E = .05f },
        Dive = new() { Root = Spine[0] + new Vector3(0, .030f, -.040f), Wrist = new(.030f, .070f, -.150f), Hock = Legs[2] + new Vector3(0, .016f, .020f), A = -.30f, B = -.42f, C = -.62f, D = -.74f, E = -.78f },
        Ring = new() { Root = new(0, .092f, .110f), Wrist = new(.030f, .024f, -.055f), Hock = new(.050f, .026f, .040f), A = .10f, B = .04f, C = -.06f, D = -.22f, E = -.18f, Flat = 1, Curl = 1 };
    private static readonly Pose Upright = new() { Root = new(0, .112f, .085f), Wrist = new(.066f, .335f, -.165f), Hock = new(.090f, .040f, -.020f), A = 1.22f, B = 1.36f, C = 1.44f, D = 1.36f, E = 1.12f, Flat = 1 };
    /// <summary>How long one beat on the belly takes, in ticks. The left paw hits at each whole one, the right one half a beat later.</summary>
    public const int Beat = 34;
    private int _drums;
    private static float Rise(int i) => Atan2(Spine[i + 1].Y - Spine[i].Y, Spine[i].Z - Spine[i + 1].Z);
    private static readonly float[] Long = [.. Enumerable.Range(0, 6).Select(i => Vector3.Distance(Spine[i], Spine[i + 1]))];

    private bool _started; private int _tick; private Pose _pose, _from; private FoxAct _act = (FoxAct)(-1); private int _since; private float _speed, _phase, _go, _look, _nod, _tilt, _turning, _shut, _jaw, _prick, _high, _hang; private readonly float[] _sway = new float[5];
    private static float Turned(float a) => a - Round(a / Tau) * Tau;
    private static Vector3 Way(float yaw, float up) { var (s, c) = SinCos(yaw); var (h, f) = SinCos(up); return new(s * f, h, -c * f); }
    /// <summary>How wide its pupils are. A fox has the eyes of a cat.</summary>
    public float Pupil { get; private set; } = .3f;

    /// <param name="ticks">For how many ticks it has been doing this.</param>
    /// <param name="watch">What it looks at, or where it hears something.</param>
    /// <param name="far">How far the head may turn, in radians. A living neck ends at 1.2.</param>
    public void Tick(Vector3 feet, float yaw, FoxAct act, int ticks, Vector3? watch = null, float dark = 0, float slope = 0, float far = 1.2f)
    {
        _tick++; Bones.CopyTo(Before.AsSpan()); PlaceBefore = Place; bool jumped = !_started || Vector3.Distance(feet, Place.At) > 1.5f; _started = true; void To(ref float x, float want, float share) => x = jumped ? want : x + (want - x) * share;
        var moved = jumped ? default : feet - Place.At; float turned = jumped ? 0 : Turned(yaw - Place.Turn), pace = act == FoxAct.Leaps ? 0 : new Vector2(moved.X, moved.Z).Length() * 60, time = _tick / 60f + seed * 7.3f;
        float air = 0, pitch = 0; Pose want; float over = act switch { FoxAct.Goes => 14, FoxAct.Curls => 80, _ => 32 };
        if (act == FoxAct.Leaps)
        {
            // Up steep, over, and down on its nose. In the snow it stays a moment with only its tail out.
            float t = Math.Clamp((ticks - Up) / (float)(Down - Up), 0, 1); air = 4 * t * (1 - t) * .72f; pitch = ticks < Up ? .16f * Smooth(6, Up, ticks) : t < 1 ? float.Lerp(.62f, -1.02f, Smooth(0, 1, t)) : -1.02f * Smooth(Down + 12, Down, ticks);
            want = ticks < Up ? Gather : t < 1 ? Pose.Mix(Pose.Mix(Gather, Fly, Smooth(0, .25f, t)), Dive, Smooth(.55f, 1, t)) : ticks < Down + 46 ? Dive : Stand; over = ticks < Up ? 14 : 1;
            if (ticks >= Down + 46) want = Pose.Mix(Dive, Stand, Smooth(Down + 46, Down + 76, ticks));
        }
        else want = act switch { FoxAct.Goes or FoxAct.Stands => Stand, FoxAct.Listens => Listen, FoxAct.Curls => Ring, FoxAct.Drums or FoxAct.Begs => Upright, _ => Sit }; _drums = ticks;
        Place = (feet, yaw, jumped ? slope : Place.Slope + (slope - Place.Slope) * .2f, air, pitch); if (jumped) PlaceBefore = Place;
        if (act != _act) { _from = _pose; _since = 0; _act = act; } _since++; _pose = jumped ? want : Pose.Mix(_from, want, act == FoxAct.Leaps && ticks >= Up ? 1 : Smooth(0, over, _since));
        To(ref _speed, pace, .2f); To(ref _go, pace > .06f ? 1 : 0, .16f); To(ref _turning, turned * 60, .12f);
        // The tail hangs when it walks, streams behind when it runs, and stands out of the snow after a leap.
        To(ref _high, act == FoxAct.Leaps ? ticks > Down ? 1.0f : .75f : act == FoxAct.Listens ? .42f : _go * Smooth(1.2f, 4, _speed) * .55f, .10f); To(ref _hang, act is FoxAct.Sits or FoxAct.Curls ? 1 : 0, .07f);
        float look = 0, nod = 0; if (watch is { } what) { var way = what - feet - new Vector3(0, _pose.Root.Y + .20f, 0); float flat = new Vector2(way.X, way.Z).Length(); look = Math.Clamp(Turned(Atan2(way.X, -way.Z) - yaw), -far, far); nod = Math.Clamp(Atan2(way.Y, flat), -.8f, .8f); }
        // It tilts its head to one side and then to the other: so it hears how deep the mouse is.
        float tilt = 0; if (act == FoxAct.Listens) { nod = -.72f + .05f * Sin(time * 5); int beat = (int)Floor(time * .8f) % 4; tilt = beat switch { 0 => .42f, 1 => .42f, 2 => -.36f, _ => .05f }; look *= .35f; }
        if (act == FoxAct.Curls) (look, nod) = (.35f, -.30f + .02f * Sin(time * 1.2f)); if (act == FoxAct.Leaps) (look, nod) = (0, ticks < Up ? .25f : -.45f);
        To(ref _tilt, tilt, .12f); To(ref _look, look, act == FoxAct.Goes ? .10f : .08f); To(ref _nod, nod, .12f);
        float blink = (time + 2.1f) % 6.3f, shut = act == FoxAct.Curls ? 1 : act == FoxAct.Leaps && ticks > Down - 6 ? 1 : act == FoxAct.Sits ? .22f : .10f; if (blink < .16f) shut = Max(shut, Sin(blink / .16f * PI)); To(ref _shut, shut, act == FoxAct.Curls ? .05f : .5f);
        To(ref _jaw, _go * Smooth(3, 5, _speed) * .5f, .1f); To(ref _prick, act switch { FoxAct.Listens or FoxAct.Leaps => 1, FoxAct.Curls => .2f, _ => watch != null ? .65f : .25f }, .12f); float wide = .14f + .70f * dark; Pupil += (wide - Pupil) * .03f; if (jumped) Pupil = wide;
        float reach = _speed < 1 ? .56f : _speed < 2.8f ? .56f + (_speed - 1) * .24f / 1.8f : .80f + (_speed - 2.8f) * .34f; if (jumped) _footing.Clear(); _phase = (_phase + (jumped ? 0 : pace / reach / 60)) % 1; Solve(time, reach); if (jumped) Bones.CopyTo(Before.AsSpan());
    }

    private readonly Footing _footing = new(1, .055f);
    private void Solve(float time, float reach)
    {
        void Set(int i, (Vector3 At, Quaternion Turn) f, Vector3 scale) => Bones[i] = Bones[i] with { Translation = f.At, Rotation = Quaternion.Normalize(f.Turn), Scale = scale };
        float walk = _go * Smooth(1.7f, 1.1f, _speed), leap = _go * Smooth(3.4f, 4.4f, _speed), angle = Tau * _phase, spring = leap * Sin(angle), breath = Sin(time * (_act switch { FoxAct.Curls => 1.7f, FoxAct.Listens => 1.1f, _ => 2.6f + 5 * _go })), bend = Math.Clamp(_turning * .09f, -.42f, .42f) * (1 - _pose.Curl), curl = _pose.Curl, flat = _pose.Flat;
        var at = new Vector3[7]; at[0] = _pose.Root + new Vector3(walk * .006f * Sin(angle) - curl * .10f, -_go * .010f + _go * (1 - leap) * .008f * Sin(angle * 2) + leap * .045f * Max(0, Cos(angle)), 0); var yaws = new float[6]; float shift = walk * .08f * Sin(angle);
        for (int i = 0; i < 6; i++)
        {
            float a = i < 5 ? _pose.Back(i) + spring * (i switch { 0 => .50f, 1 => .30f, 2 => -.08f, 3 => -.38f, _ => -.2f }) : Rise(5) + _nod; if (i == 4) a += _nod * .42f - _go * (.10f + .28f * Smooth(1, 4, _speed)); yaws[i] = i switch { 5 => _look, 4 => _look * .60f, 3 => _look * .12f, _ => 0 } + bend * (i - 1) * .55f + curl * (-.35f + i switch { 0 => 0, 1 => .50f, 2 => 1.05f, 3 => 1.70f, 4 => 2.45f, _ => 2.75f });
            at[i + 1] = at[i] + Way(yaws[i], a) * Long[i] * Short(i);
        }
        float Short(int i) => i == 5 ? 1 : i == 4 ? 1 - .10f * flat : 1 - .08f * flat;
        Vector3 Right(int i, float roll) => new(Cos(yaws[i]) * Cos(roll), Sin(roll), Sin(yaws[i]));
        for (int i = 0; i < 5; i++) { float fat = 1 + (i is 2 or 3 ? .022f : .010f) * breath + .05f * flat; Set(i, DogBody.Frame(at[i], at[i + 1], Right(i, i switch { 0 => shift, 1 => shift * .5f, 3 => -shift, _ => 0 } + (i == 4 ? _tilt * .3f : 0))), new(fat, Short(i), fat)); }
        var skull = DogBody.Frame(at[5], at[6], Right(5, _tilt)); Set(Skull, skull, Vector3.One); var turn = Quaternion.Normalize(skull.Turn * Quaternion.Conjugate(Bind[Skull].Turn)); Vector3 On(Vector3 p) => skull.At + Vector3.Transform(p - Bind[Skull].At, turn);
        Set(Jaw, (On(Hinge), turn * Quaternion.CreateFromAxisAngle(Vector3.UnitX, .04f - _jaw * .7f) * Bind[Jaw].Turn), Vector3.One);
        for (int s = 0; s < 2; s++)
        {
            // Each ear listens for itself. One of them is always turned to what is behind her.
            float to = s == 0 ? -1 : 1, t = (time * .47f + s * .37f) % 1, flick = t < .05f ? Sin(t / .05f * PI) * .4f : 0, away = (.30f + .24f * Sin(time * .6f + s * 2.4f)) * (1 - _prick) - .22f * _prick + flick; Set(Ear + s, (On(DogBody.Side(EarAt, s)), turn * Quaternion.CreateFromYawPitchRoll(-to * away, .30f * leap, to * .10f * _prick)), Vector3.One);
            var eye = On(DogBody.Side(EyeAt, s)); var hinge = Vector3.Normalize(new Vector3(1, 0, to * .74f)); Set(Lid + s, (eye, turn * Quaternion.CreateFromAxisAngle(hinge, 1.05f - _shut * 1.75f)), Vector3.One); Set(Eye + s, (eye, turn), Vector3.One);
        }

        // ---- The tail: half as long as she is
        var hip = (At: Bones[Pelvis].Translation, Turn: Bones[Pelvis].Rotation); var chest = (At: Bones[Chest].Translation, Turn: Bones[Chest].Rotation); Vector3 From((Vector3 At, Quaternion Turn) hub, int bone, Vector3 p) => hub.At + Vector3.Transform(Vector3.Transform(p - Bind[bone].At, Quaternion.Conjugate(Bind[bone].Turn)), hub.Turn);
        var end = From(hip, Pelvis, Tails[0]); float side = -yaws[0];
        for (int k = 0; k < 5; k++)
        {
            float long_ = Vector3.Distance(Tails[k], Tails[k + 1]), sway = .05f * Sin(time * 1.3f - k * .7f) + _go * .10f * Sin(angle - k * .8f); _sway[k] += (sway - _sway[k]) * .2f;
            float up = float.Lerp(k switch { 0 => -.75f, 1 => -.72f, 2 => -.50f, 3 => -.20f, _ => .06f }, k switch { 0 => .30f, 1 => .28f, 2 => .18f, 3 => .10f, _ => .05f }, _high); up = float.Lerp(up, -.8f, _hang); side += _hang * (curl > .01f ? k switch { 0 => .55f, 1 => .75f, 2 => .75f, 3 => .70f, _ => .60f } : k switch { 0 => .50f, 1 => .65f, 2 => .60f, 3 => .50f, _ => .45f }) + _sway[k] * .6f - bend * .3f;
            var way = new Vector3(Sin(side) * Cos(up), Sin(up), Cos(side) * Cos(up)); var next = end + way * long_; float floor = .062f; if (next.Y < floor && way.Y < 0) { float down = Math.Clamp((floor - end.Y) / long_, -1, 1), rest = Sqrt(Max(0, 1 - down * down)); next = end + new Vector3(Sin(side) * rest, down, Cos(side) * rest) * long_; }
            Set(Tail + k, DogBody.Frame(end, next, new(Cos(side), 0, -Sin(side))), Vector3.One); end = next;
        }

        // ---- Feet
        bool stands = _act is not (FoxAct.Leaps or FoxAct.Curls), sitsUp = _act is FoxAct.Drums or FoxAct.Begs;
        for (int s = 0; s < 2; s++)
        {
            float to = s == 0 ? -1 : 1; Vector3 J(Vector3 v) => DogBody.Side(v, s);
            float duty = Min(float.Lerp(float.Lerp(.44f, .64f, walk), .30f, leap), .36f / reach), stance = reach * duty;
            // The hind foot comes down where the forefoot has just left: between the two the body goes on by this share of a stride. In a run both pairs jump.
            float share = float.Lerp(.5f, .75f, walk), hind = float.Lerp(s * .5f, .55f + s * .08f, leap), fore = float.Lerp(s * .5f + share, 1.10f + s * .12f, leap), wide = _go * (1 - leap) * (share * reach - (Legs[4].Z - Fores[4].Z)) * .5f;
            (float Along, float High) Step(float phase, float lift) { phase += _phase; phase -= Floor(phase); return phase < duty ? (stance * (phase / duty - .5f), 0) : (stance * (.5f - Smooth(0, 1, (phase - duty) / (1 - duty))), lift * Sin(PI * (phase - duty) / (1 - duty))); }
            var h = Step(hind, .055f + .05f * leap); var f = Step(fore, .065f + .05f * leap); float narrow = 1 - .72f * _go * (1 - .4f * leap); var ring = new Vector3(curl * (s == 1 ? .02f : .0f), 0, 0);
            // Hind leg
            var hock = J(_pose.Hock with { X = _pose.Hock.X * narrow }) + ring + new Vector3(0, h.High * _go, h.Along * _go + wide); hock = _footing.Hold(2 + s, hock, h.High == 0 || _go < .1f, stands, _go, Place.At, Place.Turn); float roll = _go * (h.High > 0 ? -.60f * h.High / .055f : .38f * Smooth(0, .15f, h.Along)); if (roll > 0) hock.Y += roll * .045f;
            var sole = Vector3.Normalize(Vector3.Lerp(Vector3.Normalize(Legs[3] - Legs[2]), new(0, -.10f, -1), flat)); sole = Vector3.Transform(sole, Quaternion.CreateFromAxisAngle(Vector3.UnitX, roll > 0 ? -roll * .7f : roll)); if (_act == FoxAct.Leaps && Place.Air > 0) sole = Vector3.Normalize(Vector3.Lerp(sole, new(0, -.35f, 1), Smooth(0, .3f, Place.Air))); float bone = Vector3.Distance(Legs[2], Legs[3]); var foot = hock + sole * bone; if (foot.Y < .022f && Place.Air <= 0) { float up = .022f - foot.Y; foot.Y += up; if (flat < .5f) hock.Y += up; }
            int b = Leg + s * 4; var from = From(hip, Pelvis, J(Legs[0])); Two(b, from, ref hock, Legs, new Vector3(to * (.08f + .02f * flat + curl), .15f + .8f * flat * (1 - curl), -1)); Set(b + 2, DogBody.Frame(hock, foot, Vector3.UnitX), new(1, Vector3.Distance(hock, foot) / bone, 1)); var toe = foot + Vector3.Transform(J(Legs[4]) - J(Legs[3]), Quaternion.CreateFromAxisAngle(Vector3.UnitX, h.High > 0 ? -_go * h.High * 14 : 0)); Set(b + 3, DogBody.Frame(foot, toe, Vector3.UnitX), Vector3.One);
            // Foreleg
            var wrist = J(_pose.Wrist with { X = _pose.Wrist.X * narrow }) + new Vector3(curl * .06f, f.High * _go, f.Along * _go - wide); if (sitsUp)
            {
                // The paw swings out and comes down fast. Begging, the two of them tremble a little.
                wrist += new Vector3(to * .026f, .012f, -.058f); /* round the drum of its belly */ float beat = _act == FoxAct.Drums ? ((_drums / (float)Beat + s * .5f) % 1 + 1) % 1 : .5f, out_ = _act == FoxAct.Drums ? Smooth(0, .55f, beat) * (1 - Smooth(.80f, 1, beat)) : .35f; wrist += new Vector3(to * (.045f * out_ - (_act == FoxAct.Begs ? .022f : 0)), .045f * out_ + (_act == FoxAct.Begs ? .035f + .003f * Sin(time * 31 + s) : 0), -.085f * out_);
            }
            wrist = _footing.Hold(s, wrist, f.High == 0 || _go < .1f, stands && !sitsUp, _go, Place.At, Place.Turn); var palm = Vector3.Normalize(Vector3.Lerp(Vector3.Normalize(Fores[3] - Fores[2]), new(to * .10f, -.10f, -1), curl)); if (sitsUp) palm = Vector3.Normalize(new(-to * (_act == FoxAct.Drums ? .45f : .15f), -.80f, -.55f)); float drop = f.High > 0 ? _go * f.High * 15 : _act == FoxAct.Leaps && Place.Air > 0 ? .5f : 0; palm = Vector3.Transform(palm, Quaternion.CreateFromAxisAngle(Vector3.UnitX, -drop)); var tip = Vector3.Transform(Vector3.Normalize(J(Fores[4]) - J(Fores[3])), Quaternion.CreateFromAxisAngle(Vector3.UnitX, -drop * 1.2f));
            b = Arm + s * 4; from = From(chest, Chest, J(Fores[0])); Two(b, from, ref wrist, Fores, new(to * .10f, 0, 1)); var knuckles = wrist + palm * Vector3.Distance(Fores[2], Fores[3]); if (knuckles.Y < .020f && Place.Air <= 0) { if (curl < .5f) wrist.Y += .020f - knuckles.Y; knuckles.Y = .020f; } Set(b + 2, DogBody.Frame(wrist, knuckles, Vector3.UnitX), Vector3.One); Set(b + 3, DogBody.Frame(knuckles, knuckles + tip * .03f, Vector3.UnitX), Vector3.One);
        }
        void Two(int bone, Vector3 from, ref Vector3 to, Vector3[] j, Vector3 pole)
        {
            float one = Vector3.Distance(j[0], j[1]), two = Vector3.Distance(j[1], j[2]); var way = to - from; float far = way.Length(), most = (one + two) * 1.10f; if (far > most) to = from + way * (most / far); far = Min(far, most); float grow = Max(1, far / ((one + two) * .985f));
            var knee = HindMotion.Knee(from, to, one * grow, two * grow, pole); knee.Y = Max(knee.Y, .030f); Set(bone, DogBody.Frame(from, knee, Vector3.UnitX), new(1, Vector3.Distance(from, knee) / one, 1)); Set(bone + 1, DogBody.Frame(knee, to, Vector3.UnitX), new(1, Vector3.Distance(knee, to) / two, 1));
        }
    }

    /// <summary>The way from the fox's own space into the world, between two ticks. In the air it turns around the middle of its body.</summary>
    public Matrix4x4 Set_(float blend)
    {
        var (a, b) = (PlaceBefore, Place); var middle = new Vector3(0, .30f, 0);
        return Matrix4x4.CreateTranslation(-middle) * Matrix4x4.CreateRotationX(float.Lerp(a.Pitch, b.Pitch, blend)) * Matrix4x4.CreateTranslation(middle + new Vector3(0, float.Lerp(a.Air, b.Air, blend), 0)) * Matrix4x4.CreateRotationX(float.Lerp(a.Slope, b.Slope, blend)) * Matrix4x4.CreateRotationY(-(a.Turn + Turned(b.Turn - a.Turn) * blend)) * Matrix4x4.CreateTranslation(Vector3.Lerp(a.At, b.At, blend));
    }
}

/// <summary>Draws a fox between two ticks.</summary>
internal sealed class FoxSight(FoxMotion motion, FoxCoat coat = FoxCoat.White, float size = 1)
{
    private static readonly Stock[] Models = [.. Enum.GetValues<FoxCoat>().Select(c => new Stock(Levels.Length, i => Model(c, i)))];
    private static SkinnedModel Model(FoxCoat coat, int level) => DogCoat.Grow(CatSight.Painted(p => Paint(coat, p), Kept.Load("fox-" + Levels[level].Name)), DogLook.Skin, FoxBody.Frame);
    public float Wet;
    private readonly Stock.Poses _poses = Models[(int)coat].Own();
    /// <summary>Makes it beside the game. True when it can be drawn without a stop.</summary>
    public static bool Ready(FoxCoat coat) => Models[(int)coat].Ready();

    /// <summary>By night two eyes give back whatever light there is, and one sees them before one sees her.</summary>
    public static void Shine(Canvas canvas, Bone[] before, Bone[] bones, Matrix4x4 place, float seed)
    {
        float t = canvas.Time + seed * 1.7f, blend = canvas.Blend, far = Vector3.Distance(place.Translation, canvas.Eye); if (far is < 3.5f or > 60 || t % 4.7f < .12f) return; var skull = Vector3.Transform(Vector3.Lerp(before[FoxBody.Neck].Translation, bones[FoxBody.Neck].Translation, blend), place);
        for (int s = 0; s < 2; s++) { var eye = Vector3.Transform(Vector3.Lerp(before[FoxBody.Eye + s].Translation, bones[FoxBody.Eye + s].Translation, blend), place); var look = Vector3.Normalize(canvas.Eye - eye); if (Vector3.Dot(look, Vector3.Normalize(eye - skull)) > .1f) canvas.Glow(eye + look * .035f, .008f + .0006f * far); }
    }
    public void Shine(Canvas canvas) { if (Ready(coat)) Shine(canvas, motion.Before, motion.Bones, motion.Set_(canvas.Blend) * Matrix4x4.CreateScale(size), (int)coat + size); }

    public void Draw(Scene scene, Vector3 eye, float blend, int level = -1)
    {
        if (!Ready(coat)) return;
        var place = motion.Set_(blend) * Matrix4x4.CreateScale(size); Add(level >= 0 ? level : Pelts.Level(place.Translation, eye, 4, 17), false); if (Vector3.Distance(place.Translation, eye) < 16) Add(2, true);
        void Add(int model, bool shadow)
        {
            var pose = _poses[model]; pose.Blend(motion.Before, motion.Bones, blend); int first = scene.Batches.Count; pose.AddTo(scene, place, new(5, Wet, motion.Pupil, 0));
            for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Id = shadow ? "fox-shade" : "fox", ShadowCascades = 0b0011, Passes = shadow ? scene.Batches[i].Passes & RenderPass.Shadow : scene.Batches[i].Passes & ~RenderPass.Shadow };
        }
    }
}
