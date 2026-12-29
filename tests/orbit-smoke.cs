// Usage: dotnet run tests/orbit-smoke.cs -- [EXPORT_FOLDER | --url URL]
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    var (_, _, views) = await Cinematic.Exercise(args, "Orbit", 720, ["shadow", "opaque"], [0, 360, 720]);
    var opening = views[0].Image;
    var (r, g, b) = opening.Crop(265, 90, 290, 125).Mean();
    Check.That(r > g && g > b && r > 200, (r, g, b));
    // Sample below the rings, away from the lit bands and the mountains.
    var (red, _, blue) = opening.Crop(385, 170, 402, 185).Mean();
    Check.That(blue > red && red < 170, (red, blue));
    Check.That(opening.CountChanged(views[1].Image, 10) > 5000, "the moving light should shift the bands");
    Check.Equal(0, opening.MaxChannelDifference(views[2].Image));
    Console.WriteLine("Orbit matched the CPU replay, showed warm and cool bands and returned to the opening frame.");
});
