// A surface function that discards pixels must leave them out of the camera depth and the motion vectors too, or the world
// behind them is missing. Compare a sheet whose function cuts a slot with one whose mesh has the slot: plain, with maps, with a
// vertex function, unlit and in first person, for every pass that reads the depth.
// Usage: dotnet run tests/cut-smoke.cs -- [--out NEW_DIRECTORY]
// CI materials: See the world through what a surface function cuts away on Vulkan and in the browser
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 192, Height = 128;
const string Cut = "    if (i.uv.x > .25 && i.uv.x < .75) discard;\n";
const string Wave = "void vertex(inout Vertex v, VertexInput i) { v.position.y += .1 * sin(i.time * 9. + i.local.x * 6.); }\n";
string[] passes = ["bare", "early", "full", "full-fused"], kinds = ["", "-maps", "-moved", "-moved-maps", "-unlit", "-own"];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "cut-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-cut-");
    string assets = Prepare(scratch.Path), native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "cut", web: false, sources: assets);
    RenderProbe.Build(browser, "cut", web: true, sources: assets);
    foreach (var quality in new[] { "review", "cinematic" })
    {
        // Four samples keep a depth of their own, so the ways to share one are the same there.
        string[] pairs = [.. from pass in quality == "review" ? passes : ["full"] from kind in kinds select pass + kind];
        string[] shots = [.. pairs.SelectMany(p => new[] { p, p + "-cut" })];
        var lines = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromMinutes(3), [quality, .. shots])).ToArray();
        Check.That((int)lines[0]["samples"]! == (quality == "review" ? 1 : 4), lines[0]["samples"]);
        if (quality == "review") Check.That((bool)lines[Array.IndexOf(shots, "full-fused-cut")]["fused"]!, "sharing the depth");
        Verify("desktop", quality, shots, [.. shots.Select(shot => File.ReadAllBytes(Path.Combine(native, $"{quality}-{shot}.png")))], output);
        foreach (var pair in pairs.Where(p => p.StartsWith("full"))) Motion(pair, Vectors(pair), Vectors(pair + "-cut"));
        var pages = await RenderProbe.WebGpu(browser, "cut", [(quality, new { shots, quality })]);
        Verify("browser", quality, shots, [.. pages[quality]!.AsArray().Select(png => Convert.FromBase64String((string)png!))], output);

        float[] Vectors(string shot) => [.. lines[Array.IndexOf(shots, shot)]["motion"]!.AsArray().Select(v => (float)v!)];
    }
});

void Verify(string host, string quality, string[] shots, byte[][] pngs, string? output)
{
    if (output is not null)
        for (int i = 0; i < shots.Length; i++) File.WriteAllBytes(Path.Combine(output, $"{host}-{quality}-{shots[i]}.png"), pngs[i]);
    var images = shots.Zip(pngs).ToDictionary(p => p.First, p => Rgb.FromPng(p.Second));
    int worst = 0;
    foreach (string pair in shots.Where(s => !s.EndsWith("-cut")))
    {
        // With four samples a mesh has smooth edges. What a function cuts has not.
        int off = images[pair].CountPixelsDifferingBy(images[pair + "-cut"], 8);
        worst = Math.Max(worst, off);
        Check.That(off < (quality == "review" ? 40 : 800), (host, quality, pair, "the slot shows something else", off));
    }
    string plain = shots[0], unlit = shots.First(s => s.EndsWith("-unlit"));
    int sheet = images[plain].CountPixelsDifferingBy(images[unlit], 8);
    Check.That(sheet > 500, (host, quality, "the sheet is not in the picture", sheet));
    Console.WriteLine($"{host} {quality}: at most {worst} of {Width * Height} pixels tell a cut from a missing piece");
}

// Behind the slot the wall moves, and what is left of the sheet moves in its own way.
void Motion(string pair, float[] whole, float[] cut)
{
    int off = 0, covered = 0;
    for (int p = 0; p < whole.Length; p += 4)
    {
        if (whole[p + 3] > .9f) covered++;
        if (Math.Abs(whole[p] - cut[p]) > .001f || Math.Abs(whole[p + 1] - cut[p + 1]) > .001f || Math.Abs(whole[p + 3] - cut[p + 3]) > .1f) off++;
    }
    Check.That(covered > Width * Height / 2, (pair, "motion covers too little", covered));
    Check.That(off < Width * Height / 50, (pair, "the motion of the cut differs", off));
}

static string Prepare(string root)
{
    string folder = Path.Combine(root, "project"), art = Path.Combine(folder, "Art"), result = Path.Combine(root, "surfaces");
    Directory.CreateDirectory(art);
    Directory.CreateDirectory(result);
    File.WriteAllText(Path.Combine(folder, "Game.csproj"), "<Project />");
    var surfaces = new JsonObject();
    foreach (var (name, start, end, vertex) in new[]
    {
        ("slot", "void surface(inout Surface s, SurfaceInput i) {\n", "    s.roughness = .5;\n}\n", ""),
        ("wave", "void surface(inout Surface s, SurfaceInput i) {\n", "    s.roughness = .5;\n}\n", Wave),
        ("glow", "void unlit(inout Unlit u, SurfaceInput i) {\n", "    u.color = vec3(.7, .1, .6);\n}\n", ""),
    })
        foreach (var (suffix, cut) in new[] { ("", Cut), ("-whole", "") })
        {
            File.WriteAllText(Path.Combine(art, $"{name}{suffix}.glsl"), start + cut + end);
            var recipe = new JsonObject { ["source"] = $"{name}{suffix}.glsl" };
            if (name == "glow") recipe["lighting"] = "unlit";
            if (vertex != "")
            {
                File.WriteAllText(Path.Combine(art, "sway.glsl"), vertex);
                recipe["vertex"] = "sway.glsl";
            }
            surfaces[name + suffix] = recipe;
        }
    File.WriteAllText(Path.Combine(art, "prepare.json"), new JsonObject { ["surfaces"] = surfaces, ["license"] = "Test fixture" }.ToJsonString());
    Cli.Json("prepare", "--project", folder);
    var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "Assets", "manifest.json")))!;
    foreach (var (name, path) in manifest["surfaces"]!.AsObject())
        File.Copy(Path.Combine(folder, "Assets", (string)path!), Path.Combine(result, $"{name}.surface"));
    return result;
}
