// Compare clear coats, lamp patterns and lens flares with references on the desktop and in the browser.
//   coat-*   lacquered balls, against pictures summed from the formulas: under a white sky, where paint and coat together
//            must never return more light than arrived, and under the sun, a lamp and an area light
//   floor-*  a picture and a profile of a lamp on a floor, against the same picture looked up for every pixel
//   fog-*    a lamp that throws bars through fog, against a fine march, also with a shadow, at half resolution and in dust
//   flare-*  an edge that slides over a lamp and the sun, against the share of the disk that it leaves, and thin wires in
//            front of a lamp under temporal anti-aliasing, where the flare must hold still
// Usage: dotnet run tests/coat-pattern-flare-smoke.cs -- [--out NEW_DIRECTORY]
// CI lighting: Compare clear coats, lamp patterns on a floor and in fog, and covered lens flares with references
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Numerics;
using Mantis.TestSupport;

const int Width = 240, Height = 160, Frames = 32;
// The places of the edge in thousandths of a unit. At the lamp it stands twice as far from the middle.
int[] edges = [-200, -125, -90, -60, -30, 0, 30, 60, 90, 125, 200];
string[] coats = ["coat-white", "coat-white-soft", "coat-white-dull", "coat-white-half", "coat-black", "coat-black-soft", "coat-red-sun", "coat-red-metal-sun", "coat-white-soft-area"];
string[] fogs = ["fog-bars", "fog-bars-halved", "fog-bars-shadow", "fog-bars-dust"];
string[] shots = ["flare-none~first", .. coats, "coat-white-bare", "floor-plain", "floor-even", "floor-picture", "floor-wrapped", "floor-lobes",
    .. fogs, "fog-open-shadow", "fog-even-shadow", "flare-open", "flare-bloom", .. edges.Select(Edge), "flare-sun", "flare-sun-em500", "flare-sun-e500",
    .. Enumerable.Range(0, Frames).Select(f => $"flare-taa-wires~{f}"), "flare-none~between", .. Enumerable.Range(0, Frames).Select(f => $"flare-taa-e0~{f}"), "flare-all", "flare-none~last"];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "coat-pattern-flare-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-coat-pattern-flare-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "coat-pattern-flare", web: false);
    var references = coats.ToDictionary(c => c, Coat);
    foreach (var fog in fogs) references.Add(fog, Fog(fog));
    if (output != null)
        foreach (var (shot, want) in references)
        {
            static byte Byte(float v) => (byte)Math.Round(255 * Srgb(Math.Max(v, 0)));
            File.WriteAllBytes(Path.Combine(output, $"reference-{shot}.png"), new Rgb(Width, Height, [.. want.SelectMany(c => new[] { Byte(c.X), Byte(c.Y), Byte(c.Z) })]).Png());
        }
    RenderProbe.Native(native, TimeSpan.FromSeconds(240), shots);
    var desktop = shots.ToDictionary(s => s, s => Rgb.Load(Path.Combine(native, $"{s}.png")));
    Save(desktop, "desktop");
    Judge(desktop, "desktop");
    RenderProbe.Build(browser, "coat-pattern-flare", web: true);
    var pngs = (await RenderProbe.WebGpu(browser, "coat-pattern-flare", [("all", new { width = Width, height = Height, shots })]))["all"]!.AsArray();
    var web = shots.Zip(pngs).ToDictionary(p => p.First, p => Rgb.FromPng(Convert.FromBase64String((string)p.Second!)));
    Save(web, "browser");
    Judge(web, "browser");

    void Save(Dictionary<string, Rgb> frames, string host)
    {
        if (output is null) return;
        foreach (var (shot, frame) in frames) File.WriteAllBytes(Path.Combine(output, $"{host}-{shot}.png"), frame.Png());
    }

    void Judge(Dictionary<string, Rgb> frames, string host)
    {
        foreach (var coat in coats)
        {
            var (off, most, count, gain) = (0.0, 0.0, 0, 0.0);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    var want = references[coat][y * Width + x];
                    if (want.X < 0) continue;
                    var (r, g, b) = frames[coat].Pixel(x, y);
                    // The red and green of each pixel, as the encoded values that the eye sees.
                    double error = Math.Max(Math.Abs(r - 255 * Srgb(want.X)), Math.Abs(g - 255 * Srgb(want.Y)));
                    off += error;
                    most = Math.Max(most, error);
                    gain = Math.Max(gain, Linear(r) / .5);
                    count++;
                }
            Console.WriteLine($"{host} {coat}: {off / count:0.00} levels from the reference on average, {most:0.0} at most" + (Sky(coat) ? $", returns at most {gain:P1}" : ""));
            Check.That(off / count < 2.5 && most < (Sky(coat) ? 10 : 24), (host, coat, off / count, most));
            if (Sky(coat)) Check.That(gain <= 1.006, (host, coat, "returns more light than arrived", gain));
        }
        Floors("floor-picture", (x, z) => Painted(.5 + .5 * x / (2 * Math.Tan(.7)), .5 + .5 * z / (2 * Math.Tan(.7))));
        // Around a lamp that points to -Z with +X up, its right is -Y... the way a person in the lamp would see it.
        Floors("floor-wrapped", (x, z) =>
        {
            var ray = Vector3.Normalize(new((float)x, -2, (float)z));
            double turn = Math.Atan2(Vector3.Dot(ray, Vector3.Cross(-Vector3.UnitZ, Vector3.UnitX)), ray.X) / Math.Tau + .5;
            return Painted(turn - Math.Floor(turn), Math.Acos(ray.Z) / Math.PI);
        }, point: true);
        Floors("floor-lobes", (x, z) =>
        {
            var ray = Vector3.Normalize(new((float)x, -2, (float)z));
            double out1 = Math.Sqrt(x * x + z * z), lobe = Math.Sqrt(Math.Max(0, 1 - ray.Y * ray.Y)) * (1 + .8 * (out1 > 0 ? x / out1 : 1)) / 1.8;
            return new(lobe, lobe, lobe);
        }, point: true);
        foreach (var (plain, even) in new[] { ("floor-plain", "floor-even"), ("fog-open-shadow", "fog-even-shadow") })
            Check.That(frames[plain].MaxChannelDifference(frames[even]) <= 2, (host, even, "an even pattern changes nothing", frames[plain].MaxChannelDifference(frames[even])));

        foreach (var fog in fogs)
        {
            var want = Blocks([.. references[fog].Select(v => 255 * Srgb(v.X))]);
            var off = want.Zip(Blocks(Red(frames[fog])), (a, b) => Math.Abs(a - b)).Order().ToArray();
            double mean = off.Average(), most = off[(int)(.99 * off.Length)];
            Console.WriteLine($"{host} {fog}: {mean:0.00} levels from the reference on average, {most:0.0} at the 99th percentile, brightest {want.Max():0}");
            Check.That(mean < .5 && most < 9 && want.Max() > 40, (host, fog, mean, most));
        }

        double open = Glow("flare-open"), last = 1.01;
        Check.That(open > .05, (host, "the lamp has a flare", open));
        Check.Close(1, Glow("flare-bloom") / open, .03);
        foreach (int edge in edges)
        {
            // The part of the disk to the right of the edge, whose place doubles on the way to the lamp.
            double at = Math.Clamp(2 * edge / 1000.0 / .25, -1, 1), want = (Math.Acos(at) - at * Math.Sqrt(1 - at * at)) / Math.PI, got = Glow(Edge(edge)) / open;
            Console.WriteLine($"{host} flare with the edge at {edge / 1000.0:0.000}: {got:P0} where {want:P0} of the lamp is in sight");
            Check.That(Math.Abs(got - want) < .08 && got <= last, (host, "a flare fades as its light is covered", edge, got, want));
            last = got + .01;
        }
        double sun = Glow("flare-sun");
        Check.That(sun > .05 && Glow("flare-sun-e500") < .01 * sun, (host, "a wall covers the sun", sun, Glow("flare-sun-e500")));
        Check.Close(1, Glow("flare-sun-em500") / sun, .02);
        foreach (var shot in new[] { "wires", "e0" })
        {
            var glow = Enumerable.Range(8, Frames - 8).Select(f => Glow($"flare-taa-{shot}~{f}") / open).ToArray();
            Console.WriteLine($"{host} flare behind {shot} under temporal anti-aliasing: {glow.Min():P1} to {glow.Max():P1} over {glow.Length} frames");
            Check.That(glow.Min() > .2 && glow.Max() < .95 && glow.Max() - glow.Min() < .02, (host, shot, "the flare holds still", glow.Min(), glow.Max()));
        }
        Check.That(frames["flare-none~first"].SameAs(frames["flare-none~last"]), (host, "a scene without flares keeps its picture"));

        // The mean exposed light beside the lamp, where the flare stands alone.
        double Glow(string shot) => Enumerable.Range(62, 20).Average(y => Enumerable.Range(Width / 2 - 20, 40).Average(x => Exposed(frames[shot].Pixel(x, y).R)));

        void Floors(string shot, Func<double, double, (double R, double G, double B)> pattern, bool point = false)
        {
            double off = 0, most = 0;
            int count = 0;
            for (int y = 2; y < Height; y += 3)
                for (int x = 2; x < Width; x += 3)
                {
                    double px = (x + .5 - Width / 2) / 40, pz = (y + .5 - Height / 2) / 40, d2 = px * px + pz * pz + 4, d = Math.Sqrt(d2);
                    // Near its edge the cone fades, and a picture stands still outside it.
                    double angle = 2 / d, cone = point ? 1 : Smooth(Math.Cos(.7), Math.Cos(.2), angle);
                    if (cone <= 0) continue;
                    double light = 8 * Math.Pow(1 - d2 * d2 / 160000, 2) / d2 * cone;
                    var (r, g, b) = pattern(px, pz);
                    var half = Vector3.Normalize(Vector3.Normalize(new((float)-px, 2, (float)-pz)) + Vector3.UnitY);
                    double brdf = Direct(.5, 0, 1, 1, angle, half.Y, half.Y) / Math.PI;
                    var got = frames[shot].Pixel(x, y);
                    foreach (var (a, want) in new[] { (got.R, r), (got.G, g), (got.B, b) })
                    {
                        double error = Math.Abs(a - 255 * Srgb(want * light * brdf));
                        off += error;
                        most = Math.Max(most, error);
                        count++;
                    }
                }
            Console.WriteLine($"{host} {shot}: {off / count:0.00} levels from the reference on average, {most:0.0} at most");
            Check.That(off / count < 1.5 && most < 8, (host, shot, off / count, most));
        }
    }
});

