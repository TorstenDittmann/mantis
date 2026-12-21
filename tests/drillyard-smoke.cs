// Run the Drillyard drill on the CPU. Report foot sliding per drill segment, check that state machine
// transitions do not pop the pose, and seek through checkpoints into fades and blends.
// Usage: dotnet run tests/drillyard-smoke.cs
#:project Support/Mantis.TestSupport.csproj
#:project ../samples/Drillyard/Game.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.TestSupport;
using MantisProject;

return await Check.Run(() =>
{
    var reference = new GameSession(new ProjectGame());
    reference.ConfigureCheckpoints(maxCount: 0);
    var frames = new List<JsonObject> { reference.Snapshot() };
    while (reference.Step()) frames.Add(reference.Snapshot());
    Check.Equal(ProjectGame.Length + 1, frames.Count);
    Check.That(reference.Game.IsComplete);

    static JsonNode Runner(JsonObject f) => f["state"]!["runner"]!;
    static JsonNode Feet(JsonObject f, string side) => f["state"]!["feet"]![side]!;

    // Foot sliding: horizontal travel of a foot in contact since the previous tick. Steady ticks
    // keep the same velocity and a single state, which isolates turning from starts, stops and fades.
    var segments = new List<string>();
    var all = new Dictionary<string, (double Meters, double Peak, int Samples)>();
    var steady = new Dictionary<string, (double Meters, double Peak, int Samples)>();
    for (int t = 1; t < frames.Count; t++)
    {
        var runner = Runner(frames[t]);
        var last = Runner(frames[t - 1]);
        string name = (string)runner["drill"]!;
        if (!all.ContainsKey(name))
        {
            segments.Add(name);
            all[name] = steady[name] = default;
        }
        bool still = (double)runner["vx"]! == (double)last["vx"]! && (double)runner["vz"]! == (double)last["vz"]! &&
            runner["blend"]!.AsObject().Count == 1 && last["blend"]!.AsObject().Count == 1 && (double)runner["y"]! == 0;
        foreach (var side in new[] { "left", "right" })
        {
            var a = Feet(frames[t - 1], side);
            var b = Feet(frames[t], side);
            if (!(bool)b["planted"]!) continue;
            double d = Math.Sqrt(Math.Pow((double)b["x"]! - (double)a["x"]!, 2) + Math.Pow((double)b["z"]! - (double)a["z"]!, 2));
            var s = all[name];
            all[name] = (s.Meters + d, Math.Max(s.Peak, d * 60), s.Samples + 1);
            if (!still) continue;
            s = steady[name];
            steady[name] = (s.Meters + d, Math.Max(s.Peak, d * 60), s.Samples + 1);
        }
    }
    static double Mean((double Meters, double Peak, int Samples) s) => s.Samples == 0 ? 0 : s.Meters / s.Samples * 60;
    Console.WriteLine("segment    turn rad/s  planted  slide m  mean m/s  peak m/s | steady planted  mean m/s  peak m/s");
    foreach (var name in segments)
    {
        float turn = ProjectGame.Drill.First(d => d.Name == name).Turn;
        var (a, s) = (all[name], steady[name]);
        Console.WriteLine($"{name,-10} {turn,10:0.00} {a.Samples,8} {a.Meters,8:0.000} {Mean(a),9:0.000} {a.Peak,9:0.000} | " +
            $"{s.Samples,14} {Mean(s),9:0.000} {s.Peak,9:0.000}");
    }
    // Standing still never slides. At a steady speed a planted foot slides only by the turn about the
    // root, so its speed is bounded by the turn rate times its reach from the hips.
    Check.Equal(0.0, all["idle"].Meters);
    Check.Equal(0.0, all["rest"].Meters);
    foreach (var name in segments)
    {
        float turn = MathF.Abs(ProjectGame.Drill.First(d => d.Name == name).Turn);
        var s = steady[name];
        Check.That(name is "idle" or "rest" || s.Samples > 60, $"{name}: {s.Samples} steady planted samples");
        Check.That(s.Peak <= .02 + .6 * turn, $"{name}: {s.Peak:0.000} m/s peak slide at {turn} rad/s");
    }

    // Transition continuity: the largest joint change per tick near a state change stays within the
    // range of ordinary motion in the same drill.
    double calm = 0, worst = 0;
    var changes = new List<int>();
    for (int t = 2; t < frames.Count; t++)
        if ((string)Runner(frames[t])["state"]! != (string)Runner(frames[t - 1])["state"]! ||
            (string)Runner(frames[t])["upper"]! != (string)Runner(frames[t - 1])["upper"]!) changes.Add(t);
    for (int t = 2; t < frames.Count; t++)
    {
        double step = (double)frames[t]["state"]!["pose"]!["stepDegrees"]!;
        if (changes.Any(c => t >= c && t < c + 30)) worst = Math.Max(worst, step);
        else calm = Math.Max(calm, step);
    }
    Console.WriteLine($"{changes.Count} state changes. Largest joint step per tick: {worst:0.0}° in transitions, {calm:0.0}° elsewhere.");
    Check.That(changes.Count >= 7, changes.Count);
    Check.That(worst <= calm * 1.25, $"{worst:0.0}° against {calm:0.0}°");

    // Seek into fades, blends and the reload layer, forward and backward, through checkpoints.
    var session = new GameSession(new ProjectGame());
    session.Seek(ProjectGame.Length);
    Check.That(session.CheckpointCount > 5, session.CheckpointCount);
    // Three ticks into every fade, forward through the drill, then each change again on the way back.
    int[] ticks = [.. changes.Select(c => c + 3), .. changes.AsEnumerable().Reverse().Select(c => c + 1), 1];
    foreach (int change in changes)
    {
        var runner = Runner(frames[change + 3]);
        Check.That(runner["blend"]!.AsObject().Count == 2 || (double)runner["upperWeight"]! is > 0 and < 1, runner);
    }
    foreach (int tick in ticks)
    {
        Check.Equal(tick, session.Seek(tick));
        Check.That(JsonNode.DeepEquals(frames[tick], session.Snapshot()), $"tick {tick}: {session.Snapshot()} != {frames[tick]}");
        // Continue across the next transitions without drift.
        for (int i = 1; i <= 45 && session.Step(); i++)
            Check.That(JsonNode.DeepEquals(frames[tick + i], session.Snapshot()), $"tick {tick + i} after seeking to {tick}");
    }
    Console.WriteLine($"Seeking through checkpoints to {ticks.Length} ticks inside fades matched an uninterrupted run, and 45 ticks after each.");
    return Task.CompletedTask;
});
