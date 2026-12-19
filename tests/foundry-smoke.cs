// Check the Foundry material grid as the light moves across a fixed camera.
// Usage: dotnet run tests/foundry-smoke.cs -- [EXPORT_FOLDER | --url URL]
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    var (info, frames, views) = await Cinematic.Exercise(args, "Foundry", 720, ["shadow", "opaque"]);
    Materials(info);
    var sun = frames[0]!["state"]!["sun"]!.AsObject();
    var mirrored = sun.DeepClone().AsObject();
    mirrored["x"] = -(double)sun["x"]!;
    Check.That((double)sun["x"]! < 0 && JsonNode.DeepEquals(frames[360]!["state"]!["sun"], mirrored), sun);
    Check.That(Cinematic.Events(frames).SequenceEqual(["360 reversed sun", "720 reversed sun"]), string.Join(", ", Cinematic.Events(frames)));
    Profile(views[0].Profile);
    Profile(views[1].Profile);
    Light(views[0], views[1]);
    Console.WriteLine("Passed Foundry CPU replay, PBR materials, browser profiles and lighting on nine spheres.");
});

static void Materials(JsonNode info)
{
    var pbr = info["pbr"]!["3d"]!;
    var all = pbr["materials"]!.AsArray();
    Check.That(!(bool)pbr["truncated"]! && (int)pbr["count"]! == all.Count && all.Count >= 9, pbr);
    // Ignore the stand's untextured materials. Each sphere row shares one set of maps.
    var rows = all.Where(m => m!["region"] is JsonArray).GroupBy(m => m!["region"]!.ToJsonString()).ToArray();
    Check.Equal(3, rows.Length);
    Check.That(rows.Select(r => (double)r.First()!["metallic"]!).Order().SequenceEqual([0d, 0d, 1d]), "metallic rows");
    foreach (var row in rows)
    {
        Check.That(row.Select(m => (double)m!["metallic"]!).Distinct().Count() == 1, row.Key);
        Check.That(row.Select(m => (double)m!["roughness"]!).Order().SequenceEqual([.20, .46, .80]), row.Key);
    }
}

static void Profile(JsonNode data)
{
    Check.That((int)data["width"]! == 640 && (int)data["height"]! == 360, data);
    Check.Json("""{"preset":"review","shadowSize":1024,"samples":1}""", data["quality"]);
    Check.That(!string.IsNullOrEmpty((string?)data["driver"]) && (long)data["geometryBytes"]! > 0 && (long)data["textures"]!["atlasBytes"]! > 4, data);
    foreach (var name in new[] { "shadow", "color" })
    {
        var stage = data["passes"]![name]!;
        Check.That((int)stage["drawCalls"]! >= 9 && (int)stage["triangles"]! > 0 && (double)stage["cpuMs"]! >= 0, data);
    }
    foreach (var field in new[] { "triangles", "drawCalls" })
        Check.That((long)data[field]! == (long)data["passes"]!["shadow"]![field]! + (long)data["passes"]!["color"]![field]!, data);
}

static void Light(View left, View right)
{
    Check.That(JsonNode.DeepEquals(left.Profile["viewProjection"], right.Profile["viewProjection"]), "the camera moved");
    var (a, b) = (left.Image.Luma(), right.Image.Luma());
    static double Luminance(Gray image, int x, int y) => image.Crop(x, y - 20, x + 24, y + 17).Mean();
    // The fixed 8.12-unit vertical span projects each unit sphere to a 44 px radius.
    // Sample well inside it and exclude the stand. Compare the same patch across
    // frames so grain, veins and the emissive strips cannot mimic moving light.
    foreach (var (name, y) in new[] { ("copper", 68), ("marble", 180), ("walnut", 292) })
        foreach (var (column, x) in new[] { 170, 320, 470 }.Index())
        {
            var west = Luminance(a, x - 28, y) - Luminance(b, x - 28, y);
            var east = Luminance(b, x + 4, y) - Luminance(a, x + 4, y);
            Check.That(Math.Min(west, east) > 12, (name, column, west, east));
        }
}
