using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Hounds.Grain;

namespace MantisProject.Hounds;

/// <summary>
/// A crane with a red crown, as high as a child of twelve and more than two metres from tip to tip. White, with a black neck, and black feathers on the arm that hang over the tail when the wing is closed.
/// It looks north (-Z). Its heart is the point (0, 0, 0) of the body, and <see cref="High"/> metres above the ground when it stands.
/// </summary>
internal static class Crane
{
    public const float High = .80f; private const float Upper = .34f, Lower = .37f; private const int Links = 15;
    private const int Rests = 0, Flies = 1, Skull = 2, White = 3, Dark = 4, Thigh = 5, Shin = 6, Foot = 7, Arm = 8, Hand = 10, Calls = 12, Kinds = 13; private const float Close = 9, Speck = 32;
    private static readonly Task<Mesh>?[] Shapes = new Task<Mesh>?[Kinds * 3];
    /// <summary>They are made beside the game, while one is still far away.</summary>
    public static void Ahead() { for (int i = 0; i < Shapes.Length; i++) Of(i); }
    private static Task<Mesh> Of(int i) { lock (Shapes) return Shapes[i] ??= Backstage.Run(() => Make(i), later: true); }
    private static Mesh? Shape(int i, int step) { var made = Of(i + step * Kinds); if (Show.Stage != null || made.IsFaulted) made.GetAwaiter().GetResult(); return made.IsCompleted ? made.Result : null; }
    private static Mesh Make(int i)
    {
        // From afar only what is as long as a hand remains. A link of the neck is made one thick, so it has a measure of its own.
        var c = i >= Kinds * 2 ? new Craft { Detail = .1f, Broad = 1.6f, Least = (i % Kinds) switch { White or Dark => 1.9f, Arm or Arm + 1 => .215f, Hand or Hand + 1 => .24f, Rests or Flies => .24f, Thigh => .12f, _ => .03f } } : i >= Kinds ? new Craft { Detail = .2f, Least = .06f } : new Craft { Detail = .45f }; switch (i % Kinds)
        {
            case Rests: Body(c, false); break; case Flies: Body(c, true); break; case Skull: Head(c, 0); break; case Calls: Head(c, 1); break; case White: Link(c, Stuff.Down); break; case Dark: Link(c, Stuff.Feather); break;
            case Thigh: Leg(c); break; case Shin: c.Stalk(Stuff.Black, [new(0, 0, 0), new(0, 0, -Lower * .5f), new(0, 0, -Lower)], .0105f, .0085f, 8, 1, 2); c.Carve(new Clay().Egg(0, default, new(.0135f, .0135f, .019f), .004f), .005f, (_, _) => (Stuff.Black, 1, 1)); break;
            case Foot: Toes(c); break; case Arm or Arm + 1: Inner(c, i % Kinds == Arm ? -1 : 1); break; default: Outer(c, i % Kinds == Hand ? -1 : 1); break;
        }
        return c.Done();
    }
    private static Vector3 V(float x, float y, float z) => new(x, y, z);
    private static readonly Vector3 Root = new(0, .045f, -.255f), Hip = new(.048f, -.085f, .035f), Shoulder = new(.075f, .055f, -.150f), Wrist = new(.485f, .010f, -.035f);

    // ---- What it is made of

