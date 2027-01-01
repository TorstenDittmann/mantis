// Check motion vectors and temporal anti-aliasing on the desktop and in the browser.
//
// The fixture draws emissive railings thinner than a pixel, masked foliage, a box moved through
// DynamicInstances, a leaf whose instance array the game replaces each frame and a quad whose vertices
// move in place. The test compares motion vectors with the fixture's CPU projection, measures edge
// error against a 4x supersampled frame and frame-to-frame flicker, looks for trails behind the moving
// box and for ghosts of a tower against an empty background while the camera turns, checks that a sky stays put
// while the camera walks and that the motion pass skips what is behind the camera, and requires history resets on a camera cut, a requested reset (as after a replay seek) and a
// resize to match a frame drawn without TAA exactly.
// Usage: dotnet run tests/temporal-smoke.cs -- [--out NEW_DIRECTORY]
// CI post: Check TAA motion vectors, railings, foliage, ghosting and history resets on Vulkan and in the browser
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 256, Height = 160, Scale = 4, TurnFrames = 7;
// Shots use TAA feedback 0.9 unless they say otherwise.

var shots = Study();
var study = new JsonObject { ["Shots"] = new JsonArray([.. shots.Select(s => s.Json())]) };
var index = shots.Select((s, i) => (s.Name, i)).ToDictionary(p => p.Name, p => p.i);

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "temporal-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-temporal-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "temporal", web: false);
    var requests = new List<(string, object?)>();
    foreach (var quality in new[] { "review", "cinematic" })
    {
        var label = "sdl-" + quality;
        var lines = RenderProbe.Lines(RenderProbe.NativeWithInput(native, TimeSpan.FromSeconds(300), study.ToJsonString(), quality));
        Verify(lines, Decode(lines, label, output, native), label);
        requests.Add(("web-" + quality, new JsonObject { ["quality"] = quality, ["study"] = study.DeepClone() }));
    }
    RenderProbe.Build(browser, "temporal", web: true);
    foreach (var (name, result) in await RenderProbe.WebGpu(browser, "temporal", requests))
    {
        JsonNode[] frames = [.. result!.AsArray().Select(f => f!)];
        Verify(frames, Decode(frames, name, output, null), name);
    }
});

