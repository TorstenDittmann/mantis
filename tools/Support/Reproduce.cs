using System.Buffers.Binary;
using System.Diagnostics;
using System.Formats.Tar;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Mantis.Tools;

/// <summary>Compare two clean Mantis SDK builds, optionally emit a normalized release, or verify a package.</summary>
public static class Reproduce
{
    public const string Tool = "tools/net11.0/any/";
    public const string Sdk = Tool + "sdk/";
    public const string PackageId = "Mantis.Cli.Local";
    /// <summary>A valid DOS date, 2000-01-01 00:00:00. Four zero bytes are only useful for comparison.</summary>
    public static readonly byte[] ReleaseStamp = [0, 0, .. BitConverter.GetBytes(Zip.NewYear(2000))];

    /// <summary>Builds a package from a commit in a work folder and returns it with the SDK version. Tests replace it.</summary>
    public static Func<string, string, (string Package, string Sdk)> Pack { get; set; } = PackClean;

    /// <summary>The normalized release bytes of one build. Tests replace it.</summary>
    public static Func<string, JsonNode, string, byte[]> ReleaseBytes { get; set; } = Normalize;

    private static (string, string) PackClean(string work, string commit)
    {
        var tree = Path.Combine(work, "source");
        Directory.CreateDirectory(tree);
        var archive = Path.Combine(work, "source.tar");
        Run("git", ["archive", "--format=tar", "-o", archive, commit], Release.Root, null);
        TarFile.ExtractToDirectory(archive, tree, overwriteFiles: false);

        // The development tool only requires the SDK's reference packs. Keep restores offline.
        var config = Path.Combine(work, "NuGet.Config");
        File.WriteAllText(config, "<configuration><packageSources><clear /></packageSources></configuration>");
        var home = Path.Combine(work, "home");
        Directory.CreateDirectory(home);
        var environment = new Dictionary<string, string>();
        foreach (System.Collections.DictionaryEntry pair in Environment.GetEnvironmentVariables())
        {
            var key = (string)pair.Key;
            if (key.ToUpperInvariant() is "PATH" or "DOTNET_ROOT" or "SYSTEMROOT" or "WINDIR" or "COMSPEC" or "PATHEXT" or "LANG")
                environment[key] = (string)pair.Value!;
        }
        foreach (var (key, value) in new Dictionary<string, string>
        {
            ["HOME"] = home, ["USERPROFILE"] = home, ["DOTNET_CLI_HOME"] = home, ["NUGET_PACKAGES"] = Path.Combine(work, "cache"),
            ["DOTNET_NOLOGO"] = "1", ["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1", ["DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE"] = "true",
            ["DOTNET_CLI_USE_MSBUILD_SERVER"] = "0", ["MSBUILDDISABLENODEREUSE"] = "1", ["DOTNET_PROCESSOR_COUNT"] = "2",
        })
            environment[key] = value;

        string Dotnet(params string[] args) => Run("dotnet", args, tree, environment);
        var sdk = Dotnet("--version");
        if (!sdk.StartsWith("11.", StringComparison.Ordinal))
            throw new ToolExit($"Expected .NET SDK 11, got {sdk}");
        Console.WriteLine($"Packing {commit[..12]} with .NET SDK {sdk} in {tree}");
        var output = Path.Combine(work, "feed");
        Dotnet("pack", "src/Mantis.Cli", "-c", "Release", "-m:1", "-o", output,
            $"-p:RestoreConfigFile={config}", "-p:UseSharedCompilation=false",
            $"-p:SourceRevisionId={commit}", $"-p:PathMap={tree}=/_",
            "-p:Deterministic=true", "-p:DeterministicTimestamp=true");
        var packages = Directory.GetFiles(output, "*.nupkg");
        if (packages.Length != 1)
            throw new ToolExit($"Expected one package in {output}");
        return (packages[0], sdk);
    }

    /// <summary>Run a program and return its trimmed output. A clean environment replaces the inherited one when given.</summary>
    private static string Run(string file, string[] args, string directory, Dictionary<string, string>? environment)
    {
        var start = new ProcessStartInfo(file, args) { WorkingDirectory = directory, RedirectStandardOutput = true, RedirectStandardError = true };
        if (environment is not null)
        {
            start.Environment.Clear();
            foreach (var (key, value) in environment)
                start.Environment[key] = value;
        }
        else
            foreach (var name in new[] { "MSBuildExtensionsPath", "MSBuildSDKsPath", "MSBUILD_EXE_PATH", "MSBuildLoadMicrosoftTargetsReadOnly" })
                start.Environment.Remove(name);
        using var process = Process.Start(start)!;
        var error = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0)
            throw new ToolExit(output + error.Result);
        return output.Trim();
    }

