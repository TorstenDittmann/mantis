using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Hounds.Grain;

namespace MantisProject.Hounds;

/// <summary>
/// A crow of the mountains, 55 centimetres long, a metre from tip to tip. Every feather of the wings is a leaf of its own.
/// It looks north (-Z). Sitting it stands on the point (0, 0, 0), flying that point is its heart.
/// </summary>
internal static class Crow
{
    /// <summary>The nine shapes of a crow, for the hand, for the trees and for the sky. The second ones cast the shadow of the first.</summary>
    private static readonly Task<Mesh>?[] Shapes = new Task<Mesh>?[27];
    /// <summary>They are made beside the game, while the first crow is still far away: all of them together take a tenth of a second.</summary>
    public static void Ahead() { for (int i = Shapes.Length; i-- > 0;) Of(i); }
    private const float Close = 5, Speck = 26;
    private static Mesh? Shape(int i, int step) { var made = Of(i + step * 9); if (Show.Stage != null || made.IsFaulted) made.GetAwaiter().GetResult(); return made.IsCompleted ? made.Result : null; }
    private static Task<Mesh> Of(int i) { lock (Shapes) return Shapes[i] ??= Backstage.Run(() => Make(i % 9, i / 9)); }
    private static Mesh Make(int i, int step) => One(i switch { 0 or 1 => Body(i == 1), 2 or 3 => Head(i - 2), 4 or 5 => Arm(i - 4), 6 or 7 => Hand(i - 6), _ => Quill }, Math.Min(step, i == 8 ? 1 : 2));
    private static Action<Craft> Quill => (c => c.Leaf(Stuff.Feather, V(0, 0, -.06f), V(0, 0, 1), Vector3.UnitY, .011f, .13f, .5f, .8f));
    private static readonly Vector3 Heart = new(0, .150f, 0), Nape = new(0, .035f, -.088f), Shoulder = new(.036f, .020f, -.045f), Wrist = new(.225f, .004f, -.050f);
    private const float Slope = .42f;

    private static Vector3 V(float x, float y, float z) => new(x, y, z);
    private static Mesh One(Action<Craft> make, int step) { var c = step == 2 ? new Craft { Detail = .1f, Broad = 1.45f, Least = .14f } : step == 1 ? new Craft { Detail = .2f, Least = .06f } : new Craft { Detail = .45f }; make(c); return c.Done(); }

    private static Action<Craft> Body(bool flies) => (c =>
    {
        if (!flies) c.Place = Matrix4x4.CreateRotationX(Slope) * Matrix4x4.CreateTranslation(Heart);
        var clay = new Clay().Egg(0, V(0, 0, 0), V(.054f, .056f, .112f), .03f).Egg(0, V(0, -.012f, -.045f), V(.050f, .050f, .062f), .04f).Rod(0, V(0, .012f, -.060f), V(0, .036f, -.100f), .040f, .030f, 1, .03f).Rod(0, V(0, .004f, .080f), V(0, .006f, .150f), .032f, .012f, .7f, .03f);
        c.Carve(clay, .0100f, (_, _) => (Stuff.Feather, .35f, 1));
        // The feathers of the body lie over each other like tiles, from the tail to the neck.
        for (int ring = 5; ring >= 0; ring--) for (int i = 0; i < 8; i++)
        {
            float z = -.105f + ring * .040f, a = (i + ring % 2 * .5f) / 8 * Tau; var (s, q) = SinCos(a); var p = V(s * .2f, q * .2f + .01f, z); for (int k = 0; k < 20; k++) p -= V(s, q, 0) * clay.Distance(p) * .85f;
            var n = V(s, q, 0); int id = ring * 13 + i; float big = .035f + .014f * Smooth(1, 5, ring); c.Leaf(Stuff.Feather, p + n * .0015f, V(s * .10f + .10f * (Craft.Roll(id, 1) - .5f), q * .10f, 1), n, big * .62f, big * 2.1f, -.35f, .45f + .4f * Craft.Roll(id, 2));
        }
        // Tail: seven broad feathers, closed when it sits and a wedge when it flies.
        for (int i = 0; i < 7; i++) { float t = (i - 3) / 3f, fan = t * (flies ? .46f : .12f); c.Leaf(Stuff.Feather, V(t * .014f, .010f - .0020f * Abs(t) * 6 * (flies ? .3f : 1), .105f), V(Sin(fan), -.02f, Cos(fan)), V(t * .15f, 1, 0), .027f, .225f - .050f * t * t, .12f, .9f); }
        for (int side = -1; side < 2; side += 2)
        {
            Vector3 S(float x, float y, float z) => V(x * side, y, z);
            if (flies) { c.Stalk(Stuff.Black, S(.018f, -.048f, .05f), S(.016f, -.040f, .115f), .0040f, .0030f, 5); for (int t = 0; t < 3; t++) c.Stalk(Stuff.Black, S(.016f, -.040f, .115f), S(.010f + t * .007f, -.043f, .142f), .0030f, .0014f, 4); }
            else
            {
                // The wing at rest: long hands crossed over the tail, then the arm, then three rows of coverts.
                for (int i = 0; i < 4; i++) c.Leaf(Stuff.Feather, S(.050f - i * .0024f, .012f - i * .0090f, -.005f + i * .012f), S(-.17f, .02f + i * .024f, 1), S(1, .35f, .1f), .0230f, .265f - i * .030f, -.10f, .95f);
                for (int i = 0; i < 4; i++) c.Leaf(Stuff.Feather, S(.053f - i * .0030f, .026f - i * .016f, -.035f + i * .016f), S(-.10f, -.02f + i * .016f, 1), S(1, .45f, 0), .0270f, .160f - i * .008f, -.15f, .85f);
                for (int row = 0; row < 2; row++) for (int i = 0; i < 4; i++) c.Leaf(Stuff.Feather, S(.0560f + row * .0028f, .034f - i * .0180f, -.055f - row * .020f + i * .009f), S(-.05f, -.06f, 1), S(1, .4f, -.1f), .0205f, .085f - row * .022f, -.25f, .6f + .1f * row);
            }
        }
        if (flies) return; c.Place = Matrix4x4.Identity;
        for (int side = -1; side < 2; side += 2)
        {
            var knee = V(side * .024f, .100f, .012f); var hock = V(side * .024f, .052f, .026f); var foot = V(side * .024f, .006f, .004f); c.Stalk(Stuff.Feather, knee + V(0, .035f, 0), hock, .021f, .0055f, 8, .3f); c.Stalk(Stuff.Black, hock, foot, .0042f, .0036f, 6);
            for (int t = 0; t < 4; t++) { float a = t == 3 ? PI : (t - 1) * .48f; var way = V(Sin(a), 0, -Cos(a)); c.Stalk(Stuff.Black, [foot, foot + way * .018f + V(0, .003f, 0), foot + way * .034f + V(0, -.003f, 0), foot + way * .041f + V(0, -.008f, 0)], .0036f, .0011f, 5, 1, 2); }
        }
    });

