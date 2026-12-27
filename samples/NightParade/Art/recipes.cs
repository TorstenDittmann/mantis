#!/usr/bin/env dotnet
// Join Art/recipes/*.json into Art/prepare.json, so that every part of the game keeps its own recipe.
// Usage: dotnet run samples/NightParade/Art/recipes.cs
// A recipe may also name asset groups: "packs": { "c03": ["camp_"] } puts every asset whose name begins with camp_ into the group c03. The longest
// beginning wins, and an asset without a group is always in memory. After `mantis prepare`, run it again with the word "packs" to sort the files.
// "make": { "carvings/sheets.glb": "carvings/carve.cs" } names a file that a tool draws. It is drawn again whenever the tool or a file that it includes has changed, and stays out of Git.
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
// The surfaces that everybody shares are grown from numbers, see foundry/README.md. Only those are made that some file of the game asks for with Matter.Of("clay", or new Look("clay",
// and those in NIGHT_SURFACES=clay,cedar, to look at one before anything uses it.
var shared = JsonNode.Parse(File.ReadAllText(Path.Combine(here, "recipes", "foundry.json")))!["scenes"]!.AsObject().Select(s => s.Key["matter_".Length..]).ToArray(); string game = Path.Combine(here, "..");
string code = string.Concat(Directory.GetFiles(game, "*.cs", SearchOption.AllDirectories).Where(f => Path.GetRelativePath(game, f) is var p && p.Split(Path.DirectorySeparatorChar)[0] is not ("Art" or "obj" or "bin") && !p.EndsWith("Matter.cs", StringComparison.Ordinal)).Select(File.ReadAllText));
var wanted = shared.Where(n => System.Text.RegularExpressions.Regex.IsMatch(code, $"(Matter\\.\\w+|\\bnew( Look)?)\\(\"{n}\", (new Wear|default)|Matter\\.\\w+\\(\"{n}\"") || (Environment.GetEnvironmentVariable("NIGHT_SURFACES") ?? "").Split(',').Contains(n)).ToArray();
if (wanted.Length > 0) { using var pour = System.Diagnostics.Process.Start("dotnet", ["run", Path.Combine(here, "foundry", "foundry.cs"), "--", .. wanted]); pour.WaitForExit(); if (pour.ExitCode != 0) throw new InvalidOperationException("The foundry failed."); }
var whole = new JsonObject(); var ran = new HashSet<string>();
foreach (string file in Directory.GetFiles(Path.Combine(here, "recipes"), "*.json").Order(StringComparer.Ordinal))
    foreach (var (section, value) in JsonNode.Parse(File.ReadAllText(file))!.AsObject().ToArray())
    {
        if (section == "packs") continue; if (section == "make") { foreach (var (made, tool) in value!.AsObject()) Make(made, (string)tool!); continue; }
        if (value is not JsonObject entries) throw new InvalidDataException($"{Path.GetFileName(file)}: '{section}' must be an object.");
        var target = whole[section] as JsonObject; if (target == null) whole[section] = target = [];
        foreach (var (name, entry) in entries)
            if (!target.TryAdd(name, entry?.DeepClone())) throw new InvalidDataException($"{Path.GetFileName(file)}: '{section}.{name}' is already taken.");
    }
