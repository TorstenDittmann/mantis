using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Core;

/// <summary>
/// One straight stretch of the outline around solid tiles, in pixels from the collider's origin. The solid lies on the
/// right on the way from A to B, so the normal points out of it. A ledge only stops what falls on it.
/// </summary>
public readonly record struct TileEdge(Vector2 A, Vector2 B, Vector2 Normal, bool Ledge)
{
    /// <summary>The normals of the edges before A and after B, or zero where the outline is open.</summary>
    internal Vector2 Before { get; init; }
    internal Vector2 After { get; init; }
}

/// <summary>
/// Solid tiles as one outline. Tiles next to each other merge, so a box slides over a floor of tiles as if it was one
/// piece. Get one from <see cref="TileMap.Collider"/>, or build one from a function.
/// </summary>
public sealed class TileCollider
{
    private readonly Func<int, int, TileShape?> _at;
    private readonly TileLayer[] _layers;
    private readonly ulong[] _revisions;
    private readonly TileShape?[] _shapes;
    private TileEdge[] _edges = [];
    // The edges near each cell: those of cell i lie between _starts[i] and _starts[i + 1].
    private int[] _starts = [], _near = [];
    private int[] _seen = [];
    private int _query;
    private bool _built, _stale;

    /// <summary>Make a collider for a rectangle of cells. Call <see cref="Refresh"/> after the function's answers change.</summary>
    public TileCollider(int left, int top, int width, int height, float tileWidth, float tileHeight, Func<int, int, TileShape?> at)
        : this([], left, top, width, height, tileWidth, tileHeight, at) => ArgumentNullException.ThrowIfNull(at);

    /// <summary>
    /// Make a collider from layers with the same grid. The first shape that is not null decides about a cell. It follows
    /// later changes of the layers' tiles. For an LDtk IntGrid, test <see cref="TileLayer.Value"/> in the function.
    /// </summary>
    public TileCollider(TileLayer[] layers, Func<TileLayer, int, int, TileShape?> shape)
        : this(Same(layers), layers[0].Left, layers[0].Top, layers[0].Width, layers[0].Height, layers[0].TileWidth, layers[0].TileHeight, (x, y) =>
        {
            foreach (var layer in layers)
                if (shape(layer, x, y) is { } found) return found;
            return null;
        })
    {
        ArgumentNullException.ThrowIfNull(shape);
        Origin = layers[0].Offset;
    }

