using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

internal static class Vessel
{
    // Radius and height of a turned urn from foot to lip, in metres.
    private static readonly Vector2[] Profile =
    [
        new(0, 0), new(.52f, 0), new(.55f, .05f), new(.43f, .16f), new(.4f, .26f), new(.66f, .62f),
        new(.86f, 1.06f), new(.9f, 1.36f), new(.8f, 1.72f), new(.55f, 2.02f), new(.4f, 2.22f),
        new(.39f, 2.46f), new(.5f, 2.6f), new(.56f, 2.66f), new(.52f, 2.72f), new(.36f, 2.66f), new(.33f, 2.5f)
    ];

    /// <summary>Revolve the profile with smooth normals within each span and hard edges between spans.</summary>
    public static Mesh Build()
    {
        const int segments = 128;
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        float length = 0;
        for (int j = 1; j < Profile.Length; j++) length += Vector2.Distance(Profile[j - 1], Profile[j]);
        float along = 0;
        for (int j = 1; j < Profile.Length; j++)
        {
            Vector2 a = Profile[j - 1], b = Profile[j];
            // Average with neighbouring spans except at sharp turns to keep the turned silhouette crisp.
            Vector2 Normal(Vector2 p, Vector2 q) => Vector2.Normalize(new(q.Y - p.Y, p.X - q.X));
            var own = Normal(a, b);
            var start = j > 1 && Vector2.Dot(Normal(Profile[j - 2], a), own) > .8f
                ? Vector2.Normalize(Normal(Profile[j - 2], a) + own) : own;
            var end = j + 1 < Profile.Length && Vector2.Dot(Normal(b, Profile[j + 1]), own) > .8f
                ? Vector2.Normalize(Normal(b, Profile[j + 1]) + own) : own;
            float next = along + Vector2.Distance(a, b);
            for (int k = 0; k <= segments; k++)
            {
                float angle = k * Tau / segments;
                var radial = new Vector3(Cos(angle), 0, -Sin(angle));
                uint i = (uint)vertices.Count;
                vertices.Add(new(radial * a.X + Vector3.UnitY * a.Y, radial * start.X + Vector3.UnitY * start.Y,
                    Vector4.One, new(k / (float)segments, 1 - along / length)));
                vertices.Add(new(radial * b.X + Vector3.UnitY * b.Y, radial * end.X + Vector3.UnitY * end.Y,
                    Vector4.One, new(k / (float)segments, 1 - next / length)));
                if (k == 0) continue;
                if (a.X != 0) indices.AddRange([i - 2, i, i - 1]);
                if (b.X != 0) indices.AddRange([i - 1, i, i + 1]);
            }
            along = next;
        }
        return new(vertices.ToArray(), indices.ToArray());
    }
}
