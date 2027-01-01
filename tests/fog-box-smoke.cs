// Check a box of dust in a room on the desktop and in the browser: light shafts from the window against a ray-marched
// reference, nothing outside the walls, and a walk from the street through the door without a pop.
// Usage: dotnet run tests/fog-box-smoke.cs -- [--out NEW_DIRECTORY]
// CI environments: Fill a room with a box of dust, compare its shafts with a reference and walk in through the door
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 192, Height = 128, Block = 4;
const int Clear = 0, Dust = 1, Dark = 2, Outdoors = 3, Crowded = 4;
const int Inside = 0, Street = 1, NextRoom = 2, Walk = 10, WalkSteps = 51;
// camera, variant, steps
int[][] views =
[
    [Inside, Clear, 0], [Inside, Dust, 48], [Inside, Dust, 24], [Inside, Dust, 12], [Inside, Dark, 24], [Inside, Outdoors, 24],
    [Inside, Crowded, 24], [Inside, Dust, 24],
    [Street, Clear, 0], [Street, Dust, 24], [Street, Outdoors, 24], [NextRoom, Clear, 0], [NextRoom, Dust, 24],
    .. Enumerable.Range(0, WalkSteps).SelectMany(i => new int[][] { [Walk + i, Clear, 0], [Walk + i, Dust, 24] })
];
// The same views again with one ray for each 2 x 2 pixels.
int[][] frames = [.. views, .. views.Select(f => new[] { f[0], f[1], f[2], 1 })];
// Largest difference of a block from the reference per channel, in 8-bit steps, by step count.
var tolerance = new Dictionary<int, double> { [48] = 3, [24] = 4, [12] = 7 };
// Everything is in the axes of the house, which the fixture turns in the world.
var toSun = Vector3.Normalize(new(-1, .8f, .25f));
(Vector3 Low, Vector3 High)[] walls =
[
    (new(-3.2f, 0, 0), new(1, 3, .2f)), (new(2.2f, 0, 0), new(3.2f, 3, .2f)), (new(1, 2.2f, 0), new(2.2f, 3, .2f)),
    (new(-3.2f, 0, -6), new(-3, 3, -4)), (new(-3.2f, 0, -2), new(-3, 3, 0)),
    (new(-3.2f, 0, -4), new(-3, 1, -2)), (new(-3.2f, 2.2f, -4), new(-3, 3, -2)),
    (new(3, 0, -6), new(3.2f, 3, 0)), (new(-3.2f, 0, -6.2f), new(8, 3, -6)), (new(-3.2f, 3, -6.2f), new(8, 3.2f, .2f)),
];
(Vector3 Low, Vector3 High) room = (new(-3, 0, -6), new(3, 3, 0));

return await Check.Run(async () =>
{
    string? output = null;
    if (args is ["--out", var folder])
    {
        output = Path.GetFullPath(folder);
        Check.That(!Directory.Exists(output), $"{output} already exists");
        Directory.CreateDirectory(output);
    }
    else Check.That(args.Length == 0, "usage: fog-box-smoke.cs [--out NEW_DIRECTORY]");
    using var scratch = new RenderProbe.Scratch("mantis-fog-box-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "fog-box", web: false);
    var lines = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(600),
        [$"{Width}", $"{Height}", .. frames.Select(f => string.Join(",", f))]));
    var desktop = Load(lines, native, web: false, output);
    Verify("desktop", desktop[..views.Length], half: false);
    Verify("desktop, half resolution", desktop[views.Length..], half: true);
    RenderProbe.Build(browser, "fog-box", web: true);
    var result = (await RenderProbe.WebGpu(browser, "fog-box", [("room", new { width = Width, height = Height, frames })]))["room"]!;
    var web = Load([.. result.AsArray().Select(r => r!)], native, web: true, output);
    Verify("browser", web[..views.Length], half: false);
    Verify("browser, half resolution", web[views.Length..], half: true);
    int worst = 0;
    for (int n = 0; n < frames.Length; n++)
    {
        int over = desktop[n].CountPixelsDifferingBy(web[n], 6);
        Check.That(over <= Width * Height / 100, ("desktop vs browser", string.Join(",", frames[n]), over));
        worst = Math.Max(worst, over);
    }
    Console.WriteLine($"desktop and browser: at most {worst} pixels per frame differ by more than 6/255");
});

Rgb[] Load(JsonNode[] results, string native, bool web, string? output)
{
    Check.Equal(frames.Length, results.Length);
    return [.. results.Select((r, n) => RenderProbe.Frame(r, web, Path.Combine(native, $"{n}.png"), output, $"{(web ? "web" : "desktop")}-{n:000}"))];
}

int Find(int camera, int variant, int steps) => Array.FindIndex(views, f => f[0] == camera && f[1] == variant && f[2] == steps);

