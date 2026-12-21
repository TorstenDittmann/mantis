// Exercise scene preparation through CLI, MCP and the generated headless host.
// Usage: dotnet run tests/scene-assets-smoke.cs -- [--package Mantis.Cli.Local.VERSION.nupkg] [--pillow]
//
// Without --package it uses the Release CLI of this checkout. With it, it installs that local tool package.
// --pillow also exercises JPEG conversion and indexed PNG preservation in the same model.
// Only the JPEG requires Python 3 with Pillow on PATH.
#:project Support/Mantis.TestSupport.csproj
#:package SkiaSharp@3.119.1
#:package SkiaSharp.NativeAssets.Linux.NoDependencies@3.119.1
#:property PublishAot=false
using System.Buffers.Binary;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Mantis.TestSupport;
using SkiaSharp;

const string Credit = "loose/courtyard.bin";
var sample = Path.Combine(Repo.Root, "samples", "Threshold", "Assets", "courtyard.glb");
var scenes = new Dictionary<string, string> { ["gate"] = "loose/courtyard.gltf", ["second"] = "courtyard.glb" };

string? package = null;
var convert = false;
for (var i = 0; i < args.Length; i++)
{
    if (args[i] == "--package" && i + 1 < args.Length)
        package = args[++i];
    else if (args[i] == "--pillow")
        convert = true;
    else
    {
        Console.Error.WriteLine("Usage: dotnet run tests/scene-assets-smoke.cs -- [--package Mantis.Cli.Local.VERSION.nupkg] [--pillow]");
        return 2;
    }
}

var work = Directory.CreateTempSubdirectory("mantis-scene-").FullName;
try
{
    return await Check.Run(() =>
    {
        Exercise(Paths.Real(work));
        return Task.CompletedTask;
    });
}
finally
{
    Directory.Delete(work, true);
}

static (JsonObject Doc, byte[] Blob) Unpack(string path)
{
    var data = File.ReadAllBytes(path);
    var span = data.AsSpan();
    var size = BinaryPrimitives.ReadInt32LittleEndian(span[12..]);
    Check.That(Encoding.ASCII.GetString(data, 0, 4) == "glTF" && BinaryPrimitives.ReadInt32LittleEndian(span[4..]) == 2
        && BinaryPrimitives.ReadInt32LittleEndian(span[8..]) == data.Length && Encoding.ASCII.GetString(data, 16, 4) == "JSON", path);
    var doc = JsonNode.Parse(data.AsSpan(20, size))!.AsObject();
    var blob = data[(28 + size)..];
    Check.That(BinaryPrimitives.ReadInt32LittleEndian(span[(20 + size)..]) == blob.Length && Encoding.ASCII.GetString(data, 24 + size, 4) == "BIN\0", path);
    var buffers = doc["buffers"]!.AsArray();
    Check.That(buffers.Count == 1 && buffers[0]!["uri"] is null, path);
    var spare = blob.Length - (int)buffers[0]!["byteLength"]!;
    Check.That(spare is >= 0 and <= 3, path);
    return (doc, blob);
}

static byte[] Part(byte[] blob, JsonNode view)
{
    var start = (int?)view["byteOffset"] ?? 0;
    var length = (int)view["byteLength"]!;
    Check.That((int)view["buffer"]! == 0 && start % 4 == 0 && start + length <= blob.Length, view);
    return blob[start..(start + length)];
}

// RGBA pixels of an image file, decoded without premultiplying.
static (int Width, int Height, byte[] Rgba) Decode(byte[] encoded)
{
    using var bitmap = SKBitmap.Decode(encoded, new SKImageInfo { ColorType = SKColorType.Rgba8888, AlphaType = SKAlphaType.Unpremul })
        ?? SKBitmap.Decode(encoded);
    Check.That(bitmap is not null, "Undecodable image");
    using var rgba = bitmap!.ColorType == SKColorType.Rgba8888 && bitmap.AlphaType != SKAlphaType.Premul
        ? bitmap.Copy()
        : bitmap.Copy(SKColorType.Rgba8888);
    var pixels = rgba.Bytes;
    if (bitmap.AlphaType == SKAlphaType.Opaque)
        for (var i = 3; i < pixels.Length; i += 4)
            pixels[i] = 255;
    return (rgba.Width, rgba.Height, pixels);
}

