// Compare the shadows of lamps in fog, and those of smoke, with references on the desktop and in the browser.
//   fog-*    two dark rooms with a lamp in the left one, against a fine march with exact walls: through a doorway, with
//            the doorway closed, from a spotlight and an area light, at half resolution, with few steps and in a box of dust
//   smoke-*  balls of smoke over a floor, against exact rays through every ball and against the drawn smoke itself, as seen
//            from the sun. Then a slanting sun, a lamp, and a column of smoke that shades itself and the fog
// Usage: dotnet run tests/air-shadows-smoke.cs -- [--out NEW_DIRECTORY]
// CI lighting: Compare lamp shadows in fog and smoke shadows with exact rays, and check a lamp in the next room
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Numerics;
using Mantis.TestSupport;

const int Width = 240, Height = 160;
string[] rooms = ["fog", "fog-closed", "fog-spot", "fog-area", "fog-half", "fog-coarse", "fog-dust"], faces = ["fog-window", "fog-front", "fog-tube"];
string[] shots = [.. rooms, .. faces, "fog-open", "fog-open-closed", "fog-closed-dark", "fog-clear", "fog-clear-closed", "fog-clear-spot", "fog-clear-area",
    "smoke", "smoke-one", "smoke-slant", "smoke-lamp", "smoke-bare", "smoke-bare-slant", "smoke-bare-lamp", "smoke-dark", "smoke-seen", "smoke-one-seen",
    "smoke-side", "smoke-side-bare", "smoke-side-shaft", "smoke-side-shaft-bare", "smoke-again",
    "smoke-wide", "smoke-wide-slant", "smoke-wide-lamp"];