void Verify(string host, Rgb[] images, bool half)
{
    double[] Image(int camera, int variant, int steps) => [.. images[Find(camera, variant, steps)].Pixels.Select(v => (double)v)];
    var clear = Image(Inside, Clear, 0);
    var (expected, mask) = Reference(Inside, clear, sun: true, outdoors: false);
    var report = new List<string>();
    foreach (int steps in new[] { 48, 24, 12 })
    {
        double error = Error(Image(Inside, Dust, steps), expected, mask);
        // Half resolution spreads the sharp side of a shaft over a pixel and averages fewer rays in each block.
        Check.That(error <= tolerance[steps] + (half ? 3 : 0), (host, steps, error));
        report.Add($"{steps} steps {error:0.0}");
    }
    double dark = Error(Image(Inside, Dark, 24), Reference(Inside, clear, sun: false, outdoors: false).Image, mask);
    double both = Error(Image(Inside, Outdoors, 24), Reference(Inside, clear, sun: true, outdoors: true).Image, mask);
    Check.That(dark <= 2 && both <= tolerance[24] + (half ? 3 : 1), (host, dark, both));

    // The shafts: blocks of sunlit dust stand out from the shaded dust beside them.
    var (lit, shaded) = (Blocks(Image(Inside, Dust, 24)), Blocks(Image(Inside, Dark, 24)));
    var gain = lit.Zip(shaded, (a, b) => a - b).ToArray();
    int shafts = gain.Where((g, k) => k % 3 == 0 && g > 12).Count(), shade = gain.Where((g, k) => k % 3 == 0 && g < 2).Count();
    Check.That(shafts > 100 && shade > 100, (host, shafts, shade));

    // Volumes out of sight, even more than a frame can draw, change nothing. A repeat draws the same picture.
    Check.That(images[6].Pixels.SequenceEqual(images[2].Pixels), (host, "crowded"));
    Check.That(images[7].Pixels.SequenceEqual(images[2].Pixels), (host, "repeat"));

    // Only rays that reach the inside of the room may change: none from next door, and from the street only the door.
    Check.That(images[Find(NextRoom, Dust, 24)].Pixels.SequenceEqual(images[Find(NextRoom, Clear, 0)].Pixels), (host, "next room"));
    var (before, after) = (Image(Street, Clear, 0), Image(Street, Dust, 24));
    var rays = Rays(Street, out var eye, out _);
    int leaked = 0, seen = 0;
    for (int p = 0; p < rays.Length; p++)
    {
        bool changed = Enumerable.Range(0, 3).Any(c => before[p * 3 + c] != after[p * 3 + c]);
        // Leave out rays within a centimeter of an edge, where the rasterizer decides.
        if (Crossing(eye, rays[p], .01f) == 0) leaked += changed ? 1 : 0;
        else if (Crossing(eye, rays[p], -.01f) > 1) seen += changed ? 1 : 0;
    }
    Check.That(leaked == 0 && seen > 300, (host, "street", leaked, seen));

    // Walking in, the fog follows the reference at every step, and no step stands out.
    var fog = new double[WalkSteps];
    double walk = 0;
    for (int i = 0; i < WalkSteps; i++)
    {
        var (without, with) = (Image(Walk + i, Clear, 0), Image(Walk + i, Dust, 24));
        fog[i] = with.Average() - without.Average();
        var (model, _) = Reference(Walk + i, without, sun: true, outdoors: false, samples: 60);
        walk = Math.Max(walk, Math.Abs(with.Average() - model.Average()));
    }
    double jump = Enumerable.Range(1, WalkSteps - 2).Max(i => Math.Abs(fog[i + 1] - 2 * fog[i] + fog[i - 1]));
    double range = fog.Max() - fog.Min();
    Console.WriteLine($"{host}: largest block error {string.Join(", ", report)}, no sun {dark:0.0}, with outdoor fog {both:0.0}; "
        + $"{shafts} blocks in shafts, {shade} in shade; {seen} pixels through the door and {leaked} beside it changed; "
        + $"walk: fog adds {fog[0]:0.0} to {fog[^1]:0.0}, mean error {walk:0.00}, sharpest bend {jump:0.00}");
    Check.That(range > 5 && walk <= .6 && jump <= .1 * range, (host, "walk", range, walk, jump));
}

Vector3[] Rays(int camera, out Vector3 eye, out Vector3 forward)
{
    (eye, var target) = camera switch
    {
        Inside => (new Vector3(2.2f, 1.6f, -5.4f), new Vector3(-2.5f, 1.2f, -2)),
        Street => (new(-1, 1.7f, 6), new(1.2f, 1.2f, 0)),
        NextRoom => (new(6.5f, 1.6f, -1), new(3.2f, 1.4f, -3.5f)),
        _ => (new(1.6f, 1.6f, 2.5f - .1f * (camera - Walk)), new(1.2f, 1.4f, -20)),
    };
    var z = Vector3.Normalize(eye - target);
    var x = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, z));
    var y = Vector3.Cross(z, x);
    float ys = 1 / MathF.Tan(MathF.PI / 6), xs = ys * Height / Width;
    forward = -z;
    return [.. Enumerable.Range(0, Width * Height).Select(p => Vector3.Normalize(
        x * ((p % Width + .5f) / Width * 2 - 1) / xs + y * (1 - (p / Width + .5f) / Height * 2) / ys - z))];
}

