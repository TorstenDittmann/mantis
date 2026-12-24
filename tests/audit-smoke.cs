// Verify the measured cost and visual effect of a single geometry edit in a new project.
// Usage: dotnet run tests/audit-smoke.cs -- [--native] [--web] [--out DIRECTORY]
//   --native  also compare SDL profiles and pixels
//   --web     also compare browser exports in Chromium
//   --out     retain audit reports, profiles and PNGs
// CI scenes -- --native --web: Compare image quality and resource cost after simplifying a flagged draw
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const string Title = "Signal Box";
const int Tick = 60;
object[] size = ["--width", 640, "--height", 360];
string[] stages = ["shadow", "opaque"];
var indented = new JsonSerializerOptions { WriteIndented = true };

return await Check.Run(async () =>
{
    bool native = false, web = false;
    string? output = null;
    for (var i = 0; i < args.Length; i++)
        switch (args[i])
        {
            case "--native": native = true; break;
            case "--web": web = true; break;
            case "--out" when i + 1 < args.Length: output = Path.GetFullPath(args[++i]); break;
            default: throw new CheckFailed("usage: audit-smoke.cs [--native] [--web] [--out DIRECTORY]");
        }
    if (output is not null)
        Directory.CreateDirectory(output);
    using var scratch = new RenderProbe.Scratch("mantis-audit-");
    var work = scratch.Path;
    var project = GameProject.Create(Path.Combine(work, Title));

    async Task<(JsonNode Info, JsonArray Frames, JsonNode Report, Dictionary<string, JsonObject> Hosts)> Variant(string label, bool dense)
    {
        var source = File.ReadAllText(Path.Combine(Repo.Tests, "audit-game.cs"));
        Check.Equal(1, source.Split("Divisions = 128").Length - 1);
        File.WriteAllText(Path.Combine(project.Folder, "Game.cs"), dense ? source : source.Replace("Divisions = 128", "Divisions = 1"));
        var info = project.Json("check");
        var run = project.Json("run", "--no-build", "--trace", "--verify", "--expect-complete");
        Check.That((bool)run["verified"]! && (int)run["tick"]! == 120 && (bool)run["completed"]! && run["frames"]!.AsArray().Count == 121,
            run["tick"]);
        var frames = run["frames"]!.AsArray();
        Check.That((string?)frames[Tick]!["events"]![0]!["kind"] == "tuned" && (int)frames[Tick]!["state"]!["receiver"]!["channel"]! == 60,
            frames[Tick]);
        var report = AuditFrame(project.Json("audit", ["--no-build", "--tick", Tick, "--view", "3d", .. size]), dense);
        if (output is not null)
            File.WriteAllText(Path.Combine(output, $"audit-{label}.json"), report.ToJsonString(indented));
        var hosts = new Dictionary<string, JsonObject>();
        if (native)
        {
            var bench = project.Json("benchmark", ["--tick", Tick - 1, "--frames", 1, "--quality", "review", .. size]);
            var shot = project.Json("capture", ["--no-build", "--tick", Tick, "--quality", "review", .. size,
                "--out", Path.Combine(work, $"{label}.png")]);
            Check.That((int)shot["tick"]! == Tick && (int)bench["tick"]! == Tick && JsonNode.DeepEquals(shot["quality"], bench["quality"]), shot);
            Check.That(JsonNode.DeepEquals(shot["state"], bench["state"]) && JsonNode.DeepEquals(shot["state"], frames[Tick]!["state"]), shot["state"]);
            hosts["sdl"] = Capture("sdl", label, Rgb.Load((string)shot["path"]!), bench["measurements"]!["lastFrame"]!, report, output);
        }
        if (web)
        {
            var folder = Path.Combine(work, label);
            project.Json("export", "web", "--out", folder);
            await using var site = await StaticSite.Start(folder);
            var views = await Cinematic.BrowserViews(site.Url, Title, frames, stages, [Tick]);
            hosts["webgl"] = Capture("webgl", label, views[0].Image, views[0].Profile, report, output);
        }
        return (info, frames, report, hosts);
    }

    var (first, before, dense, original) = await Variant("before", true);
    var (second, after, simple, revised) = await Variant("after", false);
    Check.That(!JsonNode.DeepEquals(first["build"], second["build"]) && JsonNode.DeepEquals(before, after), "build or trace");
    foreach (var key in new[] { "pbr", "mappedMaterials", "renderGraph" })
        Check.That(JsonNode.DeepEquals(first[key], second[key]), key);
    Check.Equal(1, (int)first["mappedMaterials"]!["3d"]!["count"]!);
    long Number(JsonNode report, string key) => (long)report[key]!;
    Check.Equal(32766L, Number(dense, "triangles") - Number(simple, "triangles"));
    // Four corners replace 129² vertices. Each has a 48-byte vertex plus UV1, each triangle three uint indices.
    Check.Equal((129L * 129 - 4) * 56 + 32766 * 12, Number(dense, "bytes") - Number(simple, "bytes"));
    foreach (var (host, result) in original)
    {
        var changed = revised[host];
        Check.That((string?)result["rgb"] == (string?)changed["rgb"], (host, result.ToJsonString(), changed.ToJsonString()));
        Check.That(Number(result, "triangles") > Number(changed, "triangles") && Number(result, "geometryBytes") > Number(changed, "geometryBytes"), host);
    }
    var trace = Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(before.ToJsonString())));
    var summary = new JsonObject
    {
        ["tick"] = Tick, ["traceSha256"] = trace,
        ["triangles"] = new JsonArray(Number(dense, "triangles"), Number(simple, "triangles")),
        ["bytes"] = new JsonArray(Number(dense, "bytes"), Number(simple, "bytes")),
        ["before"] = new JsonObject([.. original.Select(h => KeyValuePair.Create(h.Key, (JsonNode?)h.Value))]),
        ["after"] = new JsonObject([.. revised.Select(h => KeyValuePair.Create(h.Key, (JsonNode?)h.Value))]),
    };
    Console.WriteLine(summary.ToJsonString(indented));
});

