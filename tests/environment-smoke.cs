// Rotate a known light past chrome, satin metal and matte clay in SDL and the browser.
// Usage: dotnet run tests/environment-smoke.cs -- [--out NEW_DIRECTORY]
// CI lighting: Check image-based lighting across polished, rough and matte surfaces
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 432, Height = 156;
const long MapBytes = 6 * 8 * (24 + 2) * (24 + 2) * 8;
const double Turn = .95;
// A negative intensity asks the fixture to remove the environment. Zero keeps
// the map bound and removes indirect light, including the fallback ambient.
// Ten more turns the reflections off and keeps the diffuse light.
(string Name, double Rotation, double Power)[] shots =
[
    ("initial", 0, -1), ("west", -Turn, 1), ("front", 0, 1), ("east", Turn, 1),
    ("dim", Turn, .25), ("black", Turn, 0), ("dull", Turn, 11), ("back", -Turn, 1), ("off", 0, -1),
    ("reload", -Turn, 1), ("end", 0, -1),
];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "environment-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-environment-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "environment", web: false);
    var stats = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(90),
        [Width.ToString(), Height.ToString(), .. shots.Select(s => FormattableString.Invariant($"{s.Rotation},{s.Power}"))]));
    var first = Verify(native, stats, output, web: false);
    RenderProbe.Build(browser, "environment", web: true);
    var request = new { width = Width, height = Height, shots = shots.Select(s => new[] { s.Rotation, s.Power }).ToArray() };
    var results = (await RenderProbe.WebGpu(browser, "environment", [("studio", request)]))["studio"]!.AsArray().Select(r => r!).ToArray();
    var second = Verify(browser, results, output, web: true);
    // The browser runs the same renderer, so its counters match the desktop's shot by shot.
    for (var i = 0; i < shots.Length; i++)
        Check.That(JsonNode.DeepEquals(results[i], stats[i]), (i, results[i].ToJsonString(), stats[i].ToJsonString()));
    var worst = 0;
    foreach (var (shot, image) in first)
    {
        // Lavapipe and SwiftShader may cover a silhouette pixel differently. Allow a few such pixels.
        var strays = image.CountPixelsDifferingBy(second[shot], 3);
        worst = Math.Max(worst, strays);
        Check.That(strays <= 16, (shot, strays));
    }
    Console.WriteLine($"SDL and web passed {shots.Length} frames, {MapBytes} environment bytes, at most {worst} pixels differ by more than 3/255");
});

// Inspect the interior of a ball with a projected radius of 48 pixels.
// Find the centroid and area of the lobe at half its peak contrast.
static (double X, double Y, int High, int Area) Highlight(Rgb image, int center)
{
    var luma = image.Luma();
    var samples = new List<(double X, double Y, int V)>();
    for (var y = -41; y < 41; y++)
        for (var x = -41; x < 41; x++)
            if ((x + .5) * (x + .5) + (y + .5) * (y + .5) < 41 * 41)
                samples.Add((x + .5, y + .5, luma.Pixels[(71 - y) * luma.Width + center + x]));
    int low = samples.Min(s => s.V), high = samples.Max(s => s.V);
    Check.That(high - low > 40, (center, low, high));
    var lit = samples.Where(s => s.V >= (low + high) / 2.0).ToArray();
    return (lit.Average(s => s.X), lit.Average(s => s.Y), high, lit.Length);
}

// For a polished sphere the normal at the highlight bisects the viewing
// and incoming directions. Predict the screen offset independently of the atlas.
static (double X, double Y) Mirror(double angle)
{
    double[] eye = [3, -.125, 80];
    double[] light = [.96 * Math.Sin(angle), .28, .96 * Math.Cos(angle)];
    var length = Math.Sqrt(eye.Sum(v => v * v));
    var half = light.Zip(eye, (l, v) => l + v / length).ToArray();
    var norm = Math.Sqrt(half.Sum(v => v * v));
    return (48 * half[0] / norm, 48 * half[1] / norm);
}

