using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Hounds.OtterBody;
using static MantisProject.Hounds.Grain;

namespace MantisProject.Hounds;

using Bone = Mantis.Rendering.Bone;

/// <summary>What an otter can be busy with. Runs: in bounds, on all fours. Stands: upright, and looks about. Eats: both hands at its mouth. Seen: caught with its cheeks full, it does not even breathe.
/// Held: it folds its hands, looks elsewhere, and swallows when nobody expects it. Leads: it walks upright with its right hand held out for a light.
/// Bows: with the light in its hand, slow and deep, 200 ticks long. Sets: it looks down for a while, bends and puts the light on the ground, see <see cref="OtterMotion.Down"/>.</summary>
internal enum OtterAct { Stands, Runs, Eats, Seen, Held, Leads, Bows, Sets }

/// <summary>Moves the bones of the otter, one tick after the other. Nothing here reaches the rules.</summary>
internal sealed class OtterMotion
{
    public readonly Bone[] Before = [.. OtterBody.Frame.Rest], Bones = [.. OtterBody.Frame.Rest];
    public (Vector3 At, float Turn, float Slope) Place { get; private set; }
    public (Vector3 At, float Turn, float Slope) PlaceBefore { get; private set; }
    /// <summary>How often it bites off a piece, in ticks after it began to eat.</summary>
    public static readonly int[] Bites = [4, 26, 47];

    /// <summary>When it lets go of the light, and when it stands again, in ticks after it began to set it down.</summary>
    public const int Down = 118, Done = 150;

    private bool _started; private int _tick; private float _speed, _phase, _up = 1, _go, _full, _chew, _look, _nod, _turning, _hold, _fold, _lamp, _low, _bow, _reach; private readonly float[] _wave = new float[4];
    private static float Turned(float a) => a - Round(a / Tau) * Tau;
    private static Vector3 Way(float yaw, float up) { var (s, c) = SinCos(yaw); var (h, f) = SinCos(up); return new(s * f, h, -c * f); }
    private static float Up(Vector3 a, Vector3 b) => Atan2(b.Y - a.Y, a.Z - b.Z);
    private static readonly Vector3[] Spine = [Root, Middle, Heart, Withers, Nape, Snout];
    private static readonly float[] Stand = [.. Enumerable.Range(0, 5).Select(i => Up(Spine[i], Spine[i + 1]))], Long = [.. Enumerable.Range(0, 5).Select(i => Vector3.Distance(Spine[i], Spine[i + 1]))];