static string Edge(int edge) => edge < 0 ? $"flare-em{-edge}" : $"flare-e{edge}";
static bool Sky(string coat) => !coat.Contains("sun") && !coat.Contains("area");
static double Linear(double v) => v <= 10 ? v / 255 / 12.92 : Math.Pow((v / 255 + .055) / 1.055, 2.4);
static double Srgb(double v) => v <= .0031308 ? 12.92 * v : 1.055 * Math.Pow(Math.Min(v, 1), 1 / 2.4) - .055;
static double[] Red(Rgb image) => [.. Enumerable.Range(0, Width * Height).Select(p => (double)image.Pixels[3 * p])];
static double[] Blocks(double[] values)
{
    const int size = 4, across = Width / size;
    var result = new double[across * (Height / size)];
    for (int p = 0; p < values.Length; p++) result[p / Width / size * across + p % Width / size] += values[p] / (size * size);
    return result;
}
static double Smooth(double a, double b, double x)
{
    x = Math.Clamp((x - a) / (b - a), 0, 1);
    return x * x * (3 - 2 * x);
}

// The light before the tone curve of post.frag.
static double Exposed(double v)
{
    double low = 0, high = 8, want = Linear(v);
    for (int i = 0; i < 40; i++)
    {
        double x = .5 * (low + high);
        if (x * (2.51 * x + .03) / (x * (2.43 * x + .59) + .14) < want) low = x;
        else high = x;
    }
    return low;
}

