using System.Collections.Concurrent;
using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The mountains and the plateau of <see cref="Range"/> as a picture, from any place and height, with 30 kilometres in view. Add it to the places of a chapter
/// that sees them, and "land" and the surfaces slate, sandstone and glacier to its <see cref="Chapter.Packs"/>. It builds no solids. A chapter that is played on foot lays its own ground with
/// <see cref="Level.Land"/> from the same heights and says where, so that the coarser land sinks away below it.
/// </summary>
/// <param name="origin">The point of the range that is the origin of the chapter.</param>
/// <param name="walked">The ground that the chapter draws by itself, as least X, least Z, most X and most Z in coordinates of the chapter.</param>
/// <param name="wide">Let the mountains cast shadows on each other over kilometres. For flights: everything close by gets softer shadows.</param>
/// <param name="camp">The land around the walked part is as flat as the part itself and rises slowly from it, for the snowfield of the camp.</param>
/// <param name="sink">How deep the land lies below the walked part. More than the usual where that part is dug into the ice.</param>
internal sealed class Mountains(Vector3 origin = default, Vector4? walked = null, bool wide = false, bool camp = false, float sink = 12) : Place
{
    /// <summary>The point of the range below which Lake's camp stands: a snowfield some six kilometres before the first peaks, so that one has to look up at them.</summary>
    public static readonly Vector3 Camp = new(-600, Range.Height(-600, -9300), -9300);
    // Squares of 64 by 64 cells. The finest have cells of five metres, and each next size covers twice as much.
    private const int Side = 64, Levels = 7; private const float Finest = 5;
    // How many of its cells a square is away when it gets twice as large. A plane is fast, and most of what is close to it lies below the board.
    private float Reach => wide ? 180 : 230;
    private sealed class Square { public required Vector3 Low, High; public required Mesh Mesh; public Batch[] Batch = []; }
    private ConcurrentDictionary<(int, int, int), Task<Square>> _squares = new(); private ShaderMaterial? _look; private readonly List<(int L, int I, int J)> _shown = []; private Batch[]? _casters;
    private static readonly uint[] Order = [.. Enumerable.Range(0, Side * Side).SelectMany(n => { uint a = (uint)(n / Side * (Side + 1) + n % Side), b = a + 1, c = a + Side + 1, d = c + 1; return (n % Side + n / Side) % 2 == 0 ? new[] { a, c, b, b, c, d } : [a, c, d, a, d, b]; })];

    /// <summary>A place of the range, as the chapter sees it.</summary>
    public Vector3 Seen(float x, float z) => new(x - origin.X, High(x, z), z - origin.Z);

    private float High(float x, float z)
    {
        float high = Range.Height(x, z) - origin.Y; if (walked is not { } w) return high; x -= origin.X; z -= origin.Z;
        if (camp) { high *= 1.33f; var (dx, dz) = (MathF.Max(0, MathF.Max(w.X - x, x - w.Z)), MathF.Max(0, MathF.Max(w.Y - z, z - w.W))); high *= Range.Smooth(0, 1500, MathF.Sqrt(dx * dx + dz * dz)); }
        float inside = MathF.Min(MathF.Min(x - w.X, w.Z - x), MathF.Min(z - w.Y, w.W - z)); return high - sink * Range.Smooth(4, 30 + sink, inside);
    }