Ball[] cloud = [], single = [], flat = [];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "air-shadows-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-air-shadows-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "air-shadows", web: false);
    Ball[] Balls(string which) => [.. RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(30), "puffs", which)).Select(l =>
        new Ball(new((float)l[0]!, (float)l[1]!, (float)l[2]!), (double)l[3]! / 2, (double)l[4]!, (double)l[5]!, (double)l[6]!))];
    (cloud, single, flat) = (Balls("all"), Balls("one"), Balls("wide"));
    var references = rooms.ToDictionary(r => r, Fog);
    foreach (var face in faces) references.Add(face, Face(face));
    // The host has drawn everything else before it draws the cloud again.
    RenderProbe.Native(native, TimeSpan.FromSeconds(120), shots);
    var desktop = shots.ToDictionary(s => s, s => Rgb.Load(Path.Combine(native, $"{s}.png")));
    Save(desktop, "desktop");
    Judge(desktop, "desktop");
    RenderProbe.Build(browser, "air-shadows", web: true);
    var pngs = (await RenderProbe.WebGpu(browser, "air-shadows", [("all", new { width = Width, height = Height, shots })]))["all"]!.AsArray();
    var web = shots.Zip(pngs).ToDictionary(p => p.First, p => Rgb.FromPng(Convert.FromBase64String((string)p.Second!)));
    Save(web, "browser");
    Judge(web, "browser");
    foreach (var shot in shots)
        Check.That(desktop[shot].CountPixelsDifferingBy(web[shot], 3) <= 150, (shot, "desktop and browser differ", desktop[shot].CountPixelsDifferingBy(web[shot], 3)));

    void Save(Dictionary<string, Rgb> frames, string host)
    {
        if (output is null) return;
        foreach (var (shot, frame) in frames) File.WriteAllBytes(Path.Combine(output, $"{host}-{shot}.png"), frame.Png());
    }

    void Judge(Dictionary<string, Rgb> frames, string host)
    {
        // Lamps in fog, in 8-bit steps over blocks of 4 x 4 pixels, since neighbors take different samples.
        foreach (var room in (string[])[.. rooms, .. faces])
        {
            var clear = frames[room.Contains("closed") ? "fog-clear-closed" : room.Contains("spot") ? "fog-clear-spot" : room.Contains("area") ? "fog-clear-area" : "fog-clear"];
            var (scattered, passed) = references[room];
            var want = new double[Width * Height];
            for (int p = 0; p < want.Length; p++)
            {
                double covered = 1 - passed[p];
                want[p] = (faces.Contains(room) ? 0 : clear.Pixels[3 * p]) * passed[p] + (covered > 1e-6 ? 255 * Srgb(scattered[p] / covered) * covered : 0);
            }
            var got = Red(frames[room]);
            var (wantBlocks, gotBlocks) = (Blocks(want), Blocks(got));
            var off = wantBlocks.Zip(gotBlocks, (a, b) => Math.Abs(a - b)).Order().ToArray();
            double mean = off.Average(), most = off[(int)(.99 * off.Length)];
            Console.WriteLine($"{host} {room}: {mean:0.00} levels from the reference on average, {most:0.0} at the 99th percentile, brightest {want.Max():0}");
            bool stepped = room is "fog-dust" or "fog-coarse";
            Check.That(mean < (stepped ? 1.5 : 1) && most < (stepped ? 9 : 6), (host, room, mean, most));
        }
        // Behind the closed wall, which is larger than the reach of the lamp, it adds nothing at all. Without shadows it does.
        var (shut, dark, open) = (Red(frames["fog-closed"]), Red(frames["fog-closed-dark"]), Red(frames["fog-open-closed"]));
        double leak = 0, before = 0;
        for (int y = 78; y < 100; y++)
            for (int x = 128; x < 180; x++)
            {
                leak = Math.Max(leak, Math.Abs(shut[y * Width + x] - dark[y * Width + x]));
                before = Math.Max(before, open[y * Width + x] - dark[y * Width + x]);
            }
        Console.WriteLine($"{host} next room: {leak:0} levels from the lamp behind the wall, {before:0} without its shadow");
        Check.That(leak <= 1 && before > 20, (host, "the next room stays dark", leak, before));

        // The ambient light of the floor, which smoke lets through.
        double rest = Linear(frames["smoke-dark"].Pixel(Width / 2, Height / 2).R);
        // Smoke, as the share of the light that reaches the floor.
        Compare("smoke", "smoke-bare", (x, z) => Passed(cloud, new(x, 0, z), new(x, 100, z)), .02, .06);
        Compare("smoke-one", "smoke-bare", (x, z) => Passed(single, new(x, 0, z), new(x, 100, z)), .01, .12);
        Compare("smoke-slant", "smoke-bare-slant", (x, z) => Passed(cloud, new(x, 0, z), new Vector3(x, 0, z) + 100 * Vector3.Normalize(new(1, 1, .5f))), .02, .06);
        Compare("smoke-lamp", "smoke-bare-lamp", (x, z) => Passed(cloud, new(x, 0, z), new(0, 7, 0)), .03, .25);
        // Puffs that are wider or higher than a ball.
        Compare("smoke-wide", "smoke-bare", (x, z) => Passed(flat, new(x, 0, z), new(x, 100, z)), .01, .12);
        Compare("smoke-wide-slant", "smoke-bare-slant", (x, z) => Passed(flat, new(x, 0, z), new Vector3(x, 0, z) + 100 * Vector3.Normalize(new(1, 1, .5f))), .01, .2);
        Compare("smoke-wide-lamp", "smoke-bare-lamp", (x, z) => Passed(flat, new(x, 0, z), new(0, 7, 0)), .02, .4);
        foreach (var name in (string[])["smoke", "smoke-one"])
        {
            // The noise makes single puffs ragged, so compare larger pieces and the sum.
            var (floor, bare, seen) = (Red(frames[name]), Red(frames["smoke-bare"]), Red(frames[name + "-seen"]));
            var shade = Blocks([.. floor.Zip(bare, (a, b) => 1 - (Linear(a) - rest) / (Linear(b) - rest))], 16);
            // Black smoke before a white floor. This world blends encoded colors, so the value is the share that passes.
            var drawn = Blocks([.. seen.Select(v => 1 - v / 255)], 16);
            double total = shade.Sum() / drawn.Sum(), worst = shade.Zip(drawn, (a, b) => Math.Abs(a - b)).Max();
            Console.WriteLine($"{host} {name}: {total:P0} of the light that the drawn smoke covers, {worst:0.00} apart in the worst square unit");
            Check.That(Math.Abs(total - 1) < .12 && worst < .2, (host, name, "matches the drawn smoke", total, worst));
        }
        Check.That(frames["smoke"].SameAs(frames["smoke-again"]), (host, "the same scene gives the same picture"));

        // The column of smoke under the sun: the top stays lit, and what lies lower gets darker.
        double Column(string shot, int y) => Enumerable.Range(y, 10).Average(r => Enumerable.Range(112, 16).Average(x => Linear(frames[shot].Pixel(x, r).R)));
        double top = Column("smoke-side", 26) / Column("smoke-side-bare", 26), middle = Column("smoke-side", 70) / Column("smoke-side-bare", 70),
            bottom = Column("smoke-side", 110) / Column("smoke-side-bare", 110);
        Console.WriteLine($"{host} column: {top:P0} of the sunlight at the top, {middle:P0} in the middle and {bottom:P0} at the bottom");
        Check.That(top > .6 && middle < .5 * top && bottom <= middle + .04, (host, "smoke shades itself", top, middle, bottom));

        void Compare(string name, string without, Func<float, float, double> reference, double mean, double worst)
        {
            var (floor, bare) = (Red(frames[name]), Red(frames[without]));
            double off = 0, most = 0, darkest = 1;
            int count = 0;
            for (int y = 4; y < Height; y += 6)
                for (int x = 4; x < Width; x += 6, count++)
                {
                    double got = (Linear(floor[y * Width + x]) - rest) / (Linear(bare[y * Width + x]) - rest);
                    double want = reference((x + .5f - Width / 2) / 16, (y + .5f - Height / 2) / 16);
                    off += Math.Abs(got - want);
                    most = Math.Max(most, Math.Abs(got - want));
                    darkest = Math.Min(darkest, want);
                }
            Console.WriteLine($"{host} {name}: {off / count:0.000} from exact rays on average, {most:0.000} at worst, where the darkest place gets {darkest:P0}");
            Check.That(off / count < mean && most < worst && darkest < .5, (host, name, off / count, most, darkest));
        }
    }
});

