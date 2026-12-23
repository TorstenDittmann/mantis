using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Layout;
using static System.MathF;

namespace MantisProject;

/// <summary>What the siege left in the ward: graves, a gallows, the ram, a well nobody should drink from, and the stairs down to the crypt. The middle stays open for a duel.</summary>
internal static class Ward
{
    // Graves in two rows: the middle of the mound, how it is turned, and what marks it.
    private enum Mark { Cross, Sword, Slab, Stake, Open }
    private static readonly (float X, float Z, float Turn, Mark Mark)[] Graves =
    [
        (-14.9f, 21.2f, .04f, Mark.Slab), (-12.6f, 21.6f, -.06f, Mark.Cross), (-10.4f, 21.3f, .10f, Mark.Stake), (-19.6f, 21.5f, -.05f, Mark.Cross), (-17.3f, 21.3f, .03f, Mark.Open),
        (-19.4f, 25.6f, .08f, Mark.Sword), (-17.1f, 25.4f, -.04f, Mark.Cross), (-14.8f, 25.8f, .02f, Mark.Cross), (-12.5f, 25.3f, -.09f, Mark.Stake), (-19.0f, 29.3f, .05f, Mark.Cross), (-16.6f, 29.2f, -.03f, Mark.Slab), (-14.4f, 29.5f, .12f, Mark.Stake),
    ];
    /// <summary>The middle of the words on the cooper's gravestone, and of the grave that is still open.</summary>
    public static readonly Vector3 Headstone = new Vector3(-14.9f, 0, 21.2f) + new Vector3(.044f, .47f, 1.048f), OpenGrave = new(-17.3f, 0, 21.3f);
    private const float MoundTall = .26f; private static readonly Vector3 Gallows = new(13.2f, 0, 25.6f), Ram = new(8.6f, 0, 27.6f); private const float RamTurn = .52f;
    private static Vector3 Lit(float x, float z) => new(x, Top(x, z) - .012f, z);
    // Somebody still lights candles: on the wall of the stairs, on the ledges that lead up to the wall, and on one of the graves.
    public static readonly Vector3[] Candles =
    [
        new(13.72f, .955f, 3.6f), new(13.80f, .955f, 3.42f), new(17.28f, .955f, 3.55f), new(17.22f, .955f, 3.30f), new(17.36f, .955f, 3.12f),
        new(-21.78f, Ledges[0], 9.78f), new(-21.66f, Ledges[0], 9.70f), new(-21.80f, Ledges[1], 2.22f), new(-21.67f, Ledges[1], 2.31f), new(-22.22f, Walk + .02f, 2.45f), new(-22.34f, Walk + .02f, 2.33f), Lit(-12.36f, 22.93f), Lit(-12.47f, 23.02f),
    ];

    public static void Walls(Level level)
    {
        level.Box(-WardHalf, StairWest, -1, 0, WardNorth, WardSouth); level.Box(StairEast, WardHalf, -1, 0, WardNorth, WardSouth); level.Box(StairWest, StairEast, -1, 0, StairSouth, WardSouth); level.Box(StairWest, StairEast, -1, 0, WardNorth, StairNorth);
    }

    public static void Solids(Level level)
    {
        // The well is round.
        foreach (var (a, b) in (ReadOnlySpan<(float, float)>)[(1.05f, .44f), (.80f, .80f), (.44f, 1.05f)]) level.Box(Well.X - a, Well.X + a, 0, .9f, Well.Z - b, Well.Z + b);
        // The rail around the stairs to the crypt.
        level.Box(StairWest - .5f, StairWest, 0, .95f, StairNorth - .45f, StairSouth); level.Box(StairEast, StairEast + .5f, 0, .95f, StairNorth - .45f, StairSouth); level.Box(StairWest, StairEast, 0, .95f, StairNorth - .45f, StairNorth);
        foreach (int s in (int[])[-1, 1]) level.Box(15.5f + s * 1.78f - .28f, 15.5f + s * 1.78f + .28f, 0, 3, StairSouth - .35f, StairSouth + .2f);
        foreach (var (x, z, _, mark) in Graves) { if (mark == Mark.Open) { level.Box(x - .72f, x + .72f, 0, .24f, z - 1.18f, z + 1.18f); level.Box(x + .85f, x + 1.4f, 0, .36f, z - .7f, z + .7f); continue; } level.Box(x - .22f, x + .22f, 0, .9f, z + .98f, z + 1.2f); }
        foreach (int s in (int[])[-1, 1]) level.Box(Gallows.X + s * 2.1f - .16f, Gallows.X + s * 2.1f + .16f, 0, 4, Gallows.Z - .16f, Gallows.Z + .16f);
        // The ram lies askew, so three boxes follow it.
        for (int k = -2; k <= 2; k++) { var m = Ram + new Vector3(Sin(RamTurn), 0, Cos(RamTurn)) * k * 1.0f; level.Box(m.X - .95f, m.X + .95f, 0, 1.5f, m.Z - .6f, m.Z + .6f); }
    }

