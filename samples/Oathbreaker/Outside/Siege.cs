using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Layout;
using static System.MathF;

namespace MantisProject;

/// <summary>What the last siege left in the ward: a cart that barred the breach, barrels, broken shields, spears and the stones that were thrown over the wall.</summary>
internal static class Siege
{
    // Paint on leather. The wind keeps most of the snow off them.
    private static readonly ShaderMaterial Red = StoneLook.Leather.With("tone", new Vector4(.17f, .012f, .012f, .6f)).With("other", new Vector4(.12f, .075f, .05f, .55f)).With("coat", new Vector4(.26f, 0, .4f, .7f)), Plain = Red.With("tone", new Vector4(.045f, .055f, .075f, .6f));
    private static readonly Vector3 Wagon = new(12.3f, 0, 14.6f), Store = new(-20.9f, 0, 13.4f); private const float WagonTurn = .22f;
    private static readonly (Vector3 At, float Lean)[] Barrels = [(Store + new Vector3(-.35f, 0, 0), 0), (Store + new Vector3(-.30f, 0, .78f), 0), (Store + new Vector3(.36f, 0, .42f), 0)];
    private static readonly (float X, float Z, float R)[] Shots = [(9.5f, 24.5f, .30f), (18.9f, 8.2f, .34f), (-9.8f, 13.2f, .30f), (12.2f, -2.5f, .27f), (-19.2f, -2.4f, .32f), (20.4f, 28.8f, .30f)];

    /// <summary>Two baskets of fire at the edge of the open middle, where the duel is fought.</summary>
    public static readonly Vector3[] Baskets = [new(-7.7f, 0, 2.2f), new(7.7f, 0, -1.2f)];

    public static void Solids(Level level)
    {
        foreach (var b in Baskets) level.Box(b.X - .30f, b.X + .30f, 0, 1.0f, b.Z - .30f, b.Z + .30f);
        foreach (var (at, _) in Barrels) level.Box(at.X - .32f, at.X + .32f, 0, .92f, at.Z - .32f, at.Z + .32f); level.Box(Store.X - .6f, Store.X + .55f, 0, .62f, Store.Z + 1.35f, Store.Z + 2.35f); foreach (var (x, z, r) in Shots) level.Box(x - r * .8f, x + r * .8f, 0, r * 1.3f, z - r * .8f, z + r * .8f);
        level.Box(Wagon.X - .1f, Wagon.X + .5f, 0, .92f, Wagon.Z - 2.4f, Wagon.Z - 1.8f); level.Box(Wagon.X - .6f, Wagon.X + .4f, 0, .62f, Wagon.Z + 1.7f, Wagon.Z + 2.7f);
        level.Box(Store.X + 1.13f, Store.X + 1.97f, 0, .52f, Store.Z + .72f, Store.Z + 1.48f);
        // The wagon lies on its side and at an angle, so a row of boxes follows it.
        for (int k = -2; k <= 2; k++) { var m = Wagon + new Vector3(Sin(WagonTurn), 0, Cos(WagonTurn)) * k * .62f; level.Box(m.X - .52f, m.X + .52f, 0, 1.45f, m.Z - .52f, m.Z + .52f); }
    }

