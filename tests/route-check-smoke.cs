// Record the Glasshouse route on software Vulkan, then break a copy of the sample twice: once so the armillary
// stops casting its shadow when the camera comes close, once so the shadow pass draws it 24 more times without
// changing a pixel. The route check must name the first changed frame and channel for the first, the shadow pass
// and nothing visual for the second, and keep both hardware records beside each comparison.
// Usage: dotnet run tests/route-check-smoke.cs [-- --out DIR]
// Needs the Release CLI and Lavapipe or a GPU. --out keeps the records and comparisons.
// CI export -- --out artifacts/route-check: Record the Glasshouse route, then find an injected missing shadow by frame and an injected expensive pass by stage
#:project Support/Mantis.TestSupport.csproj
#:project ../tools/Support/Mantis.Tools.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;
using Mantis.Tools;

var keep = args.SkipWhile(a => a != "--out").Skip(1).FirstOrDefault();
var root = keep is null ? Directory.CreateTempSubdirectory("mantis-route-").FullName : Path.GetFullPath(keep);
Check.That(keep is null || !Directory.Exists(root) || !Directory.EnumerateFileSystemEntries(root).Any(), $"Choose an empty --out, not {root}");
Directory.CreateDirectory(root);

// Copied samples find the engine through MantisRoot. Every CLI call the route tool starts inherits it.
Environment.SetEnvironmentVariable("MantisRoot", Repo.Root);
Environment.SetEnvironmentVariable("MSBUILDDISABLENODEREUSE", "1");

const string Close = "Vector3.Distance(shot.Eye, Center) < 7.5f ? RenderPass.Color : RenderPass.Both";
const string Line = "_scene.Batches.Add(new(_armillary, orbit));";

