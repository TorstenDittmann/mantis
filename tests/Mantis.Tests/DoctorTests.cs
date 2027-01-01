using System.Text.Json.Nodes;
using Mantis.Cli;
using Xunit;

namespace Mantis.Tests;

public sealed class DoctorTests
{
    [Fact]
    public void ExactPackageVersionIsIndependentOfTheWorkingDirectory()
    {
        using var output = new StringWriter();
        Assert.Equal(0, Command.Execute(["--version"], output, TextWriter.Null));
        Assert.Equal(Command.PackageVersion, output.ToString().Trim());
        Assert.DoesNotContain("+", output.ToString());
    }

    [Fact]
    public void ExplicitProjectIsInspectedWithoutBuildingEvenBrokenCode()
    {
        var directory = Directory.CreateTempSubdirectory("mantis-private-");
        try
        {
            using var output = new StringWriter();
            string project = Path.Combine(directory.FullName, "Game.csproj");
            File.WriteAllText(project, "<deliberately-invalid");
            Assert.Equal(0, Command.Execute(["doctor", "--project", directory.FullName, "--json"], output, TextWriter.Null));
            var info = JsonNode.Parse(output.ToString())!;
            Assert.Equal("explicit", (string?)info["project"]!["selection"]);
            Assert.True((bool)info["project"]!["found"]!);
            Assert.DoesNotContain(directory.Name, output.ToString());
            Assert.Equal(project, Assert.Single(Directory.GetFileSystemEntries(directory.FullName)));
        }
        finally { directory.Delete(true); }
    }

    [Fact]
    public void APhoneIsATargetOnlyWhereItCanBeBuilt()
    {
        using var output = new StringWriter();
        Command.Execute(["doctor", "--json"], output, TextWriter.Null);
        var info = JsonNode.Parse(output.ToString())!;
        foreach (string phone in (string[])["android", "ios"])
            Assert.NotEqual((bool)info["targets"]![phone]!, info["missing"]!.AsObject().ContainsKey(phone));
        if (!OperatingSystem.IsMacOS()) Assert.Contains("Mac with Xcode", (string?)info["missing"]!["ios"]);
    }

    [Fact]
    public void UnknownOptionDoesNotCreateAProject()
    {
        using var output = new StringWriter();
        Assert.Equal(2, Command.Execute(["doctor", "--build"], output, TextWriter.Null));
        Assert.Empty(output.ToString());
    }
}
