using System.Numerics;

namespace Mantis.Core;

/// <summary>Which pieces fit on each side of which others. Every turn of a piece is an option of its own.</summary>
internal sealed class PieceTable
{
    public readonly (LevelPiece Piece, int Turn)[] Options;
    /// <summary>Words of 64 options in a set.</summary>
    public readonly int Words;
    /// <summary>[side][option × Words]: the options that fit there.</summary>
    public readonly ulong[][] Fits = new ulong[6][];
    /// <summary>Options that can stand at the edge on each side, those with a path on each side, and those with any path.</summary>
    public readonly ulong[][] Edge = new ulong[6][], Path = new ulong[6][];
    public readonly ulong[] AnyPath;
    /// <summary>Pieces with a Min or Max, and their options.</summary>
    public readonly List<(LevelPiece Piece, ulong[] Options)> Counted = [];
    public readonly bool Connected;

    public static int Back(int side) => side switch { 0 => 2, 1 => 3, 2 => 0, 3 => 1, 4 => 5, _ => 4 };

    public PieceTable(PieceDesign design)
    {
        static void Require(bool condition, string message)
        {
            if (!condition) throw new ArgumentException(message);
        }
        Require(design.Pieces.Count > 0, "Pieces must not be empty.");
        Require(design.Attempts >= 1 && design.StepsBack >= 0, "Attempts must be at least 1 and StepsBack not negative.");
        var options = new List<(LevelPiece Piece, int Turn)>();
        foreach (var piece in design.Pieces)
        {
            Require(piece.Turns is 1 or 2 or 4, $"The piece {piece.Name} needs 1, 2 or 4 turns.");
            Require(piece.Weight > 0 && float.IsFinite(piece.Weight), $"The piece {piece.Name} needs a finite weight above 0.");
            Require(piece.Min >= 0 && piece.Max >= piece.Min, $"The piece {piece.Name} needs a Max of at least Min.");
            for (int turn = 0; turn < piece.Turns; turn++) options.Add((piece, turn));
        }
        Options = [.. options];
        Words = (Options.Length + 63) / 64;
        AnyPath = new ulong[Words];
        Connected = design.Paths.Count > 0;
        for (int side = 0; side < 6; side++)
        {
            Fits[side] = new ulong[Options.Length * Words];
            Edge[side] = new ulong[Words];
            Path[side] = new ulong[Words];
            string? edge = side == (int)LevelSide.Up ? design.Sky : side == (int)LevelSide.Down ? design.Ground : design.Edge;
            for (int i = 0; i < Options.Length; i++)
            {
                string socket = Socket(i, side);
                if (edge is null || (side < 4 ? design.Match(socket, edge) : design.MatchLayers(socket, edge))) Set(Edge[side], i);
                if (!design.Paths.Contains(socket)) continue;
                Set(Path[side], i);
                Set(AnyPath, i);
            }
        }
        foreach (int side in (ReadOnlySpan<int>)[(int)LevelSide.East, (int)LevelSide.South, (int)LevelSide.Up])
            for (int a = 0; a < Options.Length; a++)
                for (int b = 0; b < Options.Length; b++)
                {
                    string mine = Socket(a, side), other = Socket(b, Back(side));
                    if (!(side < 4 ? design.Match(mine, other) : design.MatchLayers(mine, other))) continue;
                    if (design.Neighbors?.Invoke(new(Options[a].Piece, Options[a].Turn, 0, 0, 0), (LevelSide)side, new(Options[b].Piece, Options[b].Turn, 0, 0, 0)) == false) continue;
                    Set(Fits[side].AsSpan(a * Words, Words), b);
                    Set(Fits[Back(side)].AsSpan(b * Words, Words), a);
                }
        foreach (var piece in design.Pieces)
        {
            if (piece.Min == 0 && piece.Max == int.MaxValue) continue;
            var set = new ulong[Words];
            for (int i = 0; i < Options.Length; i++)
                if (ReferenceEquals(Options[i].Piece, piece)) Set(set, i);
            Counted.Add((piece, set));
        }
    }

