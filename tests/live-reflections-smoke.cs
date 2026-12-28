// Check live reflections on the desktop and in the browser: a car and a person pass a polished floor and a puddle.
//
// The mirrored world, drawn in place of the ground, says where each reflection belongs. The shots follow the pair past
// the ground, turn the camera until both are out of the picture, seek, use a small budget, take things away and switch
// HDR, screen reflections and TAA on. They check how old a reflection gets and that the feature costs nothing when off.
// Usage: dotnet run tests/live-reflections-smoke.cs -- [--out NEW_DIRECTORY]
// CI environments: Check that reflections of a passing car and person stay when they leave the picture, on Vulkan and in the browser
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 320, Height = 180, Small = 3;
// Toward the pair, and down at the ground so that both are above the picture.
var toward = new Shot("", [0, 1.7, 3.2], [0, .5, -4]);
var aside = toward with { Eye = [.08, 1.7, 3.12], Target = [.2, .47, -4] };
var down = toward with { Target = [0, -1, 0] };
Shot[] shots =
[
    toward with { Name = "off", Tick = 20, Live = false },
    toward with { Name = "truth", Tick = 20, Live = false, Truth = true },
    down with { Name = "away-off", Tick = 21, Live = false },
    down with { Name = "away-truth", Tick = 21, Live = false, Truth = true },
    .. Enumerable.Range(0, 21).Select(t => toward with { Name = $"play{t}", Tick = t }),
    down with { Name = "away", Tick = 21 },
    down with { Name = "away-seek", Tick = 21, Seek = true },
    down with { Name = "away-again", Tick = 21 },
    // One turn renews scenery and two follow the pair.
    .. Enumerable.Range(0, 24).Select(t => down with { Name = $"small{t}", Tick = 21 + t * .5, Budget = Small }),
    .. Enumerable.Range(0, 6).Select(t => down with { Name = $"stopped{t}", Tick = 21, Budget = Small }),
    down with { Name = "gone", Tick = 21, Car = false, Walker = false },
    .. Enumerable.Range(0, 3).Select(t => down with { Name = $"quiet{t}", Tick = 21, Car = false, Walker = false }),
    down with { Name = "no-post", Tick = 21, Car = false, Walker = false, Post = false },
    down with { Name = "hdr", Tick = 21, Hdr = true },
    down with { Name = "hdr-again", Tick = 21, Hdr = true },
    down with { Name = "screen-first", Tick = 21, Hdr = true, Screen = true, Temporal = true },
    down with { Name = "screen", Tick = 21, Hdr = true, Screen = true, Temporal = true },
    // The mirror of the floor instead of the probe.
    toward with { Name = "mirror", Tick = 20, Mirror = true },
    down with { Name = "mirror-away", Tick = 21, Mirror = true },
    down with { Name = "mirror-hdr", Tick = 21, Mirror = true, Hdr = true },
    // The jitter of TAA is all that moves here.
    .. Enumerable.Range(0, 24).Select(t => down with { Name = $"mirror-still{t}", Tick = 21, Mirror = true, Hdr = true, Screen = true, Temporal = true }),
    // Equal-sized probes keep the atlas layout. Reordering them changes the first reflection.
    down with { Name = "empty-first", Car = false, Walker = false },
    down with { Name = "post-first", Car = false, Walker = false, Budget = 1 },
    down with { Name = "glass-start", Car = false, Walker = false, Post = false, Seek = true },
    .. Enumerable.Range(0, 3).Select(t => down with { Name = $"glass-post{t}", Car = false, Walker = false, Seek = t == 1 }),
    down with { Name = "glass-end", Car = false, Walker = false, Post = false },
    // A mirror that rests in every second frame, while the camera turns and steps aside.
    aside with { Name = "aside-truth", Tick = 20, Live = false, Truth = true },
    aside with { Name = "aside", Tick = 20, Mirror = true },
    toward with { Name = "rest0", Tick = 20, Mirror = true, Every = 2, Seek = true },
    aside with { Name = "rest1", Tick = 20, Mirror = true, Every = 2 },
    aside with { Name = "rest2", Tick = 20, Mirror = true, Every = 2 },
    aside with { Name = "rest3", Tick = 20, Mirror = true, Every = 2, Seek = true },
];
var study = new JsonObject { ["Width"] = Width, ["Height"] = Height, ["Shots"] = new JsonArray([.. shots.Select(s => s.Json())]) };

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "live-reflections-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-live-reflections-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "live-reflections", web: false);
    var results = new Dictionary<string, Dictionary<string, Rgb>>();
    var requests = new List<(string, object?)>();
    foreach (var quality in new[] { "review", "cinematic" })
    {
        var lines = RenderProbe.Lines(RenderProbe.NativeWithInput(native, TimeSpan.FromSeconds(300), study.ToJsonString(), quality));
        Check.Equal(shots.Length, lines.Length);
        // Read the PNGs before the next quality overwrites them.
        results["sdl-" + quality] = Verify([.. lines.Select((l, i) => new Frame(l, File.ReadAllBytes(Path.Combine(native, $"{i}.png"))))],
            "sdl-" + quality, output);
        requests.Add(("web-" + quality, new JsonObject { ["quality"] = quality, ["study"] = study.DeepClone() }));
    }
    RenderProbe.Build(browser, "live-reflections", web: true);
    foreach (var (key, list) in await RenderProbe.WebGpu(browser, "live-reflections", requests))
        results[key] = Verify([.. list!.AsArray().Select(f => new Frame(f!["profile"]!, Convert.FromBase64String((string)f["png"]!)))], key, output);
    foreach (var shot in shots)
    {
        var error = Differences(results["sdl-review"][shot.Name], results["web-review"][shot.Name]).ToArray();
        double high = Quantile(error, .99), mean = error.Average();
        // Both run the same renderer; Lavapipe and SwiftShader still differ at silhouettes.
        Check.That(high <= 12 && mean <= 1.5, ("desktop and browser", shot.Name, high, mean));
    }
    Console.WriteLine("Desktop and browser agree");
});

