using System.Numerics;

namespace Mantis.Core;

/// <summary>The eight cells around a tile, as bits. Clockwise from the top.</summary>
[Flags]
public enum TileSides : byte
{
    None = 0, North = 1, NorthEast = 2, East = 4, SouthEast = 8, South = 16, SouthWest = 32, West = 64, NorthWest = 128,
    Edges = North | East | South | West, Corners = NorthEast | SouthEast | SouthWest | NorthWest, All = 255
}

/// <summary>
/// Automatic edges: picks the tile of a terrain from which of its neighbors belong to the same terrain. Give each tile
/// the sides on which the terrain goes on. Sets with 16 tiles for the four edges, 47 for edges and corners, or anything
/// between work: a cell without an exact tile takes the closest one.
/// </summary>
public sealed class AutoTile
{
    /// <summary>One tile of a terrain: on which sides the terrain goes on, and how often it is picked among equals.</summary>
    public readonly record struct Rule(TileSides Sides, int Tile, float Weight = 1);

    private readonly (int[] Tiles, float[] Weights, float Total)[] _picks = new (int[], float[], float)[256];

    /// <param name="rules">The tiles. The ids are those that go into the layer.</param>
    /// <param name="cares">Which sides the set draws: all, or only <see cref="TileSides.Edges"/> or <see cref="TileSides.Corners"/>.</param>
    public AutoTile(IEnumerable<Rule> rules, TileSides cares = TileSides.All)
    {
        ArgumentNullException.ThrowIfNull(rules);
        var known = rules.ToArray();
        if (known.Length == 0) throw new ArgumentException("Expected at least one tile.", nameof(rules));
        foreach (var rule in known)
            if (rule.Tile is < 0 or > Tile.MaxId || !(rule.Weight >= 0) || !float.IsFinite(rule.Weight)) throw new ArgumentOutOfRangeException(nameof(rules));
        Tiles = known.Select(r => r.Tile).ToHashSet();
        // Only 47 neighborhoods survive the corner test, and an edge set distinguishes just 16.
        // Share the immutable choices of the first neighborhood with the same visible sides.
        Span<int> first = stackalloc int[256];
        first.Fill(-1);
        var picks = new List<Rule>();
        for (int sides = 0; sides < 256; sides++)
        {
            int wanted = Seen(sides) & (int)cares, best = int.MaxValue;
            if (first[wanted] >= 0)
            {
                _picks[sides] = _picks[first[wanted]];
                continue;
            }
            first[wanted] = sides;
            picks.Clear();
            foreach (var rule in known)
            {
                int wrong = wanted ^ Seen((int)rule.Sides, cares) & (int)cares;
                // A wrong edge shows more than a wrong corner.
                int cost = 16 * BitOperations.PopCount((uint)wrong & (uint)TileSides.Edges) + BitOperations.PopCount((uint)wrong & (uint)TileSides.Corners);
                if (cost > best) continue;
                if (cost < best) picks.Clear();
                best = cost;
                picks.Add(rule);
            }
            var tiles = new int[picks.Count];
            var weights = new float[picks.Count];
            bool equal = picks.TrueForAll(r => r.Weight == 0);
            float total = 0;
            for (int i = 0; i < picks.Count; i++)
            {
                tiles[i] = picks[i].Tile;
                weights[i] = equal ? 1 : picks[i].Weight;
                total += weights[i];
            }
            _picks[sides] = (tiles, weights, total);
        }
    }

    /// <summary>Every tile the rules use.</summary>
    public IReadOnlySet<int> Tiles { get; }

    /// <summary>
    /// Rules for 16 tiles that draw the four edges. Entry n belongs to the sum of its open directions, with 1 for north, 2 for
    /// east, 4 for south and 8 for west: 0 is a lone tile and 15 the middle of an area.
    /// </summary>
    public static AutoTile FromEdges(params ReadOnlySpan<int> tiles)
    {
        if (tiles.Length != 16) throw new ArgumentException("Expected 16 tiles.", nameof(tiles));
        var rules = new Rule[16];
        for (int i = 0; i < 16; i++)
            rules[i] = new((TileSides)(i & 1 | (i & 2) << 1 | (i & 4) << 2 | (i & 8) << 3), tiles[i]);
        return new(rules, TileSides.Edges);
    }

    /// <summary>The same for 16 tiles with ids in a row.</summary>
    public static AutoTile FromEdges(int first) => FromEdges([.. Enumerable.Range(first, 16)]);

