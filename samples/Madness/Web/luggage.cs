#!/usr/bin/env dotnet
// dotnet run -c Release samples/Madness/Web/luggage.cs -- SITE [FILES]
// What a player downloads: before the title, before each chapter and while it plays, by kind. SITE is what release.cs wrote. FILES also lists the largest files with their names.
#:property PublishAot=false
#:property AssemblyName=play
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:project ../Game.csproj
using System.IO.Compression; using System.Runtime.CompilerServices; using System.Text.Json.Nodes; using MantisProject; using Path = System.IO.Path;
string site = Path.GetFullPath(args[0]), assets = Path.Combine(Path.GetDirectoryName(Here())!, "..", "Assets");
var names = new Dictionary<string, string>();
foreach (var (section, value) in JsonNode.Parse(File.ReadAllText(Path.Combine(assets, "manifest.json")))!.AsObject())
    if (value is JsonObject entries) foreach (var (name, entry) in entries) foreach (string path in Texts(entry).Where(t => t.Contains('/')))
    {
        names.TryAdd(path, name);
        if (path.EndsWith(".glb") && File.Exists(Path.Combine(assets, path))) foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(Path.Combine(assets, path))), "[0-9a-f]{64}\\.mtex")) { string p = "Prepared/" + m.Value; names[p] = names.TryGetValue(p, out var o) && !o.Split('+').Contains(name) ? o + "+" + name : name; }
    }
string[] kinds = ["pictures", "models", "sounds", "voices", "shaders", "other"];
var files = new List<(string Path, string Name, string Group, string Kind, string File, long Bytes, bool Later, int Side)>();
foreach (var f in JsonNode.Parse(File.ReadAllText(Directory.GetFiles(Path.Combine(site, "assets"), "*.json").Single()))!["files"]!.AsArray())
{
    string path = (string)f!["path"]!, name = names.GetValueOrDefault(path, path), group = (string?)f["group"] ?? "core", end = Path.GetExtension(path);
    string kind = end switch { ".mtex" or ".png" => "pictures", ".glb" => "models", ".ogg" or ".wav" => name.Contains("say_") ? "voices" : "sounds", ".surface" or ".screen" => "shaders", _ => "other" };
    files.Add((path, name, group, kind, (string)f["file"]!, (long)f["bytes"]!, false, 0));
    if (f["detail"] is { } detail) files.Add((path, name, group, kind, (string)detail["encodings"]![0]!["file"]!, (long)detail["encodings"]![0]!["bytes"]!, true, (int)detail["width"]!));
}
// The host packs the program and the text of the page while it sends them.
long program = Directory.GetFiles(site, "*", SearchOption.AllDirectories).Where(f => !f.Contains($"{Path.DirectorySeparatorChar}assets{Path.DirectorySeparatorChar}") && !f.EndsWith(".txt")).Sum(Sent);
string[] desk = [.. Desk.Packs]; var have = new HashSet<string>(); long whole = program;
Console.WriteLine($"{"MB",-22}{string.Concat(kinds.Select(k => $"{k,10}"))}{"all",10}\n{"program",-22}{program / 1e6,70:0.0}");
long start = Show("before the title", f => f.Group == "core" && !f.Later) + Show("  sharper after it", f => f.Group == "core" && f.Later); whole += start;
var uses = new Dictionary<string, List<int>>();
foreach (var chapter in Book.All)
{
    string[] groups = [.. chapter.Packs, .. desk, .. Shelves.For(chapter.Number)]; foreach (string g in groups.Distinct()) { if (!uses.TryGetValue(g, out var u)) uses[g] = u = []; u.Add(chapter.Number); }
    Show($"{chapter.Number} {chapter.Name}, all", f => groups.Contains(f.Group), true); Show("  new before it", f => groups.Contains(f.Group) && !f.Later); Show("  new while it plays", f => groups.Contains(f.Group) && f.Later);
}
Show("in no chapter", _ => true);
Console.WriteLine($"\nEverything: {(program + files.DistinctBy(f => f.File).Sum(f => f.Bytes)) / 1e6:0.0} MB in {files.DistinctBy(f => f.File).Count()} files\n\nGroups, MB and chapters");
foreach (var g in files.GroupBy(f => f.Group).OrderByDescending(g => g.Sum(f => f.Bytes))) Console.WriteLine($"{g.Sum(f => f.Bytes) / 1e6,8:0.0}  {g.Key,-22} {(uses.TryGetValue(g.Key, out var u) ? string.Join(' ', u) : g.Key == "core" ? "all" : "NONE")}");
Console.WriteLine("\nThe same file under two names");
foreach (var g in files.GroupBy(f => f.File).Where(g => g.Select(f => f.Path).Distinct().Count() > 1)) Console.WriteLine($"{g.First().Bytes / 1e6,8:0.00}  {string.Join(", ", g.Select(f => f.Name).Distinct())}");
if (args.Length > 1) { Console.WriteLine("\nLargest files"); foreach (var f in files.OrderByDescending(f => f.Bytes).Take(int.Parse(args[1]))) Console.WriteLine($"{f.Bytes / 1e6,8:0.00}  {f.Side,5}  {f.Group,-18} {f.Name}  {Path.GetFileName(f.Path)[..8]}"); }

long Show(string title, Func<(string Path, string Name, string Group, string Kind, string File, long Bytes, bool Later, int Side), bool> which, bool all = false)
{
    var some = files.Where(which).DistinctBy(f => f.File).Where(f => all || !have.Contains(f.File)).ToArray(); if (!all) foreach (var f in some) have.Add(f.File);
    Console.WriteLine($"{title,-22}{string.Concat(kinds.Select(k => $"{some.Where(f => f.Kind == k).Sum(f => f.Bytes) / 1e6,10:0.0}"))}{some.Sum(f => f.Bytes) / 1e6,10:0.0}"); return some.Sum(f => f.Bytes);
}
static long Sent(string file)
{
    if (Path.GetExtension(file) is not (".wasm" or ".js" or ".html" or ".css" or ".json")) return new FileInfo(file).Length;
    using var to = new MemoryStream(); using (var zip = new GZipStream(to, CompressionLevel.Optimal, true)) zip.Write(File.ReadAllBytes(file)); return to.Length;
}
static IEnumerable<string> Texts(JsonNode? node) => node switch { JsonObject o => o.SelectMany(p => Texts(p.Value)), JsonArray a => a.SelectMany(Texts), JsonValue v when v.TryGetValue(out string? text) => [text], _ => [] };
static string Here([CallerFilePath] string path = "") => path;