// The picture of the fixture in linear light, where 8 bits hold it.
static (double R, double G, double B) Painted(double u, double v) =>
    (Linear(255 * (.5 + .45 * Math.Sin(6 * Math.PI * u))), Linear(255 * v), Linear(255 * (1 - u * v)));

// A glTF metallic-roughness surface for one light, times pi.
static double Direct(double color, double metallic, double roughness, double nv, double nl, double nh, double vh)
{
    if (nl <= 0 || nv <= 0) return 0;
    double a2 = Math.Pow(roughness, 4), f = 1 - nh * nh + a2 * nh * nh;
    double lobe = a2 / (f * f) * .5 / (nl * Math.Sqrt(nv * nv * (1 - a2) + a2) + nv * Math.Sqrt(nl * nl * (1 - a2) + a2)), schlick = Math.Pow(1 - vh, 5);
    double plain = color * (1 - .04 - .96 * schlick) + lobe * (.04 + .96 * schlick), metal = lobe * (color + (1 - color) * schlick);
    return nl * (plain + (metal - plain) * metallic);
}

// The ball of the fixture, for each pixel whose normal is far enough from the edge. Others get -1.
Vector3[] Coat(string shot)
{
    double amount = shot.Contains("half") ? .5 : 1, gloss = shot.Contains("dull") ? .8 : shot.Contains("soft") ? .5 : .3, metal = shot.Contains("metal") ? 1 : 0;
    bool red = shot.Contains("red");
    Vector3 paint = shot.Contains("black") ? Vector3.Zero : red ? new(.6f, .05f, .03f) : Vector3.One;
    double rough = red ? .5 : 1;
    static double Fresnel(double c) => .04 + .96 * Math.Pow(1 - c, 5);
    // What one light returns, times pi: the coat on top, and the paint below for what passes the coat twice.
    double Layers(double color, Vector3 n, Vector3 l)
    {
        double nl = Vector3.Dot(n, l);
        if (nl <= 0) return 0;
        var h = Vector3.Normalize(l + Vector3.UnitZ);
        double nv = n.Z, nh = Math.Clamp(Vector3.Dot(n, h), 0, 1), vh = Math.Clamp(h.Z, 0, 1);
        return Direct(color, metal, rough, nv, nl, nh, vh) * (1 - amount + amount * (1 - Fresnel(nv)) * (1 - Fresnel(nl))) + amount * Direct(0, 0, gloss, nv, nl, nh, vh);
    }
    // Under a white sky the answer depends only on the angle.
    var white = new double[101];
    if (Sky(shot))
        Parallel.For(1, 101, i =>
        {
            const int rows = 300, columns = 200;
            double nv = i / 100.0, sum = 0;
            var n = new Vector3((float)Math.Sqrt(1 - nv * nv), 0, (float)nv);
            var side = Vector3.Cross(Vector3.UnitY, n);
            for (int row = 0; row < rows; row++)
                for (int column = 0; column < columns; column++)
                {
                    double up = (row + .5) / rows, flat = Math.Sqrt(1 - up * up), turn = Math.PI * (column + .5) / columns;
                    sum += Layers(paint.X, n, n * (float)up + side * (float)(flat * Math.Cos(turn)) + Vector3.UnitY * (float)(flat * Math.Sin(turn)));
                }
            white[i] = 2 * sum / (rows * columns);
        });
    var picture = new Vector3[Width * Height];
    Parallel.For(0, Width * Height, p =>
    {
        picture[p] = new(-1);
        float x = (p % Width + .5f - Width / 2) / 80, y = (Height / 2 - p / Width - .5f) / 80, z2 = 1 - x * x - y * y;
        // At the rim one pixel spans many angles.
        if (z2 < .04f) return;
        var n = new Vector3(x, y, MathF.Sqrt(z2));
        Vector3 Sum(Func<double, double> light) => new((float)light(paint.X), (float)light(paint.Y), (float)light(paint.Z));
        if (Sky(shot))
        {
            float at = 100 * n.Z;
            int i = Math.Min((int)at, 99);
            picture[p] = new((float)(.5 * (white[i] + (white[i + 1] - white[i]) * (at - i))));
            return;
        }
        if (shot.Contains("sun"))
        {
            var lamp = new Vector3(-2, 1, 2) - n;
            double d2 = lamp.LengthSquared(), strength = 6 / Math.PI * Math.Pow(1 - d2 * d2 / 20736, 2) / d2;
            picture[p] = Sum(c => .5 * (.5 * Layers(c, n, Vector3.Normalize(new(.5f, .6f, .8f))) + strength * Layers(c, n, Vector3.Normalize(lamp))));
            return;
        }
        // The area light as 24 x 48 lamps.
        Vector3 facing = Vector3.Normalize(new(0, -1, -1)), rise = Vector3.Cross(facing, Vector3.UnitX);
        picture[p] = Sum(c =>
        {
            double sum = 0;
            for (int i = 0; i < 24 * 48; i++)
            {
                var to = new Vector3(0, 2.5f, 2.5f) + Vector3.UnitX * (((i % 48) + .5f) / 24 - 1) + rise * ((i / 48 + .5f) / 24 - .5f) - n;
                double d2 = to.LengthSquared();
                var l = Vector3.Normalize(to);
                sum += Math.Max(0, -Vector3.Dot(l, facing)) / d2 * Layers(c, n, l);
            }
            double far = (new Vector3(0, 2.5f, 2.5f) - n).LengthSquared();
            return .5 * 20 / Math.PI * Math.Pow(1 - far * far / 160000, 2) * sum / (24 * 48);
        });
    });
    return picture;
}

