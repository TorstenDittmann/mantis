// Check GPU skinning and multi-mesh rigs against the CPU reference on the desktop and in the browser, then
// measure a crowd of independently animated characters.
//
// The fixture draws a three-part rig (two skinned meshes with different palettes and a rigid hat, blending two shapes) with a
// plume of hair ribbons on the hat, deformed on
// the CPU, deformed in the compute pass, and left at rest. The GPU frames must match the CPU frames through sun
// cascades with a static cache, the camera depth prepass, ambient occlusion and temporal anti-aliasing, and their
// motion vectors must agree. Unchanged poses must not be deformed again, and a character outside every pass must
// not be uploaded or deformed at all. Characters that only the sun, a second camera or a mirror can see must look as
// the CPU deforms them, and so must those that come into view when the camera turns, they teleport or time jumps.
// The crowd reports pose time, uploads, memory and culling for both paths. Three cohorts, of which none, a tenth or all
// is in view, animate for 240 frames before the camera looks at the rest.
// Usage: dotnet run tests/skinning-smoke.cs -- [--out NEW_DIRECTORY] [--crowd N] [--cohort N]
// CI motion: Compare GPU skinning with the CPU reference on Vulkan and WebGPU and measure a crowd
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 384, Height = 256, Frames = 6;
// Pixels whose channels may differ by more than Threshold between the GPU and CPU deformations, out of every
// pixel. Float rounding in the two deformations moves a few edge pixels.
const int Threshold = 8;
const double EdgeShare = .004;
const int Parts = 3, Visible = 9;
// Bytes of one character's three joint palettes, and the frames of the "reveal" scenario with the one that pans.
const int Palettes = 6 * 64, RevealFrames = 12, Pan = 10;
// In "check" each character also wears a plume of ribbons: one more part, whose palette holds 2 matrices and 50 points.
const int Worn = Parts + 1, Plume = (2 + 13) * 64;
string[] modes = ["gpu", "cpu", "bind"];

int crowd = 300, cohort = 60;
string? output = null;
for (var i = 0; i < args.Length; i++)
{
    if (args[i] == "--crowd" && i + 1 < args.Length) crowd = int.Parse(args[++i]);
    else if (args[i] == "--cohort" && i + 1 < args.Length) cohort = int.Parse(args[++i]);
    else if (args[i] == "--out" && i + 1 < args.Length) output = args[++i];
    else throw new ArgumentException("usage: skinning-smoke.cs [--out NEW_DIRECTORY] [--crowd N] [--cohort N]");
}

