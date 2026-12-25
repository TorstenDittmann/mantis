using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// What stands in the tent where Lake cuts them open, on the last evening. Everything is made here, by hand and to measure: his lantern, his tools, his
/// jars and his stove. Metres from the middle of the tent, X to the east, Z to the south. The table stands in the middle and the door is to the south.
/// </summary>
internal static class LabTent
{
    private static readonly Vector3 Ash = Maker.Tone(0xa8875c), Deal = Maker.Tone(0xb59766), Steel = Maker.Tone(0xb8bcc0), Iron = Maker.Tone(0x34302e), Brass = Maker.Tone(0xb0883c), White = Maker.Tone(0xe4e2d8), Blue = Maker.Tone(0x20304e), Hide = Maker.Tone(0x5a3a24), Leaf = Maker.Tone(0xd8c9a4), Hemp = Maker.Tone(0xb49a6c), Ichor = Maker.Tone(0x1d3a2a), Rag = Maker.Tone(0x9a9484);
    /// <summary>The lantern on the ridge, and the small lamp on the bench.</summary>
    public static readonly Vector3 Lantern = new(0, 2.32f, .15f), Bench = new(-.42f, 1.02f, -2.56f), Fire = new(-1.40f, .42f, 2.02f);

    /// <summary>The table is this much lower than others, because what lies on it is so high.</summary>
    public const float Low = .37f, Top = 1 - Low;

    private static Matrix4x4 At(float x, float y, float z, float turn = 0, float pitch = 0, float roll = 0) => Matrix4x4.CreateFromYawPitchRoll(turn, pitch, roll) * Matrix4x4.CreateTranslation(x, y, z);
    private static float Hash(int a, int b = 0) => Maker.Hash(a, b);

    public static IEnumerable<float> Build(Maker m)
    {
        int done = 1; foreach (int _ in Ties(m)) yield return .1f; foreach (var part in (Action<Maker>[])[Floor, Pinned, Case, Table, Tray, Line]) { part(m); yield return ++done / 10f; } var bench = new Maker(); Workbench(bench); m.Join(bench, Matrix4x4.CreateRotationY(-MathF.PI / 2) * Matrix4x4.CreateTranslation(-1.3f, 0, -.72f)); yield return .85f; var stove = new Maker(); Stove(stove); m.Join(stove, Matrix4x4.CreateRotationY(MathF.PI)); yield return 1;
    }

    /// <summary>Both lamps. They throw no shadow of themselves, because their flame stands in the middle of them.</summary>
    public static Maker Hanging() { var m = new Maker(); Hurricane(m, Matrix4x4.CreateTranslation(Lantern), 1); var top = Lantern + new Vector3(0, .2f, 0); m.Add(Finish.Iron, Solid.Tube(Curve.Through([top + new Vector3(-.012f, .022f, 0), top + new Vector3(-.010f, .004f, 0), top + new Vector3(.004f, -.004f, 0), top + new Vector3(.013f, .008f, 0), top + new Vector3(.004f, .03f, 0), top + new Vector3(0, .07f, 0)]), .0032f, sides: 7), Matrix4x4.Identity, Iron); m.Rope(top + new Vector3(0, .055f, 0), top + new Vector3(0, .33f, 0), 0, .005f); return m; }
    /// <summary>The same lantern around its own flame, for whoever carries it.</summary>
    public static Maker Held() { var m = new Maker(); Hurricane(m, Matrix4x4.CreateTranslation(0, -.05f, 0), .9f); return m; }
    public static Maker Standing() { var m = new Maker(); Hurricane(m, At(Bench.X, Bench.Y - .15f + .17f * .8f, Bench.Z, .4f), .8f); return m; }
    /// <summary>The gusts shake the ridge, the lantern swings under it, and every shadow in the tent goes along.</summary>
    public static Matrix4x4 Swing(float seconds)
    {
        float gust = .45f + .55f * MathF.Sin(seconds * .37f + 1) * MathF.Sin(seconds * .23f), a = gust * .10f * MathF.Sin(seconds * 4.1f), b = gust * .055f * MathF.Sin(seconds * 3.7f + 1);
        var pivot = new Vector3(Lantern.X, 2.86f, Lantern.Z); return Matrix4x4.CreateTranslation(-pivot) * Matrix4x4.CreateRotationZ(a) * Matrix4x4.CreateRotationX(b) * Matrix4x4.CreateTranslation(pivot);
    }
    /// <summary>What lights it: the lantern, the lamp on the bench, the stove, and what the canvas sends back.</summary>
    public static void Light(List<LocalLight> to, Vector3 at, float seconds, float glow)
    {
        float a = 1 + .035f * MathF.Sin(seconds * 9) + .03f * MathF.Sin(seconds * 23), b = 1 + .05f * MathF.Sin(seconds * 7 + 2) + .04f * MathF.Sin(seconds * 19 + 1), c = 1 + .16f * MathF.Sin(seconds * 5) + .1f * MathF.Sin(seconds * 13 + 3);
        to.Add(LocalLight.Point(at + Vector3.Transform(Lantern + new Vector3(0, -.035f, 0), Swing(seconds)), new Vector3(1, .60f, .27f) * (7 * a * glow), 9, shadows: true)); to.Add(LocalLight.Point(at + Bench + new Vector3(0, .02f, 0), new Vector3(1, .57f, .24f) * (2.6f * b * glow), 6, shadows: true)); to.Add(LocalLight.Point(at + Fire + new Vector3(.12f, .02f, -.12f), new Vector3(1, .30f, .08f) * (2.2f * c), 4.5f));
        foreach (var way in (ReadOnlySpan<Vector3>)[new(1.5f, 1.55f, .9f), new(-1.5f, 1.5f, -.4f), new(.9f, 1.4f, -1.9f)]) to.Add(LocalLight.Point(at + way, new Vector3(1, .66f, .38f) * (1.3f * a * glow), 5.5f)); // Light from the canvas and the floor reaches below the table too.
        foreach (var way in (ReadOnlySpan<Vector3>)[new(1.05f, .75f, .95f), new(.55f, .55f, -1.75f)]) to.Add(LocalLight.Point(at + way, new Vector3(1, .62f, .34f) * (.75f * a * glow), 3.2f));
    }

    // ---- The tent itself

    // Rope wound around every joint of the poles, with the end hanging down.
    private static IEnumerable<int> Ties(Maker m)
    {
        void Wind(Vector3 at, Vector3 axis, float wide, int turns, int seed)
        {
            axis = Vector3.Normalize(axis); var side = Vector3.Normalize(Vector3.Cross(axis, MathF.Abs(axis.Y) > .8f ? Vector3.UnitX : Vector3.UnitY)); var up = Vector3.Cross(axis, side); var points = new List<Vector3>(); int n = turns * 8;
            for (int i = 0; i <= n; i++) { float a = i * MathF.Tau / 8, r = wide * (1 + .05f * MathF.Sin(a * 3.1f + seed)); points.Add(at + axis * ((i / (float)n - .5f) * turns * .0125f + .003f * MathF.Sin(a * 1.7f + seed)) + side * (MathF.Cos(a) * r) + up * (MathF.Sin(a) * r)); }
            var end = points[^1]; points.Add(end + new Vector3(.015f, -.06f, .01f)); points.Add(end + new Vector3(.02f + .02f * Hash(seed), -.15f - .08f * Hash(seed, 2), .02f)); m.Add(Finish.Rope, Solid.Tube(Curve.Through([.. points]), .0062f, sides: 6), Matrix4x4.Identity, Hemp);
        }
        foreach (float z in (float[])[-2.88f, 2.88f]) { yield return 0; Wind(new(0, 2.8f, z), Vector3.UnitY, .066f, 7, (int)(z * 3)); Wind(new(0, 2.89f, z * .965f), Vector3.UnitZ, .062f, 5, 5 + (int)z); }
        foreach (float z in (float[])[-3, 0, 3]) foreach (float x in (float[])[-2.25f, 2.25f])
        {
            yield return 0;
            // The eaves rope runs along the wall, and every pole is tied to it.
            Wind(new(x, 1.70f, z * .985f), Vector3.UnitY, .046f, 6, (int)(z * 7 + x * 3)); if (z < 3) for (int i = 0; i < 6; i++) { float a = z + i * .5f, b = a + .5f; m.Rope(new(x * .992f, 1.755f + .008f * Hash(i, (int)x), a), new(x * .992f, 1.755f + .008f * Hash(i + 1, (int)x), b), .012f, .006f, 0xb49a6c); m.Add(Finish.Rope, Solid.Torus(.018f, .0045f, 14, 6), Matrix4x4.CreateRotationZ(1.57f) * Matrix4x4.CreateTranslation(x * .995f, 1.755f, a + .02f), Hemp); }
        }
        yield return 0;
        // Rafters of ash from the ridge to the eaves, bent a little by the snow on the roof.
        foreach (float z in (ReadOnlySpan<float>)[-1.45f, 1.45f]) foreach (float side in (ReadOnlySpan<float>)[-1, 1]) { m.Add(Finish.Timber, Solid.Tube(Curve.Through([new(0, 2.83f, z), new(side * 1.15f, 2.225f, z + .01f), new(side * 2.24f, 1.70f, z)]), .021f, sides: 10), Matrix4x4.Identity, Ash); }
        foreach (float z in (ReadOnlySpan<float>)[-1.45f, 1.45f]) Wind(new(0, 2.84f, z), Vector3.UnitZ, .064f, 8, (int)(z * 11));
    }

