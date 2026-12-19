// Check Glasshouse render dependencies, scene detail and its untinted viewfinder.
// Usage: dotnet run tests/glasshouse-smoke.cs -- [EXPORT_FOLDER | --url URL]
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    // Soft mist and light shafts read the camera depth of every opaque surface. They read it after
    // the opaque pass, which provides it, so the plan has no depth prepass.
    string[] stages = ["shadow", "opaque", "transparent", "postProcess", "hud"];
    var (info, _, views) = await Cinematic.Exercise(args, "Glasshouse", 960, stages);
    var nodes = info["renderGraph"]!["3d"]!.AsArray();
    var Reads = (int i) => nodes[i]!["reads"]!.AsArray().Select(r => (string)r!).ToHashSet();
    Check.That(Reads(2).IsSupersetOf(["opaqueColor", "worldDepth", "sceneDepth"]), nodes);
    Check.That(Reads(3).Contains("transparentColor") && Reads(4).Contains("gradedColor"), nodes);
    var (start, approach) = (Pixels(views[0].Image, 0), Pixels(views[1].Image, 480));
    var changed = start.CountChanged(approach, 20);
    Check.That(changed > start.Width * start.Height / 8, $"Only {changed} scene pixels changed");
    Console.WriteLine("Passed Glasshouse CPU replay, five render stages, browser frames, HUD and autoplay.");
});

static Rgb Pixels(Rgb image, int tick)
{
    // At 640 x 360 each logical viewfinder unit covers one canvas pixel.
    var interior = image.Crop(40, 40, 600, 320);
    Check.That(interior.HasMoreColorsThan(512), $"Missing lit scene at tick {tick}");
    // Ivory at 86% opacity over any background. The world tint changes between
    // these two frames, but must never be applied to the HUD.
    var marks = Enumerable.Range(18, 6).Select(y => (X: 320, Y: y)).ToList();
    foreach (var (x, dx) in new[] { (18, 1), (621, -1) })
        foreach (var (y, dy) in new[] { (18, 1), (341, -1) })
            for (var i = 1; i <= 12; i++)
            {
                marks.Add((x + dx * i, y));
                marks.Add((x, y + dy * i));
            }
    int[] ivory = [255, 241, 206];
    foreach (var (x, y) in marks)
    {
        var (r, g, b) = image.Pixel(x, y);
        int[] rgb = [r, g, b];
        Check.That(ivory.Zip(rgb).All(p => .86 * p.First - 3 <= p.Second && p.Second <= .86 * p.First + .14 * 255 + 3), (tick, x, y, r, g, b));
    }
    return interior;
}
