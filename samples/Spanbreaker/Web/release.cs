#:project ../../../src/Mantis.Rendering/Mantis.Rendering.csproj
#:property PublishAot=false
// dotnet run samples/Spanbreaker/Web/release.cs -- OUT
// Build the page that players get: the game alone, without the engine's replay and debug controls, in files that
// a small static host accepts. Needs the wasm-tools workload.
using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Text.Json;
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
    foreach (string a in new[] { "run", "--project", "src/Mantis.Cli", "-c", "Release", "--", "export", "web", "--project", race, "--out", site, "--aot" })
        start.ArgumentList.Add(a);
    start.Environment["FilmAssets"] = slim;
    using var export = Process.Start(start)!;
    export.WaitForExit();
    if (export.ExitCode != 0) throw new InvalidOperationException("The web export failed.");
}
finally { Directory.Delete(slim, true); }

// Many small hosts send WebAssembly uncompressed, so the runtime and the code travel compressed and the page unpacks them.
// The runtime, which holds the compiled game, also stays as it is for the hosts that compress it.
var packed = new Dictionary<string, long>();
foreach (string file in Directory.GetFiles(Path.Combine(site, "_framework"), "*.wasm"))
{
    using (var target = File.Create(file + ".bin"))
    using (var zip = new GZipStream(target, CompressionLevel.SmallestSize)) zip.Write(File.ReadAllBytes(file));
    packed[Path.GetFileName(file)] = new FileInfo(file).Length;
    if (!Path.GetFileName(file).StartsWith("dotnet.native.", StringComparison.Ordinal)) File.Delete(file);
}

// The race has a page of its own. It needs the line that names the export's assets.
string page = Path.Combine(site, "index.html");
string index = File.ReadLines(page).Single(l => l.Contains("name=\"mantis-assets\"", StringComparison.Ordinal));
File.WriteAllText(page, File.ReadAllText(Path.Combine(web, "index.html")).Replace("</head>", index + "\n</head>", StringComparison.Ordinal));
File.Copy(Path.Combine(web, "style.css"), Path.Combine(site, "style.css"), true);
File.Copy(Path.Combine(race, "Art/ChakraPetch-BoldItalic.ttf"), Path.Combine(site, "title.ttf"));
File.Copy(Path.Combine(race, "Art/OFL.txt"), Path.Combine(site, "OFL.txt"));
File.Copy(Path.Combine(race, "CREDITS.md"), Path.Combine(site, "CREDITS.txt"));
File.Copy(Path.Combine(root, "samples/BridgeWakes/CREDITS.md"), Path.Combine(site, "CREDITS-film.txt"));

Patch("main.js",
    // The address carries no settings, so a link always opens the game itself.
    ("const url = new URL(location.href), params", "const packed = " + JsonSerializer.Serialize(packed) + ";\nconst url = new URL(location.pathname, location.origin), params"),
    ("const response = await fetch(url, { cache, credentials: 'same-origin' });", "const response = await unpacked(name, url, cache);"),
    ("        if (!resume) history.replaceState(null, '', url);\n", ""),
    ("title + ' · Mantis'", "title"),
    ("    console.info('Mantis', { trace: params.get('trace'), runtime: config.mainAssemblyName, stats });\n", ""),
    ("    $('header').hidden = $('footer').hidden = false;\n", "    canvas.focus({ preventScroll: true });\n    quiet();\n"),
    ("title + '. Click to look, Escape to release. Open Controls for bindings.'", "title"),
    // Leaving the results goes back to the title.
    ("        completed = game.Completed();\n        if (completed ||", "        completed = game.Completed();\n        if (completed && live) return rewind(0, true, true);\n        if (completed ||"));
File.AppendAllText(Path.Combine(site, "main.js"), """

// Hide the pointer and the buttons while nobody moves the mouse, and give the keyboard back to the game after a click.
function quiet() {
    let timer;
    const wake = () => {
        document.body.classList.remove('idle');
        clearTimeout(timer);
        timer = setTimeout(() => document.body.classList.add('idle'), 2500);
    };
    document.addEventListener('pointermove', wake);
    document.addEventListener('pointerdown', wake);
    $('nav').addEventListener('click', () => canvas.focus({ preventScroll: true }));
    wake();
}

async function unpacked(name, url, cache) {
    const file = new URL(url, document.baseURI);
    if (!(name in packed)) return fetch(url, { cache, credentials: 'same-origin' });
    if (name.startsWith('dotnet.native.')) {
        // A browser keeps the machine code of the game for the next visit, but only for the file as the host sent it.
        const whole = await fetch(url, { cache, credentials: 'same-origin' });
        if (whole.ok && whole.headers.get('Content-Encoding')) return whole;
        await whole.body?.cancel();
    }
    const response = await fetch(`${file.href}.bin`, { cache, credentials: 'same-origin' });
    if (!response.ok || !response.body) return response;
    return new Response(response.body.pipeThrough(new DecompressionStream('gzip')), { headers: { 'Content-Type': 'application/wasm' } });
}

""");
Patch("commands.js",
    // No engine keys for pausing, stepping and restarting the simulation, and the race does not use the mouse to look.
    ("""
        } else if (code === 'KeyP') {
            if (!e.repeat) host.pause();
        } else if (code === 'Backspace') {
            if (!e.repeat) host.restart();
        } else if (code === 'Period') host.step();
        else if (code === 'Digit2' || code === 'Digit3') host.view(code === 'Digit3');
        else return;
""", "\n        } else return;\n"),
    ("        if (locked() || requesting) return;\n", "        return;\n"));
Console.WriteLine($"{site}: {Directory.GetFiles(site, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length) / 1e6:0} MB");

void Patch(string name, params (string From, string To)[] edits)
{
    string path = Path.Combine(site, name), text = File.ReadAllText(path).ReplaceLineEndings("\n");
    foreach (var (from, to) in edits)
        text = text.Split(from) is { Length: 2 } sides ? sides[0] + to + sides[1] : throw new InvalidDataException($"{name} changed. Expected once: {from.Trim()}");
    File.WriteAllText(path, text);
}

static string Here([CallerFilePath] string path = "") => path;
