// Bake a tiny RGBE panorama and inspect a generated game through the CLI and project MCP.
// Usage: dotnet run tests/environment-assets-smoke.cs -- [--package Mantis.Cli.Local.VERSION.nupkg]
//
// Without --package it uses the Release CLI of this checkout. With it, it installs that local tool package.
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Mantis.TestSupport;

string? package = null;
if (args is ["--package", var path])
    package = path;
else if (args.Length != 0)
{
    Console.Error.WriteLine("Usage: dotnet run tests/environment-assets-smoke.cs -- [--package Mantis.Cli.Local.VERSION.nupkg]");
    return 2;
}

var work = Directory.CreateTempSubdirectory("mantis-environment-").FullName;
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

// Flat RGBE for short rows. Exponent 130 gives a linear scale of 1/64.
static byte[] Panorama(int red) =>
    [.. "#?RADIANCE\nFORMAT=32-bit_rle_rgbe\n\n-Y 2 +X 4\n"u8, .. Enumerable.Repeat(new byte[] { (byte)red, 64, 32, 130 }, 8).SelectMany(b => b)];

static string InspectMap(string project, int red)
{
    var assets = Path.Combine(project, "Assets");
    var manifest = JsonNode.Parse(File.ReadAllBytes(Path.Combine(assets, "manifest.json")))!;
    var name = (string)manifest["environments"]!["loft"]!;
    Check.That(Regex.IsMatch(name, @"^Prepared/[0-9a-f]{64}\.mibl\z"), manifest);
    var data = File.ReadAllBytes(Path.Combine(assets, name));
    Check.That(Encoding.ASCII.GetString(data, 0, 4) == "MIBL" && BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(4)) == 1
        && BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(6)) == 8);
    Check.That(data.Length == 40 + 60 * 80 * 8 && data.AsSpan(data.Length - 32).SequenceEqual(SHA256.HashData(data.AsSpan(8, data.Length - 40))));
    var texel = Enumerable.Range(0, 4).Select(i => (double)BinaryPrimitives.ReadHalfLittleEndian(data.AsSpan(8 + 2 * i))).ToArray();
    Check.That(texel.SequenceEqual([red / 64.0, 1, .5, 1]), string.Join(", ", texel));
    var metadata = JsonNode.Parse(File.ReadAllBytes(Path.Combine(assets, "Prepared", "metadata.json")))!;
    Check.That((string?)metadata["files"]![name] == Workbench.Sha(data) && (string?)metadata["license"] == "original", metadata);
    Check.That((string?)metadata["dependencies"]!["loft.hdr"]!["sha256"] == Workbench.Sha(Panorama(red)), metadata);
    return name;
}

static void InspectGame(JsonNode check, string name, int red)
{
    var assets = check["assets"]!.AsArray();
    Check.That(assets.Count == 1, check);
    var asset = assets[0]!;
    Check.That((string?)asset["Kind"] == "environment" && (string?)asset["Id"] == "loft" && (string?)asset["Source"] == name, asset);
    Check.That((int)asset["Width"]! == 60 && (int)asset["Height"]! == 80, asset);
    Check.That(check["environment"]!["2d"] is null, check);
    var expected = new JsonObject { ["size"] = 8, ["width"] = 60, ["height"] = 80, ["bytes"] = 38400, ["rotation"] = .25, ["intensity"] = red / 64.0 };
    Check.That(JsonNode.DeepEquals(JsonNode.Parse(check["environment"]!["3d"]!.ToJsonString()), JsonNode.Parse(expected.ToJsonString())), check);
    Check.That((string?)check["renderGraph"]!["3d"]![0]!["stage"] == "shadow", check);
}

