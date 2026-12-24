using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.Graphics;
using Mantis.Rendering;

namespace Mantis.Native;

/// <summary>
/// The part of a playtest that needs a graphics device: load the game as a player does, draw short bursts of frames at
/// some moments of the replay, look for flicker, black and frozen pictures, and put one picture of each moment on a
/// sheet. See docs/playtest.md.
/// </summary>
public static class PlaytestPictures
{
    // Whole ticks show what changes between ticks. The parts of one tick show what is unstable while almost nothing moves.
    private const int WarmUp = 3, WholeTicks = 6, Parts = 6, Burst = WarmUp + WholeTicks + 1;
    /// <summary>The shares of the picture from which flicker counts, in patches and in thin lines.</summary>
    private const double Patches = .001, Lines = .005;

    private sealed record Jumps(int Tick, string Severity, PlaytestPicture.Shimmer Found, string? Surface, bool Stands, bool Blended);
    private const int CellWidth = 320, Gap = 4, Strip = 18;

    private sealed record Moment(int Tick, PlaytestPicture Picture, string State)
    {
        public List<(int X, int Y, int Width, int Height)> Marks { get; } = [];
    }

    public static int Run(string[] args, Func<Mantis.Game.Game> create, TextWriter output)
    {
        var options = new Dictionary<string, string>();
        for (int i = 0; i < args.Length; i += 2)
            if (i + 1 == args.Length || !options.TryAdd(args[i], args[i + 1])) throw new ArgumentException($"Expected one value for {args[i]}.");
        string Take(string name, string fallback) => options.Remove(name, out var value) ? value : fallback;
        int width = int.Parse(Take("--width", "640")), height = int.Parse(Take("--height", "360")), budget = int.Parse(Take("--budget", "240"));
        string quality = NativeHost.ValidateQuality(Take("--quality", "auto")), sheet = Take("--sheet", ""), from = Take("--from", "");
        int seed = int.Parse(Take("--seed", "0"));
        int[] moments = [.. Take("--moments", "0").Split(',').Select(int.Parse)];
        if (options.Count > 0) throw new ArgumentException($"Unknown playtest option '{options.First().Key}'.");
        var faults = new List<PlaytestFault>();
        var game = create();
        NativeHost host;
        // Only a missing device skips the pictures. Any later error is the game's.
        try { host = new NativeHost(width, height, offscreen: true, game.Title, quality) { KeepPixels = true }; }
        catch (Exception e) when (e is not ArgumentException)
        {
            output.WriteLine(new JsonObject { ["skipped"] = $"No graphics device could be opened. {e.GetBaseException().Message}" }.ToJsonString());
            return 0;
        }
        using var _ = host;
        bool software = GpuHost.SoftwareDriver(host.Driver);
        var session = from.Length > 0 ? GameSession.VerifyRecording(game, from, out string _) : new GameSession(game, seed);
        session.ConfigureCheckpoints(maxCount: 0);

        double loadingMs = Load(session, host, faults, out bool prepared);
        var shown = new List<Moment>();
        var times = new List<(int Tick, double Ms)>();
        var late = new List<(int Tick, string Name)>();
        int bursts = 0, planned = moments.Length;
        var clock = Stopwatch.StartNew();
        try { Play(); }
        catch (Exception e)
        {
            var cause = e.GetBaseException();
            faults.Add(new("crash", PlaytestFault.Fault, game.Tick, $"Drawing stopped with {cause.GetType().Name}: {cause.Message}",
                "Fix the error at the first line of the stack that is in your project.",
                new() { ["stack"] = PlaytestFault.List((cause.StackTrace ?? "").Split('\n').Take(12).Select(l => l.Trim())) }));
        }
        Still();
        Speed();
        if (prepared && late.Count > 0)
            faults.Add(new("lateShaders", PlaytestFault.Warning, late[0].Tick,
                $"{late.Count} shader programs were first needed during play, at tick {late[0].Tick} for the first time. Each can stop the game for a moment on its first use.",
                "Return a scene with the new effect, place or character from Looks, so that it is prepared while the game loads. See docs/pipeline-cache.md.",
                new() { ["programs"] = PlaytestFault.List(late.Select(l => l.Name).Distinct().Take(8)), ["ticks"] = PlaytestFault.List(late.Select(l => l.Tick).Distinct().Take(8)) }));
        if (sheet.Length > 0 && shown.Count > 0) Sheet(sheet, shown);

        double[] sorted = [.. times.Select(t => t.Ms).Order()];
        output.WriteLine(new JsonObject
        {
            ["driver"] = host.Driver, ["software"] = software, ["quality"] = host.Quality, ["width"] = width, ["height"] = height,
            ["pictures"] = new JsonArray([.. shown.Select((m, i) => (JsonNode)new JsonObject { ["number"] = i + 1, ["tick"] = m.Tick, ["time"] = PlaytestFault.Time(m.Tick) })]),
            ["sheet"] = sheet.Length > 0 && shown.Count > 0 ? sheet : null, ["bursts"] = bursts, ["loadingMs"] = PlaytestFault.Round(loadingMs, 0),
            ["frameMs"] = sorted.Length == 0 ? null : new JsonObject
            {
                ["median"] = PlaytestFault.Round(sorted[sorted.Length / 2], 1), ["worst"] = PlaytestFault.Round(sorted[^1], 1), ["frames"] = sorted.Length,
                ["renderer"] = software ? "software renderer, so these times say nothing about a graphics card" : host.Driver
            },
            ["faults"] = new JsonArray([.. faults.Select(f => f.ToJson())])
        }.ToJsonString());
        return 0;

        PlaytestPicture Frame(float blend, bool timed)
        {
            game.Output = new(host.Width, host.Height);
            long start = Stopwatch.GetTimestamp();
            int built = host.BuiltPipelines.Count;
            host.Draw(game.DrawFrame(true, (float)width / height, 0, blend));
            bool compiled = false;
            for (; built < host.BuiltPipelines.Count; built++)
            {
                compiled = true;
                if (!host.BuiltPipelines[built].Prepared) late.Add((game.Tick, host.BuiltPipelines[built].Name));
            }
            // Building a shader is reported on its own.
            if (timed && !compiled) times.Add((game.Tick, Stopwatch.GetElapsedTime(start).TotalMilliseconds));
            return new(width, height, host.Pixels!);
        }

        void Play()
        {
            var flicker = new List<Jumps>();
            for (int m = 0; m < moments.Length; m++)
            {
                int tick = moments[m];
                // A burst ends at its moment, so the picture on the sheet is its last whole tick.
                int first = Math.Max(shown.Count == 0 ? 0 : shown[^1].Tick + 1, tick - Burst + 1);
                while (game.Tick < first && session.Step()) { }
                host.ResetHistory();
                // Later bursts give way when the time runs out. The pictures stay.
                double left = budget - clock.Elapsed.TotalSeconds, each = times.Count == 0 ? 0 : times.Average(t => t.Ms) / 1000;
                bool burst = tick - first >= WarmUp + 2 && left > each * (WarmUp + WholeTicks + Parts + 2 * (moments.Length - m));
                if (!burst)
                {
                    // Two pictures let effects that need a history settle.
                    while (game.Tick < tick - 1 && session.Step()) { }
                    if (game.Tick < tick) { Frame(1, false); session.Step(); }
                    shown.Add(new(game.Tick, Frame(1, true), game.State.ToJsonString()));
                    continue;
                }
                bursts++;
                var whole = new List<PlaytestPicture>();
                var parts = new List<PlaytestPicture>();
                while (true)
                {
                    int behind = tick - game.Tick;
                    // The last tick is drawn in parts, from the one before it to its end.
                    if (behind == 0)
                        for (int p = 1; p < Parts; p++) parts.Add(Frame((float)p / Parts, false));
                    var frame = Frame(1, true);
                    if (behind < WholeTicks) whole.Add(frame);
                    if (behind == 0) parts.Add(frame);
                    if (behind == 0 || !session.Step()) break;
                }
                var moment = new Moment(game.Tick, whole[^1], game.State.ToJsonString());
                shown.Add(moment);
                Flash(whole, moment.Tick);
                var still = PlaytestPicture.Flicker(parts, 2);
                var moving = PlaytestPicture.Flicker(whole, 3);
                // Whole patches that jump while nothing moves are broken, as is a jump that is most of what changes. Where
                // the camera or a pattern moves, patches may only pass by, and single lines crawl at every size.
                double change = Enumerable.Range(1, whole.Count - 1).Average(i => whole[i].Changed(whole[i - 1]));
                string severity = still.Solid >= Patches || moving.Solid >= Patches && moving.Share > .3 * change ? PlaytestFault.Fault
                    : moving.Solid >= Patches ? PlaytestFault.Warning : Math.Max(still.Share, moving.Share) >= Lines ? PlaytestFault.Note : "";
                if (severity.Length == 0) continue;
                bool stands = severity == PlaytestFault.Note ? still.Share >= moving.Share : still.Solid >= moving.Solid;
                var worst = stands ? still : moving;
                if (severity != PlaytestFault.Note) moment.Marks.Add((worst.X, worst.Y, worst.Width, worst.Height));
                var under = ScenePicker.Pick(game.Draw(true, (float)width / height, 0), width, height, worst.X + worst.Width / 2, worst.Y + worst.Height / 2);
                bool blended = under.Hit?.Decision == "blended";
                // Rain, spray and sparks blend, and may flicker on purpose. A solid surface may not.
                if (blended && severity == PlaytestFault.Fault) severity = PlaytestFault.Warning;
                flicker.Add(new(moment.Tick, severity, worst, under.Hit?.Object is { } o ? o.Source?.Part ?? o.Material.Shader ?? o.ObjectId : null, stands, blended));
            }
            if (flicker.Count == 0) return;
            string[] order = [PlaytestFault.Note, PlaytestFault.Warning, PlaytestFault.Fault];
            var top = flicker.MaxBy(f => (Array.IndexOf(order, f.Severity), f.Found.Share))!;
            faults.Add(new("flicker", top.Severity, top.Tick,
                FormattableString.Invariant($"{100 * top.Found.Share:0.0}% of the picture jumps between light and dark from frame to frame")
                    + (top.Severity == PlaytestFault.Note ? ", in thin lines and small dots." : top.Stands ? ", even while almost nothing moves." : ".")
                    + (top.Blended ? " An effect that blends covers the area, so it may be meant." : ""),
                top.Severity == PlaytestFault.Note
                    ? "Scene.Temporal calms fine edges, and mipmaps calm fine patterns. Larger pictures show less of it."
                    : "Compare the marked area in consecutive frames with mantis sequence --stride 1. Look for surfaces in the same place, reflections or noise that change every frame, and lights that switch on every tick.",
                new()
                {
                    ["share"] = PlaytestFault.Round(top.Found.Share, 4), ["area"] = PlaytestFault.List([top.Found.X, top.Found.Y, top.Found.Width, top.Found.Height]),
                    ["picture"] = $"{width}x{height}", ["surface"] = top.Surface, ["blended"] = top.Blended,
                    ["ticks"] = PlaytestFault.List(flicker.Where(f => f.Severity == top.Severity).Select(f => f.Tick))
                }));
        }

        // A black frame between two that show something.
        void Flash(List<PlaytestPicture> frames, int tick)
        {
            for (int i = 1; i + 1 < frames.Count; i++)
                if (frames[i].Black && !frames[i - 1].Black && !frames[i + 1].Black && !faults.Exists(f => f.Code == "blackFlash"))
                    faults.Add(new("blackFlash", PlaytestFault.Fault, tick - (frames.Count - 1 - i), "One frame is black between two that are not.",
                        "Capture this tick and the ones around it. Look for a camera, exposure or fade that is wrong for a single tick."));
        }

        void Still()
        {
            Moment[] black = [.. shown.Where(m => m.Picture.Black)], plain = [.. shown.Where(m => !m.Picture.Black && m.Picture.Plain)];
            if (black.Length > 0)
            {
                // Many games start or end in the dark.
                bool edges = black.All(b => b == shown[0] || b == shown[^1]) && black.Length < shown.Count;
                faults.Add(new("blackPicture", edges ? PlaytestFault.Note : black.Length * 2 >= shown.Count ? PlaytestFault.Fault : PlaytestFault.Warning, black[0].Tick,
                    $"{black.Length} of {shown.Count} pictures are black.", "Check the camera, the lights, the exposure and any fade at these ticks.",
                    new() { ["ticks"] = PlaytestFault.List(black.Select(b => b.Tick)) }));
            }
            if (plain.Length > 0)
                faults.Add(new("emptyPicture", plain.Length * 2 >= shown.Count ? PlaytestFault.Fault : PlaytestFault.Warning, plain[0].Tick,
                    $"{plain.Length} of {shown.Count} pictures show one color and nothing else.", "Check what the camera looks at, and whether it is inside something.",
                    new() { ["ticks"] = PlaytestFault.List(plain.Select(b => b.Tick)) }));
            int frozen = 0, changing = 0;
            Moment? since = null;
            for (int i = 1; i < shown.Count; i++)
            {
                if (shown[i].Picture.Black || shown[i].Tick - shown[i - 1].Tick < 30 || shown[i].State == shown[i - 1].State) continue;
                changing++;
                if (shown[i].Picture.Changed(shown[i - 1].Picture) < .0002)
                {
                    frozen++;
                    since ??= shown[i - 1];
                }
            }
            // A counter that the picture does not show can change alone for a while.
            if (frozen > 1 && frozen * 2 >= changing)
                faults.Add(new("frozenPicture", frozen == changing ? PlaytestFault.Fault : PlaytestFault.Warning, since!.Tick,
                    $"The picture stands still between {frozen} pairs of neighboring pictures although the state of the game changes.",
                    "Check that Draw reads the current state, and that nothing keeps an old scene or camera.", new() { ["pairs"] = frozen }));
        }

        void Speed()
        {
            if (times.Count < 4) return;
            double[] all = [.. times.Select(t => t.Ms).Order()];
            double median = all[all.Length / 2];
            // One slow frame can be the machine's. The median of a moment is the game's.
            var groups = times.GroupBy(t => moments.First(m => m >= t.Tick)).Where(g => g.Count() >= 3).ToArray();
            if (groups.Length == 0) return;
            var heavy = groups.Select(g => (Tick: g.Key, Ms: g.Select(t => t.Ms).Order().ElementAt(g.Count() / 2))).MaxBy(g => g.Ms);
            if (!software && heavy.Ms > 1000.0 / 60)
                faults.Add(new("slowFrames", median > 1000.0 / 60 ? PlaytestFault.Fault : PlaytestFault.Warning, heavy.Tick,
                    FormattableString.Invariant($"Pictures take up to {heavy.Ms:0.0} ms at {width}x{height} on {host.Driver}. 60 pictures per second allow 16.7 ms."),
                    "Run mantis benchmark at this tick for the time of each pass. See docs/render-profiling.md.",
                    new() { ["medianMs"] = PlaytestFault.Round(median, 1), ["worstMs"] = PlaytestFault.Round(heavy.Ms, 1), ["renderer"] = host.Driver }));
            else if (software && heavy.Ms > 2.5 * median)
                faults.Add(new("slowFrames", PlaytestFault.Note, heavy.Tick,
                    FormattableString.Invariant($"This moment takes {heavy.Ms / median:0.0} times as long to draw as the usual one. Measured on a software renderer, so the time on a graphics card is unknown."),
                    "Play this moment on a real graphics card, or compare its passes with mantis benchmark.",
                    new() { ["medianMs"] = PlaytestFault.Round(median, 1), ["worstMs"] = PlaytestFault.Round(heavy.Ms, 1), ["renderer"] = "software renderer" }));
        }
    }