    /// <summary>The head from the nape on, with its beak closed or open.</summary>
    private static Action<Craft> Head(int open) => (c =>
    {
        float gape = open * .42f; var clay = new Clay().Egg(0, V(0, .024f, -.034f), V(.0275f, .0285f, .038f), .01f).Rod(0, V(0, -.004f, .010f), V(0, .018f, -.026f), .034f, .026f, 1, .02f).Egg(0, V(0, .036f, -.050f), V(.018f, .012f, .018f), .015f);
        c.Carve(clay, .0052f, (_, _) => (Stuff.Feather, .5f, 1));
        for (int i = 0; i < 46; i++) { float a = i * 2.39996f, z = -.058f + .070f * i / 46; var (s, q) = SinCos(a); var p = V(s * .1f, .022f + q * .1f - Max(0, z) * .5f, z); for (int k = 0; k < 16; k++) p -= V(s, q, 0) * clay.Distance(p) * .85f; c.Leaf(Stuff.Feather, p, V(s * .12f, q * .12f - .08f, 1), V(s, q, 0), .0100f, .030f + (q < -.3f ? .022f : 0), -.2f, .5f + .4f * Craft.Roll(i, 3)); }
        // A beak like a chisel, high and bent, with bristles over the nostrils.
        void Half(float up, float tall, float bent, float turn, float long_)
        {
            var root = V(0, .020f, -.060f); c.Net(12, 10, true, (u, v) =>
            {
                var (s, q) = SinCos(u * Tau); float w = .0165f * Pow(1 - v, .62f) + .0004f, h = tall * Pow(1 - v, .55f) + .0004f, y = up > 0 ? Max(0, q) * h : Min(0, q) * h; var p = V(s * w, y - bent * v * v, -v * long_); return root + Vector3.Transform(p, Quaternion.CreateFromAxisAngle(Vector3.UnitX, turn));
            }, (_, v) => new((int)Stuff.Black / 20f, 1, .2f, 1), (u, v) => new(u * .05f, v * .06f), true, true);
        }
        Half(1, .0245f, .0190f, gape * .35f, .092f); Half(-1, .0115f, .0030f, -gape, .078f);
        if (open == 1) c.Stalk(Stuff.Lacquer, V(0, .018f, -.056f), V(0, .010f, -.116f), .0060f, .0020f, 6, .7f);
        for (int side = -1; side < 2; side += 2)
        {
            c.Place = Matrix4x4.CreateTranslation(side * .0245f, .0310f, -.0480f); /* Black in black has no face: a brown ring and a glint make one see where it looks. */ c.Carve(new Clay().Egg(0, V(0, 0, 0), V(.0040f, .0070f, .0072f), .001f), .0016f, (_, _) => (Stuff.Brown, .6f, 1)); c.Carve(new Clay().Egg(0, V(side * .0026f, 0, 0), V(.0042f, .0052f, .0052f), .001f), .0014f, (_, _) => (Stuff.Black, 1, 1)); c.Carve(new Clay().Egg(0, V(side * .0062f, .0018f, -.0014f), V(.0014f, .0017f, .0017f), .0004f), .0008f, (_, _) => (Stuff.Down, 1, 1)); c.Place = Matrix4x4.Identity;
            for (int i = 0; i < 2; i++) c.Leaf(Stuff.Feather, V(side * (.005f + .006f * i), .040f - .008f * i, -.054f), V(side * .12f, -.10f, -1), V(side * .6f, 1, 0), .0065f, .034f, .1f, .6f);
        }
    });

