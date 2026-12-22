using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;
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

// Plant calls seasonLeaf, Still has only the same surface function. Years are the parts of the year to draw.
internal sealed record Fixture(string Plant, string Still, float[] Years);

[JsonSerializable(typeof(Fixture))]
internal partial class FixtureJson : JsonSerializerContext { }

// Six trees and a meadow through the year. "gpu" sheds and colors leaves with seasonLeaf, "cpu" does the same to every
// vertex in C# from Season, "none" has no season. "wood" and "card" draw only the
// trees, as meshes and as impostors. See season-smoke.cs.
internal static partial class Program
{
    private static readonly Vector3 Autumn = new(3.4f, 1.05f, .5f), Straw = new(2.1f, 1.25f, 1.1f);
    private static readonly PbrMaterial Leaf = new(Vector4.One, 0, .8f) { Translucency = new(.35f, .35f, .15f), TranslucencyDepth = 1 };
    // Vertex alpha is the place of a leaf in the order of falling, or -1 on wood.
    private static readonly Mesh Tree = MakeTree(), Tuft = MakeTuft();
    private static readonly Instance[] Trees =
        [At(-5.6f, -1, .95f, 1), At(-3.3f, -3, 1.1f, 2), At(-1.2f, .2f, .85f, 3), At(1.3f, -2.4f, 1.15f, 4), At(3.4f, -.4f, .95f, 5), At(5.8f, -2.2f, 1.05f, 6)];
    private static readonly Instance[] Meadow = [.. Enumerable.Range(0, 1100).Select(i =>
        At(-9.5f + 19 * Part(i * .7548777f), -6 + 11 * Part(i * .5698403f), .8f + .5f * Part(i * .37f), i))];
    private static readonly Instance[] One = [new(Matrix4x4.Identity, Vector4.One)];
    private static readonly Dictionary<(Mesh, Vector4), Mesh> _shaded = [];
    private static readonly Dictionary<string, TerrainFoliage> _woods = [];
    private static SurfaceShader? _plant, _still;
    private static Impostor? _card;
    private static Fixture _fixture = null!;

    private static float Part(float x) => x - MathF.Floor(x);

    private static Instance At(float x, float z, float scale, int turn) => new(Matrix4x4.CreateScale(scale)
        * Matrix4x4.CreateRotationY(turn * 2.4f) * Matrix4x4.CreateTranslation(x, 0, z), new(.9f + .05f * (turn % 4), 1, .95f, 1));

