using System.Buffers.Binary;
using System.Diagnostics;
using System.Text.Json.Nodes;
using System.Xml.Linq;

namespace Mantis.Cli;

/// <summary>
/// mantis export android and mantis export ios: the game as an app. Android builds on every desktop and iOS on a Mac
/// with Xcode. Signing keys come from the environment, so that they stay out of the project and the command line.
/// </summary>
internal static class Phones
{
    private static readonly string[] Android = ["android-arm64", "android-x64"];
    private static readonly string[] Ios = ["ios-arm64", "iossimulator-arm64", "iossimulator-x64"];

    public static bool Is(string platform) => platform is "android" or "ios";

    /// <summary>The processors to build for. One Android package can hold both, but an iOS app is for a device or a simulator.</summary>
    public static string[] Targets(string platform, string? value)
    {
        string[] known = platform == "android" ? Android : Ios;
        string[] list = value == null ? [known[0]] : value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        foreach (string target in list)
            if (!known.Contains(target))
                throw new ArgumentException($"Unknown target '{target}'. Expected {string.Join(platform == "android" ? ", " : " or ", known)}.");
        if (list.Length == 0 || list.Distinct().Count() != list.Length) throw new ArgumentException("Name each target once.");
        if (platform == "ios" && list.Length > 1) throw new ArgumentException("Export one iOS target at a time.");
        return list;
    }

    /// <summary>The app's ID on Android, which takes no hyphens and starts every part with a letter.</summary>
    public static string AndroidId(string id)
    {
        string name = id.Replace('-', '_');
        string[] parts = name.Split('.');
        if (parts.Length < 2 || parts.Any(p => p.Length == 0 || !char.IsAsciiLetter(p[0])))
            throw new ArgumentException($"Android does not accept the ID '{name}'. Set MantisBundleId in Game.csproj to at least two parts " +
                "that start with a letter, such as com.studio.game.");
        return name;
    }

    /// <summary>The number that orders the versions of an Android app: 1.2.3 gives 1002003.</summary>
    public static int VersionCode(string version)
    {
        var parts = version.Split('-', '+')[0].Split('.').Select(int.Parse).ToArray();
        int Part(int i) => i < parts.Length ? parts[i] : 0;
        if (Part(0) > 2000 || Part(1) > 999 || Part(2) > 999)
            throw new ArgumentException($"Version '{version}' is too large for an app. Set MantisBuildNumber in Game.csproj to a whole number.");
        return Math.Max(1, Part(0) * 1_000_000 + Part(1) * 1000 + Part(2));
    }

    /// <summary>The width of a square PNG.</summary>
    public static int IconSize(string file)
    {
        byte[] head = new byte[24];
        using var stream = File.OpenRead(file);
        if (stream.ReadAtLeast(head, head.Length, false) < head.Length || !head.AsSpan(0, 8).SequenceEqual((byte[])[0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]))
            throw new ArgumentException("A phone needs a PNG as MantisIcon.");
        int width = BinaryPrimitives.ReadInt32BigEndian(head.AsSpan(16)), height = BinaryPrimitives.ReadInt32BigEndian(head.AsSpan(20));
        return width == height ? width : throw new ArgumentException("MantisIcon must be square.");
    }

    /// <summary>What to do about a build that failed because of the machine and not the game, or null.</summary>
    public static string? Missing(string platform, string log)
    {
        bool Says(string text) => log.Contains(text, StringComparison.OrdinalIgnoreCase);
        if (Says("NETSDK1147"))
            return $"mantis export {platform} needs the .NET workload. Run 'dotnet workload install {platform}'.";
        if (platform == "android" && (Says("XA5300") || Says("XA5207") || Says("XA5205")))
            return "mantis export android needs the Android SDK and a JDK. Install them with Android Studio, or set ANDROID_HOME and JAVA_HOME. " +
                "Sdkmanager installs a missing platform, for example 'sdkmanager \"platforms;android-37\" \"build-tools;37.0.0\"'.";
        if (platform == "ios" && Says("requires Xcode"))
            return "The installed iOS workload needs another version of Xcode. " +
                log.Split('\n').First(line => line.Contains("requires Xcode", StringComparison.OrdinalIgnoreCase)).Split(" error : ")[^1].Split(" [")[0].Trim() +
                " DEVELOPER_DIR chooses another installed one.";
        return null;
    }
}

