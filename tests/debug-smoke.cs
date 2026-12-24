// Check debug captures on desktop and browser, then trace a faulty asset from a pixel to its file and draw.
//
// The fixture part draws every debug pass of debug-fixture.cs on the desktop with Lavapipe and in Chromium
// WebGPU and compares interior pixels with values derived from the same numbers. The project part captures
// normals of a new project through the CLI, finds the panel whose normals face away from the camera and
// names its OBJ file and draw from one pixel. Needs Lavapipe and Chromium.
// Usage: dotnet run tests/debug-smoke.cs -- [--out NEW_DIRECTORY]
// CI scenes: Compare every debug capture pass with a reference and trace reversed normals to their OBJ file
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 128, Height = 64;
string[] views = ["frame", "albedo", "normals", "roughness", "depth", "ids", "direct", "indirect", "reflections", "shadows", "motion", "overdraw"];
// The normal frame first and last checks that debug passes leave the host as they found it.
string[] requests = ["frame", .. views.Skip(1), "indirect+env", "reflections+env", "frame"];
double[] eye = [0, 0, 10];
double[] sun = [0, .6, .8];
double cos30 = Math.Sqrt(3) / 2, sin30 = .5;
// Front-most objects of the second frame: name, draw, rectangle, depth, base color, metallic, roughness.
// The panel turns 30 degrees about Y, so its rectangle is the projection and its depth varies with x.
Body[] objects =
[
    new("legacy", 8, (3, 4, 1, 2), 0, [.25, .75, .5], 0, 1),
    new("front", 3, (1.5, 2.5, -.5, .5), .5, [.9, .9, .2], 0, .3),
    new("tile", 6, (.25, .75, 1, 1.5), 0, [.9, .9, .9], 0, .6),
    new("pane", 5, (-.5, .5, -1.8, -1.2), 0, [.3, .5, .9], 0, .4),
    new("panel", 1, (-2.5 - cos30, -2.5 + cos30, -1, 1), null, [.1, .6, .3], .5, .25),
    new("back", 2, (1, 3, -1, 1), -1, [.2, .2, .9], 0, .5),
    new("wall", 0, (-4, 4, -2, 2), -2, [.8, .3, .1], 0, .7),
];
// Fragments that pass the depth test: the wall, then whatever covers it. The hidden card fails.
var layers = new Dictionary<string, int> { ["wall"] = 1, ["panel"] = 2, ["back"] = 2, ["front"] = 3, ["tile"] = 2, ["pane"] = 2, ["legacy"] = 2 };
(double, double, double, double) shadowCaster = (-1, 0, -.5, .3); // The shadow-only caster on the wall.
(double, double, double, double) trail = (-.25, .25, 1, 1.5); // Where the tile was in the first motion frame.

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "debug-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-debug-");
    await Fixture(scratch.Path, output);
    Trace(scratch.Path, output);
});

static double Srgb(double x)
{
    x = Math.Clamp(x, 0, 1);
    return 255 * (x <= .0031308 ? 12.92 * x : 1.055 * Math.Pow(x, 1 / 2.4) - .055);
}

static double[] Unit(double[] v)
{
    var length = Math.Sqrt(v.Sum(c => c * c));
    return [.. v.Select(c => c / length)];
}

static double Dot(double[] a, double[] b) => a.Zip(b, (i, j) => i * j).Sum();

// directBrdf in lit.frag.
static double[] Brdf(double[] color, double metallic, double roughness, double[] n, double[] v, double[] l)
{
    roughness = Math.Max(roughness, .045);
    var h = Unit([.. v.Zip(l, (p, q) => p + q)]);
    double nl = Math.Clamp(Dot(n, l), 0, 1), nv = Math.Clamp(Dot(n, v), 0, 1);
    double nh = Math.Clamp(Dot(n, h), 0, 1), vh = Math.Clamp(Dot(v, h), 0, 1);
    var a2 = Math.Pow(roughness, 4);
    var f = (1 - nh * nh) + a2 * nh * nh;
    var distribution = a2 / (Math.PI * f * f);
    var smith = nl * Math.Sqrt(nv * nv * (1 - a2) + a2) + nv * Math.Sqrt(nl * nl * (1 - a2) + a2);
    var specular = smith > 0 ? distribution * (.5 / smith) : 0;
    var schlick = Math.Pow(1 - vh, 5);
    var fresnel = .04 + .96 * schlick;
    return [.. color.Select(c =>
    {
        var dielectric = c / Math.PI + (specular - c / Math.PI) * fresnel;
        var metal = (c + (1 - c) * schlick) * specular;
        return Math.PI * nl * (dielectric + (metal - dielectric) * metallic);
    })];
}