static (float Near, float Far) Hit(Vector3 origin, Vector3 ray, Vector3 low, Vector3 high)
{
    var (a, b) = ((low - origin) / ray, (high - origin) / ray);
    var (near, far) = (Vector3.Min(a, b), Vector3.Max(a, b));
    return (MathF.Max(MathF.Max(near.X, near.Y), MathF.Max(near.Z, 0)), MathF.Min(MathF.Min(far.X, far.Y), far.Z));
}

// Distance to the first surface.
float Surface(Vector3 eye, Vector3 ray, float grow = 0)
{
    float t = ray.Y < 0 ? -eye.Y / ray.Y : float.PositiveInfinity;
    foreach (var (low, high) in walls)
    {
        var (near, far) = Hit(eye, ray, low - new Vector3(grow), high + new Vector3(grow));
        if (near < far) t = MathF.Min(t, near);
    }
    return t;
}

// Length of a ray inside the room before it meets a surface. A margin widens the room's openings, or narrows them if negative.
float Crossing(Vector3 eye, Vector3 ray, float margin)
{
    var (near, far) = Hit(eye, ray, room.Low - new Vector3(margin), room.High + new Vector3(margin));
    return MathF.Max(MathF.Min(far, Surface(eye, ray, -margin)) - near, 0);
}

// The picture with the fog of the reference over the host's own picture without fog, and the blocks to compare.
(double[] Image, bool[] Mask) Reference(int camera, double[] clear, bool sun, bool outdoors, int samples = 400)
{
    var rays = Rays(camera, out var eye, out var forward);
    var image = new double[clear.Length];
    var lengths = new double[rays.Length];
    double[] ambient = [.02, .02, .025], dustColor = [.9, .8, .7];
    Parallel.For(0, rays.Length, p =>
    {
        var ray = rays[p];
        float surface = Surface(eye, ray);
        double length = Math.Min(float.IsFinite(surface) ? surface : 60 / Vector3.Dot(ray, forward), 40);
        lengths[p] = length;
        // Without outdoor fog, spend the samples on the room.
        var (near, far) = Hit(eye, ray, room.Low, room.High);
        double from = outdoors ? 0 : near, to = outdoors ? length : Math.Min(far, length), dt = (to - from) / samples;
        double transmittance = 1, cosine = Vector3.Dot(ray, toSun);
        double phase = .75 / (4 * Math.PI * Math.Pow(1.25 - cosine, 1.5));
        var scattered = new double[3];
        for (int k = 0; k < samples && dt > 0; k++)
        {
            var at = eye + ray * (float)(from + (k + .5) * dt);
            double air = outdoors ? .02 : 0, dust = .25 * Rise(at.X, room.Low.X, room.High.X)
                * Rise(at.Y, room.Low.Y, room.High.Y) * Rise(at.Z, room.Low.Z, room.High.Z);
            if (air + dust == 0) continue;
            double light = sun && !walls.Any(w => { var (n, f) = Hit(at, toSun, w.Low, w.High); return n < f; }) ? Math.PI * phase : 0;
            double fade = Math.Exp(-(air + dust) * dt);
            for (int c = 0; c < 3; c++)
                scattered[c] += transmittance * (air * .9 + dust * dustColor[c]) * (light + ambient[c]) * (1 - fade) / (air + dust);
            transmittance *= fade;
        }
        for (int c = 0; c < 3; c++)
        {
            double coverage = 1 - transmittance;
            image[p * 3 + c] = clear[p * 3 + c] * transmittance + (coverage > 1e-6 ? 255 * coverage * Srgb(scattered[c] / coverage) : 0);
        }
    });
    // Leave out blocks across the edge of a wall, where one pixel more or less decides.
    var mask = Enumerable.Range(0, Width / Block * (Height / Block)).Select(k =>
    {
        var part = Enumerable.Range(0, Block * Block).Select(i =>
            lengths[(k / (Width / Block) * Block + i / Block) * Width + k % (Width / Block) * Block + i % Block]).ToArray();
        return part.Max() - part.Min() < .5;
    }).ToArray();
    return (image, mask);

    static double Rise(float v, float low, float high)
    {
        double t = Math.Clamp(Math.Min(v - low, high - v) / .3, 0, 1);
        return t * t * (3 - 2 * t);
    }
}

static double Srgb(double c)
{
    c = Math.Clamp(c, 0, 1);
    return c <= .0031308 ? 12.92 * c : 1.055 * Math.Pow(c, 1 / 2.4) - .055;
}

static double[] Blocks(double[] image)
{
    int w = Width / Block, h = Height / Block;
    var result = new double[w * h * 3];
    for (int p = 0; p < Width * Height; p++)
        for (int c = 0; c < 3; c++)
            result[(p / Width / Block * w + p % Width / Block) * 3 + c] += image[p * 3 + c] / (Block * Block);
    return result;
}

static double Error(double[] actual, double[] expected, bool[] mask)
{
    var (a, b) = (Blocks(actual), Blocks(expected));
    return Enumerable.Range(0, a.Length).Where(i => mask[i / 3]).Max(i => Math.Abs(a[i] - b[i]));
}
