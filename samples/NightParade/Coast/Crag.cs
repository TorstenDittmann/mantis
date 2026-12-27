using System.Numerics;
using MantisProject.Homes;

namespace MantisProject.Coast;

/// <summary>
/// Rock out of few large flat faces: what is left of space when it is cut by planes, with every edge broken once more by a narrow face that takes the light.
/// Rock of any size needs some hundred triangles, because its outline carries it and the brush does the rest.
/// </summary>
internal static class Crag
{
    private static List<Vector3> Part(List<Vector3> shape, Vector3 n, float d)
    {
        var left = new List<Vector3>(); for (int i = 0; i < shape.Count; i++)
        {
            Vector3 a = shape[i], b = shape[(i + 1) % shape.Count]; float x = Vector3.Dot(a, n) - d, y = Vector3.Dot(b, n) - d;
            if (x <= 0) left.Add(a); if (x < 0 && y > 0 || x > 0 && y < 0) left.Add(Vector3.Lerp(a, b, x / (x - y)));
        }
        return left;
    }
    private static List<Vector3>[] Faces(List<(Vector3 N, float D)> cuts) => [.. cuts.Select((own, i) =>
    {
        var side = Vector3.Normalize(Vector3.Cross(own.N, MathF.Abs(own.N.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var up = Vector3.Cross(side, own.N); var at = own.N * own.D; const float far = 60;
        List<Vector3> face = [at - side * far - up * far, at + side * far - up * far, at + side * far + up * far, at - side * far + up * far];
        for (int k = 0; k < cuts.Count && face.Count > 2; k++) if (k != i) face = Part(face, cuts[k].N, cuts[k].D); return face;
    })];

    /// <summary>A rock from its planes, given by a point on each and the way it looks. The colour is asked for once for each piece of a face: its middle, its normal, and whether it is one of the narrow faces along an edge. Faces are divided at the given heights, where a colour ends.</summary>
    internal static void Cut(Maker m, Look look, IEnumerable<(Vector3 At, Vector3 Out)> planes, float edge, Func<Vector3, Vector3, bool, Vector4> color, params ReadOnlySpan<float> heights)
    {
        var cuts = planes.Select(p => { var n = Vector3.Normalize(p.Out); return (N: n, D: Vector3.Dot(n, p.At)); }).ToList(); int large = cuts.Count; var faces = Faces(cuts);
        for (int i = 0; i < large; i++) for (int k = i + 1; k < large; k++)
        {
            // Two faces share an edge where two corners of one lie in the other.
            var both = faces[i].Where(p => MathF.Abs(Vector3.Dot(p, cuts[k].N) - cuts[k].D) < 1e-3f).ToArray(); if (both.Length < 2 || Vector3.Distance(both[0], both[^1]) < edge) continue;
            var n = Vector3.Normalize(cuts[i].N + cuts[k].N); cuts.Add((n, Vector3.Dot(n, both[0]) - edge * (.6f + .8f * Maker.Dice(i * 17 + k, 4801))));
        }
        faces = Faces(cuts);
        for (int i = 0; i < cuts.Count; i++)
        {
            if (faces[i].Count < 3) continue; var n = cuts[i].N; var side = Vector3.Normalize(Vector3.Cross(n, MathF.Abs(n.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var up = Vector3.Cross(side, n); float low = float.NegativeInfinity;
            for (int h = 0; h <= heights.Length; h++)
            {
                var face = faces[i]; if (h > 0) face = Part(face, -Vector3.UnitY, -low); if (h < heights.Length) { low = heights[h]; face = Part(face, Vector3.UnitY, low); } if (face.Count < 3) continue;
                var middle = face.Aggregate(Vector3.Zero, (a, b) => a + b) / face.Count; var tint = color(middle, n, i >= large); Vector2 Uv(Vector3 p) => new Vector2(Vector3.Dot(p, side), Vector3.Dot(p, up)) * .55f + new Vector2(Maker.Dice(i, 4802), Maker.Dice(i, 4803));
                for (int c = 1; c + 1 < face.Count; c += 2) { Vector3 a = face[0], b = face[c], d = face[c + 1], e = face[Math.Min(c + 2, face.Count - 1)]; if (Vector3.Cross(b - a, d - a).LengthSquared() < 1e-9f) { c--; continue; } m.Quad(look, a, b, d, e, n, tint, Uv(a), Uv(b), Uv(d), Uv(e)); }
            }
        }
    }

    /// <summary>The planes of one leaning slab that stands on a point: how wide, high and deep, its lean, and which one it is.</summary>
    internal static IEnumerable<(Vector3 At, Vector3 Out)> Slab(Vector3 foot, Vector3 size, Quaternion lean, int own)
    {
        float D(int i) => Maker.Dice(own * 31 + i, 4811); float S(int i) => D(i) - .5f; (Vector3, Vector3) P(Vector3 at, Vector3 n) => (foot + Vector3.Transform(at * size, lean), Vector3.Transform(n, lean));
        yield return P(new(0, .5f, .5f), new(.30f * S(1), .10f + .16f * D(2), 1)); yield return P(new(0, .5f, -.5f), new(.2f * S(3), 0, -1));
        yield return P(new(.5f, .5f, 0), new(1, .16f * D(4), .36f * S(5))); yield return P(new(-.5f, .5f, 0), new(-1, .16f * D(6), .36f * S(7)));
        yield return P(new(0, 1, 0), new(.50f * S(8), 1, .30f * D(9))); yield return P(new(0, 0, 0), new(0, -1, 0));
        // Corners that broke off: one above, one or two down the front.
        float side = D(10) < .5f ? -1 : 1; yield return P(new(side * .32f, 1, .3f), new(side * (.7f + .5f * D(11)), .75f, .5f * D(12))); yield return P(new(side * .30f, .5f, .5f), new(side * .8f, .06f, .9f)); if (D(13) < .6f) yield return P(new(-side * .40f, .5f, .5f), new(-side * 1, .30f * D(14), .6f)); if (D(15) < .5f) yield return P(new(0, .72f, .5f), new(.3f * S(16), .85f, .8f));
    }
}
