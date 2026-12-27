using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using Mantis.Native;
#endif

namespace Mantis.Probe;

// A leafy tree as a mesh and as an impostor in the same places, and thin sheets in front of a light. See impostor-smoke.cs.
public static partial class Program
{
    private const int Width = 480, Height = 270;
    private static readonly PbrMaterial Leaf = new(Vector4.One, 0, .75f) { Translucency = new(.45f, .5f, .2f), TranslucencyDepth = 1.5f };
    private static readonly Mesh Trunk = MakeTrunk(), Crown = MakeCrown(Leaf, 700);
    private static readonly Vector3 Sway = new(1.2f, 6, 1.5f);
    private static readonly Impostor Card = Impostor.Bake([Trunk, Crown], new() { Columns = 16, Rows = 4, Elevation = 1.2f, Size = 256, Sway = Sway });
    private static readonly Mesh Ground = Quad(new(-200, 0, 200), new(400, 0, 0), new(0, 0, -400), new(new(.25f, .24f, .2f, 1), 0, 1));

    private static Mesh Quad(Vector3 at, Vector3 right, Vector3 up, PbrMaterial material)
    {
        var n = Vector3.Normalize(Vector3.Cross(right, up));
        return new([new(at, n, Vector4.One, default), new(at + right, n, Vector4.One, default), new(at + right + up, n, Vector4.One, default), new(at + up, n, Vector4.One, default)],
            [0, 1, 2, 0, 2, 3]) { Material = material };
    }

