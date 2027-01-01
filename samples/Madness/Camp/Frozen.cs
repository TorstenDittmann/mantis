using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Old ice that something stands in. One sees into it for as far as the lamp reaches: cracks, veils of air, and behind them a shape.</summary>
internal static class Frozen
{
    private static Mesh? _wall, _whole; private static readonly Mesh?[] Lumps = new Mesh?[4];
    private static ShaderMaterial Look() => Stock.Of("c03").Surface("camp_ice").CreateMaterial(new PbrMaterial(new(1, 1, 1, .5f), 0, .1f), new MaterialState { Blend = MaterialBlend.Mix, Cull = MaterialCull.Back });
    private static Mesh Of(string name, Func<Sculpture> shape, int cells) { var mesh = Casts.Of("ice-" + name, () => Solid.Sculpted(shape(), cells, parts: 1).Mesh); return new Mesh(mesh.Vertices, mesh.Indices) { Shading = Look() }.Drawn(); }
    /// <summary>The ice that fills the cleft: whole, or open around the place where they work.</summary>
    private static readonly Sculpture Ice = Sculpture.Box(new(.8f, 4.4f, 7), .1f); private static Mesh Whole => _whole ??= Of("whole", () => Ice.Rough(.16f, .7f, 4, 12), 110); private static Mesh Open => _wall ??= Of("open", () => Ice.Carve(Sculpture.Box(new(.9f, 1.5f, 1.5f), .12f).Move(new(-.30f, 0, 0)), .1f).Rough(.16f, .7f, 4, 12), 110);
    private static Mesh Piece(int kind) => Lumps[kind] ??= Of($"piece-{kind}", () => Sculpture.Box(new(1.08f, 1.08f, 1), .16f).Rough(.22f, .55f, 3, (uint)(30 + kind)), 30);
    /// <summary>Have all of them ready.</summary>
    public static void Shapes() { _ = Whole; _ = Open; for (int k = 0; k < 4; k++) _ = Piece(k); }
    public static void Wall(Scene scene, Vector3 at, bool open) { scene.Batches.Add(new(open ? Open : Whole, [new(Matrix4x4.CreateTranslation(at + new Vector3(.45f, 0, 0)), Vector4.One)]) { Id = "ice-wall", Passes = RenderPass.Transparent }); }
    /// <summary>One piece of it that is still to be struck off, as thick as it still is.</summary>
    public static void Lump(Scene scene, Vector3 at, Vector3 out_, Vector2 size, int left, int id)
    {
        // Keep the extra six centimetres behind the face the pick strikes.
        float depth = left * .07f, thick = .06f + depth;
        var centre = at + out_ * (depth - thick * .5f);
        var pose = Matrix4x4.CreateScale(size.X, size.Y, thick) * Matrix4x4.CreateWorld(centre, -out_, Vector3.UnitY);
        scene.Batches.Add(new(Piece(id % 4), [new(pose, new(1, 1, 1, .4f + .2f * left))]) { Id = "ice-lump", Passes = RenderPass.Transparent });
    }
}
