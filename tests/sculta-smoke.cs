// Exercise Sculta-Pipe through the CLI, project MCP server and CPU-only game host.
// Usage: dotnet run tests/sculta-smoke.cs
//
// Run `bun install --cwd tools/sculta` first, or set MANTIS_SCULTA to a sculta.mjs.
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Buffers.Binary;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const string Clock = """
    dial = cyl(0.45,0.04) | group("Clock/Works", pivot="base") | mat("Bronze", metallic=0.8, roughness=0.45)
    hand = box(0.04,0.4,0.02, at=(0,0.17,0.04)) | group("Clock/Works") | mat("Gold", metallic=0.95)
    ball = icosphere(0.08, subdiv=2) | move(0,0,0.12) | group("Clock/Works") | mat("Ivory", color=(0.9,0.8,0.7))

    """;

var work = Directory.CreateTempSubdirectory("mantis-sculta-smoke-").FullName;
try
{
    return await Check.Run(() =>
    {
        Exercise(Paths.Real(work));
        return Task.CompletedTask;
    });
}
finally
{
    Directory.Delete(work, true);
}

static void Exercise(string work)
{
    var bench = new Workbench(work);
    bench.UseCli(null);
    var sculta = Environment.GetEnvironmentVariable("MANTIS_SCULTA");
    if (string.IsNullOrEmpty(sculta))
        bench.Environment["MANTIS_SCULTA"] = Path.Combine(Repo.Root, "tools", "sculta", "node_modules", "sculta-3d", "bin", "sculta.mjs");
    string[] offline = ["MANTIS_SCULTA"];
    var project = Path.Combine(work, "Clock Study");
    string art = Path.Combine(project, "Art"), assets = Path.Combine(project, "Assets");
    JsonNode Cli(int code, string[]? without, params object[] rest) => bench.Json(project, rest, code, without: without);
    JsonNode Mcp(string name = "prepare", JsonObject? arguments = null, bool error = false) => bench.Mcp(project, "sculta-smoke", name, arguments, error);
    JsonObject CheckOnly() => new() { ["check"] = true };
    Dictionary<string, (long, string?)> Snapshot() => Workbench.Snapshot(assets);
    string[] Names(JsonNode? list) => list!.AsArray().Select(n => (string)n!).ToArray();

    JsonObject Inspect()
    {
        var manifest = JsonNode.Parse(File.ReadAllBytes(Path.Combine(assets, "manifest.json")))!;
        JsonNode scenes = manifest["scenes"]!, meshes = manifest["meshes"]!;
        Check.That((string?)scenes["bell"] == (string?)scenes["copy"], manifest);
        Check.That((string?)scenes["clock"] == (string?)meshes["raw"] && ((string)scenes["clock"]!).EndsWith(".glb"), manifest);
        Check.That((string?)meshes["detail"] == (string?)meshes["second"] && ((string)meshes["detail"]!).EndsWith(".mlod"), manifest);
        var data = File.ReadAllBytes(Path.Combine(assets, (string)scenes["clock"]!));
        var doc = JsonNode.Parse(data.AsSpan(20, BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(12))))!;
        var nodes = doc["nodes"]!.AsArray();
        var children = nodes.ToDictionary(n => (string)n!["name"]!,
            n => (n!["children"]?.AsArray().Select(i => (string)nodes[(int)i!]!["name"]!) ?? []).ToHashSet());
        Check.That(children["Clock"].SetEquals(["Works"]) && children["Works"].SetEquals(["dial", "hand", "ball"]), doc["nodes"]);
        var pbr = doc["materials"]!.AsArray().First(m => (string?)m!["name"] == "Bronze")!["pbrMetallicRoughness"]!;
        Check.Close(.8, (double)pbr["metallicFactor"]!, 1e-5);
        Check.Close(.45, (double)pbr["roughnessFactor"]!, 1e-5);
        return new JsonObject { ["scenes"] = scenes.DeepClone(), ["meshes"] = meshes.DeepClone() };
    }

    bench.Execute([.. bench.Mantis, "new", project]);
    Directory.CreateDirectory(art);
    var clock = Path.Combine(art, "clock.sculta");
    File.WriteAllText(clock, Clock);
    foreach (var name in new[] { "bell", "copy" })
        File.WriteAllText(Path.Combine(art, name + ".sculta"), "bell = cone(0.5, 0.2, 0.4)\n");
    JsonObject Detail() => new() { ["source"] = "clock.sculta", ["lod"] = new JsonArray(.5), ["collision"] = true };
    JsonObject Compact() => new() { ["source"] = "clock.sculta" };
    var recipe = new JsonObject
    {
        ["scenes"] = new JsonObject { ["bell"] = "bell.sculta", ["clock"] = "clock.sculta", ["copy"] = "copy.sculta" },
        ["meshes"] = new JsonObject { ["detail"] = Detail(), ["second"] = Detail(), ["raw"] = "clock.sculta" },
        ["targets"] = new JsonObject { ["web"] = new JsonObject { ["meshes"] = new JsonObject { ["detail"] = Compact(), ["second"] = Compact() } } },
        ["license"] = "Original fixture",
    };
    File.WriteAllText(Path.Combine(art, "prepare.json"), recipe.ToJsonString());
    var initial = Snapshot();
    Check.That(((string)Cli(2, offline, "prepare")!).Contains("MANTIS_SCULTA"));
    var stale = Cli(1, null, "prepare", "--check");
    Check.That((string?)stale["status"] == "stale" && Workbench.Same(Snapshot(), initial), stale);
    var first = Mcp();
    Check.That((string?)first["fingerprint"] == (string?)stale["fingerprint"] && (string?)first["scultaVersion"] == "0.4.7", first);
    Check.That(Names(first["scultaCompiled"]).SequenceEqual(["bell.sculta", "clock.sculta"]) && Names(first["meshesBaked"]).SequenceEqual(["detail"]), first);
    var original = Inspect();
    var current = Cli(0, offline, "prepare", "--check");
    Check.That((bool)current["cached"]! && current["scultaCompiled"]!.AsArray().Count == 0 && JsonNode.DeepEquals(current, Mcp(arguments: CheckOnly())), current);
    var checkedGame = Mcp("check");
    Check.That(JsonNode.DeepEquals(checkedGame, Cli(0, offline, "check", "--no-build")));
    var info = checkedGame["assets"]!.AsArray().ToDictionary(a => (string)a!["Id"]!, a => a!);
    Check.That(Names(info["clock"]["NodeNames"]).ToHashSet().SetEquals(["Clock", "Works", "dial", "hand", "ball"]), info["clock"]);
    Check.That(Names(info["clock"]["MaterialNames"]).ToHashSet().SetEquals(["Bronze", "Gold", "Ivory"]), info["clock"]);
    var levels = info["detail"]["Levels"]!.AsArray();
    Check.That(levels.Count == 2, info["detail"]);
    int full = (int)levels[0]!["Triangles"]!, reduced = (int)levels[1]!["Triangles"]!;
    Check.That(reduced < full && full == (int)info["raw"]["Triangles"]! && full == (int)info["detail"]["CollisionTriangles"]!, info["detail"]);

    // One model changes. The dry run and a failed rebuild without the tool preserve the working pair.
    var good = Snapshot();
    File.WriteAllText(clock, Clock.Replace("0.45,0.04", "0.55,0.04"));
    Check.That(((string)Cli(2, offline, "prepare")!).Contains("MANTIS_SCULTA"));
    var dry = JsonNode.Parse((string)Mcp(arguments: CheckOnly(), error: true)!)!;
    Check.That((string?)dry["status"] == "stale" && Names(dry["changed"]).SequenceEqual(["clock.sculta"]) && Workbench.Same(Snapshot(), good), dry);
    var applied = Cli(0, null, "prepare");
    Check.That((string?)applied["fingerprint"] == (string?)dry["fingerprint"] && Names(applied["scultaCompiled"]).SequenceEqual(["clock.sculta"]), applied);
    var edited = Inspect();
    Check.That((string?)edited["scenes"]!["clock"] != (string?)original["scenes"]!["clock"]
        && (string?)edited["meshes"]!["detail"] != (string?)original["meshes"]!["detail"], edited);
    Check.That((string?)edited["scenes"]!["bell"] == (string?)original["scenes"]!["bell"]
        && Names(applied["outputs"]!["reused"]).Contains((string)edited["scenes"]!["bell"]!), applied);

    good = Snapshot();
    File.WriteAllText(clock, "dial = cyl(");
    Check.That(((string)Mcp(error: true)!).Contains("line 1") && Workbench.Same(Snapshot(), good));
    File.WriteAllText(clock, "dial = load(\"bell.glb\")");
    Check.That(((string)Cli(2, null, "prepare")!).Contains("self-contained") && Workbench.Same(Snapshot(), good));
    File.WriteAllText(clock, Clock);
    Check.That((string?)Mcp()["fingerprint"] == (string?)first["fingerprint"] && JsonNode.DeepEquals(Inspect(), original));

    // A mesh-only settings change can reuse the verified scene GLB without Sculta.
    var web = Cli(0, offline, "prepare", "--target", "web");
    Check.That(web["scultaCompiled"]!.AsArray().Count == 0 && Names(web["meshesBaked"]).SequenceEqual(["detail"]), web);
    var targets = Inspect();
    Check.That(JsonNode.DeepEquals(targets["scenes"], original["scenes"])
        && (string?)targets["meshes"]!["detail"] != (string?)original["meshes"]!["detail"], targets);
    Console.WriteLine("Verified Sculta scenes, mesh detail, cache reuse, target overrides and publication safety on CLI and MCP.");
}
