// Usage: dotnet run tests/low-poly-hardware.cs -- OUTPUT [PINE.glb] [frames] [trials]
// Offscreen GPU investigation, separate from the tick-advancing CLI benchmark.
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using Mantis.TestSupport;

return await Check.Run(() =>
{
    Check.That(args.Length is >= 1 and <= 4, "Expected OUTPUT [PINE.glb] [frames] [trials]");
    string output = Path.GetFullPath(args[0]);
    Check.That(!Directory.Exists(output), "Choose a new output directory");
    Directory.CreateDirectory(output);
    using var scratch = new RenderProbe.Scratch("low-poly-hardware-");
    string assets = Directory.CreateDirectory(Path.Combine(scratch.Path, "Assets")).FullName;
    bool pine = args.Length > 1 && args[1] != "-";
    if (pine) File.Copy(args[1], Path.Combine(assets, "pine.glb"));
    File.WriteAllText(Path.Combine(assets, "manifest.json"), pine ? """{"meshes":{"pine":"pine.glb"}}""" : "{}");
    foreach (var source in new[] { "low-poly-game", "low-poly-grove" })
    {
        var folder = Path.Combine(scratch.Path, source);
        RenderProbe.Build(folder, "low-poly-hardware", false, true, $"tests/{source}.cs", assets);
        Console.Write(RenderProbe.Native(folder, TimeSpan.FromMinutes(15), output,
            args.ElementAtOrDefault(2) ?? "180", args.ElementAtOrDefault(3) ?? "3"));
    }
    return Task.CompletedTask;
});
