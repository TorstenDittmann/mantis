#:property PublishAot=false
// dotnet run samples/Storm/Web/release.cs -- OUT [EXPORT]
// Build the page that players get: the game alone, without the engine's replay and debug controls, in files that
// a small static host accepts. EXPORT is a finished `mantis export web --aot` of the sample to start from.
// Without it the script makes one, which needs the wasm-tools workload.
using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Text.Json;

if (args.Length is not (1 or 2)) throw new ArgumentException("Supply an output directory.");
string site = Path.GetFullPath(args[0]), web = Path.GetDirectoryName(Here())!, project = Path.GetDirectoryName(web)!, root = Path.GetFullPath(Path.Combine(project, "../.."));
if (Directory.Exists(site)) throw new InvalidOperationException("Choose a new output directory.");
if (args.Length == 2)
{
    string from = Path.GetFullPath(args[1]);
    foreach (string file in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
    {
        string copy = Path.Combine(site, Path.GetRelativePath(from, file));
        Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
        File.Copy(file, copy);
    }
}
else
{
    var start = new ProcessStartInfo(Environment.ProcessPath is { } host && Path.GetFileNameWithoutExtension(host) == "dotnet" ? host : "dotnet") { WorkingDirectory = root };
    foreach (string a in new[] { "run", "--project", "src/Mantis.Cli", "-c", "Release", "--", "export", "web", "--project", project, "--out", site, "--aot" })
        start.ArgumentList.Add(a);
    using var export = Process.Start(start)!;
    export.WaitForExit();
    if (export.ExitCode != 0) throw new InvalidOperationException("The web export failed.");
}

// Many small hosts send WebAssembly uncompressed, so the runtime and the code travel compressed and the page unpacks them.
var packed = new Dictionary<string, long>();
foreach (string file in Directory.GetFiles(Path.Combine(site, "_framework"), "*.wasm"))
{
    using (var target = File.Create(file + ".bin"))
    using (var zip = new GZipStream(target, CompressionLevel.SmallestSize)) zip.Write(File.ReadAllBytes(file));
    packed[Path.GetFileName(file)] = new FileInfo(file).Length;
    File.Delete(file);
}

// The game has a page of its own. It needs the line that names the export's assets.
string page = Path.Combine(site, "index.html");
string index = File.ReadLines(page).Single(l => l.Contains("name=\"mantis-assets\"", StringComparison.Ordinal));
File.WriteAllText(page, File.ReadAllText(Path.Combine(web, "index.html")).Replace("</head>", index + "\n</head>", StringComparison.Ordinal));
File.Copy(Path.Combine(web, "style.css"), Path.Combine(site, "style.css"), true);
File.Copy(Path.Combine(web, "cover.jpg"), Path.Combine(site, "cover.jpg"), true);
File.Copy(Path.Combine(project, "Art/BarlowCondensed-OFL.txt"), Path.Combine(site, "OFL.txt"));
File.Copy(Path.Combine(project, "ASSETS.md"), Path.Combine(site, "CREDITS.txt"));

Patch("main.js",
    // The address carries no settings, so a link always opens the game itself.
    ("const url = new URL(location.href), params", "const packed = " + JsonSerializer.Serialize(packed) + ";\nconst url = new URL(location.pathname, location.origin), params"),
    // The page only loads files itself whose size it knows, and the SDK leaves out the size of a relinked runtime.
    ("                    if (!(resource.payloadSize > 0)) continue;", "                    resource.payloadSize ??= packed[resource.name];\n                    if (!(resource.payloadSize > 0)) continue;"),
    ("const response = await fetch(url, { cache, credentials: 'same-origin' });", "const response = await unpacked(url, cache);"),
    ("const writeAddress = addressWriter();", "const writeAddress = () => {};"),
    ("title + ' · Mantis'", "title"),
    ("    console.info('Mantis', { trace: params.get('trace'), runtime: config.mainAssemblyName, stats });\n", ""),
    ("    $('header').hidden = $('footer').hidden = false;\n", "    await boarded();\n    canvas.focus({ preventScroll: true });\n    quiet();\n"),
    ("title + '. Click to look, Escape to release. Open Controls for bindings.'", "title"));
File.AppendAllText(Path.Combine(site, "main.js"), """

// The crossing starts with a click, so that it is heard from its first second.
async function boarded() {
    const start = $('#start');
    document.body.classList.add('waiting');
    start.focus({ preventScroll: true });
    await new Promise(done => start.onclick = done);
    if (matchMedia('(pointer: fine)').matches) canvas.requestPointerLock?.()?.catch(() => {});
    document.body.classList.remove('waiting');
}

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
    document.addEventListener('pointerlockchange', () => document.body.classList.add('looked'));
    $('nav').addEventListener('click', () => canvas.focus({ preventScroll: true }));
    wake();
}

async function unpacked(url, cache) {
    const file = new URL(url, document.baseURI);
    if (!(file.pathname.split('/').pop() in packed)) return fetch(url, { cache, credentials: 'same-origin' });
    const response = await fetch(`${file.href}.bin`, { cache, credentials: 'same-origin' });
    if (!response.ok || !response.body) return response;
    return new Response(response.body.pipeThrough(new DecompressionStream('gzip')), { headers: { 'Content-Type': 'application/wasm' } });
}

""");
Patch("commands.js",
    // No engine keys for pausing, stepping and restarting the simulation.
    ("""
        } else if (code === 'KeyP') {
            if (!e.repeat) host.pause();
        } else if (code === 'Backspace') {
            if (!e.repeat) host.restart();
        } else if (code === 'Period') host.step();
        else if (code === 'Digit2' || code === 'Digit3') host.view(code === 'Digit3');
        else return;
""", "\n        } else return;\n"),
    // The hint goes away for good once the captain looks around.
    ("        hint.textContent = locked() ? 'Esc to release' : 'Click to look';\n", ""));
Console.WriteLine($"{site}: {Directory.GetFiles(site, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length) / 1e6:0} MB");

void Patch(string name, params (string From, string To)[] edits)
{
    string path = Path.Combine(site, name), text = File.ReadAllText(path).ReplaceLineEndings("\n");
    foreach (var (from, to) in edits)
        text = text.Split(from) is { Length: 2 } sides ? sides[0] + to + sides[1] : throw new InvalidDataException($"{name} changed. Expected once: {from.Trim()}");
    File.WriteAllText(path, text);
}

static string Here([CallerFilePath] string path = "") => path;
