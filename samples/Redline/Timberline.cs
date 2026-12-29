using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

public sealed partial class ProjectGame
{
    // The understorey, hero trees and trunks are scanned meshes. Retain a
    // separate, continuous tree line behind them, even past the last full
    // road section. Each crown has three planes with different silhouettes.
    static readonly Lazy<Mesh> Timberline = new(Firs);
    static Mesh Firs()
    {
        const int width = 168, h = 384, w = width * 3;
        byte[] rgba = new byte[w * h * 4];
        var rng = new Random(45371);
        float R() => rng.NextSingle();
        List<Vertex> points = [];
        List<uint> triangles = [];
        for (int view = 0; view < 3; view++)
        {
            void Dab(float x, float y, float light, bool bark = false)
            {
                int u = (int)x + width / 2, v = (int)y;
                if (u <= 1 || u >= width - 2 || v < 2 || v >= h - 1) return;
                int start = ((h - 1 - v) * w + view * width + u) * 4;
                rgba[start] = (byte)((bark ? 94 : 73) * light);
                rgba[start + 1] = (byte)((bark ? 74 : 106) * light);
                rgba[start + 2] = (byte)((bark ? 59 : 77) * light);
                rgba[start + 3] = 255;
            }
            for (int y = 2; y < h - 4; y++)
                for (int x = -3; x <= 3; x++)
                    if (Abs(x) < 3.2f - 2.3f * y / h) Dab(x, y, .59f + .2f * R() + x * .05f, true);

            // Whorls of drooping limbs, then the lighter tips on top. Leave
            // irregular gaps between whorls so the sky shows through.
            for (int k = 0; k < 76; k++)
            {
                float t = (k + R()) / 77, y = 46 + 331 * t;
                float reach = (2 + 79 * Pow(1 - t, .68f)) * (.53f + .47f * R());
                float drop = reach * (.17f + .35f * R()) - 6;
                for (int side = -1; side <= 1; side += 2)
                {
                    float span = reach * (.37f + .63f * R());
                    float sun = (.61f + .53f * R()) * (.74f + .45f * t);
                    for (int j = 0; j < span; j++)
                    {
                        float f = j / span;
                        float floor = y - drop * f + 6 * f * f + 3 * R();
                        float twig = (3 + 15 * R()) * (1 - .59f * f) * (1 - .68f * t);
                        float tint = sun * (.78f + .45f * f);
                        for (int v = 0; v <= twig; v++)
                        {
                            float x = side * (j + v * .38f + 3 * R() - 1.5f);
                            float z = floor - v + 3 * R();
                            float light = tint * (.68f + .66f * R()) * (1 - .33f * v / twig);
                            Dab(x, z, light);
                            Dab(x + 1, z + 1, light);
                        }
                    }
                }
            }
            float theta = view * PI / 3;
            Vector3 right = new(Cos(theta), 0, Sin(theta));
            uint first = (uint)points.Count;
            for (int j = 0; j < 2; j++)
            for (int i = 0; i < 3; i++)
            {
                Vector3 edge = right * (i - 1);
                points.Add(new(edge * 5.21f + Vector3.UnitY * (j * 21 - 1.8f),
                    Vector3.Normalize(edge * .32f + Vector3.UnitY),
                    new Vector4(new Vector3(.52f + .67f * j), 1), new((view + .5f * i) / 3, 1 - j)));
            }
            for (uint i = first; i < first + 2; i++)
                triangles.AddRange([i, i + 1, i + 3, i + 3, i + 1, i + 4, i + 3, i + 1, i, i + 4, i + 1, i + 3]);
        }
        return new([.. points], [.. triangles])
        {
            Material = new PbrMaterial(Vector4.One, 0, .95f) { Translucency = new(.16f, .31f, .084f) },
            Maps = new SurfaceMaps(new TextureMap(new Atlas(w, h, rgba)), Alpha: AlphaMode.Mask, Cutoff: .34f),
            Uv1 = new Vector2[points.Count]
        };
    }

    sealed record Landscape(Batch Pines, Batch Trail, Batch Banks);
    readonly Dictionary<(int, int), Landscape> landscapeCells = [];

