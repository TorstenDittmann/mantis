using System.Diagnostics;
using System.Numerics;
using static System.MathF;

/// <summary>The body as a coarse block of distances, which thousands of threads can ask quickly.</summary>
sealed class Mould
{
    readonly float[] _d; readonly Vector3 _low; readonly float _h; readonly int _x, _y, _z;
    public Mould(Func<Vector3, float> shape, Vector3 low, Vector3 high, float cell = .0075f)
    {
        _low = low; _h = cell; _x = (int)Ceiling((high.X - low.X) / cell) + 1; _y = (int)Ceiling((high.Y - low.Y) / cell) + 1; _z = (int)Ceiling((high.Z - low.Z) / cell) + 1; _d = new float[_x * _y * _z];
        Parallel.For(0, _z, z => { for (int y = 0; y < _y; y++) for (int x = 0; x < _x; x++) _d[(z * _y + y) * _x + x] = shape(_low + new Vector3(x, y, z) * _h); });
    }
    public static Mould Of(Clay clay, float cell = .0075f, float room = .12f) { var (a, b) = clay.Bounds(); return new(p => clay.At(p, null), a - new Vector3(room), b + new Vector3(room), cell); }
    public float At(Vector3 p)
    {
        var q = (p - _low) / _h; if (q.X < 0 || q.Y < 0 || q.Z < 0 || q.X >= _x - 1 || q.Y >= _y - 1 || q.Z >= _z - 1) return .2f;
        int x = (int)q.X, y = (int)q.Y, z = (int)q.Z, i = (z * _y + y) * _x + x, s = _x * _y; float u = q.X - x, v = q.Y - y, w = q.Z - z;
        float L(int k) => _d[k] + (_d[k + 1] - _d[k]) * u; float a = L(i) + (L(i + _x) - L(i)) * v, b = L(i + s) + (L(i + s + _x) - L(i + s)) * v; return a + (b - a) * w;
    }
    public Vector3 Out(Vector3 p) { float e = _h * .7f; var g = new Vector3(At(p + new Vector3(e, 0, 0)) - At(p - new Vector3(e, 0, 0)), At(p + new Vector3(0, e, 0)) - At(p - new Vector3(0, e, 0)), At(p + new Vector3(0, 0, e)) - At(p - new Vector3(0, 0, e))); return g.LengthSquared() > 1e-12f ? Vector3.Normalize(g) : Vector3.UnitY; }
}

/// <summary>
/// Hangs cloth on a body and lets it fall until it rests, so that folds are where gravity puts them. A garment starts
/// as a function of (u, v), and its pattern may be wider than that, which gathers it.
/// </summary>
sealed class Loom
{
    readonly int _columns, _rows; readonly bool _closed; readonly Vector3[] _at, _old; readonly float[] _free; readonly Vector3[] _pin;
    readonly List<(int A, int B, float Long, float Give)> _threads = [];
    public float Room { get; init; } = .004f; public float Grip { get; init; } = .35f; public Vector3 Pull { get; init; } = new(0, -9.81f, 0);
    /// <summary>Extra forces, such as a tail pulled aside.</summary>
    public Func<float, float, Vector3>? Push { get; init; }

    /// <param name="wide">Pattern width as a share of the starting shape, by (u, v). 1.4 gathers 40 percent more cloth.</param>
    /// <param name="hold">How firmly a point stays where it starts: 1 is sewn on, 0 is free.</param>
    public Loom(int columns, int rows, Func<float, float, Vector3> shape, bool closed = false, Func<float, float, float>? wide = null, Func<float, float, float>? hold = null, float bend = .02f, float tall = 1)
    {
        _columns = columns; _rows = rows; _closed = closed; int W = Across, n = W * (rows + 1); _at = new Vector3[n]; _free = new float[n];
        for (int j = 0; j <= rows; j++) for (int i = 0; i < W; i++) { float u = i / (float)columns, v = j / (float)rows; _at[j * W + i] = shape(u, v); _free[j * W + i] = 1 - (hold?.Invoke(u, v) ?? 0); }
        _pin = (Vector3[])_at.Clone(); _old = (Vector3[])_at.Clone(); var random = new Random(columns * 31 + rows); for (int i = 0; i < n; i++) if (_free[i] > .99f) _at[i] += new Vector3(random.NextSingle() - .5f, 0, random.NextSingle() - .5f) * .004f;
        void Thread(int i, int j, int a, int b, float give, bool along)
        {
            int k = i + a, l = j + b; if (l > rows) return; if (closed) k = (k + W) % W; else if (k < 0 || k >= W) return; int p = j * W + i, q = l * W + k; float w = wide?.Invoke(i / (float)columns, j / (float)rows) ?? 1;
            float rest = Vector3.Distance(_pin[p], _pin[q]); if (a != 0 && b == 0) rest *= w; else if (a == 0) rest *= tall; else { var d = _pin[q] - _pin[p]; float x = Vector3.Distance(_pin[p], _pin[j * W + k]) * w, y = Vector3.Distance(_pin[p], _pin[l * W + i]) * tall; rest = Sqrt(x * x + y * y); }
            _threads.Add((p, q, rest, give));
        }
        for (int j = 0; j <= rows; j++) for (int i = 0; i < W; i++) { Thread(i, j, 1, 0, 1, true); Thread(i, j, 0, 1, 1, true); Thread(i, j, 1, 1, .35f, false); Thread(i, j, -1, 1, .35f, false); Thread(i, j, 2, 0, bend, true); Thread(i, j, 0, 2, bend, true); Thread(i, j, 4, 0, bend * .4f, true); }
        // Threads that share no point can move at the same time, and a fixed shuffle keeps the cloth from leaning to one side.
        _threads = [.. _threads.Select((t, i) => (t, k: random.Next())).OrderBy(x => x.k).Select(x => x.t)];
    }
    int Across => _closed ? _columns : _columns + 1;

