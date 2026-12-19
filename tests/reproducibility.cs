// Exercise the SDK comparator without requiring a compiler.
// Usage: dotnet run tests/reproducibility.cs
#:project Support/Mantis.TestSupport.csproj
#:project ../tools/Support/Mantis.Tools.csproj
#:property PublishAot=false
using System.Text;
using System.Text.Json.Nodes;
using Mantis.TestSupport;
using Mantis.Tools;
using static Mantis.Tools.Reproduce;

var head = Command.Run("git", ["rev-parse", "HEAD"]).Output.Trim();
var license = Release.GitShow("HEAD", "LICENSE");
var defaultPack = Pack;
var defaultRelease = ReleaseBytes;

static void Throws<T>(Action action, string contains = "") where T : Exception
{
    try
    {
        action();
    }
    catch (T error)
    {
        Check.That(error.Message.Contains(contains), error.Message);
        return;
    }
    throw new CheckFailed($"Expected {typeof(T).Name} containing '{contains}'");
}

static byte[] Bytes(string text) => Encoding.UTF8.GetBytes(text);

return await Check.Run(() =>
{
    OnlyMatchingTimestampChangesAreAllowed();
    ContainerDifferencesAreNotTimestampOnly();
    AllMembersAreCompared();
    DuplicateEntriesAreRejected();
    DifferentPackagesFailAndPreserveEvidence();
    ReleaseConvergesToOneValidDateWithoutAlteringEvidence();
    ReleaseRejectsSignedForeignOrAmbiguousArchivesAndKeepsRawFiles();
    MatchingButIncorrectRewritesCannotPublishAChangedMember();
    VerificationRequiresExactBytesAndFilenameAndDiagnosesMismatch();
    Console.WriteLine("Reproducibility checks passed.");
    return Task.CompletedTask;
});

string Package(RenderProbe.Scratch scratch, string label, IEnumerable<(string, byte[])> items, int year = 2000, string filename = "Mantis.nupkg")
{
    var name = Path.Combine(scratch.Path, label, filename);
    Directory.CreateDirectory(Path.GetDirectoryName(name)!);
    File.WriteAllBytes(name, Zip.Write(items, Zip.NewYear(year)));
    return name;
}

void OnlyMatchingTimestampChangesAreAllowed()
{
    using var scratch = new RenderProbe.Scratch("mantis-reproduce-");
    (string, byte[])[] entries = [("mantis.dll", Bytes("abc")), ("sdk/LICENSE", Bytes("MIT"))];
    var a = Package(scratch, "one", entries);
    Check.That((bool)Compare(a, Package(scratch, "two", entries))["identical"]!);
    var b = Package(scratch, "three", entries, 2001);
    var diff = Compare(a, b);
    Check.That(!(bool)diff["identical"]! && (bool)diff["timestampOnly"]!, diff);
    Check.Json("""["mantis.dll", "sdk/LICENSE"]""", diff["zipChanges"]!["date_time"]);
    Check.Json("{}", diff["payloadChanges"]);
    JsonNode x = diff["builds"]![0]!, y = diff["builds"]![1]!;
    Check.Equal((string?)x["payloadSha256"], (string?)y["payloadSha256"]);
    Check.That((string?)x["sha256"] != (string?)y["sha256"]);
    // Local header timestamp no longer matches its central directory entry.
    var data = File.ReadAllBytes(b);
    data[10] ^= 1;
    File.WriteAllBytes(b, data);
    Throws<ReleaseError>(() => Compare(a, b), "header pair");
}

void ContainerDifferencesAreNotTimestampOnly()
{
    using var scratch = new RenderProbe.Scratch("mantis-reproduce-");
    (string, byte[])[] entries = [("mantis.dll", Bytes("abc")), ("sdk/LICENSE", Bytes("MIT"))];
    var a = Package(scratch, "one", entries);
    var diff = Compare(a, Package(scratch, "two", entries.Reverse(), 2001));
    Check.That((bool)diff["zipOrderChanged"]! && !(bool)diff["timestampOnly"]!, diff);
    var b = Package(scratch, "three", entries, 2001);
    File.WriteAllBytes(b, [.. File.ReadAllBytes(b), .. Bytes("extra")]);
    Check.That(!(bool)Compare(a, b)["timestampOnly"]!);
}

