using Microsoft.Playwright;

namespace Mantis.TestSupport;

/// <summary>Chromium with WebGPU for reading exported Mantis pages.</summary>
public static class Browser
{
    // Chromium's WebGPU falls back to SwiftShader on machines without a GPU. Without a Vulkan compositor, headless
    // Chromium on Linux loses the device as soon as a page configures a WebGPU canvas. Chrome on macOS has no
    // Vulkan compositor and reports WebGPU as unavailable with those switches, so it keeps its own.
    public static readonly string[] WebGpuArgs = OperatingSystem.IsLinux()
        ? ["--enable-unsafe-webgpu", "--enable-unsafe-swiftshader", "--use-webgpu-adapter=swiftshader",
            "--enable-features=Vulkan", "--use-angle=vulkan"]
        : ["--enable-unsafe-webgpu", "--enable-unsafe-swiftshader", "--use-webgpu-adapter=swiftshader"];

    /// <summary>Start Chromium with WebGPU, or the browser in CHROMIUM_PATH. Without it, Playwright's own Chromium is installed on first use.</summary>
    public static Task<(IPlaywright Playwright, IBrowser Browser)> Launch(params string[] extraArgs) =>
        LaunchWithArgs([.. WebGpuArgs, .. extraArgs]);

    /// <summary>Use exactly these switches, e.g. to benchmark without forcing a software adapter.</summary>
    public static async Task<(IPlaywright Playwright, IBrowser Browser)> LaunchWithArgs(string[] args)
    {
        var path = Environment.GetEnvironmentVariable("CHROMIUM_PATH");
        if (string.IsNullOrEmpty(path) && Microsoft.Playwright.Program.Main(["install", "chromium"]) != 0)
            throw new InvalidOperationException("Could not install Playwright's Chromium. Set CHROMIUM_PATH to a Chromium or Chrome binary.");
        var playwright = await Playwright.CreateAsync();
        var browser = await playwright.Chromium.LaunchAsync(new()
        {
            ExecutablePath = string.IsNullOrEmpty(path) ? null : path,
            Args = args,
        });
        return (playwright, browser);
    }

    /// <summary>Collect uncaught page errors and WebGPU validation messages, which gpu.js logs as console errors.</summary>
    public static List<string> Errors(IPage page)
    {
        var found = new List<string>();
        page.PageError += (_, error) => found.Add(error);
        page.Console += (_, message) =>
        {
            if (message.Type == "error" && message.Text.StartsWith("WebGPU:", StringComparison.Ordinal))
                found.Add(message.Text);
        };
        return found;
    }

    /// <summary>
    /// Draw the page's first frame on a canvas 16 pixels high. A loading page fills the window with its canvas and
    /// draws again once its bars have taken their part, so a test that reads the settled frame pays for two. The
    /// size change starts the second frame without any history, small first frame or not. Call before GotoAsync.
    /// </summary>
    public static Task SmallFirstFrame(IPage page) => page.AddInitScriptAsync("""
        const small = new CSSStyleSheet()
        small.replaceSync('.loading main { height: 16px }')
        document.adoptedStyleSheets = [small]
        """);

    /// <summary>Pause at the start for a state replay. Only seek to a preview and read pixels for --out.</summary>
    public static async Task OpenReplay(IPage page, string url, string[] args, int previewTick, string file)
    {
        int output = Array.IndexOf(args, "--out");
        await page.GotoAsync(output < 0 ? $"{url}?tick=0" : $"{url}?tick={previewTick}&capture=1");
        await page.WaitForSelectorAsync("body[data-ready], #notice.error");
        Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
        if (output >= 0)
        {
            var directory = Directory.CreateDirectory(args[output + 1]);
            File.WriteAllBytes(Path.Combine(directory.FullName, file), await FramePng(page));
        }
    }

    /// <summary>Ask the page to keep its frames readable. Headless browsers cannot read a WebGPU canvas.</summary>
    public static string Capture(string url)
    {
        var fragment = url.IndexOf('#') is var hash and >= 0 ? url[hash..] : "";
        var path = url[..(url.Length - fragment.Length)];
        return path + (path.Contains('?') ? (path.EndsWith('?') ? "" : "&") : "?") + "capture=1" + fragment;
    }

    /// <summary>The last frame a capture=1 page drew, as PNG bytes. Headless browsers cannot read a WebGPU canvas.</summary>
    public static async Task<byte[]> FramePng(IPage page) =>
        Convert.FromBase64String(await page.EvaluateAsync<string>("window.mantisRenderer.png()"));

    /// <summary>The last frame a capture=1 page drew, as RGB.</summary>
    public static async Task<Rgb> Frame(IPage page) => Rgb.FromPng(await FramePng(page));

    /// <summary>
    /// Run action, such as a key press, then wait until a capture=1 page has drawn after it and return that frame
    /// as PNG bytes. State changes apply when the event is handled, so any frame drawn later shows them.
    /// </summary>
    public static async Task<byte[]> FrameAfter(IPage page, Func<Task> action, int timeoutSeconds = 180)
    {
        var before = await page.EvaluateAsync<int>("window.mantisRenderer.frames");
        await action();
        await page.WaitForFunctionAsync($"window.mantisRenderer.frames > {before} && !window.mantisRenderer.busy",
            null, new() { Timeout = timeoutSeconds * 1000 });
        return await FramePng(page);
    }
}
