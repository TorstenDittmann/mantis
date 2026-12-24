// Draw the photo scan of samples/Kopje as clusters, far away and close up, and compare it with every triangle of the scan
// and with its ordinary levels, on both backends.
// Usage: dotnet run tests/clusters-smoke.cs -- [--native | --web] [--out NEW_DIRECTORY]
// Its JPEG textures need Python 3 with Pillow.
// --measure PREPARED_ASSETS WIDTH HEIGHT prints frame times, triangles and memory for the scan "scan" of another project
// instead, which must have clusters. Without numbers it measures the boulder at 480 by 270.
// --measure-dense WIDTH HEIGHT does the same with a rock wall of 1.5 million triangles that it computes, so it needs
// neither a download nor Python.
// CI geometry: Compare a photo scan drawn as clusters with every triangle of it on both backends
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

string[] modes = ["source", "levels", "off", "wait", "stream", "tight", "lit-source", "lit-wait", "lit-stream", "taa-source", "taa-wait"];
const int Shots = 4;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-clusters-");
    string native = Path.Combine(scratch.Path, "native"), web = Path.Combine(scratch.Path, "web");
    if (args is ["--measure", ..])
    {
        RenderProbe.Build(native, "clusters", web: false, game: true, args.Length > 1 ? Path.GetFullPath(args[1]) : Prepare(scratch.Path));
        string width = args.Length > 3 ? args[2] : "480", height = args.Length > 3 ? args[3] : "270";
        foreach (var mode in new[] { "lit-levels", "lit-stream" }) Console.Write(RenderProbe.Native(native, TimeSpan.FromMinutes(5), "measure", mode, width, height));
        return;
    }
    if (args is ["--measure-dense", var wide, var high])
    {
        string root = Path.Combine(scratch.Path, "wall");
        Directory.CreateDirectory(Path.Combine(root, "Art"));
        Wall(Path.Combine(root, "Art"));
        RenderProbe.Build(native, "clusters", web: false, game: true, PrepareScan(root, "wall.gltf"));
        foreach (var mode in new[] { "lit-source", "lit-levels", "lit-stream" }) Console.Write(RenderProbe.Native(native, TimeSpan.FromMinutes(5), "measure", mode, wide, high));
        return;
    }
    bool nativeOnly = args.Contains("--native"), webOnly = args.Contains("--web");
    var output = RenderProbe.OutDirectory([.. args.Where(a => a is not ("--native" or "--web"))], "clusters-smoke.cs");
    string assets = Prepare(scratch.Path);
    if (!webOnly)
    {
        RenderProbe.Build(native, "clusters", web: false, game: true, assets);
        var runs = new List<JsonNode[]>();
        foreach (var some in modes.Chunk(3))
            runs.AddRange(await Task.WhenAll(some.Select(mode => Task.Run(() => RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromMinutes(3), mode))))));
        Compare(false, native, output, modes.Zip(runs).ToDictionary(r => r.First, r => r.Second));
    }
    if (nativeOnly) return;
    RenderProbe.Build(web, "clusters", web: true, game: true, assets);
    var results = await RenderProbe.WebGpu(web, "clusters", modes.Select(mode => (mode, (object?)new { mode, shots = Shots })));
    Compare(true, web, output, modes.ToDictionary(mode => mode, mode => (JsonNode[])[.. results[mode]!.AsArray().Select(n => n!)]));
});

