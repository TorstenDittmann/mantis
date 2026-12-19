// Check or regenerate the original Sculta props shipped with the samples.
// Usage: dotnet run tools/sample_models.cs -- [--project NAME ...] [--check | --write]
//
// --project selects a sample directory by name; repeat it to select several (default: all). --check compares the
// compiled GLBs with the committed ones (default). --write replaces changed GLBs after compiling the selection.
// Needs Bun and `bun install --cwd tools/sculta --frozen-lockfile`.
#:property PublishAot=false
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Nodes;

var root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Here())!, ".."));
var compiler = Path.Combine(root, "tools", "sculta", "node_modules", "sculta-3d", "bin", "sculta.mjs");
// Astrolabe uses the content-addressed prepare workflow and has its own CI job.
var projects = Directory.GetDirectories(Path.Combine(root, "samples")).Order(StringComparer.Ordinal)
    .Where(s => File.Exists(Path.Combine(s, "Assets", "manifest.json")) && !Path.Exists(Path.Combine(s, "Art", "prepare.json")))
    .ToDictionary(s => Path.GetFileName(s)!, s => s);

var chosen = new List<string>();
bool check = false, write = false;
var options = args.SkipWhile(a => a == "--").ToArray();
for (var i = 0; i < options.Length; i++)
{
    switch (options[i])
    {
        case "--project" when i + 1 < options.Length:
            var name = options[++i];
            if (!projects.ContainsKey(name))
                return Usage($"argument --project: invalid choice: '{name}' (choose from {string.Join(", ", projects.Keys)})");
            chosen.Add(name);
            break;
        case "--check":
            check = true;
            break;
        case "--write":
            write = true;
            break;
        default:
            return Usage($"unrecognized arguments: {options[i]}");
    }
}
if (check && write)
    return Usage("argument --write: not allowed with argument --check");
if (!File.Exists(compiler) || Which("bun") is null)
    return Usage("Install Bun (mise install) and run bun install --cwd tools/sculta --frozen-lockfile");
var selected = (chosen.Count > 0 ? chosen : [.. projects.Keys]).Distinct().ToList();
if (selected.Count == 0)
    return Usage("No sample models found");

var count = 0;
var changed = new List<(string Compiled, string Target)>();
var folder = Directory.CreateTempSubdirectory().FullName;
try
{
    foreach (var name in selected)
    {
        var directory = Directory.CreateDirectory(Path.Combine(folder, name)).FullName;
        foreach (var (source, target) in Models(projects[name]))
        {
            var compiled = Path.Combine(directory, Path.GetFileName(target));
            Compile(source, compiled);
            count++;
            if (!File.Exists(target) || !File.ReadAllBytes(compiled).AsSpan().SequenceEqual(File.ReadAllBytes(target)))
                changed.Add((compiled, target));
        }
        Console.WriteLine($"Compiled {name}");
    }
    if (count == 0)
        return Fail("No Sculta sources found");
    foreach (var (compiled, target) in changed)
    {
        Console.WriteLine($"{(write ? "Updating" : "Stale or missing")} {Relative(target)}");
        if (write)
            File.Copy(compiled, target, true);
    }
    if (changed.Count > 0 && !write)
        return Fail("Run dotnet run tools/sample_models.cs -- --write and review the changed assets.");
}
catch (ToolFailure failure)
{
    return Fail(failure.Message);
}
finally
{
    Directory.Delete(folder, true);
}
Console.WriteLine($"Checked {count} models in {selected.Count} samples, {changed.Count} changed.");
return 0;

int Usage(string message)
{
    Console.Error.WriteLine("Usage: dotnet run tools/sample_models.cs -- [--project NAME ...] [--check | --write]");
    Console.Error.WriteLine($"sample_models: error: {message}");
    return 2;
}

static int Fail(string message)
{
    Console.Error.WriteLine(message);
    return 1;
}

string Relative(string path) => Path.GetRelativePath(root, path).Replace('\\', '/');

// A GLB starts with a 12-byte header and the JSON chunk's length and type.
bool ScultaExport(string file)
{
    using var stream = File.OpenRead(file);
    var header = new byte[20];
    stream.ReadExactly(header);
    if (Encoding.ASCII.GetString(header, 0, 4) != "glTF" || Encoding.ASCII.GetString(header, 16, 4) != "JSON")
        throw new ToolFailure($"Invalid GLB: {Relative(file)}");
    var json = new byte[BitConverter.ToInt32(header, 12)];
    stream.ReadExactly(json);
    var generator = (string?)JsonNode.Parse(json)!["asset"]!["generator"] ?? "";
    return generator.StartsWith("sculta-core ", StringComparison.Ordinal);
}

IEnumerable<(string Source, string Target)> Models(string sample)
{
    var assets = Path.Combine(sample, "Assets");
    var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(assets, "manifest.json")))!;
    var registered = new[] { "meshes", "scenes" }
        .SelectMany(kind => manifest[kind] is JsonObject entries ? entries.Select(e => e.Value) : [])
        .OfType<JsonValue>().Where(v => v.GetValueKind() == System.Text.Json.JsonValueKind.String).Select(v => (string)v!).ToHashSet();
    foreach (var file in Directory.GetFiles(assets, "*.glb").Order(StringComparer.Ordinal))
        if (!File.Exists(Path.Combine(sample, "Art", Path.GetFileNameWithoutExtension(file) + ".sculta")) && ScultaExport(file))
            throw new ToolFailure($"Missing Sculta source for {Relative(file)}");
    var art = Path.Combine(sample, "Art");
    if (!Directory.Exists(art))
        yield break;
    foreach (var source in Directory.GetFiles(art, "*.sculta").Order(StringComparer.Ordinal))
    {
        var target = Path.Combine(assets, Path.GetFileNameWithoutExtension(source) + ".glb");
        if (!registered.Contains(Path.GetFileName(target)))
            throw new ToolFailure($"{Path.GetFileName(sample)}: missing {Path.GetFileName(target)} in Assets/manifest.json");
        yield return (source, target);
    }
}

void Compile(string source, string output)
{
    var start = new ProcessStartInfo("bun", [compiler, "eval", "--strict", "--scene", "--json", "--out", output, source])
    {
        WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true,
    };
    using var process = Process.Start(start)!;
    var stdout = process.StandardOutput.ReadToEndAsync();
    var stderr = process.StandardError.ReadToEndAsync();
    if (!process.WaitForExit(TimeSpan.FromSeconds(90)))
    {
        process.Kill(entireProcessTree: true);
        throw new ToolFailure($"{Relative(source)} timed out");
    }
    if (process.ExitCode != 0 || !File.Exists(output))
        throw new ToolFailure($"{Relative(source)} failed\n{stderr.Result}\n{stdout.Result}");
}

static string? Which(string name) => (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator)
    .Select(p => Path.Combine(p, OperatingSystem.IsWindows() ? name + ".exe" : name)).FirstOrDefault(File.Exists);

static string Here([CallerFilePath] string path = "") => path;

sealed class ToolFailure(string message) : Exception(message);