    public static void Build(Masonry st)
    {
        foreach (var c in Candles) Kit.Candle(st, c); BuildWell(st); BuildStairhead(st); BuildGraves(st); BuildGallows(st); BuildRam(st); Arrows(st); BuildRoses(st); Siege.Build(st, Top); Stable.Build(st, Top);
    }

    // ---------------------------------------------------------------- well and stairs

    private static void BuildWell(Masonry st)
    {
        const float r = 1.08f; var ring = Kit.Circle(Well, r); for (int k = 0; k < 2; k++) Kit.Row(st, ring, 0, Tau * r, -.04f + k * .38f, .38f, .34f, 0, .62f, 2500 + (uint)k, StoneLook.Rubble, chips: .5f); Kit.Row(st, ring, 0, Tau * r, .70f, .20f, .40f, .07f, .85f, 2503, StoneLook.Rubble, chips: .4f, cut: (p, size) => { if (p.Y > 0) p.Y -= .03f * Pow(Abs(p.Z) / size.Z * 2, 3); return p; });
        // The shaft: a dark drum that opens upward, and black ice below.
        var dark = new Skin(.10f, .5f, -1, 0).Color; st.Core(s => { for (int k = 0; k < 20; k++) { float a = k * Tau / 20, b = (k + 1) * Tau / 20; Vector3 P(float t, float y) => Well + new Vector3(Sin(t) * .76f, y, Cos(t) * .76f); s.Face(P(b, -6), P(a, -6), P(a, .70f), P(b, .70f), dark); } });
        var at = Well + new Vector3(0, 1.6f, 0); st.Work(at, (s, level) =>
        {
            foreach (int e in (int[])[-1, 1]) { Timber.Beam(s, level, Well + new Vector3(e * .93f, .86f, 0), Well + new Vector3(e * .90f, 2.65f, 0), .15f, .15f, (uint)(2510 + e)); Timber.Beam(s, level, Well + new Vector3(e * .90f, 1.95f, 0), Well + new Vector3(e * .48f, 2.55f, 0), .08f, .09f, (uint)(2520 + e)); }
            Timber.Beam(s, level, Well + new Vector3(-1.05f, 2.60f, 0), Well + new Vector3(1.05f, 2.62f, 0), .13f, .14f, 2513); Timber.Round(s, level, [Well + new Vector3(-1.0f, 1.60f, 0), Well + new Vector3(1.0f, 1.60f, 0)], .095f, .095f, 2514);
            // A small roof of boards, half of it gone.
            foreach (int e in (int[])[-1, 1]) for (int k = 0; k < 9; k++) { if (e > 0 && k is 2 or 5 or 6) continue; float x = -1.15f + k * .285f; Timber.Beam(s, level, Well + new Vector3(x, 3.18f, e * .02f), Well + new Vector3(x + .02f, 2.52f, e * .92f), .26f, .028f, (uint)(2530 + k + e * 10 + 10), new Vector3(0, 1, e * .7f), jagB: k % 3 == 0 ? .09f : 0); }
            foreach (int e in (int[])[-1, 1]) foreach (float x in (float[])[-1.0f, 1.0f]) Timber.Beam(s, level, Well + new Vector3(x, 3.12f, 0), Well + new Vector3(x, 2.50f, e * .84f), .08f, .09f, (uint)(2560 + e));
            Bucket(s, level, Well + new Vector3(.62f, .90f, .86f), false);
        }, StoneLook.Wood);
        st.Work(at, (s, level) => { Bucket(s, level, Well + new Vector3(.62f, .90f, .86f), true); Timber.Round(s, level, [Well + new Vector3(1.0f, 1.6f, 0), Well + new Vector3(1.22f, 1.6f, 0), Well + new Vector3(1.24f, 1.34f, .02f), Well + new Vector3(1.40f, 1.33f, .02f)], .016f, .016f, 2571, cell: .08f); }, StoneLook.Iron);
        st.Work(at, (s, level) => { for (int k = 0; k < 7; k++) Timber.Ring(s, level, Well + new Vector3(-.16f + k * .045f, 1.6f, 0), Vector3.UnitX, .112f, .036f, .036f, (uint)(2580 + k), round: 1); Timber.Round(s, level, [Well + new Vector3(.16f, 1.6f, .11f), Well + new Vector3(.17f, .4f, .12f), Well + new Vector3(.16f, -4, .11f)], .018f, .018f, 2590, cell: .5f); }, StoneLook.Rope);
    }

