using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using System.Text.Json;
using Mantis.Native;
#endif

namespace Mantis.Probe;

// A village on flat ground: a closed room whose roof can open, an archway, a turned roof and 56 more roofs.
internal static partial class Program
{
    // Frame fields. State: 0 dry, 1 wet or snowy without a map, 2 with the map, 3 the room from inside without rain,
    // 4 the same with rain, 5 the village from outside, 6 without the map, 7 the ground in the colors of rainShelter and snowShelter,
    // 8 the ground under puddles, or under snow with a track, 9 the same with a surface that takes none in the west and half in the middle,
    // 10 wet ground without puddles whose surface stays dry in the west and gets half as wet in the middle. Then snow, wind in tenths of a unit, camera, open roof, wait.
    private const int Dry = 0, Open = 1, Mapped = 2, Inside = 3, InsideRain = 4, Outside = 5, Bare = 6, Asked = 7, Pools = 8, Drained = 9, Dried = 10;

    // A surface that shows what the shader functions say, one that sets how much water stands on it, and one that sets how wet it gets. See rain-map-smoke.cs.
    private static SurfaceShader? _asked, _drained, _dried;
    private static void LoadSurfaces(string surfaces)
    {
        if (_asked != null) return;
        var loaded = surfaces.Split(',').Select(s => SurfaceShader.Load(new MemoryStream(Convert.FromBase64String(s)))).ToArray();
        (_asked, _drained, _dried) = (loaded[0], loaded[1], loaded[2]);
    }

    private static readonly Mesh Stone = new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
        { Material = new PbrMaterial(new(.42f, .4f, .37f, 1), 0, .85f) };

    private static Instance Box(Vector3 center, Vector3 size, float turn = 0) => new(Matrix4x4.CreateScale(size)
        * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(center), new(.9f, .7f, .55f, 1));

    // A wide track from west to east, which leaves pressed snow.
    private static readonly SnowTracks Prints = Track();
    private static SnowTracks Track()
    {
        var tracks = new SnowTracks(new WeatherTimeline(1, new WeatherRates(), new WeatherKey(0)), 512, .1f);
        tracks.Press(new(0, new(-20, 0, 0), new(20, 0, 0), 4, .6f));
        return tracks;
    }

    private sealed class Village
    {
        public readonly RainMap Map = new();
        private readonly ResidentGroups _groups = new();
        private readonly ResidentScene _roofs = new();
        private readonly Batch _still;
        private readonly int _roof;
        private bool _open;

        public Village(int bricks = 0)
        {
            var still = new List<Instance>
            {
                // The room's walls, up to the roof.
                Box(new(-2.9f, 1.5f, 0), new(.2f, 3, 6)), Box(new(2.9f, 1.5f, 0), new(.2f, 3, 6)),
                Box(new(0, 1.5f, -2.9f), new(6, 3, .2f)), Box(new(0, 1.5f, 2.9f), new(6, 3, .2f)),
                // A turned roof, the piers of an archway, then its vault.
                Box(new(-8, 3, 0), new(4, .2f, 6), .6f), Box(new(6.2f, 1, 0), new(.3f, 2, 3)), Box(new(10.2f, 1, 0), new(.3f, 2, 3))
            };
            for (int i = 0; i < 12; i++)
            {
                float a = MathF.PI * (i + .5f) / 12;
                still.Add(new(Matrix4x4.CreateScale(.3f, .56f, 3) * Matrix4x4.CreateRotationZ(a)
                    * Matrix4x4.CreateTranslation(8.2f - 2 * MathF.Cos(a), 2 + 2 * MathF.Sin(a), 0), new(.9f, .7f, .55f, 1)));
            }
            for (int i = 0; i < 64; i++)
            {
                var at = new Vector3(i % 8 * 10 - 35, 3 + i % 3, i / 8 * 10 - 35);
                if (MathF.Abs(at.Z) > 8 || MathF.Abs(at.X) > 16) still.Add(Box(at, new(7, .2f, 5), i * .37f));
            }
            // Small stones for the measurements, in piles around the village.
            var random = new Random(4);
            for (int i = 0; i < bricks; i++)
                still.Add(Box(new(random.NextSingle() * 120 - 60, random.NextSingle() * 3, random.NextSingle() * 120 - 60),
                    new(.4f, .15f, .2f), random.NextSingle() * 6));
            _still = new(Stone, [.. still]);
            _roof = _groups.Add(Roof(false));
        }

