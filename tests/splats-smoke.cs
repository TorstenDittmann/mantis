// Draw a made-up captured scene with meshes behind, in and in front of it on the desktop and in the browser. The desktop
// pictures must match the same splats drawn exactly on the CPU, from several sides, at coarser levels, in linear light,
// with several samples per pixel, with temporal anti-aliasing and with two clouds in each other.
// Usage: dotnet run tests/splats-smoke.cs -- [--out NEW_DIRECTORY]
// CI geometry: Compare captured scenes with splats drawn on the CPU on both backends
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 480, Height = 300, All = 37_500;
const int Splats = 1, Meshes = 2, Hdr = 4, Temporal = 8, Glass = 16, Linear = 32, Two = 128, Fog = 256, Split = 512;
double[] near = [3, 2.2, 5, 0, 1, 0], side = [-6, 1.2, -1, 0, 1, 0], above = [.5, 9, 1, 0, 0, 0], away = [25, 12, 40, 0, 1, 0];
// The last numbers: how close the picture must come to the exact one in decibels, and at how many times its size that one
// is drawn. A pixel of the renderer shows what lies in it rather than at its center, so four times is the fair comparison.
(string Name, double[] Camera, int Look, double Error, double Least, int Scale)[] shots =
[
    ("near", near, Splats, 0, 46, 4), ("side", side, Splats, 0, 45, 4), ("above", above, Splats, 0, 42, 4), ("away", away, Splats, 0, 47, 4),
    ("meshes-near", near, Splats | Meshes, 0, 46, 1), ("meshes-side", side, Splats | Meshes, 0, 40, 1), ("meshes-above", above, Splats | Meshes, 0, 40, 1),
    ("levels-near", near, Splats, 1, 45, 4), ("levels-away", away, Splats, 1, 46, 4),
    ("linear", near, Splats | Linear, 0, 39, 1), ("two", near, Splats | Meshes | Two, 0, 42, 1), ("hdr", near, Splats | Hdr, 0, 30, 1),
    ("glass", near, Splats | Meshes | Glass, 0, 0, 0), ("fog", near, Splats | Meshes | Fog, 0, 0, 0), ("everything", near, Splats | Meshes | Glass | Hdr | Fog, 1, 0, 0),
    ("split", near, Splats | Meshes | Split, 0, 0, 0)
];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "splats-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-splats-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "splats", web: false);
    double[] Request((string Name, double[] Camera, int Look, double Error, double Least, int Scale) s, bool compare) =>
        [.. s.Camera, s.Look, s.Error, (double)Width / Height, .. compare && s.Scale > 0 ? [s.Scale] : Array.Empty<double>()];
    JsonNode[] Run(string folder, int samples, IEnumerable<double[]> requests) => RenderProbe.Lines(RenderProbe.Native(folder, TimeSpan.FromSeconds(120),
        [Width.ToString(), Height.ToString(), samples.ToString(), .. requests.Select(r => JsonSerializer.Serialize(r))]));

    var lines = Run(native, 1, shots.Select(s => Request(s, true)));
    var desktop = new Rgb[shots.Length];
    for (var i = 0; i < shots.Length; i++)
    {
        var (shot, line) = (shots[i], lines[i]);
        desktop[i] = RenderProbe.Frame(line, false, Path.Combine(native, $"{i}.png"), output, $"desktop-{shot.Name}");
        if (output != null && shot.Scale > 0) File.Copy(Path.Combine(native, $"{i}-reference.ppm"), Path.Combine(output, $"exact-{shot.Name}.ppm"));
        Console.WriteLine($"desktop {shot.Name}: {line["drawn"]} splats, {line["difference"]?.ToJsonString() ?? "no comparison"}");
    }
    for (var i = 0; i < shots.Length; i++)
        if (shots[i].Scale > 0) Check.That((double)lines[i]["difference"]![0]! >= shots[i].Least, (shots[i].Name, lines[i].ToJsonString()));
    // Far away a quarter of the splats show the same picture.
    Check.That((int)lines[8]["drawn"]! <= All / 3, lines[8].ToJsonString());
    // Glass, fog and exposure change what they should: the glass and the fog the splats too, the exposure only the meshes.
    int Index(string name) => Array.FindIndex(shots, s => s.Name == name);
    Check.That(desktop[Index("glass")].CountPixelsDifferingBy(desktop[Index("meshes-near")], 8) > 5000, "the glass is missing");
    Check.That(desktop[Index("fog")].CountPixelsDifferingBy(desktop[Index("meshes-near")], 8) > Width * Height / 2, "the fog does not reach the splats");
    // Both halves of the split screen show the whole height of the scene, and as much of its width as fits.
    var (whole, halves) = (desktop[Index("meshes-near")], desktop[Index("split")]);
    foreach (var left in new[] { 0, Width / 2 })
        Check.That(halves.Crop(left, 0, left + Width / 2, Height).CountPixelsDifferingBy(whole.Crop(Width / 4, 0, Width * 3 / 4, Height), 4) < 200, ("split", left));

    // Four samples: the edge of a mesh in front of splats blends with them. Temporal: 24 frames settle to the same picture.
    var again = Run(native, 4, [[.. near, Splats | Meshes, 0, (double)Width / Height, 4]]);
    Console.WriteLine($"desktop four samples: {again[0].ToJsonString()}");
    Check.That((int)again[0]["samples"]! == 4 && (double)again[0]["difference"]![0]! >= 44, again[0].ToJsonString());
    again = Run(native, 1, [[.. near, Splats | Meshes | Temporal, 0, (double)Width / Height, 4]]);
    Console.WriteLine($"desktop temporal: {again[0].ToJsonString()}");
    Check.That((double)again[0]["difference"]![0]! >= 40, again[0].ToJsonString());

    RenderProbe.Build(browser, "splats", web: true);
    var results = (await RenderProbe.WebGpu(browser, "splats", [("yard", new { width = Width, height = Height, shots = shots.Select(s => Request(s, false)).ToArray() })]))
        ["yard"]!.AsArray();
    for (var i = 0; i < shots.Length; i++)
    {
        var image = RenderProbe.Frame(results[i]!, true, "", output, $"browser-{shots[i].Name}");
        var strays = image.CountPixelsDifferingBy(desktop[i], 4);
        Console.WriteLine($"browser {shots[i].Name}: {results[i]!["drawn"]} splats, {strays} pixels differ from the desktop by more than 4 of 255");
        Check.Equal((int)lines[i]["drawn"]!, (int)results[i]!["drawn"]!);
        Check.That(strays <= Width * Height / 200, (shots[i].Name, strays));
    }
});
