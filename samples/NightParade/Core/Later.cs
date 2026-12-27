using Mantis.Game;

namespace MantisProject;

/// <summary>
/// What a player does not need before the village: everybody who lives there, and the Kappa. In a browser these files come while the first hunt is played,
/// one file after the other, so that no single picture has to unpack them all. The recipes name them under "packs", each file as a group of its own
/// with the name of the asset. Only pictures may ask here, never a tick. A game on a computer waits for a file the moment it needs it, a browser can not.
/// </summary>
internal static class Later
{
    private static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);
    // First what everybody wears, then the face of the monk on the road, the bearer who sits in the cedar during the first hunt, the washer of beans, the village, the pond, and last those who live in the winter.
    private static readonly string[] First = ["folk_looks", "folk_wear", "folk_winter", "folk_isaku", "folk_jinbei", "folk_tokuji"], Last = ["yokai", "folk_koyuki", "folk_yasu", "folk_shino", "folk_kanbei", "folk_dokai", "folk_roku", "folk_toyo", "folk_yuki", "folk_genpachi", "folk_isa", "folk_nami", "folk_haru", "folk_heita", "folk_shichi", "folk_ferryman", "folk_sen", "folk_umeno", "folk_kume", "folk_denzo", "folk_kyubei", "folk_aged", "folk_muneji", "folk_sakon", "folk_yahei", "folk_rintaro", "folk_tazu", "folk_kinu", "folk_doan", "folk_ine", "folk_matahachi", "folk_sakubei", "folk_hayato", "folk_kyuzo", "folk_jiro", "folk_mosuke", "folk_kasaji", "folk_donen", "folk_tenzo", "folk_rosen", "folk_shoan", "folk_eko", "folk_gyoku", "folk_fuki", "folk_masa", "folk_suga", "folk_priest", "folk_kurobei", "folk_setsu", "folk_yohei", "folk_kuzuha"];
    private static readonly string[] Order = [.. Files.Groups.OrderBy(g => Array.FindIndex(First, g.StartsWith) is >= 0 and var i ? i : First.Length + 1 + Array.FindIndex(Last, g.StartsWith)).ThenBy(g => g, StringComparer.Ordinal)];
    private static readonly List<string> Open = [.. Order]; private static readonly List<AssetLoad> Coming = []; private static long _rest;

    /// <summary>Once in each picture: take in what has arrived, and ask for the next. What did not arrive is asked for again after a while.</summary>
    public static void Come(ProjectGame game)
    {
        if (Open.Count == 0) return;
        // Nothing is unpacked in a fight of the first hunt. Whoever goes on from a saved game needs the people at once.
        bool free = game.Chapter == Chapter.Free; if (game.Rival != null && !free && game.Chapter is not (Chapter.Litter or Chapter.Trail)) return;
        long now = Environment.TickCount64;
        foreach (var load in Coming.Where(l => l.Task.IsCompleted).ToArray()) { Coming.Remove(load); if (load.IsCompleted) { Open.Remove(load.Group); _rest = free ? 0 : now + 600; } else _rest = now + 5000; }
        if (now < _rest) return;
        foreach (string group in Open.Where(g => Coming.All(l => l.Group != g)).Take((free ? 4 : 1) - Coming.Count).ToArray()) Coming.Add(Files.LoadGroup(group));
    }

    private static string? Group(string asset) => Order.Where(g => asset == g || asset.StartsWith(g + "_", StringComparison.Ordinal)).MaxBy(g => g.Length);
    /// <summary>Whether all assets whose names begin like this can be used now. On a computer always.</summary>
    public static bool Here(string begin) => !OperatingSystem.IsBrowser() || !Open.Any(g => g.StartsWith(begin, StringComparison.Ordinal));
    /// <summary>The files among which an asset is.</summary>
    public static Assets Of(string asset)
    {
        if (Group(asset) is not { } group) return Files; var load = Files.LoadGroup(group);
        return load.IsCompleted || OperatingSystem.IsBrowser() ? load.Assets : load.Wait();
    }
}