void AllMembersAreCompared()
{
    using var scratch = new RenderProbe.Scratch("mantis-reproduce-");
    string[] names = ["mantis.dll", "mantis.pdb", "Mantis.nuspec", "_rels/.rels", "sdk/Game.cs", "sdk/LICENSE"];
    var a = Package(scratch, "one", [.. names.Select(n => (n, Bytes("old"))), ("removed", Array.Empty<byte>())]);
    var b = Package(scratch, "two", [.. names.Select(n => (n, Bytes("new"))), ("added", Array.Empty<byte>())]);
    var diff = Compare(a, b);
    Check.That(!(bool)diff["identical"]!);
    var changes = diff["payloadChanges"]!.AsObject();
    Check.That(changes.Select(p => p.Key).ToHashSet().SetEquals([.. names, "removed", "added"]), changes);
    Check.That(changes["added"]![0] is null && changes["removed"]![1] is null, changes);
}

void DuplicateEntriesAreRejected()
{
    using var scratch = new RenderProbe.Scratch("mantis-reproduce-");
    var bad = Package(scratch, "invalid", [("mantis.dll", Bytes("a")), ("mantis.dll", Bytes("b"))]);
    Throws<ReleaseError>(() => Compare(bad, bad), "Duplicate");
}

void Replace(params string[] packages)
{
    var queue = new Queue<string>(packages);
    Pack = (_, _) => (queue.Dequeue(), "11.0.100");
}

void Restore()
{
    Pack = defaultPack;
    ReleaseBytes = defaultRelease;
}

void DifferentPackagesFailAndPreserveEvidence()
{
    using var scratch = new RenderProbe.Scratch("mantis-reproduce-");
    var a = Package(scratch, "one", [("mantis.dll", Bytes("a"))]);
    var b = Package(scratch, "two", [("mantis.dll", Bytes("b"))]);
    var output = Path.Combine(scratch.Path, "result");
    Replace(a, b);
    try
    {
        Throws<ToolExit>(() => Quiet(() => Reproduce.Run("HEAD", output, emitRelease: true)), "mantis.dll");
    }
    finally
    {
        Restore();
    }
    Check.That(!Directory.Exists(Path.Combine(output, "release")));
    Check.That(File.ReadAllBytes(Path.Combine(output, "a", "Mantis.nupkg")).SequenceEqual(File.ReadAllBytes(a)));
    Check.That(File.ReadAllBytes(Path.Combine(output, "b", "Mantis.nupkg")).SequenceEqual(File.ReadAllBytes(b)));
    Check.That(JsonNode.Parse(File.ReadAllBytes(Path.Combine(output, "report.json")))!["payloadChanges"]!.AsObject().ContainsKey("mantis.dll"));
}

