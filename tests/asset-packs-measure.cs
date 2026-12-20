// Measure start time and peak memory for a 400 MB asset set, embedded in a game assembly and in asset packs.
// The set is 100 static GLB meshes of about 4 MB, split into four 100 MB level groups plus a small core.
// Each variant runs in a fresh process, three times. Prints one JSON object.
// Usage: dotnet run tests/asset-packs-measure.cs [-- --megabytes 400 --runs 3 --keep DIR]
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
#:property ServerGarbageCollection=false
using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.TestSupport;

if (args is ["--child", var childMode, var childPath]) return Child(childMode, childPath);

int megabytes = Option("--megabytes", 400), runs = Option("--runs", 3);
int Option(string name, int fallback) => Array.IndexOf(args, name) is >= 0 and var i && i + 1 < args.Length ? int.Parse(args[i + 1]) : fallback;
string? keep = Array.IndexOf(args, "--keep") is >= 0 and var k ? args[k + 1] : null;

string root = keep ?? Directory.CreateTempSubdirectory("mantis-pack-measure-").FullName;
try
{
    string assets = Path.Combine(root, "Assets");
    long bytes = Generate(assets, megabytes);
    string packs = Path.Combine(root, "packs");
    if (!Directory.Exists(packs)) AssetPacks.Write(assets, packs);
    string assembly = BuildEmbedded(root);

    var results = new JsonObject
    {
        ["assetBytes"] = bytes,
        ["files"] = Directory.GetFiles(assets, "*.glb", SearchOption.AllDirectories).Length,
        ["embeddedAssemblyBytes"] = new FileInfo(assembly).Length,
        ["packBytes"] = Directory.GetFiles(packs).Sum(f => new FileInfo(f).Length),
        ["machine"] = $"{Environment.ProcessorCount} cores, {RuntimeInfo()}"
    };
    foreach (var (name, mode, path) in new[]
             {
                 ("embedded", "embedded", assembly), ("packsCore", "core", packs),
                 ("packsOneLevel", "level", packs), ("packsAllGroups", "all", packs)
             })
    {
        var samples = new List<JsonNode>();
        for (int i = 0; i < runs; i++)
        {
            var result = Command.Run(Environment.ProcessPath!, ["--child", mode, path], timeout: TimeSpan.FromMinutes(10));
            if (result.Code != 0) throw new InvalidOperationException(result.Output + result.Error);
            samples.Add(JsonNode.Parse(result.Output)!);
        }
        results[name] = new JsonObject
        {
            ["startMs"] = Median(samples, "startMs"), ["readyMs"] = Median(samples, "readyMs"),
            ["peakWorkingSetMB"] = Median(samples, "peakWorkingSetMB"), ["meshes"] = samples[0]["meshes"]!.DeepClone(),
            ["samples"] = new JsonArray([.. samples])
        };
    }
    Console.WriteLine(results.ToJsonString(new() { WriteIndented = true }));
    return 0;
}
finally
{
    if (keep == null) Directory.Delete(root, true);
}

static double Median(List<JsonNode> samples, string key) =>
    samples.Select(s => (double)s[key]!).Order().ElementAt(samples.Count / 2);

static string RuntimeInfo() => System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription;

