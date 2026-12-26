using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// What a pilot can see at all. The board, the roof and the floor hide more than half of the picture, and the land with the most triangles lies right
/// below the plane. Whatever is behind them is not drawn. It still casts its shadow.
/// </summary>
internal static class Outlook
{
    // The panes in the frame of the plane, each around its edge.
    private static readonly Vector3[][] Panes = [.. from s in new[] { -1f, 1f } from p in new[] { (Airframe.A0, Airframe.B0, Airframe.B1, Airframe.A1), (Airframe.B0, Airframe.C0, Airframe.C1, Airframe.B1), (Airframe.C0, Airframe.D0, Airframe.D1, Airframe.C1) } select new[] { p.Item1, p.Item2, p.Item3, p.Item4 }.Select(v => v with { X = v.X * s }).ToArray()];

    /// <summary>Take out of a picture what no pane shows from this eye.</summary>
    /// <param name="plane">Where the plane is.</param>
    public static void Cut(Scene scene, World world, in Matrix4x4 plane, in Sight sight)
    {
        Matrix4x4.Invert(plane, out var back); var eye = Vector3.Transform(sight.Eye, back); var way = Vector3.TransformNormal(sight.Forward, back);
        // Whoever looks back into the cabin sees through its small windows and the door too, and somebody outside sees everything.
        if (way.Z > -.75f || MathF.Abs(eye.X) > .9f || eye.Y is < .3f or > .98f || eye.Z is < -4.8f or > -3.2f) return;
        Span<Vector3> edges = stackalloc Vector3[Panes.Length * 4]; for (int p = 0; p < Panes.Length; p++)
        {
            var pane = Panes[p]; var middle = (pane[0] + pane[1] + pane[2] + pane[3]) / 4 - eye;
            for (int k = 0; k < 4; k++) { var side = Vector3.Normalize(Vector3.Cross(pane[k] - eye, pane[(k + 1) % 4] - eye)); edges[p * 4 + k] = Vector3.Dot(side, middle) < 0 ? -side : side; }
        }
        // Whoever is behind the plane or beside it.
        var view = scene.ViewProjection;
        var batches = scene.Batches; string[] away = [.. world.Beings.Where(b => !Geometry.Visible(b.Feet - new Vector3(25), b.Feet + new Vector3(25), view)).Select(b => b.Id)]; int kept = 0; for (int i = 0; i < batches.Count; i++)
        {
            var batch = batches[i]; if ((batch.Passes & RenderPass.Color) != 0 && (batch.Bounds is { } box && !Shows(box, back, eye, edges) || batch.Id is { } id && Array.Exists(away, a => id.StartsWith(a, StringComparison.Ordinal))))
            {
                var rest = batch.Passes & ~RenderPass.Color; if (rest == RenderPass.None) continue; batch = batch with { Passes = rest };
            }
            batches[kept++] = batch;
        }
        batches.RemoveRange(kept, batches.Count - kept);
    }

    /// <summary>The fur, the hems and the seams of the sleeves lie in the shadow of the sleeves themselves, and nobody finds their own.</summary>
    public static void Sleeves(Scene scene)
    {
        var batches = scene.Batches; for (int i = 0; i < batches.Count; i++) if (batches[i].Id is "arm-fur" or "arm-hems" or "arm-thread") batches[i] = batches[i] with { Passes = batches[i].Passes & ~RenderPass.Shadow };
    }

    /// <summary>What was drawn since a moment lies inside this box. If that is not in the picture, only its shadow is left.</summary>
    public static void Hide(Scene scene, int since, Vector3 low, Vector3 high)
    {
        if (Swatches.Whole || Geometry.Visible(low, high, scene.ViewProjection)) return; var batches = scene.Batches;
        for (int i = batches.Count - 1; i >= since; i--) { var rest = batches[i].Passes & RenderPass.Shadow; if (rest == RenderPass.None) batches.RemoveAt(i); else batches[i] = batches[i] with { Passes = rest }; }
    }

    private static bool Shows(in BatchBounds box, in Matrix4x4 back, Vector3 eye, ReadOnlySpan<Vector3> edges)
    {
        Span<Vector3> corners = stackalloc Vector3[8]; for (int k = 0; k < 8; k++) corners[k] = Vector3.Transform(new((k & 1) == 0 ? box.Min.X : box.Max.X, (k & 2) == 0 ? box.Min.Y : box.Max.Y, (k & 4) == 0 ? box.Min.Z : box.Max.Z), back) - eye;
        for (int p = 0; p < edges.Length; p += 4)
        {
            bool shows = true; for (int e = 0; e < 4 && shows; e++) { bool any = false; foreach (var c in corners) if (Vector3.Dot(edges[p + e], c) > 0) { any = true; break; } shows = any; }
            if (shows) return true;
        }
        return false;
    }
}
