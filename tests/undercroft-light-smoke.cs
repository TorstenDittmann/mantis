// Play the breach and the repair of the Undercroft film on the desktop and compare its live light, tick by tick, with
// light that the CPU baked for each state of the wall. Needs a WebGPU device, Lavapipe is enough.
// Usage: dotnet run tests/undercroft-light-smoke.cs -- [--out NEW_DIRECTORY]
// CI lighting: Break and rebuild the wall of the Undercroft film and compare its live light with a bake on every tick
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Breach = 420, Rebuilt = 540;

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "undercroft-light-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-undercroft-light-");
    string film = Path.Combine(Repo.Root, "samples", "Undercroft"), reference = Path.Combine(scratch.Path, "Reference");

    // The same film with its bakes.
    Directory.CreateDirectory(Path.Combine(reference, "Assets"));
    foreach (var name in new[] { "Game.cs", "Looks.cs", "Game.csproj", "Assets/manifest.json" })
        File.Copy(Path.Combine(film, name), Path.Combine(reference, name));
    string game = File.ReadAllText(Path.Combine(reference, "Game.cs")), baked = game.Replace("bool Baked = false", "bool Baked = true");
    Check.That(game != baked, "Expected the Baked switch in Game.cs");
    File.WriteAllText(Path.Combine(reference, "Game.cs"), baked);
    File.WriteAllText(Path.Combine(reference, "Directory.Build.props"),
        $"<Project><PropertyGroup><MantisRoot>{System.Security.SecurityElement.Escape(Repo.Root)}</MantisRoot></PropertyGroup></Project>");
    Check.Equal(2, Cli.Json("bake", "--project", reference)["bakes"]!.AsArray().Count);

    var check = Cli.Json("check", "--project", film);
    Check.Json("""{"probes":210,"spacing":1.4,"reach":16,"objects":10,"triangles":120}""", check["liveLight"]!["3d"]);
    Check.Equal(0, check["bakedLight"]!.AsArray().Count);
    var without = Cli.Json("check", "--project", reference);
    Check.That(without["liveLight"]!["3d"] is null && without["bakedLight"]!.AsArray().All(b => (string?)b!["status"] == "current"), without["bakedLight"]);

    var runs = await Task.WhenAll(new[] { (Name: "live", Project: film), (Name: "baked", Project: reference) }.Select(run => Task.Run(() =>
        new[] { Breach - 2, Rebuilt - 2 }.Select(from => Frames(run.Project, from, Path.Combine(output ?? scratch.Path, $"{run.Name}-{from}"))).ToArray())));
    double worstMean = 0;
    int worstHigh = 0;
    for (int part = 0; part < 2; part++)
        for (int i = 0; i < runs[0][part].Length; i++)
        {
            int tick = (part == 0 ? Breach : Rebuilt) - 2 + i;
            var (mean, high) = Difference(runs[0][part][i], runs[1][part][i]);
            (worstMean, worstHigh) = (Math.Max(worstMean, Math.Abs(mean)), Math.Max(worstHigh, high));
            // The rubble blocks some live light. The bakes know only the walls.
            Check.That(Math.Abs(mean) < 1 && high <= 6, ("live light against the bake", tick, mean, high));
        }
    // The comparison means something only if the wall changes the picture.
    Check.That(Difference(runs[1][1][0], runs[1][1][^1]).High > 15, "The repair changes nothing");
    Console.WriteLine(FormattableString.Invariant($"Passed. The live light of the film stays within {worstMean:0.00} of 255 of its bakes on average, 99% of pixels within {worstHigh}, from the first tick after the breach and the repair."));
});

static Rgb[] Frames(string project, int from, string folder)
{
    Cli.Json("sequence", "--project", project, "--tick", $"{from}", "--until", $"{from + 14}", "--stride", "1", "--width", "480", "--height", "270",
        "--pass", "indirect", "--out", folder);
    return [.. Directory.GetFiles(folder, "*.png").Order(StringComparer.Ordinal).Select(f => Rgb.Load(f))];
}

static (double Mean, int High) Difference(Rgb a, Rgb b)
{
    var (x, y) = (a.Pixels, b.Pixels);
    var worst = new int[x.Length / 3];
    double sum = 0;
    for (var i = 0; i < x.Length; i++)
    {
        sum += x[i] - y[i];
        worst[i / 3] = Math.Max(worst[i / 3], Math.Abs(x[i] - y[i]));
    }
    Array.Sort(worst);
    return (sum / x.Length, worst[worst.Length * 99 / 100]);
}
