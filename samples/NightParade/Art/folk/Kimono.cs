using System.Diagnostics;
using System.Numerics;
using static Forms;
using static System.MathF;

/// <summary>
/// A kimono, cut from straight panels as it is sewn, put on a body with open arms, wrapped with the left side over the right, tied, and then worn while she kneels down.
/// The folds are what the cloth did.
/// </summary>
static class Kimono
{
    public const float Half = .285f; const float Arm = .20f, Side = .27f, Reach = .30f, Neck = .085f, Shoulder = 1.245f;
    /// <summary>How one is cut and worn: its length from the shoulder, how deep the sleeves hang, and where the belt runs over the flat cloth.</summary>
    public readonly record struct Wear(string Name, float Long = 1.150f, float Drop = .43f, float ObiHigh = .215f, float ObiLow = .345f, float Kneel = 1, bool Man = false);
    public static Wear Is = new("oyuki");
    static float Long => Is.Long; static float Drop => Is.Drop; public static float ObiHigh => Is.ObiHigh; public static float ObiLow => Is.ObiLow;
    const int Back = 0, Right = 1, Left = 2, SleeveBack = 3, SleeveFront = 4, Collar = 5;
    // How far the front edge has come to the middle, and over it, at each height.
    static readonly Func<float, float> Edge = Curve((0, Neck), (.05f, .083f), (.20f, .042f), (.33f, -.026f), (.52f, -.105f), (.70f, -.118f), (1.2f, -.118f));

    sealed class Cut
    {
        public readonly Cloth Cloth = new(); public readonly List<Vector3> At = []; public readonly List<Vector2> Flat = []; public readonly List<int> Panel = []; readonly Dictionary<(int, int, int, int), int> _seams = []; public int[] Rim = [];
        public int Put(int panel, Vector2 flat, Vector3 at) { At.Add(at); Flat.Add(flat); Panel.Add(panel); return At.Count - 1; }
    }

