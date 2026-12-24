// Draw one yard with full vertices, with compact ones, with compressed or without CPU copies and streamed in pieces, on both backends.
// Compact frames must look like full ones, and every other frame must match the compact one exactly.
// Usage: dotnet run tests/mesh-memory-smoke.cs -- [--out NEW_DIRECTORY]
// Add --measure [HOUSES] instead for the memory and the frame times of entering a generated area.
// CI geometry: Compare compact, dropped and streamed meshes with full ones on both backends
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Frames = 8;
string[] modes = ["full", "compact", "dropped", "reload", "stream"];
// Browser builds do not compress CPU copies.
string[] desktop = [.. modes, "compressed"];

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-mesh-memory-");
    string native = Path.Combine(scratch.Path, "native"), web = Path.Combine(scratch.Path, "web");
    if (args is ["--measure", ..])
    {
        RenderProbe.Build(native, "mesh-memory", web: false);
        foreach (var mode in new[] { "full", "compact", "dropped", "stream" })
            Console.Write(RenderProbe.Native(native, TimeSpan.FromMinutes(5), "measure", mode, args.Length > 1 ? args[1] : "400"));
        return;
    }
    var output = RenderProbe.OutDirectory(args, "mesh-memory-smoke.cs");
    RenderProbe.Build(native, "mesh-memory", web: false);
    Compare(false, native, output, desktop.ToDictionary(mode => mode,
        mode => RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromMinutes(3), mode))));
    RenderProbe.Build(web, "mesh-memory", web: true);
    var results = await RenderProbe.WebGpu(web, "mesh-memory", modes.Select(mode => (mode, (object?)new { mode, frames = Frames })));
    Compare(true, web, output, modes.ToDictionary(mode => mode, mode => (JsonNode[])[.. results[mode]!.AsArray().Select(n => n!)]));
});

static void Compare(bool web, string folder, string? output, Dictionary<string, JsonNode[]> runs)
{
    var platform = web ? "web" : "native";
    long Last(string mode, string key) => (long)runs[mode][^1][key]!;
    Rgb[] Images(string mode) => [.. runs[mode].Select((result, i) =>
        RenderProbe.Frame(result, web, Path.Combine(folder, $"{mode}-{i}.png"), output, $"{platform}-{mode}-{i}"))];
    foreach (var (mode, run) in runs) Check.Equal(Frames, run.Length);
    Rgb[] full = Images("full"), compact = Images("compact");
    int worst = 0, changed = 0, sharp = 0;
    for (int i = 0; i < Frames; i++)
    {
        if (i < Frames / 2) worst = Math.Max(worst, full[i].MaxChannelDifference(compact[i]));
        else
        {
            // The history clamps against its neighbors, which turns a rounding step into more at a few edges.
            changed = Math.Max(changed, full[i].CountPixelsDifferingBy(compact[i], 2));
            sharp = Math.Max(sharp, full[i].CountPixelsDifferingBy(compact[i], 24));
            if (!web && i > Frames / 2)
                Check.That(File.ReadAllBytes(Path.Combine(folder, $"full-{i}.motion")).AsSpan()
                    .SequenceEqual(File.ReadAllBytes(Path.Combine(folder, $"compact-{i}.motion"))), ("motion vectors differ", i));
        }
    }
    int pixels = full[0].Width * full[0].Height;
    Check.That(full[1].CountPixelsDifferingBy(full[2], 8) > 500, (platform, "the east side did not leave"));
    Check.That(worst <= 2, (platform, "compact frames look different", worst));
    Check.That(changed <= pixels / 400 && sharp <= pixels / 20_000, (platform, "compact frames with a history look different", changed, sharp));
    string[] small = [.. runs.Keys.Except(["full", "compact"])];
    foreach (var mode in small)
    {
        var images = Images(mode);
        for (int i = 0; i < Frames; i++)
            Check.That(images[i].SameAs(compact[i]), (platform, mode, i, images[i].CountPixelsDifferingBy(compact[i], 0)));
    }

    // Half the yard is there to need wide colors, wide UVs, 32-bit indices or the full vertex.
    Check.That(Last("compact", "geometryBytes") * 3 / 2 < Last("full", "geometryBytes"), (Last("compact", "geometryBytes"), Last("full", "geometryBytes")));
    Check.Equal(Last("full", "arrays"), Last("full", "alive"));
    foreach (var mode in small)
        Check.Equal(0, Last(mode, "alive"));
    // Without a way to reload them, the buffers of the east side wait on the GPU for its return.
    Check.That((long)runs["dropped"][5]["pinnedBytes"]! > 0 && (long)runs["dropped"][6]["pinnedBytes"]! == 0, "pinned buffers");
    Check.That((long)runs["reload"][5]["pinnedBytes"]! == 0 && (long)runs["reload"][6]["uploadedBytes"]! > (long)runs["dropped"][6]["uploadedBytes"]!, "reloaded buffers");

    var first = runs["stream"][0];
    long budget = (long)first["budget"]!, largest = (long)first["largest"]!, frames = (long)first["streamFrames"]!;
    Check.That(largest <= budget && largest > budget / 2, (platform, "streamed bytes per frame", largest, budget));
    Check.That((long)first["sent"]! == (long)first["areaBytes"]! && frames >= (long)first["sent"]! / budget, first.ToJsonString());
    // Uniforms and other small per-frame data aside, showing a ready area uploads nothing.
    Check.That((long)first["uploadedBytes"]! < 4096, (platform, "a ready area still uploads", (long)first["uploadedBytes"]!));
    Console.WriteLine($"{platform}: geometry {Last("full", "geometryBytes"):N0} bytes full, {Last("compact", "geometryBytes"):N0} compact. "
        + $"Plain frames differ by at most {worst}/255, and {changed} of {pixels} pixels by more than 2/255 with a temporal history. Dropped, reloaded and streamed frames are identical. "
        + $"Streamed {(long)first["sent"]!:N0} bytes over {frames} frames, at most {largest:N0} in one");
}