    public string Socket(int option, int side) => Options[option].Piece.Socket((LevelSide)side, Options[option].Turn);
    private static void Set(Span<ulong> set, int i) => set[i / 64] |= 1UL << (i % 64);
}

/// <summary>
/// One attempt at filling a grid. Every cell starts with all options. Fixing one cell removes the options around it that no
/// longer fit, and so on. When a cell has none left, the last choice is undone and excluded.
/// </summary>
internal sealed class PieceSolver
{
    private readonly PieceDesign _design;
    private readonly PieceTable _table;
    private readonly SeededRandom _random;
    private readonly LevelLog _log;
    private readonly int _cells, _words;
    private readonly ulong[] _left;                 // The options left for every cell.
    private readonly int[] _count;
    private readonly int[] _next;                   // The neighbor on each side of every cell, or -1.
    private readonly int[] _order;                  // Cells in a random order, to break ties.
    private readonly List<(int Word, ulong Old)> _undo = [];
    private readonly Queue<int> _changed = [];
    private readonly bool[] _queued;
    private string _problem = "";
    private string _rule = "pieces";

    public PieceSolver(PieceDesign design, PieceTable table, SeededRandom random, LevelLog log)
    {
        (_design, _table, _random, _log) = (design, table, random, log);
        int layer = design.Width * design.Depth;
        _cells = layer * design.Height;
        _words = table.Words;
        _left = new ulong[_cells * _words];
        _count = new int[_cells];
        _queued = new bool[_cells];
        _next = new int[_cells * 6];
        _order = [.. Enumerable.Range(0, _cells)];
        random.Shuffle<int>(_order);
        for (int i = 0; i < _cells; i++)
        {
            var (x, y, z) = Place(i);
            _next[i * 6] = z > 0 ? i - design.Width : -1;
            _next[i * 6 + 1] = x + 1 < design.Width ? i + 1 : -1;
            _next[i * 6 + 2] = z + 1 < design.Depth ? i + design.Width : -1;
            _next[i * 6 + 3] = x > 0 ? i - 1 : -1;
            _next[i * 6 + 4] = y + 1 < design.Height ? i + layer : -1;
            _next[i * 6 + 5] = y > 0 ? i - layer : -1;
        }
    }

    private (int X, int Y, int Z) Place(int cell) =>
        (cell % _design.Width, cell / (_design.Width * _design.Depth), cell / _design.Width % _design.Depth);

    private Span<ulong> Left(int cell) => _left.AsSpan(cell * _words, _words);

    public PieceLayout? Solve()
    {
        if (!Start() || !Settle())
        {
            // Nothing was chosen yet, so another seed cannot help.
            _log.Impossible = true;
            _log.Fail(_rule, _problem + Lonely());
            return null;
        }
        var choices = new Stack<(int Cell, int Option, int Undo)>();
        int back = 0;
        Span<ulong> mask = stackalloc ulong[_words];
        while (Choose() is { } choice)
        {
            choices.Push((choice.Cell, choice.Option, _undo.Count));
            mask.Clear();
            mask[choice.Option / 64] = 1UL << (choice.Option % 64);
            bool good = Keep(choice.Cell, mask) && Settle();
            while (!good)
            {
                if (choices.Count == 0)
                {
                    // Every choice was excluded.
                    _log.Impossible = true;
                    _log.Fail(_rule, _problem + Lonely());
                    return null;
                }
                if (back++ == _design.StepsBack)
                {
                    _log.Fail(_rule, _problem + Lonely());
                    return null;
                }
                var (cell, option, undo) = choices.Pop();
                Undo(undo);
                mask.Fill(ulong.MaxValue);
                mask[option / 64] = ~(1UL << (option % 64));
                good = Keep(cell, mask) && Settle();
            }
        }
        var pieces = new PlacedPiece[_cells];
        for (int i = 0; i < _cells; i++)
        {
            var (piece, turn) = _table.Options[First(Left(i))];
            var (x, y, z) = Place(i);
            pieces[i] = new(piece, turn, x, y, z);
        }
        return new(_design, pieces);
    }

