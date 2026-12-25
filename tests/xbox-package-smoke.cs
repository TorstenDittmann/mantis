// Export a new game for the Xbox app on PC, check its MicrosoftGame.config against the schema in Microsoft's Game
// Development Kit (GDK), and on Windows let the exported script pack it with the GDK's makepkg, which also validates
// the package. Downloads the public GDK from NuGet (180 MB) and checks its hash. Does not install the package.
// Usage: dotnet run tests/xbox-package-smoke.cs
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using System.Xml.Schema;
using Mantis.TestSupport;

const string Version = "2610.0.9661", Hash = "108cb13d52d8f15fb8772b11a83b265e2be85fb8beee1a62e656d92954b81105";

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("Mantis xbox ");
    string work = scratch.Path, project = Path.Combine(work, "Lantern Run");
    void Mantis(params object[] arguments)
    {
        var result = Command.Run("dotnet", [Repo.Cli, .. arguments], work, timeout: TimeSpan.FromMinutes(10), unset: ["MANTIS_ROOT"]);
        Check.That(result.Code == 0, (string.Join(' ', arguments), result.Code, result.Output, result.Error));
    }
    var gdk = Gdk(work);
    Mantis("new", project);
    var pixels = new byte[512 * 512 * 4];
    pixels.AsSpan().Fill(200);
    File.WriteAllBytes(Path.Combine(project, "icon.png"), PngWriter.Encode(512, 512, pixels));
    string csproj = Path.Combine(project, "Game.csproj");
    File.WriteAllText(csproj, File.ReadAllText(csproj).Replace("</PropertyGroup>",
        "<Version>1.2.3</Version><MantisIcon>icon.png</MantisIcon></PropertyGroup>"));
    string output = Path.Combine(work, "out");
    Mantis("export", "desktop", "--project", project, "--out", output, "--target", "xbox-pc");

    string kit = await gdk, target = Path.Combine(output, "xbox-pc"), game = Path.Combine(target, "game");
    Check.That(File.Exists(Path.Combine(game, "Lantern Run.exe")) && File.Exists(Path.Combine(game, "runtimes/win-x64/native/wgpu_native.dll")));
    var schemas = new XmlSchemaSet();
    schemas.Add(null, Path.Combine(kit, "bin", "GameConfigSchema.xsd"));
    XDocument.Load(Path.Combine(game, "MicrosoftGame.config")).Validate(schemas, (_, e) => throw new InvalidDataException(e.Message));
    Console.WriteLine("MicrosoftGame.config matches the GDK's schema.");

    if (!OperatingSystem.IsWindows())
    {
        Console.WriteLine("Skipped packing: makepkg runs on Windows.");
        return;
    }
    Environment.SetEnvironmentVariable("GameDK", kit);
    var pack = Command.Run("cmd.exe", ["/d", "/c", Path.Combine(target, "package.cmd")], work, timeout: TimeSpan.FromMinutes(5));
    Console.WriteLine(pack.Output + pack.Error);
    string package = Path.Combine(target, "package");
    string[] files = Directory.Exists(package) ? Directory.GetFiles(package).Select(f => Path.GetFileName(f)!).ToArray() : [];
    Check.That(pack.Code == 0 && files.Count(f => f.EndsWith(".msixvc")) == 1, (pack.Code, string.Join(", ", files)));
    foreach (string log in Directory.GetFiles(package, "Validator*.xml"))
        foreach (var failure in XDocument.Load(log).Descendants().Where(e => e.Name.LocalName is "failure" or "warning"))
            Console.WriteLine($"{failure.Name.LocalName}: {failure.Value.Trim()}");
    Console.WriteLine($"Packed {string.Join(", ", files)}.");
});

static async Task<string> Gdk(string work)
{
    using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
    byte[] bytes = await http.GetByteArrayAsync(
        $"https://api.nuget.org/v3-flatcontainer/microsoft.gdk.core/{Version}/microsoft.gdk.core.{Version}.nupkg");
    Check.Equal(Hash, Convert.ToHexStringLower(SHA256.HashData(bytes)));
    string folder = Path.Combine(work, "gdk");
    using var zip = new ZipArchive(new MemoryStream(bytes));
    foreach (var entry in zip.Entries.Where(e => e.FullName.StartsWith("native/bin/", StringComparison.Ordinal) && e.Name.Length > 0))
    {
        string file = Path.GetFullPath(Path.Combine(folder, entry.FullName));
        Check.That(file.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.Ordinal), entry.FullName);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        entry.ExtractToFile(file);
    }
    return Path.Combine(folder, "native");
}