    // Two tarpaulins on the snow, trodden and stained, with boards where one stands all day.
    private static void Floor(Maker m)
    {
        float Fold(float x, float z) => .010f * MathF.Sin(x * 5.1f + 1.6f * MathF.Sin(z * 1.9f)) + .007f * MathF.Sin(z * 9.3f + x * 3.7f) + .016f * MathF.Pow(MathF.Max(0, MathF.Sin(x * 2.3f + z * 3.1f + MathF.Sin(z * 2.2f))), 6) + .018f * MathF.Pow(MathF.Max(0, MathF.Sin(z * 2.7f - x * 1.9f + 2)), 9);
        m.Sheet(Finish.Tarp, (u, v) => { float x = -2.22f + u * 4.44f, z = 2.96f - v * 3.2f; return new(x, .035f + Fold(x, z), z); }, new(4.4f, 3.2f), 110, 80, Maker.Tone(0x6b6853)); m.Sheet(Finish.Tarp, (u, v) => { float x = -2.22f + u * 4.44f, z = .02f - v * 3.0f; return new(x, .048f + Fold(x + 3, z + 1), z); }, new(4.4f, 3.0f), 110, 75, Maker.Tone(0x766f58));
        void Boards(float x, float z, int n, float length, float turn) { for (int i = 0; i < n; i++) { float a = (i - (n - 1) / 2f) * .135f, h = .012f * Hash(i, (int)(x * 9)); var q = Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(x, 0, z); Vector3 P(float p, float y, float r) => Vector3.Transform(new(p, y, r), q); m.Beam(Finish.Planks, P(a, .105f + h, -length / 2 + .03f * Hash(i, 7)), P(a, .105f + h * .3f, length / 2 - .04f * Hash(i, 8)), .118f, .024f, Deal * (.55f + .25f * Hash(i, 3))); } foreach (float r in (ReadOnlySpan<float>)[-.4f, .4f]) { var q = Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(x, 0, z); m.Beam(Finish.Timber, Vector3.Transform(new(-n * .07f, .075f, r * length), q), Vector3.Transform(new(n * .07f, .075f, r * length), q), .05f, .035f, Deal * .5f); } }
        Boards(1.32f, .3f, 5, 1.75f, .02f); Boards(-1.12f, .05f, 5, 1.9f, -.03f);
        // Snow that boots have carried in, along the walls and at the door.
        foreach (var (a, b, h, w, s) in ((Vector3, Vector3, float, float, int)[])[(new(-2.25f, .02f, -2.9f), new(-2.25f, .02f, 2.9f), .13f, .22f, 3), (new(2.25f, .02f, 2.9f), new(2.25f, .02f, -2.9f), .12f, .2f, 5), (new(-2.2f, .02f, -2.95f), new(2.2f, .02f, -2.95f), .16f, .24f, 8), (new(-.7f, .03f, 2.75f), new(.75f, .03f, 2.8f), .05f, .35f, 11)]) m.Bank(a - new Vector3(0, .035f, 0), b - new Vector3(0, .035f, 0), h, w, s);
    }

    // What he has drawn since noon hangs on the gable behind the bench and on the pole, each held by a pin.
    private static void Pinned(Maker m)
    {
        ReadOnlySpan<(float X, float Y, float Wide, float High, float Lean, int What)> all = [(-.62f, 1.56f, .21f, .29f, .05f, 0), (-.34f, 1.70f, .19f, .25f, -.07f, 1), (.30f, 1.66f, .21f, .29f, .04f, 2), (.55f, 1.50f, .19f, .25f, -.10f, 3), (.27f, 1.36f, .16f, .20f, .12f, 1), (0, 1.52f, .15f, .21f, -.03f, 3)];
        for (int n = 0; n < all.Length; n++)
        {
            var (x, y, wide, high, lean, what) = all[n]; float z = x == 0 ? -2.825f : -2.93f; int seed = n * 17; var (s, c) = MathF.SinCos(lean);
            Vector3 On(float a, float b, float lift) { float curl = .045f * MathF.Pow(MathF.Max(0, -b / high + .1f), 2) * (1 + .8f * MathF.Sin(a * 14 + seed)) + .012f * MathF.Pow(MathF.Abs(a) / wide * 2, 2); return new(x + a * c - (b - high / 2) * -s, y + a * s + (b - high / 2) * c, z + .012f + lift + curl); }
            m.Sheet(Finish.Paper, (u, v) => On((u - .5f) * wide, (v - .5f) * high, 0), new(wide, high), 14, 18, Leaf * (.85f + .2f * Hash(seed, 1))); m.Add(Finish.Brass, Solid.Sphere(.0045f, 10, 8), Matrix4x4.CreateTranslation(On(.004f, high * .45f, .004f)), Brass);
            void Line(Vector2 a, Vector2 b, float thick = .0011f) { var way = Vector2.Normalize(b - a); var side = new Vector2(-way.Y, way.X) * thick; m.Sheet(Finish.Ink, (u, v) => { var q = Vector2.Lerp(a, b, u) + side * ((v - .5f) * 2); return On(q.X, q.Y, .0016f); }, new(.1f, .01f), 6, 1, Maker.Tone(0x1c1a22)); }
            void Arc(Vector2 at, float rx, float ry, float from, float to, int steps) { for (int i = 0; i < steps; i++) { float a = float.Lerp(from, to, i / (float)steps), b = float.Lerp(from, to, (i + 1f) / steps); Line(at + new Vector2(MathF.Cos(a) * rx, MathF.Sin(a) * ry), at + new Vector2(MathF.Cos(b) * rx, MathF.Sin(b) * ry)); } }
            void Words(float top, float bottom) { int row = 0; for (float b = top; b > bottom; b -= .0125f, row++) for (float a = -wide * .4f; a < wide * (.40f - .25f * Hash(seed, row));) { float w = .006f + .014f * Hash(seed + row, (int)(a * 900)); Line(new(a, b), new(a + w, b + .002f * (Hash(row, (int)(a * 700)) - .5f)), .0007f); a += w + .005f; } }
            switch (what)
            {
                case 0: for (int k = -2; k <= 2; k++) Arc(new(0, .01f), .034f * k / 2 + .0001f, .075f, -1.57f, 1.57f, 10); for (int k = 0; k < 5; k++) { float a = 1.57f + (k - 2) * .5f; Line(new(0, .085f), new(MathF.Cos(a) * .034f, .085f + MathF.Sin(a) * .034f), .0016f); Line(new(0, -.065f), new((k - 2) * .022f, -.105f - .008f * (k % 2)), .0016f); } Words(-.115f, -high * .47f); break;
                case 1: for (int k = 0; k < 5; k++) { float a = k * MathF.Tau / 5 + 1.57f, b = a + MathF.Tau / 10, r = wide * .36f; var p = new Vector2(MathF.Cos(a), MathF.Sin(a)) * r; var q = new Vector2(MathF.Cos(b), MathF.Sin(b)) * r * .42f; var o = new Vector2(MathF.Cos(a - MathF.Tau / 10), MathF.Sin(a - MathF.Tau / 10)) * r * .42f; Line(p, q, .0014f); Line(p, o, .0014f); Line(default, p * .9f, .0006f); Arc(p * .93f, .006f, .006f, 0, MathF.Tau, 8); } Words(-wide * .42f, -high * .46f); break;
                case 2: Words(high * .38f, high * .06f); Arc(new(-.02f, -.06f), .045f, .03f, 0, MathF.Tau, 16); Arc(new(-.02f, -.06f), .028f, .017f, 0, MathF.Tau, 12); Line(new(.0f, -.05f), new(.07f, -.02f)); Line(new(.0f, -.07f), new(.07f, -.09f)); break;
                default: Words(high * .40f, -high * .40f); break;
            }
        }
    }