    /// <summary>Feathers that lie over each other like tiles, from the tail to the neck.</summary>
    private static void Tiles(Craft c, Clay clay, Stuff what, float back, float front, int rings, int round, float wide, float tall, float high = 0)
    {
        for (int ring = rings - 1; ring >= 0; ring--) for (int i = 0; i < round; i++)
        {
            float z = front + (back - front) * ring / (rings - 1f), a = (i + ring % 2 * .5f) / round * Tau; var (s, q) = SinCos(a); var p = V(s * .4f, q * .4f + high, z); for (int k = 0; k < 26; k++) p -= V(s, q, 0) * clay.Distance(p) * .85f;
            int id = ring * 31 + i; c.Leaf(what, p + V(s, q, 0) * .003f, V(s * .09f + .10f * (Craft.Roll(id, 1) - .5f), q * .09f, 1), V(s, q, 0), wide * (.85f + .3f * Craft.Roll(id, 2)), tall * (.85f + .3f * Craft.Roll(id, 3)), -.22f, .72f + .28f * Craft.Roll(id, 4));
        }
    }
    private static void Body(Craft c, bool flies)
    {
        var clay = new Clay().Egg(0, V(0, 0, 0), V(.112f, .120f, .235f), .05f).Egg(0, V(0, -.005f, -.120f), V(.098f, .108f, .150f), .06f).Rod(0, V(0, .020f, -.17f), Root, .075f, .034f, 1, .05f).Rod(0, V(0, .018f, .16f), V(0, .005f, .31f), .070f, .022f, .7f, .05f);
        c.Carve(clay, .016f, (_, _) => (Stuff.Down, .7f, 1)); Tiles(c, clay, Stuff.Down, .25f, -.150f, 10, 16, .030f, .085f, .01f);
        // On the breast they are small, and run from the neck down and back.
        for (int ring = 8; ring >= 0; ring--) for (int i = 0; i < 17; i++) { float lean = (ring + .3f) / 9 * 1.75f, a = (i + ring % 2 * .5f) / 17 * Tau; var (s, q) = SinCos(a); var (h, k) = SinCos(lean); var way = V(s * h, q * h, -k); var p = V(0, .02f, -.14f) + way * .4f; for (int n = 0; n < 26; n++) p -= way * clay.Distance(p) * .85f; int id = 900 + ring * 19 + i; c.Leaf(Stuff.Down, p + way * .002f, V(s * k + .1f * (Craft.Roll(id, 1) - .5f), q * k, h + .15f), way, .019f + .001f * ring, .058f + .003f * ring, -.2f, .74f + .26f * Craft.Roll(id, 2)); }
        // The tail is white and short.
        for (int i = 0; i < 12; i++) { float t = (i - 5.5f) / 5.5f, fan = t * (flies ? .50f : .16f); c.Leaf(Stuff.Down, V(t * .030f, .018f - .004f * Abs(t), .235f), V(Sin(fan), -.10f, Cos(fan)), V(t * .15f, 1, 0), .026f, .185f - .02f * t * t, .1f, .95f); }
        if (flies) return;
        for (int side = -1; side < 2; side += 2)
        {
            Vector3 S(float x, float y, float z) => V(x * side, y, z);
            // The closed wing: white, in four rows, and over the tail the long black feathers of the arm hang down like a skirt.
            for (int i = 0; i < 9; i++) c.Leaf(Stuff.Down, S(.112f - i * .001f, .010f - i * .009f, .02f + i * .008f), S(-.20f, -.10f + i * .010f, 1), S(1, .3f, 0), .021f, .285f - i * .012f, -.10f, .95f);
            for (int row = 0; row < 4; row++) for (int i = 0; i < 9; i++) { float t = i / 8f; int id = 400 + row * 20 + i; var p = S(.4f, .075f - t * .130f, -.165f + row * .060f + t * .02f); for (int k = 0; k < 26; k++) p.X -= side * clay.Distance(p) * .85f; c.Leaf(Stuff.Down, p + S(.010f + .003f * row, 0, 0), S(.03f, -.10f, 1), S(1, .5f - t, 0), .026f, .150f - .008f * row + .03f * Craft.Roll(id, 1), -.20f, .80f + .2f * Craft.Roll(id, 2)); }
            for (int i = 0; i < 13; i++) { float t = i / 12f; int id = 600 + i; c.Leaf(Stuff.Feather, S(.030f + .062f * t, .092f - .050f * t, .070f + .05f * Craft.Roll(id, 1)), S(.02f + .16f * (t - .4f) + .1f * (Craft.Roll(id, 2) - .5f), -.26f - .16f * t, 1), S(.35f + t, 1, .3f), .038f, .400f - .06f * t, -.50f, .45f + .3f * Craft.Roll(id, 3)); }
            for (int i = 0; i < 7; i++) { int id = 640 + i; c.Leaf(Stuff.Feather, S(.012f + .022f * i, .100f - .008f * i, .110f), S(.10f * (Craft.Roll(id, 2) - .4f), -.42f, 1), S(.15f + .1f * i, 1, .4f), .036f, .370f, -.70f, .4f); }
        }
    }
    /// <summary>One link of the neck, from (0, 0, 0) to (0, 0, -1) long and one thick. The neck lies over it in short feathers, and fifteen of them bend as one.</summary>
    private static void Link(Craft c, Stuff what)
    {
        c.Net(14, 8, true, (u, v) => { var (s, q) = SinCos(u * Tau); float z = .62f - v * 2.24f, r = Sqrt(Max(0, 1 - Pow(Abs(v * 2 - 1), 3))); return V(s * r, q * r, z); }, (u, v) => new((int)what / 20f, .10f + .25f * Craft.Roll((int)(u * 14) * 9 + (int)(v * 8), 3) + (what == Stuff.Down ? .55f : 0), .3f, 1), (u, v) => new((u - .5f) * .1f, v * .09f), true);
        for (int ring = 0; ring < 2; ring++) for (int i = 0; i < 9; i++) { float a = (i + ring * .5f) / 9 * Tau; var (s, q) = SinCos(a); c.Leaf(what, V(s, q, -.55f + ring * .75f) * V(1.00f, 1.00f, 1), V(s * .06f, q * .06f, 1), V(s, q, 0), .36f, 1.05f, -.10f, (what == Stuff.Down ? .7f : .1f) + .3f * Craft.Roll(ring * 9 + i, 5)); }
    }
    /// <summary>The head from the last link of the neck on. The crown is bare and red, and behind the eye a white band begins.</summary>
    private static void Head(Craft c, int open)
    {
        var clay = new Clay().Egg(0, V(0, .008f, -.040f), V(.0275f, .0300f, .045f), .012f).Rod(0, V(0, 0, .012f), V(0, .004f, -.030f), .0235f, .025f, 1, .02f).Rod(0, V(0, .003f, -.060f), V(0, -.002f, -.095f), .019f, .010f, .9f, .015f);
        c.Carve(clay, .0052f, (p, _) => p.Y > .0215f && p.Z is < -.030f and > -.088f ? (Stuff.Comb, 1, 1) : p.Z > -.050f + 1.1f * Abs(p.Y - .012f) && p.Y > -.004f ? (Stuff.Down, .9f, 1) : (Stuff.Feather, .3f, 1));
        void Half(float up, float turn, float long_) => c.Net(12, 10, true, (u, v) => { var (s, q) = SinCos(u * Tau); float w = .0098f * Pow(1 - v, .55f) + .0006f, h = (up > 0 ? .0115f : .0080f) * Pow(1 - v, .60f) + .0005f; return V(0, -.001f, -.082f) + Vector3.Transform(V(s * w, up > 0 ? Max(0, q) * h : Min(0, q) * h, -v * long_), Quaternion.CreateFromAxisAngle(Vector3.UnitX, turn)); }, (_, v) => new((int)Stuff.Wood / 20f, .30f + .25f * v, .4f, 1), (u, v) => new(u * .04f, v * .1f), true, true);
        Half(1, open * .10f, .150f); Half(-1, open * -.20f, .143f);
        for (int side = -1; side < 2; side += 2) { c.Place = Matrix4x4.CreateTranslation(side * .0238f, .0125f, -.0560f); c.Carve(new Clay().Egg(0, default, V(.0052f, .0056f, .0056f), .001f), .0016f, (_, _) => (Stuff.Black, 1, 1)); c.Place = Matrix4x4.Identity; }
    }
    private static void Leg(Craft c)
    {
        // The upper leg in feathers, and then bare and dark down to the joint.
        var clay = new Clay().Rod(0, V(0, 0, .02f), V(0, 0, -Upper * .50f), .046f, .017f, 1, .02f); c.Carve(clay, .009f, (_, _) => (Stuff.Down, .7f, 1)); c.Stalk(Stuff.Black, V(0, 0, -Upper * .40f), V(0, 0, -Upper), .0120f, .0095f, 8, 1);
        for (int ring = 4; ring >= 0; ring--) for (int i = 0; i < 9; i++) { float t = ring / 4f, a = (i + ring % 2 * .5f) / 9 * Tau; var (s, q) = SinCos(a); float r = float.Lerp(.044f, .018f, t); c.Leaf(Stuff.Down, V(s * r, q * r, .01f - Upper * .40f * t), V(-s * .06f, -q * .06f, -1), V(s, q, 0), .016f, .070f, -.15f, .75f + .25f * Craft.Roll(ring * 9 + i, 6)); }
    }
    private static void Toes(Craft c) { for (int t = 0; t < 4; t++) { float a = t == 3 ? PI : (t - 1) * .52f, l = t == 3 ? .035f : t == 1 ? .105f : .090f; var way = V(Sin(a), 0, -Cos(a)); c.Stalk(Stuff.Black, [V(0, .012f, 0), way * l * .4f + V(0, .010f, 0), way * l * .8f + V(0, .006f, 0), way * l + V(0, .001f, 0)], .0075f, .0025f, 6, 1, 2); } }

