using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The rock on both sides of the pass, as one sees it from a plane that goes by at a stone's throw: beds of broken slate, terraces, buttresses and clefts,
/// and snow on every ledge. It stands in front of the steep slopes of <see cref="Mountains"/>. What hands have built into it is not made here.
/// </summary>
/// <param name="gap">Where the middle of the pass lies in the coordinates of the chapter.</param>
internal sealed class Cliffs(Vector3 gap = default) : Place
{
    /// <summary>One wall: the line that it follows over the ground, with the way out of the rock, and how far the slope behind it lies back at each height.</summary>
    internal sealed class Wall
    {
        public required Vector3[] Foot; public required Vector2[] Out; public required float[][] Back; public required int Seed; public required float Low, High, Size;
        /// <summary>The line has a point every so many metres.</summary>
        public const float Step = 5; public const float Rise = 25;
        /// <summary>Where the slope lies farther back than this there is no wall any more.</summary>
        public float Reach => Size < 1.5f ? 130 : 420;
        public float Long => (Foot.Length - 1) * Step;
        /// <summary>The slope behind the wall at a length along it and a height.</summary>
        public float Behind(float s, float y) { float u = Math.Clamp(s / Step, 0, Foot.Length - 1.001f), v = Math.Clamp((y - Low) / Rise, 0, Back[0].Length - 1.001f); int i = (int)u, j = (int)v; u -= i; v -= j; return (Back[i][j] * (1 - u) + Back[i + 1][j] * u) * (1 - v) + (Back[i][j + 1] * (1 - u) + Back[i + 1][j + 1] * u) * v; }
        public (Vector2 At, Vector2 Out) Along(float s) { float u = Math.Clamp(s / Step, 0, Foot.Length - 1.001f); int i = (int)u; u -= i; var a = Vector3.Lerp(Foot[i], Foot[i + 1], u); return (new(a.X, a.Z), Vector2.Normalize(Vector2.Lerp(Out[i], Out[i + 1], u))); }
        /// <summary>A point: how far along, how high, and how far out from the slope behind it.</summary>
        public Vector3 Point(float s, float y, float front) { var (at, way) = Along(s); var p = at + way * (front - Behind(s, y)); return new(p.X, y, p.Y); }
        /// <summary>Buttresses and clefts: how far the rock stands out here, in metres.</summary>
        public float Stands(float s, float y)
        {
            float bend = s + 22 * Aloft.Noise(y / 130, s / 300, Seed), big = 1 - MathF.Abs(Aloft.Noise(bend / 105, y / 900, Seed + 3)) * 2.1f, small = 1 - MathF.Abs(Aloft.Noise(bend / 37, y / 420, Seed + 9)) * 2; float cleft = 1 - Range.Smooth(.02f, .20f, MathF.Abs(Aloft.Noise(bend / 118 + 40, y / 1500, Seed + 21))); return Size * MathF.Max(7, 36 + 24 * big + 7 * small - 30 * cleft) * (1 - .3f * (y - Low) / (High - Low));
        }
        /// <summary>The beds are not level: they rise and fold along the wall.</summary>
        public float Fold(float s) => s * .055f + 26 * Aloft.Noise(s / 520, 4, Seed) + 5 * Aloft.Noise(s / 90, 8, Seed);
    }
    private sealed class Piece { public required Batch[] Steps; public required Batch Shade; public Vector3 Low, High, Into; }
    private const float Near = 2300, Gone = 3200;
    private Piece[]? _pieces;

    // ---- The line of a wall

