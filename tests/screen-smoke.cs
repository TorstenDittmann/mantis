// Prepare a project screen function, then compare SDL and WebGPU frames with a reference.
//
// The fixture is the camera view probe: a 64x64 monitor shows a view of a checkered card, and
// main pixels map 1:1 to view pixels. One frame runs the function on the view, one on the main
// screen with a lens sized in rows, and one checks a fractional row count.
// Usage: dotnet run tests/screen-smoke.cs -- [--out NEW_DIRECTORY]
// CI materials: Prepare a screen function and compare view, main screen and row lenses with a reference on Vulkan and in the browser
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Globalization;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

// Each statement reads a different ScreenInput field or template helper.
const string Source = """
    // Test screen function.
    void screen(inout vec3 color, ScreenInput i) {
        if (i.pixel.x < .5 * i.size.x) color = color.bgr * tone.rgb;
        else color = screenColor(i.uv + vec2(i.blockSize / i.size.x, 0.)) * tone.a;
        if (bayer4(i.block) < dither.x) color *= .5;
        if (i.uv.y < lid.x || i.uv.y > 1. - lid.x) color = vec3(0.);
        color.b += i.time;
    }

    """;
// Samples one texture of each kind: a data image, a color image, the camera view as a color image, and a volume.
const string TexturedSource = """
    void screen(inout vec3 color, ScreenInput i) {
        if (i.uv.x < .25) color = texture(mask, vec2(i.uv.x * 4., i.uv.y)).rgb;
        else if (i.uv.x < .5) color = texture(dirt, vec2(i.uv.x * 4. - 1., i.uv.y)).rgb;
        else if (i.uv.x < .75) color = texture(feed, vec2(i.uv.x * 4. - 2., i.uv.y)).rgb;
        else color = texture(lut, vec3(i.uv.x * 4. - 3., i.uv.y, .75)).rgb;
        color *= gain.x;
    }

    """;
string[] parameterNames = ["tone", "dither", "lid"];
// Values for the view effect, then the main screen effect.
Effect[] effects = [new([1, .5, 1, .75], .3, .125), new([.5, 1, 1, 1], .6, 0)];
const double Time = .2;
const int Plain = 0, ViewScreen = 1, MainScreen = 2, Rows = 3, Textured = 4, InkScreen = 5;
int[] frames = [Plain, ViewScreen, MainScreen, Rows, ViewScreen, Textured, InkScreen, MainScreen];
(int R, int G, int B)[] quadrants = [(200, 40, 30), (30, 180, 60), (40, 70, 210), (230, 170, 40)];
(int R, int G, int B) blue = (0, 0, 255);
const int Left = 32, Top = 16, Size = 64, Width = 192, Height = 96;

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "screen-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-screen-");
    var root = scratch.Path;
    var prepared = Convert.ToBase64String(Prepare(root));
    var textured = Convert.ToBase64String(PrepareTextured(root));
    Diagnostics(root);
    // Each effect's values in parameter order: tone, then dither and lid as four-vectors.
    var flat = string.Join(",", effects.SelectMany(e => e.Tone.Concat([e.Dither, 0, 0, 0, e.Lid, 0, 0, 0]))
        .Select(v => v.ToString(CultureInfo.InvariantCulture)));
    string native = Path.Combine(root, "native"), browser = Path.Combine(root, "browser");
    RenderProbe.Build(native, "screen", web: false);
    var request = new JsonObject { ["screen"] = prepared, ["textured"] = textured, ["effects"] = flat, ["time"] = Time };
    var stdout = RenderProbe.NativeWithInput(native, TimeSpan.FromSeconds(120), request.ToJsonString(), [.. frames.Select(f => f.ToString())]);
    // One program for the view texture and one for the screen, kept across frames.
    Check.Json("""{"screenPipelines": 3}""", RenderProbe.Lines(stdout)[^1]);
    Verify([.. frames.Select((_, i) => File.ReadAllBytes(Path.Combine(native, $"{i}.png")))], "sdl", output);
    RenderProbe.Build(browser, "screen", web: true);
    var pngs = (await RenderProbe.WebGpu(browser, "screen",
        [("screen", new { frames, screen = prepared, textured, effects = flat, time = Time })]))["screen"]!.AsArray();
    Verify([.. pngs.Select(p => Convert.FromBase64String((string)p!))], "webgl", output);
});

