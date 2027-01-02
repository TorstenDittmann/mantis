using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.Rendering;

namespace Mantis.Headless;

/// <summary>
/// The part of a playtest that needs no graphics device: play the whole replay twice, listen to it, time its ticks and
/// look at the geometry of some moments. The desktop host then draws the same moments. See docs/playtest.md.
/// </summary>
internal static class PlaytestCommand
{
    private const double TickBudgetMs = 1000.0 / Game.Game.TicksPerSecond;
    private const int Width = 192, Height = 108;
    private const double OverlapSeconds = 30;

    public static int Run(string[] args, Game.Game game, TextWriter output)
    {
        string? from = null, files = null, cheating = "auto";
        int seed = 0, moments = 12, players = FirstTimer.Players;
        int? until = null;
        for (int i = 0; i < args.Length; i += 2)
        {
            if (i + 1 == args.Length) throw new ArgumentException($"Missing value for {args[i]}.");
            int Number() => int.TryParse(args[i + 1], CultureInfo.InvariantCulture, out int n) ? n : throw new ArgumentException($"Expected integer for {args[i]}.");
            switch (args[i])
            {
                case "--from": from = args[i + 1]; break;
                case "--seed": seed = Number(); break;
                case "--until": until = Number(); break;
                case "--pictures": moments = Number(); break;
                case "--players": players = Number(); break;
                case "--cheater": cheating = args[i + 1]; break;
                case "--files": files = args[i + 1]; break;
                default: throw new ArgumentException($"Unknown playtest option '{args[i]}'.");
            }
        }

        var faults = new List<PlaytestFault>();
        string? runId = null;
        var session = from == null ? new GameSession(game, seed) : GameSession.VerifyRecording(game, from, out runId);
        session.ConfigureCheckpoints(maxCount: 0);
        int last = Math.Min(session.LastTick, until ?? int.MaxValue);
        if (last > TraceArchive.MaxTick) throw new ArgumentException($"A playtest covers at most {TraceArchive.MaxTick} ticks. Use --until.");
        if (last < 1) faults.Add(new("noReplay", PlaytestFault.Fault, null, "The game has no recorded inputs, so there is nothing to play.",
            "Return the inputs of a complete run from Replay or CommandReplay. See docs/replay.md."));

        // Every host that a player sees runs this before the first tick, so what it prepares is no hitch during play.
        try
        {
            game.Output = new(1280, 720);
            foreach (float _ in game.Loading()) { }
        }
        catch (Exception e) { faults.Add(PlaytestFault.Loading(e)); }

        var ticks = new double[last + 1];
        var calls = new double[last + 1];
        var sound = new PlaytestSound(game);
        var run = new PlaytestRun(game.Cinematic);
        int reached = 0;
        JsonObject? end = null;
        try
        {
            sound.Advance();
            while (game.Tick < last)
            {
                long start = Stopwatch.GetTimestamp();
                if (!session.Step()) break;
                ticks[game.Tick] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                reached = game.Tick;
                sound.Advance();
                calls[reached] = sound.CallMs;
                var (moving, step) = PlaytestRun.Wants(session);
                run.Tick(reached, moving, step, game.Events, () => game.State, faults);
            }
            end = session.Snapshot();
        }
        catch (Exception e) { faults.Add(Crash(e, game, "")); }
        var (completed, succeeded) = (game.IsComplete, game.Succeeded);
        var heard = sound.Finish(faults);
        var played = run.Finish(reached, faults);
        if (end != null && last > 0 && !game.Cinematic && until == null && !(completed && succeeded))
            faults.Add(new("notCompleted", PlaytestFault.Warning, reached, completed ? "The replay ends in defeat." : "The replay ends before the game is complete.",
                "Record inputs that reach the end, so that a playtest sees the whole game. If the game has no end, ignore this.",
                new() { ["completed"] = completed, ["succeeded"] = succeeded }));

        // Compilation and collection make single ticks slow. Work that is slow by itself is slow both times.
        var scenes = new JsonObject();
        var skipped = new JsonArray();
        if (end != null && last > 0)
        {
            session.Seek(0);
            for (int t = 1; t <= reached; t++)
            {
                long start = Stopwatch.GetTimestamp();
                session.Step();
                ticks[t] = Math.Min(ticks[t], Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            }
            if (!JsonNode.DeepEquals(end, session.Snapshot()))
                faults.Add(new("replayDiffers", PlaytestFault.Fault, reached, "Playing the same inputs twice gave two different results.",
                    "Run mantis run --verify to find the first tick that differs. Look for wall clocks, unseeded random numbers and state that OnReset does not restore."));
        }
        int[] at = Moments(reached, moments);
        if (end != null) scenes = Look(session, at, faults, skipped);

        double[] sorted = [.. ticks.Skip(1).Take(reached).Order()];
        Slow("slowTicks", "Ticks", "the simulation", ticks, "Profile with mantis benchmark --headless. Spread the work over several ticks, or search less often.");
        Slow("slowSoundCalls", "SoundFor, SpatialSoundFor or Loops", "naming sounds", calls, "Load every clip once and keep it in a field, and decode it with Preload in Loading. The first use of a clip that is not ready stops the game for a moment. See docs/audio.md.");
        void Slow(string code, string what, string where, double[] ms, string fix)
        {
            int[] over = [.. Enumerable.Range(1, reached).Where(t => ms[t] > TickBudgetMs / 2).OrderByDescending(t => ms[t])];
            // One slow call can be a first load, or the machine's.
            if (over.Length < 3 && !(over.Length == 2 && ms[over[1]] > TickBudgetMs)) return;
            // The first use of a clip decodes it, which is one hitch each. Only work on many ticks slows the whole game.
            int often = code == "slowSoundCalls" ? Math.Max(2, reached / 50) : 2;
            faults.Add(new(code, ms[over[0]] > TickBudgetMs && over.Length >= often ? PlaytestFault.Fault : PlaytestFault.Warning, over[0],
                FormattableString.Invariant($"{what} take up to {ms[over[0]]:0.0} ms, and {over.Length} take more than half of a frame at 60 pictures per second. A browser is slower still."),
                fix, new()
                {
                    ["worstMs"] = PlaytestFault.Round(ms[over[0]]), ["ticks"] = over.Length, ["worstTicks"] = PlaytestFault.List(over.Take(5)),
                    ["work"] = where, ["measuredOn"] = "the processor of this machine"
                }));
        }

        // Commands can only be forged where a server takes them from somebody else's computer, unless asked for.
        JsonObject? cheater = null;
        if (cheating == "on" || cheating == "auto" && game is IOnlineGame)
        {
            if (end != null) cheater = Cheater.Run(game, session, reached, files, faults, skipped);
            else skipped.Add((JsonNode)new JsonObject { ["part"] = "cheater", ["reason"] = "The game stops with an error during its own recording. Fix that first." });
        }

        // Last, because they play the same game object in their own way.
        string? unable = "Not asked for, because players is 0.";
        var first = players > 0 ? FirstTimer.Run(game, players, Math.Min(until ?? int.MaxValue, FirstTimer.MostTicks), files, faults, out unable) : null;
        if (first == null) skipped.Add((JsonNode)new JsonObject { ["part"] = "firstTime", ["reason"] = unable });

        output.WriteLine(new JsonObject
        {
            ["scenario"] = game.Title, ["build"] = game.Build, ["runId"] = runId, ["seed"] = game.Seed, ["ticks"] = reached,
            ["seconds"] = PlaytestFault.Round((double)reached / Game.Game.TicksPerSecond, 1), ["completed"] = completed, ["succeeded"] = succeeded,
            ["moments"] = PlaytestFault.List(at),
            ["measurements"] = new JsonObject
            {
                ["tickMs"] = new JsonObject { ["median"] = At(.5), ["p99"] = At(.99), ["worst"] = At(1) },
                ["scenes"] = scenes, ["sound"] = heard, ["run"] = played, ["firstTime"] = first, ["cheater"] = cheater
            },
            ["skipped"] = skipped,
            ["faults"] = new JsonArray([.. faults.Select(f => f.ToJson())])
        }.ToJsonString());
        return 0;

        double At(double q) => sorted.Length == 0 ? 0 : PlaytestFault.Round(sorted[Math.Clamp((int)Math.Ceiling(q * sorted.Length) - 1, 0, sorted.Length - 1)], 3);
    }

    /// <summary>Ticks spread over the run, from its first picture to its last.</summary>
    internal static int[] Moments(int last, int count) =>
        [.. Enumerable.Range(0, Math.Max(1, count)).Select(i => count < 2 ? 0 : (int)((long)last * i / (count - 1))).Distinct()];

    internal static PlaytestFault Crash(Exception error, Game.Game game, string where)
    {
        var cause = error.GetBaseException();
        return new("crash", PlaytestFault.Fault, game.Tick, $"The game stopped{where} with {cause.GetType().Name}: {cause.Message}",
            "Fix the error at the first line of the stack that is in your project.",
            new() { ["stack"] = PlaytestFault.List((cause.StackTrace ?? "").Split('\n').Take(12).Select(l => l.Trim())) });
    }

    // What the pictures of these ticks consist of. The camera is the player's.
    private static JsonObject Look(GameSession session, int[] moments, List<PlaytestFault> faults, JsonArray skipped)
    {
        var game = session.Game;
        var times = new List<double>();
        var through = new Dictionary<string, (double Share, int Tick, PickFacing Facing, int Seen)>();
        var averted = new Dictionary<string, (double Share, int Tick, PickFacing Facing, int Away, int Seen)>();
        var broken = new Dictionary<string, (int Tick, GeometryIssue Issue, string Name)>();
        var overlapping = new Dictionary<(string, string), (int Tick, SurfaceOverlap Overlap)>();
        var searching = new Stopwatch();
        int slowest = 0, unsearched = 0;
        session.Seek(0);
        try
        {
            foreach (int tick in moments)
            {
                while (game.Tick < tick && session.Step()) { }
                var before = session.Snapshot();
                Scene? scene = null;
                double best = double.MaxValue;
                for (int i = 0; i < 3; i++)
                {
                    game.Output = new(1280, 720);
                    long start = Stopwatch.GetTimestamp();
                    scene = game.DrawFrame(true, 16f / 9, 0);
                    best = Math.Min(best, Stopwatch.GetElapsedTime(start).TotalMilliseconds);
                }
                if (times.Count == 0 || best > times.Max()) slowest = tick;
                times.Add(best);
                if (!JsonNode.DeepEquals(before, session.Snapshot()) && !faults.Exists(f => f.Code == "drawChangesState"))
                    faults.Add(new("drawChangesState", PlaytestFault.Fault, tick, "Drawing a picture changed the state of the game.",
                        "Change gameplay state only in OnTick and OnReset. Draw runs a different number of times on every display."));
                if (searching.Elapsed.TotalSeconds > OverlapSeconds) unsearched++;
                foreach (var shown in scene!.Shown) Inspect(shown, tick);
            }
        }
        catch (Exception e) { faults.Add(Crash(e, game, " while it drew a picture")); }

        foreach (var (name, (share, tick, facing, seen)) in through.OrderByDescending(t => t.Value.Share).Take(6))
            faults.Add(new("facesInward", share >= .02 ? PlaytestFault.Fault : PlaytestFault.Warning, tick,
                FormattableString.Invariant($"{name} shows its back in {100 * share:0.0}% of the picture. Backs are not drawn, so one looks through it."),
                "Turn its triangles around: swap two indices of each, or flip the normals and the winding in the modeling tool. "
                    + "Make the material double sided only for thin things such as leaves and cloth. If it covers most of the picture, the camera is probably inside of it: keep the camera out of walls and objects.",
                Where(facing, share, seen)));
        foreach (var (name, (share, tick, facing, away, seen)) in averted.Where(a => a.Value.Share > 0 && a.Value.Away > .8 * a.Value.Seen).OrderByDescending(t => t.Value.Share).Take(6))
            faults.Add(new("normalsInward", PlaytestFault.Warning, tick,
                FormattableString.Invariant($"The normals of {name} point away from the camera in {100 * share:0.0}% of the picture, so light falls on its wrong side."),
                "Negate its normals, or compute them from the triangles.", Where(facing, share, seen)));
        foreach (var (code, (tick, issue, name)) in broken.Take(8))
            faults.Add(new("geometry", PlaytestFault.Fault, tick, $"{name}: {issue.Message}", issue.Fix, new() { ["issue"] = issue.Code, ["draw"] = issue.Draw }));
        Overlapping();
        if (unsearched > 0)
            skipped.Add((JsonNode)new JsonObject
            {
                ["part"] = "overlappingFaces",
                ["reason"] = $"The scenes are large, so {unsearched} of {moments.Length} moments were not searched for overlapping faces. Use mantis audit at a tick of your choice."
            });
        if (times.Count == 0) return [];
        double[] sorted = [.. times.Order()];
        double median = sorted[sorted.Length / 2], worst = sorted[^1];
        if (worst > TickBudgetMs / 2)
            faults.Add(new("slowScenes", median > TickBudgetMs ? PlaytestFault.Fault : PlaytestFault.Warning, slowest,
                FormattableString.Invariant($"Draw takes up to {worst:0.0} ms to describe a picture, before the graphics card starts. The usual picture takes {median:0.0} ms."),
                "Build meshes once and keep them. Move many alike things with instances, and use ResidentScene for what stands still.",
                new() { ["medianMs"] = PlaytestFault.Round(median), ["worstMs"] = PlaytestFault.Round(worst), ["measuredOn"] = "the processor of this machine" }));
        return new() { ["medianMs"] = PlaytestFault.Round(median, 3), ["worstMs"] = PlaytestFault.Round(worst, 3) };

        // One finding for each pair that fills some of the picture. The rest are many and small, so they share a note.
        void Overlapping()
        {
            const double picture = 1280 * 720;
            var all = overlapping.Values.OrderByDescending(o => Share(o.Overlap)).ThenByDescending(o => o.Overlap.Area).ToArray();
            var shown = all.Where(o => Share(o.Overlap) >= .0001).Take(6).ToArray();
            foreach (var (tick, o) in shown)
            {
                var place = o.Places[0];
                faults.Add(new("overlappingFaces", Share(o) >= .005 ? PlaytestFault.Fault : PlaytestFault.Warning, tick, o.Message, o.Fix, new()
                {
                    ["share"] = PlaytestFault.Round(Share(o), 4), ["first"] = Name(o.First), ["second"] = Name(o.Second),
                    ["position"] = PlaytestFault.List(place.Position), ["normal"] = PlaytestFault.List(o.Normal), ["move"] = o.Move,
                    ["places"] = o.Count, ["x"] = place.X, ["y"] = place.Y
                }));
            }
            if (all.Length == shown.Length) return;
            var (at, next) = all[shown.Length];
            int more = all.Length - shown.Length;
            faults.Add(new("overlappingFaces", PlaytestFault.Note, at,
                $"{more} {(more == 1 ? "pair" : "pairs")} of objects overlap where the camera hardly looked, for example: {next.Message}",
                "Run mantis audit at this tick for the full list with places. " + next.Fix, new() { ["pairs"] = more }));

            static double Share(SurfaceOverlap o) => Math.Min(1, o.Places.Sum(p => p.Pixels) / picture);
        }

        void Inspect(Scene scene, int tick)
        {
            if (searching.Elapsed.TotalSeconds <= OverlapSeconds)
            {
                searching.Start();
                foreach (var overlap in SurfaceOverlaps.Find(scene, 1280, 720, limit: 64).Overlaps)
                {
                    var key = (Name(overlap.First), Name(overlap.Second));
                    if (!overlapping.TryGetValue(key, out var known) || overlap.Places.Sum(p => p.Pixels) > known.Overlap.Places.Sum(p => p.Pixels))
                        overlapping[key] = (tick, overlap);
                }
                searching.Stop();
            }
            foreach (var issue in GeometryAudit.InspectDraws(scene, 1280, 720).Issues)
                if (issue.Severity == "error" && !Meant(scene, issue))
                    broken.TryAdd($"{issue.Code}", (tick, issue, issue.Draw < 0 ? "The scene" : Name(ScenePicker.DescribeDraw(scene, issue.Draw))));
            foreach (var facing in ScenePicker.Facing(scene, Width, Height))
            {
                string name = Name(facing.Object);
                double pixels = Width * Height, share = facing.Through / pixels, away = facing.Averted / pixels;
                if (share >= .004 && share > through.GetValueOrDefault(name).Share) through[name] = (share, tick, facing, facing.Seen);
                if (facing.Seen == 0) continue;
                var sum = averted.GetValueOrDefault(name);
                (sum.Away, sum.Seen) = (sum.Away + facing.Averted, sum.Seen + facing.Seen);
                if (away >= .01 && away > sum.Share) (sum.Share, sum.Tick, sum.Facing) = (away, tick, facing);
                averted[name] = sum;
            }
        }

        // Games hide things by scaling them to nothing. A surface shader may do without normals, and its vertex function may
        // keep numbers of its own in the transform.
        static bool Meant(Scene scene, GeometryIssue issue)
        {
            if (issue.Draw < 0 || issue.Code is not ("invalidTransform" or "invalidNormal")) return false;
            var batch = scene.Batches[issue.Draw];
            if (batch.Mesh.Shading is { } shading && (issue.Code == "invalidNormal" || shading.Shader.Vertex != null)) return true;
            return issue.Code == "invalidTransform" && issue.Index is { } i && i < batch.Instances.Length && float.IsFinite(batch.Instances[i].Model.GetDeterminant());
        }

        static JsonObject Where(PickFacing facing, double share, int seen) => new()
        {
            ["share"] = PlaytestFault.Round(share, 4), ["object"] = facing.Object.ObjectId, ["asset"] = facing.Object.Source?.Asset,
            ["part"] = facing.Object.Source?.Part, ["material"] = facing.Object.Material.Shader ?? facing.Object.Material.Name, ["draw"] = facing.Object.Draw,
            // As a share of the picture, so that it fits every size.
            ["x"] = PlaytestFault.Round((facing.X + .5) / Width, 3), ["y"] = PlaytestFault.Round((facing.Y + .5) / Height, 3)
        };
    }

    internal static string Name(PickObject o) => SurfaceOverlaps.Name(o);
}
