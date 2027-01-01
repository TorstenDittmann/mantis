// Compare temporal upscaling with native resolution and plain stretching on moving foliage, particles, silhouettes and a HUD.
//
// The fixture moves everything and the camera at once. Every picture is compared with a 4 x 4 supersampled one of the
// same tick. The test reports for each part of the picture the mean error, the flicker, which is the error in the change
// from one frame to the next, and the trail, which is the largest error where the reference shows only the plain wall.
// The HUD must equal the one at native resolution. The test also follows the error after a camera cut and checks that a run that never saw the frames before the cut is the same.
// Usage: dotnet run -c Release tests/upscale-smoke.cs -- [--out NEW_DIRECTORY]
// CI post -c Release: Compare temporal upscaling with native resolution on moving foliage, particles, edges and a HUD on Vulkan and in the browser
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 384, Height = 216, Samples = 4;
// Ticks of the scene clock: history settles from Start, pictures count from Measured and the camera cuts at Cut.
const int Start = 130, Measured = 150, Cut = 160, End = 172;
string[] areas = ["grass", "leaves", "particles", "silhouettes"];
float[] scales = [.75f, .6667f, .5f];

var modes = new List<Mode> { new("native", 1, false) };
foreach (var scale in scales)
    modes.AddRange([new($"stretch-{scale * 100:0}", scale, false), new($"upscale-{scale * 100:0}", scale, true)]);

var shots = new List<(string Mode, int Time, JsonObject Json)>();
void Add(string mode, int time, float? feedback, float scale, bool upscale, bool reset, bool capture, int samples = 1) =>
    shots.Add((mode, time, new JsonObject
    {
        ["Time"] = time, ["Feedback"] = feedback, ["Scale"] = scale, ["Upscale"] = upscale, ["Cut"] = time < Cut ? 0 : 1,
        ["Reset"] = reset, ["Capture"] = capture, ["Width"] = Width * samples, ["Height"] = Height * samples
    }));
foreach (var mode in modes)
{
    for (var time = Start; time < End; time++) Add(mode.Name, time, .9f, mode.Scale, mode.Upscale, time == Start, time >= Measured);
    for (var time = Cut; time < End; time++) Add(mode.Name + "-fresh", time, .9f, mode.Scale, mode.Upscale, time == Cut, true);
}
for (var time = Measured; time < End; time++) Add("reference", time, null, 1, false, false, true, Samples);
var index = shots.Select((s, i) => ((s.Mode, s.Time), i)).ToDictionary(p => p.Item1, p => p.i);
var study = new JsonObject { ["Shots"] = new JsonArray([.. shots.Select(s => s.Json)]) };

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "upscale-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-upscale-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "upscale", web: false);
    var lines = RenderProbe.Lines(RenderProbe.NativeWithInput(native, TimeSpan.FromSeconds(300), study.ToJsonString()));
    Verify("desktop", lines, native, output);
    RenderProbe.Build(browser, "upscale", web: true);
    var page = await RenderProbe.WebGpu(browser, "upscale", [("browser", new JsonObject { ["study"] = study.DeepClone() })]);
    Verify("browser", [.. page["browser"]!.AsArray().Select(f => f!)], null, output);
});

