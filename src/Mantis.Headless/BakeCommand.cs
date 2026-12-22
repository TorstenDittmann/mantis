using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.Rendering;

namespace Mantis.Headless;

/// <summary>
/// Bakes the light that <see cref="Game.Game.LightBakes"/> and the impostors that <see cref="Game.Game.ImpostorBakes"/>
/// describe into the project's Assets/Baked folder.
/// </summary>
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
        var cards = DescribeImpostors(game);
        if (bakes.Length + cards.Length == 0)
            throw new ArgumentException("This game bakes nothing. Override Game.LightBakes, as docs/baked-light.md shows, or Game.ImpostorBakes, as docs/impostors.md shows.");
        string[] ids = [.. bakes.Select(b => b.Id), .. cards.Select(c => c.Id)];
        if (id != null && !ids.Contains(id))
            throw new ArgumentException($"Unknown bake '{id}'. Expected {string.Join(", ", ids)}.");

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
        var impostors = new JsonArray();
        foreach (var card in cards.Where(c => id == null || c.Id == id))
        {
            string path = Path.Combine(project, "Assets", Impostor.PathFor(card.Id));
            var entry = Compare(card, () => File.Exists(path) ? File.OpenRead(path) : null);
            bool fresh = (string)entry["status"]! == "current";
            if (check || fresh && !force)
            {
                current &= fresh;
                impostors.Add(entry);
                continue;
            }
            var timer = System.Diagnostics.Stopwatch.StartNew();
            var impostor = Impostor.Bake(card);
            Replace(path, stream => impostor.Save(stream, card));
            impostors.Add(new JsonObject
            {
                ["id"] = card.Id, ["status"] = "baked", ["file"] = "Assets/" + Impostor.PathFor(card.Id), ["fileBytes"] = new FileInfo(path).Length,
                ["gpuBytes"] = new[] { impostor.Color, impostor.Surface, impostor.Material }.Sum(i => i.Prepared!.Fallback.Data.LongLength),
                ["views"] = card.Options.Columns * card.Options.Rows, ["milliseconds"] = Math.Round(timer.Elapsed.TotalMilliseconds)
            });
        }
        output.WriteLine(new JsonObject { ["scenario"] = game.Title, ["current"] = current, ["bakes"] = results, ["impostors"] = impostors }.ToJsonString());
        return current ? 0 : 1;
    }

    /// <summary>The state of every bake against the game's own assets, for the check command.</summary>
    public static JsonArray Status(Game.Game game, Assets assets) =>
        new([.. Describe(game).Select(bake => (JsonNode)Compare(bake, assets.BakedLight(bake.Id)))]);

    /// <summary>The state of every impostor against the files that the game was built with.</summary>
    public static JsonArray ImpostorStatus(Game.Game game) =>
        new([.. DescribeImpostors(game).Select(card => (JsonNode)Compare(card, () => Assets.Open(game.GetType().Assembly, Impostor.PathFor(card.Id))))]);

    private static ImpostorBake[] DescribeImpostors(Game.Game game)
    {
        var cards = game.ImpostorBakes().ToArray();
        if (cards.GroupBy(c => c.Id, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1) is { } repeated)
            throw new InvalidDataException($"Repeated impostor '{repeated.Key}'.");
        return cards;
    }

    private static JsonObject Compare(ImpostorBake card, Func<Stream?> open)
    {
        string? stored = null;
        try
        {
            using var stream = open();
            if (stream != null) stored = Impostor.StoredHash(stream);
        }
        // A damaged file is as good as none. The next bake replaces it.
        catch (Exception e) when (e is InvalidDataException or EndOfStreamException) { }
        return new() { ["id"] = card.Id, ["status"] = stored == null ? "missing" : stored == Impostor.InputHash(card) ? "current" : "stale" };
    }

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