    private static int First(ReadOnlySpan<ulong> set)
    {
        for (int i = 0; i < set.Length; i++)
            if (set[i] != 0) return i * 64 + BitOperations.TrailingZeroCount(set[i]);
        return -1;
    }

    private bool Start()
    {
        for (int i = 0; i < _cells; i++)
        {
            var left = Left(i);
            var (x, y, z) = Place(i);
            for (int option = 0; option < _table.Options.Length; option++)
            {
                bool fits = true;
                for (int side = 0; side < 6 && fits; side++) fits = _next[i * 6 + side] >= 0 || Has(_table.Edge[side], option);
                var (piece, turn) = _table.Options[option];
                if (fits && _design.Where?.Invoke(new(piece, turn, x, y, z)) != false) left[option / 64] |= 1UL << (option % 64);
            }
            _count[i] = Count(left);
            if (_count[i] == 0)
            {
                _problem = $"No piece may stand at {Text(i)} because of Edge, Ground, Sky or Where.";
                return false;
            }
            Changed(i);
        }
        return true;
    }

    private static bool Has(ReadOnlySpan<ulong> set, int option) => (set[option / 64] >> (option % 64) & 1) != 0;
    private static int Count(ReadOnlySpan<ulong> set)
    {
        int count = 0;
        foreach (ulong word in set) count += BitOperations.PopCount(word);
        return count;
    }
    private static bool Overlap(ReadOnlySpan<ulong> a, ReadOnlySpan<ulong> b)
    {
        for (int i = 0; i < a.Length; i++)
            if ((a[i] & b[i]) != 0) return true;
        return false;
    }
    private static bool Within(ReadOnlySpan<ulong> a, ReadOnlySpan<ulong> b)
    {
        for (int i = 0; i < a.Length; i++)
            if ((a[i] & ~b[i]) != 0) return false;
        return true;
    }

    private void Changed(int cell)
    {
        if (_queued[cell]) return;
        _queued[cell] = true;
        _changed.Enqueue(cell);
    }

    /// <summary>Remove all other options of a cell. False when none is left.</summary>
    private bool Keep(int cell, ReadOnlySpan<ulong> allowed)
    {
        var left = Left(cell);
        bool changed = false;
        for (int i = 0; i < left.Length; i++)
        {
            ulong now = left[i] & allowed[i];
            if (now == left[i]) continue;
            _undo.Add((cell * _words + i, left[i]));
            left[i] = now;
            changed = true;
        }
        if (!changed) return true;
        _count[cell] = Count(left);
        Changed(cell);
        return _count[cell] > 0;
    }

    private void Undo(int to)
    {
        for (int i = _undo.Count - 1; i >= to; i--) _left[_undo[i].Word] = _undo[i].Old;
        for (int i = to; i < _undo.Count; i++) _count[_undo[i].Word / _words] = Count(Left(_undo[i].Word / _words));
        _undo.RemoveRange(to, _undo.Count - to);
        while (_changed.TryDequeue(out int cell)) _queued[cell] = false;
    }

    /// <summary>Follow every consequence of the last change. False when a cell has no option left.</summary>
    private bool Settle()
    {
        Span<ulong> fits = stackalloc ulong[_words];
        do
        {
            while (_changed.TryDequeue(out int cell))
            {
                _queued[cell] = false;
                for (int side = 0; side < 6; side++)
                {
                    int next = _next[cell * 6 + side];
                    if (next < 0) continue;
                    fits.Clear();
                    var left = Left(cell);
                    var table = _table.Fits[side];
                    for (int word = 0; word < left.Length; word++)
                        for (ulong bits = left[word]; bits != 0; bits &= bits - 1)
                        {
                            int option = (word * 64 + BitOperations.TrailingZeroCount(bits)) * _words;
                            for (int i = 0; i < fits.Length; i++) fits[i] |= table[option + i];
                        }
                    if (Keep(next, fits)) continue;
                    (_rule, _problem) = ("pieces", Describe(next));
                    return false;
                }
            }
            if (!Limits() || _table.Connected && !Connect()) return false;
        }
        while (_changed.Count > 0);
        return true;
    }