    private static float Land(float x, float z) { var o = Flights.Middle; return Range.Height(x + o.X, z + o.Z) - o.Y; }
    /// <summary>Follow the slope at one height, from a point on it, with the rock to the left hand.</summary>
    internal static Wall Trace(Vector2 from, float level, float length, float low, float high, int seed, float size) { Wall? made = null; foreach (var wall in Traced(from, level, length, low, high, seed, size)) made = wall; return made!; }
    // The same a little at a time. The wall comes last.
    private static IEnumerable<Wall?> Traced(Vector2 from, float level, float length, float low, float high, int seed, float size)
    {
        static Vector2 Down(Vector2 p) { const float D = 30; return Vector2.Normalize(new Vector2(Land(p.X - D, p.Y) - Land(p.X + D, p.Y), Land(p.X, p.Y - D) - Land(p.X, p.Y + D)) + new Vector2(1e-4f, 0)); }
        var line = new List<Vector2>(); var p = from; for (float s = 0; s < length; s += Wall.Step) { var down = Down(p); for (int k = 0; k < 6; k++) { float off = Land(p.X, p.Y) - level; p += down * Math.Clamp(off * .12f, -6, 6); } line.Add(p); p += new Vector2(-down.Y, down.X) * Wall.Step; if (line.Count % 120 == 0) yield return null; }
        // Seen from the pass it runs from left to right. The rock itself has the corners, its line is smooth.
        line.Reverse(); yield return null;
        for (int round = 0; round < 60; round++) { var was = line.ToArray(); for (int i = 1; i < was.Length - 1; i++) line[i] = (was[i - 1] + was[i] * 2 + was[i + 1]) / 4; }
        var even = new List<Vector2> { line[0] }; float rest = 0; for (int i = 1; i < line.Count; i++) { var (a, b) = (line[i - 1], line[i]); float d = Vector2.Distance(a, b), t = Wall.Step - rest; while (t <= d) { even.Add(Vector2.Lerp(a, b, t / d)); t += Wall.Step; } rest = d - (t - Wall.Step); }
        var way = even.Select((_, i) => { var t = even[Math.Min(i + 4, even.Count - 1)] - even[Math.Max(i - 4, 0)]; return Vector2.Normalize(new Vector2(-t.Y, t.X)); }).ToArray(); int rows = (int)((high - low) / Wall.Rise) + 2;
        yield return null; var back = new float[even.Count][]; foreach (float _ in Work.Steps([.. Enumerable.Range(0, (even.Count + 15) / 16)], k => { for (int i = k * 16; i < Math.Min(even.Count, k * 16 + 16); i++) back[i] = Row(i); return k; }, new int[(even.Count + 15) / 16])) yield return null;
        float[] Row(int i) { var q = even[i]; var row = new float[rows]; float at = -60; for (int j = 0; j < rows; j++) { float y = low + j * Wall.Rise; while (at < 700) { var r = q - way[i] * at; if (Land(r.X, r.Y) >= y) break; at += 3; } row[j] = at; } return row; }
        for (int round = 0; round < 6; round++) { var was = back.Select(r => (float[])r.Clone()).ToArray(); for (int i = 1; i < back.Length - 1; i++) for (int j = 0; j < rows; j++) back[i][j] = (was[i - 1][j] + was[i][j] * 2 + was[i + 1][j]) / 4; }
        yield return new() { Foot = [.. even.Select(q => new Vector3(q.X, 0, q.Y))], Out = way, Back = back, Seed = seed, Low = low, High = high, Size = size };
    }

    // ---- The rock

    private static uint Dice(int a, int b, int c) { uint h = (uint)(a * 374761393 + b * 668265263 + c * 1442695040); h = (h ^ h >> 13) * 1274126177; h ^= h >> 16; h *= 2246822519; return h ^ h >> 13; }
    private static float Share(int a, int b, int c) => (Dice(a, b, c) & 0xffffff) / 16777216f;

