using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The last room of the maze, long and low. All the paper that was ever carried out of Lake's camp lies on its floor in rows, the written side up, for somebody who
/// cannot read has understood that there is a right side. While one looks elsewhere a sheet is turned round. On its back are pricked dots, and whoever has come
/// through the maze can read them: two. When all have been turned, one more lies before the door, where none was, and says three.
/// </summary>
internal sealed class Rows : Place
{
    /// <summary>The middle of the floor between the two doors. The rows go on to the west, further than the light.</summary>
    public static readonly Vector3 Aisle = new(0, 0, -29);
    private sealed class Leaf(Vector3 at, int kind) { public Vector3 At { get; } = at; public int Kind { get; } = kind; public int Dots = 2; public bool Asked, Turned; }
    private readonly List<Leaf> _leaves = []; private int _first, _second, _third, _hush, _heard; private Leaf? _held;

    public Rows()
    {
        // Three rows to each side of the way. Before the door to the next room the floor is free.
        for (int x = 0; x < 46; x++) for (int row = 0; row < 6; row++)
        {
            var at = new Vector3(5.4f - x * .60f, 0, Aisle.Z + (row < 3 ? row - 3.35f : row - 1.65f) * .46f); if (at.Z < Aisle.Z && Abs(at.X) < 1.35f) continue; int seed = x * 6 + row; _leaves.Add(new(at, seed * 7 % 5 is 0 ? 1 : seed * 11 % 7 is 0 ? 2 : 0));
        }
        int Near(float x, float z) => Enumerable.Range(0, _leaves.Count).MinBy(i => Vector3.Distance(_leaves[i].At, new(x, 0, z))); _first = Near(4.2f, Aisle.Z + .7f); _second = Near(2.4f, Aisle.Z - .7f); _third = Near(-4.4f, Aisle.Z + .7f); _leaves.Add(new(new(.05f, 0, Aisle.Z - 1.15f), 0) { Dots = 3 });
    }

    public override void Lay(World world, Level level) { (_hush, _heard, _held) = (0, 0, null); bool all = world.Beat.Name is not ("coming" or "rebellion" or "maze"); foreach (var leaf in _leaves) leaf.Asked = leaf.Turned = all; }