JsonObject Defaults() => new()
{
    ["tone"] = new JsonArray(1, 1, 1, 1), ["dither"] = new JsonArray(0), ["lid"] = new JsonArray(0),
};

string Project(string root, string source = Source, JsonObject? parameters = null, JsonObject? textures = null)
{
    var folder = Path.Combine(root, "project");
    if (Directory.Exists(folder))
        Directory.Delete(folder, recursive: true);
    Directory.CreateDirectory(Path.Combine(folder, "Art"));
    File.WriteAllText(Path.Combine(folder, "Game.csproj"), "<Project />");
    File.WriteAllText(Path.Combine(folder, "Art", "crt.glsl"), source);
    var screen = new JsonObject { ["source"] = "crt.glsl", ["parameters"] = parameters ?? Defaults() };
    if (textures != null) screen["textures"] = textures;
    var recipe = new JsonObject
    {
        ["screens"] = new JsonObject { ["crt"] = screen },
        ["license"] = "Test fixture",
    };
    File.WriteAllText(Path.Combine(folder, "Art", "prepare.json"), recipe.ToJsonString());
    return folder;
}

byte[] Prepare(string root)
{
    var folder = Project(root);
    var report = Cli.Json("prepare", "--project", folder);
    Check.That((string?)report["status"] == "prepared" && report["screensCompiled"]!.ToJsonString() == """["crt"]""", report.ToJsonString());
    Check.That((int)report["screens"]! == 1 && ((string?)report["shaderTools"])?.StartsWith("glslang") == true, report.ToJsonString());
    var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "Assets", "manifest.json")))!;
    var screen = Path.Combine(folder, "Assets", (string)manifest["screens"]!["crt"]!);
    Check.That(Path.GetExtension(screen) == ".screen", manifest.ToJsonString());
    var data = JsonNode.Parse(File.ReadAllText(screen))!;
    var names = data["parameters"]!.AsArray().Select(p => (string)p!["name"]!).ToArray();
    Check.That((string?)data["format"] == "mantis.screen/2" && names.SequenceEqual(parameterNames), ((string?)data["format"], string.Join(",", names)));
    Check.Json("[0, 0, 0, 0]", data["parameters"]![1]!["default"]);

    // A verified unchanged preparation needs no compiler.
    var bare = new Dictionary<string, string> { ["PATH"] = "/nonexistent", ["MANTIS_GLSLANG"] = "", ["MANTIS_SPIRV_CROSS"] = "" };
    var (code, stdout, stderr) = Cli.Run(bare, "prepare", "--project", folder);
    Check.That(code == 0, (stdout, stderr));
    report = JsonNode.Parse(stdout)!;
    Check.That((string?)report["status"] == "current" && report["shaderTools"] is null, report.ToJsonString());
    Console.WriteLine("prepare: compiled once, reused without tools");
    return File.ReadAllBytes(screen);
}

byte[] PrepareTextured(string root)
{
    var folder = Project(root, TexturedSource, new JsonObject { ["gain"] = new JsonArray(1) },
        new JsonObject { ["mask"] = "2d", ["dirt"] = "color", ["feed"] = "color", ["lut"] = "3d" });
    var report = Cli.Json("prepare", "--project", folder);
    var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "Assets", "manifest.json")))!;
    var screen = Path.Combine(folder, "Assets", (string)manifest["screens"]!["crt"]!);
    // The order of the recipe is the order of the slots.
    Check.Json("""[{"name": "mask", "kind": "2d"}, {"name": "dirt", "kind": "color"}, {"name": "feed", "kind": "color"}, {"name": "lut", "kind": "3d"}]""",
        JsonNode.Parse(File.ReadAllText(screen))!["textures"]);
    return File.ReadAllBytes(screen);
}

