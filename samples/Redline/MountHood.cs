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
    // The full study and the navigation overlay share the same numeric heights.
    static readonly Lazy<byte[]> Elevations = new(LoadElevations);
    static float HeightAt(int x, int y)
        => BinaryPrimitives.ReadUInt16LittleEndian(Elevations.Value.AsSpan(2 * (x + y * 512)));

    static byte[] LoadElevations()
    {
        byte[] data = new byte[512 * 512 * 2];
        using var file = Assets.Open(typeof(ProjectGame).Assembly, "hood.bin")!;
        using var grid = new ZLibStream(file, CompressionMode.Decompress);
        grid.ReadExactly(data);
        return data;
    }

    // Build each verge in road coordinates. Bake it into the same east/south
    // frame as the mountain once, before publishing the immutable batches.
    static Vector3 ProjectPoint(Vector4 p, float x, float y)
        => new(p.X + x * Cos(p.W), y, p.Y + x * Sin(p.W));

    Vector3 MapPoint(Vector3 local) => car.Stage < 3 ? local :
        ProjectPoint(Traverse(car.Stage, -local.Z), local.X, local.Y);

    Matrix4x4 MapPose(Matrix4x4 local)
    {
        if (car.Stage < 3) return local;
        var p = Traverse(car.Stage, -local.M43);
        var pose = local * Matrix4x4.CreateRotationY(-p.W);
        pose.Translation = ProjectPoint(p, local.M41, local.M42);
        return pose;
    }

    void MapInstances(Instance[] buffer)
    {
        if (car.Stage < 3) return;
        for (int i = 0; i < buffer.Length; i++)
            buffer[i] = buffer[i] with { Model = MapPose(buffer[i].Model) };
    }

    // Limit the inside of each cut to the bisector of neighbouring legs.
    // Wide banks on a hairpin would otherwise turn back across the road.
    float BankWidth(Vector4 p, int s, int side)
    {
        float width = 155;
        Vector2 right = new(side * Cos(p.W), side * Sin(p.W));
        for (int i = -360; i <= 360; i += 20)
        {
            if (i == 0) continue;
            Vector4 delta = Traverse(car.Stage, s + i) - p;
            Vector2 d = new(delta.X, delta.Y);
            float across = Vector2.Dot(d, right);
            if (across > .1f) width = Min(width, d.LengthSquared() * .53f / across);
        }
        return Max(10, width);
    }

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
        // A low cut underneath the authored banks prevents DEM triangles
        // from poking through bends without per-frame distance lookups.
        var cut = new float[512 * 512];
        for (int stage = 3; stage < 6; stage++)
        for (int s = -180; s <= StageLength(stage) + 240; s += 44)
        {
            Vector2 p = HoodGrid(stage, s);
            for (int y = (int)p.Y - 9; y <= p.Y + 9; y++)
            for (int x = (int)p.X - 9; x <= p.X + 9; x++)
            {
                int k = x + 512 * y;
                float d = Vector2.DistanceSquared(p, new(x, y));
                cut[k] = Max(cut[k], 95 * Math.Clamp(1.17f - d / 64, 0, 1));
            }
        }
        static int[] Axis(int center, int radius)
        {
            var ticks = new List<int>();
            for (int i = 2; i < 510; i++)
            {
                int d = Math.Abs(i - center);
                if (d < radius || d < radius + 31 && i % 2 == 0 || i % 3 == 0)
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
            float altitude = HeightAt(x, y);
            float east = (x - HoodOrigin.X) * HoodStep, north = (HoodOrigin.Y - y) * HoodStep;
            float elevation = altitude - 1100 - cut[x + 512 * y];
            Vector3 normal = Vector3.Normalize(new(HeightAt(x - 1, y) - HeightAt(x + 1, y), HoodStep * 2, HeightAt(x, y - 1) - HeightAt(x, y + 1)));
            float variation = Sin(x * 15.133f + y * 5.61f) * .5f + .5f;
            float alpine = Math.Clamp((altitude - 1640 + 135 * variation) / 440, 0, 1);
            float ice = Math.Clamp((altitude - 2200 + 330 * variation + 215 * normal.X) / 360, 0, 1)
                * Math.Clamp((normal.Y - .62f) * 3.5f, 0, 1);
            Vector3 colour = Vector3.Lerp(new(.021f, .071f, .051f), new(.21f, .20f, .19f), alpine);
            colour = Vector3.Lerp(colour * (.48f + .93f * variation), new(.79f, .87f, .98f), ice);
            colour = Vector3.Lerp(colour, new(.16f, .265f, .41f), .116f);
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
