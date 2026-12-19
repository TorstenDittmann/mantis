// Exercise TLS 1.3 with temporary test certificates and loopback-only peers.
// Usage: dotnet run tests/secure-relay-smoke.cs
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

var project = Path.Combine(Repo.Root, "samples", "SecureRelay");

return await Check.Run(() =>
{
    var build = Command.Run("dotnet", ["build", project, "-c", "Release", "-m:1", "--nologo"], timeout: TimeSpan.FromSeconds(300));
    Check.That(build.Code == 0, build.Output + build.Error);
    var relay = Path.Combine(project, "bin", "Release", Repo.TargetFramework, "SecureRelay.dll");
    var run = Command.Run("dotnet", [relay], timeout: TimeSpan.FromSeconds(150));
    Check.That(run.Code == 0, run.Output + run.Error);
    var result = JsonNode.Parse(run.Output)!;
    var text = result.ToJsonString();
    var rejected = result["rejected"]!.AsArray().Select(n => (string)n!).ToHashSet();
    Check.That(rejected.SetEquals(["anonymous", "foreign-ca", "not-granted", "occupied-slot", "server-name",
        "alpn", "version", "build", "snapshot-budget", "session-limit"]), text);
    var denied = result["denied"]!["Inputs"]!;
    int D(string name) => (int)denied[name]!;
    Check.That(D("Accepted") == 0 && D("Queued") == 0, text);
    Check.That(D("TooEarly") == 1 && D("Invalid") == 1 && D("WrongPeer") == 1, text);
    var inputs = result["final"]!["Inputs"]!;
    int I(string name) => (int)inputs[name]!;
    Check.That(I("Accepted") == 4 && I("Duplicate") == 4 && I("PeakQueued") == 4 && I("Capacity") == 4, text);
    Check.That(I("Queued") == 0 && (int)result["score"]! == 4 && (int)result["tick"]! == 3, text);
    foreach (var field in new[] { "sessionLimit", "admissionLimit", "rateLimit", "handshakeTimeout", "frameTimeout", "lifetimeLimit" })
        Check.That((double)result[field]! > 0, (field, text));
    Console.WriteLine("SecureRelay passed. Invalid and unauthorized requests queued no input. Four valid commands scored four.");
    return Task.CompletedTask;
});