    /// <summary>Cut and sew it, with threads this far apart.</summary>
    static Cut Sew(float cell)
    {
        var cut = new Cut(); int K = (int)Round(Half / cell); float h = Half / K; int N = (int)Round(Long / h), out_ = (int)Round(Reach / h), arm = (int)Round(Arm / h), side = (int)Round(Side / h), drop = (int)Round(Drop / h), neck = (int)Round(Neck / h);
        var c = cut.Cloth; Vector3 Place(float x, float v, float z) { float a = Abs(x); return new(x, Shoulder - v - .245f * Max(0, a - .13f), -.030f * Smooth(.30f, .05f, a) * Smooth(.25f, 0, v) + z * Sqrt(Min(1, v / .10f))); }
        void Quad(int a, int b, int d, int e, bool front) { if (front) c.Index.AddRange([a, d, b, b, d, e]); else c.Index.AddRange([a, b, d, b, e, d]); }
        // The back, from her right to her left. Its first row lies on the shoulders.
        var back = new int[2 * K + 1, N + 1]; for (int j = 0; j <= N; j++) for (int i = 0; i <= 2 * K; i++) { float x = (i - K) * h, v = j * h; var at = Place(x, v, -.150f); if (j < 4 && Abs(x) < Neck) at.Z -= .066f * Sqrt(1 - x * x / (Neck * Neck)) * (1 - j / 4f); back[i, j] = cut.Put(Back, new(x, v), at); }
        for (int j = 0; j < N; j++) for (int i = 0; i < 2 * K; i++) Quad(back[i, j], back[i + 1, j], back[i, j + 1], back[i + 1, j + 1], false);
        var rims = new List<int>[2];
        foreach (int s in (int[])[-1, 1])
        {
            int own = s > 0 ? Left : Right; var front = new int[2 * K + 2, N + 1]; for (int j = 0; j <= N; j++) for (int i = 0; i < 2 * K + 2; i++) front[i, j] = -1; var first = new int[N + 1]; var rim = new List<int>(); rims[s > 0 ? 1 : 0] = rim;
            for (int j = 0; j <= N; j++)
            {
                float v = j * h, edge = Edge(v); int k0 = Math.Max(0, (int)Floor(edge / h + K + .35f)); if (j == 0) k0 = K + neck; first[j] = k0;
                for (int k = k0; k <= 2 * K; k++)
                {
                    float x = (k - K) * h; if (k == k0 && j > 0) x = edge; if (j == 0 && true || k == 2 * K && j >= side) { front[k, j] = back[s > 0 ? k : 2 * K - k, j]; if (k == k0) rim.Add(front[k, j]); continue; }
                    front[k, j] = cut.Put(own, new(x * s, v), Place(x * s, v, s > 0 ? .185f : .150f)); if (k == k0) rim.Add(front[k, j]);
                }
            }
            for (int j = 0; j < N; j++)
            {
                int a = Math.Max(first[j], first[j + 1]); for (int k = a; k < 2 * K; k++) Quad(front[k, j], front[k + 1, j], front[k, j + 1], front[k + 1, j + 1], s > 0);
                for (int k = first[j + 1]; k < first[j]; k++) Tri(front[first[j], j], front[k, j + 1], front[k + 1, j + 1], s > 0); for (int k = first[j]; k < first[j + 1]; k++) Tri(front[k, j], front[first[j + 1], j + 1], front[k + 1, j], s > 0);
            }
            void Tri(int a, int b, int d, bool flip) { if (flip) c.Index.AddRange([a, b, d]); else c.Index.AddRange([a, d, b]); }
            // The sleeve hangs from the shoulder. Its opening for the hand is as high as the one for the arm, and below that it is a bag.
            var sb = new int[out_ + 1, drop + 1]; var sf = new int[out_ + 1, drop + 1];
            for (int j = 0; j <= drop; j++) for (int i = 0; i <= out_; i++)
            {
                float x = Half + i * h, v = j * h; int bk = s > 0 ? 2 * K : 0; sb[i, j] = i == 0 && j <= arm ? back[bk, j] : cut.Put(SleeveBack, new(x * s, v), Place(x * s, v, -.075f));
                sf[i, j] = i == 0 && j <= arm ? front[2 * K, j] : j == 0 || j == drop || i == out_ && j > arm - 2 ? sb[i, j] : cut.Put(SleeveFront, new(x * s, v), Place(x * s, v, .075f));
            }
            for (int j = 0; j < drop; j++) for (int i = 0; i < out_; i++) { Quad(sb[i, j], sb[i + 1, j], sb[i, j + 1], sb[i + 1, j + 1], s < 0); Quad(sf[i, j], sf[i + 1, j], sf[i, j + 1], sf[i + 1, j + 1], s > 0); }
        }
        // The collar runs up one edge, around the neck and down the other.
        int low = (int)Round(.62f / h), wide = (int)Round(.050f / h); var path = new List<int>(); path.AddRange(rims[0].Take(low).Reverse()); for (int i = K - neck + 1; i < K + neck; i++) path.Add(back[i, 0]); path.AddRange(rims[1].Take(low));
        var rows = new int[path.Count, wide + 1]; float run = 0; for (int i = 0; i < path.Count; i++)
        {
            if (i > 0) run += Vector2.Distance(cut.Flat[path[i]], cut.Flat[path[i - 1]]); rows[i, 0] = path[i]; bool rear = i >= low && i < path.Count - low; float t = (i - path.Count / 2f) / (path.Count / 2f);
            var way = rear ? new Vector3(0, .9f, -.25f) : Vector3.Normalize(new Vector3(t < 0 ? .9f : -.9f, .35f, .35f)); if (i > 0 && i < path.Count - 1 && !rear) { float near = Smooth(.05f, 0, cut.Flat[path[i]].Y); way = Vector3.Normalize(Vector3.Lerp(way, new(0, .9f, -.1f), near)); }
            for (int w = 1; w <= wide; w++) rows[i, w] = cut.Put(Collar, new(run - 0, 3 + w * h), cut.At[path[i]] + way * (w * h));
        }
        for (int i = 0; i + 1 < path.Count; i++) for (int w = 0; w < wide; w++) Quad(rows[i, w], rows[i, w + 1], rows[i + 1, w], rows[i + 1, w + 1], false);

        c.At = [.. cut.At]; c.Flat = [.. cut.Flat]; c.Panel = [.. cut.Panel]; c.Free = [.. Enumerable.Repeat(1f, c.At.Length)];
        // Every edge of a triangle is a tie, and so is the way across two triangles.
        var edges = new Dictionary<(int, int), (int T, int Far)>(); var tied = new HashSet<(int, int)>(); float Rest(int a, int b, int t) => Vector2.Distance(On(a, t), On(b, t));
        // On the seam between the collar and the rest a point has two places on the flat cloth.
        Vector2 On(int i, int t) { bool collar = false; for (int k = 0; k < 3; k++) if (c.Panel[c.Index[t + k]] == Collar) collar = true; if (!collar || c.Panel[i] == Collar) return c.Flat[i]; int at = path.IndexOf(i); return new(c.Flat[rows[at, 1]].X, 3); }
        for (int t = 0; t < c.Index.Count; t += 3) for (int k = 0; k < 3; k++)
        {
            int a = c.Index[t + k], b = c.Index[t + (k + 1) % 3], far = c.Index[t + (k + 2) % 3]; var key = (Math.Min(a, b), Math.Max(a, b)); if (tied.Add(key)) { float l = Rest(a, b, t); var way = On(b, t) - On(a, t); bool straight = Abs(way.X) < 1e-4f || Abs(way.Y) < 1e-4f; c.Ties.Add((a, b, l, straight ? .002f : .35f)); }
            if (edges.TryGetValue(key, out var other)) { bool collar = c.Panel[far] == Collar || c.Panel[other.Far] == Collar; float l; { var pa = On(a, t); var pb = On(b, t); var qa = On(a, other.T); var qb = On(b, other.T); var f = On(far, t); var g = On(other.Far, other.T); var m1 = (pa + pb) / 2; var m2 = (qa + qb) / 2; l = Vector2.Distance(f, m1) + Vector2.Distance(g, m2); if (Vector2.Distance(pa, qa) < 1e-5f && Vector2.Distance(pb, qb) < 1e-5f && Vector2.Dot(f - m1, g - m2) < 0) l = Vector2.Distance(f, g); } c.Ties.Add((far, other.Far, l, collar ? 2 : 14)); } else edges[key] = (t, far);
        }
        c.Ready(); return cut;
    }

