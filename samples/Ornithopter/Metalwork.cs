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
    private const int Gold = 0xffb74e, Honey = 0xda7c38, Silver = 0xe1e8f0, Blue = 0x284668, Enamel = 0x138783;

    private static Vector4 Dye(int color)
    {
        var c = new Vector3(color >> 16, color >> 8 & 255, color & 255) / 255;
        return new(c * c, 1);
    }

    private static Vector3 Polar(float a) => X * Cos(a) + Y * Sin(a);

    // Parts share their immutable meshes between the left and right sides.
    private sealed class Part(Mesh[] surfaces)
    {
        public void Draw(Scene scene, Matrix4x4 transform, RenderPass passes = RenderPass.Both, Vector4? film = null)
        {
            Instance[] solid = [new(transform, Vector4.One)];
            Instance[] tinted = film.HasValue ? [new(transform, film.Value)] : solid;
            foreach (var mesh in surfaces)
            {
                bool enamel = mesh.Material == Satin || mesh.Material == Glaze;
                scene.Batches.Add(new(mesh, enamel ? tinted : solid) { Passes = passes });
            }
        }
    }

    private sealed class Stock
    {
        public List<Vertex> Vertices { get; } = [];
        public List<uint> Indices { get; } = [];
    }

    private sealed class Lathe
    {
        private readonly Dictionary<PbrMaterial, Stock> _stock = [];
        public Part Finish() => new(_stock.Select(pair => new Mesh(pair.Value.Vertices.ToArray(),
            pair.Value.Indices.ToArray()) { Material = pair.Key }).ToArray());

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

        public void Ring(PbrMaterial material, Vector3 center, Vector3 u, Vector3 v, float wire, int color,
            int steps = 36, float start = 0, float end = Tau)
        {
            var tint = Dye(color);
            var axis = Vector3.Normalize(Vector3.Cross(u, v));
            Grid(material, steps, 8, (s, t) =>
            {
                float angle = float.Lerp(start, end, s);
                var p = center + u * Cos(angle) + v * Sin(angle);
                var radial = Vector3.Normalize(Vector3.Cross(v * Cos(angle) - u * Sin(angle), axis));
                var n = radial * Cos(Tau * t) + axis * Sin(Tau * t);
                return new(p + wire * n, n, tint, default);
            });
        }

        public void Block(PbrMaterial material, Vector3 center, Vector3 size, float angle, int color)
        {
            var model = Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationZ(angle) * Matrix4x4.CreateTranslation(center);
            if (!_stock.TryGetValue(material, out var mesh)) _stock[material] = mesh = new();
            uint first = (uint)mesh.Vertices.Count;
            foreach (var v in Geometry.Cube.Vertices)
                mesh.Vertices.Add(new(Vector3.Transform(v.Position, model),
                    Vector3.Normalize(Vector3.TransformNormal(v.Normal, model)), Dye(color), default));
            foreach (uint index in Geometry.Cube.Indices) mesh.Indices.Add(first + index);
        }
    }
}
