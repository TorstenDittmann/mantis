using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Sparks of the sun on the sea of chapter 1. Only what lies toward the sun flashes, and it flashes for a moment.</summary>
internal static class Glitter
{
    private static ShaderMaterial? s_look;
    private static readonly Mesh Sheet = new([new(new(-430, 0, -430), Vector3.UnitY, Vector4.One, default), new(new(430, 0, -430), Vector3.UnitY, Vector4.One, default), new(new(430, 0, 430), Vector3.UnitY, Vector4.One, default), new(new(-430, 0, 430), Vector3.UnitY, Vector4.One, default)], [0, 2, 1, 0, 3, 2]);

    public static void Draw(Scene scene, World world, in Sight sight)
    {
        if (sight.Eye.Y < .4f || sight.Eye.Y > 30 || world.Level.Places.OfType<Sea>().FirstOrDefault() is not { } sea) return;
        s_look ??= Stock.Core.Surface("sky_glitter").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Premultiplied, Cull = MaterialCull.None, DepthWrite = false, Fog = false, Order = 2 });
        float blend = sight.Blend; Vector4 Boat(int i) { if (i >= sea.Boats.Count) return new(9999, 9999, 1, 0); var (at, turn) = sea.Boats[i].Place(blend); var way = Vector3.Transform(Vector3.UnitZ, turn); float long_ = MathF.Max(.01f, MathF.Sqrt(way.X * way.X + way.Z * way.Z)); return new(at.X, at.Z, way.X / long_, way.Z / long_); }
        scene.Batches.Add(new(new Mesh(Sheet.Vertices, Sheet.Indices) { Shading = s_look.With("boata", Boat(0)).With("boatb", Boat(1)) }, [new(Matrix4x4.CreateTranslation(MathF.Round(sight.Eye.X), .08f, MathF.Round(sight.Eye.Z)), Vector4.One)]) { Passes = RenderPass.Transparent, Id = "glitter" });
    }
}
