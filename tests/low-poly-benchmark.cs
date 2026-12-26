// Measure instancing and geometry separately on the local desktop GPU.
// Usage: dotnet run tests/low-poly-benchmark.cs [-- [--quick] [--pine FILE.glb]]
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(() =>
{
    bool quick = args.Contains("--quick");
    string[] rest = [.. args.Where(a => a != "--quick")];
    Check.That(rest is [] or ["--pine", _], "Expected [--quick] [--pine FILE.glb]");
    string? pine = rest.Length == 2 ? Path.GetFullPath(rest[1]) : null;
    if (pine != null) Check.That(File.Exists(pine), pine);
    int trials = quick ? 1 : 3, frames = quick ? 2 : 48;
    string folder = Path.Combine(Repo.Root, "artifacts", "low-poly", DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
    Directory.CreateDirectory(folder);
    Console.WriteLine($"Writing results to {folder}");
    Check.Equal(0, Command.Live("dotnet", "build", "src/Mantis.Cli", "-c", "Release", "--nologo", "-v:q"));
    using var scratch = new RenderProbe.Scratch("mantis-low-poly-");
    var summary = new JsonArray();
    string? driver = null;

    Measure("Grid", "low-poly-game.cs", "grouped", ["individual", "grouped"], 640, 360, "review");
    Measure("FirHollow", "low-poly-grove.cs", "faceted", ["smooth", "faceted"],
        quick ? 320 : 1920, quick ? 180 : 1080, quick ? "review" : "cinematic");

    File.WriteAllText(Path.Combine(folder, "summary.json"), new JsonObject
    {
        ["driver"] = driver, ["os"] = Environment.OSVersion.ToString(), ["quick"] = quick,
        ["pine"] = pine == null ? "procedural" : "imported", ["trials"] = trials, ["framesPerTrial"] = frames,
        ["results"] = summary
    }.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
    return Task.CompletedTask;

    void Measure(string name, string source, string phase, string[] modes, int width, int height, string quality)
    {
        Console.WriteLine($"{name} {width}x{height} {quality}, {trials} x {frames} frames per mode");
        var project = GameProject.Create(Path.Combine(scratch.Path, name));
        File.Copy(Path.Combine(Repo.Tests, source), Path.Combine(project.Folder, "Game.cs"), true);
        if (name == "FirHollow" && pine != null)
        {
            var assets = Path.Combine(project.Folder, "Assets");
            File.Copy(pine, Path.Combine(assets, "pine.glb"));
            File.WriteAllText(Path.Combine(assets, "manifest.json"), """{"meshes":{"pine":"pine.glb"}}""");
        }

        object[] size = ["--width", width, "--height", height, "--quality", quality];
        string Image(int mode) => Path.Combine(folder, $"{name}-{modes[mode]}.png");
        // Build the host and save a reference for each mode before the timed runs.
        project.Json("capture", ["--tick", 30, "--out", Image(0), .. size]);
        project.Json("capture", ["--no-build", "--tick", 60, "--out", Image(1), .. size]);
        if (name == "Grid")
        {
            var grid = Rgb.Load(Image(1));
            Check.That(Rgb.Load(Image(0)).Pixels.SequenceEqual(grid.Pixels), "Batching changed the image");
            Check.Close(235, grid.Pixel(8, 15).R, 1);
            Check.Close(235, grid.Pixel(7, 20).R, 1);
        }

        List<JsonNode>[] runs = [[], []];
        for (int trial = 0; trial < trials; trial++)
        {
            // Alternate which mode runs first. Each measured frame advances one tick.
            for (int i = 0; i < 2; i++)
            {
                int mode = (trial + i) % 2, tick = mode * 60;
                var report = project.Json("benchmark", ["--no-build", "--tick", tick, "--frames", frames, .. size]);
                File.WriteAllText(Path.Combine(folder, $"{name}-{modes[mode]}-{trial + 1}.json"), report.ToJsonString());
                if (driver == null) Console.WriteLine(driver = (string)report["driver"]!);
                Check.Equal(driver, (string)report["driver"]!);
                Check.Equal(mode == 1, (bool)report["state"]![phase]!);
                Check.Equal(tick + frames, (int)report["tick"]!);
                var m = report["measurements"]!;
                Check.Equal(frames, (int)m["frames"]!);
                if (name == "Grid")
                {
                    Check.Equal(mode == 0 ? 512 : 2, (int)m["lastFrame"]!["drawCalls"]!);
                    Check.Equal(7168, (int)m["lastFrame"]!["triangles"]!);
                }
                else Check.Equal(frames, (int)m["litFrames"]!);
                runs[mode].Add(m);
            }
        }

        for (int i = 0; i < modes.Length; i++)
        {
            double Median(string key) => runs[i].Select(m => (double)m[key]!).Order().ElementAt(trials / 2);
            double submit = runs[i].Average(m => (double)m["submissionMs"]!);
            double median = Median("medianMs"), p95 = Median("p95Ms");
            var last = runs[i][^1]["lastFrame"]!;
            summary.Add(new JsonObject
            {
                ["scene"] = name, ["mode"] = modes[i], ["width"] = width, ["height"] = height, ["quality"] = quality,
                ["meanSubmissionMs"] = submit, ["meanWaitMs"] = runs[i].Average(m => (double)m["waitMs"]!),
                ["medianFrameMs"] = median, ["medianP95Ms"] = p95,
                ["peakWorkingSetBytes"] = runs[i].Max(m => (long)m["peakWorkingSetBytes"]!),
                ["lastDrawCalls"] = (int)last["drawCalls"]!, ["lastTriangles"] = (int)last["triangles"]!
            });
            Console.WriteLine($"  {modes[i]}: submit {submit:F3} ms, median {median:F3} ms, p95 {p95:F3} ms");
        }
    }
});
