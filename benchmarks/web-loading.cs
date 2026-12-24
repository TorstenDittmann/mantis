// dotnet run benchmarks/web-loading.cs -- BROWSER VISITS SITE [SITE...]
// Opens each exported site in a fresh Chrome or Edge profile, visits it several times and prints how long it took to start
// and which frames of the first 15 seconds took longest. Serves the files compressed from loopback at about 50 Mbit/s.
// Keep the window in front, because a browser draws no frames for a hidden page.
#:property PublishAot=false
#:property JsonSerializerIsReflectionEnabledByDefault=true
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Text;

string chrome = args[0];
int visits = int.Parse(args[1]);
const double BytesPerSecond = 50e6 / 8;
const string Probe = """
<script>
{
  const log = [], gaps = [], long = [];
  const note = () => { const n = document.querySelector('#loaded'); if (!n) return setTimeout(note, 5);
    let last = ''; const rec = () => { const t = n.textContent.replace(/[\d.]+/g, '#'); if (t !== last) log.push([Math.round(performance.now()), last = t]); };
    new MutationObserver(rec).observe(n, { childList: true, characterData: true, subtree: true }); rec(); };
  note();
  new PerformanceObserver(l => { for (const e of l.getEntries()) long.push([Math.round(e.startTime), Math.round(e.duration)]); }).observe({ entryTypes: ['longtask'] });
  let before = 0, ready = 0;
  const frame = t => {
    if (!ready && document.body?.dataset.ready === 'true') ready = performance.getEntriesByName('mantis-ready')[0]?.startTime ?? t;
    if (ready && before) gaps.push([Math.round(t), Math.round((t - before) * 10) / 10]);
    before = t;
    if ((ready && t > ready + 15000) || t > 180000)
      fetch('/report', { method: 'POST', body: JSON.stringify({ ready: Math.round(ready), log, long: long.filter(e => e[1] > 80),
        frames: gaps.length, slow: gaps.filter(g => g[1] > 34).sort((a, b) => b[1] - a[1]).slice(0, 8), pipes: window.mantisRenderer?.pipelines?.() }) });
    else requestAnimationFrame(frame);
  };
  requestAnimationFrame(frame);
}
</script>
""";

foreach (string site in args[2..])
{
    string root = Path.GetFullPath(site), profile = Directory.CreateTempSubdirectory("mantis-chrome-").FullName;
    var packed = new ConcurrentDictionary<string, byte[]>();
    var reports = new BlockingCollection<string>();
    var listener = new HttpListener();
    int port = 18000 + Random.Shared.Next(2000);
    listener.Prefixes.Add($"http://localhost:{port}/");
    listener.Start();
    _ = Task.Run(async () =>
    {
        while (listener.IsListening)
        {
            HttpListenerContext c;
            try { c = await listener.GetContextAsync(); } catch { return; }
            _ = Task.Run(() => Answer(c));
        }
    });
    try
    {
        for (int visit = 1; visit <= visits; visit++)
        {
            var start = new ProcessStartInfo(chrome);
            foreach (string a in new[] { $"--user-data-dir={profile}", "--no-first-run", "--no-default-browser-check", "--window-size=1280,760", $"--app=http://localhost:{port}/index.html" })
                start.ArgumentList.Add(a);
            using var browser = Process.Start(start)!;
            bool done = reports.TryTake(out string? report, TimeSpan.FromSeconds(200));
            Console.WriteLine($"{Path.GetFileName(root)} visit {visit}: {(done ? report : "no report")}");
            // Let the browser write its caches before it closes.
            Thread.Sleep(3000);
            if (!browser.HasExited && !browser.CloseMainWindow()) browser.Kill(true);
            if (!browser.WaitForExit(8000)) browser.Kill(true);
            Thread.Sleep(1500);
        }
    }
    finally
    {
        listener.Stop();
        try { Directory.Delete(profile, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    void Answer(HttpListenerContext c)
    {
        try
        {
            string path = Uri.UnescapeDataString(c.Request.Url!.AbsolutePath).TrimStart('/');
            if (path == "report") { using var reader = new StreamReader(c.Request.InputStream); reports.Add(reader.ReadToEnd()); c.Response.Close(); return; }
            string file = Path.GetFullPath(Path.Combine(root, path.Length == 0 ? "index.html" : path)), kind = Path.GetExtension(file);
            if (!file.StartsWith(root, StringComparison.Ordinal) || !File.Exists(file)) { c.Response.StatusCode = 404; c.Response.Close(); return; }
            var time = File.GetLastWriteTimeUtc(file);
            string tag = $"\"{new FileInfo(file).Length:x}-{time.Ticks:x}\"";
            c.Response.AddHeader("ETag", tag);
            c.Response.AddHeader("Cache-Control", file.Contains("_framework") || file.Contains("assets") ? "public, max-age=31536000, immutable" : "no-cache");
            c.Response.ContentType = kind switch { ".html" => "text/html", ".js" => "text/javascript", ".wasm" => "application/wasm", ".json" => "application/json", ".css" => "text/css", _ => "application/octet-stream" };
            if (c.Request.Headers["If-None-Match"] == tag) { c.Response.StatusCode = 304; c.Response.Close(); return; }
            bool zip = kind is ".js" or ".wasm" or ".json" or ".css" or ".html";
            byte[] body = packed.GetOrAdd(file, f =>
            {
                byte[] raw = File.ReadAllBytes(f);
                if (Path.GetFileName(f) == "index.html") raw = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(raw).Replace("<head>", "<head>" + Probe));
                if (!zip) return raw;
                using var to = new MemoryStream();
                using (var gzip = new GZipStream(to, CompressionLevel.Optimal)) gzip.Write(raw);
                return to.ToArray();
            });
            if (zip) c.Response.AddHeader("Content-Encoding", "gzip");
            c.Response.ContentLength64 = body.Length;
            for (int at = 0; at < body.Length; at += 32768)
            {
                int part = Math.Min(32768, body.Length - at);
                Pace(part);
                c.Response.OutputStream.Write(body, at, part);
            }
            c.Response.Close();
        }
        catch (Exception e) when (e is HttpListenerException or IOException or ObjectDisposedException or InvalidOperationException) { }
    }
}

// All requests share one line.
static void Pace(int bytes)
{
    double wait;
    lock (Line.Gate)
    {
        double now = Stopwatch.GetElapsedTime(0).TotalSeconds;
        Line.Free = Math.Max(Line.Free, now) + bytes / BytesPerSecond;
        wait = Line.Free - now;
    }
    if (wait > .004) Thread.Sleep((int)(wait * 1000));
}

static class Line { public static readonly object Gate = new(); public static double Free; }
