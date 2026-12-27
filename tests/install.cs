// Install published releases with install.sh or install.ps1, and with mise, the way a new
// user does: in an empty home folder, from GitHub. It needs a network. Set GITHUB_TOKEN if the API limits your address.
// Usage: dotnet run tests/install.cs -- [--mise]
//   --mise  also install through mise, which has to be on the PATH
// On Windows this changes the PATH of the current account, so it only runs there in CI.
// CI headless -- --mise: Install the newest release with install.sh and with mise
#:project Support/Mantis.TestSupport.csproj
#:project ../tools/Support/Mantis.Tools.csproj
#:property PublishAot=false
using System.Text.RegularExpressions;
using Mantis.TestSupport;
using Mantis.Tools;

// Two published betas. The newer one has two digits, so sorting versions as text would put beta.9 above it.
const string Old = "0.4.0-beta.12", Pinned = "0.4.0-beta.13";
// These kits have no bin folder, so mise needs more than the line in the guide.
const string MiseConfig = $$$"""
    [tools]
    dotnet = "11"

    [tools."github:TorstenDittmann/mantis"]
    version = "{{{Pinned}}}"
    prerelease = true
    version_order = "semver"
    strip_components = 1
    bin_path = "bin"
    depends = ["dotnet"]
    postinstall = '''{% if os() == "windows" %}{% set kit = "%MISE_TOOL_INSTALL_PATH%" %}{% else %}{% set kit = "$MISE_TOOL_INSTALL_PATH" %}{% endif %}dotnet tool install Mantis.Cli.Local --prerelease --source "{{ kit }}/packages" --tool-path "{{ kit }}/bin"'''
    """;

