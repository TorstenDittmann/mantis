// Compare area lights with the sum over many small lamps, and check light layers, shadow layers and falloff, on the
// desktop and in the browser.
//   panel, window, satin   a rectangle above the floor, one that stands on it, and the highlight of the first
//   far                    a tiny rectangle lights like a point light with a cosine
//   mirror                 a polished floor shows the rectangle at its place, size and brightness
//   layers, casters        only the half floor in the light's layer is lit, and only the caster in its shadow layers shades
//   linear, even           light that fades with the distance and light that does not fade
// Usage: dotnet run tests/area-lights-smoke.cs -- [--out NEW_DIRECTORY]
// CI lighting: Compare area lights with a sum of small lamps and check light layers
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Numerics;
using Mantis.TestSupport;

const int Width = 193, Height = 129;
string[] shots = ["none", "panel", "window", "satin", "far", "mirror", "plain", "layers", "linear", "even", "casters", "shaded"];
var eye = new Vector3(0, 10, 0);

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "area-lights-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-area-lights-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "area-lights", web: false);
    RenderProbe.Native(native, TimeSpan.FromSeconds(90), shots);
    var desktop = shots.ToDictionary(s => s, s => Rgb.Load(Path.Combine(native, $"{s}.png")));
    Save(desktop, "desktop");
    Judge(desktop, "desktop");
    RenderProbe.Build(browser, "area-lights", web: true);
    var pngs = (await RenderProbe.WebGpu(browser, "area-lights", [("all", new { width = Width, height = Height, shots })]))["all"]!.AsArray();
    var web = shots.Zip(pngs).ToDictionary(p => p.First, p => Rgb.FromPng(Convert.FromBase64String((string)p.Second!)));
    Save(web, "browser");
    Judge(web, "browser");
    foreach (var shot in shots)
        Check.That(desktop[shot].CountPixelsDifferingBy(web[shot], 2) <= 32, (shot, "desktop and browser differ", desktop[shot].CountPixelsDifferingBy(web[shot], 2)));

    void Save(Dictionary<string, Rgb> frames, string host)
    {
        if (output is null) return;
        foreach (var (shot, frame) in frames) File.WriteAllBytes(Path.Combine(output, $"{host}-{shot}.png"), frame.Png());
    }
});

static double Linear(byte v) => v <= 10 ? v / 255.0 / 12.92 : Math.Pow((v / 255.0 + .055) / 1.055, 2.4);

