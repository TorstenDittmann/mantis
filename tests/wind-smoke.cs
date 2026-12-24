// Bend a field, a hedge and a tree with the engine's wind on the desktop and in the browser.
//
// The same plants are bent by windBend on the GPU and by its formula in C# from WindField and PlantContacts. Colors,
// shadows, ambient occlusion and motion vectors must match, and must differ from the plants at rest. A seek must draw
// the frame that playing up to it draws. Still shadows in the far cascade must stay cached while the near ones move.
// Usage: dotnet run tests/wind-smoke.cs -- [--out NEW_DIRECTORY]
// CI materials: Bend a field, a hedge and a tree in the wind and match the same bend in C#, a seek and cached far shadows on Vulkan and WebGPU
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const string Surface = "void surface(inout Surface s, SurfaceInput i) { s.baseColor *= i.instance.rgb; }\n";
const string Vertex = """
    void vertex(inout Vertex v, VertexInput i) {
        float h = i.local.y / stem.x;
        windBend(v, i, bend * i.instance.a * vec4(h * h, i.uv, h), stem.y);
    }

    """;
int[] ticks = [240, 243, 246, 250];
const int Width = 480, Height = 270;
// Float rounding moves a few edges by one pixel. A pixel differs when a channel is off by more than the threshold.
const int Threshold = 10;
const double EdgeShare = .006;
string[] modes = ["gpu", "cpu", "rest"];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "wind-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-wind-");
    var root = scratch.Path;
    var fixture = Prepare(root);
    var data = fixture.ToJsonString();
    string native = Path.Combine(root, "native"), browser = Path.Combine(root, "browser");
    RenderProbe.Build(native, "wind", web: false);
    JsonNode Draw(string mode) => RenderProbe.Lines(RenderProbe.NativeWithInput(native, TimeSpan.FromMinutes(3), data, $"{Width}", $"{Height}", mode))[^1];
    byte[] Shot(string mode, int i) => File.ReadAllBytes(Path.Combine(native, $"{mode}-{i}.png"));
    foreach (var mode in modes) Check.Equal("active", (string)Draw(mode)["temporal"]!);
    for (int i = 0; i < ticks.Length; i++) Agree([.. modes.Select(m => Shot(m, i))], $"desktop-{i}", output);
    CompareMotion(native);

    Draw("run");
    Draw("seek");
    Check.That(Shot("run", ticks.Length - 1).AsSpan().SequenceEqual(Shot("seek", ticks.Length - 1)), "a seek draws another frame than playing up to it");
    var shadows = Draw("shadows");
    Check.That((int)shadows["farRedrawn"]! == 0 && (long)shadows["farCached"]! > 1000, shadows.ToJsonString());
    Console.WriteLine($"seek matches; the far cascade kept {shadows["farCached"]} triangles while the near one moved");

    RenderProbe.Build(browser, "wind", web: true);
    var pages = await RenderProbe.WebGpu(browser, "wind",
        modes.Select(m => (m, (object?)new JsonObject { ["width"] = Width, ["height"] = Height, ["fixture"] = fixture.DeepClone(), ["mode"] = m })));
    for (int i = 0; i < ticks.Length; i++)
        Agree([.. modes.Select(m => Convert.FromBase64String((string)pages[m]![i]!))], $"browser-{i}", output);
});