    private static Mesh MakeTrunk()
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int i = 0; i <= 10; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * i / 10);
            Vector3 n = new(cos, 0, -sin);
            uint k = (uint)vertices.Count;
            vertices.Add(new(n * .22f, n, Vector4.One, default));
            vertices.Add(new(n * .1f + new Vector3(0, 4, 0), n, Vector4.One, default));
            if (i < 10) indices.AddRange([k, k + 2, k + 3, k, k + 3, k + 1]);
        }
        return new([.. vertices], [.. indices]) { Material = new PbrMaterial(new(.22f, .14f, .08f, 1), 0, .95f) };
    }

    // Cards with four leaves each in an egg around the upper trunk.
    private static Mesh MakeCrown(PbrMaterial material, int cards)
    {
        const int size = 64;
        var pixels = new byte[size * size * 4];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + .5f) / size * 2 - 1, v = (y + .5f) / size * 2 - 1, a = MathF.Atan2(v, u), r = MathF.Sqrt(u * u + v * v);
                bool leaf = r < .25f + .7f * MathF.Pow(MathF.Abs(MathF.Cos(2 * a)), 1.5f);
                float vein = MathF.Abs(MathF.Sin(2 * a)) < .1f ? 1.25f : 1;
                int at = 4 * (y * size + x);
                (pixels[at], pixels[at + 1], pixels[at + 2], pixels[at + 3]) = ((byte)(90 * vein), (byte)(140 * vein), (byte)(45 * vein), (byte)(leaf ? 255 : 0));
            }
        var random = new Random(8);
        float half = .28f * MathF.Sqrt(700f / cards);
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int i = 0; i < cards; i++)
        {
            float up = 2 * random.NextSingle() - 1, turn = MathF.Tau * random.NextSingle(), away = MathF.Pow(random.NextSingle(), .4f);
            float flat = MathF.Sqrt(1 - up * up);
            var o = new Vector3(flat * MathF.Cos(turn), up, flat * MathF.Sin(turn));
            var at = new Vector3(0, 4, 0) + o * away * new Vector3(1.7f, 2, 1.7f);
            var n = Vector3.Normalize(o + new Vector3(random.NextSingle() - .5f, random.NextSingle() - .2f, random.NextSingle() - .5f) * 1.4f);
            var right = Vector3.Normalize(Vector3.Cross(MathF.Abs(n.Y) < .9f ? Vector3.UnitY : Vector3.UnitX, n)) * half;
            var top = Vector3.Normalize(Vector3.Cross(n, right)) * half;
            uint k = (uint)vertices.Count;
            vertices.Add(new(at - right - top, n, Vector4.One, new(0, 1)));
            vertices.Add(new(at + right - top, n, Vector4.One, new(1, 1)));
            vertices.Add(new(at + right + top, n, Vector4.One, new(1, 0)));
            vertices.Add(new(at - right + top, n, Vector4.One, new(0, 0)));
            indices.AddRange([k, k + 1, k + 2, k, k + 2, k + 3]);
        }
        return new([.. vertices], [.. indices])
        {
            Material = material, Uv1 = new Vector2[vertices.Count],
            Maps = new(new TextureMap(new Atlas(size, size, pixels), 0, 33071, 33071), Alpha: AlphaMode.Mask, DoubleSided: true)
        };
    }

    // Name, eye, target, direction to the sun.
    private static readonly (string Name, Vector3 Eye, Vector3 Sun)[] Views =
    [
        ("front", new(2, 3, 26), new(.3f, .6f, .75f)), ("back", new(-3, 3, 26), new(.1f, .5f, -.85f)),
        ("above", new(18, 17, 14), new(-.6f, .7f, .2f)), ("snow", new(-20, 5, 16), new(.2f, .7f, .6f)),
        ("night", new(10, 4, 23), default), ("sway", new(-14, 5, 21), new(.7f, .6f, .3f)),
    ];
    private static readonly Batch[] MeshTrees, CardTrees, ShyTrees, GlossyTrees, DullTrees;

    static Program()
    {
        Instance[] trees = [Tree(new(-5.5f, 0, 0), .9f, .4f, new(1, 1, 1)), Tree(new(0, 0, -1), 1.1f, 2.1f, new(1.1f, .9f, .7f)), Tree(new(5.5f, 0, 1), .8f, 4, new(.8f, 1, .9f))];
        // All levels of a plant share a caster, as in TerrainFoliage.
        var caster = new Batch(Card.Shadow, trees) { Passes = RenderPass.Shadow };
        MeshTrees = [new(Trunk, trees) { Passes = RenderPass.Color }, new(Crown, trees) { Passes = RenderPass.Color }, caster];
        CardTrees = [new(Card.Mesh, trees) { Passes = RenderPass.Color }, caster];
        // The snow slides off these leaves, but not off the trunk.
        var shy = Impostor.Bake([Trunk, Crown], new() { Columns = 8, Rows = 2, Size = 64, Samples = 2, Sway = Sway, Shade = static (Mesh mesh, ref ImpostorSample s) => s.Snow = mesh.Maps != null ? 0 : 1 });
        ShyTrees = [new(shy.Mesh, trees) { Passes = RenderPass.Color }, caster];
        // Glossy leaves that lean up mirror the sun behind them, unless the card keeps no highlight.
        var glossy = new ImpostorOptions { Columns = 8, Rows = 2, Size = 64, Samples = 2, Sway = Sway, Shade = static (Mesh _, ref ImpostorSample s) => (s.Normal, s.Roughness) = (Vector3.UnitY, .4f) };
        GlossyTrees = [new(Impostor.Bake([Trunk, Crown], glossy).Mesh, trees) { Passes = RenderPass.Color }, caster];
        DullTrees = [new(Impostor.Bake([Trunk, Crown], glossy with { Specular = 0 }).Mesh, trees) { Passes = RenderPass.Color }, caster];
        static Instance Tree(Vector3 at, float scale, float turn, Vector3 tint) =>
            new(Matrix4x4.CreateScale(scale) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at), new(tint, 1));
    }

    private static Scene Look(string mode, int view, int step)
    {
        var (name, eye, sun) = Views[view];
        float time = step / 30f;
        if (name == "sway") eye += new Vector3(.12f * step, 0, 0);
        if (sun != default) sun = Vector3.Normalize(sun);
        var target = new Vector3(0, 2.8f, 0);
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, target, Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(.55f, (float)Width / Height, .5f, 120),
            Lighting = new(Lighting.DirectionalShadow(default, sun == default ? Vector3.UnitY : sun, 14), new(eye, time), new(sun, 1), default, new(.5f, .6f, .75f, .004f)),
            SunShadows = sun == default ? null : new() { Cascades = 2, Distance = 60, Resolution = 1024, ContactLength = 0 },
            ClearColor = new(.45f, .58f, .75f, 1),
        };
        if (name == "snow") scene.Weather = new() { SnowCover = .75f, Wetness = .3f };
        if (name == "night") scene.LocalLights = [LocalLight.Point(new(1, 1.5f, 3.5f), new(60, 45, 25), 16), LocalLight.Point(new(-3, 3, -5), new(20, 50, 90), 14)];
        if (name == "sway")
        {
            scene.Wind = new() { Velocity = new(9, 3), Travel = new(9 * time, 3 * time) };
            scene.Temporal = new();
        }
        scene.Batches.Add(new(Ground, [new(Matrix4x4.Identity, Vector4.One)]));
        if (mode != "empty") scene.Batches.AddRange(mode == "mesh" ? MeshTrees : mode == "shy" ? ShyTrees : mode == "glossy" ? GlossyTrees : mode == "dull" ? DullTrees : CardTrees);
        return scene;
    }

    // A wood that begins where a tree is 60 pixels high, drawn with the leafy meshes, with few large leaves as the
    // simplest mesh, or with cards.
    private static Scene Wood(string mode, int step)
    {
        bool early = mode.EndsWith("-early");
        if (early) mode = mode[..^6];
        const int across = 60, deep = 40;
        var random = new Random(5);
        var trees = new Instance[across * deep];
        for (int i = 0; i < trees.Length; i++)
        {
            float x = (i % across - across / 2 + random.NextSingle()) * 5, z = -(i / across + random.NextSingle()) * 5;
            trees[i] = new(Matrix4x4.CreateScale(.8f + .5f * random.NextSingle()) * Matrix4x4.CreateRotationY(7 * random.NextSingle())
                * Matrix4x4.CreateTranslation(x, 0, z), new(.8f + .3f * random.NextSingle(), 1, .8f, 1));
        }
        var eye = new Vector3(.5f * step, 14, 75);
        var sun = Vector3.Normalize(new(.4f, .6f, .5f));
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, new(0, 0, -30), Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(.6f, 16 / 9f, 1, 400),
            Lighting = new(Lighting.DirectionalShadow(default, sun, 200), new(eye, 0), new(sun, 1), default, new(.5f, .6f, .75f, .002f)),
            SunShadows = new() { Cascades = 1, Distance = 60, Resolution = 512, ContactLength = 0 },
            ClearColor = new(.45f, .58f, .75f, 1),
        };
        scene.Batches.Add(new(Ground, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color });
        Mesh[] meshes = mode switch { "wood-mesh" => [Trunk, Crown], "wood-simple" => [Trunk, Simple], _ => [Card.Mesh] };
        foreach (var mesh in meshes) scene.Batches.Add(new(mesh, trees) { Passes = RenderPass.Color, StaticTransforms = true });
        if (early) DepthFirst(scene);
        return scene;
    }
    private static readonly Mesh Simple = MakeCrown(Leaf, 80);

    // Trees so close that their crowns grow into each other, red and blue by turns, without shadows.
    private static readonly Instance[] Row = [.. Enumerable.Range(0, 9).Select(i => new Instance(
        Matrix4x4.CreateRotationY(1.7f * i) * Matrix4x4.CreateTranslation(1.3f * (i - 4), 0, .5f * (i % 3 - 1)), i % 2 == 0 ? new(3, .1f, .1f, 1) : new(.1f, .1f, 6, 1)))];
    private static Scene Hedge(string mode, bool fog = false, bool early = false)
    {
        var scene = Look("empty", 0, 0);
        if (early) DepthFirst(scene);
        // The fog ends where the camera depth says, which cards draw with a program of their own.
        // Occlusion needs that depth before the color pass, whose own depth would do for the fog.
        if (fog)
        {
            scene.Atmosphere = new() { Density = .035f, Falloff = 0, SunIntensity = 0, Ambient = new(.5f) };
            scene.AmbientOcclusion = new(.05f, .1f);
        }
        var eye = new Vector3(9, 4, 21);
        scene.ViewProjection = Matrix4x4.CreateLookAt(eye, new(0, 3.5f, 0), Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(.4f, (float)Width / Height, .5f, 120);
        scene.Lighting = scene.Lighting!.Value with { EyeTime = new(eye, 0) };
        Mesh[] meshes = mode switch { "mesh" => [Trunk, Crown], "impostor" => [Card.Mesh], _ => [] };
        foreach (var mesh in meshes) scene.Batches.Add(new(mesh, Row) { Passes = RenderPass.Color });
        return scene;
    }

    // Draw the camera depth before the colors. Nothing in these scenes reads it: a contact shadow this short is none.
    private static void DepthFirst(Scene scene)
    {
        scene.HierarchicalDepth = true;
        scene.SunShadows = scene.SunShadows! with { ContactLength = .00001f };
    }

    // Two sheets that face the camera: one passes light and one does not. The sun shines from the camera or from behind.
    private static Scene Sheets(bool behind)
    {
        var sun = Vector3.Normalize(new(0, 0, behind ? -1 : 1));
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateOrthographicOffCenter(-2, 2, -1, 1, 1, 20) with { M43 = 0 },
            Lighting = new(Matrix4x4.CreateScale(.01f), new(0, 0, 100, 0), new(sun, 1), default, default),
        };
        scene.ViewProjection = Matrix4x4.CreateLookAt(new(0, 0, 10), default, Vector3.UnitY) * Matrix4x4.CreateOrthographicOffCenter(-2, 2, -1, 1, 1, 20);
        var plain = new PbrMaterial(new(.5f, .5f, .5f, 1), 0, 1);
        var one = new Instance[] { new(Matrix4x4.Identity, Vector4.One) };
        scene.Batches.Add(new(Quad(new(-2, -1, 0), new(2, 0, 0), new(0, 2, 0), plain), one) { Passes = RenderPass.Color });
        scene.Batches.Add(new(Quad(new(0, -1, 0), new(2, 0, 0), new(0, 2, 0), plain with { Translucency = new(.6f, .3f, 0) }), one) { Passes = RenderPass.Color });
        return scene;
    }

    // Wet trees without the ground, before and after puddles fill.
    private static Scene Soaked(string mode, float puddles)
    {
        var scene = Look(mode, 2, 0);
        scene.Batches.RemoveAt(0);
        scene.Weather = new() { Wetness = .6f, Puddles = puddles };
        return scene;
    }

    // A row of cards while gusts cross it: lightened by the wind, by its formula in C#, and not at all.
    private static readonly Impostor[] Leafy = [.. new[] { .4f, 0 }.Select(gleam => Impostor.Bake([Trunk, Crown], new() { Columns = 8, Rows = 2, Size = 64, Samples = 1, Sway = Sway, Gleam = gleam }))];
    private static Scene Gusts(string mode, int how)
    {
        var scene = Look("empty", 0, 0);
        var wind = new WindField { Velocity = new(6, 2), Gusts = .8f, GustSize = 5, Travel = new(3, 1) };
        scene.Wind = wind;
        if (mode != "impostor") return scene;
        var row = Row.Select((_, i) => new Vector3(1.5f * (i - 4), 0, .4f * (i % 2))).Select(at =>
        {
            float light = how == 1 ? 1 + .4f * wind.Gusts * (2 * wind.Gust(at) - 1) : 1;
            return new Instance(Matrix4x4.CreateTranslation(at), new(light, light, light, 1));
        });
        scene.Batches.Add(new(Leafy[how == 0 ? 0 : 1].Mesh, [.. row]) { Passes = RenderPass.Color });
        return scene;
    }

    /// <summary>Six views with six steps in the last, then the sheets, the hedge, the hedge in fog, two in the rain, the hedge with its depth drawn first, three rows in gusts, trees whose leaves hold no snow and glossy trees against the sun with their highlight and without it.</summary>
    private const int Shots = 24;
    private static Scene Frame(string mode, int i) => i < 5 ? Look(mode, i, 0) : i < 11 ? Look(mode, 5, i - 5) : i < 13 ? Sheets(i == 12)
        : i > 21 ? Look(mode == "impostor" ? i == 22 ? "glossy" : "dull" : mode, 1, 0) : i == 21 ? Look(mode == "impostor" ? "shy" : mode, 3, 0) : i > 17 ? Gusts(mode, i - 18) : i is 13 or 14 or 17 ? Hedge(mode, i == 14, i == 17) : Soaked(mode, i == 16 ? .8f : 0);