static Dictionary<string, (long Time, string? Hash)> Snapshot(string root, bool times = true) => Workbench.Snapshot(root, times);

void Exercise(string work)
{
    var bench = new Workbench(work);
    var project = Path.Combine(work, "Scene Probe");
    bench.UseCli(package);
    JsonNode Tool(int code, params object[] rest) => bench.Json(project, rest, code);
    JsonNode Mcp(string name, JsonObject? arguments = null, bool error = false) => bench.Mcp(project, "scene-smoke", name, arguments, error);
    JsonObject CheckOnly() => new() { ["check"] = true };

    bench.Execute([.. bench.Mantis, "new", project]);
    if (package is not null)
        Workbench.SdkInside(project);
    string art = Path.Combine(project, "Art"), assets = Path.Combine(project, "Assets");
    var doc = Fixture(art);
    var recipe = new JsonObject
    {
        ["scenes"] = new JsonObject(scenes.Select(s => KeyValuePair.Create(s.Key, (JsonNode?)s.Value))),
        ["licenses"] = new JsonObject { [Credit] = "Geometry credit" },
    };
    var source = Path.Combine(art, "prepare.json");
    File.WriteAllText(source, recipe.ToJsonString());
    var initial = Snapshot(project);
    var stale = Tool(1, "prepare", "--check");
    var missing = stale["missingLicenses"]!.AsArray().Select(m => (string)m!).ToList();
    Check.That((string?)stale["status"] == "stale" && missing.Count == 7 && !missing.Contains(Credit), stale);
    Check.That(JsonNode.DeepEquals(JsonNode.Parse((string)Mcp("prepare", CheckOnly(), true)!), stale));
    Check.That(Workbench.Same(Snapshot(project), initial), "Freshness check wrote into an unprepared project");

    recipe["license"] = "Original fixture";
    File.WriteAllText(source, recipe.ToJsonString());
    var first = Tool(0, "prepare");
    Check.That((string?)first["status"] == "prepared"
        && first["scenesPacked"]!.AsArray().Select(s => (string)s!).ToHashSet().SetEquals(scenes.Values), first);
    var original = Inspect(art, assets, first, doc);
    var lastGood = Snapshot(assets);
    var current = Tool(0, "prepare", "--check");
    Check.That((bool)current["cached"]! && current["scenesPacked"]!.AsArray().Count == 0 && current["changed"]!.AsArray().Count == 0, current);
    Check.That(JsonNode.DeepEquals(current, Mcp("prepare", CheckOnly())) && JsonNode.DeepEquals(current, Mcp("prepare")));
    Check.That(Workbench.Same(Snapshot(assets), lastGood), "Cache rewrote prepared scenes");
    var check = Mcp("check");
    InspectGame(check, original);
    Check.That(JsonNode.DeepEquals(Tool(0, "check", "--no-build"), check));

    var images = doc["images"]!.AsArray();
    var target = "loose/" + (string)images[0]!["uri"]!;
    var texture = Path.Combine(art, target);
    var timestamp = File.GetLastWriteTimeUtc(texture);
    File.Delete(texture);
    Check.That(((string)Tool(2, "prepare")!).Contains(target));
    File.WriteAllText(texture, "corrupt texture");
    Check.That(((string)Mcp("prepare", error: true)!).Contains("PNG"));
    Check.That(Workbench.Same(Snapshot(assets), lastGood), "A failed import changed the last valid output");

    // Replace one image with another checked-in PNG, retaining the old timestamp.
    File.WriteAllBytes(texture, File.ReadAllBytes(Path.Combine(art, "loose", (string)images[1]!["uri"]!)));
    File.SetLastWriteTimeUtc(texture, timestamp);
    File.SetLastAccessTimeUtc(texture, timestamp);
    stale = JsonNode.Parse((string)Mcp("prepare", CheckOnly(), true)!)!;
    Check.That((string?)stale["status"] == "stale" && Workbench.Text(stale["changed"]) == new JsonArray(target).ToJsonString(), stale);
    Check.That(Workbench.Same(Snapshot(assets), lastGood), "Stale check rewrote prepared assets");
    var updated = Mcp("prepare");
    Check.That((string?)updated["fingerprint"] == (string?)stale["fingerprint"] && (string?)updated["fingerprint"] != (string?)first["fingerprint"]);
    Check.That(Workbench.Text(updated["scenesPacked"]) == new JsonArray(scenes["gate"]).ToJsonString()
        && Workbench.Text(updated["changed"]) == new JsonArray(target).ToJsonString(), updated);
    var paths = Inspect(art, assets, updated, doc);
    Check.That(paths["gate"] != original["gate"] && paths["second"] == original["second"]);
    Check.That(Workbench.Sha(File.ReadAllBytes(Path.Combine(assets, paths["second"]))) == lastGood[paths["second"]].Hash);

    if (convert)
    {
        // A JPEG replaces one map and another becomes a 16-color palette PNG.
        JsonNode jpeg = images[2]!, palette = images[3]!;
        var old = Path.Combine(art, "loose", (string)jpeg["uri"]!);
        (jpeg["uri"], jpeg["mimeType"]) = ("maps/photo.jpg", "image/jpeg");
        var (width, height, rgba) = Decode(File.ReadAllBytes(old));
        using (var bitmap = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Opaque)))
        {
            var opaque = (byte[])rgba.Clone();
            for (var i = 3; i < opaque.Length; i += 4)
                opaque[i] = 255;
            System.Runtime.InteropServices.Marshal.Copy(opaque, 0, bitmap.GetPixels(), opaque.Length);
            // Full chroma resolution leaves no upsampling choice to the decoder.
            using var pixmap = bitmap.PeekPixels()!;
            using var encoded = pixmap.Encode(new SKJpegEncoderOptions(90, SKJpegEncoderDownsample.Downsample444, SKJpegEncoderAlphaOption.Ignore))!;
            File.WriteAllBytes(Path.Combine(art, "loose", (string)jpeg["uri"]!), encoded.ToArray());
        }
        File.Delete(old);
        var path = Path.Combine(art, "loose", (string)palette["uri"]!);
        var (w, h, colors) = Decode(File.ReadAllBytes(path));
        File.WriteAllBytes(path, Quantize(w, h, colors));
        File.WriteAllText(Path.Combine(art, scenes["gate"]), doc.ToJsonString());
        updated = Tool(0, "prepare");
        Check.That(Workbench.Text(updated["scenesPacked"]) == new JsonArray(scenes["gate"]).ToJsonString(), updated);
        paths = Inspect(art, assets, updated, doc, converted: true);
        Check.That(paths["second"] == original["second"]);
    }

    var rebuilt = Tool(0, "check");
    InspectGame(rebuilt, paths);
    Check.That((string?)rebuilt["build"] != (string?)check["build"]);
    var run = Tool(0, "run", "--no-build", "--json", "--verify", "--expect-complete");
    Check.That((bool)run["verified"]! && (int)run["tick"]! == 210 && (string?)run["build"] == (string?)rebuilt["build"], run);
    var cold = Path.Combine(work, "Cold Probe");
    bench.Execute([.. bench.Mantis, "new", cold]);
    CopyTree(art, Path.Combine(cold, "Art"));
    var fresh = JsonNode.Parse(bench.Execute([.. bench.Mantis, "prepare", "--project", cold]))!;
    Check.That(!(bool)fresh["cached"]! && (string?)fresh["fingerprint"] == (string?)updated["fingerprint"], fresh);
    var baseline = Snapshot(Path.Combine(cold, "Assets"), false);
    var incremental = Snapshot(assets, false);
    var changed = baseline.Keys.Union(incremental.Keys)
        .Where(p => !baseline.TryGetValue(p, out var a) || !incremental.TryGetValue(p, out var b) || a != b).ToList();
    Check.That(changed.Count == 0, $"Cold and incremental outputs differ in {string.Join(", ", changed)}");
    Console.WriteLine("Verified scene dependency tracking, rollback, cached and cold builds, CLI and MCP."
        + (convert ? " JPEG conversion and indexed PNG preservation verified." : ""));
}

