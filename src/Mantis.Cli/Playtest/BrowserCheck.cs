using System.Diagnostics;
using System.Net;
using System.Text.Json.Nodes;
using Mantis.Game;

namespace Mantis.Cli;

/// <summary>
/// Load an exported page in a Chromium browser as a player does, with its loading step, and let it run. Then read the
/// pictures of a few ticks. Everything stays on this computer.
/// </summary>
internal sealed class BrowserCheck(string site, string results)
{
    private static readonly TimeSpan Loading = TimeSpan.FromSeconds(240), Playing = TimeSpan.FromSeconds(5);
    private const string Settled = """
        (() => {
            const notice = document.querySelector('#notice'), start = document.querySelector('#start');
            if (notice?.classList.contains('error') && !notice.hidden) return 'error:' + notice.textContent;
            if (start && document.body.classList.contains('waiting')) { start.click(); return ''; }
            return document.body.dataset.ready === 'true' ? 'ready' : '';
        })()
        """;

    public JsonObject Run(int[] moments, CancellationToken token) => RunAsync(moments, token).GetAwaiter().GetResult();

    private async Task<JsonObject> RunAsync(int[] moments, CancellationToken token)
    {
        if (ChromeSession.Find() is not { } program)
            return new() { ["skipped"] = "No Chromium browser was found. Install Chrome, Edge or Chromium, or set MANTIS_BROWSER to its program file." };
        using var server = new StaticServer(site);
        // A graphics card first. Without one, the browser's software renderer.
        ChromeSession? chrome = null;
        string? adapter = null;
        foreach (bool software in (bool[])[false, true])
        {
            if (chrome != null) await chrome.DisposeAsync();
            try { chrome = await ChromeSession.Start(program, software, token); }
            catch (Exception e) when (e is IOException or TimeoutException or System.Net.WebSockets.WebSocketException)
            {
                return new() { ["skipped"] = $"The browser did not start. {e.Message}" };
            }
            await chrome.Navigate(server.Address + "blank", token);
            adapter = (string?)await chrome.Evaluate("""
                (async () => {
                    const adapter = await navigator.gpu?.requestAdapter();
                    return adapter ? [adapter.info?.vendor, adapter.info?.architecture, adapter.info?.description].filter(Boolean).join(' ') || 'unknown' : null;
                })()
                """, token);
            if (adapter != null) break;
        }
        await using var _ = chrome!;
        if (adapter == null) return new() { ["skipped"] = "The browser offers no WebGPU here, not even in software." };
        bool simulated = adapter.Contains("swiftshader", StringComparison.OrdinalIgnoreCase) || adapter.Contains("llvmpipe", StringComparison.OrdinalIgnoreCase);

        var faults = new List<PlaytestFault>();
        chrome!.Forget();
        var clock = Stopwatch.StartNew();
        await chrome.Navigate(server.Address + "?replay=1", token);
        string state = await Settle(chrome, Loading, token);
        double loadingMs = clock.Elapsed.TotalMilliseconds;
        JsonObject? played = null;
        if (state == "ready")
        {
            int before = await Frames(chrome, token);
            await Task.Delay(Playing, token);
            int drawn = await Frames(chrome, token) - before;
            played = new() { ["pictures"] = drawn, ["seconds"] = Playing.TotalSeconds };
            string after = (string?)await chrome.Evaluate(Settled, token) ?? "";
            if (after.StartsWith("error:", StringComparison.Ordinal)) state = after;
            else if (drawn == 0 && before >= 0)
                faults.Add(new("pageFrozen", PlaytestFault.Fault, null, $"The page loads, then draws nothing for {Playing.TotalSeconds} seconds.",
                    "Open the page and read its console."));
        }
        if (state.StartsWith("error:", StringComparison.Ordinal))
            faults.Add(new("pageCrash", PlaytestFault.Fault, null, $"The page {(played == null ? "fails while it loads" : "stops while it plays")} and shows \"{Cut(state[6..])}\".",
                "Players see this error. The console lines in the evidence name the place. Captures and ?tick= links skip a part of the loading, so test with the plain page.",
                new() { ["console"] = PlaytestFault.List(chrome.Errors.Take(6).Select(Cut)) }));
        else if (state.Length == 0)
            faults.Add(new("pageStuck", PlaytestFault.Fault, null, $"The page does not finish loading within {Loading.TotalSeconds} seconds.",
                "Open the page and watch what it is loading.", new() { ["console"] = PlaytestFault.List(chrome.Errors.Take(6).Select(Cut)) }));
        else if (chrome.Errors.Count > 0)
            faults.Add(new("pageErrors", PlaytestFault.Warning, null, $"The page reports {chrome.Errors.Count} errors in its console.", "Fix what the lines name.",
                new() { ["console"] = PlaytestFault.List(chrome.Errors.Distinct().Take(6).Select(Cut)) }));

        string? picture = null;
        // A page for players ignores settings in its address, so only the workbench page can show a tick.
        if (state == "ready" && (bool?)await chrome.Evaluate("!!document.querySelector('footer')", token) == true)
        {
            var black = new List<int>();
            int[] chosen = [.. new[] { moments[moments.Length / 3], moments[2 * moments.Length / 3] }.Distinct()];
            foreach (int tick in chosen)
            {
                chrome.Forget();
                await chrome.Navigate(FormattableString.Invariant($"{server.Address}?capture=1&tick={tick}"), token);
                if (await Settle(chrome, Loading, token) != "ready") break;
                await chrome.Evaluate("(async () => { for (let i = 0; i < 600 && !(window.mantisRenderer.frames > 0 && !window.mantisRenderer.busy); i++) await new Promise(r => setTimeout(r, 50)); })()", token);
                if ((string?)await chrome.Evaluate("(async () => await window.mantisRenderer.png())()", token) is not { Length: > 0 } png) break;
                byte[] data = Convert.FromBase64String(png);
                var image = Assets.ReadPng(new MemoryStream(data));
                if (new PlaytestPicture(image.Width, image.Height, image.Pixels).Black) black.Add(tick);
                File.WriteAllBytes(picture = Path.Combine(results, "browser.png"), data);
            }
            if (black.Count == chosen.Length)
                faults.Add(new("pageBlack", PlaytestFault.Fault, black[0], "The page draws black pictures.", "Compare the same ticks on the desktop sheet.",
                    new() { ["ticks"] = PlaytestFault.List(black) }));
        }
        return new()
        {
            ["browser"] = Path.GetFileName(program), ["adapter"] = adapter, ["software"] = simulated,
            ["loadingMs"] = Math.Round(loadingMs), ["loadingMeasuredOn"] = "this computer, without a network" + (simulated ? " and on a software renderer" : ""),
            ["megabytes"] = Math.Round(server.Sent / 1e6, 1), ["played"] = played, ["picture"] = picture,
            ["faults"] = new JsonArray([.. faults.Select(f => f.ToJson())])
        };
    }

