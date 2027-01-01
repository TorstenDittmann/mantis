// Prepare a vertex function, then check that it moves vertices in every pass on the desktop and in the browser.
//
// The fixture draws a meadow three ways: bent by the vertex function on the GPU, bent by the same
// formula on the CPU, and unbent. The bent frames must match each other, including sun shadows,
// ambient occlusion and contact shadows from the camera depth prepass, and the motion vectors, and
// must differ from the unbent frames.
// Usage: dotnet run tests/vertex-smoke.cs -- [--out NEW_DIRECTORY]
// CI materials: Prepare a vertex function and match a CPU bend in shadows, depth and motion vectors on Vulkan and WebGPU
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const string Surface = """
    // The instance color tints each blade.
    void surface(inout Surface s, SurfaceInput i) {
        s.baseColor *= i.instance.rgb;
    #ifdef MATERIAL_VEINS
        s.baseColor *= .5 + .5 * noise2(i.uv * 32.);
    #endif
    }

    """;
const string Vertex = """
    #if !defined(MATERIAL_WIND)
    #error Missing wind variant
    #endif
    void vertex(inout Vertex v, VertexInput i) {
        float h = i.local.y;
        float phase = i.time * wind.y + i.origin.x * .7 + i.origin.z * .3;
        float push = wind.x * i.instance.x * h * h;
        v.position += vec3(push * sin(phase), lift.x * h, push * .5 * cos(phase));
    }

    """;
// The same bend with the strength of each column of blades and the lift looked up in textures. The first
// declared texture is a volume, which only the surface function could read.
const string Read = """
    void vertex(inout Vertex v, VertexInput i) {
        float h = i.local.y;
        float phase = i.time * wind.y + i.origin.x * .7 + i.origin.z * .3;
        float column = floor((i.origin.x + 1.65) / .55 + .5);
        float strength = .6 + .5 * textureLod(gust, vec2((column + .5) / 7., .5), 0.).r;
        float push = wind.x * strength * h * h;
        v.position += vec3(push * sin(phase), 5. * lift.x * textureLod(rise, i.uv, 0.).g * h, push * .5 * cos(phase));
    }

    """;
// The same bend with the strength that a placed plant brings along.
const string Placed = """
    void vertex(inout Vertex v, VertexInput i) {
        float h = i.local.y;
        float phase = i.time * wind.y + i.origin.x * .7 + i.origin.z * .3;
        float push = wind.x * i.transform[3].w * h * h;
        v.position += vec3(push * sin(phase), lift.x * h, push * .5 * cos(phase));
    }

    """;
// The same bend with the strength and the lift in Batch.Data, and the time as well when the game writes it each frame.
const string Data = """
    void vertex(inout Vertex v, VertexInput i) {
        float h = i.local.y;
        float time = i.data.z > .5 ? i.data.y : i.time;
        float phase = time * wind.y + i.origin.x * .7 + i.origin.z * .3;
        float push = wind.x * i.data.x * h * h * i.transform[3].w;
        v.position += vec3(push * sin(phase), lift.x * i.data.w * h, push * .5 * cos(phase));
    }

    """;