    Landscape Outskirts(int start)
    {
        bool hood = car.Stage >= 3;
        var random = new Random(unchecked((start + 500) * 733 + car.Stage * 2621));
        float R() => random.NextSingle();
        List<Instance> trees = [];
        int count = hood ? 48 : 15;
        for (int side = -1; side <= 1; side += 2)
        for (int k = 0; k < count; k++)
        {
            float s = start + (k + R()) * 100 / count;
            float opening = Sin(.014f * s + 1.5f * side) + .51f * Sin(.032f * s + 2 * car.Stage);
            float d = hood ? 23 + 66 * Pow(R(), 1.5f) : 26 + 43 * R();
            if (car.Stage == 1 && (side * AltaBank(s) > 0 || k % 3 == 0)) continue;
            if (opening < -.58f && d < 67 && s > 105) continue;
            if (hood && d > BankWidth(Traverse(car.Stage, s), (int)s, side) - 3) continue;
            float x = d * side, ratio = .58f + .59f * R() + .13f * Sin(.106f * s);
            float extent = ratio * (.78f + R() * .45f);
            float shade = .59f + .49f * R();
            Vector4 tint = car.Stage switch
            {
                1 => new(1.34f, 1.26f, .83f, 1),
                2 => new(1.26f, .88f, .56f, 1),
                4 => new(1.19f, 1.14f, .76f, 1),
                _ => new(.86f, 1.02f, .88f, 1)
            };
            Vector3 basePoint = MapPoint(At(s, x, Rise(s, x) - .58f));
            trees.Add(new(CreateScale(extent, ratio, extent) * CreateRotationY(R() * Tau) * CreateTranslation(basePoint),
                tint * new Vector4(shade, shade, shade, 1)));
        }
        var pines = new Batch(Timberline.Value, [.. trees]) { Passes = RenderPass.Color, Layers = 4, StaticTransforms = true };
        // Keep the same surface maps in view along straights, past the full
        // geometry. The lower ribbon is hidden where detailed sections meet.
        Batch Strip(bool road)
        {
            List<Vertex> vertices = [];
            List<uint> indices = [];
            for (int k = 0; k <= 25; k++)
            {
                int s = start + 4 * k;
                Vector4 p = hood ? Traverse(car.Stage, s) : default;
                float bankA = hood ? BankWidth(p, s, -1) : 94, bankB = hood ? BankWidth(p, s, 1) : 94;
                float pitch = .5f * (Height(s+1) - Height(s-1));
                int n = road ? 2 : 6;
                for (int j = 0; j < n; j++)
                {
                    float x = road ? (j == 0 ? -4.55f : 4.55f) : j switch
                    {
                        0 => -bankA, 1 => -Min(bankA - 1, 20), 2 => -4.55f, 3 => 4.55f, 4 => Min(bankB - 1, 20), _ => bankB
                    };
                    Vector3 pos = MapPoint(At(s,x,Rise(s,x) - (road ? .18f : .37f)));
                    Vector3 normal = Vector3.Normalize(new(-Sin(p.W) * pitch, 1, Cos(p.W) * pitch));
                    vertices.Add(new(pos,normal,road ? Vector4.One : new(.42f,.52f,.39f,1),
                        road ? new(.5f + x / 9.1f, s / 9.1f) : new(x / 6,s / 6f)));
                    if (k == 0 || j == 0 || !road && j == 3) continue;
                    uint b = (uint)(vertices.Count - 1), a = b - (uint)n - 1;
                    indices.AddRange([a,a+1,b,b,b-1,a]);
                }
            }
            var mesh = new Mesh([.. vertices], [.. indices])
            {
                Maps = road ? car.Stage switch { 1 => asphalt, 2 => mud, _ => roadMap } : bankMap,
                Material = new PbrMaterial(Vector4.One, 0, .92f),
                Uv1 = new Vector2[vertices.Count]
            };
            return new(mesh, MountainOrigin) { Passes = RenderPass.Color, Layers = 4 };
        }
        return new(pines, Strip(true), Strip(false));
    }

    void DistantPass(Scene scene, int first, int last, int near, int far)
    {
        for (int i = first; i <= last; i++)
        {
            var key = (car.Stage, i);
            if (!landscapeCells.TryGetValue(key, out var land)) landscapeCells[key] = land = Outskirts(100 * i);
            if (land.Pines.Instances.Length != 0) IncludeScenery(land.Pines);
            if (i >= near && i <= far) continue;
            scene.Batches.Add(land.Trail);
            scene.Batches.Add(land.Banks);
        }
        if (landscapeCells.Count < 22) return;
        foreach (var key in landscapeCells.Keys)
            if (key.Item1 != car.Stage || key.Item2 < first - 1 || key.Item2 > last + 1)
                landscapeCells.Remove(key);
    }
}
