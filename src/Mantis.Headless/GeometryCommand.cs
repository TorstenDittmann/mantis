using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.Rendering;

namespace Mantis.Headless;

internal static class GeometryCommand
{
    public static int Run(string[] args, Game.Game game, TextWriter output)
    {
        var options = new Dictionary<string, string>(StringComparer.Ordinal);
        for (int i = 0; i < args.Length; i += 2)
        {
            if (!args[i].StartsWith("--", StringComparison.Ordinal) || i + 1 == args.Length ||
                args[i + 1].StartsWith("--", StringComparison.Ordinal))
                throw new ArgumentException($"Expected an option and value at '{args[i]}'.");
            if (!options.TryAdd(args[i], args[i + 1]))
                throw new ArgumentException($"Repeated option '{args[i]}'.");
        }

        string? Take(string name) => options.Remove(name, out var value) ? value : null;
        int Number(string name, int fallback, int min, int max)
        {
            if (Take(name) is not string value) return fallback;
            if (int.TryParse(value, CultureInfo.InvariantCulture, out int n) && n >= min && n <= max) return n;
            throw new ArgumentException($"{name} expects an integer from {min} to {max}.");
        }

        string view = Take("--view") ?? "3d";
        if (view is not ("2d" or "3d")) throw new ArgumentException("--view expects 2d or 3d.");
        if (game.Cinematic) view = "3d"; // The native and browser hosts force this camera too.
        int width = Number("--width", 1280, 320, 4096);
        int height = Number("--height", 720, 180, 4096);
        int tick = Number("--tick", 0, 0, TraceArchive.MaxTick);
        string? from = Take("--from");
        if (from != null && options.ContainsKey("--seed"))
            throw new ArgumentException("--from already supplies the seed.");
        int seed = Number("--seed", 0, int.MinValue, int.MaxValue);
        if (options.Count != 0)
            throw new ArgumentException($"Unsupported option '{options.First().Key}' for audit.");

        string? runId = null;
        var session = from == null ? new GameSession(game, seed) : GameSession.VerifyRecording(game, from, out runId);
        if (from != null && tick > session.LastTick)
            throw new ArgumentException($"Trace ends at tick {session.LastTick}.");
        if (session.Seek(tick) != tick)
            throw new ArgumentException($"Game ended at tick {game.Tick}, before requested tick {tick}.");

        var before = session.Snapshot();
        var scene = game.Draw(view == "3d", (float)width / height, 0);
        if (!JsonNode.DeepEquals(before, session.Snapshot()))
            throw new InvalidDataException($"Draw changed the simulation at tick {tick}.");
        var audit = GeometryAudit.Inspect(scene, width, height);
        output.WriteLine(JsonSerializer.Serialize(new
        {
            scenario = game.Title, build = game.Build, runId, seed = game.Seed, tick, view, width, height, audit
        }, JsonSerializerOptions.Web));
        return audit.Errors != 0 || audit.Incomplete ? 1 : 0;
    }
}