    /// <summary>The arm of a wing from the shoulder to the wrist: white above, and the long feathers behind it are black.</summary>
    private static void Inner(Craft c, float to)
    {
        Vector3 S(float x, float y, float z) => V(x * to, y, z); var w = Wrist - Shoulder; Vector3 On(float t) => S(w.X * t, .022f * Sin(PI * t), w.Z * t - .055f * Sin(PI * t)); c.Stalk(Stuff.Down, [On(0), On(.33f), On(.66f), On(1)], .030f, .018f, 9, .8f);
        for (int i = 0; i < 17; i++) { float t = -.12f + i / 16f * 1.10f; c.Leaf(Stuff.Feather, On(t) + V(0, .001f + i * .0005f, .01f), S(.20f * (t - .4f), -.04f, 1), Vector3.UnitY, .0300f, .355f + .06f * (1 - Clamp(t)) * (t < .3f ? 1 : .3f) - .03f * t, .16f, .75f); }
        for (int row = 0; row < 4; row++) for (int i = 0; i < 17; i++) { float t = -.08f + i / 16f * 1.06f; int id = row * 17 + i; for (int under = 0; under < 2; under++) c.Leaf(Stuff.Down, On(t) + V(0, (under == 0 ? 1 : -1) * (.010f + row * .0055f), -.012f - row * .005f), S(.12f * (t - .4f), under == 0 ? -.05f : .06f, 1), Vector3.UnitY, .0250f, .215f - row * .048f, .16f, .75f + .25f * Craft.Roll(id, 1)); }
    }
    private static float Clamp(float t) => Math.Clamp(t, 0, 1);
    /// <summary>The hand: ten white feathers, longer than an arm, spread like fingers.</summary>
    private static void Outer(Craft c, float to)
    {
        Vector3 S(float x, float y, float z) => V(x * to, y, z); Vector3 On(float t) => S(.235f * t, 0, .030f * t * t); c.Stalk(Stuff.Down, On(0), On(1), .0175f, .0075f, 8, .8f); float[] far = [.345f, .355f, .370f, .390f, .415f, .440f, .460f, .465f, .440f, .370f];
        for (int i = 0; i < 10; i++) { float t = i / 9f, a = .06f + 1.24f * Pow(t, 1.2f); c.Leaf(Stuff.Down, On(t) + V(0, .0022f * i, 0), S(Sin(a), .01f + .11f * t, Cos(a)), V(0, 1, 0), .0290f - .0070f * t, far[i], .12f, .95f); }
        for (int row = 0; row < 3; row++) for (int i = 0; i < 11; i++) { float t = i / 10f, a = .06f + 1.20f * t; for (int under = 0; under < 2; under++) c.Leaf(Stuff.Down, On(t) + V(0, (under == 0 ? 1 : -1) * (.008f + row * .005f), 0), S(Sin(a), under == 0 ? .01f : .04f, Cos(a)), Vector3.UnitY, .0230f, .190f - row * .048f, .13f, .78f + .2f * Craft.Roll(row * 11 + i, 2)); }
    }