    // What a window or a page does before the first picture. Captures skip it, so an error here reaches players only.
    private static double Load(GameSession session, NativeHost host, List<PlaytestFault> faults, out bool prepared)
    {
        var clock = Stopwatch.StartNew();
        prepared = false;
        try
        {
            session.Game.Output = new(host.Width, host.Height);
            foreach (float done in session.Game.Loading()) { }
            foreach (var look in session.Opening(true, (float)host.Width / host.Height)) host.Prepare(look);
            while (host.BuildPrepared(wait: true) > 0) { }
            prepared = true;
        }
        catch (Exception e)
        {
            var cause = e.GetBaseException();
            faults.Add(new("loadingCrash", PlaytestFault.Fault, 0, $"The game fails while it loads, with {cause.GetType().Name}: {cause.Message}",
                "Players see only this error. Captures skip this step, so test it with mantis play. Check Loading, Looks and the first scene.",
                new() { ["stack"] = PlaytestFault.List((cause.StackTrace ?? "").Split('\n').Take(12).Select(l => l.Trim())) }));
        }
        return clock.Elapsed.TotalMilliseconds;
    }

    // One picture per moment with its number, time and tick below it. Frames mark where something flickers.
    private static void Sheet(string path, List<Moment> shown)
    {
        int columns = shown.Count < 5 ? 2 : shown.Count < 10 ? 3 : 4, rows = (shown.Count + columns - 1) / columns;
        var (first, scale) = (shown[0].Picture, Math.Max(1, shown[0].Picture.Width / CellWidth));
        int cellWidth = first.Width / scale, cellHeight = first.Height / scale;
        int width = columns * (cellWidth + Gap) - Gap, height = rows * (cellHeight + Strip);
        var pixels = new byte[width * height * 4];
        for (int i = 0; i < pixels.Length; i += 4) (pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]) = (24, 26, 30, 255);
        void Set(int x, int y, byte r, byte g, byte b)
        {
            if (x < 0 || y < 0 || x >= width || y >= height) return;
            int at = (y * width + x) * 4;
            (pixels[at], pixels[at + 1], pixels[at + 2]) = (r, g, b);
        }
        for (int n = 0; n < shown.Count; n++)
        {
            int left = n % columns * (cellWidth + Gap), top = n / columns * (cellHeight + Strip);
            var picture = shown[n].Picture;
            for (int y = 0; y < cellHeight; y++)
                for (int x = 0; x < cellWidth; x++)
                {
                    int r = 0, g = 0, b = 0;
                    for (int v = 0; v < scale; v++)
                        for (int u = 0; u < scale; u++)
                        {
                            int at = ((y * scale + v) * picture.Width + x * scale + u) * 4;
                            (r, g, b) = (r + picture.Rgba[at], g + picture.Rgba[at + 1], b + picture.Rgba[at + 2]);
                        }
                    int area = scale * scale;
                    Set(left + x, top + y, (byte)(r / area), (byte)(g / area), (byte)(b / area));
                }
            foreach (var mark in shown[n].Marks)
            {
                int x0 = left + mark.X / scale, y0 = top + mark.Y / scale, x1 = left + (mark.X + mark.Width) / scale - 1, y1 = top + (mark.Y + mark.Height) / scale - 1;
                for (int x = x0; x <= x1; x++) { Set(x, y0, 255, 60, 60); Set(x, y1, 255, 60, 60); }
                for (int y = y0; y <= y1; y++) { Set(x0, y, 255, 60, 60); Set(x1, y, 255, 60, 60); }
            }
            string label = $"{n + 1}  {PlaytestFault.Time(shown[n].Tick)}  TICK {shown[n].Tick}";
            PixelFont.Runs(label, (x, y, tall) =>
            {
                for (int i = 0; i < tall; i++) Set(left + 4 + x, top + cellHeight + 5 + y + i, 235, 225, 190);
            });
        }
        Png.Save(path, width, height, pixels, small: true);
    }
}
