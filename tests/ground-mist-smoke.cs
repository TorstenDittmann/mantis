// Check mist on the ground on the desktop and in the browser: its density against a ray-marched reference, the edge of
// its map, a body that parts it, a lamp inside it, billows that travel, and mist below the floor, which changes nothing.
// Usage: dotnet run tests/ground-mist-smoke.cs -- [--out NEW_DIRECTORY]
// CI weather: Lay mist over a floor, compare it with a reference and walk through it
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 192, Height = 128, Block = 4;
const int Clear = 0, Even = 1, Billows = 2, Later = 3, Wake = 4, Sunk = 5, Lamp = 6, Unlit = 7, Hole = 8;
// variant, steps, half resolution
int[][] frames = [[Clear, 0, 0], [Even, 48, 0], [Even, 24, 0], [Even, 24, 1], [Billows, 24, 0], [Later, 24, 0], [Wake, 24, 0], [Sunk, 24, 0], [Billows, 24, 0],
    [Unlit, 0, 0], [Lamp, 24, 0], [Lamp, 48, 0], [Lamp, 24, 1], [Hole, 24, 0], [Hole, 24, 1]];
Vector3 eye = new(0, 2.2f, 6), toSun = Vector3.Normalize(new(-1, .8f, .25f));
var rays = Rays();

return await Check.Run(async () =>
{
    string? output = null;
    if (args is ["--out", var folder])
    {
        output = Path.GetFullPath(folder);
        Check.That(!Directory.Exists(output), $"{output} already exists");
        Directory.CreateDirectory(output);
    }
    else Check.That(args.Length == 0, "usage: ground-mist-smoke.cs [--out NEW_DIRECTORY]");
    using var scratch = new RenderProbe.Scratch("mantis-ground-mist-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "ground-mist", web: false);
    var desktop = Load(RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(300), [$"{Width}", $"{Height}", .. frames.Select(f => string.Join(",", f))])), native, false, output);
    Verify("desktop", desktop);
    RenderProbe.Build(browser, "ground-mist", web: true);
    var result = (await RenderProbe.WebGpu(browser, "ground-mist", [("floor", new { width = Width, height = Height, frames })]))["floor"]!;
    var web = Load([.. result.AsArray().Select(r => r!)], native, true, output);
    Verify("browser", web);
    int worst = frames.Select((_, n) => desktop[n].CountPixelsDifferingBy(web[n], 6)).Max();
    Check.That(worst <= Width * Height / 100, ("desktop vs browser", worst));
    Console.WriteLine($"desktop and browser: at most {worst} pixels per frame differ by more than 6/255");
});

Rgb[] Load(JsonNode[] results, string native, bool web, string? output) =>
    [.. results.Select((r, n) => RenderProbe.Frame(r, web, Path.Combine(native, $"{n}.png"), output, $"{(web ? "web" : "desktop")}-{n}"))];

void Verify(string host, Rgb[] images)
{
    double[] Image(int n) => [.. images[n].Pixels.Select(v => (double)v)];
    var clear = Image(0);
    double fine = Error(Image(1), Reference(clear, false)), even = Error(Image(2), Reference(clear, false)), half = Error(Image(3), Reference(clear, false));
    double wake = Error(Image(6), Reference(clear, true));
    Console.WriteLine($"{host}: largest block error 48 steps {fine:0.0}, 24 steps {even:0.0}, half resolution {half:0.0}, wake {wake:0.0}");
    Check.That(fine <= 3 && even <= 4 && half <= 6 && wake <= 5, (host, fine, even, half, wake));
    // The body opens the mist around itself, so the picture differs there, and nowhere else.
    int opened = images[6].CountPixelsDifferingBy(images[2], 4);
    Check.That(opened > 100 && opened < Width * Height / 2, (host, "wake", opened));
    // A lamp low in thick mist: long rays that pass it leave the mist near the lamp and end far behind it.
    double[] glow = Lit(Image(9), false), around = Lit(Image(9), true);
    double lamp = Error(Image(10), glow), lampFine = Error(Image(11), glow), lampHalf = Error(Image(12), glow), hole = Error(Image(13), around), holeHalf = Error(Image(14), around);
    Console.WriteLine($"{host}: lamp in the mist, largest block error 24 steps {lamp:0.0}, 48 steps {lampFine:0.0}, half resolution {lampHalf:0.0}, with a body around the lamp {hole:0.0} and {holeHalf:0.0}");
    Check.That(lamp <= 13 && lampFine <= 6 && lampHalf <= 17 && hole <= 9 && holeHalf <= 9, (host, "lamp", lamp, lampFine, lampHalf, hole, holeHalf));
    // Where the map has no mist and where it lies below the floor, the picture stays as it was.
    Check.That(images[7].Pixels.SequenceEqual(images[0].Pixels), (host, "below the floor"));
    var reference = Reference(clear, false);
    int free = 0, beside = 0;
    for (int p = 0; p < rays.Length; p++)
    {
        if (Enumerable.Range(0, 3).Any(c => reference[p * 3 + c] != clear[p * 3 + c])) continue;
        free++;
        beside += Enumerable.Range(0, 3).Any(c => images[1].Pixels[p * 3 + c] != images[0].Pixels[p * 3 + c]) ? 1 : 0;
    }
    Check.That(free > 1000 && beside == 0, (host, "beside the mist", free, beside));
    // Billows change the picture, travel moves them, and the same settings draw the same picture.
    int uneven = images[4].CountPixelsDifferingBy(images[2], 4), moved = images[5].CountPixelsDifferingBy(images[4], 4);
    Check.That(uneven > 2000 && moved > 1000, (host, "billows", uneven, moved));
    Check.That(images[8].Pixels.SequenceEqual(images[4].Pixels), (host, "repeat"));
}

