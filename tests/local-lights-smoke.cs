// Compare SDL and web courtyard lighting to point and spot radiometry at known floor positions.
// Usage: dotnet run tests/local-lights-smoke.cs -- [--out NEW_DIRECTORY]
// CI lighting: Compare point and spot shadow coverage and local lighting across Vulkan and the browser
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

// Odd dimensions put the world origin exactly at the middle pixel center.
const int Width = 193, Height = 129;
const int Red = 1, Green = 2, Blue = 4, All = 7, Wide = 8;
// Enabled mask, shadow mask, position of the moving block (0 removes it), LocalLight.Specular in percent.
(int Enabled, int Shadows, int Caster, int Highlight)[] frames =
[
    (0, 0, 0, 100), (Red, 0, 0, 100), (Green, 0, 0, 100), (Blue, 0, 0, 100), (All, 0, 0, 100),
    (All, All, 0, 100), (All, All, Red, 100), (All, All, Green, 100), (All, All, Blue, 100),
    (All, Red, Blue, 100), (Blue, All, Blue, 100), (Green, Green, Green, 100),
    (0, All, 0, 100), (Red, Red, Red, 100), (All, 0, Red, 100), (0, 0, 0, 100),
    (All, 0, 0, 0), (All, 0, 0, 600),
    // A lamp whose cone opens 78 degrees to each side, without and with shadows. Nothing stands on the floor.
    (Wide, 0, 0, 100), (Wide, Wide, 0, 100),
];
// Each source has its own channel. The three shadow probes lie on rays through
// the block centers on the -Y and +Z point-light faces and the spotlight axis.
(double X, double Z)[] shadowProbes = [(-3, .5), (3, 1.75), (0, 0)];
(double X, double Z)[] probes =
[
    .. shadowProbes,
    (-3, -1), (3, -1),                    // Under each point light
    (-3, -3.5), (-3, 2.75), (-3, 3.875),  // Near, approaching range, outside range
    (1.5, 0), (2.5, 0), (0, 3), (0, -2),  // Cone transition, outside, below lamp, far side
];
((double X, double Y, double Z) Position, double Power, double Radius)[] sources =
    [((-3, 2, -1), 46, 5), ((3, 2, -1), 40, 5), ((0, 3, 3), 165, 7)];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "local-lights-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-local-lights-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "local-lights", web: false);
    var lines = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(90),
        [Width.ToString(), Height.ToString(), .. frames.Select(f => $"{f.Enabled},{f.Shadows},{f.Caster},{f.Highlight}")]));
    Verify(native, lines, output, native: true);
    RenderProbe.Build(browser, "local-lights", web: true);
    var request = new { width = Width, height = Height, frames = frames.Select(f => new[] { f.Enabled, f.Shadows, f.Caster, f.Highlight }).ToArray() };
    var results = await RenderProbe.WebGpu(browser, "local-lights", [("courtyard", request)]);
    Verify(native, [.. results["courtyard"]!.AsArray().Select(r => r!)], output, native: false);
});

static int Encode(double radiance)
{
    var v = Math.Min(1, .65 * radiance);
    return (int)Math.Round(255 * (v <= .0031308 ? 12.92 * v : 1.055 * Math.Pow(v, 1 / 2.4) - .055));
}

static double Hypot(double a, double b, double c) => Math.Sqrt(a * a + b * b + c * c);