    /// <summary>
    /// ZIP APPNOTE 4.3.7 and 4.3.12. Never reserialize the ZIP. Compare every byte except the matching 4-byte DOS
    /// time and date in each pair of file headers.
    /// </summary>
    public static byte[] MaskDates(byte[] data, Zip archive, byte[]? stamp = null)
    {
        stamp ??= new byte[4];
        var masked = (byte[])data.Clone();
        var central = archive.StartDirectory;
        foreach (var entry in archive.Entries)
        {
            var local = (int)entry.HeaderOffset;
            if (local + 30 > data.Length || central + 46 > data.Length
                || BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(local)) != 0x04034b50
                || BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(central)) != 0x02014b50
                || BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(central + 42)) != local
                || !data.AsSpan(local + 10, 4).SequenceEqual(data.AsSpan(central + 12, 4)))
                throw new ReleaseError($"Unexpected ZIP header pair for {entry.Name}");
            stamp.CopyTo(masked, local + 10);
            stamp.CopyTo(masked, central + 12);
            central += 46 + BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(central + 28))
                + BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(central + 30)) + BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(central + 32));
        }
        return masked;
    }

    public static JsonObject Inventory(string package)
    {
        var data = File.ReadAllBytes(package);
        var archive = new Zip(data);
        var names = archive.Names.ToList();
        if (names.Distinct().Count() != names.Count)
            throw new ReleaseError($"Duplicate ZIP entry in {package}");
        var members = new JsonObject();
        foreach (var name in names.Order(StringComparer.Ordinal))
            members[name] = Release.Sha(archive.Read(name));
        var payload = Encoding.UTF8.GetBytes(members.ToJsonString(Release.Compact));
        var dates = archive.Entries.Select(e => e.DateTime.ToString("yyyy-MM-ddTHH:mm:ss")).Distinct().Order(StringComparer.Ordinal);
        return new JsonObject
        {
            ["file"] = Path.GetFileName(package), ["sha256"] = Release.Sha(data),
            ["zipDates"] = new JsonArray([.. dates.Select(d => (JsonNode)d)]),
            ["timestampMaskedSha256"] = Release.Sha(MaskDates(data, archive)),
            ["payloadSha256"] = Release.Sha(payload), ["members"] = members,
        };
    }

    public static JsonObject Compare(string first, string second)
    {
        JsonObject a = Inventory(first), b = Inventory(second);
        var left = a["members"]!.AsObject().ToDictionary(p => p.Key, p => (string?)p.Value);
        var right = b["members"]!.AsObject().ToDictionary(p => p.Key, p => (string?)p.Value);
        var changed = new JsonObject();
        foreach (var name in left.Keys.Union(right.Keys).Order(StringComparer.Ordinal))
        {
            string? l = left.GetValueOrDefault(name), r = right.GetValueOrDefault(name);
            if (l != r)
                changed[name] = new JsonArray(l, r);
        }
        Zip x = Zip.Open(first), y = Zip.Open(second);
        var common = left.Keys.Intersect(right.Keys).Order(StringComparer.Ordinal).ToList();
        var fields = new (string Name, Func<ZipEntry, object> Value)[]
        {
            ("date_time", e => e.DateTime), ("external_attr", e => e.ExternalAttributes), ("internal_attr", e => e.InternalAttributes),
            ("comment", e => Convert.ToHexString(e.Comment)), ("extra", e => Convert.ToHexString(e.Extra)), ("create_system", e => e.CreateSystem),
            ("flag_bits", e => e.Flags), ("compress_type", e => e.Method), ("compress_size", e => e.CompressedSize),
        };
        var metadata = new JsonObject();
        foreach (var (field, value) in fields)
        {
            var differing = common.Where(n => !value(x.Get(n)).Equals(value(y.Get(n)))).ToList();
            if (differing.Count > 0)
                metadata[field] = new JsonArray([.. differing.Select(n => (JsonNode)n)]);
        }
        var sameName = (string?)a["file"] == (string?)b["file"];
        var identical = sameName && (string?)a["sha256"] == (string?)b["sha256"];
        var datesOnly = sameName && !identical && changed.Count == 0 && (string?)a["timestampMaskedSha256"] == (string?)b["timestampMaskedSha256"];
        return new JsonObject
        {
            ["identical"] = identical, ["timestampOnly"] = datesOnly, ["builds"] = new JsonArray(a, b), ["payloadChanges"] = changed,
            ["zipOrderChanged"] = !x.Names.SequenceEqual(y.Names), ["zipCommentChanged"] = !x.Comment.SequenceEqual(y.Comment),
            ["zipChanges"] = metadata,
        };
    }

    private static XElement Xml(byte[] data)
    {
        using var stream = new MemoryStream(data);
        return XElement.Load(stream);
    }

    private static XElement? Child(XElement? parent, string name) => parent?.Elements().FirstOrDefault(e => e.Name.LocalName == name);
    private static string? Text(XElement? parent, string name) => Child(parent, name)?.Value;

    public static JsonObject Notices(string package, string commit)
    {
        var archive = Zip.Open(package);
        var manifests = archive.Names.Where(n => n.EndsWith(".nuspec", StringComparison.Ordinal)).ToList();
        if (manifests.Count != 1)
            throw new ReleaseError("Expected one .nuspec.");
        var meta = Child(Xml(archive.Read(manifests[0])), "metadata");
        if (Text(meta, "license") != "MIT" || !archive.Read(Sdk + "LICENSE").SequenceEqual(Release.GitShow(commit, "LICENSE")))
            throw new ReleaseError("Expected MIT declaration and the exact license from the source revision.");
        var deps = JsonNode.Parse(archive.Read(Tool + "mantis.deps.json"))!["libraries"]!.AsObject();
        var runtime = JsonNode.Parse(archive.Read(Tool + "mantis.runtimeconfig.json"))!["runtimeOptions"]!;
        // The desktop host's package references and redistributed license files. Mantis.Gpu carries wgpu-native.
        var names = archive.Names.ToHashSet();
        var projects = new[] { "src/Mantis.Native/Mantis.Native.csproj", "src/Mantis.Platform/Mantis.Platform.csproj", "src/Mantis.Gpu/Mantis.Gpu.csproj" }
            .Where(p => names.Contains(Sdk + p)).Select(p => Xml(archive.Read(Sdk + p))).ToList();
        var refs = new JsonObject();
        foreach (var reference in projects.SelectMany(p => p.Descendants().Where(e => e.Name.LocalName == "PackageReference")))
            refs[(string)reference.Attribute("Include")!] = (string?)reference.Attribute("Version");

        JsonNode[] HostNotices(string host)
        {
            var project = Sdk + $"templates/hosts/{host}/{char.ToUpperInvariant(host[0])}{host[1..]}.csproj";
            return [.. Xml(archive.Read(project)).Descendants().Where(e => e.Name.LocalName == "Copy")
                .Select(c => (string?)c.Attribute("DestinationFiles") ?? "").Where(d => d.EndsWith(".txt", StringComparison.Ordinal))
                .Select(d => (JsonNode)(d.StartsWith("$(PublishDir)/", StringComparison.Ordinal) ? d["$(PublishDir)/".Length..] : d))];
        }

        var links = projects.SelectMany(p => p.Descendants().Where(e => e.Name.LocalName == "None"))
            .Select(n => (string?)n.Attribute("Link") ?? "").Where(l => l.StartsWith("licenses/", StringComparison.Ordinal)).Select(l => (JsonNode)l);
        var dependencies = new JsonObject();
        foreach (var (name, dep) in deps)
            dependencies[name] = dep!["type"]?.DeepClone();
        return new JsonObject
        {
            ["packageId"] = Text(meta, "id"), ["version"] = Text(meta, "version"), ["license"] = "MIT", ["licensePath"] = Sdk + "LICENSE",
            ["toolFramework"] = runtime["framework"]?.DeepClone(), ["toolDependencies"] = dependencies, ["desktopExportPackages"] = refs,
            ["desktopExportNotices"] = new JsonArray([.. links, .. HostNotices("desktop")]), ["webExportNotices"] = new JsonArray(HostNotices("web")),
        };
    }

    /// <summary>Accept only the unsigned .NET tool produced by this revision's pack step.</summary>
    private static byte[] Normalize(string package, JsonNode expected, string commit)
    {
        var data = File.ReadAllBytes(package);
        if (Release.Sha(data) != (string?)expected["sha256"])
            throw new ReleaseError("Package changed since comparison.");
        var archive = new Zip(data);
        var names = archive.Names.ToList();
        if (names.Any(n => n.ToLowerInvariant().EndsWith(".signature.p7s", StringComparison.Ordinal)))
            throw new ReleaseError("Refusing to normalize a signed NuGet package.");
        var seen = new HashSet<string>();
        foreach (var entry in archive.Entries)
        {
            var key = entry.Name.ToLowerInvariant();
            if (!seen.Add(key) || (entry.Flags & 1) != 0 || !entry.RawNameMatches
                || key.Split('/').Any(part => part is "" or "." or "..") || key.IndexOfAny(['\\', '%', ':']) >= 0)
                throw new ReleaseError("Ambiguous or encrypted package entries.");
        }
        var nuspec = PackageId + ".nuspec";
        if (!names.Where(n => n.ToLowerInvariant().EndsWith(".nuspec", StringComparison.Ordinal)).SequenceEqual([nuspec]))
            throw new ReleaseError($"Expected one {nuspec}.");
        var meta = Child(Xml(archive.Read(nuspec)), "metadata");
        var version = Text(meta, "version");
        var repository = Child(meta, "repository");
        var isTool = Child(meta, "packageTypes")?.Elements().Any(e => e.Name.LocalName == "packageType" && (string?)e.Attribute("name") == "DotnetTool") == true;
        if (version is null || !Regex.IsMatch(version, @"^[0-9]+\.[0-9]+\.[0-9]+(?:-[a-zA-Z0-9.-]+)?\z")
            || Path.GetFileName(package) != $"{PackageId}.{version}.nupkg" || Text(meta, "id") != PackageId
            || repository is null || (string?)repository.Attribute("commit") != commit || !isTool
            || !names.Contains(Tool + "mantis.dll") || !names.Contains(Tool + "DotnetToolSettings.xml"))
            throw new ReleaseError("Expected a versioned Mantis SDK tool matching the source commit.");
        var settings = Xml(archive.Read(Tool + "DotnetToolSettings.xml"));
        if (!settings.Elements("Commands").Elements("Command").Any(c => (string?)c.Attribute("Name") == "mantis"
            && (string?)c.Attribute("EntryPoint") == "mantis.dll" && (string?)c.Attribute("Runner") == "dotnet"))
            throw new ReleaseError("Expected the Mantis CLI entry point.");
        return MaskDates(data, archive, ReleaseStamp);
    }

    public static JsonObject WriteRelease(string output, JsonObject report)
    {
        if (!(Release.Truthy(report["identical"]) || Release.Truthy(report["timestampOnly"])))
            throw new ReleaseError("Only identical or timestamp-only builds can produce a release.");
        JsonNode first = report["builds"]![0]!, second = report["builds"]![1]!;
        var name = (string)first["file"]!;
        var commit = (string)report["commit"]!;
        var a = ReleaseBytes(Path.Combine(output, "a", name), first, commit);
        var b = ReleaseBytes(Path.Combine(output, "b", name), second, commit);
        if (!a.SequenceEqual(b))
            throw new ReleaseError("Normalized packages differ.");

        // Keep incomplete output outside the release feed until every member has been read again.
        var staging = Directory.CreateTempSubdirectory().FullName;
        var inside = Path.Combine(output, Path.GetFileName(staging));
        Directory.Delete(staging);
        Directory.CreateDirectory(inside);
        JsonObject result;
        try
        {
            var feed = Path.Combine(inside, "release");
            Directory.CreateDirectory(feed);
            var file = Path.Combine(feed, name);
            File.WriteAllBytes(file, a);
            result = Inventory(file);
            if ((string?)result["sha256"] != Release.Sha(b) || !JsonNode.DeepEquals(result["zipDates"], new JsonArray("2000-01-01T00:00:00"))
                || new[] { "members", "timestampMaskedSha256" }.Any(k => !JsonNode.DeepEquals(result[k], first[k])))
                throw new ReleaseError("Release verification failed. Expected only paired ZIP timestamp changes.");
            File.WriteAllBytes(Path.Combine(feed, "SHA256SUMS"), Encoding.UTF8.GetBytes($"{result["sha256"]}  {name}\n"));
            Directory.Move(feed, Path.Combine(output, "release"));
        }
        finally
        {
            Directory.Delete(inside, recursive: true);
        }
        result.Remove("members"); // Already recorded for both original packages.
        return result;
    }

    /// <summary>Require the exact distributed bytes. Diagnose a mismatch without executing the candidate. Returns the exit code.</summary>
    public static int Verify(string release, string candidate)
    {
        var files = Directory.GetFiles(release, "*.nupkg");
        if (files.Length != 1)
            throw new ReleaseError("Expected a trusted release directory with exactly one package.");
        var reference = files[0];
        var expected = Release.Sha(File.ReadAllBytes(reference));
        if (!File.ReadAllBytes(Path.Combine(release, "SHA256SUMS")).SequenceEqual(Encoding.UTF8.GetBytes($"{expected}  {Path.GetFileName(reference)}\n")))
            throw new ReleaseError("Reference package does not match its SHA256SUMS. Rebuild the trusted release.");
        var actual = Release.Sha(File.ReadAllBytes(candidate));
        var same = expected == actual && Path.GetFileName(reference) == Path.GetFileName(candidate);
        var check = new JsonObject
        {
            ["status"] = same ? "verified" : "mismatch", ["expectedFile"] = Path.GetFileName(reference),
            ["actualFile"] = Path.GetFileName(candidate), ["expectedSha256"] = expected, ["actualSha256"] = actual,
        };
        if (!same)
        {
            try
            {
                // An unknown candidate can be corrupt or too large for member-by-member analysis.
                if (new FileInfo(candidate).Length > 64 << 20)
                    throw new ReleaseError("Package exceeds diagnostic budget.");
                var entries = Zip.Open(candidate).Entries;
                if (entries.Count > 4096 || entries.Sum(e => e.Size) > 128 << 20)
                    throw new ReleaseError("Members exceed diagnostic budget.");
                var diff = Compare(reference, candidate);
                diff.Remove("builds");
                foreach (var (key, value) in diff.ToList())
                {
                    diff.Remove(key);
                    check[key] = value;
                }
            }
            catch (Exception error) when (error is ReleaseError or InvalidDataException or IOException or ArgumentException
                or IndexOutOfRangeException or ArgumentOutOfRangeException or KeyNotFoundException)
            {
                check["diagnosticError"] = error.Message;
            }
        }
        Console.WriteLine(Release.Sorted(check)!.ToJsonString(Release.Indented));
        return same ? 0 : 1;
    }

    /// <summary>Pack a revision twice in different folders and write the comparison, optionally with a release feed.</summary>
    public static void Run(string revision, string output, bool emitRelease)
    {
        var commit = Run("git", ["rev-parse", "--verify", "--end-of-options", revision + "^{commit}"], Release.Root, null);
        if (Directory.Exists(output) || File.Exists(output))
            throw new IOException($"{output} already exists");
        Directory.CreateDirectory(output);
        var work = Path.GetFullPath(Directory.CreateTempSubdirectory("mantis-pack-").FullName);
        try
        {
            var root = Release.Root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (work.StartsWith(root, StringComparison.Ordinal))
                throw new ToolExit("Use a temporary directory outside the checkout.");
            var (first, sdk) = Pack(Path.Combine(work, "one"), commit);
            var (second, other) = Pack(Path.Combine(work, "second-location"), commit);
            if (sdk != other)
                throw new ToolExit($"SDK changed between runs: {sdk} to {other}");
            var report = new JsonObject
            {
                ["commit"] = commit, ["sdk"] = sdk, ["system"] = OperatingSystem.IsLinux() ? "Linux" : OperatingSystem.IsMacOS() ? "Darwin" : "Windows",
                ["architecture"] = RuntimeInformation.OSArchitecture.ToString().ToLowerInvariant(),
            };
            foreach (var (key, value) in Compare(first, second).ToList())
                report[key] = value?.DeepClone();
            var checksums = new StringBuilder();
            foreach (var (label, package, item) in new[] { ("a", first, report["builds"]![0]!), ("b", second, report["builds"]![1]!) })
            {
                Directory.CreateDirectory(Path.Combine(output, label));
                File.Copy(package, Path.Combine(output, label, Path.GetFileName(package)));
                checksums.Append($"{item["sha256"]}  {label}/{Path.GetFileName(package)}\n");
            }
            var passed = (bool)report["identical"]! || (bool)report["timestampOnly"]!;
            try
            {
                if (passed)
                {
                    report["notices"] = Notices(first, commit);
                    if (emitRelease)
                    {
                        var item = WriteRelease(output, report);
                        report["release"] = item;
                        checksums.Append($"{item["sha256"]}  release/{item["file"]}\n");
                    }
                }
            }
            catch (Exception error) when (error is ReleaseError or KeyNotFoundException or System.Xml.XmlException)
            {
                report["validationError"] = error.Message;
                throw;
            }
            finally
            {
                File.WriteAllBytes(Path.Combine(output, "SHA256SUMS"), Encoding.UTF8.GetBytes(checksums.ToString()));
                File.WriteAllText(Path.Combine(output, "report.json"), Release.Sorted(report)!.ToJsonString(Release.Indented) + "\n");
            }
            if (!passed)
            {
                var changes = report["payloadChanges"]!.AsObject().Select(p => p.Key).ToList();
                throw new ToolExit($"Packages differ: {(changes.Count > 0 ? string.Join(", ", changes) : "only the filename or ZIP container differs")}. See {Path.Combine(output, "report.json")}");
            }
            Console.Write($"{commit} (.NET SDK {sdk})\n{checksums}");
            Console.WriteLine((bool)report["timestampOnly"]! ? "Only ZIP timestamps differ." : "Both packages are byte-identical.");
            Console.WriteLine($"Payload SHA-256 {report["builds"]![0]!["payloadSha256"]}\n{Path.Combine(output, "report.json")}");
        }
        finally
        {
            Directory.Delete(work, recursive: true);
        }
    }
}