static JsonNode AuditFrame(JsonNode result, bool dense)
{
    Check.That((string?)result["scenario"] == Title && (string?)result["view"] == "3d" && (int)result["tick"]! == Tick, result["scenario"]);
    var report = result["audit"]!;
    Check.That((int)report["width"]! == 640 && (int)report["height"]! == 360, report["width"]);
    Check.That(new[] { "errors", "warnings", "incomplete", "truncated" }.All(k => !Truthy(report[k])), report);
    Check.That((int)report["batchCount"]! == 9 && (int)report["inspectedDraws"]! == 9, report["batchCount"]);
    var tile = report["draws"]!.AsArray().First(d => (int)d!["draw"]! == 5)!;
    var triangles = dense ? 32768 : 2;
    Check.That((int)tile["fullyVisibleTriangles"]! == triangles && (int)tile["triangles"]! == triangles, tile);
    Check.That(Math.Abs((double)tile["projectedPixels"]! - 160 * 128) < .1, tile["projectedPixels"]);
    Check.That((int)report["subpixelTriangles"]! == (dense ? 32768 : 0) && (int)tile["subpixelTriangles"]! == (dense ? 32768 : 0), tile);
    var candidates = report["candidates"]!.AsArray();
    Check.That(dense ? candidates.Count == 1 && JsonNode.DeepEquals(candidates[0], tile) : candidates.Count == 0, candidates);
    Check.That(Truthy(tile["fix"]) == dense, tile["fix"]);
    Check.Equal((long)tile["triangles"]! + 1028, (long)report["triangles"]!);
    return report;
}


static bool Truthy(JsonNode? node) => node switch
{
    null => false,
    JsonArray array => array.Count > 0,
    JsonObject obj => obj.Count > 0,
    JsonValue value when value.TryGetValue(out bool b) => b,
    JsonValue value when value.TryGetValue(out string? s) => !string.IsNullOrEmpty(s),
    JsonValue value when value.TryGetValue(out double d) => d != 0,
    _ => true,
};

static JsonObject Capture(string host, string label, Rgb image, JsonNode frame, JsonNode report, string? output)
{
    Check.That((int)frame["tick"]! == Tick && (int)frame["width"]! == 640 && (int)frame["height"]! == 360, frame);
    Check.That(frame["stages"]!.AsArray().Select(s => (string)s!).SequenceEqual(["shadow", "opaque"])
        && (int)frame["drawCalls"]! == (int)report["batchCount"]!, frame);
    Check.That((long)frame["triangles"]! == (long)report["triangles"]! && (long)frame["geometryBytes"]! == (long)report["bytes"]!, frame);
    Check.Equal(40 * 32 * 4, (int)frame["textures"]!["materialBytes"]!);
    Check.That(image.Width == 640 && image.Height == 360, (image.Width, image.Height));
    // Sky, snowcap, sun and water. A blank or fallback image cannot pass by matching itself.
    foreach (var ((x, y), expected) in new[] { ((142, 118), (35, 50, 88)), ((190, 154), (255, 230, 192)),
        ((254, 158), (255, 205, 115)), ((142, 242), (57, 150, 162)) })
    {
        var actual = image.Pixel(x, y);
        var error = Math.Max(Math.Abs(actual.R - expected.Item1), Math.Max(Math.Abs(actual.G - expected.Item2), Math.Abs(actual.B - expected.Item3)));
        Check.That(error <= 2, (host, (x, y), expected, actual));
    }
    if (output is not null)
    {
        File.WriteAllBytes(Path.Combine(output, $"{host}-{label}.png"), image.Png());
        File.WriteAllText(Path.Combine(output, $"{host}-{label}.json"), frame.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
    }
    return new JsonObject
    {
        ["rgb"] = Convert.ToHexStringLower(SHA256.HashData(image.Pixels)),
        ["triangles"] = (long)frame["triangles"]!, ["geometryBytes"] = (long)frame["geometryBytes"]!,
    };
}
