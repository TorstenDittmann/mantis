using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;
using static System.Math;

/// <summary>The recordings that everything is made of, by their number on Freesound, and what one does with a tape: cut, find the steps on it, close it to a loop.</summary>
static class Tapes
{
    public static string Folder = "";
    private static readonly ConcurrentDictionary<(string, bool), Lazy<double[][]>> _read = new();
    public static readonly ConcurrentDictionary<int, byte> Used = new();

    private static double[][] Read(string path, bool wide) => _read.GetOrAdd((path, wide), k => new(() =>
    {
        int channels = wide ? 2 : 1; var info = new ProcessStartInfo("ffmpeg") { RedirectStandardOutput = true, UseShellExecute = false };
        foreach (string a in new[] { "-loglevel", "error", "-i", path, "-ac", $"{channels}", "-ar", $"{Dsp.Rate}", "-af", "aresample=resampler=swr:filter_size=64", "-f", "f32le", "-" }) info.ArgumentList.Add(a);
        using var process = Process.Start(info)!; using var all = new MemoryStream(); process.StandardOutput.BaseStream.CopyTo(all); process.WaitForExit(); if (process.ExitCode != 0) throw new InvalidOperationException($"Cannot read {path}.");
        var s = MemoryMarshal.Cast<byte, float>(all.ToArray().AsSpan(0, (int)all.Length / 4 * 4)); var x = new double[channels][]; for (int c = 0; c < channels; c++) { x[c] = new double[s.Length / channels]; for (int i = 0; i < x[c].Length; i++) x[c][i] = s[i * channels + c]; }
        return x;
    })).Value;
    private static string Find(int id) { Used[id] = 0; return Directory.GetFiles(Folder, $"{id}.*").FirstOrDefault(f => !f.EndsWith(".json")) ?? throw new FileNotFoundException($"The recording {id} is missing. Its address is in sources.json."); }

    /// <summary>A stretch of a recording in mono. Without a length, up to its end.</summary>
    public static double[] Mono(int id, double from = 0, double length = 1e6) => Slice(Read(Find(id), false)[0], from, length);
    /// <summary>A file that is not one of the recordings, such as the take of an actor.</summary>
    public static double[] File(string path) => (double[])Read(path, false)[0].Clone();
    public static Stereo Wide(int id, double from = 0, double length = 1e6) { var x = Read(Find(id), true); return new(Slice(x[0], from, length), Slice(x[1], from, length)); }
    public static double[] Slice(double[] x, double from, double length) { int a = Clamp((int)(from * Dsp.Rate), 0, x.Length), n = (int)Min(length * Dsp.Rate, x.Length - a); return x.AsSpan(a, n).ToArray(); }

    /// <summary>Find what stands out of a tape, such as every step of a walk: the clearest ones, of about the same strength, in their order.</summary>
    /// <param name="gap">How close two of them may be, in seconds.</param>
    /// <param name="longest">Where to cut a tail that does not end.</param>
    public static double[][] Hits(int id, int count, double from, double to, double gap = .3, double longest = .5, double before = .012, double over = 6)
    {
        var x = Mono(id, from, to - from); const int Hop = Dsp.Rate / 200; var heard = ((double[])x.Clone()).High(110); var e = new double[x.Length / Hop];
        for (int i = 0; i < e.Length; i++) { double s = 0; for (int j = 0; j < Hop; j++) s += heard[i * Hop + j] * heard[i * Hop + j]; e[i] = Sqrt(s / Hop); }
        var smooth = new double[e.Length]; for (int i = 0; i < e.Length; i++) { double s = 0; int n = 0; for (int j = Max(0, i - 3); j <= Min(e.Length - 1, i + 3); j++, n++) s += e[j]; smooth[i] = s / n; }
        double floor = smooth.Order().ElementAt(smooth.Length / 6) + 1e-7; int near = (int)(gap * 200); var peaks = new List<int>();
        foreach (int i in Enumerable.Range(0, e.Length).OrderByDescending(i => smooth[i])) { if (smooth[i] < floor * over) break; if (peaks.All(p => Abs(p - i) > near)) peaks.Add(i); }
        if (peaks.Count == 0) throw new InvalidOperationException($"Nothing stands out in {id}."); double middle = smooth[peaks[peaks.Count / 2]]; var starts = new List<(int A, int B, double Off)>(); peaks.Sort();
        for (int k = 0; k < peaks.Count; k++)
        {
            int p = peaks[k], a = p, low = k > 0 ? (peaks[k - 1] + p) / 2 : 0, high = Min(k + 1 < peaks.Count ? peaks[k + 1] - near / 3 : e.Length - 1, p + (int)(longest * 200));
            while (a > low && smooth[a] > Max(smooth[p] * .09, floor * 1.3)) a--; int b = p; while (b < high && (smooth[b] > Max(smooth[p] * .035, floor * 1.3) || b < p + 12)) b++;
            starts.Add((a * Hop, b * Hop, Abs(Log(smooth[p] / middle))));
        }
        return [.. starts.OrderBy(s => s.Off).Take(count).OrderBy(s => s.A).Select(s => { int a = Max(0, s.A - (int)(before * Dsp.Rate)); return x.AsSpan(a, Min(x.Length, s.B) - a).ToArray().Fade(.004, .06); })];
    }