void Rejected(string root, string source, JsonObject? parameters, string fragment)
{
    var folder = Project(root, source, parameters);
    var (code, stdout, stderr) = Cli.Run(null, "prepare", "--project", folder);
    Check.That(code != 0 && (stderr + stdout).Contains(fragment), (fragment, stdout, stderr));
    Check.That(!File.Exists(Path.Combine(folder, "Assets", "manifest.json")), folder);
}

void Diagnostics(string root)
{
    Rejected(root, Source.Replace("color.b += i.time;", "color.b += i.time"), null, "Art/crt.glsl:8:");
    Rejected(root, "void surface(inout Surface s, SurfaceInput i) {}\n", null,
        "must define 'void screen(inout vec3 color, ScreenInput i)'");
    Rejected(root, Source, new JsonObject { ["lens"] = new JsonArray(1) }, "Rename 'screens.crt.parameters.lens'");
    Rejected(root, Source, new JsonObject(Enumerable.Range(0, 9).Select(n => KeyValuePair.Create($"extra{n}", (JsonNode?)new JsonArray(1)))),
        "more than 8 parameters");
    Rejected(root, Source.Replace("lid.x", "missing.x"), null, "'missing' : undeclared identifier");
    Console.WriteLine("prepare: diagnostics name the source line and leave no outputs");
}

// Checker texel (i, j) in 0..15. Odd cells hold half of the quadrant color.
(int R, int G, int B) Texel(int i, int j)
{
    var color = quadrants[(i >= 8 ? 1 : 0) + 2 * (j >= 8 ? 1 : 0)];
    var scale = (i + j) % 2 == 0 ? 2 : 1;
    return (color.R * scale / 2, color.G * scale / 2, color.B * scale / 2);
}

// Main pixel (x, y) with an unfiltered view on the monitor.
(int R, int G, int B) PlainPixel(int x, int y) =>
    Left <= x && x < Left + Size && Top <= y && y < Top + Size ? Texel((x - Left) / 4, (y - Top) / 4) : blue;

static double Bayer4(int x, int y)
{
    (x, y) = (x % 4, y % 4);
    var b = ((x ^ y) & 1) * 8 + (y & 1) * 4 + (((x ^ y) >> 1) & 1) * 2 + ((y >> 1) & 1);
    return (b + .5) / 16;
}

// The test function in floating point. sample(uv) returns a display color in [0, 1].
static double[] Screen(double[] color, (double X, double Y) pixel, (int W, int H) size, (int X, int Y) block, int blockSize,
    (double U, double V) uv, Func<(double, double), double[]> sample, Effect effect)
{
    color = pixel.X < .5 * size.W
        ? [color[2] * effect.Tone[0], color[1] * effect.Tone[1], color[0] * effect.Tone[2]]
        : [.. sample((uv.U + (double)blockSize / size.W, uv.V)).Select(c => c * effect.Tone[3])];
    if (Bayer4(block.X, block.Y) < effect.Dither)
        color = [.. color.Select(c => c * .5)];
    if (uv.V < effect.Lid || uv.V > 1 - effect.Lid)
        color = [0, 0, 0];
    color[2] += Time;
    return [.. color.Select(c => 255 * Math.Clamp(c, 0, 1))];
}

// Apply the integer block lens and the test function at output pixel (x, y).
static double[] Lensed(int width, int height, int blockSize, int x, int y, Func<int, int, (int R, int G, int B)> source, Effect effect)
{
    int bx = x / blockSize, by = y / blockSize;
    int sx = bx * blockSize + blockSize / 2, sy = by * blockSize + blockSize / 2;
    double[] Sample((double U, double V) uv)
    {
        var px = Math.Clamp((int)(uv.U * width), 0, width - 1);
        var py = Math.Clamp((int)(uv.V * height), 0, height - 1);
        var (r, g, b) = source(px, py);
        return [r / 255.0, g / 255.0, b / 255.0];
    }
    var center = ((sx + .5) / width, (sy + .5) / height);
    return Screen(Sample(center), (x + .5, y + .5), (width, height), (bx, by), blockSize, center, Sample, effect);
}

