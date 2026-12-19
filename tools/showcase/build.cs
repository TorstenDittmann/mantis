// Export the Mantis examples and their shared arcade into one static site.
// Usage: dotnet run tools/showcase/build.cs -- [--out DIR] [--cli mantis.dll] [--without-gate]
// --out is a new directory for the site (default artifacts/showcase). --without-gate includes only Breakwater and Starfall.
using System.Diagnostics;
using System.Runtime.CompilerServices;

var here = Path.GetDirectoryName(ThisFile())!;
var root = Path.GetFullPath(Path.Combine(here, "..", ".."));
var framework = System.Xml.Linq.XDocument.Load(Path.Combine(root, "Directory.Build.props")).Descendants("TargetFramework").First().Value;
var output = Path.Combine(root, "artifacts", "showcase");
var cli = Path.Combine(root, "src", "Mantis.Cli", "bin", "Release", framework, "mantis.dll");
var gate = true;
for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--out" when i + 1 < args.Length: output = Path.GetFullPath(args[++i]); break;
        case "--cli" when i + 1 < args.Length: cli = Path.GetFullPath(args[++i]); break;
        case "--without-gate": gate = false; break;
        default:
            Console.Error.WriteLine("Usage: dotnet run tools/showcase/build.cs -- [--out DIR] [--cli mantis.dll] [--without-gate]");
            return 2;
    }
}
var games = new List<(string Slug, string? Project)> { ("breakwater", "Breakwater"), ("starfall", "Starfall") };
if (gate)
    games.Add(("locked-gate", null));

if (Path.Exists(output))
    return Fail($"Choose a new --out directory. {output} already exists.");
if (!File.Exists(cli))
    return Fail("Build the CLI first with dotnet build src/Mantis.Cli -c Release");
foreach (var (slug, _) in games)
{
    var poster = Path.Combine(root, "docs", slug + ".png");
    if (!File.Exists(poster))
        return Fail($"Missing screenshot: {poster}");
}

var parent = Path.GetDirectoryName(output)!;
Directory.CreateDirectory(parent);
var staging = Path.Combine(parent, "." + Path.GetFileName(output) + "-" + Guid.NewGuid().ToString("N")[..8]);
var site = Path.Combine(staging, "site");
Directory.CreateDirectory(site);
try
{
    foreach (var (slug, project) in games)
    {
        Console.WriteLine($"Exporting {project ?? "The Locked Gate"}…");
        List<string> command = [cli, "export", "web", "--out", Path.Combine(site, slug)];
        if (project is not null)
            command.AddRange(["--project", Path.Combine(root, "samples", project)]);
        var start = new ProcessStartInfo("dotnet", command) { WorkingDirectory = root, RedirectStandardOutput = true };
        foreach (var name in new[] { "MSBuildExtensionsPath", "MSBuildSDKsPath", "MSBUILD_EXE_PATH", "MSBuildLoadMicrosoftTargetsReadOnly" })
            start.Environment.Remove(name);
        using (var process = Process.Start(start)!)
        {
            process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode != 0)
                return Fail($"Exporting {slug} failed with exit code {process.ExitCode}.");
        }
        if (!File.Exists(Path.Combine(site, slug, "index.html")))
            return Fail($"No web entry point for {slug}.");
        File.Copy(Path.Combine(root, "docs", slug + ".png"), Path.Combine(site, slug + ".png"));
    }
    var template = File.ReadAllText(Path.Combine(here, "index.html"));
    File.WriteAllText(Path.Combine(site, "index.html"), template.Replace("{games}", string.Join(' ', games.Select(g => g.Slug))));
    foreach (var asset in new[] { "arcade.css", "arcade.js" })
        File.Copy(Path.Combine(here, asset), Path.Combine(site, asset));
    Directory.Move(site, output);
}
finally
{
    Directory.Delete(staging, recursive: true);
}
Console.WriteLine($"Arcade ready in {output}");
return 0;

static int Fail(string message)
{
    Console.Error.WriteLine(message);
    return 1;
}

static string ThisFile([CallerFilePath] string path = "") => path;
