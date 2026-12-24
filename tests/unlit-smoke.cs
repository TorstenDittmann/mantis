// Prepare an unlit function, then compare every blend, depth, culling and fog combination with a
// scalar reference on the desktop and in the browser.
// Usage: dotnet run tests/unlit-smoke.cs -- [--out NEW_DIRECTORY]
// CI materials: Prepare an unlit function and compare every blend, depth, culling and fog combination with a reference on Vulkan and WebGPU
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const string Source = """
    // The instance color sets the color and coverage. tint keeps its default of one.
    void unlit(inout Unlit u, SurfaceInput i) {
        u.color *= tint.rgb * i.instance.rgb;
        u.alpha = tint.a * i.instance.a;
    }

    """;
const int Width = 192, Height = 96;
// The numbers in unlit-fixture.cs.
double[] wall = [.1, .3, .6], occluder = [.8, .2, .1], quad = [.2, .9, .4], premultiplied = [.1, .45, .2], behind = [.9, .9, .2];
double[] haze = [.7, .75, .8, .1];
const double Alpha = .5;
int[] frames = [0, 1, 0, 1];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "unlit-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-unlit-");
    var surface = Convert.ToBase64String(Prepare(scratch.Path));
    // Guard the reference: every column of each frame differs from the bare wall somewhere, except the culled ones.
    for (var column = 0; column < 8; column++)
        foreach (var frame in new[] { 0, 1 })
        {
            bool culled = frame == 1 && column is 1 or 4;
            var target = Expected(frame, column * 24 + 12, 20)!;
            Check.That(culled == target.Zip(wall.Select(Srgb)).All(p => Math.Abs(p.First - p.Second) < .5), (frame, column));
        }
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "unlit", web: false);
    RenderProbe.Build(browser, "unlit", web: true);
    var samples = new Dictionary<string, int>();
    foreach (var quality in new[] { "review", "cinematic" })
    {
        var results = RenderProbe.Lines(RenderProbe.NativeWithInput(native, TimeSpan.FromSeconds(90), surface,
            [quality, .. frames.Select(f => f.ToString())]));
        samples[quality] = (int)results[0]["samples"]!;
        var first = Verify(native, results, output, false, quality);
        var pages = await RenderProbe.WebGpu(browser, "unlit", [(quality, new { surface, frames, quality })]);
        var second = Verify(browser, [.. pages[quality]!.AsArray().Select(r => r!)], output, true, quality);
        foreach (var (frame, image) in first)
        {
            // Quad edges may antialias differently. Every analytic pixel already matched on both hosts.
            var edges = image.CountChanged(second[frame], 4);
            Check.That(edges <= 4 * Height, (quality, frame, edges));
        }
    }
    Check.That(samples["review"] == 1 && samples["cinematic"] > 1, (samples["review"], samples["cinematic"]));
    Console.WriteLine($"SDL and WebGPU passed {frames.Length} unlit frames with 1 and {samples["cinematic"]} samples");
});

// The stored 8-bit value of a linear color.
static double Srgb(double x)
{
    x = Math.Clamp(x, 0, 1);
    return 255 * (x <= .0031308 ? 12.92 * x : 1.055 * Math.Pow(x, 1 / 2.4) - .055);
}

static double Linear(double c) => c <= .04045 ? c / 12.92 : Math.Pow((c + .055) / 1.055, 2.4);

static double[] Stored(double[] linear) => [.. linear.Select(Srgb)];

static double[] Mix(double[] source, double[] destination, double alpha) =>
    [.. source.Zip(destination, (s, d) => s * alpha + d * (1 - alpha))];

static double[] Add(double[] source, double[] destination, double alpha) =>
    [.. source.Zip(destination, (s, d) => Math.Min(255, d + s * alpha))];

// The fraction of haze in front of a point on the test quads, as the unlit template computes it.
static double Air(double x, double y)
{
    var distance = Math.Sqrt(x * x + y * y + 8.5 * 8.5);
    return 1 - Math.Exp(-.1 * Math.Max(0, distance - 3) * (.86 + .14 * Math.Clamp(1 - y * .05, 0, 1)));
}

// Null for pixels within a sixteenth of a unit of a column edge or the occluder's top.
double[]? Expected(int frame, int px, int py)
{
    double x = (px + .5) / 32 - 3, y = 1.5 - (py + .5) / 32;
    var column = (int)Math.Floor((x + 3) / .75);
    var inside = x + 3 - .75 * column;
    if (inside < 1.0 / 16 || inside > .75 - 1.0 / 16 || Math.Abs(y) < 1.0 / 16)
        return null;
    double[] back = Stored(wall), front = Stored(occluder), color = Stored(quad);
    if (frame == 0)
    {
        bool hidden = y < 0;
        var destination = hidden ? front : back;
        return column switch
        {
            0 => hidden ? front : Mix(color, back, Alpha),
            1 => hidden ? front : Add(color, back, Alpha),
            2 => hidden ? front : [.. Stored(premultiplied).Zip(back, (s, d) => s + d * (1 - Alpha))],
            3 => Mix(color, destination, Alpha),
            4 => Add(color, destination, Alpha),
            5 => hidden ? front : Stored(behind),
            6 => hidden ? front : color,
            _ => hidden ? front : Mix(color, back, Alpha)
        };
    }
    var air = Air(x, y);
    var hazed = Stored([.. quad.Select((c, i) => c * (1 - air) + Linear(haze[i]) * air)]);
    return column switch
    {
        1 or 4 => back,
        5 => Mix(hazed, back, Alpha),
        6 => Mix(color, back, Alpha),
        7 => Add(Stored([.. quad.Select(c => c * (1 - air))]), back, Alpha),
        _ => hazed
    };
}