return await Check.Run(() =>
{
    bool windows = OperatingSystem.IsWindows(), ci = Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true";
    Check.That(!windows || ci, "This would change the PATH of your account. It only runs in CI on Windows.");
    var guide = File.ReadAllText(Path.Combine(Repo.Root, "docs", "install.md")).ReplaceLineEndings("\n");
    string Block(string heading, string language) =>
        Regex.Match(guide, $@"\n### {heading}\n.*?\n```{language}\n(.*?)\n```", RegexOptions.Singleline) is { Success: true } match
            ? match.Groups[1].Value : throw new CheckFailed($"docs/install.md has no {language} block under {heading}");

    // The website shows the same prompt from a template literal.
    var site = File.ReadAllText(Path.Combine(Repo.Root, "website", "src", "lib", "site.ts")).ReplaceLineEndings("\n");
    Check.Equal(Block("Let an agent set it up", "text"),
        Regex.Match(site, @"setupPrompt = `((?:\\.|[^`\\])*)`", RegexOptions.Singleline).Groups[1].Value.Replace("\\`", "`"));

    using var scratch = new RenderProbe.Scratch("mantis install "); // With a space, as in many Windows account names.
    var home = Directory.CreateDirectory(Path.Combine(Paths.Real(scratch.Path), "home")).FullName;
    var tools = Path.Combine(home, ".dotnet", "tools");
    var mantis = Path.Combine(tools, windows ? "mantis.exe" : "mantis");
    // A global.json for an SDK that nobody has must not matter in the folder where someone runs the script.
    var folder = Directory.CreateDirectory(Path.Combine(home, "somewhere")).FullName;
    File.WriteAllText(Path.Combine(folder, "global.json"), """{ "sdk": { "version": "1.0.0", "rollForward": "disable" } }""");

    var environment = new Dictionary<string, string>
    {
        ["HOME"] = home, ["USERPROFILE"] = home, ["DOTNET_CLI_HOME"] = home, ["SHELL"] = "/bin/zsh",
        ["DOTNET_NOLOGO"] = "1", ["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1", ["DOTNET_GENERATE_ASPNET_CERTIFICATE"] = "false",
        // A build server would outlive the test and keep Windows from deleting the .NET that mise put into this folder.
        ["MSBUILDDISABLENODEREUSE"] = "1", ["DOTNET_CLI_USE_MSBUILD_SERVER"] = "0", ["UseSharedCompilation"] = "false",
    };
    string[] unset = ["MANTIS_ROOT", "MANTIS_VERSION", "MANTIS_NO_PATH", "ZDOTDIR"];
    string Run(string directory, string file, string[] command, params (string Key, string Value)[] changes)
    {
        var all = new Dictionary<string, string>(environment);
        foreach (var (key, value) in changes) all[key] = value;
        var (code, output, error) = Command.Run(file, command, directory, all, timeout: TimeSpan.FromMinutes(5), unset: [.. unset.Where(k => !all.ContainsKey(k))]);
        Check.That(code == 0, $"{file} {string.Join(' ', command)} exited {code}\n{output}\n{error}");
        return (output + error).Trim();
    }
    void Plays(string directory, string file, params string[] prefix)
    {
        Run(directory, file, [.. prefix, "new", "Tidepool"]);
        var result = Run(directory, file, [.. prefix, "run", "--project", "Tidepool", "--verify", "--expect-complete"]);
        Check.That(result.Contains("\"verified\":true"), result);
    }

    // Windows still ships 5.1, and PowerShell 7 comes from the store. iex is what the documented command uses.
    var script = Path.Combine(Repo.Root, windows ? "install.ps1" : "install.sh");
    // The PATH of the account as the registry holds it, with variables such as %USERPROFILE% unexpanded.
    string AccountPath() => Run(home, "powershell", ["-NoProfile", "-Command", "(Get-Item HKCU:\\Environment).GetValue('Path', '', 'DoNotExpandEnvironmentNames')"]);
    if (windows)
        // GitHub's machines have %USERPROFILE%\.dotnet\tools on the PATH already, which must not stand for the folder of this test.
        environment["USERPROFILE"] = Directory.CreateDirectory(Path.Combine(home, "profile")).FullName;
    var before = windows ? AccountPath() : "";
    foreach (var shell in windows ? new[] { "powershell", "pwsh" } : ["sh"])
    {
        string Install(string directory, params (string, string)[] changes) => windows
            ? Run(directory, shell, ["-NoProfile", "-ExecutionPolicy", "Bypass", "-Command", $"Get-Content -Raw '{script}' | Invoke-Expression"], changes)
            : Run(directory, shell, ["-c", $"cat '{script}' | {shell}"], changes);

        var output = Install(folder, ("MANTIS_VERSION", "v" + Old));
        Check.That(output.Contains($"Installed Mantis {Old}"), output);
        Check.Equal(Old, Run(home, mantis, ["--version"]));

        output = Install(folder);
        var newest = Run(home, mantis, ["--version"]);
        Console.WriteLine($"{shell}: updated {Old} to {newest}");
        Check.That(output.Contains($"Installed Mantis {newest}"), output);
        Check.That(!newest.StartsWith("0.4.0-beta.") || int.Parse(newest["0.4.0-beta.".Length..]) >= 13, newest);

        // Installing twice must not add the folder twice.
        if (windows)
        {
            var path = AccountPath();
            Check.That(path.Split(';').Count(entry => entry.TrimEnd('\\') == tools) == 1, $"{tools} should be there once: {path}");
            Check.That(path.StartsWith(before.TrimEnd(';')), $"The PATH was {before} and is {path}");
        }
        else
        {
            var profile = File.ReadAllText(Path.Combine(home, ".zshrc"));
            Check.Equal(1, Regex.Count(profile, Regex.Escape($"export PATH=\"$PATH:{tools}\"")));
            Check.Equal(newest, Run(home, "sh", ["-c", ". \"$HOME/.zshrc\"; mantis --version"]));
        }
    }
    Plays(home, mantis);

    // The commands in the bin folder of a kit, which mise puts on the PATH, with the tool that was just installed.
    var kit = Path.Combine(home, "kit");
    var package = Directory.GetFiles(Path.Combine(tools, ".store"), "*.nupkg", SearchOption.AllDirectories)[0];
    foreach (var (name, data) in Release.Unpacked(File.ReadAllBytes(package))
        .Concat(Release.Launchers.Select(file => (file.Key, System.Text.Encoding.UTF8.GetBytes(file.Value)))))
    {
        var path = Path.Combine(kit, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, data);
    }
    var command = Path.Combine(kit, "bin", windows ? "mantis.cmd" : "mantis");
    if (!windows)
    {
        File.SetUnixFileMode(command, (UnixFileMode)0b111_101_101);
        // Also through a link in another folder.
        command = File.CreateSymbolicLink(Path.Combine(home, "linked"), Path.Combine("kit", "bin", "mantis")).FullName;
    }
    Plays(Directory.CreateDirectory(Path.Combine(home, "from kit")).FullName, command);

    if (args.Contains("--mise"))
    {
        var game = Directory.CreateDirectory(Path.Combine(home, "mise game")).FullName;
        File.WriteAllText(Path.Combine(game, "mise.toml"), MiseConfig);
        // mise keeps its downloads of .NET, so the folders of the account stay in use, but not its settings.
        environment["MISE_GLOBAL_CONFIG_FILE"] = Path.Combine(home, "none.toml");
        environment["MISE_TRUSTED_CONFIG_PATHS"] = game;
        environment["MISE_YES"] = "1";
        environment["MISE_DATA_DIR"] = Path.Combine(home, "mise data");
        environment["MISE_CACHE_DIR"] = Path.Combine(home, "mise cache");
        environment["MISE_STATE_DIR"] = Path.Combine(home, "mise state");
        environment["MISE_DOTNET_ROOT"] = Path.Combine(home, "mise dotnet");
        Run(game, "mise", ["install"]);
        Check.Equal(Pinned, Run(game, "mise", ["exec", "--", "mantis", "--version"]).Split('\n')[^1].Trim());
        Plays(game, "mise", "exec", "--", "mantis");
        Console.WriteLine($"mise: installed {Pinned}");
    }
    Console.WriteLine("Install checks passed.");
    return Task.CompletedTask;
});
