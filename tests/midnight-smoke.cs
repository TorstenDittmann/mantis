// Usage: dotnet run tests/midnight-smoke.cs -- [EXPORT_FOLDER | --url URL]
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    string[] stages = ["shadow", "views", "opaque", "transparent", "postProcess"];
    var (_, _, views) = await Cinematic.Exercise(args, "Midnight", 720, stages, [0, 300, 540, 720]);
    foreach (var view in views)
    {
        Check.That(view.Image.HasMoreColorsThan(2048), "expected detailed windows and pavement");
        Check.That((int?)view.Profile["liveReflections"]?["faces"] == 1, view.Profile["liveReflections"]);
    }
    var opening = views[0].Image;
    var sign = opening.Crop(130, 50, 400, 132).Colors();
    Check.That(sign.Where(c => c.Key.R > 190 && c.Key.G < 170 && c.Key.B > 130).Sum(c => c.Value) > 100,
        "expected pink tubes above the door");
    var film = views[2].Image.Crop(170, 155, 440, 220).Colors();
    Check.That(film.Where(c => c.Key.G > c.Key.R + 18 && c.Key.G > c.Key.B + 5).Sum(c => c.Value) > 50,
        "expected green interference fringes on the water");
    Check.That(opening.CountChanged(views[1].Image, 20) > 10000, "the camera and taxi should move");
    Check.Equal(0, opening.MaxChannelDifference(views[^1].Image));
    Console.WriteLine("Midnight matched the CPU replay, showed neon, a live mirror and oil, and looped exactly.");
});
