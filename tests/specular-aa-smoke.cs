// Compare subpixel highlights with an 8 x 8 supersampled reference in linear light.
// Usage: dotnet run tests/specular-aa-smoke.cs -- [--out NEW_DIRECTORY]
// CI materials: Check specular antialiasing on curved and normal-mapped patches
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using Mantis.TestSupport;

const int Count = 32;
return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "specular-aa-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-specular-aa-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "specular-aa", web: false);
    RenderProbe.Native(native, TimeSpan.FromSeconds(90), Count.ToString());
    Verify("native", i => File.ReadAllBytes(Path.Combine(native, $"{i}.png")), output);
    RenderProbe.Build(browser, "specular-aa", web: true);
    var frames = (await RenderProbe.WebGpu(browser, "specular-aa", [("shots", new { count = Count })]))["shots"]!.AsArray();
    Check.Equal(Count, frames.Count);
    Verify("web", i => Convert.FromBase64String((string)frames[i]!), output);
});

static double Light(Rgb image, int x, int y)
{
    double c = image.Pixel(x, y).R / 255.0;
    return c <= .04045 ? c / 12.92 : Math.Pow((c + .055) / 1.055, 2.4);
}

static void Verify(string host, Func<int, byte[]> read, string? output)
{
    var images = new Rgb[Count];
    for (int i = 0; i < Count; i++)
    {
        var png = read(i);
        if (output != null) File.WriteAllBytes(Path.Combine(output, $"{host}-{i}.png"), png);
        images[i] = Rgb.FromPng(png);
        if (i % 2 == 0) continue;
        // Flat normals and a highlight broader than the pixel must both be left alone.
        var before = images[i - 1].Crop(8, 40, 24, 88);
        var after = images[i].Crop(8, 40, 24, 88);
        Check.That(Light(before, 8, 8) > .005 && Light(before, 8, 40) > .005, (host, i));
        Check.That(before.MaxChannelDifference(after) <= 1, (host, i));
    }
    foreach (var (name, y, referenceX) in new[] { ("curved", 16, 96), ("mapped", 112, 224) })
    {
        double rawError = 0, filteredError = 0, reference = 0;
        var raw = new double[Count / 2];
        var filtered = new double[Count / 2];
        for (int i = 0; i < raw.Length; i++)
        {
            var off = images[2 * i];
            var on = images[2 * i + 1];
            for (int v = -4; v < 4; v++)
                for (int u = -4; u < 4; u++)
                {
                    double expected = 0;
                    for (int dy = 0; dy < 8; dy++)
                        for (int dx = 0; dx < 8; dx++)
                            expected += Light(off, referenceX + u * 8 + dx, 64 + v * 8 + dy) / 64;
                    double a = Light(off, 16 + u, y + v), b = Light(on, 16 + u, y + v);
                    rawError += Math.Abs(a - expected);
                    filteredError += Math.Abs(b - expected);
                    raw[i] += a;
                    filtered[i] += b;
                    reference += expected;
                }
        }
        double swing = raw.Max() - raw.Min(), residual = filtered.Max() - filtered.Min();
        Console.WriteLine($"{host} {name} absolute error {rawError:F3} -> {filteredError:F3}, " +
            $"energy range {swing:F3} -> {residual:F3}, retained {filtered.Sum() / reference:P1}");
        Check.That(reference > 1 && rawError > 0 && swing > .1, (host, name));
        Check.That(filteredError < .7 * rawError && residual < .5 * swing, (host, name));
        Check.Close(1, filtered.Sum() / reference, .1);
    }
}
