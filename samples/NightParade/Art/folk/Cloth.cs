using System.Numerics;
using static Forms;
using static System.MathF;

/// <summary>
/// Cloth as points that keep their distances: along the threads firmly, across them softly, and over two threads a little, so that it folds round.
/// It falls, lies on a body that moves, and lies on itself.
/// </summary>
sealed class Cloth
{
    public Vector3[] At = [], Was = []; public float[] Free = []; // 0 holds a point, 1 lets it go.
    /// <summary>Where a point lies on the flat cloth, in metres.</summary>
    public Vector2[] Flat = []; public int[] Panel = [];
    public List<(int A, int B, float Long, float Soft)> Ties = []; public List<int> Index = [];
    (int A, int B, float Long, float Soft)[][] _groups = []; Vector3[] _normal = []; float[] _gap = []; HashSet<(int, int)> _near = [];
    public float Thick = .006f;

    /// <summary>Sort the ties into groups in which no point is used twice, so that many can be drawn tight at once.</summary>
    public void Ready()
    {
        var used = new List<HashSet<int>>(); var groups = new List<List<(int, int, float, float)>>(); foreach (var t in Ties) { int g = 0; while (g < used.Count && (used[g].Contains(t.A) || used[g].Contains(t.B))) g++; if (g == used.Count) { used.Add([]); groups.Add([]); } used[g].Add(t.A); used[g].Add(t.B); groups[g].Add(t); }
        _groups = [.. groups.Select(g => g.ToArray())]; Was = [.. At]; _normal = new Vector3[At.Length]; _gap = [.. Enumerable.Repeat(1f, At.Length)]; _near = [.. Ties.SelectMany(t => new[] { (t.A, t.B), (t.B, t.A) })];
    }