#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static string Render(string mode, int frame)
    {
        Renderer.Render(Frame(mode, frame));
        return Renderer.Host.ProfileJson();
    }
#else
    public static void Main(string[] args)
    {
        // One process draws every mode, because a bake takes longer than the frames.
        if (args[0].StartsWith("wood"))
        {
            // Offscreen frames wait for the device, so a frame takes as long as its drawing. Moving the eye keeps nothing.
            using var wide = new NativeHost(1920, 1080, true, "Wood", "review");
            foreach (var mode in args) Time(wide, mode);
            return;
        }
        using var host = new NativeHost(Width, Height, true, "Impostors", "review") { CaptureMotion = true };
        foreach (var mode in args) Capture(host, mode);

        static void Time(NativeHost wide, string mode)
        {
            var scenes = Enumerable.Range(0, 24).Select(i => Wood(mode, i)).ToArray();
            foreach (var scene in scenes[..4]) wide.Draw(scene, null);
            var times = new List<double>();
            foreach (var scene in scenes[4..])
            {
                long start = System.Diagnostics.Stopwatch.GetTimestamp();
                wide.Draw(scene, null);
                times.Add(System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            }
            times.Sort();
            wide.Draw(scenes[0], $"{mode}.png");
            var result = JsonNode.Parse(wide.ProfileJson())!;
            result["ms"] = times[times.Count / 2];
            result["compares"] = wide.BuiltPipelines.Count(p => p.Name.Contains("DepthDrawnBefore"));
            Console.WriteLine(result.ToJsonString());
        }
    }

    private static void Capture(NativeHost host, string mode)
    {
        for (int i = 0; i < Shots; i++)
        {
            host.Draw(Frame(mode, i), $"{mode}-{i}.png");
            var report = JsonNode.Parse(host.ProfileJson())!;
            if (i == 10)
            {
                // The mean motion of the pixels that both modes cover is compared.
                var motion = host.MotionVectors!;
                report["motion"] = new JsonArray([.. Enumerable.Range(0, motion.Length / 4).Where(p => p % 7 == 0)
                    .Select(p => (JsonNode)new JsonArray(motion[4 * p], motion[4 * p + 1], motion[4 * p + 2]))]);
            }
            Console.WriteLine(report.ToJsonString());
        }
    }
#endif
}