JsonObject Prepare(string root)
{
    var folder = Path.Combine(root, "project");
    Directory.CreateDirectory(Path.Combine(folder, "Art"));
    void Write(string name, string text) => File.WriteAllText(Path.Combine(folder, "Art", name), text);
    File.WriteAllText(Path.Combine(folder, "Game.csproj"), "<Project />");
    Write("plant.glsl", Surface);
    Write("sway.glsl", Vertex);
    // A project may still call its own function windAt, and a comment does not count as a call.
    Write("own.glsl", "vec3 windAt(vec3 p, float t) { return vec3(sin(t + p.x), 0., 0.); }\n"
        + "void vertex(inout Vertex v, VertexInput i) { v.position += windAt(i.origin, i.time); }\n");
    Write("calm.glsl", "// No windBend here.\nvoid vertex(inout Vertex v, VertexInput i) { v.position.y += 1.; }\n");
    JsonObject Entry(string vertex) => new() { ["source"] = "plant.glsl", ["vertex"] = vertex };
    var plant = Entry("sway.glsl");
    plant["parameters"] = new JsonObject { ["bend"] = new JsonArray(0, 0, 0, 0), ["stem"] = new JsonArray(1, 1) };
    // A global called wind does not reach into the engine's functions.
    Write("prepare.json", new JsonObject
    {
        ["surfaces"] = new JsonObject { ["plant"] = plant, ["still"] = "plant.glsl", ["own"] = Entry("own.glsl"), ["calm"] = Entry("calm.glsl") },
        ["globals"] = new JsonObject { ["wind"] = 1, ["frame"] = 2 },
        ["license"] = "Test fixture",
    }.ToJsonString());
    Cli.Json("prepare", "--project", folder);
    var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "Assets", "manifest.json")))!;
    byte[] Prepared(string name) => File.ReadAllBytes(Path.Combine(folder, "Assets", (string)manifest["surfaces"]![name]!));
    foreach (var (name, reads) in new[] { ("plant", true), ("own", false), ("calm", false) })
        foreach (var (key, code) in JsonNode.Parse(Prepared(name))!["vertex"]!.AsObject())
            Check.That(key == "glsl" || ((string)code!).Contains("@group(1) @binding(2)") == reads, (name, key));
    Write("sway.glsl", Vertex.Replace("stem.y)", "stam.y)"));
    var (exit, stdout, stderr) = Cli.Run(null, "prepare", "--project", folder);
    Check.That(exit != 0 && (stderr + stdout).Contains("Art/sway.glsl:3:"), (stdout, stderr));
    Console.WriteLine("prepare: only functions that call the wind include it, and errors name the project's line");
    return new()
    {
        ["Plant"] = Convert.ToBase64String(Prepared("plant")), ["Still"] = Convert.ToBase64String(Prepared("still")),
        ["Ticks"] = new JsonArray([.. ticks.Select(t => JsonValue.Create(t))]),
    };
}

static double Differing(Rgb a, Rgb b) => (double)a.CountPixelsDifferingBy(b, Threshold) / (a.Width * a.Height);

void Agree(byte[][] pngs, string label, string? output)
{
    if (output != null)
        for (int m = 0; m < modes.Length; m++) File.WriteAllBytes(Path.Combine(output, $"{label}-{modes[m]}.png"), pngs[m]);
    var shots = pngs.Select(Rgb.FromPng).ToArray();
    double share = Differing(shots[0], shots[1]), moved = Differing(shots[0], shots[2]);
    Console.WriteLine($"{label}: {share:0.00%} of pixels differ from the bend in C#, {moved:0.0%} from the plants at rest");
    Check.That(share <= EdgeShare, (label, "the GPU and the CPU bend differently", share));
    Check.That(moved > .05, (label, "the wind did not bend the plants", moved));
}

void CompareMotion(string native)
{
    float[][] Motion(string mode, int i)
    {
        var bytes = File.ReadAllBytes(Path.Combine(native, $"{mode}-{i}.motion"));
        var values = new float[bytes.Length / 4];
        Buffer.BlockCopy(bytes, 0, values, 0, bytes.Length);
        return [.. values.Chunk(4)];
    }
    static bool Moves(float x, float y) => Math.Abs(x) * Width / 2 > .25 || Math.Abs(y) * Height / 2 > .25;
    for (int i = 1; i < ticks.Length; i++)
    {
        var (gpu, cpu, rest) = (Motion("gpu", i), Motion("cpu", i), Motion("rest", i));
        int apart = gpu.Zip(cpu).Count(p => Moves(p.First[0] - p.Second[0], p.First[1] - p.Second[1]));
        int moving = gpu.Count(m => Moves(m[0], m[1]));
        Console.WriteLine($"motion {i}: {moving} moving pixels, {apart} differ from the bend in C# by over a quarter pixel");
        Check.That(rest.All(m => !Moves(m[0], m[1])), "plants at rest should not move");
        Check.That(moving > .03 * gpu.Length, ("the wind did not reach the motion pass", moving));
        Check.That(apart <= EdgeShare * gpu.Length, ("motion vectors differ", i, apart));
    }
}