    /// <param name="ticks">For how many ticks it has been doing this.</param>
    /// <param name="watch">What it looks at, if anything.</param>
    public void Tick(Vector3 feet, Vector3 face, OtterAct act, int ticks, Func<Vector3, Vector3> floor, Vector3? watch = null)
    {
        _tick++; Bones.CopyTo(Before.AsSpan()); PlaceBefore = Place; float yaw = Atan2(face.X, -face.Z); bool jumped = !_started || Vector3.Distance(feet, Place.At) > 1.5f; _started = true;
        var moved = jumped ? default : feet - Place.At; float turned = jumped ? 0 : Turned(yaw - Place.Turn), pace = new Vector2(moved.X, moved.Z).Length() * 60, time = _tick / 60f; void To(ref float x, float want, float share) => x = jumped ? want : x + (want - x) * share;
        var ahead = Way(yaw, 0); float slope = Atan2(floor(feet + ahead * .2f).Y - floor(feet - ahead * .2f).Y, .4f); if (Abs(slope) > .7f) slope = 0; Place = (feet, yaw, jumped ? slope : Place.Slope + (slope - Place.Slope) * .2f); if (jumped) PlaceBefore = Place;
        To(ref _speed, pace, .2f); To(ref _go, pace > .1f ? 1 : 0, .16f); To(ref _up, act == OtterAct.Runs ? 0 : 1, act == OtterAct.Runs ? .20f : .17f); To(ref _turning, turned * 60, .15f); To(ref _hold, act is OtterAct.Eats or OtterAct.Seen ? 1 : 0, .25f); To(ref _fold, act == OtterAct.Held ? 1 : 0, .16f); To(ref _lamp, act is OtterAct.Leads or OtterAct.Bows || act == OtterAct.Sets && ticks < Down + 6 ? 1 : 0, .12f);
        // It takes its time to go down, stays there for a breath, and comes up slower still.
        To(ref _bow, act == OtterAct.Bows ? Smooth(14, 78, ticks) * (1 - Smooth(118, 192, ticks)) : 0, .5f); To(ref _reach, act == OtterAct.Sets ? Smooth(66, 108, ticks) * (1 - Smooth(Down + 4, Done, ticks)) : 0, .5f);
        bool still = act == OtterAct.Seen; float since = 99; if (act == OtterAct.Eats) foreach (int b in Bites) if (ticks >= b) since = ticks - b;
        // Every bite fills the cheeks a little more. It chews fast, like something that must be gone soon. When it is held it chews once, stops, and swallows.
        float full = act switch { OtterAct.Eats => .35f + .65f * Bites.Count(b => ticks > b + 6) / 3f, OtterAct.Seen => 1, OtterAct.Held => ticks < 118 ? 1 : 0, _ => _full * .97f }; To(ref _full, full, act == OtterAct.Held ? .14f : .2f);
        float gulp = act == OtterAct.Held ? Bump(ticks, 112, 134) : 0, slow = act == OtterAct.Held && ticks is > 52 and < 84 ? 1 : 0;
        float chew = act == OtterAct.Eats ? since < 9 ? .55f * Sin(PI * since / 9) : .16f * (.5f + .5f * Sin((ticks - 9) * .85f)) : slow > 0 ? .10f * (.5f + .5f * Sin(ticks * .38f)) : still ? .02f : act == OtterAct.Runs ? .06f : 0; To(ref _chew, chew, still ? .5f : .55f);
        float look = 0, nod = 0; if (watch is { } what) { var way = what - feet - new Vector3(0, .55f, 0); look = Math.Clamp(Turned(Atan2(way.X, -way.Z) - yaw), -1.1f, 1.1f); nod = Math.Clamp(Atan2(way.Y, new Vector2(way.X, way.Z).Length()), -.4f, .9f); }
        // Held, it looks at the river, at the sky, and last at you.
        if (act == OtterAct.Held) { float away = ticks < 40 ? 0 : ticks < 96 ? .85f : ticks < 140 ? -.70f : 0; look = float.Lerp(look, look + away, 1); if (away != 0) nod = ticks < 96 ? .10f : .45f; }
        if (act == OtterAct.Eats) { look *= .3f; nod = -.16f + (since < 9 ? -.16f * Sin(PI * since / 9) : .03f * Sin(ticks * .85f)); }
        if (act == OtterAct.Sets) { nod = -.62f * (1 - Smooth(Down + 8, Done, ticks)) + .62f * _reach; look = -.10f; } if (act == OtterAct.Bows) { look *= 1 - _bow; nod *= 1 - _bow; }
        if (act == OtterAct.Leads) look += .25f * Sin(time * 1.7f); To(ref _look, look, still ? .5f : .13f); To(ref _nod, nod, still ? .5f : act == OtterAct.Eats ? .4f : .12f);
        float beat = _up > .5f ? MathF.Min(6.5f, pace / .36f) : pace / 1.02f; _phase = (_phase + beat / 60) % 1; To(ref _low, act == OtterAct.Eats ? 1 : 0, .15f);
        float breath = still ? 0 : Sin(time * (act == OtterAct.Held ? 13 : 8)); Solve(time, breath, gulp, still); if (jumped) Bones.CopyTo(Before.AsSpan());
        static float Bump(int t, int a, int b) => t <= a || t >= b ? 0 : Sin(PI * (t - a) / (b - a));
    }