// startMs: process start until the core assets are ready, which is when a game can draw its first frame.
// readyMs: until the measured groups are also loaded. Peak memory is the process's high-water mark.
static int Child(string mode, string path)
{
    double Since() => (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMilliseconds;
    Assets core = mode == "embedded" ? Assets.Load(Assembly.LoadFrom(path)) : Assets.LoadPacks(path);
    double start = Since();
    int meshes = core.Metadata.Count(m => m.Kind == "mesh");
    if (mode == "level")
    {
        var load = core.LoadGroup("level-1");
        double last = -1;
        int reports = 0;
        while (!load.Task.IsCompleted)
        {
            // A loading screen polls like this once per frame.
            if (load.Progress != last) { last = load.Progress; reports++; }
            Thread.Sleep(16);
        }
        meshes += load.Wait().Metadata.Count;
    }
    else if (mode == "all")
        meshes += core.LoadAllGroups().Sum(g => g.Metadata.Count);
    double ready = Since();
    long peak = Peak();
    Console.WriteLine(new JsonObject
    {
        ["startMs"] = Math.Round(start), ["readyMs"] = Math.Round(ready), ["peakWorkingSetMB"] = peak / (1024 * 1024),
        ["meshes"] = meshes
    }.ToJsonString());
    GC.KeepAlive(core);
    return 0;
}

static long Peak()
{
    // VmHWM is the peak resident set on Linux. Elsewhere use the runtime's figure.
    if (File.Exists("/proc/self/status"))
        foreach (string line in File.ReadLines("/proc/self/status"))
            if (line.StartsWith("VmHWM:", StringComparison.Ordinal))
                return long.Parse(line.Split(' ', StringSplitOptions.RemoveEmptyEntries)[1]) * 1024;
    return Process.GetCurrentProcess().PeakWorkingSet64;
}

// One core mesh plus four level groups. Each mesh is a grid of about 4 MB of positions, normals and indices.
static long Generate(string assets, int megabytes)
{
    if (File.Exists(Path.Combine(assets, "manifest.json")))
        return Directory.GetFiles(assets, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length);
    const int side = 290; // 84,100 vertices, 501,264 indices: 4.0 MB
    int count = Math.Max(5, megabytes / 4);
    var meshes = new JsonObject();
    var groups = new JsonObject();
    for (int i = 0; i < count; i++)
    {
        string group = i == 0 ? "core" : $"level-{1 + (i - 1) * 4 / (count - 1)}";
        string file = $"{group}/mesh-{i:D3}.glb";
        Directory.CreateDirectory(Path.Combine(assets, group));
        File.WriteAllBytes(Path.Combine(assets, file), Grid(side, i));
        meshes[$"mesh-{i:D3}"] = file;
        if (group != "core" && groups[group] == null) groups[group] = new JsonArray(group + "/");
    }
    File.WriteAllText(Path.Combine(assets, "manifest.json"), new JsonObject { ["meshes"] = meshes }.ToJsonString());
    File.WriteAllText(Path.Combine(assets, "packs.json"), new JsonObject { ["groups"] = groups }.ToJsonString());
    return Directory.GetFiles(assets, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length);
}

static byte[] Grid(int side, int seed)
{
    int vertices = side * side, indices = (side - 1) * (side - 1) * 6;
    var bin = new MemoryStream();
    var writer = new BinaryWriter(bin);
    for (int y = 0; y < side; y++)
        for (int x = 0; x < side; x++)
        {
            writer.Write(x / (float)side); writer.Write(MathF.Sin(x * .1f + y * .07f + seed) * .05f); writer.Write(y / (float)side);
        }
    for (int i = 0; i < vertices; i++) { writer.Write(0f); writer.Write(1f); writer.Write(0f); }
    for (int y = 0; y < side - 1; y++)
        for (int x = 0; x < side - 1; x++)
        {
            int a = y * side + x;
            foreach (int v in (int[])[a, a + side, a + 1, a + 1, a + side, a + side + 1]) writer.Write(v);
        }
    writer.Flush();
    int length = (int)bin.Length;
    string json = $$"""
        {"asset":{"version":"2.0"},"scene":0,"scenes":[{"nodes":[0]}],"nodes":[{"mesh":0}],
         "meshes":[{"primitives":[{"attributes":{"POSITION":0,"NORMAL":1},"indices":2}]}],
         "accessors":[{"bufferView":0,"componentType":5126,"count":{{vertices}},"type":"VEC3","min":[0,-0.05,0],"max":[1,0.05,1]},
                      {"bufferView":1,"componentType":5126,"count":{{vertices}},"type":"VEC3"},
                      {"bufferView":2,"componentType":5125,"count":{{indices}},"type":"SCALAR"}],
         "bufferViews":[{"buffer":0,"byteOffset":0,"byteLength":{{vertices * 12}}},
                        {"buffer":0,"byteOffset":{{vertices * 12}},"byteLength":{{vertices * 12}}},
                        {"buffer":0,"byteOffset":{{vertices * 24}},"byteLength":{{indices * 4}}}],
         "buffers":[{"byteLength":{{length}}}]}
        """;
    var jsonBytes = Encoding.UTF8.GetBytes(json.ReplaceLineEndings(""));
    int jsonPadded = (jsonBytes.Length + 3) & ~3, binPadded = (length + 3) & ~3;
    var glb = new MemoryStream();
    var w = new BinaryWriter(glb);
    w.Write(0x46546C67u); w.Write(2u); w.Write((uint)(12 + 8 + jsonPadded + 8 + binPadded));
    w.Write((uint)jsonPadded); w.Write(0x4E4F534Au); w.Write(jsonBytes); for (int i = jsonBytes.Length; i < jsonPadded; i++) w.Write((byte)' ');
    w.Write((uint)binPadded); w.Write(0x004E4942u); w.Write(bin.GetBuffer(), 0, length); for (int i = length; i < binPadded; i++) w.Write((byte)0);
    return glb.ToArray();
}

// A class library that embeds the same Assets/ folder the way a game project does.
static string BuildEmbedded(string root)
{
    string project = Path.Combine(root, "Embedded");
    Directory.CreateDirectory(project);
    File.WriteAllText(Path.Combine(project, "Embedded.csproj"), $"""
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup><TargetFramework>net11.0</TargetFramework></PropertyGroup>
          <ItemGroup><EmbeddedResource Include="../Assets/**/*" Exclude="../Assets/packs.json" LogicalName="Assets/%(RecursiveDir)%(Filename)%(Extension)" WithCulture="false" /></ItemGroup>
        </Project>
        """);
    File.WriteAllText(Path.Combine(project, "Marker.cs"), "public static class Marker { }");
    string dll = Path.Combine(project, "bin", "Release", "net11.0", "Embedded.dll");
    if (!File.Exists(dll))
    {
        var result = Command.Run("dotnet", ["build", project, "-c", "Release", "--nologo", "-v:q"], timeout: TimeSpan.FromMinutes(10));
        if (result.Code != 0) throw new InvalidOperationException(result.Output + result.Error);
    }
    return dll;
}
