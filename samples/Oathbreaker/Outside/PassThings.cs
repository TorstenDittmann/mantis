using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Layout;
using static System.MathF;

namespace MantisProject;

/// <summary>What stands on the road up the gorge: its broken parapet, the milestone, the coach that never arrived, cairns with blue flames and dead firs.</summary>
internal static class PassThings
{
    // The stretches of parapet that still stand, from the top of the road down.
    private static readonly (float From, float To)[] Parapets = [(85.2f, 95.5f), (98.6f, 107), (111.5f, 119.4f), (124.5f, 132.2f), (141.4f, 150.2f), (153.5f, 164.5f)];
    private const float ParapetX = RoadEast - .02f, ParapetTall = .82f, ParapetThick = .52f;
    /// <summary>The coach's middle on the ground, how it is turned, and the box that stands for it.</summary>
    public static readonly Vector3 Coach = new(3.35f, Pass.Road(137), 137);
    /// <summary>Blue flames on their cairns.</summary>
    public static readonly Vector3[] Cairns = [new(3.75f, 0, 158.6f), new(-2.75f, 0, 151.5f), new(-4.1f, 0, 141.6f), new(3.95f, 0, 131.6f), new(-2.7f, 0, 121), new(3.9f, 0, 109.4f), new(-2.9f, 0, 97), new(3.8f, 0, 90.4f)];
    private const float CairnTall = .52f;

    public static void Walls(Level level)
    {
        // The cliff, cut to its true face for every metre of the road.
        var face = Pass.Face(); for (int k = 0; k < face.Length; k++) level.Box(-60, face[k], -30, Road(k + CliffEnd) + 6, CliffEnd + k, CliffEnd + k + 1);
        level.Box(-60, 20, -30, 2, RoadStart, 180);
        level.Box(-6, RoadEast + .25f, -30, RoadLow, RoadFoot, RoadStart); level.Slope(-6, RoadEast + .25f, RoadTop, RoadFoot, RoadHigh, RoadLow);
        for (int i = 0; i < 38; i++) { float z = RoadTop + 2 * i; level.Box(-6, RoadEast + .25f, -40, RoadHigh + (RoadLow - RoadHigh) * (2 * i + 2) / (RoadFoot - RoadTop) - .02f, z, z + 2); }
    }

    public static void Solids(Level level)
    {
        foreach (var (from, to) in Parapets) for (float z = from; z < to - .01f; z += 1) { float end = Min(z + 1, to); level.Box(ParapetX - ParapetThick / 2, ParapetX + ParapetThick / 2, Road(end) - .5f, Road((z + end) / 2) + Tall(from, to, (z + end) / 2), z, end); }
        level.Box(Coach.X - .85f, RoadEast + .2f, Coach.Y - 1, Coach.Y + 2.3f, Coach.Z - 1.9f, Coach.Z + 1.75f);
        level.Box(-3.32f, -2.88f, Road(108) - .5f, Road(108) + 1.25f, 107.84f, 108.16f);
        foreach (var c in Cairns) level.Box(c.X - .3f, c.X + .3f, Road(c.Z) - .5f, Road(c.Z) + CairnTall - .06f, c.Z - .3f, c.Z + .3f);
    }

    private const float CliffEnd = Pass.CliffEnd, RoadEast = Pass.RoadEast;
    private static float Road(float z) => Pass.Road(z);
    // A stretch crumbles toward its ends.
    private static float Tall(float from, float to, float z) { float d = Min(z - from, to - z); return d < 1 ? ParapetTall * .52f : ParapetTall; }

