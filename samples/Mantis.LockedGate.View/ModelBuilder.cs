using System.Numerics;
using Mantis.Rendering;

namespace Mantis.LockedGate.View;

/// <summary>Small flat-shaded model builder. All faces are baked once when the room is loaded.</summary>
internal sealed class ModelBuilder
{
    private readonly List<Vertex> _vertices = [];
    private readonly List<uint> _indices = [];

    public Mesh Build() => new(_vertices.ToArray(), _indices.ToArray());

    public static Vector4 Tint(int color, float a = 1) =>
        new((color >> 16) / 255f, ((color >> 8) & 255) / 255f, (color & 255) / 255f, a);

    public void Disc(Vector3 center, float rx, float rz, int color)
    {
        const int count = 14;
        for (int i = 0; i < count; i++)
            Triangle(center, Edge(i + 1), Edge(i), default, Tint(color));

        Vector3 Edge(int i)
        {
            float angle = i * MathF.Tau / count;
            return center + new Vector3(rx * MathF.Cos(angle), 0, rz * MathF.Sin(angle));
        }
    }

    private void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 normal, Vector4 tint)
    {
        Add(a);
        Add(b);
        Add(c);

        void Add(Vector3 p)
        {
            _indices.Add((uint)_vertices.Count);
            _vertices.Add(new(p, normal, tint, default));
        }
    }
}