// Produce loose glTF without leaving any image bytes in the geometry file.
JsonObject Fixture(string art)
{
    var loose = Path.Combine(art, "loose");
    Directory.CreateDirectory(Path.Combine(loose, "maps"));
    File.Copy(sample, Path.Combine(art, scenes["second"]));
    var (doc, blob) = Unpack(sample);
    var views = doc["bufferViews"]!.AsArray();
    var images = new Dictionary<int, string>();
    foreach (var image in doc["images"]!.AsArray().Select(i => i!.AsObject()))
    {
        var index = (int)image["bufferView"]!;
        image.Remove("bufferView");
        Check.That((string?)image["mimeType"] == "image/png" && Regex.IsMatch((string)image["name"]!, "^[a-z]+\\z"), image);
        var uri = "maps/" + (string)image["name"]! + ".png";
        image["uri"] = uri;
        images[index] = uri;
        File.WriteAllBytes(Path.Combine(loose, uri), Part(blob, views[index]!));
    }
    Check.That(images.Count == 5, images.Count);
    using var geometry = new MemoryStream();
    var kept = new JsonArray();
    var remap = new Dictionary<int, int>();
    for (var i = 0; i < views.Count; i++)
    {
        if (images.ContainsKey(i))
            continue;
        remap[i] = kept.Count;
        var view = views[i]!.DeepClone().AsObject();
        view["byteOffset"] = (int)geometry.Length;
        kept.Add(view);
        geometry.Write(Part(blob, views[i]!));
        geometry.Write(new byte[(4 - geometry.Length % 4) % 4]);
    }
    foreach (var accessor in doc["accessors"]!.AsArray())
        accessor!["bufferView"] = remap[(int)accessor["bufferView"]!];
    doc["bufferViews"] = kept;
    doc["buffers"] = new JsonArray(new JsonObject { ["uri"] = "courtyard.bin", ["byteLength"] = (int)geometry.Length });
    File.WriteAllBytes(Path.Combine(art, Credit), geometry.ToArray());
    File.WriteAllText(Path.Combine(art, scenes["gate"]), doc.ToJsonString());
    return doc;
}

