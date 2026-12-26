using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Hounds;

/// <summary>
/// An owl of the forest, brown and pale, with a face like a cut apple and black eyes. Nearly all of it is head: that is what one knows it by against the night sky.
/// It looks north (-Z). Sitting it stands on the point (0, 0, 0), flying that point is its heart.
/// </summary>
internal static class Owl
{
    private const int Rests = 0, Flies = 1, Skull = 2, Arm = 3, Hand = 5, Count = 7; private const float Close = 7;
    private static readonly Task<Mesh>?[] Shapes = new Task<Mesh>?[Count * 2];
    public static void Ahead() { for (int i = Shapes.Length; i-- > 0;) Of(i); }
    private static Task<Mesh> Of(int i) { lock (Shapes) return Shapes[i] ??= Backstage.Run(() => Make(i % Count, i >= Count), later: true); }
    private static Mesh? Shape(int i) { var made = Of(i); if (Show.Stage != null || made.IsFaulted) made.GetAwaiter().GetResult(); return made.IsCompleted ? made.Result : null; }
    private static Vector3 V(float x, float y, float z) => new(x, y, z);
    private static readonly Vector3 Nape = V(0, .400f, -.015f), Heart = V(0, .230f, .010f), Shoulder = V(.085f, .040f, -.095f);

    private static Mesh Make(int i, bool light)
    {
        var c = light ? new Craft { Detail = .2f, Least = .07f } : new Craft { Detail = .5f }; switch (i) { case Rests: Body(c, false); break; case Flies: Body(c, true); break; case Skull: Head(c); break; case Arm or Arm + 1: Inner(c, i == Arm ? -1 : 1); break; default: Outer(c, i == Hand ? -1 : 1); break; } return c.Done();
    }

    /// <summary>A jug of a body: pale in front with dark strokes down it, brown behind.</summary>
    private static void Body(Craft c, bool flies)
    {
        // In the air it lies on its belly, and its heart is the middle.
        if (flies) c.Place = Matrix4x4.CreateTranslation(-Heart) * Matrix4x4.CreateRotationX(-1.32f);
        var clay = new Clay().Egg(0, V(0, .225f, .012f), V(.128f, .185f, .118f), .05f).Egg(0, V(0, .345f, -.010f), V(.108f, .095f, .100f), .06f).Egg(0, V(0, .100f, .035f), V(.085f, .080f, .085f), .05f);
        c.Carve(clay, .020f, (p, _) => p.Z < -.030f ? (Stuff.Down, .45f, 1) : (Stuff.Brown, .45f, 1));
        for (int ring = 0; ring < 5; ring++) for (int k = 0; k < 9; k++)
        {
            float a = (k + ring % 2 * .5f) / 9 * Tau, y = .110f + ring * .068f; var (s, q) = SinCos(a); var p = V(s * .3f, y, -q * .3f + .01f); for (int n = 0; n < 24; n++) p -= V(s, 0, -q) * clay.Distance(p) * .85f; int id = ring * 9 + k; bool front = q > .35f;
            c.Leaf(front ? Stuff.Down : Stuff.Brown, p + V(s, 0, -q) * .003f, V(s * .10f, -1, -q * .10f), V(s, 0, -q), .034f, .115f, -.25f, .5f + .4f * Craft.Roll(id, 2)); if (front && ring > 0) c.Leaf(Stuff.Brown, p + V(s, 0, -q) * .012f, V(s * .10f, -1, -q * .10f), V(s, 0, -q), .0095f, .080f, -.25f, .10f);
        }
        for (int k = 0; k < 5; k++) { float t = (k - 2) / 2f; c.Leaf(Stuff.Brown, V(t * .030f, .115f, .085f - .01f * Abs(t)), V(t * (flies ? .55f : .12f), -1, .32f), V(0, .3f, 1), .036f, .230f - .02f * Abs(t), .1f, k % 2 == 0 ? .75f : .35f); }
        if (flies) return;
        foreach (float to in (float[])[-1, 1])
        {
            // The wings are shields that hang down at its sides and cross behind it.
            for (int k = 0; k < 4; k++) c.Leaf(Stuff.Brown, V(to * (.112f - k * .006f), .345f - k * .050f, -.020f + k * .022f), V(-to * (.12f + .05f * k), -1, .20f + .05f * k), V(to, .1f, .2f), .060f, .300f - .018f * k, -.22f, .30f + .16f * k);
            for (int k = 0; k < 3; k++) c.Leaf(Stuff.Down, V(to * .124f, .325f - k * .040f, -.005f + k * .026f), V(-to * .08f, -1, .25f), V(to, .1f, .1f), .017f, .062f, -.2f, .7f);
            for (int k = 0; k < 3; k++) c.Stalk(Stuff.Wood, V(to * .045f + (k - 1) * .020f, .050f, .010f), V(to * .045f + (k - 1) * .026f, -.012f, -.045f), .0110f, .0045f, 5, .3f);
        }
    }

