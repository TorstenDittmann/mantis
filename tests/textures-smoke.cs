// Prepare 2K, 4K and 8K textures offline and check normal maps, cutouts and a grazing floor on SDL and the web.
//
// The test writes original synthetic art and three glTF scenes, runs `mantis prepare` for the desktop and web
// targets plus a lossless reference, then renders every encoding through the real loaders on both hosts.
// It prints a cost table with disk, download and GPU bytes per size and encoding.
// Usage: dotnet run tests/textures-smoke.cs -- [--out NEW_DIRECTORY]
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

int[] sizes = [2048, 4096, 8192];
int[] referenceSizes = [2048, 4096];
// Orthographic card frame: world [-4, 4] x [-2, 2] maps to 320 x 160 pixels, 40 pixels per unit.
// Pixel boxes (x0, y0, x1, y1) of the cards. Each near card shows 80 texels across 80 pixels.
(int, int, int, int) wallNear = (0, 0, 80, 80), wallFar = (100, 30, 120, 50);
(int, int, int, int) fenceNear = (160, 0, 240, 80), fenceFar = (240, 0, 320, 80);

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "textures-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-textures-");
    var root = scratch.Path;
    Environment.SetEnvironmentVariable("XDG_RUNTIME_DIR", root);
    var clock = Stopwatch.StartNew();
    var full = Project(Path.Combine(root, "full-project"), sizes, new JsonObject
    {
        ["scenes"] = Scenes(sizes),
        ["textures"] = new JsonObject { ["formats"] = new JsonArray("bc"), ["anisotropy"] = 8 },
        ["targets"] = new JsonObject
        {
            ["web"] = new JsonObject { ["textures"] = new JsonObject { ["formats"] = new JsonArray("astc", "bc"), ["anisotropy"] = 8 } },
        },
    });
    var reference = Project(Path.Combine(root, "reference-project"), referenceSizes, new JsonObject
    {
        ["scenes"] = Scenes(referenceSizes),
        ["textures"] = new JsonObject { ["formats"] = new JsonArray("rgba8", "etc2"), ["anisotropy"] = 8 },
    });
    var cover = new Dictionary<int, (double Full, double Window)>();
    foreach (var size in sizes)
    {
        cover[size] = Art(Path.Combine(full, "Art"), size);
        if (referenceSizes.Contains(size))
            foreach (var kind in new[] { "checker", "ripple", "leaves" })
                HardLink(Path.Combine(full, "Art", $"{kind}_{size}.png"), Path.Combine(reference, "Art", $"{kind}_{size}.png"));
    }
    Console.WriteLine($"Wrote procedural art in {clock.Elapsed.TotalSeconds:0.0} s");

    foreach (var (name, folder, target) in new[] { ("desktop", full, "desktop"), ("reference", reference, "universal") })
    {
        var began = Stopwatch.StartNew();
        var report = Mantis("prepare", "--project", folder, "--target", target);
        var expected = 3 * (folder == full ? sizes.Length : referenceSizes.Length);
        Check.That((string?)report["status"] == "prepared" && report["textures"]!["encoded"]!.AsArray().Count == expected, report.ToJsonString());
        Console.WriteLine($"Prepared {name} in {began.Elapsed.TotalSeconds:0.0} s");
        Link(Path.Combine(folder, "Assets", "Prepared"), Path.Combine(root, name));
    }
    var (desktopFiles, desktopCosts) = PreparedScenes(full);
    var (referenceFiles, referenceCosts) = PreparedScenes(reference);

    // A second run reuses every texture. Changing only the web settings re-encodes nothing for desktop.
    var again = Mantis("prepare", "--project", full, "--target", "desktop");
    Check.That((bool)again["cached"]! && (int)again["textures"]!["count"]! == 9 && again["textures"]!["encoded"]!.AsArray().Count == 0,
        again.ToJsonString());
    {
        var began = Stopwatch.StartNew();
        var web = Mantis("prepare", "--project", full, "--target", "web");
        Console.WriteLine($"Prepared web in {began.Elapsed.TotalSeconds:0.0} s");
        var desktopOutputs = desktopFiles.Values.SelectMany(f => f).Select(f => $"Prepared/{f}").ToHashSet();
        var reused = web["outputs"]!["reused"]!.AsArray().Select(r => (string)r!).ToArray();
        Check.That(!reused.Any(desktopOutputs.Contains), string.Join(",", reused));
        var check = Mantis("prepare", "--project", full, "--target", "web", "--check");
        Check.That((bool)check["cached"]! && (long)check["textures"]!["diskBytes"]! == (long)web["textures"]!["diskBytes"]!, check.ToJsonString());
    }
    Link(Path.Combine(full, "Assets", "Prepared"), Path.Combine(root, "web"));
    var (webFiles, webCosts) = PreparedScenes(full);

    var probe = Path.Combine(root, "native");
    RenderProbe.Build(probe, "textures", web: false, game: true);
    var sdl = Native(probe, Path.Combine(root, "desktop"), [.. sizes.Select(s => new Plan(s, "bc", desktopFiles[s], true))]);
    foreach (var (key, value) in Native(probe, Path.Combine(root, "reference"),
        [.. referenceSizes.SelectMany(s => new[] { "rgba8", "etc2", "runtime" }.Select(v => new Plan(s, v, referenceFiles[s], v == "rgba8")))]))
        sdl[key] = value;
    var site = Path.Combine(root, "browser");
    RenderProbe.Build(site, "textures", web: true, game: true);
    var gl = await Browser(site, Path.Combine(root, "web"),
        [.. sizes.SelectMany(s => new[] { "astc", "bc" }.Select(v => new Plan(s, v, webFiles[s], v == "astc")))]);
    foreach (var (key, value) in await Browser(site, Path.Combine(root, "reference"),
        [.. referenceSizes.SelectMany(s => new[] { "rgba8", "etc2", "runtime" }.Select(v => new Plan(s, v, referenceFiles[s], v == "rgba8")))]))
        gl[key] = value;
    var files = new Dictionary<(string, string), (Dictionary<int, string[]>, JsonObject)>
    {
        [("SDL", "bc")] = (desktopFiles, desktopCosts), [("web", "bc")] = (webFiles, webCosts), [("web", "astc")] = (webFiles, webCosts),
    };
    foreach (var host in new[] { "SDL", "web" })
        foreach (var variant in new[] { "rgba8", "etc2" })
            files[(host, variant)] = (referenceFiles, referenceCosts);

    foreach (var (host, results) in new[] { ("sdl", sdl), ("web", gl) })
        foreach (var ((size, variant), m) in results)
        {
            Console.WriteLine($"{host} {size} {variant} {m}");
            if (output is not null)
                foreach (var (view, image) in new[] { ("cards", m.Cards), ("floor", m.Floor) })
                    File.WriteAllBytes(Path.Combine(output, $"{host}-{size}-{variant}-{view}.png"), image.Png());
        }
    var checkedSets = Verify(cover, sdl, gl, files);
    var costs = Table(new() { ["desktop"] = desktopCosts, ["web"] = webCosts, ["reference"] = referenceCosts });
    Console.WriteLine(costs);
    if (output is not null)
        File.WriteAllText(Path.Combine(output, "costs.md"), costs + "\n");
    Console.WriteLine($"SDL and web passed {checkedSets} texture sets at 2K, 4K and 8K: cutout coverage, normal relief, " +
        "mipmapped and anisotropic floors, compressed against lossless frames and GPU bytes against the costs.");
});

