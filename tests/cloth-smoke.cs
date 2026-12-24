// Draw a flag, a walking coat and a net over crates on the desktop and in the browser.
//
// The simulation runs in C#, so both hosts must show the same folds. A row of far flags drawn by windFlag must match the
// same formula in C#, with its shadows and motion vectors. A seek must draw the frame that playing up to it draws, and
// a coat that teleports with its wearer must leave no streak in the motion vectors.
// Usage: dotnet run tests/cloth-smoke.cs -- [--out NEW_DIRECTORY]
// CI materials: Blow a flag, a coat and a net, teleport the coat, seek, and match the flag to the last bit on Vulkan and WebGPU
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

// The near flag is simulated, then a stand-in, then simulated again. The coat teleports at tick 260.
int[] ticks = [90, 93, 215, 280, 283, 400];
const int Width = 480, Height = 270, Threshold = 10;
const double EdgeShare = .006;
// The coat hangs from animated matrices, whose sines round differently in the browser, so its folds drift a little.
const double HostShare = .015;

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "cloth-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-cloth-");
    var root = scratch.Path;
    var fixture = Prepare(root);
    string native = Path.Combine(root, "native"), browser = Path.Combine(root, "browser");
    RenderProbe.Build(native, "cloth", web: false);
    JsonNode Draw(string mode) => RenderProbe.Lines(RenderProbe.NativeWithInput(native, TimeSpan.FromMinutes(3), fixture.ToJsonString(), $"{Width}", $"{Height}", mode))[^1];
    byte[] Shot(string mode, int i) => File.ReadAllBytes(Path.Combine(native, $"{mode}-{i}.png"));
    var folds = "";
    foreach (var mode in new[] { "gpu", "cpu" })
    {
        var result = Draw(mode);
        Check.Equal("active", (string)result["temporal"]!);
        folds = (string)result["folds"]!;
    }
    for (int i = 0; i < ticks.Length; i++) Agree(Shot("gpu", i), Shot("cpu", i), $"desktop-{i}: windFlag and its formula in C#", output);
    CompareMotion(native);

    Draw("run");
    Draw("seek");
    Check.That(Shot("run", ticks.Length - 1).AsSpan().SequenceEqual(Shot("seek", ticks.Length - 1)), "a seek draws another frame than playing up to it");
    double changed = Differing(Rgb.FromPng(Shot("run", 0)), Rgb.FromPng(Shot("run", 1)));
    Console.WriteLine($"seek matches; {changed:0.0%} of pixels change in three ticks");
    Check.That(changed > .003, ("the cloth does not move", changed));

    RenderProbe.Build(browser, "cloth", web: true);
    var pages = await RenderProbe.WebGpu(browser, "cloth",
        [("gpu", (object?)new JsonObject { ["width"] = Width, ["height"] = Height, ["fixture"] = fixture.DeepClone(), ["mode"] = "gpu" })]);
    Check.Equal(folds, (string)pages["gpu"]![ticks.Length]!);
    Console.WriteLine("the simulated flag is the same to the last bit in both");
    for (int i = 0; i < ticks.Length; i++)
        Agree(Convert.FromBase64String((string)pages["gpu"]![i]!), Shot("gpu", i), $"browser-{i}: browser and desktop", output, HostShare);
});

JsonObject Prepare(string root)
{
    var folder = Path.Combine(root, "project");
    Directory.CreateDirectory(Path.Combine(folder, "Art"));
    void Write(string name, string text) => File.WriteAllText(Path.Combine(folder, "Art", name), text);
    File.WriteAllText(Path.Combine(folder, "Game.csproj"), "<Project />");
    Write("flag.glsl", "void surface(inout Surface s, SurfaceInput i) {}\n");
    Write("fly.glsl", "void vertex(inout Vertex v, VertexInput i) { windFlag(v, i, rate.x); }\n");
    Write("prepare.json", new JsonObject
    {
        ["surfaces"] = new JsonObject { ["flag"] = new JsonObject { ["source"] = "flag.glsl", ["vertex"] = "fly.glsl", ["parameters"] = new JsonObject { ["rate"] = 1 } } },
        ["license"] = "Test fixture",
    }.ToJsonString());
    Cli.Json("prepare", "--project", folder);
    var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "Assets", "manifest.json")))!;
    return new()
    {
        ["Flag"] = Convert.ToBase64String(File.ReadAllBytes(Path.Combine(folder, "Assets", (string)manifest["surfaces"]!["flag"]!))),
        ["Ticks"] = new JsonArray([.. ticks.Select(t => JsonValue.Create(t))]),
    };
}

static double Differing(Rgb a, Rgb b) => (double)a.CountPixelsDifferingBy(b, Threshold) / (a.Width * a.Height);

void Agree(byte[] first, byte[] second, string label, string? output, double limit = EdgeShare)
{
    if (output != null)
    {
        string name = label[..label.IndexOf(':')];
        File.WriteAllBytes(Path.Combine(output, $"{name}-a.png"), first);
        File.WriteAllBytes(Path.Combine(output, $"{name}-b.png"), second);
    }
    double share = Differing(Rgb.FromPng(first), Rgb.FromPng(second));
    Console.WriteLine($"{label} differ in {share:0.00%} of pixels");
    Check.That(share <= limit, (label, share));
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
    // Only frames three ticks apart move little enough to compare.
    foreach (int i in new[] { 1, 4 })
    {
        var (gpu, cpu) = (Motion("gpu", i), Motion("cpu", i));
        int apart = gpu.Zip(cpu).Count(p => Moves(p.First[0] - p.Second[0], p.First[1] - p.Second[1]));
        int moving = gpu.Count(m => Moves(m[0], m[1]));
        double most = gpu.Max(m => Math.Max(Math.Abs(m[0]) * Width / 2, Math.Abs(m[1]) * Height / 2));
        Console.WriteLine($"motion {i}: {moving} moving pixels, {apart} differ from the formula in C# by over a quarter pixel, the fastest moves {most:0.0} pixels");
        Check.That(moving > .01 * gpu.Length, ("the cloth did not reach the motion pass", moving));
        Check.That(apart <= EdgeShare * gpu.Length, ("motion vectors differ", i, apart));
        Check.That(most < 40, ("something streaks", most));
    }
}
