// Prepare the engine's embedded surfaces and store them compressed beside their sources, where Mantis.Rendering
// embeds them: the particle, puff and haze programs in src/Mantis.Rendering/Particles, the impact ribbon and distortion programs
// in src/Mantis.Rendering/Impacts, the sky in src/Mantis.Rendering/Skies and the water in src/Mantis.Rendering/Waters.
// A source that lists several files, separated by +, joins them in that order. Needs a Release build of the CLI, glslang and naga.
// Usage: dotnet run tools/particle-shaders.cs -- [--check]
//   --check  compare the prepared surfaces with the stored ones and write nothing.
// CI materials -- --check: Check the embedded particle and impact programs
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
var cli = Path.Combine(root, "src", "Mantis.Cli", "bin", "Release", "net11.0", "mantis.dll");
if (!File.Exists(cli))
{
    Console.Error.WriteLine($"Build the CLI first: dotnet build src/Mantis.Cli -c Release ({cli} is missing).");
    return 1;
}

// Parameter defaults of the particle program: no drag, full opacity, no stretch, glowing; no plane; constant size;
// fade at the end.
JsonObject Water(string source, string? vertex, params string[] defines)
{
    var surface = new JsonObject
    {
        ["source"] = source,
        ["parameters"] = new JsonObject
        {
            ["seaway"] = new JsonArray(1, 0, 10, 0), ["crest"] = new JsonArray(0, 0, 0, 0),
            ["seabed"] = new JsonArray(0, 0, 1, 0), ["finish"] = new JsonArray(0, 1, 1, 0),
        },
        ["textures"] = new JsonObject { ["bed"] = "2d", ["ripple"] = "2d", ["grain"] = "2d" },
        ["defines"] = new JsonArray([.. defines.Select(d => (JsonNode)d)]),
    };
    if (vertex != null) surface["vertex"] = vertex;
    return surface;
}
JsonObject Below()
{
    var surface = Water("waves.glsl+medium.glsl+below.glsl", null);
    surface["lighting"] = "unlit";
    return surface;
}
const string WaterLicense = "Mantis engine water programs, MIT";
var programs = new (string Folder, string Name, JsonObject Surface, string License)[]
{
    ("Particles", "particles", new JsonObject
    {
        ["source"] = "surface.glsl", ["vertex"] = "motion.glsl",
        ["parameters"] = new JsonObject
        {
            ["drift"] = new JsonArray(0, 1, 0, 0), ["ground"] = new JsonArray(0, 0, 0, 0),
            ["grow"] = new JsonArray(1, 1, 1, 1), ["wane"] = new JsonArray(1, 1, 1, 0),
        },
    }, "Mantis engine particle program, MIT"),
    // Puffs of smoke and fire, and the heat haze above them, move with the same vertex function.
    ("Particles", "puff", Puff("puff.glsl", "lit"), "Mantis engine smoke and fire program, MIT"),
    ("Particles", "haze", Puff("haze.glsl", "unlit"), "Mantis engine heat haze program, MIT"),
    ("Impacts", "ribbon", new JsonObject { ["source"] = "ribbon.glsl", ["lighting"] = "unlit" },
        "Mantis engine impact ribbon program, MIT"),
    ("Impacts", "distortion", new JsonObject { ["source"] = "distortion.glsl", ["lighting"] = "unlit" },
        "Mantis engine impact distortion program, MIT"),
    ("Skies", "sky", new JsonObject
    {
        ["source"] = "sky.glsl", ["lighting"] = "unlit",
        ["parameters"] = new JsonObject
        {
            ["sunAxis"] = new JsonArray(0, 1, 0, 0), ["moonAxis"] = new JsonArray(0, -1, 0, 0),
            ["overcast"] = new JsonArray(0, 0, 0, 0), ["discs"] = new JsonArray(1, 0, 1, 0),
        },
        ["textures"] = new JsonObject { ["skyHigh"] = "2d", ["skyLow"] = "2d" },
    }, "Mantis engine sky program, MIT"),
    ("Waters", "sea", Water("waves.glsl+medium.glsl+water.glsl", "waves.glsl+heave.glsl"), WaterLicense),
    ("Waters", "river", Water("waves.glsl+medium.glsl+water.glsl", "waves.glsl+heave.glsl", "RIVER"), WaterLicense),
    ("Waters", "below", Below(), WaterLicense),
    ("Waters", "veil", Water("waves.glsl+medium.glsl+veil.glsl", "waves.glsl+drape.glsl"), WaterLicense),
    ("Waters", "boil", Water("waves.glsl+boil.glsl", "waves.glsl+heave.glsl", "BOIL"), WaterLicense),
    ("Waters", "lid", new JsonObject { ["source"] = "lid.glsl", ["lighting"] = "unlit" }, WaterLicense),
};

int status = 0;
foreach (var (folder, name, surface, license) in programs)
{
    var sources = Path.Combine(root, "src", "Mantis.Rendering", folder);
    var stored = Path.Combine(sources, name + ".surface.gz");
    var project = Directory.CreateTempSubdirectory("mantis-surface-").FullName;
    try
    {
        Directory.CreateDirectory(Path.Combine(project, "Art"));
        File.WriteAllText(Path.Combine(project, "Game.csproj"), "<Project />");
        foreach (var key in new[] { "source", "vertex" })
            if (surface[key] is { } file)
            {
                var parts = ((string)file!).Split('+');
                File.WriteAllText(Path.Combine(project, "Art", parts[^1]), string.Concat(parts.Select(p => File.ReadAllText(Path.Combine(sources, p)))));
                surface[key] = parts[^1];
            }
        var recipe = new JsonObject { ["surfaces"] = new JsonObject { [name] = surface.DeepClone() }, ["license"] = license };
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
        var prepared = File.ReadAllBytes(Path.Combine(project, "Assets", (string)manifest["surfaces"]![name]!));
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
                status = 1;
                continue;
            }
            Console.WriteLine($"{name}.surface is current ({prepared.Length} bytes)");
            continue;
        }
        using (var file = File.Create(stored))
        using (var gzip = new GZipStream(file, CompressionLevel.SmallestSize))
            gzip.Write(prepared);
        Console.WriteLine($"wrote {Path.GetRelativePath(root, stored)} ({prepared.Length} bytes, {new FileInfo(stored).Length} compressed)");
    }
    finally
    {
        Directory.Delete(project, recursive: true);
    }
}
return status;

static JsonObject Puff(string source, string lighting) => new()
{
    ["source"] = source, ["vertex"] = "motion.glsl", ["lighting"] = lighting, ["defines"] = new JsonArray("PUFF"),
    ["parameters"] = new JsonObject
    {
        ["drift"] = new JsonArray(0, 1, 0, 2), ["ground"] = new JsonArray(0, 0, 0, 0),
        ["grow"] = new JsonArray(1, 1, 1, 1), ["wane"] = new JsonArray(1, 1, 1, 0),
    },
    ["textures"] = new JsonObject { ["billow"] = "3d" },
};

static string ThisFile([CallerFilePath] string path = "") => path;