int[] Reference((double X, double Z) point, int enabled, int shadows, int caster, int highlight)
{
    var (x, z) = point;
    var camera = Hypot(x, 10, z);
    double Reflected(double lx, double ly, double lz, double highlight = 1)
    {
        // The stone is a .25 dielectric with roughness 1. GGX distribution
        // reduces to 1/pi and its correlated visibility to 1/(2*(N.V + N.L)).
        var nv = 10 / camera;
        var vl = (-x * lx + 10 * ly - z * lz) / camera;
        var vh = Math.Sqrt((1 + vl) / 2);
        var fresnel = .04 + .96 * Math.Pow(1 - vh, 5);
        return ly * ((1 - fresnel) * .25 + highlight * fresnel / (2 * (nv + ly))) / Math.PI;
    }
    // Ambient plus overhead sunlight of radiance pi. The block never covers
    // any camera probe or its vertical ray to the sun.
    var daylight = .12 * .25 + Math.PI * Reflected(0, 1, 0);
    var pixel = new int[3];
    for (var channel = 0; channel < 3; channel++)
    {
        var ((px, py, pz), power, radius) = sources[channel];
        var bit = 1 << channel;
        var blocked = caster == bit && (shadows & bit) != 0 && point == shadowProbes[channel];
        double dx = px - x, dz = pz - z;
        var d = Hypot(dx, py, dz);
        var incoming = 0.0;
        if ((enabled & bit) != 0 && !blocked && d < radius)
        {
            incoming = power / (d * d) * Math.Pow(1 - Math.Pow(d / radius, 4), 2);
            if (bit == Blue)
            {
                // The spot axis points down and toward -Z at 45 degrees.
                var alignment = (py + dz) / (Math.Sqrt(2) * d);
                double outer = Math.Cos(26 * Math.PI / 180), inner = Math.Cos(10 * Math.PI / 180);
                var t = Math.Clamp((alignment - outer) / (inner - outer), 0, 1);
                incoming *= t * t * (3 - 2 * t);
            }
        }
        pixel[channel] = Encode(daylight + incoming * Reflected(dx / d, py / d, dz / d, highlight / 100.0));
    }
    return pixel;
}

void Verify(string nativeDir, JsonNode[] results, string? output, bool native)
{
    var name = native ? "sdl" : "web";
    var live = false;
    Rgb? unshaded = null;
    int releases = 0, worst = 0, parity = 0;
    Check.Equal(frames.Length, results.Length);
    for (var i = 0; i < frames.Length; i++)
    {
        var ((enabled, shadows, caster, highlight), result) = (frames[i], results[i]);
        var active = enabled & shadows;
        var faces = new[] { (Red, 6), (Green, 6), (Blue, 1), (Wide, 1) }.Where(p => (active & p.Item1) != 0).Sum(p => p.Item2);
        if (live && faces == 0)
            releases++;
        live = faces > 0;
        var nativeFile = Path.Combine(nativeDir, $"{i}.png");
        var image = RenderProbe.Frame(result, !native, nativeFile, output, $"{name}-{i:00}");
        // Sun depth, offscreen color and depth always exist, on the desktop and in the browser alike.
        var expected = new JsonObject
        {
            ["faces"] = faces,
            ["targets"] = 3 + (live ? 1 : 0),
            ["bytes"] = 4L * 1024 * 1024 + 8L * Width * Height + (live ? 6L * 4 * 128 * 128 * 4 : 0),
            ["releases"] = releases,
        };
        Check.That(JsonNode.DeepEquals(result, expected), (name, i, frames[i], result.ToJsonString(), expected.ToJsonString()));
        Check.That(image.Width == Width && image.Height == Height, (name, i));
        if (enabled == Wide)
        {
            // A flat floor cannot shade itself, so shadows change nothing.
            if (shadows == Wide)
                Check.That(image.CountPixelsDifferingBy(unshaded!, 2) == 0, (name, "wide lamp shades a flat floor", image.CountPixelsDifferingBy(unshaded!, 2)));
            else
                Check.That(image.Pixel(Width / 2, Height / 2).R > 100, (name, "wide lamp", image.Pixel(Width / 2, Height / 2)));
            unshaded = image;
        }
        else foreach (var point in probes)
        {
            var (r, g, b) = image.Pixel(Width / 2 + (int)Math.Round(16 * point.X), Height / 2 + (int)Math.Round(16 * point.Z));
            var target = Reference(point, enabled, shadows, caster, highlight);
            var error = new[] { Math.Abs(r - target[0]), Math.Abs(g - target[1]), Math.Abs(b - target[2]) }.Max();
            Check.That(error <= 3, (name, i, frames[i], point, (r, g, b), string.Join(",", target)));
            worst = Math.Max(worst, error);
        }
        if (!native)
        {
            // Lavapipe and SwiftShader may round a shadow edge differently: allow one short row of
            // edge pixels, never a shifted shadow.
            var strays = image.CountPixelsDifferingBy(Rgb.Load(nativeFile), 2);
            parity = Math.Max(parity, strays);
            Check.That(strays <= 32, ("SDL vs web", i, frames[i], strays));
        }
    }
    Console.WriteLine($"{name} passed {frames.Length} frames, {probes.Length} floor probes per frame, {releases} atlas releases, max channel error {worst}/255");
    if (!native)
        Console.WriteLine($"Full-frame SDL and web comparison passed, at most {parity} pixels differ by more than 2/255");
}
