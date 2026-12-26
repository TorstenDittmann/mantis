using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Yokai;

namespace MantisProject.Blade;

/// <summary>
/// The bed of the mill pond, for the eyes of somebody who is down there: long weed that goes with the water, stones with a skin of green, and leaves of many autumns. From above nobody sees it, so it is not drawn then.
/// </summary>
internal static class PondBed
{
    private static float Dice(int i, int k) => (SeededNoise.Hash(i, 1207, k) & 0xffff) / 65535f;
    private static readonly Lazy<(Mesh[] Weed, Mesh Stone, Mesh Leaf)> Made = new(() => ([Tuft(1), Tuft(2), Tuft(3)], Stone(), Leaf()));
    public static void Make() => _ = Made.Value;
    public static IEnumerable<Mesh> Meshes => [.. Made.Value.Weed, Made.Value.Stone, Made.Value.Leaf];

    /// <summary>Ribbons one metre long from one root. Each is folded along its middle and turns on its way up, so that light runs along it.</summary>
    private static Mesh Tuft(int seed)
    {
        const int Blades = 19, Steps = 11; var v = new List<Vertex>(); var f = new List<uint>();
        for (int b = 0; b < Blades; b++)
        {
            float R(int k) => Dice(seed * 100 + b, k); float a = MathF.Tau * (b + R(1)) / Blades, high = .45f + .55f * R(2), wide = .0045f + .0085f * R(3) * R(3), lean = .06f + .42f * R(4) * R(4), turn = 2.2f * (R(5) - .5f), wave = MathF.Tau * R(6); var root = new Vector3(MathF.Sin(a), 0, MathF.Cos(a)) * (.03f + .10f * R(7)); var out_ = new Vector3(MathF.Sin(a), 0, MathF.Cos(a)); uint first = (uint)v.Count;
            var green = R(8) > .86f ? new Vector3(.105f, .070f, .030f) : Vector3.Lerp(new(.026f, .058f, .016f), new(.066f, .078f, .022f), R(8));
            for (int i = 0; i <= Steps; i++)
            {
                float t = i / (float)Steps; var mid = root + out_ * (lean * t * t + (.020f + .035f * R(9)) * MathF.Sin(wave + 6.5f * t) * MathF.Min(1, 3 * t)) + new Vector3(0, high * t, 0); float w = wide * MathF.Min(1, .55f + 2 * t) * MathF.Sqrt(MathF.Max(0, 1.02f - t)), at = a + turn * t; var side = new Vector3(MathF.Cos(at), 0, -MathF.Sin(at)); var face = Vector3.Normalize(new Vector3(MathF.Sin(at), .25f, MathF.Cos(at)));
                var tint = new Vector4(green * (.30f + .95f * t), 1); v.Add(new(mid - side * w, Vector3.Normalize(face - side * .5f), tint, new(0, t))); v.Add(new(mid - face * (w * .35f), face, tint * new Vector4(.7f, .7f, .7f, 1), new(.5f, t))); v.Add(new(mid + side * w, Vector3.Normalize(face + side * .5f), tint, new(1, t)));
            }
            for (uint i = 0; i < Steps; i++) for (uint s = 0; s < 2; s++) { uint p = first + i * 3 + s, q = p + 3; f.AddRange([p, p + 1, q, p + 1, q + 1, q, p, q, p + 1, p + 1, q, q + 1]); }
        }
        return new([.. v], [.. f]) { Material = new PbrMaterial(Vector4.One, 0, .72f) };
    }
    private static Mesh Stone()
    {
        const int Around = 18, Rows = 10; var v = new List<Vertex>(); var f = new List<uint>();
        Vector3 P(float a, float b) { var d = new Vector3(MathF.Sin(a) * MathF.Sin(b), MathF.Cos(b), MathF.Cos(a) * MathF.Sin(b)); float r = 1 + .30f * (SeededNoise.Value(new Vector2(d.X * 1.6f + d.Y, d.Z * 1.6f), 31) - .5f) + .10f * (SeededNoise.Value(new Vector2(d.X * 5 + d.Y * 3, d.Z * 5), 32) - .5f); return d * r * new Vector3(1, .58f, .82f); }
        for (int j = 0; j <= Rows; j++) for (int i = 0; i <= Around; i++)
        {
            float a = i * MathF.Tau / Around, b = MathF.PI * (.02f + .96f * j / Rows); var p = P(a, b); var n = Vector3.Normalize(Vector3.Cross(P(a, b + .05f) - p, P(a + .05f, b) - p)); if (Vector3.Dot(n, p) < 0) n = -n;
            v.Add(new(p, n, new(Vector3.Lerp(new(.085f, .080f, .066f), new(.050f, .072f, .024f), Math.Clamp(.2f + n.Y + .5f * (SeededNoise.Value(new Vector2(p.X * 4, p.Z * 4), 33) - .5f), 0, 1)), 1), new(p.X, p.Z)));
        }
        for (uint j = 0; j < Rows; j++) for (uint i = 0; i < Around; i++) { uint a = j * (Around + 1) + i, b = a + Around + 1; f.AddRange([a, b, a + 1, a + 1, b, b + 1]); }
        return new([.. v], [.. f]) { Material = new PbrMaterial(Vector4.One, 0, .85f) };
    }
    private static Mesh Leaf()
    {
        var v = new List<Vertex>(); var f = new List<uint>(); const int Tips = 5;
        v.Add(new(new(0, .10f, 0), Vector3.UnitY, Vector4.One, default)); for (int i = 0; i < Tips * 2; i++) { float a = MathF.PI * (-.72f + 1.44f * i / (Tips * 2 - 1)), r = i % 2 == 0 ? 1 - .10f * MathF.Abs(i - 4.5f) : .42f; v.Add(new(new(MathF.Sin(a) * r, .12f * r * MathF.Sin(i * 1.7f), MathF.Cos(a) * r), Vector3.UnitY, new(.8f, .8f, .8f, 1), default)); }
        for (uint i = 1; i < Tips * 2; i++) f.AddRange([0, i, i + 1, 0, i + 1, i]); return new([.. v], [.. f]) { Material = new PbrMaterial(new(.17f, .062f, .022f, 1), 0, .8f) };
    }

