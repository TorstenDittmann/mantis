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
    public static double Rolled(double d) => .0024 * Bell(d - .0034, .0031) - .0009 * Bell(d - .0110, .0036);
    /// <summary>The same border where several edges meet in a corner: it follows the nearest edge and turns the corner in a soft mitre.</summary>
    public static double Rolled(params ReadOnlySpan<(double Distance, double Weight)> edges)
    {
        double near = double.MaxValue, sum = 0, weight = 0, blend = 0;
        foreach (var (d, w) in edges) if (w > 0) near = Min(near, d);
        if (near == double.MaxValue) return 0;
        foreach (var (d, w) in edges) { if (w <= 0) continue; double share = Exp(-(d - near) / .0022); sum += share; weight += share * w; }
        blend = near - .0022 * Log(sum) + .0022 * Log(sum) / sum; return weight / sum * Rolled(Max(0, blend));
    }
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
    /// <summary>Metres by which everything that follows is raised.</summary>
    public double Lift { get; set; }
    /// <summary>Where Sculta is, for a forge that works in another folder.</summary>
    public string? Tool { get; init; }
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
        double lift = Lift; Bands[name] = (u, v) => shape(u, v) is var p ? p with { Z = p.Z + lift } : default;
        Plate(name, columns, Rows.Even(rows), shape, thickness);
    }
    /// <summary>Leave out parts that another smith drew.</summary>
    public void Drop(params string[] names) { foreach (string name in names) { string start = name.Replace('.', '_'); _lines.RemoveAll(l => l.StartsWith(start)); } }
    /// <summary>
    /// A feather of steel: a blade with a shaft, vanes that hang to both sides and ragged edges, laid on a surface that takes metres along,
    /// metres across and metres above it. It is <paramref name="long"/> metres from its root to its point, which stands <paramref name="lift"/> off the surface.
    /// </summary>
    public void Quill(string name, double @long, double wide, double lift, Func<double, double, double, P> surface, double thickness = .0012, int columns = 40)
    {
        double phase = name.Sum(c => c) % 7 / 7.0;
        P Shape(double u, double v)
        {
            double w = 2 * v - 1, notch = (u * 4.6 + phase + (w > 0 ? .4 : 0)) % 1, half = Max(.0014, wide / 2 * (.58 + .42 * Smooth(0, .28, u)) * Pow(Max(0, 1 - Pow(u, 2.6)), .80) * (1 - .13 * Pow(notch, 3) * Smooth(.22, .5, u) * Smooth(1, .9, u)));
            // The point is too narrow for a shaft.
            double shaft = .0034 * Pow(Max(0, 1 - Abs(w) / .17), 1.25) * (1 - .55 * u) * Smooth(.0030, .0095, half), hang = .16 * half * w * w; return surface(@long * u, half * w, .0008 + lift * Pow(u, 1.7) + shaft - hang);
        }
        double rise = Lift; Bands[name] = (u, v) => Shape(u, v) is var p ? p with { Z = p.Z + rise } : default;
        Plate(name, columns, [0, .22, .41, .5, .59, .78, 1], Shape, thickness);
    }
    /// <summary>A feather that stands free: it grows from a point along a direction and turns its face toward <paramref name="face"/>.</summary>
    public void Quill(string name, double @long, double wide, double lift, System.Numerics.Vector3 at, System.Numerics.Vector3 along, System.Numerics.Vector3 face, double sweep = 0, double thickness = .0012)
    {
        var d = System.Numerics.Vector3.Normalize(along); var n = System.Numerics.Vector3.Normalize(face - d * System.Numerics.Vector3.Dot(face, d)); var side = System.Numerics.Vector3.Cross(n, d);
        Quill(name, @long, wide, lift, (l, m, push) => { double t = l / @long; var p = at + d * (float)l + side * (float)(m + sweep * t * t) + n * (float)push; return V(p.X, p.Y, p.Z); }, thickness);
    }
    /// <summary>A wire along a path, for borders. <paramref name="axis"/> is a point that the path runs around at its own height.</summary>
    public void Wire(string name, int count, double radius, (double X, double Z) axis, Func<double, P> path, bool closed = false)
    {
        Plate(name, 10, Rows.Even(count), (u, v) =>
        {
            double t = closed ? v : Clamp(v, 0, 1), e = .5 / count, a = u * 9 / 10 * 2 * PI; var p = path(t); var from = path(closed ? (t - e + 1) % 1 : Max(0, t - e)); var to = path(closed ? (t + e) % 1 : Min(1, t + e));
            var way = System.Numerics.Vector3.Normalize(new((float)(to.X - from.X), (float)(to.Y - from.Y), (float)(to.Z - from.Z))); var outward = new System.Numerics.Vector3((float)(p.X - axis.X), (float)(p.Y + axis.Z), 0);
            var n = System.Numerics.Vector3.Normalize(outward - way * System.Numerics.Vector3.Dot(outward, way)); var b = System.Numerics.Vector3.Cross(way, n); double r = radius;
            return new(p.X + r * (n.X * Cos(a) + b.X * Sin(a)), p.Y + r * (n.Y * Cos(a) + b.Y * Sin(a)), p.Z + r * (n.Z * Cos(a) + b.Z * Sin(a)));
        }, radius * .35, closed: true);
    }
    public static string N(double x)
    {
        string s = Round(x, 5).ToString("0.#####", CultureInfo.InvariantCulture);
        return s == "-0" ? "0" : s;
    }
    public void Add(string name, string expression, double smooth = 40) => Write(name, Lift == 0 ? expression : $"{expression} | move(0,0,{N(Lift)})", smooth);
    void Write(string name, string expression, double smooth) => _lines.Add($"{name.Replace('.', '_')} = {expression} | smooth({N(smooth)}) | pivot(\"origin\")");
    public void Plate(string name, int columns, double[] rows, Func<double, double, P> shape, double thickness, string operations = "", bool closed = false)
    {
        var text = new StringBuilder("sheet([");
        for (int j = 0; j < rows.Length; j++)
        {
            text.Append(j == 0 ? "[" : ",\n[");
            for (int i = 0; i < columns; i++)
            {
                var p = shape((double)i / (columns - 1), rows[j]);
                text.Append(i == 0 ? "(" : ",(").Append(N(p.X)).Append(',').Append(N(p.Y)).Append(',').Append(N(p.Z + Lift)).Append(')');
            }
            text.Append(']');
        }
        Write(name, text.Append("],t=").Append(N(thickness)).Append(closed ? ",closed=true)" : ")").Append(operations).ToString(), 40);
    }
    /// <summary>A solid along the Z axis of the game, given as rings of X and Y around <paramref name="at"/>.</summary>
    public void Solid(string name, int columns, double[] places, Func<double, double, (double X, double Y)> ring, P at, double smooth = 34) => Write(name, "loft([" + string.Join(",\n", places.Select(z =>
        $"({N(z)},[{string.Join(",", Enumerable.Range(0, columns).Select(i => ring((double)i / columns, z)).Select(p => $"({N(p.X)},{N(p.Y)})"))}])")) + $"]) | rot(90,0,0) | move({N(at.X)},{N(at.Y)},{N(at.Z)})", smooth);
    public void Save(string folder, string name, string? render, bool compile = true)
    {
        string path = Path.Combine(folder, name + ".sculta");
        if (!compile) { _lines.Clear(); return; }
        File.WriteAllText(path, string.Join("\n", _lines) + "\n");
        _lines.Clear();
        string tool = Tool ?? Path.Combine(folder, "../../../../tools/sculta/node_modules/sculta-3d/bin/sculta.mjs");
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
    }
    public void Wait() { Task.WaitAll([.. _running]); _running.Clear(); }
}