return await Check.Run(async () =>
{
    var outDir = output is null ? null : RenderProbe.OutDirectory(["--out", output], "skinning-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-skinning-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "skinning", web: false, game: true);
    var reports = new Dictionary<string, JsonNode[]>();
    foreach (var mode in modes)
        reports[mode] = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(240), $"{Width}", $"{Height}", mode, "check", $"{Frames}"));
    for (var i = 0; i < Frames; i++)
        Agree([.. modes.Select(mode => File.ReadAllBytes(Path.Combine(native, $"check-{mode}-{i}.png")))], $"desktop {i}", outDir);
    Counters(reports, "desktop");
    CompareMotion(native, "check", Frames);
    var reveals = new Dictionary<string, JsonNode[]>();
    foreach (var mode in new[] { "gpu", "cpu" })
        reveals[mode] = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(240), $"{Width}", $"{Height}", mode, "reveal", $"{RevealFrames}"));
    for (var i = 0; i < RevealFrames; i++)
        Same(File.ReadAllBytes(Path.Combine(native, $"reveal-gpu-{i}.png")), File.ReadAllBytes(Path.Combine(native, $"reveal-cpu-{i}.png")), $"desktop reveal {i}", outDir);
    Revealed(reveals["gpu"], "desktop");
    CompareMotion(native, "reveal", RevealFrames);
    Cohorts(native, cohort);
    // A rig that was sent ahead in compact form and gave up its CPU copy deforms the same.
    RenderProbe.Native(native, TimeSpan.FromSeconds(240), $"{Width}", $"{Height}", "streamed", "check", $"{Frames}");
    for (var i = 0; i < Frames; i++)
        Agree([.. new[] { "streamed", "cpu", "bind" }.Select(mode => File.ReadAllBytes(Path.Combine(native, $"check-{mode}-{i}.png")))], $"streamed {i}", null);

    RenderProbe.Build(browser, "skinning", web: true, game: true);
    var web = await RenderProbe.WebGpu(browser, "skinning",
        [.. modes.Select(mode => (mode, (object?)new { width = Width, height = Height, mode, scenario = "check", frames = Frames, crowd = 0 })),
            .. new[] { "gpu", "cpu" }.Select(mode => ($"reveal {mode}", (object?)new { width = Width, height = Height, mode, scenario = "reveal", frames = RevealFrames, crowd = 0 }))]);
    var webReports = new Dictionary<string, JsonNode[]>();
    foreach (var mode in modes)
        webReports[mode] = [.. web[mode]!.AsArray().Select(n => n!)];
    for (var i = 0; i < Frames; i++)
        Agree([.. modes.Select(mode => Convert.FromBase64String((string)webReports[mode][i]["png"]!))], $"browser {i}", outDir);
    Counters(webReports, "browser");
    for (var i = 0; i < RevealFrames; i++)
        Same(Convert.FromBase64String((string)web["reveal gpu"]![i]!["png"]!), Convert.FromBase64String((string)web["reveal cpu"]![i]!["png"]!), $"browser reveal {i}", outDir);
    Revealed([.. web["reveal gpu"]!.AsArray().Select(n => n!)], "browser");
    foreach (var mode in new[] { "gpu", "cpu" })
    {
        SaveMotion(browser, $"check-{mode}", web[mode]!.AsArray());
        SaveMotion(browser, $"reveal-{mode}", web[$"reveal {mode}"]!.AsArray());
    }
    CompareMotion(browser, "check", Frames);
    CompareMotion(browser, "reveal", RevealFrames);

    await Crowd(native, browser, crowd, outDir);
});

// Share of pixels whose largest channel difference exceeds Threshold.
static double Differing(Rgb a, Rgb b) => (double)a.CountPixelsDifferingBy(b, Threshold) / (a.Width * a.Height);

void Agree(byte[][] pngs, string label, string? outDir)
{
    var (gpu, cpu, rest) = (Rgb.FromPng(pngs[0]), Rgb.FromPng(pngs[1]), Rgb.FromPng(pngs[2]));
    var share = Differing(gpu, cpu);
    var worst = gpu.MaxChannelDifference(cpu);
    var moved = Differing(gpu, rest);
    if (outDir is not null)
        for (var m = 0; m < modes.Length; m++)
            File.WriteAllBytes(Path.Combine(outDir, $"{label.Replace(' ', '-')}-{modes[m]}.png"), pngs[m]);
    Check.That(share <= EdgeShare, (label, share, worst));
    Check.That(moved > .01, (label, "the GPU poses look like the bind pose", moved));
    Console.WriteLine($"{label}: {share:0.00%} of pixels differ from the CPU deformation (max {worst}/255), {moved:0.0%} from the bind pose");
}

void Counters(Dictionary<string, JsonNode[]> reports, string host)
{
    var (gpu, cpu) = (reports["gpu"], reports["cpu"]);
    for (var i = 0; i < Frames; i++)
    {
        int parts = (int)gpu[i]["skinnedParts"]!, culled = (int)gpu[i]["skinsCulled"]!;
        // The far character stays culled, also when it is new, and the held frame deforms nothing.
        var (wantParts, wantCulled) = (i == 2 ? 0 : Visible * Worn, Worn);
        Check.That(parts == wantParts && culled == wantCulled, (host, i, "deformed and culled parts", parts, culled));
        Check.That((int)cpu[i]["skinnedParts"]! == 0, (host, i, "the CPU path used the compute pass"));
        Check.Equal((long)wantParts / Worn * (Palettes + Plume), (long)gpu[i]["paletteBytes"]!);
        // A GPU pose uploads its palette, a CPU pose all of its vertices.
        long gpuUpload = (long)gpu[i]["uploadedBytes"]!, cpuUpload = (long)cpu[i]["uploadedBytes"]!;
        if (i > 0) Check.That(gpuUpload * 20 < cpuUpload, (host, i, "uploads", gpuUpload, cpuUpload));
        // Both paths keep the same casters in the static cascade cache: only the ground.
        Check.That((int)gpu[i]["staticRedraws"]! == (int)cpu[i]["staticRedraws"]!, (host, i, "static cascade redraws",
            gpu[i]["staticRedraws"]!.ToJsonString(), cpu[i]["staticRedraws"]!.ToJsonString()));
        // Conservative bounds can only keep more of a caster in a cascade than exact ones.
        var gpuCascades = gpu[i]["cascadeTriangles"]!.AsArray().Select(n => (long)n!).ToArray();
        var cpuCascades = cpu[i]["cascadeTriangles"]!.AsArray().Select(n => (long)n!).ToArray();
        Check.That(gpuCascades.Length == 2 && gpuCascades.Zip(cpuCascades).All(p => p.First >= p.Second),
            (host, i, "cascade triangles", string.Join(",", gpuCascades), string.Join(",", cpuCascades)));
        Console.WriteLine($"{host} {i}: GPU deformed {parts} parts and culled {culled}, uploads {gpuUpload} B against {cpuUpload} B, " +
            $"cascade triangles {string.Join("/", gpuCascades)} against {string.Join("/", cpuCascades)}");
    }
}