    private void Solve(float time, float breath, float gulp, bool still)
    {
        void Set(int i, (Vector3 At, Quaternion Turn) f, Vector3 scale) => Bones[i] = Bones[i] with { Translation = f.At, Rotation = Quaternion.Normalize(f.Turn), Scale = scale };
        float up = Smooth(0, 1, _up), four = 1 - up, run = four * _go, walk = up * _go, angle = Tau * _phase, rock = Sin(angle), waddle = walk * rock, bend = Math.Clamp(_turning * .10f, -.4f, .4f);
        // On four feet the back is a spring: round when the hind feet come forward, long when they push.
        float arch = run * Sin(angle), hop = run * Max(0, Cos(angle)) * .055f; float[] flat = [.18f + .75f * arch, .10f + .30f * arch, -.12f - .40f * arch, .16f - .35f * arch, -.02f - .05f * arch];
        // Eating it bows over what it has. Upright and in a hurry it leans ahead.
        float deep = _bow + 1.02f * _reach, bow = .10f * _low, lean = .16f * walk; float[] tall = [Stand[0] - bow * .3f - lean * .5f, Stand[1] - bow - lean, Stand[2] - bow * 1.6f - lean, Stand[3] - bow * 1.2f - lean * .5f + _nod * .2f - gulp * .10f, Stand[4] + _nod - gulp * .12f];
        // A deep bow begins in the hips and ends with the hat.
        for (int i = 0; i < 5; i++) tall[i] -= deep * (i switch { 0 => .42f, 1 => 1.02f, 2 => 1.38f, 3 => 1.62f, _ => .92f });
        var at = new Vector3[6]; at[0] = Vector3.Lerp(new(0, .135f + hop - .02f * arch, .165f), Root + new Vector3(waddle * .012f, .012f * _go * Abs(Cos(angle)) + .030f * deep, .050f * deep), up); var lean_ = new float[5];
        for (int i = 0; i < 5; i++)
        {
            float a = float.Lerp(flat[i], tall[i], up), yaw = i == 4 ? _look : i == 3 ? _look * .45f : bend * (i - 1) * four; var way = Way(0, a); if (i >= 3) { float level = Cos(a); way = Way(yaw, a); if (i == 3 && up > .5f) way = Vector3.Normalize(Way(0, a) + new Vector3(Sin(_look) * .10f, 0, 0)); } else way = Vector3.Normalize(way + new Vector3(yaw * four, 0, 0));
            lean_[i] = yaw; at[i + 1] = at[i] + way * Long[i];
        }
        Vector3 Right(int i, float roll) { float yaw = i switch { 4 => _look, 3 => _look * .5f, 2 => _look * .12f * up, _ => 0 }; return new(Cos(yaw) * Cos(roll), Sin(roll), Sin(yaw)); }
        float slim = 1 - .13f * four, stretch = 1 - .06f * arch; var hip = DogBody.Frame(at[0], at[1], Right(0, waddle * .10f)); var chest = DogBody.Frame(at[2], at[3], Right(2, -waddle * .09f));
        Set(Pelvis, hip, new(slim, 1, slim)); Set(Loin, DogBody.Frame(at[1], at[2], Right(1, 0)), new(slim + .012f * breath, 1, slim + .020f * breath)); Set(Chest, chest, new(1 + .012f * breath, 1, 1 + .016f * breath)); Set(Neck, DogBody.Frame(at[3], at[4], Right(3, 0)), new(1 + .10f * gulp, 1, 1 + .14f * gulp));
        var skull = DogBody.Frame(at[4], at[5], Right(4, _low * .10f * Sin(time * 3))); Set(Skull, skull, Vector3.One); var turn = Quaternion.Normalize(skull.Turn * Quaternion.Conjugate(Bind[Skull].Turn)); Vector3 On(Vector3 p) => skull.At + Vector3.Transform(p - Bind[Skull].At, turn);
        Set(Jaw, (On(Hinge), turn * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -_chew) * Bind[Jaw].Turn), Vector3.One);
        for (int s = 0; s < 2; s++)
        {
            float to = s == 0 ? -1 : 1, move = _chew * (s == 0 ? 1.2f : .7f), full = _full * (1 + .10f * Sin(_tick * .85f + s * 2) * (_chew > .02f && !still ? 1 : 0)) + move * .5f;
            Set(Cheek + s, (On(DogBody.Side(CheekAt, s) + new Vector3(to * .0060f, -.0022f, -.002f) * full), turn), new(1 + .42f * full, 1 + .32f * full, 1 + .20f * full));
            float ear = .15f * Sin(time * 1.9f + s * 2.4f) * (still ? 0 : 1) + .9f * run + (still ? -.25f : 0); Set(Ear + s, (On(DogBody.Side(EarAt, s)), turn * Quaternion.CreateFromYawPitchRoll(-to * ear, 0, -to * .3f * run)), Vector3.One);
            float blink = (time + 2.1f) % 3.9f, shut = still ? -.12f : blink < .14f ? Sin(blink / .14f * PI) : .06f + gulp * .8f; var eye = On(DogBody.Side(EyeAt, s)); var hinge = Vector3.Normalize(new Vector3(.62f, 0, to * .80f)); Set(Lid + s, (eye, turn * Quaternion.CreateFromAxisAngle(hinge, 1.0f - shut * 1.9f)), new(1, .94f + .06f * Max(0, shut), 1)); Set(Eye + s, (eye, turn), Vector3.One);
        }
        // ---- The tail lies on the ground behind it, or follows the wave of the back
        var tail = hip.At + Vector3.Transform(Tails[0] - Bind[Pelvis].At, Quaternion.Normalize(hip.Turn * Quaternion.Conjugate(Bind[Pelvis].Turn))); tail = Vector3.Lerp(tail, Tails[0] + (at[0] - Root), up); float side = 0;
        for (int k = 0; k < 4; k++)
        {
            float long_ = Vector3.Distance(Tails[k], Tails[k + 1]), rest = Up(Tails[k], Tails[k + 1]); _wave[k] += ((k == 0 ? arch * .55f : _wave[k - 1]) - _wave[k]) * .38f; float level = float.Lerp(.20f - .10f * k + _wave[k], -(rest - PI), up);
            side += float.Lerp(-bend * .5f, .10f * Sin(time * 1.1f - k * .8f) * (still ? .4f : 1) + .16f * walk * Sin(angle - k * .9f), up); var way = new Vector3(Sin(side) * Cos(level), up > .5f ? Sin(level) * -1 : -Sin(level), Cos(side) * Cos(level)); if (up > .5f) way.Y = Tails[k + 1].Y - tail.Y > 0 ? 0 : (Tails[k + 1].Y - tail.Y) / long_;
            var next = tail + Vector3.Normalize(way) * long_; next.Y = Max(next.Y, Tails[k + 1].Y); Set(Tail + k, DogBody.Frame(tail, next, new(Cos(side), 0, -Sin(side))), Vector3.One); tail = next;
        }
        // ---- Hands and feet
        for (int s = 0; s < 2; s++)
        {
            float to = s == 0 ? -1 : 1; Vector3 J(Vector3 v) => DogBody.Side(v, s); Vector3 From((Vector3 At, Quaternion Turn) hub, int bone, Vector3 p) => hub.At + Vector3.Transform(Vector3.Transform(J(p) - Bind[bone].At, Quaternion.Conjugate(Bind[bone].Turn)), hub.Turn);
            // A foot on the ground goes back as fast as the body goes ahead, so it stays where it is.
            (float Along, float High) Step(float phase, float duty, float reach, float lift) { phase -= Floor(phase); return phase < duty ? (reach * (phase / duty - .5f), 0) : (reach * (.5f - Smooth(0, 1, (phase - duty) / (1 - duty))), lift * Sin(PI * (phase - duty) / (1 - duty))); }
            var gait = Step(_phase + (s == 0 ? .5f : 0), .58f, Min(.20f, .36f * .58f), .045f); var leap = Step(_phase + .60f + s * .05f, .34f, .34f * 1.02f, .06f); var land = Step(_phase + .16f + s * .09f, .34f, .34f * 1.02f, .07f);
            var heel = Vector3.Lerp(J(new(.058f, .020f, .215f)) + new Vector3(0, leap.High * _go, leap.Along * _go), J(Legs[2]) + new Vector3(0, gait.High * _go, gait.Along * _go), up); float roll = up * _go * (gait.High > 0 ? -.45f : .25f * Smooth(.02f, .10f, gait.Along)) + four * _go * (leap.High > 0 ? -.9f : 0); heel.Y += Max(0, roll) * .06f;
            var toes = heel + Vector3.Transform(J(Legs[3]) - J(Legs[2]), Quaternion.CreateFromAxisAngle(Vector3.UnitX, roll > 0 ? -roll : -roll * .6f - .0f)); if (roll < 0 && four > .5f) toes = heel + Vector3.Transform(J(Legs[3]) - J(Legs[2]), Quaternion.CreateFromAxisAngle(Vector3.UnitX, roll));
            var hipAt = From(hip, Pelvis, Legs[0]); Two(Leg + s * 3, hipAt, ref heel, Legs, new Vector3(to * .55f, .35f, -1)); Set(Leg + s * 3 + 2, DogBody.Frame(heel, toes + (heel - heel), Vector3.UnitX), Vector3.One);

            // Hands: at the mouth, folded on the belly, held out for a light, hanging, or on the ground.
            var shoulder = From(chest, Chest, Fores[0]); var mouth = On(new(0, .512f, -.142f)); var hang = shoulder + new Vector3(to * .020f, -.108f + .010f * breath, -.052f + walk * .035f * rock * -to);
            var wrist = Vector3.Lerp(J(new(.044f, .024f, 0)) with { Z = shoulder.Z - .015f } + new Vector3(0, land.High * _go, land.Along * _go), hang, up); var fingers = Vector3.Normalize(Vector3.Lerp(new(0, -.12f, -1), new(-to * .15f, -.75f, -.65f), up)); var palm = Vector3.UnitX; float curl = .30f * up;
            float hold = Smooth(0, 1, _hold), fold = Smooth(0, 1, _fold), lamp = s == 1 ? Smooth(0, 1, _lamp) : 0;
            // The end of the cucumber lies between both hands and points at the mouth.
            wrist = Vector3.Lerp(wrist, mouth + new Vector3(to * .025f, -.010f - .004f * _low, .012f), hold); fingers = Vector3.Normalize(Vector3.Lerp(fingers, new(-to * .55f, .45f, -.75f), hold)); curl = float.Lerp(curl, 1.0f, hold); palm = Vector3.Normalize(Vector3.Lerp(palm, new(.45f, to * .8f, 0), hold));
            var belly = at[2] + new Vector3(to * .036f, -.004f, -.082f); wrist = Vector3.Lerp(wrist, belly + new Vector3(0, .004f * Sin(time * 5 + s * 2), -.002f * s), fold); fingers = Vector3.Normalize(Vector3.Lerp(fingers, new(-to * 1, -.10f + .25f * s, -.12f), fold)); curl = float.Lerp(curl, .55f, fold); palm = Vector3.Normalize(Vector3.Lerp(palm, new(.15f, to * -.9f, 0), fold));
            wrist = Vector3.Lerp(wrist, shoulder + new Vector3(.030f, .010f + .006f * waddle, -.112f), lamp); fingers = Vector3.Normalize(Vector3.Lerp(fingers, new(-.1f, .25f, -1), lamp)); curl = float.Lerp(curl, 1.25f, lamp);
            // Bowing it holds the light aside, setting it down it reaches as far as it can.
            if (lamp > 0) { wrist = Vector3.Lerp(wrist, new(.135f, .185f, -.085f), _bow * lamp); wrist = Vector3.Lerp(wrist, new(.060f, .055f + .10f * (1 - _reach), -.200f), Smooth(0, 1, _reach)); }
            Two(Arm + s * 4, shoulder, ref wrist, Fores, Vector3.Lerp(new Vector3(to * .25f, .1f, 1), new Vector3(to * .8f, -.7f, .4f), up)); float a = Vector3.Distance(Fores[2], Fores[3]), b = Vector3.Distance(Fores[3], Fores[4]); var knuckles = wrist + fingers * a; var hand = DogBody.Frame(wrist, knuckles, palm); Set(Arm + s * 4 + 2, hand, Vector3.One);
            // The fingers close toward the palm, which is below.
            Set(Arm + s * 4 + 3, (knuckles, Quaternion.Normalize(hand.Turn * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -curl))), Vector3.One);
        }
        void Two(int bone, Vector3 from, ref Vector3 to, Vector3[] j, Vector3 pole)
        {
            float one = Vector3.Distance(j[0], j[1]), two = Vector3.Distance(j[1], j[2]); var way = to - from; float far = way.Length(), most = (one + two) * 1.10f; if (far > most) to = from + way * (most / far); far = Min(far, most); float grow = Max(1, far / ((one + two) * .985f));
            var knee = HindMotion.Knee(from, to, one * grow, two * grow, pole); Set(bone, DogBody.Frame(from, knee, Vector3.UnitX), new(1, grow, 1)); Set(bone + 1, DogBody.Frame(knee, to, Vector3.UnitX), new(1, grow, 1));
        }
    }

    /// <summary>The way from the otter's own space into the world, between two ticks.</summary>
    public Matrix4x4 Stand_(float blend) { var (a, b) = (PlaceBefore, Place); return Matrix4x4.CreateRotationX(float.Lerp(a.Slope, b.Slope, blend) * (1 - _up)) * Matrix4x4.CreateRotationY(-(a.Turn + Turned(b.Turn - a.Turn) * blend)) * Matrix4x4.CreateTranslation(Vector3.Lerp(a.At, b.At, blend)); }
    /// <summary>Where something hangs that a hand holds: its origin lies in the closed fingers, Y is up from the palm's side to the thumb, -Z goes where the fingers point.</summary>
    public Matrix4x4 Hand(int side, float blend) => At(Arm + side * 4 + 2, new(0, .020f, -.010f), blend);
    /// <summary>The top of its head, for a hat. Y goes up, -Z ahead.</summary>
    public Matrix4x4 Crown(float blend) => At(Skull, default, blend, new Vector3(0, .5895f, -.030f));
    /// <summary>The piece it eats, with its own Z along the piece. It gets shorter from the end that is in the mouth.</summary>
    /// <param name="length">How long the piece was, and <paramref name="left"/> how much of it is left.</param>
    public Matrix4x4 Food(float blend, float length, float left = 1) => Matrix4x4.CreateScale(1, 1, left) * Matrix4x4.CreateTranslation(0, 0, -length * left * .5f) * Matrix4x4.CreateRotationX(-.42f) * At(Skull, default, blend, new Vector3(0, .5235f, -.1130f));
    private Matrix4x4 At(int bone, Vector3 off, float blend, Vector3? bind = null)
    {
        var (a, b) = (Before[bone], Bones[bone]); var turn = Quaternion.Slerp(a.Rotation, b.Rotation, blend); var at = Vector3.Lerp(a.Translation, b.Translation, blend);
        if (bind is { } p) { var local = Vector3.Transform(p - Bind[bone].At, Quaternion.Conjugate(Bind[bone].Turn)); return Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(turn * Quaternion.Conjugate(Bind[bone].Turn))) * Matrix4x4.CreateTranslation(at + Vector3.Transform(local, turn)) * Stand_(blend); }
        // Along the bone is ahead.
        return Matrix4x4.CreateRotationX(-PI / 2) * Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(at + Vector3.Transform(off, turn)) * Stand_(blend);
    }
}

