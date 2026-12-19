// Deploy the test authority and its players on a fresh Docker-internal bridge.
// Usage: dotnet run tests/private-relay-smoke.cs
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const string Image = "mcr.microsoft.com/dotnet/runtime@sha256:2fc7f5d84632998be6127d62c7dc5ce1957153f2a2ef2ad005bee59143c5d41a";
var project = Path.Combine(Repo.Root, "samples", "PrivateRelay");
var app = Path.Combine(project, "bin", "Release", Repo.TargetFramework);

return await Check.Run(async () =>
{
    var build = Command.Run("dotnet", ["build", project, "-c", "Release", "-m:1", "--nologo", "-v:q"], timeout: TimeSpan.FromSeconds(300));
    Check.That(build.Code == 0, build.Output + build.Error);
    if (Command.Run("docker", ["image", "inspect", Image], timeout: TimeSpan.FromSeconds(20)).Code != 0)
        Docker("pull", Image);
    var network = "mantis-relay-" + Guid.NewGuid().ToString("N")[..12];
    // Issue only the short-lived test leaves. The CA signing key dies with this process.
    var issued = Command.Run("dotnet", [Path.Combine(app, "PrivateRelay.dll"), "issue"], timeout: TimeSpan.FromSeconds(30));
    Check.That(issued.Code == 0, issued.Error);
    var identities = JsonNode.Parse(issued.Output)!;
    var networkId = Docker("network", "create", "--driver", "bridge", "--internal", network);
    JsonObject report;
    try
    {
        Check.Equal("true", Docker("network", "inspect", "-f", "{{.Internal}}", networkId));
        report = await Exercise(network, identities);
    }
    finally
    {
        Docker("network", "rm", networkId);
    }
    Console.WriteLine(report.ToJsonString());
});

static string Docker(params object[] args)
{
    var result = Command.Run("docker", args, timeout: TimeSpan.FromSeconds(90));
    if (result.Code != 0)
        throw new InvalidOperationException($"docker {string.Join(' ', args)} exited {result.Code}: {result.Error}");
    return result.Output.Trim();
}

async Task<JsonObject> Exercise(string network, JsonNode identities)
{
    var nodes = new List<Node>();
    try
    {
        async Task<Node> Launch(string role)
        {
            var node = new Node(network, role, app, Image);
            nodes.Add(node);
            await node.Start(identities[role]!);
            return node;
        }
        async Task<JsonNode> Idle(Node host)
        {
            var deadline = Stopwatch.StartNew();
            while (true)
            {
                var state = await host.Call("stats");
                if ((int)state["stats"]!["Connected"]! == 0)
                    return state;
                if (deadline.Elapsed >= TimeSpan.FromSeconds(15))
                    throw new TimeoutException("The previous slot was not released.");
                await Task.Delay(20);
            }
        }
        static int Int(JsonNode? node) => (int)node!;
        static bool Snapshot(JsonNode reply, int tick, int score) =>
            JsonNode.DeepEquals(reply, new JsonObject { ["status"] = "snapshot", ["tick"] = tick, ["score"] = score });

        var host = await Launch("serverA");
        var player = await Launch("playerA");
        // A successful admission prevents a broken route from passing the negative checks.
        var welcome = await player.Call("open", "open");
        Check.That(Int(welcome["score"]) == 0 && Int(welcome["tick"]) == 0, welcome);
        await player.Call("open", "denied");
        await player.Call("close", "closed");
        await Idle(host);

        foreach (var role in new[] { "outsider", "expired", "playerB" })
        {
            var peer = await Launch(role);
            await peer.Call("open", "denied");
            await peer.Stop();
        }
        foreach (var attempt in new[] { "anonymous", "build", "version" })
            await player.Call(attempt, "denied");
        await player.Call("bad-input", "rejected");
        var denied = await Idle(host);
        var stats = denied["stats"]!;
        Check.That(Int(stats["Unauthorized"]) == 1 && Int(stats["BusySlot"]) == 1, stats);
        Check.That(Int(stats["AuthenticationFailed"]) >= 3 && Int(stats["ProtocolRejected"]) >= 3, stats);
        Check.That(Int(stats["Inputs"]!["Invalid"]) == 1, stats);
        Check.That(Int(denied["score"]) == 0 && Int(denied["tick"]) == 0 && Int(stats["Inputs"]!["Accepted"]) == 0
            && Int(stats["Inputs"]!["Queued"]) == 0, denied);
        Check.Equal(0, Int((await host.Call("step"))["score"]));

        // Fill the exact two-tick window. A duplicate and a future input must not displace either.
        var active = await player.Call("open", "open");
        Check.That((string?)active["connection"] != (string?)welcome["connection"]);
        foreach (var (command, receipt) in new[] { (2, "Accepted"), (2, "Duplicate"), (3, "Accepted"), (4, "TooEarly") })
            await player.Call($"queue {command}", receipt);
        var inputs = (await host.Call("stats"))["stats"]!["Inputs"]!;
        Check.That(new[] { "Queued", "PeakQueued", "Capacity", "Accepted" }.All(k => Int(inputs[k]) == 2), inputs);
        Check.Equal(1, Int((await host.Call("step"))["score"]));
        Check.Equal(2, Int((await host.Call("step"))["score"]));
        var polled = await player.Call("poll", "snapshot");
        Check.That(Snapshot(polled, 3, 2), polled);
        await player.Call("rate", "closed");
        var limited = await Idle(host);
        Check.That(Int(limited["stats"]!["RequestLimited"]) == 1 && Int(limited["score"]) == 2, limited);

        // Slot rate budgets survive reconnects. Allow a complete refill before resuming.
        await Task.Delay(1100);
        var resumed = await player.Call("open", "open");
        Check.That((string?)resumed["connection"] != (string?)active["connection"] && Int(resumed["score"]) == 2, resumed);
        await player.Call("queue 4", "Accepted");
        await player.Call("close", "closed");
        var discarded = await Idle(host);
        Check.That(Int(discarded["stats"]!["Inputs"]!["DiscardedOnLeave"]) == 1, discarded);
        Check.Equal(2, Int((await host.Call("step"))["score"]));
        await player.Call("open", "open");
        await host.Stop();
        await player.Call("poll", "closed");
        await player.Stop();

        // Replace both identities under the same CA with identical DNS and client names.
        // The old, still-valid client leaf must lose its slot even after a successful TLS handshake.
        var replacement = await Launch("serverB");
        Check.That(new[] { "certificate", "grant" }.All(k => (string?)host.Ready[k] != (string?)replacement.Ready[k]));
        var old = await Launch("playerA");
        await old.Call("open", "denied");
        var revoked = await Idle(replacement);
        Check.That(Int(revoked["stats"]!["Unauthorized"]) == 1, revoked);
        Check.That(Int(revoked["score"]) == 0 && Int(revoked["tick"]) == 0 && Int(revoked["stats"]!["Inputs"]!["Accepted"]) == 0, revoked);
        var fresh = await Launch("playerB");
        await fresh.Call("open", "open");
        await fresh.Call("queue 1", "Accepted");
        Check.Equal(1, Int((await replacement.Call("step"))["score"]));
        var snapshot = await fresh.Call("poll", "snapshot");
        Check.That(Snapshot(snapshot, 1, 1), snapshot);
        return new JsonObject
        {
            ["runtime"] = host.Ready["runtime"]!.DeepClone(), ["image"] = Image, ["denied"] = denied.DeepClone(),
            ["fullWindow"] = inputs.DeepClone(), ["rateLimited"] = limited.DeepClone(), ["disconnected"] = discarded.DeepClone(),
            ["revoked"] = revoked.DeepClone(), ["replacement"] = (await replacement.Call("stats")).DeepClone(),
        };
    }
    finally
    {
        // Stop in reverse order, like an exit stack, and report the first failure after every container is gone.
        Exception? failure = null;
        for (var i = nodes.Count - 1; i >= 0; i--)
        {
            try
            {
                await nodes[i].Stop();
            }
            catch (Exception e)
            {
                failure ??= e;
            }
        }
        if (failure is not null)
            throw failure;
    }
}