static Shot[] Study()
{
    var shots = new List<Shot> { new("aliased", null), new("supersampled", null, Size: (Width * Scale, Height * Scale)), new("start") };
    shots.AddRange(Enumerable.Range(1, 24).Select(i => new Shot($"still-{i}")));
    // Feedback zero shows each jittered frame alone: the flicker TAA has to remove.
    shots.AddRange(Enumerable.Range(0, 8).Select(i => new Shot($"jitter-{i}", 0)));
    // Pan the camera while the box, the replaced leaf and the vertices move.
    for (var i = 0; i < 12; i++)
        shots.Add(new($"moving-{i}", Camera: (.01 * i, 0), Box: -2 + .08 * i, Leaf: .02 * i, Wave: .3 * i, Motion: i >= 10));
    var moving = new Shot("", Camera: (.11, 0), Box: -2 + .88, Leaf: .22, Wave: 3.3);
    shots.Add(moving with { Name = "moving-reference", Feedback = null });
    shots.Add(moving with { Name = "restart" });
    // A still camera while the box sweeps over the wall: what the box uncovers has no motion of its own.
    for (var i = 1; i < 11; i++)
        shots.Add(moving with { Name = $"sweep-{i}", Box = moving.Box + .1 * i });
    // A quarter world unit spans 11.6 pixels here. The far ring must catch
    // the newly exposed strip even where the local wall has zero velocity.
    var fast = moving with { Box = moving.Box + 1.25 };
    shots.Add(fast with { Name = "fast" });
    shots.Add(fast with { Name = "stopped" });
    shots.Add(moving with { Name = "sweep-reference", Feedback = null, Box = moving.Box + 1 });
    shots.AddRange(Enumerable.Range(0, 5).Select(i => new Shot($"pose-a-{i}")));
    var poseB = new Shot("", Camera: (-.3, .5), Cut: 1);
    shots.Add(poseB with { Name = "cut" });
    shots.Add(poseB with { Name = "cut-reference", Feedback = null });
    shots.AddRange(Enumerable.Range(0, 5).Select(i => poseB with { Name = $"pose-b-{i}" }));
    // Return to the first pose without a new shot number: the history carries over.
    shots.Add(new("uncut", Cut: 1));
    shots.Add(new("uncut-reference", null, Cut: 1));
    shots.AddRange(Enumerable.Range(0, 5).Select(i => new Shot($"settle-{i}", Cut: 1)));
    var seek = new Shot("", Box: 1.2, Leaf: -.1, Wave: 1.7, Cut: 1);
    shots.Add(seek with { Name = "seek", Reset = true });
    shots.Add(seek with { Name = "seek-reference", Feedback = null });
    shots.AddRange(Enumerable.Range(0, 4).Select(i => seek with { Name = $"before-resize-{i}" }));
    var small = seek with { Size = (200, 120) };
    shots.Add(small with { Name = "resized" });
    shots.Add(small with { Name = "resized-reference", Feedback = null });
    // Turn and step the camera past a tower against the empty background, slowly and then faster than
    // the ring search reaches, and stop.
    foreach (var (name, step, cut) in new[] { ("turn", .02, 2), ("spin", .1, 3) })
    {
        Shot At(string shot, int i) => new($"{name}-{shot}", Camera: (.01 * i, 0), Cut: cut, Yaw: -.3 + step * i);
        shots.AddRange(Enumerable.Range(0, TurnFrames).Select(i => At($"{i}", i) with { Motion = i > 0 }));
        shots.Add(At("stopped", TurnFrames - 1));
        shots.AddRange(Enumerable.Range(0, TurnFrames).Select(i => At($"reference-{i}", i) with { Feedback = null }));
    }
    // Walk sideways under a sky. It is as far away as the empty background, however close its box is.
    shots.AddRange(Enumerable.Range(0, 5).Select(i => new Shot($"walk-{i}", Camera: (.3 * i, 0), Cut: 4, Yaw: .02 * i, Sky: true, Motion: i > 0)));
    shots.Add(new("walk-reference", null, (1.2, 0), Cut: 4, Yaw: .08, Sky: true));
    // Each physical buffer misses two updates. Compare both after the swaps with a
    // sequence forcing full refreshes, including the history that feeds the final pixels.
    foreach (int edits in new[] { 8192, 129, 513 })
        for (int i = 0; i < 5; i++)
            shots.Add(new($"edits-{edits}-{i}", Box: -1 + .1 * i, Reset: i == 0, Motion: i >= 2, Edits: edits));
    // The transparent flash has no velocity. The wall behind it never moves.
    shots.Add(new("flash", Reset: true, Flash: true));
    shots.Add(new("after"));
    shots.Add(new("flash-reactive", Reset: true, Flash: true, Reactive: true));
    shots.Add(new("after-reactive", Reactive: true));
    shots.Add(new("wall", null));
    return [.. shots];
}

Picture[] Decode(JsonNode[] frames, string label, string? output, string? native)
{
    Check.Equal(shots.Length, frames.Length);
    return [.. frames.Select((frame, i) => Picture.From(RenderProbe.Frame(frame, native is null,
        native is null ? "" : Path.Combine(native, $"{i}.png"), output, $"{label}-{shots[i].Name}")))];
}

