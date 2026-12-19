// Check GPU occlusion culling on the desktop and in the browser. The fixture draws a wall in front of a field
// of crates and swaying foliage, with culling on and off, single-sampled and multisampled. The frames must
// match, the desktop must keep only part of the tested instances, and the browser must test the same ones.
// Usage: dotnet run tests/occlusion-smoke.cs -- [--out NEW_DIRECTORY]
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 384, Height = 256, Frames = 2;
// Culling only leaves out instances that would have failed the depth test, so the frames match up to
// rounding where instances meet.
const int Threshold = 8;
const double EdgeShare = .0005;
string[] qualities = ["review", "cinematic"];

return await Check.Run(async () =>
{
    var outDir = RenderProbe.OutDirectory(args, "occlusion-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-occlusion-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "occlusion", web: false);
    var desktop = new Dictionary<string, JsonNode[]>();
    foreach (var quality in qualities)
    {
        foreach (var mode in new[] { "on", "off" })
            desktop[$"{mode}-{quality}"] = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(240),
                $"{Width}", $"{Height}", mode, quality, $"{Frames}"));
        var (on, off) = (desktop[$"on-{quality}"][^1], desktop[$"off-{quality}"][^1]);
        if (quality == "cinematic") Check.That((int)on["litSamples"]! > 1, ("cinematic frames are not multisampled", on.ToJsonString()));
        long tested = (long)on["occlusionInstances"]!, kept = (long)on["occlusionKept"]!;
        // Ground, wall, crates, front crates and foliage are all opaque and tested.
        Check.That((int)on["occlusionBatches"]! == 5 && tested == (int)on["instances"]!, ("tested", on.ToJsonString()));
        Check.That(kept > 0 && kept < tested * 3 / 4, ("kept", kept, tested));
        Check.That((int)off["occlusionBatches"]! == 0 && (long)off["occlusionKept"]! == -1, ("culling off still culled", off.ToJsonString()));
        Agree(File.ReadAllBytes(Path.Combine(native, $"on-{quality}-{Frames - 1}.png")),
            File.ReadAllBytes(Path.Combine(native, $"off-{quality}-{Frames - 1}.png")), $"desktop {quality}", outDir);
        Console.WriteLine($"desktop {quality}: kept {kept} of {tested} instances");
    }

    RenderProbe.Build(browser, "occlusion", web: true);
    foreach (var quality in qualities)
    {
        var web = await RenderProbe.WebGpu(browser, "occlusion",
            [.. new[] { "on", "off" }.Select(mode => (mode, (object?)new { width = Width, height = Height, mode, quality, frames = Frames }))]);
        var (on, off) = (web["on"]![Frames - 1]!, web["off"]![Frames - 1]!);
        var reference = desktop[$"on-{quality}"][^1];
        Check.That((long)on["occlusionInstances"]! == (long)reference["occlusionInstances"]!
            && (int)on["occlusionBatches"]! == (int)reference["occlusionBatches"]!, ("browser tested other instances", on.ToJsonString()));
        Check.That((long)on["occlusionKept"]! == -1, ("the browser cannot read back the kept count", on.ToJsonString()));
        Agree(Convert.FromBase64String((string)on["png"]!), Convert.FromBase64String((string)off["png"]!), $"browser {quality}", outDir);
        Console.WriteLine($"browser {quality}: tested {on["occlusionInstances"]} instances");
    }
});

void Agree(byte[] on, byte[] off, string label, string? outDir)
{
    var (a, b) = (Rgb.FromPng(on), Rgb.FromPng(off));
    var share = (double)a.CountPixelsDifferingBy(b, Threshold) / (a.Width * a.Height);
    if (outDir is not null)
    {
        File.WriteAllBytes(Path.Combine(outDir, $"{label.Replace(' ', '-')}-on.png"), on);
        File.WriteAllBytes(Path.Combine(outDir, $"{label.Replace(' ', '-')}-off.png"), off);
    }
    Check.That(share <= EdgeShare, (label, "culled frame differs", share, a.MaxChannelDifference(b)));
    Console.WriteLine($"{label}: {share:0.000%} of pixels differ with culling (max {a.MaxChannelDifference(b)}/255)");
}