void Same(byte[] gpuPng, byte[] cpuPng, string label, string? outDir)
{
    var (gpu, cpu) = (Rgb.FromPng(gpuPng), Rgb.FromPng(cpuPng));
    var share = Differing(gpu, cpu);
    if (outDir is not null)
        foreach (var (mode, png) in new[] { ("gpu", gpuPng), ("cpu", cpuPng) })
            File.WriteAllBytes(Path.Combine(outDir, $"{label.Replace(' ', '-')}-{mode}.png"), png);
    Check.That(share <= EdgeShare, (label, share, gpu.MaxChannelDifference(cpu)));
    Console.WriteLine($"{label}: {share:0.00%} of pixels differ from the CPU deformation (max {gpu.MaxChannelDifference(cpu)}/255)");
}

void Revealed(JsonNode[] frames, string host)
{
    const int cast = 9;
    for (var i = 0; i < RevealFrames; i++)
    {
        int parts = (int)frames[i]["skinnedParts"]!, culled = (int)frames[i]["skinsCulled"]!;
        long palettes = (long)frames[i]["paletteBytes"]!;
        // First those of the sun, the second camera and the mirror. The turn adds four others and leaves the second camera's,
        // one of them then holds its pose, and the teleport adds another. Only some parts of the last are inside the pan.
        int shown = i switch { < 4 => 3, 4 => 5, 5 => 4, _ => 5 };
        Check.That(i < 4 == ((int)frames[i]["liveFaces"]! == 1), (host, i, "the mirror", frames[i].ToJsonString()));
        if (i >= Pan) Check.That(parts > shown * Parts && palettes > shown * Palettes, (host, i, "the pan revealed nothing", parts, palettes));
        else Check.That(parts == shown * Parts && palettes == shown * Palettes, (host, i, "deformed parts and palette bytes", parts, palettes));
        Check.Equal((i < 5 ? cast : cast - 1) * Parts, parts + culled);
        Console.WriteLine($"{host} reveal {i}: deformed {parts} parts, left {culled}, palettes {palettes} B");
    }
}

