using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The last room of the maze, long and low. All the paper that was ever carried out of Lake's camp lies on its floor in rows, the written side up, for somebody who
/// cannot read has understood that there is a right side. While one looks elsewhere a sheet is turned round. On its back are pricked dots, and whoever has come
/// through the maze can read them: two. When all have been turned, one more lies before the door, where none was, and says three.
/// Two are still missing at the end of the first row, and what is to be laid lies beside it in a neat pile, with a green stone on it so that no wind takes it.
/// </summary>
internal sealed class Rows : Place
{
    /// <summary>The middle of the floor between the two doors. The rows go on to the west, further than the light.</summary>
    public static readonly Vector3 Aisle = new(0, 0, -29);
    private static readonly Vector3 Beside = Aisle + new Vector3(6.0f, .002f, -1.54f);
    private sealed class Leaf(Vector3 at, int kind) { public Vector3 At { get; } = at; public int Kind { get; } = kind; public int Dots = 2; public bool Asked, Turned, Late; }
    private readonly List<Leaf> _leaves = []; private int _first, _second, _third, _hush, _heard; private Leaf? _held;

    public Rows()
    {
        // Three rows to each side of the way. Before the door to the next room the floor is free.
        for (int x = 0; x < 46; x++) for (int row = 0; row < 6; row++)
        {
            var at = new Vector3(5.4f - x * .60f, 0, Aisle.Z + (row < 3 ? row - 3.35f : row - 1.65f) * .46f); if (at.Z < Aisle.Z && Abs(at.X) < 1.35f) continue; int seed = x * 6 + row; _leaves.Add(new(at, seed * 7 % 5 is 0 ? 1 : seed * 11 % 7 is 0 ? 2 : seed * 13 % 9 is 1 ? 3 : seed * 5 % 8 is 3 ? 4 : 0) { Late = row == 0 && x < 2 });
        }
        int Near(float x, float z) => Enumerable.Range(0, _leaves.Count).MinBy(i => Vector3.Distance(_leaves[i].At, new(x, 0, z)));
        // What the hands take is flat and whole.
        int Lying(float x, float z, int kind) { int i = Near(x, z); _leaves[i] = new(_leaves[i].At, kind); return i; }
        _first = Lying(4.2f, Aisle.Z + .7f, 1); _second = Lying(2.4f, Aisle.Z - .7f, 0); _third = Lying(-4.4f, Aisle.Z + .7f, 0); _leaves.Add(new(new(.05f, 0, Aisle.Z - 1.15f), 0) { Dots = 3, Late = true });
    }

    public override void Lay(World world, Level level) { (_hush, _heard, _held) = (0, 0, null); bool all = world.Beat.Name is not ("coming" or "rebellion" or "maze"); foreach (var leaf in _leaves) leaf.Asked = leaf.Turned = all; }

    /// <summary>What hands can do here: 0 the sheet that lies like all the others, 1 and 2 those that were turned.</summary>
    public Handle Take(int which)
    {
        int i = which == 0 ? _first : which == 1 ? _second : _third; var leaf = _leaves[i];
        return new($"leaf-{which}", leaf.At + new Vector3(0, .06f, 0), which == 0 ? "Pick up the paper" : "Pick up what was turned", w =>
        {
            _held = leaf; w.Say("page", leaf.At, Vector3.UnitY, .7f, "hero"); w.Be(new Examine(leaf.At + new Vector3(0, .03f, 0), (scene, at) => One(scene, leaf, Matrix4x4.CreateRotationX(PI / 2) * at), which == 0 ? null : -Vector3.UnitZ, null, .19f));
        }) { Hold = .4f, Reach = 2.8f, Grip = "take", When = w => which == 0 || leaf.Turned };
    }
    /// <summary>One is turned round as soon as nobody looks: 1 or 2, or all of them with 3.</summary>
    public void Turn(int which) { foreach (int i in which switch { 1 => [_second], 2 => [_third], _ => Enumerable.Range(0, _leaves.Count) }) _leaves[i].Asked = true; _heard = 0; }
    public bool Turned(int which) => which switch { 1 => _leaves[_second].Turned, 2 => _leaves[_third].Turned, _ => _leaves.All(l => l.Turned) };