Dictionary<string, Rgb> Verify(Frame[] frames, string name, string? output)
{
    Check.Equal(shots.Length, frames.Length);
    var images = new Dictionary<string, Rgb>();
    var status = new Dictionary<string, JsonNode?>();
    for (int i = 0; i < shots.Length; i++)
    {
        if (output is not null) File.WriteAllBytes(Path.Combine(output, $"{name}-{shots[i].Name}.png"), frames[i].Png);
        images[shots[i].Name] = Rgb.FromPng(frames[i].Png);
        status[shots[i].Name] = frames[i].Profile["liveReflections"];
    }


    int S(string shot, string key) => (int)status[shot]![key]!;

    // Without a live probe there is nothing to draw or keep.
    foreach (var shot in shots.Where(s => !s.Live))
        Check.That(status[shot.Name] is null && (int?)frames[Array.IndexOf(shots, shot)].Profile["reflectionProbes"] == 0, (name, shot.Name));
    // A new probe and a seek draw everything. Otherwise one face renews its scenery and those with changes follow at once.
    foreach (var shot in new[] { "play0", "away-seek" })
        Check.That(S(shot, "faces") == 6 && S(shot, "scenery") == 6, (name, shot, status[shot]!.ToJsonString()));
    for (int t = 1; t < 21; t++)
        Check.That(S($"play{t}", "faces") is > 1 and <= 6 && S($"play{t}", "scenery") == 1 && S($"play{t}", "age") == 0,
            (name, t, status[$"play{t}"]!.ToJsonString()));

    // The pair is reflected where the mirrored world has it, also when nobody sees the pair itself.
    Check.That(!Red(images["away-off"]).Contains(true) && !Green(images["away-off"]).Contains(true), (name, "the pair is out of the picture"));
    var overlaps = new List<double>();
    foreach (var (live, truth, least) in new[] { ("mirror", "truth", .75), ("rest1", "aside-truth", .75), ("rest2", "aside-truth", .75), ("mirror-away", "away-truth", .75), ("mirror-hdr", "away-truth", .75), ("mirror-still23", "away-truth", .75),
        ("play20", "truth", .7), ("away", "away-truth", .5), ("hdr", "away-truth", .5), ("screen", "away-truth", .5) })
        foreach (var mask in new Func<Rgb, bool[]>[] { Red, Green })
        {
            var (shown, wanted) = (mask(images[live]), mask(images[truth]));
            var overlap = Overlap(shown, wanted);
            var ((x, y), (wantedX, wantedY)) = (Middle(shown), Middle(wanted));
            Check.That(overlap >= least, (name, live, "overlap", overlap));
            Check.That(Math.Abs(x - wantedX) <= 6 && Math.Abs(y - wantedY) <= 8, (name, live, x, y, wantedX, wantedY));
            overlaps.Add(overlap);
        }

    // Each mirror draws one picture, and nothing in it moves while the world stands.
    Check.That(S("mirror", "faces") == 2 && S("mirror", "age") == 0, (name, status["mirror"]!.ToJsonString()));
    var still = Enumerable.Range(17, 6).SelectMany(t => Differences(images[$"mirror-still{t}"], images[$"mirror-still{t + 1}"])).ToArray();
    Check.That(Quantile(still, .999) <= 6, (name, "still", Quantile(still, .999), still.Max()));

    // A mirror that rests draws nothing, and its last picture still fits a camera that has moved.
    Check.Equal((2, 0, 2, 2), (S("rest0", "faces"), S("rest1", "faces"), S("rest2", "faces"), S("rest3", "faces")));
    var rest = Differences(images["rest1"], images["rest2"]).ToArray();
    Check.That(rest.Average() <= .5 && Quantile(rest, .99) <= 12, (name, "resting", Quantile(rest, .99), rest.Average()));
    Console.WriteLine($"{name}: resting {rest.Average():0.000} on average, 1% above {Quantile(rest, .99)}");

    // A seek draws the frame that playing drew, and the next frame does not change it.
    var seek = Differences(images["away"], images["away-seek"]).ToArray();
    // A few edges differ, because a kept picture holds one color for each pixel and not one for each sample.
    // One level apart meant that the faces were lit with the lights and cascades of whatever the main camera saw.
    Check.That(Quantile(seek, .999) == 0 && seek.Average() <= .02, (name, "seek", seek.Max(), seek.Average()));
    var next = Differences(images["away-again"], images["away-seek"]).Max();
    Check.That(next <= 1, (name, "after a seek", next));

    // With a small budget a reflection lags, but never by more frames than the other faces need for their turns.
    int age = 0;
    for (int t = 0; t < 24; t++)
    {
        Check.That(S($"small{t}", "faces") <= Small, (name, t, status[$"small{t}"]!.ToJsonString()));
        age = Math.Max(age, S($"small{t}", "age"));
    }
    Check.That(age is > 0 and <= 3, (name, "age", age));
    var caught = Differences(images["stopped5"], images["away-seek"]).ToArray();
    Check.That(S("stopped5", "age") == 0 && Quantile(caught, .999) <= 2, (name, "catching up", caught.Max()));

    // What is gone leaves its reflection in the same frame. Then only the scenery turn remains.
    Check.That(!Red(images["gone"]).Contains(true) && !Green(images["gone"]).Contains(true), (name, "gone"));
    Check.That(S("quiet2", "faces") == 1, (name, "quiet", status["quiet2"]!.ToJsonString()));
    int post = Blue(images["quiet2"]).Count(p => p), postLeft = Blue(images["no-post"]).Count(p => p);
    Check.That(post > 50 && postLeft == 0, (name, "post", post, postLeft));
    int BluePixels(string shot) => Blue(images[shot]).Count(p => p);
    var order = (BluePixels("empty-first"), BluePixels("post-first"));
    var glass = (BluePixels("glass-start"), BluePixels("glass-post0"), BluePixels("glass-post2"), BluePixels("glass-end"));
    Console.WriteLine($"{name}: blue pixels in probe order {order}, transparent addition and removal {glass}");
    Check.That(order is (0, > 50), (name, "probe order", order));
    Check.That(glass is (0, > 50, > 50, 0), (name, "transparent updates", glass));
    Console.WriteLine($"{name}: overlap {string.Join(' ', overlaps.Select(o => o.ToString("0.00")))}, seek within {Quantile(seek, .999)}/255, age {age} with a budget of {Small}, {S("away", "bytes") / 1048576.0:0.0} MB");
    return images;
}

