using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

internal sealed partial class Workshop
{
    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    private static readonly int[] Signs = [-1, 1];
    private static readonly PbrMaterial Brass = new(Vector4.One, .94f, .236f);
    private static readonly PbrMaterial Chrome = new(Vector4.One, 1, .084f);
    private static readonly PbrMaterial Steel = new(Vector4.One, .84f, .34f);
    private static readonly PbrMaterial Glaze = new(Vector4.One, .61f, .152f);
    private static readonly PbrMaterial Satin = new(Vector4.One, .38f, .54f);
    private static readonly PbrMaterial Velvet = new(Vector4.One, 0, .95f);
    private const int Gold = 0xffb74e, Honey = 0xda7c38, Silver = 0xe1e8f0, Blue = 0x284668;

    private static Vector4 Dye(int color)
    {
        var c = new Vector3(color >> 16, color >> 8 & 255, color & 255) / 255;
        return new(c * c, 1);
    }

    private static Vector3 Polar(float a) => X * Cos(a) + Y * Sin(a);

    private sealed class Stock
    {
        public List<Vertex> Vertices { get; } = [];
        public List<uint> Indices { get; } = [];
    }

    private sealed class Lathe
    {
        private readonly Dictionary<PbrMaterial, Stock> _stock = [];
        public Mesh[] Finish() => _stock.Select(pair => new Mesh(pair.Value.Vertices.ToArray(),
            pair.Value.Indices.ToArray()) { Material = pair.Key }).ToArray();

        public void Grid(PbrMaterial material, int slices, int rows, Func<float, float, Vertex> vertex,
            bool poles = false)
        {
            if (!_stock.TryGetValue(material, out var mesh)) _stock[material] = mesh = new();
            uint stride = (uint)slices + 1;
            for (int j = 0; j <= rows; j++)
            for (int i = 0; i <= slices; i++)
            {
                uint n = (uint)mesh.Vertices.Count;
                mesh.Vertices.Add(vertex(i / (float)slices, j / (float)rows));
                if (i == 0 || j == 0) continue;
                // The first and last rows of a sphere shrink to a point. Emit fans at
                // those poles so the second triangle in each cell never collapses.
                if (!poles || j != 1) mesh.Indices.AddRange([n - stride - 1, n - stride, n]);
                if (!poles || j != rows) mesh.Indices.AddRange([n - stride - 1, n, n - 1]);
            }
        }

        public void Orb(PbrMaterial material, Vector3 center, Vector3 radii, int color, int detail = 16)
        {
            var tint = Dye(color);
            Grid(material, detail, detail / 2, (u, v) =>
            {
                float latitude = (v - .5f) * PI;
                var n = v == 0 ? -Z : v == 1 ? Z : Polar(u * Tau) * Cos(latitude) + Z * Sin(latitude);
                return new(center + n * radii, Vector3.Normalize(n / radii), tint, default);
            }, poles: true);
        }

        public void Tube(PbrMaterial material, Vector3 from, Vector3 to, float radius, int color, int sides = 9)
        {
            var axis = Vector3.Normalize(to - from);
            var x = Vector3.Normalize(Vector3.Cross(axis, Abs(axis.Z) > .91f ? X : Z));
            var y = Vector3.Cross(axis, x);
            var tint = Dye(color);
            Grid(material, sides, 1, (u, v) =>
            {
                var n = x * Cos(u * Tau) + y * Sin(u * Tau);
                return new(Vector3.Lerp(from, to, v) + radius * n, n, tint, default);
            });
        }
    }
}
