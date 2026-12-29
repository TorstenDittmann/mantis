// Usage: dotnet run tests/etch-smoke.cs -- [EXPORT_FOLDER | --url URL]
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    var (_, _, views) = await Cinematic.Exercise(args, "Etch", 840,
        ["shadow", "opaque", "postProcess"], [0, 180, 420, 840]);
    var cover = views[0].Image;
    var sketch = views[1].Image;
    var flight = views[2].Image;
    Check.That(views[1].Profile["effects"]!.AsArray().Any(e => (string?)e == "flowXdog"), views[1].Profile);
    Check.That(!views[2].Profile["effects"]!.AsArray().Any(e => (string?)e == "flowXdog"), views[2].Profile);
    Check.That(cover.CountChanged(sketch, 24) > 60000, "the cover should open");
    Check.That(sketch.CountChanged(flight, 24) > 30000, "the mechanism should lift off the page");
    var ink = sketch.Crop(160, 95, 320, 160).Colors();
    Check.That(ink.Where(p => p.Key.R < 85 && p.Key.G < 85 && p.Key.B < 85).Sum(p => p.Value) > 1500,
        "expected dark ink in the drawing");
    var colors = flight.Crop(120, 40, 400, 245).Colors();
    Check.That(colors.Where(p => p.Key.B > 110 && p.Key.B > p.Key.R + 65).Sum(p => p.Value) > 750,
        "expected blue enamel in the wings");
    Check.That(colors.Where(p => p.Key.R > 190 && p.Key.R > p.Key.B + 110).Sum(p => p.Value) > 500,
        "expected brass gears and ribs");
    Check.Equal(0, cover.MaxChannelDifference(views[^1].Image));
    Console.WriteLine("Etch matched the CPU replay, opened on the ink study, took flight in color and looped exactly.");
});