static (double X, double Y) World(int px, int py) => ((px + .5) / 16 - 4, 2 - (py + .5) / 16);

static bool Near(double x, double y, (double X0, double X1, double Y0, double Y1) r, double margin) =>
    r.X0 - margin < x && x < r.X1 + margin && r.Y0 - margin < y && y < r.Y1 + margin
    && !(r.X0 + margin < x && x < r.X1 - margin && r.Y0 + margin < y && y < r.Y1 - margin);

static bool Inside(double x, double y, (double X0, double X1, double Y0, double Y1) r) => r.X0 < x && x < r.X1 && r.Y0 < y && y < r.Y1;

// The front-most object, or null near any edge where rasterization may pick either side.
Body? Surface(int px, int py, double margin = 1.5 / 16)
{
    var (x, y) = World(px, py);
    if (objects[..^1].Any(o => Near(x, y, o.Rect, margin)))
        return null;
    return objects.First(o => Inside(x, y, o.Rect));
}

double[]? Expected(string view, int px, int py)
{
    if (Surface(px, py) is not { } o)
        return null;
    var (x, y) = World(px, py);
    var z = o.Name == "panel" ? -(x + 2.5) * Math.Tan(30 * Math.PI / 180) : o.Depth!.Value;
    double[] n = o.Name == "panel" ? [sin30, 0, cos30] : [0, 0, 1];
    var shadowed = o.Name == "wall" && Inside(x, y, shadowCaster);
    if (view is "direct" or "shadows" && o.Name == "wall" && Near(x, y, shadowCaster, 4 / 16.0))
        return null;
    var legacy = o.Name == "legacy";
    double[] Gray(double v) => [v, v, v];
    switch (view)
    {
        case "albedo":
            return legacy ? [.. o.Base.Select(c => c * 255)] : [.. o.Base.Select(Srgb)];
        case "normals":
            return [.. n.Select(c => 255 * (.5 * c + .5))];
        case "roughness":
            return Gray(255 * Math.Max(o.Roughness, .045));
        case "depth":
            var d = Math.Sqrt(Math.Pow(x - eye[0], 2) + Math.Pow(y - eye[1], 2) + Math.Pow(z - eye[2], 2));
            return Gray(255 * (1 - Math.Log2(1 + d) / Math.Log2(1025)));
        case "ids":
            var c = (o.Draw + 1) * 0x9E3779 & 0xFFFFFF;
            return [c >> 16, c >> 8 & 255, c & 255];
        case "shadows":
            return Gray(shadowed ? 0 : 255);
        case "direct":
            if (legacy)
                return [.. o.Base.Zip([1.04, .66, .314], (b, k) => 255 * Math.Min(1, b * k * .8))];
            var v = Unit([eye[0] - x, eye[1] - y, eye[2] - z]);
            return [.. Brdf(o.Base, o.Metallic, o.Roughness, n, v, sun).Select(l => Srgb(shadowed ? 0 : l))];
        case "indirect":
            if (legacy)
                return [.. o.Base.Zip([.51, .537, .632], (b, s) => 255 * b * s)];
            return [.. o.Base.Select(b => Srgb(.12 * b * (1 - o.Metallic)))];
        case "reflections":
            return [0, 0, 0];
        case "overdraw":
            return Gray(4 * layers[o.Name]);
        case "motion":
            if (Near(x, y, trail, 1.5 / 16) || Inside(x, y, trail))
                return null;
            return [o.Name == "tile" ? 192 : 128, 128, 255];
        default:
            throw new ArgumentException(view);
    }
}

