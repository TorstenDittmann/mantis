using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame
{
    static readonly Vector4 Snow = new(.95f, .91f, .78f, 1), Ember = new(1, .09f, .015f, 1),
        Coal = new(.024f, .031f, .038f, 1), Pine = new(.042f, .136f, .091f, 1);
    // Build on approach. The section seed and draw order are identical on a seek.
    sealed record RoadStrip(float At, Batch Near, Mesh? Middle, Mesh? Far, float Radius, float Margin,
        BatchBounds? DetailBounds = null)
    {
        public readonly float MiddleAt = Middle != null && DetailBounds != null ? 27 + 6 * Sin(At) : 34;
        public SceneryGroup? LastGroup;
    }
    sealed class RoadSection
    {
        public readonly Batch[][]?[] closeScenery = new Batch[5][][];
        public readonly List<RoadStrip> roadside = [];
        public Batch[] fixedParts = [];
        public StaticGeometry visible = null!;
        public IEnumerator<bool>? pending;

        public void Advance(bool finish)
        {
            if (pending == null) return;
            while (pending.MoveNext())
                if (!finish) return;
            pending.Dispose();
            pending = null;
        }
    }
    RoadSection?[] sections = null!;
    Func<int, RoadSection> prepareSection = null!;
    Func<int, Batch[][]> prepareVerge = null!;
    readonly Dictionary<string, Mesh> scans = [];
    List<LiveReflection> routeLight = null!;
    LiveReflection? mountainProbe;
    int probeStage = -1, probeCell = -1;
    LiveReflection Probe(int cell)
    {
        if (car.Stage < 3 || cell == 0) return routeLight[Math.Min(cell, routeLight.Count - 1)];
        // The boxes are world-aligned. Cover both axes as a route doubles
        // back through a valley, retaining only the current captured cell.
        if (probeCell != cell || probeStage != car.Stage)
        {
            probeCell = cell;
            probeStage = car.Stage;
            mountainProbe = new LiveReflection(MapPoint(At(cell * LightSpacing, 0, 1.38f)),
                new(16, 4, 16), 1.8f, 64) { Layers = 1, Intensity = 1.1f };
        }
        return mountainProbe!;
    }
    const int LightSpacing = 32;
    static readonly DaySkySettings SunPath = new() { Ground = new(.125f, .111f, .083f), Latitude = 44, DayOfYear = 256, North = .38f };
    // Solar time and cloud cover are fixed for each event. Solve the sky
    // once, retaining that event's irradiance tables and environment map.
    readonly DaySky.Frame?[] daylight = new DaySky.Frame?[Names.Length];
    DaySky.Frame SkyFor(int stage) => daylight[stage] ??= stage switch
    {
        1 => new DaySky(SunPath with { Latitude = 43, DayOfYear = 192, North = .19f,
            Ground = new(.199f, .149f, .091f) }).At(16.47, new SkyWeather(.084f, .117f)),
        2 => new DaySky(SunPath).At(16, new SkyWeather(.32f, .12f)),
        4 => new DaySky(SunPath with { Latitude = 45.37f, DayOfYear = 241, North = -.22f,
            Ground = new(.113f, .121f, .082f) }).At(16.82, new SkyWeather(.113f, .084f)),
        5 => new DaySky(SunPath with { Latitude = 45.37f, DayOfYear = 184, North = -.22f,
            Ground = new(.081f, .12f, .076f) }).At(8.14, new SkyWeather(.18f, .094f)),
        3 => new DaySky(SunPath with { Latitude = 45.37f, DayOfYear = 211, North = -.22f,
            Ground = new(.092f, .121f, .104f) }).At(10.32, new SkyWeather(.255f, .028f)),
        _ => new DaySky(SunPath).At(15.42, new SkyWeather(.13f, .23f))
    };
    readonly Hud hud = new(640, 360);
    Typeface face = null!, headline = null!, ui = null!;
    ModelScene body = null!, coupe = null!, wheel = null!;
    Mesh dust = null!;

    static Mesh Paint(Solid solid) => solid.With(new(Vector4.One, 0, .79f));
    Vector3 At(float s, float x, float y) => new(Road(s) + x, Height(s) + y, -s);

    static SurfaceMaps Surface(string name) => new(Film(name), Film(name + "-height"));

    static float Rough(float s, float x) => (.008f + .012f * Math.Clamp(Abs(x) - 3, 0, 1)) * (Sin(.85f * s + .77f * x) + .56f * Sin(2.11f * s - 1.7f * x)) + .065f * Pow(Max(0, Sin(s * .071f)), 14) * Sin(s * .77f);
    float Rise(float s, float x)
    {
        float rise = Rise(s, x, car.Stage);
        if (car.Stage < 3 || Abs(x) <= 14) return rise;
        // Blend the cut into the sampled side slope of the valley.
        var p = Traverse(car.Stage, s);
        Vector3 v = ProjectPoint(p, x, 0);
        float u = Math.Clamp(HoodOrigin.X + v.X / HoodStep, 0, 510);
        float w = Math.Clamp(HoodOrigin.Y + v.Z / HoodStep, 0, 510);
        int i = (int)u, j = (int)w;
        float a = float.Lerp(HeightAt(i, j), HeightAt(i + 1, j), u - i);
        float b = float.Lerp(HeightAt(i, j + 1), HeightAt(i + 1, j + 1), u - i);
        float grade = float.Lerp(a, b, w - j) - 1100 - p.Z;
        float weight = Math.Clamp((Abs(x) - 14) / 65, 0, 1);
        return rise + weight * grade + weight * 1.9f * Sin(.076f * s + x * .14f);
    }
    static float Rise(float s, float x, int stage)
    {
        float d = Abs(x);
        if (stage == 1) return AltaRise(s, x);
        if (stage >= 3 && d >= 10) return HoodRise(stage, s, x);
        float rise = Rough(s, x) + Max(0, d - 6) * (.28f + .15f * Sin(.034f * s + x * .09f) + .075f * Cos(.16f * s))
            + Max(0, d - 25) * (.39f + .24f * Sin(.026f * s + x * .019f) + .065f * Sin(.24f * s))
            - .035f * Exp(-12 * (d - 1) * (d - 1));
        return stage >= 3 && d > 6 ? float.Lerp(rise, HoodRise(stage, s, x), (d - 6) * .25f) : rise;
    }

    static readonly float[] roadCross = [-4.55f, -4.1f, -3.8f, -2, -1.4f, -1, -.6f, 0, .6f, 1, 1.4f, 2, 3.8f, 4.1f, 4.55f];
    static readonly float[] bankCross = [4.55f, 5, 6, 7, 8, 10, 13, 17, 24, 32, 45, 58, 74, 95, 125, 155];
    static readonly uint[] roadTriangles = StripIndices(roadCross.Length), bankTriangles = BothBanks();
    static uint[] BothBanks()
    {
        var side = StripIndices(bankCross.Length);
        uint offset = (uint)(101 * bankCross.Length);
        return [.. side, .. side.Select(i => i + offset)];
    }

    static uint[] StripIndices(int columns)
    {
        var indices = new uint[600 * (columns - 1)];
        int i = 0;
        uint n = (uint)columns;
        for (uint row = 1; row <= 100; row++)
            for (uint j = 1; j < n; j++)
            {
                uint k = row * n + j;
                indices[i++] = k - n - 1;
                indices[i++] = k - n;
                indices[i++] = k;
                indices[i++] = k - n - 1;
                indices[i++] = k;
                indices[i++] = k - 1;
            }
        return indices;
    }

    // Cross-sections share their end rows. Darker wheel tracks fade into the loose shoulders.
    void GroundRows(int start, int side, Vertex[] vertices, int first, int end, int offset = 0)
    {
        var cross = side == 0 ? roadCross : bankCross;
        int n = cross.Length;
        for (int s = start + first; s < start + end; s++)
        {
            float centre = Road(s), level = Height(s);
            bool hood = car.Stage >= 3;
            var sample = hood ? Traverse(car.Stage, s) : default;
            float width = hood && side != 0 ? BankWidth(sample, s, side) : 155;
            float wander = .22f * Sin(.154f * s) + .108f * Cos(.45f * s);
            float slope = Slope(s), gradient = Height(s + .5f) - Height(s - .5f);
            for (int j = 0; j < n; j++)
            {
                float x = side < 0 ? -cross[n - j - 1] : cross[j], d = Abs(x);
                x += Math.Clamp((d - 3.8f) * 2, 0, 1) * (.24f * Sin(s * .77f + x) + .11f * Sin(s * 2.5f))
                    * (car.Stage == 1 ? .115f : 1);
                if (hood && d > 7) x = side * (7 + (width - 7) * (d - 7) / (width - 7 + (155 - width) * (d - 7) / 148));
                float rise = Rise(s, x);
                Vector3 normal = default;
                if (j == 0 || j == n - 1 || s == start || s == start + 100)
                {
                    // At a shared edge both neighbours use the same world samples.
                    float dx = Rise(s, x + .5f) - Rise(s, x - .5f);
                    float dz = gradient + Rise(s + .5f, x) - Rise(s - .5f, x) - slope * dx;
                    normal = Vector3.Normalize(new(-dx, 1, dz));
                }
                Vector2 uv;
                Vector3 tint;
                if (side == 0)
                {
                    float rut = d - 1 - .113f * Sin(s * .34f + x) - .154f * Sin(s * .083f);
                    if (car.Stage is 0 or >= 3)
                    {
                        float weight = 1 - d * d / (4.55f * 4.55f);
                        uv = new(.5f + (cross[j] + weight * wander) / 9.1f, (s + .32f * Sin(s * .54f) + .12f * Sin(2 * x + s * .22f)) / 9.1f);
                        tint = new Vector3(1.065f, 1.009f, .938f) * (1 - .16f * Exp(-4 * rut * rut) + .094f * Sin(.72f * x + .45f * s));
                    }
                    else if (car.Stage == 1)
                    {
                        uv = new(.5f + x / 9.1f, s / 9.1f);
                        float track = 1 - .11f * Exp(-3 * rut * rut) + .035f * Sin(x * 1.13f + .28f * s);
                        var tintRoad = Vector3.Lerp(Vector3.One, new(1.52f, 1.29f, 1.022f),
                            Math.Clamp((d - 3.9f) * 1.5f, 0, 1));
                        tint = tintRoad * track;
                    }
                    else
                    {
                        float track = 1 - .42f * Exp(-6 * rut * rut) + .086f * Sin(s * .16f + 2.3f * x) * Cos(s * .47f + x);
                        uv = new(x / 3.7f + .063f * Sin(.29f * s), s / 3.7f + .048f * Sin(1.33f * x + .2f * s));
                        tint = new Vector3(1.17f, 1.07f, .96f) * track;
                    }
                }
                else
                {
                    uv = new((centre + x) / 5, s / 5f);
                    float stratum = .5f + .24f * Sin(.17f * s + .83f * x) + .26f * Cos(.36f * s - .54f * x);
                    float soil = Math.Clamp(.34f + .28f * (d - 6) + (stratum - .5f) * 1.6f, 0, 1);
                    tint = new Vector3(.62f, .77f, .54f) * (.87f + .20f * Sin(x * .79f + s * .37f) * Cos(s * .15f));
                    tint = car.Stage == 1
                        ? Vector3.Lerp(new(1.18f, .919f, .658f), new(.608f, .576f, .347f), soil)
                        : tint * Vector3.Lerp(new(1.15f, .81f, .67f), new(.73f, .86f, .77f), soil);
                }
                if (car.Stage == 2) tint *= new Vector3(1.47f, .86f, .58f);
                float shade = .94f - .24f * Exp(-3 * (d - 4.56f) * (d - 4.56f)) + .06f * Sin(s * .31f + x) + .04f * Sin(s * 1.17f + 3 * x);
                Vector3 pos = new(centre + x, level + rise, -s);
                if (hood)
                {
                    pos = ProjectPoint(sample, x, level + rise);
                    if (d > 94) pos.Y -= 160 * Pow((d - 94) / 61, 2.25f); // Close the back of the bank against the DEM.
                    if (normal != default) normal = Vector3.TransformNormal(normal, CreateRotationY(-sample.W));
                    if (side != 0) uv = new(pos.X / 5, pos.Z / 5);
                }
                vertices[offset + (s - start) * n + j] = new(pos, normal, new(tint * shade, 1), uv);
            }
        }
    }

    static Mesh Ground(Vertex[] vertices, SurfaceMaps map, int side)
    {
        int n = side == 0 ? roadCross.Length : bankCross.Length;
        // Reuse neighbouring samples on the interior, correcting for road curvature.
        for (int start = 0; start < vertices.Length; start += 101 * n)
        for (int row = 1; row < 100; row++)
            for (int i = start + row * n + 1; i < start + (row + 1) * n - 1; i++)
            {
                var across = vertices[i + 1].Position - vertices[i - 1].Position;
                var along = vertices[i + n].Position - vertices[i - n].Position;
                vertices[i] = vertices[i] with { Normal = Vector3.Normalize(Vector3.Cross(across, along)) };
            }
        return new(vertices, side == 0 ? roadTriangles : bankTriangles)
        {
            Material = new PbrMaterial(Vector4.One, 0, side == 0 ? .74f : .9f), Maps = map, Uv1 = new Vector2[vertices.Length]
        };
    }

    readonly Mesh?[] gateSigns = new Mesh[4];
    Assets? library;
    SurfaceMaps? cockpitFinish;
    SurfaceMaps? roadMap, bankMap, asphalt, mud;
    int built = -1;
    Mesh plate = null!, logo = null!, mist = null!;
    static Mesh DustCard()
    {
        const int dim = 128;
        var rgba = new byte[dim * dim * 4];
        for (int y = 0; y < dim; y++)
            for (int x = 0; x < dim; x++)
            {
                float u = x / 63.5f - 1, v = y / 63.5f - 1;
                float turbulence = Sin(8 * u + 3 * Cos(7 * v)) * Sin(11 * v + 4 * u) + .56f * Cos(21 * v - 17 * u + 3 * Sin(17 * u));
                float density = Max(0, 1 - u * u - v * v);
                int i = 4 * (y * dim + x);
                rgba[i] = rgba[i + 1] = rgba[i + 2] = 255;
                rgba[i + 3] = (byte)Math.Clamp(density * density * (183 + 59 * turbulence), 0, 255);
            }
        // CreateBillboard points local -Z at the camera. Match the single-sided
        // transparent pipeline already prepared for the glazing and body dirt.
        // A round outline avoids shading the fully transparent corners of
        // every overlapping dust layer as it passes the chase camera.
        const int sides = 16;
        var vertices = new Vertex[sides];
        var indices = new uint[3 * (sides - 2)];
        for (int i = 0; i < sides; i++)
        {
            var (y, x) = SinCos(-Tau * i / sides);
            vertices[i] = new(new(x, y, 0), -Vector3.UnitZ, Vector4.One, new(.5f + .5f * x, .5f + .5f * y));
            if (i < 2) continue;
            indices[3 * (i - 2) + 1] = (uint)i - 1;
            indices[3 * (i - 2) + 2] = (uint)i;
        }
        return new(vertices, indices)
        {
            Material = new PbrMaterial(Vector4.One, 0, 1),
            Maps = new SurfaceMaps(new TextureMap(new Atlas(dim, dim, rgba)), Alpha: AlphaMode.Blend),
            Uv1 = new Vector2[sides]
        };
    }

    Mesh[,]? spectators;
    static Mesh[,] ReadStand()
    {
        using var data = new BinaryReader(Assets.Open(typeof(ProjectGame).Assembly, "stands.bin")!);
        int count = data.ReadInt32();
        var models = new Mesh[count, 2];
        for (int i = 0; i < count; i++)
        {
            var maps = new SurfaceMaps(Film("fan-" + data.ReadString()), DoubleSided: true);
            for (int row = 0; row < 2; row++)
            {
                var verts = new Vertex[data.ReadInt32()];
                var indices = new uint[data.ReadInt32()];
                Vector3 Read() => new(data.ReadSingle(), data.ReadSingle(), data.ReadSingle());
                for (int j = 0; j < verts.Length; j++)
                {
                    Vector3 p = Read(), normal = Read();
                    verts[j] = new(p, normal, Vector4.One, new(data.ReadSingle(), data.ReadSingle()));
                }
                for (int j = 0; j < indices.Length; j++) indices[j] = data.ReadUInt16();
                models[i, row] = Geometry.RemoveDegenerateTriangles(new Mesh(verts, indices)
                {
                    Material = new PbrMaterial(Vector4.One, 0, .84f),
                    Maps = maps,
                    Uv1 = new Vector2[verts.Length]
                });
            }
        }
        return models;
    }

    // Keep the start and its builders when the player changes stage. Drop
    // later sectors so a round trip through the menu cannot pin three routes.
    sealed record PassStart(RoadSection?[] Sections, List<LiveReflection> Probes,
        Func<int, RoadSection> Section, Func<int, Batch[][]> Verge);
    readonly PassStart?[] starts = new PassStart?[Names.Length];

    // Stage starts share immutable geometry. Each route keeps its own
    // section builders and transforms.
    Mesh? box, trunk, post, truss, board, arrow, tower, seats, roof, rail, cable;
    Mesh? beacon, bolt, chip, hoop, grass, railSteel, wood, cutEnd;

    void BuildPass()
    {
        if (built >= 0) Array.Clear(sections, 5, sections.Length - 5);
        built = car.Stage;
        if (starts[built] is { } cached)
        {
            (sections, routeLight, prepareSection, prepareVerge) = cached;
            return;
        }
        sections = new RoadSection?[Length / 100 + 3];
        routeLight = [];
        for (int s = 0; s <= (car.Stage >= 3 ? 0 : Length + LightSpacing); s += LightSpacing)
            routeLight.Add(new LiveReflection(MapPoint(At(s, 0, 1.38f)), new(6, 3, 16), 1.8f, 64) { Layers = 1, Intensity = 1.1f });
        var assembly = typeof(ProjectGame).Assembly;
        var assets = library ??= Assets.Load(assembly);
        roadMap ??= new SurfaceMaps(Film("forest-track"), Film("forest-normal"));
        bankMap ??= Surface("moss");
        bool alta = car.Stage == 1, hood = car.Stage >= 3;
        var roadSurface = car.Stage switch { 1 => asphalt ??= Surface("asphalt"), 2 => mud ??= Surface("mire"), _ => roadMap };
        var verge = bankMap;
        var meadow = assets.Scene("meadow");
        var tuft = assets.Scene("tuft");
        var maple = assets.Scene("maple");
        var plane = assets.Scene("plane");
        var barn = assets.Scene("barn");
        var forest = assets.Scene("forest");
        Mesh Scan(string id)
        {
            if (scans.TryGetValue(id, out var loaded)) return loaded;
            var mesh = forest.Primitives.First(p => p.MeshName == id).Mesh;
            bool fir = id.StartsWith("fir-", StringComparison.Ordinal);
            if (!fir && !id.StartsWith("fern-", StringComparison.Ordinal)) return mesh;
            var leaf = mesh.Material!.Value with
            {
                Translucency = fir ? new(.18f, .26f, .091f) : new(.35f, .45f, .14f),
                TranslucencyDepth = fir ? .4f : .2f
            };
            var verts = mesh.Vertices.ToArray();
            for (int i = 0; i < verts.Length; i++)
            {
                var v = verts[i];
                if (fir && (v.UV.X >= .5f || v.UV.Y >= .5f)) continue;
                float ambient = Max(.05f, v.Color.X);
                float shade = (.75f + .43f * ambient) * (.46f + .54f * ambient);
                verts[i] = v with { Color = new(shade * .94f, shade, shade * .87f, v.Color.W) };
            }
            // Preserve thin needle clusters when the GPU samples smaller mip levels.
            return scans[id] = new Mesh(verts, mesh.Indices)
            {
                Material = leaf,
                Uv1 = mesh.Uv1,
                Maps = mesh.Maps! with { Cutoff = fir ? .245f : .33f }
            };
        }
        Mesh[] trees = [Scan("fir-tall-2"), Scan("fir-wide-1"), Scan("fir-young-1")];
        Mesh[] far = [Scan("fir-tall-3"), Scan("fir-wide-3"), Scan("fir-bare-3")];
        var fern = Scan("fern-large-1");
        var stone = Scan("mossy-0-1");
        var stump = Scan("stump-1");
        var font = assets.Font("race");
        plate ??= Paint(Solid.Text("RX  07", font, .108f, .006f, true));
        logo ??= Paint(Solid.Text("REDLINE", font, .127f, .008f, true));
        mist ??= DustCard();
        face ??= new(new FontFamily(font));
        headline ??= new(new FontFamily(assets.Font("display")));
        ui ??= new(new FontFamily(assets.Font("ui")));
        var alloy = Finishes.Find(assembly, "alloy");
        var rubber = Finishes.Find(assembly, "rubber");
        enamel ??= FabricMap("flake");
        weave ??= FabricMap("twill");
        var finish = new SurfaceMaps(enamel, alloy?.Normal);
        var twill = new SurfaceMaps(weave, rubber?.Normal);
        cockpitFinish = twill;
        (SurfaceMaps?, float) Coat(ModelPrimitive p) => p.MaterialName switch
        {
            "Smoke" or "Ruby" or "Lens" => (null, 1),
            "Graphite" => (twill, .2425f),
            _ => (finish, .4875f)
        };
        body ??= assets.Scene("lynx").WithFinish(Coat);
        coupe ??= assets.Scene("kestrel").WithFinish(Coat);
        wheel ??= assets.Scene("wheel").WithFinish(p => (p.MaterialName == "Rubber" ? rubber : alloy, .46f));
        dust ??= Paint(Solid.Icosphere(1, 1));
        box ??= Paint(Solid.Box(Vector3.One));
        trunk ??= Paint(Solid.Cylinder(.19f, 5, 8));
        post ??= Paint(Solid.Capsule(.068f, 1.1f, 8, 3));
        var rock = Scan("mossy-3-1");
        var boulder = Scan("mossy-2-1");
        truss ??= Solid.Cylinder(.039f, 1, 8).With(new(new(.45f, .46f, .48f, 1), .82f, .37f));
        board ??= Paint(Solid.RoundedBox(new(10.6f, 1.62f, .25f), .11f));
        arrow ??= Paint(Solid.Extrude(Outline.Polygon([new(-.36f,-.38f),new(.05f,-.38f),new(.37f,0),
            new(.05f,.38f),new(-.36f,.38f),new(-.04f,0)]), .04f));
        tower ??= Paint(Solid.SpiralStairs(27, .26f, 1, .19f, 450));
        var fans = spectators ??= ReadStand();
        seats ??= Paint(Solid.Stairs(6, 12, .39f, .7f));
        roof ??= Paint(Solid.Plane(4, 4));
        rail ??= Paint(Solid.Sweep(Outline.Rectangle(.12f, .12f),
            Curve.Through([new(-6, 0, 0), new(0, .12f, 0), new(6, 0, 0)])));
        cable ??= Paint(Solid.Tube(Curve.Through([new(-6, 0, 0), new(0, -.55f, 0), new(6, 0, 0)]), .04f));
        beacon ??= Paint(Solid.Sphere(.25f, 12, 8));
        bolt ??= Paint(Solid.Icosphere(1, 0));
        chip ??= Gravel();

        var mediumPine = Scan("fir-wide-2");
        var mediumYoung = Scan("fir-young-2");
        var sapling = Scan("fir-young-3");
        hoop ??= Paint(Solid.Torus(1.7f, .085f));
        grass ??= Sedge();
        // W-beam with two folded crests and returned edges.
        railSteel ??= Solid.Extrude(Outline.Polygon([
            new(-.044f,-.159f),new(.044f,-.115f),new(.044f,-.079f),new(-.023f,-.019f),
            new(-.023f,.019f),new(.044f,.079f),new(.044f,.115f),new(-.044f,.159f),
            new(-.05f,.148f),new(.032f,.109f),new(.032f,.084f),new(-.035f,.024f),
            new(-.035f,-.024f),new(.032f,-.084f),new(.032f,-.109f),new(-.05f,-.148f)]), 1)
            .With(new(new(.243f, .264f, .278f, 1), .64f, .41f));
        wood ??= Solid.Cylinder(.22f, 5, 12).With(new(new(.19f, .082f, .029f, 1), 0, .96f));
        cutEnd ??= Paint(Solid.Cylinder(.197f, .012f, 12));
        var ridge = Scan("mossy-4-1");
        if (alta)
        {
            altaFlag ??= Tricolour();
            pennants ??= Bunting();
            farmstead ??= HillHouse();
            rivola ??= SponsorBoard(font, true);
            cenero ??= SponsorBoard(font, false);
        }
        void Place(ModelScene model, Vector3 point, float scale, float yaw, Vector4 tint, Dictionary<Mesh, List<Instance>> target)
        {
            var at = CreateScale(scale) * CreateRotationY(yaw) * CreateTranslation(point);
            foreach (var part in model.Primitives)
            {
                // Only the crown changes colour with the season.
                if (model == maple && part.MeshName == (car.Stage == 2 ? "leaves_lod2" : "leaves_autumn_lod2")) continue;
                var colour = part.MeshName is "trunk_lod2" or "branches_lod2" ? new Vector4(.66f, .56f, .46f, 1) : tint;
                if (!target.TryGetValue(part.Mesh, out var group)) target[part.Mesh] = group = [];
                group.Add(new(model.Nodes[part.NodeIndex].World * at, colour));
            }
        }
        // Small stones and individual tufts are only built once their own 20 m
        // strip enters view. Their seed never depends on the direction of travel.
        prepareVerge = strip =>
        {
            var seed = new Random(7193 + strip + car.Stage * 5821);
            // Keep the original per-20 m random sequence and placements, but
            // admit stones and individual blades in smaller groups on approach.
            return [VergeHalf(strip, 0, seed), VergeHalf(strip, 10, seed)];
        };
        Batch[] VergeHalf(int strip, int first, Random seed)
        {
            Dictionary<Mesh, List<Instance>> near = [];
            var stones = new Instance[10 * 2 * 7];
            int count = 0;
            Vector4 tint = car.Stage switch { 1 => new(1.58f, 1.035f, .522f, 1), 2 => new(.89f, .58f, .27f, 1), _ => new(.56f, .69f, .37f, 1) };
            for (int j = first; j < first + 10; j++)
            {
                float s = strip + j;
                for (int side = -1; side <= 1; side += 2)
                {
                    float d = side * (4.31f + seed.NextSingle() * 1.45f);
                    if (j % 3 != 1)
                    {
                        float scale = .74f + seed.NextSingle() * .81f;
                        if (!hood || KeepPlant((int)s, side, 0))
                            Place(j % 8 == 0 ? meadow : tuft, At(s, d, Rise(s, d) - .034f), scale, s * 1.7f, tint, near);
                    }
                    for (int n = 0; n < 7; n++)
                    {
                        float edge = side * ((alta ? 4.18f : 3.73f) + seed.NextSingle() * 1.12f);
                        float at = s + seed.NextSingle();
                        float radius = .012f + seed.NextSingle() * .047f;
                        stones[count++] = new(CreateScale(radius * 1.42f, radius * .53f, radius) * CreateRotationY(at) * CreateTranslation(At(at, edge, Rise(at, edge) + .006f)), alta ? new(.37f, .286f, .193f, 1) : new(.22f, .175f, .115f, 1));
                    }
                }
            }
            var batches = new Batch[near.Count + 1];
            batches[0] = new(chip, stones) { StaticTransforms = true, Layers = 4, Passes = RenderPass.Color };
            int slot = 1;
            foreach (var (mesh, group) in near)
                batches[slot++] = new(mesh, [.. group]) { StaticTransforms = true, Layers = 4, ShadowCascades = 1 };
            if (hood)
                foreach (var batch in batches) MapInstances(batch.Instances);
            return batches;
        }
        prepareSection = start =>
        {
            RoadSection section = new();
            section.pending = BuildSection(start, section);
            return section;
        };
        starts[built] = new(sections, routeLight, prepareSection, prepareVerge);
        // Pause between rows, roadside groups and the larger gate assets. On a
        // direct seek the caller exhausts the very same steps in the same order.
        IEnumerator<bool> BuildSection(int start, RoadSection section)
        {
            var rng = SectionSeed(car.Stage, start);
            var cover = new Random(3669 + start);
            Dictionary<Mesh, List<Instance>> groups = new();
            Dictionary<Mesh, List<Instance>> mapped = new();
            void Add(Mesh mesh, Vector3 pos, Vector4 color, float scale = 1, float yaw = 0, Vector3? size = null)
            {
                if (!groups.TryGetValue(mesh, out var list)) groups[mesh] = list = [];
                list.Add(new(CreateScale(size ?? new Vector3(scale)) * CreateRotationY(yaw) * CreateTranslation(pos), color));
            }
            void Beam(Vector3 a, Vector3 b, Mesh material, float width, float height, Vector4 tint)
            {
                if (hood)
                {
                    a = MapPoint(a);
                    b = MapPoint(b);
                }
                var segment = b - a;
                float length = segment.Length();
                var z = segment / length;
                var x = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, z));
                var y = Vector3.Cross(z, x);
                var transform = CreateScale(width, height, length + .033f) * new Matrix4x4(
                    x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1) * CreateTranslation((a + b) * .5f);
                if (!groups.TryGetValue(material, out var list)) groups[material] = list = [];
                if (hood)
                {
                    // Beams already have their two world-space end points.
                    // Store separately from the local posts and trim.
                    if (!mapped.TryGetValue(material, out var beams)) mapped[material] = beams = [];
                    beams.Add(new(transform, tint));
                }
                else list.Add(new(transform, tint));
            }
            void Timber(Mesh mesh, Vector3 at, float angle)
            {
                if (!groups.TryGetValue(mesh, out var list)) groups[mesh] = list = [];
                list.Add(new(CreateRotationX(PI / 2) * CreateRotationY(angle) * CreateTranslation(at), mesh == wood ? Vector4.One : new(.52f, .305f, .14f, 1)));
            }
            // Both banks have the same material. Build into a single buffer
            // without joining the two edges across the road.
            for (int surface = 0; surface <= 1; surface++)
            {
                var vertices = new Vertex[101 * (surface == 0 ? roadCross.Length : 2 * bankCross.Length)];
                for (int side = -surface; side <= surface; side += 2)
                for (int row = 0; row < 101; row += 14)
                {
                    GroundRows(start, side, vertices, row, Math.Min(101, row + 14), side > 0 ? 101 * bankCross.Length : 0);
                    yield return true;
                }
                Add(Ground(vertices, surface == 0 ? roadSurface : verge, surface), default, Vector4.One);
                yield return true;
            }
            Mesh? markings = null;
            if (alta)
            {
                markings = AsphaltPaint(start);
                Add(markings, default, Vector4.One);
                yield return true;
            }
            HoodAdd placeHood = Add;
            for (int s = start; s < start + 100; s++)
                for (int side = -1; side <= 1; side += 2)
                {
                    if (hood) HoodFurniture(s, side, font, placeHood);
                    float edge = Barrier(s, side, car.Stage), next = Barrier(s + 1, side, car.Stage);
                    Vector3 a = At(s, edge, Rise(s, edge)), b = At(s + 1, next, Rise(s + 1, next));
                    bool steel = Abs(edge) < 9.64f || Abs(next) < 9.64f;
                    if (alta)
                    {
                        // Low, solid parapets leave the outside of a bend open
                        // to the valley. Paint the exposed faces at the apex.
                        var stripe = ((s + 2048) / 2) % 2 == 0 ? new Vector4(.752f, .032f, .009f, 1) : Snow;
                        var tintRail = steel ? stripe : new Vector4(.373f, .338f, .271f, 1);
                        Beam(a + Vector3.UnitY * .294f, b + Vector3.UnitY * .294f, box, .307f, .667f, tintRail);
                        if (s % 4 == 0)
                            Add(box, a + Vector3.UnitY * .681f, Coal, size: new(.129f, .119f, .199f));
                    }
                    else if (steel)
                    {
                        var first = (side > 0 ? b : a) + Vector3.UnitY * .56f;
                        var second = (side > 0 ? a : b) + Vector3.UnitY * .56f;
                        float patina = .78f + .13f * Sin(.67f * s) + .08f * Sin(2.37f * s);
                        Beam(first, second, railSteel, 1, 1, new(patina, patina, patina, 1));
                        if (s % 2 == 0) Add(bolt, a + new Vector3(-side * .042f, .56f, 0), Coal, size: new(.018f, .021f, .021f));
                        if (s % 4 == 0) Add(box, a + new Vector3(-side * .075f, .56f, 0), Ember, size: new(.028f, .186f, .27f));
                    }
                    else
                    {
                        for (int railIndex = 0; railIndex < 2; railIndex++)
                        {
                            var lift = Vector3.UnitY * (railIndex == 0 ? .45f : .86f);
                            Beam(a + lift, b + lift, box, .10f, .14f, new(.112f, .064f, .032f, 1));
                        }
                    }
                    if (!alta && s % 2 == 0) Add(box, a + new Vector3(side * .09f, .37f, 0), steel ? Coal : new(.124f, .074f, .053f, 1), size: new(.145f, steel ? .73f : 1.26f, .147f));
                    if (!alta && s % 16 == 0 && s > 56 && (!hood || s % 48 == 0))
                    {
                        float off = side * (24 + 8 * Sin(.16f * s));
                        float foot = Min(Rise(s, off), Rise(s, off - 2.7f * side));
                        var basePoint = At(s, off, foot - 1.55f);
                        Add(ridge, basePoint, new(.71f, .83f, .86f, 1), yaw: s, size: new(3.4f, 4.1f + 1.25f * Sin(.065f * s), 3.05f));
                    }
                    if (!alta && s > 0 && s % (hood ? 480 : 120) == 42 && side == (s / 120 % 2 == 0 ? -1 : 1))
                    {
                        float yaw = -Atan(Slope(s));
                        for (int row = 0; row < 4; row++)
                            for (int col = 0; col < 5 - row; col++)
                            {
                                float off = side * (10.4f + .442f * col + row * .221f);
                                Vector3 log = At(s, off, Rise(s, side * 10) + .18f + row * .389f);
                                Timber(wood, log, yaw);
                                Timber(cutEnd, log + Vector3.Transform(Vector3.UnitZ * 2.509f, CreateRotationY(yaw)), yaw);
                            }
                    }
                    if (s % 16 == 0)
                    {
                        Add(post, At(s, side * 4.85f, .46f), Snow);
                        Add(box, At(s, side * 4.85f, .82f), Ember, size: new(.16f, .18f, .16f));
                    }
                    if (s % 9 == 0 && Bend(s) * side < -.315f)
                    {
                        Add(box, At(s, side * 5.4f, .55f), new(.163f, .147f, .124f, 1), size: new(.088f, 1.3f, .088f));
                        Add(box, At(s, side * 5.4f, 1.31f), Coal, size: new(1, 1, .09f));
                        Add(arrow, At(s, side * 5.4f, 1.31f) + new Vector3(0, 0, .07f), new(1, .65f, .018f, 1), 1, side > 0 ? PI : 0);
                    }
                    float k = .65f + rng.NextSingle() * .62f;
                    float d = Tree(s, side, car.Stage);

                    Vector3 Plant(float offset, float y = 0) => At(s, side * offset, Rise(s, side * offset) + y);
                    // Nearby trees share a tint, with smaller differences between
                    // individual crowns. The stage seed and placement stay intact.
                    float patchTone = PatchTone(s, side);
                    Vector4 tint = car.Stage switch
                    {
                        1 => Vector4.Lerp(new(.572f, .615f, .262f, 1), new(1.14f, .946f, .476f, 1), patchTone),
                        2 => Vector4.Lerp(new(1.25f, .85f, .55f, 1), new(1.65f, 1.02f, .41f, 1), patchTone),
                        _ => PineTint(car.Stage, patchTone)
                    };
                    if (alta)
                    {
                        float cut = side * AltaBank(s);
                        // Weathered limestone alternating with dry scrub and
                        // narrow, dark cypresses. Keep a clear view downhill.
                        if (RoadTree(1, s, side))
                        {
                            if (s % 6 == 0)
                                Place(plane, Plant(d, -.28f), k * .64f, s, new(.89f, .927f, .408f, 1), groups);
                            else
                                Add(trees[2], Plant(d, -.23f), tint, yaw: s, size: new(.29f * k, 1.22f * k, .29f * k));
                        }
                        if (cut > .17f && s % 5 == 0)
                        {
                            float off = 13.5f + 1.72f * Sin(s * .178f);
                            float seam = .67f + .32f * Sin(.149f * s + .67f * side);
                            var shale = Vector4.Lerp(new(1.065f, .906f, .772f, 1), new(1.717f, 1.48f, 1.364f, 1), seam);
                            Add(ridge, Plant(off, -1.72f), shale, yaw: .33f * Sin(s),
                                size: new(2.258f * k, 2.9f + 5 * cut * seam, 3.46f));
                            if (s % 10 == 0)
                                Add(ridge, Plant(off + 4, -.74f), shale, yaw: s, size: new(3.184f, 6.11f * k, 3.21f));
                        }
                        if (s % 59 == 0 && cut > -.28f && Abs(s) > 32)
                        {
                            float scale = .92f + .28f * Sin(s);
                            Add(farmstead!, Plant(27, -.37f), Vector4.One, scale, -Atan(Slope(s)) - side * .68f);
                            if (s % 3 == 0) Add(farmstead!, Plant(38, -.7f), new(1, .867f, .716f, 1), scale * 1.18f, -.46f);
                        }
                        if (s % 11 == 0) Add(stone, Plant(6.7f, -.1f), new(1.86f, 1.53f, 1.18f, 1), k * .55f, s);
                        if (s % 19 == 0) Add(boulder, Plant(7, -.12f), new(1.21f, 1.02f, .78f, 1), k * .615f, s);
                        if (s % 4 == 0)
                            Add(fern, Plant(6.6f + 1.46f * Cos(s), -.054f), new(.931f, .665f, .315f, 1), 1.58f * k, s);
                        for (int i = 0; i < 4; i++)
                        {
                            float off = 4.721f + 3.93f * cover.NextSingle();
                            Vector4 tone = Vector4.Lerp(new(.263f, .227f, .067f, 1), new(.733f, .479f, .164f, 1), patchTone);
                            Add(grass, Plant(off, -.014f), tone, (.62f + k) * (.68f + cover.NextSingle()), 2.23f * i + s);
                        }
                        if (s >= 0 && s % 200 is >= 42 and <= 54 && (s / 200 % 2 == 0 ? -1 : 1) == side && s % 4 != 0)
                        {
                            int fan = (s * 7 + s / 4) % fans.GetLength(0);
                            Add(fans[fan, 1], Plant(Abs(edge) + .98f + .22f * Cos(s), -.047f), Vector4.One,
                                .913f + .071f * k, -side * 1.183f);
                        }
                        if (s >= 0 && (s % 200 == 43 || s % 600 is 8 or 22))
                        {
                            var pole = Plant(Abs(edge) + .67f);
                            Add(truss, pole + Vector3.UnitY * 1.93f, Vector4.One, size: new(.82f, 4.12f, .82f));
                            Add(altaFlag!, pole + Vector3.UnitY * 3.95f, Vector4.One, 1, side > 0 ? .35f : 2.878f);
                        }
                        if (s >= 0 && ((s % 600 is 11 or 17 && side > 0) ||
                            (s % 200 is 39 or 57 && (s / 200 % 2 == 0 ? -1 : 1) == side) ||
                            (s % 200 == 136 && (s / 200 % 2 == 0 ? 1 : -1) == side)))
                        {
                            float yaw = -Atan(Slope(s)) - side * 1.074f;
                            float off = Max(7.07f, Abs(edge) + .59f);
                            var foot = Plant(off, .602f);
                            Add(s % 200 is 11 or 39 or 136 ? rivola! : cenero!, foot, Vector4.One, yaw: yaw);
                            Add(box, foot + Vector3.Transform(new Vector3(0, .36f, -.056f), CreateRotationY(yaw)),
                                Coal, yaw: yaw, size: new(3.334f, .787f, .089f));
                            for (int leg = -1; leg <= 1; leg += 2)
                                Add(box, foot + Vector3.Transform(new Vector3(leg * 1.16f, -.441f, -.053f), CreateRotationY(yaw)),
                                    Coal, yaw: yaw, size: new(.069f, 1.183f, .069f));
                        }
                        if (side == 1 && (s - start + 1) % 10 == 0) yield return true;
                        continue;
                    }
                    var species = DrawSpecies(rng, car.Stage, s, side);
                    if (!hood && s % 14 == 0 && s > 20)
                    {
                        var leaves = car.Stage == 2
                            ? Vector4.Lerp(new(1.5f, .38f, .13f, 1), new(1.78f, .8f, .2f, 1), patchTone)
                            : Vector4.Lerp(new(.37f, .57f, .35f, 1), new(.66f, .77f, .31f, 1), patchTone);
                        Place(s % 28 == 0 ? maple : plane, Plant(d, -.35f), k * .95f, s, leaves, groups);
                    }
                    if (s % 300 == 87 && (!hood || s % 1500 == 87 && Abs(Bend(s)) < .17f) && side == (s / 300 % 2 == 0 ? -1 : 1))
                    {
                        float yaw = -Atan(Slope(s));
                        var foundation = Plant(14, -1);
                        Place(barn, foundation, .72f, yaw, new(.79f, .78f, .69f, 1), groups);
                        // The downhill end and loading ramp need a footing where
                        // the ground falls away below the stonework of the scan.
                        Vector4 masonry = new(.075f, .061f, .049f, 1);
                        Add(box, foundation - Vector3.UnitY * 2.55f, masonry, yaw: yaw, size: new(13.05f, 5, 7.28f));
                        Add(box, foundation + Vector3.Transform(new Vector3(0, -2.55f, 5.8f), CreateRotationY(yaw)), masonry,
                            yaw: yaw, size: new(3.56f, 5, 4.35f));
                    }
                    if (s % 4 == 0 && s > 24) Add(stone, Plant(5.75f + .7f * Sin(s), -.14f), Vector4.One, .205f * k, s * .079f);
                    if (s % 11 == 0) Add(stone, Plant(6.7f, -.1f), Vector4.One, k * .55f, s);
                    if (s % 19 == 0) Add(stump, Plant(7, -.12f), Vector4.One, k, s);
                    if (s % 23 == 0) Add(rock, Plant(12, -.47f * k), tint, k * .85f, s);
                    if (s % 3 == 0 && (!hood || KeepPlant(s, side, 1)))
                    {
                        float standAt = 7.8f + 1.86f * Cos(.34f * s);
                        Add(fern, Plant(standAt, -.05f), tint, k * 2.38f, s * .75f);
                        Add(fern, Plant(standAt + 1.28f, -.09f), tint, k * 1.78f, s * .62f);
                    }
                    if (s % 2 == 0 && (!hood || KeepPlant(s, side, 2))) Add(fern, Plant(5.3f + species.Fern * 1.25f), tint, k * 1.5f, s);
                    float patch = .5f + .26f * Sin(.69f * s + side) + .24f * Sin(.17f * s - side);
                    for (int i = 0; i < 3; i++)
                    {
                        float off = 4.83f + 2.3f * cover.NextSingle();
                        var blade = Plant(off, -.02f) + new Vector3(0, 0, cover.NextSingle());
                        var tone = car.Stage switch
                        {
                            >= 3 => new Vector4(.19f, .317f, .131f, 1),
                            2 => new Vector4(.41f, .22f, .064f, 1),
                            _ => new Vector4(.205f, .26f, .073f, 1)
                        };
                        float scale = (.48f + patch) * (.47f + cover.NextSingle());
                        if (!hood || KeepPlant(s, side, 4 + i)) Add(grass, blade, tone, scale, s + i * 2.1f);
                    }
                    if (s % 5 == 0)
                    {
                        float off = 7 + 8 * cover.NextSingle();
                        if (!hood || KeepPlant(s, side, 3)) Add(fern, Plant(off, -.18f), tint, 2.4f * k, s * .113f);
                        if (cover.NextSingle() > .48f)
                            Add(boulder, Plant(off + 2, -.68f * k), tint, yaw: s * .79f, size: new(1.2f * k, .92f * k, k));
                        else
                            Add(sapling, Plant(off + 1.6f, -.28f), tint, k * .54f, s * .3f);
                    }
                    if (side == 1 && (s - start + 1) % 10 == 0) yield return true;
                }
            for (int number = 0; number <= 3; number++)
            {
                int station = GateAt(car.Stage, number);
                if (station < start || station >= start + 100) continue;
                var gate = At(station, 0, 0);
                for (int side = -1; side <= 1; side += 2)
                {
                    var basePoint = gate + new Vector3(side * 5, 0, 0);
                    Add(box, basePoint + new Vector3(0, .45f, 0), Coal, size: new(.84f, .94f, .85f));
                    Add(box, basePoint + new Vector3(0, .91f, 0), Ember, size: new(.85f, .14f, .86f));
                    for (int corner = 0; corner < 4; corner++)
                    {
                        var postAt = basePoint + new Vector3(corner is 0 or 3 ? -.26f : .26f, 0, corner < 2 ? .26f : -.26f);
                        var next = basePoint + new Vector3(corner < 2 ? .26f : -.26f, 0, corner is 0 or 3 ? .26f : -.26f);
                        Add(truss, postAt + Vector3.UnitY * 2.43f, Vector4.One, size: new(1, 3.12f, 1));
                        for (int rung = 0; rung < 6; rung++)
                        {
                            var lower = (rung % 2 == 0 ? postAt : next) + Vector3.UnitY * (.94f + rung * .5f);
                            var upper = (rung % 2 == 0 ? next : postAt) + Vector3.UnitY * (1.44f + rung * .5f);
                            Beam(lower, upper, box, .038f, .038f, new(.31f, .34f, .38f, 1));
                        }
                    }
                }
                Add(board, gate + new Vector3(0, 4.62f, 0), Coal);
                string title = number == 0 ? "REDLINE" : number == 3 ? "FINISH" : $"SPLIT   0{number}";
                Add(gateSigns[number] ??= Paint(Solid.Text(title, font, 1.54f, .07f, true)), gate + new Vector3(0, 4.12f, .19f), Snow);
                yield return true;
                var stand = At(station + 13, -8.2f, .26f);
                Add(seats, stand, Coal, 1, PI / 2);
                for (int row = 0; row < 4; row++)
                    for (int spectator = 0; spectator < 13; spectator++)
                    {
                        int id = row * 13 + spectator + station;
                        if (id % 7 == 0) continue;
                        Vector3 feet = stand + new Vector3(-.38f - row * .70f, .39f * (row + 1), spectator * .85f - 5.1f);
                        int person = (id * 5 + row * 2 + spectator / 4) % fans.GetLength(0);
                        float height = .968f + .058f * Sin(id * 13.81f);
                        float heading = 1.22f + .29f * Sin(id * 8.176f);
                        float shade = .93f + .19f * Cos(id * 4.15f);
                        Add(fans[person, row == 0 ? 0 : 1], feet, new(shade, shade, shade, 1), height, heading);
                    }
                var frontage = stand + new Vector3(.024f, .39f, 0);
                for (int i = -6; i <= 6; i += 2)
                    Add(box, frontage + new Vector3(0, .48f, i), Coal, size: new(.054f, 1.03f, .054f));
                foreach (float level in new[] { .12f, .48f, .96f })
                    Add(box, frontage + new Vector3(0, level, 0), level > .9f ? Ember : Coal, size: new(.062f, .052f, 12.08f));
                Add(rail, stand + new Vector3(-3.9f, 3, 0), Ember, 1, PI / 2);
                Add(cable, stand + new Vector3(-3.9f, 4, 0), Coal, 1, PI / 2);
                foreach (int end in new[] { -1, 1 }) Add(box, stand + new Vector3(-3.9f, 2, end * 6), Coal, size: new(.15f, 4, .15f));
                if (alta)
                {
                    var line = At(station + 22, 0, 4.084f);
                    Add(pennants!, line, Vector4.One);
                    for (int side = -1; side <= 1; side += 2)
                        Add(truss, line + new Vector3(side * 6.32f, -2.1f, 0), Vector4.One, size: new(1, 4.29f, 1));
                }
                else
                {
                    var basePos = At(station + 87, 16, Rise(station + 87, 16));
                    Add(tower, basePos, Coal);
                    Add(trunk, basePos + new Vector3(0, 2.6f, 0), Coal, 1.1f);
                    Add(roof, basePos + new Vector3(0, 5.2f, 0), Coal);
                    for (int side = -1; side <= 1; side += 2)
                        foreach (int end in new[] { -1, 1 })
                        {
                            var corner = basePos + new Vector3(1.55f * side, 0, 1.55f * end);
                            Add(box, corner + Vector3.UnitY * 2.33f, Coal, size: new(.14f, 5.78f, .14f));
                            Beam(corner + Vector3.UnitY * 1.1f, corner + new Vector3(-3.1f * side, 5.15f, 0), box, .089f, .089f, Coal);
                            Add(box, corner + Vector3.UnitY * 6.25f, Ember, size: new(.143f, 2.12f, .143f));
                        }
                    Add(box, basePos + new Vector3(0, 5.68f, 0), new(.41f, .055f, .021f, 1), size: new(3.18f, 1, 3.18f));
                    Add(box, basePos + new Vector3(0, 6.63f, 0), new(.033f, .074f, .096f, 1), size: new(3.04f, 1, 3.04f));
                    Add(roof, basePos + new Vector3(0, 7.21f, 0), Coal);
                    Add(hoop, basePos + new Vector3(0, 7.23f, 0), Coal, .4f);
                    Add(post, basePos + new Vector3(0, 8, 0), Coal, 1.55f);
                    Add(beacon, basePos + new Vector3(0, 8.87f, 0), Ember, .6f);
                }
                yield return true;
            }
            List<Batch> fixedParts = [];
            foreach (var (mesh, beams) in mapped)
            {
                var rails = new Batch(mesh, [.. beams]) { StaticTransforms = true };
                section.roadside.Add(new(start + 50, rails, null, null, float.PositiveInfinity, 50));
            }
            foreach (var (mesh, instances) in groups)
            {
                if (instances.Count == 0) continue;
                int kind = Array.IndexOf(trees, mesh);
                bool leaves = mesh.Source?.Part is "leaves_lod2" or "leaves_autumn_lod2";
                bool branches = mesh.Source?.Part == "branches_lod2";
                bool treeTrunk = mesh.Source?.Part == "trunk_lod2";
                // The second tree line shares one coarse draw per species.
                bool backdrop = mesh == sapling || Array.IndexOf(far, mesh) >= 0;
                bool canopy = kind >= 0 || leaves || branches || treeTrunk || backdrop;
                bool small = mesh == grass || mesh == bolt || mesh == fern || mesh == stump || mesh == stone || mesh == boulder || mesh == rock || mesh == cutEnd;
                if (!canopy && !small)
                {
                    var batch = new Batch(mesh, [.. instances])
                    {
                        StaticTransforms = true,
                        Passes = mesh == markings || mesh == rivola || mesh == cenero ? RenderPass.Color : RenderPass.Both
                    };
                    if (hood && mesh.Maps != roadSurface && mesh.Maps != verge) MapInstances(batch.Instances);
                    if (mesh == box || mesh == post || mesh == wood || mesh == railSteel || mesh == ridge || mesh == arrow ||
                        mesh == altaFlag || mesh == farmstead || mesh == rivola || mesh == cenero)
                        // Supports, beams and the road they border arrive together.
                        section.roadside.Add(new(start + 50, batch, null, null, float.PositiveInfinity, 50));
                    else
                        fixedParts.Add(batch);
                    continue;
                }
                Mesh? middle = mesh == fern ? distantFern ??= FarFern(mesh) : kind switch { 1 => mediumPine, 2 => mediumYoung, _ => null };
                Mesh? distant = kind switch { 0 => far[0], 1 => far[1], 2 => sapling, _ => leaves ? DistantCrown(mesh) : null };
                float radius = backdrop || treeTrunk ? float.PositiveInfinity : branches ? 128 : leaves ? 84 : canopy ? 70 :
                    mesh == bolt ? 34 : mesh == grass ? 56 : mesh == fern ? 90 : 98;
                // These are visibility intervals, not draws. Use narrow intervals
                // near the road to keep the nearest tree from switching late.
                int span = backdrop ? 50 : kind >= 0 || small ? 5 : 20;
                int first = 0;
                while (first < instances.Count)
                {
                    float end = span * (Floor(-instances[first].Model.M43 / span) + 1);
                    int next = first + 1;
                    while (next < instances.Count && -instances[next].Model.M43 < end) next++;
                    var buffer = new Instance[next - first];
                    instances.CopyTo(first, buffer, 0, buffer.Length);
                    if (hood) MapInstances(buffer);
                    var batch = new Batch(mesh, buffer)
                    {
                        StaticTransforms = true, Layers = canopy ? 1 : 4,
                        Passes = mesh == bolt ? RenderPass.Color : RenderPass.Both,
                        // Distant shadow texels are wider than these details.
                        ShadowCascades = mesh == bolt || mesh == grass ? 1 :
                            mesh == fern || mesh == stone || mesh == stump ? 3 : Batch.AllCascades
                    };
                    // Offset small-object thresholds between strips so the
                    // verge does not gain a whole row of plants at once.
                    float limit = small ? radius * (1 + .095f * Sin(end * 3.743f)) : radius;
                    section.roadside.Add(new(end - span * .5f, batch, middle, distant, limit, 0,
                        small ? DetailBounds(batch) : null));
                    first = next;
                }
            }
            section.fixedParts = [.. fixedParts];
            yield return true;
            section.visible = new StaticGeometry(fixedParts);
        }
    }
}