// What no pass sees costs no palette, no dispatch and no buffer, from the first frame until the camera turns to it.
void Cohorts(string native, int count)
{
    const int animated = 240, frames = animated + 2;
    foreach (var (name, shown) in new[] { ("hidden", 0), ("mostly", count / 10), ("visible", count) })
    {
        var f = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(300), "320", "180", "gpu", name, $"{frames}", $"{count}"));
        RenderProbe.Native(native, TimeSpan.FromSeconds(300), "320", "180", "cpu", name, $"{frames}", $"{count}");
        for (var i = 0; i < animated; i++)
        {
            Check.That((int)f[i]["skinnedParts"]! == shown * Parts && (int)f[i]["skinsCulled"]! == (count - shown) * Parts &&
                (long)f[i]["paletteBytes"]! == (long)shown * Palettes, (name, i, f[i].ToJsonString()));
            Check.That((long)f[i]["skinBytes"]! > 0 == shown > 0, (name, i, "deformed vertex buffers", f[i].ToJsonString()));
        }
        int revealed = shown == count ? count : count - shown;
        Check.That((int)f[animated]["skinnedParts"]! == revealed * Parts && (long)f[animated]["paletteBytes"]! == (long)revealed * Palettes,
            (name, "reveal", f[animated].ToJsonString()));
        for (var i = animated; i < frames; i++)
            Same(File.ReadAllBytes(Path.Combine(native, $"{name}-gpu-{i}.png")), File.ReadAllBytes(Path.Combine(native, $"{name}-cpu-{i}.png")), $"{name} {i}", null);
        // The first frames compile pipelines.
        string Times(Func<JsonNode, double> of)
        {
            var sorted = f[20..animated].Select(of).Order().ToArray();
            return string.Join("/", new[] { .5, .95, .99 }.Select(p => $"{sorted[(int)(p * (sorted.Length - 1))]:0.00}"));
        }
        Console.WriteLine($"{name}: {count} characters, {shown} in view: palettes {f[1]["paletteBytes"]} B/frame, deformed {f[0]["skinnedParts"]} parts first and " +
            $"{f[1]["skinnedParts"]} then, culled {f[1]["skinsCulled"]}, GPU skin buffers {(long)f[1]["skinBytes"]! / 1024} KiB, geometry {(long)f[1]["geometryBytes"]! / 1024} KiB, " +
            $"submission {Times(n => (double)n["submissionMs"]!)} ms and frame {Times(n => (double)n["submissionMs"]! + (double)n["waitMs"]!)} ms (p50/p95/p99), " +
            $"reveal uploads {f[animated]["paletteBytes"]} B and deforms {f[animated]["skinnedParts"]} parts");
    }
}

static float[][] Motion(string path)
{
    var data = File.ReadAllBytes(path);
    var values = new float[data.Length / 4];
    Buffer.BlockCopy(data, 0, values, 0, values.Length * 4);
    return [.. values.Chunk(4)];
}

// The browser hands over the half floats of the motion target. Keep them as the desktop fixture writes its own.
static void SaveMotion(string folder, string name, JsonArray frames)
{
    for (var i = 0; i < frames.Count; i++)
    {
        var halves = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, Half>(Convert.FromBase64String((string)frames[i]!["motion"]!));
        var values = new float[halves.Length];
        for (var v = 0; v < values.Length; v++) values[v] = (float)halves[v];
        File.WriteAllBytes(Path.Combine(folder, $"{name}-{i}.motion"), System.Runtime.InteropServices.MemoryMarshal.AsBytes(values.AsSpan()).ToArray());
    }
}

void CompareMotion(string folder, string scenario, int frames)
{
    bool reveal = scenario == "reveal";
    for (var i = 1; i < frames; i++)
    {
        var (gpu, cpu) = (Motion(Path.Combine(folder, $"{scenario}-gpu-{i}.motion")), Motion(Path.Combine(folder, $"{scenario}-cpu-{i}.motion")));
        Check.Equal(Width * Height, gpu.Length);
        static bool Moves(float x, float y) => Math.Abs(x) * Width > .25 || Math.Abs(y) * Height > .25;
        var apart = gpu.Zip(cpu).Count(p => Moves(p.First[0] - p.Second[0], p.First[1] - p.Second[1]));
        var moving = gpu.Count(g => Moves(g[0], g[1]));
        // The held frame has no deformation motion.
        // Before the camera turns, no character is in its view.
        if (reveal ? i < 4 : i == 2) Check.That(moving == 0, ("held poses still move", moving));
        else Check.That(moving > .005 * gpu.Length, ("deformation did not reach the motion pass", i, moving));
        // A character that the last frame did not deform has no earlier pose, so the pixels the pan reveals lack one frame of
        // the clip's own motion. They were outside the picture and have no history to find with it.
        Check.That(apart <= (reveal && i == Pan ? .01 : EdgeShare) * gpu.Length, ("motion vectors differ from the CPU deformation", i, apart, moving));
        Console.WriteLine($"{Path.GetFileName(folder)} {scenario} motion {i}: {moving} moving pixels, {apart} differ from the CPU deformation by over 1/4 pixel");
    }
}

