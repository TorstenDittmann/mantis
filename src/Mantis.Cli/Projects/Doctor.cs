using System.Runtime.InteropServices;
using System.Text.Json;
using System.Xml;

namespace Mantis.Cli;

/// <summary>Check the same SDK selection as a build, without creating a host or evaluating project code.</summary>
internal static class Doctor
{
    private sealed record Issue(string Code, string Action);

    internal static int Execute(string? path, bool discover, bool json, TextWriter output, CancellationToken token)
    {
        string selection = path != null ? "explicit" :
            discover && File.Exists("Game.csproj") ? "current" : "none";
        var issues = new List<Issue>();
        string? sdk = ProbeDotnet(token);
        if (sdk == null)
            issues.Add(new("dotnet.missing", "Install the .NET 11 SDK, check PATH and global.json, then run dotnet --version."));
        else if (Version.Parse(sdk).Major != 11)
            issues.Add(new("dotnet.unsupported", "Select a stable .NET 11 SDK with global.json in the launch directory."));

        bool configured = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("MANTIS_ROOT"));
        bool found = selection != "none" && File.Exists(Path.Combine(path ?? ".", "Game.csproj"));
        if (selection != "none" && !found)
            issues.Add(new("project.missing", "Use --project with a directory containing Game.csproj, or create a game with mantis new."));

        string? root = null;
        try { root = GameProject.FindEngine(path ?? Directory.GetCurrentDirectory()); }
        catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException or XmlException)
        {
            // Keep paths, local project contents and exception text out of shared diagnostics.
            issues.Add(configured
                ? new("engine.override", "Unset MANTIS_ROOT or point it to a complete Mantis checkout. Restart MCP after environment changes.")
                : new("engine.missing", "Reinstall the Mantis tool or set MANTIS_ROOT to a complete checkout."));
        }

        string engine = root == null ? "unavailable" : configured ? "override" :
            root == InstalledSdk.Source ? "package" : "checkout";
        bool Has(string file) => root != null && File.Exists(Path.Combine(root, file));
        bool core = Has("src/Mantis.Game/Mantis.Game.csproj") && Has("src/Mantis.Core/Mantis.Core.csproj")
            && Has("src/Mantis.Rendering/Mantis.Rendering.csproj") && Has("src/Mantis.Headless/Mantis.Headless.csproj")
            && Has("templates/hosts/headless/Headless.csproj") && Has("templates/hosts/headless/Program.cs");
        bool starter = Has("templates/game/Game.csproj") && Has("templates/game/Game.cs")
            && Has("templates/game/Assets/manifest.json")
            && GameProject.Templates.Skip(1).All(name => Has($"templates/{name}/Game.cs")
                && GameProject.TemplateFiles(Path.Combine(root!, "templates"), name).All(file => File.Exists(file.From)));
        if (root != null && (!core || !starter))
            issues.Add(new("engine.incomplete", "Restore the engine sources and game templates or reinstall the tool."));
        bool ready = issues.Count == 0;
        bool web = core && Has("templates/hosts/web/Web.csproj") && Has("templates/hosts/web/Program.cs")
            && Has("src/Mantis.Web/WebRenderer.cs") && Has("src/Mantis.Web/wwwroot/webgpu.js")
            && Has("src/Mantis.Graphics/Mantis.Graphics.csproj") && Has("src/Mantis.Gpu/Browser/gpu.js");
        bool desktop = core && Has("templates/hosts/desktop/Desktop.csproj") && Has("templates/hosts/desktop/Program.cs")
            && Has("src/Mantis.Native/Mantis.Native.csproj");
        bool phone = core && Has("src/Mantis.Platform/Mobile/Phone.cs") && Has("src/Mantis.Gpu/Mantis.Gpu.Phone.targets");
        bool android = phone && Has("templates/hosts/android/Android.csproj") && Has("templates/hosts/android/MainActivity.cs");
        bool ios = phone && Has("templates/hosts/ios/iOS.csproj") && Has("templates/hosts/ios/App.cs") && Has("templates/hosts/ios/Info.plist");
        // Files alone do not make an app. Say what this computer lacks, before an export finds out after a long build.
        var missing = new SortedDictionary<string, string>(StringComparer.Ordinal);
        string[] workloads = sdk != null && (android || ios) ? Workloads(token) : [];
        if (android && !workloads.Any(w => w is "android" or "maui" or "maui-android" or "maui-mobile"))
            missing["android"] = "Run dotnet workload install android. It also needs the Android SDK and a JDK.";
        if (ios && !OperatingSystem.IsMacOS())
            missing["ios"] = "iOS apps need a Mac with Xcode. A GitHub Actions macOS runner also works, see mantis docs phones.";
        else if (ios && !workloads.Any(w => w is "ios" or "maui" or "maui-ios" or "maui-mobile"))
            missing["ios"] = "Install Xcode and run dotnet workload install ios.";
        android &= !missing.ContainsKey("android");
        ios &= !missing.ContainsKey("ios");
        string os = OperatingSystem.IsLinux() ? "linux" : OperatingSystem.IsWindows() ? "windows" :
            OperatingSystem.IsMacOS() ? "macos" : "other";
        string arch = RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant();
        string graphics = OperatingSystem.IsMacOS() ? "Metal" : "Vulkan";
        const string Browser = "Serve over HTTPS or localhost and review in a browser with WebGPU.";
        var report = new
        {
            format = "mantis.doctor/1", version = Command.PackageVersion, ready, engine,
            system = new { os, arch },
            dotnet = new { sdk, runtime = Environment.Version.ToString() },
            project = new { selection, found },
            targets = new { headless = core, web, desktop, android, ios },
            missing,
            optional = new
            {
                browser = Browser, graphics = $"Native rendering needs {graphics}. Device access was not tested.",
                scultaConfigured = File.Exists(Environment.GetEnvironmentVariable("MANTIS_SCULTA"))
            },
            issues
        };
        if (json) output.WriteLine(JsonSerializer.Serialize(report, Command.Json));
        else
        {
            output.WriteLine($"Mantis {report.version} ({engine}) on {os} {arch}");
            output.WriteLine($".NET SDK {sdk ?? "unavailable"} · runtime {report.dotnet.runtime} · project {selection}");
            output.WriteLine($"Can build · headless {core} · web {web} · desktop {desktop} · android {android} · ios {ios}");
            foreach (var (target, action) in missing) output.WriteLine($"No {target} · {action}");
            foreach (var issue in issues) output.WriteLine($"{issue.Code} · {issue.Action}");
            output.WriteLine(ready ? "Headless prerequisites passed." : "Fix the issues above and run mantis doctor again.");
            output.WriteLine($"{Browser} {report.optional.graphics}");
        }
        return ready ? 0 : 1;
    }

    private static string[] Workloads(CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        try
        {
            // A table with the ID in the first column.
            return [.. Hosts.Launch(["workload", "list"], token: timeout.Token).Output.Split('\n').Select(line => line.Split(' ')[0].Trim())];
        }
        catch (IOException) { }
        catch (OperationCanceledException) when (!token.IsCancellationRequested) { }
        return [];
    }

    private static string? ProbeDotnet(CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        try
        {
            // Use the same working directory and dotnet resolution as Hosts.Dotnet.
            var (exit, stdout, _) = Hosts.Launch(["--version"], token: timeout.Token);
            if (exit == 0 && Version.TryParse(stdout.Trim(), out var version) && version.Build >= 0)
                return version.ToString();
        }
        catch (IOException) { }
        catch (OperationCanceledException) when (!token.IsCancellationRequested) { }
        return null;
    }
}