    /// <summary>Sew the front of the first row to its back, so that a tube becomes a sack.</summary>
    public Loom Sewn()
    {
        for (int i = 0; i < _columns; i++) { int k = ((_columns / 2 - i) % _columns + _columns) % _columns; if (i < k) _threads.Insert(_threads.Count * i / _columns, (i, k, .003f, 1)); } return this;
    }

    public Loom Settle(Mould body, int ticks = 260, Func<Vector3, float>? also = null)
    {
        var clock = Stopwatch.StartNew(); const int Sub = 6; const float dt = 1 / 60f / Sub; int n = _at.Length, W = Across; var threads = _threads.ToArray(); float cell = 0; for (int i = 0; i < 200; i++) cell += threads[i * 7 % threads.Length].Long / 200;
        float apart = _threads.Where(t => t.Give == 1).Average(t => t.Long) * .72f;
        for (int tick = 0; tick < ticks; tick++)
        {
            float calm = tick < ticks * .7f ? .994f : .965f;
            for (int s = 0; s < Sub; s++)
            {
                Parallel.For(0, n, i =>
                {
                    var p = _at[i]; if (_free[i] <= 0) { _old[i] = p = _pin[i]; _at[i] = p; return; }
                    var speed = (p - _old[i]) * calm; float l = speed.Length(); if (l > .012f) speed *= .012f / l; _old[i] = p; var pull = Pull; if (Push != null) pull += Push(i % W / (float)_columns, i / W / (float)_rows); _at[i] = p + speed + pull * (dt * dt); if (_free[i] < 1) _at[i] = Vector3.Lerp(_pin[i], _at[i], _free[i]);
                });
                foreach (var (a, b, rest, give) in threads)
                {
                    float wa = _free[a], wb = _free[b], w = wa + wb; if (w <= 0) continue; var d = _at[b] - _at[a]; float l = d.Length(); if (l < 1e-7f) continue; float k = (l - rest) / l * give / w; if (give < .3f && l > rest) continue; _at[a] += d * (k * wa); _at[b] -= d * (k * wb);
                }
                Parallel.For(0, n, i =>
                {
                    if (_free[i] <= 0) return; var p = _at[i]; float d = body.At(p); if (also != null) d = Min(d, also(p)); if (d >= Room) return; var o = body.Out(p); p += o * Min(Room - d, .02f);
                    var slip = p - _old[i]; slip -= o * Vector3.Dot(slip, o); p -= slip * Grip; _at[i] = p;
                });
            }
            if (tick % 2 == 0) Apart(apart);
        }
        Console.WriteLine($"    cloth {_columns}x{_rows} settled in {clock.Elapsed.TotalSeconds:0.0} s"); return this;
    }

    // Folds may touch but not pass through each other.
    void Apart(float apart)
    {
        var grid = new Dictionary<(int, int, int), List<int>>(); (int, int, int) Key(Vector3 p) => ((int)Floor(p.X / apart), (int)Floor(p.Y / apart), (int)Floor(p.Z / apart)); int W = Across;
        for (int i = 0; i < _at.Length; i++) { var k = Key(_at[i]); (grid.TryGetValue(k, out var l) ? l : grid[k] = []).Add(i); }
        for (int i = 0; i < _at.Length; i++)
        {
            var (x, y, z) = Key(_at[i]); for (int c = -1; c <= 1; c++) for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) if (grid.TryGetValue((x + a, y + b, z + c), out var l)) foreach (int j in l)
            {
                if (j <= i) continue; int du = Math.Abs(i % W - j % W), dv = Math.Abs(i / W - j / W); if (_closed) du = Math.Min(du, W - du); if (du <= 2 && dv <= 2) continue; var d = _at[j] - _at[i]; float r = d.Length(); if (r >= apart || r < 1e-7f) continue;
                float w = _free[i] + _free[j]; if (w <= 0) continue; d *= (apart - r) / r / w * .5f; _at[i] -= d * _free[i]; _at[j] += d * _free[j];
            }
        }
    }

    /// <summary>The resting cloth as a smooth function, ready to be cut into a sheet.</summary>
    public Func<float, float, Vector3> Shape
    {
        get
        {
            int W = Across; Vector3 G(int i, int j) { j = Math.Clamp(j, 0, _rows); i = _closed ? (i % W + W) % W : Math.Clamp(i, 0, W - 1); return _at[j * W + i]; }
            static Vector3 C(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) => .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
            return (u, v) => { float x = u * _columns, y = v * _rows; int i = (int)Floor(x), j = (int)Floor(y); if (!_closed && i >= _columns) i = _columns - 1; if (j >= _rows) j = _rows - 1; x -= i; y -= j; Vector3 R(int k) => C(G(i - 1, k), G(i, k), G(i + 1, k), G(i + 2, k), x); return C(R(j - 1), R(j), R(j + 1), R(j + 2), y); };
        }
    }
}
