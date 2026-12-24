#:project ../../../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
// dotnet run samples/Oathbreaker/Web/release.cs -- OUT
// Build the page that players get, with `mantis export web --player`, lighter models and the fonts of the curtain.
// Prepare the project first. Needs the wasm-tools workload.
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using Mantis.Game;

if (args.Length != 1) throw new ArgumentException("Supply an output directory.");
string site = Path.GetFullPath(args[0]), web = Path.GetDirectoryName(Here())!, project = Path.GetDirectoryName(web)!, root = Path.GetFullPath(Path.Combine(project, "../.."));
if (Directory.Exists(site)) throw new InvalidOperationException("Choose a new output directory.");
var start = new ProcessStartInfo(Environment.ProcessPath is { } host && Path.GetFileNameWithoutExtension(host) == "dotnet" ? host : "dotnet") { WorkingDirectory = root };
foreach (string a in new[] { "run", "--project", "src/Mantis.Cli", "-c", "Release", "--", "export", "web", "--player", "--project", project, "--out", site, "--aot" })
    start.ArgumentList.Add(a);
using (var export = Process.Start(start)!)
{
    export.WaitForExit();
    if (export.ExitCode != 0) throw new InvalidOperationException("The web export failed.");
}

foreach (string font in new[] { "fell.woff2", "fell-italic.woff2", "fell-capitals.woff2" })
    File.Copy(Path.Combine(project, "Art/story", font), Path.Combine(site, font));
string page = Path.Combine(site, "index.html"), text = File.ReadAllText(page);
var index = Regex.Match(text, "(?<=name=\"mantis-assets\" content=\"assets/)[0-9a-f]{32}[.]json");
if (!index.Success) throw new InvalidDataException("The page names no assets.");
File.WriteAllText(page, text.Replace(index.Value, Lighten()));
Console.WriteLine($"{site}: {Directory.GetFiles(site, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length) / 1e6:0} MB");

// Models are measured much finer than anybody can see, and those last digits do not pack. Write the assets again with a quarter of a millimetre
// for places and a tenth of a degree for normals, and return the name of the new index.
string Lighten()
{
    string from = Path.Combine(project, "Assets"), to = Directory.CreateTempSubdirectory("oathbreaker-").FullName, assets = Path.Combine(site, "assets");
    try
    {
        foreach (string file in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
        {
            string copy = Path.Combine(to, Path.GetRelativePath(from, file)); Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            if (file.EndsWith(".glb", StringComparison.Ordinal)) File.WriteAllBytes(copy, Settle(File.ReadAllBytes(file))); else File.Copy(file, copy);
        }
        Directory.Delete(assets, true); return AssetFiles.Write(to, assets);
    }
    finally { Directory.Delete(to, true); }
}

static byte[] Settle(byte[] model)
{
    int json = BitConverter.ToInt32(model, 12); using var document = JsonDocument.Parse(model.AsMemory(20, json)); var root = document.RootElement; var steps = new Dictionary<int, float>();
    foreach (var mesh in root.GetProperty("meshes").EnumerateArray()) foreach (var primitive in mesh.GetProperty("primitives").EnumerateArray()) foreach (var attribute in primitive.GetProperty("attributes").EnumerateObject())
        if (attribute.Name is "POSITION" or "NORMAL" or "TEXCOORD_0") steps[attribute.Value.GetInt32()] = attribute.Name switch { "NORMAL" => 512, "POSITION" => 4096, _ => 8192 };
    foreach (var (number, step) in steps)
    {
        var accessor = root.GetProperty("accessors")[number]; var view = root.GetProperty("bufferViews")[accessor.GetProperty("bufferView").GetInt32()]; if (accessor.GetProperty("componentType").GetInt32() != 5126 || view.TryGetProperty("byteStride", out _)) continue;
        int width = accessor.GetProperty("type").GetString() == "VEC2" ? 2 : 3, at = 28 + json + Offset(view) + Offset(accessor);
        foreach (ref float value in System.Runtime.InteropServices.MemoryMarshal.Cast<byte, float>(model.AsSpan(at, 4 * width * accessor.GetProperty("count").GetInt32()))) value = MathF.Round(value * step) / step;
    }
    return model; static int Offset(JsonElement of) => of.TryGetProperty("byteOffset", out var value) ? value.GetInt32() : 0;
}

static string Here([CallerFilePath] string path = "") => path;
