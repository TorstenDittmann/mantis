// Check what an HDR screen gets, on the desktop and in the browser, and edge smoothing in both kinds of output.
// Usage: dotnet run tests/hdr-output-smoke.cs -- [--out NEW_DIRECTORY]
// CI post: Check HDR screen output and edge smoothing
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Runtime.InteropServices;
using Mantis.TestSupport;

const int Width = 320, Height = 192, Peak = 4;
double[] chips = [.05, .18, .4, .8, 1.6, 4, 12, 64];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "hdr-output-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-hdr-output-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "hdr-output", web: false);
    var report = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(180), []))[^1];
    Console.WriteLine(report.ToJsonString());
    byte[] File(string name) => System.IO.File.ReadAllBytes(Path.Combine(native, name));
    byte[] plain = File("plain.rgba"), smooth = File("smooth.rgba"), reference = File("reference.rgba");
    var values = MemoryMarshal.Cast<byte, Half>(File("hdr.rgba16f")).ToArray().Select(v => (float)v).ToArray();
    if (output != null)
        foreach (var (name, pixels) in new[] { ("plain", plain), ("clipped", File("clipped.rgba")), ("smooth", smooth), ("reference", reference) })
            System.IO.File.WriteAllBytes(Path.Combine(output, $"{name}.png"), PngWriter.Encode(Width, Height, pixels));

    Check.That((string?)report["status"] == "active" && (float)report["headroom"]! == Peak, "status");
    Extended(values, plain, "native");
    Check.That(Worst(File("clipped.rgba"), [.. values.Select(v => (byte)Math.Round(255 * Math.Clamp(v, 0, 1)))]) == 0, "clipped");
    // One step of rounding, as eight bits round after every blend.
    foreach (var name in new[] { "eight", "flat", "crowd", "small", "smoothEight" }) Check.That((int)report[name]! <= 2, name);
    Check.That((int)report["smallSmooth"]! < Width * Height * 4 / 1000, "smallSmooth");
    foreach (var name in new[] { "restored", "skipped", "smoothRestored" }) Check.That((bool)report[name]!, name);
    Check.That(report["effects"]!.AsArray().Any(e => (string?)e == "smooth-edges"), "effects");

    // Smoothing brings the bars closer to their exact coverage and leaves the interface and flat areas alone.
    double Error(byte[] picture) => Bars().Average(p => Math.Pow(picture[p * 4] - reference[p * 4], 2));
    double before = Error(plain), after = Error(smooth);
    Console.WriteLine($"bars: mean squared error {before:0.0} plain, {after:0.0} smoothed");
    Check.That(after < before * .5, "smoothing");
    for (int p = 0; p < Width * Height; p++)
        if (p / Width < 32 && !plain.AsSpan(p * 4, 4).SequenceEqual(smooth.AsSpan(p * 4, 4))) throw new CheckFailed($"The interface changed at {p % Width}, {p / Width}.");
    for (int c = 0; c < chips.Length; c++) Check.Equal(plain[At(c)], smooth[At(c)]);

    RenderProbe.Build(browser, "hdr-output", web: true);
    var pages = await RenderProbe.WebGpu(browser, "hdr-output", [("capture", new { window = false }), ("window", new { window = true })],
        Browser.WebGpuArgs);
    var capture = pages["capture"]!;
    byte[] Pixels(System.Text.Json.Nodes.JsonNode? frame) => Convert.FromBase64String((string)frame!["pixels"]!);
    Check.Equal("active", (string?)capture["hdr"]!["status"]);
    Extended([.. capture["hdr"]!["values"]!.AsArray().Select(v => (float)v!)], Pixels(capture["plain"]), "browser");
    // The two software rasterizers place a few edge pixels differently.
    int moved = Pixels(capture["plain"]).Zip(plain, (x, y) => Math.Abs(x - y)).Count(d => d > 2);
    double webBefore = Error(Pixels(capture["plain"])), webAfter = Error(Pixels(capture["smooth"]));
    Console.WriteLine($"browser bars: {webBefore:0.0} plain, {webAfter:0.0} smoothed, {moved} other values than the desktop");
    Check.That(moved < Width * Height * 4 / 1000 && webAfter < webBefore * .5, "browser smoothing");

    // The canvas takes the extended range, shows the standard picture up to white and goes back on another screen.
    var window = pages["window"]!;
    foreach (var (name, status, format, mode) in new[]
        { ("standard", "off", "unorm", "standard"), ("extended", "active", "rgba16float", "extended"), ("moved", "unavailable", "unorm", "standard") })
    {
        var frame = window[name]!;
        Console.WriteLine($"canvas {name}: {frame["status"]} {frame["format"]} {frame["mode"]}");
        Check.That((string?)frame["status"] == status && ((string)frame["format"]!).EndsWith(format) && (string?)frame["mode"] == mode, name);
    }
    float[] Canvas(string name) => [.. window[name]!["values"]!.AsArray().Select(v => (float)v!)];
    float[] low = Canvas("standard"), high = Canvas("extended");
    Check.That(low.SequenceEqual(Canvas("moved")), "moved");
    Check.That(low.Zip(plain, (value, pixel) => Math.Abs(value * 255 - pixel)).Count(d => d > 2) < Width * Height * 4 / 1000, "canvas");
    Extended(high, plain, "canvas");
});

static int Index(int x, int y) => (y * Width + x) * 4;
static int At(int chip) => Index(40 * chip + 20, 176);
static int Worst(byte[] a, byte[] b) => a.Zip(b, (x, y) => Math.Abs(x - y)).Max();
static IEnumerable<int> Bars() => Enumerable.Range(Width * 60, Width * 48);

static double Encode(double x) => x <= .0031308 ? 12.92 * x : 1.055 * Math.Pow(x, 1 / 2.4) - .055;

// The ACES fit up to a half, then a shoulder that leaves it at the same slope and nears the peak.
static double Tone(double x)
{
    static double Aces(double x) => Math.Min(1, x * (2.51 * x + .03) / (x * (2.43 * x + .59) + .14));
    if (x <= .5) return Aces(x);
    double knee = Aces(.5), slope = (Aces(.5 + 1e-6) - Aces(.5 - 1e-6)) / 2e-6, t = (x - .5) * slope / (Peak - knee);
    return Math.Max(Aces(x), knee + (Peak - knee) * t / (1 + t));
}

void Extended(float[] values, byte[] plain, string name)
{
    for (int c = 0; c < chips.Length; c++)
    {
        double expected = Encode(Tone(chips[c])), actual = values[At(c)];
        Console.WriteLine($"{name} chip {chips[c]}: {actual:0.000}, expected {expected:0.000}, standard {plain[At(c)] / 255.0:0.000}");
        Check.That(Math.Abs(actual - expected) < .004, (name, c));
        if (chips[c] <= .5) Check.That(Math.Abs(actual - plain[At(c)] / 255.0) < .004, (name, c, "midtones"));
    }
    // White in the interface stays the white of the desktop.
    Check.That(values[Index(20, 12)] == 1 && plain[Index(20, 12)] == 255, name + " interface");
    Check.That(values.Max() is > 1.5f && values.Max() < Encode(Peak), name + " peak");
}
