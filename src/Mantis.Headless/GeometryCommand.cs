using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.Rendering;

namespace Mantis.Headless;

/// <summary>One drawn frame at a verified tick, shared by audit and pick.</summary>
internal sealed class FrameRequest
{
    private readonly Dictionary<string, string> _options = new(StringComparer.Ordinal);

    public string View { get; }
    public int Width { get; }
    public int Height { get; }
    public int Tick { get; }
    public float Yaw { get; }
    public string? RunId { get; }
    public Scene Scene { get; }
    public JsonObject Frame { get; }

    /// <param name="defaults">Fallback width and height.</param>
    /// <param name="extra">Options the caller reads with Take before calling Finish.</param>
    public FrameRequest(string[] args, Game.Game game, string command, (int Width, int Height) defaults, params string[] extra)
    {
        for (int i = 0; i < args.Length; i += 2)
        {
            if (!args[i].StartsWith("--", StringComparison.Ordinal) || i + 1 == args.Length ||
                args[i + 1].StartsWith("--", StringComparison.Ordinal))
                throw new ArgumentException($"Expected an option and value at '{args[i]}'.");
            if (!_options.TryAdd(args[i], args[i + 1]))
                throw new ArgumentException($"Repeated option '{args[i]}'.");
        }

        string view = Take("--view") ?? "3d";
        if (view is not ("2d" or "3d")) throw new ArgumentException("--view expects 2d or 3d.");
        if (game.Cinematic) view = "3d"; // The native and browser hosts force this camera too.
        View = view;
        Width = Number("--width", defaults.Width, 320, 4096);
        Height = Number("--height", defaults.Height, 180, 4096);
        Tick = Number("--tick", 0, 0, TraceArchive.MaxTick);
        float yaw = 0;
        if (Take("--yaw") is { } angle &&
            (!float.TryParse(angle, CultureInfo.InvariantCulture, out yaw) || !float.IsFinite(yaw)))
            throw new ArgumentException("--yaw expects a finite angle in radians.");
        Yaw = yaw;
        string? from = Take("--from");
        if (from != null && _options.ContainsKey("--seed"))
            throw new ArgumentException("--from already supplies the seed.");
        int seed = Number("--seed", 0, int.MinValue, int.MaxValue);
        foreach (string key in _options.Keys)
            if (!extra.Contains(key))
                throw new ArgumentException($"Unsupported option '{key}' for {command}.");

        string? runId = null;
        var session = from == null ? new GameSession(game, seed) : GameSession.VerifyRecording(game, from, out runId);
        RunId = runId;
        if (from != null && Tick > session.LastTick)
            throw new ArgumentException($"Trace ends at tick {session.LastTick}.");
        if (session.Seek(Tick) != Tick)
            throw new ArgumentException($"Game ended at tick {game.Tick}, before requested tick {Tick}.");

        Frame = session.Snapshot();
        game.Output = new(Width, Height);
        Scene = game.Draw(View == "3d", (float)Width / Height, Yaw);
        if (!JsonNode.DeepEquals(Frame, session.Snapshot()))
            throw new InvalidDataException($"Draw changed the simulation at tick {Tick}.");
    }

    public string? Take(string name) => _options.Remove(name, out var value) ? value : null;

    public int Number(string name, int fallback, int min, int max)
    {
        if (Take(name) is not string value) return fallback;
        if (int.TryParse(value, CultureInfo.InvariantCulture, out int n) && n >= min && n <= max) return n;
        throw new ArgumentException($"{name} expects an integer from {min} to {max}.");
    }
}

internal static class GeometryCommand
{
    public static int Run(string[] args, Game.Game game, TextWriter output)
    {
        var frame = new FrameRequest(args, game, "audit", (1280, 720));
        var audit = GeometryAudit.Inspect(frame.Scene, frame.Width, frame.Height);
        var panes = frame.Scene.Panes.Select(p =>
        {
            var (_, _, width, height) = p.Area.Pixels(frame.Width, frame.Height);
            return GeometryAudit.Inspect(p.Scene, width, height);
        }).ToArray();
        var report = JsonSerializer.SerializeToNode(new
        {
            scenario = game.Title, build = game.Build, runId = frame.RunId, seed = game.Seed, tick = frame.Tick,
            view = frame.View, yaw = frame.Yaw, width = frame.Width, height = frame.Height, audit
        }, JsonSerializerOptions.Web)!;
        // One report for each player of a split screen. The first one is of the frame's own draws.
        if (panes.Length != 0) report["panes"] = JsonSerializer.SerializeToNode(panes, JsonSerializerOptions.Web);
        output.WriteLine(report.ToJsonString(JsonSerializerOptions.Web));
        return panes.Append(audit).Any(a => a.Errors != 0 || a.Incomplete) ? 1 : 0;
    }
}
