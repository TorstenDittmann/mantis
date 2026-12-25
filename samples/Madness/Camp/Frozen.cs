using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Old ice that something stands in. One sees into it for as far as the lamp reaches: cracks, veils of air, and behind them a shape.</summary>
internal static class Frozen
{
    private static Mesh? _wall, _whole; private static readonly Mesh?[] Lumps = new Mesh?[4];
    private static ShaderMaterial Look() => Stock.Of("c03").Surface("camp_ice").CreateMaterial(new PbrMaterial(new(1, 1, 1, .5f), 0, .1f), new MaterialState { Blend = MaterialBlend.Mix, Cull = MaterialCull.Back });
    private static Mesh Of(Sculpture shape, int cells) { var mesh = Solid.Sculpted(shape, cells, parts: 1).Mesh; return new(mesh.Vertices, mesh.Indices) { Shading = Look() }; }
    /// <summary>The ice that fills the cleft: whole, or open around the place where they work.</summary>
    public static void Wall(Scene scene, Vector3 at, bool open) { var ice = Sculpture.Box(new(.8f, 4.4f, 7), .1f); var mesh = !open ? _whole ??= Of(ice.Rough(.16f, .7f, 4, 12), 110) : _wall ??= Of(ice.Carve(Sculpture.Box(new(.9f, 1.5f, 1.5f), .12f).Move(new(-.30f, 0, 0)), .1f).Rough(.16f, .7f, 4, 12), 110); scene.Batches.Add(new(mesh, [new(Matrix4x4.CreateTranslation(at + new Vector3(.45f, 0, 0)), Vector4.One)]) { Id = "ice-wall", Passes = RenderPass.Transparent }); }
    /// <summary>One piece of it that is still to be struck off, as thick as it still is.</summary>
    public static void Lump(Scene scene, Vector3 at, Vector3 out_, Vector2 size, int left, int id)
    {
        var mesh = Lumps[id % 4] ??= Of(Sculpture.Box(new(1.08f, 1.08f, 1), .16f).Rough(.22f, .55f, 3, (uint)(30 + id % 4)), 30); float thick = .06f + left * .07f; scene.Batches.Add(new(mesh, [new(Matrix4x4.CreateScale(size.X, size.Y, thick) * Matrix4x4.CreateWorld(at + out_ * (thick * .3f), -out_, Vector3.UnitY), new(1, 1, 1, .4f + .2f * left))]) { Id = "ice-lump", Passes = RenderPass.Transparent });
    }
}
