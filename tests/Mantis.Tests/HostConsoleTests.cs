using System.Diagnostics;
using System.Text;
using Mantis.Cli;
using Xunit;

namespace Mantis.Tests;

public sealed class HostConsoleTests
{
    // Windows gives a pipe the code page of the console. Another character set in the environment does that elsewhere.
    [Fact]
    public async Task RedirectedOutputIsUtf8WithoutAMark()
    {
        var start = new ProcessStartInfo("dotnet", [typeof(Command).Assembly.Location, "--help"])
        {
            RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false
        };
        start.Environment["LC_ALL"] = "en_US.ISO-8859-1";
        using var cli = Process.Start(start)!;
        var errors = cli.StandardError.ReadToEndAsync();
        using var bytes = new MemoryStream();
        await cli.StandardOutput.BaseStream.CopyToAsync(bytes);
        await cli.WaitForExitAsync();
        Assert.True(cli.ExitCode == 0, await errors);
        Assert.True(bytes.ToArray().AsSpan().StartsWith(Encoding.UTF8.GetBytes("Mantis · game")));
    }
}
