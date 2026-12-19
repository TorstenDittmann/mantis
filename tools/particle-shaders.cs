// Prepare the engine's particle surface from src/Mantis.Rendering/Particles and store it compressed beside
// its sources, where Mantis.Rendering embeds it. Needs a Release build of the CLI, glslang and naga.
// Usage: dotnet run tools/particle-shaders.cs -- [--check]
//   --check  compare the prepared surface with the stored one and write nothing.
using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;

bool check = args is ["--check"];
if (args.Length > 0 && !check)
{
    Console.Error.WriteLine("usage: particle-shaders.cs [--check]");
    return 2;
}
var root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ThisFile())!, ".."));
var sources = Path.Combine(root, "src", "Mantis.Rendering", "Particles");
var stored = Path.Combine(sources, "particles.surface.gz");
var cli = Path.Combine(root, "src", "Mantis.Cli", "bin", "Release", "net11.0", "mantis.dll");
if (!File.Exists(cli))
{
    Console.Error.WriteLine($"Build the CLI first: dotnet build src/Mantis.Cli -c Release ({cli} is missing).");
    return 1;
}

var project = Directory.CreateTempSubdirectory("mantis-particles-").FullName;
try
{
    Directory.CreateDirectory(Path.Combine(project, "Art"));
    File.WriteAllText(Path.Combine(project, "Game.csproj"), "<Project />");
    foreach (var name in new[] { "motion.glsl", "surface.glsl" })
        File.Copy(Path.Combine(sources, name), Path.Combine(project, "Art", name));
    // Parameter defaults: no drag, full opacity, no stretch, glowing; no plane; constant size; fade at the end.
    var recipe = new JsonObject
    {
        ["surfaces"] = new JsonObject
        {
            ["particles"] = new JsonObject
            {
                ["source"] = "surface.glsl", ["vertex"] = "motion.glsl",
                ["parameters"] = new JsonObject
                {
                    ["drift"] = new JsonArray(0, 1, 0, 0), ["ground"] = new JsonArray(0, 0, 0, 0),
                    ["grow"] = new JsonArray(1, 1, 1, 1), ["wane"] = new JsonArray(1, 1, 1, 0),
                },
            },
        },
        ["license"] = "Mantis engine particle program, MIT",
    };
    File.WriteAllText(Path.Combine(project, "Art", "prepare.json"), recipe.ToJsonString());
    var start = new ProcessStartInfo("dotnet", [cli, "prepare", "--project", project])
    {
        RedirectStandardOutput = true, RedirectStandardError = true
    };
    using (var process = Process.Start(start)!)
    {
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            Console.Error.WriteLine(output.Result + error.Result);
            return 1;
        }
    }
    var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(project, "Assets", "manifest.json")))!;
    var prepared = File.ReadAllBytes(Path.Combine(project, "Assets", (string)manifest["surfaces"]!["particles"]!));
    if (check)
    {
        byte[] current = [];
        if (File.Exists(stored))
        {
            using var input = new GZipStream(File.OpenRead(stored), CompressionMode.Decompress);
            using var copy = new MemoryStream();
            input.CopyTo(copy);
            current = copy.ToArray();
        }
        if (!current.AsSpan().SequenceEqual(prepared))
        {
            Console.Error.WriteLine($"{Path.GetRelativePath(root, stored)} is stale. Run dotnet run tools/particle-shaders.cs");
            return 1;
        }
        Console.WriteLine($"particles.surface is current ({prepared.Length} bytes)");
        return 0;
    }
    using (var file = File.Create(stored))
    using (var gzip = new GZipStream(file, CompressionLevel.SmallestSize))
        gzip.Write(prepared);
    Console.WriteLine($"wrote {Path.GetRelativePath(root, stored)} ({prepared.Length} bytes, {new FileInfo(stored).Length} compressed)");
    return 0;
}
finally
{
    Directory.Delete(project, recursive: true);
}

static string ThisFile([CallerFilePath] string path = "") => path;