string SdkPackage(RenderProbe.Scratch scratch, string label, int year = 2000, (string, byte[])[]? extra = null,
    string packageId = "Mantis.Cli.Local", string? commit = null, byte[]? dll = null)
{
    var manifest = $"""
        <package xmlns="urn:test"><metadata>
            <id>{packageId}</id><version>1.2.3-dev.4</version><license>MIT</license>
            <repository type="git" commit="{commit ?? head}"/>
            <packageTypes><packageType name="DotnetTool"/></packageTypes></metadata></package>
        """;
    var settings = """
        <DotNetCliTool><Commands>
            <Command Name="mantis" EntryPoint="mantis.dll" Runner="dotnet"/></Commands></DotNetCliTool>
        """;
    (string, byte[])[] files =
    [
        ("Mantis.Cli.Local.nuspec", Bytes(manifest)), (Tool + "mantis.dll", dll ?? Bytes("program")),
        (Tool + "DotnetToolSettings.xml", Bytes(settings)), (Tool + "mantis.deps.json", Bytes("""{"libraries":{}}""")),
        (Tool + "mantis.runtimeconfig.json", Bytes("""{"runtimeOptions":{"framework":{}}}""")), (Sdk + "LICENSE", license),
        (Sdk + "src/Mantis.Native/Mantis.Native.csproj", Bytes("<Project/>")),
        (Sdk + "templates/hosts/desktop/Desktop.csproj", Bytes("<Project/>")),
        (Sdk + "templates/hosts/web/Web.csproj", Bytes("<Project/>")), .. extra ?? [],
    ];
    return Package(scratch, label, files, year, "Mantis.Cli.Local.1.2.3-dev.4.nupkg");
}

string Build(RenderProbe.Scratch scratch, string first, string second, string directory = "out", bool emit = true)
{
    var output = Path.Combine(scratch.Path, directory);
    Replace(first, second);
    try
    {
        Quiet(() => Reproduce.Run("HEAD", output, emit));
    }
    finally
    {
        Pack = defaultPack;
    }
    return output;
}

static void Quiet(Action action)
{
    var console = Console.Out;
    Console.SetOut(TextWriter.Null);
    try
    {
        action();
    }
    finally
    {
        Console.SetOut(console);
    }
}

void ReleaseConvergesToOneValidDateWithoutAlteringEvidence()
{
    using var scratch = new RenderProbe.Scratch("mantis-reproduce-");
    string a = SdkPackage(scratch, "one", 2001), b = SdkPackage(scratch, "two", 2026);
    Check.That(!Directory.Exists(Path.Combine(Build(scratch, a, b, "plain", emit: false), "release")));
    var output = Build(scratch, a, b);
    var name = Path.GetFileName(a);
    var release = Path.Combine(output, "release", name);
    Check.That(File.ReadAllBytes(Path.Combine(output, "a", name)).SequenceEqual(File.ReadAllBytes(a)));
    Check.That(File.ReadAllBytes(Path.Combine(output, "b", name)).SequenceEqual(File.ReadAllBytes(b)));
    // A separate ZIP producer using the canonical date should give exactly these bytes.
    Check.That(File.ReadAllBytes(SdkPackage(scratch, "reference", 2000)).SequenceEqual(File.ReadAllBytes(release)));
    var report = JsonNode.Parse(File.ReadAllBytes(Path.Combine(output, "report.json")))!;
    Check.That((bool)report["timestampOnly"]! && !(bool)report["identical"]!);
    Check.Json("""["2000-01-01T00:00:00"]""", report["release"]!["zipDates"]);
    foreach (var original in report["builds"]!.AsArray())
        foreach (var key in new[] { "payloadSha256", "timestampMaskedSha256" })
            Check.Equal((string?)original![key], (string?)report["release"]![key]);
    var digest = Release.Sha(File.ReadAllBytes(release));
    Check.Equal(digest, (string?)report["release"]!["sha256"]);
    Check.Equal($"{digest}  {name}\n", File.ReadAllText(Path.Combine(output, "release", "SHA256SUMS")));
    Check.That(File.ReadAllText(Path.Combine(output, "SHA256SUMS")).Contains($"{digest}  release/{name}\n"));
    var again = Build(scratch, release, release, "second-run");
    Check.That(File.ReadAllBytes(release).SequenceEqual(File.ReadAllBytes(Path.Combine(again, "release", name))));
}