    /// <summary>Wider than high. Round each eye stand pale feathers like rays, a dark line goes round the whole face, and between the eyes sits a small hook.</summary>
    private static void Head(Craft c)
    {
        var clay = new Clay().Egg(0, V(0, .070f, 0), V(.142f, .112f, .112f), .03f).Egg(0, V(0, .005f, .005f), V(.105f, .060f, .090f), .05f); c.Carve(clay, .017f, (p, _) => p.Z < -.070f ? (Stuff.Brown, .1f, 1) : (Stuff.Brown, .55f, 1));
        for (int ring = 0; ring < 3; ring++) for (int k = 0; k < 9; k++)
        {
            float a = (k + ring % 2 * .5f) / 9 * PI - PI / 2, up = .30f + ring * .42f; var way = Vector3.Normalize(V(Sin(a) * Cos(up), Sin(up), Cos(a) * Cos(up) + .15f)); var p = V(0, .060f, 0) + way * .3f; for (int n = 0; n < 24; n++) p -= way * clay.Distance(p) * .85f;
            c.Leaf(Stuff.Brown, p, V(way.X * .3f, -.75f, .55f), way, .030f, .085f, -.3f, .35f + .5f * Craft.Roll(ring * 9 + k, 4));
        }
        foreach (float to in (float[])[-1, 1])
        {
            var eye = V(to * .056f, .068f, -.108f); var out_ = Vector3.Normalize(V(to * .30f, 0, -1)); var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, out_));
            for (int k = 0; k < 13; k++) { float a = k / 13f * Tau; var ray = side * Cos(a) + Vector3.UnitY * Sin(a); float far = ray.X * to > .1f || ray.Y < -.3f ? .080f : .060f; c.Leaf(Stuff.Brown, eye - out_ * .010f + ray * .024f, ray - out_ * .28f, out_, .029f, far + .014f, .10f, 0); c.Leaf(Stuff.Down, eye + ray * .010f, ray - out_ * .22f, out_, .029f, far, .12f, .7f + .3f * Craft.Roll(k, 6)); }
            c.Place = Matrix4x4.CreateTranslation(eye + out_ * .002f); c.Carve(new Clay().Egg(0, default, V(.0235f, .0245f, .0200f), .001f), .0080f, (_, _) => (Stuff.Black, 1, 1)); c.Carve(new Clay().Egg(0, V(-.007f, .009f, -.0185f), V(.0050f, .0050f, .0040f), .001f), .0034f, (_, _) => (Stuff.Down, 1, 1)); c.Place = Matrix4x4.Identity;
        }
        c.Stalk(Stuff.Straw, [V(0, .062f, -.112f), V(0, .046f, -.140f), V(0, .018f, -.138f)], .0135f, .0020f, 6, .7f, 2);
    }

    /// <summary>The wings are broad and round at the end, for an owl does not want to be heard.</summary>
    private static void Inner(Craft c, float to)
    {
        Vector3 S(float x, float y, float z) => V(x * to, y, z); c.Stalk(Stuff.Brown, S(0, 0, 0), S(.230f, 0, -.030f), .026f, .017f, 6, .5f);
        for (int i = 0; i < 6; i++) { float t = i / 5f; c.Leaf(Stuff.Brown, S(.225f * t, 0, -.02f * t), S(.10f, -.03f, 1), Vector3.UnitY, .046f, .270f, .2f, i % 2 == 0 ? .75f : .45f); }
        for (int i = 0; i < 6; i++) { float t = i / 5f; c.Leaf(Stuff.Brown, S(.225f * t, .010f, -.030f - .02f * t), S(.10f, -.03f, 1), Vector3.UnitY, .040f, .135f, .2f, .2f + .3f * Craft.Roll(i, 1)); c.Leaf(Stuff.Down, S(.225f * t, -.010f, -.030f - .02f * t), S(.10f, .03f, 1), Vector3.UnitY, .040f, .155f, .2f, .6f); }
    }
    private static void Outer(Craft c, float to)
    {
        Vector3 S(float x, float y, float z) => V(x * to, y, z); c.Stalk(Stuff.Brown, S(0, 0, 0), S(.120f, 0, .015f), .018f, .008f, 6, .5f); float[] far = [.285f, .305f, .330f, .345f, .335f, .280f];
        for (int i = 0; i < 6; i++) { float t = i / 5f, a = .12f + 1.22f * t; c.Leaf(Stuff.Brown, S(.120f * t, .002f * i, .015f * t), S(Sin(a), .02f + .08f * t, Cos(a)), Vector3.UnitY, .043f - .008f * t, far[i], .16f, i % 2 == 0 ? .45f : .8f); }
        for (int i = 0; i < 4; i++) { float t = i / 3f, a = .12f + 1.15f * t; c.Leaf(Stuff.Brown, S(.11f * t, .010f, 0), S(Sin(a), 0, Cos(a)), Vector3.UnitY, .036f, .150f, .15f, .25f); c.Leaf(Stuff.Down, S(.11f * t, -.008f, 0), S(Sin(a), .04f, Cos(a)), Vector3.UnitY, .036f, .170f, .15f, .6f); }
    }

    /// <summary>One owl of a picture.</summary>
    internal sealed class One
    {
        private readonly List<Instance>[] _lists = [.. Enumerable.Range(0, Count).Select(_ => new List<Instance>())]; private void Put(int i, Matrix4x4 at) => _lists[i].Add(new(at, Vector4.One));
        /// <param name="look">Where the head turns against the body, right and up. It can look straight behind itself.</param>
        /// <param name="tilt">It lays its head on one side to hear how far something is.</param>
        public void Sit(Vector3 at, float turn, Vector2 look, float tilt, float low, float size = 1)
        {
            var body = Matrix4x4.CreateScale(size * V(1 + .10f * low, 1 - .10f * low, 1 + .06f * low)) * Matrix4x4.CreateRotationX(-.06f - .20f * low) * Matrix4x4.CreateRotationY(-turn) * Matrix4x4.CreateTranslation(at); Put(Rests, body);
            Put(Skull, Matrix4x4.CreateRotationZ(tilt) * Matrix4x4.CreateRotationX(look.Y) * Matrix4x4.CreateRotationY(-look.X) * Matrix4x4.CreateTranslation(Nape) * body);
        }
        public void Fly(Vector3 at, Vector3 way, float bank, float beat, float force, float size = 1)
        {
            way = Vector3.Normalize(way); float turn = Atan2(way.X, -way.Z), up = Asin(Math.Clamp(way.Y, -1, 1)), stroke = Sin(beat * Tau), late = Sin(beat * Tau - 1), arm = .10f + force * (.55f * stroke + .08f), hand = -.06f + force * (.50f * late - .08f);
            var body = Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationZ(-bank) * Matrix4x4.CreateRotationX(up * .7f) * Matrix4x4.CreateRotationY(-turn) * Matrix4x4.CreateTranslation(at - V(0, .045f * force * stroke, 0)); Put(Flies, body); Put(Skull, Matrix4x4.CreateTranslation(0, -.055f, -.150f) * body);
            for (int s = 0; s < 2; s++) { float to = s == 0 ? -1 : 1; var inner = Matrix4x4.CreateRotationZ(to * arm) * Matrix4x4.CreateTranslation(Shoulder with { X = Shoulder.X * to }) * body; Put(Arm + s, inner); Put(Hand + s, Matrix4x4.CreateRotationZ(to * hand) * Matrix4x4.CreateTranslation(to * .225f, 0, -.026f) * inner); }
        }
        public void Draw(Scene scene, Vector3 eye)
        {
            for (int i = 0; i < Count; i++) { if (_lists[i].Count == 0) continue; bool light = Vector3.Distance(eye, _lists[i][0].Model.Translation) > Close; if ((Shape(light ? i + Count : i) ?? Shape(i + Count)) is { } mesh) scene.Batches.Add(new(mesh, [.. _lists[i]]) { Id = (light ? "owl-far" : "owl") + i, ShadowCascades = 1 }); _lists[i].Clear(); }
        }
    }
    public static void Shows()
    {
        Show.Add("owl", c => { var m = new One(); m.Sit(default, .5f, new(-.4f, 0), 0, 0); m.Sit(V(.65f, 0, .1f), -.4f, new(.3f, -.1f), .45f, .4f); m.Sit(V(-.65f, 0, 0), PI + .3f, new(2.3f, 0), 0, 0); m.Draw(c.Scene, c.Eye); });
        Show.Add("owl-fly", c => { var m = new One(); for (int i = 0; i < 4; i++) m.Fly(V((i % 2 - .5f) * 1.6f, 1.3f - i / 2 * .8f, 0), Vector3.Transform(V(0, .1f, -1), Quaternion.CreateFromAxisAngle(Vector3.UnitY, -.8f + i * .7f)), 0, i / 4f + c.Time * 2.2f, 1); m.Draw(c.Scene, c.Eye); });
        Show.Add("snag", c => { c.Scene.Batches.Add(new(Snag.Mesh(false), [new(Matrix4x4.Identity, Vector4.One)])); var m = new One(); m.Sit(V(0, Snag.High, 0), .5f, new(-.4f, 0), 0, 0); m.Draw(c.Scene, c.Eye); });
    }
}