double[] times = [.4, .45, .5, .55];
const int Width = 384, Height = 256;
// Pixels whose channels may differ by more than Threshold between the GPU and CPU bends, out of
// every pixel. Float rounding moves a few edges by one pixel.
const int Threshold = 8;
const double EdgeShare = .004;
string[] modes = ["gpu", "cpu", "rest", "shared", "read", "compact", "placed", "data", "resident", "split"];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "vertex-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-vertex-");
    var root = scratch.Path;
    var (moved, read, placed, data4, still, sky) = Prepare(root);
    Diagnostics(root);
    var fixture = new JsonObject
    {
        ["Moved"] = Convert.ToBase64String(moved),
        ["Read"] = Convert.ToBase64String(read),
        ["Placed"] = Convert.ToBase64String(placed),
        ["Data"] = Convert.ToBase64String(data4),
        ["Still"] = Convert.ToBase64String(still),
        ["Sky"] = Convert.ToBase64String(sky),
        ["Wind"] = new JsonArray(.35, 2.4, 0, 0),
        ["Lift"] = .06,
        ["Times"] = new JsonArray([.. times.Select(t => JsonValue.Create(t))]),
    };
    var data = fixture.ToJsonString();
    string native = Path.Combine(root, "native"), browser = Path.Combine(root, "browser");
    RenderProbe.Build(native, "vertex", web: false);
    foreach (var mode in modes)
    {
        var status = RenderProbe.Lines(RenderProbe.NativeWithInput(native, TimeSpan.FromSeconds(180), data, $"{Width}", $"{Height}", mode))[^1];
        Check.That((string?)status["temporal"] == "active", status.ToJsonString());
        // The moved surface needs programs for color, motion, the sun's depth and the camera's, which is reversed; the still
        // one only its color program.
        // The box that culls its back faces brings a color, a depth and a motion program.
        // One extra colour pipeline for the sky, with no depth or motion variants.
        Check.That((int)status["surfacePipelines"]! == (mode == "shared" ? 8 : mode is "gpu" or "read" or "compact" or "placed" or "data" or "resident" or "split" ? 5 : 2), (mode, status.ToJsonString()));
    }
    for (var i = 0; i < times.Length; i++)
        Agree([.. modes.Select(mode => File.ReadAllBytes(Path.Combine(native, $"{mode}-{i}.png")))], $"desktop {i}", output);
    CompareMotion(native);
    // Multisampled, the camera depth prepass needs the moved depth program at four samples too.
    var cinematic = RenderProbe.Lines(RenderProbe.NativeWithInput(native, TimeSpan.FromSeconds(180), data, $"{Width}", $"{Height}", "gpu", "cinematic"))[^1];
    Check.That((int)cinematic["samples"]! == 4 && (int)cinematic["surfacePipelines"]! == 5, cinematic.ToJsonString());
    RenderProbe.Build(browser, "vertex", web: true);
    var pngs = await RenderProbe.WebGpu(browser, "vertex",
        [.. modes.Select(mode => (mode, (object?)new JsonObject { ["width"] = Width, ["height"] = Height, ["fixture"] = fixture.DeepClone(), ["mode"] = mode }))]);
    for (var i = 0; i < times.Length; i++)
        Agree([.. modes.Select(mode => Convert.FromBase64String((string)pngs[mode]![i]!))], $"browser {i}", output);
});

static JsonObject Recipe(JsonObject? parameters) => new()
{
    ["surfaces"] = new JsonObject
    {
        ["moved"] = new JsonObject
        {
            ["source"] = "blade.glsl", ["vertex"] = "sway.glsl", ["defines"] = new JsonArray("WIND"),
            ["parameters"] = parameters ?? new JsonObject { ["wind"] = new JsonArray(.35, 2.4), ["lift"] = new JsonArray(.06) },
        },
        ["read"] = new JsonObject
        {
            ["source"] = "blade.glsl", ["vertex"] = "read.glsl",
            ["parameters"] = new JsonObject { ["wind"] = new JsonArray(.35, 2.4), ["lift"] = new JsonArray(.06) },
            ["textures"] = new JsonObject { ["volume"] = "3d", ["gust"] = "2d" },
        },
        ["placed"] = new JsonObject
        {
            ["source"] = "blade.glsl", ["vertex"] = "placed.glsl",
            ["parameters"] = new JsonObject { ["wind"] = new JsonArray(.35, 2.4), ["lift"] = new JsonArray(.06) },
        },
        ["data"] = new JsonObject
        {
            ["source"] = "blade.glsl", ["vertex"] = "data.glsl",
            ["parameters"] = new JsonObject { ["wind"] = new JsonArray(.35, 2.4), ["lift"] = new JsonArray(.06) },
        },
        ["still"] = "blade.glsl",
        ["sky"] = new JsonObject { ["source"] = "sky.glsl", ["lighting"] = "unlit" },
    },
    ["globals"] = new JsonObject { ["rise"] = "2d" },
};