/// <summary>One container. Commands and test assertions stay off the transport socket.</summary>
sealed class Node(string network, string role, string app, string image)
{
    private readonly string _name = $"{network}-{role.ToLowerInvariant()}";
    private Process? _process;
    private bool _stopped;

    public JsonNode Ready { get; private set; } = null!;

    public async Task Start(JsonNode identity)
    {
        var authority = role.StartsWith("server", StringComparison.Ordinal);
        var id = Command.Run("id", ["-u"], timeout: TimeSpan.FromSeconds(10)).Output.Trim();
        var gid = Command.Run("id", ["-g"], timeout: TimeSpan.FromSeconds(10)).Output.Trim();
        List<string> args = ["run", "--rm", "--interactive", "--name", _name, "--network", network];
        if (authority)
            args.AddRange(["--network-alias", "relay"]);
        args.AddRange([
            "--user", id == "0" ? "1654:1654" : $"{id}:{gid}",
            "--read-only", "--cap-drop=ALL", "--security-opt", "no-new-privileges",
            "--tmpfs", "/tmp:rw,noexec,nosuid,size=16m",
            "--env", "HOME=/tmp", "--env", "MANTIS_PRIVATE_TEST=1",
            "--env", "DOTNET_PROCESSOR_COUNT=2", "--env", "DOTNET_EnableDiagnostics=0",
            "--mount", $"type=bind,source={app},target=/app,readonly",
            image, "dotnet", "/app/PrivateRelay.dll", authority ? "authority" : "player",
        ]);
        _process = Process.Start(new ProcessStartInfo("docker", args)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
        })!;
        _process.StandardInput.AutoFlush = true;
        // No keys in argv, logs, mounts, environment variables or the Docker image.
        await _process.StandardInput.WriteLineAsync(identity.ToJsonString());
        Ready = await Read();
        Check.Equal("ready", (string?)Ready["status"]);
    }

    private async Task<JsonNode> Read()
    {
        string? line;
        try
        {
            line = await _process!.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(60));
        }
        catch (TimeoutException)
        {
            throw new TimeoutException($"Control deadline exceeded in {_name}");
        }
        if (line is null)
            throw new InvalidOperationException($"Unexpected EOF from {_name}");
        return JsonNode.Parse(line)!;
    }

    public async Task<JsonNode> Call(string command, string? expected = null)
    {
        await _process!.StandardInput.WriteLineAsync(command);
        var result = await Read();
        if (expected is not null)
            Check.That((string?)result["status"] == expected, (command, expected, result.ToJsonString()));
        return result;
    }

    public async Task Stop()
    {
        if (_stopped || _process is null)
            return;
        _stopped = true;
        var process = _process;
        try
        {
            if (!process.HasExited)
                await process.StandardInput.WriteLineAsync("quit");
            using var wait = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            await process.WaitForExitAsync(wait.Token);
            if (process.ExitCode != 0)
                throw new InvalidOperationException($"{_name} exited {process.ExitCode}");
        }
        finally
        {
            if (!process.HasExited)
            {
                Command.Run("docker", ["container", "stop", "--time", "3", _name], timeout: TimeSpan.FromSeconds(90));
                process.WaitForExit(15_000);
            }
            process.Dispose();
        }
    }
}
