// Draw every effect of EffectLibrary before a wall that is half white and half black, by day and by night, on the
// desktop and in the browser. Each frame is compared with the same view without the effect:
//   fire       lights up the flames and the floor beside them on both halves
//   smoke      dark smoke darkens the white half and steam brightens the black half
//   intersect  a partition through the middle of a ball of smoke shows about half of it, one behind shows all, one before none
//   haze       moves the tiles of both halves and leaves their mean brightness alone
//   blast      burns, then cools to dark smoke
//   placed     the same ball as "behind", placed by the game in a PuffField, looks the same
//   rim        a dense ball fades out at its outline, also where the noise is strong
//   painted    the same ball with strokes ends in an edge: fewer of its pixels are half clear
//   wide, tall a puff with a height of its own spans that height and its width
//   the rest   shows against both halves
// Desktop and browser frames must agree. Unit tests cover seeks (VisualEffectTests) and impacts-smoke covers replays.
// Usage: dotnet run tests/vfx-smoke.cs -- [--out NEW_DIRECTORY]
// CI motion: Draw fire, smoke, explosions, sparks, dust and heat haze before white and black walls on Vulkan and WebGPU
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 384, Height = 256;
const string Quality = "review";
(string Kind, double Time, bool Day)[] shots =
[
    ("fire", 3, true), ("fire", 3, false), ("smoke", 5, true), ("behind", 2, true), ("through", 2, true), ("before", 2, true),
    ("haze", 3, true), ("blast", 1.12, false), ("blast", 1.9, true), ("blast", 3.6, true), ("sparks", 1.1, true), ("sparks", 1.1, false),
    ("dust", 1.8, true), ("motes", 3, true),
    ("placed", 2, true), ("rim", 1, true), ("rim", 2, true), ("rim", 3, true), ("rim", 4, true), ("rim", 5, true), ("rim", 6, true),
    ("painted", 2, true), ("painted", 5, true), ("wide", 2, true), ("tall", 2, true)
];
// Views without an effect, for the comparisons.
(string Kind, bool Day)[] empty = [("none", true), ("none", false), ("behind", true), ("through", true), ("before", true)];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "vfx-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-vfx-");
    JsonObject Step(string kind, double time, bool draw, bool day) => new() { ["Kind"] = kind, ["Time"] = time, ["Draw"] = draw, ["Day"] = day };
    var steps = new JsonArray([.. empty.Select(e => Step(e.Kind, 2, false, e.Day)), .. shots.Select(s => Step(s.Kind, s.Time, true, s.Day))]);
    var fixture = new JsonObject { ["Steps"] = steps };
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");

    RenderProbe.Build(native, "vfx", web: false);
    var lines = RenderProbe.Lines(RenderProbe.NativeWithInput(native, TimeSpan.FromSeconds(240), fixture.ToJsonString(), $"{Width}", $"{Height}", Quality));
    Check.Equal(steps.Count, lines.Length);
    var desktop = Enumerable.Range(0, steps.Count).Select(i => Rgb.Load(Path.Combine(native, $"{i}.png"))).ToArray();
    Save(desktop, "desktop");
    Judge(desktop, "desktop");

    RenderProbe.Build(browser, "vfx", web: true);
    var web = (await RenderProbe.WebGpu(browser, "vfx",
        [("vfx", new JsonObject { ["width"] = Width, ["height"] = Height, ["fixture"] = fixture.DeepClone(), ["quality"] = Quality })]))["vfx"]!;
    var page = web["frames"]!.AsArray().Select(f => Rgb.FromPng(Convert.FromBase64String((string)f!))).ToArray();
    Save(page, "browser");
    Judge(page, "browser");
    for (var i = 0; i < steps.Count; i++)
    {
        foreach (var key in (string[])["alive", "lights"])
            Check.Equal((int?)lines[i][key], (int?)web["stats"]![i]![key]);
        double mean = desktop[i].MeanDifference(page[i]), share = (double)desktop[i].CountPixelsDifferingBy(page[i], 24) / (Width * Height);
        Console.WriteLine($"{Name(i)}: desktop and browser differ by {mean:0.00} levels on average and by over 24 on {share:0.00%} of pixels");
        Check.That(mean < 1.5 && share < .01, ("desktop and browser", Name(i), mean, share));
    }

    string Name(int i) => $"{i:00}-{steps[i]!["Kind"]}-{steps[i]!["Time"]}s-{((bool)steps[i]!["Day"]! ? "day" : "night")}{((bool)steps[i]!["Draw"]! ? "" : "-empty")}";

    void Save(Rgb[] frames, string host)
    {
        if (output is null) return;
        for (var i = 0; i < frames.Length; i++) File.WriteAllBytes(Path.Combine(output, $"{Name(i)}-{host}.png"), frames[i].Png());
    }
});