    private static Mesh MakeTree()
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        void Limb(Vector3 from, Vector3 to, float thick, float thin)
        {
            var along = Vector3.Normalize(to - from);
            var a = Vector3.Normalize(Vector3.Cross(along, new(.2f, .1f, 1)));
            var b = Vector3.Cross(along, a);
            uint first = (uint)vertices.Count;
            const int Sides = 6;
            for (int s = 0; s < 2 * Sides; s++)
            {
                var (sin, cos) = MathF.SinCos(s % Sides * MathF.Tau / Sides);
                var normal = a * cos + b * sin;
                vertices.Add(new((s < Sides ? from : to) + normal * (s < Sides ? thick : thin), normal, new(.2f, .15f, .11f, -1), default));
            }
            for (uint s = 0; s < Sides; s++)
            {
                uint i = first + s, j = first + (s + 1) % Sides;
                indices.AddRange([i, i + Sides, j, j, i + Sides, j + Sides]);
            }
        }
        var wood = new Vector3(.1f, 4.4f, 0);
        Limb(new(0, -.1f, 0), new(.05f, 1.8f, 0), .17f, .11f);
        Limb(new(.05f, 1.8f, 0), wood, .11f, .03f);
        var ends = new List<Vector3> { wood };
        for (int i = 0; i < 11; i++)
        {
            var (sin, cos) = MathF.SinCos(i * 2.4f);
            float y = 1.5f + i * .24f, reach = 1.45f - .085f * i;
            Vector3 from = new(.02f * y, y, 0), to = from + new Vector3(cos * reach, .75f, sin * reach);
            Limb(from, to, .055f, .018f);
            ends.Add(to);
            ends.Add(Vector3.Lerp(from, to, .6f));
            for (int k = 0; k < 3; k++)
            {
                var (s, c) = MathF.SinCos(i * 2.4f + (k - 1) * .9f);
                var twig = Vector3.Lerp(from, to, .45f + .2f * k);
                Limb(twig, twig + new Vector3(c * .5f, .3f + .1f * k, s * .5f), .02f, .008f);
            }
        }
        int start = vertices.Count, leaves = indices.Count;
        var random = new Random(4);
        var middle = new Vector3(0, 3.1f, 0);
        foreach (var end in ends)
            for (int i = 0; i < 60; i++)
            {
                float up = 2 * random.NextSingle() - 1, around = MathF.Tau * random.NextSingle(), wide = MathF.Sqrt(1 - up * up);
                var away = new Vector3(wide * MathF.Cos(around), up, wide * MathF.Sin(around));
                var at = end + away * .6f * MathF.Pow(random.NextSingle(), .4f);
                var normal = Vector3.Normalize(Vector3.Normalize(at - middle) + away * .5f);
                var side = Vector3.Normalize(Vector3.Cross(normal, new(random.NextSingle() - .5f, 1, random.NextSingle() - .5f))) * .085f;
                var tip = Vector3.Cross(side, normal) * 1.5f;
                var color = new Vector4(new Vector3(.12f, .235f, .055f) * (.8f + .4f * random.NextSingle()), 0);
                uint first = (uint)vertices.Count;
                vertices.AddRange([new(at - side, normal, color, default), new(at + side, normal, color, default),
                    new(at + tip, normal, color, default), new(at - tip, normal, color, default)]);
                indices.AddRange([first, first + 1, first + 2, first, first + 3, first + 1]);
            }
        Vertex[] all = [.. vertices];
        var order = LeafOrder.Of(all.AsSpan(start), [.. indices.Skip(leaves).Select(i => i - (uint)start)]);
        for (int i = 0; i < order.Length; i++) all[start + i] = all[start + i] with { Color = all[start + i].Color with { W = order[i] } };
        return new(all, [.. indices]) { Material = Leaf };
    }

    private static Mesh MakeTuft()
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int i = 0; i < 9; i++)
        {
            var (sin, cos) = MathF.SinCos(i * 2.4f);
            float height = .3f + .1f * MathF.Sin(i * 5.1f);
            Vector3 root = new(cos * .03f * i, 0, sin * .03f * i), side = new(-sin * .02f, 0, cos * .02f);
            uint first = (uint)vertices.Count;
            vertices.AddRange([new(root - side, Vector3.UnitY, new(.05f, .09f, .02f, 0), default), new(root + side, Vector3.UnitY, new(.05f, .09f, .02f, 0), default),
                new(root + new Vector3(cos * .12f, height, sin * .12f), Vector3.UnitY, new(.16f, .24f, .06f, 0), default)]);
            indices.AddRange([first, first + 2, first + 1]);
        }
        return new([.. vertices], [.. indices]) { Material = Leaf };
    }

    // The mesh with the season applied to its vertices, in world space.
    private static Mesh Dress(Mesh mesh, Instance[] plants, Season season, bool sheds, Vector3 autumn)
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        foreach (var plant in plants)
        {
            var state = season.At(plant.Model.Translation);
            uint first = (uint)vertices.Count;
            foreach (var v in mesh.Vertices)
            {
                float order = sheds ? v.Color.W : -1;
                bool wood = sheds && order < 0;
                var color = v.Color.AsVector3() * plant.Color.AsVector3() * (wood ? Vector3.One : state.Tint(order, autumn));
                vertices.Add(new(Vector3.Transform(v.Position, plant.Model), Vector3.Normalize(Vector3.TransformNormal(v.Normal, plant.Model)),
                    new(color, wood ? -1 : 1), default));
            }
            for (int i = 0; i < mesh.Indices.Length; i += 3)
                if (!sheds || state.Keeps(mesh.Vertices[mesh.Indices[i]].Color.W))
                    for (int k = 0; k < 3; k++) indices.Add(first + mesh.Indices[i + k]);
        }
        return new([.. vertices], [.. indices]) { Shading = _still!.CreateMaterial(Leaf) };
    }

    private static Mesh Shaded(Mesh mesh, Vector4 fall)
    {
        if (_shaded.TryGetValue((mesh, fall), out var shaded)) return shaded;
        return _shaded[(mesh, fall)] = new(mesh.Vertices, mesh.Indices) { Shading = _plant!.CreateMaterial(Leaf).With("fall", fall) };
    }

    private static Impostor Card => _card ??= Impostor.Bake([Tree], new()
    {
        Columns = 16, Rows = 2, Elevation = .6f, Size = 256, Season = new(Autumn), Shade = static (Mesh _, ref ImpostorSample s) =>
        {
            s.Leaf = s.VertexColor.W >= 0;
            if (!s.Leaf) s.Thinness = 0;
        }
    });

    private static Scene Build(string input, string mode, float year)
    {
        _fixture ??= JsonSerializer.Deserialize(input, FixtureJson.Default.Fixture)!;
        _plant ??= SurfaceShader.Load(new MemoryStream(Convert.FromBase64String(_fixture.Plant)));
        _still ??= SurfaceShader.Load(new MemoryStream(Convert.FromBase64String(_fixture.Still)));
        var eye = new Vector3(0, 3.6f, 15.5f);
        var season = Core.Season.After(year, .03f);
        var state = season.At(default);
        var sun = Vector3.Normalize(new Vector3(-.55f, .6f, .5f));
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, new(0, 2.3f, -1), Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(.5f, 1.7777778f, .5f, 60),
            ClearColor = new(.55f, .68f, .8f, 1),
            Lighting = new Lighting(Matrix4x4.Identity, new(eye, 1), new(sun, 1.3f), default, new(.5f, .6f, .75f, .002f)),
            SunShadows = new SunShadows { Cascades = 1, Distance = 34, Resolution = 2048, ContactLength = 0, ReuseTiles = true },
            Season = mode == "none" ? null : season,
        };
        // Bare ground does not read the season, so its color comes from the same record in C#.
        var ground = new Vector3(.12f, .15f, .05f) * (mode == "none" ? Vector3.One : state.Tint(-1, Straw));
        scene.Batches.Add(new(new Mesh([new(new(-40, 0, 20), Vector3.UnitY, Vector4.One, default), new(new(40, 0, 20), Vector3.UnitY, Vector4.One, default),
            new(new(40, 0, -30), Vector3.UnitY, Vector4.One, default), new(new(-40, 0, -30), Vector3.UnitY, Vector4.One, default)],
            [0, 1, 2, 0, 2, 3]) { Material = new PbrMaterial(new(ground, 1), 0, 1) }, One) { Passes = RenderPass.Color });
        if (mode == "ground") return scene;
        if (mode == "cpu")
        {
            scene.Batches.Add(new(Dress(Tree, Trees, season, true, Autumn), One));
            scene.Batches.Add(new(Dress(Tuft, Meadow, season, false, Straw), One) { Passes = RenderPass.Color });
            return scene;
        }
        var tree = Shaded(Tree, new(Autumn, 1));
        if (mode is "wood-mesh" or "wood-blend")
        {
            // The same wood with meshes alone and with cards behind a band in which each tree dissolves into its card.
            if (!_woods.TryGetValue(mode, out var wood))
            {
                var terrain = new Terrain((_, _) => 0);
                terrain.Stream(new(0, -20), 60);
                FoliageLevel near = new(0, tree), far = new(.026f, Card.Mesh);
                _woods[mode] = wood = new(terrain, new FoliageLayer(new TerrainScatter(3, 6), mode == "wood-mesh" ? [near] : [near, far])
                    { Reach = 55, Dense = 1, Shadow = tree, ShadowReach = 60, ShadowMotion = ShadowVertexMotion.Fixed });
            }
            wood.Append(scene);
            return scene;
        }
        if (mode is "gpu" or "none") scene.Batches.Add(new(Shaded(Tuft, new(Straw, 0)), Meadow) { Passes = RenderPass.Color });
        // The cards share the caster of the mesh, as the levels of a FoliageLayer do.
        scene.Batches.Add(new(tree, Trees) { Passes = RenderPass.Shadow, ShadowMotion = ShadowVertexMotion.Fixed });
        scene.Batches.Add(new(mode == "card" ? Card.Mesh : tree, Trees) { Passes = RenderPass.Color });
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(string json, string mode, int frame)
    {
        _fixture ??= JsonSerializer.Deserialize(json, FixtureJson.Default.Fixture)!;
        Renderer.Render(Build(json, mode, _fixture.Years[frame]));
    }
