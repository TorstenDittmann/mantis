#!/usr/bin/env dotnet
// Join Art/recipes/*.json into Art/prepare.json, so that every part of the game keeps its own recipe.
// Usage: dotnet run samples/Madness/Art/recipes.cs
// A recipe may also name asset groups: "packs": { "c03": ["camp_"] } puts every asset whose name begins with camp_ into the group c03. The longest
// beginning wins, and an asset without a group is always in memory. After `mantis prepare`, run it again with the word "packs" to sort the files.
// "carry": { "casts": ["camp/casts/*.cast", "c03"] } puts these files of Art/ into Assets/casts as they are, in the group c03. The group comes last, and several patterns may stand before it. The game reads them with Stock.Open.
// This also happens with the word "packs", so run that again after a tool has made new ones.
// "make": { "carvings/sheets.glb": "carvings/carve.cs" } names a file that a tool draws. It is drawn again whenever the tool has changed, and stays out of Git.
// A shader with a line "//+ other.glsl" gets the lines of that file there, in a copy named x.generated.glsl. The recipe names the copy.
#:property PublishAot=false
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;

var here = Path.GetDirectoryName(Here())!;
if (args is ["packs"]) { Sort(); return; }
foreach (string file in Directory.GetFiles(here, "*.glsl", SearchOption.AllDirectories))
    if (!file.EndsWith(".generated.glsl", StringComparison.Ordinal) && File.ReadAllLines(file) is var lines && lines.Any(l => l.StartsWith("//+ ", StringComparison.Ordinal)))
    {
        string to = Path.ChangeExtension(file, ".generated.glsl"), text = string.Join('\n', lines.Select(l => l.StartsWith("//+ ", StringComparison.Ordinal) ? File.ReadAllText(Path.Combine(Path.GetDirectoryName(file)!, l[4..].Trim())) : l)) + "\n";
        if (!File.Exists(to) || File.ReadAllText(to) != text) File.WriteAllText(to, text);
    }
// The surfaces that everybody shares are grown from numbers, see foundry/README.md. Only those that a chapter names with Matter.Pack("slate") are poured and packed,
// and those in MAD_SURFACES=slate,pine, to look at one before anything uses it.
var shared = JsonNode.Parse(File.ReadAllText(Path.Combine(here, "recipes", "foundry.json")))!["scenes"]!.AsObject().Select(s => s.Key["matter_".Length..]).ToArray();
string code = string.Concat(Directory.GetFiles(Path.Combine(here, ".."), "*.cs", SearchOption.AllDirectories).Where(f => Path.GetRelativePath(Path.Combine(here, ".."), f).Split(Path.DirectorySeparatorChar)[0] is not ("Art" or "obj" or "bin" or "Matter.cs")).Select(File.ReadAllText));
var wanted = shared.Where(n => code.Contains($"Matter.Pack(\"{n}\")") || (Environment.GetEnvironmentVariable("MAD_SURFACES") ?? "").Split(',').Contains(n)).ToArray();
if (wanted.Length > 0) { using var pour = System.Diagnostics.Process.Start("dotnet", ["run", Path.Combine(here, "foundry", "foundry.cs"), "--", .. wanted]); pour.WaitForExit(); if (pour.ExitCode != 0) throw new InvalidOperationException("The foundry failed."); }
// A piece that keeps its photographed surfaces as small JPEGs packs them with its own forge.cs, once in each checkout.
foreach (string forge in Directory.GetFiles(here, "forge.cs", SearchOption.AllDirectories))
{
    string folder = Path.GetDirectoryName(forge)!, surfaces = Path.Combine(folder, "surfaces"), packed = Path.Combine(folder, "surfaces.glb"); if (!Directory.Exists(surfaces) || File.Exists(packed) && Directory.GetFiles(surfaces).All(f => File.GetLastWriteTimeUtc(f) <= File.GetLastWriteTimeUtc(packed))) continue;
    using var run = System.Diagnostics.Process.Start("dotnet", ["run", forge, "--", folder]); run.WaitForExit(); if (run.ExitCode != 0) throw new InvalidOperationException($"{forge} failed.");
}
var whole = new JsonObject(); var ran = new HashSet<string>();
foreach (string file in Directory.GetFiles(Path.Combine(here, "recipes"), "*.json").Order(StringComparer.Ordinal))
    foreach (var (section, value) in JsonNode.Parse(File.ReadAllText(file))!.AsObject().ToArray())
    {
        if (section is "packs" or "carry") continue; if (section == "make") { foreach (var (made, tool) in value!.AsObject()) Make(made, (string)tool!); continue; }
        if (value is not JsonObject entries) throw new InvalidDataException($"{Path.GetFileName(file)}: '{section}' must be an object.");
        var target = whole[section] as JsonObject; if (target == null) whole[section] = target = [];
        foreach (var (name, entry) in entries)
            if (!target.TryAdd(name, entry?.DeepClone())) throw new InvalidDataException($"{Path.GetFileName(file)}: '{section}.{name}' is already taken.");
    }
