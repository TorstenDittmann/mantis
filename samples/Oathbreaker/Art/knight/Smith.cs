using System.Diagnostics;
using System.Globalization;
using System.Text;
using static System.Math;
using static Shaping;

/// <summary>Curves that every plate shares.</summary>
static class Shaping
{
    public static double Bell(double x, double w) => Exp(-x * x / (w * w));
    public static double Smooth(double a, double b, double x) { double t = Clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
    /// <summary>The section of a turned-over edge: a round bead, then a shallow sunk border. d is the distance from the edge in metres.</summary>
    public static double Rolled(double d) => .0026 * Bell(d - .0030, .0026) - .0010 * Bell(d - .0095, .0032);
    /// <summary>Hollow flutes that meet in crisp ridges, one for each unit of x.</summary>
    public static double Flute(double x) => Pow(1 - Abs(Sin(PI * x)), 1.6) - .30;
    /// <summary>A point given as the game sees it: Y up, facing +Z.</summary>
    public static P V(double x, double y, double z) => new(x, -z, y);
}

readonly record struct P(double X, double Y, double Z);

/// <summary>A smooth curve through its points, without overshoot.</summary>
sealed class Curve
{
    readonly double[] _x, _y, _m;
    public Curve(params (double X, double Y)[] points)
    {
        _x = [.. points.Select(p => p.X)]; _y = [.. points.Select(p => p.Y)];
        int n = _x.Length; var d = new double[n - 1]; _m = new double[n];
        for (int i = 0; i < n - 1; i++) d[i] = (_y[i + 1] - _y[i]) / (_x[i + 1] - _x[i]);
        _m[0] = d[0]; _m[^1] = d[^1];
        for (int i = 1; i < n - 1; i++) _m[i] = d[i - 1] * d[i] <= 0 ? 0 : 2 * d[i - 1] * d[i] / (d[i - 1] + d[i]);
    }
    public double At(double x)
    {
        if (x <= _x[0]) return _y[0] + _m[0] * (x - _x[0]);
        if (x >= _x[^1]) return _y[^1] + _m[^1] * (x - _x[^1]);
        int i = Array.FindLastIndex(_x, a => a <= x); if (i == _x.Length - 1) i--;
        double h = _x[i + 1] - _x[i], t = (x - _x[i]) / h, t2 = t * t, t3 = t2 * t;
        return (2 * t3 - 3 * t2 + 1) * _y[i] + (t3 - 2 * t2 + t) * h * _m[i] + (-2 * t3 + 3 * t2) * _y[i + 1] + (t3 - t2) * h * _m[i + 1];
    }
}

static class Rows
{
    public static double[] Even(int n) => [.. Enumerable.Range(0, n + 1).Select(i => (double)i / n)];
    // Extra rows on either side of a fold keep it sharp.
    public static double[] Folded(double[] rows, double[] folds) =>
        [.. rows.Where(r => folds.All(f => r < f - .02 || r > f + .03)).Concat(folds.SelectMany(f => (double[])[f - .013, f - .005, f, f + .005, f + .010, f + .016, f + .023])).Order()];
    // Closer rows at both edges, where the metal turns over.
    public static double Edge(double t) => t + .13 * Sin(-Tau * t) / Tau * 6.2;
    public static double[] Edged(int n) => [.. Enumerable.Range(0, n + 1).Select(i => Edge((double)i / n))];
}

sealed class Smith
{
    readonly List<string> _lines = [];
    readonly List<Task> _running = [];
    /// <summary>The bones that carry each part, the second one by the given share. A name on the left side is mirrored to the right.</summary>
    public Dictionary<string, (string First, string Second, double Share)> Bones { get; } = [];
    public void Bind(string part, string first, string? second = null, double share = 0) => Bones[part] = (first, second ?? first, share);
    /// <summary>Strips that carry lettering. The baker measures every vertex along and across them.</summary>
    public Dictionary<string, Func<double, double, P>> Bands { get; } = [];
    /// <summary>Places where a cut needs smaller triangles, so that the masks fade evenly around it.</summary>
    public List<(P At, double Radius)> Fine { get; } = [];
    public void Band(string name, int columns, int rows, Func<double, double, P> shape, double thickness)
    {
        Bands[name] = shape;
        Plate(name, columns, Rows.Even(rows), shape, thickness);
    }
    public static string N(double x)
    {
        string s = Round(x, 5).ToString("0.#####", CultureInfo.InvariantCulture);
        return s == "-0" ? "0" : s;
    }
    public void Add(string name, string expression, double smooth = 40) => _lines.Add($"{name} = {expression} | smooth({N(smooth)}) | pivot(\"origin\")");
    public void Plate(string name, int columns, double[] rows, Func<double, double, P> shape, double thickness, string operations = "", bool closed = false)
    {
        var text = new StringBuilder("sheet([");
        for (int j = 0; j < rows.Length; j++)
        {
            text.Append(j == 0 ? "[" : ",\n[");
            for (int i = 0; i < columns; i++)
            {
                var p = shape((double)i / (columns - 1), rows[j]);
                text.Append(i == 0 ? "(" : ",(").Append(N(p.X)).Append(',').Append(N(p.Y)).Append(',').Append(N(p.Z)).Append(')');
            }
            text.Append(']');
        }
        Add(name, text.Append("],t=").Append(N(thickness)).Append(closed ? ",closed=true)" : ")").Append(operations).ToString());
    }
    public void Save(string folder, string name, string? render)
    {
        string path = Path.Combine(folder, name + ".sculta");
        File.WriteAllText(path, string.Join("\n", _lines) + "\n");
        _lines.Clear();
        string tool = Path.Combine(folder, "../../../tools/sculta/node_modules/sculta-3d/bin/sculta.mjs");
        _running.Add(Task.Run(() =>
        {
            var start = new ProcessStartInfo("bun", [tool, "eval", path, "--scene", "--strict", "--json", "--out", Path.Combine(folder, name + ".glb")]) { RedirectStandardOutput = true, RedirectStandardError = true };
            using var process = Process.Start(start)!;
            var error = process.StandardError.ReadToEndAsync();
            string output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode != 0) throw new InvalidOperationException($"Sculta failed on {name}: {output[..Min(1500, output.Length)]} {error.Result}");
            Console.WriteLine($"{name}: {new FileInfo(path).Length / 1024} KB source, {new FileInfo(Path.Combine(folder, name + ".glb")).Length / 1024} KB model");
        }));
        if (render == null) return;
        Directory.CreateDirectory(render);
        foreach (string view in (string[])["front", "right", "iso"])
            Process.Start(new ProcessStartInfo("bun", [tool, "render", "--scene", "--size", "900", "--view", view, "--out", Path.Combine(render, $"{name}-{view}.png"), path]) { RedirectStandardOutput = true, RedirectStandardError = true })!.WaitForExit();
    }    public void Wait() { Task.WaitAll([.. _running]); _running.Clear(); }
}
