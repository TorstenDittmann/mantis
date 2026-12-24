namespace Mantis.Game;

/// <summary>One drawn frame of a playtest, as RGBA with the top row first, and the measures that compare frames.</summary>
internal sealed class PlaytestPicture
{
    /// <summary>The size of a cell in which flicker is counted, in pixels.</summary>
    private const int Cell = 16;
    /// <summary>How far brightness has to jump, out of 255, before an eye notices it in motion.</summary>
    private const int Jump = 20;

    public int Width { get; }
    public int Height { get; }
    public byte[] Rgba { get; }
    private readonly byte[] _light;

    public PlaytestPicture(int width, int height, byte[] rgba)
    {
        if (rgba.Length != width * height * 4) throw new ArgumentException("Expected four bytes per pixel.", nameof(rgba));
        (Width, Height, Rgba) = (width, height, rgba);
        _light = new byte[width * height];
        for (int i = 0; i < _light.Length; i++) _light[i] = (byte)((54 * rgba[4 * i] + 183 * rgba[4 * i + 1] + 19 * rgba[4 * i + 2]) >> 8);
        long sum = 0;
        int bright = 0;
        foreach (byte light in _light)
        {
            sum += light;
            if (light > 12) bright++;
        }
        Mean = (double)sum / _light.Length;
        Lit = (double)bright / _light.Length;
    }

    /// <summary>Average brightness from 0 to 255.</summary>
    public double Mean { get; }
    /// <summary>The share of pixels that are not almost black.</summary>
    public double Lit { get; }

    public bool Black => Mean < 3 && Lit < .002;

    /// <summary>One color from edge to edge.</summary>
    public bool Plain => _light.Max() - _light.Min() <= 3;

    /// <summary>The share of pixels whose brightness differs by more than a few steps.</summary>
    public double Changed(PlaytestPicture other)
    {
        if (other.Width != Width || other.Height != Height) return 1;
        int count = 0;
        for (int i = 0; i < _light.Length; i++)
            if (Math.Abs(_light[i] - other._light[i]) > 4) count++;
        return (double)count / _light.Length;
    }

    /// <summary>Where pixels jump back and forth. Share is of the whole picture. Solid is
    /// the part of it in patches at least three pixels wide and tall. The box surrounds the worst area in pixels.</summary>
    public readonly record struct Shimmer(double Share, double Solid, int X, int Y, int Width, int Height, double Density);

    /// <summary>
    /// Find pixels that jump one way and back again at least <paramref name="returns"/> times in consecutive frames. What
    /// moves past a pixel changes it once or twice. Only something unstable keeps changing its mind.
    /// </summary>
    public static Shimmer Flicker(IReadOnlyList<PlaytestPicture> frames, int returns)
    {
        if (frames.Count < returns + 2) return default;
        int width = frames[0].Width, height = frames[0].Height, columns = (width + Cell - 1) / Cell, rows = (height + Cell - 1) / Cell;
        var cells = new int[columns * rows];
        int total = 0;
        var hit = new bool[width * height];
        for (int i = 0; i < width * height; i++)
        {
            int turns = 0, before = 0;
            for (int f = 1; f < frames.Count; f++)
            {
                int step = frames[f]._light[i] - frames[f - 1]._light[i];
                if (Math.Abs(step) < Jump) { before = 0; continue; }
                if (before != 0 && step > 0 != before > 0) turns++;
                before = step;
            }
            if (turns < returns) continue;
            total++;
            hit[i] = true;
            cells[i / width / Cell * columns + i % width / Cell]++;
        }
        if (total == 0) return default;
        int solid = 0;
        for (int y = 1; y < height - 1; y++)
            for (int x = 1; x < width - 1; x++)
            {
                int i = y * width + x;
                if (hit[i] && hit[i - 1] && hit[i + 1] && hit[i - width] && hit[i + width]
                    && hit[i - width - 1] && hit[i - width + 1] && hit[i + width - 1] && hit[i + width + 1]) solid++;
            }

        // Grow the worst cell into its neighbors that flicker at least a quarter as much.
        int peak = Array.IndexOf(cells, cells.Max()), least = Math.Max(1, cells[peak] / 4), inside = 0;
        int left = columns, top = rows, right = 0, bottom = 0;
        var open = new Stack<int>([peak]);
        var seen = new HashSet<int> { peak };
        while (open.TryPop(out int cell))
        {
            int x = cell % columns, y = cell / columns;
            inside += cells[cell];
            (left, top, right, bottom) = (Math.Min(left, x), Math.Min(top, y), Math.Max(right, x), Math.Max(bottom, y));
            foreach (var (dx, dy) in ((int, int)[])[(1, 0), (-1, 0), (0, 1), (0, -1)])
                if (x + dx >= 0 && x + dx < columns && y + dy >= 0 && y + dy < rows
                    && cells[cell + dy * columns + dx] >= least && seen.Add(cell + dy * columns + dx)) open.Push(cell + dy * columns + dx);
        }
        int boxX = left * Cell, boxY = top * Cell, boxWidth = Math.Min(width, (right + 1) * Cell) - boxX, boxHeight = Math.Min(height, (bottom + 1) * Cell) - boxY;
        return new((double)total / (width * height), (double)solid / (width * height), boxX, boxY, boxWidth, boxHeight, (double)inside / (seen.Count * Cell * Cell));
    }
}