    private static void Bucket(Shape s, int level, Vector3 at, bool iron)
    {
        if (iron) { foreach (float y in (float[])[.05f, .22f]) Timber.Ring(s, level, at + new Vector3(0, y, 0), Vector3.UnitY, .148f + y * .12f, .008f, .028f, 7); Timber.Round(s, level, [at + new Vector3(-.17f, .27f, 0), at + new Vector3(-.15f, .36f, .13f), at + new Vector3(0, .38f, .20f), at + new Vector3(.15f, .36f, .13f), at + new Vector3(.17f, .27f, 0)], .007f, .007f, 8, cell: .06f); return; }
        for (int k = 0; k < 11; k++) { float a = k * Tau / 11; var o = new Vector3(Sin(a), 0, Cos(a)); Timber.Beam(s, level, at + o * .135f, at + o * .165f + new Vector3(0, .29f, 0), .018f, .082f, (uint)(20 + k), Vector3.Cross(o, Vector3.UnitY)); }
    }

    private static void BuildStairhead(Masonry st)
    {
        // A low wall around the hole, and an arch where the steps begin.
        float length = StairSouth - StairNorth + .45f; var west = Kit.Line(new(StairWest, StairSouth), new(StairWest, StairNorth - .45f)); var east = Kit.Line(new(StairEast, StairNorth - .45f), new(StairEast, StairSouth)); var north = Kit.Line(new(StairWest, StairNorth), new(StairEast, StairNorth)); uint seed = 2600;
        foreach (var (track, run) in (ReadOnlySpan<(Course, float)>)[(west, length), (east, length), (north, StairEast - StairWest)])
        {
            for (int k = 0; k < 2; k++) Kit.Row(st, track, 0, run, -.02f + k * .39f, .39f, .5f, 0, .68f, ++seed, chips: .35f); Kit.Row(st, track, 0, run, .76f, .19f, .55f, .05f, 1.0f, ++seed, chips: .4f, cut: (p, size) => { if (p.Y > 0) p.Y -= .05f * Abs(p.Z) / size.Z * 2; return p; });
        }
        const float half = 1.5f, middle = 15.5f, rise = 2.2f; foreach (int s in (int[])[-1, 1]) for (int k = 0; k < 6; k++) st.Block(new Vector3(middle + s * 1.78f, (k + .5f) * rise / 6, StairSouth - .07f), new(.54f - (k is 0 or 5 ? 0 : .06f), rise / 6 - .01f, .54f), Quaternion.Identity, (uint)(2620 + k + (s > 0 ? 8 : 0)), .025f, .008f, .35f);
        st.Arch(new(middle, rise, StairSouth - .07f), Vector3.UnitX, Vector3.UnitZ, half, .42f, .5f, 1, 2640, 2.4f, .4f); st.Block(new Vector3(middle, rise + 2.12f, StairSouth - .07f), new(.42f, .52f, .56f), Quaternion.Identity, 2660, .03f, .01f, .2f);
    }

    // ---------------------------------------------------------------- the dead

