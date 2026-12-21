using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.Rendering;

namespace Mantis.Headless;

/// <summary>Bakes the light that <see cref="Game.Game.LightBakes"/> describes into the project's Assets/Baked folder.</summary>
internal static class BakeCommand
{
    public static int Run(string[] args, Game.Game game, TextWriter output)
    {
        string? id = null, project = null;
        bool check = false, force = false;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < args.Length; i++)
        {
            string option = args[i];
            if (!seen.Add(option)) throw new ArgumentException($"Repeated option '{option}'.");
            string Next() => ++i < args.Length && !args[i].StartsWith("--", StringComparison.Ordinal)
                ? args[i] : throw new ArgumentException($"Missing value for {option}.");
            switch (option)
            {
                case "--id": id = Next(); break;
                case "--check": check = true; break;
                case "--force": force = true; break;
                case "--project-directory": project = Next(); break; // Supplied by the CLI.
                default: throw new ArgumentException($"Unsupported option '{option}' for bake.");
            }
        }
        if (check && force) throw new ArgumentException("Choose either --check or --force.");
        if (project == null) throw new ArgumentException("Run bake through the mantis CLI.");

        var bakes = Describe(game);
        if (bakes.Length == 0)
            throw new ArgumentException("This game has no baked light. Override Game.LightBakes, as docs/baked-light.md shows.");
        if (id != null && !bakes.Any(b => b.Id == id))
            throw new ArgumentException($"Unknown light bake '{id}'. Expected {string.Join(", ", bakes.Select(b => b.Id))}.");

        var results = new JsonArray();
        bool current = true;
        foreach (var bake in bakes.Where(b => id == null || b.Id == id))
        {
            string path = Path.Combine(project, "Assets", BakedLight.PathFor(bake.Id));
            if (!force)
            {
                var entry = Compare(bake, Stored(path));
                bool fresh = (string)entry["status"]! == "current";
                if (check || fresh)
                {
                    current &= fresh;
                    results.Add(entry);
                    continue;
                }
            }

            string cachePath = Path.Combine(project, "obj", "mantis", "light", bake.Id + ".cache");
            var cache = new LightBakeCache();
            if (!force && File.Exists(cachePath))
                using (var stream = File.OpenRead(cachePath)) cache = LightBakeCache.Load(stream);
            var (light, report) = LightBaker.Bake(bake, cache);
            // The light first: a lost cache only costs time.
            Replace(path, light.Save);
            Replace(cachePath, cache.Save);
            var result = Entry(bake.Id, "baked", light);
            result["file"] = "Assets/" + BakedLight.PathFor(bake.Id);
            result["fileBytes"] = new FileInfo(path).Length;
            result["triangles"] = report.Triangles;
            result["lightmapTexels"] = report.LightmapTexels;
            result["invalidProbes"] = report.InvalidProbes;
            result["blocks"] = report.Blocks;
            result["blocksTraced"] = report.BlocksBaked;
            result["milliseconds"] = Math.Round(report.Milliseconds);
            results.Add(result);
        }
        output.WriteLine(new JsonObject { ["scenario"] = game.Title, ["current"] = current, ["bakes"] = results }.ToJsonString());
        return current ? 0 : 1;
    }

    /// <summary>The state of every bake against the game's own assets, for the check command.</summary>
    public static JsonArray Status(Game.Game game, Assets assets) =>
        new([.. Describe(game).Select(bake => (JsonNode)Compare(bake, assets.BakedLight(bake.Id)))]);

    private static LightBake[] Describe(Game.Game game)
    {
        var bakes = game.LightBakes().ToArray();
        if (bakes.GroupBy(b => b.Id, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1) is { } repeated)
            throw new InvalidDataException($"Repeated light bake '{repeated.Key}'.");
        return bakes;
    }

    private static JsonObject Compare(LightBake bake, BakedLight? stored) => Entry(bake.Id,
        stored == null ? "missing" : stored.InputHash == LightBaker.InputHash(bake) ? "current" : "stale", stored);

    // A damaged file is as good as none. The next bake replaces it.
    private static BakedLight? Stored(string path)
    {
        if (!File.Exists(path)) return null;
        try
        {
            using var stream = File.OpenRead(path);
            return BakedLight.Load(stream);
        }
        catch (Exception e) when (e is InvalidDataException or EndOfStreamException) { return null; }
    }

    private static JsonObject Entry(string id, string status, BakedLight? light)
    {
        var entry = new JsonObject { ["id"] = id, ["status"] = status };
        if (light == null) return entry;
        entry["lightmapInstances"] = light.LightmapInstances;
        entry["probes"] = light.Probes;
        entry["gpuBytes"] = light.Bytes;
        return entry;
    }

    // A stopped bake must never leave half a file behind.
    private static void Replace(string path, Action<Stream> write)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temp = path + ".tmp";
        try
        {
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write)) write(stream);
            File.Move(temp, path, overwrite: true);
        }
        finally { File.Delete(temp); }
    }
}
