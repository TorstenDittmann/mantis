// Run the Drillyard drill on the CPU. Report foot sliding per drill segment, check that state machine
// transitions do not pop the pose, and seek through checkpoints into fades and blends. Then compare blending,
// trimmed clips and motion matching on the same stops and turns, and measure what the searches cost.
// Usage: dotnet run tests/drillyard-smoke.cs
// CI headless: Measure foot sliding and seek into animation fades
#:project Support/Mantis.TestSupport.csproj
#:project ../samples/Drillyard/Game.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.Rendering;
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
    for (int t = 1; t <= ProjectGame.DrillLength; t++)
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

    // The trial: three characters follow the same orders. Only how their clips are chosen differs.
    string[] ways = ["blended", "authored", "matched"];
    int first = ProjectGame.DrillLength + 1;
    var orders = frames.Skip(first).Select(f => f["events"]!.AsArray().Any(e => (string?)e!["kind"] == "order")).ToList();
    static double Of(JsonObject f, string way, string field) => f["state"]!["trial"]?[way]?[field] is { } v ? (double)v : 0;
    var totals = ways.ToDictionary(w => w, _ => (Slide: 0.0, Peak: 0.0, Fast: 0, Sink: 0.0, Jolt: 0.0, Away: 0.0));
    var rows = new List<(string Name, double[] Slide, double[] Peak, double[] Jolt)>();
    for (int t = first; t < frames.Count; t++)
    {
        if (t == first || orders[t - first])
            rows.Add(((string)frames[t]["state"]!["trial"]!["order"]!, new double[3], new double[3], new double[3]));
        for (int w = 0; w < 3; w++)
        {
            double slid = Of(frames[t], ways[w], "slide") - Of(frames[t - 1], ways[w], "slide"), jolt = Of(frames[t], ways[w], "joltDegrees");
            var s = totals[ways[w]];
            totals[ways[w]] = (s.Slide + slid, Math.Max(s.Peak, slid * 60), s.Fast + (slid * 60 > .5 ? 1 : 0),
                Math.Max(s.Sink, Of(frames[t], ways[w], "sink")), Math.Max(s.Jolt, jolt), Math.Max(s.Away, Of(frames[t], ways[w], "away")));
            rows[^1].Slide[w] += slid;
            rows[^1].Peak[w] = Math.Max(rows[^1].Peak[w], slid * 60);
            rows[^1].Jolt[w] = Math.Max(rows[^1].Jolt[w], jolt);
        }
    }
    Console.WriteLine("\norder       slide m: blended authored matched | peak m/s: blended authored matched | jolt deg/tick: blended authored matched");
    foreach (var (name, slide, peak, jolt) in rows)
        Console.WriteLine($"{name,-11} {slide[0],16:0.000} {slide[1],8:0.000} {slide[2],7:0.000} | {peak[0],17:0.00} {peak[1],8:0.00} {peak[2],7:0.00} | " +
            $"{jolt[0],22:0.0} {jolt[1],8:0.0} {jolt[2],7:0.0}");
    foreach (var (way, s) in totals)
        Console.WriteLine($"{way,-9} planted feet slid {s.Slide:0.00} m, {s.Fast} ticks above 0.5 m/s, peak {s.Peak:0.0} m/s, deepest sole {s.Sink * 100:0.0} cm, " +
            $"largest jolt {s.Jolt:0.0}° per tick, at most {s.Away:0.00} m from the steering");
    var (blended, authored, matched) = (totals["blended"], totals["authored"], totals["matched"]);
    Check.That(matched.Slide < .5 * blended.Slide && matched.Slide < .65 * authored.Slide, $"matched slide {matched.Slide:0.00} m");
    Check.That(matched.Fast < .5 * blended.Fast && matched.Peak < blended.Peak && matched.Peak < authored.Peak, $"matched peak {matched.Peak:0.00} m/s");
    Check.That(matched.Away < .35 && matched.Sink < .06, $"matched {matched.Away:0.00} m away, sole {matched.Sink:0.000} m deep");
    // A change of clip may hurry a joint, but nothing may snap. Ordinary running reaches 9 degrees.
    Check.That(matched.Jolt < 16, $"matched jolt {matched.Jolt:0.0}°");

    // What a search costs. The wish changes all the time, so every update searches.
    var motions = ProjectGame.TrialMotions;
    var matcher = new MotionMatcher(motions, "stand");
    var body = new MotionSteering();
    var path = new MotionTarget[motions.Features.Horizons.Length];
    var random = new Random(7);
    long compared = 0;
    var searching = new List<double>();
    for (int i = 0; i < 6000; i++)
    {
        if (i % 40 == 0)
        {
            float heading = random.NextSingle() * MathF.Tau;
            body.Wish(new Vector2(MathF.Sin(heading), MathF.Cos(heading)) * (3.6f * random.NextSingle()), heading);
        }
        body.Update(1 / 60f);
        body.Predict(motions.Features.Horizons, body.Position, body.Yaw, path);
        long start = Stopwatch.GetTimestamp();
        matcher.Update(1 / 60f, path);
        double microseconds = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
        // The first thousand warm up the compiler.
        if (matcher.Compared == 0 || i < 1000) continue;
        compared += matcher.Compared;
        searching.Add(microseconds);
    }
    searching.Sort();
    double share = (double)compared / searching.Count / motions.Frames;
    long Keys(Func<string, bool> named) => motions.Model.Clips.Where(c => named(c.Name)).Sum(c => c.Tracks.Count * 20L * (long)(c.Duration * 60 + 1));
    Console.WriteLine($"\nA search compares {share * 100:0.0}% of {motions.Frames} frames and takes {searching[searching.Count / 2]:0} µs, " +
        $"{searching[(int)(searching.Count * .95)]:0} µs at the 95th percentile, including a change of clip.");
    Console.WriteLine($"Memory: {motions.Bytes / 1048576.0:0.0} MiB of features and {Keys(n => n.StartsWith("take_") || n is "stand" or "walk" or "run") / 1048576.0:0.0} MiB of keys, " +
        $"against {Keys(n => n.StartsWith("start_") || n.StartsWith("stop_") || n.StartsWith("turn_") || n is "stand" or "walk" or "run") / 1048576.0:0.0} MiB for the trimmed clips.");
    Check.That(share < .1, $"a search compared {share * 100:0.0}% of the frames");

    // Seek into fades, blends and the reload layer, forward and backward, through checkpoints.
    var session = new GameSession(new ProjectGame());
    session.Seek(ProjectGame.Length);
    Check.That(session.CheckpointCount > 5, session.CheckpointCount);
    // Three ticks into every fade, forward through the drill, then each change again on the way back.
    int[] ticks = [.. changes.Select(c => c + 3), .. changes.AsEnumerable().Reverse().Select(c => c + 1), 1,
        // Right after an order in the trial, while the matched pose still fades, and in the middle of one.
        .. Enumerable.Range(first, frames.Count - first - 60).Where(t => orders[t - first]).Where((_, i) => i % 3 == 0).SelectMany(t => new[] { t + 4, t + 31 })];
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
