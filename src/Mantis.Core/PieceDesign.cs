using System.Diagnostics.CodeAnalysis;
using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// One tile of a set. Each side has a socket, which is any name, and two pieces fit when the sockets on their common side
/// are the same. A side that is not the same from left to right lists its parts as you look out of the piece, such as
/// "inside|wall|outside". It fits a side that reads "outside|wall|inside".
/// </summary>
public sealed record LevelPiece(string Name, string North, string East, string South, string West)
{
    /// <summary>The sockets above and below, for designs with more than one layer. They do not turn with the piece.</summary>
    public string Up { get; init; } = "";
    public string Down { get; init; } = "";
    /// <summary>How likely this piece is next to the others that fit.</summary>
    public float Weight { get; init; } = 1;
    /// <summary>How many quarter turns to use: 1 for none, 2 for a piece that looks the same after half a turn, or 4.</summary>
    public int Turns { get; init; } = 1;
    public int Min { get; init; }
    public int Max { get; init; } = int.MaxValue;
    /// <summary>
    /// Boxes and ramps for <see cref="PieceLayout.Shell"/>, before any turn. The origin is the middle of the cell at its bottom.
    /// </summary>
    public IReadOnlyList<PhysicsBox> Solids { get; init; } = [];
    public IReadOnlyList<WalkRamp> Ramps { get; init; } = [];

    /// <summary>The socket on a side of the turned piece.</summary>
    public string Socket(LevelSide side, int turn = 0) => side switch
    {
        LevelSide.Up => Up,
        LevelSide.Down => Down,
        _ => (((int)side - turn) & 3) switch { 0 => North, 1 => East, 2 => South, _ => West }
    };
}

/// <summary>A piece in a cell. <paramref name="Turn"/> counts quarter turns clockwise as seen from above, so 1 moves its north side to the east.</summary>
public readonly record struct PlacedPiece(LevelPiece Piece, int Turn, int X, int Y, int Z)
{
    public string Socket(LevelSide side) => Piece.Socket(side, Turn);
    /// <summary>Move a point from the piece before the turn to the piece after it. Both are relative to the middle of the cell.</summary>
    public Vector3 Rotate(Vector3 p) => (Turn & 3) switch { 0 => p, 1 => new(-p.Z, p.Y, p.X), 2 => new(-p.X, p.Y, -p.Z), _ => new(p.Z, p.Y, -p.X) };
    /// <summary>The turn as an angle around the Y axis in radians, for a matrix or quaternion.</summary>
    public float Yaw => -MathF.PI / 2 * (Turn & 3);
}

/// <summary>
/// Rules for a grid of tiles that fit their neighbors, on one or more layers. <see cref="Generate"/> turns them and a seed
/// into a <see cref="PieceLayout"/>. It takes back pieces that lead nowhere, so tricky sets work too.
/// </summary>
/// <param name="width">Cells along X.</param>
/// <param name="depth">Cells along Z.</param>
/// <param name="height">Layers along Y.</param>
public sealed class PieceDesign(int width, int depth, IReadOnlyList<LevelPiece> pieces, int height = 1)
{
    private const int Stream = 0x4C30_0000;

    public int Width { get; } = width is >= 1 and <= 256 ? width : throw new ArgumentOutOfRangeException(nameof(width), "Expected 1 to 256 cells.");
    public int Depth { get; } = depth is >= 1 and <= 256 ? depth : throw new ArgumentOutOfRangeException(nameof(depth), "Expected 1 to 256 cells.");
    public int Height { get; } = height is >= 1 and <= 64 ? height : throw new ArgumentOutOfRangeException(nameof(height), "Expected 1 to 64 layers.");
    public IReadOnlyList<LevelPiece> Pieces { get; } = pieces ?? throw new ArgumentNullException(nameof(pieces));

