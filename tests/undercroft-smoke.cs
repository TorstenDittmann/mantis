// Check the Undercroft decal film: its replay, breach events and browser frames before and after the breach.
// Usage: dotnet run tests/undercroft-smoke.cs -- [EXPORT_FOLDER | --url URL]
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    string[] stages = ["shadow", "opaque", "transparent", "postProcess"];
    var (_, frames, views) = await Cinematic.Exercise(args, "Undercroft", 720, stages, [300, 480]);
    var (chipped, breached) = (views[0], views[1]);
    Check.That(Cinematic.Events(frames).SequenceEqual(["420 breached panel", "540 rebuilt panel"]), string.Join(", ", Cinematic.Events(frames)));
    var states = new[] { 0, 300, 480, 600, 720 }.Select(t => frames[t]!["state"]).ToArray();
    Check.Json("""{"panel":"standing","steps":0,"chips":0,"puddles":0}""", states[0]);
    Check.Json("""{"panel":"standing","steps":0,"chips":0,"puddles":0}""", states[4]);
    Check.Json("""{"panel":"standing","steps":20,"chips":5,"puddles":2}""", states[1]);
    Check.Json("""{"panel":"breached","steps":22,"chips":0,"puddles":3}""", states[2]);
    Check.Equal(1, (int)states[3]!["chips"]!);
    foreach (var (view, tick) in new[] { (chipped, 300), (breached, 480) })
    {
        Check.That(view.Image.Crop(40, 40, 600, 320).HasMoreColorsThan(512), $"Missing lit scene at tick {tick}");
        Check.That((int)view.Profile["triangles"]! > 0 && (int)view.Profile["drawCalls"]! > 0, view.Profile);
    }
    // The breach removes the panel and its chips. The decals add geometry that leaves with them.
    Check.That((int)chipped.Profile["triangles"]! > (int)breached.Profile["triangles"]!, (chipped.Profile["triangles"], breached.Profile["triangles"]));
    var changed = chipped.Image.CountChanged(breached.Image, 20);
    Check.That(changed > 640 * 360 / 10, $"Only {changed} pixels changed");
    Console.WriteLine("Passed Undercroft CPU replay, breach events and browser decal frames.");
});