    public static void Build(Masonry stone)
    {
        float lean = Atan2(RoadLow - RoadHigh, RoadFoot - RoadTop); uint seed = 4000;
        foreach (var (from, to) in Parapets)
        {
            for (int course = 0; course < 3; course++)
            {
                var dice = new Dice((int)from, course); float z = from + (course == 1 ? .3f : 0) + (course == 2 ? .85f : 0), end = to - (course == 2 ? .85f : course == 1 ? .15f : 0), low = course == 0 ? -.06f : course == 1 ? .30f : .64f, tall = course == 2 ? .19f : .34f;
                while (z < end - .1f)
                {
                    float length = Min(course == 2 ? dice.Range(.7f, 1.15f) : dice.Range(.45f, .95f), end - z); if (end - z - length < .3f) length = end - z; float m = z + length / 2; seed++;
                    if (course == 1 && Min(m - from, to - m) < 1.1f && dice.Chance(.35f)) { z += length; continue; }
                    float wide = course == 2 ? ParapetThick + .10f : ParapetThick - .03f * dice.Next();
                    stone.Block(new Vector3(ParapetX + dice.Swing(.012f), Road(m) + low + tall / 2, m), new(wide, tall - .012f, length - .014f), Quaternion.CreateFromAxisAngle(Vector3.UnitX, -lean + dice.Swing(.012f)) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, dice.Swing(.02f)), seed, .03f, .012f, .45f, look: StoneLook.Rubble);
                    z += length;
                }
            }
            // What fell off lies beside it in the snow.
            var loose = new Dice((int)from, 9); for (int k = 0; k < 3; k++) { float z = (loose.Chance(.5f) ? from - loose.Range(.2f, 1.3f) : to + loose.Range(.2f, 1.3f)); var size = new Vector3(loose.Range(.3f, .5f), loose.Range(.22f, .32f), loose.Range(.35f, .6f)); stone.Block(new Vector3(RoadEast - loose.Range(-.1f, .35f), Road(z) + size.Y * .22f, z), size, Quaternion.CreateFromYawPitchRoll(loose.Range(0, 6), loose.Swing(.3f), loose.Swing(.3f)), ++seed, .035f, .015f, .7f, look: StoneLook.Rubble); }
        }
        // The milestone: a slab with a round head and a sunken cross.
        var at = new Vector3(-3.1f, Road(108) - .25f, 108); var tilt = Quaternion.CreateFromYawPitchRoll(.10f, .03f, .06f);
        stone.Work(at, (s, level) => s.Hew(new(.44f, 1.5f, .24f), p =>
        {
            float up = p.Y + .75f, head = Max(0, up - 1.2f); p.X *= Sqrt(Max(.02f, 1 - Pow(head / .32f, 2.2f))); if (level == 0 && p.Z > .11f) p.Z -= .022f * Relief.Smooth(.035f, .022f, Min(Abs(p.X), Abs(up - 1.12f))) * Relief.Smooth(.18f, .165f, Max(Abs(p.X), .6f * Abs(up - 1.05f)));
            return at + Vector3.Transform(p with { Y = up }, tilt);
        }, new(1, .5f, .3f), 881, level, .035f, .012f, .5f, .04f));
        foreach (var c in Cairns) Cairn(stone, c with { Y = Road(c.Z) }, (int)(c.Z * 3));
        // Rocks and dead thorn along the foot of the cliff, where nobody treads.
        foreach (var (x, z, size) in Fallen) { int number = (int)(z * 13); float y = Pass.Snow(x, z).Y; stone.Work(new(x, y, z), (s, level) => Crag.Boulder(s, new(x, y + size * .16f, z), new(size, size * .78f, size * .9f), number, level), StoneLook.Rock); }
        foreach (var (x, z, size) in Thorns) Thorn(stone, Pass.Snow(x, z) - new Vector3(0, .06f, 0), size, (uint)(z * 17));
        BuildCoach(stone);
    }

    private static readonly (float X, float Z, float Size)[] Fallen = [(-6.7f, 84.9f, 1.05f), (-5.3f, 85.1f, .46f), (-6.95f, 87.6f, 1.5f), (-6.2f, 88.9f, .5f), (-6.6f, 92.4f, 1.2f), (-5.6f, 93.4f, .42f), (-5.35f, 106.9f, .8f), (-5.0f, 109.9f, .42f), (-5.7f, 137.2f, 1.0f), (-5.3f, 141.6f, .5f)];
    private static readonly (float X, float Z, float Size)[] Thorns = [(-5.8f, 84.75f, .9f), (-6.0f, 87.9f, 1.15f), (-5.4f, 91.4f, .8f), (-5.2f, 107.9f, .9f), (-5.45f, 139.1f, 1.1f), (-5.1f, 140.6f, .7f)];
    // Dead thorn: canes that start together, arch outward and fork. The wind has laid them over a little.
    private static void Thorn(Masonry stone, Vector3 foot, float size, uint seed) => stone.Work(foot + new Vector3(0, .4f, 0), (s, level) =>
    {
        var dice = new Dice((int)seed, 4);
        for (int k = 0; k < 15; k++)
        {
            float a = k * 2.4f + dice.Swing(.4f), reach = size * dice.Range(.35f, .75f), tall = size * dice.Range(.55f, 1.05f); var o = new Vector3(Sin(a), 0, Cos(a)); var lean = new Vector3(.12f, 0, .05f) * size; var skin = new Skin(1, .5f, dice.Next());
            Vector3 b = foot + o * reach * .22f + new Vector3(0, tall * .5f, 0), c = foot + o * reach * .62f + lean + new Vector3(0, tall * .9f, 0), d = foot + o * reach * 1.15f + lean * 2 + new Vector3(0, tall * dice.Range(.7f, 1), 0);
            Timber.Round(s, level, [foot + o * .05f, b, c, d], .011f * size, .003f, seed + (uint)k, skin, .12f, .002f);
            if (level < 2) for (int j = 0; j < 2; j++) { var at = Vector3.Lerp(b, c, dice.Range(.1f, 1)); var way = Vector3.Normalize(o + new Vector3(dice.Swing(1.1f), dice.Range(.2f, 1.1f), dice.Swing(1.1f))); Timber.Round(s, level, [at, at + way * size * .16f + new Vector3(0, .02f, 0), at + way * size * dice.Range(.24f, .40f)], .006f * size, .002f, seed + 40 + (uint)(k * 2 + j), skin, .10f, .001f); }
        }
    }, StoneLook.Cane);

    private static void Cairn(Masonry stone, Vector3 at, int seed) => stone.Work(at, (s, level) =>
    {
        var dice = new Dice(seed); float y = -.05f;
        (int Count, float Ring, float Size)[] rows = [(6, .25f, .27f), (4, .15f, .23f), (1, 0, .30f)];
        for (int r = 0; r < rows.Length; r++)
        {
            var (count, ring, size) = rows[r]; float flat = r == 2 ? .42f : .66f;
            for (int k = 0; k < count; k++) { float a = k * Tau / count + r * .7f + dice.Swing(.12f), b = size * dice.Range(.88f, 1.12f); Crag.Boulder(s, at + new Vector3(Sin(a) * ring, y + b * flat * .5f, Cos(a) * ring), new(b * 1.12f, b * flat, b), seed * 31 + r * 9 + k, level); }
            y += size * flat * .80f;
        }
    }, StoneLook.Rock);

    // ---------------------------------------------------------------- the coach

    // A travelling coach of oak on four wheels, with a hood over hoops. It has broken through the parapet and hangs with one side over the drop.
    private static void BuildCoach(Masonry stone)
    {
        var place = Matrix4x4.CreateRotationZ(-.135f) * Matrix4x4.CreateRotationX(.10f) * Matrix4x4.CreateRotationY(-.13f) * Matrix4x4.CreateTranslation(Coach + new Vector3(.18f, -.02f, 0));
        void Piece(int level, Shape into, Action<Shape> build) { var s = new Shape(); build(s); into.Append(s, place); }
        const float half = .72f, floor = .92f, length = 2.7f;
        stone.Work(Coach + new Vector3(0, .7f, 0), (all, level) => Piece(level, all, s =>
        {
            uint seed = 700; void B(Vector3 a, Vector3 b, float w, float t, Vector3? up = null, float jagA = 0, float jagB = 0, float sag = 0, float open = 1) => Timber.Beam(s, level, a, b, w, t, ++seed, up, sag, skin: new Skin(open), jagA: jagA, jagB: jagB);
            // Under it: axles, a perch, two long sills.
            foreach (float z in (float[])[-.98f, .98f]) { B(new(-.98f, z < 0 ? .50f : .62f, z), new(.98f, z < 0 ? .50f : .62f, z), .11f, .12f); B(new(-.62f, .72f, z), new(.62f, .72f, z), .13f, .12f); }
            B(new(0, .60f, -1.2f), new(0, .66f, 1.25f), .10f, .11f); foreach (int e in (int[])[-1, 1]) B(new(e * .5f, .84f, -1.45f), new(e * .5f, .84f, 1.45f), .09f, .12f);
            // The pole has snapped.
            B(new(0, .62f, -1.15f), new(.06f, .30f, -2.1f), .09f, .09f, jagB: .16f); B(new(-.45f, .60f, -1.1f), new(-.03f, .52f, -1.55f), .06f, .07f);
            for (int k = 0; k < 9; k++) B(new(-half, floor, -length / 2 + .15f + k * .30f), new(half, floor, -length / 2 + .15f + k * .30f), .285f, .035f, open: .7f);
            // The tub: sides that lean out, planks between turned posts.
            foreach (int e in (int[])[-1, 1])
            {
                Vector3 Side(float up, float z) => new(e * (half + up * .16f + .05f * Sin(up * 2.2f)), floor + .02f + up, z);
                for (int k = 0; k < 4; k++)
                {
                    float u = .11f + k * .205f; if (e > 0 && k == 3) { B(Side(u, -length / 2), Side(u, -.35f), .198f, .03f, new(e, -.16f, 0), jagB: .12f); continue; }
                    B(Side(u, -length / 2), Side(u, length / 2), .03f, .198f, new(e * .16f, 1, 0));
                }
                for (int k = 0; k < 5; k++) { float z = -length / 2 + .04f + k * (length - .08f) / 4; Timber.Beam(s, level, Side(-.12f, z) + new Vector3(e * .035f, 0, 0), Side(.92f, z) + new Vector3(e * .035f, 0, 0), .055f, .075f, ++seed, Vector3.UnitZ, round: .5f); }
                B(Side(.88f, -length / 2 - .06f) + new Vector3(e * .02f, 0, 0), Side(.88f, length / 2 + .06f) + new Vector3(e * .02f, 0, 0), .085f, .065f);
            }
            foreach (int e in (int[])[-1, 1]) for (int k = 0; k < 4; k++) { float u = .11f + k * .205f, w = half + u * .16f + .04f; if (e < 0 && k > 1) continue; B(new(-w, floor + u, e * length / 2), new(w, floor + u, e * length / 2), .03f, .198f); }
            // Hoops for the hood.
            for (int k = 0; k < 5; k++)
            {
                float z = -length / 2 + .08f + k * (length - .16f) / 4, w = half + .20f; bool broken = k == 1; var line = new List<Vector3>(); for (int j = 0; j <= 8; j++) { float a = PI * j / 8; if (broken && j > 5) break; line.Add(new(-w * Cos(a), floor + .86f + .92f * Pow(Max(0, Sin(a)), .8f), z + (broken ? .02f * j : 0))); }
                Timber.Round(s, level, [.. line], .021f, .019f, ++seed, cell: .14f, jag: broken ? .05f : 0);
            }
            for (int j = 1; j < 5; j++) { float a = PI * j / 5 + .0f, w = half + .20f; if (j == 3) continue; Timber.Round(s, level, [new(-w * Cos(a), floor + .87f + .92f * Pow(Max(0, Sin(a)), .8f), -length / 2), new(-w * Cos(a), floor + .89f + .92f * Pow(Max(0, Sin(a)), .8f), length / 2)], .015f, .015f, ++seed); }
            // A seat, and the steps that nobody came down.
            B(new(-half, floor + .42f, -.72f), new(half, floor + .42f, -.72f), .34f, .04f, open: .6f); B(new(-half, floor + .42f, .78f), new(half, floor + .42f, .78f), .40f, .04f, open: .6f);
            // Wheels. The one toward the road leans out, and one is gone.
            Timber.Wheel(s, null, level, new(-1.02f, .50f, -.98f), new(1, .05f, .10f), .50f, 10, 31, .1f); Timber.Wheel(s, null, level, new(-1.02f, .64f, .98f), new(1, 0, 0), .64f, 12, 33); Timber.Wheel(s, null, level, new(1.02f, .60f, .98f), new(1, .12f, 0), .64f, 12, 35, .3f);
        }), StoneLook.Wood);
        stone.Work(Coach + new Vector3(0, .7f, 0), (all, level) => Piece(level, all, s =>
        {
            foreach (var (c, a, r) in (ReadOnlySpan<(Vector3, Vector3, float)>)[(new(-1.02f, .50f, -.98f), new(1, .05f, .10f), .50f), (new(-1.02f, .64f, .98f), new(1, 0, 0), .64f), (new(1.02f, .60f, .98f), new(1, .12f, 0), .64f)]) Timber.Wheel(s, s, level, c, a, r, 10, 41);
            foreach (int e in (int[])[-1, 1]) foreach (float z in (float[])[-1.31f, 1.31f]) for (int k = 0; k < 3; k++) { float u = .16f + k * .30f; Timber.Beam(s, level, new(e * (half + u * .16f + .085f), floor + u, z), new(e * (half + u * .16f + .085f), floor + u, z - Sign(z) * .42f), .012f, .045f, (uint)(90 + k), Vector3.UnitY, round: .3f); }
            // A lantern on a hook, long out.
            Timber.Round(s, level, [new(-half - .2f, floor + .95f, -1.4f), new(-half - .2f, floor + 1.35f, -1.52f), new(-half - .2f, floor + 1.38f, -1.72f), new(-half - .2f, floor + 1.28f, -1.76f)], .011f, .009f, 95, cell: .08f);
            Timber.Ring(s, level, new(-half - .2f, floor + 1.22f, -1.76f), Vector3.UnitY, .06f, .012f, .012f, 96); Timber.Ring(s, level, new(-half - .2f, floor + 1.02f, -1.76f), Vector3.UnitY, .07f, .014f, .014f, 97); for (int k = 0; k < 4; k++) { var o = new Vector3(Sin(k * PI / 2 + .4f), 0, Cos(k * PI / 2 + .4f)); Timber.Beam(s, level, new Vector3(-half - .2f, floor + 1.02f, -1.76f) + o * .068f, new Vector3(-half - .2f, floor + 1.22f, -1.76f) + o * .058f, .009f, .009f, 98, o); }
        }), StoneLook.Iron);
        // The hood: waxed cloth that tore along two hoops and froze.
        stone.Work(Coach + new Vector3(0, .7f, 0), (all, level) => Piece(level, all, s => Tatters.Sheet(s, level, 34, 44, (u, v) =>
        {
            float a = PI * (.035f + .93f * u), w = half + .225f, z = -length / 2 - .16f + (length + .32f) * v, hoop = Abs(Sin((z + length / 2 - .08f) / ((length - .16f) / 4) * PI)); var p = new Vector3(-w * Cos(a), floor + .87f + .945f * Pow(Max(0, Sin(a)), .8f), z);
            p.Y -= (.075f + .05f * Relief.Noise(new(u * 6, v * 7, 1), 3)) * hoop * Sin(a); return p + .012f * new Vector3(Relief.Noise(new(u * 19, v * 17, 3), 4), Relief.Noise(new(u * 21, v * 15, 5), 5), 0);
        }, (u, v) => { float n = Relief.Cloud(new(u * 5, v * 6, 2), 3, 8); return n + .9f * Relief.Smooth(.60f, .86f, u) * Relief.Smooth(.18f, .34f, v) * Relief.Smooth(.86f, .62f, v) + 1.1f * Relief.Smooth(.09f, 0, Min(v, 1 - v)) * (.4f + n) > .62f; }, new Vector2(2.7f, 3), 5)), StoneLook.Leather);
        // The wheel that came off lies in the snow, with a chest that somebody opened.
        var wheel = new Vector3(1.05f, Road(133.4f) + .07f, 133.4f); stone.Work(wheel, (s, level) => Timber.Wheel(s, null, level, wheel, new(.10f, 1, .20f), .50f, 10, 37, .2f), StoneLook.Wood); stone.Work(wheel, (s, level) => Timber.Wheel(s, s, level, wheel, new(.10f, 1, .20f), .50f, 10, 41), StoneLook.Iron);
        var chest = Matrix4x4.CreateFromYawPitchRoll(.7f, .16f, .05f) * Matrix4x4.CreateTranslation(new(1.75f, Road(140.3f) - .06f, 140.3f));
        stone.Work(chest.Translation, (all, level) => { var s = new Shape(); Chest(s, level, false); all.Append(s, chest); }, StoneLook.Wood); stone.Work(chest.Translation, (all, level) => { var s = new Shape(); Chest(s, level, true); all.Append(s, chest); }, StoneLook.Iron);
    }

    private static void Chest(Shape s, int level, bool iron)
    {
        const float w = .82f, d = .46f, h = .40f; var hinge = new Vector3(0, h, -d / 2); var lid = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -1.9f); Vector3 Lid(float x, float a) => hinge + new Vector3(0, .01f, 0) + Vector3.Transform(new Vector3(x, .20f * Sin(a), d / 2 - d / 2 * Cos(a)), lid);
        if (iron)
        {
            foreach (float x in (float[])[-.33f, 0, .33f]) { Timber.Beam(s, level, new(x, .0f, d / 2 + .005f), new(x, h, d / 2 + .005f), .045f, .008f, 5, Vector3.UnitZ, round: .3f); var arc = new Vector3[9]; for (int k = 0; k < 9; k++) arc[k] = Lid(x, PI * k / 8) + Vector3.Transform(new Vector3(0, .012f, 0), lid); Timber.Sweep(s, level, 6, .7f, t => { float q = Math.Clamp(t, 0, 1) * 8; int i = Math.Min(7, (int)q); return Vector3.Lerp(arc[i], arc[i + 1], q - i); }, _ => Vector3.UnitX, _ => new(.008f, .045f), .3f, new Skin(), .08f, .001f); }
            return;
        }
        for (int k = 0; k < 2; k++) { float y = .1f + k * .2f; Timber.Beam(s, level, new(-w / 2, y, d / 2), new(w / 2, y, d / 2), .025f, .195f, (uint)(11 + k)); Timber.Beam(s, level, new(-w / 2, y, -d / 2), new(w / 2, y, -d / 2), .025f, .195f, (uint)(13 + k)); foreach (int e in (int[])[-1, 1]) Timber.Beam(s, level, new(e * w / 2, y, -d / 2 + .02f), new(e * w / 2, y, d / 2 - .02f), .025f, .195f, (uint)(15 + k)); }
        for (int k = 0; k < 6; k++) { float a = PI * (k + .5f) / 6; var up = Vector3.Transform(new Vector3(0, Sin(a) * .5f, -Cos(a)), lid); Timber.Beam(s, level, Lid(-w / 2, a), Lid(w / 2, a), .118f, .02f, (uint)(20 + k), up); }
        Timber.Beam(s, level, new(-w / 2, .02f, 0), new(w / 2, .02f, 0), d - .03f, .02f, 28, skin: new Skin(.4f));
    }

    // ---------------------------------------------------------------- dead firs

    /// <summary>Firs along the crest and behind the walls. Most carry snow on dark boughs, and some died standing. A few shapes, set many times.</summary>
    public static void Firs(ResidentScene land)
    {
        const int shapes = 5; var spots = new List<Matrix4x4>[shapes]; for (int i = 0; i < shapes; i++) spots[i] = []; var dice = new Dice(404);
        void Plant(Vector3 at, float scale) => spots[dice.Pick(shapes)].Add(Matrix4x4.CreateScale(scale, scale * dice.Range(.9f, 1.15f), scale) * Matrix4x4.CreateRotationZ(dice.Swing(.05f)) * Matrix4x4.CreateRotationY(dice.Range(0, 6)) * Matrix4x4.CreateTranslation(at));
        for (float z = 88; z < 186; z += dice.Range(1.2f, 3.4f)) { var top = Pass.CrestAt(z, dice.Range(.42f, .95f)); Plant(top - new Vector3(0, .5f, 0), dice.Range(.7f, 1.35f)); }
        foreach (var top in Pass.Tops) if (dice.Chance(.72f)) Plant(top - new Vector3(0, .5f, 0), dice.Range(.55f, .95f));
        for (int k = 0; k < 26; k++) Plant(new(dice.Range(-6, 9), RoadLow + dice.Range(.4f, 1.4f), dice.Range(173, 186)), dice.Range(.8f, 1.3f));
        ReadOnlySpan<float> stray = [0, .02f, .07f, float.PositiveInfinity]; var box = new BatchBounds(new(-2.6f, -.7f, -2.6f), new(2.6f, 11, 2.6f));
        for (int shape = 0; shape < shapes; shape++)
        {
            if (spots[shape].Count == 0) continue; Instance[] all = [.. spots[shape].Select((m, i) => new Instance(m, new(i * .37f, 1, 1, 1)))];
            for (int level = 0; level < 3; level++)
            {
                var (wood, boughs) = Fir((uint)shape + 60, level); foreach (var (part, look) in (ReadOnlySpan<(Shape, ShaderMaterial)>)[(wood, StoneLook.Bark), (boughs, StoneLook.Needle)])
                {
                    if (part.Vertices.Count == 0) continue; var mesh = part.Finish(look); land.Add(new Batch(mesh, all) { Passes = RenderPass.Color }, [ResidentRange.Detail(box, stray[level], stray[level + 1], perInstance: true)]); if (level == 2) land.Add(new Batch(mesh, all) { Passes = RenderPass.Shadow });
                }
            }
        }
    }

    private static (Shape Wood, Shape Boughs) Fir(uint seed, int level)
    {
        var s = new Shape(); var green = new Shape(); var dice = new Dice(seed); float tall = dice.Range(8, 10.5f), lean = dice.Swing(.35f); Vector3 Trunk(float t) => new(lean * t * t + .10f * Sin(t * 5 + seed), tall * t, .08f * Sin(t * 7 + seed * 2)); bool snapped = seed % 5 == 1, bare = snapped || seed % 5 == 3;
        var line = new Vector3[8]; for (int i = 0; i < 8; i++) line[i] = Trunk(i / 7f * (snapped ? .72f : 1)); line[0] -= new Vector3(0, .6f, 0); Timber.Round(s, level, line, .19f, snapped ? .07f : .012f, seed, cell: .35f, rough: .02f, jag: snapped ? .25f : 0);
        for (float t = bare ? .16f : .09f; t < (snapped ? .70f : .985f); t += dice.Range(.010f, .021f) * (bare ? 1 : .82f))
        {
            float a = dice.Range(0, Tau), reach = (2.1f * Pow(1 - t, .85f) + .14f) * dice.Range(.55f, 1.05f) * (t < .3f && bare ? .45f : 1), droop = dice.Range(.25f, .6f); if (dice.Chance(.10f)) continue; var from = Trunk(t); var o = new Vector3(Sin(a), 0, Cos(a)); var side = new Vector3(o.Z, 0, -o.X); uint mine = seed * 97 + (uint)(t * 5000);
            Vector3 On(float q) => from + o * reach * q + new Vector3(0, .10f * q * reach - droop * reach * q * q + .12f * reach * Pow(q, 5), 0);
            if (bare || level == 0) Timber.Round(s, Math.Min(2, level + 1), [On(0), On(.35f), On(.7f), On(1)], .030f * (1 - .6f * t), .005f, mine, cell: level == 2 ? 3 : .3f, rough: 0);
            if (!bare)
            {
                var own = new Dice(mine); if (level > 0) { Frond(On(.02f), On(.55f), On(1.04f), side, reach * .30f, own.Next()); continue; }
                int count = (int)(reach * 9) + 2; for (int k = 0; k < count; k++)
                {
                    float q = .12f + .86f * (k + own.Next()) / count, l = (reach * .42f * (1.12f - .75f * q) + .07f) * own.Range(.7f, 1.25f); int e = k % 2 * 2 - 1; var b = On(q); var way = o * own.Range(.55f, .95f) + side * e * own.Range(.5f, .95f);
                    Frond(b, b + way * l * .5f - new Vector3(0, l * .10f, 0), b + way * l - new Vector3(0, l * own.Range(.28f, .55f), 0), Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)), own.Range(.045f, .075f) + l * .06f, own.Next());
                }
                Frond(On(.8f), On(.96f), On(1.12f), side, .06f, own.Next()); continue;
            }
            if (level == 2) continue;
            int twigs = (int)(reach * 6); for (int k = 0; k < twigs; k++) { float q = .3f + .68f * (k + dice.Next()) / twigs, l = reach * .30f * (1.15f - q) * dice.Range(.6f, 1.3f); int e = k % 2 * 2 - 1; var b = On(q); Timber.Round(s, 2, [b, b + (o * .7f + side * e * .8f) * l - new Vector3(0, l * dice.Range(.25f, .8f), 0)], .008f, .002f, seed * 31 + (uint)k, cell: 3, rough: 0); }
        }
        return (s, green);

        // A tuft of needles: a leaf with a ridge, so that both of its sides catch some light.
        void Frond(Vector3 root, Vector3 middle, Vector3 tip, Vector3 across, float half, float tone)
        {
            var up = Vector3.Normalize(Vector3.Cross(across, tip - root)); if (up.Y < 0) up = -up; Vector3 l = middle - across * half - up * half * .45f, r = middle + across * half - up * half * .45f; Side(root, l, tip, middle); Side(root, middle, tip, r);
            void Side(Vector3 p, Vector3 q, Vector3 v, Vector3 w)
            {
                var n = Vector3.Cross(q - p, w - p); if (n.Y < 0) n = -n; n = Vector3.Normalize(Vector3.Normalize(n + new Vector3(0, 1e-6f, 0)) + up * .5f); foreach (int face in (int[])[1, -1])
                {
                    var c = new Skin(face > 0 ? 1 : .45f, .5f, tone, face > 0 ? 1 : 0).Color; uint i = green.Add(p, n * face, c, new(p.X, p.Y)), j = green.Add(q, n * face, c, new(q.X, q.Y)), k = green.Add(v, n * face, c, new(v.X, v.Y)), m = green.Add(w, n * face, c, new(w.X, w.Y));
                    if (Vector3.Dot(Vector3.Cross(q - p, v - p), n * face) > 0) { green.Triangle(i, j, k); green.Triangle(i, k, m); } else { green.Triangle(i, k, j); green.Triangle(i, m, k); }
                }
            }
        }
    }
}
