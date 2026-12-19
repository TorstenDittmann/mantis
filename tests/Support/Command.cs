using System.Diagnostics;

namespace Mantis.TestSupport;

/// <summary>Run a program and collect its exit code and output.</summary>
public static class Command
{
    /// <summary>
    /// Run file with args in a working directory, with optional environment overrides and standard input. MSBuild
    /// settings that <c>dotnet run</c> passes to scripts are removed, so nested builds choose their own, and so are
    /// the variables named in unset.
    /// </summary>
    public static (int Code, string Output, string Error) Run(string file, IEnumerable<object> args, string? workingDirectory = null,
        IReadOnlyDictionary<string, string>? environment = null, string? input = null, TimeSpan? timeout = null,
        IEnumerable<string>? unset = null)
    {
        var start = new ProcessStartInfo(file, args.Select(a => a.ToString()!))
        {
            WorkingDirectory = workingDirectory ?? Repo.Root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
        };
        foreach (var name in new[] { "MSBuildExtensionsPath", "MSBuildSDKsPath", "MSBUILD_EXE_PATH", "MSBuildLoadMicrosoftTargetsReadOnly" })
            start.Environment.Remove(name);
        foreach (var name in unset ?? [])
            start.Environment.Remove(name);
        foreach (var (key, value) in environment ?? new Dictionary<string, string>())
            start.Environment[key] = value;
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        if (input is not null)
            process.StandardInput.Write(input);
        process.StandardInput.Close();
        if (!process.WaitForExit(timeout ?? TimeSpan.FromSeconds(600)))
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException($"{file} {string.Join(' ', args)} timed out");
        }
        return (process.ExitCode, output.Result, error.Result);
    }
}
