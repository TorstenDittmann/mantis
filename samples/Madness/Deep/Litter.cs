using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// What lies about in the hidden camp: the scrapes of two runners in the hall, a burnt patch with its matches, petrol that ran out, an ink bottle, a battery, our
/// books and papers, and pieces of tent cloth. Whoever cut the cloth has cut stars out of it, and the matches lie as if somebody had counted them.
/// </summary>
internal sealed class Litter
{
    private readonly List<Batch> _batches = [];
    private static readonly Vector3 Leaf = Maker.Tone(0xa89c7e), Cloth = Maker.Tone(0x9a8a64), Hide = Maker.Tone(0x4a2214);
    private static Matrix4x4 At(Vector3 at, float turn = 0) => Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at);

    /// <summary>Make it, one part after the other.</summary>
    public IEnumerable<float> Load()
    {
        _batches.Clear(); var m = new Maker(); Matches(m); yield return .2f; Papers(m); yield return .4f; Small(m); yield return .6f; Snips(m); yield return .8f;
        foreach (var (finish, mesh) in m.Done(false, inside: true)) _batches.Add(new(mesh, [new(Matrix4x4.Identity, Vector4.One)]) { Id = $"litter-{finish}", StaticTransforms = true });
        var look = Stock.Of("deep").Surface("deep_mark").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f), new MaterialState { Blend = MaterialBlend.Mix, DepthWrite = false });
        void Mark(Mesh mesh, int kind, float seed) => _batches.Add(new(mesh, [new(Matrix4x4.Identity, new Vector4(kind, seed, 0, 1))]) { Id = $"litter-mark-{kind}", Passes = RenderPass.Transparent });
        Mark(Way(look), 0, .4f); Mark(Patch(look, CubeCamp.Can + new Vector3(.75f, .012f, -.15f), .85f), 2, .7f); Mark(Patch(look, CubeCamp.Burnt + new Vector3(0, .014f, 0), .75f), 1, .2f); // The wall behind the lamp says how long somebody has sat here.
        Vertex W(float x, float y) => new(new(-28.99f, 2.05f + y * .95f, CubeCamp.Lamp.Z - x * .95f), Vector3.UnitX, Vector4.One, new(x * .95f, y * .95f)); Mark(new([W(-1, -1), W(1, -1), W(1, 1), W(-1, 1)], [0, 1, 2, 0, 2, 3]) { Shading = look }, 3, .3f); yield return 1;
    }
    public void Draw(Scene scene) { foreach (var batch in _batches) scene.Batches.Add(batch); }

    // From the door of the hall to the stones that close it. Whoever pulled went a little to and fro.
    private static Mesh Way(ShaderMaterial look)
    {
        const int n = 110; const float from = -16.4f, to = -43.6f; float X(float t) => .34f * Sin(t * 8.1f) + .13f * Sin(t * 21 + 1) + .05f; var v = new List<Vertex>(); var ids = new List<uint>();
        for (int i = 0; i <= n; i++) { float t = i / (float)n, z = from + (to - from) * t, slope = (X(t + .004f) - X(t - .004f)) / (.008f * (from - to)), size = 1 / Sqrt(1 + slope * slope), fade = Math.Clamp(Min(t * 14, (1 - t) * 30), 0, 1); foreach (float side in (ReadOnlySpan<float>)[-.45f, .45f]) v.Add(new(new(X(t) + side * size, .012f, z + side * slope * size), Vector3.UnitY, new(fade, fade, fade, 1), new(side, (from - z)))); if (i < n) { uint a = (uint)(i * 2); ids.AddRange([a, a + 1, a + 2, a + 1, a + 3, a + 2]); } }
        return new([.. v], [.. ids]) { Shading = look };
    }
    private static Mesh Patch(ShaderMaterial look, Vector3 at, float half) { Vertex P(float x, float z) => new(at + new Vector3(x * half, 0, z * half), Vector3.UnitY, Vector4.One, new(x * half, z * half)); return new([P(-1, 1), P(1, 1), P(1, -1), P(-1, -1)], [0, 1, 2, 0, 2, 3]) { Shading = look }; }

    // Many of them, burnt down to the end, in heaps of one to five around the patch. The last few fell where they liked.
    private static void Matches(Maker m)
    {
        void One(Vector3 at, float turn, int seed) { float burnt = .012f + .022f * Maker.Hash(seed, 5); var q = Matrix4x4.CreateRotationZ(.05f * (Maker.Hash(seed, 6) - .5f)) * At(at, turn); m.Add(Finish.Ink, Solid.RoundedBox(new(.048f - burnt, .0026f, .0026f), .0004f, 1), Matrix4x4.CreateTranslation(-burnt / 2, 0, 0) * q, Maker.Tone(0xc9ac7c)).Add(Finish.Ink, Solid.RoundedBox(new(burnt, .0019f, .0019f), .0006f, 1), Matrix4x4.CreateTranslation(.024f - burnt / 2, 0, 0) * q, new(.012f, .011f, .010f)).Add(Finish.Ink, Solid.Sphere(.0021f, 8, 6), Matrix4x4.CreateTranslation(.0245f, 0, 0) * q, new(.010f, .009f, .009f)); }
        for (int k = 0; k < 5; k++) { var (s, c) = SinCos(k * Tau / 5 + .3f); var heap = CubeCamp.Burnt + new Vector3(s * .72f, .016f, c * .72f); for (int i = 0; i <= k; i++) for (int j = 0; j < 3; j++) One(heap + new Vector3((i - k * .5f) * .035f * c, j * .0026f, -(i - k * .5f) * .035f * s) + new Vector3(s, 0, c) * (j - 1) * .008f, k * Tau / 5 + .3f - PI / 2, k * 31 + i * 7 + j); }
        for (int i = 0; i < 22; i++) One(CubeCamp.Burnt + new Vector3((Maker.Hash(i, 1) - .5f) * 1.5f, .016f, (Maker.Hash(i, 2) - .5f) * 1.4f), Maker.Hash(i, 3) * Tau, i + 200);
    }

    // Sheets that a hand has closed on. A ball of paper is all flat faces and sharp folds.
    private static void Papers(Maker m)
    {
        foreach (var (x, z, r, seed) in ((float, float, float, int)[])[(-.36f, .22f, .052f, 1), (-.20f, .40f, .044f, 2), (.55f, -.18f, .048f, 3), (.38f, -.62f, .042f, 4), (-.85f, .10f, .050f, 5), (-.62f, -1.05f, .046f, 6), (-.48f, .34f, .040f, 7)])
        {
            Vector3[] folds = [.. Enumerable.Range(0, 26).Select(k => { float y = 1 - 2 * (k + .5f) / 26, a = k * 2.4f + seed, s = Sqrt(1 - y * y); return new Vector3(Cos(a) * s, y, Sin(a) * s); })]; float flat = .38f + .62f * Maker.Hash(seed, 3), wide = 1 + .7f * Maker.Hash(seed, 4) * (1 - flat); var at = CubeCamp.Sketch + new Vector3(x, r * .74f * flat, z); const int n = 44, k2 = 26; var v = new Vector3[(n + 1) * (k2 + 1)];
            for (int j = 0; j <= k2; j++) for (int i = 0; i <= n; i++) { var (s, c) = SinCos(j * PI / k2); var (sa, ca) = SinCos(i % n * Tau / n); var way = new Vector3(s * ca, c, s * sa); float far = 9; for (int f = 0; f < folds.Length; f++) { float d = Vector3.Dot(way, folds[f]); if (d > .2f) far = Min(far, (.72f + .34f * Maker.Hash(f, seed)) / d); } far += .05f * Sin(way.X * 19 + seed) * Sin(way.Y * 17) * Sin(way.Z * 23); v[j * (n + 1) + i] = at + new Vector3(way.X * wide, way.Y * flat, way.Z) * far * r; }
            var points = new List<Vertex>(); var ids = new List<uint>(); void Face(Vector3 a, Vector3 b, Vector3 c) { var q = Vector3.Cross(b - a, c - a); if (q.LengthSquared() < 1e-16f) return; q = Vector3.Normalize(q); uint o = (uint)points.Count; foreach (var p in (Vector3[])[a, b, c]) points.Add(new(p, q, Vector4.One, default)); ids.AddRange([o, o + 1, o + 2]); }
            for (int j = 0; j < k2; j++) for (int i = 0; i < n; i++) { Vector3 a = v[j * (n + 1) + i], b = v[j * (n + 1) + i + 1], c = v[(j + 1) * (n + 1) + i], d = v[(j + 1) * (n + 1) + i + 1]; Face(a, b, c); Face(b, d, c); } m.Add(Finish.Ink, new Mesh([.. points], [.. ids]), Matrix4x4.Identity, Leaf * (.85f + .2f * Maker.Hash(seed, 9)));
        }
    }

    private static void Small(Maker m)
    {
        // The ink bottle is empty, and its carton with the picture stands beside it. Both have been put down with care.
        var ink = At(CubeCamp.Sketch + new Vector3(.42f, 0, .22f), .4f); m.Add(Finish.Dark, Solid.Turned([new(.002f, 0), new(.027f, 0), new(.029f, .004f), new(.029f, .036f), new(.024f, .044f), new(.0125f, .048f), new(.0120f, .056f), new(.0145f, .057f), new(.0145f, .062f), new(.0095f, .062f), new(.0090f, .050f), new(.002f, .049f)], 40), ink, Maker.Tone(0x0a0f22)); m.Add(Finish.Ink, Solid.Turned([new(.002f, 0), new(.0155f, 0), new(.0155f, .013f), new(.0148f, .0145f), new(.002f, .0145f)], 28), Matrix4x4.CreateTranslation(.062f, 0, .024f) * ink, Maker.Tone(0x15120f));
        var box = At(CubeCamp.Sketch + new Vector3(.56f, 0 + .035f, .16f), .4f); m.Add(Finish.Ink, Solid.RoundedBox(new(.062f, .070f, .062f), .0015f, 1), box, Maker.Tone(0xb49a5c)).Add(Finish.Ink, Solid.RoundedBox(new(.0626f, .034f, .0626f), .001f, 1), Matrix4x4.CreateTranslation(0, .006f, 0) * box, Maker.Tone(0x1d3550)).Add(Finish.Ink, Solid.RoundedBox(new(.0632f, .004f, .0632f), .0005f, 1), Matrix4x4.CreateTranslation(0, .015f, 0) * box, Maker.Tone(0xd6c79c));
        // A torch battery, with its folded sheet of directions.
        var cell = Matrix4x4.CreateRotationZ(PI / 2) * At(CubeCamp.Burnt + new Vector3(.86f, .012f + .017f, .45f), .9f); m.Add(Finish.Ink, Solid.Cylinder(.0165f, .056f, 28), cell, Maker.Tone(0x7a1a12)).Add(Finish.Ink, Solid.Cylinder(.0168f, .012f, 28), Matrix4x4.CreateTranslation(0, .010f, 0) * cell, Maker.Tone(0xcdbb86)).Add(Finish.Dark, Solid.Cylinder(.0045f, .005f, 14), Matrix4x4.CreateTranslation(0, .031f, 0) * cell, Maker.Tone(0x9a7a3a));
        // Three books with pictures. Two are shut and lie on each other, and one lies open, with thumbs all over it that were no thumbs.
        void Shut(Vector3 at, float turn, Vector3 size, Vector3 tone) { var q = At(at + new Vector3(0, size.Y / 2, 0), turn); foreach (float s in (ReadOnlySpan<float>)[-1, 1]) m.Add(Finish.Ink, Solid.RoundedBox(size with { Y = .0032f }, .0012f, 2), Matrix4x4.CreateTranslation(0, s * (size.Y / 2 - .0016f), 0) * q, tone); m.Add(Finish.Ink, Solid.RoundedBox(new(.004f, size.Y, size.Z), .0018f, 2), Matrix4x4.CreateTranslation(-size.X / 2, 0, 0) * q, tone * .85f); for (int k = 0; k < 7; k++) m.Add(Finish.Ink, Solid.RoundedBox(new(size.X - .012f - .002f * Maker.Hash(k, 3), (size.Y - .0066f) / 7 - .0003f, size.Z - .012f - .003f * Maker.Hash(k, 4)), .0003f, 1), Matrix4x4.CreateTranslation(-.002f, -size.Y / 2 + .0033f + (k + .5f) * (size.Y - .0066f) / 7, 0) * q, Leaf * (.72f + .1f * (k % 2))); }
        var pile = CubeCamp.Sketch + new Vector3(-.95f, 0, -.42f); Shut(pile, .25f, new(.17f, .034f, .235f), Hide); Shut(pile + new Vector3(.012f, .034f, .008f), .42f, new(.145f, .026f, .21f), Maker.Tone(0x1c3038));
        var open = At(CubeCamp.Sketch + new Vector3(-.12f, 0, -.62f), -.35f); m.Add(Finish.Ink, Solid.RoundedBox(new(.36f, .005f, .245f), .0018f, 2), Matrix4x4.CreateTranslation(0, .0025f, 0) * open, Maker.Tone(0x3a1410)); Vector3 Page(float x, float z, float lift) => Vector3.Transform(new(x, .005f + lift + .020f * Exp(-Abs(x) * 22) * Min(1, Abs(x) * 80) + .008f * Max(0, 1 - Abs(x) * 5.6f), z), open);
        foreach (float s in (ReadOnlySpan<float>)[-1, 1]) for (int k = 0; k < 4; k++) { int leaf = k; m.Sheet(Finish.Ink, (u, v) => Page(s * (s > 0 ? u : 1 - u) * (.172f - .002f * leaf), (.5f - v) * (.23f - .002f * leaf), .0012f * leaf), new(.17f, .23f), 24, 3, Leaf * (1 - .05f * (3 - leaf))); }
        void Print(float x0, float x1, float z0, float z1, Vector3 tone, float up = .0040f) => m.Sheet(Finish.Ink, (u, v) => Page(x0 + (x1 - x0) * u, z1 + (z0 - z1) * v, up), new(.1f, .1f), 10, 2, tone); Print(-.155f, -.025f, -.095f, .035f, Maker.Tone(0x6a6355)); Print(-.14f, -.04f, -.02f, .025f, Maker.Tone(0x3a362e), .0044f);
        for (int i = 0; i < 5; i++) Print(-.150f, -.032f - .03f * Maker.Hash(i, 2), .050f + i * .011f, .0535f + i * .011f, Maker.Tone(0x5a5348)); for (int i = 0; i < 17; i++) Print(.026f, .152f - (i % 6 == 5 ? .06f : .006f * Maker.Hash(i, 8)), -.098f + i * .0115f, -.0945f + i * .0115f, Maker.Tone(0x5a5348));
    }

    // Tent cloth with stars cut out of it, and the stars.
    private static void Snips(Maker m)
    {
        for (int k = 0; k < 5; k++)
        {
            var at = At(CubeCamp.Burnt + new Vector3(-.95f + k * .15f, .015f + .002f * k, .62f + .07f * Sin(k * 2.3f)), k * 1.3f); float r = .062f - .006f * k; Vector2 P(int i) { var (s, c) = SinCos(i * PI / 5); return new Vector2(s, c) * (i % 2 == 0 ? r : r * .45f); } var points = new List<Vertex>(); var ids = new List<uint>();
            Vector3 On(Vector2 p) => new(p.X, .004f * Sin(p.X * 60 + k) * Sin(p.Y * 47), p.Y); for (int i = 0; i < 10; i++) { uint o = (uint)points.Count; foreach (var p in (Vector2[])[default, P(i), P(i + 1)]) points.Add(new(On(p), Vector3.UnitY, Vector4.One, default)); ids.AddRange([o, o + 1, o + 2]); } m.Add(Finish.Ink, new Mesh([.. points], [.. ids]), at, Cloth * (.8f + .1f * k));
        }
    }
}
