using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;
using static System.Numerics.Vector3;

namespace MantisProject;

internal sealed partial class Conservatory
{
    private static readonly int[] Signs = [-1, 1];
    private static readonly Instance[] IdentityInstance = [new(Identity, Vector4.One)];
    private static Vector4 Rgb(int color, float alpha = 1) =>
        new((color >> 16) / 255f, (color >> 8 & 255) / 255f, (color & 255) / 255f, alpha);

    private sealed class Shapes(Mesh mesh)
    {
        public Mesh Mesh { get; } = mesh;
        public List<Instance> Items { get; } = [];
        public void Add(Vector3 at, Vector3 size, int color, float angle = 0) =>
            Items.Add(new(CreateScale(size) * CreateRotationY(angle) * CreateTranslation(at), Rgb(color)));
    }

    private sealed class Triangles
    {
        private readonly List<Vertex> _vertices = [];
        private readonly List<uint> _indices = [];

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Vector4 low, Vector4 high)
        {
            uint i = (uint)_vertices.Count;
            _vertices.Add(new(a, normal, low, default));
            _vertices.Add(new(b, normal, low, default));
            _vertices.Add(new(c, normal, high, default));
            _vertices.Add(new(d, normal, high, default));
            // A cylinder cap or tapered leaf collapses one edge of the quad.
            if (a != b) _indices.AddRange([i, i + 1, i + 2]);
            if (c != d) _indices.AddRange([i, i + 2, i + 3]);
        }

        public void Append(Instance box)
        {
            uint first = (uint)_vertices.Count;
            foreach (var v in Geometry.Cube.Vertices)
                _vertices.Add(new(Transform(v.Position, box.Model), Normalize(TransformNormal(v.Normal, box.Model)),
                    box.Color, default));
            foreach (var index in Geometry.Cube.Indices) _indices.Add(first + index);
        }

        public Mesh Finish(Surface surface = Surface.Standard)
        {
            var mesh = new Mesh(_vertices.ToArray(), _indices.ToArray()) { Surface = surface };
            _vertices.Clear();
            _indices.Clear();
            return mesh;
        }
    }

    private readonly Shapes _cube = new(Geometry.Cube);
    private readonly Shapes _round = new(Lathe(false));
    private readonly Shapes _bulb = new(Lathe(true));
    private readonly Triangles _leaves = new();

    private static Mesh Lathe(bool sphere)
    {
        var tris = new Triangles();
        int rings = sphere ? 8 : 3;
        for (int i = 0; i < 16; i++)
        for (int j = 0; j < rings; j++)
        {
            Vector3 Point(int sector, int layer)
            {
                float a = MathF.Tau * sector / 16;
                float latitude = MathF.PI * (layer / (float)rings - .5f);
                float y = sphere ? Sin(latitude) : layer < 2 ? -1 : 1;
                float radius = sphere ? Cos(latitude) : layer == 0 || layer == 3 ? 0 : 1;
                return new Vector3(radius * Cos(a), y, radius * Sin(a)) * .5f;
            }
            var a = Point(i, j);
            var b = Point(i + 1, j);
            var c = Point(i + 1, j + 1);
            var d = Point(i, j + 1);
            tris.Quad(a, b, c, d, Normalize(a + b + c + d), Vector4.One, Vector4.One);
        }
        return tris.Finish(sphere ? Surface.Emissive : Surface.Standard);
    }

    // Align a unit beam along a segment. Keep the web of an arch parallel to its window.
    private static Instance Rod(Vector3 a, Vector3 b, float width, float depth, int color)
    {
        var v = b - a;
        var x = Normalize(Cross(v, Abs(v.Z) < .9f * v.Length() ? UnitZ : UnitX));
        var z = Normalize(Cross(x, v)) * depth;
        var t = (a + b) * .5f;
        x *= width;
        return new(new(x.X, x.Y, x.Z, 0, v.X, v.Y, v.Z, 0, z.X, z.Y, z.Z, 0, t.X, t.Y, t.Z, 1), Rgb(color));
    }

    private void Bar(Vector3 a, Vector3 b, float width, int color, float depth = 0) =>
        _cube.Items.Add(Rod(a, b, width, depth == 0 ? width : depth, color));

    private void Arc(Vector3 center, Vector3 x, Vector3 y, int steps, float width, int color,
        float start = 0, float sweep = MathF.Tau, float depth = 0)
    {
        Vector3 Point(float angle) => center + x * Cos(angle) + y * Sin(angle);
        var previous = Point(start);
        for (int i = 1; i <= steps; i++)
        {
            var next = Point(start + sweep * i / steps);
            Bar(previous, next, width, color, depth);
            previous = next;
        }
    }
}
