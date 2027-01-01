// Prepare unlit functions that read the camera depth, the opaque scene color, their own 2D and 3D textures,
// project globals, per-instance data and a shaded sky, then compare each with a scalar reference on the
// desktop and in the browser.
// Usage: dotnet run tests/inputs-smoke.cs -- [--out NEW_DIRECTORY]
// CI materials: Prepare functions that read scene depth and color, their own 2D and 3D textures, globals, instance data and the sky, and compare each with a reference on Vulkan and WebGPU
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

var sources = new Dictionary<string, string>
{
    ["flat"] = "u.color = i.instance.rgb;",
    // Soft intersections: the gap between this surface and the opaque world behind it.
    ["fade"] = "u.color = vec3(clamp(sceneDistance(i.screen) - distance(i.position, cameraPosition()), 0., 1.));",
    // The opaque world behind, inverted.
    ["refract"] = "u.color = vec3(1.) - sceneColor(i.screen);",
    ["textured"] = "u.color = vec3(texture(ramp, i.uv).r, texture(tint, i.uv).g, texture(volume, vec3(.5, .5, i.uv.x)).b);",
    ["global"] = "u.color = glow.rgb * texture(noise, i.uv).rgb;",
    ["data"] = "u.color = i.data.rgb + .1;",
    ["sky"] = "u.color = vec3(.5 + (i.position.x - cameraPosition().x) / 12., .3, .5 + (i.position.y - cameraPosition().y) / 6.);"
};
const int Width = 192, Height = 96;
// The numbers in inputs-fixture.cs.
double[] wall = [.1, .3, .6], floor = [.8, .2, .1];
// Unsplit control and repeat, spatial split, swap the two data entries, restore.
int[] frames = [0, 0, 1, 2, 1];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "inputs-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-inputs-");
    var surfaces = JsonSerializer.Serialize(Prepare(scratch.Path));
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "inputs", web: false);
    RenderProbe.Build(browser, "inputs", web: true);
    var samples = new Dictionary<string, int>();
    foreach (var quality in new[] { "review", "cinematic" })
    {
        var results = RenderProbe.Lines(RenderProbe.NativeWithInput(native, TimeSpan.FromSeconds(90), surfaces,
            [quality, .. frames.Select(f => f.ToString())]));
        samples[quality] = (int)results[0]["samples"]!;
        var first = Verify(native, results, output, false, quality);
        var pages = await RenderProbe.WebGpu(browser, "inputs", [(quality, new { surfaces, frames, quality })]);
        var second = Verify(browser, [.. pages[quality]!.AsArray().Select(r => r!)], output, true, quality);
        var edges = first.CountChanged(second, 4);
        Check.That(edges <= 6 * Height, (quality, edges));
    }
    Check.That(samples["review"] == 1 && samples["cinematic"] > 1, (samples["review"], samples["cinematic"]));
    Console.WriteLine($"SDL and WebGPU passed every material input with 1 and {samples["cinematic"]} samples");
});

static double Srgb(double x)
{
    x = Math.Clamp(x, 0, 1);
    return 255 * (x <= .0031308 ? 12.92 * x : 1.055 * Math.Pow(x, 1 / 2.4) - .055);
}

static double Linear(double c) => c <= .04045 ? c / 12.92 : Math.Pow((c + .055) / 1.055, 2.4);

static double Distance(double x, double y, double z) => Math.Sqrt(x * x + y * y + (8 - z) * (8 - z));

