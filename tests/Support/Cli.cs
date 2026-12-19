using System.Diagnostics;
using System.Text.Json.Nodes;

namespace Mantis.TestSupport;

/// <summary>Run the built mantis CLI from the repository root.</summary>
public static class Cli
{
    public static JsonNode Json(params string[] args) => JsonNode.Parse(Output(args))!;

    public static JsonNode Json(TimeSpan timeout, params string[] args) => JsonNode.Parse(Output(timeout, args))!;

    public static string Output(params string[] args) => Output(TimeSpan.FromSeconds(240), args);

    public static string Output(TimeSpan timeout, params string[] args)
    {
        var start = new ProcessStartInfo("dotnet", [Repo.Cli, .. args])
        {
            WorkingDirectory = Repo.Root,
            RedirectStandardOutput = true,
        };
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        if (!process.WaitForExit(timeout))
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException($"mantis {string.Join(' ', args)} timed out");
        }
        Check.That(process.ExitCode == 0, $"mantis {string.Join(' ', args)} exited with {process.ExitCode}");
        return output.Result;
    }

    /// <summary>The exit code and both output streams of one CLI run, with optional environment overrides.</summary>
    public static (int ExitCode, string Output, string Error) Run(IReadOnlyDictionary<string, string>? environment, params string[] args) =>
        Run(TimeSpan.FromSeconds(240), environment, args);

    /// <summary>The same, with a time limit for commands that build a project.</summary>
    public static (int ExitCode, string Output, string Error) Run(TimeSpan timeout, IReadOnlyDictionary<string, string>? environment, params string[] args)
    {
        var start = new ProcessStartInfo("dotnet", [Repo.Cli, .. args])
        {
            WorkingDirectory = Repo.Root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var name in new[] { "MSBuildExtensionsPath", "MSBuildSDKsPath", "MSBUILD_EXE_PATH", "MSBuildLoadMicrosoftTargetsReadOnly" })
            start.Environment.Remove(name);
        foreach (var (key, value) in environment ?? new Dictionary<string, string>())
            start.Environment[key] = value;
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(timeout))
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException($"mantis {string.Join(' ', args)} timed out");
        }
        return (process.ExitCode, output.Result, error.Result);
    }
}
