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

// Moved has the surface function and a vertex function. Read has one that reads textures.
// Placed has one that takes the strength from the free value of a placed plant. Data has one that reads Batch.Data. Still has only the same surface function.
// Wind holds the default "wind" parameter: strength, frequency and two unused components.
internal sealed record Fixture(string Moved, string Read, string Placed, string Data, string Still, string Sky, float[] Wind, float Lift, float[] Times);

[JsonSerializable(typeof(Fixture))]
internal partial class FixtureJson : JsonSerializerContext { }

internal static partial class Program
{
    // A meadow of blades over a ground plate under a low sun. "gpu" bends the blades with the vertex
    // function; "cpu" bends a copy of each blade's vertices on the CPU with the same formula and
    // draws it with the surface alone; "rest" draws them unbent. Shadows, ambient occlusion and
    // contact shadows read the camera depth prepass, and temporal anti-aliasing draws motion vectors,
    // so the gpu and cpu frames agree only if the vertex function runs in every pass. "read" bends them
    // with a vertex function that looks the same numbers up in the surface's and the globals' textures.
    // "compact" draws "gpu" from packed vertices. "placed" puts the same blades on a height function with PlacedPlants.
    // "data" writes the bend into Batch.Data each frame, by turns in place and as a new array. "resident" keeps it in a page.
    private static SurfaceShader? _moved, _read, _placed, _data, _still, _sky;
    private static TerrainFoliage? _foliage;
    private static ResidentScene? _page;
    private static StaticGeometry? _split;
    private static Instance[]? _blades;
    private static Vector4[]? _values;
    private static Mesh? _blade;
    private static MaterialGlobals? _globals;
    private static readonly Dictionary<int, Vertex[]> _bent = [];
    private static readonly Dictionary<int, Mesh> _meshes = [];

    private static readonly Vertex[] Blade = BuildBlade();
    private static readonly uint[] BladeIndices = [0, 1, 2, 0, 2, 3, 3, 2, 4, 3, 4, 5, 5, 4, 6];

    // A tapered blade, 1 unit tall, facing +Z.
    private static Vertex[] BuildBlade()
    {
        // Colors above two need fixed point when they are packed for a surface shader. The material scales them back.
        var color = new Vector4(2.751f, 4.003f, 1.752f, 1);
        Vertex V(float x, float y) => new(new(x, y, 0), Vector3.UnitZ, color, new(x + .5f, y));
        return [V(-.12f, 0), V(.12f, 0), V(.1f, .4f), V(-.1f, .4f), V(.06f, .75f), V(-.06f, .75f), V(0, 1)];
    }

    private static float Scale(int x, int z) => .9f + .15f * ((x * 3 + z) % 4);
    private static float Stretch(int z) => 1 + .1f * (z % 3);

    private static PlacedPlant[] Plants() => [.. from z in Enumerable.Range(0, 5) from x in Enumerable.Range(0, 7)
        select new PlacedPlant(x * .55f - 1.65f, -z * .6f)
        {
            Turn = (.4f * x - .3f * z) / MathF.Tau + 1, Scale = Scale(x, z), Stretch = Stretch(z),
            Tint = new(.6f + .1f * (x % 3), 1, .8f + .05f * z), Value = .6f + .1f * (x % 3)
        }];

    private static Instance[] Blades()
    {
        var list = new List<Instance>();
        for (int z = 0; z < 5; z++)
        for (int x = 0; x < 7; x++)
        {
            float scale = Scale(x, z);
            var model = Matrix4x4.CreateScale(scale, scale * Stretch(z), scale) * Matrix4x4.CreateRotationY(.4f * x - .3f * z)
                * Matrix4x4.CreateTranslation(x * .55f - 1.65f, 0, -z * .6f);
            list.Add(new(model, new(.6f + .1f * (x % 3), 1, .8f + .05f * z, 1)));
        }
        return [.. list];
    }

    // The same formula as Art/sway.glsl, on the CPU.
    private static Vector3 Bend(Vector3 world, Vector3 local, Vector3 origin, Vector4 instance, float time,
        Vector4 wind, float lift)
    {
        float h = local.Y;
        float phase = time * wind.Y + origin.X * .7f + origin.Z * .3f;
        float push = wind.X * instance.X * h * h;
        return world + new Vector3(push * MathF.Sin(phase), lift * h, push * .5f * MathF.Cos(phase));
    }