(int Checked, double Worst) VerifyView(Rgb image, string view, string label)
{
    var (count, worst) = (0, 0.0);
    var tolerance = view is "ids" or "overdraw" ? 0 : view != "direct" ? 1.6 : 2.6;
    for (var py = 0; py < Height; py++)
        for (var px = 0; px < Width; px++)
        {
            if (Expected(view, px, py) is not { } target)
                continue;
            var (r, g, b) = image.Pixel(px, py);
            var error = Math.Max(Math.Max(Math.Abs(r - target[0]), Math.Abs(g - target[1])), Math.Abs(b - target[2]));
            Check.That(error <= tolerance, (label, view, px, py, string.Join(",", target.Select(t => Math.Round(t, 1))), (r, g, b)));
            worst = Math.Max(worst, error);
            count++;
        }
    Check.That(count > 3000, (label, view, count));
    return (count, worst);
}

Dictionary<string, Rgb> Images(JsonNode[] results, string folder, bool web, string? output)
{
    var host = web ? "web" : "sdl";
    var shots = new List<Rgb>();
    Check.Equal(requests.Length, results.Length);
    for (var i = 0; i < requests.Length; i++)
    {
        var (request, data) = (requests[i], results[i]);
        Check.Equal(request, (string)data["request"]!);
        var rgb = RenderProbe.Frame(data, web, Path.Combine(folder, $"{request}.png"), output, $"{host}-{request}");
        Check.That(rgb.Width == Width && rgb.Height == Height, (host, request, rgb.Width, rgb.Height));
        var stages = data["stages"]!.AsArray().Select(s => (string)s!).Select(s => char.ToLowerInvariant(s[0]) + s[1..]).ToArray();
        var name = request.Split('+')[0];
        if (name == "frame")
            Check.That(stages.Contains("postProcess"), (host, string.Join(",", stages)));
        else
        {
            // A debug frame draws no fog or HUD, and only motion keeps the motion stage.
            Check.That(stages[..3].SequenceEqual(["shadow", "opaque", "transparent"]) && stages[^1] == "postProcess", (host, request, string.Join(",", stages)));
            Check.That(stages.Contains("motion") == (name == "motion"), (host, request, string.Join(",", stages)));
            Check.That((string?)data["worldFormat"] == "rgba8", (host, request, data.ToJsonString()));
        }
        shots.Add(rgb);
    }
    Check.That(shots[0].SameAs(shots[^1]), $"{host}: the normal frame changed after debug passes");
    return requests[..^1].Zip(shots).ToDictionary(p => p.First, p => p.Second);
}

async Task Fixture(string root, string? output)
{
    string native = Path.Combine(root, "native"), browser = Path.Combine(root, "browser");
    RenderProbe.Build(native, "debug", web: false);
    RenderProbe.Build(browser, "debug", web: true);
    var sdl = Images(RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(180), requests)), native, false, output);
    var page = new { requests = requests.Select(r => new { request = r, view = Array.IndexOf(views, r.Split('+')[0]), environment = r.EndsWith("+env") }).ToArray() };
    var result = (await RenderProbe.WebGpu(browser, "debug", [("all", page)]))["all"]!.AsArray();
    var web = Images([.. result.Select(r => r!)], browser, true, output);
    foreach (var view in views.Skip(1))
        foreach (var (host, shots) in new[] { ("sdl", sdl), ("web", web) })
        {
            var (count, worst) = VerifyView(shots[view], view, host);
            Console.WriteLine($"{host} {view}: {count} pixels within {worst:0.0}/255");
        }
    foreach (var request in requests[..^1])
    {
        var (x, y) = (sdl[request], web[request]);
        var largest = 0;
        for (var py = 0; py < Height; py++)
            for (var px = 0; px < Width; px++)
                if (Surface(px, py, 2.5 / 16) is not null)
                {
                    var (p, q) = (x.Pixel(px, py), y.Pixel(px, py));
                    largest = Math.Max(largest, Math.Max(Math.Max(Math.Abs(p.R - q.R), Math.Abs(p.G - q.G)), Math.Abs(p.B - q.B)));
                }
        var limit = request is "ids" or "overdraw" ? 0 : 3;
        Check.That(largest <= limit, (request, largest));
    }
    // The uniform sky reflects from every surface and lights the diffuse term.
    foreach (var (host, shots) in new[] { ("sdl", sdl), ("web", web) })
        foreach (var (px, py) in new[] { (10, 10), (30, 32) })
        {
            var (r, g, b) = shots["reflections+env"].Pixel(px, py);
            Check.That(r + g + b > 60, (host, px, py));
            Check.That(shots["indirect+env"].Pixel(px, py) != shots["indirect"].Pixel(px, py), host);
        }
    Console.WriteLine($"desktop and browser matched {requests.Length - 2} debug captures");
}