foreach (string name in shared.Except(wanted)) whole["scenes"]!.AsObject().Remove("matter_" + name);
// Pictures lie beside the models instead of inside them, or all models together may only be 128 MB.
whole["textures"] ??= new JsonObject { ["formats"] = new JsonArray("bc"), ["anisotropy"] = 8 };
whole["license"] = "Original models and surface functions by the Mantis authors, MIT. Recordings are CC0 and fonts are OFL, see ASSETS.md";
Calm(whole["surfaces"]!.AsObject());
File.WriteAllText(Path.Combine(here, "prepare.json"), whole.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");


// The look of the game: every surface is told in large calm shapes. Art/look/calm.glsl stands before each of them, and Art/look/after.glsl has the last word.
// How the brush goes over a surface: on the metres of the thing itself where it moves, else on the world.
// The arms and the sword keep two of the three axes they were sculpted in as the UV and the third as the alpha of their colour. Strokes run along the limb and along the blade.
static string Along(string source) => System.Text.RegularExpressions.Regex.IsMatch(source, "blade/(arm|katana)|yokai/(drowned|silkhand)") ? "#define STROKE_ON(uv, a) vec2(uv.y + a, uv.x + .7 * a)\n" : "";
static string Brush(string source, string text)
{
    bool Is(string words) => System.Text.RegularExpressions.Regex.IsMatch(source, words);
    // People: strokes on the cloth stay on it and are broad, those of a face are fine, and an eye is painted already. A stroke grows with the distance and a fold does not, so from afar cloth carries its colour less far.
    if (System.Text.RegularExpressions.Regex.Match(source, "^folk/(face|cloth|eyes|helm)") is { Success: true } person) return "#define STROKE_FLAT " + (person.Groups[1].Value switch { "face" => "vec2(.320, .367).yx\n#define HAND vec4(1., 3., .40, .10)\n#define HOLD .12", "cloth" => "vec2(1.)\n#define HAND vec4(1.25, 4., .75, .17)\n#define HOLD (.18 / max(1., .8 * distance(i.position, cameraPosition())))", "eyes" => "vec2(1.)\n#define HAND vec4(.5, 4., .25, .05)\n#define HOLD 0.", _ => "vec2(1.)\n#define HAND vec4(1., 4., .7, .18)\n#define HOLD .35" }) + "\n";
    string flat = Is("folk/face") ? "vec2(.320, .367).yx" : Is("^(folk|great|hounds|yokai|coast|homes/(dye|passer))") ? "vec2(1.)" : "";
    string hand = Is("hounds/macaque") ? "vec4(.40, 3., .34, .08)" : Is("hounds/skin") ? "vec4(1.5, 2.6, .55, .13)" : Is("face") ? "vec4(.62, 3., .34, .10)" : Is("folk/hand|arm") ? "vec4(.7, 3., .5, .16)" : Is("eyes|hair|fur|feather|leaf|katana|papereye|flame|water|stream|foam|ice") ? "vec4(.5, 4., .25, .05)" : Is("folk") ? "vec4(1., 4., .7, .18)" : Is("ground|snow|far") ? "vec4(1.7, 3.4, .5, .10)" : "vec4(1.15, 4.5, .62, .18)";
    // A surface may say it itself, so that not everybody has to change these two lines: "//= HAND vec4(.8, 5., .7, .12) HOLD .35", and behind it one more word for look/after.glsl, such as STROKE_REST.
    var own = System.Text.RegularExpressions.Regex.Match(text, "^//= HAND (vec4\\([^)]*\\)) HOLD (\\S+)(?: (\\w+)(?: (\\S+))?)?", System.Text.RegularExpressions.RegexOptions.Multiline); if (own.Success) return (flat != "" ? "#define STROKE_FLAT " + flat + "\n" : "") + "#define HAND " + own.Groups[1].Value + "\n#define HOLD " + own.Groups[2].Value + "\n" + (own.Groups[3].Success ? "#define " + own.Groups[3].Value + " " + (own.Groups[4].Success ? own.Groups[4].Value : "1") + "\n" : "");
    return (Is("hair|fur|feather|leaf") ? "#define STROKE_SMALL 1\n" : "") + (flat != "" ? "#define STROKE_FLAT " + flat + "\n" : "") + "#define HAND " + hand + "\n#define HOLD " + (Is("folk/cloth|arm|dye|robe") ? ".12" : Is("lord|folk/hand") ? ".35" : Is("face") ? ".6" : ".9") + "\n";
}
// Paper is what one reads and what shadows fall on, see PAPER in look/after.glsl. One look of the foundry in many says itself whether it is paper.
static string Paper(string source) => source.Contains("blade/paper") ? "#define PAPER 1.\n" : source.Contains("foundry/matter") ? "#ifdef MATERIAL_TABLE\n#ifdef MATERIAL_SHEET\n#define ROOM 512.\n#else\n#define ROOM 64.\n#endif\nfloat paperAt(vec2 uv) { vec2 id = floor(uv / ROOM + .5); return step(.8, texelFetch(looks, ivec2(int(id.x + 16. + (id.y + 16.) * 32. + .5), 1), 0).x); }\n#define PAPER paperAt(i.uv)\n// How many metres a tile has if the look is wood, the cells 16 to 20 of Homes/Sheet.cs, else 0.\nvec2 woodAt(vec2 uv) { vec2 id = floor(uv / ROOM + .5); int look = int(id.x + 16. + (id.y + 16.) * 32. + .5); float cell = texelFetch(looks, ivec2(look, 3), 0).x * 255.; return cell > 15.5 && cell < 20.5 ? texelFetch(looks, ivec2(look, 4), 0).xy * 4. : vec2(0.); }\n#define STROKE_WOOD woodAt\n#elif !defined(MATERIAL_ROUND)\n#define PAPER step(1.5, upon.x)\n#endif\n" : "";
void Calm(JsonObject surfaces)
{
    string before = Path.Combine(here, "look", "calm.glsl"), after = Path.Combine(here, "look", "after.glsl"); if (!File.Exists(before)) return; string first = File.ReadAllText(before), last = File.ReadAllText(after);
    foreach (var (name, entry) in surfaces.ToArray())
    {
        var one = entry as JsonObject; string source = one != null ? (string)one["source"]! : (string)entry!; if (one?["lighting"] != null) continue;
        string to = Path.Combine("look", "made", source.Replace('/', '_').Replace(".generated", "")), text = File.ReadAllText(Path.Combine(here, source));
        if (!System.Text.RegularExpressions.Regex.IsMatch(text, "void surface\\(inout Surface s, SurfaceInput i\\)")) continue;
        text = first + System.Text.RegularExpressions.Regex.Replace(System.Text.RegularExpressions.Regex.Replace(text, "\\bnoise2\\(", "soften("), "void surface\\(", "void detailed(") + "\n" + Along(source) + Paper(source) + Brush(source, text) + last;
        // Pictures of ground, bark, stone and snow are read from far away, so that only their broad colours stay.
        if (System.Text.RegularExpressions.Regex.IsMatch(source, "ground|bark|stone|root|snow")) text = System.Text.RegularExpressions.Regex.Replace(text, @"\btexture\((\w+), ", "softly($1, ");
        Directory.CreateDirectory(Path.Combine(here, "look", "made")); string file = Path.Combine(here, to); if (!File.Exists(file) || File.ReadAllText(file) != text) File.WriteAllText(file, text);
        if (one != null) one["source"] = to.Replace('\\', '/'); else surfaces[name] = to.Replace('\\', '/');
    }
}

void Make(string made, string tool)
{
    string file = Path.Combine(here, made), stamp = file + ".stamp", now = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData([.. Sources(Path.Combine(here, tool)).SelectMany(File.ReadAllBytes)])); if (File.Exists(file) && File.Exists(stamp) && File.ReadAllText(stamp) == now) return;
    // What a tool made once is kept in MANTIS_FOUNDRY_CACHE, so that a fresh clone does not make it again.
    string? store = Environment.GetEnvironmentVariable("MANTIS_FOUNDRY_CACHE") is { Length: > 0 } dir ? Path.Combine(dir, made.StartsWith("../Assets/", StringComparison.Ordinal) ? "made2" : "made", $"{tool.Replace('/', '-')}-{now[..16]}") : null, folder = Path.Combine(here, Path.GetDirectoryName(tool)!), beside = Path.GetFullPath(Path.Combine(here, "..", "Assets"));
    // A tool may also write straight into Assets/NAME. In the store that lies under "assets~", and in a folder of its own, because older versions of this file look into "made" and do not know it.
    string? apart = made.StartsWith("../Assets/", StringComparison.Ordinal) ? Path.GetFullPath(Path.GetDirectoryName(file)!) : null;
    if (store != null && Directory.Exists(store) && !ran.Contains(tool))
    {
        ran.Add(tool); foreach (string kept in Directory.GetFiles(store, "*", SearchOption.AllDirectories)) { string rest = Path.GetRelativePath(store, kept), to = rest.StartsWith("assets~", StringComparison.Ordinal) ? Path.Combine(beside, rest[8..]) : Path.Combine(folder, rest); Directory.CreateDirectory(Path.GetDirectoryName(to)!); File.Copy(kept, to, true); }
    }
    // What is kept may be from another version that keeps it in another way. Then it is made here after all.
    if (!File.Exists(file)) ran.Remove(tool);
    if (ran.Add(tool))
    {
        var start = DateTime.UtcNow.AddSeconds(-1); using var run = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("dotnet", ["run", "-c", "Release", "--file", Path.Combine(here, tool)]))!; run.WaitForExit(); if (run.ExitCode != 0) throw new InvalidDataException($"{tool} failed.");
        if (store != null)
        {
            // Copied under another name first, because others may look at the same moment.
            string half = store + "." + Environment.ProcessId; foreach (string file2 in Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Concat(apart != null && Directory.Exists(apart) ? Directory.GetFiles(apart) : []).Where(f => File.GetLastWriteTimeUtc(f) >= start && !f.EndsWith(".stamp") && !f.EndsWith(".generated.glsl"))) { string to = Path.Combine(half, apart != null && Path.GetFullPath(file2).StartsWith(apart, StringComparison.Ordinal) ? Path.Combine("assets~", Path.GetRelativePath(beside, file2)) : Path.GetRelativePath(folder, file2)); Directory.CreateDirectory(Path.GetDirectoryName(to)!); File.Copy(file2, to, true); }
            if (Directory.Exists(half) && !Directory.Exists(store)) try { Directory.Move(half, store); } catch (IOException) { Directory.Delete(half, true); }
        }
    }
    if (!File.Exists(file)) throw new InvalidDataException($"{tool} did not make {made}."); File.WriteAllText(stamp, now);
}