    // Broken faces: each cell of an uneven net is one flat piece that stands out by its own amount and is turned a little.
    private static float Facet(float x, float y, int seed, float stand, float lean, float wide, float tall)
    {
        x /= wide; y /= tall; int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y); float best = 9, second = 9, d = 0; for (int b = j - 1; b <= j + 1; b++) for (int a = i - 1; a <= i + 1; a++)
        {
            uint h = Dice(a, b, seed); float u = x - a - .1f - .8f * (h & 255) / 255f, v = y - b - .1f - .8f * (h >> 8 & 255) / 255f, far = MathF.Max(MathF.Abs(u + v * .22f), MathF.Abs(v - u * .12f)) + .25f * (MathF.Abs(u) + MathF.Abs(v)); if (far >= best) { second = MathF.Min(second, far); continue; }
            second = best; best = far; h *= 2654435761; h ^= h >> 15; d = stand * ((h & 255) / 127.5f - 1) + lean * (u * wide * ((h >> 8 & 255) / 127.5f - 1) + v * tall * ((h >> 16 & 255) / 127.5f - 1.25f));
        }
        return d - stand * .55f * (1 - Range.Smooth(0, .09f, second - best)); // A crack between two of them.
    }

    /// <summary>How far the bare rock stands out from the slope behind it.</summary>
    internal static float Front(Wall wall, float s, float y)
    {
        float size = wall.Size; int seed = wall.Seed; float bed = y - wall.Fold(s), lean = Math.Clamp((wall.Behind(s, y + 40) - wall.Behind(s, y - 40)) / 80, 0, .6f);
        // Every eighty metres or so the wall steps back and leaves a terrace. Between two of them it is upright.
        float At(float tall, float much, int k, out float level) { float t = bed / tall + much * Aloft.Noise(s / (tall * 2.9f), k, seed) + .16f * much * Aloft.Noise(s / (tall * .5f), k + 5, seed); level = MathF.Floor(t); return t - level; }
        float high = 82 * size, f = At(high, .55f, 1, out float level), amp = .35f + .65f * (.5f + .5f * Aloft.Noise(s / 90, level * 3.7f, seed + 2)), front = wall.Stands(s, y) + (amp * 13 * size + lean * high) * (f - .5f);
        // Beds in between, hard ones with a lip.
        float g = At(21 * size, .8f, 2, out float bank), hard = MathF.Max(0, Aloft.Noise(s / 60, bank * 2.3f, seed + 4) + .15f); front += 5.5f * size * hard * (g - .5f); float e = At(6.5f * size, .7f, 3, out float thin); front += 1.5f * size * MathF.Max(0, Aloft.Noise(s / 25, thin * 2.9f, seed + 6) + .1f) * (e - .5f);
        return front + Facet(s, bed, seed + 31, 5.5f * size, .34f, 47 * size, 36 * size) + Facet(s + bed * .1f, bed, seed + 32, 2.3f * size, .42f, 17 * size, 12 * size) + Facet(s, bed, seed + 33, .8f * size, .40f, 6.2f * size, 4.3f * size);
    }

    /// <summary>A stretch of the wall as a net: the bare rock, then the snow that comes to rest on it. The color holds: light of the stone, snow, and how open the place is.</summary>
    /// <param name="cell">Metres between two points.</param>
    internal static IEnumerable<(Vertex[] Points, uint[] Order)?> Build(Wall wall, float from, float to, float cell)
    {
        int w = (int)MathF.Round((to - from) / cell) + 3, h = (int)((wall.High - wall.Low) / cell) + 1; var rock = new float[w, h]; var snow = new float[w, h]; var place = new Vector3[w, h]; var good = new bool[w, h];
        for (int i = 0; i < w; i++) { float s = Math.Clamp(from + (i - 1) * cell, 0, wall.Long); for (int j = 0; j < h; j++) { float y = wall.Low + j * cell; rock[i, j] = Front(wall, s, y); } if (i % 12 == 11) yield return null; }
        yield return null;
        // Snow rests at its angle: from the edge of each ledge it climbs to the foot of the next face. Close to the edge the wind takes it.
        for (int i = 0; i < w; i++) { float s = Math.Clamp(from + (i - 1) * cell, 0, wall.Long), rests = float.MinValue; for (int j = 0; j < h; j++) { float y = wall.Low + j * cell, back = wall.Behind(s, y), bare = rock[i, j] - back; rests = MathF.Max(rests - cell * (1.05f + .35f * Aloft.Noise(s / 31, y / 40, 71)), bare - .9f); snow[i, j] = MathF.Max(0, rests - bare); } }
        for (int round = 0; round < (cell < 2 ? 3 : 1); round++) { var was = (float[,])snow.Clone(); for (int i = 1; i < w - 1; i++) for (int j = 0; j < h; j++) snow[i, j] = MathF.Max(0, was[i, j] > .05f ? (was[i - 1, j] + 2 * was[i, j] + was[i + 1, j]) / 4 : was[i, j]); }
        for (int i = 0; i < w; i++) { float s = Math.Clamp(from + (i - 1) * cell, 0, wall.Long); for (int j = 0; j < h; j++) { float y = wall.Low + j * cell, back = wall.Behind(s, y); place[i, j] = wall.Point(s, y, rock[i, j] + snow[i, j]); good[i, j] = back < wall.Reach && back - wall.Behind(s, y - 60) < wall.Reach * .38f && s > 3 && s < wall.Long - 3; } }
        yield return null; var points = new Vertex[w * h]; var order = new List<uint>(); for (int j = 0; j < h; j++) for (int i = 0; i < w; i++)
        {
            if (i == 0 && j % 90 == 89) yield return null;
            float s = Math.Clamp(from + (i - 1) * cell, 0, wall.Long), y = wall.Low + j * cell; int a = Math.Max(i - 1, 0), b = Math.Min(i + 1, w - 1), c = Math.Max(j - 1, 0), d = Math.Min(j + 1, h - 1); var n = Vector3.Normalize(Vector3.Cross(place[b, j] - place[a, j], place[i, d] - place[i, c])); float bed = y - wall.Fold(s);
            // How open a place is: compared with the rock around it.
            int r = Math.Max(1, (int)(9 / cell)); float round = 0; int many = 0; foreach (var (x, z) in ((int, int)[])[(-r, 0), (r, 0), (0, -r), (0, r), (-2 * r, r), (2 * r, r), (0, 2 * r)]) if (i + x >= 0 && i + x < w && j + z >= 0 && j + z < h) { round += rock[i + x, j + z]; many++; }
            float open = Math.Clamp(.80f + (rock[i, j] + snow[i, j] - round / Math.Max(1, many)) * .07f / wall.Size, .16f, 1) * (.45f + .55f * Range.Smooth(0, 34, wall.Stands(s, y) / wall.Size)); float light = .5f + .5f * Aloft.Noise(bed / (17 * wall.Size), s / 400, 81) + .25f * Aloft.Noise(bed / 5, s / 150, 82);
            points[j * w + i] = new(place[i, j], n, new(Math.Clamp(light, 0, 1), Math.Clamp((snow[i, j] - .6f) * .8f, 0, 1), open, 1), new(s, bed)); if (i > w - 2 - 1 || j == h - 1 || i < 1 || !(good[i, j] && good[b, j] && good[i, d] && good[b, d])) continue;
            uint k = (uint)(j * w + i); order.AddRange(Vector3.DistanceSquared(place[i, j], place[b, d]) < Vector3.DistanceSquared(place[b, j], place[i, d]) ? [k, k + 1, k + (uint)w + 1, k, k + (uint)w + 1, k + (uint)w] : [k, k + 1, k + (uint)w, k + 1, k + (uint)w + 1, k + (uint)w]);
        }
        // Its two ends go back into the wall, so that a finer and a coarser stretch leave no gap.
        var all = points.ToList(); foreach (int i in (int[])[1, w - 2]) { uint first = (uint)all.Count; for (int j = 0; j < h; j++) { var v = points[j * w + i]; var way = wall.Along(v.UV.X).Out; all.Add(v); all.Add(v with { Position = v.Position - new Vector3(way.X, 0, way.Y) * 9 * wall.Size }); if (j == h - 1 || !good[i, j] || !good[i, j + 1]) continue; uint k = first + (uint)j * 2; order.AddRange(i == 1 ? [k + 1, k, k + 2, k + 1, k + 2, k + 3] : [k, k + 1, k + 3, k, k + 3, k + 2]); } }
        // Much of the net lies where there is no wall any more. Only the points that a triangle uses are kept.
        var used = new int[all.Count]; Array.Fill(used, -1); var kept = new List<Vertex>(); var way1 = new uint[order.Count]; for (int k = 0; k < way1.Length; k++) { int v = (int)order[k]; if (used[v] < 0) { used[v] = kept.Count; kept.Add(all[v]); } way1[k] = (uint)used[v]; }
        yield return ([.. kept], way1);
    }

    // ---- The place

    private static Wall? _left, _right; private static Wall Left => _left ??= Trace(new(-535, -1470), 100, 3500, -300, 760, 5, 1);
    private static Wall Right => _right ??= Trace(new(1560, 2100), 420, 5200, 180, 1250, 17, 1.9f);
    /// <summary>The wall on the left, which one flies along.</summary>
    internal static Wall LeftWall => Left;

    /// <summary>Whether this rock stands at a point of the range, so that nothing else has to.</summary>
    public static bool Holds(float x, float y, float z) { var o = Flights.Middle; x -= o.X; y -= o.Y; z -= o.Z; return x is > -1000 and < -380 && z is > -1440 and < 1500 && y < 740 || x is > 1150 and < 2150 && z is > -1900 and < 2080 && y is > 200 and < 1230; }
    /// <summary>Whether a point of the chapter lies inside this rock.</summary>
    public static bool Within(Vector3 p)
    {
        foreach (var wall in (ReadOnlySpan<Wall>)[Left, Right])
        {
            if (p.Y < wall.Low || p.Y > wall.High) continue; int best = 0; float far = float.MaxValue; void Look(int i) { float x = wall.Foot[i].X - p.X, z = wall.Foot[i].Z - p.Z, d = x * x + z * z; if (d < far) (best, far) = (i, d); }
            for (int i = 0; i < wall.Foot.Length; i += 8) Look(i); int near = best; for (int i = Math.Max(0, near - 7); i < Math.Min(wall.Foot.Length, near + 8); i++) Look(i); if (best < 2 || best > wall.Foot.Length - 3 || far > 250000) continue;
            float s = best * Wall.Step, back = wall.Behind(s, p.Y), out_ = (p.X - wall.Foot[best].X) * wall.Out[best].X + (p.Z - wall.Foot[best].Z) * wall.Out[best].Y; if (back < wall.Reach && out_ < 110 - back && out_ > -60 - back && out_ < Front(wall, s, p.Y) - back) return true;
        }
        return false;
    }
    public override void Lay(World world, Level level) { }
    public override IEnumerable<float> Load(World world)
    {
        // With one thread as in a browser: a net at a time, and without the finest ones.
        if (Work.Alone)
        {
            foreach (var wall in _left is null ? Traced(new(-535, -1470), 100, 3500, -300, 760, 5, 1) : []) { _left = wall; yield return .05f; } foreach (var wall in _right is null ? Traced(new(1560, 2100), 420, 5200, 180, 1250, 17, 1.9f) : []) { _right = wall; yield return .1f; }
            var some = new List<Piece>(); var jobs = Jobs(); yield return .11f; var look = Look(); yield return .12f; for (int i = 0; i < jobs.Length; i++) { Piece? made = null; foreach (var piece in Made(jobs[i].Wall, jobs[i].From, look)) { made = piece; yield return .12f + .85f * i / jobs.Length; } if (made != null) some.Add(made); } _pieces = [.. some];
        }
        else { var work = Work.Run(Raise); while (!work.IsCompleted) { work.Wait(20); yield return .5f; } _pieces = work.Result; }
        yield return 1;
    }
    private const float Long = 150;
    private static (Wall Wall, float From)[] Jobs() => new[] { Left, Right }.SelectMany(wall => Enumerable.Range(0, (int)(wall.Long / Long)).Select(i => (Wall: wall, From: i * Long))).ToArray();
    private Piece[] Raise() { var look = Look(); return [.. Work.Each(Jobs(), j => One(j.Wall, j.From, look)).OfType<Piece>()]; }
    private Piece? One(Wall wall, float from, ShaderMaterial look) { Piece? made = null; foreach (var piece in Made(wall, from, look)) made = piece; return made; }
    // One net after the other, and the piece comes last.
    private IEnumerable<Piece?> Made(Wall wall, float from, ShaderMaterial look)
    {
        bool close = wall.Size < 1.5f; var steps = new List<Batch>(); foreach (float cell in close ? Work.Alone ? [3, 7.5f] : [1.5f, 3, 7.5f] : (float[])[5, 10])
        {
            foreach (var net in Build(wall, from, from + Long, cell)) { if (net is not { } ready) { yield return null; continue; } if (ready.Order.Length > 0) steps.Add(new Batch(new Mesh(ready.Points, ready.Order) { Shading = look }, [new(Matrix4x4.CreateTranslation(gap), Vector4.One)]) { Passes = RenderPass.Color, Id = "cliffs" }); } yield return null;
        }
        if (steps.Count == 0) yield break; var shade = new Batch(steps[^1].Mesh, steps[^1].Instances) { Passes = RenderPass.Shadow, Id = "cliff shadow" };
        var (low, high) = (new Vector3(float.MaxValue), new Vector3(float.MinValue)); var mesh = steps[^1].Mesh; foreach (uint i in mesh.Indices) { low = Vector3.Min(low, mesh.Vertices[i].Position); high = Vector3.Max(high, mesh.Vertices[i].Position); } foreach (var step in steps) step.Mesh.Drawn(); var box = new BatchBounds(low + gap, high + gap); yield return new Piece { Steps = [.. steps.Select(s => s with { Bounds = box })], Shade = shade, Low = low, High = high, Into = Inward(wall, from + Long / 2) };
    }
    private static Vector3 Inward(Wall wall, float s) { var way = wall.Along(MathF.Min(s, wall.Long)).Out; return new(-way.X, 0, -way.Y); }
    internal static ShaderMaterial Look() => Stock.Core.Surface("flight_cliff").CreateMaterial(new PbrMaterial(Vector4.One, 0, .85f)).With("cliff", Matter.Pictures("slate").Facts).With("bank", Matter.Pictures("glacier").Facts);
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        _pieces ??= Raise(); foreach (var p in _pieces) { var eye = sight.Eye - gap; float d = Vector3.Distance(Vector3.Clamp(eye, p.Low, p.High), eye); int step = p.Steps.Length == 3 ? d < 260 ? 0 : d < 800 ? 1 : 2 : d < 1700 ? 0 : 1; var rock = p.Steps[Math.Min(step, p.Steps.Length - 1)]; if (d < Near) { scene.Batches.Add(rock); scene.Batches.Add(p.Shade); continue; }
            // From the city one would see where the ledges end on the bare slope, like a tree of discs. Far away the wall draws back into the mountain.
            if (d > Gone) continue; Instance[] at = [new(Matrix4x4.CreateTranslation(gap + p.Into * (320 * Range.Smooth(Near, Gone, d))), Vector4.One)]; scene.Batches.Add(new(rock.Mesh, at) { Passes = rock.Passes, Id = rock.Id }); scene.Batches.Add(new(p.Shade.Mesh, at) { Passes = p.Shade.Passes, Id = p.Shade.Id }); }
    }
}