return await Check.Run(() =>
{
    try
    {
        var project = Path.Combine(root, "Glasshouse");
        Copy(Path.Combine(Repo.Root, "samples", "Glasshouse"), project);
        var game = Path.Combine(project, "Game.cs");
        var source = File.ReadAllText(game);
        Check.That(source.Contains(Line), "The armillary draw moved. Update the injected regressions.");

        // A short version of tools/routes/glasshouse.json: the approach crosses 7.5 m from the armillary near tick 350.
        var route = Path.Combine(root, "route.json");
        File.WriteAllText(route, new JsonObject
        {
            ["format"] = RouteCheck.RouteFormat, ["name"] = "glasshouse-smoke", ["project"] = "Glasshouse", ["quality"] = "review",
            ["width"] = 320, ["height"] = 180, ["passes"] = new JsonArray("shadows"),
            ["segments"] = new JsonArray(
                new JsonObject { ["name"] = "entrance", ["tick"] = 0, ["until"] = 20, ["stride"] = 20 },
                new JsonObject { ["name"] = "approach", ["tick"] = 330, ["until"] = 375, ["stride"] = 15 },
                new JsonObject { ["name"] = "armillary", ["tick"] = 480, ["until"] = 490, ["stride"] = 10 }),
            ["timing"] = new JsonObject { ["ratio"] = .25, ["minMs"] = 1.0 },
        }.ToJsonString());

        Record("baseline");
        File.WriteAllText(game, source.Replace(Line, $"_scene.Batches.Add(new(_armillary, orbit) {{ Passes = {Close} }});"));
        Record("missing-shadow");
        File.WriteAllText(game, source.Replace(Line, Line + "\n        for (int i = 0; i < 24; i++) _scene.Batches.Add(new(_armillary, orbit) { Passes = RenderPass.Shadow });"));
        Record("expensive-shadow");
        File.WriteAllText(game, source);

        // The missing shadow: nothing changes until the camera is within 7.5 m, then the shadow channel and the frame do.
        var shadow = Compare("missing-shadow", 1);
        var first = shadow["firstFrame"]!;
        Check.Equal("approach", (string)first["segment"]!);
        Check.Equal(345, (int)first["tick"]!);
        var channels = first["channels"]!.AsArray().Select(c => (string)c!).ToArray();
        Check.That(channels.Contains("frame") && channels.Contains("shadows"), shadow["firstFrame"]);
        Check.That(shadow["visual"]!.AsArray().All(v => (string)v!["segment"]! != "entrance"), "The entrance is too far away to change");
        Check.That(shadow["visual"]!.AsArray().Any(v => (string)v!["segment"]! == "armillary"), "The shadow stays missing at the armillary");
        foreach (var file in new[] { "difference", "baseline", "candidate" })
            Check.That(File.Exists(Path.Combine((string)shadow["path"]!, $"visual/01-approach/000345-shadows-{file}.png")), file);
        // Removing a caster makes the shadow pass cheaper, never slower.
        Check.That(shadow["firstPass"] is null || (string)shadow["firstPass"]!["stage"]! != "shadow", shadow["firstPass"]);

        // The expensive pass: identical pixels everywhere, and the shadow pass is the first and largest slowdown.
        var expensive = Compare("expensive-shadow", 1);
        Check.That(expensive["firstFrame"] is null && expensive["visual"]!.AsArray().Count == 0, expensive["firstFrame"]);
        var pass = expensive["firstPass"]!;
        Check.Equal("shadow", (string)pass["stage"]!);
        Check.Equal("entrance", (string)pass["segment"]!);
        Check.That((double)pass["ratio"]! > 1.25, pass);
        Check.That((long)pass["candidateWork"]!["triangles"]! > (long)pass["baselineWork"]!["triangles"]!, pass);

        // The comparison keeps both hardware records and names the software adapter.
        foreach (var report in new[] { shadow, expensive })
        {
            var directory = (string)report["path"]!;
            foreach (var file in new[] { "comparison.json", "summary.md", "baseline-record.json", "candidate-record.json" })
                Check.That(File.Exists(Path.Combine(directory, file)), file);
            var hardware = JsonNode.Parse(File.ReadAllText(Path.Combine(directory, "candidate-record.json")))!["hardware"]!;
            Check.That((string)hardware["source"]! == "software" || Environment.GetEnvironmentVariable("VK_DRIVER_FILES") is null, hardware);
            Check.That(!string.IsNullOrEmpty((string?)hardware["adapter"]) && !string.IsNullOrEmpty((string?)hardware["os"]), hardware);
        }
        Console.WriteLine($"Missing shadow first changed {first["segment"]} tick {first["tick"]} in {string.Join(", ", channels)}.");
        Console.WriteLine($"Expensive pass: {pass["stage"]} in {pass["segment"]}, {pass["baselineMs"]} ms to {pass["candidateMs"]} ms.");
        return Task.CompletedTask;
    }
    finally
    {
        if (keep is null)
            Directory.Delete(root, true);
        else
            Directory.Delete(Path.Combine(root, "Glasshouse"), true);
    }

    void Record(string name)
    {
        using StringWriter output = new(), error = new();
        var code = RouteCheck.Main(["record", Path.Combine(root, "route.json"), "--cli", Repo.Cli, "--revision", name,
            "--out", Path.Combine(root, "records", name), "--note", $"route-check-smoke {name}"], output, error);
        Check.That(code == 0, error.ToString());
    }

    JsonNode Compare(string candidate, int expected)
    {
        using StringWriter output = new(), error = new();
        var code = RouteCheck.Main(["compare", Path.Combine(root, "records", "baseline"), Path.Combine(root, "records", candidate),
            "--out", Path.Combine(root, "comparisons", candidate)], output, error);
        Check.That(code == expected, (code, error.ToString(), output.ToString()));
        return JsonNode.Parse(output.ToString())!;
    }
});

// Copy the sources and assets of a sample, leaving its build output behind.
static void Copy(string from, string to)
{
    foreach (var directory in Directory.EnumerateDirectories(from, "*", SearchOption.AllDirectories))
        if (!Skipped(Path.GetRelativePath(from, directory)))
            Directory.CreateDirectory(Path.Combine(to, Path.GetRelativePath(from, directory)));
    foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
    {
        var relative = Path.GetRelativePath(from, file);
        if (Skipped(relative))
            continue;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(to, relative))!);
        File.Copy(file, Path.Combine(to, relative));
        File.SetLastWriteTimeUtc(Path.Combine(to, relative), File.GetLastWriteTimeUtc(file));
    }

    static bool Skipped(string relative) => relative.Split(Path.DirectorySeparatorChar)[0] is "bin" or "obj" or "artifacts";
}