static string Panel(int normal)
{
    var corners = string.Join("\n", new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }.Select(c => $"v {c.Item1} {c.Item2} 0"));
    return $"{corners}\nvn 0 0 {normal}\nvt 0 0\nf 1/1/1 2/1/1 3/1/1\nf 1/1/1 3/1/1 4/1/1\n";
}

static void Trace(string work, string? output)
{
    var project = Path.Combine(work, "Faulty Panel");
    var environment = new Dictionary<string, string> { ["MANTIS_ROOT"] = Repo.Root, ["MSBUILDDISABLENODEREUSE"] = "1" };
    (int Code, string Output, string Error) Command(string command, params object[] rest)
    {
        string[] target = command == "new" ? [] : ["--project", project];
        return Cli.Run(TimeSpan.FromSeconds(600), environment, [command, .. rest.Select(a => a.ToString()!), .. target]);
    }
    JsonNode Json(string command, params object[] rest)
    {
        var (code, stdout, stderr) = Command(command, rest);
        Check.That(code == 0, (command, string.Join(" ", rest), stderr, stdout[..Math.Min(stdout.Length, 2000)]));
        return JsonNode.Parse(stdout)!;
    }

    Json("new", project);
    File.Delete(Path.Combine(project, "Harbor.cs"));
    File.WriteAllText(Path.Combine(project, "Game.cs"), Game);
    var models = Path.Combine(project, "Assets", "models");
    Directory.CreateDirectory(models);
    File.WriteAllText(Path.Combine(models, "sound.obj"), Panel(1));
    File.WriteAllText(Path.Combine(models, "faulty.obj"), Panel(-1));
    File.WriteAllText(Path.Combine(project, "Assets", "manifest.json"),
        """{"meshes": {"sound": "models/sound.obj", "faulty": "models/faulty.obj"}}""");
    var run = Json("run", "--verify", "--expect-complete");
    Check.That((bool)run["verified"]!, run.ToJsonString());
    object[] size = ["--width", 480, "--height", 270, "--tick", 5];
    var normals = Json("capture", [.. size, "--pass", "normals", "--out", Path.Combine(work, "normals.png")]);
    Check.That((string?)normals["debug"]!["pass"] == "normals" && normals["debug"]!["draws"] is null, normals["debug"]!.ToJsonString());
    var png = File.ReadAllBytes((string)normals["path"]!);
    var rgb = Rgb.FromPng(png);
    if (output is not null)
        File.WriteAllBytes(Path.Combine(output, "faulty-normals.png"), png);
    // A surface facing the camera has blue above 128. Reversed normals point away from it. The
    // background is black.
    var away = new List<(int X, int Y)>();
    var toward = 0;
    for (var y = 0; y < 270; y++)
        for (var x = 0; x < 480; x++)
        {
            var (r, _, b) = rgb.Pixel(x, y);
            if (b < 100 && 100 < r)
                away.Add((x, y));
            if (b > 200)
                toward++;
        }
    Check.That(away.Count > 2000 && toward > 2000, (away.Count, toward));
    var (px, py) = (away.Select(p => p.X).Order().ElementAt(away.Count / 2), away.Select(p => p.Y).Order().ElementAt(away.Count / 2));
    Check.That(away.Contains((px, py)), (px, py));
    var traced = Json("capture", ["--no-build", .. size, "--pass", "normals", "--x", px, "--y", py, "--out", Path.Combine(work, "normals-pixel.png")]);
    var pixel = traced["debug"]!["pixel"]!;
    var (pr, pg, pb) = rgb.Pixel(px, py);
    Check.That((int)pixel["x"]! == px && (int)pixel["y"]! == py
        && pixel["rgba"]!.AsArray().Take(3).Select(v => (int)v!).SequenceEqual([pr, pg, pb]), pixel.ToJsonString());
    var hit = pixel["hit"]!;
    Check.That((int)hit["draw"]! == 1 && (string?)hit["objectId"] == "faulty", hit.ToJsonString());
    Check.Json("""{"asset": "faulty", "file": "Assets/models/faulty.obj", "part": null, "material": null}""", hit["source"]);
    // The object ID capture names every draw, and its pixel decodes to the same draw.
    var ids = Json("capture", ["--no-build", .. size, "--pass", "ids", "--x", px, "--y", py, "--out", Path.Combine(work, "ids.png")]);
    var draws = ids["debug"]!["draws"]!.AsArray();
    var idPng = File.ReadAllBytes((string)ids["path"]!);
    var (ir, ig, ib) = Rgb.FromPng(idPng).Pixel(px, py);
    if (output is not null)
        File.WriteAllBytes(Path.Combine(output, "faulty-ids.png"), idPng);
    var color = $"#{ir:x2}{ig:x2}{ib:x2}";
    var legend = draws.FirstOrDefault(d => (string?)d!["color"] == color);
    Check.That(JsonNode.DeepEquals(legend, hit) && JsonNode.DeepEquals(hit, ids["debug"]!["pixel"]!["hit"]), (legend?.ToJsonString(), hit.ToJsonString()));
    Check.That(draws.Select(d => (string)d!["source"]!["file"]!).SequenceEqual(["Assets/models/sound.obj", "Assets/models/faulty.obj"]), draws.ToJsonString());
    // The CPU picker agrees.
    var pick = Json("pick", ["--no-build", .. size, "--x", px, "--y", py]);
    Check.That((int)pick["hit"]!["draw"]! == 1 && (string?)pick["hit"]!["source"]!["file"] == "Assets/models/faulty.obj", pick.ToJsonString());
    var (code, _, error) = Command("capture", "--no-build", "--pass", "albedos", "--out", Path.Combine(work, "bad.png"));
    Check.That(code == 2 && error.Contains("Unknown debug pass"), (code, error));
    Console.WriteLine($"Traced the reversed normals at pixel {px}, {py} to draw 1 in Assets/models/faulty.obj");
}