static void Light(Dictionary<string, Rgb> views, string host)
{
    var centers = new List<(double Chrome, double Satin)>();
    foreach (var (shot, angle) in new[] { ("west", -Turn), ("front", 0d), ("east", Turn) })
    {
        var chrome = Highlight(views[shot], 72);
        var satin = Highlight(views[shot], 216);
        var (x, y) = Mirror(angle);
        Check.That(Math.Sqrt((chrome.X - x) * (chrome.X - x) + (chrome.Y - y) * (chrome.Y - y)) < 4, (host, shot, chrome, (x, y)));
        Check.That(chrome.High > 200 && chrome.High > satin.High + 15, (host, shot, chrome, satin));
        Check.That(satin.Area > 2 * chrome.Area, (host, shot, chrome, satin));
        centers.Add((chrome.X, satin.X));
        Console.WriteLine($"{host} {shot} mirror offset ({chrome.X:0.0}, {chrome.Y:0.0}) px, chrome/satin half-peak areas {chrome.Area}/{satin.Area} px");
    }
    Check.That(centers[2].Satin - centers[0].Satin > 16, (host, string.Join(" ", centers)));

    // A fluted dielectric vessel gets a broad diffuse response on each side.
    double Clay(string shot, int x) => views[shot].Crop(x, 63, x + 16, 91).Luma().Mean();
    foreach (var (near, far, x) in new[] { ("west", "east", 338), ("east", "west", 366) })
    {
        var gain = Clay(near, x) - Clay(far, x);
        Check.That(gain > 12, (host, near, "diffuse response", gain));
    }
    Check.That(Clay("east", 366) > Clay("dim", 366) + 15, host);
    Check.That(Clay("initial", 366) > 20 && Clay("black", 366) < 1, host);
    // Without reflections the metals go dark, and the clay keeps nearly all of its light.
    double Chrome(string shot) => views[shot].Crop(42, 41, 102, 101).Luma().Mean();
    Check.That(Chrome("east") > 20 && Chrome("dull") < 1, (host, "reflections", Chrome("east"), Chrome("dull")));
    Check.That(Clay("east", 366) - Clay("dull", 366) is >= 0 and < 12, (host, "clay", Clay("east", 366), Clay("dull", 366)));
    foreach (var (original, repeats) in new[] { ("west", new[] { "back", "reload" }), ("initial", new[] { "off", "end" }) })
        foreach (var repeat in repeats)
            Check.That(views[original].SameAs(views[repeat]), (host, original, repeat));
}

Dictionary<string, Rgb> Verify(string folder, JsonNode[] results, string? output, bool web)
{
    var host = web ? "web" : "sdl";
    var live = false;
    var views = new Dictionary<string, Rgb>();
    Check.Equal(shots.Length, results.Length);
    for (var i = 0; i < shots.Length; i++)
    {
        var ((shot, _, intensity), data) = (shots[i], results[i]);
        var image = RenderProbe.Frame(data, web, Path.Combine(folder, $"{i}.png"), output, $"{host}-{shot}");
        var active = intensity >= 0;
        var added = active && !live;
        live = active;
        Check.That((string?)data["hdr"] == "active" && (long)data["bytes"]! == (active ? MapBytes : 0), (host, shot, data.ToJsonString()));
        // The first frame also uploads geometry and a white texel, both immutable.
        if (i > 0)
            Check.That((long)data["upload"]! == (added ? MapBytes : 0), (host, shot, data.ToJsonString()));
        if (web)
        {
            Check.That((int)data["maps"]! == (live ? 1 : 0), (shot, data.ToJsonString()));
            data.AsObject().Remove("maps");
        }
        Check.That(image.Width == Width && image.Height == Height, (host, shot));
        views[shot] = image;
    }
    Light(views, host);
    return views;
}
