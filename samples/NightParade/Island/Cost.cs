using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject.Island;

/// <summary>
/// What the picture of the wood costs from where one stands. The GPU picks the plants in view by itself, so this repeats its choice with the same numbers.
/// NIGHT_COST=1440 prints it once for a screen of that height. Nothing in the game asks for it.
/// </summary>
internal static class Cost
{
    /// <summary>Triangles that all plants and the ground of one picture may have, and how many of them may cast into the maps of the sun.</summary>
    public const int Budget = 1_200_000, Casters = 600_000;
    public static readonly int Lines = int.TryParse(Environment.GetEnvironmentVariable("NIGHT_COST"), out int n) ? n : 0;
    /// <summary>A tool sets 1 for a wood without trees and 2 for one without any plant, to weigh them.</summary>
    public static int Bare;
    private static bool _told;

    public static void Tell(Scene scene, Terrain ground, IReadOnlyList<(string Name, FoliageLayer Layer)> layers, int land)
    {
        if (Lines == 0 || _told) return; _told = true;
        var eye = scene.Lighting!.Value.EyeTime.AsVector3(); var view = scene.ViewProjection; float up = MathF.Sqrt(view.M12 * view.M12 + view.M22 * view.M22 + view.M32 * view.M32) * Lines / 2;
        var sides = new Vector4[5]; Vector4 Row(int r) => new(view[0, r], view[1, r], view[2, r], view[3, r]); (sides[0], sides[1], sides[2], sides[3], sides[4]) = (Row(3) + Row(0), Row(3) - Row(0), Row(3) + Row(1), Row(3) - Row(1), Row(3));
        for (int i = 0; i < 5; i++) sides[i] /= sides[i].AsVector3().Length();
        for (int i = 0; i < scene.Batches.Count; i++) foreach (var v in scene.Batches[i].Mesh.Vertices) if (MathF.Abs(v.Normal.Length() - 1) > .05f) { Console.Error.WriteLine($"COST batch {i} has a normal of {v.Normal.Length():0.00} at {v.Position:0}"); break; }
        long all = land, cast = 0, plants = 0, draws = 0; Console.Error.WriteLine($"COST at {eye:0} for {Lines} lines, land {land:N0} triangles");
        foreach (var (name, layer) in layers)
        {
            var points = new List<ScatterPoint>(); var flat = new Vector2(eye.X, eye.Z); layer.Scatter.Collect(ground, flat - new Vector2(layer.Reach), flat + new Vector2(layer.Reach), points);
            float high = layer.Levels[0].Meshes.Max(m => m.Vertices.Max(v => v.Position.Length())); var seen = new int[layer.Levels.Length]; var both = new int[layer.Levels.Length]; long shade = 0;
            foreach (var p in points)
            {
                float big = p.Scale * MathF.Max(1, p.Stretch), far = Vector3.Distance(p.Position, eye); if (far > layer.Reach * (layer.Dense + (1 - layer.Dense) * p.Rank)) continue;
                if (layer.Shadow != null && far < MathF.Min(layer.ShadowReach, 110 + high * big)) shade += layer.Shadow.Indices.Length / 3;
                var middle = p.Position + new Vector3(0, high * big / 2, 0); if (sides.Any(s => Vector3.Dot(s.AsVector3(), middle) + s.W < -high * big * .6f)) continue;
                int level = 0; for (int i = 1; i < layer.Levels.Length; i++) if (layer.Levels[i].Error * p.Scale * up / MathF.Max(far, .1f) < scene.LodPixelError) level = i;
                seen[level]++;
            }
            long sum = 0; for (int i = 0; i < seen.Length; i++) { sum += seen[i] * layer.Levels[i].Meshes.Sum(m => (long)m.Indices.Length / 3); if (seen[i] > 0) draws += layer.Levels[i].Meshes.Length; }
            all += sum; cast += shade; plants += seen.Sum(); Console.Error.WriteLine($"COST {name,-14} {sum,10:N0} triangles, casters {shade,8:N0}, plants {string.Join(" / ", seen)}, each {string.Join(" / ", layer.Levels.Select(l => l.Meshes.Sum(m => m.Indices.Length / 3)))}");
        }
        Console.Error.WriteLine($"COST together {all:N0} of {Budget:N0} triangles, {plants:N0} plants in {draws} draws, casters {cast:N0} of {Casters:N0}, {scene.Batches.Count} batches in the scene");
    }
}
