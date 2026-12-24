using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>A rope of hemp through any points, with three strands that run on over every bend. It needs no pack of a chapter.</summary>
internal static class Cord
{
    private static Mesh? _piece;
    /// <param name="points">Where it goes, in the world. Close points make round bends.</param>
    /// <param name="runs">Metres by which it has moved along its own way, so that one sees it run.</param>
    public static void Draw(Scene scene, IReadOnlyList<Vector3> points, float radius = .008f, float runs = 0, float frost = 0, bool near = false)
    {
        if (_piece == null)
        {
            var corners = new List<Vertex>(); var faces = new List<uint>(); for (int k = 0; k <= 12; k++) foreach (float t in (ReadOnlySpan<float>)[0, 1]) { var (s, c) = MathF.SinCos(k * MathF.Tau / 12); corners.Add(new(new(c, s, -t), new(c, s, 0), Vector4.One, new(k / 12f, t))); }
            for (uint k = 0; k < 24; k += 2) faces.AddRange([k, k + 2, k + 1, k + 1, k + 2, k + 3]); _piece = new([.. corners], [.. faces]) { Shading = Stock.Core.Surface("hands_rope").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f), new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.None }) };
        }
        var pieces = new List<Instance>(); float at = runs; for (int i = 1; i < points.Count; i++) { float far = Vector3.Distance(points[i - 1], points[i]); if (far < .0005f) continue; pieces.Add(new(Musher.Between(points[i - 1], points[i], radius), new(at, far, radius, frost))); at += far; }
        if (pieces.Count > 0) scene.Batches.Add(new(_piece, [.. pieces]) { FirstPerson = near, Id = "cord" });
    }
    /// <summary>Points of a line that hangs through between two places.</summary>
    public static IEnumerable<Vector3> Hang(Vector3 a, Vector3 b, float sag, int parts = 10) => Enumerable.Range(0, parts + 1).Select(i => { float t = i / (float)parts; return Vector3.Lerp(a, b, t) - new Vector3(0, sag * 4 * t * (1 - t), 0); });
}