    private static readonly Lazy<(Vector3 At, float Turn, float Size, int Kind)[]> Weed = new(() => [.. Enumerable.Range(0, 520).Select(i => { float a = Dice(i, 1) * MathF.Tau, r = 7.6f * MathF.Sqrt(Dice(i, 2)); var at = Ground.On(MillPond.Middle + new Vector3(MathF.Sin(a) * r, 0, MathF.Cos(a) * r)); return (at, Dice(i, 3) * MathF.Tau, Dice(i, 4), i % 3); })
        // It stands in beds with ways between them, and nowhere where the water would leave it dry.
        .Where(o => SeededNoise.Value(new Vector2(o.at.X / 1.9f, o.at.Z / 1.9f), 1208) > .52f && MillPond.Level - o.at.Y > .45f).Select(o => (o.at, o.Item2, MathF.Min(MillPond.Level - o.at.Y - .10f, .40f + .75f * o.Item3) , o.Item4))]);
    private static readonly Lazy<Instance[]> Stones = new(() => [.. Enumerable.Range(0, 130).Select(i => { float a = Dice(i, 5) * MathF.Tau, r = 8.2f * MathF.Sqrt(Dice(i, 6)), s = .04f + .22f * MathF.Pow(Dice(i, 7), 4); return new Instance(Matrix4x4.CreateScale(s) * Matrix4x4.CreateFromYawPitchRoll(Dice(i, 8) * MathF.Tau, .3f * Dice(i, 9), .3f * Dice(i, 10)) * Matrix4x4.CreateTranslation(Ground.On(MillPond.Middle + new Vector3(MathF.Sin(a) * r, 0, MathF.Cos(a) * r), s * .12f)), Vector4.One); })]);
    private static readonly Lazy<Instance[]> Leaves = new(() => [.. Enumerable.Range(0, 1500).Select(i => { float a = Dice(i, 11) * MathF.Tau, r = 8.4f * MathF.Sqrt(Dice(i, 12)), s = .026f + .026f * Dice(i, 13), old = Dice(i, 14); return new Instance(Matrix4x4.CreateScale(s) * Matrix4x4.CreateFromYawPitchRoll(Dice(i, 15) * MathF.Tau, .5f * (Dice(i, 16) - .5f), .5f * (Dice(i, 17) - .5f)) * Matrix4x4.CreateTranslation(Ground.On(MillPond.Middle + new Vector3(MathF.Sin(a) * r, 0, MathF.Cos(a) * r), .006f)), new Vector4(Vector3.Lerp(new(1.5f, 1.2f, .9f), new(.35f, .45f, .55f), old), 1)); })]);

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        var (weed, stone, leaf) = Made.Value; float time = canvas.Time; var h = w.Hunter; var body = canvas.Eye;
        for (int k = 0; k < 3; k++)
        {
            int kind = k; canvas.Scene.Batches.Add(new(weed[k], [.. Weed.Value.Where(o => o.Kind == kind).Select(o =>
            {
                // It goes with the slow water of the pond, and out of the way of whoever swims through it.
                float s = MathF.Sin(time * .62f + o.At.X * .8f + o.At.Z * .5f), c = MathF.Cos(time * .47f + o.At.Z * .9f); var lean = new Vector2(.16f * s + .05f * MathF.Sin(time * 1.5f + 7 * o.Turn), .13f * c); var d = new Vector2(o.At.X - body.X, o.At.Z - body.Z); float near = d.Length(); if (near < 1.1f && near > .01f) lean += d / near * (.75f * (1 - near / 1.1f));
                var bent = Matrix4x4.Identity; bent.M21 = lean.X; bent.M23 = lean.Y; float slim = MathF.Min(1, .45f + o.Size * .5f) * Math.Clamp(near / 1.3f, .40f, 1); return new Instance(Matrix4x4.CreateScale(slim, o.Size, slim) * Matrix4x4.CreateRotationY(o.Turn) * bent * Matrix4x4.CreateTranslation(o.At), Vector4.One);
            })]) { Id = "pond-weed-" + k, Passes = RenderPass.Color });
        }
        canvas.Scene.Batches.Add(new(stone, Stones.Value) { Id = "pond-stones", Passes = RenderPass.Color }); canvas.Scene.Batches.Add(new(leaf, Leaves.Value) { Id = "pond-old-leaves", Passes = RenderPass.Color });
    }
}