Dictionary<string, string> Inspect(string art, string assets, JsonNode prepared, JsonObject doc, bool converted = false)
{
    Check.That((int)prepared["scenes"]! == 2 && prepared["missingLicenses"]!.AsArray().Count == 0, prepared);
    var paths = JsonNode.Parse(File.ReadAllBytes(Path.Combine(assets, "manifest.json")))!["scenes"]!.AsObject()
        .ToDictionary(p => p.Key, p => (string)p.Value!);
    Check.That(paths.Keys.ToHashSet().SetEquals(scenes.Keys), string.Join(", ", paths.Keys));
    var meta = JsonNode.Parse(File.ReadAllBytes(Path.Combine(assets, "Prepared", "metadata.json")))!;
    Check.That((string?)meta["fingerprint"] == (string?)prepared["fingerprint"] && (string?)meta["license"] == "Original fixture", meta);
    var images = doc["images"]!.AsArray();
    var expected = scenes.Values.Append(Credit).Concat(images.Select(i => "loose/" + (string)i!["uri"]!)).ToHashSet();
    var dependencies = meta["dependencies"]!.AsObject();
    Check.That(dependencies.Select(d => d.Key).ToHashSet().SetEquals(expected), meta);
    foreach (var (name, dependency) in dependencies)
        Check.That((string?)dependency!["sha256"] == Workbench.Sha(File.ReadAllBytes(Path.Combine(art, name))), name);
    Check.That((string?)dependencies[Credit]!["license"] == "Geometry credit", meta);
    foreach (var (key, path) in paths)
    {
        var entry = meta["scenes"]![scenes[key]]!;
        var deps = key == "gate" ? expected.Where(e => e != scenes["second"]) : [scenes["second"]];
        Check.That(Workbench.Text(entry["sources"]) == new JsonArray([.. deps.Order(StringComparer.Ordinal).Select(d => (JsonNode)d)]).ToJsonString()
            && (string?)entry["output"] == path, entry);
        var file = (string)meta["files"]![path]!;
        Check.That(path == $"Prepared/{file}.glb" && file == Workbench.Sha(File.ReadAllBytes(Path.Combine(assets, path))), path);
        var (model, blob) = Unpack(Path.Combine(assets, path));
        foreach (var field in new[] { "nodes", "meshes", "materials", "samplers", "textures" })
            Check.That(JsonNode.DeepEquals(model[field], doc[field]), field);
        var packed = model["images"]!.AsArray();
        Check.That(packed.Count == images.Count, model["images"]);
        for (var i = 0; i < packed.Count; i++)
        {
            JsonNode image = packed[i]!, origin = images[i]!;
            Check.That((string?)image["name"] == (string?)origin["name"] && (string?)image["mimeType"] == "image/png" && image["uri"] is null, image);
            var encoded = Part(blob, model["bufferViews"]![(int)image["bufferView"]!]!);
            if (key != "gate")
                continue;
            var raw = File.ReadAllBytes(Path.Combine(art, "loose", (string)origin["uri"]!));
            if (converted)
            {
                // Preserve the indexed fixture byte for byte. JPEG conversion still
                // produces RGB or RGBA. Independently verify decoded pixels below.
                Check.That(encoded.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) && encoded[24] == 8
                    && (i == 3 ? encoded[25] == 3 : encoded[25] is 2 or 6), origin);
                if (i == 3) Check.That(encoded.AsSpan().SequenceEqual(raw), origin);
                var (pw, ph, pixels) = Decode(encoded);
                var (rw, rh, reference) = Decode(raw);
                Check.That(pw == rw && ph == rh, origin);
                Check.That(pixels.AsSpan().SequenceEqual(reference), $"{origin["uri"]} decodes differently after conversion");
            }
            else
                Check.That(encoded.AsSpan().SequenceEqual(raw), origin);
        }
    }
    return paths;
}