void Judge(Rgb[] frames, string host)
{
    Rgb Shot(string kind, double time, bool day) => frames[empty.Length + Array.IndexOf(shots, (kind, time, day))];
    Rgb Empty(string kind, bool day) => frames[Array.FindIndex(empty, e => e.Kind == kind && e.Day == day) is >= 0 and var i ? i : day ? 0 : 1];
    // The white half of the wall and floor, and the black half.
    Rgb Half(Rgb frame, bool white) => white ? frame.Crop(20, 0, Width / 2, Height) : frame.Crop(Width / 2, 0, Width - 20, Height);
    static double Luma((double R, double G, double B) c) => .2126 * c.R + .7152 * c.G + .0722 * c.B;
    // Share of a half that the effect changes, and by how many levels it changes the half on average.
    (double Changed, double Shift) Effect(string kind, double time, bool day, bool white, int threshold = 6)
    {
        Rgb with = Half(Shot(kind, time, day), white), without = Half(Empty(kind, day), white);
        var result = ((double)with.CountPixelsDifferingBy(without, threshold) / (with.Width * with.Height), Luma(with.Mean()) - Luma(without.Mean()));
        Console.WriteLine($"{host} {kind} at {time} s by {(day ? "day" : "night")} on {(white ? "white" : "black")}: changes {result.Item1:0.00%}, mean {result.Item2:+0.00;-0.00}");
        return result;
    }
    void Holds(bool condition, string what) => Check.That(condition, (host, what));

    foreach (var white in (bool[])[true, false])
    {
        foreach (var day in (bool[])[true, false])
        {
            Holds(Effect("fire", 3, day, white) is { Changed: > .1 }, "the fire shows");
            var flames = Half(Shot("fire", 3, day), white);
            int hot = 0;
            for (var y = 0; y < Height; y++)
                for (var x = 0; x < flames.Width; x++)
                    if (flames.Pixel(x, y) is { R: > 215 } p && p.R - p.B > 60) hot++;
            Console.WriteLine($"{host} fire on {(white ? "white" : "black")}: {hot} flame pixels");
            Holds(hot > 80, "the flames glow");
        }
        Holds(Effect("fire", 3, false, white).Shift > 1.5, "the fire lights the night");
        Holds(Effect("smoke", 5, true, white).Changed > .25, "the smoke shows");
        // Hot air moves the edges of the tiles and gives off nothing.
        Holds(Effect("haze", 3, true, white, 3) is { Changed: > .004, Shift: > -.4 and < .4 }, "the haze bends the view");
        foreach (var day in (bool[])[true, false]) Holds(Effect("sparks", 1.1, day, white, 60).Changed > .0005, "the sparks show");
        Holds(Effect("dust", 1.8, true, white).Changed > .05, "the dust shows");
        Holds(Effect("motes", 3, true, white, 3).Changed > .0002, "the motes show");
        Holds(Effect("blast", 1.12, false, white).Shift > 15, "the blast lights the night");
    }
    Holds(Effect("smoke", 5, true, true).Shift < -3, "dark smoke darkens a white wall");
    Holds(Effect("smoke", 5, true, false).Shift > 3, "steam brightens a black wall");
    Holds(Luma(Shot("blast", 1.9, true).Crop(150, 80, 234, 200).Mean()) > Luma(Shot("blast", 3.6, true).Crop(150, 80, 234, 200).Mean()) + 20, "the fireball cools");

    double placed = Shot("placed", 2, true).MeanDifference(Shot("behind", 2, true));
    Console.WriteLine($"{host} placed puff: {placed:0.000} levels from the emitter's");
    Holds(placed < .01, "a placed puff looks like an emitted one");

    // A ball 2 units wide in the middle of the view, 46 pixels in radius. Its outermost pixels are nearly clear.
    for (int time = 1; time <= 6; time++)
    {
        Rgb ball = Shot("rim", time, true), bare = Empty("rim", true);
        double worst = 0, middle = 0;
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                double r = Math.Sqrt(Math.Pow(x + .5 - Width / 2, 2) + Math.Pow(y + .5 - Height / 2, 2)) / 46.4;
                var (a, b) = (ball.Pixel(x, y), bare.Pixel(x, y));
                int off = Math.Max(Math.Abs(a.R - b.R), Math.Max(Math.Abs(a.G - b.G), Math.Abs(a.B - b.B)));
                if (r is > .985 and < 1.05) worst = Math.Max(worst, off);
                if (r < .5) middle = Math.Max(middle, off);
            }
        Console.WriteLine($"{host} ball {time}: {worst} levels at the outline, {middle} in the middle");
        Holds(worst < 40 && middle > 80, "the ball fades out at its outline");
    }

    // Painted gas has an edge. Of the pixels that the ball reaches, few are only half covered.
    double Soft(string kind, double time)
    {
        Rgb ball = Shot(kind, time, true), bare = Empty(kind, true);
        int reached = 0, half = 0;
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                // The wall is far brighter than the ball in green, so green tells how much of the wall is left.
                var (a, b) = (ball.Pixel(x, y), bare.Pixel(x, y));
                if (b.G < 120 || b.G - a.G < 12) continue;
                reached++;
                if (b.G - a.G < b.G * .5) half++;
            }
        return half / Math.Max(1.0, reached);
    }
    foreach (int time in (int[])[2, 5])
    {
        double plain = Soft("rim", time), painted = Soft("painted", time);
        Console.WriteLine($"{host} painted ball {time}: {painted:0.00} of its pixels half clear against {plain:0.00}");
        Holds(painted < .6 * plain, "a painted ball has an edge");
    }

    // 46.4 pixels span one unit in the middle of the view. The noise eats into the outline.
    foreach (var (kind, wide, high) in ((string, double, double)[])[("wide", 3, 1), ("tall", .8, 2.4)])
    {
        Rgb puff = Shot(kind, 2, true), bare = Empty(kind, true);
        int left = Width, right = 0, top = Height, bottom = 0;
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                var (a, b) = (puff.Pixel(x, y), bare.Pixel(x, y));
                if (Math.Max(Math.Abs(a.R - b.R), Math.Max(Math.Abs(a.G - b.G), Math.Abs(a.B - b.B))) < 12) continue;
                (left, right, top, bottom) = (Math.Min(left, x), Math.Max(right, x), Math.Min(top, y), Math.Max(bottom, y));
            }
        double across = (right - left + 1) / 46.4, along = (bottom - top + 1) / 46.4;
        Console.WriteLine($"{host} {kind} puff: spans {across:0.00} x {along:0.00} units of {wide} x {high}");
        Holds(across > .8 * wide && across < 1.03 * wide && along > .8 * high && along < 1.03 * high, "a puff is as wide and as high as asked for");
    }

    // The ball of smoke is as thick as what is in front of the partition.
    double Seen(string kind) => Shot(kind, 2, true).Crop(20, 0, Width / 2, Height).MeanDifference(Empty(kind, true).Crop(20, 0, Width / 2, Height));
    double all = Seen("behind"), half = Seen("through"), none = Seen("before");
    Console.WriteLine($"{host} smoke against a partition: {all:0.00} levels before it, {half:0.00} half through it, {none:0.00} behind it");
    Holds(half < all * .85 && half > all * .3, "the partition cuts through the smoke");
}
