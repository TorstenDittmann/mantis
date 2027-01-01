// Stage an exported site under a unique path for CDNs that share caches across domains.
// Usage: dotnet run tools/stage-web.cs -- SOURCE OUTPUT
// SOURCE is a directory created by mantis export web. OUTPUT is a new directory outside it.
using System.Security.Cryptography;
using System.Text;

if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: dotnet run tools/stage-web.cs -- SOURCE OUTPUT");
    return 2;
}
try
{
    Stage(Path.GetFullPath(args[0]), Path.GetFullPath(args[1]));
    return 0;
}
catch (InvalidDataException error)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}

static bool Link(string path) => new FileInfo(path).LinkTarget is not null || new DirectoryInfo(path).LinkTarget is not null;

static void Stage(string source, string output)
{
    if (!Directory.Exists(source) || Link(source))
        throw new InvalidDataException("Expected a directory created by mantis export web.");
    var real = Path.GetFullPath(new DirectoryInfo(source).ResolveLinkTarget(true)?.FullName ?? source).TrimEnd(Path.DirectorySeparatorChar);
    if (Path.Exists(output) || Link(output) || (output + Path.DirectorySeparatorChar).StartsWith(real + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        throw new InvalidDataException("Choose a new directory outside the export.");
    // Only include known public files from an export, even if the directory has other neighbors.
    List<string> assets = ["index.html", "main.js", "style.css", "webgpu.js", "gpu.js", "layout.js", "assets.js", "textures.js", "commands.js", "page.js",
        "MIT.txt", "brotli.txt", "webgpu-headers.txt", "DOTNET.txt", "THIRD-PARTY-NOTICES.txt"];
    // Exports from before shader primitives have no vGPU notice.
    if (File.Exists(Path.Combine(source, "vgpu.txt"))) assets.Add("vgpu.txt");
    var framework = Path.Combine(source, "_framework");
    if (Link(framework) || !File.Exists(Path.Combine(framework, "dotnet.js")))
        throw new InvalidDataException("Missing .NET WebAssembly runtime.");
    assets.AddRange(Directory.GetFileSystemEntries(framework).Select(Path.GetFileName).Order(StringComparer.Ordinal)
        .Where(n => Path.GetExtension(n) is ".js" or ".wasm" or ".dat" or ".json").Select(n => "_framework/" + n));
    var entries = new List<(string Name, byte[] Data)>();
    using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    foreach (var name in assets)
    {
        var file = Path.Combine(source, name);
        if (!File.Exists(file) || Link(file))
            throw new InvalidDataException($"Expected regular export file {name}");
        var data = File.ReadAllBytes(file);
        digest.AppendData([.. Encoding.UTF8.GetBytes(name), 0, .. SHA256.HashData(data)]);
        entries.Add((name, data));
    }
    // Asset files are named by their content and belong to the page. Beside it, every build shares those that did not change.
    var separate = Path.Combine(source, "assets");
    string[] shared = !Directory.Exists(separate) ? [] : [.. Directory.GetFileSystemEntries(separate).Order(StringComparer.Ordinal)];
    if (Link(separate) || shared.Any(Link)) throw new InvalidDataException("Expected regular asset files.");
    if (shared.Any(f => Path.GetExtension(f) is not (".bin" or ".json")))
        throw new InvalidDataException("Asset packs keep their names between builds. Export with --assets files.");
    var prefix = "build-" + Convert.ToHexStringLower(digest.GetHashAndReset())[..24];
    var html = Encoding.UTF8.GetString(entries[0].Data);
    if (html.Contains("name=\"mantis-page\"")) throw new InvalidDataException("An export with --player can hold files of its own. Upload it as it is.");
    if (!html.Contains("content=\"Mantis.Web\"") || !html.Contains("src=\"./main.js\"") || !html.Contains("href=\"./style.css\""))
        throw new InvalidDataException("Unexpected Mantis entry page.");
    // Keep links, query strings and browser history at the root. ES module imports
    // resolve relative to their versioned parent, including the .NET boot manifest.
    html = html.Replace("src=\"./main.js\"", $"src=\"./{prefix}/main.js\"").Replace("href=\"./style.css\"", $"href=\"./{prefix}/style.css\"")
        .Replace("rel=\"modulepreload\" href=\"./", $"rel=\"modulepreload\" href=\"./{prefix}/");
    var parent = Path.GetDirectoryName(output)!;
    Directory.CreateDirectory(parent);
    var staging = Path.Combine(parent, "." + Path.GetFileName(output) + "-" + Guid.NewGuid().ToString("N")[..8]);
    var site = Path.Combine(staging, "site");
    try
    {
        Directory.CreateDirectory(Path.Combine(site, prefix, "_framework"));
        File.WriteAllBytes(Path.Combine(site, "index.html"), Encoding.UTF8.GetBytes(html));
        foreach (var (name, data) in entries.Skip(1))
            File.WriteAllBytes(Path.Combine(site, prefix, name), data);
        if (shared.Length > 0) Directory.CreateDirectory(Path.Combine(site, "assets"));
        foreach (var file in shared) File.Copy(file, Path.Combine(site, "assets", Path.GetFileName(file)));
        Directory.Move(site, output);
    }
    finally
    {
        Directory.Delete(staging, recursive: true);
    }
    Console.WriteLine($"{output} {prefix}");
}
