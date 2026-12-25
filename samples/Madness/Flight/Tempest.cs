using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The gale of chapter 5, which one can read. The cloud has dark cores full of ice and pale lanes between them. Below it black rocks stand in the blown
/// snow, with a way between them for whoever stays low. It leads from the evening into the dark, and behind it there is light.
/// </summary>
internal sealed class Tempest : Place
{
    /// <summary>Where the gale begins and ends on the way north.</summary>
    public const float First = -2250, End = -3950;
    private const float Floor = 480, Roof = 2300;

    // ---- The cloud

    /// <summary>How deep a point is in the storm, whatever it meets there, from 0 to 1.</summary>
    public static float Inside(Vector3 p) => Range.Smooth(First + 350, First - 350, p.Z) * Range.Smooth(End - 350, End + 350, p.Z);
    /// <summary>How far the evening has gone out, from 0 to 1: with every kilometre it is darker, there is one darkest place late in the storm, and right behind it everything opens.</summary>
    public static float Night(Vector3 p) => Range.Smooth(First + 900, -3300, p.Z) * Range.Smooth(End - 300, End + 100, p.Z);
    /// <summary>At the darkest place the storm holds its breath: a hollow without cores and without a push, some seconds wide.</summary>
    public static float Still(Vector3 p) => Range.Smooth(-3360, -3460, p.Z) * Range.Smooth(-3880, -3780, p.Z) * Range.Smooth(Floor, Floor + 160, p.Y);
    /// <summary>How thick the cloud is at a point, from 0 in a lane to 1 in the middle of a core. The hollow at the darkest place is felt, but not <paramref name="seen"/>: the cloud stays closed.</summary>
    public static float Thick(Vector3 p, bool seen = false)
    {
        float inside = Inside(p) * (1 - (seen ? 0 : .75f * Still(p))) * Range.Smooth(Floor, Floor + 260, p.Y) * Range.Smooth(Roof, Roof - 300, p.Y); if (inside <= 0) return 0;
        // Cores stand like pillars that lean with the wind. A lane between them is as wide as three planes, and never straight.
        float x = p.X - .35f * p.Y, large = Aloft.Noise(x / 330, 3, p.Z / 430), small = Aloft.Noise(x / 120, p.Y / 260, p.Z / 150); return inside * Math.Clamp(.46f + large * .95f + small * .28f, 0, 1);
    }
    /// <summary>A core throws a plane about and presses it down.</summary>
    public static Vector3 Push(int tick, Vector3 at, Vector3 wind)
    {
        float core = MathF.Max(0, Thick(at) - .5f) * 2; if (core <= 0) return wind; float beat = Aloft.Noise(tick / 47f, at.Z / 300, 5), side = Aloft.Noise(tick / 61f, 9, at.X / 300); return wind + new Vector3(side * 13 * core, (-5 + 13 * beat) * core, 0);
    }

    // ---- The rocks

    private readonly record struct Stone(Vector3 At, float Wide, float High, float Turn, int Shape);
    private static float Hash(int i, int k) => Masonry.Hash(i, k, 5150);
    /// <summary>The middle of the way between the rocks.</summary>
    public static float Way(float z) => -520 + 330 * Aloft.Noise(z / 1250, 2, 8) + 150 * Aloft.Noise(z / 520, 6, 3);
    private static readonly Lazy<Stone[]> Stones = new(() =>
    {
        var all = new List<Stone>(); int n = 0; for (float z = First - 500; z > End + 100; z -= 270)
        {
            // One close to the way on alternate sides, and others behind it that hide where it goes on.
            for (int k = -4; k <= 4; k++)
            {
                n++; if (k == 0) continue; bool near = Math.Abs(k) == 1; if (!near && Hash(n, 1) < .35f || near && Hash(n, 2) < .22f) continue; float high = (near ? 130 : 160) + 210 * Hash(n, 3) * Hash(n, 4), wide = high * (.75f + .6f * Hash(n, 5)), at = z + (Hash(n, 6) - .5f) * 190;
                float x = Way(at) + MathF.Sign(k) * (wide * .5f + 52 + 54 * Hash(n, 7) + (Math.Abs(k) - 1) * 250); all.Add(new(new(x, 0, at), wide, high, Hash(n, 8) * MathF.Tau, n % 6));
            }
        }
        return [.. all];
    });
    private Stone[] _stones = [];