void ReleaseRejectsSignedForeignOrAmbiguousArchivesAndKeepsRawFiles()
{
    using var scratch = new RenderProbe.Scratch("mantis-reproduce-");
    var cases = new (string Label, Func<string, string> Make)[]
    {
        ("signed", l => SdkPackage(scratch, l, extra: [(".Signature.p7s", Bytes("signature"))])),
        ("wrong-id", l => SdkPackage(scratch, l, packageId: "Other.Tool")),
        ("wrong-commit", l => SdkPackage(scratch, l, commit: new string('0', 40))),
        ("ambiguous", l => SdkPackage(scratch, l, extra: [(Tool + "Mantis.dll", Bytes("other"))])),
    };
    foreach (var (label, make) in cases)
    {
        var archive = make("source-" + label);
        Throws<ReleaseError>(() => Build(scratch, archive, archive, label));
        var output = Path.Combine(scratch.Path, label);
        Check.That(!Directory.Exists(Path.Combine(output, "release")), label);
        Check.That(File.ReadAllBytes(archive).SequenceEqual(File.ReadAllBytes(Path.Combine(output, "a", Path.GetFileName(archive)))), label);
        Check.That(JsonNode.Parse(File.ReadAllBytes(Path.Combine(output, "report.json")))!.AsObject().ContainsKey("validationError"), label);
    }
}

void MatchingButIncorrectRewritesCannotPublishAChangedMember()
{
    using var scratch = new RenderProbe.Scratch("mantis-reproduce-");
    string a = SdkPackage(scratch, "one", 2001), b = SdkPackage(scratch, "two", 2026);
    var wrong = File.ReadAllBytes(SdkPackage(scratch, "wrong", dll: Bytes("changed")));
    ReleaseBytes = (_, _, _) => wrong;
    try
    {
        Throws<ReleaseError>(() => Build(scratch, a, b), "Release verification failed");
    }
    finally
    {
        Restore();
    }
    Check.That(!Directory.Exists(Path.Combine(scratch.Path, "out", "release")));
}

void VerificationRequiresExactBytesAndFilenameAndDiagnosesMismatch()
{
    using var scratch = new RenderProbe.Scratch("mantis-reproduce-");
    string a = SdkPackage(scratch, "one", 2002), b = SdkPackage(scratch, "two", 2003);
    var feed = Path.Combine(Build(scratch, a, b), "release");
    var tool = Path.Combine(Repo.Root, "tools", "reproduce_sdk.cs");
    var build = Command.Run("dotnet", ["build", tool], timeout: TimeSpan.FromSeconds(300));
    Check.That(build.Code == 0, build.Output + build.Error);

    JsonNode? Verify(string candidate, int expected, Action<string>? error = null)
    {
        var result = Command.Run("dotnet", ["run", "--no-build", tool, "--", "--verify", feed, candidate], timeout: TimeSpan.FromSeconds(120));
        Check.That(result.Code == expected, result.Output + result.Error);
        error?.Invoke(result.Error);
        return expected == 2 ? null : JsonNode.Parse(result.Output);
    }

    var valid = SdkPackage(scratch, "valid");
    Check.Equal("verified", (string?)Verify(valid, 0)!["status"]);
    Check.That((bool)Verify(a, 1)!["timestampOnly"]!);
    var changed = SdkPackage(scratch, "changed", dll: Bytes("changed"));
    Check.That(Verify(changed, 1)!["payloadChanges"]!.AsObject().ContainsKey(Tool + "mantis.dll"));
    File.WriteAllBytes(changed, Bytes("truncated"));
    Check.That(Verify(changed, 1)!.AsObject().ContainsKey("diagnosticError"));
    var renamed = Path.Combine(Path.GetDirectoryName(valid)!, "renamed.nupkg");
    File.Move(valid, renamed);
    var mismatch = Verify(renamed, 1)!;
    Check.Equal((string?)mismatch["expectedSha256"], (string?)mismatch["actualSha256"]);
    Check.That((string?)mismatch["expectedFile"] != (string?)mismatch["actualFile"]);
    File.WriteAllText(Path.Combine(feed, "SHA256SUMS"), "wrong\n");
    Verify(a, 2, error => Check.That(error.Contains("SHA256SUMS"), error));
}