static bool[] Red(Rgb image) => Mask(image, (r, g, b) => r > g + 30 && r > b + 30);
static bool[] Green(Rgb image) => Mask(image, (r, g, b) => g > r + 25 && g > b + 25);
static bool[] Blue(Rgb image) => Mask(image, (r, g, b) => b > r + 40 && b > g + 40);
static bool[] Mask(Rgb image, Func<int, int, int, bool> test) =>
    [.. Enumerable.Range(0, image.Width * image.Height).Select(p => test(image.Pixels[3 * p], image.Pixels[3 * p + 1], image.Pixels[3 * p + 2]))];
// Shared pixels over the pixels of either.
static double Overlap(bool[] a, bool[] b) => a.Zip(b).Count(p => p.First && p.Second) / Math.Max(1.0, a.Zip(b).Count(p => p.First || p.Second));
static (double X, double Y) Middle(bool[] mask)
{
    var on = Enumerable.Range(0, mask.Length).Where(p => mask[p]).ToArray();
    return on.Length == 0 ? (-1, -1) : (on.Average(p => p % Width), on.Average(p => p / Width));
}
static double Quantile(IEnumerable<double> values, double q)
{
    var sorted = values.Order().ToArray();
    return sorted[(int)(q * (sorted.Length - 1))];
}
static IEnumerable<double> Differences(Rgb a, Rgb b) => a.Pixels.Zip(b.Pixels, (x, y) => (double)Math.Abs(x - y));

record Shot(string Name, double[] Eye, double[] Target, double Tick = 0, bool Live = true, int Budget = 6, bool Truth = false,
    bool Car = true, bool Walker = true, bool Post = true, bool Hdr = false, bool Seek = false, bool Screen = false, bool Temporal = false,
    bool Mirror = false, int Every = 1)
{
    public JsonNode Json() => new JsonObject
    {
        ["Name"] = Name, ["Eye"] = new JsonArray([.. Eye.Select(v => JsonValue.Create(v))]),
        ["Target"] = new JsonArray([.. Target.Select(v => JsonValue.Create(v))]), ["Tick"] = Tick, ["Live"] = Live, ["Budget"] = Budget,
        ["Truth"] = Truth, ["Car"] = Car, ["Walker"] = Walker, ["Post"] = Post, ["Hdr"] = Hdr, ["Seek"] = Seek, ["Screen"] = Screen,
        ["Temporal"] = Temporal, ["Mirror"] = Mirror, ["Every"] = Every
    };
}

record Frame(JsonNode Profile, byte[] Png);