    private static Scene Build(string input, string mode, int frame)
    {
        var fixture = JsonSerializer.Deserialize(input, FixtureJson.Default.Fixture)!;
        _moved ??= SurfaceShader.Load(new MemoryStream(Convert.FromBase64String(fixture.Moved)));
        _read ??= SurfaceShader.Load(new MemoryStream(Convert.FromBase64String(fixture.Read)));
        _placed ??= SurfaceShader.Load(new MemoryStream(Convert.FromBase64String(fixture.Placed)));
        _data ??= SurfaceShader.Load(new MemoryStream(Convert.FromBase64String(fixture.Data)));
        _still ??= SurfaceShader.Load(new MemoryStream(Convert.FromBase64String(fixture.Still)));
        _sky ??= SurfaceShader.Load(new MemoryStream(Convert.FromBase64String(fixture.Sky)));
        var wind = new Vector4(fixture.Wind[0], fixture.Wind[1], fixture.Wind[2], fixture.Wind[3]);
        float time = fixture.Times[frame];
        var eye = new Vector3(0, 1.6f, 3.2f);
        var view = Matrix4x4.CreateLookAt(eye, new(0, .35f, -1.2f), Vector3.UnitY);
        var projection = Matrix4x4.CreatePerspectiveFieldOfView(.9f, 1.5f, .1f, 30);
        var scene = new Scene
        {
            ViewProjection = view * projection,
            Lighting = new Lighting(Matrix4x4.Identity, new(eye, time),
                new(Vector3.Normalize(new Vector3(-.8f, .45f, .35f)), 1.6f), default, default),
            SunShadows = new SunShadows { Cascades = 2, Distance = 12, Resolution = 1024, ContactLength = .2f },
            AmbientOcclusion = new AmbientOcclusion(.4f, 1.2f),
            Temporal = new TemporalAntialiasing(.85f) { ShareDepth = mode == "shared" }
        };
        Vertex[] plate =
        [
            new(new(-4, 0, 2), Vector3.UnitY, Vector4.One, new(0, 0)), new(new(4, 0, 2), Vector3.UnitY, Vector4.One, new(1, 0)),
            new(new(4, 0, -6), Vector3.UnitY, Vector4.One, new(1, 1)), new(new(-4, 0, -6), Vector3.UnitY, Vector4.One, new(0, 1))
        ];
        scene.Batches.Add(new(new Mesh(plate, [0, 2, 1, 0, 3, 2]) { Material = new PbrMaterial(new(.42f, .36f, .3f, 1), 0, .8f) },
            [new(Matrix4x4.Identity, Vector4.One)]));
        var factors = new PbrMaterial(new(.2f, .2f, .2f, 1), 0, .55f);
        // A background with no depth writes belongs in neither depth nor motion.
        var sky = _sky.CreateMaterial(factors, new MaterialState { DepthWrite = false, Fog = false });
        var cube = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Surface = Surface.Sky, Shading = sky };
        scene.Batches.Add(new Batch(cube, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color });
        var blades = Blades();
        if (mode is "gpu" or "shared" or "compact")
        {
            var material = _moved.CreateMaterial(factors).With("wind", wind).With("lift", fixture.Lift);
            scene.Batches.Add(new(new Mesh(Blade, BladeIndices) { Shading = material }, blades));
            // A solid batch that culls its back faces, hidden under the ground, does not end the sharing.
            if (mode == "shared")
                scene.Batches.Add(new(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Shading = _still.CreateMaterial(factors, new MaterialState { Cull = MaterialCull.Back }) },
                    [new(Matrix4x4.CreateTranslation(0, -1, -1), Vector4.One)]) { Passes = RenderPass.Color });
            return scene;
        }
        if (mode == "read")
        {
            // One texel per column of blades: 0, .2 or .4, for the .6, .7 or .8 in the instance color.
            var gust = new Atlas(7, 1, [.. Enumerable.Range(0, 7).SelectMany(x => new byte[] { (byte)(51 * (x % 3)), 0, 0, 255 })]);
            // A fifth in green alone. White, the texture of an unbound slot, would lift the blades five times as far.
            _globals ??= new MaterialGlobals([], [], [new("rise", MaterialTextureKind.Data)]);
            _globals.SetTexture("rise", new TextureMap(new Atlas(1, 1, [0, 51, 0, 255])));
            scene.Globals = _globals;
            var material = _read.CreateMaterial(factors).With("wind", wind).With("lift", fixture.Lift)
                .With("gust", new TextureMap(gust, 0, 33071, 33071, 9728, 9728));
            scene.Batches.Add(new(new Mesh(Blade, BladeIndices) { Shading = material }, blades));
            return scene;
        }
        if (mode is "data" or "resident" or "split")
        {
            _blades ??= blades;
            bool written = mode != "resident";
            Vector4 Value(int i) => new(_blades![i].Color.X, written ? time : 0, written ? 1 : 0, 1);
            if (_values == null || frame % 2 == 0 && mode == "data") _values = new Vector4[_blades.Length];
            else if (written) InstanceData.MarkChanged(_values);
            var batch = new Batch(_blade ??= new Mesh(Blade, BladeIndices)
                { Shading = _data.CreateMaterial(factors).With("wind", wind).With("lift", fixture.Lift) }, _blades) { Data = _values };
            if (written || _page == null) for (int i = 0; i < _values.Length; i++) _values[i] = Value(i);
            if (mode == "split")
            {
                // The blades stay in their clusters while the data moves each tip every frame.
                _split ??= new StaticGeometry([batch with { Bounds = new(new(-3, -1, -4), new(3, 3, 1)) }], 8);
                _split.AppendVisible(scene);
            }
            else if (written) scene.Batches.Add(batch);
            else
            {
                if (_page == null)
                {
                    // Cull the first block, so the current draw no longer starts at the first
                    // transform of the original page. Motion must use the same compacted order.
                    _page = new ResidentScene();
                    _page.Add(batch with
                    {
                        Instances = [new(Matrix4x4.CreateTranslation(100, 0, 0), Vector4.One)],
                        Data = [Vector4.One]
                    });
                    _page.Add(batch);
                }
                _page.AppendTo(scene);
            }
            return scene;
        }
        if (mode == "placed")
        {
            if (_foliage == null)
            {
                var mesh = new Mesh(Blade, BladeIndices) { Shading = _placed.CreateMaterial(factors).With("wind", wind).With("lift", fixture.Lift) };
                // The ground lies elsewhere until the plants have to be placed again.
                float ground = 5;
                _foliage = new((_, _) => ground, 16, new FoliageLayer(new PlacedPlants(Plants()), new FoliageLevel(0, mesh))
                    { Reach = 40, Dense = 1, Blend = false, Sway = .5f, Shadow = mesh });
                _foliage.Append(new Scene { Lighting = scene.Lighting });
                ground = 0;
                _foliage.Invalidate(new(-4, -6), new(4, 2));
            }
            _foliage.Append(scene);
            return scene;
        }
        var still = _still.CreateMaterial(factors);
        for (int i = 0; i < blades.Length; i++)
        {
            var (model, color) = (blades[i].Model, blades[i].Color);
            if (mode == "rest")
            {
                scene.Batches.Add(new(new Mesh(Blade, BladeIndices) { Shading = still }, [blades[i]]));
                continue;
            }
            // One mesh per blade, bent in world space and drawn with an identity transform.
            // Rewriting the same array keeps the previous positions for the motion pass.
            if (!_bent.TryGetValue(i, out var bent))
            {
                _bent[i] = bent = new Vertex[Blade.Length];
                _meshes[i] = new Mesh(bent, BladeIndices) { Shading = still };
            }
            for (int v = 0; v < Blade.Length; v++)
            {
                var world = Vector3.Transform(Blade[v].Position, model);
                var normal = Vector3.Normalize(Vector3.TransformNormal(Blade[v].Normal, model));
                bent[v] = Blade[v] with
                {
                    Position = Bend(world, Blade[v].Position, model.Translation, color, time, wind, fixture.Lift),
                    Normal = normal
                };
            }
            _meshes[i].MarkVerticesChanged();
            scene.Batches.Add(new(_meshes[i], [new(Matrix4x4.Identity, color)]));
        }
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(string json, string mode, int frame)
    {
        Renderer.Host.CompactGeometry = mode == "compact";
        Renderer.Render(Build(json, mode, frame));
        if (Renderer.Host.MotionInDepthPass != (mode == "shared"))
            throw new InvalidOperationException("Unexpected motion pass selection.");
    }