    public override void Tick(World world)
    {
        // Whoever holds a sheet before his eyes does not see the floor.
        var hero = world.Hero; bool reads = world.Role is Examine; if (!reads) _held = null; if (_hush > 0) _hush--;
        foreach (var leaf in _leaves)
        {
            if (!leaf.Asked || leaf.Turned || leaf == _held) continue; var to = leaf.At - hero.Eye; float far = Exact.Length(to); if (!reads && Vector3.Dot(to, hero.Forward) > .35f * far) continue;
            leaf.Turned = true; if (_hush == 0 && _heard < 9) { _heard++; _hush = 9; world.Say("leaf", leaf.At, Vector3.UnitY, .8f, "rows"); }
        }
    }

    // ---- How it looks

    private const int Kinds = 5; private const float Wide = .20f, Long = .26f; private Mesh? _pile, _stone;
    private readonly Mesh?[] _paper = new Mesh?[Kinds * 2], _near = new Mesh?[4], _ink = new Mesh?[Kinds], _dots = new Mesh?[Kinds + 1];
    // Each has been folded in four for a pocket. Kind 2 has rolled itself up at one side, 3 has lost a corner, and 4 lifts one. Turned round they lift the other way.
    private static float Curl(int kind, float x, float z, bool back = false)
    {
        float bend = kind switch { 2 => 6 * Pow(Max(0, x - .025f), 2), 3 => 2.2f * Pow(Max(0, x + z * .4f - .05f), 2), 4 => 4.2f * Pow(Max(0, .7f * (x - z) - .066f), 2), _ => 0 };
        return .003f + .0022f * (Min(1, Abs(z) / .05f) + Min(1, Abs(x) / .04f)) + .10f * x * x + (back ? -bend : bend);
    }
    // Where the corner of kind 3 was torn off.
    private static float Torn(float x, float z) => .6f * z - .8f * x - .098f - .006f * Sin(z * 160) - .004f * Sin(x * 390);
    public override IEnumerable<float> Load(World world)
    {
        // The two sides are two meshes, for from far away nobody could tell which of them lies on top.
        const int N = 12; for (int kind = 0; kind < Kinds; kind++)
        {
            for (int face = 0; face < 2; face++)
            {
                var v = new List<Vertex>(); var ids = new List<uint>(); bool back = face == 1; for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
                {
                    // Every small field has its own corners, so that a fold stays sharp.
                    uint o = (uint)v.Count; float mx = ((i + .5f) / N - .5f) * Wide, mz = ((j + .5f) / N - .5f) * Long;
                    for (int c = 0; c < 4; c++)
                    {
                        float x = ((i + c % 2) / (float)N - .5f) * Wide, z = ((j + c / 2) / (float)N - .5f) * Long; if (kind == 3 && Torn(x, z) is > 0 and var over) (x, z) = (x + .8f * over, z - .6f * over);
                        const float E = .002f; float nx = x + (mx - x) * .25f, nz = z + (mz - z) * .25f; var n = Vector3.Normalize(new(Curl(kind, nx - E, nz, back) - Curl(kind, nx + E, nz, back), 2 * E, Curl(kind, nx, nz - E, back) - Curl(kind, nx, nz + E, back)));
                        v.Add(new(new(x, Curl(kind, x, z, back) - face * .0006f, z), back ? -n : n, Vector4.One, new(x / Wide + .5f, z / Long + .5f)));
                    }
                    ids.AddRange(face == 0 ? [o, o + 2, o + 1, o + 1, o + 2, o + 3] : [o, o + 1, o + 2, o + 1, o + 3, o + 2]);
                }
                // Only kinds 0 and 1 come into his hands.
                if (kind < 2) _near[kind * 2 + face] = new([.. v], [.. ids]); _paper[kind * 2 + face] = new Mesh([.. v], [.. ids]) { Shading = Leafy(Quaternion.CreateFromAxisAngle(Vector3.UnitY, PI / 2) * (back ? Quaternion.CreateFromAxisAngle(Vector3.UnitZ, PI) : Quaternion.Identity), 41 + kind) }.Drawn();
            }
            yield return .16f * (kind + .4f); _ink[kind] = Written(kind).Drawn(); yield return .16f * (kind + 1);
        }
        for (int k = 0; k <= Kinds; k++) { int number = k == Kinds ? 3 : 2; var (p, q) = (new List<Vertex>(), new List<uint>()); for (int i = 0; i < number; i++) { var (s, c) = SinCos(i * Tau / number); Disc(p, q, k % Kinds, new(s * .038f, 0, -c * .038f), .0085f); } _dots[k] = new Mesh([.. p], [.. q]) { Material = new PbrMaterial(new(.012f, .011f, .010f, 1), 0, .8f) }.Drawn(); }
        yield return .9f; _pile = Pile().Drawn(); _stone = Star().Drawn(); yield return 1;
    }
    // The paper of every other loose leaf of this game, without what is drawn on those. Light comes through one that is held before a lit floor.
    private ShaderMaterial? _leafy, _shines;
    private ShaderMaterial Leafy(Quaternion lies, int seed, bool held = false)
    {
        ShaderMaterial Make(Vector3 through) => Stock.Core.Surface("story_paper").CreateMaterial(new PbrMaterial(Vector4.One, 0, .85f, Emissive: through)).With("marks", new TextureMap(new Atlas(4, 4, new byte[64]))).With("pick", default(Vector4)).With("written", new Vector4(1.1f, 1, 0, 0));
        var q = lies.W < 0 ? -lies : lies; return (held ? _shines ??= Make(new(.055f, .040f, .022f)) : _leafy ??= Make(default)).With("leaf", new Vector4(3000 + seed, .35f, 0, 1)).With("lies", new Vector4(q.X, q.Y, q.Z, 0));
    }
    // Many sheets, edge on edge. A man would not lay them like this.
    private static Mesh Pile()
    {
        var v = new List<Vertex>(); var ids = new List<uint>(); var random = new Mason(611); for (int k = 0; k < 20; k++)
        {
            float y = k * .0022f, high = .0020f, dx = (random.Next() - .5f) * .0016f, dz = (random.Next() - .5f) * .0016f, old = .55f + .4f * random.Next(); var tone = new Vector4(old, old * .95f, old * .86f, 1);
            void Side(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { uint o = (uint)v.Count; var n = Vector3.Normalize(Vector3.Cross(b - a, d - a)); foreach (var p in (Vector3[])[a, b, c, d]) v.Add(new(p + new Vector3(dx, 0, dz), n, tone, default)); ids.AddRange([o, o + 1, o + 2, o, o + 2, o + 3]); }
            const float X = Wide / 2, Z = Long / 2; float t = y + high; Side(new(-X, y, Z), new(X, y, Z), new(X, t, Z), new(-X, t, Z)); Side(new(X, y, -Z), new(-X, y, -Z), new(-X, t, -Z), new(X, t, -Z)); Side(new(X, y, Z), new(X, y, -Z), new(X, t, -Z), new(X, t, Z)); Side(new(-X, y, -Z), new(-X, y, Z), new(-X, t, Z), new(-X, t, -Z)); Side(new(-X, t, Z), new(X, t, Z), new(X, t, -Z), new(-X, t, -Z));
        }
        return new([.. v], [.. ids]) { Material = new PbrMaterial(new(.50f, .46f, .36f, 1), 0, .9f) };
    }
    private const float Heap = 40 * .0011f;
    // One of the green stones from Lake's camp, rubbed round.
    private static Mesh Star()
    {
        var v = new List<Vertex>(); var ids = new List<uint>(); const int Rings = 6, N = 60; for (int ring = 0; ring <= Rings; ring++) for (int k = 0; k < N; k++)
        {
            float a = k * Tau / N, part = Tau / 5, off = Abs(a - Round(a / part) * part) / (part / 2), rim = 1 / ((1 - off) / .066f + off / .036f), t = ring / (float)Rings, u = Sin(t * PI / 2); var (s, c) = SinCos(a); float r = rim * u, y = .019f * Pow(Cos(t * PI / 2), .45f) * (1 - .25f * u);
            float cloud = .75f + .35f * SeededNoise.Fractal(new Vector3(s * r, y, c * r) * 60, 3, 77); v.Add(new(new(s * r, y, c * r), Vector3.Normalize(new(s * t * t * t, 1 - t * t * t * .9f, c * t * t * t)), new(cloud, cloud, cloud, 1), default)); if (ring == Rings) continue;
            uint o = (uint)(ring * N + k), next = (uint)(ring * N + (k + 1) % N); ids.AddRange([o, o + N, next + N, o, next + N, next]);
        }
        return new([.. v], [.. ids]) { Material = new PbrMaterial(new(.105f, .140f, .112f, 1), 0, .36f) };
    }
    // A dot on the back, burnt or pressed into it.
    private static void Disc(List<Vertex> v, List<uint> ids, int kind, Vector3 at, float size)
    {
        uint first = (uint)v.Count; const int N = 12; for (int k = 0; k <= N; k++) { var (s, c) = SinCos(k * Tau / N); var p = k == N ? at : at + new Vector3(s, 0, c) * size * (1 + .12f * Sin(k * 5.3f)); v.Add(new(p with { Y = Curl(kind, p.X, p.Z, true) - .0018f }, -Vector3.UnitY, Vector4.One, default)); }
        for (uint k = 0; k < N; k++) ids.AddRange([first + N, first + (k + 1) % N, first + k]);
    }
    // Lines of a hand that was in a hurry, a drawing of the thing from the cave with lines below it, or columns of figures.
    private static Mesh Written(int kind)
    {
        var v = new List<Vertex>(); var ids = new List<uint>(); var random = new Mason(3100 + kind);
        void Stroke(Vector2 a, Vector2 b, float thick)
        {
            var way = b - a; if (way.LengthSquared() < 1e-9f || kind == 3 && Torn(a.X, a.Y) > -.004f) return; var side = Vector2.Normalize(new(-way.Y, way.X)) * thick / 2; uint o = (uint)v.Count; foreach (var p in (Vector2[])[a - side, a + side, b + side, b - side]) v.Add(new(new(p.X, Curl(kind, p.X, p.Y) + .0012f, p.Y), Vector3.UnitY, Vector4.One, default)); ids.AddRange([o, o + 1, o + 2, o, o + 2, o + 3]);
        }
        void Word(float x, float z, float wide) { var last = new Vector2(x, z); int n = Math.Max(2, (int)(wide / .0017f)); for (int k = 1; k <= n; k++) { var to = new Vector2(x + wide * k / n, z + (k % 2 == 0 ? .0011f : -.0013f) * (.6f + random.Next()) - (random.Next() > .86f ? .0024f : 0)); Stroke(last, to, .00075f); last = to; } }
        void Lines(float from, float to) { for (float z = from; z < to; z += .0112f) { float end = random.Next() > .85f ? .02f : .082f; for (float x = -.082f + (random.Next() > .85f ? .014f : 0); x < end;) { float wide = .006f + .017f * random.Next(); Word(x, z + .0012f * random.Next(), Min(wide, .086f - x)); x += wide + .0045f; } } }
        if (kind is 0 or 3 or 4) Lines(-.112f, .112f);
        else if (kind == 1)
        {
            // A barrel with ribs, five arms and a star on top of it.
            const float Mid = -.045f; Vector2 P(float x, float z) => new(x, Mid + z); for (int rib = -2; rib <= 2; rib++) for (int k = 0; k < 10; k++) { float Off(float t) => rib * (.007f + .0065f * Sin(t * PI)); float a = k / 10f, b = (k + 1) / 10f; Stroke(P(Off(a), -.032f + a * .064f), P(Off(b), -.032f + b * .064f), .0010f); }
            for (int k = 0; k < 10; k++) { var (s, c) = SinCos(k * Tau / 10); var (s2, c2) = SinCos((k + 1) * Tau / 10); float r = k % 2 == 0 ? .017f : .007f, r2 = k % 2 == 0 ? .007f : .017f; Stroke(P(s * r, -.046f - c * r * .7f), P(s2 * r2, -.046f - c2 * r2 * .7f), .0010f); }
            foreach (float side in (float[])[-1, 1]) for (int arm = 0; arm < 2; arm++) for (int k = 0; k < 6; k++) { float a = k / 6f, b = (k + 1) / 6f; Vector2 On(float t) => P(side * (.018f + .042f * t), -.008f + arm * .012f - .018f * Sin(t * 2.4f + arm)); Stroke(On(a), On(b), .0010f); }
            Lines(.012f, .112f);
        }
        else for (float z = -.112f; z < .112f; z += .0125f) for (int column = 0; column < 4; column++) if (random.Next() > .12f) Word(-.082f + column * .044f, z, column == 0 ? .026f : .010f + .008f * random.Next());
        return new([.. v], [.. ids]) { Material = new PbrMaterial(new(.030f, .034f, .055f, 1), 0, .8f) };
    }
    // Some have been in the snow, and a few of them lay on a table at the camp when it happened.
    private static Vector4 Tone(Leaf leaf) { int n = (int)Abs(leaf.At.X * 97 + leaf.At.Z * 389) % 23; float old = .52f + .30f * (n % 7) / 6f; return n is 4 or 17 ? new(.27f, .19f, .14f, 1) : new(old, old * .96f, old * .88f, 1); }
    private void One(Scene scene, Leaf leaf, Matrix4x4 at) { for (int side = 0; side < 2; side++) scene.Batches.Add(new(new Mesh(_near[leaf.Kind * 2 + side]!.Vertices, _near[leaf.Kind * 2 + side]!.Indices) { Shading = Leafy(Quaternion.CreateFromRotationMatrix(at with { M41 = 0, M42 = 0, M43 = 0 }), 41 + leaf.Kind, true) }, [new(at, Tone(leaf))]) { Id = $"leaf-{side}", FirstPerson = true }); scene.Batches.Add(new(_ink[leaf.Kind]!, [new(at, Vector4.One)]) { Id = "leaf-ink", FirstPerson = true }); if (leaf.Turned) scene.Batches.Add(new(_dots[leaf.Dots == 3 ? Kinds : leaf.Kind]!, [new(at, Vector4.One)]) { Id = "leaf-dots", FirstPerson = true }); }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_stone == null || sight.Eye.Y < -2 || Vector3.Distance(sight.Eye, Aisle) > 36) return; List<Instance>[] Lists(int n) { var all = new List<Instance>[n]; for (int k = 0; k < n; k++) all[k] = []; return all; } var paper = Lists(Kinds * 2); var ink = Lists(Kinds); var dots = Lists(Kinds + 1);
        foreach (var leaf in _leaves)
        {
            // All of them lie so that whoever comes in could read them.
            if (leaf == _held && world.Role is Examine || leaf.Late && !leaf.Turned) continue; var at = (leaf.Turned ? Matrix4x4.CreateRotationZ(PI) * Matrix4x4.CreateTranslation(0, .010f, 0) : Matrix4x4.Identity) * Matrix4x4.CreateRotationY(PI / 2) * Matrix4x4.CreateTranslation(leaf.At + new Vector3(0, .004f, 0)); var one = new Instance(at, Tone(leaf));  paper[leaf.Kind * 2 + (leaf.Turned ? 1 : 0)].Add(one);
            if (Vector3.Distance(leaf.At, sight.Eye) > 11) continue; if (leaf.Turned) dots[leaf.Dots == 3 ? Kinds : leaf.Kind].Add(new(at, Vector4.One)); else ink[leaf.Kind].Add(new(at, Vector4.One));
        }
        void Add(Mesh? mesh, List<Instance> all, string id) { if (mesh != null && all.Count > 0) scene.Batches.Add(new(mesh, [.. all]) { Id = id }); }
for (int k = 0; k < paper.Length; k++) Add(_paper[k], paper[k], $"rows-{k}"); for (int k = 0; k < Kinds; k++) Add(_ink[k], ink[k], $"rows-ink-{k}"); for (int k = 0; k < dots.Length; k++) Add(_dots[k], dots[k], $"rows-dots-{k}");
        // The pile sinks a little when the last of the row have been laid.
        float low = _leaves[0].Turned ? .82f : 1; var turn = Matrix4x4.CreateRotationY(PI / 2); Add(_pile, [new(Matrix4x4.CreateScale(1, low, 1) * turn * Matrix4x4.CreateTranslation(Beside), Vector4.One)], "rows-pile"); Add(_stone, [new(turn * Matrix4x4.CreateTranslation(Beside + new Vector3(0, Heap * low, 0)), Vector4.One)], "rows-stone");
    }
}