void Verify(string host, JsonNode[] frames, string? native, string? output)
{
    Check.Equal(shots.Count, frames.Length);
    var images = new Rgb?[frames.Length];
    Parallel.For(0, frames.Length, i =>
    {
        if (!(bool)shots[i].Json["Capture"]!) return;
        var image = RenderProbe.Frame(frames[i], native is null, native is null ? "" : Path.Combine(native, $"{i}.png"), null, "");
        if (shots[i].Mode == "reference") image = Shrink(image);
        images[i] = image;
        if (output is not null) File.WriteAllBytes(Path.Combine(output, $"{host}-{shots[i].Mode}-{shots[i].Time}.png"), image.Png());
    });
    JsonNode Report(string mode, int time) => frames[index[(mode, time)]];
    Rgb Image(string mode, int time) => images[index[(mode, time)]]!;
    (int Left, int Top, int Right, int Bottom) Bounds(string area, int time)
    {
        var box = Report("native", time)["Areas"]!.AsArray().Single(a => (string)a!["Name"]! == area)!;
        return ((int)box["Left"]!, (int)box["Top"]!, (int)box["Right"]!, (int)box["Bottom"]!);
    }

    var plain = Enumerable.Range(Measured, End - Measured).ToDictionary(t => t, t => Plain(Image("reference", t)));
    // The most that a picture may be off the plain wall, in 8-bit steps.
    const int Ghost = 8;
    Console.WriteLine($"{host}: mean error, flicker and largest trail in 8-bit steps");
    var measured = new Dictionary<(string, string), Result>();
    foreach (var mode in modes)
    {
        for (var time = Start; time < End; time++)
        {
            var report = Report(mode.Name, time);
            Check.Equal(mode.Upscale, (bool)report["Upscaled"]!);
            Check.Equal((int)MathF.Round(Width * mode.Scale), (int)report["RenderWidth"]!);
            Check.Equal(time < Cut ? time - Start : time - Cut, (int)report["Frame"]!);
        }
        var text = new List<string>();
        foreach (var area in areas)
        {
            double error = 0, flicker = 0, trail = 0;
            for (var time = Measured; time < Cut; time++)
            {
                var bounds = Bounds(area, time);
                Rgb picture = Image(mode.Name, time), reference = Image("reference", time);
                error += Mean(bounds, i => Math.Abs(picture.Pixels[i] - reference.Pixels[i]));
                trail = Math.Max(trail, Largest(bounds, picture, reference, plain[time]));
                if (time == Measured) continue;
                Rgb before = Image(mode.Name, time - 1), old = Image("reference", time - 1);
                flicker += Mean(bounds, i => Math.Abs(picture.Pixels[i] - before.Pixels[i] - (reference.Pixels[i] - old.Pixels[i])));
            }
            const int count = Cut - Measured;
            measured[(mode.Name, area)] = new(error / count, flicker / (count - 1), trail);
            text.Add($"{area} {error / count,5:0.00} {flicker / (count - 1),5:0.00} {trail,3:0}");
        }
        Console.WriteLine($"  {mode.Name,-10} {string.Join(" | ", text)}");
    }

    Console.WriteLine($"{host}: mean error of the picture from the cut on, by frame");
    var after = new Dictionary<string, double[]>();
    foreach (var mode in modes)
    {
        after[mode.Name] = [.. Enumerable.Range(Cut, End - Cut).Select(t =>
            Mean((0, 0, Width, Height), i => Math.Abs(Image(mode.Name, t).Pixels[i] - Image("reference", t).Pixels[i])))];
        var leak = Enumerable.Range(Cut, End - Cut).Max(t =>
            Largest((0, 0, Width, Height), Image(mode.Name, t), Image(mode.Name + "-fresh", t)));
        Console.WriteLine($"  {mode.Name,-10} {string.Join(" ", after[mode.Name].Select(e => $"{e,5:0.00}"))}, from before the cut {leak}");
        // Nothing of the first shot stays: the run that never drew it looks the same.
        Check.That(leak == 0, (host, mode.Name, "after the cut", leak));
    }

    foreach (var mode in modes)
    {
        // The HUD is drawn at the output's size after the upscaling.
        foreach (var time in new[] { Measured, Cut, End - 1 })
            foreach (var box in new[] { (8, Height - 24, 104, Height - 8), (Width / 8, Height * 3 / 5, Width * 5 / 8, Height * 3 / 5 + 1) })
                Check.That(Largest(box, Image(mode.Name, time), Image("native", time)) == 0, (host, mode.Name, time, box, "HUD"));
        foreach (var area in areas)
            Check.That(measured[(mode.Name, area)].Trail <= Ghost, (host, mode.Name, area, measured[(mode.Name, area)].Trail));
        if (!mode.Upscale) continue;
        var stretched = mode.Name.Replace("upscale", "stretch");
        foreach (var area in areas)
        {
            Result upscale = measured[(mode.Name, area)], stretch = measured[(stretched, area)], full = measured[("native", area)];
            Check.That(upscale.Error < .95 * stretch.Error && upscale.Flicker < 1.02 * stretch.Flicker, (host, mode.Name, area, upscale, stretch));
            // Three quarters of the resolution is close to all of it. Half of it is not.
            if (mode.Scale == .75f) Check.That(upscale.Error < 1.1 * full.Error, (host, mode.Name, area, upscale, full));
        }
        for (var i = 1; i < End - Cut; i++)
            Check.That(after[mode.Name][i] < after[stretched][i], (host, mode.Name, "frames after the cut", i));
    }
}