void Verify(JsonNode[] frames, Picture[] images, string label)
{
    for (var i = 0; i < shots.Length; i++)
    {
        var expected = shots[i].Feedback is null ? "off" : "active";
        Check.That((string?)frames[i]["Status"] == expected, (label, shots[i].Name, (string?)frames[i]["Status"]));
    }
    JsonNode Frame(string name) => frames[index[name]];
    Picture Image(string name) => images[index[name]];

    var center = (124, 76, 132, 84);
    double FlashError(string name) => Image(name).MeanDifference(Image("wall"), center);
    double lingering = FlashError("after"), reactive = FlashError("after-reactive");
    Check.That(Image("flash").SameAs(Image("flash-reactive")) && FlashError("flash") > 20, (label, "flash"));
    Check.That((int)Frame("after")["Frame"]! > 0 && (int)Frame("after-reactive")["Frame"]! > 0, (label, "flash reset"));
    Check.That(lingering > 10 && reactive <= 1, (label, "after flash", lingering, reactive));

    foreach (int edits in new[] { 129, 513 })
        for (int i = 2; i < 5; i++)
        {
            string name = $"edits-{edits}-{i}", full = $"edits-8192-{i}";
            Check.That(Image(name).SameAs(Image(full)), (label, name, "pixels"));
            Check.That(Frame(full)["Measured"] is JsonArray { Count: > 0 } motion &&
                JsonNode.DeepEquals(Frame(name)["Measured"], motion), (label, name, "motion"));
        }

    // Motion vectors match the CPU projection for the camera, a dynamic instance, a replaced instance
    // array, the wall seen through a cutout and vertices updated in place.
    var worst = 0.0;
    var kinds = new SortedSet<string>();
    var turns = new[] { "turn", "spin" };
    foreach (var name in turns.SelectMany(t => Enumerable.Range(1, TurnFrames - 1).Select(i => $"{t}-{i}")).Concat(["moving-10", "moving-11", "walk-1", "walk-2", "walk-3", "walk-4"]))
    {
        var frame = Frame(name);
        Check.That((int)frame["Frame"]! > 0, (label, name, (int)frame["Frame"]!));
        var measured = frame["Measured"]!.AsArray().Select(v => (double)v!).ToArray();
        var probes = frame["Probes"]!.AsArray();
        Check.Equal(probes.Count * 4, measured.Length);
        for (var p = 0; p < probes.Count; p++)
        {
            var probe = probes[p]!;
            var value = measured[(p * 4)..(p * 4 + 4)];
            var want = probe["Expected"]!.AsArray().Select(v => (double)v!).ToArray();
            var largest = want.Max(Math.Abs);
            var error = Math.Max(Math.Abs(value[0] - want[0]), Math.Abs(value[1] - want[1]));
            Check.That(value[3] == 1, (label, name, probe.ToJsonString(), string.Join(",", value)));
            Check.That(error <= 2e-4 + .02 * largest, (label, name, probe.ToJsonString(), string.Join(",", value)));
            Check.That(largest > 1e-3, (label, name, probe.ToJsonString()));
            worst = Math.Max(worst, error);
            kinds.Add((string)probe["Kind"]!);
        }
    }
    Check.That(kinds.SetEquals(["background", "camera", "dynamic", "replaced", "cutout", "sky", "vertices"]), string.Join(",", kinds));

    // The motion pass draws what the camera sees, not the 500 boxes behind it.
    long still = (long)Frame("walk-reference")["Triangles"]!, walking = (long)Frame("walk-4")["Triangles"]!;
    Check.That(walking <= 2 * still + 16 && walking < 6000, (label, "triangles", still, walking));

    // A reset frame is the frame without TAA, pixel for pixel.
    foreach (var (name, reference) in new[] { ("start", "aliased"), ("restart", "moving-reference"), ("cut", "cut-reference"),
        ("seek", "seek-reference"), ("resized", "resized-reference") })
    {
        Check.That((int)Frame(name)["Frame"]! == 0, (label, name, (int)Frame(name)["Frame"]!));
        Check.That(Image(name).SameAs(Image(reference)), (label, name));
    }
    var reasons = string.Join(",", new[] { "start", "restart", "cut", "seek", "resized" }.Select(n => $"{n}={(string?)Frame(n)["Reason"]}"));
    Check.Equal("start=start,restart=settings,cut=cut,seek=request,resized=resize", reasons);
    var uncut = Frame("uncut");
    Check.That((int)uncut["Frame"]! > 0 && (int)uncut["Resets"]! == (int)Frame("cut")["Resets"]! + 1, (label, uncut.ToJsonString()));
    Check.That(!Image("uncut").SameAs(Image("uncut-reference")), label);

    // Railings and foliage: closer to the supersampled frame and steadier than single jittered frames.
    // Multisampled frames are already resolved in linear light, so TAA there mainly removes crawl.
    var limit = label.Contains("cinematic") ? 1.05 : .65;
    var supersampled = Image("supersampled").Shrink(Scale);
    var quality = new List<string>();
    foreach (var (area, bounds) in new[] { ("railing", (8, 64, 104, 128)), ("foliage", (140, 64, 190, 128)) })
    {
        var aliased = Image("aliased").MeanDifference(supersampled, bounds);
        var resolved = Image("still-24").MeanDifference(supersampled, bounds);
        double Flicker(string[] names) => names.Zip(names[1..], (a, b) => Image(a).MeanDifference(Image(b), bounds)).Average();
        var steady = Flicker([.. Enumerable.Range(20, 5).Select(i => $"still-{i}")]);
        var jittered = Flicker([.. Enumerable.Range(3, 5).Select(i => $"jitter-{i}")]);
        var summary = $"{area}: aliased {aliased:0.00}, taa {resolved:0.00}, flicker {steady:0.00}, jitter {jittered:0.00}";
        quality.Add(summary);
        Check.That(resolved < limit * aliased, (label, summary));
        Check.That(steady < .3 * jittered, (label, summary));
    }

    // No trail behind the moving box, from the frame it starts moving, and the wall it uncovers shows
    // at once. Its row must match the same state drawn without TAA away from the box's current edges.
    var focal = 1 / Math.Tan(25 * Math.PI / 180);
    int Column(double x, double depth) => (int)Math.Round((x / depth * focal / ((double)Width / Height) * .5 + .5) * Width);
    int Row(double y, double depth) => (int)Math.Round((.5 - y / depth * focal * .5) * Height);
    // The box is half a unit wide, 3.7 units from the eye at x = 0.11, from y = 0.6 to 1.1.
    int top = Row(1.1, 3.7) + 3, bottom = Row(.6, 3.7) - 3;
    var sweep = Image("sweep-reference");
    var wall = sweep.At(2, top);
    for (var y = top; y < bottom; y++)
        for (var x = 2; x < 40; x++)
            Check.That(sweep.At(x, y) == wall, (label, x, y, sweep.At(x, y), wall));
    // After the sudden stop, only the previous motion texture sees the sweep.
    int oldEdge = Column(-.12 - .25 - .11, 3.7), newEdge = Column(.13 - .25 - .11, 3.7);
    foreach (var name in new[] { "fast", "stopped" })
    {
        var exposed = Image(name).Deviation((oldEdge + 1, top, newEdge - 3, bottom), wall);
        Check.That(exposed.Max <= 6 && exposed.Mean <= 1, (label, name, exposed.Max, exposed.Mean));
    }
    var trail = 0.0;
    for (var i = 1; i < 11; i++)
    {
        var box = -1.12 + .1 * i;
        var left = Column(box - .25 - .11, 3.7);
        var behind = Image($"sweep-{i}").Deviation((2, top, left - 3, bottom), wall);
        trail = Math.Max(trail, behind.Max);
        Check.That(behind.Max <= 6 && behind.Mean <= 1, (label, i, behind.Max, behind.Mean));
    }
    {
        int left = Column(-.12 - .25 - .11, 3.7), right = Column(-.12 + .25 - .11, 3.7);
        var inside = (left + 3, top, right - 3, bottom);
        Check.That(left + 3 < right - 3 && top < bottom, (label, inside));
        var peak = Image("sweep-10").MaxDifference(sweep, inside);
        Check.That(peak <= 6, (label, peak));
    }

    // No ghost of the tower in the background it leaves, during the turn and once the camera stops. Pixels
    // next to the tower's edges in the reference are resolved edges, so leave those out.
    var ghost = 0.0;
    foreach (var turn in turns)
        foreach (var (name, i) in Enumerable.Range(1, TurnFrames - 1).Select(i => ($"{turn}-{i}", i)).Append(($"{turn}-stopped", TurnFrames - 1)))
        {
            var reference = Image($"{turn}-reference-{i}");
            var background = reference.At(0, 0);
            var clear = Enumerable.Range(0, Width).Where(x => Enumerable.Range(Math.Max(x - 3, 0), 7)
                .All(n => reference.At(Math.Min(n, Width - 1), Height / 2) == background)).ToArray();
            Check.That(clear.Length > Width / 2, (label, name, clear.Length));
            var worstGhost = clear.Max(x => Image(name).Deviation((x, 0, x + 1, Height), background).Max);
            ghost = Math.Max(ghost, worstGhost);
            Check.That(worstGhost <= 2, (label, name, "tower ghost", worstGhost));
        }
    Console.WriteLine($"{label}: motion error {worst:0.0e+00}, quality [{string.Join("; ", quality)}], trail max {trail:0}/255, background ghost max {ghost:0}/255, after flash {lingering:0.0} vs reactive {reactive:0.0}/255");
}

