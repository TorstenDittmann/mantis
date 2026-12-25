// Press images in C# and let the page's worker turn them into GPU blocks. The blocks must hold the image
// closely, in both formats, at every level and for sizes that end inside a block.
// Usage: dotnet run tests/texture-press-smoke.cs
// CI web: Restore pressed textures in the page's worker and compare them with the originals
#:project Support/Mantis.TestSupport.csproj
#:project ../src/Mantis.Rendering/Mantis.Rendering.csproj
#:property PublishAot=false
using System.Text.Json;
using Mantis.Rendering;
using Mantis.TestSupport;
using Microsoft.Playwright;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-press-");
    File.Copy(Path.Combine(Repo.Root, "src/Mantis.Web/wwwroot/textures.js"), Path.Combine(scratch.Path, "textures.js"));
    File.WriteAllText(Path.Combine(scratch.Path, "index.html"), "<!doctype html><title>Pressed textures</title>");
    await using var server = await StaticSite.Start(scratch.Path);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync();
    await page.GotoAsync(server.Url + "index.html");
    await page.EvaluateAsync("""
        () => {
            const worker = new Worker('textures.js', { type: 'module' });
            window.restore = (text, format) => new Promise((resolve, reject) => {
                worker.onmessage = ({ data }) => data.error ? reject(new Error(data.error)) : resolve(data.blocks.toBase64?.() ?? btoa(Array.from(data.blocks, b => String.fromCharCode(b)).join('')));
                worker.onerror = event => reject(new Error(event.message));
                worker.postMessage({ id: 1, bytes: Uint8Array.from(atob(text), c => c.charCodeAt(0)), format });
            });
        }
        """);
    foreach (var (role, width, height, step, least) in new[]
    {
        (TextureRole.Color, 512, 512, 4, 34.0), (TextureRole.Data, 512, 256, 8, 32), (TextureRole.Normal, 260, 132, 4, 38), (TextureRole.Color, 300, 516, 8, 34)
    })
    {
        var format = role == TextureRole.Normal ? TextureFormat.Bc5 : TextureFormat.Bc7;
        var levels = Enumerable.Range(0, 3).Select(level => Picture(width >> level, height >> level, 1 << level, role)).ToArray();
        byte[] pressed = TexturePress.Encode(levels, width, height, role, step);
        string text = await page.EvaluateAsync<string>("([text, format]) => restore(text, format)", new object[] { Convert.ToBase64String(pressed), (int)format });
        byte[] blocks = Convert.FromBase64String(text);
        int at = 0;
        var found = new List<double>();
        for (int level = 0; level < levels.Length; level++)
        {
            int w = width >> level, h = height >> level, bytes = PreparedTexture.LevelBytes(format, w, h);
            var pixels = new byte[w * h * 4];
            TextureCodecs.Decode(format, blocks.AsSpan(at, bytes), w, h, pixels);
            at += bytes;
            found.Add(Ratio(levels[level], pixels, role == TextureRole.Normal ? 2 : 4));
        }
        Check.Equal(blocks.Length, at, "the page returned other levels");
        Console.WriteLine($"{role} {width} x {height}: {pressed.Length * 8.0 / width / height:0.00} bits per texel, {string.Join(", ", found.Select(f => $"{f:0.0} dB"))}");
        Check.That(found.All(f => f >= least), (role, width, height, "lost too much", found));
    }
    // A damaged file must end in an error or in some picture, and never hang the worker.
    var random = new Random(3);
    byte[] damaged = TexturePress.Encode([Picture(256, 256, 1, TextureRole.Data)], 256, 256, TextureRole.Data, 8);
    for (int i = 16; i < damaged.Length; i++) damaged[i] = (byte)random.Next(256);
    Console.WriteLine($"Damaged: {await Try(damaged)}");
    damaged[0] ^= 1;
    Check.That((await Try(damaged)).Contains("unknown format"), "another format was accepted");
    Console.WriteLine("Pressed textures passed");

    async Task<string> Try(byte[] bytes)
    {
        try
        {
            await page.EvaluateAsync<string>("text => restore(text, 1)", Convert.ToBase64String(bytes));
            return "a picture";
        }
        catch (PlaywrightException e) { return e.Message.Split('\n')[0]; }
    }
});

// Waves, edges and a little noise. A smaller level takes the average of what it covers.
static byte[] Picture(int width, int height, int scale, TextureRole role)
{
    var pixels = new byte[width * height * 4];
    Span<double> sum = stackalloc double[4];
    for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            sum.Clear();
            for (int sy = 0; sy < scale; sy++)
                for (int sx = 0; sx < scale; sx++)
                {
                    int px = x * scale + sx, py = y * scale + sy;
                    double noise = (uint)(px * 73856093 ^ py * 19349663) % 17 - 8.0, wave = Math.Sin(px * .11) * Math.Cos(py * .07);
                    sum[0] += 120 + 70 * wave + noise;
                    sum[1] += 110 + 60 * wave + noise + ((px / 40 + py / 24) % 2 == 0 ? 12 : -12);
                    sum[2] += 90 + 40 * wave + noise;
                    sum[3] += 128 + 60 * wave - noise;
                }
            int at = (y * width + x) * 4;
            for (int c = 0; c < 4; c++) pixels[at + c] = (byte)Math.Clamp(Math.Round(sum[c] / scale / scale), 0, 255);
            if (role == TextureRole.Normal) (pixels[at + 2], pixels[at + 3]) = (0, 255);
        }
    return pixels;
}

static double Ratio(byte[] a, byte[] b, int channels)
{
    double error = 0;
    for (int i = 0; i < a.Length; i++) if (i % 4 < channels) error += (a[i] - b[i]) * (a[i] - b[i]);
    return error == 0 ? 99 : 10 * Math.Log10(65025 / (error / (a.Length / 4 * channels)));
}
