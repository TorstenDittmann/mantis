using System.Numerics;
using Mantis.Rendering;
using MantisProject.Great;

namespace MantisProject.Hounds;

/// <summary>A frog as long as a thumb, once as it sits and once in a leap, with its legs behind it. It looks north (-Z).</summary>
internal static class Frog
{
    private static readonly Task<Mesh>?[] Shapes = new Task<Mesh>?[4];
    private static Task<Mesh> Of(int i) { lock (Shapes) return Shapes[i] ??= Backstage.Run(() => Dyed(Make(i % 2 == 1), i < 2 ? .3f : .8f)); }
    /// <summary>One colour from the nose to the toes: green or brown.</summary>
    private static Mesh Dyed(Mesh m, float own) => new([.. m.Vertices.ToArray().Select(v => v with { Color = v.Color with { Z = own } })], [.. m.Indices]) { Shading = m.Shading };
    private static Vector3 V(float x, float y, float z) => new(x, y, z);
    private static Mesh Make(bool leaps)
    {
        var clay = new Clay().Egg(0, V(0, .020f, .004f), V(.0150f, .0125f, .0235f), .006f).Egg(0, V(0, .0255f, -.0200f), V(.0140f, .0085f, .0135f), .006f);
        foreach (float s in (float[])[-1, 1])
        {
            clay.Egg(0, V(s * .0088f, .0325f, -.0195f), V(.0046f, .0046f, .0050f), .002f);
            if (leaps) clay.Rod(0, V(s * .010f, .017f, .020f), V(s * .017f, .015f, .040f), .0062f, .0048f, 1, .004f).Rod(0, V(s * .017f, .015f, .040f), V(s * .011f, .014f, .064f), .0044f, .0024f, 1, .002f).Rod(0, V(s * .011f, .014f, .064f), V(s * .016f, .012f, .086f), .0022f, .0016f, 1, .001f).Rod(0, V(s * .011f, .016f, -.010f), V(s * .017f, .009f, .010f), .0036f, .0020f, 1, .002f);
            else clay.Rod(0, V(s * .012f, .015f, .018f), V(s * .023f, .013f, -.002f), .0066f, .0050f, 1, .003f).Rod(0, V(s * .023f, .013f, -.002f), V(s * .021f, .005f, .024f), .0044f, .0024f, 1, .002f).Rod(0, V(s * .021f, .004f, .024f), V(s * .028f, .0022f, .001f), .0022f, .0018f, 1.4f, .001f).Rod(0, V(s * .011f, .017f, -.012f), V(s * .018f, .009f, -.012f), .0036f, .0026f, 1, .002f).Rod(0, V(s * .018f, .009f, -.012f), V(s * .015f, .0022f, -.021f), .0025f, .0018f, 1, .001f);
        }
        // It is as long as a thumb, and nobody comes closer than a knee is high.
        var c = new Craft { Detail = .62f }; c.Carve(clay, .0021f, (p, n) => (Stuff.Frog, .5f + .6f * n.Y + .1f, 1));
        foreach (float s in (float[])[-1, 1])
        {
            c.Place = Matrix4x4.CreateTranslation(s * .0118f, .0332f, -.0210f); c.Carve(new Clay().Egg(0, default, V(.0026f, .0028f, .0030f), .001f), .0009f, (_, _) => (Stuff.Black, 1, 1)); c.Place = Matrix4x4.Identity;
            // Four toes before and five behind, as fine as grass.
            for (int t = 0; t < 4; t++) { float a = (t - 1.5f) * .5f; if (!leaps) c.Stalk(Stuff.Frog, V(s * .015f, .0022f, -.021f), V(s * .015f + .0085f * MathF.Sin(a + s * .3f), .0012f, -.021f - .0085f * MathF.Cos(a)), .0010f, .0007f, 4); var foot = leaps ? V(s * .016f, .012f, .086f) : V(s * .028f, .0022f, .001f); float far = leaps ? .017f : .015f; c.Stalk(Stuff.Frog, foot, foot + V(far * MathF.Sin(a * .8f + s * .35f), -.001f, (leaps ? 1 : -1) * far * MathF.Cos(a * .8f)), .0011f, .0007f, 4); }
        }
        return c.Done();
    }
    /// <param name="kind">0 sits and 1 leaps, both green. 2 and 3 are brown.</param>
    public static void Add(Scene scene, int kind, List<Instance> all)
    {
        if (all.Count == 0) return; Of(kind ^ 1); var made = Of(kind); if (Show.Stage != null || made.IsFaulted) made.GetAwaiter().GetResult(); if (made.IsCompleted) scene.Batches.Add(new(made.Result, [.. all]) { Id = "frog" + kind, Passes = RenderPass.Color });
    }
    public static void Shows() => Show.Add("frog", c => { Add(c.Scene, 0, [new(Matrix4x4.CreateRotationY(-.7f), Vector4.One)]); Add(c.Scene, 2, [new(Matrix4x4.CreateRotationY(1.9f) * Matrix4x4.CreateTranslation(.10f, 0, .02f), Vector4.One)]); Add(c.Scene, 1, [new(Matrix4x4.CreateRotationX(.35f) * Matrix4x4.CreateRotationY(-1.1f) * Matrix4x4.CreateTranslation(-.12f, .05f, 0), Vector4.One)]); });
}
