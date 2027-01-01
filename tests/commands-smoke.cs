// Exercise command recordings through the public MCP transport, without graphics.
// Usage: dotnet run tests/commands-smoke.cs -- [--visual]
//   --visual  also capture native sequences, profiles and a cinematic frame
// CI input -- --visual: Check archived command replay and native frames
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(() =>
{
    var visual = args.Contains("--visual");
    var project = Path.Combine(Repo.Root, "samples", "Outpost");
    using var server = Mcp.Start(project, unset: ["DISPLAY", "WAYLAND_DISPLAY"]);
    static bool Same(JsonNode? a, JsonNode? b) => JsonNode.DeepEquals(a, b);
    static string[] Names(JsonNode? node) => [.. node!.AsArray().Select(n => (string)n!)];

    server.Initialize("mantis-command-smoke");
    var info = server.Tool("check");
    Check.That((string?)info["format"] == "mantis.game/2" && (int)info["replayTicks"]! == 270, info);
    Check.That(Same(info["hdrExposure"], JsonNode.Parse("""{"2d": null, "3d": null}""")), info["hdrExposure"]);
    // Outpost can run with plain props or baked Sculta finishes. Verify both inventories.
    bool baked = File.Exists(Path.Combine(project, "Assets", "Finishes", "stamp.json"));
    foreach (var (key, expected) in new[] { ("mappedMaterials", baked ? 6 : 0), ("pbr", baked ? 4 : 0) })
    {
        var inventory = info[key]!["3d"]!;
        Check.Equal(expected, (int)inventory["count"]!);
        Check.Equal(expected, inventory["materials"]!.AsArray().Count);
        Check.That(!(bool)inventory["truncated"]!, inventory);
    }
    Check.Equal("shadow,opaque,hud", string.Join(",", info["renderGraph"]!["3d"]!.AsArray().Select(n => (string)n!["stage"]!)));
    var run = server.Tool("run", new() { ["segmented"] = true, ["verify"] = true, ["noBuild"] = true, ["expectComplete"] = true });
    Check.That((bool)run["verified"]! && (int)run["tick"]! == 270 && (bool)run["state"]!["extraction"]!["complete"]!, run);
    var rid = (string)run["runId"]!;
    var folder = Path.Combine(project, "artifacts", "agent", "runs", rid + ".segments");
    Check.That(File.Exists(Path.Combine(folder, "manifest.json")), folder);
    var door = server.Tool("inspect", new() { ["runId"] = rid, ["objectId"] = "door", ["tick"] = 69 });
    Check.That((bool)door["fields"]!["open"]! && Names(door["input"]!["pressed"]).SequenceEqual(["interact"]), door);
    var hop = server.Tool("step", new() { ["runId"] = rid, ["tick"] = 188, ["by"] = 37 });
    Check.Equal("collected,jumped", string.Join(",", hop["events"]!.AsArray().Select(e => (string)e!["event"]!["kind"]!)));
    Check.That(Names(hop["input"]!["pressed"]).SequenceEqual(["jump"]) && Names(hop["input"]!["held"]).Contains("sprint"), hop);
    Check.That(!(bool)hop["state"]!["player"]!["grounded"]!, "grounded after the jump");
    var flat = server.Tool("run", new() { ["noBuild"] = true, ["verify"] = true, ["expectComplete"] = true });
    Check.That((bool)server.Tool("compare", new() { ["before"] = rid, ["after"] = flat["runId"]!.DeepClone() })["equal"]!, "segmented and flat runs differ");

    var artifacts = Path.Combine(project, "artifacts");
    var scratch = Path.Combine(artifacts, "commands-" + Guid.NewGuid().ToString("N")[..8]);
    Directory.CreateDirectory(scratch);
    try
    {
        var replay = Path.Combine(scratch, "commands.json");
        File.WriteAllText(replay, """[{"tick": 1, "input": {"lookX": -0.675, "lookY": -0.18, "absoluteLook": true, "pressed": ["fire", "interact"]}}]""");
        var alternate = server.Tool("run", new()
        {
            ["segmented"] = true, ["verify"] = true, ["until"] = 1300, ["noBuild"] = true,
            ["replay"] = Path.GetRelativePath(project, replay).Replace('\\', '/'), ["expect"] = "ice.removed=1",
        });
        door = server.Tool("inspect", new() { ["runId"] = alternate["runId"]!.DeepClone(), ["objectId"] = "door", ["tick"] = 1299 });
        Check.That((int)door["lastRejection"]!["tick"]! == 1 && (string?)door["lastRejection"]!["event"]!["reason"] == "too-far", door);
        var change = server.Tool("compare", new() { ["before"] = rid, ["after"] = alternate["runId"]!.DeepClone() })["difference"]!;
        Check.That((int)change["tick"]! == 1 && (string?)change["field"] == "input", change);
    }
    finally
    {
        Directory.Delete(scratch, recursive: true);
    }

    if (visual)
    {
        var frames = server.Tool("sequence", new()
        {
            ["runId"] = rid, ["tick"] = 224, ["until"] = 226, ["stride"] = 1, ["width"] = 480, ["height"] = 270, ["quality"] = "standard",
        });
        Check.That(Same(frames["quality"], JsonNode.Parse("""{"preset": "standard", "shadowSize": 2048, "samples": 1}"""))
            && (int)frames["litFrames"]! == 3, frames);
        var pngs = Directory.GetFiles((string)frames["path"]!, "*.png").Order(StringComparer.Ordinal).ToArray();
        Check.That(pngs.Length == 3 && pngs.All(p => new FileInfo(p).Length > 1000), frames);
        Check.That(!File.ReadAllBytes(pngs[0]).AsSpan().SequenceEqual(File.ReadAllBytes(pngs[^1])), "the sequence does not move");
        var profile = server.Tool("profile", new()
        {
            ["runId"] = rid, ["tick"] = 66, ["frames"] = 3, ["width"] = 480, ["height"] = 270, ["quality"] = "review",
        });
        Check.That(Same(profile["quality"], JsonNode.Parse("""{"preset": "review", "shadowSize": 1024, "samples": 1}""")), profile);
        Check.That((int)profile["tick"]! == 69 && (bool)profile["state"]!["door"]!["open"]!, profile);
        var m = profile["measurements"]!;
        Check.That((int)m["worstTick"]! is >= 67 and <= 69, m);
        Check.That((long)m["totalLocalLightBytes"]! >= 0, m);
        Check.That(m["gpuStageSamples"]!.AsObject().All(pair => (double)pair.Value! is >= 0 and <= 3), m);
        Check.That(profile["rendererModules"]?["native"]?.ToString() == profile["rendererBuild"]?.ToString()
            && profile["rendererModules"]?["graphics"] != null && profile["rendererModules"]?["gpu"] != null, profile);
        Check.That(profile.AsObject().ContainsKey("sourceRevision") && (profile["sourceRevision"] is null ||
            (string)profile["sourceRevision"]! is { Length: 40 or 64 } revision && revision.All(char.IsAsciiHexDigit)), profile);
        double D(JsonNode node, string key) => (double)node[key]!;
        string[] costs = ["simulationMs", "sceneMs", "submissionMs", "waitMs", "uploadMs"];
        // Timestamp queries calibrate over half a second of frames, so a short profile may have no GPU times yet.
        string? gpuStatus = (string?)m["gpuStatus"];
        Check.That((int)m["frames"]! == 3 && (int)m["litFrames"]! == 3
            && gpuStatus is "unsupported" or "calibrating" or "timestamps", m);
        bool timed = gpuStatus == "timestamps";
        Check.That(string.IsNullOrEmpty((string?)m["gpuReason"]) == timed, m);
        Check.That(0 <= D(m, "medianMs") && D(m, "medianMs") <= D(m, "p95Ms") && D(m, "p95Ms") <= D(m, "worstMs"), m);
        Check.That(m.AsObject().ContainsKey("peakWorkingSetBytes") && (m["peakWorkingSetBytes"] is null
            ? !string.IsNullOrWhiteSpace((string?)m["peakWorkingSetReason"])
            : D(m, "peakWorkingSetBytes") > 0 && m["peakWorkingSetReason"] is null), m);
        Check.That(costs.All(k => D(m, k) >= 0), m);
        Check.That(D(m, "simulationMs") + D(m, "sceneMs") + D(m, "submissionMs") + D(m, "waitMs") <= D(m, "worstMs") + 1e-5, m);
        foreach (var name in new[] { "shadow", "color", "overlay" })
        {
            var timing = m["passes"]![name]!;
            Check.That((int)timing["frames"]! == 3 && (timing["gpuMs"] is null || timed && D(timing, "gpuMs") >= 0) && 0 <= D(timing, "cpuMs")
                && D(timing, "cpuMs") <= D(m, "submissionMs"), (name, timing));
        }
        var frame = m["lastFrame"]!;
        var total = m["totalTransfers"]!;
        foreach (var transfers in new[] { total, frame["transfers"]! })
        {
            // Native staging is mapped. Only uniform uploads use queue.writeBuffer.
            Check.Equal((long)transfers["uniformBytes"]!, (long)transfers["queueWriteBytes"]!);
            Check.Equal((long)transfers["uniformWrites"]!, (long)transfers["queueWrites"]!);
            Check.That((long)transfers["uniformBytes"]! > 0 && (long)transfers["stagingBytes"]! >= (long)transfers["uploadCopyBytes"]!, transfers);
            foreach (var (key, value) in transfers.AsObject())
                Check.That((long)value! >= 0 && (long)value! <= (long)total[key]!, transfers);
        }
        Check.That((int)frame["tick"]! == (int)profile["tick"]! && (string?)frame["view"] == "3d"
            && frame["viewProjection"]!.AsArray().Count == 16, frame);
        Check.That(Names(frame["stages"]).SequenceEqual(["shadow", "opaque", "hud"]) && Same(frame["stages"], profile["stages"]), frame);
        Check.That((int)frame["width"]! == 480 && (int)frame["height"]! == 270, frame);
        Check.That((int)frame["textures"]!["targetCount"]! == 3 && (int)profile["targetCount"]! == 3, frame);
        Check.Equal(4L * (1024 * 1024 + 2 * 480 * 270), (long)frame["textures"]!["targetBytes"]!);
        Check.That((long)frame["textures"]!["atlasBytes"]! > 0 && (long)frame["geometryBytes"]! > 0, frame);
        Check.That((int)frame["localShadowFaces"]! == 0 && (int)profile["localShadowFaces"]! == 0, frame);
        Check.That((string?)frame["hdrStatus"] == "off" && frame["hdrReason"] is null && (string?)frame["worldFormat"] == "rgba8", frame);
        Check.That((string?)frame["gpuStatus"] == gpuStatus && 0 <= D(frame, "uploadedBytes")
            && D(frame, "uploadedBytes") <= D(m, "totalUploadBytes"), frame);
        Check.That(costs.All(k => D(frame, k) >= 0), frame);
        var passes = frame["passes"]!.AsObject();
        Check.That(passes["transparent"] is null && passes["postProcess"] is null, passes);
        var active = passes.Select(p => p.Value).Where(v => v is JsonObject { Count: > 0 }).Select(v => v!).ToArray();
        Check.That(active.Sum(p => (long)p["triangles"]!) == (long)frame["triangles"]! && (long)frame["triangles"]! > 0, frame);
        Check.That(active.Sum(p => (long)p["drawCalls"]!) == (long)frame["drawCalls"]! && (long)frame["drawCalls"]! == (long)m["drawCalls"]!
            && (long)m["drawCalls"]! > 0, frame);
        Check.That(active.All(p => 0 <= D(p, "cpuMs") && D(p, "cpuMs") <= D(frame, "submissionMs") && (p["gpuMs"] is null || D(p, "gpuMs") >= 0)), frame);
        var single = server.Tool("profile", new()
        {
            ["runId"] = rid, ["tick"] = 68, ["frames"] = 1, ["width"] = 480, ["height"] = 270, ["quality"] = "review",
        });
        Check.That((int)single["measurements"]!["frames"]! == 1 && (int)single["tick"]! == 69, single);
        var exact = single["measurements"]!["lastFrame"]!;
        Check.That(Same(exact["viewProjection"], frame["viewProjection"]) && Same(exact["triangles"], frame["triangles"]), exact);
        Check.That(D(exact, "submissionMs") == D(single["measurements"]!, "submissionMs"), exact);
        var capture = server.Tool("capture", new() { ["runId"] = rid, ["tick"] = 69, ["quality"] = "cinematic" });
        var quality = capture["quality"]!;
        Check.That((string?)quality["preset"] == "cinematic" && (int)quality["shadowSize"]! == 2048
            && (int)quality["samples"]! is 1 or 2 or 4, quality);
        Check.That(Same(capture["state"], profile["state"]) && (string?)capture["runId"] == rid && (string?)profile["runId"] == rid, capture);
        var sidecar = JsonNode.Parse(File.ReadAllText((string)capture["path"]! + ".json"))!;
        Check.That(Same(sidecar["quality"], quality), sidecar);
        Console.WriteLine("Verified native review, standard and cinematic quality, pass times and replay identity.");
    }
    Console.WriteLine("Verified Outpost movement, interaction, voxel edits and archived MCP traces.");
    server.Close();
    return Task.CompletedTask;
});
