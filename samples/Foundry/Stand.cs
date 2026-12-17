using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

internal sealed partial class Studio
{
    private static readonly PbrMaterial Graphite = new(new(.031f, .051f, .069f, 1), .44f, .52f, new(.006f, .009f, .013f));
    private static readonly PbrMaterial Brass = new(new(.74f, .36f, .108f, 1), .71f, .39f, new(.066f, .029f, .012f));
    private static readonly PbrMaterial Etch = new(new(.37f, .212f, .078f, 1), .28f, .72f, new(.49f, .248f, .087f));

    private void BuildStand()
    {
        List<Instance> metal = [], trim = [], luminous = [], mounts = [];
        static void Box(List<Instance> group, float x, float y, float z, float w, float h, float d, float a = 0) =>
            group.Add(new(CreateScale(w, h, d) * CreateRotationZ(a) * CreateTranslation(x, y, z), Vector4.One));

        // A single brushed blue-black backplate. Darken the corners by varying the vertex albedo.
        var back = new List<Vertex>();
        var indices = new List<uint>();
        for (int j = -10; j <= 10; j++)
        for (int i = -18; i <= 18; i++)
        {
            float shade = .078f + .922f * Exp(-.008f * (i * i + j * j));
            uint n = (uint)back.Count;
            back.Add(new(new(i * .69f, j * .69f, -1.46f), Vector3.UnitZ,
                new(shade, shade, shade, 1), default));
            if (i != -18 && j != -10) indices.AddRange([n - 38, n - 37, n, n - 38, n, n - 1]);
        }
        _scene.Add(new Mesh(back.ToArray(), indices.ToArray())
        {
            Material = new(new(.009f, .016f, .025f, 1), .73f, 1, new(.002f, .0035f, .006f))
        }, Identity, Vector4.One);

        // Align the recessed sockets with the specimens along the camera rays.
        float setback = (Eye.Z + 1) / Eye.Z;
        const float size = .947f;
        for (int row = 0; row < 3; row++)
        for (int column = 0; column < 3; column++)
        {
            float x = (column - 1) * PitchX * setback, y = (1 - row) * PitchY * setback;
            mounts.Add(new(CreateScale(size, size, 1) * CreateTranslation(x, y, 0), Vector4.One));
            // The luminous sector on each socket shows its roughness factor.
            for (int k = 0; k < 50; k++)
            {
                float a = k * Tau / 50;
                bool active = k < Round(50 * Roughness[column]);
                Box(active ? luminous : metal, x + 1.213f * size * Sin(a), y + 1.213f * size * Cos(a), -.98f,
                    .017f, k % 5 == 0 ? .078f : .045f, .024f, -a);
            }
        }
        _scene.Add(Socket(), mounts.ToArray());
        foreach (int side in new[] { -1, 1 })
        {
            float x = side * 5.19f;
            Box(metal, x, 0, -1.35f, .17f, 9, .21f);
            Box(trim, x, 0, -1.23f, .039f, 9, .04f);
            for (int j = -2; j <= 2; j++)
            {
                float y = j * 1.96f;
                Box(metal, x, y, -1.16f, .32f, .18f, .11f);
                Box(trim, x, y, -1.08f, .07f, .07f, .064f, PI / 4);
            }
            for (int j = -1; j <= 1; j++)
            {
                float y = j * PitchY * setback;
                for (int k = -10; k <= 10; k++)
                {
                    float w = k % 5 == 0 ? .22f : .093f;
                    Box(k == 0 ? luminous : trim, x + side * (.47f + w * .5f), y + k * .072f, -1.4f, w, .013f, .016f);
                }
            }
            for (int i = -1; i <= 1; i++)
            {
                float u = i * PitchX * setback;
                Box(trim, u, 4.03f * side, -1.34f, 2.7f, .015f, .03f);
                Box(metal, u, 4.03f * side, -1.29f, .43f, .18f, .068f);
                for (int k = 0; k <= i + 1; k++)
                    Box(luminous, u + (k - .5f * (i + 1)) * .085f, 4.03f * side, -1.23f, .025f, .091f, .03f);
            }
        }
        AddBoxes(metal, Graphite);
        AddBoxes(trim, Brass);
        AddBoxes(luminous, Etch);
    }

    private void AddBoxes(List<Instance> instances, PbrMaterial material) =>
        _scene.Add(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = material }, instances.ToArray());

    // Revolve a machined cross-section around +Z. Split the normals at each bevel.
    private static Mesh Socket()
    {
        (float Radius, float Z, float Brightness)[] profile =
        [
            (0, -1.32f, .12f), (.95f, -1.32f, .25f), (1.057f, -1.08f, .78f),
            (1.09f, -.99f, 1.62f), (1.118f, -.99f, .83f), (1.146f, -1.05f, .32f),
            (1.18f, -1.05f, .5f), (1.195f, -1.02f, 1.14f), (1.255f, -1.02f, 1.12f),
            (1.286f, -1.08f, .5f), (1.286f, -1.46f, .36f)
        ];
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int j = 1; j < profile.Length; j++)
        {
            var a = profile[j - 1];
            var b = profile[j];
            for (int k = 0; k <= 96; k++)
            {
                var dir = new Vector3(Cos(k * Tau / 96), Sin(k * Tau / 96), 0);
                var n = Vector3.Normalize(dir * (a.Z - b.Z) + Vector3.UnitZ * (b.Radius - a.Radius));
                uint i = (uint)vertices.Count;
                foreach (var point in new[] { a, b })
                    vertices.Add(new(dir * point.Radius + point.Z * Vector3.UnitZ, n,
                        new(new Vector3(point.Brightness), 1), default));
                if (k == 0) continue;
                // A rim on the axis contributes one triangle per sector.
                if (a.Radius != 0) indices.AddRange([i - 2, i - 1, i]);
                if (b.Radius != 0) indices.AddRange([i, i - 1, i + 1]);
            }
        }
        return new(vertices.ToArray(), indices.ToArray()) { Material = Graphite };
    }
}