// Four strips, 48 pixels wide. Colors come back as linear light, so the expected bytes decode them.
static double[] Strip(int x, int y, (int R, int G, int B)[] quadrants)
{
    double u = (x % 48 + .5) / 48, v = (y + .5) / Height;
    int across = u < .5 ? 0 : 1, down = v < .5 ? 0 : 1;
    int[] cell = [50 + 100 * across, 60 + 100 * down, 128];
    var texel = quadrants[(int)(u * 16) / 8 + 2 * ((int)(v * 16) / 8)];
    int scale = ((int)(u * 16) + (int)(v * 16)) % 2 == 0 ? 2 : 1;
    int[] feed = [texel.R * scale / 2, texel.G * scale / 2, texel.B * scale / 2];
    return (x / 48) switch
    {
        0 => [.. cell.Select(c => (double)c)],
        1 => [.. cell.Select(Linear)],
        2 => [.. feed.Select(Linear)],
        _ => [200, 50 + 100 * across, 60 + 100 * down],
    };

    static double Linear(int value) => 255 * (value <= 10.31 ? value / 255.0 / 12.92 : Math.Pow((value / 255.0 + .055) / 1.055, 2.4));
}

double[] Expected(int x, int y, int mode)
{
    if (mode == Textured)
        return Strip(x, y, quadrants);
    if (mode == InkScreen)
        return Lensed(Width, Height, 16, x, y, (_, _) => (255, 255, 255), effects[1]);
    if (mode == MainScreen)
        return Lensed(Width, Height, 16, x, y, PlainPixel, effects[1]);
    if (mode == ViewScreen && Left <= x && x < Left + Size && Top <= y && y < Top + Size)
        return Lensed(Size, Size, 8, x - Left, y - Top, (px, py) => Texel(px / 4, py / 4), effects[0]);
    var (r, g, b) = PlainPixel(x, y);
    return [r, g, b];
}

static void RowCheck(Rgb image, string host)
{
    // The clear color fills column 2. Scanlines darken every other one of 40 fractional block rows.
    var column = Enumerable.Range(0, Height).Select(y => (int)image.Pixel(2, y).B).ToArray();
    Check.That(column.All(c => c is 127 or 128 or 255), (host, string.Join(",", column.Distinct().Order())));
    var heights = new List<int>();
    for (var y = 0; y < Height; y++)
        if (y > 0 && (column[y] == 255) == (column[y - 1] == 255))
            heights[^1]++;
        else
            heights.Add(1);
    Check.That(heights.Count == 40 && column[0] == 255 && heights.All(h => h is 2 or 3), (host, string.Join(",", heights), string.Join(",", column)));
}

void Verify(byte[][] pngs, string host, string? output)
{
    var shots = new Dictionary<int, Rgb>();
    Check.Equal(frames.Length, pngs.Length);
    for (var i = 0; i < frames.Length; i++)
    {
        var mode = frames[i];
        var rgb = Rgb.FromPng(pngs[i]);
        Check.That(rgb.Width == Width && rgb.Height == Height, (host, i, rgb.Width, rgb.Height));
        if (output is not null)
            File.WriteAllBytes(Path.Combine(output, $"{host}-{i:00}.png"), pngs[i]);
        if (mode == Rows)
            RowCheck(rgb, host);
        else
            for (var y = 0; y < Height; y++)
                for (var x = 0; x < Width; x++)
                {
                    var (want, (r, g, b)) = (Expected(x, y, mode), rgb.Pixel(x, y));
                    var error = Math.Max(Math.Max(Math.Abs(want[0] - r), Math.Abs(want[1] - g)), Math.Abs(want[2] - b));
                    Check.That(error <= 3, (host, mode, x, y, string.Join(",", want), (r, g, b)));
                }
        if (shots.TryGetValue(mode, out var shot))
            Check.That(shot.SameAs(rgb), (host, i, "repeat changed"));
        shots[mode] = rgb;
    }
    Console.WriteLine($"{host}: {frames.Length} frames match the reference");
}

record Effect(double[] Tone, double Dither, double Lid);