    /// <summary>The socket around the grid, which every piece at the edge must fit. Null allows any.</summary>
    public string? Edge { get; init; }
    /// <summary>The same below the first layer and above the last one.</summary>
    public string? Ground { get; init; }
    public string? Sky { get; init; }
    /// <summary>
    /// Sockets that one can walk through. All pieces that have one then form a single connected level, so every road leads to every other.
    /// </summary>
    public IReadOnlyList<string> Paths { get; init; } = [];
    /// <summary>
    /// Decides which sockets fit, instead of comparing their names. It gets the two sockets in no particular order and must
    /// answer alike for both.
    /// </summary>
    public Func<string, string, bool>? Fits { get; init; }
    /// <summary>Whether a piece may stand in a cell, for example to fix a gate or keep a lake free. Must always answer alike.</summary>
    public Func<PlacedPiece, bool>? Where { get; init; }
    /// <summary>
    /// Whether two pieces that fit may also be neighbors. The second one lies east, south or above the first, as the side says.
    /// Their cells are not known yet, so X, Y and Z are 0.
    /// </summary>
    public Func<PlacedPiece, LevelSide, PlacedPiece, bool>? Neighbors { get; init; }
    /// <summary>What the game demands of the finished layout.</summary>
    public IReadOnlyList<LevelRule<PieceLayout>> Rules { get; init; } = [];
    /// <summary>How often to start again before giving up.</summary>
    public int Attempts { get; init; } = 20;
    /// <summary>How many pieces an attempt may take back.</summary>
    public int StepsBack { get; init; } = 1000;

    private PieceTable? _table;

    /// <summary>The same design and seed always give the same layout.</summary>
    /// <exception cref="LevelException">No attempt followed the rules. The report says why.</exception>
    public PieceLayout Generate(int seed) => TryGenerate(seed, out var layout, out var report) ? layout : throw new LevelException(report);

    public bool TryGenerate(int seed, [NotNullWhen(true)] out PieceLayout? layout, out LevelReport report)
    {
        // Two threads may both build it. The tables are equal.
        var table = _table ??= new PieceTable(this);
        return LevelLog.Try(seed, Stream, Attempts, Rules, (random, log) => new PieceSolver(this, table, random, log).Solve(), out layout, out report);
    }

    internal bool Match(string a, string b)
    {
        if (Fits is not null)
        {
            bool fits = Fits(a, b);
            if (Fits(b, a) != fits) throw new ArgumentException($"Fits must give the same answer for '{a}' with '{b}' and '{b}' with '{a}'.");
            return fits;
        }
        if (!a.Contains('|')) return a == b;
        var parts = a.Split('|');
        Array.Reverse(parts);
        return string.Join('|', parts) == b;
    }

    /// <summary>Sides above and below read the same from both pieces.</summary>
    internal bool MatchLayers(string a, string b) => Fits is null ? a == b : Match(a, b);
}

/// <summary>A grid full of pieces that fit. Made by <see cref="PieceDesign.Generate"/>.</summary>
public sealed class PieceLayout
{
    private readonly PlacedPiece[] _pieces;

    internal PieceLayout(PieceDesign design, PlacedPiece[] pieces) => (Design, _pieces) = (design, pieces);

    public PieceDesign Design { get; }
    /// <summary>All pieces, row by row and then layer by layer.</summary>
    public IReadOnlyList<PlacedPiece> Pieces => _pieces;
    public PlacedPiece this[int x, int z, int y = 0] =>
        (uint)x < (uint)Design.Width && (uint)z < (uint)Design.Depth && (uint)y < (uint)Design.Height
            ? _pieces[(y * Design.Depth + z) * Design.Width + x] : throw new ArgumentOutOfRangeException(nameof(x), "No such cell.");

    private bool Walkable(string socket) => Design.Paths.Contains(socket);
    private static readonly LevelSide[] Sides = Enum.GetValues<LevelSide>();

    /// <summary>
    /// The cells as a graph, numbered like <see cref="Pieces"/> and joined where one can walk through the sockets in
    /// <see cref="PieceDesign.Paths"/> on both sides. Add keys and locked links to check a game's own rules.
    /// </summary>
    public LevelGraph Graph()
    {
        var graph = new LevelGraph();
        foreach (var p in _pieces) graph.AddPlace(Name(p));
        int layer = Design.Width * Design.Depth;
        for (int i = 0; i < _pieces.Length; i++)
        {
            var p = _pieces[i];
            if (p.X + 1 < Design.Width) Join(i, i + 1, LevelSide.East, LevelSide.West);
            if (p.Z + 1 < Design.Depth) Join(i, i + Design.Width, LevelSide.South, LevelSide.North);
            if (p.Y + 1 < Design.Height) Join(i, i + layer, LevelSide.Up, LevelSide.Down);
        }
        return graph;

        void Join(int a, int b, LevelSide side, LevelSide back)
        {
            if (Walkable(_pieces[a].Socket(side)) && Walkable(_pieces[b].Socket(back))) graph.Link(a, b);
        }
    }