#else
    // Arguments: width, height, mode and an optional quality preset. Writes one PNG per time and, for each frame after the first,
    // the motion vectors as raw little-endian floats.
    public static void Main(string[] args)
    {
        int width = int.Parse(args[0]), height = int.Parse(args[1]);
        string mode = args[2];
        string input = Console.In.ReadToEnd();
        int frames = JsonSerializer.Deserialize(input, FixtureJson.Default.Fixture)!.Times.Length;
        string quality = args.Length > 3 ? args[3] : "review";
        using var host = new NativeHost(width, height, true, "Vertex functions", quality)
            { CaptureMotion = true, CompactGeometry = mode == "compact" };
        for (int i = 0; i < frames; i++)
        {
            host.Draw(Build(input, mode, i), $"{mode}-{i}.png");
            if (host.MotionInDepthPass != (mode == "shared"))
                throw new InvalidOperationException($"Unexpected motion pass selection. {host.SeparateMotion}");
            if (host.MotionVectors is { } motion)
                File.WriteAllBytes($"{mode}-{i}.motion", System.Runtime.InteropServices.MemoryMarshal.AsBytes(motion.AsSpan()).ToArray());
        }
        Console.WriteLine($"{{\"surfacePipelines\":{host.SurfacePipelines},\"temporal\":\"{host.TemporalStatus}\",\"samples\":{host.LitSamples}}}");
    }
#endif
}