    private TileCollider(TileLayer[] layers, int left, int top, int width, int height, float tileWidth, float tileHeight, Func<int, int, TileShape?> at)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if (!(tileWidth > 0 && tileHeight > 0 && float.IsFinite(tileWidth + tileHeight))) throw new ArgumentOutOfRangeException(nameof(tileWidth));
        (Left, Top, Width, Height, TileWidth, TileHeight) = (left, top, width, height, tileWidth, tileHeight);
        _layers = layers;
        _revisions = new ulong[layers.Length];
        _at = at;
        _shapes = new TileShape?[checked(width * height)];
    }

    private static TileLayer[] Same(TileLayer[] layers)
    {
        ArgumentNullException.ThrowIfNull(layers);
        if (layers.Length == 0) throw new ArgumentException("Expected at least one layer.", nameof(layers));
        foreach (var layer in layers)
            if ((layer.Left, layer.Top, layer.Width, layer.Height, layer.TileWidth, layer.TileHeight, layer.Offset) !=
                (layers[0].Left, layers[0].Top, layers[0].Width, layers[0].Height, layers[0].TileWidth, layers[0].TileHeight, layers[0].Offset))
                throw new ArgumentException($"Layers '{layers[0].Name}' and '{layer.Name}' have different grids.", nameof(layers));
        return [.. layers];
    }

    public int Left { get; }
    public int Top { get; }
    public int Width { get; }
    public int Height { get; }
    public float TileWidth { get; }
    public float TileHeight { get; }
    /// <summary>Where cell (0, 0) starts, in pixels. Layers bring their offset.</summary>
    public Vector2 Origin { get; init; }
    /// <summary>Goes up when the solid tiles changed.</summary>
    public ulong Revision { get { Update(); return field; } private set; }

    /// <summary>What is solid in a cell, or null.</summary>
    public TileShape? this[int x, int y]
    {
        get
        {
            Update();
            return Inside(x, y) ? _shapes[(y - Top) * Width + x - Left] : null;
        }
    }

    /// <summary>The outline, from the origin. The order depends only on the tiles.</summary>
    public ReadOnlySpan<TileEdge> Edges { get { Update(); return _edges; } }

    /// <summary>Ask the function about every cell again before the next use.</summary>
    public void Refresh() => _stale = true;

    private bool Inside(int x, int y) => (uint)(x - Left) < (uint)Width && (uint)(y - Top) < (uint)Height;

    private void Update()
    {
        bool stale = _stale || !_built;
        for (int i = 0; i < _layers.Length; i++)
        {
            if (_revisions[i] == _layers[i].Revision) continue;
            _revisions[i] = _layers[i].Revision;
            stale = true;
        }
        if (!stale) return;
        _stale = false;
        bool changed = !_built;
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                var shape = _at(x + Left, y + Top);
                ref var old = ref _shapes[y * Width + x];
                if (ReferenceEquals(old, shape)) continue;
                old = shape;
                changed = true;
            }
        _built = true;
        // Tiles without a solid part often change, such as water or torches.
        if (!changed) return;
        Outline();
        Revision++;
    }

    /// <summary>List the edges near a box, given from the origin, in the order of <see cref="Edges"/>.</summary>
    internal void Near(Vector2 min, Vector2 max, List<int> found)
    {
        Update();
        found.Clear();
        if (_edges.Length == 0) return;
        var (x0, y0, x1, y1) = CellsIn(min, max);
        _query++;
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int cell = y * Width + x;
                for (int i = _starts[cell]; i < _starts[cell + 1]; i++)
                {
                    int edge = _near[i];
                    if (_seen[edge] == _query) continue;
                    _seen[edge] = _query;
                    ref readonly var e = ref _edges[edge];
                    if (MathF.Min(e.A.X, e.B.X) > max.X || MathF.Max(e.A.X, e.B.X) < min.X ||
                        MathF.Min(e.A.Y, e.B.Y) > max.Y || MathF.Max(e.A.Y, e.B.Y) < min.Y) continue;
                    found.Add(edge);
                }
            }
        found.Sort();
    }

    /// <summary>Call for each solid piece of the cells that a box touches, given from the origin.</summary>
    internal void Pieces(Vector2 min, Vector2 max, Action<int, int, TileShape, Vector2[]> visit)
    {
        Update();
        int x0 = Math.Max(Left, Cell(min.X, TileWidth)), x1 = Math.Min(Left + Width - 1, Cell(max.X, TileWidth));
        int y0 = Math.Max(Top, Cell(min.Y, TileHeight)), y1 = Math.Min(Top + Height - 1, Cell(max.Y, TileHeight));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                if (_shapes[(y - Top) * Width + x - Left] is { } shape)
                    foreach (var part in shape.Parts) visit(x, y, shape, part);
    }

    /// <summary>A point of a cell's shape in pixels from the origin. Neighbors get the same bits for a shared corner.</summary>
    internal Vector2 At(int x, int y, Vector2 inTile) => new((x + inTile.X) * TileWidth, (y + inTile.Y) * TileHeight);

    private static int Cell(float position, float size) => (int)Math.Clamp(MathF.Floor(position / size), -1e9f, 1e9f);

    // Cells of the array near a box. Outlines lie between cells, so take one more on each side and clamp to the array.
    private (int X0, int Y0, int X1, int Y1) CellsIn(Vector2 min, Vector2 max) => (
        Math.Clamp(Cell(min.X, TileWidth) - Left - 1, 0, Width - 1), Math.Clamp(Cell(min.Y, TileHeight) - Top - 1, 0, Height - 1),
        Math.Clamp(Cell(max.X, TileWidth) - Left + 1, 0, Width - 1), Math.Clamp(Cell(max.Y, TileHeight) - Top + 1, 0, Height - 1));

    private readonly record struct Line(Vector2 A, Vector2 B, bool Ledge);

    private void Outline()
    {
        var lines = new List<Line>();
        var covered = new List<(float From, float To)>();
        var open = new List<(float From, float To)>();
        for (int y = Top; y < Top + Height; y++)
            for (int x = Left; x < Left + Width; x++)
            {
                if (ShapeAt(x, y) is not { } shape) continue;
                if (shape.OneWay)
                {
                    var ledge = shape.Parts[0];
                    lines.Add(new(At(x, y, ledge[0]), At(x, y, ledge[1]), true));
                    continue;
                }
                foreach (var part in shape.Parts)
                    for (int i = 0; i < part.Length; i++)
                    {
                        Vector2 a = part[i], b = part[(i + 1) % part.Length];
                        int side = SideOf(a, b);
                        if (side < 0)
                        {
                            // Pieces of one tile share inner edges.
                            if (!HasEdge(shape.Parts, b, a)) lines.Add(new(At(x, y, a), At(x, y, b), false));
                            continue;
                        }
                        // Take away what the neighbor covers.
                        var (nx, ny) = side switch { 0 => (x, y - 1), 1 => (x + 1, y), 2 => (x, y + 1), _ => (x - 1, y) };
                        var neighbor = ShapeAt(nx, ny);
                        if (neighbor == TileShape.Solid) continue;
                        Cover(neighbor, side, covered);
                        bool across = side is 0 or 2;
                        float from = across ? a.X : a.Y, to = across ? b.X : b.Y;
                        Subtract(MathF.Min(from, to), MathF.Max(from, to), covered, open);
                        foreach (var (low, high) in open)
                        {
                            var (start, end) = from < to ? (low, high) : (high, low);
                            lines.Add(new(At(x, y, across ? new(start, a.Y) : new(a.X, start)), At(x, y, across ? new(end, a.Y) : new(a.X, end)), false));
                        }
                    }
            }
        _edges = Join(lines);
        _seen = new int[_edges.Length];
        _query = 0;
        Index();
    }

    private TileShape? ShapeAt(int x, int y) => Inside(x, y) ? _shapes[(y - Top) * Width + x - Left] : null;

    private static bool HasEdge(Vector2[][] parts, Vector2 a, Vector2 b)
    {
        foreach (var part in parts)
            for (int i = 0; i < part.Length; i++)
                if (part[i] == a && part[(i + 1) % part.Length] == b) return true;
        return false;
    }

    // The side of the tile an edge lies on: 0 top, 1 right, 2 bottom, 3 left, or -1 inside.
    private static int SideOf(Vector2 a, Vector2 b) =>
        a.Y == 0 && b.Y == 0 ? 0 : a.X == 1 && b.X == 1 ? 1 : a.Y == 1 && b.Y == 1 ? 2 : a.X == 0 && b.X == 0 ? 3 : -1;

    // The stretches of a shared border that the tile on its other side fills.
    private static void Cover(TileShape? neighbor, int side, List<(float From, float To)> covered)
    {
        covered.Clear();
        if (neighbor is null or { OneWay: true }) return;
        int facing = side ^ 2;
        foreach (var part in neighbor.Parts)
            for (int i = 0; i < part.Length; i++)
            {
                Vector2 a = part[i], b = part[(i + 1) % part.Length];
                if (SideOf(a, b) != facing) continue;
                float from = side is 0 or 2 ? a.X : a.Y, to = side is 0 or 2 ? b.X : b.Y;
                covered.Add((MathF.Min(from, to), MathF.Max(from, to)));
            }
        covered.Sort();
    }

    private static void Subtract(float from, float to, List<(float From, float To)> covered, List<(float From, float To)> open)
    {
        open.Clear();
        foreach (var (low, high) in covered)
        {
            if (low > from) open.Add((from, MathF.Min(low, to)));
            from = MathF.Max(from, high);
            if (from >= to) return;
        }
        open.Add((from, to));
    }

    // Follow the outline from line to line and merge what goes straight on.
    private static TileEdge[] Join(List<Line> lines)
    {
        // Most corners start just one line. Chain equal starts in the original line order
        // so a tie in the turn below still chooses the first one.
        var starts = new Dictionary<(Vector2, bool), int>(lines.Count);
        var same = new int[lines.Count];
        for (int i = lines.Count - 1; i >= 0; i--)
        {
            ref int first = ref CollectionsMarshal.GetValueRefOrAddDefault(starts, (lines[i].A, lines[i].Ledge), out bool known);
            same[i] = known ? first : -1;
            first = i;
        }
        var next = new int[lines.Count];
        var before = new int[lines.Count];
        Array.Fill(next, -1);
        Array.Fill(before, -1);
        for (int i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (!starts.TryGetValue((line.B, line.Ledge), out var after)) continue;
            // Where two solids touch at a corner, stay with this one: take the sharpest turn to the right.
            float best = float.NegativeInfinity;
            for (int j = after; j >= 0; j = same[j])
            {
                if (j == i) continue;
                Vector2 d = line.B - line.A, e = lines[j].B - lines[j].A;
                float length = Math2D.Length(d) * Math2D.Length(e), sin = Math2D.Cross(d, e) / length, cos = Math2D.Dot(d, e) / length;
                float turn = cos >= 0 ? sin : sin >= 0 ? 2 - sin : -2 - sin;
                if (line.Ledge && (cos <= 0 || MathF.Abs(sin) > 1e-5f) || turn <= best) continue;
                (best, next[i]) = (turn, j);
            }
            if (next[i] >= 0) before[next[i]] = i;
        }

        bool Straight(int i, int j)
        {
            if (i < 0 || j < 0) return false;
            Vector2 d = lines[i].B - lines[i].A, e = lines[j].B - lines[j].A;
            return Math2D.Dot(d, e) > 0 && MathF.Abs(Math2D.Cross(d, e)) <= 1e-5f * (Math2D.Length(d) * Math2D.Length(e));
        }

        var edges = new List<TileEdge>();
        for (int i = 0; i < lines.Count; i++)
        {
            if (Straight(before[i], i)) continue;
            int last = i;
            while (Straight(last, next[last])) last = next[last];
            Vector2 a = lines[i].A, b = lines[last].B;
            edges.Add(new(a, b, Convex2D.Normal(a, b), lines[i].Ledge)
            {
                Before = before[i] < 0 ? default : Convex2D.Normal(lines[before[i]].A, lines[before[i]].B),
                After = next[last] < 0 ? default : Convex2D.Normal(lines[next[last]].A, lines[next[last]].B)
            });
        }
        return [.. edges];
    }

    private void Index()
    {
        _starts = new int[Width * Height + 1];
        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < _edges.Length; i++)
            {
                ref readonly var e = ref _edges[i];
                Vector2 low = new(MathF.Min(e.A.X, e.B.X), MathF.Min(e.A.Y, e.B.Y)), high = new(MathF.Max(e.A.X, e.B.X), MathF.Max(e.A.Y, e.B.Y));
                int x0 = Math.Clamp(Cell(low.X, TileWidth) - Left, 0, Width - 1), x1 = Math.Clamp(Cell(high.X, TileWidth) - Left, 0, Width - 1);
                int y0 = Math.Clamp(Cell(low.Y, TileHeight) - Top, 0, Height - 1), y1 = Math.Clamp(Cell(high.Y, TileHeight) - Top, 0, Height - 1);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                        if (pass == 0) _starts[y * Width + x + 1]++;
                        else _near[_starts[y * Width + x]++] = i;
            }
            if (pass == 0)
            {
                for (int c = 0; c < Width * Height; c++) _starts[c + 1] += _starts[c];
                _near = new int[_starts[^1]];
            }
        }
        // Filling moved every start to the next one.
        for (int c = Width * Height; c > 0; c--) _starts[c] = _starts[c - 1];
        _starts[0] = 0;
    }
}
