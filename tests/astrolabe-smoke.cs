// Verify a prepared Sculta-Pipe scene and its animated part in the browser player.
// Usage: dotnet run tests/astrolabe-smoke.cs -- [EXPORT_FOLDER | --url URL]
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    int[] ticks = [0, 240, 480, 720, 960];
    var (info, frames, views) = await Cinematic.Exercise(args, "Astrolabe", 960, ["shadow", "opaque", "postProcess"], ticks);
    var assets = info["assets"]!.AsArray();
    Check.Equal(1, assets.Count);
    var model = assets[0]!;
    Check.That((string?)model["Id"] == "clock" && (string?)model["Kind"] == "scene" && model["Diagnostics"]!.AsArray().Count == 0, model);
    Check.Equal((104, 103, 8, 238344), ((int)model["Nodes"]!, (int)model["Primitives"]!, (int)model["Materials"]!, (int)model["Triangles"]!));
    var nodes = model["NodeNames"]!.AsArray().Select(n => (string)n!).ToHashSet();
    Check.That(nodes.IsSupersetOf(["Carrier", "Meridian", "Earth", "Mars"]), string.Join(", ", nodes));
    var materials = model["MaterialNames"]!.AsArray().Select(n => (string)n!).ToHashSet();
    Check.That(materials.IsSupersetOf(["Gilt brass", "Marine enamel", "Solar gold"]), string.Join(", ", materials));
    foreach (var (tick, view) in ticks.Zip(views))
    {
        Check.Equal(tick % 960 * .375, (double)frames[tick]!["state"]!["carrier"]!["degrees"]!);
        // The full-detail clock, less the parts that instance block culling drops when they leave the frame.
        Check.That((int)view.Profile["passes"]!["color"]!["triangles"]! >= (int)model["Triangles"]! * 9 / 10, view.Profile);
        Check.That((string?)view.Profile["hdrStatus"] is "active" or "fallback", view.Profile);
    }
    foreach (var view in views[1..^1])
    {
        var changed = views[0].Image.CountChanged(view.Image, 20);
        Check.That(changed > 14000, $"only {changed} pixels changed");
    }
    Check.That(views[0].Image.SameAs(views[^1].Image), "the loop does not close exactly");
    Console.WriteLine("Astrolabe completed 960 ticks in the browser. Five poses match CPU replay and the loop closes exactly.");
});