    /// <summary>
    /// Rules for the 47 tiles with edges and inner corners. The tiles come in the order of the sum of their sides as in
    /// <see cref="TileSides"/>, which is that of the usual blob templates: 0, 1, 4, 5, 7, 16, 17 and so on up to 255.
    /// </summary>
    public static AutoTile FromBlob(params ReadOnlySpan<int> tiles)
    {
        if (tiles.Length != 47) throw new ArgumentException("Expected 47 tiles.", nameof(tiles));
        var rules = new List<Rule>();
        for (int sides = 0; sides < 256; sides++)
            if (Seen(sides) == sides) rules.Add(new((TileSides)sides, tiles[rules.Count]));
        return new(rules);
    }

    /// <summary>The same for 47 tiles with ids in a row.</summary>
    public static AutoTile FromBlob(int first) => FromBlob([.. Enumerable.Range(first, 47)]);

    /// <summary>The tile for a cell. The seed and the cell choose among equal tiles.</summary>
    public int Pick(TileSides sides, int x = 0, int y = 0, uint seed = 0)
    {
        var (tiles, weights, total) = _picks[(int)sides];
        if (tiles.Length == 1) return tiles[0];
        float left = SeededNoise.At(x, y, 0x2D, seed) * total;
        for (int i = 0; i < tiles.Length; i++)
            if ((left -= weights[i]) < 0) return tiles[i];
        return tiles[^1];
    }

    /// <summary>The sides of a cell on which a terrain goes on.</summary>
    public static TileSides SidesOf(Func<int, int, bool> inside, int x, int y)
    {
        ArgumentNullException.ThrowIfNull(inside);
        var sides = TileSides.None;
        if (inside(x, y - 1)) sides |= TileSides.North;
        if (inside(x + 1, y - 1)) sides |= TileSides.NorthEast;
        if (inside(x + 1, y)) sides |= TileSides.East;
        if (inside(x + 1, y + 1)) sides |= TileSides.SouthEast;
        if (inside(x, y + 1)) sides |= TileSides.South;
        if (inside(x - 1, y + 1)) sides |= TileSides.SouthWest;
        if (inside(x - 1, y)) sides |= TileSides.West;
        if (inside(x - 1, y - 1)) sides |= TileSides.NorthWest;
        return sides;
    }

    /// <summary>
    /// Fill a layer from a test for each cell. Cells inside take the tile that fits, and cells outside lose tiles of
    /// these rules and keep others. A border that reaches past the layer looks as if it went on when the test says so.
    /// </summary>
    public void Fill(TileLayer layer, Func<int, int, bool> inside, uint seed = 0)
    {
        ArgumentNullException.ThrowIfNull(layer);
        Fill(layer, inside, layer.Left, layer.Top, layer.Width, layer.Height, seed);
    }

    /// <summary>
    /// Add or remove one cell and fix the edges around it. The terrain is every cell that holds a tile of these rules.
    /// Outside the layer counts as inside when <paramref name="solidOutside"/> is set.
    /// </summary>
    public void Set(TileLayer layer, int x, int y, bool on, bool solidOutside = true, uint seed = 0)
    {
        ArgumentNullException.ThrowIfNull(layer);
        if (!layer.Contains(x, y)) throw new ArgumentOutOfRangeException(nameof(x));
        bool Inside(int cx, int cy) => cx == x && cy == y ? on
            : layer.Contains(cx, cy) ? layer[cx, cy] is { IsEmpty: false } tile && Tiles.Contains(tile.Id) : solidOutside;
        Fill(layer, Inside, x - 1, y - 1, 3, 3, seed);
    }

    private void Fill(TileLayer layer, Func<int, int, bool> inside, int left, int top, int width, int height, uint seed)
    {
        ArgumentNullException.ThrowIfNull(inside);
        // Read the whole area first, because the test may look at the layer that this changes.
        var tiles = new List<(int X, int Y, Tile Tile)>();
        for (int y = Math.Max(top, layer.Top); y < Math.Min(top + height, layer.Top + layer.Height); y++)
            for (int x = Math.Max(left, layer.Left); x < Math.Min(left + width, layer.Left + layer.Width); x++)
                if (inside(x, y)) tiles.Add((x, y, new(Pick(SidesOf(inside, x, y), x, y, seed))));
                else if (layer[x, y] is { IsEmpty: false } old && Tiles.Contains(old.Id)) tiles.Add((x, y, Tile.Empty));
        foreach (var (x, y, tile) in tiles) layer[x, y] = tile;
    }

    // A corner shows only where the terrain goes on to both sides of it. A set of corners says nothing about its edges.
    private static int Seen(int sides, TileSides cares = TileSides.All)
    {
        if ((cares & TileSides.Edges) == 0) return sides;
        int around = sides | sides << 8;
        for (int corner = 1; corner < 8; corner += 2)
            if ((around >> corner - 1 & 1) == 0 || (around >> corner + 1 & 1) == 0) sides &= ~(1 << corner);
        return sides;
    }
}