    // How high the rock is at a place, both as a share of its size. A crag is a tilted slab: a long crest that is broken by notches, a steep side below it and
    // a side that falls away in ledges, with gullies that run down from the notches.
    private static float Rise(int shape, float x, float z)
    {
        float seed = shape * 17.3f, bend = .13f * Aloft.Noise(x * 2.2f, seed, 1), tilt = .10f * Aloft.Noise(seed, 7, 3), c = z - bend - tilt; bool steep = c < 0;
        float along = MathF.Abs(x) / .56f; if (along >= 1.15f) return -.1f; float notch = MathF.Abs(Aloft.Noise(x * 5.5f + seed, 2, 6)), tooth = Aloft.Noise(x * 15 + seed, 5, 2);
        float crest = (.80f + .36f * Aloft.Noise(x * 2.4f + seed, 3, 9) - .20f * MathF.Pow(1 - MathF.Min(1, notch * 4), 2) + .06f * tooth) * MathF.Pow(MathF.Max(0, 1 - along * along * .84f), .7f);
        float gully = MathF.Abs(Aloft.Noise(x * 5 + seed, 8, c * 1.6f)), rib = MathF.Abs(Aloft.Noise(x * 12 + seed, 4, c * 4)), wide = (steep ? .23f : .47f) * (.8f + .5f * Aloft.Noise(x * 3, seed, 4)) * (1 - .35f * along) - .06f * (1 - MathF.Min(1, gully * 4)) + .05f * rib;
        float down = MathF.Abs(c) / MathF.Max(.05f, wide), h = crest * (1 - MathF.Pow(MathF.Min(down, 1.4f), steep ? 1.5f : .95f)); if (h < -.06f) return -.1f;
        // Beds of uneven thickness break back into ledges, less on the crest and not at the same height all around.
        float warp = .6f * Aloft.Noise(x * 3, 6, z * 3 + seed) + x * 1.4f, k = h * 9 + warp, whole = MathF.Floor(k), part = k - whole, bite = .35f + .5f * Masonry.Hash((int)whole, shape, 77); h = h * (1 - bite) + bite * (whole + MathF.Pow(part, 4) - warp) / 9;
        return h + .016f * Aloft.Noise(x * 24, 3, z * 24 + seed) + .007f * Aloft.Noise(x * 55, 5, z * 55 + seed);
    }

    /// <summary>Whether a point is inside a rock.</summary>
    public bool Within(Vector3 p)
    {
        foreach (var s in _stones) { float x = p.X - s.At.X, z = p.Z - s.At.Z, y = (p.Y - s.At.Y) / s.High; if (y > 1 || MathF.Abs(x) > s.Wide * .7f || MathF.Abs(z) > s.Wide * .7f) continue; var (sin, cos) = Exact.SinCos(-s.Turn); if (y < Rise(s.Shape, (x * cos + z * sin) / s.Wide, (z * cos - x * sin) / s.Wide)) return true; }
        return false;
    }

    public static Tempest Of(World world) => (Tempest)world.Level.Places.First(p => p is Tempest);
    public override void Lay(World world, Level level) { _stones = [.. Stones.Value.Select(s => s with { At = level.On(s.At.X, s.At.Z) - new Vector3(0, s.High * .06f, 0) })]; _lies = [.. Stones.Value.Select(s => Lie(level, s))]; }

    // ---- The picture