static void Compare(bool web, string folder, string? output, Dictionary<string, JsonNode[]> runs)
{
    var platform = web ? "web" : "native";
    var images = new Dictionary<string, Rgb[]>();
    foreach (var (mode, run) in runs)
    {
        Check.Equal(Shots, run.Length);
        images[mode] = [.. run.Select((result, i) => RenderProbe.Frame(result, web, Path.Combine(folder, $"{mode}-{i}.png"), output, $"{platform}-{mode}-{i}"))];
        foreach (var report in run)
        {
            Console.WriteLine($"{platform} {mode,-10} {report.ToJsonString()}");
            bool clusters = mode.EndsWith("wait") || mode.EndsWith("stream") || mode == "tight";
            Check.Equal(clusters, (bool)report["active"]!);
            Check.That((long)report["used"]! <= (long)report["budget"]!, (platform, mode, "budget"));
            if (mode != "tight") Check.Equal(0, (int)report["missing"]!);
        }
    }
    for (int i = 0; i < Shots; i++)
    {
        foreach (var (mode, reference) in new[] { ("levels", "source"), ("wait", "source"), ("tight", "source"), ("lit-wait", "lit-source"), ("taa-wait", "taa-source") })
        {
            var (a, b) = (images[mode][i], images[reference][i]);
            double mean = a.MeanDifference(b);
            int cracks = Cracks(a, b);
            Console.WriteLine($"{platform} view {i}: {mode} and {reference} differ by {mean:0.000} on average, {a.CountPixelsDifferingBy(b, 24)} of {a.Width * a.Height} pixels by more than 24, {cracks} pixels show through");
            // Too little memory costs detail, never the surface itself.
            Check.Equal(0, cracks);
            // A simplified surface may lie a pixel away, which moves its texture as much.
            if (mode is "wait" or "lit-wait" or "taa-wait") Check.That(mean < 3, (platform, i, mode, "differs from every triangle"));
        }
        Check.That(images["off"][i].SameAs(images["levels"][i]), (platform, i, "a host without clusters does not draw the ordinary levels"));
        Check.That(images["stream"][i].SameAs(images["wait"][i]), (platform, i, "background loads end at another picture"));
        // A shadow shows any finer clusters that are there for the camera's sake, now or before.
        double shadows = images["lit-stream"][i].MeanDifference(images["lit-wait"][i]);
        Console.WriteLine($"{platform} view {i}: lit-stream and lit-wait differ by {shadows:0.000} on average");
        Check.That(shadows < .5, (platform, i, "background loads end at other shadows"));
        Check.That((int)runs["wait"][i]["triangles"]! < (int)runs["source"][i]["triangles"]! * .6, (platform, i, "clusters save too little"));
    }
    var (there, back) = (images["wait"][0], images["wait"][^1]);
    Console.WriteLine($"{platform}: the way back changes {there.CountPixelsDifferingBy(back, 0)} pixels by up to {there.MaxChannelDifference(back)}");
    Check.That(there.SameAs(back), (platform, "the way back ends at another picture"));
    Check.That((long)runs["wait"][2]["used"]! > 4 * (long)runs["wait"][0]["used"]!, (platform, "nothing loaded for the close-up"));
    Check.That((long)runs["tight"][2]["missing"]! > 0, (platform, "the tight budget holds everything"));
    Check.That((long)runs["tight"][2]["used"]! > (long)runs["tight"][2]["budget"]! / 2, (platform, "the tight budget stays empty"));
    Check.That((int)runs["lit-wait"][2]["shadow"]! > 0, (platform, "no clusters in the sun shadow"));
}

// Pixels that show the magenta background where the picture of every triangle has none close by.
static int Cracks(Rgb image, Rgb whole)
{
    static bool Background(Rgb of, int x, int y) => of.Pixel(x, y) is var (r, g, b) && Math.Min(r, b) - g > 60;
    int count = 0;
    for (int y = 0; y < image.Height; y++)
        for (int x = 0; x < image.Width; x++)
        {
            if (!Background(image, x, y)) continue;
            bool near = false;
            for (int v = Math.Max(0, y - 2); v <= Math.Min(image.Height - 1, y + 2) && !near; v++)
                for (int u = Math.Max(0, x - 2); u <= Math.Min(image.Width - 1, x + 2) && !near; u++) near = Background(whole, u, v);
            if (!near) count++;
        }
    return count;
}

static string Prepare(string scratch)
{
    string root = Path.Combine(scratch, "prepared"), art = Path.Combine(Repo.Root, "samples", "Kopje", "Art");
    foreach (var file in Directory.GetFiles(art, "*", SearchOption.AllDirectories))
    {
        string target = Path.Combine(root, "Art", Path.GetRelativePath(art, file));
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Copy(file, target);
    }
    return PrepareScan(root, "namaqualand_boulder_02_2k.gltf");
}

static string PrepareScan(string root, string file)
{
    File.WriteAllText(Path.Combine(root, "Game.csproj"), "<Project/>");
    File.WriteAllText(Path.Combine(root, "Art", "prepare.json"), $$"""
        {
          "textures": { "formats": ["bc"] },
          "scans": { "scan": { "source": "{{file}}", "collision": true, "clusters": true } },
          "licenses": { "{{file}}": { "title": "Scan", "author": "{{(file == "wall.gltf" ? "This test" : "Poly Haven")}}", "license": "CC0-1.0", "source": "https://polyhaven.com/a/namaqualand_boulder_02" } }
        }
        """);
    Console.WriteLine(Cli.Json("prepare", "--project", root)["scans"]!["scan"]!.ToJsonString());
    return Path.Combine(root, "Assets");
}

