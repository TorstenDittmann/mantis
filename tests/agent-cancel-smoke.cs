// DEV-08. Cancel a real Linux build, then race two MCP clients on the same game.
// Usage: dotnet run tests/agent-cancel-smoke.cs   (Linux only)
// CI headless: Cancel a build and race two agents on one project
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

// Run by MSBuild in the temporary game's directory before every compile. A slow build records its own and its
// child's process IDs and waits to be cancelled. Other builds take an exclusive lock, so overlapping builds fail
// independently of their exit codes.
const string Probe = """
    if [ -e slow ]; then
      sleep 90 &
      child=$!
      printf '[%s, %s]' "$$" "$child" > starting.json
      mv starting.json started.json
      wait "$child"
      echo 'Slow build was never cancelled' >&2
      exit 1
    fi
    mkdir active || exit 1
    trap 'rmdir active' EXIT
    touch "$PROBE_AGENT.entered"
    sleep 2
    """;

return await Check.Run(async () =>
{
    Check.That(OperatingSystem.IsLinux(), "Run on Linux.");
    using var scratch = new RenderProbe.Scratch("Mantis cancel ");
    var folder = scratch.Path;
    File.Copy(Path.Combine(Repo.Root, "global.json"), Path.Combine(folder, "global.json"));
    var script = Path.Combine(folder, "build-probe.sh");
    File.WriteAllText(script, Probe + "\n");
    var project = Path.Combine(folder, "Duck Patrol");
    var created = Command.Run("dotnet", [Repo.Cli, "new", project], folder, timeout: TimeSpan.FromSeconds(60), unset: Unset);
    Check.That(created.Code == 0, created.Error);
    // Distinguish the seeds in every frame, even when the template's gameplay is identical.
    var source = Path.Combine(project, "Game.cs");
    var text = File.ReadAllText(source);
    Check.Equal(1, text.Split("return state;").Length - 1);
    File.WriteAllText(source, text.Replace("return state;", "state[\"probe\"] = new JsonObject { [\"seed\"] = Seed }; return state;"));
    await using (var first = await Agent.Start(project, "first", script))
    await using (var second = await Agent.Start(project, "second", script))
    {
        await Exercise(project, first, second);
        await first.Finish();
        await second.Finish();
    }
    Console.WriteLine("DEV-08 passed. Cancelled the build tree, preserved the baseline and verified both raced traces.");
});

