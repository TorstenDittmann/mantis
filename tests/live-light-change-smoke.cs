// Break and restore the wall between a dark room and a lit one, switch the lamp and roll a crate on the desktop and in
// the browser. Checks how fast live light follows, that it settles where a bake does, that the closed room stays dark,
// that a rolling crate does not make the picture flicker and that a seek repeats a tick.
// Usage: dotnet run tests/live-light-change-smoke.cs -- [--out NEW_DIRECTORY]
// CI physics: Break and restore a wall, switch a lamp and roll a crate and check how fast live light follows
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 160, Height = 100;
const int Day = 0, Standing = 2, Breached = 3, Baked = 1, Live = 2;
// From the dark room toward the panel, and from the lit one.
double[] dark = [-3.7, 1.8, 2.1, -.5, .9, -1.2], lit = [3.6, 1.8, 2.1, .5, .9, -1.2];
var shots = new List<double[]>();
int bakedDark = Add(dark, Standing, Baked, 0), bakedOpen = Add(dark, Breached, Baked, 0);
// One shot per tick. The panel stands for five ticks, is gone for sixty and stands again.
int breach = shots.Count + 5, restore = breach + 60, bright = restore + 60;
for (int tick = 0; tick < 125; tick++) Add(dark, tick is >= 5 and < 65 ? Breached : Standing, Live, tick);
// The lamp goes out and comes back.
for (int tick = 0; tick <= 60; tick++) Add(lit, Standing, Live, 200 + tick, lamp: tick is >= 1 and < 31 ? 0 : 1);
// A crate rolls all the time.
int rolling = shots.Count;
for (int tick = 0; tick < 40; tick++) Add(dark, Breached, Live, 400 + tick, crate: 2 + .01 * tick);
// A seek back into the breach draws it settled, and again after a detour.
int seek = shots.Count;
Add(dark, Breached, Live, 40);
Add(dark, Standing, Live, 90);
Add(dark, Breached, Live, 40);
// Only the desktop reports probe updates for the final sequence.
int shared = shots.Count;
// The sun crawls over the yard, a degree a second, once the light has settled.
int crawl = shots.Count + 60;
for (int tick = -60; tick < 90; tick++) Add(lit, Day, Live, 600 + tick, lamp: 1 + Math.Max(tick, 0) * 3e-4);

int Add(double[] camera, int place, int light, int tick, double lamp = 1, double crate = 0)
{
    shots.Add([.. camera, place, light, tick, (double)Width / Height, lamp, crate]);
    return shots.Count - 1;
}

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "live-light-change-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-live-change-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "live-light", web: false);
    var lines = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(180),
        [Width.ToString(), Height.ToString(), .. shots.Select(r => JsonSerializer.Serialize(r))]));
    var first = Verify("desktop", lines, native, output, web: false);

    RenderProbe.Build(browser, "live-light", web: true);
    var request = new
    {
        width = Width, height = Height, shots = shots.Take(shared),
        bakes = new[] { "day", "night", "standing", "breached" }
            .Select(n => Convert.ToBase64String(File.ReadAllBytes(Path.Combine(native, n + ".mlight")))).ToArray()
    };
    var results = (await RenderProbe.WebGpu(browser, "live-light", [("room", request)]))["room"]!.AsArray().Select(r => r!).ToArray();
    var second = Verify("browser", results, browser, output, web: true);
    var worst = 0;
    for (var i = 0; i < shared; i++) worst = Math.Max(worst, first[i].CountPixelsDifferingBy(second[i], 6));
    Check.That(worst <= Width * Height / 100, worst);
    Console.WriteLine($"Desktop and browser agree on every shared tick. At most {worst} of {Width * Height} pixels differ by more than 6/255");
});

Rgb[] Verify(string host, JsonNode[] results, string folder, string? output, bool web)
{
    Check.Equal(web ? shared : shots.Count, results.Length);
    bool Keep(int i) => i < 8 || (i - breach) % 15 == 0;
    var views = new Rgb[results.Length];
    for (var i = 0; i < views.Length; i++)
        views[i] = RenderProbe.Frame(results[i], web, Path.Combine(folder, $"{i}.png"), Keep(i) ? output : null, $"{host}-{i}");

    // Nothing leaks through the panel.
    Check.That(views[breach - 1].Pixels.Max() <= 1, (host, "leak", views[breach - 1].Pixels.Max()));
    double full = Light(views[bakedOpen]);
    double[] rise = [.. new[] { 0, 5, 14, 59 }.Select(t => Math.Round(Light(views[breach + t]) / full, 3))];
    double[] fall = [.. new[] { 0, 5, 14, 59 }.Select(t => Math.Round(Light(views[restore + t]) / full, 3))];
    Console.WriteLine($"{host}: share of the baked light 1, 6, 15 and 60 ticks after the panel breaks {string.Join(", ", rise)}, after it returns {string.Join(", ", fall)}");
    Check.That(rise[2] > .9 && Math.Abs(rise[3] - 1) < .05, (host, "breach"));
    Check.That(fall[2] < .1 && fall[3] < .05, (host, "restore"));
    Check.That(High(views[breach + 59], views[bakedOpen]) <= 12, (host, "settled", High(views[breach + 59], views[bakedOpen])));
    Check.That(High(views[bright - 1], views[bakedDark]) <= 1, (host, "restored"));

    double lamp = Light(views[bright]);
    double[] switched = [.. new[] { 15, 30, 45, 60 }.Select(t => Math.Round(Light(views[bright + t]) / lamp, 3))];
    Console.WriteLine($"{host}: share of the light 15 and 30 ticks after the lamp goes out {switched[0]}, {switched[1]}, after it comes back {switched[2]}, {switched[3]}");
    Check.That(switched[0] < .1 && switched[1] < .05 && switched[2] > .9 && Math.Abs(switched[3] - 1) < .05, (host, "lamp"));

    var flicker = Enumerable.Range(rolling + 20, 19).Max(i => High(views[i], views[i + 1]));
    Console.WriteLine($"{host}: 99% of the pixels change by at most {flicker} of 255 from tick to tick while a crate rolls");
    Check.That(flicker <= 6, (host, "flicker", flicker));

    // Probes rest until the sun has moved enough to matter, rather than gather all day long.
    if (!web)
    {
        int busy = Enumerable.Range(crawl, 90).Count(i => (int)results[i]["updates"]! > 0);
        Console.WriteLine($"{host}: probes worked in {busy} of 90 ticks while the sun crawled");
        Check.That(busy is > 0 and <= 60, (host, "crawl", busy));
    }

    Check.That(views[seek].SameAs(views[seek + 2]), (host, "seek"));
    Check.That(High(views[seek], views[breach + 59]) <= 8, (host, "seek", High(views[seek], views[breach + 59])));
    return views;
}

// Mean linear light of a picture.
static double Light(Rgb image) => image.Pixels.Average(c => Math.Pow(c / 255.0, 2.2));

static int High(Rgb a, Rgb b)
{
    var worst = new int[a.Pixels.Length / 3];
    for (var i = 0; i < a.Pixels.Length; i++) worst[i / 3] = Math.Max(worst[i / 3], Math.Abs(a.Pixels[i] - b.Pixels[i]));
    Array.Sort(worst);
    return worst[worst.Length * 99 / 100];
}
