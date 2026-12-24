#:project ../../../src/Mantis.Rendering/Mantis.Rendering.csproj
#:property PublishAot=false
// dotnet run samples/Spanbreaker/Web/release.cs -- OUT
// Build the page that players get, with `mantis export web --player`, smaller textures and the title's font.
// Needs the wasm-tools workload.
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;

const int Pixels = 1024;
if (args.Length != 1) throw new ArgumentException("Supply an output directory.");
string site = Path.GetFullPath(args[0]), web = Path.GetDirectoryName(Here())!, race = Path.GetDirectoryName(web)!, root = Path.GetFullPath(Path.Combine(race, "../.."));
if (Directory.Exists(site)) throw new InvalidOperationException("Choose a new output directory.");
string slim = Directory.CreateTempSubdirectory("spanbreaker-").FullName;
try
{
    // Two thirds of the download is the largest level of nine textures.
    string film = Path.Combine(root, "samples/BridgeWakes/Assets");
    foreach (string file in Directory.GetFiles(film, "*", SearchOption.AllDirectories))
    {
        string copy = Path.Combine(slim, Path.GetRelativePath(film, file));
        Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
        if (file.EndsWith(".mtex", StringComparison.Ordinal))
        {
            using var input = File.OpenRead(file);
            var source = PreparedTexture.Load(input);
            int skip = 0;
            while (Math.Max(source.Width, source.Height) >> skip > Pixels) skip++;
            if (skip > 0)
            {
                int w = source.Width >> skip, h = source.Height >> skip;
                using var output = File.Create(copy);
                new PreparedTexture(w, h, source.Role, source.Anisotropy,
                    [.. source.Chains.Select(c => new TextureChain(c.Format, w, h, c.Data[c.Offset(skip)..]))]).Save(output);
                continue;
            }
        }
        File.Copy(file, copy);
    }
    var start = new ProcessStartInfo(Environment.ProcessPath is { } host && Path.GetFileNameWithoutExtension(host) == "dotnet" ? host : "dotnet") { WorkingDirectory = root };
    foreach (string a in new[] { "run", "--project", "src/Mantis.Cli", "-c", "Release", "--", "export", "web", "--player", "--project", race, "--out", site, "--aot" })
        start.ArgumentList.Add(a);
    start.Environment["FilmAssets"] = slim;
    using var export = Process.Start(start)!;
    export.WaitForExit();
    if (export.ExitCode != 0) throw new InvalidOperationException("The web export failed.");
}
finally { Directory.Delete(slim, true); }

// The title's font and the notes on the art. The export brings the page and the font's license.
File.Copy(Path.Combine(race, "Art/ChakraPetch-BoldItalic.ttf"), Path.Combine(site, "title.ttf"));
File.Copy(Path.Combine(race, "CREDITS.md"), Path.Combine(site, "CREDITS.txt"));
File.Copy(Path.Combine(root, "samples/BridgeWakes/CREDITS.md"), Path.Combine(site, "CREDITS-film.txt"));
Console.WriteLine($"{site}: {Directory.GetFiles(site, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length) / 1e6:0} MB");

static string Here([CallerFilePath] string path = "") => path;