/// <summary>A pine that died standing, broken off above the height of a man. By day a crow sits on it and by night the owl, and both of them see more than you.</summary>
internal static class Snag
{
    public const float High = 3.16f; private static readonly Mesh?[] Made = new Mesh?[2]; private static readonly Task<Mesh>?[] Making = new Task<Mesh>?[2];
    public static void Ahead() { for (int i = 0; i < 2; i++) { bool far = i == 1; lock (Making) Making[i] ??= Backstage.Run(() => Make(far), later: true); } }
    public static Mesh Mesh(bool far) { Ahead(); return Made[far ? 1 : 0] ??= Making[far ? 1 : 0]!.GetAwaiter().GetResult(); }
    private static Mesh Make(bool far)
    {
        static Vector3 V(float x, float y, float z) => new(x, y, z); var c = new Craft { Detail = far ? .35f : .8f, Least = far ? .3f : 0 };
        c.Stalk(Stuff.Bark, [V(.02f, -.5f, 0), V(0, .25f, .02f), V(-.07f, 1.1f, .03f), V(.05f, 2.1f, -.02f), V(0, High - .02f, 0)], .27f, .125f, 9, .6f, 3); c.Stalk(Stuff.Wood, V(0, High - .10f, 0), V(0, High, 0), .125f, .100f, 9, .2f); c.Net(9, 1, true, (u, v) => V(Cos(u * Tau) * .1f * (1 - v), High, Sin(u * Tau) * .1f * (1 - v)), (_, _) => new((int)Stuff.Wood / 20f, .35f, .3f, 1), (u, v) => new(u, v), false, true);
        // What is left of the wood at the break stands up like teeth on the side from which the wind came.
        for (int i = 0; i < 5; i++) { float a = 2.2f + i * .42f; c.Leaf(Stuff.Wood, V(Cos(a) * .112f, High - .16f, Sin(a) * .112f), V(Cos(a) * .25f, 1, Sin(a) * .25f), V(Cos(a), 0, Sin(a)), .050f, .24f + .22f * Craft.Roll(i, 1), .1f, .25f + .2f * Craft.Roll(i, 2)); }
        (float Y, float Turn, float Long, float Up)[] arms = [(2.45f, .4f, .95f, .30f), (2.02f, 3.3f, 1.25f, .12f), (1.55f, 5.0f, .55f, .20f), (2.75f, 2.0f, .45f, .45f)];
        foreach (var (y, turn, tall, up) in arms) { var (s, k) = SinCos(turn); var a = V(s * .08f, y, k * .08f); var b = a + V(s * tall * .55f, up * tall * .3f, k * tall * .55f); var e = a + V(s * tall + .12f * k, up * tall, k * tall - .12f * s); c.Stalk(Stuff.Bark, [a, b, e], .062f, .018f, 6, .5f, 2); if (tall > .8f) c.Stalk(Stuff.Bark, b, b + V(s * .22f - k * .28f, .22f, k * .22f + s * .28f), .026f, .008f, 5, .5f); }
        foreach (float a in (float[])[.3f, 1.9f, 3.4f, 4.9f]) { var (s, k) = SinCos(a); c.Stalk(Stuff.Bark, [V(s * .10f, .42f, k * .10f), V(s * .30f, .08f, k * .30f), V(s * .62f, -.12f, k * .62f)], .13f, .045f, 6, .4f, 2); }
        return c.Done();
    }
}