// A rock wall of 40 by 20 meters with ledges, from noise. Every machine computes about the same one.
static void Wall(string art)
{
    const int Columns = 1240, Rows = 620, Side = 512;
    var data = new MemoryStream();
    var write = new BinaryWriter(data);
    var points = new Vector3[(Columns + 1) * (Rows + 1)];
    Parallel.For(0, Rows + 1, y =>
    {
        for (int x = 0; x <= Columns; x++)
        {
            var at = new Vector2(x * 40f / Columns, y * 20f / Rows);
            float depth = 0, size = 3;
            for (int octave = 0; octave < 8; octave++, size *= .5f) depth += (Noise(at / size + new Vector2(octave * 17, octave * 31)) - .5f) * size * .7f;
            // Ledges lean out and fall back.
            float ledge = at.Y / 2.5f + Noise(at / 6) * 2;
            points[y * (Columns + 1) + x] = new(at.X - 20, at.Y, depth + (ledge - MathF.Floor(ledge)) * .8f - at.Y * .25f);
        }
    });
    Vector3 low = new(float.MaxValue), top = new(float.MinValue);
    foreach (var p in points)
    {
        (low, top) = (Vector3.Min(low, p), Vector3.Max(top, p));
        write.Write(p.X); write.Write(p.Y); write.Write(p.Z);
    }
    for (int y = 0; y <= Rows; y++)
        for (int x = 0; x <= Columns; x++)
        {
            Vector3 At(int c, int r) => points[Math.Clamp(r, 0, Rows) * (Columns + 1) + Math.Clamp(c, 0, Columns)];
            var n = Vector3.Normalize(Vector3.Cross(At(x + 1, y) - At(x - 1, y), At(x, y + 1) - At(x, y - 1)));
            write.Write(n.X); write.Write(n.Y); write.Write(n.Z);
        }
    for (int y = 0; y <= Rows; y++)
        for (int x = 0; x <= Columns; x++) { write.Write((float)x / Columns); write.Write((float)y / Rows); }
    for (int y = 0; y < Rows; y++)
        for (int x = 0; x < Columns; x++)
        {
            int a = y * (Columns + 1) + x, b = a + Columns + 1;
            foreach (int i in (ReadOnlySpan<int>)[a, a + 1, b + 1, a, b + 1, b]) write.Write(i);
        }
    File.WriteAllBytes(Path.Combine(art, "wall.bin"), data.ToArray());
    var pixels = new byte[Side * Side * 4];
    for (int i = 0; i < Side * Side; i++)
    {
        float light = .3f + .4f * Noise(new Vector2(i % Side, i / Side) / 9);
        (pixels[i * 4], pixels[i * 4 + 1], pixels[i * 4 + 2], pixels[i * 4 + 3]) = ((byte)(light * 255), (byte)(light * 220), (byte)(light * 180), 255);
    }
    File.WriteAllBytes(Path.Combine(art, "wall.png"), PngWriter.Encode(Side, Side, pixels));
    int count = points.Length, indices = Columns * Rows * 6;
    string box = FormattableString.Invariant($"\"min\":[{low.X},{low.Y},{low.Z}],\"max\":[{top.X},{top.Y},{top.Z}]");
    File.WriteAllText(Path.Combine(art, "wall.gltf"), $$"""
        {
          "asset": { "version": "2.0" }, "scene": 0, "scenes": [{ "nodes": [0] }], "nodes": [{ "mesh": 0 }],
          "meshes": [{ "primitives": [{ "attributes": { "POSITION": 0, "NORMAL": 1, "TEXCOORD_0": 2 }, "indices": 3, "material": 0 }] }],
          "materials": [{ "pbrMetallicRoughness": { "baseColorTexture": { "index": 0 }, "metallicFactor": 0 } }],
          "textures": [{ "source": 0 }], "images": [{ "uri": "wall.png" }],
          "buffers": [{ "uri": "wall.bin", "byteLength": {{data.Length}} }],
          "bufferViews": [
            { "buffer": 0, "byteOffset": 0, "byteLength": {{count * 12}} }, { "buffer": 0, "byteOffset": {{count * 12}}, "byteLength": {{count * 12}} },
            { "buffer": 0, "byteOffset": {{count * 24}}, "byteLength": {{count * 8}} }, { "buffer": 0, "byteOffset": {{count * 32}}, "byteLength": {{indices * 4}} }],
          "accessors": [
            { "bufferView": 0, "componentType": 5126, "count": {{count}}, "type": "VEC3", {{box}} }, { "bufferView": 1, "componentType": 5126, "count": {{count}}, "type": "VEC3" },
            { "bufferView": 2, "componentType": 5126, "count": {{count}}, "type": "VEC2" }, { "bufferView": 3, "componentType": 5125, "count": {{indices}}, "type": "SCALAR" }]
        }
        """);
}

static float Noise(Vector2 at)
{
    static float Hash(int x, int y)
    {
        uint h = unchecked((uint)x * 374761393u + (uint)y * 668265263u);
        h = unchecked((h ^ h >> 13) * 1274126177u);
        return ((h ^ h >> 16) & 0xffff) / 65535f;
    }
    int x = (int)MathF.Floor(at.X), y = (int)MathF.Floor(at.Y);
    var f = at - new Vector2(x, y);
    f = f * f * (new Vector2(3) - 2 * f);
    return float.Lerp(float.Lerp(Hash(x, y), Hash(x + 1, y), f.X), float.Lerp(Hash(x, y + 1), Hash(x + 1, y + 1), f.X), f.Y);
}