static string Project(string root, string vertex = Vertex, JsonObject? parameters = null, JsonObject? recipe = null, string read = Read)
{
    var folder = Path.Combine(root, "project");
    if (Directory.Exists(folder))
        Directory.Delete(folder, recursive: true);
    Directory.CreateDirectory(Path.Combine(folder, "Art"));
    File.WriteAllText(Path.Combine(folder, "Game.csproj"), "<Project />");
    File.WriteAllText(Path.Combine(folder, "Art", "blade.glsl"), Surface);
    File.WriteAllText(Path.Combine(folder, "Art", "sky.glsl"),
        "void unlit(inout Unlit u, SurfaceInput i) { u.color = vec3(.2, .32, .44); u.alpha = 1.; }");
    File.WriteAllText(Path.Combine(folder, "Art", "sway.glsl"), vertex);
    File.WriteAllText(Path.Combine(folder, "Art", "read.glsl"), read);
    File.WriteAllText(Path.Combine(folder, "Art", "placed.glsl"), Placed);
    File.WriteAllText(Path.Combine(folder, "Art", "data.glsl"), Data);
    recipe ??= Recipe(parameters);
    recipe["license"] = "Test fixture";
    File.WriteAllText(Path.Combine(folder, "Art", "prepare.json"), recipe.ToJsonString());
    return folder;
}

static (byte[] Moved, byte[] Read, byte[] Placed, byte[] Data, byte[] Still, byte[] Sky) Prepare(string root)
{
    var folder = Project(root);
    var report = Cli.Json("prepare", "--project", folder);
    Check.That((string?)report["status"] == "prepared"
        && report["surfacesCompiled"]!.AsArray().Select(n => (string)n!).Order().SequenceEqual(["data", "moved", "placed", "read", "sky", "still"]), report.ToJsonString());
    var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "Assets", "manifest.json")))!;
    string Prepared(string name) => Path.Combine(folder, "Assets", (string)manifest["surfaces"]![name]!);
    var moved = JsonNode.Parse(System.IO.File.ReadAllText(Prepared("moved")))!;
    var still = JsonNode.Parse(System.IO.File.ReadAllText(Prepared("still")))!;
    string[] programs = ["color", "mapped", "shadow", "cutout", "motion", "mappedMotion", "accumulate"];
    var keys = moved["vertex"]!.AsObject().Select(p => p.Key).Order().ToArray();
    Check.That(keys.SequenceEqual(programs.Append("glsl").Order()), string.Join(",", keys));
    foreach (var program in programs)
    {
        var text = (string)moved["vertex"]![program]!;
        Check.That(text.Contains("@vertex") && text.Contains("fn main("), program);
    }
    Check.That(((string)moved["vertex"]!["glsl"]!).Contains("#define wind surfaceParameters[0]"), "wind define");
    Check.That(!still.AsObject().ContainsKey("vertex"), string.Join(",", still.AsObject().Select(p => p.Key)));

    // Every program of a function that names a texture binds it. The others keep their texture-free programs.
    var read = JsonNode.Parse(System.IO.File.ReadAllText(Prepared("read")))!;
    foreach (var program in programs)
        Check.That(((string)read["vertex"]![program]!).Contains("@group(0)")
            && !((string)moved["vertex"]![program]!).Contains("@group(0)"), program);

    const string wind = "#define MATERIAL_WIND 1";
    Check.That(((string)moved["glsl"]!).Contains(wind) && ((string)moved["vertex"]!["glsl"]!).Contains(wind),
        "Both stages receive the flag");
    Check.That(!((string)still["glsl"]!).Contains(wind), "Flags are local to a recipe");

    // A verified unchanged preparation needs no compiler.
    var bare = new Dictionary<string, string> { ["PATH"] = "/nonexistent", ["MANTIS_GLSLANG"] = "", ["MANTIS_NAGA"] = "" };
    var (code, stdout, stderr) = Cli.Run(bare, "prepare", "--project", folder);
    Check.That(code == 0, (stdout, stderr));
    report = JsonNode.Parse(stdout)!;
    Check.That((string?)report["status"] == "current" && report["shaderTools"] is null, report.ToJsonString());

    // A flag edit invalidates one prepared file. Reordering the same flags changes nothing.
    var path = Path.Combine(folder, "Art", "prepare.json");
    string original = File.ReadAllText(path);
    var spec = JsonNode.Parse(original)!;
    var variant = spec["surfaces"]!["moved"]!;
    variant["defines"] = new JsonArray("WIND", "VEINS");
    File.WriteAllText(path, spec.ToJsonString());
    report = Cli.Json("prepare", "--project", folder);
    Check.Equal("""["moved"]""", report["surfacesCompiled"]!.ToJsonString());
    var updated = JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "Assets", "manifest.json")))!;
    var veined = JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "Assets", (string)updated["surfaces"]!["moved"]!)))!;
    foreach (string stage in new[] { "wgsl", "mappedWgsl" })
        Check.That((string)veined[stage]! != (string)moved[stage]!, $"Flag changed {stage}");
    variant["defines"] = new JsonArray("VEINS", "WIND");
    File.WriteAllText(path, spec.ToJsonString());
    report = Cli.Json("prepare", "--project", folder);
    Check.Equal("current", (string)report["status"]!);
    File.WriteAllText(path, original);
    Cli.Output("prepare", "--project", folder);

    // Editing only the vertex function recompiles the surface that uses it.
    var sway = Path.Combine(folder, "Art", "sway.glsl");
    System.IO.File.WriteAllText(sway, Vertex.Replace("lift.x * h", "lift.x * h * 1.5"));
    report = Cli.Json("prepare", "--project", folder);
    Check.Equal("""["moved"]""", report["surfacesCompiled"]!.ToJsonString());
    System.IO.File.WriteAllText(sway, Vertex);
    Cli.Output("prepare", "--project", folder);
    Console.WriteLine("prepare: seven vertex programs, reused without tools, recompiled on edit");
    return (File.ReadAllBytes(Prepared("moved")), File.ReadAllBytes(Prepared("read")), File.ReadAllBytes(Prepared("placed")), File.ReadAllBytes(Prepared("data")), File.ReadAllBytes(Prepared("still")), File.ReadAllBytes(Prepared("sky")));
}