    private static void BuildGraves(Masonry st)
    {
        uint seed = 2700; foreach (var (x, z, turn, mark) in Graves)
        {
            seed += 20; uint s0 = seed; var at = new Vector3(x, 0, z); var place = Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at); var spin = Quaternion.CreateFromYawPitchRoll(turn, 0, 0); var head = new Vector3(0, 0, 1.08f); var dice = new Dice((int)seed);
            void Wood(Action<Shape, int> build) => st.Work(at + new Vector3(0, .5f, 0), (all, level) => { var s = new Shape(); build(s, level); all.Append(s, place); }, StoneLook.Wood);
            if (mark != Mark.Open) for (int k = 0; k < 11; k++) { float a = k * Tau / 11 + dice.Swing(.2f); var size = new Vector3(dice.Range(.18f, .32f), dice.Range(.13f, .2f), dice.Range(.16f, .26f)); st.Block(Vector3.Transform(new Vector3(Sin(a) * .56f, .05f, Cos(a) * 1.0f), place), size, Quaternion.CreateFromYawPitchRoll(dice.Range(0, 6), dice.Swing(.2f), dice.Swing(.2f)), s0 * 7 + (uint)k, .04f, .012f, .7f, look: StoneLook.Rubble); }
            switch (mark)
            {
                case Mark.Cross: { float lean = dice.Swing(.12f), tall = dice.Range(.95f, 1.25f); Wood((s, level) => { Vector3 P(float a, float y) => head + new Vector3(a + lean * y, y, lean * .4f * y); Timber.Beam(s, level, P(0, -.1f), P(0, tall), .085f, .06f, s0, Vector3.UnitZ); Timber.Beam(s, level, P(-.31f, tall * .70f), P(.31f, tall * .70f + lean * .1f), .055f, .08f, s0 + 1); }); st.Work(at + new Vector3(0, .5f, 0), (all, level) => { var s = new Shape(); for (int k = 0; k < 3; k++) Timber.Ring(s, level, head + new Vector3(lean * tall * .7f, tall * .70f + (k - 1) * .02f, 0), Vector3.Normalize(new Vector3(k - 1, 1, 0)), .068f, .013f, .013f, s0, round: 1); all.Append(s, place); }, StoneLook.Rope); break; }
                case Mark.Stake: Wood((s, level) => Timber.Beam(s, level, head + new Vector3(0, -.1f, 0), head + new Vector3(.06f, .72f, .03f), .16f, .035f, s0, Vector3.UnitZ, jagB: .05f)); break;
                case Mark.Slab: st.Work(at + new Vector3(0, .4f, 0), (shape, level) => shape.Hew(new(.58f, .95f, .14f), p => { float up = p.Y + .475f, over = Max(0, up - .72f) / .23f; p.X *= Sqrt(Max(.05f, 1 - over * over * .85f)); return Vector3.Transform(head + new Vector3(p.X, up - .08f, p.Z + up * .07f), place); }, new(1, .5f, .6f), s0, level, .03f, .01f, .6f, .09f)); break;
                case Mark.Sword: Sword(st, Vector3.Transform(head, place), spin, s0); break;
                case Mark.Open:
                    // Four boards hold its edges, and the spade still stands in the earth beside it.
                    Wood((s, level) => { foreach (int e in (int[])[-1, 1]) { Timber.Beam(s, level, new(e * .66f, .11f, -1.16f), new(e * .66f, .13f, 1.16f), .07f, .24f, s0 + (uint)(e + 1)); Timber.Beam(s, level, new(-.62f, .11f, e * 1.12f), new(.62f, .12f, e * 1.12f), .24f, .07f, s0 + (uint)(e + 5), Vector3.UnitZ); } Timber.Round(s, level, [new(1.02f, .30f, .3f), new(1.18f, 1.42f, .38f)], .019f, .017f, s0 + 9); Timber.Beam(s, level, new(1.10f, 1.43f, .36f), new(1.27f, 1.41f, .40f), .03f, .035f, s0 + 10, round: .8f); });
                    st.Work(at - new Vector3(0, .6f, 0), (all, level) => { var s = new Shape(); Pit(s, level); all.Append(s, place); }, StoneLook.Earth);
                    break;
            }
        }
    }

    // How a grave looks from above: crumbled at its rim, straight where the spade went down, with a little snow on the bottom.
    private static void Pit(Shape s, int level)
    {
        ReadOnlySpan<(float In, float Y)> line = [(-.03f, .035f), (.03f, .050f), (.09f, .030f), (.13f, -.05f), (.145f, -.20f), (.150f, -.45f), (.155f, -.70f), (.165f, -.95f), (.170f, -1.20f), (.185f, -1.40f), (.25f, -1.50f), (.42f, -1.52f), (.60f, -1.50f)];
        int around = level == 0 ? 120 : level == 1 ? 60 : 28, n = line.Length, first = s.Vertices.Count, start = s.Indices.Count; const float wide = .64f, tall = 1.12f, loop = 4 * (wide + tall);
        for (int k = 0; k < n; k++) for (int j = 0; j <= around; j++)
        {
            float way = loop * (j % around) / around, hx = wide - line[k].In, hz = Max(.05f, tall - line[k].In * (k > 10 ? 1.4f : 1)); Vector2 p;
            if (way < 2 * wide) p = new(-wide + way, -tall); else if (way < 2 * wide + 2 * tall) p = new(wide, -tall + way - 2 * wide); else if (way < 4 * wide + 2 * tall) p = new(wide - (way - 2 * wide - 2 * tall), tall); else p = new(-wide, tall - (way - 4 * wide - 2 * tall));
            // The corners are round, and every cut of the spade left a shallow hollow.
            var o = new Vector2(p.X / wide, p.Y / tall); float corner = Abs(o.X * o.Y); p = new(o.X * hx * (1 - .07f * corner * corner), o.Y * hz * (1 - .05f * corner * corner)); float deep = Relief.Smooth(0, -.12f, line[k].Y) * Relief.Smooth(-1.5f, -1.38f, line[k].Y);
            var at = new Vector3(p.X, line[k].Y, p.Y); float hollow = .020f * deep * Abs(Sin(way * PI / .19f)) + .030f * (Relief.Cloud(new(at.X * 3.1f, at.Y * 2.3f, at.Z * 3.1f), 3, 57) - .5f); var inward = -Vector3.Normalize(new Vector3(o.X * Abs(o.X) * Abs(o.X), 0, o.Y * Abs(o.Y) * Abs(o.Y)) + new Vector3(1e-5f)); at -= inward * hollow; if (k > 9 || k < 3) at.Y += .030f * (Relief.Cloud(new(at.X * 5, 3, at.Z * 5), 2, 58) - .5f);
            float light = float.Lerp(.16f, 1, Relief.Smooth(-1.5f, .02f, line[k].Y)); s.Add(at, Vector3.UnitY, new Skin(light, .5f, 0, k < 3 ? 1 : k > 9 ? .62f : .15f).Color);
        }
        uint middle = s.Add(new(0, -1.47f, 0), Vector3.UnitY, new Skin(.2f, .5f, 0, .7f).Color); uint A(int k, int j) => (uint)(first + k * (around + 1) + j);
        for (int k = 0; k + 1 < n; k++) for (int j = 0; j < around; j++) s.Quad(A(k, j), A(k + 1, j), A(k + 1, j + 1), A(k, j + 1)); for (int j = 0; j < around; j++) s.Triangle(A(n - 1, j), middle, A(n - 1, j + 1));
        s.Soften(first, start);
    }

    // A plain arming sword that stands in the ground, rusted through the winter.
    private static void Sword(Masonry st, Vector3 at, Quaternion turn, uint seed) => st.Work(at + new Vector3(0, .5f, 0), (s, level) =>
    {
        Vector3 P(float x, float y, float z = 0) => at + Vector3.Transform(new Vector3(x + y * .07f, y, z + y * .03f), turn); var flat = Vector3.Transform(Vector3.UnitZ, turn);
        Timber.Beam(s, level, P(0, -.05f), P(0, .74f), .046f, .007f, seed, flat, round: .9f); Timber.Round(s, level, [P(-.105f, .735f), P(0, .752f), P(.105f, .735f)], .011f, .013f, seed + 1, cell: .05f); Timber.Round(s, level, [P(0, .75f), P(0, .88f)], .015f, .012f, seed + 2, cell: .05f); Timber.Ring(s, level, P(0, .905f), flat, .014f, .024f, .024f, seed + 3, round: 1);
    }, StoneLook.Iron);

    private static void BuildGallows(Masonry st)
    {
        var g = Gallows; const float half = 2.1f, top = 3.9f; st.Work(g + new Vector3(0, 2, 0), (s, level) =>
        {
            foreach (int e in (int[])[-1, 1]) { Timber.Beam(s, level, g + new Vector3(e * half, -.1f, 0), g + new Vector3(e * half + e * .03f, top, .02f), .24f, .24f, (uint)(2900 + e), rough: .014f); foreach (int f in (int[])[-1, 1]) Timber.Beam(s, level, g + new Vector3(e * half, 1.0f, f * .08f), g + new Vector3(e * half, .02f, f * .85f), .12f, .13f, (uint)(2905 + e + f * 3)); Timber.Beam(s, level, g + new Vector3(e * (half - .05f), top - .85f, 0), g + new Vector3(e * (half - .85f), top - .05f, 0), .12f, .14f, (uint)(2912 + e)); }
            Timber.Beam(s, level, g + new Vector3(-half - .5f, top + .10f, .02f), g + new Vector3(half + .55f, top + .12f, .02f), .22f, .25f, 2916, sag: .03f, rough: .014f);
            // The stool lies where it was kicked.
            for (int k = 0; k < 3; k++) { float a = k * Tau / 3; Timber.Round(s, level, [g + new Vector3(-.75f + .10f * Cos(a), .16f + .10f * Sin(a), .55f), g + new Vector3(-.70f + .17f * Cos(a), .16f + .15f * Sin(a), .95f)], .018f, .014f, (uint)(2920 + k)); } Timber.Round(s, level, [g + new Vector3(-.76f, .16f, .50f), g + new Vector3(-.755f, .16f, .56f)], .165f, .165f, 2925, cell: .1f);
        }, StoneLook.Wood);
        st.Work(g + new Vector3(0, 2, 0), (s, level) =>
        {
            // One noose is whole, one is cut, one holds the rope's end only.
            foreach (var (x, low, whole) in (ReadOnlySpan<(float, float, bool)>)[(-1.05f, 2.35f, true), (.15f, 2.95f, false), (1.2f, 2.2f, true)])
            {
                for (int k = 0; k < 3; k++) Timber.Ring(s, level, g + new Vector3(x + k * .042f - .04f, top + .11f, .02f), Vector3.UnitX, .185f, .034f, .034f, (uint)(2930 + k), round: 1); float knot = low + (whole ? .34f : 0); Timber.Round(s, level, [g + new Vector3(x, top - .06f, .03f), g + new Vector3(x + .02f, (top + knot) / 2, .05f), g + new Vector3(x + .03f, knot, .04f)], .017f, .016f, 2935, jag: whole ? 0 : .05f); if (!whole) continue;
                for (int k = 0; k < 6; k++) Timber.Ring(s, level, g + new Vector3(x + .03f, knot - .02f - k * .032f, .04f), Vector3.UnitY, .023f, .030f, .030f, (uint)(2940 + k), round: 1); Timber.Ring(s, level, g + new Vector3(x + .03f, low + .0f, .04f), new Vector3(.3f, 0, 1), .15f, .032f, .032f, 2950, round: 1);
            }
        }, StoneLook.Rope);
    }

    // The ram that broke the first gate: an oak trunk with an iron head, hung in a frame on wheels whose roof has burnt away.
    private static void BuildRam(Masonry st)
    {
        var place = Matrix4x4.CreateRotationZ(-.05f) * Matrix4x4.CreateRotationY(RamTurn) * Matrix4x4.CreateTranslation(Ram); void Part(ShaderMaterial look, Action<Shape, int> build) => st.Work(Ram + new Vector3(0, 1, 0), (all, level) => { var s = new Shape(); build(s, level); all.Append(s, place); }, look);
        const float half = .74f, length = 4.2f; Part(StoneLook.Charred, (s, level) =>
        {
            foreach (int e in (int[])[-1, 1]) { Timber.Beam(s, level, new(e * half, .56f, -length / 2), new(e * half, .58f, length / 2), .20f, .22f, (uint)(3000 + e), rough: .014f); Timber.Beam(s, level, new(e * half, 2.15f, -length / 2 + .4f), new(e * half, 2.18f, e > 0 ? length / 2 - .3f : .4f), .15f, .16f, (uint)(3005 + e), rough: .014f, jagB: e < 0 ? .3f : 0); }
            for (int k = 0; k < 4; k++) { float z = -length / 2 + .5f + k * (length - 1) / 3; foreach (int e in (int[])[-1, 1]) if (!(e < 0 && k == 3)) Timber.Beam(s, level, new(e * half, .66f, z), new(e * half, 2.10f, z), .15f, .15f, (uint)(3010 + k + e * 4 + 4), rough: .012f); if (k < 3) Timber.Beam(s, level, new(-half, 2.16f, z), new(half, 2.17f, z), .13f, .14f, (uint)(3024 + k), rough: .012f); Timber.Beam(s, level, new(-half, .60f, z + .2f), new(half, .60f, z + .2f), .15f, .15f, (uint)(3030 + k)); }
            for (int k = 0; k < 3; k++) { float z = -length / 2 + .5f + k * (length - 1) / 3; foreach (int e in (int[])[-1, 1]) Timber.Beam(s, level, new(e * (half + .1f), 2.2f, z), new(e * .05f, k == 1 && e > 0 ? 2.75f : 3.0f, z), .11f, .12f, (uint)(3040 + k + e * 4 + 4), rough: .014f, jagB: k == 1 ? .2f : 0); }
            for (int k = 0; k < 5; k++) if (k != 2) Timber.Beam(s, level, new(half + .22f - k * .17f, 2.18f + k * .17f, -length / 2 + .1f), new(half + .22f - k * .17f, 2.18f + k * .17f, -length / 2 + .1f + 1.4f + .4f * (k % 3)), .19f, .03f, (uint)(3060 + k), new Vector3(1, 1, 0), jagB: .3f);
        });
        Part(StoneLook.Wood, (s, level) => { Timber.Sweep(s, level, 3080, 4.9f, t => new(0, 1.18f - .10f * t, -2.0f + 4.9f * t), _ => Vector3.UnitY, t => new Vector2(.52f - .08f * t), 1, new Skin(1, .5f, .3f), .3f, .02f, jagA: .08f); foreach (float z in (float[])[-1.35f, 1.35f]) foreach (int e in (int[])[-1, 1]) if (!(z > 0 && e < 0)) Timber.Wheel(s, null, level, new(e * 1.0f, .45f, z), new(1, e * .06f, 0), .46f, 8, (uint)(3090 + e + (z > 0 ? 3 : 0)), .1f); });
        Part(StoneLook.Iron, (s, level) => { foreach (float z in (float[])[-1.35f, 1.35f]) foreach (int e in (int[])[-1, 1]) if (!(z > 0 && e < 0)) Timber.Wheel(s, s, level, new(e * 1.0f, .45f, z), new(1, e * .06f, 0), .46f, 8, 3110); Timber.Sweep(s, level, 3111, .62f, t => new(0, 1.09f - .013f * t, 2.62f + .62f * t), _ => Vector3.UnitY, t => new Vector2(.50f * Sqrt(Max(.02f, 1 - Pow(t, 5) * .97f))), 1, new Skin(1, .5f, .7f), .08f, .006f); foreach (float z in (float[])[-1.7f, -.5f, .8f, 1.9f]) Timber.Ring(s, level, new(0, 1.18f - .10f * (z + 2) / 4.9f, z), new Vector3(0, -.02f, 1), .262f - .008f * z, .014f, .06f, 3115); });
        Part(StoneLook.Rope, (s, level) => { foreach (float z in (float[])[-1.05f, 1.0f]) foreach (int e in (int[])[-1, 1]) Timber.Round(s, level, [new(e * .30f, 2.12f, z), new(e * .285f, 1.4f, z), new(e * .20f, .94f, z), new(0, .86f, z)], .024f, .024f, (uint)(3120 + e), cell: .15f); });
        // A dead fire burnt here afterwards.
    }

    // ---------------------------------------------------------------- roses

    // One bush holds the corner below the bell tower, the other the chapel's eastern pier.
    public static readonly Vector3[] Torches = [new(-18.7f, 2.9f, WardNorth), new(12.7f, 2.9f, WardNorth)];
    private static void BuildRoses(Masonry st)
    {
        foreach (var t in Torches) Kit.Torch(st, t, Vector3.UnitZ, 6090 + (uint)Abs(t.X));
        var west = new Vector3(-15.6f, 0, WardNorth); Roses.Climb(st, west, Vector3.UnitZ, 12.5f, 6.2f, 9, 6100, (u, h) => west.X + u < -10.4f && h < 13.2f); var side = new Vector3(-WardHalf, 0, -8.6f); Roses.Climb(st, side, Vector3.UnitX, 8.5f, 3.4f, 5, 6400, (u, h) => side.Z - u < -4.4f && side.Z - u > WardNorth + .1f && h < 7.4f);
        var east = new Vector3(11.4f, 0, WardNorth); Roses.Climb(st, east, Vector3.UnitZ, 10, 4.2f, 6, 6700, (u, h) => east.X + u > 10.3f && h < 11.4f);
        foreach (var (at, wide, count) in (ReadOnlySpan<(Vector3, float, int)>)[(west + new Vector3(0, 0, 1), 2.6f, 40), (side + new Vector3(.9f, 0, 0), 1.8f, 18), (east + new Vector3(0, 0, .9f), 2.0f, 24)]) Roses.Fallen(st, at, wide, count, 6900 + (uint)count, Top);
    }

    // ---------------------------------------------------------------- arrows

    /// <summary>Arrows that nobody pulled out. They stand in the snow, in timber and between stones, slanted the way they came.</summary>
    private static void Arrows(Masonry st)
    {
        var dice = new Dice(3200); void Shoot(Vector3 tip, Vector3 way, uint seed) => st.Work(tip, (s, level) =>
        {
            way = Vector3.Normalize(way); var back = tip - way * .68f; var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); var up = Vector3.Cross(side, way); Timber.Round(s, Math.Max(1, level), [tip + way * .05f, back], .0048f, .0048f, seed, cell: .7f, rough: 0); if (level > 1) return;
            for (int k = 0; k < 3; k++) { float a = k * Tau / 3 + .3f; var o = side * Cos(a) + up * Sin(a); Vector3 p = back + way * .03f, q = back + way * .17f; var c = new Skin(1, .5f, .9f).Color; s.Face(p + o * .005f, q + o * .004f, q + o * .008f, p + o * .024f, c); s.Face(q + o * .004f, p + o * .005f, p + o * .024f, q + o * .008f, c); }
        }, StoneLook.Shaft);
        for (int k = 0; k < 90; k++) { float x = dice.Swing(20), z = dice.Range(-9, 30); if (Abs(x) < 7.5f && z is > 2 and < 18 && dice.Chance(.75f) || x is > 13 and < 18 && z < 5) continue; Shoot(new(x, -.02f, z), new(dice.Swing(.3f), -dice.Range(.7f, 1.3f), -dice.Range(.4f, .9f)), 3300 + (uint)k); }
        for (int k = 0; k < 8; k++) Shoot(new(-WardHalf + .8f * dice.Next(), Ledges[k % 2] - .01f, k % 2 == 0 ? dice.Range(6.6f, 9.8f) : dice.Range(2.2f, 5.6f)), new(-.3f + dice.Swing(.2f), -1, -.5f), 3400 + (uint)k);
        for (int k = 0; k < 12; k++) { var m = Vector3.Transform(new Vector3(dice.Swing(.2f), 1.42f, dice.Range(-1.8f, 1.8f)), Matrix4x4.CreateRotationY(RamTurn) * Matrix4x4.CreateTranslation(Ram)); Shoot(m, new(dice.Swing(.4f), -1, dice.Range(.1f, .8f)), 3420 + (uint)k); }
    }

    // ---------------------------------------------------------------- ground

    private static float Mound(float x, float z)
    {
        float high = 0; foreach (var (gx, gz, turn, mark) in Graves) { if (mark == Mark.Open) { float e = Max(0, 1 - Pow((x - gx - 1.12f) / .74f, 2) - Pow((z - gz) / 1.35f, 2)); high = Max(high, .41f * e * e); continue; } float a = x - gx, b = z - gz, u = a * Cos(turn) - b * Sin(turn), v = a * Sin(turn) + b * Cos(turn), d = Pow(Abs(u) / .66f, 2.4f) + Pow(Abs(v) / 1.16f, 2.4f); high = Max(high, MoundTall * Relief.Smooth(1, 0, d)); } return high;
    }
    private static float Wall(float x, float z) => Min(Min(x + WardHalf, WardHalf - x), Min(z - WardNorth + (Abs(x) < 10 ? -1 : 0), WardSouth - z));
    private static float Hole(float x, float z) => Max(Abs(x - 15.5f) - 1.5f, Max(StairNorth - z, z - StairSouth));
    /// <summary>Height of the snow in the ward.</summary>
    public static float Top(float x, float z) { float wall = Wall(x, z), drift = .34f * Pow(Relief.Smooth(1.5f, -.1f, wall), 2) * (.6f + .5f * Relief.Noise(new(x * .4f, 0, z * .4f), 21)); if (Abs(x) < 3.4f && z > 28) drift = 0; drift *= 1 - .85f * Stable.Dry(x, z); return .006f + .014f * Relief.Cloud(new(x * 1.3f, 1, z * 1.3f), 2, 5) + drift + Mound(x, z) + (x > 16 ? Curtain.Heap(x, z) * .92f : 0); }

    public static void Ground(Shape s)
    {
        Vector4 Skin(float x, float z)
        {
            // Feet have trodden a way from the gate to the chapel and to the stairs.
            float way = Min(Abs(x - Pass.Track(z)) - .3f, Max(Abs((x - 15.5f) * .8f + (z - 4) * .75f) * .8f, 4 - z)), trod = Exp(-Pow(Max(0, way) / 1.5f, 2)), wall = Wall(x, z), mound = Mound(x, z) + (x > 16 ? Curtain.Heap(x, z) : 0), graves = Relief.Smooth(-8.4f, -10, x) * Relief.Smooth(18, 19.5f, z);
            float deep = .62f - .34f * trod + .34f * Relief.Cloud(new(x * .33f, 4, z * .33f), 3, 6) + .4f * Relief.Smooth(1.6f, .2f, wall) + .25f * Relief.Smooth(0, .2f, mound) + .12f * graves - .62f * Stable.Dry(x, z); return new(.55f + .45f * Relief.Smooth(0, 1.8f, wall), Math.Clamp(deep, 0, 1), 1 - Math.Clamp(graves + 4 * mound, 0, 1), 1);
        }
        bool Cut(float x, float z) => Hole(x, z) < .1f || Sqrt(Pow(x - Well.X, 2) + Pow(z - Well.Z, 2)) < .9f || Abs(x + 17.3f) < .60f && Abs(z - 21.3f) < 1.05f;
        // Around the graves the sheet is twice as fine. Where the two meet, the fine one keeps to the coarse one's edges.
        const float west = -WardHalf - .05f, south = WardSouth + .05f, cell = (2 * WardHalf + .1f) / 220, east = west + 66 * cell, north = south - 66 * cell;
        float Fine(float x, float z)
        {
            if (Abs(x - east) < .01f) { float t = (south - z) / cell, k = Floor(t + .01f); return float.Lerp(Top(x, south - k * cell), Top(x, south - (k + 1) * cell), Math.Clamp(t - k, 0, 1)); }
            if (Abs(z - north) < .01f) { float t = (x - west) / cell, k = Floor(t + .01f); return float.Lerp(Top(west + k * cell, z), Top(west + (k + 1) * cell, z), Math.Clamp(t - k, 0, 1)); }
            return Top(x, z);
        }
        Kit.Floor(s, west, WardHalf + .05f, WardNorth - .05f, south, cell, Top, Skin, (x, z) => x < east && z > north || Cut(x, z), true); Kit.Floor(s, west, east, north, south, cell / 2, Fine, Skin, Cut, true);
        // The rubble goes on through the breach and down outside.
        Kit.Floor(s, WardHalf, WardHalf + 9, Curtain.BreachZ - 6, Curtain.BreachZ + 6, .3f, (x, z) => Curtain.Heap(x, z) * .92f - 2.4f * Relief.Smooth(25, 29, x) - .2f, (x, z) => new(.8f, .8f, 0, 1), (x, z) => x < 25.1f && Abs(z - Curtain.BreachZ) > 1.6f);
    }
}
