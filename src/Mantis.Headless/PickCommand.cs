using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.Rendering;

namespace Mantis.Headless;

/// <summary>
/// Pick one pixel, or write a whole-frame pick map for review pages. Both use ScenePicker on the CPU
/// and serialize layers with the same function, so a browser lookup matches a CLI or MCP pick.
/// </summary>
internal static class PickCommand
{
    public const string Format = "mantis.pick/1";

    public static int Run(string[] args, Game.Game game, Assets assets, TextWriter output)
    {
        var frame = new FrameRequest(args, game, "pick", (1280, 720), "--x", "--y", "--map");
        string? map = frame.Take("--map");
        int x = frame.Number("--x", -1, 0, 4095);
        int y = frame.Number("--y", -1, 0, 4095);
        var files = assets.Metadata.Where(a => a.Source != null).GroupBy(a => a.Id)
            .ToDictionary(g => g.Key, g => g.First().Source!, StringComparer.Ordinal);
        var header = new JsonObject
        {
            ["scenario"] = game.Title, ["build"] = game.Build, ["runId"] = frame.RunId, ["seed"] = game.Seed,
            ["tick"] = frame.Tick, ["view"] = frame.View, ["yaw"] = frame.Yaw,
            ["width"] = frame.Width, ["height"] = frame.Height
        };

        if (map != null)
        {
            if (x >= 0 || y >= 0) throw new ArgumentException("Use --map without --x and --y.");
            if ((long)frame.Width * frame.Height > ScenePicker.MaxMapPixels)
                throw new ArgumentException($"--map supports at most {ScenePicker.MaxMapPixels} pixels, such as 1280 by 720.");
            var picks = ScenePicker.Map(frame.Scene, frame.Width, frame.Height);
            var document = new JsonObject { ["format"] = Format };
            foreach (var (key, value) in header) document[key] = value?.DeepClone();
            document["state"] = frame.Frame["state"]!.DeepClone();
            document["completed"] = frame.Frame["completed"]!.DeepClone();
            var index = new Dictionary<PickObject, int>(ReferenceEqualityComparer.Instance);
            var objects = new JsonArray();
            foreach (var o in picks.Objects)
            {
                index.Add(o, objects.Count);
                objects.Add(Object(o, files));
            }
            document["objects"] = objects;
            document["signatures"] = new JsonArray(picks.Signatures.Select(s => (JsonNode)new JsonObject
            {
                ["layers"] = new JsonArray(s.Layers.Select(l => (JsonNode)new JsonArray(index[l.Object], l.Decision)).ToArray()),
                ["truncated"] = s.Truncated
            }).ToArray());
            // Run-length pairs of signature index and pixel count, row-major from the top left.
            var runs = new JsonArray();
            int covered = 0;
            for (int i = 0; i < picks.Pixels.Length;)
            {
                int value = picks.Pixels[i], start = i;
                while (i < picks.Pixels.Length && picks.Pixels[i] == value) i++;
                runs.Add(value);
                runs.Add(i - start);
                if (value >= 0) covered += i - start;
            }
            document["pixels"] = runs;
            string full = Path.GetFullPath(map);
            string directory = Path.GetDirectoryName(full)!;
            Directory.CreateDirectory(directory);
            string staging = Path.Combine(directory, Path.GetRandomFileName());
            File.WriteAllText(staging, document.ToJsonString(JsonSerializerOptions.Web) + "\n");
            File.Move(staging, full, overwrite: true);
            header["map"] = full;
            header["objects"] = picks.Objects.Length;
            header["signatures"] = picks.Signatures.Length;
            header["coveredPixels"] = covered;
            output.WriteLine(header.ToJsonString(JsonSerializerOptions.Web));
            return 0;
        }

        if (x < 0 || y < 0) throw new ArgumentException("pick requires --x and --y, or --map FILE.");
        if (x >= frame.Width || y >= frame.Height)
            throw new ArgumentException($"--x and --y must lie inside the {frame.Width} by {frame.Height} frame.");
        var result = ScenePicker.Pick(frame.Scene, frame.Width, frame.Height, x, y);
        header["x"] = x;
        header["y"] = y;
        header["hit"] = result.Hit is { } hit ? Layer(hit, files) : null;
        header["layers"] = new JsonArray(result.Layers.Select(l => (JsonNode)Layer(l, files)).ToArray());
        header["truncated"] = result.Truncated;
        header["point"] = result.Point is { } point ? JsonSerializer.SerializeToNode(point, JsonSerializerOptions.Web) : null;
        output.WriteLine(header.ToJsonString(JsonSerializerOptions.Web));
        return 0;
    }

    /// <summary>The object fields of a layer. Review pages rebuild layers from these and a decision.</summary>
    private static JsonObject Object(PickObject o, Dictionary<string, string> files)
    {
        var node = new JsonObject
        {
            ["draw"] = o.Draw, ["instance"] = o.Instance, ["objectId"] = o.ObjectId, ["stage"] = o.Stage,
            ["source"] = o.Source is { } source ? new JsonObject
            {
                ["asset"] = source.Asset,
                ["file"] = files.TryGetValue(source.Asset, out var file) ? "Assets/" + file : null,
                ["part"] = source.Part, ["material"] = source.Material
            } : null,
            ["material"] = JsonSerializer.SerializeToNode(o.Material, JsonSerializerOptions.Web)
        };
        // Only a split screen has panes. They count from one, like players.
        if (o.Pane is { } pane) node["pane"] = pane + 1;
        return node;
    }

    private static JsonObject Layer(PickLayer layer, Dictionary<string, string> files)
    {
        var node = Object(layer.Object, files);
        node["decision"] = layer.Decision;
        return node;
    }
}