    /// <summary>Keep Min and Max of every piece possible.</summary>
    private bool Limits()
    {
        Span<ulong> others = stackalloc ulong[_words];
        foreach (var (piece, options) in _table.Counted)
        {
            int placed = 0, possible = 0;
            for (int i = 0; i < _cells; i++)
            {
                if (!Overlap(Left(i), options)) continue;
                possible++;
                if (Within(Left(i), options)) placed++;
            }
            if (placed > piece.Max || possible < piece.Min)
            {
                _rule = "counts";
                _problem = placed > piece.Max ? $"The other rules force {placed} of {piece.Name}, and at most {piece.Max} are allowed."
                    : $"Only {possible} cells can hold {piece.Name}, and at least {piece.Min} are needed.";
                return false;
            }
            if (possible == placed || placed < piece.Max && possible > piece.Min) continue;
            for (int i = 0; i < others.Length; i++) others[i] = ~options[i];
            for (int i = 0; i < _cells; i++)
                if (Overlap(Left(i), options) && !Within(Left(i), options)) Keep(i, placed >= piece.Max ? others : options);
        }
        return true;
    }

    private (int Cell, int Option)? Choose()
    {
        // Pieces that must be there choose first, while there is space.
        foreach (var (piece, options) in _table.Counted)
        {
            int placed = 0, open = -1, seen = 0;
            for (int i = 0; i < _cells; i++)
            {
                if (!Overlap(Left(i), options)) continue;
                if (Within(Left(i), options)) placed++;
                else if (_random.Next(++seen) == 0) open = i;
            }
            if (placed < piece.Min && open >= 0) return (open, Pick(open, options));
        }
        // Then the cell with the fewest options, because it is the most likely to run out of them.
        int best = -1;
        foreach (int cell in _order)
            if (_count[cell] > 1 && (best < 0 || _count[cell] < _count[best])) best = cell;
        return best < 0 ? null : (best, Pick(best, null));
    }

    private int Pick(int cell, ulong[]? among)
    {
        var options = new List<int>();
        var weights = new List<float>();
        for (int i = 0; i < _table.Options.Length; i++)
        {
            if (!Has(Left(cell), i) || among is not null && !Has(among, i)) continue;
            options.Add(i);
            weights.Add(_table.Options[i].Piece.Weight / _table.Options[i].Piece.Turns);
        }
        return options[_random.PickWeighted([.. weights])];
    }

    // ---- Connected paths

    private int[] _seen = [], _low = [], _parent = [], _through = [], _needs = [];