    // His case of instruments, open on the floor where he can reach it, with the loops that are empty, and the rags that he has used up.
    private static void Case(Maker m)
    {
        var q = Matrix4x4.CreateRotationY(-.32f) * Matrix4x4.CreateTranslation(-.42f, .055f, -1.72f); void Put(Finish f, Solid s, Matrix4x4 at, Vector3 tone) => m.Add(f, s, at * q, tone); Vector3 P(float x, float y, float z) => Vector3.Transform(new(x, y, z), q); var hide = Maker.Tone(0x3a2216); var lining = Maker.Tone(0x5a1c22);
        Put(Finish.Leather, Solid.RoundedBox(new(.56f, .012f, .34f), .005f, 2), At(0, .006f, 0), hide); foreach (float s in (ReadOnlySpan<float>)[-1, 1]) { Put(Finish.Leather, Solid.RoundedBox(new(.012f, .10f, .34f), .005f, 2), At(s * .275f, .05f, 0), hide); Put(Finish.Leather, Solid.RoundedBox(new(.56f, .10f, .012f), .005f, 2), At(0, .05f, s * .165f), hide); Put(Finish.Brass, Solid.RoundedBox(new(.03f, .03f, .003f), .001f, 2), At(s * .17f, .085f, .1725f), Brass); }
        m.Sheet(Finish.Fur, (u, v) => P((u - .5f) * .54f, .02f + .004f * MathF.Sin(u * 30) * MathF.Sin(v * 17), (v - .5f) * .32f), new(.54f, .32f), 30, 18, lining);
        // The lid leans back on its hinges.
        var lid = Matrix4x4.CreateRotationX(-1.25f) * Matrix4x4.CreateTranslation(0, .10f, -.17f); Put(Finish.Leather, Solid.RoundedBox(new(.56f, .012f, .34f), .005f, 2), Matrix4x4.CreateTranslation(0, .03f, -.17f) * Matrix4x4.CreateRotationX(MathF.PI) * lid, hide); Put(Finish.Fur, Solid.RoundedBox(new(.53f, .010f, .31f), .004f, 2), Matrix4x4.CreateTranslation(0, .017f, -.17f) * Matrix4x4.CreateRotationX(MathF.PI) * lid, lining);
        for (int i = 0; i < 9; i++) { float x = -.22f + i * .055f; Put(Finish.Leather, Solid.RoundedBox(new(.026f, .006f, .02f), .002f, 2), At(x, .026f, -.02f), hide * 1.3f); if (Hash(i, 71) < .45f) { Put(Finish.Steel, Solid.Capsule(.0042f, .16f + .05f * Hash(i, 72), 10, 4), Matrix4x4.CreateRotationX(1.57f) * At(x, .031f, .01f * Hash(i, 73)), Steel); Put(Finish.Steel, Solid.RoundedBox(new(.013f, .002f, .05f), .0008f, 2), At(x, .031f, -.10f), Steel * 1.2f); } }
        // Rags, once white.
        for (int k = 0; k < 3; k++) { float cx = .18f + .16f * k - .3f * (k == 2 ? 1 : 0), cz = .30f + .09f * Hash(k, 74); int seed = k * 7; m.Sheet(Finish.Canvas, (u, v) => { float a = (u - .5f) * 2, b = (v - .5f) * 2, r = MathF.Sqrt(a * a + b * b); return P(cx + a * .10f + .02f * MathF.Sin(b * 5 + seed), .012f + .055f * MathF.Exp(-r * r * 1.6f) * (1 + .5f * MathF.Sin(a * 7 + b * 4 + seed)) + .012f * MathF.Pow(MathF.Sin(a * 9 + seed) * MathF.Sin(b * 8), 2), cz + b * .085f + .02f * MathF.Sin(a * 6)); }, new(.3f, .26f), 30, 26, Vector3.Lerp(Rag, Ichor * 6, .25f + .3f * Hash(k, 75))); }
    }

