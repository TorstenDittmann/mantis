using System.Buffers.Binary;
using System.IO.Compression;
using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame
{
    // Keep the terrain in world metres. The summit is about 10 km from the
    // grid origin. Denser spacing preserves the alpine ridgelines while the
    // foothills behind the player can use one vertex every four samples.
    static readonly Lazy<Mesh> Cascades = new(Volcano);
    static readonly Instance[] MountainOrigin = [new(Matrix4x4.Identity, Vector4.One)];
    static void HoodHorizon(Scene scene)
        => scene.Batches.Add(new(Cascades.Value, MountainOrigin) { Passes = RenderPass.Color });

    // Fine variations break up the broad forest and rock faces. World UVs
    // keep them fixed as the driver moves, with no additional draw calls.
    static TextureMap RidgeDetail()
    {
        const int n = 128;
        var texels = new byte[n * n * 4];
        var rng = new Random(3415);
        for (int i = 0; i < texels.Length; i += 4)
        {
            byte shade = (byte)rng.Next(168, 256);
            texels[i] = texels[i + 1] = texels[i + 2] = shade;
            texels[i + 3] = 255;
        }
        return new(new Atlas(n, n, texels));
    }

    static Mesh Volcano()
    {
        byte[] data = new byte[512 * 512 * 2];
        using var file = Assets.Open(typeof(ProjectGame).Assembly, "hood.bin")!;
        using var grid = new ZLibStream(file, CompressionMode.Decompress);
        grid.ReadExactly(data);
        float Alt(int x, int y)
            => BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(2 * (x + y * 512)));
        static int[] Axis(int center, int radius)
        {
            var ticks = new List<int>();
            for (int i = 2; i < 510; i++)
            {
                int d = Math.Abs(i - center);
                if (d < radius || d < radius + 31 && i % 2 == 0 || i % 5 == 0)
                    ticks.Add(i);
            }
            return [.. ticks];
        }
        int[] columns = Axis(175, 52), rows = Axis(180, 54);
        int width = columns.Length;
        Vertex[] vertices = new Vertex[width * rows.Length];
        uint[] indices = new uint[(width - 1) * (rows.Length - 1) * 6];
        int at = 0;
        for (int j = 0; j < rows.Length; j++)
        for (int i = 0; i < width; i++)
        {
            int x = columns[i], y = rows[j];
            float altitude = Alt(x, y);
            float east = (x - 182) * HoodStep, north = (364 - y) * HoodStep;
            float distance = Max(Abs(east), Max(-north, north - Length));
            // The cut and camber of the driveable corridor take precedence.
            float grade = Math.Clamp((distance - 160) / 2100, 0, 1);
            float cut = Math.Clamp((distance - 110) / 560, 0, 1);
            float baseHeight = (altitude - 1162) * (.76f + .24f * grade);
            float elevation = baseHeight - (1 - cut) * 150;
            Vector3 normal = Vector3.Normalize(new(Alt(x - 1, y) - Alt(x + 1, y), HoodStep * 2, Alt(x, y - 1) - Alt(x, y + 1)));
            float variation = Sin(x * 15.133f + y * 5.61f) * .5f + .5f;
            float alpine = Math.Clamp((altitude - 1640 + 135 * variation) / 440, 0, 1);
            float ice = Math.Clamp((altitude - 2200 + 330 * variation + 215 * normal.X) / 360, 0, 1)
                * Math.Clamp((normal.Y - .62f) * 3.5f, 0, 1);
            Vector3 colour = Vector3.Lerp(new(.021f, .071f, .051f), new(.21f, .20f, .19f), alpine);
            colour = Vector3.Lerp(colour * (.48f + .93f * variation), new(.79f, .87f, .98f), ice);
            colour = Vector3.Lerp(colour, new(.16f, .265f, .41f), Math.Clamp(distance / 44000, .018f, .48f));
            int k = i + j * width;
            Vector2 uv = new((east + elevation * .22f) / 715, (north + elevation * .4f) / 820);
            vertices[k] = new(new(east, elevation, -north), normal, new(colour * 1.36f, 1), uv);
            if (i == 0 || j == 0) continue;
            uint a = (uint)(k - width - 1), b = (uint)(k - 1);
            indices[at++] = a; indices[at++] = b; indices[at++] = a + 1;
            indices[at++] = b; indices[at++] = b + 1; indices[at++] = a + 1;
        }
        return new(vertices, indices)
        {
            Material = new PbrMaterial(Vector4.One, 0, .9f),
            Maps = new SurfaceMaps(RidgeDetail()), Uv1 = new Vector2[vertices.Length]
        };
    }
}