    /// <summary>The arm of a wing from the shoulder to the wrist, spread to one side.</summary>
    private static Action<Craft> Arm(int side) => (c =>
    {
        float to = side == 0 ? -1 : 1; Vector3 S(float x, float y, float z) => V(x * to, y, z); var w = Wrist - Shoulder; Vector3 On(float t) => S(w.X * t, .012f * Sin(PI * t), .040f * Sin(PI * t) + w.Z * t);
        c.Stalk(Stuff.Feather, [On(0), On(.33f), On(.66f), On(1)], .0125f, .0085f, 8, .4f);
        for (int i = 0; i < 7; i++) { float t = -.10f + i / 6f * 1.08f; c.Leaf(Stuff.Feather, On(t) + V(0, .001f + i * .0003f, 0), S(.22f * (t - .3f), -.05f, 1), Vector3.UnitY, .0330f, .200f - .03f * t, .20f, .85f); }
        for (int row = 0; row < 2; row++) for (int i = 0; i < 7; i++) { float t = -.05f + i / 6f; int id = row * 14 + i; for (int under = 0; under < 2; under++) c.Leaf(Stuff.Feather, On(t) + V(0, (under == 0 ? 1 : -1) * (.006f + row * .0035f), -.004f - row * .003f), S(.15f * (t - .3f), under == 0 ? -.05f : .06f, 1), Vector3.UnitY, .0245f, .110f - row * .040f, .20f, .4f + .4f * Craft.Roll(id, 1)); }
    });

    /// <summary>The hand of a wing: seven long feathers that spread like fingers.</summary>
    private static Action<Craft> Hand(int side) => (c =>
    {
        float to = side == 0 ? -1 : 1; Vector3 S(float x, float y, float z) => V(x * to, y, z); Vector3 On(float t) => S(.105f * t, 0, .014f * t * t); c.Stalk(Stuff.Feather, On(0), On(1), .0085f, .0040f, 7, .4f);
        float[] far = [.175f, .205f, .245f, .290f, .325f, .330f, .260f];
        for (int i = 0; i < 7; i++) { float t = i / 6f, a = .10f + 1.34f * Pow(t, 1.10f); c.Leaf(Stuff.Feather, On(t) + V(0, .0012f * i, 0), S(Sin(a), .02f + .10f * t, Cos(a)), V(0, 1, 0), .0255f - .0060f * t, far[i], .14f, .95f); }
        for (int row = 0; row < 1; row++) for (int i = 0; i < 5; i++) { float t = i / 4f, a = .10f + 1.25f * t; for (int under = 0; under < 2; under++) c.Leaf(Stuff.Feather, On(t) + V(0, (under == 0 ? 1 : -1) * (.004f + row * .003f), 0), S(Sin(a), under == 0 ? .01f : .04f, Cos(a)), Vector3.UnitY, .0215f, .100f - row * .030f, .15f, .5f + .1f * row); }
    });

    /// <summary>All crows of one picture. Those that share a shape are drawn together.</summary>
    internal sealed class Many
    {
        private readonly List<Instance>[] _lists = [.. Enumerable.Range(0, 27).Select(_ => new List<Instance>())];
        /// <summary>Who looks at them. Without it they are all close.</summary>
        public Vector3? Eye; /// <summary>A bird that one should read from the road is larger than life.</summary>
        public float Size = 1;
        private void Put(int i, Matrix4x4 at) => _lists[Eye is { } eye ? i + Vector3.Distance(eye, at.Translation) switch { var far when far > Speck * Size => 18, > Close => 9, _ => 0 } : i].Add(new(at, Vector4.One));