    /// <summary>Play it slower and deeper, or faster and higher.</summary>
    public static double[] Speed(this double[] x, double speed)
    {
        var y = new double[(int)(x.Length / speed)]; if (speed > 1) x = ((double[])x.Clone()).Low(.45 * Dsp.Rate / speed);
        for (int i = 0; i < y.Length; i++) { double p = i * speed; int j = (int)p; double t = p - j, a = x[Max(0, j - 1)], b = x[j], c = x[Min(x.Length - 1, j + 1)], d = x[Min(x.Length - 1, j + 2)]; y[i] = ((((.5 * (d - a) + 1.5 * (b - c)) * t + a - 2.5 * b + 2 * c - .5 * d) * t) + .5 * (c - a)) * t + b; }
        return y;
    }
    public static Stereo Speed(this Stereo x, double speed) => new(x.L.Speed(speed), x.R.Speed(speed));
    /// <summary>Layers that start together, each with its gain. The result is as long as the longest.</summary>
    public static double[] Stack(params (double[] X, double Gain, double At)[] layers) { var y = Dsp.New(layers.Max(l => l.At + (double)l.X.Length / Dsp.Rate)); foreach (var l in layers) y.Mix(l.X, l.At, l.Gain); return y; }
    /// <summary>Bring the loudest tenth of a second to a level, so that layers can be weighed against each other.</summary>
    public static double[] Even(this double[] x, double db = 0, double window = .08) { double l = x.Loudest(window); return l > 0 ? x.Scale(Dsp.Db(db) / l) : x; }
    /// <summary>Begin where it strikes, not where the tape was cut.</summary>
    public static double[] Strike(this double[] x, double part = .3) { double top = x.Peak() * part; int i = 0; while (i < x.Length && Abs(x[i]) < top) i++; return x[Max(0, i - Dsp.Rate / 250)..].Fade(.002, 0); }
    /// <summary>Parts that each have a gain and a beginning. None of them is cut off at its end.</summary>
    public static double[] Rows(double seconds, params (double[] X, double Gain, double At)[] parts) { var y = Dsp.New(seconds); foreach (var p in parts) y.Mix(((double[])p.X.Clone()).Fade(0, Min(.12, .3 * p.X.Length / Dsp.Rate)), p.At, p.Gain); return y; }
    /// <summary>Hold back what is louder than the rest, with a slow hand.</summary>
    public static Stereo Calm(this Stereo x, double db, double ratio, double attack = .02, double release = .5)
    {
        double level = 0, up = Exp(-1 / (attack * Dsp.Rate)), down = Exp(-1 / (release * Dsp.Rate)), at = Dsp.Db(db);
        for (int i = 0; i < x.L.Length; i++) { double p = Max(Abs(x.L[i]), Abs(x.R[i])); level = p > level ? p + up * (level - p) : p + down * (level - p); double g = level > at ? Pow(level / at, 1 / ratio - 1) : 1; x.L[i] *= g; x.R[i] *= g; }
        return x;
    }
}