record Body(string Name, int Draw, (double X0, double X1, double Y0, double Y1) Rect, double? Depth, double[] Base, double Metallic, double Roughness);

partial class Program
{
    const string Game = """
        using System.Numerics;
        using System.Text.Json.Nodes;
        using Mantis.Core;
        using Mantis.Game;
        using Mantis.Rendering;

        namespace MantisProject;

        // Two painted panels from OBJ files. The second was exported with its normals reversed.
        public sealed class ProjectGame : Game
        {
            private readonly Scene _scene = new() { ClearColor = new(.05f, .06f, .08f, 1) };
            public override string Title => "Faulty Panel";
            public override bool Cinematic => true;
            public override bool SupportsViewSwitch => false;
            public override bool IsComplete => Tick == 10;
            public override Replay<GameInput> Replay { get; } = new(Enumerable.Range(1, 10)
                .Select(t => new ScheduledInput<GameInput>(t, GameInput.East)).ToArray());
            public override JsonObject State => new() { ["tick"] = Tick };
            protected override void OnReset() { }
            protected override void OnTick(GameInput input) { }

            public ProjectGame()
            {
                var assets = Assets.Load(typeof(ProjectGame).Assembly);
                Vector3 eye = new(0, 0, 6), sun = Vector3.Normalize(new(.3f, .5f, 1));
                _scene.Lighting = new(Lighting.DirectionalShadow(Vector3.Zero, sun, 10), new(eye, 0), new(sun, 1), default, default);
                _scene.ViewProjection = Matrix4x4.CreateLookAt(eye, Vector3.Zero, Vector3.UnitY)
                    * Matrix4x4.CreatePerspectiveFieldOfView(.9f, 16f / 9, .1f, 50);
                void Panel(string id, float x)
                {
                    var mesh = assets.Mesh(id);
                    var painted = new Mesh(mesh.Vertices, mesh.Indices)
                    {
                        Material = new PbrMaterial(new(.7f, .55f, .3f, 1), 0, .5f, Vector3.Zero)
                    };
                    _scene.Batches.Add(new(painted, [new(Matrix4x4.CreateTranslation(x, 0, 0), Vector4.One)]) { Id = id });
                }
                Panel("sound", -1.2f);
                Panel("faulty", 1.2f);
            }

            public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => _scene;
        }

        """;
}
