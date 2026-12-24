// Compare skin and hair on flat tiles with a scalar reference, then check skin, strands and fur under a light from
// behind against the same shapes with a hard surface, on the desktop and in the browser.
// Usage: dotnet run tests/hair-skin-smoke.cs -- [--out NEW_DIRECTORY]
// CI materials: Compare skin and hair with a scalar reference and light skin, strands and fur from behind on Vulkan and WebGPU
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 768, Height = 256;
// The numbers in hair-skin-fixture.cs.
double[] eye = [.3, .2, 3], lamp = [0, 0, 3];
double[][] suns = [Unit([.45, .72, .88]), Unit([-.5, .3, -.6]), [0, 0, 1], [0, 0, 1]];
double[] skinBase = [.7, .45, .35], hairBase = [.5, .3, .15];
(double[] Scatter, double Rough)[] skins = [([.5, .2, .1], .4), ([1, 0, .5], .7), ([.2, .2, .2], .3), ([.8, .5, .3], .5)];
(double Rough, double Backlight, double Lean, bool Upright)[] hairs = [(.2, 1, .035, false), (.35, .5, -.05, false), (.5, 2, .1, false), (.3, 1, .035, true)];
const double Depth = .1, Receiver = .4;

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "hair-skin-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-hair-skin-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    int[] frames = [0, 1, 2, 3, 4, 5];
    RenderProbe.Build(native, "hair-skin", web: false);
    RenderProbe.Native(native, TimeSpan.FromSeconds(90), [.. frames.Select(f => $"{f}")]);
    Verify("sdl", [.. frames.Select(f => Rgb.Load(Path.Combine(native, $"{f}.png")))], output);
    RenderProbe.Build(browser, "hair-skin", web: true);
    var pages = await RenderProbe.WebGpu(browser, "hair-skin", [("all", new { frames })]);
    Verify("webgpu", [.. pages["all"]!.AsArray().Select(r => RenderProbe.Frame(r!, true, "", null, ""))], output);
});