// The linear color at a pixel, or null within a sixteenth of a unit of an edge.
static double[]? Expected(int px, int py, double[] wall, double[] floor, bool swapped)
{
    double x = (px + .5) / 32 - 3, y = 1.5 - (py + .5) / 32;
    var column = (int)Math.Floor((x + 3) / .75);
    var inside = x + 3 - .75 * column;
    if (inside < 1.0 / 16 || inside > .75 - 1.0 / 16 || Math.Abs(y) < 1.0 / 16 || column == 2 && Math.Abs(inside - .375) < 1.0 / 16)
        return null;
    bool upper = y > 0, left = inside < .375;
    var background = upper ? wall : floor;
    return column switch
    {
        0 => [.. Enumerable.Repeat(Math.Clamp(Distance(x, y, upper ? -1 : -.75) - Distance(x, y, -.5), 0, 1), 3)],
        // The copy holds the 8-bit stored background on review quality, so decode what was stored.
        1 => [.. background.Select(c => 1 - Linear(Math.Round(Srgb(c)) / 255))],
        2 => [left ? 0 : 1, Linear(128 / 255.0), left ? 64 / 255.0 : 192 / 255.0],
        3 => [.5, .25, 128 / 255.0],
        4 => upper != swapped ? [1, .1, .6] : [.1, .85, .1],
        5 => [.1, .1, .1],
        _ => [.5 + x / 12, .3, .5 + y / 6]
    };
}

Rgb Verify(string folder, JsonNode[] results, string? output, bool web, string quality)
{
    var host = (web ? "webgpu" : "sdl") + "-" + quality;
    Check.Equal(frames.Length, results.Length);
    Rgb? first = null;
    for (var i = 0; i < frames.Length; i++)
    {
        var rgb = RenderProbe.Frame(results[i], web, Path.Combine(folder, $"{quality}-{i}.png"), output, $"{host}-{i:00}");
        Check.That(rgb.Width == Width && rgb.Height == Height, (host, i));
        if (first != null && frames[i] != 2)
        {
            Check.That(first.SameAs(rgb), (host, i, "repeat changed"));
            continue;
        }
        var worst = new double[8];
        var count = 0;
        for (var py = 0; py < Height; py++)
            for (var px = 0; px < Width; px++)
            {
                if (Expected(px, py, wall, floor, frames[i] == 2) is not { } linear)
                    continue;
                var target = linear.Select(Srgb).ToArray();
                var (r, g, b) = rgb.Pixel(px, py);
                var error = new[] { Math.Abs(r - target[0]), Math.Abs(g - target[1]), Math.Abs(b - target[2]) }.Max();
                // Depth reconstruction is accurate to a few thousandths of a unit.
                var column = px / 24;
                Check.That(error <= (column == 0 ? 4 : 2.6),
                    (host, column, px, py, string.Join(", ", target.Select(c => c.ToString("0.0"))), (r, g, b)));
                worst[column] = Math.Max(worst[column], error);
                count++;
            }
        Console.WriteLine($"{host}: {count} pixels, worst per column {string.Join(" ", worst.Select(w => w.ToString("0.0")))}/255");
        first ??= rgb;
    }
    return first!;
}

string Project(string root, Action<JsonObject>? change = null)
{
    var folder = Path.Combine(root, "project");
    if (Directory.Exists(folder))
        Directory.Delete(folder, recursive: true);
    Directory.CreateDirectory(Path.Combine(folder, "Art"));
    File.WriteAllText(Path.Combine(folder, "Game.csproj"), "<Project />");
    var entries = new JsonObject();
    foreach (var (id, body) in sources)
    {
        File.WriteAllText(Path.Combine(folder, "Art", id + ".glsl"), $"void unlit(inout Unlit u, SurfaceInput i) {{\n    {body}\n}}\n");
        entries[id] = new JsonObject { ["source"] = id + ".glsl", ["lighting"] = "unlit" };
    }
    entries["textured"]!["textures"] = new JsonObject { ["ramp"] = "2d", ["tint"] = "color", ["volume"] = "3d" };
    // A lit function and a vertex function compile against the same declarations. Only prepare checks them.
    File.WriteAllText(Path.Combine(folder, "Art", "lit.glsl"), "void surface(inout Surface s, SurfaceInput i) {\n" +
        "    s.baseColor *= texture(mask, vec3(i.uv, .5)).rgb * glow.rgb * texture(noise, i.uv).rgb + i.data.rgb;\n" +
        "    s.emissive = sceneColor(i.screen) * step(sceneDistance(i.screen), 1.);\n}\n");
    File.WriteAllText(Path.Combine(folder, "Art", "lift.glsl"),
        "void vertex(inout Vertex v, VertexInput i) { v.position.y += glow.w; }\n");
    entries["lit"] = new JsonObject
    {
        ["source"] = "lit.glsl", ["vertex"] = "lift.glsl", ["textures"] = new JsonObject { ["mask"] = "3d" }
    };
    var recipe = new JsonObject
    {
        ["surfaces"] = entries,
        ["globals"] = new JsonObject { ["glow"] = new JsonArray(1, 1, 1, 1), ["noise"] = "2d" },
        ["license"] = "Test fixture",
    };
    change?.Invoke(recipe);
    File.WriteAllText(Path.Combine(folder, "Art", "prepare.json"), recipe.ToJsonString());
    return folder;
}