void Judge(Dictionary<string, Rgb> frames, string host)
{
    // Radiance at a point of the floor without the ambient light.
    double At(string shot, double x, double z)
    {
        int px = Width / 2 + (int)Math.Round(16 * x), py = Height / 2 + (int)Math.Round(16 * z);
        return Linear(frames[shot].Pixel(px, py).R) - Linear(frames["none"].Pixel(px, py).R);
    }

    // The mean error over the lit floor, relative to its mean light, and the worst error of one point.
    void Compare(string shot, Func<Vector3, double> reference, double mean, double worst)
    {
        double off = 0, sum = 0, most = 0;
        for (double x = -5.5; x <= 5.5; x += .5)
            for (double z = -3.5; z <= 3.5; z += .5)
            {
                double want = reference(new((float)x, 0, (float)z)), got = At(shot, x, z);
                off += Math.Abs(want - got);
                sum += want;
                most = Math.Max(most, Math.Abs(want - got));
            }
        double brightest = 0;
        for (double x = -5.5; x <= 5.5; x += .5) brightest = Math.Max(brightest, reference(new((float)x, 0, 0)));
        Console.WriteLine($"{host} {shot}: {off / sum:P1} from the reference on average, {most / brightest:P1} of the brightest point at worst");
        Check.That(off / sum < mean && most / brightest < worst, (host, shot, off / sum, most / brightest));
    }

    Vector3 down = -Vector3.UnitY, x = Vector3.UnitX, z = Vector3.UnitZ;
    Compare("panel", p => Rectangle(p, new(.5f, 1.2f, 0), down, x * 1.5f, z * .5f, 4, 12, 1, false), .07, .03);
    Compare("window", p => Rectangle(p, new(-4, 1, 0), x, z * 2, Vector3.UnitY, 8, 14, 1, false), .1, .06);
    Compare("satin", p => Rectangle(p, new(.5f, 1.2f, 0), down, x * 1.5f, z * .5f, 4, 12, .4, true), .08, .12);
    Compare("far", p => Rectangle(p, new(0, 2, 0), down, x * .05f, z * .05f, 6, 12, 1, false), .05, .02);
    Compare("plain", p => Lamp(p, 2), .03, .02);
    Compare("linear", p => Lamp(p, 1), .03, .02);
    Compare("even", p => Lamp(p, 0), .03, .02);
    Compare("layers", p => p.X >= 0 ? Lamp(p, 2) : 0, .04, .02);

    // The eye at 10 units sees the light at 3 units in the floor, shrunk by 10 / 13. Its radiance is 1 / 8.
    double Seen(double x) => Linear(frames["mirror"].Pixel(Width / 2 + (int)(16 * x), Height / 2).R);
    double inside = Seen(0), edge = Seen(1.25), outside = Seen(2.2);
    Console.WriteLine($"{host} mirror: {inside:0.0000} in the middle, {edge:0.0000} near the edge, {outside:0.0000} beside the light, which has {1 / 8.0:0.0000}");
    Check.That(Math.Abs(inside * 8 - 1) < .05 && Math.Abs(edge * 8 - 1) < .1 && outside * 8 < .1, (host, "the floor mirrors the light", inside, edge, outside));

    double shade = At("casters", -2, 0), clear = At("casters", 2, 0), plain = At("plain", 2, 0), under = At("shaded", -2, 0), open = At("shaded", 2, 0);
    Console.WriteLine($"{host} casters: {shade:0.0000} behind the first block, {clear:0.0000} behind the second, which is left out; under an area light {under:0.0000} and {open:0.0000}");
    Check.That(shade < .05 * plain && Math.Abs(clear / plain - 1) < .02, (host, "the light picks its casters", shade, clear, plain));
    Check.That(under < .05 * open, (host, "an area light casts a shadow", under, open));
}

double Window(double d, double range) => Math.Pow(Math.Max(0, 1 - Math.Pow(d / range, 4)), 2);

double Lamp(Vector3 p, double falloff)
{
    var to = new Vector3(0, 2, 0) - p;
    double d = to.Length();
    return Reflected(p, to / (float)d, 1, true) * 6 * Window(d, 12) * Math.Pow(d, -falloff);
}

// The sum over 60 x 40 lamps on the rectangle.
double Rectangle(Vector3 p, Vector3 center, Vector3 facing, Vector3 side, Vector3 rise, double power, double range, double roughness, bool highlight)
{
    const int across = 60, along = 40;
    double sum = 0;
    for (int i = 0; i < across; i++)
        for (int j = 0; j < along; j++)
        {
            var to = center + side * ((i + .5f) / across * 2 - 1) + rise * ((j + .5f) / along * 2 - 1) - p;
            double d2 = to.LengthSquared();
            var l = to / (float)Math.Sqrt(d2);
            double shines = -Vector3.Dot(l, facing);
            if (shines > 0 && l.Y > 0) sum += Reflected(p, l, roughness, highlight) * shines / d2;
        }
    return sum / (across * along) * power * Window((center - p).Length(), range);
}

// A .25 dielectric with a GGX highlight, as in lit.frag.
double Reflected(Vector3 p, Vector3 l, double roughness, bool highlight)
{
    var v = Vector3.Normalize(eye - p);
    var h = Vector3.Normalize(v + l);
    double nl = l.Y, nv = v.Y, nh = h.Y, a2 = Math.Pow(roughness, 4), f = 1 - nh * nh + a2 * nh * nh;
    double smith = nl * Math.Sqrt(nv * nv * (1 - a2) + a2) + nv * Math.Sqrt(nl * nl * (1 - a2) + a2);
    double fresnel = .04 + .96 * Math.Pow(1 - Vector3.Dot(v, h), 5);
    return nl * ((1 - fresnel) * .25 / Math.PI + (highlight ? fresnel * a2 / (Math.PI * f * f) * .5 / smith : 0));
}