Vector3[] Rays()
{
    var z = Vector3.Normalize(eye - new Vector3(0, .6f, -4));
    var x = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, z));
    var y = Vector3.Cross(z, x);
    float ys = 1 / MathF.Tan(MathF.PI / 6), xs = ys * Height / Width;
    return [.. Enumerable.Range(0, Width * Height).Select(p => Vector3.Normalize(
        x * ((p % Width + .5f) / Width * 2 - 1) / xs + y * (1 - (p / Width + .5f) / Height * 2) / ys - z))];
}

// The host's own picture without mist, with the mist of the reference over it.
double[] Reference(double[] clear, bool parted)
{
    var image = new double[clear.Length];
    double[] ambient = [.05, .06, .08];
    Parallel.For(0, rays.Length, p =>
    {
        const int samples = 800;
        var ray = rays[p];
        double length = ray.Y < 0 ? Math.Min(-eye.Y / ray.Y, 40) : 40, dt = length / samples, depth = 0;
        for (int k = 0; k < samples; k++)
        {
            var at = eye + ray * (float)((k + .5) * dt);
            // The map has its last point at 32.
            if (at.X < -30 || at.X >= 32 || at.Z < -30 || at.Z >= 32) continue;
            double t = Math.Clamp((1 - .05 * at.Z - at.Y) / .8, 0, 1), density = .25 * Math.Clamp(1 - at.X / 4, 0, 1) * t * t * (3 - 2 * t);
            if (parted)
            {
                double along = Math.Clamp(at.Z / 3, 0, 1), off = Math.Sqrt(Math.Pow(at.X + 3, 2) + Math.Pow(at.Z - 3 * along, 2)) / 1.5, s = Math.Clamp((off - .35) / .65, 0, 1);
                density *= 1 - (1 - .8 * along) * (1 - s * s * (3 - 2 * s));
            }
            depth += density * dt;
        }
        // Nothing casts a shadow, so the light is the same everywhere along the ray.
        double coverage = 1 - Math.Exp(-depth), sun = .75 / (4 * Math.Pow(1.25 - Vector3.Dot(ray, toSun), 1.5));
        for (int c = 0; c < 3; c++) image[p * 3 + c] = clear[p * 3 + c] * (1 - coverage) + 255 * coverage * Srgb(.9 * (sun + ambient[c]));
    });
    return image;
}

// The host's picture of the floor under one lamp, with thick mist over it that only this lamp lights.
double[] Lit(double[] clear, bool parted)
{
    var image = new double[clear.Length];
    Vector3 source = new(-2.5f, .5f, -2);
    Parallel.For(0, rays.Length, p =>
    {
        var ray = rays[p];
        double length = ray.Y < 0 ? Math.Min(-eye.Y / ray.Y, 40) : 40, depth = 0, light = 0;
        // Steps are short near the lamp, where its light grows with the inverse square.
        for (double t = 0; t < length;)
        {
            double step = Math.Min(Math.Clamp(.02 * Vector3.Distance(eye + ray * (float)t, source), .002, .02), length - t);
            var at = eye + ray * (float)(t + .5 * step);
            t += step;
            if (at.X < -30 || at.X >= 32 || at.Z < -30 || at.Z >= 32) continue;
            double h = Math.Clamp((1 - .05 * at.Z - at.Y) / .8, 0, 1), density = 1.2 * Math.Clamp(1 - at.X / 4, 0, 1) * h * h * (3 - 2 * h);
            if (parted)
            {
                double off = Math.Clamp((Math.Sqrt(Math.Pow(at.X - source.X, 2) + Math.Pow(at.Z - source.Z, 2)) / 1.5 - .35) / .65, 0, 1);
                density *= off * off * (3 - 2 * off);
            }
            if (density <= 0) continue;
            var way = at - source;
            double d2 = way.LengthSquared(), ratio = Math.Min(d2 / 144, 1), cosine = -Vector3.Dot(way, ray) / Math.Sqrt(Math.Max(d2, 1e-8));
            double scatter = 3 * Math.Pow(1 - ratio * ratio, 2) / Math.Max(d2, .01) * .75 / (4 * Math.PI * Math.Pow(1.25 - cosine, 1.5));
            light += .9 * density * scatter * Math.Exp(-depth - .5 * density * step) * step;
            depth += density * step;
        }
        double pass = Math.Exp(-depth);
        for (int c = 0; c < 3; c++) image[p * 3 + c] = clear[p * 3 + c] * pass + 255 * (1 - pass) * Srgb(pass < 1 ? light / (1 - pass) : 0);
    });
    return image;
}

static double Srgb(double c) => Math.Clamp(c, 0, 1) is var v && v <= .0031308 ? 12.92 * v : 1.055 * Math.Pow(v, 1 / 2.4) - .055;

static double Error(double[] a, double[] b)
{
    int w = Width / Block;
    var sums = new double[w * (Height / Block) * 3];
    for (int p = 0; p < Width * Height; p++)
        for (int c = 0; c < 3; c++) sums[(p / Width / Block * w + p % Width / Block) * 3 + c] += (a[p * 3 + c] - b[p * 3 + c]) / (Block * Block);
    return sums.Max(Math.Abs);
}