internal sealed partial class GameProject
{
    private int ExportPhone(ExportOptions options, TextWriter output, CancellationToken token)
    {
        string platform = options.Platform, rids = string.Join(';', options.Targets);
        bool android = platform == "android", simulator = rids.StartsWith("iossimulator", StringComparison.Ordinal);
        if (!android && !OperatingSystem.IsMacOS())
            throw new ArgumentException("mantis export ios needs a Mac with Xcode. A GitHub Actions macOS runner also works, see mantis docs phones.");
        string destination = Path.TrimEndingDirectorySeparator(Path.GetFullPath(options.Out));
        if (Path.Exists(destination)) throw new ArgumentException($"Choose a new output directory for the {platform} app.");
        var timer = Stopwatch.StartNew();
        var info = ShipInfo.Read(_path, ProjectFile);
        string? Property(string name) => XDocument.Load(ProjectFile).Descendants(name).Select(e => e.Value.Trim()).LastOrDefault(v => v.Length > 0);
        string orientation = Property("MantisOrientation") ?? "landscape";
        if (orientation is not ("landscape" or "portrait" or "any"))
            throw new ArgumentException("MantisOrientation must be landscape, portrait or any.");
        string number = Property("MantisBuildNumber") ?? (android ? Phones.VersionCode(info.Version).ToString() : info.Version.Split('-', '+')[0]);
        if (!System.Version.TryParse(number.Contains('.') ? number : number + ".0", out _) || android && !(int.TryParse(number, out int code) && code is > 0 and <= 2_100_000_000))
            throw new ArgumentException("MantisBuildNumber must be a whole number above 0.");
        string id = android ? Phones.AndroidId(info.BundleId) : info.BundleId;
        if (info.Icon != null && Phones.IconSize(info.Icon) is var size && (android ? size < 128 : size != 1024))
            throw new ArgumentException(android ? "MantisIcon needs at least 128 pixels." : "iOS needs a MantisIcon of 1024 pixels.");

        string project = Prepare(platform), host = Path.GetDirectoryName(project)!;
        string notices = Path.Combine(host, "notices");
        if (Directory.Exists(notices)) Directory.Delete(notices, true);
        string licenses = Directory.CreateDirectory(Path.Combine(notices, "licenses")).FullName;
        ReadNotices(token).Write(notices);
        if (!android) IosIcon(info.Icon, host);

        var signing = android ? AndroidSigning() : IosSigning(simulator);
        // The SDK makes an .ipa, which a phone installs, only when it publishes for a device with a certificate.
        string command = android || signing != null ? "publish" : "build";
        string built = Path.Combine(host, "bin", "Release", $"{Framework}-{platform}");
        if (Directory.Exists(built)) Directory.Delete(built, true);
        string[] arguments = [command, project, "-c", "Release", "--nologo", "-v:q",
            $"-p:MantisRoot={_root}", $"-p:MantisPhoneRids={Escape(rids)}", $"-p:MantisNotices={licenses}",
            $"-p:ApplicationId={id}", $"-p:ApplicationTitle={Escape(info.Name)}", $"-p:ApplicationVersion={number}",
            $"-p:ApplicationDisplayVersion={(android ? info.Version : info.Version.Split('-', '+')[0])}", $"-p:MantisOrientation={orientation}",
            .. info.Icon == null ? Array.Empty<string>() : [$"-p:MantisIcon={info.Icon}"],
            .. android ? [$"-p:AndroidPackageFormats={Escape("apk;aab")}"] : Array.Empty<string>(),
            .. android && Environment.GetEnvironmentVariable("ANDROID_HOME") is { Length: > 0 } sdk ? [$"-p:AndroidSdkDirectory={sdk}"] : Array.Empty<string>(),
            .. signing ?? (android ? [] : [.. simulator ? Array.Empty<string>() : ["-p:EnableCodeSigning=false"]])];
        var (status, result, messages) = Hosts.Launch(arguments, token: token);
        if (status != 0)
            throw Phones.Missing(platform, messages + result) is { } missing ? new ArgumentException(missing)
                : new IOException($"Building the {platform} app failed ({status}). {messages} {result}".Trim());

        string parent = Path.GetDirectoryName(destination) ?? throw new ArgumentException("Choose an output directory.");
        Directory.CreateDirectory(parent);
        string stage = Path.Combine(parent, $".mantis-{Guid.NewGuid():N}");
        Directory.CreateDirectory(stage);
        try
        {
            string stem = $"{info.Slug}-{info.Version}", entry;
            string? package = null;
            if (android)
            {
                entry = stem + ".apk";
                package = stem + ".aab";
                File.Copy(Find("*-Signed.apk"), Path.Combine(stage, entry));
                File.Copy(Find("*-Signed.aab"), Path.Combine(stage, package));
            }
            else
            {
                entry = info.FileName + ".app";
                string app = Directory.EnumerateDirectories(built, "*.app", SearchOption.AllDirectories).FirstOrDefault()
                    ?? throw new IOException("The build produced no .app.");
                foreach (string file in Directory.EnumerateFiles(app, "*", SearchOption.AllDirectories))
                {
                    string copy = Path.Combine(stage, entry, Path.GetRelativePath(app, file));
                    Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
                    File.Copy(file, copy);
                }
                if (signing != null)
                {
                    package = stem + ".ipa";
                    File.Copy(Find("*.ipa"), Path.Combine(stage, package));
                }
            }
            var files = Directory.GetFiles(stage, "*", SearchOption.AllDirectories);
            token.ThrowIfCancellationRequested();
            Directory.Move(stage, destination);
            output.WriteLine(new JsonObject
            {
                ["directory"] = destination, ["entry"] = entry, ["package"] = package, ["name"] = info.Name, ["id"] = id,
                ["version"] = info.Version, ["build"] = number, ["targets"] = new JsonArray([.. options.Targets.Select(t => JsonValue.Create(t))]),
                // Android always signs. Without a key of yours it is the debug key of this machine, which no store accepts.
                ["signed"] = signing != null ? "release" : android ? "debug" : "none",
                ["files"] = files.Length, ["bytes"] = new DirectoryInfo(destination).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length),
                ["elapsedMs"] = timer.ElapsedMilliseconds
            }.ToJsonString());
            return 0;
        }
        finally
        {
            if (Directory.Exists(stage)) Directory.Delete(stage, true);
        }

