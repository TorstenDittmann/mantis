// Run a localhost-only two-player game, replace one process and replay its accepted inputs.
// Usage: dotnet run tests/relay-smoke.cs
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Buffers.Binary;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

var project = Path.Combine(Repo.Root, "samples", "Relay");
var relay = Path.Combine(project, "bin", "Release", Repo.TargetFramework, "Relay.dll");

return await Check.Run(async () =>
{
    var build = Command.Run("dotnet", ["build", project, "-c", "Release", "-m:1", "--nologo"], timeout: TimeSpan.FromSeconds(300));
    Check.That(build.Code == 0, build.Output + build.Error);
    using var scratch = new RenderProbe.Scratch("Mantis Relay ");
    var log = Path.Combine(scratch.Path, "accepted.jsonl");
    var processes = new List<Process>();
    try
    {
        Process Start(params object[] args)
        {
            var start = new ProcessStartInfo("dotnet", [relay, .. args.Select(a => a.ToString()!)])
            {
                WorkingDirectory = Repo.Root,
                RedirectStandardOutput = true,
            };
            foreach (var name in new[] { "MSBuildExtensionsPath", "MSBuildSDKsPath", "MSBUILD_EXE_PATH", "MSBuildLoadMicrosoftTargetsReadOnly" })
                start.Environment.Remove(name);
            var process = Process.Start(start)!;
            processes.Add(process);
            return process;
        }
        async Task<JsonNode> Read(Process process)
        {
            var line = await process.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(60));
            Check.That(line is not null, $"Relay pid {process.Id} closed stdout unexpectedly");
            return JsonNode.Parse(line!)!;
        }
        async Task<JsonNode> Finish(Process process)
        {
            var result = await Read(process);
            using var wait = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            await process.WaitForExitAsync(wait.Token);
            Check.That(process.ExitCode == 0, result.ToJsonString());
            return result;
        }

        var host = Start("authority", log);
        var ready = await Read(host);
        Check.Equal(host.Id, (int)ready["pid"]!);
        var port = (int)ready["port"]!;
        var west = Start("client", port, 0);
        var first = Start("client", port, 1);
        var old = await Finish(first); // It must have really exited before another client may take the slot.
        Check.That((int)old["pid"]! == first.Id && (int)old["joined"]! == 0 && (int)old["tick"]! == 48, old.ToJsonString());
        var inFlight = (string)old["inFlight"]!;
        var delayed = Convert.FromBase64String(inFlight);
        Check.That(delayed.Length == 72 && BinaryPrimitives.ReadInt32LittleEndian(delayed.AsSpan(12)) == 61);
        Check.That(delayed.AsSpan(16, 16).SequenceEqual(Guid.Parse((string)old["connection"]!).ToByteArray(bigEndian: true)));
        var replacement = Start("client", port, 1, inFlight);
        JsonNode left = await Finish(west), right = await Finish(replacement), server = await Finish(host);
        Check.That((int)left["pid"]! == west.Id && (int)right["pid"]! == replacement.Id);
        Check.That((int)left["joined"]! == 0 && (int)right["joined"]! == 60);
        Check.That((string?)right["connection"] != (string?)old["connection"]);
        foreach (var client in new[] { old, left, right })
            Check.That((int)client["corrections"]! > 0, client.ToJsonString());
        Check.That((int)server["idleTicks"]! == 12 && (string?)server["stale"] == "WrongPeer", server.ToJsonString());
        var replay = await Finish(Start("replay", log));
        var digest = Reference(log);
        foreach (var result in new[] { left, right, server, replay })
            Check.That((int)result["tick"]! == 180 && (string?)result["hash"] == digest, result.ToJsonString());

        // Replay must consume the log itself, even if the scripted client would send a different command.
        var rows = File.ReadAllText(log).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var firstTick = JsonNode.Parse(rows[1])!;
        firstTick["west"] = new JsonObject { ["pressed"] = new JsonArray("use") };
        rows[1] = firstTick.ToJsonString();
        var changed = Path.Combine(scratch.Path, "changed.jsonl");
        File.WriteAllText(changed, string.Join('\n', rows) + "\n");
        Check.That((string?)(await Finish(Start("replay", changed)))["hash"] != digest);
        Console.WriteLine($"Relay passed. 180 ticks, 12 disconnected, stale packet rejected. SHA-256 {digest}");
    }
    finally
    {
        foreach (var process in processes)
        {
            if (!process.HasExited)
                process.Kill();
            process.WaitForExit(10_000);
            process.Dispose();
        }
    }
});

// Independently check every accepted input and calculate the final state from integer rules.
static string Reference(string path)
{
    var lines = File.ReadAllText(path).Split('\n', StringSplitOptions.RemoveEmptyEntries);
    Check.Json("""{"format": "relay/1"}""", JsonNode.Parse(lines[0]));
    Check.Equal(180, lines.Length - 1);
    int position = 0, speed = 0, tick = 0;
    var work = new int[2];
    string[] names = ["west", "east"];
    for (tick = 1; tick <= 180; tick++)
    {
        var row = JsonNode.Parse(lines[tick])!;
        Check.Equal(tick, (int)row["tick"]!);
        var force = new int[2];
        for (var slot = 0; slot < 2; slot++)
        {
            var value = (tick / 5 + slot) % 3;
            var pulse = tick % (7 + slot) == 0;
            if (slot == 1 && tick > 48 && tick <= 60)
                (value, pulse) = (0, false);
            var expected = new JsonObject();
            if (value != 0)
                expected["moveY"] = value / 2.0;
            if (pulse)
                expected["pressed"] = new JsonArray("use");
            Check.That(JsonNode.DeepEquals(expected, row[names[slot]]), (tick, names[slot], row[names[slot]]?.ToJsonString(), expected.ToJsonString()));
            force[slot] = value + 5 * (pulse ? 1 : 0);
            work[slot] += force[slot];
        }
        speed = Math.Clamp(speed + force[1] - force[0], -9, 9);
        if (tick % 4 == 0)
            speed -= Math.Sign(speed);
        position = Math.Clamp(position + speed, -64, 64);
        if (Math.Abs(position) == 64)
            speed = 0;
    }
    tick--;
    var bytes = new byte[20];
    int[] state = [tick, position, speed, work[0], work[1]];
    for (var i = 0; i < 5; i++)
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(i * 4), state[i]);
    return Convert.ToHexStringLower(SHA256.HashData(bytes));
}
