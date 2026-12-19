// Hold the mechanism and camera fixed for a half turn of the HDR light field.
// Usage: dotnet run tests/ornithopter-smoke.cs -- [EXPORT_FOLDER | --url URL]
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    string[] stages = ["shadow", "opaque", "postProcess"];
    var (info, frames, views) = await Cinematic.Exercise(args, "Ornithopter", 960, stages, [0, 60, 480]);
    var (first, raised, back) = (views[0], views[1], views[2]);
    var env = info["environment"]!["3d"]!;
    Check.That(JsonNode.DeepEquals(env, info["environment"]!["2d"]) && (double)env["intensity"]! > 0, info["environment"]);
    int size = (int)env["size"]!, width = (int)env["width"]!, height = (int)env["height"]!;
    Check.That(width == 6 * (size + 2) && height == 8 * (size + 2), env);
    Check.Equal(8L * width * height, (long)env["bytes"]!);
    var (a, b, c) = (frames[0]!["state"]!, frames[60]!["state"]!, frames[480]!["state"]!);
    Check.That(JsonNode.DeepEquals(a["camera"], c["camera"]) && !JsonNode.DeepEquals(a["camera"], b["camera"]), "camera");
    Check.That(JsonNode.DeepEquals(a["crank"], c["crank"]) && !JsonNode.DeepEquals(a["crank"], b["crank"]), "crank");
    Check.Close(Math.PI, (double)c["studio"]!["rotation"]! - (double)a["studio"]!["rotation"]!, .0001);
    Check.That(JsonNode.DeepEquals(first.Profile["viewProjection"], back.Profile["viewProjection"]), "view changed");
    Check.That(!JsonNode.DeepEquals(first.Profile["viewProjection"], raised.Profile["viewProjection"]), "view did not move");
    foreach (var view in views)
    {
        var p = view.Profile;
        Check.That((long)p["textures"]!["environmentBytes"]! == (long)env["bytes"]!, p);
        Check.That((string?)p["hdrStatus"] is "active" or "fallback" && (int)p["localShadowFaces"]! == 0, p);
        Check.That((int)p["passes"]!["color"]!["triangles"]! > 1000, p);
    }
    // The wings and the chrome eyes reflect moving light at the exact same pose.
    var delta = first.Image.Difference(back.Image);
    var count = delta.CountAtLeast(12);
    Check.That(count > 640 * 360 / 20, count);
    foreach (var (left, top, right, bottom) in new[] { (46, 32, 258, 113), (382, 32, 594, 113), (279, 48, 361, 93) })
        Check.That(delta.Crop(left, top, right, bottom).CountAtLeast(12) > 160, (left, top, right, bottom));
    Console.WriteLine($"Verified the mechanical wing poses and a half-turn of environment lighting, {count} pixels changed.");
});