    /// <summary>One small step of time. Rule changes a point after everything else has pulled at it.</summary>
    public void Step(float dt, float drag, Action<int>? rule)
    {
        float keep = Pow(1 - drag, dt * 60); var fall = new Vector3(0, -9.8f, 0) * dt * dt;
        Many(At.Length, i => { if (Free[i] == 0) { Was[i] = At[i]; return; } var v = (At[i] - Was[i]) * keep; float l = v.Length(); if (l > .004f) v *= .004f / l; Was[i] = At[i]; At[i] += v + fall; });
        foreach (var g in _groups) Many(g.Length, k =>
        {
            var (a, b, rest, soft) = g[k]; var way = At[b] - At[a]; float l = way.Length(); if (l < 1e-7f) return; float wa = Free[a], wb = Free[b], w = wa + wb; if (w == 0) return;
            // Cloth hardly stretches, and gives way at once when it is pushed together.
            float off = (l - rest) / l; float much = off / (w + soft / (dt * dt) * 1e-6f); At[a] += way * (much * wa); At[b] -= way * (much * wb);
        });
        if (rule != null) Many(At.Length, i => rule(i));
    }
    static void Many(int n, Action<int> work) { if (n < 600) { for (int i = 0; i < n; i++) work(i); } else Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create(0, n, Math.Max(300, n / 12)), r => { for (int i = r.Item1; i < r.Item2; i++) work(i); }); }

    /// <summary>Ask the body how far away it is. In between, the answer is taken as a plane.</summary>
    public void Feel(Func<Vector3, float> body)
    {
        Many(At.Length, i => { var p = At[i]; float d = body(p); if (d > .05f) { _gap[i] = 1; return; } const float E = .0015f; var n = new Vector3(body(p + new Vector3(E, 0, 0)), body(p + new Vector3(0, E, 0)), body(p + new Vector3(0, 0, E))) - new Vector3(d); _normal[i] = Vector3.Normalize(n + new Vector3(0, 1e-9f, 0)); _gap[i] = d - Vector3.Dot(p, _normal[i]); });
    }
    /// <summary>Keep a point out of the body by some room, and let it rub.</summary>
    public void Out(int i, float room, float rub)
    {
        if (_gap[i] == 1 && _normal[i] == default || Free[i] == 0) return; float d = Vector3.Dot(At[i], _normal[i]) + _gap[i] - room; if (d >= 0 || _gap[i] == 1) return;
        At[i] -= _normal[i] * d; var slide = At[i] - Was[i]; slide -= _normal[i] * Vector3.Dot(slide, _normal[i]); At[i] -= slide * rub;
    }
    /// <summary>How far a point is from the body, as last felt.</summary>
    public float Gap(int i) => _gap[i] == 1 ? 1 : Vector3.Dot(At[i], _normal[i]) + _gap[i];
    public Vector3 Off(int i) => _normal[i];

    /// <summary>Two layers do not go through each other: every point keeps a small ball of room from all that are not its neighbours.</summary>
    public void Apart(float room, Func<int, int>? layer = null)
    {
        float cell = room; int n = At.Length; var cells = new Dictionary<(int, int, int), List<int>>(n); (int, int, int) Key(Vector3 p) => ((int)Floor(p.X / cell), (int)Floor(p.Y / cell), (int)Floor(p.Z / cell));
        for (int i = 0; i < n; i++) { var k = Key(At[i]); if (!cells.TryGetValue(k, out var l)) cells[k] = l = []; l.Add(i); }
        var push = new Vector3[n]; var count = new int[n];
        Many(n, i =>
        {
            var (x, y, z) = Key(At[i]); for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) for (int c = -1; c <= 1; c++) if (cells.TryGetValue((x + a, y + b, z + c), out var l)) foreach (int j in l)
            {
                if (j == i) continue; var way = At[i] - At[j]; float d = way.LengthSquared(); if (d >= room * room || d < 1e-12f) continue; if (Panel[i] == Panel[j] && Vector2.Distance(Flat[i], Flat[j]) < room * 2.2f || _near.Contains((i, j))) continue; d = Sqrt(d);
                var to = way / d; if (layer != null && layer(i) != layer(j) && _normal[i] != default) { // The outer layer goes outward, whichever side it is on now.
                    var up = _normal[i]; if (layer(i) < layer(j)) continue; if (Vector3.Dot(to, up) < .25f) to = up; push[i] += to * ((room - d) * .8f); count[i]++; continue; }
                push[i] += to * ((room - d) * .5f); count[i]++;
            }
        });
        Many(n, i => { if (count[i] > 0 && Free[i] > 0) { var p = push[i] / Max(1, count[i] * .5f); At[i] += p; Was[i] += p * .9f; } });
    }

    /// <summary>Where the cloth was pushed together so hard that neighbouring threads look away from each other, it is laid out softly. Round folds stay as they are.</summary>
    public void Calm(int rounds)
    {
        var near = new HashSet<int>[At.Length]; for (int i = 0; i < near.Length; i++) near[i] = []; var edges = new Dictionary<(int, int), int>();
        for (int t = 0; t < Index.Count; t += 3) for (int k = 0; k < 3; k++) { int a = Index[t + k], b = Index[t + (k + 1) % 3]; near[a].Add(b); near[b].Add(a); var e = (Math.Min(a, b), Math.Max(a, b)); edges[e] = edges.GetValueOrDefault(e) + 1; }
        var hem = new bool[At.Length]; foreach (var (e, n) in edges) if (n == 1) hem[e.Item1] = hem[e.Item2] = true; var strong = new float[At.Length];
        for (int round = 0; round < rounds; round++)
        {
            var bend = new float[At.Length];
            var n = Normals(); Many(At.Length, i => { foreach (int j in near[i]) bend[i] = Max(bend[i], 1 - Vector3.Dot(n[i], n[j])); });
            // The neighbours of a crease give way a little too.
            Many(At.Length, i => { float w = bend[i]; foreach (int j in near[i]) w = Max(w, bend[j] * .8f); strong[i] = Max(strong[i] * .9f, Smooth(.10f, .45f, w)); });
            var to = new Vector3[At.Length]; Many(At.Length, i => { to[i] = At[i]; if (hem[i] || near[i].Count == 0 || strong[i] == 0) return; var sum = Vector3.Zero; foreach (int j in near[i]) sum += At[j]; to[i] = Vector3.Lerp(At[i], sum / near[i].Count, .55f * strong[i]); }); At = to;
        }
    }

    public Vector3[] Normals()
    {
        var n = new Vector3[At.Length]; for (int t = 0; t < Index.Count; t += 3) { int a = Index[t], b = Index[t + 1], c = Index[t + 2]; var w = Vector3.Cross(At[b] - At[a], At[c] - At[a]); n[a] += w; n[b] += w; n[c] += w; } for (int i = 0; i < n.Length; i++) n[i] = Vector3.Normalize(n[i] + new Vector3(0, 1e-12f, 0)); return n;
    }
}