Dictionary<string, string> Prepare(string root)
{
    // A volume global, a sixth texture, an unknown kind and a global that shadows a parameter all fail
    // before any asset is written.
    foreach (var (change, fragment) in new (Action<JsonObject>, string)[]
    {
        (r => r["globals"]!["noise"] = "3d", "Global textures are 2D"),
        (r => r["surfaces"]!["textured"]!["textures"]!["more"] = "2d", "declares more than 4 textures"),
        (r => r["surfaces"]!["textured"]!["textures"]!["ramp"] = "cube", "Expected \"2d\", \"color\" or \"3d\""),
        (r => r["surfaces"]!["flat"]!["parameters"] = new JsonObject { ["glow"] = 1 }, "A global has that name")
    })
    {
        var rejected = Project(root, r =>
        {
            if (fragment.Contains("more than"))
                foreach (var extra in new[] { "maska", "maskb", "maskc" })
                    r["surfaces"]!["textured"]!["textures"]![extra] = "2d";
            change(r);
        });
        var (code, stdout, stderr) = Cli.Run(null, "prepare", "--project", rejected);
        Check.That(code != 0 && (stderr + stdout).Contains(fragment), (fragment, stdout, stderr));
        Check.That(!File.Exists(Path.Combine(rejected, "Assets", "manifest.json")), rejected);
    }
    var folder = Project(root);
    var report = Cli.Json("prepare", "--project", folder);
    Check.That((string?)report["status"] == "prepared" && report["surfacesCompiled"]!.AsArray().Count == sources.Count + 1, report.ToJsonString());
    var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "Assets", "manifest.json")))!;
    Check.That(manifest["globals"]!.ToJsonString() == """{"glow":[1,1,1,1],"noise":"2d"}""", manifest["globals"]!.ToJsonString());
    var files = sources.Keys.ToDictionary(id => id, id => Path.Combine(folder, "Assets", (string)manifest["surfaces"]![id]!));
    var textured = JsonNode.Parse(File.ReadAllText(files["textured"]))!;
    // Own textures take the slots surface maps would use, so there is no mapped form.
    Check.That(textured["mappedWgsl"] == null && textured["textures"]!.ToJsonString()
        == """[{"name":"ramp","kind":"2d"},{"name":"tint","kind":"color"},{"name":"volume","kind":"3d"}]""", textured.ToJsonString()[..200]);
    var bare = new Dictionary<string, string> { ["PATH"] = "/nonexistent", ["MANTIS_GLSLANG"] = "", ["MANTIS_NAGA"] = "" };
    var (exit, again, errors) = Cli.Run(bare, "prepare", "--check", "--project", folder);
    Check.That(exit == 0 && (string?)JsonNode.Parse(again)!["status"] == "current", (again, errors));
    Console.WriteLine($"prepare: compiled {sources.Count} unlit and one lit function with textures and globals, rejected four bad recipes");
    return files.ToDictionary(kv => kv.Key, kv => Convert.ToBase64String(File.ReadAllBytes(kv.Value)));
}
