#:property PublishAot=false
// dotnet run samples/Madness/Web/split.cs -- SITE OUT [LIST]   Share the site out over folders that a host takes.
// dotnet run samples/Madness/Web/split.cs -- OUT URL...        Say where the stores went, in their order.
// Yeet takes 100 MB at once, and uploads that are large or hold many files can bring its server down, so this stays well below that. OUT/game is the
// site without the files that do not fit, and OUT/store-1, store-2 and so on hold those. Publish the stores first, run
// the second command with their addresses, then publish OUT/game. LIST is the stores.json of an earlier release: files
// have the names of their content, so what those stores hold need not go up again.
using System.Text.Json;
using System.Text.Json.Nodes;

const long Most = 50_000_000; const int Files = 256;
if (args.Length < 2) throw new ArgumentException("Supply a site and an output directory, or the output directory and the addresses of its stores.");
if (args[1].StartsWith("http", StringComparison.Ordinal))
{
    string game = Path.Combine(args[0], "game"), list = Path.Combine(game, "stores.json");
    var all = JsonNode.Parse(File.ReadAllText(list))!.AsObject();
    var stores = all.Where(s => s.Key.StartsWith("store-", StringComparison.Ordinal)).Select(s => s.Value!.DeepClone()).ToArray();
    if (stores.Length != args.Length - 1) throw new ArgumentException($"There are {stores.Length} stores and {args.Length - 1} addresses.");
    var named = new JsonObject();
    foreach (var (home, files) in all) if (!home.StartsWith("store-", StringComparison.Ordinal)) named[home] = files!.DeepClone();
    for (int i = 0; i < stores.Length; i++) named[new Uri(args[i + 1]).GetLeftPart(UriPartial.Path).TrimEnd('/') + "/"] = stores[i];
    File.WriteAllText(list, named.ToJsonString());
    Console.WriteLine($"{game} asks {string.Join(' ', args[1..])}");
    return;
}
string site = Path.GetFullPath(args[0]), output = Path.GetFullPath(args[1]);
if (Directory.Exists(output)) throw new InvalidOperationException("Choose a new output directory.");
string Put(string file, string folder, string name)
{
    string to = Path.Combine(output, folder, name);
    Directory.CreateDirectory(Path.GetDirectoryName(to)!);
    File.Copy(file, to);
    return to;
}
// What the start needs stays with the page. Sharper textures and the groups of later places go first.
string index = Directory.GetFiles(Path.Combine(site, "assets"), "*.json").Single();
var early = JsonNode.Parse(File.ReadAllText(index))!["files"]!.AsArray().Where(f => f!["group"] == null).Select(f => (string)f!["file"]!).ToHashSet();
var assets = Directory.GetFiles(Path.Combine(site, "assets"), "*.bin").Select(f => new FileInfo(f)).ToArray();
long held = 0;
foreach (string file in Directory.GetFiles(site, "*", SearchOption.AllDirectories).Except(assets.Select(a => a.FullName)))
    held += new FileInfo(Put(file, "game", Path.GetRelativePath(site, file))).Length;
var lent = new List<List<string>>();
var earlier = args.Length > 2 ? JsonSerializer.Deserialize<Dictionary<string, List<string>>>(File.ReadAllText(args[2]))! : [];
var present = assets.Select(a => a.Name).ToHashSet();
foreach (var files in earlier.Values) files.RemoveAll(f => !present.Contains(f));
foreach (string empty in earlier.Where(e => e.Value.Count == 0).Select(e => e.Key).ToArray()) earlier.Remove(empty);
var kept = earlier.Values.SelectMany(f => f).ToHashSet();
long full = Most;
foreach (var asset in assets.Where(a => !kept.Contains(a.Name)).OrderBy(a => !early.Contains(a.Name)).ThenBy(a => a.Name, StringComparer.Ordinal))
{
    if (held + asset.Length <= Most) { held += asset.Length; Put(asset.FullName, "game", "assets/" + asset.Name); continue; }
    if (full + asset.Length > Most || lent[^1].Count >= Files) { lent.Add([]); full = 0; }
    full += asset.Length;
    lent[^1].Add(asset.Name);
    Put(asset.FullName, $"store-{lent.Count}", asset.Name);
}
string page = Path.Combine(output, "game", "index.html"), html = File.ReadAllText(page);
const string Mark = "<meta name=\"mantis-assets\"";
if (!html.Contains(Mark)) throw new InvalidDataException("The page names no assets.");
if (lent.Count + earlier.Count > 0) File.WriteAllText(page, html.Replace(Mark, "<meta name=\"mantis-stores\" content=\"stores.json\">\n  " + Mark));
File.WriteAllText(Path.Combine(output, "game", "stores.json"), JsonSerializer.Serialize(earlier.Concat(lent.Select((files, i) => KeyValuePair.Create($"store-{i + 1}", files))).ToDictionary()));
for (int i = 0; i < lent.Count; i++) File.WriteAllText(Path.Combine(output, $"store-{i + 1}", "index.html"), Store);
foreach (string folder in Directory.GetDirectories(output).Order()) { var files = Directory.GetFiles(folder, "*", SearchOption.AllDirectories); Console.WriteLine($"{folder}: {files.Length} files, {files.Sum(f => new FileInfo(f).Length) / 1e6:0.0} MB"); }

internal static partial class Program
{
    // The other half of openStores in assets.js.
    private const string Store = """
        <!doctype html>
        <html lang="en">
        <meta charset="utf-8">
        <meta name="robots" content="noindex">
        <title>Part of At the Mountains of Madness</title>
        <p>This place only keeps files for the game <i>At the Mountains of Madness</i>.</p>
        <script>
        addEventListener('message', async ({ data, ports: [port] }) => {
            if (!port || !/^[0-9a-f]{32}\.bin$/.test(data?.file)) return;
            const stop = new AbortController();
            port.onmessage = () => stop.abort();
            try {
                const response = await fetch('./' + data.file, { cache: data.again ? 'reload' : 'force-cache', signal: stop.signal });
                if (!response.ok) throw new Error(`The server answered ${response.status}.`);
                const bytes = new Uint8Array(data.bytes), reader = response.body.getReader();
                let at = 0;
                for (let part; !(part = await reader.read()).done; port.postMessage({ at })) {
                    if (at + part.value.length > bytes.length) throw new Error('It has the wrong size.');
                    bytes.set(part.value, at);
                    at += part.value.length;
                }
                if (at !== bytes.length) throw new Error('It has the wrong size.');
                port.postMessage({ bytes }, [bytes.buffer]);
            } catch (error) { port.postMessage({ error: error.message }); }
        });
        parent.postMessage('mantis-store', '*');
        </script>
        """;
}