    /// <summary>Warm air rises from the pail, from the kettle and from what lies on the table, though it has been frozen for longer than there have been men.</summary>
    public static void Steam(Scene scene, Vector3 at, in Sight sight)
    {
        var look = _steam ??= Stock.Core.Surface("sky_breath").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Premultiplied, Cull = MaterialCull.None, DepthWrite = false, Order = 4 }); var all = new List<(float Far, Instance I)>();
        foreach (var (from, count, life, wide, much, spread) in (ReadOnlySpan<(Vector3, int, float, float, float, float)>)[(new(.62f, .30f, .52f), 26, 3.4f, .09f, .085f, .07f), (new(.02f, 1.18f, .1f), 30, 4.2f, .11f, .045f, .4f), (new(-1.5f, .95f, 2.2f), 22, 2.4f, .07f, .10f, .02f)])
            for (int i = 0; i < count; i++)
            {
                float round = sight.Seconds / life + i / (float)count, t = round - MathF.Floor(round); int n = i * 31 + (int)MathF.Floor(round) * 7; float own = Hash(n, 3), a = own * 6.28f, age = t * life; var p = at + from + new Vector3(MathF.Cos(a) * spread * Hash(n, 4), age * .17f, MathF.Sin(a) * spread * 1.6f * Hash(n, 5)) + new Vector3(MathF.Sin(age * 1.3f + a), 0, MathF.Cos(age * 1.1f + a)) * (.05f * t);
                var to = sight.Eye - p; float far = to.Length(); if (far < .2f) continue; to /= far; float size = wide * (.5f + 1.5f * MathF.Sqrt(t)), turn = a + age * (own - .5f); var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, to)); var up = Vector3.Cross(to, side); var (s, c) = MathF.SinCos(turn); var x = (side * c + up * s) * size; var y = (up * c - side * s) * size;
                all.Add((far, new(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, to.X, to.Y, to.Z, 0, p.X, p.Y, p.Z, 1), new(t, much * MathF.Min(1, t * 6) * Math.Clamp((far - .2f) / .5f, 0, 1), own, 1))));
            }
        if (all.Count == 0) return; all.Sort((a, b) => b.Far.CompareTo(a.Far)); var lamp = at + Lantern;
        scene.Batches.Add(new(new Mesh([new(new(-1, -1, 0), Vector3.UnitZ, Vector4.One, new(-1, -1)), new(new(1, -1, 0), Vector3.UnitZ, Vector4.One, new(1, -1)), new(new(1, 1, 0), Vector3.UnitZ, Vector4.One, new(1, 1)), new(new(-1, 1, 0), Vector3.UnitZ, Vector4.One, new(-1, 1))], [0, 1, 2, 0, 2, 3]) { Shading = look.With("lampat", new Vector4(lamp, 1)).With("lampway", new Vector4(Vector3.Normalize(new Vector3(.35f, -1, .2f)), 0)) }, [.. all.Select(x => x.I)]) { Passes = RenderPass.Transparent, Id = "camp-steam" });
    }
    private static ShaderMaterial? _steam;

    // ---- The table

    private static void Table(Maker m)
    {
        for (int i = 0; i < 5; i++) { float x = -.44f + i * .22f, a = -1.3f - .03f * Hash(i, 1), b = 1.3f + .035f * Hash(i, 2); m.Beam(Finish.Planks, new(x, .615f + .004f * Hash(i, 3), a), new(x, .615f - .003f * Hash(i, 4), b), .208f, .042f, Deal * (.62f + .2f * Hash(i, 5)), .012f * (Hash(i, 6) - .5f)); foreach (float z in (ReadOnlySpan<float>)[-.95f, .95f]) foreach (float o in (ReadOnlySpan<float>)[-.05f, .05f]) m.Add(Finish.Iron, Solid.Cylinder(.0055f, .004f, 10), At(x + o, .639f, z), Iron); }
        foreach (float z in (ReadOnlySpan<float>)[-.95f, .95f])
        {
            m.Beam(Finish.Timber, new(-.56f, .55f, z), new(.56f, .55f, z), .085f, .07f, Ash * .7f); foreach (float x in (ReadOnlySpan<float>)[-1, 1]) foreach (float o in (ReadOnlySpan<float>)[-1, 1]) m.Beam(Finish.Timber, new(x * .55f, .06f, z + o * .24f), new(x * .43f, .57f, z + o * .02f), .055f, .045f, Ash * .72f);
            foreach (float x in (ReadOnlySpan<float>)[-1, 1]) m.Beam(Finish.Timber, new(x * .52f, .24f, z - .17f), new(x * .52f, .24f, z + .17f), .05f, .02f, Ash * .62f); m.Beam(Finish.Timber, new(-.53f, .20f, z), new(.53f, .45f, z), .055f, .02f, Ash * .66f);
        }
        // The body is so thick that Lake has to stand on a box to see what he does.
        Crate(m, new(-1.04f, 0, -.09f), new(.5f, .27f, .76f), 0, 91); for (int i = 0; i < 4; i++) m.Beam(Finish.Planks, new(-1.24f + i * .135f, .284f, -.5f), new(-1.24f + i * .135f, .284f + .003f * Hash(i, 92), .32f), .128f, .024f, Deal * (.5f + .25f * Hash(i, 93)));
        // A rubber sheet under the body, hanging over the edge, and what has run down on it.
        m.Sheet(Finish.Tarp, (u, v) =>
        {
            float x = (u - .5f) * 1.5f, z = -1.08f + v * 2.16f, over = MathF.Max(0, MathF.Abs(x) - .545f), side = MathF.Sign(x), wave = MathF.Sin(z * 13 + side * 2) * .5f + MathF.Sin(z * 5.3f + 1) * .5f; return new(over > 0 ? side * (.553f + .028f * MathF.Min(1, over * 9) + over * .16f * wave) : x, .646f + (over > 0 ? -over * .9f : .004f * MathF.Sin(x * 17 + z * 6)), z);
        }, new(1.62f, 2.16f), 60, 80, Maker.Tone(0x33302b));
        // It has leaked: pools on the rubber, and threads that hang from its edge over the pail.
        for (int i = 0; i < 9; i++) { float s = i % 2 == 0 ? 1 : -1, z = -.8f + 1.7f * Hash(i, 61), r = .035f + .07f * Hash(i, 62); m.Add(Finish.Wet, Solid.Sphere(1, 24, 10), Matrix4x4.CreateScale(r * (.7f + .5f * Hash(i, 63)), .0045f, r * 1.4f) * Matrix4x4.CreateRotationY(3 * Hash(i, 64)) * Matrix4x4.CreateTranslation(s * (.40f + .08f * Hash(i, 65)), .650f, z), Ichor); }
        for (int i = 0; i < 7; i++) { float z = .52f + .22f * (Hash(i, 66) - .5f), x = .592f + .004f * i, long_ = .1f + .26f * Hash(i, 67), r = .0025f + .002f * Hash(i, 68); m.Add(Finish.Wet, Solid.Tube(Curve.Through([new(x - .012f, .640f, z), new(x + .002f, .640f - long_ * .5f, z + .002f), new(x + .004f, .635f - long_, z)]), r, sides: 7), Matrix4x4.Identity, Ichor).Add(Finish.Wet, Solid.Sphere(r * 1.9f, 10, 8), Matrix4x4.CreateScale(1, 1.5f, 1) * Matrix4x4.CreateTranslation(x + .004f, .633f - long_, z), Ichor); }
        // What drips is caught, and lies in the bucket like oil.
        Pail(m, At(.62f, .045f, .52f, .4f), .15f, .27f, Steel * .75f, Finish.Steel, .55f); Pail(m, At(-.42f, .045f, -.66f, 2), .17f, .2f, White, Finish.Enamel, .35f);
    }

    private static void Pail(Maker m, Matrix4x4 at, float r, float h, Vector3 tone, Finish finish, float full)
    {
        m.Add(finish, Solid.Turned([new(.004f, .006f), new(r * .74f, .006f), new(r * .76f, 0), new(r, h - .006f), new(r + .006f, h), new(r + .001f, h + .004f), new(r - .005f, h - .004f), new(r * .75f, .014f), new(.004f, .014f)], 40), at, tone); float w = r * (.76f + .24f * full) - .004f; m.Add(Finish.Wet, Solid.Cylinder(w, .004f, 36), Matrix4x4.CreateTranslation(0, h * full, 0) * at, Ichor);
        foreach (float s in (ReadOnlySpan<float>)[-1, 1]) m.Add(Finish.Iron, Solid.Torus(.014f, .004f, 12, 6), Matrix4x4.CreateRotationZ(1.57f) * Matrix4x4.CreateTranslation(s * (r + .006f), h - .02f, 0) * at, Iron); var arc = new List<Vector3>(); for (int i = 0; i <= 12; i++) { float a = i / 12f * MathF.PI; arc.Add(new(MathF.Cos(a) * (r + .008f), h - .02f + MathF.Sin(a) * r * .16f, MathF.Sin(a) * r * .98f)); } m.Add(Finish.Iron, Solid.Tube(Curve.Through([.. arc]), .0032f, sides: 6), at, Iron);
    }

    // ---- Things

    /// <summary>A storm lantern: a tank, a burner, a globe between two wires that are also its pipes, a hood and a ring.</summary>
    public static void Hurricane(Maker m, Matrix4x4 to, float size)
    {
        var at = Matrix4x4.CreateTranslation(0, -.17f, 0) * Matrix4x4.CreateScale(size) * to; var paint = Maker.Tone(0x1c2320);
        m.Add(Finish.Enamel, Solid.Turned([new(.002f, 0), new(.062f, 0), new(.072f, .006f), new(.076f, .016f), new(.076f, .034f), new(.071f, .046f), new(.052f, .056f), new(.03f, .062f), new(.03f, .070f), new(.002f, .070f)], 40), at, paint).Add(Finish.Brass, Solid.Turned([new(.002f, .068f), new(.026f, .068f), new(.030f, .074f), new(.030f, .086f), new(.024f, .092f), new(.02f, .104f), new(.012f, .110f), new(.002f, .110f)], 28), at, Brass);
        m.Add(Finish.Brass, Solid.Cylinder(.013f, .014f, 18), Matrix4x4.CreateTranslation(.045f, .062f, .02f) * at, Brass).Add(Finish.Iron, Solid.Turned([new(.034f, .088f), new(.047f, .088f), new(.049f, .092f), new(.047f, .096f), new(.034f, .096f)], 32, ring: true), at, Iron);
        m.Add(Finish.Enamel, Solid.Turned([new(.030f, .212f), new(.046f, .214f), new(.050f, .222f), new(.043f, .236f), new(.030f, .246f), new(.030f, .262f), new(.040f, .268f), new(.040f, .276f), new(.026f, .288f), new(.002f, .291f)], 36), at, paint * .8f);
        foreach (float s in (ReadOnlySpan<float>)[-1, 1]) { m.Add(Finish.Enamel, Solid.Tube(Curve.Through([new(s * .066f, .042f, 0), new(s * .082f, .075f, 0), new(s * .085f, .15f, 0), new(s * .080f, .222f, 0), new(s * .060f, .250f, 0), new(s * .032f, .256f, 0)]), .0075f, sides: 10), at, paint); foreach (float z in (ReadOnlySpan<float>)[-1, 1]) m.Add(Finish.Iron, Solid.Tube(Curve.Through([new(s * .083f, .105f, 0), new(s * .05f, .118f, z * .044f), new(0, .124f, z * .060f)]), .0018f, sides: 6), at, Iron).Add(Finish.Iron, Solid.Tube(Curve.Through([new(s * .083f, .185f, 0), new(s * .048f, .186f, z * .042f), new(0, .186f, z * .056f)]), .0018f, sides: 6), at, Iron); }
        var bail = new List<Vector3>(); for (int i = 0; i <= 14; i++) { float a = i / 14f * MathF.PI; bail.Add(new(MathF.Cos(a) * .084f, .215f + MathF.Sin(a) * .155f, 0)); } m.Add(Finish.Iron, Solid.Tube(Curve.Through([.. bail]), .0022f, sides: 6), at, Iron);
        m.Add(Finish.Glass, Solid.Turned([new(.036f, .096f), new(.044f, .104f), new(.055f, .130f), new(.058f, .150f), new(.054f, .175f), new(.043f, .200f), new(.037f, .212f), new(.0355f, .212f), new(.0415f, .199f), new(.0525f, .174f), new(.0565f, .150f), new(.0535f, .131f), new(.0425f, .105f), new(.0345f, .096f)], 32, ring: true), at, Vector3.One);
        m.Add(Finish.Flame, Solid.Turned([new(.001f, .108f), new(.009f, .112f), new(.0125f, .122f), new(.010f, .138f), new(.005f, .155f), new(.0008f, .170f)], 14), Matrix4x4.CreateScale(1, 1, .55f) * at, Vector3.One);
    }

    /// <summary>A jar with a ground stopper, what stands in it, and a label that somebody wrote in a hurry.</summary>
    private static void Jar(Maker m, float x, float y, float z, float r, float h, int seed)
    {
        var at = At(x, y, z, Hash(seed) * 6); m.Add(Finish.Glass, Solid.Turned([new(.002f, 0), new(r * .94f, 0), new(r, .006f), new(r, h * .78f), new(r * .8f, h * .88f), new(r * .62f, h * .9f), new(r * .62f, h * .95f), new(r * .72f, h * .97f), new(r * .72f, h), new(r * .56f, h), new(r * .56f, h * .885f), new(r * .92f, h * .77f), new(r * .93f, .012f), new(.002f, .012f)], 32), at, Vector3.One);
        m.Add(Finish.Glass, Solid.Turned([new(.002f, h * .93f), new(r * .52f, h * .93f), new(r * .55f, h * 1.01f), new(r * .36f, h * 1.03f), new(r * .4f, h * 1.08f), new(r * .2f, h * 1.12f), new(.002f, h * 1.12f)], 22), at, Vector3.One); float full = h * (.45f + .25f * Hash(seed, 2)); var spirit = Vector3.Lerp(Maker.Tone(0xa89a58), Maker.Tone(0x4a6a48), Hash(seed, 5));
        m.Add(Finish.Spirit, Solid.Turned([new(.002f, .014f), new(r * .91f, .014f), new(r * .91f, full - .002f), new(r * .88f, full), new(.002f, full)], 28), at, spirit);
        // What he has cut off. One is a finger that branches, one a star of five, one an eye.
        if (seed % 3 == 0) for (int k = 0; k < 5; k++) { float a = k * MathF.Tau / 5; m.Add(Finish.Flesh, Solid.Tube(Curve.Through([new(0, .02f, 0), new(MathF.Cos(a) * r * .3f, full * .35f, MathF.Sin(a) * r * .3f), new(MathF.Cos(a + .5f) * r * .6f, full * (.62f + .2f * Hash(seed, k)), MathF.Sin(a + .5f) * r * .6f)]), .0055f, sides: 8), at, Maker.Tone(0x5c6656)); }
        else if (seed % 3 == 1) { for (int k = 0; k < 5; k++) { float a = k * MathF.Tau / 5; m.Add(Finish.Flesh, Solid.Capsule(.009f, r * 1.1f, 10, 5), Matrix4x4.CreateRotationZ(1.57f) * Matrix4x4.CreateTranslation(r * .38f, 0, 0) * Matrix4x4.CreateRotationY(a) * Matrix4x4.CreateRotationX(.4f) * Matrix4x4.CreateTranslation(0, full * .45f, 0) * at, Maker.Tone(0x8a7444)); } }
        else m.Add(Finish.Flesh, Solid.Sphere(r * .42f, 20, 12), Matrix4x4.CreateTranslation(0, full * .42f, 0) * at, Maker.Tone(0x7a5a4a)).Add(Finish.Wet, Solid.Sphere(r * .2f, 14, 8), Matrix4x4.CreateTranslation(r * .28f, full * .46f, 0) * at, Maker.Tone(0x7a1510));
        // The label goes around the front.
        m.Sheet(Finish.Paper, (u, v) => { float a = (u - .5f) * 1.3f + 1.2f; return Vector3.Transform(new(MathF.Sin(a) * (r + .0008f), h * (.24f + .3f * v), MathF.Cos(a) * (r + .0008f)), At(x, y, z)); }, new(r * 1.3f, h * .3f), 10, 2, Leaf); for (int k = 0; k < 3; k++) { int line = k; m.Sheet(Finish.Ink, (u, v) => { float a = (u - .5f) * (1.0f - .25f * line * Hash(seed, line)) + 1.2f; return Vector3.Transform(new(MathF.Sin(a) * (r + .0014f), h * (.47f - .07f * line) + .0012f * MathF.Sin(u * 60 + seed) + v * .0016f, MathF.Cos(a) * (r + .0014f)), At(x, y, z)); }, new(r, .002f), 22, 1, Maker.Tone(0x1c1a22)); }
    }

    private static void Bottle(Maker m, float x, float y, float z, float r, float h, Vector3 tone, bool cork = true)
    {
        var at = At(x, y, z); m.Add(Finish.Dark, Solid.Turned([new(.002f, 0), new(r * .95f, 0), new(r, .008f), new(r, h * .62f), new(r * .85f, h * .72f), new(r * .36f, h * .8f), new(r * .34f, h * .95f), new(r * .44f, h * .955f), new(r * .44f, h), new(.002f, h)], 28), at, tone); if (cork) m.Add(Finish.Timber, Solid.Cylinder(r * .27f, .03f, 12), Matrix4x4.CreateTranslation(0, h + .006f, 0) * at, Maker.Tone(0xa07a50));
    }

    private static void Crate(Maker m, Vector3 at, Vector3 size, float turn, int seed)
    {
        var q = Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at); Vector3 P(float x, float y, float z) => Vector3.Transform(new(x, y, z), q); float w = size.X / 2, d = size.Z / 2, h = size.Y; int rows = Math.Max(2, (int)(h / .13f)); float row = h / rows;
        for (int i = 0; i < rows; i++) { float y = (i + .5f) * row; var tone = Deal * (.5f + .3f * Hash(seed, i)); foreach (float s in (ReadOnlySpan<float>)[-1, 1]) { m.Beam(Finish.Planks, P(s * w, y, -d), P(s * w, y, d), row - .006f, .018f, tone, MathF.PI / 2); m.Beam(Finish.Planks, P(-w, y, s * d), P(w, y, s * d), row - .006f, .018f, tone * .95f, MathF.PI / 2); } }
        foreach (float a in (ReadOnlySpan<float>)[-1, 1]) foreach (float b in (ReadOnlySpan<float>)[-1, 1]) { m.Beam(Finish.Timber, P(a * (w + .012f), 0, b * (d - .03f)), P(a * (w + .012f), h, b * (d - .03f)), .055f, .018f, Deal * .55f, MathF.PI / 2); for (int k = 0; k < rows; k++) m.Add(Finish.Iron, Solid.Cylinder(.004f, .005f, 8), Matrix4x4.CreateRotationZ(1.57f) * Matrix4x4.CreateTranslation(a * (w + .022f), (k + .5f) * row, b * (d - .03f)) * q, Iron); }
    }

    // The bench along the west wall, behind Lake: two crates and a door that belongs to no house here.
    private static void Workbench(Maker m)
    {
        Crate(m, new(-1.86f, .05f, -1.9f), new(.62f, .78f, .5f), .02f, 3); Crate(m, new(-1.88f, .05f, -.28f), new(.6f, .78f, .52f), -.03f, 7); for (int i = 0; i < 4; i++) m.Beam(Finish.Planks, new(-2.12f + i * .175f, .853f, -2.25f - .03f * Hash(i, 2)), new(-2.12f + i * .175f, .853f, .1f + .05f * Hash(i, 1)), .168f, .034f, Deal * (.55f + .22f * Hash(i, 11))); const float top = .871f;
        // Jars of what he has cut off, in the order in which he cut it. The first ones stand straight.
        Jar(m, -2.06f, top, -2.12f, .062f, .21f, 3); Jar(m, -2.05f, top, -1.93f, .062f, .21f, 4); Jar(m, -2.07f, top, -1.75f, .062f, .21f, 5); Jar(m, -1.90f, top, -2.05f, .05f, .16f, 6); Jar(m, -1.87f, top, -1.86f, .05f, .16f, 10); Jar(m, -2.05f, top, -1.54f, .075f, .26f, 9); Jar(m, -1.73f, top, -1.98f, .045f, .14f, 8);
        Bottle(m, -2.12f, top, -1.33f, .042f, .25f, Maker.Tone(0x1c0d04)); Bottle(m, -2.03f, top, -1.24f, .036f, .2f, Maker.Tone(0x0a160c)); Bottle(m, -2.13f, top, -1.15f, .042f, .25f, Maker.Tone(0x1c0d04));
        Microscope(m, At(-1.72f, top, -.42f, 1.9f)); Notes(m, top); Basin(m, At(-1.70f, top, -1.42f), .15f, .055f);
        // A shelf of books that nobody has opened since the first of them came out of the ice.
        for (int i = 0; i < 6; i++) { float w = .028f + .022f * Hash(i, 4), h = .2f + .05f * Hash(i, 5), z = -.02f - i * .047f; bool leans = i == 5; Book(m, At(-2.10f, top, z - .02f * (leans ? 1 : 0), 0, leans ? -.22f : 0), w, h, .15f, Vector3.Lerp(Hide, Blue, Hash(i, 6) > .6f ? .9f : .15f * Hash(i, 7))); }
        Pail(m, At(-1.45f, .045f, -2.55f, 1), .16f, .3f, Steel * .7f, Finish.Steel, .1f);
    }
    public static void Book(Maker m, Matrix4x4 at, float wide, float high, float deep, Vector3 tone)
    {
        m.Add(Finish.Leather, Solid.RoundedBox(new(deep, high, .004f), .0015f, 2), Matrix4x4.CreateTranslation(0, high / 2, -wide / 2) * at, tone).Add(Finish.Leather, Solid.RoundedBox(new(deep, high, .004f), .0015f, 2), Matrix4x4.CreateTranslation(0, high / 2, wide / 2) * at, tone).Add(Finish.Leather, Solid.Cylinder(wide / 2 + .002f, high, 16), Matrix4x4.CreateScale(.4f, 1, 1) * Matrix4x4.CreateTranslation(deep / 2, high / 2, 0) * at, tone).Add(Finish.Paper, Solid.Box(new(deep - .01f, high - .012f, wide - .005f)), Matrix4x4.CreateTranslation(-.002f, high / 2, 0) * at, Leaf * .8f);
        foreach (float y in (ReadOnlySpan<float>)[.2f, .38f, .62f, .8f]) m.Add(Finish.Brass, Solid.Torus(wide / 2 + .002f, .0012f, 16, 5), Matrix4x4.CreateScale(.42f, 1, 1) * Matrix4x4.CreateTranslation(deep / 2, high * y, 0) * at, Brass * .7f);
    }

    // The notebook lies open, with a drawing of five sides and a pencil on it. The last page has been torn out.
    private static void Notes(Maker m, float top)
    {
        var at = At(-1.62f, top + .004f, -.02f, -1.35f); m.Add(Finish.Leather, Solid.RoundedBox(new(.36f, .006f, .24f), .002f, 2), Matrix4x4.CreateTranslation(0, .001f, 0) * at, Hide * .8f); Vector3 Page(float x, float z, float lift) => Vector3.Transform(new(x, .006f + lift + .016f * MathF.Exp(-MathF.Abs(x) * 26) * MathF.Min(1, MathF.Abs(x) * 90) + .006f * MathF.Max(0, 1 - MathF.Abs(x) * 5.6f), z), at);
        foreach (float s in (ReadOnlySpan<float>)[-1, 1]) for (int k = 0; k < 3; k++) { int leaf = k; m.Sheet(Finish.Paper, (u, v) => Page(s * (s > 0 ? u : 1 - u) * (.171f - .002f * leaf), (.5f - v) * (.222f - .002f * leaf), .0012f * leaf), new(.17f, .22f), 24, 4, Leaf * (1.1f - .06f * (2 - leaf))); }
        void Stroke(Vector2 a, Vector2 b, float wide = .0008f) { var way = Vector2.Normalize(b - a); var side = new Vector2(-way.Y, way.X) * wide; m.Sheet(Finish.Ink, (u, v) => { var p = Vector2.Lerp(a, b, u) + side * ((v - .5f) * 2); return Page(p.X, p.Y, .0036f); }, new(.1f, .01f), 5, 1, Maker.Tone(0x1c1a22)); }
        // Left: the body with its ridges. Right: writing, and a star.
        var c = new Vector2(-.09f, -.02f); for (int k = -2; k <= 2; k++) for (int i = 0; i < 7; i++) { float a = -1.35f + i * 2.7f / 7, b = a + 2.7f / 7; Stroke(c + new Vector2(MathF.Cos(a) * .028f * k / 2, MathF.Sin(a) * .058f), c + new Vector2(MathF.Cos(b) * .028f * k / 2, MathF.Sin(b) * .058f)); } for (int k = 0; k < 5; k++) { float a = -1.57f + (k - 2) * .55f; Stroke(c + new Vector2(0, -.057f), c + new Vector2(0, -.057f) + new Vector2(MathF.Cos(a), MathF.Sin(a)) * .026f); float b = 1.57f + (k - 2) * .4f; Stroke(c + new Vector2(0, .057f), c + new Vector2(MathF.Cos(b) * .04f, .057f + MathF.Sin(b) * .034f)); }
        for (int i = 0; i < 11; i++) { float z = -.095f + i * .0125f, x = .022f; while (x < .15f - .03f * Hash(i, 9)) { float w = .006f + .014f * Hash(i, (int)(x * 900)); Stroke(new(x, z), new(x + w, z + .0015f * (Hash(i, (int)(x * 700)) - .5f)), .0006f); x += w + .004f; } } for (int k = 0; k < 5; k++) { float a = k * MathF.Tau / 5 - 1.57f, b = a + MathF.Tau * 2 / 5; Stroke(new(.088f + MathF.Cos(a) * .024f, .075f + MathF.Sin(a) * .024f), new(.088f + MathF.Cos(b) * .024f, .075f + MathF.Sin(b) * .024f), .0009f); }
        m.Add(Finish.Timber, Solid.Cylinder(.0035f, .15f, 6), Matrix4x4.CreateRotationZ(1.57f) * Matrix4x4.CreateRotationY(.7f) * Matrix4x4.CreateTranslation(.05f, .018f, .06f) * at, Maker.Tone(0xa8401c));
    }

    public static void Microscope(Maker m, Matrix4x4 at)
    {
        // A horseshoe foot, a pillar, an arm that is a bow, the tube with its two lenses, a stage and a mirror.
        m.Add(Finish.Iron, Solid.RoundedBox(new(.034f, .022f, .13f), .008f, 3), Matrix4x4.CreateTranslation(-.038f, .011f, -.01f) * at, Iron).Add(Finish.Iron, Solid.RoundedBox(new(.034f, .022f, .13f), .008f, 3), Matrix4x4.CreateTranslation(.038f, .011f, -.01f) * at, Iron).Add(Finish.Iron, Solid.RoundedBox(new(.11f, .024f, .045f), .009f, 3), Matrix4x4.CreateTranslation(0, .012f, .06f) * at, Iron).Add(Finish.Brass, Solid.Cylinder(.012f, .075f, 20), Matrix4x4.CreateTranslation(0, .06f, .055f) * at, Brass);
        m.Add(Finish.Brass, Solid.Tube(Curve.Through([new(0, .095f, .055f), new(0, .15f, .075f), new(0, .21f, .062f), new(0, .245f, .025f), new(0, .245f, 0)]), .0105f, sides: 14), at, Brass).Add(Finish.Iron, Solid.RoundedBox(new(.09f, .007f, .085f), .003f, 2), Matrix4x4.CreateTranslation(0, .105f, .005f) * at, Iron);
        m.Add(Finish.Brass, Solid.Turned([new(.002f, .128f), new(.006f, .128f), new(.009f, .14f), new(.012f, .142f), new(.012f, .165f), new(.017f, .168f), new(.017f, .262f), new(.0145f, .264f), new(.0145f, .325f), new(.018f, .327f), new(.018f, .34f), new(.009f, .343f), new(.008f, .337f), new(.002f, .337f)], 32), at, Brass);
        foreach (float s in (ReadOnlySpan<float>)[-1, 1]) m.Add(Finish.Brass, Solid.Turned([new(.002f, 0), new(.014f, 0), new(.0155f, .003f), new(.0155f, .011f), new(.014f, .014f), new(.002f, .014f)], 24, crease: 20), Matrix4x4.CreateRotationZ(s * 1.57f) * Matrix4x4.CreateTranslation(-s * .012f, .2f, .062f) * at, Brass);
        m.Add(Finish.Steel, Solid.Cylinder(.021f, .005f, 28), Matrix4x4.CreateRotationX(.7f) * Matrix4x4.CreateTranslation(0, .055f, 0) * at, Steel).Add(Finish.Glass, Solid.Box(new(.07f, .0012f, .022f)), Matrix4x4.CreateTranslation(.004f, .1095f, 0) * at, Vector3.One);
    }

    private static void Basin(Maker m, Matrix4x4 at, float r, float h) => m.Add(Finish.Enamel, Solid.Turned([new(.002f, 0), new(r * .72f, 0), new(r * .9f, h * .5f), new(r, h * .93f), new(r + .012f, h), new(r + .010f, h + .004f), new(r - .004f, h * .97f), new(r * .87f, h * .52f), new(r * .7f, .005f), new(.002f, .005f)], 44), at, White).Add(Finish.Wet, Solid.Cylinder(r * .86f, .002f, 40), Matrix4x4.CreateTranslation(0, h * .46f, 0) * at, Ichor).Add(Finish.Dark, Solid.Torus(r + .0115f, .0036f, 44, 8), Matrix4x4.CreateTranslation(0, h + .001f, 0) * at, Blue * .6f);

    // The instruments, close to whoever holds the lamp. Lake has used everything that he brought, and then what the carpenter had.
    private static void Tray(Maker m)
    {
        var q = Matrix4x4.CreateRotationY(-.28f) * Matrix4x4.CreateTranslation(1.02f, 0, -1.42f); void Put(Finish f, Solid s, Matrix4x4 at, Vector3 tone) => m.Add(f, s, at * q, tone); Vector3 P(float x, float y, float z) => Vector3.Transform(new(x, y, z), q);
        foreach (float a in (ReadOnlySpan<float>)[-1, 1]) { m.Beam(Finish.Timber, P(a * .2f, .05f, -.26f), P(a * .2f, .8f, .24f), .034f, .022f, Ash * .75f).Beam(Finish.Timber, P(a * .17f, .05f, .26f), P(a * .17f, .8f, -.24f), .034f, .022f, Ash * .7f); } foreach (float z in (ReadOnlySpan<float>)[-.24f, .24f]) m.Beam(Finish.Timber, P(-.23f, .8f, z), P(.23f, .8f, z), .035f, .035f, Ash * .75f); for (int i = 0; i < 4; i++) m.Beam(Finish.Planks, P(-.18f + i * .12f, .826f, -.33f), P(-.18f + i * .12f, .826f, .33f), .115f, .016f, Deal * (.6f + .15f * Hash(i, 31)));
        const float y = .8425f; m.Sheet(Finish.Canvas, (u, v) => { float x = (u - .5f) * .5f, z = (v - .5f) * .72f; float over = MathF.Max(0, MathF.Abs(x) - .235f); return P(x - MathF.Sign(x) * over * .6f, y + .002f * MathF.Sin(x * 40 + z * 9) + .003f * MathF.Sin(z * 23) - over * 1.6f, z); }, new(.5f, .72f), 40, 50, Rag);
        // Scalpels, a probe, forceps, a bone saw with its teeth gone, a carpenter's saw, a chisel, a mallet, a hook.
        for (int i = 0; i < 4; i++) { var at = At(-.17f + .045f * i, y + .006f, -.18f + .02f * Hash(i, 41), .1f * (Hash(i, 42) - .5f)); Put(Finish.Steel, Solid.RoundedBox(new(.009f, .004f, .1f), .0016f, 2), at, Steel); Put(Finish.Steel, Solid.Extrude(Outline.Polygon([new(0, -.0055f), new(.03f, -.006f), new(.052f, .004f), new(.03f, .0055f), new(0, .0055f)]), .0012f), Matrix4x4.CreateRotationX(-1.57f) * Matrix4x4.CreateRotationY(1.57f) * Matrix4x4.CreateTranslation(0, 0, -.05f) * at, Steel * 1.1f); }
        foreach (float s in (ReadOnlySpan<float>)[-1, 1]) Put(Finish.Steel, Solid.Tube(Curve.Through([new(0, 0, .1f), new(s * .011f, 0, .05f), new(s * .010f, 0, -.02f), new(s * .0015f, 0, -.09f)]), .0028f, sides: 6), At(.05f, y + .006f, -.14f, -.2f), Steel);
        Put(Finish.Steel, Solid.Extrude(Outline.Polygon([.. Teeth()]), .0014f), Matrix4x4.CreateRotationX(-1.57f) * At(.03f, y + .008f, .17f, .32f), Steel); Put(Finish.Timber, Solid.Capsule(.013f, .11f, 16, 5), Matrix4x4.CreateRotationZ(1.57f) * At(.21f, y + .014f, .115f, .32f), Maker.Tone(0x2c1c12));
        Put(Finish.Timber, Solid.Turned([new(.002f, 0), new(.012f, .002f), new(.015f, .03f), new(.012f, .07f), new(.015f, .1f), new(.010f, .11f), new(.002f, .11f)], 18), Matrix4x4.CreateRotationX(1.57f) * At(-.1f, y + .015f, .05f, 1.2f), Ash); Put(Finish.Steel, Solid.RoundedBox(new(.02f, .004f, .13f), .001f, 2), Matrix4x4.CreateTranslation(0, 0, -.065f) * At(-.1f, y + .015f, .05f, 1.2f), Steel * .9f);
        Put(Finish.Timber, Solid.Cylinder(.036f, .1f, 24), Matrix4x4.CreateRotationZ(1.57f) * At(-.12f, y + .037f, .25f, .5f), Ash * .8f); Put(Finish.Timber, Solid.Cylinder(.0115f, .2f, 14), Matrix4x4.CreateRotationX(1.57f) * Matrix4x4.CreateTranslation(0, 0, -.11f) * At(-.12f, y + .037f, .25f, .5f), Ash);
        Put(Finish.Steel, Solid.Tube(Curve.Through([new(0, 0, .09f), new(0, 0, -.05f), new(.012f, 0, -.082f), new(.032f, 0, -.078f), new(.036f, 0, -.055f)]), .0042f, sides: 8), At(.13f, y + .006f, -.17f, .3f), Steel * .8f);
        Basin(m, At(0, y - .001f, 0) * Matrix4x4.CreateTranslation(.14f, 0, -.02f) * q, .075f, .035f);
    }
    // Every third tooth has broken off.
    private static IEnumerable<Vector2> Teeth() { yield return new(-.2f, .02f); for (int i = 0; i < 40; i++) { float x = -.2f + i * .0085f; bool gone = Hash(i, 77) < .38f; yield return new(x, gone ? .002f : -.004f); yield return new(x + .006f, .001f + (gone ? .002f : 0)); } yield return new(.15f, .001f); yield return new(.15f, .04f); yield return new(.0f, .046f); yield return new(-.18f, .036f); }

    // A petrol drum with a door cut into it, and its pipe through a plate in the roof.
    public static void Stove(Maker m)
    {
        var at = At(1.62f, .14f, -2.25f, .75f); var rust = Maker.Tone(0x3c2a22); foreach (float x in (ReadOnlySpan<float>)[-.18f, .18f]) foreach (float z in (ReadOnlySpan<float>)[-.15f, .15f]) m.Add(Finish.Iron, Solid.Cylinder(.014f, .2f, 10), Matrix4x4.CreateTranslation(x, 0, z) * at, Iron);
        m.Add(Finish.Iron, Solid.Turned([new(.004f, .04f), new(.24f, .04f), new(.25f, .05f), new(.25f, .24f), new(.258f, .25f), new(.25f, .26f), new(.25f, .47f), new(.258f, .48f), new(.25f, .49f), new(.25f, .66f), new(.262f, .67f), new(.262f, .69f), new(.24f, .695f), new(.004f, .695f)], 48), at, rust); m.Add(Finish.Iron, Solid.Turned([new(.05f, .695f), new(.105f, .695f), new(.108f, .702f), new(.06f, .706f), new(.05f, .706f)], 32, ring: true), at, Iron);
        // The door, open by a hand, and embers behind it.
        m.Add(Finish.Flame, Solid.RoundedBox(new(.17f, .12f, .02f), .006f, 2), Matrix4x4.CreateTranslation(0, .26f, .243f) * at, new(.55f, .16f, .04f)); foreach (var (x, y, w, h) in ((float, float, float, float)[])[(0, .33f, .22f, .022f), (0, .19f, .22f, .022f), (-.1f, .26f, .022f, .15f), (.1f, .26f, .022f, .15f)]) m.Add(Finish.Iron, Solid.RoundedBox(new(w, h, .03f), .004f, 2), Matrix4x4.CreateTranslation(x, y, .25f) * at, Iron); for (int i = 0; i < 4; i++) m.Add(Finish.Iron, Solid.Cylinder(.005f, .13f, 8), Matrix4x4.CreateTranslation(-.06f + i * .04f, .26f, .262f) * at, Iron); m.Add(Finish.Iron, Solid.RoundedBox(new(.19f, .15f, .012f), .004f, 2), Matrix4x4.CreateTranslation(.095f, 0, 0) * Matrix4x4.CreateRotationY(-1.9f) * Matrix4x4.CreateTranslation(.115f, .26f, .27f) * at, Iron);
        m.Add(Finish.Iron, Solid.Tube(Curve.Through([new(1.62f, .82f, -2.4f), new(1.62f, 1.35f, -2.4f), new(1.62f, 1.75f, -2.4f), new(1.6f, 2.6f, -2.4f)]), .055f, sides: 24), Matrix4x4.Identity, rust * .8f); foreach (float y in (ReadOnlySpan<float>)[1.15f, 1.72f]) m.Add(Finish.Iron, Solid.Torus(.057f, .006f, 28, 8), Matrix4x4.CreateTranslation(1.62f, y, -2.4f), Iron);
        m.Add(Finish.Steel, Solid.RoundedBox(new(.4f, .004f, .4f), .0015f, 1), Matrix4x4.CreateRotationZ(-.47f) * Matrix4x4.CreateTranslation(1.62f, 2.035f, -2.4f), Steel * .6f);
        // A kettle that has boiled dry.
        var pot = At(1.55f, .848f, -2.17f, 2.2f); m.Add(Finish.Enamel, Solid.Turned([new(.002f, 0), new(.082f, 0), new(.09f, .012f), new(.086f, .07f), new(.06f, .112f), new(.045f, .118f), new(.045f, .124f), new(.02f, .136f), new(.008f, .138f), new(.011f, .152f), new(.002f, .156f)], 36), pot, Blue).Add(Finish.Enamel, Solid.Tube(Curve.Through([new(.078f, .045f, 0), new(.115f, .068f, 0), new(.135f, .115f, 0)]), .012f, sides: 12, width: t => 1.25f - .6f * t), pot, Blue); var grip = new List<Vector3>(); for (int i = 0; i <= 8; i++) { float a = i / 8f * MathF.PI; grip.Add(new(MathF.Cos(a) * .062f, .105f + MathF.Sin(a) * .10f, 0)); } m.Add(Finish.Iron, Solid.Tube(Curve.Through([.. grip]), .0035f, sides: 6), pot, Iron);
    }

    // What hangs in the warm air under the roof: mittens, a scarf, socks, on a line from pole to pole. It drips.
    private static void Line(Maker m)
    {
        var a = new Vector3(-.05f, 2.28f, -2.86f); var b = new Vector3(-2.2f, 1.72f, -1.45f); m.Rope(a, b, .09f, .0045f, 0x9a8a68); Vector3 On(float t) => Vector3.Lerp(a, b, t) - new Vector3(0, .09f * 4 * t * (1 - t), 0); var way = Vector3.Normalize(b - a);
        for (int i = 0; i < 2; i++) { var top = On(.42f + i * .1f); var turn = Matrix4x4.CreateRotationY(MathF.Atan2(-way.Z, way.X) + .2f * i) * Matrix4x4.CreateTranslation(top); m.Add(Finish.Fur, Mitten, turn, Maker.Tone(0x54422e)); }
        float w = .17f; m.Sheet(Finish.Fur, (u, v) => { var p = On(.66f + (u - .5f) * .09f); float drop = v * .62f; return p + new Vector3(.02f * MathF.Sin(v * 5 + u * 3), .004f - drop, .025f * MathF.Sin(u * 9 + v * 2)) + Vector3.Cross(way, Vector3.UnitY) * (.015f * MathF.Sin(u * 14)); }, new(w, .62f), 16, 24, Maker.Tone(0x6c2a24));
        // His furs, on the pole beside the door.
        m.Rope(new(1.95f, 1.74f, 2.7f), new(1.95f, 1.4f, 2.6f), .06f, .008f);
    }
    private static Mesh? _mitten;
    internal static Mesh Mitten => _mitten ??= Casts.Of("mitten", () => Solid.Sculpted(Sculpture.Sphere(1).Stretch(new(.05f, .085f, .024f)).Move(new(0, -.1f, 0)).Join(Sculpture.Capsule(new(.03f, -.1f, 0), new(.075f, -.06f, 0), .015f), .02f).Join(Sculpture.Sphere(1).Stretch(new(.04f, .04f, .024f)).Move(new(0, -.02f, 0)), .02f), 36, parts: 1).Mesh);
}