static void Rejected(string root, string fragment, string vertex = Vertex, JsonObject? parameters = null, JsonObject? recipe = null,
    string read = Read)
{
    var folder = Project(root, vertex, parameters, recipe, read);
    var (code, stdout, stderr) = Cli.Run(null, "prepare", "--project", folder);
    Check.That(code != 0 && (stderr + stdout).Contains(fragment), (fragment, stdout, stderr));
    Check.That(!File.Exists(Path.Combine(folder, "Assets", "manifest.json")), folder);
}

static void Diagnostics(string root)
{
    Rejected(root, "Art/sway.glsl:8:", vertex: Vertex.Replace("lift.x * h", "lift.x * height"));
    Rejected(root, "must define 'void vertex(inout Vertex v, VertexInput i)'", vertex: "void main() {}\n");
    Rejected(root, "line 1: remove '#version'", vertex: "#version 450\n" + Vertex);
    Rejected(root, "Rename 'surfaces.moved.parameters.model'", parameters: new JsonObject { ["model"] = new JsonArray(1) });
    // A vertex function reads the 2D textures only.
    Rejected(root, "Art/read.glsl:5: 'volume' : undeclared identifier", read: Read.Replace("textureLod(gust, vec2(", "textureLod(volume, vec3(0., "));
    Rejected(root, "Expected a .glsl vertex function", recipe: new JsonObject
    {
        ["surfaces"] = new JsonObject { ["moved"] = new JsonObject { ["source"] = "blade.glsl", ["vertex"] = "sway.txt" } },
    });
    Rejected(root, "Unknown setting 'screens.grade.vertex'", recipe: new JsonObject
    {
        ["screens"] = new JsonObject { ["grade"] = new JsonObject { ["source"] = "blade.glsl", ["vertex"] = "sway.glsl" } },
    });
    Console.WriteLine("prepare: vertex diagnostics name the source line and leave no outputs");
}

// Share of pixels whose largest channel difference exceeds Threshold.
static double Differing(Rgb a, Rgb b) => (double)a.CountPixelsDifferingBy(b, Threshold) / (a.Width * a.Height);

