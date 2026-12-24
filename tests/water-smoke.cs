// Draw a beach, a river and the sea on the desktop and in the browser: the shore at low and high tide, the view from
// under water with the window to the sky, the waterline across the screen, rapids, and a crate, a boat and a splash. Then
// compare the tracks of those three without graphics, at 30, 60 and 144 frames per second and in the browser.
// Usage: dotnet run tests/water-smoke.cs -- [--out NEW_DIRECTORY]
// CI weather: Compare a beach at low and high tide, a river, the view under water and floating bodies at several frame rates on Vulkan and in the browser
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 320, Height = 200;
// View, tick, tide in hundredths and options. See the fixture.
(string Name, int[] Frame)[] frames =
[
    ("low", [0, 90, -60, 0]), ("high", [0, 90, 60, 0]), ("dry", [0, 90, -60, 1]),
    ("window", [1, 90, 20, 0]), ("waterline", [2, 90, 20, 0]), ("rapids", [3, 90, 20, 0]), ("rapids-later", [3, 105, 20, 0]),
    ("floating", [4, 140, 20, 0]), ("floating-dry", [4, 140, 20, 1]), ("under", [5, 140, 20, 0]), ("under-dry", [5, 140, 20, 1]),
    ("low-again", [0, 90, -60, 0]), ("widening", [6, 90, 0, 0]), ("widening-dry", [6, 90, 0, 1])
];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "water-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-water-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "water", web: false);
    var tracks = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(240),
        [$"{Width}", $"{Height}", .. frames.Select(f => string.Join(",", f.Frame))]))[0].AsArray().Select(t => (string)t!).ToArray();
    var desktop = frames.Select((f, i) => (f.Name, Image: RenderProbe.Frame(new JsonObject(), false, Path.Combine(native, $"{i}.png"), output, "native-" + f.Name)))
        .ToDictionary(p => p.Name, p => p.Image);
    foreach (var track in tracks) Check.Equal(tracks[0], track);
    Verify("desktop", desktop);

    RenderProbe.Build(browser, "water", web: true);
    var result = (await RenderProbe.WebGpu(browser, "water", [("beach", new { width = Width, height = Height, frames = frames.Select(f => f.Frame) })]))["beach"]!;
    Check.Equal(tracks[0], (string)result["track"]!);
    var web = frames.Select((f, i) => (f.Name, Image: RenderProbe.Frame(result["frames"]![i]!, true, "", output, "web-" + f.Name)))
        .ToDictionary(p => p.Name, p => p.Image);
    Verify("browser", web);
    foreach (var (name, _) in frames)
    {
        double difference = Difference(desktop[name], web[name]);
        Check.That(difference < 3, $"{name}: the desktop and the browser differ by {difference:0.00} of 255 on average");
    }
    Console.WriteLine($"{frames.Length} frames agree on both hosts, and the crate, the boat and the splash end alike at every frame rate");
    Console.WriteLine(tracks[0].Split('\n')[^1]);
});

static void Verify(string host, Dictionary<string, Rgb> shots)
{
    // The view from above spans 14 units along X. Find where the sand gives way to blue water along the middle row.
    int low = Edge(shots["low"]), high = Edge(shots["high"]);
    Check.That(high < low - 20 && low < Width - 10 && high > 5, (host, "waterlines", low, high));
    Check.That(shots["low"].SameAs(shots["low-again"]), (host, "the same tick drew another picture"));

    // Snell's window: the blue sky shows overhead, and around it the surface mirrors the green water below.
    var window = shots["window"];
    double middle = Blue(Mean(window, Width / 2 - 20, Height / 2 - 20, 40, 40)), rim = Blue(Mean(window, 0, 0, 30, 30)), other = Blue(Mean(window, Width - 30, Height - 30, 30, 30));
    Check.That(middle > 1.12 * Math.Max(rim, other), (host, "window", middle, rim, other));

    // Air above and water below on one screen.
    var split = shots["waterline"];
    var (top, bottom) = (Mean(split, 0, 0, Width, 40), Mean(split, 0, Height - 40, Width, 40));
    Check.That(top[2] > 120 && bottom[0] < .7 * bottom[2] && top[0] > 1.3 * bottom[0], (host, "waterline", string.Join(" ", top), string.Join(" ", bottom)));

    // The current moves the foam.
    Check.That(shots["rapids"].CountChanged(shots["rapids-later"], 12) > Width * Height / 20, (host, "the river stands still"));
    // Red light fades first under water.
    var (wet, dry) = (Mean(shots["under"], 0, 0, Width, Height), Mean(shots["under-dry"], 0, 0, Width, Height));
    Check.That(wet[0] / wet[2] < .6 * dry[0] / dry[2], (host, "absorption", string.Join(" ", wet), string.Join(" ", dry)));
    // The river fills its bed from bank to bank while that widens from 3 to 12 units. Clear water at the edge can look dry
    // for a few pixels, but a mesh of one width would miss the bank by 27.
    var (narrow, wide, gap) = (0.0, 0.0, 0);
    for (int x = 0; x < Width; x++)
    {
        var rows = Enumerable.Range(0, Height).Where(y => Apart(shots["widening"].Pixel(x, y), shots["widening-dry"].Pixel(x, y)) > 4).ToArray();
        Check.That(rows.Length > 0, (host, "no water in the widening river", x));
        gap = Math.Max(gap, rows.Zip(rows.Skip(1), (a, b) => b - a - 1).Max());
        if (x < 40) narrow += (rows[^1] - rows[0] + 1) / 40.0;
        if (x >= Width - 40) wide += (rows[^1] - rows[0] + 1) / 40.0;
    }
    Console.WriteLine($"{host}: the widening river is {narrow:0} pixels wide at one end and {wide:0} at the other, with gaps of up to {gap}");
    Check.That(wide / narrow is > 3.4 and < 4.6 && gap <= 8, (host, "widening", narrow, wide, gap));
    Check.That(shots["floating"].CountChanged(shots["floating-dry"], 12) > Width * Height / 4, (host, "no water around the crate"));
    Console.WriteLine($"{host}: waterline at column {low} at low and {high} at high tide, blue against green {middle:0.00} in the window and {rim:0.00} around it");

    static double Blue(double[] c) => c[2] / Math.Max(c[1], 1);
}

static int Apart((byte R, byte G, byte B) a, (byte R, byte G, byte B) b) => Math.Max(Math.Abs(a.R - b.R), Math.Max(Math.Abs(a.G - b.G), Math.Abs(a.B - b.B)));

static int Edge(Rgb image)
{
    for (int x = 0; x < Width - 8; x++)
    {
        var c = Mean(image, x, Height / 2 - 30, 8, 60);
        if (c[2] > c[0]) return x;
    }
    return Width;
}

static double[] Mean(Rgb image, int x0, int y0, int width, int height)
{
    var sum = new double[3];
    for (int y = y0; y < y0 + height; y++)
        for (int x = x0; x < x0 + width; x++)
            for (int k = 0; k < 3; k++) sum[k] += image.Pixels[(y * Width + x) * 3 + k];
    return [.. sum.Select(s => Math.Round(s / (width * height), 1))];
}

static double Difference(Rgb a, Rgb b)
{
    double sum = 0;
    for (var i = 0; i < a.Pixels.Length; i++) sum += Math.Abs(a.Pixels[i] - b.Pixels[i]);
    return sum / a.Pixels.Length;
}