    // The points of a square, always the same for the same square.
    private Vertex[] Points(int level, int i, int j, out float low, out float most)
    {
        float cell = Finest * (1 << level), size = cell * Side, x0 = i * size, z0 = j * size; const int W = Side + 5; var high = new float[W * W]; for (int b = 0; b < W; b++) for (int a = 0; a < W; a++) high[b * W + a] = High(x0 + (a - 2) * cell, z0 + (b - 2) * cell);
        float H(int a, int b) => high[(b + 2) * W + a + 2]; var vertices = new Vertex[(Side + 1) * (Side + 1)]; (low, most) = (float.MaxValue, float.MinValue);
        for (int b = 0, n = 0; b <= Side; b++) for (int a = 0; a <= Side; a++, n++)
        {
            float h = H(a, b); var normal = Vector3.Normalize(new Vector3(H(a - 1, b) - H(a + 1, b), 2 * cell, H(a, b - 1) - H(a, b + 1)));
            // The surface of the next coarser square at this point, with its diagonals.
            int p = a & ~1, q = b & ~1; float coarse = (a & 1, b & 1) switch { (0, 0) => h, (1, 0) => (H(p, q) + H(p + 2, q)) / 2, (0, 1) => (H(p, q) + H(p, q + 2)) / 2, _ => (i * Side + p + j * Side + q) / 2 % 2 == 0 ? (H(p, q + 2) + H(p + 2, q)) / 2 : (H(p, q) + H(p + 2, q + 2)) / 2 };
            Vector3 Wider(int c, int d) => Vector3.Normalize(new Vector3(H(c - 2, d) - H(c + 2, d), 4 * cell, H(c, d - 2) - H(c, d + 2))); var next = (a & 1, b & 1) switch { (0, 0) => Wider(p, q), (1, 0) => Wider(p, q) + Wider(Math.Min(p + 2, Side), q), (0, 1) => Wider(p, q) + Wider(p, Math.Min(q + 2, Side)), _ => Wider(p, q) + Wider(Math.Min(p + 2, Side), Math.Min(q + 2, Side)) }; next = Vector3.Normalize(next);
            var light = RangeLight.At(x0 + a * cell, z0 + b * cell); vertices[n] = new(new(a * cell, h, b * cell), normal, new(coarse, next.X, next.Z, light.X), light); low = MathF.Min(low, MathF.Min(h, coarse)); most = MathF.Max(most, MathF.Max(h, coarse));
        }
        return vertices;
    }
    // A page has no room for points that the graphics card has already, a hundred megabytes of them. When it asks again, they are worked out again.
    private Mesh Lean(Mesh mesh, int level, int i, int j) { if (Work.Light) mesh.DropCpuCopy(() => (Points(level, i, j, out _, out _), Order)); return mesh; }
    private Vector3 Corner(int level, int i, int j) { float size = Finest * (1 << level) * Side; return new(i * size - origin.X, 0, j * size - origin.Z); }
    private Square Build(int level, int i, int j)
    {
        float cell = Finest * (1 << level), size = cell * Side; var mesh = Lean(new Mesh(Points(level, i, j, out float low, out float most), Order) { Shading = _look }, level, i, j); var corner = Corner(level, i, j);
        var (min, max) = (corner + new Vector3(0, low, 0), corner + new Vector3(size, most, size)); return new() { Low = min, High = max, Mesh = mesh, Batch = [new(mesh, [new(Matrix4x4.CreateTranslation(corner), new(cell, level == Levels - 1 ? 0 : 1, 0, 0))]) { Passes = RenderPass.Color, Id = "land", Bounds = new(min, max) }] };
    }
    private Task<Square> Get(int l, int i, int j, bool now) => _squares.GetOrAdd((l, i, j), k => { if (!now) return Work.Later(() => Build(k.Item1, k.Item2, k.Item3)); var task = new Task<Square>(() => Build(k.Item1, k.Item2, k.Item3)); task.RunSynchronously(); return task; });

    // Build the next four squares that a complete picture for this eye still lacks. True when it lacks none.
    private bool Whole(Vector3 eye) { int before = _squares.Count; (_left, _loading) = (4, true); Choose(eye, false, null); _loading = false; return _squares.Count == before; }
    // How many squares may still be built for this picture. The browser has one thread, which draws as well.
    private int _left; private bool _loading; private static readonly bool s_alone = Work.Alone;
    private bool Ready(int l, int i, int j, bool now, out Square square)
    {
        square = null!; if (s_alone && !now) { if (!_squares.ContainsKey((l, i, j)) && (l < Levels - 1 || _loading) && _left-- <= 0) return false; now = true; }
        var task = Get(l, i, j, now || l == Levels - 1); if (l == Levels - 1 || now) task.Wait(); if (!task.IsCompletedSuccessfully) return false; square = task.Result; return true;
    }

    // Choose the squares for an eye. A square splits when all four quarters are there, or now if the picture must be complete.
    private void Choose(Vector3 eye, bool now, Scene? scene)
    {
        _shown.Clear(); float size = Finest * (1 << Levels - 1) * Side; int x = (int)MathF.Floor((eye.X + origin.X) / size), z = (int)MathF.Floor((eye.Z + origin.Z) / size);
        var want = new List<(int, int, int)>(); for (int j = z - 4; j <= z + 4; j++) for (int i = x - 4; i <= x + 4; i++) want.Add((Levels - 1, i, j));
        while (want.Count > 0)
        {
            if (now) Parallel.ForEach(want.Where(k => !_squares.ContainsKey(k)).ToArray(), k => Get(k.Item1, k.Item2, k.Item3, true)); var next = new List<(int, int, int)>();
            foreach (var (l, i, j) in want)
            {
                if (!Ready(l, i, j, now, out var square)) continue; if (scene != null && !Geometry.Visible(square.Low, square.High, scene.ViewProjection)) continue;
                if (l > 0 && Vector3.Distance(Vector3.Clamp(eye, square.Low, square.High), eye) < Reach * Finest * (1 << l - 1))
                {
                    bool there = true; for (int c = 0; c < 4; c++) there &= now || Ready(l - 1, i * 2 + (c & 1), j * 2 + (c >> 1), false, out _);
                    if (there) { for (int c = 0; c < 4; c++) next.Add((l - 1, i * 2 + (c & 1), j * 2 + (c >> 1))); continue; }
                }
                _shown.Add((l, i, j));
            }
            want = next;
        }
    }