static double Linear(double v) => v <= 10 ? v / 255 / 12.92 : Math.Pow((v / 255 + .055) / 1.055, 2.4);
static double Srgb(double v) => v <= .0031308 ? 12.92 * v : 1.055 * Math.Pow(Math.Min(v, 1), 1 / 2.4) - .055;
static double[] Red(Rgb image) => [.. Enumerable.Range(0, Width * Height).Select(p => (double)image.Pixels[3 * p])];
static double[] Blocks(double[] values, int size = 4)
{
    int across = Width / size, down = Height / size;
    var result = new double[across * down];
    for (int y = 0; y < down * size; y++)
        for (int x = 0; x < across * size; x++) result[y / size * across + x / size] += values[y * Width + x] / (size * size);
    return result;
}

// The light of the room's lamp scattered toward the eye and the share of what lies behind that passes, for every pixel.
(double[] Scattered, double[] Passed) Fog(string room)
{
    const double density = .08, g = .4;
    const int samples = 1500;
    bool spot = room.Contains("spot"), area = room.Contains("area"), dust = room.Contains("dust");
    Vector3 eye = new(0, 1.5f, 7), lamp = new(-1.2f, 1.5f, -.5f), axis = Vector3.Normalize(area ? Vector3.UnitX : new(1, -.1f, 0));
    double power = spot || area ? 48 : 24, range = spot || area ? 7 : 6;
    (Vector3 Low, Vector3 High)[] walls = room.Contains("closed") ? [(new(-.1f, 0, -12), new(.1f, 8, 6.5f))]
        : [(new(-.1f, 0, -3), new(.1f, 3, -1)), (new(-.1f, 0, 0), new(.1f, 3, 3))];
    double tan = Math.Tan(Math.PI / 6);
    var (scattered, passed) = (new double[Width * Height], new double[Width * Height]);
    Parallel.For(0, Width * Height, p =>
    {
        var ray = Vector3.Normalize(new((float)(((p % Width + .5) / Width * 2 - 1) * tan * Width / Height), (float)((1 - (p / Width + .5) / Height * 2) * tan), -1));
        double end = 14;
        if (ray.Y < 0) end = Math.Min(end, -1.5 / ray.Y);
        foreach (var (low, high) in walls) end = Math.Min(end, Enter(eye, ray, low, high));
        double step = end / samples, depth = 0, sum = 0;
        for (int k = 0; k < samples; k++)
        {
            var at = eye + ray * (float)((k + .5) * step);
            double fog = dust && (Math.Abs(at.X) > 4 || at.Y > 3 || Math.Abs(at.Z) > 3) ? 0 : density;
            if (fog == 0) continue;
            var to = lamp - at;
            double d2 = to.LengthSquared(), window = Math.Max(0, 1 - d2 * d2 / Math.Pow(range, 4)), light = window * window / Math.Max(d2, .01);
            var toward = Vector3.Normalize(to);
            double angle = -Vector3.Dot(axis, toward), cosine = Vector3.Dot(ray, toward);
            if (spot) light *= Smooth(Math.Cos(.7), Math.Cos(.5), angle);
            if (area) light *= Math.Max(angle, 0);
            if (light > 0 && walls.All(w => Enter(at, to, w.Low, w.High) >= 1))
                sum += Math.Exp(-depth - .5 * fog * step) * fog * .9 * power * light * (1 - g * g) / (4 * Math.PI * Math.Pow(1 + g * g - 2 * g * cosine, 1.5)) * step;
            depth += fog * step;
        }
        (scattered[p], passed[p]) = (sum, Math.Exp(-depth));
    });
    return (scattered, passed);
}

