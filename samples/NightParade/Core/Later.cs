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
    // What everybody wears comes first, then the people, and the pond last.
    private static readonly string[] Order = [.. Files.Groups.OrderBy(g => g is "folk_looks" ? 0 : g.StartsWith("folk_wear") ? 1 : g.StartsWith("folk") ? 2 : 3).ThenBy(g => g, StringComparer.Ordinal)];
    private static AssetLoad? _running; private static int _next; private static long _rest;

    /// <summary>Once in each picture: begin with the next group when the last one is there. A group that did not arrive is asked for again after a while.</summary>
    public static void Come(ProjectGame game)
    {
        // The first pictures of a new game belong to the litter alone, and nothing is unpacked in a fight. Whoever goes on from a saved game needs the people at once.
        if (_next >= Order.Length || game.Stage == Stage.Title || game.Rival != null && game.Chapter is Chapter.Clearing or Chapter.Ambush or Chapter.Den or Chapter.Judge || Environment.TickCount64 < _rest) return;
        if (_running == null) { _running = Files.LoadGroup(Order[_next]); return; }
        if (_running.IsCompleted) { _running = null; _next++; _rest = Environment.TickCount64 + (game.Chapter == Chapter.Free ? 50 : 600); }
        else if (_running.Task.IsCompleted) { _running = null; _rest = Environment.TickCount64 + 5000; }
    }

    private static string? Group(string asset) => Order.Where(g => asset == g || asset.StartsWith(g + "_", StringComparison.Ordinal)).MaxBy(g => g.Length);
    /// <summary>Whether all assets whose names begin like this can be used now. On a computer always.</summary>
    public static bool Here(string begin) => !OperatingSystem.IsBrowser() || _next >= Order.Length || !Order.Skip(_next).Any(g => g.StartsWith(begin, StringComparison.Ordinal));
    /// <summary>The files among which an asset is.</summary>
    public static Assets Of(string asset)
    {
        if (Group(asset) is not { } group) return Files; var load = Files.LoadGroup(group);
        return load.IsCompleted || OperatingSystem.IsBrowser() ? load.Assets : load.Wait();
    }
}