    private void Prepare() => _look ??= Rock(origin, Reach);
    /// <summary>The rock and snow of the range for a chapter with this origin. The uv of a mesh say how open a place is and how far it stands out.</summary>
    public static ShaderMaterial Rock(Vector3 origin, float reach = 230) => Stock.Of("land").Surface("land_range").CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f)).With("cdhome", new Vector4(origin, Range.Snowline)).With("cdspan", new Vector4(reach * 10, 0, 0, 0)).With("cdcliff", Matter.Pictures("slate").Facts).With("cdsnow", Matter.Pictures("glacier").Facts);

    public override void Lay(World world, Level level) { if (walked == null) level.GroundDrawn = true; }
    // The mountains of the last level. Whoever falls comes back below the same ones, and need not wait for them again.
    private static (object Which, ConcurrentDictionary<(int, int, int), Task<Square>> Squares, Batch[]? Casters, ShaderMaterial Look)? s_last;
    public override IEnumerable<float> Load(World world)
    {
        object which = (world.Chapter.Number, Stock.Of("land"), origin, walked, wide, camp, sink); if (s_last is { } last && last.Which.Equals(which)) (_squares, _casters, _look) = (last.Squares, last.Casters, last.Look);
        Prepare(); yield return .1f; foreach (float done in RangeLight.Steps()) yield return .1f + .2f * done; var eye = world.Beat.Feet + new Vector3(0, 20, 0);
        // One thread builds a few squares at a time, so that the page of the notebook goes on moving.
        if (s_alone) for (int built = 0; !Whole(eye); built++) yield return .3f + .5f * built / (built + 60f);
        Choose(eye, true, null); yield return .8f; if (wide && _casters == null) foreach (float done in Cast()) yield return .8f + .2f * done; if (s_last == null) Stock.Passing(() => s_last = null); s_last = (which, _squares, _casters, _look!); yield return 1;
    }

    // Coarse land for the sun alone, a little below what is drawn.
    private IEnumerable<float> Cast()
    {
        const int Level = 3; float size = Finest * (1 << Level) * Side; var list = new List<(int I, int J)>(); for (int j = (int)(-33000 / size); j <= 0; j++) for (int i = (int)(-26000 / size); i <= (int)(28000 / size); i++) list.Add((i, j));
        // What is as flat as the plateau throws no shadow.
        bool Rises((int I, int J) k) { var (low, most) = (float.MaxValue, float.MinValue); for (int b = -1; b <= 17; b++) for (int a = -1; a <= 17; a++) { float h = High((k.I + a / 16f) * size, (k.J + b / 16f) * size); (low, most) = (MathF.Min(low, h), MathF.Max(most, h)); } return most - low > 60; }
        list.RemoveAll(k => !Rises(k));
        var made = new Batch[list.Count]; foreach (float done in Work.Steps(list, k => { var mesh = Lean(new Mesh(Points(Level, k.I, k.J, out _, out _), Order) { Material = new PbrMaterial(Vector4.One, 0, 1) }, Level, k.I, k.J); return new Batch(mesh, [new(Matrix4x4.CreateTranslation(Corner(Level, k.I, k.J) - new Vector3(0, 10, 0)), Vector4.One)]) { Passes = RenderPass.Shadow, StaticTransforms = true, Id = "land shadow" }; }, made)) yield return done; _casters = made;
    }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        // Behind canvas, and in snow that hides them to the last hundredth, they cost nothing.
        if (world.Air.Deep > .5f || Gale.Thick(world.Air, .6f) > .0025f) return;
        Prepare(); _left = 1; Choose(sight.Eye, sight.Blend == 1, scene); foreach (var (l, i, j) in _shown) scene.Batches.Add(_squares[(l, i, j)].Result.Batch[0]);
        if (wide && world.Air.Deep < .5f) { if (_casters == null) foreach (float _ in Cast()) { } int first = scene.Batches.Count; scene.Batches.AddRange(_casters!); Thrift.Keep(scene, first); scene.SunShadows = new SunShadows { ReuseTiles = true, LayeredDepth = false, Distance = 24000, Resolution = 2048, CasterReach = 9000, SplitBlend = .8f, Softness = .5f, ContactLength = 0 }; }
        // The highest quarter stands in cloud. Blown snow hides the clouds with the mountains, or these would be a grey shape before a clear sky.
        if (camp && world.Air.Deep < .5f && scene.Atmosphere is { } air && 1 - Gale.Thick(world.Air, .6f) / .0011f is > .02f and var clear) scene.Atmosphere = air with { Clouds = new CloudLayer { Coverage = .58f, Base = 3500, Thickness = 1900, Density = MathF.Max(1e-6f, .006f * MathF.Min(1, clear * 1.6f) * Range.Smooth(.05f, .2f, world.Air.Cloud)), FeatureSize = 3400, Towers = .7f, Shadow = .3f } };
        if (_squares.Count > 1400) Forget(sight.Eye);
    }
    // Let go of what lies far behind.
    private void Forget(Vector3 eye) { foreach (var (key, task) in _squares) if (key.Item1 < Levels - 1 && task.IsCompletedSuccessfully) { var s = task.Result; if (Vector3.Distance(Vector3.Clamp(eye, s.Low, s.High), eye) > 2.5f * Reach * Finest * (1 << key.Item1)) _squares.TryRemove(key, out _); } }
}