record Shot(string Name, double? Feedback = .9, (double X, double Y) Camera = default, double Box = -2, double Leaf = 0,
    double Wave = 0, int Cut = 0, bool Reset = false, (int W, int H)? Size = null, bool Motion = false, double? Yaw = null, bool Sky = false,
    int Edits = 0, bool Flash = false, bool Reactive = false)
{
    public JsonObject Json() => new()
    {
        ["Name"] = Name, ["Feedback"] = Feedback, ["CameraX"] = Camera.X, ["CameraY"] = Camera.Y, ["BoxX"] = Box,
        ["LeafX"] = Leaf, ["Wave"] = Wave, ["CameraShot"] = Cut, ["Reset"] = Reset,
        ["Width"] = (Size ?? (256, 160)).W, ["Height"] = (Size ?? (256, 160)).H, ["Motion"] = Motion, ["Yaw"] = Yaw, ["Sky"] = Sky, ["Edits"] = Edits,
        ["Flash"] = Flash, ["Reactive"] = Reactive,
    };
}

/// <summary>An RGB image of doubles, row by row, for averages over regions.</summary>
sealed class Picture(int width, int height, double[] data)
{
    public int Width { get; } = width;
    public int Height { get; } = height;
    public double[] Data { get; } = data;

    public static Picture From(Rgb rgb) => new(rgb.Width, rgb.Height, [.. rgb.Pixels.Select(b => (double)b)]);