#else
    // Arguments: width, height and the modes. Writes one PNG per part of the year, then checks the sun's cache.
    public static void Main(string[] args)
    {
        string input = Console.In.ReadToEnd();
        var years = JsonSerializer.Deserialize(input, FixtureJson.Default.Fixture)!.Years;
        using var host = new NativeHost(int.Parse(args[0]), int.Parse(args[1]), true, "Seasons", "review");
        foreach (var mode in args[2..])
            for (int i = 0; i < years.Length; i++) host.Draw(Build(input, mode, years[i]), $"{mode}-{i}.png");

        // A held season keeps the shadows, a few minutes later they still stand, and a week later they are drawn again.
        for (int i = 0; i < 4; i++) host.Draw(Build(input, "gpu", .6502f), "held.png");
        int held = host.StaticCascadeRedraws;
        host.Draw(Build(input, "gpu", .65021f), null);
        int minutes = host.StaticCascadeRedraws;
        host.Draw(Build(input, "gpu", .67f), null);
        host.Draw(Build(input, "gpu", .67f), "week.png");
        int week = host.StaticCascadeRedraws;
        host.Draw(Build(input, "gpu", .67f), null);
        Console.WriteLine($"{{\"held\":{held},\"minutes\":{minutes},\"week\":{week},\"after\":{host.StaticCascadeRedraws},\"driver\":{host.ProfileJson()}}}");
    }
#endif
}