        /// <param name="look">Where the head turns against the body, right and up.</param>
        public void Sit(Vector3 at, float turn, float bow, Vector2 look, bool calls)
        {
            var body = Matrix4x4.CreateScale(Size) * Matrix4x4.CreateTranslation(-Heart * Size) * Matrix4x4.CreateRotationX(-bow) * Matrix4x4.CreateTranslation(Heart * Size - new Vector3(0, .02f * Abs(bow), 0)) * Matrix4x4.CreateRotationY(-turn) * Matrix4x4.CreateTranslation(at); Put(0, body);
            Head(Matrix4x4.CreateRotationX(Slope) * Matrix4x4.CreateTranslation(Heart) * body, look.X, look.Y - Slope * .9f + bow * .3f, calls);
        }
        private void Head(Matrix4x4 body, float right, float up, bool calls) => Put(calls ? 3 : 2, Matrix4x4.CreateScale(1.15f) * Matrix4x4.CreateRotationX(up) * Matrix4x4.CreateRotationY(-right) * Matrix4x4.CreateTranslation(Nape) * body);

        /// <param name="beat">How far the stroke of the wings has gone, in circles.</param>
        /// <param name="force">1 beats with all its strength, 0 glides.</param>
        public void Fly(Vector3 at, Vector3 way, float bank, float beat, float force, bool calls)
        {
            way = Vector3.Normalize(way); float turn = Atan2(way.X, -way.Z), up = Asin(Math.Clamp(way.Y, -1, 1)); float stroke = Sin(beat * Tau), late = Sin(beat * Tau - 1.0f), arm = .14f + force * (.62f * stroke + .10f), hand = -.10f + force * (.55f * late - .12f), fold = force * Max(0, Cos(beat * Tau)) * .50f;
            var body = Matrix4x4.CreateScale(Size) * Matrix4x4.CreateRotationZ(-bank) * Matrix4x4.CreateRotationX(up * .7f + force * .12f) * Matrix4x4.CreateRotationY(-turn) * Matrix4x4.CreateTranslation(at - new Vector3(0, .035f * force * stroke, 0)); Put(1, body); Head(body, 0, -up * .4f, calls);
            for (int s = 0; s < 2; s++)
            {
                float to = s == 0 ? -1 : 1; var shoulder = Shoulder with { X = Shoulder.X * to }; var wrist = (Wrist - Shoulder) with { X = (Wrist.X - Shoulder.X) * to };
                var inner = Matrix4x4.CreateRotationX(-.10f * force * Cos(beat * Tau)) * Matrix4x4.CreateRotationY(-to * fold * -.35f) * Matrix4x4.CreateRotationZ(to * arm) * Matrix4x4.CreateTranslation(shoulder) * body; Put(4 + s, inner); Put(6 + s, Matrix4x4.CreateRotationY(-to * fold) * Matrix4x4.CreateRotationZ(to * hand) * Matrix4x4.CreateTranslation(wrist) * inner);
            }
        }
        public void Feather(Matrix4x4 at) => Put(8, at);

        public void Draw(Scene scene)
        {
            if (_lists.All(l => l.Count == 0)) return; Ahead(); for (int i = 0; i < 9; i++)
            {
                var (close, far, speck) = (_lists[i], _lists[i + 9], _lists[i + 18]); if (speck.Count > 0 && Shape(i, 2) is { } dot) scene.Batches.Add(new(dot, [.. speck]) { Id = "crow-speck" + i, Passes = RenderPass.Color });
                if (far.Count > 0 && Shape(i, 1) is { } afar) scene.Batches.Add(new(afar, [.. far]) { Id = "crow" + i, Passes = RenderPass.Color });
                if (close.Count > 0 && Shape(i, 1) is { } plain) { scene.Batches.Add(new(Shape(i, 0) ?? plain, [.. close]) { Id = "crow-close" + i, Passes = RenderPass.Color }); scene.Batches.Add(new(plain, [.. close]) { Id = "crow-shade" + i, Passes = RenderPass.Shadow, ShadowCascades = 1 }); }
                close.Clear(); far.Clear(); speck.Clear();
            }
        }
    }

    public static void Shows()
    {
        Show.Add("crow", c => { var m = new Many { Eye = c.Eye }; m.Sit(default, .6f, 0, new(-.5f, .1f), false); m.Sit(new(.7f, 0, .1f), -.5f, .5f, new(.1f, .5f), true); m.Sit(new(-.7f, 0, 0), 2.4f, -1.0f, new(0, -.4f), false); m.Draw(c.Scene); });
        Show.Add("crow-fly", c => { var m = new Many { Eye = c.Eye }; for (int i = 0; i < 6; i++) m.Fly(new((i % 3 - 1) * 1.15f, 1.5f - i / 3 * .75f, 0), Vector3.Transform(new(0, .2f, -1), Quaternion.CreateFromAxisAngle(Vector3.UnitY, -.8f)), 0, i / 6f + c.Time * 5, 1, i == 2); m.Draw(c.Scene); });
    }
}
