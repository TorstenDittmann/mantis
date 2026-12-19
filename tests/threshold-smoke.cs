// Compare the imported doorway, garden and return trip against the CPU replay.
// Usage: dotnet run tests/threshold-smoke.cs -- [EXPORT_FOLDER | --url URL]
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    string[] stages = ["shadow", "opaque", "transparent", "postProcess"];
    var (info, frames, views) = await Cinematic.Exercise(args, "Threshold", 960, stages, [0, 160, 480, 800]);
    var (closed, moving, garden, returning) = (views[0], views[1], views[2], views[3]);
    var assets = info["assets"]!.AsArray().Where(a => (string?)a!["Id"] == "courtyard").ToArray();
    Check.Equal(1, assets.Length);
    var asset = assets[0]!;
    Check.Equal(("scene", 10, 17, 8, 18151, 0), ((string)asset["Kind"]!, (int)asset["Nodes"]!, (int)asset["Primitives"]!,
        (int)asset["Materials"]!, (int)asset["Triangles"]!, asset["Diagnostics"]!.AsArray().Count));
    var report = info["mappedMaterials"]!["3d"]!;
    Check.That(JsonNode.DeepEquals(report, info["mappedMaterials"]!["2d"]) && (int)report["count"]! == 16 && !(bool)report["truncated"]!, "mapped materials");
    // Eight courtyard materials plus eight props dressed in the baked 1K web finishes on UV1.
    var materials = report["materials"]!.AsArray().Select(m => m!).ToArray();
    var finished = materials.Where(m => m["baseColor"] is JsonObject color && color["prepared"] is JsonObject).ToArray();
    var courtyard = materials.Except(finished).ToArray();
    Check.That(courtyard.Length == 8 && finished.Length == 8, (courtyard.Length, finished.Length));
    Check.That(finished.All(m => (int)m["baseColor"]!["texCoord"]! == 1 && (int)m["normal"]!["texCoord"]! == 1
        && (int)m["baseColor"]!["width"]! == 1024 && (string?)m["normal"]!["prepared"]!["role"] == "normal"), "finishes");
    var glass = courtyard.Single(m => (string?)m["alpha"] == "blend");
    Check.That((bool)glass["doubleSided"]!, glass);
    Check.Close(.43, (double)glass["factors"]!["baseColor"]![3]!, .0001);
    // The sample makes the imported fanlight refract the garden behind it.
    Check.Equal((.85, 1.52, .03), ((double)glass["transmission"]!, (double)glass["ior"]!, (double)glass["thickness"]!));
    var door = courtyard.Single(m => m["metallicRoughness"] is JsonObject);
    var color = door["baseColor"]!;
    Check.Equal((0, 10497, true), ((int)color["texCoord"]!, (int)color["wrapS"]!, (bool)color["srgb"]!));
    var varnish = door["metallicRoughness"]!;
    Check.Equal((1, 33071, false), ((int)varnish["texCoord"]!, (int)varnish["wrapT"]!, (bool)varnish["srgb"]!));
    Check.That(!JsonNode.DeepEquals(color["image"], varnish["image"]), "the door shares one image");
    JsonNode Door(int tick) => frames[tick]!["state"]!["door"]!;
    Check.Equal(0d, (double)Door(0)["angle"]!);
    Check.That(JsonNode.DeepEquals(Door(160), Door(800)), (Door(160), Door(800)));
    var opening = (double)Door(160)["angle"]!;
    Check.That(-1.5708 < opening && opening < 0, opening);
    Check.That((double)Door(480)["angle"]! == -1.5708 && (double)frames[480]!["state"]!["camera"]!["z"]! < 0, frames[480]!["state"]);
    foreach (var view in views)
    {
        var p = view.Profile;
        Check.That((string?)p["hdrStatus"] is "active" or "fallback" && (int)p["passes"]!["color"]!["triangles"]! > 18151, p);
        // The five courtyard images keep their 256 x 256 RGBA8 mip chains. The finishes add compressed 1K chains.
        var chain = Enumerable.Range(0, 9).Sum(i => (long)Math.Pow(4, i));
        Check.That((long)p["textures"]!["materialBytes"]! > 5 * 4 * chain, p["textures"]);
    }
    foreach (var view in new[] { moving, garden, returning })
        Check.That(view.Image.CountChanged(closed.Image, 20) > 640 * 360 / 5, "too few pixels changed");
    Console.WriteLine("Verified the Threshold doorway, five courtyard mip chains, 1K finishes and a 960-tick loop at four camera positions.");
});
