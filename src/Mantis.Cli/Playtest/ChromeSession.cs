using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json.Nodes;

namespace Mantis.Cli;

/// <summary>One tab of a headless Chromium browser with a profile of its own, driven over the DevTools protocol.</summary>
internal sealed class ChromeSession : IAsyncDisposable
{
    private readonly Process _process;
    private readonly string _profile;
    private readonly ClientWebSocket _socket = new();
    private readonly ConcurrentDictionary<int, TaskCompletionSource<JsonObject>> _waiting = [];
    private readonly List<string> _errors = [];
    private readonly SemaphoreSlim _sending = new(1);
    private string? _tab;
    private int _ids;

    private ChromeSession(Process process, string profile) => (_process, _profile) = (process, profile);

    /// <summary>Uncaught exceptions, console errors and failed downloads since <see cref="Forget"/>.</summary>
    public IReadOnlyList<string> Errors { get { lock (_errors) return [.. _errors]; } }

    public void Forget() { lock (_errors) _errors.Clear(); }

    /// <summary>The browser to use: MANTIS_BROWSER, CHROMIUM_PATH or an installed Chrome, Edge or Chromium.</summary>
    public static string? Find()
    {
        foreach (string name in (string[])["MANTIS_BROWSER", "CHROMIUM_PATH"])
            if (Environment.GetEnvironmentVariable(name) is { Length: > 0 } chosen) return File.Exists(chosen) ? chosen : null;
        IEnumerable<string> places;
        if (OperatingSystem.IsMacOS())
            places = from folder in (string[])["/Applications", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Applications")]
                     from app in (string[])["Google Chrome", "Microsoft Edge", "Chromium", "Brave Browser"]
                     select $"{folder}/{app}.app/Contents/MacOS/{app}";
        else if (OperatingSystem.IsWindows())
            places = from folder in (string[])["ProgramFiles", "ProgramFiles(x86)", "LocalAppData"]
                     from app in (string[])[@"Google\Chrome\Application\chrome.exe", @"Microsoft\Edge\Application\msedge.exe", @"Chromium\Application\chrome.exe"]
                     where Environment.GetEnvironmentVariable(folder) is { Length: > 0 }
                     select Path.Combine(Environment.GetEnvironmentVariable(folder)!, app);
        else
            places = from folder in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(':', StringSplitOptions.RemoveEmptyEntries)
                     from app in (string[])["google-chrome", "google-chrome-stable", "chromium", "chromium-browser", "microsoft-edge"]
                     select Path.Combine(folder, app);
        return places.FirstOrDefault(File.Exists);
    }

    public static async Task<ChromeSession> Start(string program, bool software, CancellationToken token)
    {
        string profile = Directory.CreateTempSubdirectory("mantis-browser-").FullName;
        var start = new ProcessStartInfo(program) { RedirectStandardError = true, RedirectStandardOutput = true, UseShellExecute = false };
        string[] switches =
        [
            "--headless=new", "--remote-debugging-port=0", $"--user-data-dir={profile}", "--no-first-run", "--no-default-browser-check", "--disable-extensions",
            "--mute-audio", "--autoplay-policy=no-user-gesture-required", "--window-size=1280,720", "--enable-unsafe-webgpu",
            // Headless Chromium on Linux loses the device without its Vulkan compositor.
            .. OperatingSystem.IsLinux() ? (string[])["--enable-features=Vulkan", "--use-angle=vulkan"] : [],
            .. software ? (string[])["--enable-unsafe-swiftshader", "--use-webgpu-adapter=swiftshader"] : [],
            // The sandbox refuses to start as root, which is usual in containers.
            .. OperatingSystem.IsLinux() && Environment.UserName == "root" ? (string[])["--no-sandbox"] : [], "about:blank"
        ];
        foreach (string item in switches) start.ArgumentList.Add(item);
        Process process;
        try { process = Process.Start(start)!; }
        catch (System.ComponentModel.Win32Exception e) { throw new IOException(e.Message, e); }
        var session = new ChromeSession(process, profile);
        try
        {
            var address = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            process.OutputDataReceived += (_, _) => { };
            process.ErrorDataReceived += (_, line) =>
            {
                const string Mark = "DevTools listening on ";
                if (line.Data == null) address.TrySetException(new IOException("The browser closed at once."));
                else if (line.Data.StartsWith(Mark, StringComparison.Ordinal)) address.TrySetResult(line.Data[Mark.Length..].Trim());
            };
            process.BeginErrorReadLine();
            process.BeginOutputReadLine();
            await session._socket.ConnectAsync(new Uri(await address.Task.WaitAsync(TimeSpan.FromSeconds(30), token)), token);
            _ = session.Listen();
            var target = await session.Send("Target.createTarget", new() { ["url"] = "about:blank" }, token);
            var tab = await session.Send("Target.attachToTarget", new() { ["targetId"] = (string)target["targetId"]!, ["flatten"] = true }, token);
            session._tab = (string)tab["sessionId"]!;
            foreach (string domain in (string[])["Page", "Runtime", "Log"]) await session.Send(domain + ".enable", [], token);
            return session;
        }
        catch
        {
            await session.DisposeAsync();
            throw;
        }
    }

    public async Task Navigate(string url, CancellationToken token)
    {
        await Send("Page.navigate", new() { ["url"] = url }, token);
        // The new document answers once it exists.
        for (int i = 0; i < 100; i++)
        {
            if ((string?)await Evaluate("location.href", token) == url) return;
            await Task.Delay(50, token);
        }
        throw new IOException($"The browser did not open {url}.");
    }

    /// <summary>Run an expression in the page and return its value. A promise is awaited. Null when the page is changing.</summary>
    public async Task<JsonNode?> Evaluate(string expression, CancellationToken token)
    {
        try
        {
            var reply = await Send("Runtime.evaluate", new() { ["expression"] = expression, ["returnByValue"] = true, ["awaitPromise"] = true }, token);
            return reply["result"]?["value"]?.DeepClone();
        }
        catch (InvalidDataException) { return null; }
    }

    private async Task<JsonObject> Send(string method, JsonObject parameters, CancellationToken token)
    {
        int id = Interlocked.Increment(ref _ids);
        var answer = new TaskCompletionSource<JsonObject>(TaskCreationOptions.RunContinuationsAsynchronously);
        _waiting[id] = answer;
        var packet = new JsonObject { ["id"] = id, ["method"] = method, ["params"] = parameters };
        if (_tab != null) packet["sessionId"] = _tab;
        await _sending.WaitAsync(token);
        try { await _socket.SendAsync(Encoding.UTF8.GetBytes(packet.ToJsonString()), WebSocketMessageType.Text, true, token); }
        finally { _sending.Release(); }
        // A page that compiles its shaders can keep its thread busy for a long time.
        var reply = await answer.Task.WaitAsync(TimeSpan.FromSeconds(180), token);
        return reply["result"] as JsonObject ?? throw new InvalidDataException((string?)reply["error"]?["message"] ?? $"{method} failed.");
    }

    private async Task Listen()
    {
        var buffer = new byte[1 << 16];
        using var message = new MemoryStream();
        try
        {
            while (true)
            {
                message.SetLength(0);
                ValueWebSocketReceiveResult part;
                do
                {
                    part = await _socket.ReceiveAsync(buffer.AsMemory(), CancellationToken.None);
                    if (part.MessageType == WebSocketMessageType.Close) throw new IOException("The browser closed.");
                    message.Write(buffer, 0, part.Count);
                } while (!part.EndOfMessage);
                var packet = JsonNode.Parse(message.ToArray())!.AsObject();
                if ((int?)packet["id"] is { } id) { if (_waiting.TryRemove(id, out var answer)) answer.TrySetResult(packet); }
                else if (Problem((string?)packet["method"], packet["params"]) is { } problem) lock (_errors) _errors.Add(problem);
            }
        }
        catch (Exception e) when (e is WebSocketException or IOException or ObjectDisposedException or OperationCanceledException)
        {
            foreach (var answer in _waiting.Values) answer.TrySetException(new IOException("The browser closed.", e));
        }
    }

    private static string? Problem(string? method, JsonNode? data) => method switch
    {
        "Runtime.exceptionThrown" => (string?)data?["exceptionDetails"]?["exception"]?["description"] ?? (string?)data?["exceptionDetails"]?["text"],
        "Runtime.consoleAPICalled" when (string?)data?["type"] is "error" or "assert" =>
            string.Join(' ', data!["args"]!.AsArray().Select(a => (string?)a?["description"] ?? a?["value"]?.ToString())),
        "Log.entryAdded" when (string?)data?["entry"]?["level"] == "error" => $"{(string?)data["entry"]!["text"]} {(string?)data["entry"]!["url"]}".Trim(),
        _ => null
    };

    public async ValueTask DisposeAsync()
    {
        _socket.Dispose();
        try { _process.Kill(entireProcessTree: true); }
        catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception) { }
        await _process.WaitForExitAsync();
        _process.Dispose();
        try { Directory.Delete(_profile, recursive: true); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
