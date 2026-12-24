#!/usr/bin/env dotnet
// Join Art/recipes/*.json into Art/prepare.json, so that every part of the game keeps its own recipe.
// Usage: dotnet run samples/Madness/Art/recipes.cs
// A recipe may also name asset groups: "packs": { "c03": ["camp_"] } puts every asset whose name begins with camp_ into the group c03. The longest
// beginning wins, and an asset without a group is always in memory. After `mantis prepare`, run it again with the word "packs" to sort the files.
// "make": { "carvings/sheets.glb": "carvings/carve.cs" } names a file that a tool draws. It is drawn again whenever the tool has changed, and stays out of Git.
#:property PublishAot=false
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;

var here = Path.GetDirectoryName(Here())!;
if (args is ["packs"]) { Sort(); return; }
var whole = new JsonObject(); var ran = new HashSet<string>();
foreach (string file in Directory.GetFiles(Path.Combine(here, "recipes"), "*.json").Order(StringComparer.Ordinal))
    foreach (var (section, value) in JsonNode.Parse(File.ReadAllText(file))!.AsObject().ToArray())
    {
        if (section == "packs") continue; if (section == "make") { foreach (var (made, tool) in value!.AsObject()) Make(made, (string)tool!); continue; }
        if (value is not JsonObject entries) throw new InvalidDataException($"{Path.GetFileName(file)}: '{section}' must be an object.");
        var target = whole[section] as JsonObject; if (target == null) whole[section] = target = [];
        foreach (var (name, entry) in entries)
            if (!target.TryAdd(name, entry?.DeepClone()) && !JsonNode.DeepEquals(target[name], entry)) throw new InvalidDataException($"{Path.GetFileName(file)}: '{section}.{name}' is already taken.");
    }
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
    string to = Path.Combine(assets, "packs.json"); if (groups.Count > 0) File.WriteAllText(to, new JsonObject { ["groups"] = groups }.ToJsonString()); else File.Delete(to);
}
// The pictures of a scene lie beside it and are named inside it.
static IEnumerable<string> Pictures(string assets, string path) => !path.EndsWith(".glb") || !File.Exists(Path.Combine(assets, path)) ? [] : System.Text.RegularExpressions.Regex.Matches(System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(Path.Combine(assets, path))), "[0-9a-f]{64}\\.mtex").Select(m => Path.Combine(Path.GetDirectoryName(path)!, m.Value).Replace('\\', '/')).Distinct();
static IEnumerable<string> Texts(JsonNode? node) => node switch { JsonObject o => o.SelectMany(p => Texts(p.Value)), JsonArray a => a.SelectMany(Texts), JsonValue v when v.TryGetValue(out string? text) => [text], _ => [] };

static string Here([CallerFilePath] string path = "") => path;
