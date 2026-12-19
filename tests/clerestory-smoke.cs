// Check Clerestory's HDR stained glass against the shadowed library at two camera poses.
// Usage: dotnet run tests/clerestory-smoke.cs -- [EXPORT_FOLDER | --url URL]
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    string[] stages = ["shadow", "opaque", "transparent", "postProcess"];
    var (info, frames, views) = await Cinematic.Exercise(args, "Clerestory", 960, stages);
    var (first, middle) = (views[0], views[1]);
    Scene(info, frames);
    var worldFormat = Target(first);
    Check.Equal(worldFormat, Target(middle));
    Check.That(!JsonNode.DeepEquals(first.Profile["viewProjection"], middle.Profile["viewProjection"]), "the camera did not move");
    var (before, dimmed) = (Detail(first), Detail(middle));
    if (worldFormat == "rgba16f")
        Check.That(before.Zip(dimmed).All(p => p.First - p.Second > 15), (string.Join(", ", before), string.Join(", ", dimmed)));
    var changed = first.Image.CountChanged(middle.Image, 16);
    Check.That(changed > first.Image.Width * first.Image.Height / 3, $"Only {changed} scene pixels changed");
    Console.WriteLine($"Passed Clerestory replay, {worldFormat} browser profiles, stained glass, interior and moving camera.");
});

static void Scene(JsonNode info, JsonArray frames)
{
    var (first, middle) = (frames[0]!["state"]!, frames[480]!["state"]!);
    Check.That(!JsonNode.DeepEquals(first["camera"], middle["camera"]), (first, middle));
    var stops = (double)first["exposure"]!["stops"]!;
    Check.Close(.35, stops, .0001);
    Check.Close(-1.65, (double)middle["exposure"]!["stops"]!, .0001);
    foreach (var view in new[] { "2d", "3d" })
        Check.Close(stops, (double)info["hdrExposure"]![view]!, .0001);
    var materials = info["pbr"]!["3d"]!["materials"]!.AsArray();
    static double Emissive(JsonNode? m) => m!["emissive"]!.AsArray().Max(v => (double)v!);
    Check.That(materials.Any(m => m!["region"] is JsonArray && Emissive(m) > 1), "no HDR emissive glass");
    Check.That(materials.Any(m => Emissive(m) == 0), "no unlit material");
}

static string Target(View view)
{
    var data = view.Profile;
    Check.Json("""{"preset":"review","shadowSize":1024,"samples":1}""", data["quality"]);
    Check.That((long)data["textures"]!["atlasBytes"]! > 4 && (long)data["geometryBytes"]! > 0, data);
    foreach (var name in new[] { "shadow", "color", "transparent", "postProcess" })
    {
        var stage = data["passes"]![name]!;
        Check.That((int)stage["drawCalls"]! > 0 && (int)stage["triangles"]! > 0, stage);
    }
    // WebGPU always renders to RGBA16F, as on the desktop. A regression to RGBA8 must fail even if the frame looks lit.
    Check.That((string?)data["hdrStatus"] == "active" && (string?)data["worldFormat"] == "rgba16f", data);
    Check.That(data["hdrReason"] is null, data);
    // At least the shadow depth, the world color and depth and the RGBA16F post color, as in the desktop renderer.
    Check.That((long)data["textures"]!["targetBytes"]! >= 1024 * 1024 * 4 + 640 * 360 * (4 + 4 + 8), data);
    return (string)data["worldFormat"]!;
}

static int[] Detail(View view)
{
    // Use regions wide enough to contain the rose and the flanking bookcases at both poses.
    var (image, tick) = (view.Image, (int)view.Profile["tick"]!);
    var rose = image.Crop(210, 24, 430, 206);
    var luma = rose.Luma();
    int detailed = luma.CountBetween(160, 250), white = luma.CountAtLeast(250);
    Check.That(detailed > Math.Max(1000, white), (tick, "missing or clipped window", detailed, white));
    // Retain both warm and cool glass details within the bright region.
    var colors = rose.Colors();
    var warm = colors.Where(c => c.Key.R >= 150 && c.Key.R - c.Key.B >= 25).Sum(c => c.Value);
    var cool = colors.Where(c => c.Key.B >= 150 && c.Key.B - c.Key.R >= 25).Sum(c => c.Value);
    Check.That(Math.Min(warm, cool) > 700, (tick, "missing colored panes", warm, cool));

    var medians = new List<int>();
    foreach (var x in new[] { 20, 480 })
    {
        var shelf = image.Crop(x, 150, x + 140, 320).Luma();
        var levels = shelf.Histogram();
        // Require both darkness and variation above black in each bookcase.
        Check.That(levels[5..100].Sum() > shelf.Width * shelf.Height / 3, (tick, x, "missing shadows"));
        Check.That(levels[5..100].Count(n => n >= 10) > 35, (tick, x, "flat shadows"));
        medians.Add(shelf.Median());
    }
    return [.. medians];
}