    public static void Build(Masonry st, Func<float, float, float> ground)
    {
        foreach (var b in Baskets) Kit.Brazier(st, b, 6980 + (uint)(b.X + 10), ground: ground);
        for (int k = 0; k < Barrels.Length; k++) Barrel(st, Matrix4x4.CreateRotationY(k * 1.3f) * Matrix4x4.CreateTranslation(Barrels[k].At), 7000 + (uint)k * 40, k == 1); Barrel(st, Matrix4x4.CreateTranslation(0, -.45f, 0) * Matrix4x4.CreateRotationX(PI / 2) * Matrix4x4.CreateRotationY(.9f) * Matrix4x4.CreateTranslation(Store + new Vector3(1.55f, .27f, 1.1f)), 7130, true);
        Barrel(st, Matrix4x4.CreateRotationY(2) * Matrix4x4.CreateTranslation(Wagon + new Vector3(.2f, 0, -2.1f)), 7140, true); Crate(st, Matrix4x4.CreateRotationY(-.5f) * Matrix4x4.CreateTranslation(Wagon + new Vector3(-.1f, 0, 2.2f)), 7150); Crate(st, Matrix4x4.CreateRotationY(.12f) * Matrix4x4.CreateTranslation(Store + new Vector3(-.02f, 0, 1.86f)), 7160); BuildWagon(st);
        var dice = new Dice(7300); foreach (var (x, z, r) in Shots) { uint seed = 7310 + (uint)(x * 3 + 90); float y = ground(x, z); st.Work(new(x, y + r * .5f, z), (s, level) => Crag.Boulder(s, new(x, y + r * .42f, z), new(r * 2.1f, r * 2, r * 2.1f), (int)seed, level), StoneLook.Rubble); }
        // Shields lie where they were dropped, and one still leans on the wagon. The first number is the tilt out of the flat.
        foreach (var (x, z, tilt, turn, k) in (ReadOnlySpan<(float, float, float, float, uint)>)[(11.2f, 13.6f, 1.12f, -PI / 2 + .2f, 0), (-10.6f, 16.8f, .08f, .7f, 1), (8.9f, 20.6f, .14f, 3.9f, 2), (19.3f, 12.4f, .22f, 5.2f, 3), (-6.4f, 27.6f, .10f, 1.9f, 4), (10.3f, 5.6f, .06f, 4.6f, 5), (-19.9f, -6.6f, 1.24f, -PI / 2, 6)])
            Shield(st, Matrix4x4.CreateRotationX(tilt - PI / 2) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(x, ground(x, z) + (tilt > 1 ? .50f : .06f), z), 7400 + k * 20, k is 2 or 4);
        // Spears, whole and broken.
        for (int k = 0; k < 11; k++)
        {
            float x = dice.Range(8, 20) * (k % 3 == 0 ? -1 : 1), z = dice.Range(-4, 30); if (x > 13 && z < 5) z += 9; bool stands = k % 3 == 1; float y = ground(x, z), a = dice.Range(0, Tau), tall = k % 4 == 2 ? dice.Range(.7f, 1.2f) : 2.15f; uint seed = 7600 + (uint)k * 9;
            var way = stands ? Vector3.Normalize(new Vector3(dice.Swing(.35f), 1, dice.Swing(.35f))) : new Vector3(Sin(a), .012f, Cos(a)); var foot = new Vector3(x, y + (stands ? -.12f : .025f), z); st.Work(foot + way * tall * .5f, (s, level) => Timber.Round(s, level, [foot, foot + way * tall * .5f + new Vector3(0, .004f, 0), foot + way * tall], .016f, .014f, seed, new Skin(1, .5f, .4f), .35f, .001f, tall < 2 ? .10f : 0), StoneLook.Wood);
            if (!stands) { var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); st.Work(foot, (s, level) => { Timber.Round(s, level, [foot + way * .04f, foot - way * .10f], .019f, .016f, seed + 1, cell: .1f, rough: 0); Timber.Sweep(s, level, seed + 2, .24f, t => foot - way * (.09f + .24f * t), _ => Vector3.UnitY, t => new Vector2(.052f * Sin(PI * (.12f + .86f * t)) + .004f, .009f), .4f, new Skin(1, .5f, .6f), .03f, .0005f); }, StoneLook.Iron); }
        }
    }

    private static void Part(Masonry st, Matrix4x4 place, ShaderMaterial look, Action<Shape, int> build) => st.Work(Vector3.Transform(new Vector3(0, .4f, 0), place), (all, level) => { var s = new Shape(); build(s, level); all.Append(s, place); }, look);

    /// <summary>A barrel of oak staves under four iron hoops. An open one shows its dark inside.</summary>
    private static void Barrel(Masonry st, Matrix4x4 place, uint seed, bool open)
    {
        const int staves = 15; const float tall = .90f; float Wide(float t) => .245f + .065f * Sin(PI * t); var dice = new Dice(seed); float broken = dice.Next();
        Part(st, place, StoneLook.Wood, (s, level) =>
        {
            for (int k = 0; k < staves; k++) { float a = k * Tau / staves; var o = new Vector3(Sin(a), 0, Cos(a)); if (open && Abs(k - broken * staves) < .8f) continue; Timber.Sweep(s, level, seed + (uint)k, tall, t => o * (Wide(t) - .012f) + new Vector3(0, tall * t, 0), _ => o, t => new Vector2(Tau * Wide(t) / staves * .985f, .024f), .22f, new Skin(1, .5f, new Dice((int)seed + k, 1).Next()), .16f, .0015f); }
            foreach (float y in open ? (float[])[.05f] : [.05f, tall - .05f]) for (int k = 0; k < 4; k++) { float x = -.18f + k * .12f, half = Sqrt(.235f * .235f - x * x); Timber.Beam(s, level, new(x, y, -half), new(x, y, half), .117f, .022f, seed + 20 + (uint)k, round: .2f); }
        });
        Part(st, place, StoneLook.Iron, (s, level) => { foreach (float t in (float[])[.05f, .27f, .73f, .95f]) Timber.Ring(s, level, new(0, tall * t, 0), Vector3.UnitY, Wide(t) + .003f, .005f, .042f, seed + 30); });
    }

    private static void Crate(Masonry st, Matrix4x4 place, uint seed) => Part(st, place, StoneLook.Wood, (s, level) =>
    {
        const float x = .46f, z = .40f, y = .56f; foreach (int e in (int[])[-1, 1]) for (int k = 0; k < 4; k++) { float h = .07f + k * .14f; Timber.Beam(s, level, new(-x, h, e * z), new(x, h, e * z), .024f, .132f, seed + (uint)(k + e * 4 + 4), Vector3.UnitY, rough: .002f); Timber.Beam(s, level, new(e * x, h, -z), new(e * x, h, z), .024f, .132f, seed + 20 + (uint)(k + e * 4 + 4), Vector3.UnitY, rough: .002f); }
        foreach (int e in (int[])[-1, 1]) foreach (int f in (int[])[-1, 1]) Timber.Beam(s, level, new(e * (x - .03f), 0, f * (z - .03f)), new(e * (x - .03f), y, f * (z - .03f)), .06f, .06f, seed + 40);
        for (int k = 0; k < 6; k++) if (k != 3) Timber.Beam(s, level, new(-x + .08f + k * .16f, y + .012f, -z - .02f), new(-x + .08f + k * .16f + (k == 4 ? .05f : 0), y + .012f, z + .02f), .148f, .022f, seed + 50 + (uint)k, rough: .002f, jagB: k == 4 ? .12f : 0); Timber.Beam(s, level, new(-x + .06f, .03f, 0), new(x - .06f, .03f, 0), .7f, .02f, seed + 60);
    });

    /// <summary>A kite shield: bent boards under leather with an iron rim, a boss and what is left of the paint. It lies with its face up, the point toward -Y.</summary>
    private static void Shield(Masonry st, Matrix4x4 place, uint seed, bool split)
    {
        const float half = .30f, tall = 1.02f; float Wide(float v) => v > .55f ? half * Sqrt(Max(0, 1 - .30f * Pow((v - .55f) / .45f, 2.6f))) : half * Pow(Max(0, v / .55f), .62f); Vector3 On(float x, float v, float out_) { float w = x / half; return new(x, (v - .5f) * tall + .16f * (1 - w * w) * v * v * v, .075f * (1 - w * w) + out_); }
        bool Gone(float x, float v) => split && v > .5f && x > .04f + .10f * (v - .5f) + .04f * Relief.Noise(new(v * 9, seed, 0), 3);
        Part(st, place, seed % 40 == 0 ? Red : Plain, (s, level) => Tatters.Sheet(s, level, 20, 32, (u, v) => On((u * 2 - 1) * Max(.004f, Wide(v)), v, 0), (u, v) => Gone((u * 2 - 1) * Wide(v), v), new(half * 2, tall), (int)seed, .016f));
        Part(st, place, StoneLook.Iron, (s, level) =>
        {
            foreach (int e in (int[])[-1, 1]) { var rim = new List<Vector3>(); for (int k = 0; k <= 12; k++) { float v = k / 12f; if (e > 0 && Gone(Wide(v) - .02f, v)) break; rim.Add(On(e * Wide(v), v, 0)); } if (rim.Count > 2) Timber.Round(s, level, rim.ToArray(), .011f, .011f, seed + (uint)(e + 1), cell: .12f, rough: .001f); }
            if (!split) Timber.Round(s, level, [On(-Wide(1), 1, 0), On(-Wide(1) * .5f, 1, 0), On(0, 1, 0), On(Wide(1) * .5f, 1, 0), On(Wide(1), 1, 0)], .011f, .011f, seed + 3, cell: .12f, rough: .001f); int first = s.Vertices.Count; Kit.Turned(s, default, [new(.105f, 0), new(.10f, .008f), new(.075f, .012f), new(.068f, .040f), new(.045f, .062f), new(0, .070f)], level == 0 ? 20 : 10, new Skin(1, .6f, .3f));
            for (int k = first; k < s.Vertices.Count; k++) { var v = s.Vertices[k]; s.Vertices[k] = v with { Position = new Vector3(v.Position.X, v.Position.Z * -1 + .08f, v.Position.Y + .078f), Normal = new(v.Normal.X, -v.Normal.Z, v.Normal.Y) }; }
        });
    }

    // A two-wheeled cart that the defenders threw over: its bed faces the gate and one wheel hangs in the air.
    private static void BuildWagon(Masonry st)
    {
        var place = Matrix4x4.CreateRotationZ(-1.28f) * Matrix4x4.CreateRotationY(WagonTurn) * Matrix4x4.CreateTranslation(Wagon + new Vector3(0, .66f, 0)); const float half = .62f, back = -1.35f, front = 1.25f; uint seed = 7200;
        Part(st, place, StoneLook.Wood, (s, level) =>
        {
            for (int k = 0; k < 7; k++) if (k != 2) Timber.Beam(s, level, new(-half + .09f + k * .175f, 0, back), new(-half + .09f + k * .175f, 0, front - (k == 5 ? .5f : 0)), .168f, .030f, seed + (uint)k, jagB: k == 5 ? .25f : 0, rough: .003f);
            foreach (float z in (float[])[back + .1f, -.05f, front - .15f]) Timber.Beam(s, level, new(-half, -.055f, z), new(half, -.055f, z), .08f, .08f, seed + 10); foreach (int e in (int[])[-1, 1]) { Timber.Beam(s, level, new(e * (half - .1f), -.13f, back), new(e * (half - .16f), -.10f, 2.75f - (e > 0 ? .9f : 0)), .085f, .095f, seed + 12 + (uint)(e + 1), jagB: e > 0 ? .22f : 0);
                for (int k = 0; k < 2; k++) if (!(e < 0 && k == 1)) Timber.Beam(s, level, new(e * half, .16f + k * .20f, back + .02f), new(e * half, .16f + k * .20f, front), .026f, .17f, seed + 16 + (uint)(k + e + 1), Vector3.UnitY, rough: .003f); foreach (float z in (float[])[back + .12f, 0, front - .12f]) Timber.Beam(s, level, new(e * (half + .03f), -.06f, z), new(e * (half + .05f), .48f, z), .05f, .055f, seed + 22); }
            Timber.Beam(s, level, new(-.98f, -.20f, -.1f), new(.98f, -.20f, -.1f), .10f, .11f, seed + 26); Timber.Wheel(s, null, level, new(-.86f, -.20f, -.1f), new(1, .05f, 0), .60f, 10, seed + 30, .12f);
        });
        Part(st, place, StoneLook.Iron, (s, level) => Timber.Wheel(s, s, level, new(-.86f, -.20f, -.1f), new(1, .05f, 0), .60f, 10, seed + 30));
        // The other wheel rolled away and fell.
        var flat = Matrix4x4.CreateRotationX(.10f) * Matrix4x4.CreateTranslation(10.2f, .12f, 17.3f); Part(st, flat, StoneLook.Wood, (s, level) => Timber.Wheel(s, null, level, default, Vector3.UnitY, .60f, 10, seed + 60, .3f)); Part(st, flat, StoneLook.Iron, (s, level) => Timber.Wheel(s, s, level, default, Vector3.UnitY, .60f, 10, seed + 60));
    }
}