    // ---- How it holds itself

    /// <summary>How one of them stands. Everything lies between 0 and 1 but the turns.</summary>
    internal record struct Pose(Vector3 At, float Turn)
    {
        /// <summary>How deep the neck is bent, to the ground at 1. How far it is stretched to see. How far the wings are open. How high it has jumped, in metres. How far it has walked, in metres, and how much it walks.</summary>
        public float Bow, Tall, Open, Leap, Went, Goes; /// <summary>Where the head turns against the body, and how far the bill points at the sky.</summary>
        public float Look, Sky; public float Beat; public bool Calls;
        public static Pose Mix(Pose a, Pose b, float t)
        {
            float turn = b.Turn - a.Turn; turn -= Round(turn / Tau) * Tau; float L(float x, float y) => float.Lerp(x, y, t); return b with { At = Vector3.Lerp(a.At, b.At, t), Turn = a.Turn + turn * t, Bow = L(a.Bow, b.Bow), Tall = L(a.Tall, b.Tall), Open = L(a.Open, b.Open), Leap = L(a.Leap, b.Leap), Went = L(a.Went, b.Went), Goes = L(a.Goes, b.Goes), Look = L(a.Look, b.Look), Sky = L(a.Sky, b.Sky), Beat = L(a.Beat, b.Beat) };
        }
    }

