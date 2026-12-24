#:project ../../../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
// dotnet run samples/Oathbreaker/Web/release.cs -- OUT
// Build the page that players get: the game alone behind its own curtain, without the engine's replay and debug controls.
// Prepare the project first. Needs the wasm-tools workload.
using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using Mantis.Game;

if (args.Length != 1) throw new ArgumentException("Supply an output directory.");
string site = Path.GetFullPath(args[0]), web = Path.GetDirectoryName(Here())!, project = Path.GetDirectoryName(web)!, root = Path.GetFullPath(Path.Combine(project, "../.."));
if (Directory.Exists(site)) throw new InvalidOperationException("Choose a new output directory.");
var start = new ProcessStartInfo(Environment.ProcessPath is { } host && Path.GetFileNameWithoutExtension(host) == "dotnet" ? host : "dotnet") { WorkingDirectory = root };
foreach (string a in new[] { "run", "--project", "src/Mantis.Cli", "-c", "Release", "--", "export", "web", "--project", project, "--out", site, "--aot" })
    start.ArgumentList.Add(a);
using (var export = Process.Start(start)!)
{
    export.WaitForExit();
    if (export.ExitCode != 0) throw new InvalidOperationException("The web export failed.");
}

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

// The game has a page of its own. It needs the line that names the export's assets.
string page = Path.Combine(site, "index.html");
string index = File.ReadLines(page).Single(l => l.Contains("name=\"mantis-assets\"", StringComparison.Ordinal));
index = Regex.Replace(index, "[0-9a-f]{32}[.]json", Lighten());
File.WriteAllText(page, File.ReadAllText(Path.Combine(web, "index.html")).Replace("</head>", index + "\n</head>", StringComparison.Ordinal));
foreach (string file in new[] { "Web/style.css", "Web/curtain.jpg", "Art/story/fell.woff2", "Art/story/fell-italic.woff2", "Art/story/fell-capitals.woff2", "Art/story/OFL.txt" })
    File.Copy(Path.Combine(project, file), Path.Combine(site, Path.GetFileName(file)), true);

Patch("main.js",
    // The address carries no settings, so a link always opens the game itself.
    ("const url = new URL(location.href), params", "const packed = " + JsonSerializer.Serialize(packed) + ";\nconst url = new URL(location.pathname, location.origin), params"),
    ("const response = await fetch(url, { cache, credentials: 'same-origin' });", "const response = await unpacked(name, url, cache);"),
    ("        if (!resume) history.replaceState(null, '', url);\n", ""),
    ("title + ' · Mantis'", "title"),
    ("    console.info('Mantis', { trace: params.get('trace'), runtime: config.mainAssemblyName, stats });\n", ""),
    ("    $('header').hidden = $('footer').hidden = false;\n", "    canvas.focus({ preventScroll: true });\n    quiet();\n"),
    ("title + '. Click to look, Escape to release. Open Controls for bindings.'", "title"),
    // The castle is laid stone by stone while the curtain hangs.
    ("        progress('Preparing');\n", "        progress('Building the castle');\n"),
    // After the last page comes the title again.
    ("        completed = game.Completed();\n        if (completed ||", "        completed = game.Completed();\n        if (completed && live) return rewind(0, true, true);\n        if (completed ||"));
File.AppendAllText(Path.Combine(site, "main.js"), """

// Hide the buttons while nobody moves the mouse, and give the keyboard back to the game after a click.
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
    // Everybody tries the Enter key on a title.
    ("        const code = e.code;\n", "        const code = meant(e.code);\n"),
    ("if (keys.delete(e.code)) merge();", "if (keys.delete(meant(e.code))) merge();"),
    // The menus draw their own pointer, which has to follow the mouse before the first click hands it to the game.
    ("if (locked() || ((e.buttons & 3) && e.target === canvas)", "if (locked() || (host.active() && e.target === canvas)"),
    // No engine keys for pausing, stepping and restarting the simulation.
    ("""
        } else if (code === 'KeyP') {
            if (!e.repeat) host.pause();
        } else if (code === 'Backspace') {
            if (!e.repeat) host.restart();
        } else if (code === 'Period') host.step();
        else if (code === 'Digit2' || code === 'Digit3') host.view(code === 'Digit3');
        else return;
""", "\n        } else return;\n"));

File.AppendAllText(Path.Combine(site, "commands.js"), "\nconst meant = code => code === 'Enter' || code === 'NumpadEnter' ? 'Space' : code;\n");
Console.WriteLine($"{site}: {Directory.GetFiles(site, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length) / 1e6:0} MB");

// Models are measured much finer than anybody can see, and those last digits do not pack. Write the assets again with a quarter of a millimetre
// for places and a tenth of a degree for normals, and return the name of the new index.
string Lighten()
{
    string from = Path.Combine(project, "Assets"), to = Directory.CreateTempSubdirectory("oathbreaker-").FullName, assets = Path.Combine(site, "assets");
    try
    {
        foreach (string file in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
        {
            string copy = Path.Combine(to, Path.GetRelativePath(from, file)); Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            if (file.EndsWith(".glb", StringComparison.Ordinal)) File.WriteAllBytes(copy, Settle(File.ReadAllBytes(file))); else File.Copy(file, copy);
        }
        Directory.Delete(assets, true); return AssetFiles.Write(to, assets);
    }
    finally { Directory.Delete(to, true); }
}

static byte[] Settle(byte[] model)
{
    int json = BitConverter.ToInt32(model, 12); using var document = JsonDocument.Parse(model.AsMemory(20, json)); var root = document.RootElement; var steps = new Dictionary<int, float>();
    foreach (var mesh in root.GetProperty("meshes").EnumerateArray()) foreach (var primitive in mesh.GetProperty("primitives").EnumerateArray()) foreach (var attribute in primitive.GetProperty("attributes").EnumerateObject())
        if (attribute.Name is "POSITION" or "NORMAL" or "TEXCOORD_0") steps[attribute.Value.GetInt32()] = attribute.Name switch { "NORMAL" => 512, "POSITION" => 4096, _ => 8192 };
    foreach (var (number, step) in steps)
    {
        var accessor = root.GetProperty("accessors")[number]; var view = root.GetProperty("bufferViews")[accessor.GetProperty("bufferView").GetInt32()]; if (accessor.GetProperty("componentType").GetInt32() != 5126 || view.TryGetProperty("byteStride", out _)) continue;
        int width = accessor.GetProperty("type").GetString() == "VEC2" ? 2 : 3, at = 28 + json + Offset(view) + Offset(accessor);
        foreach (ref float value in System.Runtime.InteropServices.MemoryMarshal.Cast<byte, float>(model.AsSpan(at, 4 * width * accessor.GetProperty("count").GetInt32()))) value = MathF.Round(value * step) / step;
    }
    return model; static int Offset(JsonElement of) => of.TryGetProperty("byteOffset", out var value) ? value.GetInt32() : 0;
}

void Patch(string name, params (string From, string To)[] edits)
{
    string path = Path.Combine(site, name), text = File.ReadAllText(path).ReplaceLineEndings("\n");
    foreach (var (from, to) in edits)
        text = text.Split(from) is { Length: 2 } sides ? sides[0] + to + sides[1] : throw new InvalidDataException($"{name} changed. Expected once: {from.Trim()}");
    File.WriteAllText(path, text);
}

static string Here([CallerFilePath] string path = "") => path;