        private ResidentPart Roof(bool open)
        {
            var part = new ResidentPart();
            var tiles = new List<Instance>();
            for (int x = 0; x < 12; x++)
                for (int z = 0; z < 12; z++)
                    if (!open || x is < 4 or > 7 || z is < 4 or > 7) tiles.Add(Box(new(x * .5f - 2.75f, 3.1f, z * .5f - 2.75f), new(.5f, .2f, .5f)));
            foreach (var pass in new[] { RenderPass.Shadow, RenderPass.Color })
                part.In(_roofs).Add(new Batch(Stone, [.. tiles]) { Passes = pass });
            return part;
        }

        public Scene Frame(int[] f, int width, int height, float walk = 0)
        {
            int state = f[0];
            bool snow = f[1] != 0, plan = state is <= Mapped or >= Asked;
            var wind = new Vector2(f[2] / 10f, f[2] / 25f);
            if (_open != (f[4] != 0))
            {
                _open = !_open;
                _groups.Replace(_roof, Roof(_open));
            }
            // The plan looks straight down on the ground. Its roofs only cast, so they hide nothing.
            var eye = plan ? new Vector3(walk, 1.7f, 0) : state is Outside or Bare ? new(4, 7, 17) : new(0, 1.7f, 2.4f);
            float aspect = (float)width / height, reach = f[3] == 0 ? 12 : 48;
            var scene = new Scene
            {
                ViewProjection = plan
                    ? Matrix4x4.CreateLookAt(new(0, 50, 0), Vector3.Zero, -Vector3.UnitZ) * Matrix4x4.CreateOrthographic(reach * 2 * aspect, reach * 2, 1, 60)
                    : Matrix4x4.CreateLookAt(eye, state >= Outside ? new(0, 1, 0) : new(0, 1.2f, -2), Vector3.UnitY)
                        * Matrix4x4.CreatePerspectiveFieldOfView(1.1f, aspect, .1f, 150),
                Lighting = new(Matrix4x4.Identity, new(eye, 1), new(Vector3.Normalize(new(.4f, .7f, .5f)), 1), default, default),
                SunShadows = new() { Cascades = 2, Distance = 60, Resolution = 1024 },
                ClearColor = new(.3f, .35f, .4f, 1)
            };
            // The surface terms alone in the plan, falling rain in the pictures from the ground.
            var weather = new Weather { Wind = wind, Wetness = snow ? 0 : 1, SnowCover = snow ? 1 : 0 };
            scene.Weather = state switch
            {
                Dry => null, InsideRain => weather with { Rain = 1, Snow = .5f, Ripples = 0 },
                Outside or Bare => weather with { Rain = 1, Puddles = .5f },
                Pools or Drained => weather with { Puddles = snow ? 0 : .5f }, _ => weather
            };
            if (snow && state is (Pools or Drained)) Prints.Update(scene, 0);
            if (!plan) scene.Atmosphere = new Atmosphere { Density = 0, Ambient = new(.3f, .33f, .36f), Steps = 4, LocalLights = 0 };
            var shader = state == Asked ? _asked : state == Drained ? _drained : state == Dried ? _dried : null;
            var ground = shader != null ? new Mesh(Stone.Vertices, Stone.Indices) { Shading = shader.CreateMaterial(Stone.Material!.Value) } : Stone;
            scene.Add(ground, [Box(new(0, -.5f, 0), new(300, 1, 300))]);
            scene.Batches.Add(plan ? _still with { Passes = RenderPass.Shadow } : _still);
            _groups.Update(scene, wait: true);
            _roofs.AppendTo(scene);
            if (plan) scene.Batches.RemoveAll(b => b.Passes == RenderPass.Color);
            if (state is not (Open or Bare or Pools or Drained or Dried)) Map.Update(scene, wait: f[5] != 0);
            return scene;
        }

        // What Weather.Cover says about the ground in each pixel of the plan: 0 open, 1 covered, 2 on an edge.
        public static string Cover(Scene scene, int[] f, int width, int height)
        {
            if (f[0] is not (Mapped or Asked)) return "";
            var text = new char[width * height];
            float reach = f[3] == 0 ? 12 : 48;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float least = 1, most = 0;
                    for (int corner = 0; corner < 5; corner++)
                    {
                        var (dx, dy) = corner == 4 ? (.5f, .5f) : (corner % 2 * 1.2f - .1f, corner / 2 * 1.2f - .1f);
                        var at = new Vector3(((x + dx) / width * 2 - 1) * reach * width / height, 0, ((y + dy) / height * 2 - 1) * reach);
                        float cover = scene.Weather!.Cover(at);
                        (least, most) = (MathF.Min(least, cover), MathF.Max(most, cover));
                    }
                    text[y * width + x] = most == 0 ? '0' : least == 1 ? '1' : '2';
                }
            return new(text);
        }
    }

    private static Village _village = new();

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static string Render(int width, int height, int[] frame, string surface)
    {
        LoadSurfaces(surface);
        var scene = _village.Frame(frame, width, height);
        Renderer.Render(scene);
        return Village.Cover(scene, frame, width, height);
    }
