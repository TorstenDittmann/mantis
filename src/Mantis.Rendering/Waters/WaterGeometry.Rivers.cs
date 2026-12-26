using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

public sealed partial class WaterGeometry
{
    // The fine grid of a river, in world units along and across.
    private const float RowLength = .8f, ColumnWidth = .6f;
    // A river without ripples is drawn in long stretches. Ripples replace the stretches they touch by the fine grid.
    private const float LongStretch = 320, ShortStretch = 128, ChunkLength = 32;
    // How far a point of the fine grid may lie from the surface that is drawn: sideways, in height, and in the slope of
    // the normal, the current and the roughness.
    private const float Sideways = .06f, Upright = .02f, Bend = .005f, Drift = .04f, Rough = .03f;

    private readonly record struct Piece(Mesh Mesh, Vector3 Min, Vector3 Max);

    /// <param name="Whole">The stretch without the rows and columns that lie between their neighbors.</param>
    /// <param name="Fine">The same stretch in the fine grid, or nothing for water without ripples.</param>
    private sealed record Stretch(Piece Whole, Piece[] Fine);

    private void Build(River river)
    {
        var path = river.Path;
        int columns = Math.Clamp((int)MathF.Ceiling(2 * (river.HalfWidth + river.Margin) / ColumnWidth), 4, 64);
        var vertices = new List<Vertex>();
        var along = new List<float>();
        for (int i = 0; i + 1 < path.Points.Count; i++)
        {
            TerrainPathPoint a = path.At(i), b = path.At(i + 1);
            float start = river.HalfWidthAt(a), end = river.HalfWidthAt(b);
            int steps = Math.Max(1, (int)MathF.Ceiling((b.Along - a.Along) / RowLength));
            for (int k = 0; k < steps + (i + 2 == path.Points.Count ? 1 : 0); k++)
            {
                float t = (float)k / steps, slope = float.Lerp(a.Slope, b.Slope, t);
                var p = Vector3.Lerp(path.Points[i], path.Points[i + 1], t);
                var direction = Vector2.Normalize(Vector2.Lerp(a.Direction, b.Direction, t));
                float half = (start == end ? start : float.Lerp(start, end, t)) + river.Margin;
                var normal = Vector3.Normalize(new(direction.X * slope, 1, direction.Y * slope));
                along.Add(float.Lerp(a.Along, b.Along, t));
                for (int column = 0; column <= columns; column++)
                {
                    var at = new Vector2(p.X, p.Z) + half * (2f * column / columns - 1) * new Vector2(-direction.Y, direction.X);
                    river.Sample(at.X, at.Y, out _, out var current, out float rough);
                    vertices.Add(new(new(at.X, p.Y - river.Freeboard, at.Y), normal, new(current, rough, 1), default));
                }
            }
        }

        var grid = new RiverGrid([.. vertices], [.. along], columns, _water.Ripples == null ? 0 : WaterRipples.Limit);
        foreach (var (first, last) in Cuts(0, along.Count - 1, _water.Ripples == null ? LongStretch : ShortStretch))
        {
            // The fine grid of a neighbor has to meet the same vertices.
            var whole = grid.Reduce(first, last, _water.Ripples != null);
            _stretches.Add(new(whole, _water.Ripples == null ? [] : [.. Cuts(first, last, ChunkLength).Select(c => grid.Full(c.First, c.Last))]));
        }

        // Rows that part a range into pieces of about one length.
        IEnumerable<(int First, int Last)> Cuts(int first, int last, float length)
        {
            float start = along[first], whole = along[last] - start;
            int count = Math.Max(1, (int)MathF.Round(whole / length));
            for (int piece = 0; piece < count && first < last; piece++)
            {
                int next = first + 1;
                while (next < last && (piece == count - 1 || along[next] < start + (piece + 1) * whole / count)) next++;
                yield return (first, next);
                first = next;
            }
        }
    }

    // Every row is a level straight line across the river, with its vertices at even distances.
    private sealed class RiverGrid(Vertex[] vertices, float[] along, int columns, float sway)
    {
        private readonly int _width = columns + 1;
        private readonly int[]?[] _kept = new int[along.Length][];
        private readonly int[] _all = [.. Enumerable.Range(0, columns + 1)];

        private ref Vertex At(int row, int column) => ref vertices[row * _width + column];

        public Piece Full(int first, int last) => Join([.. Enumerable.Range(first, last - first + 1)], _ => _all);

        public Piece Reduce(int first, int last, bool wholeEnds)
        {
            int[] Columns(int row) => wholeEnds && (row == first || row == last) ? _all : _kept[row] ??= Thin(row);
            var rows = new List<int> { first };
            // Take the rows between two others only where the surface strays from the triangles that join those.
            var open = new Stack<(int, int)>([(first, last)]);
            while (open.TryPop(out var span))
            {
                var (a, b) = span;
                int worst = Worst(a, b, Columns(a), Columns(b));
                if (worst < 0)
                {
                    rows.Add(b);
                    continue;
                }
                open.Push((worst, b));
                open.Push((a, worst));
            }
            return Join([.. rows], Columns);
        }