static async Task Exercise(string project, Agent first, Agent second)
{
    var runs = Path.Combine(project, "artifacts", "agent", "runs");
    string[] Runs() => [.. Directory.EnumerateFileSystemEntries(runs).Order(StringComparer.Ordinal)];
    first.Run(2, 17);
    var initial = await Recorded(first, 2, 17, runs);
    var baseline = File.ReadAllBytes(initial);

    var csproj = Path.Combine(project, "Game.csproj");
    const string Target = """
        <Target Name="ProbeBuild" BeforeTargets="CoreCompile">
            <Exec WorkingDirectory="$(MSBuildProjectDirectory)" Command="sh &quot;$(PROBE_SCRIPT)&quot;" />
          </Target>
        </Project>
        """;
    File.WriteAllText(csproj, File.ReadAllText(csproj).Replace("</Project>", Target));
    var slow = Path.Combine(project, "slow");
    File.WriteAllText(slow, "");
    first.Run(3, 23);
    var marker = Path.Combine(project, "started.json");
    var deadline = Stopwatch.StartNew();
    while (!File.Exists(marker))
    {
        Check.That(deadline.Elapsed < TimeSpan.FromSeconds(120), "MSBuild probe did not start");
        if (first.HasLine)
            throw new CheckFailed($"Unexpected reply before cancellation: {await first.ReadLine(TimeSpan.Zero)}");
        await Task.Delay(50);
    }
    var pids = JsonNode.Parse(File.ReadAllText(marker))!.AsArray().Select(p => (int)p!).ToHashSet();
    Check.That(pids.Count == 2 && pids.IsSubsetOf(first.LiveChildren()), string.Join(",", pids));

    first.Send(null, "notifications/cancelled", new() { ["requestId"] = 3, ["reason"] = "Test build cancellation" });
    first.Send(4, "ping", []);
    Check.That(await first.Receive(4, TimeSpan.FromSeconds(20)) is JsonObject { Count: 0 }, "ping");
    deadline.Restart();
    while (first.LiveChildren() is { Count: > 0 } remaining)
    {
        Check.That(deadline.Elapsed < TimeSpan.FromSeconds(10), $"Build processes survived cancellation: {string.Join(",", remaining)}");
        await Task.Delay(50);
    }
    // The server removes the folder of the cancelled run a moment after its processes are gone.
    while (Runs().Length > 1 && deadline.Elapsed < TimeSpan.FromSeconds(10)) await Task.Delay(50);
    Check.That(Runs().SequenceEqual([initial]) && File.ReadAllBytes(initial).AsSpan().SequenceEqual(baseline), string.Join(",", Runs()));

    // Both requests are outstanding before either response is consumed.
    File.Delete(slow);
    first.Run(5, 31);
    second.Run(2, 47);
    var a = await Recorded(first, 5, 31, runs);
    var b = await Recorded(second, 2, 47, runs);
    Check.That(File.Exists(Path.Combine(project, "first.entered")) && File.Exists(Path.Combine(project, "second.entered")), "a build skipped the probe");
    Check.That(new[] { initial, a, b }.Distinct().Count() == 3
        && Runs().SequenceEqual(new[] { initial, a, b }.Order(StringComparer.Ordinal)), string.Join(",", Runs()));
    Check.That(File.ReadAllBytes(initial).AsSpan().SequenceEqual(baseline), "the baseline changed");
}

static async Task<string> Recorded(Agent agent, int number, int seed, string runs)
{
    var result = await agent.Receive(number, TimeSpan.FromSeconds(180));
    Check.That(!(bool)result["isError"]!, result);
    var summary = result["structuredContent"]!;
    Check.That((bool)summary["verified"]! && (bool)summary["completed"]! && (bool)summary["succeeded"]!, summary);
    Check.That((int)summary["seed"]! == seed && (int)summary["tick"]! == 210, summary);
    var path = Path.Combine(runs, (string)summary["runId"]! + ".json");
    var trace = JsonNode.Parse(File.ReadAllBytes(path))!.AsObject();
    var frames = trace["frames"]!.AsArray();
    trace.Remove("frames");
    Check.That(JsonNode.DeepEquals(trace, summary) && frames.Count == 211, summary);
    for (var tick = 0; tick < frames.Count; tick++)
        Check.That((int)frames[tick]!["tick"]! == tick && (int)frames[tick]!["state"]!["probe"]!["seed"]! == seed, frames[tick]);
    return path;
}

partial class Program
{
    static readonly string[] Unset = ["DISPLAY", "WAYLAND_DISPLAY", "MANTIS_ROOT"];
}

/// <summary>An MCP server in its own session, so its whole process group can be found and stopped.</summary>
sealed class Agent : IAsyncDisposable
{
    private readonly Process _server;
    private readonly Timer _watchdog;
    private Task<string?>? _pending;

    private Agent(Process server)
    {
        _server = server;
        _server.StandardInput.AutoFlush = true;
        _watchdog = new Timer(_ => StopGroup(), null, TimeSpan.FromSeconds(300), Timeout.InfiniteTimeSpan);
    }