static int Largest((int Left, int Top, int Right, int Bottom) bounds, Rgb a, Rgb b, bool[]? mask = null)
{
    var largest = 0;
    for (var y = bounds.Top; y < bounds.Bottom; y++)
        for (var x = bounds.Left; x < bounds.Right; x++)
            if (mask is null || mask[y * Width + x])
                for (var i = (y * Width + x) * 3; i < (y * Width + x) * 3 + 3; i++)
                    largest = Math.Max(largest, Math.Abs(a.Pixels[i] - b.Pixels[i]));
    return largest;
}

// The supersampled picture at the output's size, averaged in linear light.
static Rgb Shrink(Rgb image)
{
    int width = image.Width / Samples, height = image.Height / Samples;
    var linear = Enumerable.Range(0, 256).Select(v => v / 255.0).Select(v => v <= .04045 ? v / 12.92 : Math.Pow((v + .055) / 1.055, 2.4)).ToArray();
    var pixels = new byte[width * height * 3];
    for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
            for (var c = 0; c < 3; c++)
            {
                double sum = 0;
                for (var v = 0; v < Samples; v++)
                    for (var u = 0; u < Samples; u++)
                        sum += linear[image.Pixels[((y * Samples + v) * image.Width + x * Samples + u) * 3 + c]];
                sum /= Samples * Samples;
                pixels[(y * width + x) * 3 + c] = (byte)Math.Round(255 * (sum <= .0031308 ? 12.92 * sum : 1.055 * Math.Pow(sum, 1 / 2.4) - .055));
            }
    return new Rgb(width, height, pixels);
}

// Pixels whose surroundings up to three pixels away show one color.
static bool[] Plain(Rgb image)
{
    var plain = new bool[image.Width * image.Height];
    for (var y = 3; y < image.Height - 3; y++)
        for (var x = 3; x < image.Width - 3; x++)
        {
            var (r, g, b) = image.Pixel(x, y);
            var same = true;
            for (var v = -3; v <= 3 && same; v++)
                for (var u = -3; u <= 3 && same; u++)
                {
                    var (r2, g2, b2) = image.Pixel(x + u, y + v);
                    same = Math.Abs(r - r2) <= 1 && Math.Abs(g - g2) <= 1 && Math.Abs(b - b2) <= 1;
                }
            plain[y * image.Width + x] = same;
        }
    return plain;
}

static double Mean((int Left, int Top, int Right, int Bottom) bounds, Func<int, double> value)
{
    double sum = 0;
    long count = 0;
    for (var y = bounds.Top; y < bounds.Bottom; y++)
        for (var x = bounds.Left; x < bounds.Right; x++)
        {
            for (var c = 0; c < 3; c++) sum += value((y * Width + x) * 3 + c);
            count += 3;
        }
    Check.That(count > 0, bounds);
    return sum / count;
}

record Mode(string Name, float Scale, bool Upscale);
record Result(double Error, double Flicker, double Trail);