        private int[] Thin(int row)
        {
            var kept = new List<int> { 0 };
            var open = new Stack<(int, int)>([(0, columns)]);
            while (open.TryPop(out var span))
            {
                var (a, b) = span;
                // Half of the error is left for what lies between the rows.
                var (worst, error) = (-1, .5f);
                for (int c = a + 1; c < b; c++)
                {
                    float share = (float)(c - a) / (b - a), off = Error(At(row, c), At(row, a), At(row, b), At(row, b), share, 0);
                    if (off > error) (worst, error) = (c, off);
                }
                if (worst < 0) kept.Add(b);
                else
                {
                    open.Push((worst, b));
                    open.Push((a, worst));
                }
            }
            return [.. kept];
        }

        // The row between two others that strays farthest from the strip that joins them, or -1.
        private int Worst(int first, int last, int[] near, int[] far)
        {
            var (worst, error) = (-1, 1f);
            if (last - first < 2) return worst;
            foreach (var (a, b, c, onFar) in Strip(near, far))
            {
                // Two corners lie on one row and the third on the other.
                int left = onFar ? b : a, right = onFar ? c : b, tip = onFar ? a : c;
                int one = onFar ? last : first, other = onFar ? first : last;
                for (int row = first + 1; row < last; row++)
                {
                    float t = (along[row] - along[first]) / (along[last] - along[first]), toTip = onFar ? 1 - t : t;
                    float from = float.Lerp(left, tip, toTip), to = float.Lerp(right, tip, toTip);
                    for (int column = (int)MathF.Ceiling(from - 1e-3f); column <= to + 1e-3f; column++)
                    {
                        float share = (column - from) / MathF.Max(to - from, 1e-3f);
                        float off = Error(At(row, column), At(one, left), At(one, right), At(other, tip), Math.Clamp(share, 0, 1) * (1 - toTip), toTip);
                        if (off > error) (worst, error) = (row, off);
                    }
                }
            }
            return worst;
        }

        // Compare a vertex with a point of a triangle. More than 1 is too far.
        private static float Error(in Vertex vertex, in Vertex a, in Vertex b, in Vertex c, float v, float w)
        {
            float u = 1 - v - w;
            Vector3 position = vertex.Position - (u * a.Position + v * b.Position + w * c.Position);
            Vector3 normal = vertex.Normal - (u * a.Normal + v * b.Normal + w * c.Normal);
            Vector4 color = vertex.Color - (u * a.Color + v * b.Color + w * c.Color);
            float flat = MathF.Max(new Vector2(position.X, position.Z).Length() / Sideways, MathF.Abs(position.Y) / Upright);
            float flow = MathF.Max(new Vector2(color.X, color.Y).Length() / Drift, MathF.Abs(color.Z) / Rough);
            return MathF.Max(MathF.Max(flat, flow), normal.Length() / Bend);
        }

        // The triangles between two rows whose vertices stand in different columns. Two corners lie on the near row and
        // the last on the far one, or the first on the near row and two on the far one.
        private static IEnumerable<(int A, int B, int C, bool OnFar)> Strip(int[] near, int[] far)
        {
            int i = 0, j = 0;
            while (i < near.Length - 1 || j < far.Length - 1)
                if (j == far.Length - 1 || i < near.Length - 1 && near[i + 1] <= far[j + 1])
                {
                    yield return (near[i], near[i + 1], far[j], false);
                    i++;
                }
                else
                {
                    yield return (near[i], far[j], far[j + 1], true);
                    j++;
                }
        }

        private Piece Join(int[] rows, Func<int, int[]> columnsOf)
        {
            var (joined, indices) = (new List<Vertex>(), new List<uint>());
            var (min, max) = (new Vector3(float.PositiveInfinity), new Vector3(float.NegativeInfinity));
            uint[] before = new uint[_width], now = new uint[_width];
            for (int i = 0; i < rows.Length; i++, (before, now) = (now, before))
            {
                foreach (int column in columnsOf(rows[i]))
                {
                    var vertex = At(rows[i], column);
                    now[column] = (uint)joined.Count;
                    joined.Add(vertex);
                    (min, max) = (Vector3.Min(min, vertex.Position), Vector3.Max(max, vertex.Position));
                }
                if (i == 0) continue;
                foreach (var (a, b, c, onFar) in Strip(columnsOf(rows[i - 1]), columnsOf(rows[i])))
                    indices.AddRange(onFar ? [before[a], now[b], now[c]] : [before[a], now[c], before[b]]);
            }
            return new(new([.. joined], [.. indices]), min - new Vector3(0, sway, 0), max + new Vector3(0, sway, 0));
        }
    }
}