    /// <summary>The pieces that have a side in <see cref="PieceDesign.Paths"/>. Each of them can be reached from every other.</summary>
    public IEnumerable<PlacedPiece> OnPath => _pieces.Where(p => Sides.Any(s => Walkable(p.Socket(s))));

    private static string Name(PlacedPiece p) => $"{p.Piece.Name} at {p.X}, {p.Z}" + (p.Y > 0 ? $" on layer {p.Y}" : "");

    /// <summary>The middle of a cell at its bottom.</summary>
    public static Vector3 Center(PlacedPiece p, Vector3 cell, Vector3 origin = default) =>
        origin + new Vector3((p.X + .5f) * cell.X, p.Y * cell.Y, (p.Z + .5f) * cell.Z);

    /// <summary>
    /// The boxes and ramps of all pieces, turned and moved to their cells. The goals are the middles of the pieces on the path,
    /// so keep a place to stand there.
    /// </summary>
    /// <param name="cell">The size of a cell. X and Z must be equal if pieces turn.</param>
    public LevelShell Shell(Vector3 cell, Vector3 origin = default)
    {
        if (!(cell.X > 0 && cell.Y > 0 && cell.Z > 0) || !Physics3D.Finite(cell) || !Physics3D.Finite(origin)) throw new ArgumentOutOfRangeException(nameof(cell));
        var solids = new List<PhysicsBox>();
        var ramps = new List<WalkRamp>();
        foreach (var p in _pieces)
        {
            if ((p.Turn & 1) != 0 && cell.X != cell.Z) throw new ArgumentException("Cells must be square when pieces turn.", nameof(cell));
            var at = Center(p, cell, origin);
            foreach (var box in p.Piece.Solids)
                solids.Add(new(at + p.Rotate(box.Center), (p.Turn & 1) == 0 ? box.HalfSize : new(box.HalfSize.Z, box.HalfSize.Y, box.HalfSize.X)));
            foreach (var ramp in p.Piece.Ramps)
            {
                Vector3 a = p.Rotate(new(ramp.Min.X, 0, ramp.Min.Y)), b = p.Rotate(new(ramp.Max.X, 0, ramp.Max.Y)), g = p.Rotate(new(ramp.Gradient.X, 0, ramp.Gradient.Y));
                var min = new Vector2(Math.Min(a.X, b.X), Math.Min(a.Z, b.Z));
                var max = new Vector2(Math.Max(a.X, b.X), Math.Max(a.Z, b.Z));
                // The base height belongs to the corner with the smallest X and Z, which was another one before the turn.
                float height = ramp.BaseHeight + (min.X - a.X) * g.X + (min.Y - a.Z) * g.Z;
                ramps.Add(new(min + new Vector2(at.X, at.Z), max + new Vector2(at.X, at.Z), at.Y + height, new(g.X, g.Z)));
            }
        }
        return new([], [.. solids], [.. ramps], [], [.. OnPath.Select(p => new LevelGoal(Name(p), Center(p, cell, origin)))]);
    }

    /// <summary>A map for logs and tests, layer by layer: the first letter of each piece and its turn.</summary>
    public override string ToString()
    {
        var text = new System.Text.StringBuilder();
        for (int i = 0; i < _pieces.Length; i++)
        {
            var p = _pieces[i];
            if (p is { X: 0, Z: 0 } && Design.Height > 1) text.Append($"Layer {p.Y}\n");
            text.Append(p.Piece.Name is { Length: > 0 } name ? name[0] : '?').Append(p.Piece.Turns > 1 ? (char)('0' + p.Turn) : ' ').Append(p.X + 1 < Design.Width ? ' ' : '\n');
        }
        return text.ToString();
    }
}