        string Find(string pattern) => Directory.EnumerateFiles(built, pattern, SearchOption.AllDirectories).FirstOrDefault()
            ?? throw new IOException($"The build produced no {pattern}.");
        // MSBuild reads ; and , in a property on the command line as separators, and % as an escape.
        static string Escape(string value) => value.Replace("%", "%25").Replace(";", "%3B").Replace(",", "%2C");
    }

    // The passwords stay in the environment. The tools of the Android SDK read them from there.
    private static string[]? AndroidSigning()
    {
        string? store = Environment.GetEnvironmentVariable("MANTIS_ANDROID_KEYSTORE");
        if (string.IsNullOrEmpty(store)) return null;
        store = Path.GetFullPath(store);
        if (!File.Exists(store)) throw new ArgumentException("MANTIS_ANDROID_KEYSTORE names no file.");
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("MANTIS_ANDROID_STORE_PASSWORD")))
            throw new ArgumentException("Set MANTIS_ANDROID_STORE_PASSWORD for the keystore.");
        string alias = Environment.GetEnvironmentVariable("MANTIS_ANDROID_KEY_ALIAS") is { Length: > 0 } name ? name
            : throw new ArgumentException("Set MANTIS_ANDROID_KEY_ALIAS to the name of the key in the keystore.");
        string key = string.IsNullOrEmpty(Environment.GetEnvironmentVariable("MANTIS_ANDROID_KEY_PASSWORD"))
            ? "MANTIS_ANDROID_STORE_PASSWORD" : "MANTIS_ANDROID_KEY_PASSWORD";
        return ["-p:AndroidKeyStore=true", $"-p:AndroidSigningKeyStore={store}", $"-p:AndroidSigningKeyAlias={alias}",
            "-p:AndroidSigningStorePass=env:MANTIS_ANDROID_STORE_PASSWORD", $"-p:AndroidSigningKeyPass=env:{key}"];
    }

    private static string[]? IosSigning(bool simulator)
    {
        string? identity = Environment.GetEnvironmentVariable("MANTIS_IOS_IDENTITY"), profile = Environment.GetEnvironmentVariable("MANTIS_IOS_PROFILE");
        if (simulator || string.IsNullOrEmpty(identity) && string.IsNullOrEmpty(profile)) return null;
        if (string.IsNullOrEmpty(identity) || string.IsNullOrEmpty(profile))
            throw new ArgumentException("Set both MANTIS_IOS_IDENTITY, the certificate's name in the keychain, and MANTIS_IOS_PROFILE, the name of the provisioning profile.");
        return [$"-p:CodesignKey={identity.Replace(",", "%2C")}", $"-p:CodesignProvision={profile.Replace(",", "%2C")}", "-p:ArchiveOnBuild=true"];
    }

    // One picture of 1024 pixels. Xcode's tools make the other sizes.
    private static void IosIcon(string? icon, string host)
    {
        string catalog = Path.Combine(host, "Assets.xcassets");
        if (Directory.Exists(catalog)) Directory.Delete(catalog, true);
        if (icon == null) return;
        string set = Directory.CreateDirectory(Path.Combine(catalog, "AppIcon.appiconset")).FullName;
        File.Copy(icon, Path.Combine(set, "icon.png"));
        const string Info = "\"info\": { \"author\": \"mantis\", \"version\": 1 }";
        File.WriteAllText(Path.Combine(catalog, "Contents.json"), $"{{ {Info} }}\n");
        File.WriteAllText(Path.Combine(set, "Contents.json"),
            $"{{ \"images\": [ {{ \"filename\": \"icon.png\", \"idiom\": \"universal\", \"platform\": \"ios\", \"size\": \"1024x1024\" }} ], {Info} }}\n");
    }
}