    /// <summary>Lay finer cloth where the coarse one has come to lie.</summary>
    static void Over(Cloth from, Cloth to)
    {
        var tris = new Dictionary<(int, int, int), List<int>>(); const float Room = .03f;
        for (int t = 0; t < from.Index.Count; t += 3) { var f = Enumerable.Range(0, 3).Select(k => from.Flat[from.Index[t + k]]).ToArray(); int panel = Enumerable.Range(0, 3).Select(k => from.Panel[from.Index[t + k]]).Max(); if (f.Max(q => q.Y) - f.Min(q => q.Y) > 1) continue; var key = (panel, (int)Floor((f[0].X + f[1].X + f[2].X) / 3 / Room), (int)Floor((f[0].Y + f[1].Y + f[2].Y) / 3 / Room)); if (!tris.TryGetValue(key, out var l)) tris[key] = l = []; l.Add(t); }
        Parallel.For(0, to.At.Length, i =>
        {
            var q = to.Flat[i]; int x = (int)Floor(q.X / Room), y = (int)Floor(q.Y / Room); float best = 1e9f; var at = to.At[i];
            for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) if (tris.TryGetValue((to.Panel[i], x + a, y + b), out var l)) foreach (int t in l)
            {
                int A = from.Index[t], B = from.Index[t + 1], C = from.Index[t + 2]; var u = from.Flat[B] - from.Flat[A]; var v = from.Flat[C] - from.Flat[A]; var w = q - from.Flat[A]; float det = u.X * v.Y - u.Y * v.X; if (Abs(det) < 1e-9f) continue; float s = (w.X * v.Y - w.Y * v.X) / det, r = (u.X * w.Y - u.Y * w.X) / det, off = Max(0, Max(-s, Max(-r, s + r - 1)));
                if (off < best) { best = off; at = from.At[A] * (1 - s - r) + from.At[B] * s + from.At[C] * r; }
            }
            to.At[i] = at;
        });
        to.Was = [.. to.At];
    }

    static float Mix3(float y, ReadOnlySpan<(float Y, float V)> k) { int i = 0; while (i + 2 < k.Length && y > k[i + 1].Y) i++; return Mix(k[i].V, k[i + 1].V, Clamp01((y - k[i].Y) / (k[i + 1].Y - k[i].Y))); }

    static void Under(Cloth c, Func<int, bool> inner, Func<int, bool> outer, float reach = .0062f)
    {
        const float Cell = .012f; var n = c.Normals(); var cells = new Dictionary<(int, int, int), List<int>>(); (int, int, int) Key(Vector3 p) => ((int)Floor(p.X / Cell), (int)Floor(p.Y / Cell), (int)Floor(p.Z / Cell)); var move = new Vector3[c.At.Length];
        for (int i = 0; i < c.At.Length; i++) if (outer(i)) { var k = Key(c.At[i]); if (!cells.TryGetValue(k, out var l)) cells[k] = l = []; l.Add(i); }
        Parallel.For(0, c.At.Length, i =>
        {
            if (!inner(i)) return; var p = c.At[i]; var (x, y, z) = Key(p); float near = reach; int best = -1; float high = 0;
            for (int a = -2; a <= 2; a++) for (int b = -2; b <= 2; b++) for (int d = -2; d <= 2; d++) if (cells.TryGetValue((x + a, y + b, z + d), out var l)) foreach (int j in l) { if (Vector3.Dot(n[i], n[j]) < .2f && c.Panel[i] < SleeveBack) continue; var way = p - c.At[j]; float up = Vector3.Dot(way, n[j]); if (Abs(up) > .018f) continue; float side = (way - n[j] * up).Length(); if (side < near) (near, best, high) = (side, j, up); }
            if (best >= 0 && high > -.0036f) move[i] = -n[best] * (high + .0042f);
        });
        for (int round = 0; round < 2; round++) { var sum = (Vector3[])move.Clone(); var count = Enumerable.Repeat(1f, move.Length).ToArray(); foreach (var t in c.Ties) { sum[t.A] += move[t.B]; sum[t.B] += move[t.A]; count[t.A]++; count[t.B]++; } for (int i = 0; i < move.Length; i++) if (move[i] == default && c.Panel[i] != Collar && c.Free[i] > 0) move[i] = sum[i] / count[i]; }
        for (int i = 0; i < move.Length; i++) c.At[i] += move[i];
    }

    /// <summary>The edge of the right front is seen by nobody, since it lies below the left one, round the side and below the back. While somebody is dressed it comes to lie anywhere, even folded back over the left one. Here it is laid along the inside of what covers it, as a hand would do it. The edge of the left front is laid the same way round the other side, along the outside.</summary>
    static void Lay(Cloth c, bool left)
    {
        var n = c.Normals(); var all = Enumerable.Range(0, c.At.Length); int own = left ? Left : Right, other = left ? Right : Left; float s = left ? -1 : 1, off = left ? .0055f : -.0055f; var mine = all.Where(i => c.Panel[i] == own && c.Flat[i].Y > ObiLow - .02f).ToArray(); var there = all.Where(i => c.Panel[i] == other && c.Flat[i].Y > ObiLow - .04f).ToArray();
        // How much farther along the other front is than this one at the same place in front, where both lie well.
        var ahead = mine.Where(i => c.Flat[i].X * s is > -.12f and < -.05f && c.Flat[i].Y > ObiLow + .10f).Select(i => c.Flat[there.MinBy(j => Vector3.DistanceSquared(c.At[i], c.At[j]))].X * s - c.Flat[i].X * s).Order().ToArray(); float more = ahead[ahead.Length / 2], seam = there.Max(j => c.Flat[j].X * s), back = all.Where(j => c.Panel[j] == Back && c.Flat[j].Y > ObiLow).Max(j => c.Flat[j].X * s);
        var faces = Enumerable.Range(0, c.Index.Count / 3).Select(t => (A: c.Index[t * 3], B: c.Index[t * 3 + 1], C: c.Index[t * 3 + 2])).Where(f => c.Panel[f.A] == c.Panel[f.B] && c.Panel[f.B] == c.Panel[f.C] && (c.Panel[f.A] == Back || c.Panel[f.A] == other)).ToArray(); var at = (Vector3[])c.At.Clone();
        Parallel.ForEach(mine, i =>
        {
            var flat = c.Flat[i]; float much = Smooth(-.06f, .0f, flat.X * s) * Smooth(ObiLow - .02f, ObiLow + .03f, flat.Y); if (much <= 0) return; float along = flat.X * s + more; int panel = along <= seam ? other : Back; var q = new Vector2((along <= seam ? along : back - (along - seam)) * s, flat.Y); float best = 1e9f; Vector3 to = default;
            foreach (var (a, b, d) in faces)
            {
                if (c.Panel[a] != panel) continue; Vector2 p = c.Flat[a], u = c.Flat[b] - p, v = c.Flat[d] - p, w = q - p; if (Abs(w.X) + Abs(w.Y) > .06f) continue; float area = u.X * v.Y - u.Y * v.X; if (Abs(area) < 1e-9f) continue; float k1 = (w.X * v.Y - w.Y * v.X) / area, k2 = (u.X * w.Y - u.Y * w.X) / area, k0 = 1 - k1 - k2, miss = -Min(k0, Min(k1, k2)); if (miss >= best) continue;
                (k0, k1, k2) = (Max(0, k0), Max(0, k1), Max(0, k2)); best = miss; to = ((c.At[a] + n[a] * off) * k0 + (c.At[b] + n[b] * off) * k1 + (c.At[d] + n[d] * off) * k2) / (k0 + k1 + k2);
            }
            if (best < 1.5f) at[i] = Vector3.Lerp(c.At[i], to, much);
        });
        // The end of the collar is sewn to that edge and goes along.
        foreach (int i in all.Where(i => c.Panel[i] == Collar)) { int by = mine.MinBy(j => Vector3.DistanceSquared(c.At[i], c.At[j])); if (Vector3.Distance(c.At[i], c.At[by]) < .05f) at[i] += at[by] - c.At[by]; }
        for (int i = 0; i < at.Length; i++) c.At[i] = at[i];
    }

    /// <summary>Dress her and let her kneel. Kneel 0 leaves her standing.</summary>
    public static (Cloth Cloth, Pose Pose) Drape(float kneel, float fine, bool talk = true)
    {
        var clock = Stopwatch.StartNew(); var c = Sew(.0165f).Cloth; Pose pose = Pose.Of(0, 0), start = pose; var room = new float[c.At.Length]; const int Small = 16; const float Dt = 1f / 60 / Small;
        Vector3[]? tied = null; Pose? tiedAt = null; bool[] band = Band(c); bool[] edgeL = Tip(c, Left), edgeR = Tip(c, Right);
        int Layer(int i) => c.Panel[i] == Left ? 2 : c.Panel[i] == Right ? 1 : 1;
        // A place on the trunk goes along with the bones above and below it.
        static Vector3 With(Vector3 p, Pose a, Pose b) { string[] names = ["hips", "spine", "chest", "neck"]; int i = 0; while (i < 2 && p.Y > a[names[i + 1]].Y) i++; var (lo, hi) = (names[i], names[i + 1]); float t = (p.Y - a[lo].Y) / (a[hi].Y - a[lo].Y); return p + Vector3.Lerp(b[lo] - a[lo], b[hi] - a[hi], t); }
        void Run(int frames, Func<float, Pose> moves, float drag, Action<float, int>? rule, int feel = 4, int apart = 4)
        {
            for (int f = 0; f < frames; f++) for (int s = 0; s < Small; s++)
            {
                float t = (f + (s + 1f) / Small) / frames; int step = f * Small + s; if (step % feel == 0) { pose = moves(t); var body = pose.Body(); var quick = Oven.Quick(body, .03f); c.Feel(q => Min(quick(q), q.Y + .001f)); }
                if (tied != null) for (int i = 0; i < c.At.Length; i++) if (c.Free[i] == 0) { c.At[i] = With(tied[i], tiedAt!, pose); }
                c.Step(Dt, drag, i => { rule?.Invoke(t, i); if (c.Free[i] > 0) c.Out(i, .005f + (c.Panel[i] == Left ? .004f : 0), .25f); });
                if (step % apart == 0) c.Apart(Min(.0125f, c.Thick * 2), Layer);
            }
        }
        var arms = Pose.Of(0, 0); c.Thick = .0062f;
        // It settles on her shoulders, and the two fronts are drawn across.
        Run(26, _ => arms, .06f, (t, i) => { if (edgeL[i]) c.At[i] += Pull(c, i, new(-.150f, 0, .075f), t); if (edgeR[i]) c.At[i] += Pull(c, i, new(.150f, 0, .075f), t); });
        // The belt is drawn tight.
        Run(26, _ => arms, .06f, (t, i) => { if (edgeL[i]) c.At[i] += Pull(c, i, new(-.155f, 0, .070f), 1); if (edgeR[i]) c.At[i] += Pull(c, i, new(.155f, 0, .070f), 1); if (band[i]) { float g = c.Gap(i), most = Mix(.05f, .011f, t) + (c.Panel[i] == Left ? .005f : 0); if (g < .9f && g > most) c.At[i] -= c.Off(i) * (g - most) * .3f; } });
        tied = [.. c.At]; tiedAt = pose; for (int i = 0; i < c.At.Length; i++) if (band[i]) c.Free[i] = 0; if (talk) Console.WriteLine($"  tied {clock.Elapsed.TotalSeconds:0.0} s, {c.At.Length} points");
        Run(50, t => Pose.Of(Smooth(0, 1, t), 0), .05f, null);
        // While she goes down a hand would hold the front shut.
        if (kneel > 0) Run(90, t => Pose.Of(1, kneel * Smooth(0, 1, t)), .05f, (t, i) => { if (edgeL[i] && c.Flat[i].Y > .5f) c.At[i] += Pull(c, i, new(-.110f, 0, c.At[i].Z), .35f); if (edgeR[i] && c.Flat[i].Y > .5f) c.At[i] += Pull(c, i, new(.125f, 0, c.At[i].Z), .35f); });
        Run(40, _ => Pose.Of(1, kneel), .12f, null); if (talk) Console.WriteLine($"  kneeling {clock.Elapsed.TotalSeconds:0.0} s");
        if (fine > 0)
        {
            var thin = Sew(fine).Cloth; Over(c, thin); var old = c; c = thin; band = Band(c); for (int i = 0; i < c.At.Length; i++) if (band[i]) c.Free[i] = 0; tied = [.. c.At]; tiedAt = pose; c.Thick = .0034f; var last = pose;
            Run(34, _ => last, .10f, null, 8, 6); Run(10, _ => last, .5f, null, 8, 6); if (talk) Console.WriteLine($"  fine {clock.Elapsed.TotalSeconds:0.0} s, {c.At.Length} points");
        }
        c.Calm(24);
        // What lies below another layer and still shows through it is laid back under it.
        // The first part of the collar belongs to the right front and the last part to the left one.
        float all = Enumerable.Range(0, c.At.Length).Where(i => c.Panel[i] == Collar).Max(i => c.Flat[i].X);
        for (int round = 0; round < 4; round++) Under(c, i => c.Panel[i] == Right || c.Panel[i] == Collar && c.Flat[i].X < .60f, i => c.Panel[i] == Left || c.Panel[i] == Collar && c.Flat[i].X > all - .60f);
        // The right front ends below the left one, and close to its edge below the side of the back as well. The points of what everybody wears lie farther apart, so the next one above is searched for farther away.
        if (fine > .01f && kneel == 0) { Lay(c, false); Lay(c, true); }
        if (fine > .01f) for (int round = 0; round < 5; round++) Under(c, i => c.Panel[i] == Right && c.Flat[i].X > -.20f && c.Flat[i].Y > ObiLow || kneel == 0 && c.Panel[i] == Collar && c.Flat[i].X < .60f && c.At[i].Y < .85f, i => c.Panel[i] == Left || c.Panel[i] == Back && c.At[i].X > 0, fine * .8f);
        return (c, pose);
        static bool[] Band(Cloth c) => [.. Enumerable.Range(0, c.At.Length).Select(i => c.Panel[i] <= Left && c.Flat[i].Y > ObiHigh + .02f && c.Flat[i].Y < ObiLow - .02f || c.Panel[i] == Collar && false)];
        static bool[] Tip(Cloth c, int panel) => [.. Enumerable.Range(0, c.At.Length).Select(i => c.Panel[i] == panel && c.Flat[i].Y > .24f && Abs(c.Flat[i].X * (panel == Left ? 1 : -1) - Edge(c.Flat[i].Y)) < .025f)];
        static Vector3 Pull(Cloth c, int i, Vector3 to, float much) { var d = to - c.At[i]; d.Y = 0; float l = d.Length(); return l < 1e-4f ? default : d / l * Min(l, .0011f) * Clamp01(much * 2); }
    }

    // ---- a quick picture of triangles, for looking at while cutting

    public static void Picture(string file, IEnumerable<(Vector3[] At, Vector3[] Normal, IReadOnlyList<int> Index, Vector3 Color)> things, (float Turn, float Tilt)[] views, Vector3 middle, float high, int w, int h)
    {
        var all = things.ToArray(); const int S = 2; int W = w * S, H = h * S; var sheet = new byte[w * views.Length * h * 3];
        Parallel.For(0, views.Length, v =>
        {
            var (turn, tilt) = views[v]; float a = turn * PI / 180, b = tilt * PI / 180; var to = new Vector3(Sin(a) * Cos(b), Sin(b), Cos(a) * Cos(b)); var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, to)); var up = Vector3.Cross(to, side); var depth = new float[W * H]; Array.Fill(depth, -1e9f); var color = new Vector3[W * H]; Array.Fill(color, new Vector3(.13f)); var sun = Vector3.Normalize(side * -.7f + up * .8f + to * .55f);
            foreach (var (at, normal, index, tint) in all) for (int t = 0; t < index.Count; t += 3)
            {
                Vector3 P(int i) { var p = at[i] - middle; return new(W / 2f + Vector3.Dot(p, side) / high * H, H / 2f - Vector3.Dot(p, up) / high * H, Vector3.Dot(p, to)); } int i0 = index[t], i1 = index[t + 1], i2 = index[t + 2]; var p = P(i0); var q = P(i1); var r = P(i2); float area = (q.X - p.X) * (r.Y - p.Y) - (q.Y - p.Y) * (r.X - p.X); if (Abs(area) < 1e-6f) continue;
                for (int y = Math.Max(0, (int)Min(p.Y, Min(q.Y, r.Y))); y <= Math.Min(H - 1, (int)Max(p.Y, Max(q.Y, r.Y)) + 1); y++) for (int x = Math.Max(0, (int)Min(p.X, Min(q.X, r.X))); x <= Math.Min(W - 1, (int)Max(p.X, Max(q.X, r.X)) + 1); x++)
                {
                    float px = x + .5f, py = y + .5f, k1 = ((px - p.X) * (r.Y - p.Y) - (py - p.Y) * (r.X - p.X)) / area, k2 = ((q.X - p.X) * (py - p.Y) - (q.Y - p.Y) * (px - p.X)) / area, k0 = 1 - k1 - k2; if (k0 < 0 || k1 < 0 || k2 < 0) continue; float z = k0 * p.Z + k1 * q.Z + k2 * r.Z; if (z <= depth[y * W + x]) continue;
                    var n = Vector3.Normalize(normal[i0] * k0 + normal[i1] * k1 + normal[i2] * k2); bool inside = Vector3.Dot(n, to) < 0; if (inside) n = -n; depth[y * W + x] = z; color[y * W + x] = (inside ? tint * new Vector3(.9f, .7f, .6f) : tint) * (.16f + .15f * Max(0, n.Y) + .95f * Max(0, Vector3.Dot(n, sun)));
                }
            }
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { var sum = Vector3.Zero; for (int k = 0; k < S * S; k++) sum += color[(y * S + k / S) * W + x * S + k % S]; for (int k = 0; k < 3; k++) sheet[(y * w * views.Length + v * w + x) * 3 + k] = (byte)(255 * Pow(Clamp01(sum[k] / (S * S)), 1 / 2.2f)); }
        });
        Oven.Png(file, sheet, w * views.Length, h);
    }
}