static double Dot(double[] a, double[] b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
static double[] Unit(double[] a) => Scale(a, 1 / Math.Sqrt(Dot(a, a)));
static double[] Scale(double[] a, double s) => [a[0] * s, a[1] * s, a[2] * s];
static double[] Add(double[] a, double[] b) => [a[0] + b[0], a[1] + b[1], a[2] + b[2]];
static double Clamp(double x) => Math.Clamp(x, 0, 1);
static double Srgb(double x) => 255 * (Clamp(x) <= .0031308 ? 12.92 * Clamp(x) : 1.055 * Math.Pow(Clamp(x), 1 / 2.4) - .055);

// GGX with height-correlated Smith masking for a white source of irradiance pi, on a dielectric without diffuse light.
static double Specular(double rough, double[] n, double[] v, double[] l)
{
    double nl = Dot(n, l), nv = Dot(n, v);
    if (nl <= 0) return 0;
    var h = Unit(Add(v, l));
    double nh = Dot(n, h), a2 = Math.Pow(rough, 4);
    double Masking(double c) => (Math.Sqrt(1 + a2 * (1 / (c * c) - 1)) - 1) / 2;
    var distribution = a2 / Math.Pow(1 - (1 - a2) * nh * nh, 2);
    return Fresnel(.04, Dot(v, h)) * distribution / (1 + Masking(nv) + Masking(nl)) / (4 * nv);
}
static double Fresnel(double f0, double c) => f0 + (1 - f0) * Math.Pow(1 - Clamp(c), 5);

// Wrapped diffuse light that keeps its energy: ((nl + w) / (1 + w))^(1 + w) (2 + w) / (2 + 2w), per color.
double[] Skin(int tile, double[] v, double[] l, double seen)
{
    var (scatter, rough) = skins[tile];
    double[] n = [0, 0, 1];
    var most = scatter.Max();
    return [.. scatter.Select((w, c) =>
    {
        var wrap = Math.Pow(Clamp((l[2] + w) / (1 + w)), 1 + w) * (2 + w) / (2 + 2 * w);
        var light = skinBase[c] * (1 - Fresnel(.04, Dot(v, Unit(Add(v, l))))) * wrap + Specular(rough, n, v, l);
        return light * Math.Pow(seen, Math.Clamp(most / Math.Max(w, 1e-3), 1, 3));
    })];
}

// Karis 2016, "Physically Based Hair Shading in Unreal", with angles instead of the shader's shortcuts.
double[] Hair(int tile, double[] v, double[] l, double seen)
{
    var (rough, backlight, lean, upright) = hairs[tile];
    double[] t = upright ? [0, 0, 1] : [0, -1, 0];
    double thetaL = Math.Asin(Dot(t, l)), thetaV = Math.Asin(Dot(t, v)), cosD = Math.Cos((thetaV - thetaL) / 2);
    double[] across = Add(l, Scale(t, -Dot(t, l))), facing = Unit(Add(v, Scale(t, -Dot(t, v))));
    // A light along the strand has no angle around it. The shader then takes a right angle.
    var phi = Math.Acos(Math.Clamp(Dot(across, facing) / Math.Sqrt(Dot(across, across) + 1e-6), -1, 1));
    double sum = Math.Sin(thetaL) + Math.Sin(thetaV), width = Math.Max(rough * rough, .03);
    double Lobe(double w, double x) => Math.Exp(-x * x / (2 * w * w)) / (w * Math.Sqrt(2 * Math.PI));
    var surface = Lobe(width, sum + 2 * lean) * Math.Cos(phi / 2) / 4 * Fresnel(.0465, Math.Sqrt(Clamp((1 + Dot(v, l)) / 2)));
    double index = 1.19 / cosD + .36 * cosD, h = (1 + (.6 - .8 * Math.Cos(phi)) / index) * Math.Cos(phi / 2);
    var enters = 1 - Fresnel(.0465, cosD * Math.Sqrt(Math.Max(0, 1 - h * h)));
    var through = backlight * Lobe(width / 2, sum - lean) * Math.Exp(-3.65 * Math.Cos(phi) - 3.98) * enters * enters;
    var edge = Fresnel(.0465, cosD / 2);
    var second = Lobe(2 * width, sum - 4 * lean) * Math.Exp(17 * Math.Cos(phi) - 16.78) * (1 - edge) * (1 - edge) * edge;
    var luma = .2126 * hairBase[0] + .7152 * hairBase[1] + .0722 * hairBase[2];
    var wrap = (Dot(facing, l) + 1) / 4;
    return [.. hairBase.Select(c => Math.PI * seen * (surface
        + through * Math.Pow(c, Math.Sqrt(Math.Max(0, 1 - h * h / (index * index))) / (2 * cosD))
        + second * Math.Pow(c, .8 / cosD) + Math.Sqrt(c) * wrap / Math.PI * Math.Pow(c / luma, 1 - seen)))];
}

// How far above the receiver a ray toward the light meets a sheet: 0 for none and null near the edge of one.
double? Gap(int frame, double x, double y, double lift)
{
    if (frame < 2) return 0;
    for (var i = 3; i >= 0; i--)
        for (var row = 0; row < 2; row++)
        {
            double z = .55 + .05 * i, x0 = -1 + .5 * i, y0 = -row;
            var s = frame == 3 ? (z - Receiver) / (lamp[2] - Receiver) : 0;
            double px = x + (lamp[0] - x) * s, py = y + (lamp[1] - y) * s;
            double inside = Math.Min(Math.Min(px - x0, x0 + .5 - px), Math.Min(py - y0, y0 + .5 - py));
            if (Math.Abs(inside) < (frame == 3 ? .1 : .03)) return null; // A lamp's shadow map is coarser.
            if (inside > 0) return Math.Max(0, z - Receiver - lift);
        }
    return 0;
}

double[]? Expected(int frame, int px, int py)
{
    double x = 2 * (px + .5) / Width - 1, y = 1 - 2 * (py + .5) / Height;
    int column = (int)((x + 1) * 2), row = y > 0 ? 0 : 1;
    // Derivatives of the texture coordinates do not reach across a tile's edge, but skip the pixels next to it.
    if (Math.Abs((x + 1) * 2 - Math.Round((x + 1) * 2)) < .02 || Math.Abs(y) < .02) return null;
    // Skin tests its shadow one depth above the surface.
    if (Gap(frame, x, y, row == 0 ? Depth : 0) is not { } gap) return null;
    var seen = Math.Exp(-gap / Depth);
    double[] world = [x, y, Receiver], v = Unit(Add(eye, Scale(world, -1)));
    var (l, scale) = (suns[frame], 1.0);
    if (frame == 3)
    {
        var toward = Add(lamp, Scale(world, -1));
        double d2 = Dot(toward, toward), ratio = d2 / 64;
        (l, scale) = (Unit(toward), 9 / Math.PI * Math.Pow(1 - ratio * ratio, 2) / d2);
    }
    var light = row == 0 ? Skin(column, v, l, seen) : Hair(column, v, l, seen);
    var color = row == 0 ? skinBase : hairBase;
    return [.. light.Select((c, i) => Srgb(c * scale + .12 * color[i]))];
}

void Verify(string host, Rgb[] images, string? output)
{
    if (output is not null)
        for (var i = 0; i < images.Length; i++)
            File.WriteAllBytes(Path.Combine(output, $"{host}-{i}.png"), images[i].Png());
    for (var frame = 0; frame < 4; frame++)
    {
        var (count, worst) = (0, 0.0);
        // The shadow frames reach the same exponent through a depth map. A lamp's bias, a texel of its shadow map,
        // moves the receiver toward the light, so a little more light passes than the distance alone allows.
        double tolerance = frame < 2 ? 2 : 4, brighter = frame == 3 ? 12 : tolerance;
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
            {
                if (Expected(frame, x, y) is not { } target) continue;
                var (r, g, b) = images[frame].Pixel(x, y);
                double high = Math.Max(r - target[0], Math.Max(g - target[1], b - target[2])), low = Math.Max(target[0] - r, Math.Max(target[1] - g, target[2] - b));
                var error = Math.Max(high, low);
                Check.That(low <= tolerance && high <= brighter, (host, frame, x, y, string.Join(", ", target.Select(c => c.ToString("0.0"))), (r, g, b)));
                worst = Math.Max(worst, error);
                count++;
            }
        Console.WriteLine($"{host} frame {frame}: {count} pixels within {worst:0.0}/255");
    }

    // The sun stands behind and to the right. Each shape spans 256 pixels, 128 to a world unit.
    Rgb soft = images[4], hard = images[5];
    // Skin just past the edge of the lit side is brighter than a hard surface there, and reddest.
    double red = 0, green = 0, blue = 0;
    int past = 0;
    var ambient = hard.Pixel(100, 170);
    for (var y = 30; y < 226; y++)
        for (var x = 30; x < 226; x++)
        {
            if (Math.Sqrt((x - 128) * (x - 128) + (y - 128) * (y - 128)) > 84 || hard.Pixel(x, y) != ambient) continue;
            var (r, g, b) = soft.Pixel(x, y);
            Check.That(r >= ambient.R && g >= ambient.G && b >= ambient.B, (host, "skin", x, y, (r, g, b), ambient));
            if (r < ambient.R + 12) continue;
            (red, green, blue, past) = (red + r - ambient.R, green + g - ambient.G, blue + b - ambient.B, past + 1);
        }
    Check.That(past > 400 && red > 1.5 * green && green > blue, (host, "skin", past, red, green, blue));
    // Strands and the rim of fur glow where a solid surface with the same shape stays darker.
    double Red(Rgb image, int left, int top, int right, int bottom) => image.Crop(left, top, right, bottom).Mean().R;
    var strands = (Red(soft, 310, 40, 460, 215), Red(hard, 310, 40, 460, 215));
    Check.That(strands.Item1 > 1.3 * strands.Item2, (host, "strands", strands));
    var rim = (Red(soft, 690, 100, 728, 160), Red(hard, 690, 100, 728, 160));
    Check.That(rim.Item1 > 1.15 * rim.Item2, (host, "fur rim", rim));
    // Fur stands out from its skin of radius .55, with gaps between the hairs.
    var ring = Enumerable.Range(0, 720).Select(k => (X: 640 + 128 * .665 * Math.Cos(k * Math.PI / 360), Y: 128 + 128 * .665 * Math.Sin(k * Math.PI / 360)))
        .Count(p => soft.Pixel((int)p.X, (int)p.Y).R > 32);
    Check.That(ring is > 90 and < 650, (host, "fur gaps", ring));
    Console.WriteLine($"{host}: {past} skin pixels past the light's edge glow, strands {strands.Item1:0} against {strands.Item2:0}, fur rim {rim.Item1:0} against {rim.Item2:0}, {ring} of 720 places between hairs filled");
}
