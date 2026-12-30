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
            float tip = .12f;
            void Dab(float x, float y, float light, bool bark = false)
            {
                int u = (int)x + width / 2, v = (int)y;
                if (u <= 1 || u >= width - 2 || v < 2 || v >= h - 1) return;
                int start = ((h - 1 - v) * w + view * width + u) * 4;
                rgba[start] = (byte)((bark ? 94 : 73) * light);
                rgba[start + 1] = (byte)((bark ? 74 : 106) * light);
                rgba[start + 2] = (byte)((bark ? 59 : 77) * light);
                rgba[start + 3] = 255;
                // Tighten the cutout towards the crown. Preserve every twig
                // with two texels of padding for the mip chain.
                float reach = (Abs(u - width / 2) + 2f) / (width / 2);
                tip = Max(tip, 1 - (1 - reach) * h / (v + 1));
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
                float horizontal = (i - 1) * (j == 0 ? 1 : tip);
                Vector3 edge = right * horizontal;
                points.Add(new(edge * 5.21f + Vector3.UnitY * (j * 21 - 1.8f),
                    Vector3.Normalize(edge * .32f + Vector3.UnitY),
                    new Vector4(new Vector3(.52f + .67f * j), 1), new((view + .5f * (horizontal + 1)) / 3, 1 - j)));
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

    // Pin the starts for the route picker. Only a moving set of cells is
    // needed beyond them. Build banks separately from pines so the first
    // detailed cells don't also prepare invisible low-detail meshes.
    sealed class Landscape(Batch pines, float[] widths, Stand? trees)
    {
        public readonly Batch Pines = pines;
        public readonly float[] Widths = widths;
        public readonly Stand? Trees = trees;
        public Batch[]? Ground;
    }
    readonly Landscape?[,] forestStarts = new Landscape[Names.Length, 11];
    readonly Dictionary<int, Landscape> forestRoad = [];
    int forestStage = -1;

    Landscape ForestCell(int cell)
    {
        if (cell < 10)
            return forestStarts[car.Stage, cell + 1] ??= Outskirts(cell * 100);
        if (!forestRoad.TryGetValue(cell, out var land))
            forestRoad[cell] = land = Outskirts(cell * 100);
        return land;
    }

    Landscape Outskirts(int start)
    {
        bool hood = car.Stage >= 3;
        // Share the hairpin tests between trees and terrain. Sample the
        // road's clearance every ten metres, once for each side.
        float[] widths = new float[22];
        for (int j = 0; j <= 10; j++)
        {
            int station = start + 10 * j;
            Vector4 row = hood ? Traverse(car.Stage, station) : default;
            widths[2 * j] = hood ? BankWidth(row, station, -1) : 155;
            widths[2 * j + 1] = hood ? BankWidth(row, station, 1) : 155;
        }
        var random = new Random(unchecked((start + 500) * 733 + car.Stage * 2621));
        float R() => random.NextSingle();
        int count = hood ? 48 : 15;
        List<Instance> trees = new(count * 2);
        Vector4 tint = car.Stage switch
        {
            1 => new(1.34f, 1.26f, .83f, 1),
            2 => new(1.26f, .88f, .56f, 1),
            4 => new(1.19f, 1.14f, .76f, 1),
            _ => new(.86f, 1.02f, .88f, 1)
        };
        for (int side = -1; side <= 1; side += 2)
        for (int k = 0; k < count; k++)
        {
            float offset = (k + R()) * 100 / count;
            float s = start + offset;
            float opening = Sin(.014f * s + 1.5f * side) + .51f * Sin(.032f * s + 2 * car.Stage);
            float d = hood ? 23 + 66 * Pow(R(), 1.5f) : 26 + 43 * R();
            if (car.Stage == 1 && (side * AltaBank(s) > 0 || k % 3 == 0)) continue;
            if (opening < -.58f && d < 67 && s > 105) continue;
            int row = Math.Min(9, (int)(offset / 10)), index = 2 * row + (side + 1) / 2;
            if (hood && d > float.Lerp(widths[index], widths[index + 2], offset / 10 - row) - 3) continue;
            float x = d * side, ratio = .58f + .59f * R() + .13f * Sin(.106f * s);
            float extent = ratio * (.78f + R() * .45f);
            float shade = .59f + .49f * R();
            float yaw = R() * Tau;
            if (hood && !KeepPlant(start + k, side, 9)) continue;
            Vector3 basePoint = MapPoint(At(s, x, Rise(s, x) - .58f));
            trees.Add(new(CreateScale(extent, ratio, extent) * CreateRotationY(yaw) * CreateTranslation(basePoint),
                tint * new Vector4(shade, shade, shade, 1)));
        }
        return new(new Batch(Timberline.Value, [.. trees])
            { Passes = RenderPass.Color, Layers = 4, StaticTransforms = true }, widths, car.Stage == 1 ? null : GrowStand(start));
    }

    // End rows have the identical positions, normals and texture coordinates
    // as the detailed road. Inside, retain the crown, shoulders and hillside
    // cut, joining the two grids with fans at their shared columns.
    static readonly int[] trailColumns = [0, 7, 14], hillColumns = [0, 5, 8, 10, 12, 13, 14, 15];
    static readonly Lazy<uint[]> trailFaces = new(() => HorizonFaces(false)), hillFaces = new(() => HorizonFaces(true));
    static int HorizonCount(bool bank) => bank ? bankCross.Length * 2 + 9 * hillColumns.Length
        : roadCross.Length * 2 + 9 * trailColumns.Length;

    static uint[] HorizonFaces(bool bank)
    {
        int width = bank ? bankCross.Length : roadCross.Length;
        List<uint> faces = [];
        for (int side = bank ? -1 : 0; side <= (bank ? 1 : 0); side += 2)
        {
            int[] cols = bank ? hillColumns : trailColumns;
            int Column(int k) => side < 0 ? width - 1 - cols[cols.Length - k - 1] : cols[k];
            int first = side > 0 ? HorizonCount(true) : 0;
            for (int row = 0; row < 10; row++)
            {
                int n = row == 0 ? width : cols.Length, m = row == 9 ? width : cols.Length;
                for (int a = 0, b = 0; a < n - 1 || b < m - 1;)
                {
                    uint u = (uint)(first + a), v = (uint)(first + n + b);
                    if (b == m - 1 || a < n - 1 && (row == 0 ? a + 1 : Column(a + 1)) <= (row == 9 ? b + 1 : Column(b + 1)))
                    {
                        faces.AddRange([u, u + 1, v]);
                        a++;
                    }
                    else
                    {
                        faces.AddRange([u, v + 1, v]);
                        b++;
                    }
                }
                first += n;
            }
        }
        return [.. faces];
    }

    Batch[] HorizonGround(int start, float[] widths)
    {
        bool hood = car.Stage >= 3;
        var path = new Vertex[HorizonCount(false)];
        var banks = new Vertex[2 * HorizonCount(true)];
        for (int side = -1; side <= 1; side++)
        {
            var columns = side == 0 ? trailColumns : hillColumns;
            var cross = side == 0 ? roadCross : bankCross;
            var target = side == 0 ? path : banks;
            int at = side > 0 ? HorizonCount(true) : 0;
            var seam = new Vertex[cross.Length];
            GroundRows(start, side, seam, 0, 1);
            seam.CopyTo(target, at);
            at += seam.Length;
            for (int row = 1; row <= 9; row++)
            {
                int s = start + row * 10;
                float width = widths[2 * row + (side + 1) / 2];
                Vector4 p = hood ? Traverse(car.Stage, s) : default;
                float pitch = .5f * (Height(s + 1) - Height(s - 1));
                Vector3 normal = Vector3.Normalize(new(-Sin(p.W) * pitch, 1, Cos(p.W) * pitch));
                for (int j = 0; j < columns.Length; j++)
                {
                    float d = cross[columns[side < 0 ? columns.Length - 1 - j : j]];
                    float x = side == 0 ? d : d * side;
                    if (hood && side != 0 && d > 7)
                        x = side * (7 + (width - 7) * (d - 7) / (width - 7 + (155 - width) * (d - 7) / 148));
                    Vector3 pos = MapPoint(At(s, x, Rise(s, x)));
                    if (hood && d > 94) pos.Y -= 160 * Pow((d - 94) / 61, 2.25f);
                    Vector2 uv = side != 0 ? new(pos.X / 5, (hood ? pos.Z : s) / 5)
                        : car.Stage == 2 ? new(x / 3.7f, s / 3.7f) : new(.5f + x / 9.1f, s / 9.1f);
                    Vector4 tint = side == 0 ? new(.99f, .95f, .88f, 1) : car.Stage switch
                    {
                        1 => new(.50f, .48f, .28f, 1),
                        2 => new(.59f, .47f, .22f, 1),
                        _ => new(.39f, .54f, .35f, 1)
                    };
                    target[at++] = new(pos, normal, tint, uv);
                }
            }
            GroundRows(start + 100, side, seam, 0, 1);
            seam.CopyTo(target, at);
        }
        Batch Strip(Vertex[] vertices, bool road)
        {
            var mesh = new Mesh(vertices, road ? trailFaces.Value : hillFaces.Value)
            {
                Maps = road ? car.Stage switch { 1 => asphalt, 2 => mud, _ => roadMap } : bankMap,
                Material = new PbrMaterial(Vector4.One, 0, road ? .74f : .9f),
                Uv1 = new Vector2[vertices.Length]
            };
            return new(mesh, MountainOrigin) { Passes = RenderPass.Color, Layers = 4 };
        }
        return [Strip(path, true), Strip(banks, false)];
    }

    // All cells use the same masked pine mesh. Keep whole cells and background
    // groves in one buffer, so a single tree crossing its LOD threshold only
    // repacks the smaller group of individual crowns.
    SceneryGroup? horizonCards, transitionCards;
    readonly List<Batch> farBanks = [];
    void DistantPass(Scene scene, int first, int last, int near, int far, float s, int distanceLimit, float behind, float detail)
    {
        if (forestStage != car.Stage)
        {
            forestRoad.Clear();
            forestStage = car.Stage;
        }
        if (forestRoad.Count > 16)
            foreach (int cell in forestRoad.Keys)
                if (cell < first - 1 || cell > last + 1) forestRoad.Remove(cell);

        // Split new work across the preceding cell, well before the meshes
        // and packed tree instances need to be uploaded to the renderer.
        float gap = (last + 1) * 100 - s - distanceLimit;
        if (s > 0 && last < Length / 100 + 1 && gap < 86)
        {
            var next = ForestCell(last + 1);
            if (gap < 59) next.Ground ??= HorizonGround((last + 1) * 100, next.Widths);
        }
        bool probe = scene.LiveReflections.Count > 0 && scene.LiveReflections[0].Size == 64;
        for (int i = first; i <= last; i++)
        {
            var land = ForestCell(i);
            var horizon = horizonCards ??= new(land.Pines);
            if (land.Pines.Instances.Length != 0) IncludeScenery(horizon, land.Pines.Instances);
            if (land.Trees != null)
                DrawStand(land.Trees, i * 100, s, behind, detail, horizon, transitionCards ??= new(land.Pines), probe);
            if (i >= near && i <= far) continue;
            var ground = land.Ground ??= HorizonGround(i * 100, land.Widths);
            scene.Batches.Add(ground[0]);
            farBanks.Add(ground[1]);
        }
        scene.Batches.AddRange(farBanks);
        farBanks.Clear();
    }
}
