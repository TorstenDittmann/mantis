// Play a game in a browser, send the run to a server and let the exported checker play it again there. Then hand in a
// higher score, a tick that never ends, endless recursion, a zip bomb and an endless upload.
// Usage: dotnet run tests/high-scores-smoke.cs
// CI web: Check scores from a browser with an exported checker, and refuse forged and hostile runs
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using Mantis.TestSupport;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-scores-");
    string At(string name) => Path.Combine(scratch.Path, name);

    // The server of a game in any language: give the body to the checker and keep the score that it prints.
    var verdicts = new List<(JsonNode Verdict, byte[] Run)>();
    var arrived = new TaskCompletionSource();
    var builder = WebApplication.CreateSlimBuilder();
    builder.Logging.ClearProviders();
    builder.WebHost.UseUrls("http://127.0.0.1:0");
    await using var server = builder.Build();
    server.MapPost("/scores", async context =>
    {
        using var body = new MemoryStream();
        await context.Request.Body.CopyToAsync(body);
        context.Response.Headers.AccessControlAllowOrigin = "*";
        try { verdicts.Add((Run(body.ToArray()).Verdict!, body.ToArray())); arrived.TrySetResult(); }
        catch (Exception e) { arrived.TrySetException(e); }
    });
    await server.StartAsync();

    var game = new GameProject(At("Push"));
    Directory.CreateDirectory(Path.Combine(game.Folder, "Assets"));
    File.WriteAllText(Path.Combine(game.Folder, "Assets", "manifest.json"), "{}");
    File.Copy(Path.Combine(Repo.Root, "templates", "game", "Game.csproj"), Path.Combine(game.Folder, "Game.csproj"));
    File.WriteAllText(Path.Combine(game.Folder, "Game.cs"), File.ReadAllText(Path.Combine(Repo.Tests, "high-scores-fixture.cs"))
        .Replace("__SERVER__", server.Urls.First() + "/scores"));

    // The command and the exported program agree about the game's own replay.
    var own = game.Json("score", "--save", At("own.json"));
    Check.That((bool)own["accepted"]! && (long)own["score"]! > 1000, own);
    var export = game.Json("export", "checker", "--out", At("checker"));
    Console.WriteLine($"Checker: {(long)export["bytes"]! / 1_000_000} MB in {export["files"]} files");
    byte[] saved = File.ReadAllBytes(At("own.json"));
    var clock = Stopwatch.StartNew();
    var (code, verdict) = Run(saved);
    Console.WriteLine($"One check: {clock.ElapsedMilliseconds} ms");
    Check.That(code == 0 && JsonNode.DeepEquals(own, verdict), (own, verdict));
    Check.Equal(0, game.Run("score", At("own.json"), "--no-build").Code);

    byte[] With(string key, JsonNode value)
    {
        var run = JsonNode.Parse(saved)!;
        run[key] = value;
        return Encoding.UTF8.GetBytes(run.ToJsonString());
    }
    JsonArray Press(string button) => new(new JsonObject { ["tick"] = 5, ["ticks"] = 1, ["input"] = new JsonObject { ["pressed"] = new JsonArray(button) } });
    void Refused(string problem, byte[] run, params string[] options)
    {
        clock.Restart();
        var (code, verdict) = Run(run, options);
        Check.That(code == 1 && (string?)verdict!["problem"] == problem && !(bool)verdict["accepted"]!, (problem, code, verdict));
        Console.WriteLine($"{problem}: {clock.ElapsedMilliseconds} ms, {verdict!["message"]}");
    }
    Refused("wrongScore", With("score", 99_999_999));
    Refused("wrongSeed", saved, "--seed", "7");
    Refused("invalid", "GET / HTTP/1.1"u8.ToArray());
    Refused("invalid", []);
    Refused("tooSlow", With("inputs", Press("reload")), "--seconds", "2");
    Check.That(clock.Elapsed < TimeSpan.FromSeconds(10), $"An endless tick took {clock.Elapsed}");
    using var bomb = new MemoryStream();
    using (var gzip = new GZipStream(bomb, CompressionLevel.SmallestSize, true))
        for (int i = 0; i < 256; i++) gzip.Write(new byte[1 << 20]);
    Refused("tooLarge", bomb.ToArray());
    // Endless recursion ends the process, which is no answer and no acceptance.
    var (crash, nothing) = Run(With("inputs", Press("vault")));
    Check.That(crash is not (0 or 1) && nothing == null, (crash, nothing));
    // A sender who never stops.
    using (var process = Start("--seconds", "2"))
    {
        clock.Restart();
        process.StandardInput.BaseStream.Write("{"u8);
        process.StandardInput.BaseStream.Flush();
        Check.That(process.WaitForExit(20_000) && process.ExitCode == 1, "The checker waits for a sender who stopped");
        Check.Equal("tooSlow", (string?)JsonNode.Parse(process.StandardOutput.ReadToEnd())!["problem"]);
    }

    // A player in a browser. WebAssembly has to come to the same score as the server's processor.
    game.Json("export", "web", "--player", "--no-aot", "--out", At("site"));
    await using var site = await StaticSite.Start(At("site"));
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 480, Height = 270 } });
    page.SetDefaultTimeout(90_000);
    var errors = Browser.Errors(page);
    await page.GotoAsync(site.Url);
    await page.WaitForSelectorAsync("body[data-ready], #notice.error");
    Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
    await page.Locator("canvas").ClickAsync();
    for (int i = 0; !arrived.Task.IsCompleted && i < 300; i++)
    {
        string key = i % 3 == 0 ? "KeyD" : "KeyW";
        await page.Keyboard.DownAsync(key);
        await page.Mouse.MoveAsync(200 + i % 50 * 3, 130);
        await page.WaitForTimeoutAsync(150);
        await page.Keyboard.UpAsync(key);
    }
    await arrived.Task.WaitAsync(TimeSpan.FromSeconds(30));
    Check.That(errors.Count == 0, string.Join("\n", errors));
    var (sent, bytes) = verdicts[0];
    Check.That((bool)sent["accepted"]! && (int)sent["ticks"]! == 360 && (long)sent["score"]! > 0, sent);
    using var opened = new GZipStream(new MemoryStream(bytes), CompressionMode.Decompress);
    var played = JsonNode.Parse(opened)!["inputs"]!.AsArray();
    Check.That(played.Count > 3, $"The player did only {played.Count} things");
    Console.WriteLine($"Browser: {sent["score"]} points from {played.Count} inputs in {bytes.Length} bytes, accepted");

    Process Start(params string[] options)
    {
        var info = new ProcessStartInfo(At("checker/checker"), options) { RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true };
        // A stack overflow writes no dump of its memory.
        info.Environment["DOTNET_DbgEnableMiniDump"] = "0";
        var process = Process.Start(info)!;
        process.ErrorDataReceived += (_, _) => { };
        process.BeginErrorReadLine();
        return process;
    }

    (int Code, JsonNode? Verdict) Run(byte[] run, params string[] options)
    {
        using var process = Start(options);
        try
        {
            process.StandardInput.BaseStream.Write(run);
            process.StandardInput.Close();
        }
        catch (IOException) { } // It has heard enough.
        string answer = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, answer.Length == 0 ? null : JsonNode.Parse(answer));
    }
});