    public bool SameAs(Picture other) => Width == other.Width && Height == other.Height && Data.SequenceEqual(other.Data);

    public (double R, double G, double B) At(int x, int y)
    {
        var p = (y * Width + x) * 3;
        return (Data[p], Data[p + 1], Data[p + 2]);
    }

    /// <summary>The mean of each scale x scale block.</summary>
    public Picture Shrink(int scale)
    {
        int w = Width / scale, h = Height / scale;
        var data = new double[w * h * 3];
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
                for (var c = 0; c < 3; c++)
                    data[((y / scale) * w + x / scale) * 3 + c] += Data[(y * Width + x) * 3 + c] / (scale * scale);
        return new(w, h, data);
    }

    private IEnumerable<double> Differences(Picture other, (int Left, int Top, int Right, int Bottom) bounds)
    {
        for (var y = bounds.Top; y < bounds.Bottom; y++)
            for (var x = bounds.Left; x < bounds.Right; x++)
                for (var c = 0; c < 3; c++)
                    yield return Math.Abs(Data[(y * Width + x) * 3 + c] - other.Data[(y * other.Width + x) * 3 + c]);
    }

    public double MeanDifference(Picture other, (int, int, int, int) bounds) => Differences(other, bounds).Average();

    public double MaxDifference(Picture other, (int, int, int, int) bounds) => Differences(other, bounds).Max();

    /// <summary>The largest and mean channel difference from one color over a region.</summary>
    public (double Max, double Mean) Deviation((int Left, int Top, int Right, int Bottom) bounds, (double R, double G, double B) color)
    {
        var values = new List<double>();
        for (var y = bounds.Top; y < bounds.Bottom; y++)
            for (var x = bounds.Left; x < bounds.Right; x++)
            {
                var (r, g, b) = At(x, y);
                values.AddRange([Math.Abs(r - color.R), Math.Abs(g - color.G), Math.Abs(b - color.B)]);
            }
        return (values.Max(), values.Average());
    }
}
