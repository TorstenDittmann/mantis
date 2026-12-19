// Build a semaphore in Blender and replay it before and after a mesh edit.
// Usage: dotnet run tests/blender-reimport-smoke.cs -- [--native] [--web] [--out DIRECTORY]
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

string[] blender = ["-b", "-t", "2", "--factory-startup", "--disable-autoexec"];
string[] options = ["--python-exit-code", "1", "-P"];
(string Kind, string Name)[] pairs = [("scene", "signal"), ("rig", "paddle")];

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
            default: throw new CheckFailed("usage: blender-reimport-smoke.cs [--native] [--web] [--out DIRECTORY]");
        }
    if (output is not null)
        Directory.CreateDirectory(output);
    using var scratch = new RenderProbe.Scratch("mantis-semaphore-");
    var work = scratch.Path;
    var project = Path.Combine(work, "Semaphore");
    var art = Path.Combine(project, "Art");
    var sources = Path.Combine(work, "Sources");
    var environment = new Dictionary<string, string>
    {
        ["OPENBLAS_NUM_THREADS"] = "1", ["MANTIS_ROOT"] = Repo.Root, ["MSBUILDDISABLENODEREUSE"] = "1",
    };
    File.Copy(Path.Combine(Repo.Root, "global.json"), Path.Combine(work, "global.json"));

    JsonNode Cli(string command, params object[] rest)
    {
        object[] selector = command == "new" ? [] : ["--project", project];
        var (code, stdout, stderr) = Command.Run("dotnet", [Repo.Cli, command, .. rest, .. selector], work, environment);
        Check.That(code == 0, (command, stderr[Math.Max(0, stderr.Length - 2000)..], stdout[..Math.Min(stdout.Length, 2000)]));
        return JsonNode.Parse(stdout)!;
    }

    JsonNode Export(string kind, string name, string suffix = "", string? mode = null, string status = "exported")
    {
        object[] command = [.. blender, Path.Combine(sources, kind + suffix + ".blend"), .. options,
            Path.Combine(Repo.Root, "tools", "mantis_blender.py"), "--", "--kind", kind, "--out", Path.Combine(art, name + ".glb"),
            .. mode is null ? Array.Empty<object>() : [mode]];
        var (code, stdout, stderr) = Command.Run("blender", command, work, environment, timeout: TimeSpan.FromSeconds(180));
        var rows = stdout.Split('\n').Where(l => l.StartsWith("{\"kind\":", StringComparison.Ordinal)).Select(l => JsonNode.Parse(l)!).ToArray();
        Check.That(rows.Length == 1, (stderr[Math.Max(0, stderr.Length - 1000)..], stdout[Math.Max(0, stdout.Length - 1200)..]));
        var result = rows[0];
        Check.That((string?)result["status"] == status && (code != 0) == (status is "blocked" or "stale"), result);
        return result;
    }

    (int[][] Lamp, JsonArray Frames) Run(int width, int height)
    {
        Cli("prepare");
        Check.That((bool)Cli("prepare", "--check")["cached"]!, "prepare is not cached");
        var replay = Cli("run", "--trace", "--verify", "--expect-complete");
        Check.That((bool)replay["verified"]! && (bool)replay["completed"]! && (int)replay["tick"]! == 60, replay["tick"]);
        var states = replay["frames"]!.AsArray().Select(f => f!["state"]!["signal"]!).ToArray();
        Check.Equal(61, states.Length);
        Check.That(states.All(s => (int)s["widthMm"]! == width && (int)s["heightMm"]! == height), (width, height));
        int[][] lamp = [.. states.Select(s => new[] { (int)s["lampX"]!, (int)s["lampY"]! })];
        var sampled = string.Join(" ", lamp.Where((_, i) => i % 30 == 0).Select(l => $"{l[0]},{l[1]}"));
        Check.Equal("1000,0 866,500 500,866", sampled);
        return (lamp, replay["frames"]!.AsArray());
    }

    Cli("new", project);
    File.Delete(Path.Combine(project, "Harbor.cs"));
    File.Copy(Path.Combine(Repo.Tests, "reimport-game.cs"), Path.Combine(project, "Game.cs"), overwrite: true);
    Directory.CreateDirectory(art);
    File.WriteAllText(Path.Combine(art, "prepare.json"),
        """{"scenes": {"signal": "signal.glb"}, "rigs": {"paddle": "paddle.glb"}, "license": "Original Mantis fixture"}""");
    var generate = Command.Run("blender", [.. blender, .. options, Path.Combine(Repo.Tests, "semaphore-blender.py"), "--", sources],
        work, environment, timeout: TimeSpan.FromSeconds(180));
    Check.That(generate.Code == 0, generate.Error);
    foreach (var (kind, name) in pairs)
    {
        var initial = Export(kind, name, mode: "--init");
        var repeat = Export(kind, name, mode: "--check", status: "current");
        Check.That((string?)initial["sha256"] == (string?)repeat["sha256"], (initial, repeat));
    }
    var (before, _) = Run(600, 150);
    var diagnostics = new JsonObject();
    foreach (var (kind, name) in pairs)
    {
        var glb = Path.Combine(art, name + ".glb");
        var sidecar = Path.Combine(art, name + ".refs.json");
        byte[] original = File.ReadAllBytes(glb), baseline = File.ReadAllBytes(sidecar);
        Export(kind, name, "-edited", "--check", status: "stale");
        Check.That(File.ReadAllBytes(glb).AsSpan().SequenceEqual(original), "a stale check changed the export");
        Export(kind, name, "-edited");
        var edited = File.ReadAllBytes(glb);
        Check.That(!edited.AsSpan().SequenceEqual(original), "the edit did not change the export");
        foreach (var suffix in new[] { "-renamed", "-removed" })
        {
            var result = Export(kind, name, suffix, status: "blocked");
            Check.That(File.ReadAllBytes(glb).AsSpan().SequenceEqual(edited) && File.ReadAllBytes(sidecar).AsSpan().SequenceEqual(baseline),
                "a blocked export changed files");
            diagnostics[kind + suffix] = result["changes"]!.DeepClone();
        }
    }
    var changes = diagnostics.SelectMany(g => g.Value!.AsArray()).Select(c => c!).ToArray();
    var renamed = changes.Where(c => (string?)c["change"] == "renamed").Select(c => $"{c["before"]}>{c["after"]}").Order().ToArray();
    var removed = changes.Where(c => (string?)c["change"] == "removed").Select(c => (string)c["name"]!).Order().ToArray();
    Check.That(renamed.SequenceEqual(["Hinge>Fulcrum", "PivotSocket>PivotHook", "Raise>Lift"]), diagnostics);
    Check.That(removed.SequenceEqual(["Foot", "LampSocket"]), diagnostics);
    var (after, frames) = Run(900, 225);
    Check.That(before.Zip(after).All(p => p.First.SequenceEqual(p.Second)), "the lamp moved after the edit");
    var summary = new JsonObject
    {
        ["verifiedPoses"] = after.Length,
        ["lampMm"] = new JsonArray([.. after.Where((_, i) => i % 30 == 0).Select(l => (JsonNode)new JsonArray(l[0], l[1]))]),
        ["changes"] = diagnostics,
    };

    if (native || web)
    {
        int[] ticks = [0, 30, 60];
        var images = new Dictionary<string, Rgb[]>();
        if (native)
        {
            var folder = Path.Combine(work, "native");
            var sequence = Cli("sequence", "--tick", 0, "--until", 60, "--stride", 30, "--quality", "review",
                "--width", 640, "--height", 360, "--out", folder);
            Check.Equal(3, (int)sequence["frames"]!);
            images["sdl"] = [.. Enumerable.Range(0, 3).Select(i => Rgb.Load(Path.Combine(folder, $"{i:000000}.png")))];
        }
        if (web)
        {
            var folder = Path.Combine(work, "web");
            Cli("export", "web", "--out", folder);
            string[] stages = [.. Cli("check", "--no-build")["renderGraph"]!["3d"]!.AsArray().Select(n => (string)n!["stage"]!)];
            await using var site = await StaticSite.Start(folder);
            images["webgl"] = [.. (await Cinematic.BrowserViews(site.Url, "Semaphore", frames, stages, ticks)).Select(v => v.Image)];
        }
        foreach (var (host, pictures) in images)
        {
            if (output is not null)
                for (var i = 0; i < ticks.Length; i++)
                    File.WriteAllBytes(Path.Combine(output, $"{host}-{ticks[i]}.png"), pictures[i].Png());
            for (var i = 0; i + 1 < pictures.Length; i++)
            {
                var changed = pictures[i].CountChanged(pictures[i + 1], 10);
                Check.That(changed > 600, (host, i, changed));
            }
        }
    }
    if (output is not null)
        File.WriteAllText(Path.Combine(output, "comparison.json"), summary.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
    Console.WriteLine(summary.ToJsonString());
});