    private static async Task<int> Frames(ChromeSession chrome, CancellationToken token) =>
        (int?)await chrome.Evaluate("window.mantisRenderer?.frames ?? -1", token) ?? -1;

    private static async Task<string> Settle(ChromeSession chrome, TimeSpan limit, CancellationToken token)
    {
        var clock = Stopwatch.StartNew();
        while (clock.Elapsed < limit)
        {
            if ((string?)await chrome.Evaluate(Settled, token) is { Length: > 0 } state) return state;
            await Task.Delay(200, token);
        }
        return "";
    }

    private static string Cut(string text) => text.Length > 400 ? text[..400] + "…" : text;

    /// <summary>Serves one folder to this computer.</summary>
    private sealed class StaticServer : IDisposable
    {
        private readonly HttpListener _listener;
        private readonly string _root;
        private long _sent;

        public string Address { get; }
        public long Sent => Interlocked.Read(ref _sent);

        public StaticServer(string root)
        {
            _root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
            for (int attempt = 0; ; attempt++)
            {
                Address = $"http://localhost:{Random.Shared.Next(20_000, 60_000)}/";
                _listener = new() { Prefixes = { Address } };
                try { _listener.Start(); break; }
                catch (HttpListenerException) when (attempt < 20) { }
            }
            _ = Accept();
        }

        private async Task Accept()
        {
            while (_listener.IsListening)
            {
                HttpListenerContext context;
                try { context = await _listener.GetContextAsync(); }
                catch (Exception e) when (e is HttpListenerException or ObjectDisposedException or InvalidOperationException) { return; }
                _ = Task.Run(() => Respond(context));
            }
        }

        private void Respond(HttpListenerContext context)
        {
            var response = context.Response;
            try
            {
                string path = Uri.UnescapeDataString(context.Request.Url!.AbsolutePath).TrimStart('/');
                if (path is "blank" or "favicon.ico") response.ContentType = "text/html";
                else if (LivePage.Find(_root, path.Length == 0 ? "index.html" : path) is { } file)
                {
                    using var body = File.OpenRead(file);
                    response.ContentType = LivePage.ContentType(Path.GetExtension(file));
                    response.ContentLength64 = body.Length;
                    if (context.Request.HttpMethod == "GET") body.CopyTo(response.OutputStream);
                    Interlocked.Add(ref _sent, body.Length);
                }
                else response.StatusCode = 404;
                response.Close();
            }
            catch (Exception e) when (e is IOException or HttpListenerException or UnauthorizedAccessException or ObjectDisposedException) { response.Abort(); }
        }

        public void Dispose() => _listener.Close();
    }
}