    public static async Task<Agent> Start(string project, string name, string script)
    {
        // setsid replaces itself with the server, which leads a new process group with its own ID.
        var start = new ProcessStartInfo("setsid", ["dotnet", Repo.Cli, "mcp", "--project", project])
        {
            WorkingDirectory = Path.GetDirectoryName(project)!, RedirectStandardInput = true, RedirectStandardOutput = true,
        };
        foreach (var variable in new[] { "MSBuildExtensionsPath", "MSBuildSDKsPath", "MSBUILD_EXE_PATH", "MSBuildLoadMicrosoftTargetsReadOnly",
            "DISPLAY", "WAYLAND_DISPLAY", "MANTIS_ROOT" })
            start.Environment.Remove(variable);
        start.Environment["PROBE_AGENT"] = name;
        start.Environment["PROBE_SCRIPT"] = script;
        var agent = new Agent(Process.Start(start)!);
        agent.Send(1, "initialize", new()
        {
            ["protocolVersion"] = "2025-06-18", ["capabilities"] = new JsonObject(),
            ["clientInfo"] = new JsonObject { ["name"] = name, ["version"] = "1" },
        });
        await agent.Receive(1, TimeSpan.FromSeconds(180));
        agent.Send(null, "notifications/initialized", []);
        return agent;
    }

    public void Send(int? number, string method, JsonObject parameters)
    {
        var packet = new JsonObject { ["jsonrpc"] = "2.0", ["method"] = method, ["params"] = parameters };
        if (number is not null)
            packet["id"] = number;
        _server.StandardInput.WriteLine(packet.ToJsonString());
    }

    public void Run(int number, int seed) => Send(number, "tools/call", new()
    {
        ["name"] = "run", ["arguments"] = new JsonObject { ["seed"] = seed, ["verify"] = true, ["expectComplete"] = true },
    });

    public bool HasLine => _pending is { IsCompleted: true };

    public async Task<string?> ReadLine(TimeSpan timeout)
    {
        _pending ??= _server.StandardOutput.ReadLineAsync();
        if (await Task.WhenAny(_pending, Task.Delay(timeout)) != _pending)
            return null;
        var line = await _pending;
        _pending = null;
        return line;
    }

    public async Task<JsonNode> Receive(int number, TimeSpan timeout)
    {
        _pending ??= _server.StandardOutput.ReadLineAsync();
        if (await Task.WhenAny(_pending, Task.Delay(timeout)) != _pending)
            throw new CheckFailed($"No reply to request {number}");
        var line = await ReadLine(TimeSpan.Zero);
        Check.That(!string.IsNullOrEmpty(line), $"MCP closed during request {number}");
        var reply = JsonNode.Parse(line!)!;
        Check.That((string?)reply["jsonrpc"] == "2.0" && (int?)reply["id"] == number && reply["result"] is not null, reply);
        return reply["result"]!;
    }

    // Processes in the server's group other than the server. A killed process can remain a zombie until reaped.
    public HashSet<int> LiveChildren()
    {
        var children = new HashSet<int>();
        foreach (var entry in Directory.EnumerateDirectories("/proc"))
        {
            if (!int.TryParse(Path.GetFileName(entry), out var pid) || pid == _server.Id)
                continue;
            try
            {
                var stat = File.ReadAllText(Path.Combine(entry, "stat"));
                var fields = stat[(stat.LastIndexOf(')') + 1)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (int.Parse(fields[2]) == _server.Id && fields[0] is not ("Z" or "X"))
                    children.Add(pid);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
            }
        }
        return children;
    }

    public async Task Finish()
    {
        _server.StandardInput.Close();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        await _server.WaitForExitAsync(timeout.Token);
        Check.Equal(0, _server.ExitCode);
        var late = _pending is null ? await _server.StandardOutput.ReadToEndAsync() : await _pending + await _server.StandardOutput.ReadToEndAsync();
        Check.That(string.IsNullOrEmpty(late), $"Unexpected late MCP response: {late}");
    }

    private void StopGroup()
    {
        try
        {
            // A group that already exited is fine, so its error is discarded.
            using var kill = Process.Start(new ProcessStartInfo("kill", ["-KILL", "--", $"-{_server.Id}"]) { RedirectStandardError = true })!;
            kill.StandardError.ReadToEnd();
            kill.WaitForExit();
        }
        catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
        }
    }

    public ValueTask DisposeAsync()
    {
        _watchdog.Dispose();
        StopGroup();
        _server.Dispose();
        return ValueTask.CompletedTask;
    }
}
