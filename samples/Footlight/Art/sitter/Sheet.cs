using System.Diagnostics;
using System.Numerics;
using static System.MathF;

/// <summary>A picture whose texels know where on the head they lie.</summary>
sealed class Sheet
{
    public readonly int Size;
    public readonly Vector2 From, Span;
    /// <summary>The place on this head, the same place on the head that carries the landmarks, and whether anything is there.</summary>
    public readonly Vector3[] Place, Mark;
    public readonly bool[] Full;
    public static readonly ParallelOptions Cores = new() { MaxDegreeOfParallelism = 5 };

    public Sheet(int size, Vector2 from, Vector2 span, Part head, Vector3[] marks)
    {
        (Size, From, Span) = (size, from, span);
        (Place, Mark, Full) = (new Vector3[size * size], new Vector3[size * size], new bool[size * size]);
        for (int t = 0; t < head.Index.Length; t += 3)
        {
            int i = head.Index[t], j = head.Index[t + 1], k = head.Index[t + 2];
            Vector2 a = (head.Uv[i] - from) / span * size, b = (head.Uv[j] - from) / span * size, c = (head.Uv[k] - from) / span * size;
            Vector2 low = Vector2.Min(a, Vector2.Min(b, c)), high = Vector2.Max(a, Vector2.Max(b, c));
            float area = (b.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (b.Y - a.Y);
            if (Abs(area) < 1e-9f) continue;
            for (int y = Math.Max(0, (int)low.Y - 1); y < Math.Min(size, high.Y + 2); y++)
            for (int x = Math.Max(0, (int)low.X - 1); x < Math.Min(size, high.X + 2); x++)
            {
                float px = x + .5f, py = y + .5f;
                float v = ((px - a.X) * (c.Y - a.Y) - (c.X - a.X) * (py - a.Y)) / area, w = ((b.X - a.X) * (py - a.Y) - (px - a.X) * (b.Y - a.Y)) / area, u = 1 - v - w;
                const float Over = -.02f;
                if (u < Over || v < Over || w < Over) continue;
                int at = y * size + x;
                Place[at] = u * head.At[i] + v * head.At[j] + w * head.At[k];
                Mark[at] = u * marks[i] + v * marks[j] + w * marks[k];
                Full[at] = true;
            }
        }
    }

    public T[] Fill<T>(Func<int, T> make)
    {
        var result = new T[Size * Size];
        Parallel.For(0, Size, Cores, y => { for (int x = 0; x < Size; x++) if (Full[y * Size + x]) result[y * Size + x] = make(y * Size + x); });
        return result;
    }

    /// <summary>Carry values over the edge of each island, so that no seam shows.</summary>
    public Vector3[] Spill(Vector3[] image, int times)
    {
        image = [.. image];
        bool[] on = [.. Full];
        int[] near = [-1, 1, -Size, Size];
        var edge = new List<int>();
        for (int i = Size; i < on.Length - Size; i++) if (!on[i] && near.Any(d => on[i + d])) edge.Add(i);
        for (int step = 0; step < times; step++)
        {
            var filled = edge.Select(i => { var sum = Vector3.Zero; int n = 0; foreach (int d in near) if (on[i + d]) { sum += image[i + d]; n++; } return (i, sum / Math.Max(1, n)); }).ToArray();
            foreach (var (i, value) in filled) { image[i] = value; on[i] = true; }
            edge = [.. filled.SelectMany(f => near.Select(d => f.i + d)).Where(i => i >= Size && i < on.Length - Size && !on[i]).Distinct()];
        }
        return image;
    }

    /// <summary>How steeply a height climbs along u and along v.</summary>
    public Vector2[] Slopes(float[] height)
    {
        var where = Spill(Place, 2);
        var high = Spill([.. height.Select(h => new Vector3(h, 0, 0))], 2);
        return Fill(i =>
        {
            int x = i % Size, y = i / Size;
            float Along(int step)
            {
                if (x == 0 || y == 0 || x == Size - 1 || y == Size - 1) return 0;
                float d = Vector3.Distance(where[i + step], where[i - step]);
                return d is < 1e-5f or > .003f ? 0 : Math.Clamp((high[i + step].X - high[i - step].X) / d, -1.4f, 1.4f);
            }
            return new Vector2(Along(1), Along(Size));
        });
    }

    public static float Light(float x) => x <= .04045f ? x / 12.92f : Pow((x + .055f) / 1.055f, 2.4f);
    public static float Display(float x) => x <= .0031308f ? x * 12.92f : 1.055f * Pow(x, 1 / 2.4f) - .055f;

    public void Store(string path, Vector3[] image, int quality, bool color)
    {
        image = Spill(image, 10);
        var bytes = new byte[image.Length * 3];
        for (int i = 0; i < image.Length; i++)
            for (int c = 0; c < 3; c++) bytes[3 * i + c] = (byte)Math.Clamp(Round(255 * (color ? Display(Math.Clamp(image[i][c], 0, 1)) : image[i][c])), 0, 255);
        Jpeg(path, bytes, Size, Size, quality);
    }

    public static void Jpeg(string path, byte[] bytes, int width, int height, int quality)
    {
        using var ffmpeg = Process.Start(new ProcessStartInfo("ffmpeg", ["-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", $"{width}x{height}", "-i", "-",
            "-pix_fmt", "yuvj444p", "-q:v", $"{quality}", "-map_metadata", "-1", "-fflags", "+bitexact", "-flags:v", "+bitexact", path]) { RedirectStandardInput = true })!;
        ffmpeg.StandardInput.BaseStream.Write(bytes);
        ffmpeg.StandardInput.Close();
        ffmpeg.WaitForExit();
        if (ffmpeg.ExitCode != 0) throw new InvalidOperationException("ffmpeg failed");
        Console.WriteLine($"{Path.GetFileName(path)}: {width} x {height}, {new FileInfo(path).Length / 1024} KB");
    }
}