(int Checked, double Worst) Analytic(Rgb image, int frame, string label)
{
    var (count, worst) = (0, 0.0);
    for (var py = 0; py < Height; py++)
        for (var px = 0; px < Width; px++)
        {
            if (Expected(frame, px, py) is not { } target)
                continue;
            var (r, g, b) = image.Pixel(px, py);
            var error = new[] { Math.Abs(r - target[0]), Math.Abs(g - target[1]), Math.Abs(b - target[2]) }.Max();
            Check.That(error <= 2.6, (label, frame, px, py, string.Join(", ", target.Select(c => c.ToString("0.0"))), (r, g, b)));
            worst = Math.Max(worst, error);
            count++;
        }
    return (count, worst);
}

Dictionary<int, Rgb> Verify(string folder, JsonNode[] results, string? output, bool web, string quality)
{
    var host = (web ? "webgpu" : "sdl") + "-" + quality;
    var shots = new Dictionary<int, Rgb>();
    Check.Equal(frames.Length, results.Length);
    for (var i = 0; i < frames.Length; i++)
    {
        var frame = frames[i];
        var rgb = RenderProbe.Frame(results[i], web, Path.Combine(folder, $"{quality}-{i}.png"), output, $"{host}-{i:00}");
        Check.That(rgb.Width == Width && rgb.Height == Height, (host, i));
        if (shots.TryGetValue(frame, out var shot))
        {
            Check.That(shot.SameAs(rgb), (host, i, "repeat changed"));
            continue;
        }
        var (pixels, worst) = Analytic(rgb, frame, host);
        Console.WriteLine($"{host} frame {i}: {pixels} pixels within {worst:0.0}/255");
        shots[frame] = rgb;
    }
    return shots;
}

string Project(string root, string source, string lighting = "unlit")
{
    var folder = Path.Combine(root, "project");
    if (Directory.Exists(folder))
        Directory.Delete(folder, recursive: true);
    Directory.CreateDirectory(Path.Combine(folder, "Art"));
    File.WriteAllText(Path.Combine(folder, "Game.csproj"), "<Project />");
    File.WriteAllText(Path.Combine(folder, "Art", "test.glsl"), source);
    var recipe = new JsonObject
    {
        ["surfaces"] = new JsonObject
        {
            ["test"] = new JsonObject
            {
                ["source"] = "test.glsl", ["lighting"] = lighting,
                ["parameters"] = new JsonObject { ["tint"] = new JsonArray(1, 1, 1, 1) }
            }
        },
        ["license"] = "Test fixture",
    };
    File.WriteAllText(Path.Combine(folder, "Art", "prepare.json"), recipe.ToJsonString());
    return folder;
}

byte[] Prepare(string root)
{
    // A lit signature in an unlit recipe, an unknown lighting mode and an unlit body that writes a lit
    // field all fail before any asset is written.
    foreach (var (source, lighting, fragment) in new[]
    {
        ("void surface(inout Surface s, SurfaceInput i) {}", "unlit", "void unlit(inout Unlit u, SurfaceInput i)"),
        (Source, "glowing", "Expected \"lit\" or \"unlit\""),
        ("void unlit(inout Unlit u, SurfaceInput i) { u.metallic = 1.; }", "unlit", "Art/test.glsl:1:")
    })
    {
        var rejected = Project(root, source, lighting);
        var (code, stdout, stderr) = Cli.Run(null, "prepare", "--project", rejected);
        Check.That(code != 0 && (stderr + stdout).Contains(fragment), (fragment, stdout, stderr));
        Check.That(!File.Exists(Path.Combine(rejected, "Assets", "manifest.json")), rejected);
    }
    var folder = Project(root, Source);
    var report = Cli.Json("prepare", "--project", folder);
    Check.That((string?)report["status"] == "prepared" && report["surfacesCompiled"]!.ToJsonString() == """["test"]""", report.ToJsonString());
    var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "Assets", "manifest.json")))!;
    var file = Path.Combine(folder, "Assets", (string)manifest["surfaces"]!["test"]!);
    var data = JsonNode.Parse(File.ReadAllText(file))!;
    Check.That((string?)data["lighting"] == "unlit" && ((string)data["wgsl"]!).Contains("fn main(")
        && ((string)data["mappedWgsl"]!).Contains("fn main("), data.ToJsonString()[..200]);
    // Reuse needs no compiler.
    var bare = new Dictionary<string, string> { ["PATH"] = "/nonexistent", ["MANTIS_GLSLANG"] = "", ["MANTIS_NAGA"] = "" };
    var (exit, again, errors) = Cli.Run(bare, "prepare", "--check", "--project", folder);
    Check.That(exit == 0 && (string?)JsonNode.Parse(again)!["status"] == "current", (again, errors));
    Console.WriteLine("prepare: compiled an unlit function, rejected three bad recipes, reused without tools");
    return File.ReadAllBytes(file);
}
