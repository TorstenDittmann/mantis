using System.Numerics;
using Mantis.Rendering;

namespace MantisProject.Blade;

/// <summary>Everything that arms, blade, bow and charms are made of, made behind the loading bar. Whoever adds a grip or a mesh that is made once adds it here.</summary>
internal static class Ready
{
    /// <summary>A few things in each step.</summary>
    public static IEnumerable<int> Make()
    {
        _ = Kit.Katana; _ = Kit.Scabbard; _ = Kit.Arm; yield return 0;
        for (int i = Kit.Least; i <= Kit.Most; i++) { Kit.Sunk(i / 50f); Kit.Gash(i / 50f); }
        yield return 1; Arms.Grips(); BowShape.Make(); Haul.Make(); Hook.Make(); yield return 2; RopeShape.Make(); yield return 2; PondBed.Make(); yield return 2; RankShape.Make(); WheelShape.Make(); yield return 2; Relics.Make(); yield return 2; _ = Tufts.Meshes.Count(); _ = Stems.Meshes.Count(); BellRope.Make(); yield return 2; _ = Stems.All.Length; yield return 2;
        foreach (string name in Tale.Written.Names) { CharmShape.Both(name); yield return 3; }
    }

    /// <summary>All of it in one picture, too small to be seen, so that the graphics card has it as well.</summary>
    public static void Show(Scene scene, Vector3 eye)
    {
        var at = Matrix4x4.CreateScale(.0001f) * Matrix4x4.CreateTranslation(eye - Vector3.UnitY * 3); void Add(Mesh mesh, RenderPass passes = RenderPass.Both) => scene.Batches.Add(new(mesh, [new(at, Vector4.Zero)]) { FirstPerson = true, Layers = 1 | Limbs.Layer, Passes = passes });
        for (int i = Kit.Least; i <= Kit.Most; i++) { Add(Kit.Sunk(i / 50f).First(k => k.Name == "steel").Mesh); Add(Kit.Gash(i / 50f), RenderPass.Color); }
        foreach (var mesh in Paint.Meshes) Add(mesh, RenderPass.Color); foreach (var mesh in Lands.Meshes) Add(mesh, RenderPass.Color); foreach (var mesh in Raised.Meshes) Add(mesh, RenderPass.Color); foreach (var (_, mesh) in Kit.Scabbard) Add(mesh); foreach (var mesh in Haul.Meshes) Add(mesh); foreach (var mesh in Great.Binding.Meshes) Add(mesh, RenderPass.Color); foreach (var mesh in Hook.Meshes) Add(mesh); foreach (var mesh in RopeShape.Meshes) Add(mesh); foreach (var mesh in SwimShape.Meshes) Add(mesh); foreach (var mesh in PondBed.Meshes) Add(mesh); foreach (var mesh in RankShape.Meshes) Add(mesh); foreach (var mesh in Relics.Few) Add(mesh); Add(Fireflies.One, RenderPass.Color); foreach (var mesh in Tufts.Meshes) Add(mesh, RenderPass.Color); foreach (var mesh in Stems.Meshes) Add(mesh);
        foreach (string name in Tale.Written.Names) { var (paper, fire) = CharmShape.Both(name); Add(paper); Add(fire, RenderPass.Transparent); }
    }

    /// <summary>The ink around whoever is hit, on a body that bends and on one that does not, and the sword that sticks in somebody. They stand out in the world, where every kind of light needs a program of its own, so each look behind the loading bar has them, a tenth of a millimetre high.</summary>
    public static void Ink(Scene scene, Vector3 ahead)
    {
        var at = Matrix4x4.CreateScale(.0001f) * Matrix4x4.CreateTranslation(ahead); int first = scene.Batches.Count; (_bent ??= Kit.Arm.CreatePose(SkinningMode.Gpu)).AddTo(scene, at, Vector4.Zero);
        int last = scene.Batches.Count; for (int i = first; i < last; i++)
        {
            // And whoever comes out of the scroll, in the world and close to the eye.
            var b = scene.Batches[i]; scene.Batches[i] = b with { Mesh = Paint.Inked(b.Mesh), Passes = RenderPass.Color }; var living = b with { Mesh = Great.LetOut.Inked(b.Mesh) }; scene.Batches.Add(living); scene.Batches.Add(living with { FirstPerson = true, Layers = 1 | Limbs.Layer, Passes = RenderPass.Color });
        }
        scene.Batches.Add(new(Paint.Inked(Kit.Katana[0].Mesh), [new(at, Vector4.Zero)]) { Passes = RenderPass.Color });
        foreach (var (_, mesh) in Kit.Katana) scene.Batches.Add(new(mesh, [new(at, Vector4.Zero)]) { Layers = 1 | Limbs.Layer });
    }
    private static SkinPose? _bent;
}
