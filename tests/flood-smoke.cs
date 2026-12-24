// Draw a lake that pours through a dam into a lagoon, a boat with and without a hole and a swimmer, on the desktop and in the
// browser. Then compare the tracks of the boat, the swimmer and both waters without graphics, at 30, 60 and 144 frames per
// second and in the browser.
// Usage: dotnet run tests/flood-smoke.cs -- [--out NEW_DIRECTORY]
// CI weather: Pour a lake through a dam, sink a holed boat and send in a swimmer at several frame rates on Vulkan and WebGPU
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 320, Height = 200;
// View, tick, boat and options. See the fixture.
(string Name, int[] Frame)[] frames =
[
    ("fall", [0, 200, 0, 0]), ("fall-dry", [0, 200, 0, 1]), ("fall-later", [0, 206, 0, 0]),
    ("opening", [0, 24, 0, 2]), ("opening-later", [0, 42, 0, 2]), ("opening-dry", [0, 42, 0, 1]),
    ("lake", [3, 200, 0, 0]), ("lake-dry", [3, 200, 0, 1]),
    ("whole", [2, 600, 0, 0]), ("whole-dry", [2, 600, 0, 1]), ("holed", [2, 600, 1, 0]), ("holed-dry", [2, 600, 1, 1]),
    ("swimmer", [4, 370, 0, 0]), ("fall-again", [0, 200, 0, 0])
];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "flood-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-flood-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "flood", web: false);
    var tracks = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(240),
        [$"{Width}", $"{Height}", .. frames.Select(f => string.Join(",", f.Frame))]))[0].AsArray().Select(t => (string)t!).ToArray();
    Check.Equal(4, tracks.Length);
    foreach (var track in tracks) Check.Equal(tracks[0], track);
    foreach (var word in (string[])["StartedSwimming", "Dived", "Surfaced", "Left"]) Check.That(tracks[0].Split('\n')[^1].Contains(word), $"the swimmer has no {word}: {tracks[0].Split('\n')[^1]}");
    var desktop = frames.Select((f, i) => (f.Name, Image: RenderProbe.Frame(new JsonObject(), false, Path.Combine(native, $"{i}.png"), output, "native-" + f.Name)))
        .ToDictionary(p => p.Name, p => p.Image);
    Verify("desktop", desktop);

    RenderProbe.Build(browser, "flood", web: true);
    var result = (await RenderProbe.WebGpu(browser, "flood", [("dam", new { width = Width, height = Height, frames = frames.Select(f => f.Frame) })]))["dam"]!;
    Check.Equal(tracks[0], (string)result["track"]!);
    var web = frames.Select((f, i) => (f.Name, Image: RenderProbe.Frame(result["frames"]![i]!, true, "", output, "web-" + f.Name)))
        .ToDictionary(p => p.Name, p => p.Image);
    Verify("browser", web);
    foreach (var (name, _) in frames)
    {
        double difference = Difference(desktop[name], web[name]);
        Check.That(difference < 3, $"{name}: the desktop and the browser differ by {difference:0.00} of 255 on average");
    }
    Console.WriteLine($"{frames.Length} frames agree on both hosts, and the sinking boat, the swimmer and both waters end alike at every frame rate");
    Console.WriteLine(tracks[0].Split('\n')[^2]);
    Console.WriteLine(tracks[0].Split('\n')[^1]);
});

static void Verify(string host, Dictionary<string, Rgb> shots)
{
    Check.That(shots["fall"].SameAs(shots["fall-again"]), (host, "the same tick drew another picture"));
    // White water hangs before the dark dam, and it moves.
    double wet = Light(Mean(shots["fall"], 130, 95, 70, 40)), dry = Light(Mean(shots["fall-dry"], 130, 95, 70, 40));
    Check.That(wet > dry + 60, (host, "no fall before the dam", wet, dry));
    int moved = Changed(shots["fall"], shots["fall-later"], 120, 70, 90, 80);
    Check.That(moved > 90 * 80 / 5, (host, "the fall stands still", moved));

    // After the sluice opens, the front of the water comes down along the dam.
    int early = Front(shots["opening"], shots["opening-dry"]), late = Front(shots["opening-later"], shots["opening-dry"]);
    Check.That(late > early + 15, (host, "the front does not fall", early, late));

    // The floor of the sound boat stays dry although it lies below the sea around it. The other one has water in it.
    int sound = Changed(shots["whole"], shots["whole-dry"], 110, 85, 100, 30), holed = Changed(shots["holed"], shots["holed-dry"], 110, 85, 100, 30);
    int around = Changed(shots["whole"], shots["whole-dry"], 0, 0, Width, 40);
    Check.That(sound < 100 * 30 / 20 && holed > 100 * 30 / 5 && around > Width * 40 / 2, (host, "water in the boats", sound, holed, around));

    // Sky, beach and dam fill the rest of this view.
    int lake = shots["lake"].CountChanged(shots["lake-dry"], 12);
    Check.That(lake > Width * Height / 3, (host, "no lake", lake));
    Console.WriteLine($"{host}: fall {wet:0} against {dry:0}, {moved} pixels move, front from row {early} to {late}, {sound} wet pixels in the sound boat and {holed} in the holed one");
}

static double Light(double[] c) => (c[0] + c[1] + c[2]) / 3;

static int Apart((byte R, byte G, byte B) a, (byte R, byte G, byte B) b) => Math.Max(Math.Abs(a.R - b.R), Math.Max(Math.Abs(a.G - b.G), Math.Abs(a.B - b.B)));

static int Changed(Rgb a, Rgb b, int x0, int y0, int width, int height)
{
    int count = 0;
    for (int y = y0; y < y0 + height; y++)
        for (int x = x0; x < x0 + width; x++)
            if (Apart(a.Pixel(x, y), b.Pixel(x, y)) > 12) count++;
    return count;
}

// The lowest row above the lagoon where the middle of the dam shows water.
static int Front(Rgb image, Rgb dry)
{
    for (int y = 145; y > 60; y--)
        if (Changed(image, dry, 125, y, 80, 1) > 16) return y;
    return 60;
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