    /// <summary>What hands can do here: 0 the sheet that lies like all the others, 1 and 2 those that were turned.</summary>
    public Handle Take(int which)
    {
        int i = which == 0 ? _first : which == 1 ? _second : _third; var leaf = _leaves[i];
        return new($"leaf-{which}", leaf.At + new Vector3(0, .06f, 0), which == 0 ? "Pick up the paper" : "Pick up what was turned", w =>
        {
            _held = leaf; w.Say("page", leaf.At, Vector3.UnitY, .7f, "hero"); w.Be(new Examine(leaf.At + new Vector3(0, .03f, 0), (scene, at) => One(scene, leaf, Matrix4x4.CreateRotationX(PI / 2) * at, true), which == 0 ? null : -Vector3.UnitZ, null, .16f));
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

    private readonly Mesh?[] _paper = new Mesh?[2], _lit = new Mesh?[2]; private readonly Mesh?[] _ink = new Mesh?[3], _dots = new Mesh?[4]; private const float Wide = .20f, Long = .26f;
    private static float Curl(float x, float z) => .004f + .22f * x * x + .10f * z * z;
    public override IEnumerable<float> Load(World world)
    {
        // The two sides are two meshes, for from far away nobody could tell which of them lies on top.
        const int N = 6; for (int face = 0; face < 2; face++)
        {
            var v = new List<Vertex>(); var ids = new List<uint>(); for (int j = 0; j <= N; j++) for (int i = 0; i <= N; i++)
            {
            float x = (i / (float)N - .5f) * Wide, z = (j / (float)N - .5f) * Long; var n = Vector3.Normalize(new(-.44f * x, 1, -.20f * z)); v.Add(new(new(x, Curl(x, z) - face * .0006f, z), face == 0 ? n : -n, Vector4.One, new(i / (float)N, j / (float)N))); if (i == N || j == N) continue;
            uint o = (uint)(j * (N + 1) + i), r = o + 1, d = o + N + 1; ids.AddRange(face == 0 ? [o, d, r, r, d, d + 1] : [o, r, d, r, d + 1, d]);
            }
            _paper[face] = new([.. v], [.. ids]) { Material = new PbrMaterial(new(.50f, .46f, .36f, 1), 0, .9f) }; _lit[face] = new(_paper[face]!.Vertices, _paper[face]!.Indices) { Material = new PbrMaterial(new(.50f, .46f, .36f, 1), 0, .9f, Emissive: new(.27f, .215f, .135f)) }; yield return .1f;
        }
        for (int kind = 0; kind < 3; kind++) { _ink[kind] = Written(kind); yield return .3f + .2f * kind; }
        for (int number = 2; number < 4; number++) { var (p, q) = (new List<Vertex>(), new List<uint>()); for (int k = 0; k < number; k++) { var (s, c) = SinCos(k * Tau / number); Disc(p, q, new(s * .038f, 0, -c * .038f), .0085f); } _dots[number] = new([.. p], [.. q]) { Material = new PbrMaterial(new(.012f, .011f, .010f, 1), 0, .8f) }; yield return .8f + .1f * (number - 2); }
    }
    // A dot on the back, burnt or pressed into it.
    private static void Disc(List<Vertex> v, List<uint> ids, Vector3 at, float size)
    {
        uint first = (uint)v.Count; const int N = 12; for (int k = 0; k <= N; k++) { var (s, c) = SinCos(k * Tau / N); var p = k == N ? at : at + new Vector3(s, 0, c) * size * (1 + .12f * Sin(k * 5.3f)); v.Add(new(p with { Y = Curl(p.X, p.Z) - .0018f }, -Vector3.UnitY, Vector4.One, default)); }
        for (uint k = 0; k < N; k++) ids.AddRange([first + N, first + (k + 1) % N, first + k]);
    }
    // Lines of a hand that was in a hurry, a drawing of the thing from the cave with lines below it, or columns of figures.
    private static Mesh Written(int kind)
    {
        var v = new List<Vertex>(); var ids = new List<uint>(); var random = new Mason(3100 + kind);
        void Stroke(Vector2 a, Vector2 b, float thick)
        {
            var way = b - a; if (way.LengthSquared() < 1e-9f) return; var side = Vector2.Normalize(new(-way.Y, way.X)) * thick / 2; uint o = (uint)v.Count; foreach (var p in (Vector2[])[a - side, a + side, b + side, b - side]) v.Add(new(new(p.X, Curl(p.X, p.Y) + .0012f, p.Y), Vector3.UnitY, Vector4.One, default)); ids.AddRange([o, o + 1, o + 2, o, o + 2, o + 3]);
        }
        void Word(float x, float z, float wide) { var last = new Vector2(x, z); int n = Math.Max(2, (int)(wide / .0017f)); for (int k = 1; k <= n; k++) { var to = new Vector2(x + wide * k / n, z + (k % 2 == 0 ? .0011f : -.0013f) * (.6f + random.Next()) - (random.Next() > .86f ? .0024f : 0)); Stroke(last, to, .00075f); last = to; } }
        void Lines(float from, float to) { for (float z = from; z < to; z += .0112f) { float end = random.Next() > .85f ? .02f : .082f; for (float x = -.082f + (random.Next() > .85f ? .014f : 0); x < end;) { float wide = .006f + .017f * random.Next(); Word(x, z + .0012f * random.Next(), Min(wide, .086f - x)); x += wide + .0045f; } } }
        if (kind == 0) Lines(-.112f, .112f);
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
    private static Vector4 Tone(Leaf leaf) { int n = (int)Abs(leaf.At.X * 97 + leaf.At.Z * 389) % 23; float old = .62f + .30f * (n % 7) / 6f; return n is 4 or 17 ? new(.27f, .19f, .14f, 1) : new(old, old * .96f, old * .88f, 1); }
    // The lamp hangs behind the sheet that he holds before his eyes, so the paper itself must be a little brighter then.
    private void One(Scene scene, Leaf leaf, Matrix4x4 at, bool near) { for (int side = 0; side < 2; side++) scene.Batches.Add(new((near ? _lit : _paper)[side]!, [new(at, Tone(leaf))]) { Id = $"leaf-{side}", FirstPerson = near }); scene.Batches.Add(new(_ink[leaf.Kind]!, [new(at, Vector4.One)]) { Id = "leaf-ink", FirstPerson = near }); if (leaf.Turned) scene.Batches.Add(new(_dots[leaf.Dots]!, [new(at, Vector4.One)]) { Id = "leaf-dots", FirstPerson = near }); }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_paper[1] == null || sight.Eye.Y < -2 || Vector3.Distance(sight.Eye, Aisle) > 36) return; var paper = new List<Instance>[] { [], [] }; var ink = new List<Instance>[] { [], [], [] }; var dots = new List<Instance>[] { [], [], [], [] };
        foreach (var leaf in _leaves)
        {
            // All of them lie so that whoever comes in could read them.
            if (leaf == _held && world.Role is Examine || leaf.Dots == 3 && !leaf.Turned) continue; var at = (leaf.Turned ? Matrix4x4.CreateRotationZ(PI) * Matrix4x4.CreateTranslation(0, .010f, 0) : Matrix4x4.Identity) * Matrix4x4.CreateRotationY(PI / 2) * Matrix4x4.CreateTranslation(leaf.At + new Vector3(0, .004f, 0)); var one = new Instance(at, Tone(leaf));  paper[leaf.Turned ? 1 : 0].Add(one);
            if (Vector3.Distance(leaf.At, sight.Eye) > 11) continue; if (leaf.Turned) dots[leaf.Dots].Add(new(at, Vector4.One)); else ink[leaf.Kind].Add(new(at, Vector4.One));
        }
        void Add(Mesh? mesh, List<Instance> all, string id) { if (mesh != null && all.Count > 0) scene.Batches.Add(new(mesh, [.. all]) { Id = id }); }
        Add(_paper[0], paper[0], "rows"); Add(_paper[1], paper[1], "rows-back"); for (int k = 0; k < 3; k++) Add(_ink[k], ink[k], $"rows-ink-{k}"); Add(_dots[2], dots[2], "rows-two"); Add(_dots[3], dots[3], "rows-three");
    }
}