void Agree(byte[][] pngs, string label, string? output)
{
    var (gpu, cpu, rest) = (Rgb.FromPng(pngs[0]), Rgb.FromPng(pngs[1]), Rgb.FromPng(pngs[2]));
    var share = Differing(gpu, cpu);
    var worst = gpu.MaxChannelDifference(cpu);
    var moved = Differing(gpu, rest);
    var shared = Differing(gpu, Rgb.FromPng(pngs[3]));
    Check.That(shared <= EdgeShare, (label, "shared motion", shared));
    var read = Differing(gpu, Rgb.FromPng(pngs[4]));
    Check.That(read <= EdgeShare, (label, "the bend read from textures", read));
    var compact = Differing(gpu, Rgb.FromPng(pngs[5]));
    Check.That(compact <= EdgeShare / 4, (label, "the bend of packed vertices", compact));
    var placed = Differing(gpu, Rgb.FromPng(pngs[6]));
    Check.That(placed <= EdgeShare, (label, "the bend of placed plants", placed));
    var data = Differing(gpu, Rgb.FromPng(pngs[7]));
    Check.That(data <= EdgeShare, (label, "the bend from data that changes", data));
    var resident = Differing(gpu, Rgb.FromPng(pngs[8]));
    Check.That(resident <= EdgeShare, (label, "the bend from data of a resident page", resident));
    var split = Differing(gpu, Rgb.FromPng(pngs[9]));
    Check.That(split <= EdgeShare, (label, "the bend from data of static clusters", split));
    if (output is not null)
        for (var m = 0; m < modes.Length; m++)
            File.WriteAllBytes(Path.Combine(output, $"{label}-{modes[m]}.png"), pngs[m]);
    Check.That(share <= EdgeShare, (label, share, worst));
    Check.That(moved > .02, (label, "the vertex function did not move the blades", moved));
    Console.WriteLine($"{label}: {share:0.00%} of pixels differ from the CPU bend (max {worst}/255), {moved:0.0%} from the unbent meadow");
}

static float[][] Motion(string path)
{
    var data = File.ReadAllBytes(path);
    var values = new float[data.Length / 4];
    Buffer.BlockCopy(data, 0, values, 0, values.Length * 4);
    return [.. values.Chunk(4)];
}

void CompareMotion(string native)
{
    for (var i = 1; i < times.Length; i++)
    {
        var (gpu, cpu, rest) = (Motion(Path.Combine(native, $"gpu-{i}.motion")), Motion(Path.Combine(native, $"cpu-{i}.motion")), Motion(Path.Combine(native, $"rest-{i}.motion")));
        Check.Equal(Width * Height, gpu.Length);
        // Motion of a pixel in pixels between the frames; compare the first two channels.
        static bool Moves(float x, float y) => Math.Abs(x) * Width > .25 || Math.Abs(y) * Height > .25;
        var apart = gpu.Zip(cpu).Count(p => Moves(p.First[0] - p.Second[0], p.First[1] - p.Second[1]));
        var shared = Motion(Path.Combine(native, $"shared-{i}.motion"));
        Check.Equal(gpu.Length, shared.Length);
        var changed = gpu.Zip(shared).Count(p => Moves(p.First[0] - p.Second[0], p.First[1] - p.Second[1]));
        Check.That(changed <= EdgeShare * gpu.Length, ("shared motion differs from separate motion", i, changed));
        var read = gpu.Zip(Motion(Path.Combine(native, $"read-{i}.motion"))).Count(p => Moves(p.First[0] - p.Second[0], p.First[1] - p.Second[1]));
        Check.That(gpu.Zip(Motion(Path.Combine(native, $"compact-{i}.motion"))).All(p => p.First.SequenceEqual(p.Second)), ("motion vectors of packed vertices differ", i));
        Check.That(read <= EdgeShare * gpu.Length, ("motion vectors of the bend read from textures differ", i, read));
        var placed = gpu.Zip(Motion(Path.Combine(native, $"placed-{i}.motion"))).Count(p => Moves(p.First[0] - p.Second[0], p.First[1] - p.Second[1]));
        Check.That(placed <= EdgeShare * gpu.Length, ("motion vectors of placed plants differ", i, placed));
        foreach (var mode in new[] { "data", "resident", "split" })
        {
            var off = gpu.Zip(Motion(Path.Combine(native, $"{mode}-{i}.motion"))).Count(p => Moves(p.First[0] - p.Second[0], p.First[1] - p.Second[1]));
            Check.That(off <= EdgeShare * gpu.Length, ("motion vectors of the bend from data differ", mode, i, off));
        }
        var moving = gpu.Count(g => Moves(g[0], g[1]));
        var stillPixels = rest.Count(r => Moves(r[0], r[1]));
        Check.That(stillPixels == 0, ("the unbent meadow should not move", stillPixels));
        Check.That(moving > .01 * gpu.Length, ("the vertex function did not reach the motion pass", moving));
        Check.That(apart <= EdgeShare * gpu.Length, ("motion vectors differ from the CPU bend", i, apart, moving));
        Console.WriteLine($"motion {i}: {moving} moving pixels, {apart} differ from the CPU bend by over 1/4 pixel");
    }
}
