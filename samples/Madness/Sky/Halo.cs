using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>A lamp that one still makes out through a storm when everything around it is gone: the way back.</summary>
internal static class Halo
{
    private static ShaderMaterial? s_look;
    private static readonly Mesh Quad = new([new(new(-1, -1, 0), Vector3.UnitZ, Vector4.One, new(-1, -1)), new(new(1, -1, 0), Vector3.UnitZ, Vector4.One, new(1, -1)), new(new(1, 1, 0), Vector3.UnitZ, Vector4.One, new(1, 1)), new(new(-1, 1, 0), Vector3.UnitZ, Vector4.One, new(-1, 1))], [0, 1, 2, 0, 2, 3]);

    /// <param name="wide">Radius in metres of what shines around it.</param>
    /// <param name="reach">At this distance a third of it is left.</param>
    public static void Draw(Scene scene, World world, in Sight sight, Vector3 at, Vector3 colour, float strong, float wide = 3.2f, float reach = 26)
    {
        var to = sight.Eye - at; float far = to.Length(), hides = Math.Clamp(MathF.Max(world.Air.Snow - .3f, world.Air.Mist - .25f) / .3f, 0, 1) * (1 - world.Air.Deep) * (1 - (world.Level.Room(sight.Eye)?.Shelter ?? 0));
        // From close by the lamp itself does this. Farther out it takes over.
        float left = strong * hides * MathF.Exp(-far / reach) * Math.Clamp((far - 6) / 8, 0, 1); if (left < .01f) return; to /= far;
        s_look ??= Stock.Core.Surface("sky_halo").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Premultiplied, Cull = MaterialCull.None, DepthWrite = false, Fog = false, Order = 3 });
        var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, to)) * wide; var up = Vector3.Normalize(Vector3.Cross(to, side)) * wide; at += to * MathF.Min(4, far * .3f);
        scene.Batches.Add(new(new Mesh(Quad.Vertices, Quad.Indices) { Shading = s_look }, [new(new(side.X, side.Y, side.Z, 0, up.X, up.Y, up.Z, 0, to.X, to.Y, to.Z, 0, at.X, at.Y, at.Z, 1), new(colour, left))]) { Passes = RenderPass.Transparent, Id = "halo" });
    }
}
