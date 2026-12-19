// Exercise all four lantern combinations and compare pinned browser frames to the CPU run.
// Usage: dotnet run tests/lamplighter-smoke.cs -- [EXPORT_FOLDER | --url URL]
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    int[] ticks = [0, 240, 480, 720];
    string[] stages = ["shadow", "opaque", "transparent", "postProcess"];
    var (info, frames, views) = await Cinematic.Exercise(args, "Lamplighter", 960, stages, ticks);
    foreach (var name in new[] { "2d", "3d" })
    {
        Check.That((double)info["hdrExposure"]![name]! == 0, info["hdrExposure"]);
        var lights = info["localLights"]![name]!.AsArray();
        Check.That(lights.Select(l => (string)l!["kind"]!).SequenceEqual(["point", "spot"]), lights);
        Check.That(lights.All(l => (bool)l!["shadows"]! && l["intensity"]!.AsArray().Max(v => (double)v!) > 0), lights);
        double inner = (double)lights[1]!["innerAngle"]!, outer = (double)lights[1]!["outerAngle"]!;
        Check.That(0 < inner && inner < outer && outer < 1.571, lights);
    }
    int? shadow = null;
    int[] expectedFaces = [7, 6, 1, 0];
    for (var i = 0; i < ticks.Length; i++)
    {
        var (tick, view, faces) = (ticks[i], views[i], expectedFaces[i]);
        var profile = view.Profile;
        Check.That((int)profile["localShadowFaces"]! == faces, (tick, profile));
        Check.Json("""{"preset":"review","shadowSize":1024,"samples":1}""", profile["quality"]);
        var hdr = (string?)profile["hdrStatus"];
        Check.That(hdr is "active" or "fallback", profile);
        var colorBytes = hdr == "active" ? 8 : 4;
        var atlas = faces > 0 ? 24 * 128 * 128 * 4 : 0;
        var textures = profile["textures"]!;
        // As in the desktop renderer: RGBA8 color, depth and the post color per pixel, the sun map and the local atlas.
        Check.That((long)textures["targetBytes"]! == 1024 * 1024 * 4 + 640 * 360 * (4 + 4 + colorBytes) + atlas, textures);
        var calls = (int)profile["passes"]!["shadow"]!["drawCalls"]!;
        // Sun plus one copy of the caster list per active face.
        Check.That(calls > 0 && calls % (faces + 1) == 0, (tick, calls));
        shadow ??= calls / (faces + 1);
        Check.That(calls == shadow * (faces + 1), (tick, calls));
        Check.That(view.Image.HasMoreColorsThan(1024), "expected detailed courtyard materials");
    }
    foreach (var (before, after) in views.Zip(views.Skip(1)))
    {
        Check.That(!JsonNode.DeepEquals(before.Profile["viewProjection"], after.Profile["viewProjection"]), "the camera did not move");
        Check.That(before.Image.CountChanged(after.Image, 12) > 640 * 360 / 5, "too few pixels changed");
    }
    Check.That((double)frames[0]!["state"]!["lamp"]!["x"]! != (double)frames[96]!["state"]!["lamp"]!["x"]!, "the lamp did not swing");
    Console.WriteLine("Verified the swinging lamp, four lighting combinations, shadow draws and target memory in the browser.");
});