static JsonObject Scenes(int[] list) => new([.. list.Select(s => KeyValuePair.Create($"panel{s}", (JsonNode?)$"panel_{s}.glb"))]);

static void HardLink(string source, string target) =>
    Check.That(Posix.link(source, target) == 0, $"link {source} {target} failed with {Marshal.GetLastPInvokeError()}");

// Hard-link prepared files into a flat folder that the probes read. Symbolic links are refused by prepare.
static void Link(string source, string target)
{
    Directory.CreateDirectory(target);
    foreach (var file in Directory.EnumerateFiles(source))
        if (Path.GetExtension(file) is ".glb" or ".mtex")
            HardLink(file, Path.Combine(target, Path.GetFileName(file)));
}

static JsonNode Mantis(params string[] args)
{
    var (code, stdout, stderr) = Cli.Run(TimeSpan.FromMinutes(30), null, args);
    Check.That(code == 0, $"mantis {string.Join(' ', args)} failed:\n{stdout}\n{stderr}");
    return JsonNode.Parse(stdout.Trim().Split('\n')[^1])!;
}

static string Project(string folder, int[] list, JsonObject recipe)
{
    Directory.CreateDirectory(Path.Combine(folder, "Art"));
    File.WriteAllText(Path.Combine(folder, "Game.csproj"), "<Project/>");
    foreach (var size in list)
        Glb(Path.Combine(folder, "Art", $"panel_{size}.glb"), size);
    recipe["license"] = "Procedural test art generated by tests/textures-smoke.cs";
    File.WriteAllText(Path.Combine(folder, "Art", "prepare.json"), recipe.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
    return folder;
}

// Value noise from 4 to size/4 cells, weighted toward fine detail like small leaves, normalized to 0..1.
static float[] Noise(int size, int seed)
{
    var random = new Random(seed);
    var total = new float[size * size];
    var weight = 0.0;
    for (var cells = 4; cells <= size / 4; cells *= 2)
    {
        var grid = new float[cells * cells];
        for (var i = 0; i < grid.Length; i++)
            grid[i] = random.NextSingle();
        var amplitude = (float)Math.Sqrt(cells);
        // Bilinear upsampling with pixel centers aligned and edges clamped, like Pillow's resize.
        var scale = (double)cells / size;
        var (index, fraction) = (new int[size], new float[size]);
        for (var i = 0; i < size; i++)
        {
            var s = Math.Clamp((i + .5) * scale - .5, 0, cells - 1);
            index[i] = Math.Min((int)s, cells - 2);
            fraction[i] = (float)(s - index[i]);
        }
        var n = cells;
        Parallel.For(0, size, y =>
        {
            int y0 = index[y];
            var fy = fraction[y];
            for (var x = 0; x < size; x++)
            {
                int x0 = index[x];
                var fx = fraction[x];
                float top = grid[y0 * n + x0] * (1 - fx) + grid[y0 * n + x0 + 1] * fx;
                float bottom = grid[(y0 + 1) * n + x0] * (1 - fx) + grid[(y0 + 1) * n + x0 + 1] * fx;
                total[y * size + x] += (top * (1 - fy) + bottom * fy) * amplitude;
            }
        });
        weight += amplitude;
    }
    float min = float.MaxValue, max = float.MinValue;
    foreach (var v in total)
        (min, max) = (Math.Min(min, v), Math.Max(max, v));
    var w = (float)weight;
    min /= w;
    max /= w;
    Parallel.For(0, size, y =>
    {
        for (var x = 0; x < size; x++)
            total[y * size + x] = (total[y * size + x] / w - min) / (max - min);
    });
    return total;
}

// NumPy's default linear quantile.
static double Quantile(List<float> values, double q)
{
    values.Sort();
    var h = (values.Count - 1) * q;
    var i = (int)Math.Floor(h);
    return i + 1 < values.Count ? values[i] + (h - i) * (values[i + 1] - values[i]) : values[i];
}

// Original procedural sources. Return the alpha-test coverage of the leaves at full size and in the near window.
static (double Full, double Window) Art(string folder, int size)
{
    var rgba = new byte[(long)size * size * 4];
    // High-contrast checker, 64 squares across.
    var period = size / 64;
    Parallel.For(0, size, y =>
    {
        for (var x = 0; x < size; x++)
        {
            var light = (x / period + y / period) % 2 == 1;
            var p = ((long)y * size + x) * 4;
            (rgba[p], rgba[p + 1], rgba[p + 2], rgba[p + 3]) = light ? ((byte)235, (byte)230, (byte)220, (byte)255) : ((byte)30, (byte)35, (byte)45, (byte)255);
        }
    });
    File.WriteAllBytes(Path.Combine(folder, $"checker_{size}.png"), PngWriter.Encode(size, size, rgba));
    // Ripples: 32 bumps across, unit normals with +Y toward decreasing V.
    var k = 2 * Math.PI * 32 / size;
    Parallel.For(0, size, y =>
    {
        for (var x = 0; x < size; x++)
        {
            double dx = .35 * Math.Cos(k * x) * Math.Sin(k * y), dy = .35 * Math.Sin(k * x) * Math.Cos(k * y);
            var length = Math.Sqrt(dx * dx + dy * dy + 1);
            var p = ((long)y * size + x) * 4;
            rgba[p] = (byte)Math.Round((-dx / length + 1) * 127.5);
            rgba[p + 1] = (byte)Math.Round((dy / length + 1) * 127.5);
            rgba[p + 2] = (byte)Math.Round((1 / length + 1) * 127.5);
            rgba[p + 3] = 255;
        }
    });
    File.WriteAllBytes(Path.Combine(folder, $"ripple_{size}.png"), PngWriter.Encode(size, size, rgba));
    // Leaves: soft-edged clusters on a quarter of the texels. Plain averaging thins such sparse cutouts.
    var value = Noise(size, size);
    var sample = new List<float>();
    for (var y = 0; y < size; y += 8)
        for (var x = 0; x < size; x += 8)
            sample.Add(value[y * size + x]);
    var threshold = Quantile(sample, .75);
    long passed = 0, window = 0;
    for (var y = 0; y < size; y++)
        for (var x = 0; x < size; x++)
        {
            var v = value[y * size + x];
            var alpha = Math.Clamp((v - threshold) * 12 + .5, 0, 1);
            var shade = .75 + .25 * v;
            var p = ((long)y * size + x) * 4;
            rgba[p] = (byte)Math.Round(shade * 70);
            rgba[p + 1] = (byte)Math.Round(shade * 150);
            rgba[p + 2] = (byte)Math.Round(shade * 60);
            rgba[p + 3] = (byte)Math.Round(alpha * 255);
            if (rgba[p + 3] >= .5 * 255)
            {
                passed++;
                if (x < 80 && y < 80)
                    window++;
            }
        }
    File.WriteAllBytes(Path.Combine(folder, $"leaves_{size}.png"), PngWriter.Encode(size, size, rgba));
    return (passed / ((double)size * size), window / 6400.0);
}

// Five quads and three materials. Near cards show an 80-texel window at one texel per pixel.
static void Glb(string path, int size)
{
    var near = 80f / size;
    float[][] card = [[-.5f, -.5f, 0], [.5f, -.5f, 0], [.5f, .5f, 0], [-.5f, .5f, 0]];
    float[][] Window(float uv) => [[0, uv], [uv, uv], [uv, 0], [0, 0]];
    (string Name, float[][] Corners, float[] Normal, float[][] Uv, int Material)[] quads =
    [
        // Ground: 400 x 200 units at y = 0, receding along -Z, with one checker tile per 4 units.
        ("floor", [[-200, 0, -1], [200, 0, -1], [200, 0, -201], [-200, 0, -201]], [0, 1, 0], [[0, 0], [100, 0], [100, 50], [0, 50]], 0),
        ("wall_near", card, [0, 0, 1], Window(near), 1), ("wall_far", card, [0, 0, 1], Window(1), 1),
        ("fence_near", card, [0, 0, 1], Window(near), 2), ("fence_far", card, [0, 0, 1], Window(1), 2),
    ];
    var blob = new MemoryStream();
    JsonArray views = [], accessors = [], meshes = [], nodes = [];
    int Add(byte[] data, string kind, int component, int count, JsonObject? extra = null)
    {
        views.Add(new JsonObject { ["buffer"] = 0, ["byteOffset"] = blob.Length, ["byteLength"] = data.Length });
        var accessor = new JsonObject { ["bufferView"] = views.Count - 1, ["componentType"] = component, ["count"] = count, ["type"] = kind };
        foreach (var (key, value) in extra ?? [])
            accessor[key] = value?.DeepClone();
        accessors.Add(accessor);
        blob.Write(data);
        while (blob.Length % 4 != 0)
            blob.WriteByte(0);
        return accessors.Count - 1;
    }
    static byte[] Floats(IEnumerable<float> values) => [.. values.SelectMany(BitConverter.GetBytes)];
    foreach (var (name, corners, normal, uv, material) in quads)
    {
        var position = Add(Floats(corners.SelectMany(c => c)), "VEC3", 5126, 4, new JsonObject
        {
            ["min"] = new JsonArray([.. Enumerable.Range(0, 3).Select(i => (JsonNode)corners.Min(c => c[i]))]),
            ["max"] = new JsonArray([.. Enumerable.Range(0, 3).Select(i => (JsonNode)corners.Max(c => c[i]))]),
        });
        var normals = Add(Floats(Enumerable.Repeat(normal, 4).SelectMany(n => n)), "VEC3", 5126, 4);
        var coords = Add(Floats(uv.SelectMany(c => c)), "VEC2", 5126, 4);
        var indices = Add([.. new ushort[] { 0, 1, 2, 0, 2, 3 }.SelectMany(BitConverter.GetBytes)], "SCALAR", 5123, 6);
        meshes.Add(new JsonObject
        {
            ["name"] = name,
            ["primitives"] = new JsonArray(new JsonObject
            {
                ["attributes"] = new JsonObject { ["POSITION"] = position, ["NORMAL"] = normals, ["TEXCOORD_0"] = coords },
                ["indices"] = indices, ["material"] = material,
            }),
        });
        nodes.Add(new JsonObject { ["name"] = name, ["mesh"] = meshes.Count - 1 });
    }
    var doc = new JsonObject
    {
        ["asset"] = new JsonObject { ["version"] = "2.0", ["generator"] = "Mantis texture smoke test" },
        ["scene"] = 0,
        ["scenes"] = new JsonArray(new JsonObject { ["nodes"] = new JsonArray([.. Enumerable.Range(0, nodes.Count).Select(i => (JsonNode)i)]) }),
        ["nodes"] = nodes, ["meshes"] = meshes,
        ["materials"] = JsonNode.Parse("""
            [{"name":"checker","pbrMetallicRoughness":{"baseColorTexture":{"index":0},"metallicFactor":0,"roughnessFactor":1}},
             {"name":"ripple","normalTexture":{"index":1},
              "pbrMetallicRoughness":{"baseColorFactor":[0.6,0.6,0.6,1],"metallicFactor":0,"roughnessFactor":0.6}},
             {"name":"leaves","alphaMode":"MASK","alphaCutoff":0.5,"doubleSided":true,
              "pbrMetallicRoughness":{"baseColorTexture":{"index":2},"metallicFactor":0,"roughnessFactor":1}}]
            """),
        ["textures"] = new JsonArray([.. Enumerable.Range(0, 3).Select(i => (JsonNode)new JsonObject { ["source"] = i })]),
        ["images"] = new JsonArray([.. new[] { "checker", "ripple", "leaves" }.Select(kind => (JsonNode)new JsonObject { ["uri"] = $"{kind}_{size}.png" })]),
        ["buffers"] = new JsonArray(new JsonObject { ["byteLength"] = blob.Length }),
        ["bufferViews"] = views, ["accessors"] = accessors,
    };
    var text = Encoding.UTF8.GetBytes(doc.ToJsonString()).ToList();
    while (text.Count % 4 != 0)
        text.Add((byte)' ');
    var bin = blob.ToArray();
    using var file = new BinaryWriter(File.Create(path));
    file.Write(0x46546C67u);
    file.Write(2u);
    file.Write((uint)(28 + text.Count + bin.Length));
    file.Write((uint)text.Count);
    file.Write(0x4E4F534Au);
    file.Write(text.ToArray());
    file.Write((uint)bin.Length);
    file.Write(0x004E4942u);
    file.Write(bin);
}

// Map each source size to its GLB and texture files, from the verified preparation metadata.
static (Dictionary<int, string[]> Files, JsonObject Costs) PreparedScenes(string project)
{
    var metadata = JsonNode.Parse(File.ReadAllText(Path.Combine(project, "Assets", "Prepared", "metadata.json")))!;
    var result = new Dictionary<int, string[]>();
    foreach (var (source, scene) in metadata["scenes"]!.AsObject())
    {
        var size = int.Parse(source.Split('_')[1].Split('.')[0]);
        result[size] = [((string)scene!["output"]!).Split('/')[1], .. scene["textures"]!.AsArray().Select(t => ((string)t!).Split('/')[1])];
    }
    return (result, metadata["textures"]!.AsObject());
}

static string[] Frames(string glb, string variant, bool extras) => extras
    ? [$"{glb},{variant},cards", $"{glb},{variant},floor", $"{glb},{variant}+iso,floor", $"{glb},{variant}+aliased,floor"]
    : [$"{glb},{variant},cards", $"{glb},{variant},floor"];

Picture Pixels(byte[] png)
{
    var image = Picture.From(Rgb.FromPng(png));
    Check.That(image.Width == 320 && image.Height == 200, (image.Width, image.Height));
    return image;
}

double Coverage(Picture image, (int, int, int, int) area)
{
    var (x0, y0, x1, y1) = area;
    var sky = 0;
    for (var y = y0; y < y1; y++)
        for (var x = x0; x < x1; x++)
        {
            var (r, g, b) = image.At(x, y);
            if (b > 200 && r < 40 && g < 40)
                sky++;
        }
    return 1 - sky / (double)((x1 - x0) * (y1 - y0));
}

// Numbers that the checks and the evidence table use.
Measure Measured(Picture cards, Picture floor, Picture? iso, Picture? aliased)
{
    // The horizon is row 100. Rows 102-108 lie 22 to 87 units away, rows 112-135 lie 5 to 14 units away.
    var wall = cards.Luminance(wallNear);
    return new Measure
    {
        FenceNear = Coverage(cards, fenceNear), FenceFar = Coverage(cards, fenceFar),
        WallRelief = Stats.Std(wall), WallNear = wall.Average(), WallFar = cards.Luminance(wallFar).Average(),
        FloorFarNoise = floor.RowNoise(102, 109), FloorFar = floor.Luminance((0, 102, 320, 109)).Average(),
        FloorMidContrast = floor.RowNoise(112, 136), FloorMid = floor.Luminance((0, 112, 320, 136)).Average(),
        IsoMidContrast = iso?.RowNoise(112, 136), AliasedFarNoise = aliased?.RowNoise(102, 109),
        Cards = cards, Floor = floor,
    };
}

Dictionary<(int, string), Measure> Native(string probe, string folder, Plan[] plan)
{
    var started = Stopwatch.StartNew();
    string[] arguments = [folder, .. plan.SelectMany(p => Frames(p.Files[0], p.Variant, p.Extras))];
    var stats = RenderProbe.Lines(RenderProbe.Native(probe, TimeSpan.FromMinutes(30), arguments));
    var result = new Dictionary<(int, string), Measure>();
    var at = 0;
    foreach (var p in plan)
    {
        var count = p.Extras ? 4 : 2;
        var shots = Enumerable.Range(at, count).Select(i => Pixels(File.ReadAllBytes(Path.Combine(probe, $"{i}.png")))).ToArray();
        result[(p.Size, p.Variant)] = Measured(shots[0], shots[1], p.Extras ? shots[2] : null, p.Extras ? shots[3] : null) with
        {
            GpuBytes = (long)stats[at]["bytes"]! + (long)stats[at + 1]["bytes"]!, Encoding = (string?)stats[at]["encoding"],
        };
        at += count;
    }
    Console.WriteLine($"SDL drew {at} frames from {Path.GetFileName(folder)} in {started.Elapsed.TotalSeconds:0.0} s");
    return result;
}

async Task<Dictionary<(int, string), Measure>> Browser(string probe, string folder, Plan[] plan)
{
    var name = Path.GetFileName(folder);
    var copy = Path.Combine(probe, "dist", "wwwroot", name);
    Link(folder, copy);
    var requests = plan.Select(p => ($"{p.Size}-{p.Variant}", (object?)new JsonObject
    {
        ["folder"] = name, ["files"] = new JsonArray([.. p.Files.Select(f => (JsonNode)f)]),
        ["frames"] = new JsonArray([.. Frames(p.Files[0], p.Variant, p.Extras).Select(f => (JsonNode)f)]),
    }));
    var started = Stopwatch.StartNew();
    var answers = await RenderProbe.WebGpu(probe, "textures", requests);
    Directory.Delete(copy, recursive: true);
    var result = new Dictionary<(int, string), Measure>();
    var frames = 0;
    foreach (var p in plan)
    {
        var answer = answers[$"{p.Size}-{p.Variant}"]!;
        var results = answer["results"]!.AsArray().Select(r => r!).ToArray();
        frames += results.Length;
        var shots = results.Select(r => Pixels(Convert.FromBase64String((string)r["png"]!))).ToArray();
        result[(p.Size, p.Variant)] = Measured(shots[0], shots[1], p.Extras ? shots[2] : null, p.Extras ? shots[3] : null) with
        {
            GpuBytes = (long)results[0]["bytes"]! + (long)results[1]["bytes"]!,
            Encoding = (string?)results[0]["encoding"],
            Formats = [.. results.SelectMany(r => r["formats"]!.AsArray().Select(f => (string)f!)).Distinct().Order(StringComparer.Ordinal)],
            Generated = results.Max(r => (int)r["generated"]!),
            Features = [.. answer["features"]!.AsArray().Select(f => (string)f!)],
        };
    }
    Console.WriteLine($"Web drew {frames} frames from {name} in {started.Elapsed.TotalSeconds:0.0} s");
    return result;
}

// GPU bytes for the scene's textures in the encoding a host chose, from the preparation costs.
static long ExpectedBytes(string[] files, JsonObject costs, string encoding)
{
    long total = 0;
    foreach (var name in files[1..])
    {
        var cost = costs[$"Prepared/{name}"]!;
        if (encoding == "rgba8")
        {
            total += (long)cost["fallbackGpuBytes"]!;
            continue;
        }
        // Normal maps use the two-channel encoding of the same family.
        string[] family = encoding switch
        {
            "bc7" => ["bc7", "bc5"], "astc4x4" => ["astc4x4"], "etc2-rgba8" => ["etc2-rgba8", "eac-rg11"],
            _ => throw new InvalidOperationException(encoding),
        };
        total += cost["formats"]!.AsArray().Where(f => family.Contains((string)f!["format"]!)).Select(f => (long)f!["gpuBytes"]!).First();
    }
    return total;
}

// Assertions over every frame. Return the number of checked frames.
static int Verify(Dictionary<int, (double Full, double Window)> cover, Dictionary<(int, string), Measure> sdl,
    Dictionary<(int, string), Measure> gl, Dictionary<(string, string), (Dictionary<int, string[]> Files, JsonObject Costs)> files)
{
    foreach (var (host, results) in new[] { ("SDL", sdl), ("web", gl) })
        foreach (var ((size, variant), m) in results)
        {
            var name = $"{host} {size} {variant}";
            var (full, window) = cover[size];
            // Near cutouts show the source window texel for texel. Distant cutouts keep their coverage.
            Check.That(Math.Abs(m.FenceNear - window) < .03, (name, m.FenceNear, window));
            if (variant == "runtime")
                Check.That(m.FenceFar < .4 * full, (name, "runtime mips should thin the leaves", m.FenceFar));
            else
                Check.That(m.FenceFar > .75 * full, (name, "prepared mips lost cutout coverage", m.FenceFar, full));
            // Normal maps light the near wall unevenly. Far away they average to a flat, evenly lit wall.
            Check.That(m.WallRelief > 10, (name, m.WallRelief));
            Check.That(Math.Abs(m.WallFar - 162) < 3, (name, m.WallFar));
            // Mipmapped floors fade to the checker average at grazing distances instead of aliasing.
            Check.That(m.FloorFarNoise < 2 && Math.Abs(m.FloorFar - 172.4) < 3, (name, m.FloorFarNoise, m.FloorFar));
            Check.That(m.FloorMidContrast > 8, (name, m.FloorMidContrast));
            if (m.IsoMidContrast is { } iso)
            {
                Check.That(m.FloorMidContrast > 5 * iso + 2, (name, "anisotropic filtering", m.ToString()));
                Check.That(m.AliasedFarNoise > 40, (name, "aliased reference", m.AliasedFarNoise));
            }
            // Compressed frames stay close to the lossless frames of the same size and host.
            if (results.TryGetValue((size, "rgba8"), out var reference) && variant != "rgba8")
            {
                Check.That(Math.Abs(m.WallNear - reference.WallNear) < 5, (name, "wallNear", m.WallNear, reference.WallNear));
                Check.That(Math.Abs(m.FloorMid - reference.FloorMid) < 5, (name, "floorMid", m.FloorMid, reference.FloorMid));
                var cards = m.Cards.MeanDifference(reference.Cards);
                var floor = m.Floor.MeanDifference(reference.Floor);
                Check.That(cards < 6 && floor < 6, (name, cards, floor));
            }
            if (variant != "runtime")
            {
                var (setFiles, costs) = files[(host, variant)];
                var encoding = string.IsNullOrEmpty(m.Encoding)
                    ? variant switch { "bc" => "bc7", "astc" => "astc4x4", "etc2" => "etc2-rgba8", _ => "rgba8" }
                    : m.Encoding;
                Check.That(m.GpuBytes == ExpectedBytes(setFiles[size], costs, encoding), (name, m.GpuBytes, encoding));
            }
            if (host == "web")
            {
                // Live WebGPU textures show the chosen encoding. Prepared images arrive with every level,
                // so the GPU generates mips only for runtime pixels. BC and ASTC need the adapter feature.
                if (variant is "astc" or "bc")
                {
                    var feature = variant == "bc" ? "texture-compression-bc" : "texture-compression-astc";
                    var compressed = m.Encoding != "rgba8";
                    Check.That(compressed == m.Features.Contains(feature), (name, m.Encoding, string.Join(",", m.Features)));
                    Check.That(compressed == m.Formats.Any(f => f.StartsWith(variant)), (name, string.Join(",", m.Formats)));
                }
                if (variant is "astc" or "bc" or "etc2" or "rgba8")
                    Check.That(m.Generated == 0, (name, string.Join(",", m.Formats), m.Generated));
                else if (variant == "runtime")
                    Check.That(m.Generated > 0, (name, string.Join(",", m.Formats), m.Generated));
            }
        }
    // Both hosts decode the same BC blocks the same way, and the lossless reference matches across hosts too.
    foreach (var key in sdl.Keys.Intersect(gl.Keys))
    {
        var (a, b) = (sdl[key], gl[key]);
        foreach (var (metric, x, y) in new[] { ("wallNear", a.WallNear, b.WallNear), ("floorMid", a.FloorMid, b.FloorMid),
            ("fenceNear", a.FenceNear, b.FenceNear), ("fenceFar", a.FenceFar, b.FenceFar) })
            Check.That(Math.Abs(x - y) < (metric.StartsWith("fence") ? .01 : 1.5), (key, metric, x, y));
    }
    // The renderer samples no ETC2 formats on either host and decodes them on the CPU.
    foreach (var results in new[] { sdl, gl })
        foreach (var size in new[] { 2048, 4096 })
            Check.That(results[(size, "etc2")].Encoding == "rgba8", (size, results[(size, "etc2")].Encoding));
    return sdl.Count + gl.Count;
}

// Markdown cost table: one row per size, target and encoding, in megabytes.
static string Table(Dictionary<string, JsonObject> costs)
{
    var rows = new List<string>
    {
        "| Source | Target | Encoding | Disk MB | Download MB | GPU MB | RGBA8 fallback GPU MB |",
        "| --- | --- | --- | ---: | ---: | ---: | ---: |",
    };
    foreach (var (target, items) in costs)
        foreach (var group in items.Select(i => i.Value!).GroupBy(c => (int)c["width"]!).OrderBy(g => g.Key))
        {
            var disk = group.Sum(c => (long)c["diskBytes"]!) / 1e6;
            var download = group.Sum(c => (long)c["downloadBytes"]!) / 1e6;
            var fallback = group.Sum(c => (long)c["fallbackGpuBytes"]!) / 1e6;
            var gpu = new List<(string Family, double Mb)>();
            foreach (var c in group)
                foreach (var f in c["formats"]!.AsArray())
                {
                    var format = (string)f!["format"]!;
                    var family = format switch { "bc5" => "bc7", "eac-rg11" => "etc2-rgba8", _ => format };
                    var at = gpu.FindIndex(g => g.Family == family);
                    if (at < 0)
                        gpu.Add((family, (long)f["gpuBytes"]! / 1e6));
                    else
                        gpu[at] = (family, gpu[at].Mb + (long)f["gpuBytes"]! / 1e6);
                }
            foreach (var (family, value) in gpu)
            {
                var label = family switch
                {
                    "bc7" => "BC7 + BC5 normals", "astc4x4" => "ASTC 4x4", "etc2-rgba8" => "ETC2 + EAC RG normals", "rgba8" => "RGBA8",
                    _ => throw new InvalidOperationException(family),
                };
                rows.Add($"| {group.Key / 1024}K x3 | {target} | {label} | {disk:0.0} | {download:0.0} | {value:0.0} | {fallback:0.0} |");
            }
        }
    return string.Join('\n', rows);
}

record Plan(int Size, string Variant, string[] Files, bool Extras);

record Measure
{
    public double FenceNear, FenceFar, WallRelief, WallNear, WallFar, FloorFarNoise, FloorFar, FloorMidContrast, FloorMid;
    public double? IsoMidContrast, AliasedFarNoise;
    public required Picture Cards, Floor;
    public long GpuBytes;
    public string? Encoding;
    public string[] Formats = [];
    public int Generated;
    public string[] Features = [];

    public override string ToString() =>
        $"fenceNear {FenceNear:0.###}, fenceFar {FenceFar:0.###}, wallRelief {WallRelief:0.###}, wallNear {WallNear:0.###}, " +
        $"wallFar {WallFar:0.###}, floorFarNoise {FloorFarNoise:0.###}, floorFar {FloorFar:0.###}, floorMidContrast {FloorMidContrast:0.###}, " +
        $"floorMid {FloorMid:0.###}, isoMidContrast {IsoMidContrast:0.###}, aliasedFarNoise {AliasedFarNoise:0.###}, gpuBytes {GpuBytes}, " +
        $"encoding {Encoding}" + (Features.Length > 0 || Formats.Length > 0
            ? $", formats [{string.Join(",", Formats)}], generated {Generated}, features [{string.Join(",", Features)}]" : "");
}

static class Stats
{
    public static double Std(double[] values)
    {
        var mean = values.Average();
        return Math.Sqrt(values.Average(v => (v - mean) * (v - mean)));
    }
}

/// <summary>An RGB capture with the area statistics the checks use.</summary>
sealed class Picture(int width, int height, byte[] pixels)
{
    public int Width { get; } = width;
    public int Height { get; } = height;

    public static Picture From(Rgb rgb) => new(rgb.Width, rgb.Height, rgb.Pixels);

    public (int R, int G, int B) At(int x, int y)
    {
        var p = (y * Width + x) * 3;
        return (pixels[p], pixels[p + 1], pixels[p + 2]);
    }

    double Luma(int x, int y)
    {
        var (r, g, b) = At(x, y);
        return r * .2126 + g * .7152 + b * .0722;
    }

    public double[] Luminance((int Left, int Top, int Right, int Bottom) area)
    {
        var values = new List<double>();
        for (var y = area.Top; y < area.Bottom; y++)
            for (var x = area.Left; x < area.Right; x++)
                values.Add(Luma(x, y));
        return [.. values];
    }

    /// <summary>The mean over rows [top, bottom) of each full row's luminance deviation.</summary>
    public double RowNoise(int top, int bottom) =>
        Enumerable.Range(top, bottom - top).Average(y => Stats.Std(Luminance((0, y, Width, y + 1))));

    public double MeanDifference(Picture other) => pixels.Zip(other.Pixels()).Average(p => Math.Abs(p.First - p.Second));

    public byte[] Pixels() => pixels;

    public byte[] Png()
    {
        var rgba = new byte[Width * Height * 4];
        for (int i = 0, j = 0; i < pixels.Length; i += 3, j += 4)
            (rgba[j], rgba[j + 1], rgba[j + 2], rgba[j + 3]) = (pixels[i], pixels[i + 1], pixels[i + 2], 255);
        return PngWriter.Encode(Width, Height, rgba);
    }
}

static class Posix
{
    [DllImport("libc", SetLastError = true)]
    internal static extern int link(string source, string target);
}