#else
    // Usage: width height frame..., or measure BRICKS
    public static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        if (args[0] == "measure")
        {
            Measure(int.Parse(args[1]));
            return;
        }
        int width = int.Parse(args[0]), height = int.Parse(args[1]);
        LoadSurfaces(Console.In.ReadToEnd());
        using var host = new NativeHost(width, height, true, "Rain map", "review");
        for (int i = 2; i < args.Length; i++)
        {
            var frame = args[i].Split(',').Select(int.Parse).ToArray();
            var scene = _village.Frame(frame, width, height);
            host.Draw(scene, $"{i - 2}.png");
            Console.WriteLine(JsonSerializer.Serialize(new { cover = Village.Cover(scene, frame, width, height), bytes = host.RainMapBytes }));
        }
    }

    // Time the thread that draws and the redraw itself, for a still eye, a walking eye, a roof that breaks and a new wind.
    private static void Measure(int bricks)
    {
        using var host = new NativeHost(320, 192, true, "Rain map", "review") { ProfileFrames = true };
        _village = new(bricks);
        if (bricks == 0)
        {
            // The whole frame on a software renderer, falling rain included, with and without the map.
            var times = new Dictionary<int, List<double>> { [Bare] = [], [Outside] = [] };
            for (int i = 0; i < 160; i++)
            {
                int state = i / 20 % 2 == 0 ? Bare : Outside;
                long start = Stopwatch.GetTimestamp();
                host.Draw(_village.Frame([state, 0, 20, 0, 1, 1], 320, 192));
                if (i % 20 > 4) times[state].Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            }
            foreach (var (state, list) in times)
            {
                list.Sort();
                Console.WriteLine($"rainy village at 320 x 192 {(state == Bare ? "without" : "with")} the map: {list[list.Count / 2]:0.0} ms median frame");
            }
        }
        int[] Now(int hole, int wind, int wait) => [Mapped, 0, wind, 0, hole, wait];
        for (int i = 0; i < 20; i++) host.Draw(_village.Frame(Now(i % 2, 20, 1), 320, 192));
        foreach (var name in new[] { "still", "walk", "break", "wind" })
            foreach (int wait in new[] { 0, 1 })
            {
                var update = new List<double>();
                var draw = new List<double>();
                double upload = 0;
                long bytes = 0, tiles = _village.Map.DrawnTiles;
                int hole = 0, wind = 20, frames = 240;
                float walk = 0;
                for (int i = 0; i < frames; i++)
                {
                    // Walk five units a second, or change something four times a second.
                    if (name == "walk") walk += 5f / 60;
                    if (i % 15 == 0 && name == "break") hole ^= 1;
                    if (i % 15 == 0 && name == "wind") wind = wind == 20 ? 30 : 20;
                    long before = _village.Map.DrawnTiles;
                    var scene = _village.Frame(Now(hole, wind, wait), 320, 192, walk);
                    update.Add(_village.Map.UpdateMs);
                    if (_village.Map.DrawnTiles != before) draw.Add(_village.Map.DrawMs);
                    host.Draw(scene);
                    bytes += host.RainMapBytes;
                    if (host.RainMapBytes != 0) upload = Math.Max(upload, host.LastTimings.SubmissionMs);
                    if (wait == 0) Thread.Sleep(2);
                }
                update.Sort();
                draw.Sort();
                Console.WriteLine($"{bricks,6} bricks, {name,-5} {(wait == 1 ? "waiting" : "playing")}: update {update[frames / 2]:0.000} ms median, "
                    + $"{update[^1]:0.00} ms worst; {draw.Count} redraws, {(draw.Count == 0 ? 0 : draw[draw.Count / 2]):0.00} ms median, "
                    + $"{(_village.Map.DrawnTiles - tiles) / Math.Max(1.0, draw.Count):0} squares and {bytes / 1024 / Math.Max(1, draw.Count)} KiB each; worst submission {upload:0.0} ms");
            }
    }
#endif
}