    /// <summary>All cranes of one picture. Those that share a shape are drawn together.</summary>
    internal sealed class Many
    {
        private readonly List<Instance>[] _lists = [.. Enumerable.Range(0, Kinds * 3).Select(_ => new List<Instance>())]; public Vector3 Eye; private int _step; private int Step(Vector3 at) => Vector3.Distance(Eye, at) switch { > Speck => 2, > Close => 1, _ => 0 };
        private void Put(int i, Matrix4x4 at) => _lists[i + _step * Kinds].Add(new(at, Vector4.One));
        /// <summary>A matrix that lays -Z along a way, with some up, at a place, and as thick and long as said.</summary>
        private static Matrix4x4 Along(Vector3 at, Vector3 way, Vector3 up, float thick = 1, float far = 1) { var z = -Vector3.Normalize(way); var x = Vector3.Normalize(Vector3.Cross(up, z)); var y = Vector3.Cross(z, x); x *= thick; y *= thick; z *= far; return new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, at.X, at.Y, at.Z, 1); }

        /// <summary>The neck as one bow from the body to the head, and the head on it.</summary>
        private void Neck(Matrix4x4 body, Vector3 first, Vector3 second, Vector3 end, Vector3 bill, bool calls, float side)
        {
            Vector3 P(float t) { float u = 1 - t; return u * u * u * Root + 3 * u * u * t * first + 3 * u * t * t * second + t * t * t * end; }
            // Points as far from each other, whatever the bow is.
            Span<Vector3> fine = stackalloc Vector3[49]; Span<float> run = stackalloc float[49]; for (int i = 0; i < 49; i++) { fine[i] = P(i / 48f); run[i] = i == 0 ? 0 : run[i - 1] + Vector3.Distance(fine[i], fine[i - 1]); } float whole = run[48]; int k = 1; var last = Root;
            for (int i = 1; i <= Links; i++) { float goal = whole * i / Links; while (k < 48 && run[k] < goal) k++; var p = Vector3.Lerp(fine[k - 1], fine[k], (goal - run[k - 1]) / Max(1e-5f, run[k] - run[k - 1])); float t = (i - .5f) / Links, thick = float.Lerp(.043f, .0185f, Pow(t, .55f)) + .003f * Smooth(.75f, 1, t); Put(t < .30f ? White : Dark, Along(last, p - last, Vector3.UnitX, thick, Vector3.Distance(p, last)) * body); last = p; }
            var look = Vector3.Transform(bill, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -side)); Put(calls ? Calls : Skull, Along(last, look, Abs(look.Y) > .97f ? V(0, .1f, look.Y > 0 ? 1 : -1) : Vector3.UnitY) * body);
        }

        public void Stand(Pose p, float ground)
        {
            _step = Step(p.At); float bow = Smooth(0, 1, p.Bow), lean = -.10f + .50f * bow - .16f * p.Sky * p.Open, bob = p.Goes * .012f * Sin(p.Went / .56f * Tau * 2); var turn = Matrix4x4.CreateRotationY(-p.Turn); var heart = p.At + V(0, High - .030f * bow + bob + p.Leap, 0);
            var body = Matrix4x4.CreateRotationX(-lean) * turn * Matrix4x4.CreateTranslation(heart); Put(p.Open > .06f ? Flies : Rests, body);
            // Up: the bow of an S. Down: over the breast to the ground. To the sky: straight.
            float back = p.Goes * .030f * Sin(p.Went / .56f * Tau * 2 + .8f), tall = p.Tall; Vector3 up1 = V(0, .115f + .05f * tall, -.440f + .10f * tall), up2 = V(0, .280f + .06f * tall, -.210f - .07f * tall), up3 = V(0, .490f + .10f * tall, -.300f + back - .04f * tall);
            var down = Vector3.Transform(V(0, .13f - heart.Y + ground, -.56f), Matrix4x4.CreateRotationX(lean)); Vector3 low1 = V(0, .06f, -.46f), low2 = down + V(0, .28f, -.10f); up1 = Vector3.Lerp(up1, V(0, .20f, -.34f), p.Sky); up2 = Vector3.Lerp(up2, V(0, .40f, -.36f), p.Sky); up3 = Vector3.Lerp(up3, V(0, .62f, -.36f), p.Sky);
            var bill = Vector3.Normalize(Vector3.Lerp(Vector3.Lerp(V(0, -.10f, -1), V(0, 1, -.22f), p.Sky), V(0, -1, -.30f), bow)); float mid = Sin(PI * bow) * .20f; Neck(body, Vector3.Lerp(up1, low1, bow), Vector3.Lerp(up2, low2, bow) + V(0, 0, -mid), Vector3.Lerp(up3, down, bow) + V(0, 0, -mid * 1.1f), bill, p.Calls, p.Look * (1 - bow));
            for (int s = 0; s < 2; s++)
            {
                float to = s == 0 ? -1 : 1, phase = p.Went / .56f + s * .5f; phase -= Floor(phase); // Half of the time a foot stands, and half of it, folded, it is carried ahead.
                float ahead = phase < .5f ? .5f - phase * 2 : -.5f + (phase - .5f) * 2, lift = phase < .5f ? 0 : Sin((phase - .5f) * Tau); var foot = p.At + Vector3.Transform(V(to * .040f, p.Leap * .86f + lift * .15f * p.Goes, .02f - ahead * .28f * p.Goes), turn); foot.Y += .012f;
                var hip = Vector3.Transform(Hip with { X = Hip.X * to }, body); var way = foot - hip; float far = way.Length(); if (far > (Upper + Lower) * .998f) { far = (Upper + Lower) * .998f; } way = Vector3.Normalize(way); foot = hip + way * far; float a = (Upper * Upper - Lower * Lower + far * far) / (2 * far), h = Sqrt(Max(0, Upper * Upper - a * a)); var rear = Vector3.TransformNormal(Vector3.UnitZ, turn); rear = Vector3.Normalize(rear - way * Vector3.Dot(rear, way)); var knee = hip + way * a + rear * h; var right = Vector3.TransformNormal(Vector3.UnitX, turn);
                Put(Thigh, Along(hip, knee - hip, right)); Put(Shin, Along(knee, foot - knee, right)); Put(Foot, Matrix4x4.CreateRotationX(-lift * p.Goes * .9f - Min(1, p.Leap * 6) * .8f) * turn * Matrix4x4.CreateTranslation(foot - V(0, .012f, 0)));
            }
            if (p.Open > .06f) Wings(body, .62f * p.Open + .30f * Sin(p.Beat * Tau) * p.Open, .10f + .34f * Sin(p.Beat * Tau - 1) * p.Open, (1 - p.Open) * 1.2f + .16f);
        }
        private void Wings(Matrix4x4 body, float arm, float hand, float fold)
        {
            for (int s = 0; s < 2; s++)
            {
                float to = s == 0 ? -1 : 1; var wrist = Wrist - Shoulder; var inner = Matrix4x4.CreateRotationY(-to * fold * .55f) * Matrix4x4.CreateRotationZ(to * arm) * Matrix4x4.CreateTranslation(Shoulder with { X = Shoulder.X * to }) * body; Put(Arm + s, inner);
                Put(Hand + s, Matrix4x4.CreateRotationY(-to * fold) * Matrix4x4.CreateRotationZ(to * hand) * Matrix4x4.CreateTranslation(wrist with { X = wrist.X * to }) * inner);
            }
        }
        /// <param name="beat">How far the stroke has gone, in circles.</param>
        /// <param name="force">1 beats with all its strength, 0 glides.</param>
        /// <param name="legs">0 while the legs still hang, 1 when they are stretched behind it.</param>
        public void Fly(Vector3 at, Vector3 way, float bank, float beat, float force, float legs, bool calls)
        {
            _step = Step(at); way = Vector3.Normalize(way); float turn = Atan2(way.X, -way.Z), up = Asin(Math.Clamp(way.Y, -1, 1)), stroke = Sin(beat * Tau), late = Sin(beat * Tau - .9f);
            var body = Matrix4x4.CreateRotationZ(-bank) * Matrix4x4.CreateRotationX(up * .6f + (1 - legs) * .35f) * Matrix4x4.CreateRotationY(-turn) * Matrix4x4.CreateTranslation(at - V(0, .055f * force * stroke, 0)); Put(Flies, body);
            Neck(body, V(0, .055f, -.42f), V(0, .030f, -.60f), V(0, .050f + .10f * (1 - legs), -.80f), V(0, -.03f, -1), calls, 0);
            for (int s = 0; s < 2; s++)
            {
                float to = s == 0 ? -1 : 1; var hip = Hip with { X = Hip.X * to }; var knee = hip + Vector3.Normalize(Vector3.Lerp(V(0, -1, .1f), V(-to * .06f, .02f, 1), legs)) * Upper; var foot = knee + Vector3.Normalize(Vector3.Lerp(V(0, -.9f, .5f), V(0, -.03f, 1), legs)) * Lower;
                Put(Thigh, Along(hip, knee - hip, Vector3.UnitX) * body); Put(Shin, Along(knee, foot - knee, Vector3.UnitX) * body); Put(Foot, Matrix4x4.CreateRotationX(-1.4f) * Matrix4x4.CreateTranslation(foot) * body);
            }
            Wings(body, .10f + force * (.50f * stroke + .08f), -.06f + force * (.42f * late - .08f), .10f + force * Max(0, Cos(beat * Tau)) * .32f);
        }
        public void Draw(Scene scene)
        {
            for (int i = 0; i < Kinds; i++)
            {
                var (close, far, speck) = (_lists[i], _lists[i + Kinds], _lists[i + 2 * Kinds]); if (speck.Count > 0 && Shape(i, 2) is { } dot) scene.Batches.Add(new(dot, [.. speck]) { Id = "crane-speck" + i, ShadowCascades = 2 }); if (far.Count > 0 && Shape(i, 1) is { } one) scene.Batches.Add(new(one, [.. far]) { Id = "crane" + i, ShadowCascades = 2 });
                if (close.Count > 0 && Shape(i, 0) is { } fine && Shape(i, 1) is { } plain) { scene.Batches.Add(new(fine, [.. close]) { Id = "crane-close" + i, Passes = RenderPass.Color }); scene.Batches.Add(new(plain, [.. close]) { Id = "crane-shade" + i, Passes = RenderPass.Shadow, ShadowCascades = 2 }); }
                close.Clear(); far.Clear(); speck.Clear();
            }
        }
    }

    public static void Shows()
    {
        Show.Add("crane", c => { var m = new Many { Eye = c.Eye }; m.Stand(new(default, .9f), 0); m.Stand(new(V(1.5f, 0, .2f), 1.2f) { Bow = 1 }, 0); m.Stand(new(V(-1.5f, 0, .1f), -1.0f) { Sky = 1, Calls = true }, 0); m.Stand(new(V(3, 0, -.4f), -1.2f) { Went = .40f, Goes = 1, Look = .5f }, 0); m.Stand(new(V(-3.2f, 0, -.4f), .8f) { Open = 1, Leap = .4f, Sky = .7f, Beat = .1f }, 0); m.Draw(c.Scene); });
        Show.Add("crane-fly", c => { var m = new Many { Eye = c.Eye }; for (int i = 0; i < 4; i++) m.Fly(V((i % 2 - .5f) * 2.6f, 2.4f - i / 2 * 1.4f, 0), Vector3.Transform(V(0, .1f, -1), Quaternion.CreateFromAxisAngle(Vector3.UnitY, -.7f)), 0, i / 4f + c.Time * 2, 1, i == 3 ? .3f : 1, i == 1); m.Draw(c.Scene); });
    }
}