void Exercise(string work)
{
    var bench = new Workbench(work);
    var project = Path.Combine(work, "Light Probe");
    bench.UseCli(package);
    JsonNode Tool(int code, params object[] rest) => bench.Json(project, rest, code);
    JsonNode Mcp(string name, JsonObject? arguments = null, bool error = false) => bench.Mcp(project, "environment-smoke", name, arguments, error);
    JsonObject CheckOnly() => new() { ["check"] = true };

    bench.Execute([.. bench.Mantis, "new", project]);
    if (package is not null)
        Workbench.SdkInside(project);
    // Feed a texel into the reported intensity. A stale embedded map would
    // otherwise have identical dimensions after changing the source panorama.
    var harbor = Path.Combine(project, "Harbor.cs");
    var code = File.ReadAllText(harbor);
    const string Anchor = "        _scene.Batches.Clear();";
    Check.That(code.Split(Anchor).Length == 2, "Update the probe for the new starter scene");
    File.WriteAllText(harbor, code.Replace(Anchor, """
                var map = Mantis.Game.Assets.Load(typeof(ProjectGame).Assembly).Environment("loft");
                _scene.Lighting = is3D ? new Lighting(Identity, default, new Vector4(0, 1, 0, 1), default, default) : null;
                _scene.Environment = is3D ? new EnvironmentLighting(map, .25f, (float)map.Pixels[0]) : null;

        """ + Anchor));

    string assets = Path.Combine(project, "Assets"), art = Path.Combine(project, "Art");
    Directory.CreateDirectory(art);
    var recipe = new JsonObject
    {
        ["environments"] = new JsonObject { ["loft"] = new JsonObject { ["source"] = "loft.hdr", ["size"] = 8, ["samples"] = 16 } },
        ["license"] = "original",
    };
    File.WriteAllText(Path.Combine(art, "prepare.json"), recipe.ToJsonString());
    var source = Path.Combine(art, "loft.hdr");
    File.WriteAllBytes(source, Panorama(128));
    var timestamp = File.GetLastWriteTimeUtc(source);
    var untouched = Workbench.Snapshot(project);
    var stale = Tool(1, "prepare", "--check");
    Check.That((string?)stale["status"] == "stale" && !(bool)stale["cached"]!, stale);
    Check.That(JsonNode.DeepEquals(JsonNode.Parse((string)Mcp("prepare", CheckOnly(), true)!), stale));
    Check.That(Workbench.Same(Workbench.Snapshot(project), untouched), "A first freshness check changed the project");

    var first = Tool(0, "prepare");
    Check.That((string?)first["status"] == "prepared" && (string?)first["fingerprint"] == (string?)stale["fingerprint"], first);
    Check.That((int)first["environments"]! == 1 && Workbench.Text(first["environmentsBaked"]) == """["loft"]""", first);
    var original = InspectMap(project, 128);
    var prepared = Workbench.Snapshot(assets);
    var current = Tool(0, "prepare", "--check");
    Check.That((string?)current["status"] == "current" && (bool)current["cached"]! && current["environmentsBaked"]!.AsArray().Count == 0, current);
    Check.That(JsonNode.DeepEquals(current, Mcp("prepare", CheckOnly())) && JsonNode.DeepEquals(current, Mcp("prepare")));
    Check.That(Workbench.Same(Workbench.Snapshot(assets), prepared), "A cache hit rewrote prepared assets");

    var check = Mcp("check");
    InspectGame(check, original, 128);
    Check.That(JsonNode.DeepEquals(Tool(0, "check", "--no-build"), check));
    File.WriteAllBytes(source, Panorama(192)[..^1]);
    foreach (var failure in new[] { (string)Tool(2, "prepare")!, (string)Mcp("prepare", error: true)! })
        Check.That(failure.Contains("loft.hdr") && failure.Contains("Truncated"), failure);
    Check.That(Workbench.Same(Workbench.Snapshot(assets), prepared), "A failed bake replaced the last good map");

    File.WriteAllBytes(source, Panorama(192));
    File.SetLastWriteTimeUtc(source, timestamp);
    File.SetLastAccessTimeUtc(source, timestamp);
    stale = JsonNode.Parse((string)Mcp("prepare", CheckOnly(), true)!)!;
    Check.That((string?)stale["status"] == "stale" && Workbench.Text(stale["changed"]) == """["loft.hdr"]""", stale);
    Check.That(Workbench.Same(Workbench.Snapshot(assets), prepared), "Freshness check wrote changed assets");
    var updated = Mcp("prepare");
    Check.That((string?)updated["fingerprint"] != (string?)first["fingerprint"] && (string?)updated["fingerprint"] == (string?)stale["fingerprint"]);
    Check.That(Workbench.Text(updated["environmentsBaked"]) == """["loft"]""" && Workbench.Text(updated["changed"]) == """["loft.hdr"]""", updated);
    var corrected = InspectMap(project, 192);
    Check.That(corrected != original && !File.Exists(Path.Combine(assets, original)));
    var rebuilt = Tool(0, "check");
    InspectGame(rebuilt, corrected, 192);
    Check.That((string?)rebuilt["build"] != (string?)check["build"], "Changing embedded map bytes must invalidate the game build");
    var run = Tool(0, "run", "--verify", "--expect-complete", "--no-build", "--json");
    Check.That((bool)run["verified"]! && (int)run["tick"]! == 210 && (string?)run["build"] == (string?)rebuilt["build"], run);
    Console.WriteLine("Verified headless CLI and MCP environment preparation, cache, rollback and fresh embedded lighting.");
}