void InspectGame(JsonNode result, Dictionary<string, string> paths)
{
    var assets = result["assets"]!.AsArray();
    Check.That(assets.Count == 2 && assets.Select(a => (string)a!["Id"]!).ToHashSet().SetEquals(paths.Keys), result);
    foreach (var item in assets)
    {
        Check.That((string?)item!["Kind"] == "scene" && paths[(string)item["Id"]!] == (string?)item["Source"], item);
        Check.That((int)item["Nodes"]! == 10 && (int)item["Primitives"]! == 17 && (int)item["Materials"]! == 8, item);
        Check.That((int)item["Vertices"]! == 28788 && (int)item["Triangles"]! == 18151 && item["Diagnostics"]!.AsArray().Count == 0, item);
    }
}

// Map every pixel to one of 16 colors, chosen by brightness, and write a palette PNG.
static byte[] Quantize(int width, int height, byte[] rgba)
{
    var count = width * height;
    var bins = new int[count];
    var sums = new long[16, 4];
    for (var i = 0; i < count; i++)
    {
        var brightness = (rgba[4 * i] * 299 + rgba[4 * i + 1] * 587 + rgba[4 * i + 2] * 114) / 1000;
        var bin = bins[i] = brightness * 16 / 256;
        sums[bin, 0] += rgba[4 * i];
        sums[bin, 1] += rgba[4 * i + 1];
        sums[bin, 2] += rgba[4 * i + 2];
        sums[bin, 3]++;
    }
    var palette = Enumerable.Range(0, 16).Select(b => sums[b, 3] == 0 ? ((byte)0, (byte)0, (byte)0)
        : ((byte)(sums[b, 0] / sums[b, 3]), (byte)(sums[b, 1] / sums[b, 3]), (byte)(sums[b, 2] / sums[b, 3]))).ToList();
    return PngWriter.EncodeIndexed(width, height, bins.Select(b => (byte)b).ToArray(), palette);
}

static void CopyTree(string source, string target)
{
    Directory.CreateDirectory(target);
    foreach (var file in Directory.EnumerateFiles(source))
        File.Copy(file, Path.Combine(target, Path.GetFileName(file)));
    foreach (var folder in Directory.EnumerateDirectories(source))
        CopyTree(folder, Path.Combine(target, Path.GetFileName(folder)));
}