async Task Crowd(string native, string browser, int count, string? outDir)
{
    var synthetic = Measure(native, count, null, "crowd", outDir, culled: true);
    // The browser draws the same crowd with the same counts.
    var web = await RenderProbe.WebGpu(browser, "skinning",
        [("gpu", (object?)new { width = 640, height = 360, mode = "gpu", scenario = "crowd", frames = 2, crowd = count })]);
    var webFrame = web["gpu"]![1]!;
    foreach (var key in new[] { "skinnedParts", "skinsCulled", "uploadedBytes", "paletteBytes", "drawCalls", "culledInstances" })
        Check.That((long)webFrame[key]! == (long)synthetic[1][key]!,
            ("browser crowd", key, webFrame[key]!.ToJsonString(), synthetic[1][key]!.ToJsonString()));
    Console.WriteLine($"browser crowd: deformed {webFrame["skinnedParts"]} parts, culled {webFrame["skinsCulled"]}, same counts as the desktop");
    // The same crowd of Pelagic's manta, a single 7,978-vertex mesh, on the desktop.
    Measure(native, count, Path.Combine(Repo.Root, "samples", "Pelagic", "Assets", "manta.glb"), "manta", outDir, culled: false);
}

// Draw the crowd with both paths and report each path's cost. Returns the GPU frames.
JsonNode[] Measure(string native, int count, string? rig, string label, string? outDir, bool culled)
{
    const int crowdFrames = 4;
    var results = new Dictionary<string, JsonNode[]>();
    foreach (var mode in new[] { "gpu", "cpu" })
    {
        string[] arguments = ["640", "360", mode, "crowd", $"{crowdFrames}", $"{count}", .. rig is null ? [] : new[] { rig }];
        results[mode] = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(600), arguments));
        if (outDir is not null)
            File.Copy(Path.Combine(native, $"crowd-{mode}-{crowdFrames - 1}.png"), Path.Combine(outDir, $"{label}-{mode}.png"));
    }
    var (g, c) = (results["gpu"], results["cpu"]);
    var a = Rgb.FromPng(File.ReadAllBytes(Path.Combine(native, $"crowd-gpu-{crowdFrames - 1}.png")));
    var b = Rgb.FromPng(File.ReadAllBytes(Path.Combine(native, $"crowd-cpu-{crowdFrames - 1}.png")));
    var share = Differing(a, b);
    Check.That(share <= EdgeShare, (label, "frames differ", share));
    static double Mean(JsonNode[] frames, string key) => frames.Skip(1).Average(f => (double)f![key]!);
    var last = g[^1];
    int parts = (int)last["parts"]!;
    Check.That((int)last["characters"]! == count, last.ToJsonString());
    Check.That((long)last["uploadedBytes"]! * 20 < (long)c[^1]["uploadedBytes"]!, (label, "uploads", last.ToJsonString(), c[^1].ToJsonString()));
    Check.That((int)last["skinnedParts"]! + (int)last["skinsCulled"]! == count * parts, last.ToJsonString());
    Check.That((int)last["skinnedParts"]! > 0 && (!culled || (int)last["skinsCulled"]! > 0),
        (label, "expected deformed and culled parts", last.ToJsonString()));
    Console.WriteLine($"{label}: {count} characters of {last["rigVertices"]} vertices in {parts} parts at 640x360, " +
        $"{share:0.00%} of pixels differ between GPU and CPU:");
    foreach (var (mode, frames) in results)
    {
        var f = frames[^1];
        Console.WriteLine($"  {mode}: pose {Mean(frames, "poseMs"):0.00} ms, upload {(long)f["uploadedBytes"]! / 1024.0:0.0} KiB/frame, " +
            $"CPU pose memory {(long)f["poseBytes"]! / 1048576.0:0.00} MiB, GPU skin buffers {(long)f["skinBytes"]! / 1048576.0:0.00} MiB, " +
            $"geometry {(long)f["geometryBytes"]! / 1048576.0:0.00} MiB, deformed {f["skinnedParts"]} parts, culled {f["skinsCulled"]}, " +
            $"culled instances {f["culledInstances"]}, triangles {f["triangles"]}, submission {Mean(frames, "submissionMs"):0.0} ms, " +
            $"upload {Mean(frames, "uploadMs"):0.0} ms");
    }
    return g;
}