// The same for a light with a wide face, summed over its rectangle. The room is black, and only the walls hide the air.
(double[] Scattered, double[] Passed) Face(string shot)
{
    const double density = .08, g = .4;
    const int samples = 200;
    // The lights of air-shadows-fixture.cs.
    var (lamp, axis, width, height, up) = shot switch
    {
        "fog-window" => (new Vector3(-1.2f, 1.5f, -.5f), Vector3.UnitX, 1.4f, 1.8f, Vector3.UnitY),
        "fog-front" => (new(-1.5f, 1.5f, -1), new(.4f, 0, 1), 1.4f, 1.8f, Vector3.UnitY),
        _ => (new(-1.2f, 1.6f, 1), new(.5f, -1, .5f), .06f, 2.4f, new Vector3(1, .2f, 0))
    };
    axis = Vector3.Normalize(axis);
    var side = Vector3.Normalize(Vector3.Cross(up, axis));
    var rise = Vector3.Normalize(Vector3.Cross(axis, side));
    // Spots across and along the light.
    var (wide, tall) = width < .1f ? (2, 48) : (9, 11);
    var spots = Enumerable.Range(0, wide * tall).Select(i => lamp + side * ((i % wide + .5f) / wide - .5f) * width + rise * ((i / wide + .5f) / tall - .5f) * height).ToArray();
    Vector3 eye = new(0, 1.5f, 7);
    (Vector3 Low, Vector3 High)[] walls = [(new(-.1f, 0, -3), new(.1f, 3, -1)), (new(-.1f, 0, 0), new(.1f, 3, 3))];
    double tan = Math.Tan(Math.PI / 6);
    var (scattered, passed) = (new double[Width * Height], new double[Width * Height]);
    Parallel.For(0, Width * Height, p =>
    {
        var ray = Vector3.Normalize(new((float)(((p % Width + .5) / Width * 2 - 1) * tan * Width / Height), (float)((1 - (p / Width + .5) / Height * 2) * tan), -1));
        double end = 14;
        if (ray.Y < 0) end = Math.Min(end, -1.5 / ray.Y);
        foreach (var (low, high) in walls) end = Math.Min(end, Enter(eye, ray, low, high));
        double step = end / samples, sum = 0;
        for (int k = 0; k < samples; k++)
        {
            var at = eye + ray * (float)((k + .5) * step);
            double r2 = (at - lamp).LengthSquared(), window = Math.Max(0, 1 - r2 * r2 / Math.Pow(7, 4)), light = 0;
            if (window == 0 || Vector3.Dot(axis, at - lamp) <= 0) continue;
            foreach (var spot in spots)
            {
                var from = at - spot;
                double d2 = from.LengthSquared(), d = Math.Sqrt(d2), even = 1 + g * g + 2 * g * Vector3.Dot(ray, from) / d;
                light += Vector3.Dot(axis, from) / (d * Math.Max(d2, 1e-3)) * (1 - g * g) / (4 * Math.PI * even * Math.Sqrt(even));
            }
            sum += Math.Exp(-density * (k + .5) * step) * density * .9 * 16 * window * window * light / spots.Length * step;
        }
        (scattered[p], passed[p]) = (sum, Math.Exp(-density * end));
    });
    return (scattered, passed);
}

static double Smooth(double a, double b, double x)
{
    x = Math.Clamp((x - a) / (b - a), 0, 1);
    return x * x * (3 - 2 * x);
}

// Where a ray enters a box, in lengths of the ray.
static double Enter(Vector3 from, Vector3 ray, Vector3 low, Vector3 high)
{
    Vector3 a = (low - from) / ray, b = (high - from) / ray, near = Vector3.Min(a, b), far = Vector3.Max(a, b);
    float first = Math.Max(near.X, Math.Max(near.Y, near.Z)), last = Math.Min(far.X, Math.Min(far.Y, far.Z));
    return first <= last && last > 0 ? Math.Max(first, 0) : double.PositiveInfinity;
}

// The light left between two points after every ball in between. A puff covers this much on average over its noise, which is
// close to a normal distribution.
static double Passed(Ball[] balls, Vector3 from, Vector3 to)
{
    double light = 1;
    foreach (var ball in balls)
    {
        // Squeezing space along Y makes a flat or tall puff a ball.
        var squeeze = new Vector3(1, (float)(1 / ball.High), 1);
        var ray = Vector3.Normalize((to - from) * squeeze);
        double r2 = Vector3.Cross((ball.Center - from) * squeeze, ray).LengthSquared() / (ball.Radius * ball.Radius);
        if (r2 >= 1) continue;
        double z = Math.Sqrt(1 - r2), cover = 0, weight = 0;
        for (double n = -3; n <= 3; n += .1)
        {
            cover += Math.Exp(-n * n / 2) * Smooth(0, .75, z + 2.2 * .111 * n - .12 - 1.1 * ball.Wear);
            weight += Math.Exp(-n * n / 2);
        }
        light *= 1 - ball.Cover * cover / weight * Smooth(0, .6, z);
    }
    return light;
}

record struct Ball(Vector3 Center, double Radius, double Cover, double Wear, double High);