/// <summary>Draws the otter between two ticks.</summary>
internal sealed class OtterSight(OtterMotion motion)
{
    private static readonly SkinnedModel?[] Models = new SkinnedModel?[Levels.Length];
    private static SkinnedModel Model(int level) => Models[level] ??= DogCoat.Grow(Kept.Load("otter-" + Levels[level].Name), Levels[level].Detail.Shells, DogLook.Skin, DogLook.Fur, DogLook.Hair, OtterBody.Frame);
    private readonly SkinPose?[] _poses = new SkinPose?[Levels.Length];

    public void Draw(Scene scene, Vector3 eye, float blend, int level = -1)
    {
        var place = motion.Stand_(blend); Add(level >= 0 ? level : Vector3.Distance(place.Translation, eye) < 3.5f ? 0 : 1, false); Add(2, true);
        void Add(int model, bool shadow)
        {
            var pose = _poses[model] ??= Model(model).CreatePose(SkinningMode.Gpu); pose.Blend(motion.Before, motion.Bones, blend); int first = scene.Batches.Count; pose.AddTo(scene, place, new(1, 1, 0, 0));
            for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Id = shadow ? "otter-shade" : "otter", Passes = shadow ? scene.Batches[i].Passes & RenderPass.Shadow : scene.Batches[i].Passes & ~RenderPass.Shadow };
        }
    }
}
