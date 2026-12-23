// Check the Undercroft decal film: its replay, breach events and browser frames before and after the breach.
// Usage: dotnet run tests/undercroft-smoke.cs -- [EXPORT_FOLDER | --url URL]
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    string[] stages = ["shadow", "opaque", "transparent", "postProcess"];
    var (_, frames, views) = await Cinematic.Exercise(args, "Undercroft", 720, stages, [300, 440, 536]);
    // The rubble falls at tick 440 and is gone at 536, shortly before the panel returns.
    var (chipped, burst, breached) = (views[0], views[1], views[2]);
    Check.That(Cinematic.Events(frames).SequenceEqual(["420 breached panel", "540 rebuilt panel"]), string.Join(", ", Cinematic.Events(frames)));
    var states = new[] { 0, 300, 536, 600, 720 }.Select(t => frames[t]!["state"]).ToArray();
    Check.Json("""{"panel":"standing","steps":0,"chips":0,"puddles":0}""", states[0]);
    Check.Json("""{"panel":"standing","steps":0,"chips":0,"puddles":0}""", states[4]);
    Check.Json("""{"panel":"standing","steps":20,"chips":5,"puddles":2}""", states[1]);
    Check.Json("""{"panel":"breached","steps":22,"chips":0,"puddles":3}""", states[2]);
    Check.Equal(1, (int)states[3]!["chips"]!);
    foreach (var (view, tick) in new[] { (chipped, 300), (burst, 440), (breached, 536) })
    {
        Check.That(view.Image.Crop(40, 40, 600, 320).HasMoreColorsThan(512), $"Missing lit scene at tick {tick}");
        Check.That((int)view.Profile["triangles"]! > 0 && (int)view.Profile["drawCalls"]! > 0, view.Profile);
    }
    foreach (var view in views)
    {
        // A page that opens at a tick settles all probes in its first frame. Later frames of that tick trace nothing.
        var light = view.Profile["liveLight"]!;
        Check.That((int)light["probes"]! == 210 && (int)light["rays"]! == 64 * (int)light["updates"]! && (int)light["objects"]! >= 9
            && (int)light["triangles"]! >= 108 && (long)light["bytes"]! > 0, light);
    }
    // The breach removes the panel and its chips. The decals add geometry that leaves with them.
    Check.That((int)chipped.Profile["triangles"]! > (int)breached.Profile["triangles"]!, (chipped.Profile["triangles"], breached.Profile["triangles"]));
    Check.That((int)burst.Profile["triangles"]! > (int)breached.Profile["triangles"]! + 500, (burst.Profile["triangles"], breached.Profile["triangles"]));
    var changed = chipped.Image.CountChanged(breached.Image, 20);
    Check.That(changed > 640 * 360 / 10, $"Only {changed} pixels changed");
    Console.WriteLine("Passed Undercroft CPU replay, breach events and browser decal frames.");
});