    private const int Shapes = 6; private readonly Mesh?[,] _looks = new Mesh?[Shapes, 2]; private readonly PuffField _cloud = new(3200, new() { Erosion = .18f, Translucency = .35f, Billows = 2.2f });
    public override IEnumerable<float> Load(World world) { for (int i = 0; i < Shapes * 2; i++) { Look(i / 2, i % 2); yield return (i + 1f) / (Shapes * 2 + 1); } Tail(); yield return 1; }
    private Mesh Look(int shape, int level)
    {
        if (_looks[shape, level] is { } ready) return ready; int n = level == 0 ? 220 : 72; var points = new Vertex[(n + 1) * (n + 1)]; var order = new List<uint>(n * n * 4); var high = new float[n + 1, n + 1]; float At(int k) => (k / (float)n - .5f) * 1.36f;
        for (int i = 0; i <= n; i++) for (int j = 0; j <= n; j++) high[i, j] = Rise(shape, At(i), At(j));
        // The normals and the metres of the shader are those of a rock of middle size.
        const float Tall = 230, Broad = 220; float cell = 1.36f * Broad / n; int span = Math.Max(1, n / 40); float H(int i, int j) => high[Math.Clamp(i, 0, n), Math.Clamp(j, 0, n)] * Tall;
        for (int i = 0; i <= n; i++) for (int j = 0; j <= n; j++)
        {
            float h = H(i, j); var normal = Vector3.Normalize(new Vector3(H(i - 1, j) - H(i + 1, j), 2 * cell, H(i, j - 1) - H(i, j + 1))); float around = (H(i - span, j) + H(i + span, j) + H(i, j - span) + H(i, j + span)) / 4, open = Math.Clamp(.85f + (h - around) * .03f, .25f, 1), hollow = Math.Clamp((around - h) * .05f, 0, .3f);
            points[i * (n + 1) + j] = new(new(At(i), h / Tall, At(j)), normal, new(Math.Clamp(.45f + .5f * Aloft.Noise(h / 15, shape, i * .02f), 0, 1), Math.Clamp((normal.Y - .46f + hollow) * 2.8f, 0, 1), open, 1), new((At(i) + At(j)) * Broad, h)); if (i == n || j == n) continue;
            uint o = (uint)(i * (n + 1) + j), w = (uint)n + 1; if (MathF.Max(MathF.Max(high[i, j], high[i + 1, j]), MathF.Max(high[i, j + 1], high[i + 1, j + 1])) > -.05f) order.AddRange([o, o + 1, o + w + 1, o, o + w + 1, o + w]);
        }
        return _looks[shape, level] = new Mesh(points, [.. order]) { Shading = Cliffs.Look() }.Drawn();
    }
    // The snow that has settled behind a rock, out of the wind: a long tail with a sharp crest, bright toward the wind and dim on the other side. As a share of the
    // size of the rock, with the way of the wind along x.
    private Mesh? _tail; private Matrix4x4[] _lies = []; private static readonly Vector2 Blows = Vector2.Normalize(new(24, 11));
    private static float Heap(float x, float w)
    {
        float t = (x + .25f) / 2.9f; if (t is <= 0 or >= 1) return -.02f; float bend = .10f * Aloft.Noise(x * 1.3f, 4, 2) * x, wide = .40f * MathF.Pow(1 - t, .7f) * MathF.Min(1, t * 6) + .015f, side = (w - bend) / wide, off = MathF.Abs(side); if (off >= 1) return -.02f;
        float crest = .23f * MathF.Exp(-1.5f * MathF.Max(0, x)) + .034f * (1 - t); crest *= Range.Smooth(0, .22f, t); return crest * MathF.Pow(1 - off, side > 0 ? 1.5f : 1.05f) * (1 + .22f * Aloft.Noise(x * 9, 2, w * 5)) + .006f * Aloft.Noise(x * 5, 8, w * 46) * (1 - off) - .002f;
    }
    private Mesh Tail()
    {
        if (_tail != null) return _tail; const int N = 150, M = 56; const float Tall = 230, Broad = 220; var points = new Vertex[(N + 1) * (M + 1)]; var order = new List<uint>(); float X(int i) => -.25f + 2.9f * i / N; float W(int j) => (j / (float)M - .5f) * 1.0f;
        for (int i = 0; i <= N; i++) for (int j = 0; j <= M; j++)
        {
            float h = Heap(X(i), W(j)); var normal = Vector3.Normalize(new((Heap(X(i) - .02f, W(j)) - Heap(X(i) + .02f, W(j))) * Tall / (.04f * Broad), 1, (Heap(X(i), W(j) - .018f) - Heap(X(i), W(j) + .018f)) * Tall / (.036f * Broad)));
            // Behind the crest and close to the rock less of the sky is seen.
            float open = Math.Clamp(1 - .45f * MathF.Max(0, normal.Z) - .35f * MathF.Exp(-3 * MathF.Max(0, X(i))), .3f, 1); points[i * (M + 1) + j] = new(new(X(i), h, W(j)), normal, new(.5f, 1, open, 1), new((X(i) + W(j)) * Broad, h * Tall)); if (i == N || j == M) continue;
            uint o = (uint)(i * (M + 1) + j), w = M + 1; if (MathF.Max(MathF.Max(Heap(X(i), W(j)), Heap(X(i + 1), W(j))), MathF.Max(Heap(X(i), W(j + 1)), Heap(X(i + 1), W(j + 1)))) > -.001f) order.AddRange([o, o + 1, o + w + 1, o, o + w + 1, o + w]);
        }
        return _tail = new(points, [.. order]) { Shading = Cliffs.Look() };
    }
    // Each tail lies on the slope that it finds.
    private static Matrix4x4 Lie(Level level, Stone s)
    {
        var foot = level.On(s.At.X, s.At.Z); float d = s.Wide * 1.4f, gx = (level.On(s.At.X + d, s.At.Z).Y - level.On(s.At.X - d * .2f, s.At.Z).Y) / (d * 1.2f), gz = (level.On(s.At.X, s.At.Z + d).Y - level.On(s.At.X, s.At.Z - d * .2f).Y) / (d * 1.2f);
        return Matrix4x4.CreateScale(s.Wide, s.High, s.Wide) * Matrix4x4.CreateRotationY(-MathF.Atan2(Blows.Y, Blows.X)) * new Matrix4x4(1, gx, 0, 0, 0, 1, 0, 0, 0, gz, 1, 0, 0, 0, 0, 1) * Matrix4x4.CreateTranslation(foot);
    }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        var eye = sight.Eye; if (eye.Z > First + 3500 || eye.Z < End - 2500) return;
        foreach (var group in _stones.Where(s => Vector2.Distance(new(s.At.X, s.At.Z), new(eye.X, eye.Z)) < 3800).GroupBy(s => (s.Shape, Far: Vector3.Distance(s.At, eye) > 700 ? 1 : 0)))
            scene.Batches.Add(new(Look(group.Key.Shape, group.Key.Far), [.. group.Select(s => new Instance(Matrix4x4.CreateScale(s.Wide, s.High, s.Wide) * Matrix4x4.CreateRotationY(s.Turn) * Matrix4x4.CreateTranslation(s.At), Vector4.One))]) { Id = "tempest rocks" });
        var tails = new List<Instance>(); for (int i = 0; i < _stones.Length; i++) if (Vector2.Distance(new(_stones[i].At.X, _stones[i].At.Z), new(eye.X, eye.Z)) < 3800) tails.Add(new(_lies[i], Vector4.One)); if (tails.Count > 0) scene.Batches.Add(new(Tail(), [.. tails]) { Id = "tempest tails" });
        // The shadows of the rocks lie across the snow, as far as one sees from the plane.
        if (world.Role is Fly && scene.SunShadows is { } sun) scene.SunShadows = sun with { Distance = 4200, CasterReach = 1600, SplitBlend = .95f, ContactLength = 0 };
        if (scene.Lighting is not { } light) return; _cloud.Clear(); float now = light.EyeTime.W, night = Night(eye); Bank(230, 0, 1900, 4, 1); Bank(560, 1150, 5600, 4, 2.3f);
        // From outside the gale is a wall, black and closed up to the sky. Close to it one sees that it has gaps.
        float Wall(float z, float front) => Range.Smooth(front + 250, front - 250, z) * Range.Smooth(front - 1900, front - 1000, z) * Range.Smooth(front + 250, front + 900, eye.Z);
        float Shade(float z, float front) => z < front + 900 && z > front - 1900 ? Range.Smooth(front + 250, front + 900, eye.Z) : 0;
        // A puff stands on each place of a grid where the cloud is thick. The grid stays where it is, so nothing swims when the plane moves. Far away larger ones do.
        void Bank(float cell, float from, float to, int layers, float grown)
        {
            int x0 = (int)MathF.Floor((eye.X - to) / cell), z0 = (int)MathF.Floor((eye.Z - to) / cell), many = (int)(2 * to / cell) + 1;
            for (int j = 0; j <= many; j++) for (int i = 0; i <= many; i++) for (int k = 0; k < layers; k++)
            {
                int cx = x0 + i, cz = z0 + j, id = cx * 7919 + cz * 104729 + k * 31 + layers * 977; var at = new Vector3((cx + Hash(id, 21)) * cell, from == 0 ? 740 + k * 350 + 220 * Hash(id, 22) : 820 + k * 480 + 260 * Hash(id, 22), (cz + Hash(id, 23)) * cell); float far = Vector3.Distance(at, eye); if (far < from || far > to) continue; float d = Thick(at, true); if (k == 0) d = MathF.Max(d, .54f * Inside(at)); float wall = Wall(at.Z, First); d = MathF.Max(d, (.80f + .20f * Hash(id, 27)) * wall); if (d < .36f) continue;
                float size = (430 + 270 * Hash(id, 24)) * grown, cover = Math.Clamp((d - .36f) * 2.8f, 0, .95f) * Math.Clamp((to - far) / (to * .25f), 0, 1) * (from > 0 ? Math.Clamp((far - from) / 300, 0, 1) : Math.Clamp((far - size * .30f) / (size * .4f), 0, 1)); if (cover < .03f) continue;
                _cloud.Add(new(at, size, Vector3.Lerp(Vector3.Lerp(new(.66f, .64f, .66f), new(.10f, .10f, .12f), night), new(.020f, .024f, .032f), Math.Clamp(MathF.Max((d - .42f) * 2.7f, (.72f + .28f * Hash(id, 28)) * Shade(at.Z, First)), 0, 1)), cover, Hash(id, 25), Wear: .15f, Start: now - 20 - 9 * Hash(id, 26), Height: size * .8f));
            }
        }
        _cloud.Draw(scene);
    }
}