foreach (string name in shared.Except(wanted)) whole["scenes"]!.AsObject().Remove("matter_" + name);
// Pictures lie beside the models instead of inside them, or all models together may only be 128 MB.
whole["textures"] ??= new JsonObject { ["formats"] = new JsonArray("bc"), ["anisotropy"] = 8 };
whole["license"] = "Original models, sounds and surface functions by the Mantis authors, MIT. Everything else is CC0, see ASSETS.md";
File.WriteAllText(Path.Combine(here, "prepare.json"), whole.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");


void Make(string made, string tool)
{
    string file = Path.Combine(here, made), stamp = file + ".stamp", now = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(Path.Combine(here, tool)))); if (File.Exists(file) && File.Exists(stamp) && File.ReadAllText(stamp) == now) return;
    if (ran.Add(tool)) { using var run = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("dotnet", ["run", "-c", "Release", "--file", Path.Combine(here, tool)]))!; run.WaitForExit(); if (run.ExitCode != 0) throw new InvalidDataException($"{tool} failed."); }
    if (!File.Exists(file)) throw new InvalidDataException($"{tool} did not make {made}."); File.WriteAllText(stamp, now);
}

// Write Assets/packs.json from the manifest. A file that two groups share stays with what is always there.
void Sort()
{
    string assets = Path.Combine(here, "..", "Assets"); var begins = new List<(string Begin, string Group)>(); var of = new Dictionary<string, string?>();
    foreach (string file in Directory.GetFiles(Path.Combine(here, "recipes"), "*.json"))
        if (JsonNode.Parse(File.ReadAllText(file))!["packs"] is JsonObject packs) foreach (var (group, list) in packs) foreach (var begin in list!.AsArray()) begins.Add(((string)begin!, group));
    foreach (var (section, value) in JsonNode.Parse(File.ReadAllText(Path.Combine(assets, "manifest.json")))!.AsObject())
        if (value is JsonObject entries) foreach (var (name, entry) in entries)
        {
            string? group = section == "materials" ? null : begins.Where(b => name.StartsWith(b.Begin, StringComparison.Ordinal)).OrderByDescending(b => b.Begin.Length).Select(b => b.Group).FirstOrDefault();
            foreach (string path in Texts(entry).SelectMany(path => Pictures(assets, path).Prepend(path))) if (File.Exists(Path.Combine(assets, path))) of[path] = !of.TryGetValue(path, out var other) || other == group ? group : null;
        }
    var groups = new JsonObject(of.Where(p => p.Value != null).GroupBy(p => p.Value!, p => p.Key).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => KeyValuePair.Create(g.Key, (JsonNode?)new JsonArray([.. g.Order(StringComparer.Ordinal).Select(p => JsonValue.Create(p))]))));
    foreach (string file in Directory.GetFiles(Path.Combine(here, "recipes"), "*.json"))
        if (JsonNode.Parse(File.ReadAllText(file))!["carry"] is JsonObject carry) foreach (var (folder, what) in carry)
        {
            string into = Path.Combine(assets, folder); if (Directory.Exists(into)) Directory.Delete(into, true); Directory.CreateDirectory(into);
            string[] said = [.. what!.AsArray().Select(w => (string)w!)]; foreach (string from in said[..^1]) foreach (string one in Directory.GetFiles(Path.Combine(here, Path.GetDirectoryName(from)!), Path.GetFileName(from))) File.Copy(one, Path.Combine(into, Path.GetFileName(one)));
            string group = said[^1]; if (groups[group] is JsonArray list) list.Add(folder + "/"); else groups[group] = new JsonArray(folder + "/");
        }
    string to = Path.Combine(assets, "packs.json"); if (groups.Count > 0) File.WriteAllText(to, new JsonObject { ["groups"] = groups }.ToJsonString()); else File.Delete(to);
}
// The pictures of a scene lie beside it and are named inside it.
static IEnumerable<string> Pictures(string assets, string path) => !path.EndsWith(".glb") || !File.Exists(Path.Combine(assets, path)) ? [] : System.Text.RegularExpressions.Regex.Matches(System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(Path.Combine(assets, path))), "[0-9a-f]{64}\\.mtex").Select(m => Path.Combine(Path.GetDirectoryName(path)!, m.Value).Replace('\\', '/')).Distinct();
static IEnumerable<string> Texts(JsonNode? node) => node switch { JsonObject o => o.SelectMany(p => Texts(p.Value)), JsonArray a => a.SelectMany(Texts), JsonValue v when v.TryGetValue(out string? text) => [text], _ => [] };

static string Here([CallerFilePath] string path = "") => path;