// A tool and the files that it includes. One that works on what another has made says so with "// After: other.cs", and is run again when that one changes.
static IEnumerable<string> Sources(string tool) => File.ReadLines(tool).Where(l => l.StartsWith("#:include ", StringComparison.Ordinal)).Select(l => Path.Combine(Path.GetDirectoryName(tool)!, l[10..].Trim())).Prepend(tool).Concat(File.ReadLines(tool).Where(l => l.StartsWith("// After: ", StringComparison.Ordinal)).SelectMany(l => Sources(Path.Combine(Path.GetDirectoryName(tool)!, l[10..].Trim()))));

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
    // The faces lie beside the manifest, see Art/folk/pack.cs.
    if (Directory.Exists(Path.Combine(assets, "Folk"))) foreach (string file in Directory.GetFiles(Path.Combine(assets, "Folk")).Select(f => Path.GetFileName(f)!).Where(f => !f.EndsWith(".stamp", StringComparison.Ordinal))) { string asset = $"folk_{Path.GetFileNameWithoutExtension(file)}_{(file.EndsWith(".hair", StringComparison.Ordinal) ? "hair" : "head")}"; if (begins.Any(b => b.Group == asset)) of["Folk/" + file] = asset; }
    var groups = new JsonObject(of.Where(p => p.Value != null).GroupBy(p => p.Value!, p => p.Key).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => KeyValuePair.Create(g.Key, (JsonNode?)new JsonArray([.. g.Order(StringComparer.Ordinal).Select(p => JsonValue.Create(p))]))));
    string to = Path.Combine(assets, "packs.json"); if (groups.Count > 0) File.WriteAllText(to, new JsonObject { ["groups"] = groups }.ToJsonString()); else File.Delete(to);
}
// The pictures of a scene lie beside it and are named inside it.
static IEnumerable<string> Pictures(string assets, string path) => !path.EndsWith(".glb") || !File.Exists(Path.Combine(assets, path)) ? [] : System.Text.RegularExpressions.Regex.Matches(System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(Path.Combine(assets, path))), "[0-9a-f]{64}\\.mtex").Select(m => Path.Combine(Path.GetDirectoryName(path)!, m.Value).Replace('\\', '/')).Distinct();
static IEnumerable<string> Texts(JsonNode? node) => node switch { JsonObject o => o.SelectMany(p => Texts(p.Value)), JsonArray a => a.SelectMany(Texts), JsonValue v when v.TryGetValue(out string? text) => [text], _ => [] };

static string Here([CallerFilePath] string path = "") => path;