// The bars scattered toward the eye by the fog of the fixture, in front of black.
Vector3[] Fog(string shot)
{
    const double density = .08, g = .4;
    const int samples = 2000;
    bool dust = shot.Contains("dust"), shade = shot.Contains("shadow");
    Vector3 eye = new(0, 1.5f, 7), lamp = new(0, 3, 0), low = new(.5f, 1.95f, -1.5f), high = new(1.3f, 2.05f, 1.5f);
    double tan = Math.Tan(Math.PI / 6);
    var picture = new Vector3[Width * Height];
    Parallel.For(0, Width * Height, p =>
    {
        var ray = Vector3.Normalize(new((float)(((p % Width + .5) / Width * 2 - 1) * tan * Width / Height), (float)((1 - (p / Width + .5) / Height * 2) * tan), -1));
        double end = 14;
        if (ray.Y < 0) end = Math.Min(end, -1.5 / ray.Y);
        if (shade) end = Math.Min(end, Enter(eye, ray, low, high));
        double step = end / samples, depth = 0, sum = 0;
        for (int k = 0; k < samples; k++)
        {
            var at = eye + ray * (float)((k + .5) * step);
            if (dust && (Math.Abs(at.X) > 4 || at.Y > 3 || Math.Abs(at.Z) > 3)) continue;
            var to = lamp - at;
            double d2 = to.LengthSquared(), light = Math.Pow(Math.Max(0, 1 - d2 * d2 / 2401), 2) / Math.Max(d2, .01);
            var toward = Vector3.Normalize(to);
            light *= Smooth(Math.Cos(.7), Math.Cos(.5), toward.Y);
            if (light > 0 && (!shade || Enter(at, to, low, high) >= 1))
            {
                light *= Linear(255 * (.5 + .5 * Math.Cos(8 * Math.PI * (.5 - .5 * to.X / (to.Y * Math.Tan(.7))))));
                sum += Math.Exp(-depth - .5 * density * step) * density * .9 * 48 * light * (1 - g * g) / (4 * Math.PI * Math.Pow(1 + g * g - 2 * g * Vector3.Dot(ray, toward), 1.5)) * step;
            }
            depth += density * step;
        }
        // This world blends encoded colors by how much the fog covers.
        double covered = 1 - Math.Exp(-depth);
        picture[p] = new(covered > 1e-6 ? (float)Linear(255 * Srgb(sum / covered) * covered) : 0);
    });
    return picture;
}

// Where a ray enters a box, in lengths of the ray.
static double Enter(Vector3 from, Vector3 ray, Vector3 low, Vector3 high)
{
    Vector3 a = (low - from) / ray, b = (high - from) / ray, near = Vector3.Min(a, b), far = Vector3.Max(a, b);
    float first = Math.Max(near.X, Math.Max(near.Y, near.Z)), last = Math.Min(far.X, Math.Min(far.Y, far.Z));
    return first <= last && last > 0 ? Math.Max(first, 0) : double.PositiveInfinity;
}
