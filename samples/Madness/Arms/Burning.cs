using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>What flies and burns in a fight: the red star of the flare pistol and its light over the whole storm, flares on the ground, and thrown blocks of ice.</summary>
internal sealed class Burning
{
    private static readonly Mesh Core = Round(new PbrMaterial(Vector4.One, 0, .8f, Emissive: new(60, 13, 7)));
    private static readonly Mesh Ice = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, 0, .25f) };
    private static readonly Vector3 Red = new(1, .085f, .035f);

    public void Draw(Scene scene, World world, in Sight sight)
    {
        float s = sight.Seconds;
        foreach (var it in world.Fray.Missiles)
        {
            var at = Vector3.Lerp(it.Before, it.At, sight.Blend); float beat = .86f + .09f * MathF.Sin(s * 31) + .08f * MathF.Sin(s * 47.3f + it.Age * .01f) * MathF.Sin(s * 11.1f);
            void Put(Mesh mesh, Vector3 half, Vector4 color, float turn = 0) => scene.Batches.Add(new(mesh, [new(Matrix4x4.CreateScale(half * 2) * Matrix4x4.CreateFromYawPitchRoll(turn, turn * .7f, turn * .3f) * Matrix4x4.CreateTranslation(at), color)]) { Id = "arms-" + it.Kind, Passes = mesh == Core ? RenderPass.Color : RenderPass.Color | RenderPass.Shadow });
            switch (it.Kind)
            {
                case "star" when it.Lies:
                    // The light comes from one point, so every shadow points away from it and turns while it drifts.
                    float how = world.Fray.Lit * beat; Put(Core, new(.16f + .10f * how), Vector4.One);
                    sight.Lights.Add(LocalLight.Point(at, Red * (520 * how), 120) with { Shadows = true, Scatter = 2.6f, Specular = .6f }); break;
                case "star": Put(Core, new(.07f), Vector4.One); sight.Lights.Add(LocalLight.Point(at, Red * (30 * beat), 22)); break;
                case "flare":
                    float left = MathF.Min(1, it.Left / 120f); Put(Core, new(.035f), Vector4.One); sight.Lights.Add(LocalLight.Point(at + new Vector3(0, .12f, 0), Red * (26 * beat * left), 18) with { Shadows = it.Lies }); break;
                case "block": Put(Ice, new(.13f, .10f, .16f), new(.62f, .78f, .86f, 1), (it.Age + sight.Blend) * .16f); break;
            }
        }
    }
    /// <summary>A ball half a metre in radius, so that it scales like the cube.</summary>
    private static Mesh Round(PbrMaterial material)
    {
        const int Up = 10, Around = 16; var v = new List<Vertex>(); var i = new List<uint>();
        for (int y = 0; y <= Up; y++) for (int x = 0; x <= Around; x++) { float a = MathF.PI * y / Up, b = MathF.Tau * x / Around; var n = new Vector3(MathF.Sin(a) * MathF.Cos(b), MathF.Cos(a), MathF.Sin(a) * MathF.Sin(b)); v.Add(new(n * .5f, n, Vector4.One, default)); }
        for (uint y = 0; y < Up; y++) for (uint x = 0; x < Around; x++) { uint a = y * (Around + 1) + x, b = a + Around + 1; i.AddRange([a, a + 1, b, a + 1, b + 1, b]); }
        return new([.. v], [.. i]) { Material = material };
    }
}