    /// <summary>
    /// Keep all paths in one piece. Cells are joined where both may still have a path on their common side. If the paths
    /// that are certain lie in two parts of that graph, the attempt has failed. A cell or a side that is the only link
    /// between them must have a path, and cells that cannot be joined to them must have none.
    /// </summary>
    private bool Connect()
    {
        if (_seen.Length == 0) (_seen, _low, _parent, _through, _needs) = (new int[_cells], new int[_cells], new int[_cells], new int[_cells], new int[_cells]);
        int root = -1, certain = 0;
        for (int i = 0; i < _cells; i++)
        {
            if (!Within(Left(i), _table.AnyPath)) continue;
            certain++;
            if (root < 0) root = i;
        }
        if (root < 0) return true;
        // Tarjan's search for bridges and joints, without recursion. _needs counts certain paths in the tree below a cell.
        Array.Clear(_seen);
        Array.Clear(_through);
        Array.Clear(_needs);
        var forced = new List<(int Cell, int Side)>();   // Side -1 means any.
        int time = 0, at = root;
        (_seen[at], _low[at], _parent[at], _needs[at]) = (++time, time, -1, 1);
        while (at >= 0)
        {
            int side = _through[at]++;
            if (side < 6)
            {
                int next = _next[at * 6 + side];
                if (next < 0 || side == _parent[at] || !Overlap(Left(at), _table.Path[side]) || !Overlap(Left(next), _table.Path[PieceTable.Back(side)])) continue;
                if (_seen[next] > 0) _low[at] = Math.Min(_low[at], _seen[next]);
                else
                {
                    (_seen[next], _low[next], _parent[next]) = (++time, time, PieceTable.Back(side));
                    _needs[next] = Within(Left(next), _table.AnyPath) ? 1 : 0;
                    at = next;
                }
                continue;
            }
            if (_parent[at] < 0) break;
            int up = _next[at * 6 + _parent[at]], down = at;
            _low[up] = Math.Min(_low[up], _low[down]);
            _needs[up] += _needs[down];
            if (_needs[down] > 0 && _low[down] >= _seen[up])
            {
                forced.Add((up, -1));
                if (_low[down] > _seen[up])
                {
                    forced.Add((up, PieceTable.Back(_parent[down])));
                    forced.Add((down, _parent[down]));
                }
            }
            at = up;
        }
        if (_needs[root] < certain)
        {
            int apart = 0;
            while (_seen[apart] > 0 || !Within(Left(apart), _table.AnyPath)) apart++;
            (_rule, _problem) = ("paths", $"The paths at {Text(root)} and {Text(apart)} cannot be joined.");
            return false;
        }
        foreach (var (cell, side) in forced)
            if (!Keep(cell, side < 0 ? _table.AnyPath : _table.Path[side])) return Apart(cell);
        Span<ulong> none = stackalloc ulong[_words];
        for (int i = 0; i < none.Length; i++) none[i] = ~_table.AnyPath[i];
        for (int i = 0; i < _cells; i++)
            if (_seen[i] == 0 && !Keep(i, none)) return Apart(i);
        return true;

        bool Apart(int cell)
        {
            (_rule, _problem) = ("paths", $"No piece at {Text(cell)} can join the paths around it.");
            return false;
        }
    }

    // ---- Reports

    private string Text(int cell)
    {
        var (x, y, z) = Place(cell);
        return _design.Height > 1 ? $"{x}, {z} on layer {y}" : $"{x}, {z}";
    }

    /// <summary>What the neighbors of a cell ask for. Without the place, so that equal problems count as one.</summary>
    private string Describe(int cell)
    {
        var sides = new List<string>();
        for (int side = 0; side < 6; side++)
        {
            var sockets = new List<string>();
            int next = _next[cell * 6 + side];
            if (next < 0) continue;
            for (int i = 0; i < _table.Options.Length; i++)
                if (Has(Left(next), i) && _table.Socket(i, PieceTable.Back(side)) is var socket && !sockets.Contains(socket)) sockets.Add(socket);
            if (sockets.Count is > 0 and <= 3) sides.Add($"{((LevelSide)side).ToString().ToLowerInvariant()} of it {string.Join(" or ", sockets.Order(StringComparer.Ordinal).Select(s => $"'{s}'"))}");
        }
        return sides.Count == 0 ? "No piece fits between its neighbors." : $"No piece fits a cell with {string.Join(", ", sides)}.";
    }

    // A socket without a partner is the most common mistake in a set.
    private string Lonely()
    {
        for (int option = 0; option < _table.Options.Length; option++)
            for (int side = 0; side < 6; side++)
            {
                if (side >= 4 && _design.Height == 1) continue;
                if (First(_table.Fits[side].AsSpan(option * _words, _words)) < 0) return $" Nothing fits the socket '{_table.Socket(option, side)}' of {_table.Options[option].Piece.Name}.";
            }
        return "";
    }
}
