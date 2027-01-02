// Draw a plate a small gap above a floor and compare the pixels that flicker with what SurfaceOverlaps says.
// Usage: dotnet run tests/overlap-smoke.cs
//
// The check must find every gap that loses pixels, from 3 to 1000 units away and at flat and steep angles, and must stay
// silent about gaps a few times wider, so that nobody moves things that are far enough apart.
// CI input: Draw plates close above a floor and find those that flicker from their geometry alone
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using Mantis.TestSupport;

return await Check.Run(() =>
{
    Check.That(args.Length == 0, "usage: overlap-smoke.cs");
    const int frames = 6;
    float[] distances = [3, 20, 100, 1000], angles = [4, 15, 45, 85], gaps = [0, 1e-7f, 3e-7f, 1e-6f, 1e-5f, 1e-4f];
    using var scratch = new RenderProbe.Scratch("mantis-overlap-");
    string folder = Path.Combine(scratch.Path, "native");
    RenderProbe.Build(folder, "overlap", web: false);
    string[] cases = [.. from d in distances from a in angles from g in gaps select FormattableString.Invariant($"{d},{a},{g * d}")];
    var lines = RenderProbe.Lines(RenderProbe.Native(folder, TimeSpan.FromSeconds(300), cases));
    int flickering = 0, silent = 0;
    for (int i = 0; i < lines.Length; i++)
    {
        int lost = 0;
        for (int k = 0; k < frames; k++)
        {
            var picture = Rgb.Load(Path.Combine(folder, $"{i * frames + k}.png"));
            lost = Math.Max(lost, Lost(picture));
        }
        var r = lines[i];
        double distance = (double)r["distance"]!, gap = (double)r["gap"]!;
        bool found = (bool)r["found"]!;
        Console.WriteLine($"distance {distance,4}, angle {(double)r["angle"]!,2}, gap {gap:0.0e0}: {lost} pixels lost, {(found ? "found" : "not found")}");
        if (lost > 0) Check.That(found, r);
        if (lost > 0) flickering++;
        if (gap >= 9e-6 * Math.Max(distance, 30)) Check.That(!found && lost == 0, r);
        if (!found) silent++;
    }
    Check.That(flickering >= 20 && silent >= 16, (flickering, silent));
    Console.WriteLine($"{flickering} of {lines.Length} gaps flicker and all were found. {silent} were left alone.");
    return Task.CompletedTask;
});

// Green pixels with the plate on both sides of them in their row.
static int Lost(Rgb picture)
{
    int lost = 0;
    for (int y = 0; y < picture.Height; y++)
    {
        bool Red(int x) => picture.Pixels[3 * (y * picture.Width + x)] > picture.Pixels[3 * (y * picture.Width + x) + 1];
        int first = 0, last = picture.Width - 1;
        while (first < picture.Width && !Red(first)) first++;
        while (last > first && !Red(last)) last--;
        for (int x = first; x < last; x++) if (!Red(x)) lost++;
    }
    return lost;
}
