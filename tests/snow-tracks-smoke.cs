// Check the tracks of a walker and a cart in snow on the desktop and in the browser: prints where they were pressed and
// nowhere else, none on the table above them, new snow that fills them until they are gone, and equal frames after a seek.
// Usage: dotnet run tests/snow-tracks-smoke.cs -- [--out NEW_DIRECTORY]
// CI weather: Press feet and wheels into snow and let new snow fill the tracks on both backends
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 480, Height = 270, Pixels = Width * Height;
const int Above = 0, Plain = 1, Early = 2, Filling = 3, FillingPlain = 4, Filled = 5, FilledPlain = 6, Seek = 7;
// View, tick and options. Option 1 leaves the tracks out.
int[][] frames =
[
    [1, 2300, 0], [1, 2300, 1], [1, 1420, 0], [1, 3000, 0], [1, 3000, 1], [1, 3700, 0], [1, 3700, 1], [1, 2300, 0], [2, 2300, 0],
];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "snow-tracks-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-snow-tracks-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "snow-tracks", web: false);
    var lines = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(600), [$"{Width}", $"{Height}", "standard", .. frames.Select(f => string.Join(",", f))]));
    var desktop = Verify("desktop", lines, false, native, output);
    RenderProbe.Build(browser, "snow-tracks", web: true);
    var page = new { width = Width, height = Height, frames, quality = "standard" };
    var web = Verify("web", [.. (await RenderProbe.WebGpu(browser, "clouds", [("tracks", page)]))["tracks"]!.AsArray().Select(r => r!)], true, native, output);
    var worst = 0;
    for (var n = 0; n < frames.Length; n++)
    {
        var over = desktop[n].CountPixelsDifferingBy(web[n], 8);
        Check.That(over <= Pixels / 50, ("desktop against web", n, over));
        worst = Math.Max(worst, over);
    }
    Console.WriteLine($"desktop and web agree: at most {worst} pixels per frame differ by more than 8/255");
});

static double Apart(Rgb a, Rgb b, int p) => Enumerable.Range(0, 3).Max(c => Math.Abs(a.Pixels[3 * p + c] - (double)b.Pixels[3 * p + c]));

List<Rgb> Verify(string name, JsonNode[] results, bool web, string folder, string? output)
{
    Check.Equal(frames.Length, results.Length);
    var images = results.Select((r, n) => RenderProbe.Frame(r, web, Path.Combine(folder, $"{n}.png"), output, $"{name}-{n:00}")).ToArray();
    Check.That(images[Above].Pixels.AsSpan().SequenceEqual(images[Seek].Pixels), (name, "seek"));

    // The view from above shows 13.86 units from top to bottom.
    int[] Marks(int with, int without) => [.. Enumerable.Range(0, Pixels).Where(p => Apart(images[with], images[without], p) > 8)];
    static (double X, double Z) Place(int p) => ((p % Width + .5 - Width / 2.0) * 13.86 / Height, (p / Width + .5 - Height / 2.0) * 13.86 / Height);
    static bool Wheel(double x) => Math.Abs(Math.Abs(x + 3) - .6) < .15;
    static bool Foot(double z) => Math.Abs(z - 1) < .28;
    // The table top is nearer to the camera, so it covers more than its own 2.4 by 1.6 units.
    static bool Table(double x, double z) => x is > 2.05 and < 4.5 && z is > .3 and < 1.85;
    var pressed = Marks(Above, Plain);
    int wheels = pressed.Count(p => Wheel(Place(p).X)), feet = pressed.Count(p => !Wheel(Place(p).X) && Foot(Place(p).Z));
    int table = pressed.Count(p => Table(Place(p).X, Place(p).Z)), stray = pressed.Length - wheels - feet;
    Check.That(wheels > 1000 && feet > 60 && stray == 0 && table == 0, (name, "tracks", wheels, feet, stray, table));

    // Before the cart came there were only the first five steps.
    var early = Marks(Early, Plain).Select(Place).ToArray();
    Check.That(early.Length > 15 && early.All(at => Foot(at.Z) && at.X < -2.7), (name, "early", early.Length));

    // Half a cover of new snow leaves shallower tracks, and a full one leaves none.
    double Strength(int with, int without) => Enumerable.Range(0, Pixels).Sum(p => Apart(images[with], images[without], p));
    double fresh = Strength(Above, Plain), filling = Strength(Filling, FillingPlain);
    Check.That(filling < fresh * .7 && filling > fresh * .1, (name, "filling", fresh, filling));
    Check.That(images[Filled].Pixels.AsSpan().SequenceEqual(images[FilledPlain].Pixels), (name, "filled"));
    Console.WriteLine($"{name}: {wheels} pixels of wheel tracks, {feet} of footprints, none elsewhere; "
        + $"half a cover of new snow leaves {filling / fresh:P0} of them and a full cover nothing");
    return [.. images];
}
