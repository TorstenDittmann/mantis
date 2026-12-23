using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Layout;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The bridge over the gorge: two tall piers, two whole arches and a middle one that fell. A beam that somebody laid across still
/// joins its stumps. The ramp from the bridge up to the gate belongs to it too.
/// </summary>
internal static class Crossing
{
    private const float Rail = .45f, RailTall = .86f, Deck = 1.15f, Side = BridgeHalf + Rail;
    // Piers in Z, the arches between them, and their springing heights.
    private const float SouthPierNorth = 72.7f, SouthPierSouth = 77.3f, NorthPierNorth = 57.2f, NorthPierSouth = 61.8f;
    // The stretches of parapet that still stand on the west and the east side.
    private static readonly (int Side, float From, float To)[] Rails = [(-1, 74.4f, 84.6f), (1, 71.2f, 79.2f), (1, 81.4f, 84.6f), (-1, 50, 62.6f), (1, 50, 55.4f), (1, 57.6f, 61)];
    private const float BeamNorth = GapNorth - 1.15f, BeamSouth = GapSouth + 1.25f;

    public static void Solids(Level level)
    {
        level.Box(-Side, Side, BridgeHeight - 1, BridgeHeight, GapSouth, BridgeSouth); level.Box(-Side, Side, BridgeHeight - 1, BridgeHeight, BridgeNorth, GapNorth);
        level.Box(-1.2f - BeamHalf, -1.2f + BeamHalf, BridgeHeight - .45f, BridgeHeight, GapNorth, GapSouth);
        foreach (var (side, from, to) in Rails) level.Box(side < 0 ? -Side : BridgeHalf, side < 0 ? -BridgeHalf : Side, BridgeHeight - 1, BridgeHeight + RailTall, from, to);
        // The ramp to the gate between its walls.
        level.Box(-6.6f, 6.6f, BridgeHeight - 6, BridgeHeight, GateSouth, BridgeNorth); level.Slope(-6.6f, 6.6f, GateSouth, BridgeNorth, 0, BridgeHeight);
        foreach (int s in (int[])[-1, 1]) for (int k = 0; k < 8; k++) level.Box(s < 0 ? -7.05f : 6.6f, s < 0 ? -6.6f : 7.05f, -8, Ramp(42.5f + k) + RailTall, 42 + k, 43 + k);
        foreach (int s in (int[])[-1, 1]) level.Box(s < 0 ? -7.05f : Side - .4f, s < 0 ? -Side + .4f : 7.05f, -8, BridgeHeight + RailTall, 49.6f, 50);
    }

    public static float Ramp(float z) => float.Lerp(0, BridgeHeight, Math.Clamp((z - GateSouth) / (BridgeNorth - GateSouth), 0, 1));

    public static void Build(Masonry st, Gothic far)
    {
        var way = new Masonry.Way(11, p => .22f, p => .01f + .6f * Relief.Smooth(1.6f, .2f, Min(Abs(p.Z - GapSouth - .3f), Abs(p.Z - GapNorth + .3f))), p => .45f, Look: StoneLook.Rubble);
        const float top = BridgeHeight - .34f, arch = .52f, small = (BridgeSouth + .3f - SouthPierSouth) / 2, wide = (SouthPierNorth - NorthPierSouth) / 2; const float springSmall = top - .45f - arch - small, springWide = top - .25f - arch - wide; const float middle = (SouthPierNorth + NorthPierSouth) / 2;
        foreach (int s in (int[])[-1, 1])
        {
            // Spandrels: the walls between the arches and the deck, on both sides and on both halves.
            foreach (bool south in (bool[])[true, false])
            {
                float from = south ? GapSouth + .15f : BridgeNorth - .2f, to = south ? BridgeSouth + .5f : GapNorth - .15f, near = south ? SouthPierSouth : BridgeNorth, half = south ? small : (NorthPierNorth - BridgeNorth) / 2, c = near + half, spring = south ? springSmall : top - .45f - arch - half;
                float U(float z) => s < 0 ? z - from : to - z; Gap Open(float a, float b, float low, float high, float round = 1e9f) => new(Min(U(a), U(b)), Max(U(a), U(b)), low, high, round, false);
                var a = new Vector2(s * Side, s < 0 ? from : to); var b = new Vector2(s * Side, s < 0 ? to : from);
                st.Wall(a, b, -24, top, way with { Seed = 11 + s + (south ? 5 : 0) }, Open(c - half, c + half, -99, spring), Open(c - half - arch + .06f, c + half + arch - .06f, spring, spring + half + arch - .06f, spring), Open(middle - wide, middle + wide, -99, springWide), Open(middle - wide - arch + .06f, middle + wide + arch - .06f, springWide, springWide + wide + arch - .06f, springWide));
            }
        }
        foreach (bool south in (bool[])[true, false])
        {
            float near = south ? SouthPierSouth : BridgeNorth, half = south ? small : (NorthPierNorth - BridgeNorth) / 2, spring = south ? springSmall : top - .45f - arch - half;
            st.Arch(new(0, spring, near + half), Vector3.UnitZ, Vector3.UnitX, half, arch, 2 * Side + .06f, 6, south ? 501u : 502u, look: StoneLook.Rubble, stone: .5f, bevel: .03f, chips: .4f);
        }
        float broken = Acos((GapSouth + .35f - middle) / (wide + arch)); st.Arch(new(0, springWide, middle), Vector3.UnitZ, Vector3.UnitX, wide, arch, 2 * Side + .06f, 6, 503, look: StoneLook.Rubble, stone: .52f, toLeft: broken + .10f, toRight: broken + .10f, bevel: .03f, chips: .6f, gone: (k, r) => Abs(k) > 12 && new Dice(k, r, 4).Chance(.45f));
        // Piers with prows against the wind and the water that once ran here, going down into the mist.
        foreach (var (north, south) in (ReadOnlySpan<(float, float)>)[(NorthPierNorth, NorthPierSouth), (SouthPierNorth, SouthPierSouth)])
        {
            float mid = (north + south) / 2; int e = north < 60 ? 3 : 7; float high = springWide; st.Wall(new(-Side, south), new(Side, south), -24, Max(high, springSmall) + .2f, way with { Seed = e }); st.Wall(new(Side, north), new(-Side, north), -24, Max(high, springSmall) + .2f, way with { Seed = e + 1 });
            foreach (int s in (int[])[-1, 1])
            {
                var tip = new Vector2(s * (Side + 2.1f), mid); Vector2 a = new(s * Side, s < 0 ? north : south), b = new(s * Side, s < 0 ? south : north);
                st.Wall(a, tip, -24, -9.2f, way with { Seed = e + 20 + s }); st.Wall(tip, b, -24, -9.2f, way with { Seed = e + 30 + s });
                // Its cap falls back to the pier in steps.
                for (int k = 0; k < 6; k++) { float t = k / 6f, u = 1 - t; var at = new Vector3(s * (Side + 1.05f * u), -9.2f + k * .42f, mid); int hand = s; st.Work(at, (shape, level) => shape.Hew(new(2.1f * u + .10f, .46f, (south - north) * u + .10f), p => { float x = (p.X * hand + 1.05f * u + .05f) / (2.1f * u + .1f); return new(at.X + p.X, at.Y + .2f + p.Y - (p.Y > 0 ? .16f * x : 0), at.Z + p.Z * Max(.04f, 1 - x)); }, new(1, .5f, .13f * k), (uint)(600 + k + e), level, .04f, .014f, .3f, .22f), StoneLook.Rubble); }
                far.Dark.Face(new(a.X * .98f, -9.3f, a.Y), new(tip.X * .97f, -9.3f, tip.Y), new(tip.X * .97f, -24, tip.Y), new(a.X * .98f, -24, a.Y), new Skin(.1f).Color);
            }
            st.Core(new(-Side + .13f, -24, north + .13f), new(Side - .13f, springWide + .1f, south - .13f));
            for (int k = 0; k < 4; k++) { float low = -125 + k * 25.3f, high1 = k == 3 ? -23.9f : low + 25.3f, grow = .5f + .9f * (3 - k); far.Box(new(-Side - grow, low, north - grow * .8f), new(Side + grow, high1 - .5f, south + grow * .8f), .8f); foreach (int s in (int[])[-1, 1]) far.Drum(new(s * (Side + grow), mid), 4, low, high1 - .5f, (south - north) / 2 + grow * .8f, (south - north) / 2 + grow * .5f, 0); }
        }
        st.Core(new(-Side + .13f, top - .55f, GapSouth + .9f), new(Side - .13f, top - .02f, BridgeSouth)); st.Core(new(-Side + .13f, top - .55f, BridgeNorth), new(Side - .13f, top - .02f, GapNorth - .9f));

        // A course along both edges carries the parapets.
        foreach (int s in (int[])[-1, 1]) foreach (var (from, to) in (ReadOnlySpan<(float, float)>)[(GapSouth + .1f, BridgeSouth + .3f), (BridgeNorth, GapNorth - .1f)])
            Kit.Row(st, s < 0 ? Kit.Line(new(-Side, from), new(-Side, to)) : Kit.Line(new(Side, to), new(Side, from)), 0, to - from, top, .32f, Rail + .05f, .14f, .9f, (uint)(520 + s + from), StoneLook.Rubble, chips: .5f);
        uint seed = 540; foreach (var (side, from, to) in Rails)
        {
            var track = side < 0 ? Kit.Line(new(-Side, from), new(-Side, to)) : Kit.Line(new(Side, to), new(Side, from)); float run = to - from; seed += 10;
            Kit.Row(st, track, 0, run, BridgeHeight - .03f, .36f, Rail - .02f, -.02f, .72f, seed, StoneLook.Rubble, chips: .45f); Kit.Row(st, track, .1f, run - .1f, BridgeHeight + .33f, .33f, Rail - .03f, -.03f, .8f, seed + 1, StoneLook.Rubble, chips: .5f, gone: p => Min(p.Z - from, to - p.Z) < .9f && new Dice((int)(p.Z * 9)).Chance(.5f));
            Kit.Row(st, track, .55f, run - .5f, BridgeHeight + .66f, .20f, Rail + .04f, .04f, 1.05f, seed + 2, StoneLook.Rubble, chips: .5f, cut: (p, size) => { if (p.Y > 0) p.Y -= .05f * Abs(p.Z) / size.Z * 2; return p; });
        }

        // Where it broke: slabs of the deck lie bare and the courses below end raggedly.
        var dice = new Dice(606);
        foreach (int e in (int[])[-1, 1])
        {
            float edge = e > 0 ? GapSouth : GapNorth;
            for (int layer = 0; layer < 3; layer++) for (int k = 0; k < 7; k++)
            {
                float x = -Side + (k + .5f) * 2 * Side / 7; if (layer == 0 && Abs(x + 1.2f) < .95f) continue; float long_ = dice.Range(.8f, 1.1f), start = layer == 0 ? dice.Range(-.02f, .03f) : dice.Range(.05f, .5f) * layer * .7f;
                st.Block(new Vector3(x, BridgeHeight - .16f - layer * .33f - (layer == 0 ? .012f : 0), edge + e * (start + long_ / 2)), new(2 * Side / 7 - .02f, .32f, long_), Quaternion.CreateFromYawPitchRoll(dice.Swing(.02f), layer == 0 ? 0 : dice.Swing(.03f), dice.Swing(.012f)), 620 + (uint)(k + layer * 10 + (e > 0 ? 40 : 0)), .035f, .016f, .7f, look: StoneLook.Rubble);
            }
            // The bed that the beam rests in.
            st.Block(new Vector3(-1.2f, BridgeHeight - .62f, edge + e * .72f), new(1.6f, .30f, 1.3f), Quaternion.Identity, e > 0 ? 690u : 691u, .035f, .016f, .7f, look: StoneLook.Rubble); foreach (int s in (int[])[-1, 1]) st.Block(new Vector3(-1.2f + s * .83f, BridgeHeight - .23f, edge + e * .66f), new(.36f, .43f, 1.25f), Quaternion.Identity, (uint)(692 + s + e * 3 + 5), .03f, .014f, .6f, look: StoneLook.Rubble);
        }
        BuildBeam(st);
        // The ramp's side walls, and cobbled ribs that gave horses a hold.
        foreach (int s in (int[])[-1, 1])
        {
            float slope = Atan2(4, 8); for (int course = 0; course < 3; course++) for (int k = 0; k < 9; k++) { float z = 42.5f + (k + (course == 1 ? .5f : 0)) * .92f; if (z > 49.8f) continue; st.Block(new Vector3(s * 6.83f, Ramp(z) - .02f + course * .34f - (course == 2 ? .06f : 0), z), new(course == 2 ? .56f : .46f, course == 2 ? .20f : .33f, .98f), Quaternion.CreateFromAxisAngle(Vector3.UnitX, slope), (uint)(720 + k + course * 10 + (s > 0 ? 40 : 0)), .03f, .012f, .45f, look: StoneLook.Rubble); }
            for (int course = 0; course < 3; course++) for (int k = 0; k < 4; k++) st.Block(new Vector3(s * (Side + .3f + k * .92f), BridgeHeight + .14f + course * .32f - (course == 2 ? .06f : 0), 49.8f), new(.9f, course == 2 ? .2f : .31f, course == 2 ? .52f : .42f), Quaternion.Identity, (uint)(800 + k + course * 10 + (s > 0 ? 40 : 0)), .03f, .012f, .45f, look: StoneLook.Rubble);
        }
        for (float z = 42.7f; z < 50; z += .62f) { uint n = 0; for (float x = -6.4f; x < 6.3f; x += .52f) { n++; float w = .5f; st.Block(new Vector3(x + w / 2, Ramp(z) - .055f, z), new(w - .015f, .16f, .14f), Quaternion.CreateFromAxisAngle(Vector3.UnitX, Atan2(4, 8)), (uint)(z * 100) + n, .03f, .008f, .4f, look: StoneLook.Rubble); } }
    }

    private static void BuildBeam(Masonry st)
    {
        var at = new Vector3(-1.2f, BridgeHeight - .2f, (BeamNorth + BeamSouth) / 2);
        st.Work(at, (s, level) =>
        {
            foreach (int e in (int[])[-1, 1]) Timber.Beam(s, level, new(-1.2f + e * .275f, BridgeHeight - .205f, BeamSouth - (e > 0 ? .1f : 0)), new(-1.2f + e * .275f, BridgeHeight - .205f, BeamNorth + (e > 0 ? 0 : .12f)), .54f, .41f, (uint)(850 + e), sag: .02f, round: .16f, rough: .014f);
            // Cleats across the top hold the two together and give the foot a grip.
            for (int k = 0; k < 7; k++) { float z = GapNorth + .25f + k * .52f; Timber.Beam(s, level, new(-1.2f - .50f, BridgeHeight + .008f, z + .02f), new(-1.2f + .50f, BridgeHeight + .008f, z), .07f, .03f, (uint)(860 + k)); }
        }, StoneLook.Wood);
        // Ropes tie it to iron staples in the stone.
        st.Work(at, (s, level) =>
        {
            foreach (int e in (int[])[-1, 1]) { float z = e > 0 ? GapSouth + .32f : GapNorth - .32f; for (int k = 0; k < 3; k++) { float y = BridgeHeight - .205f, w = .575f, h = .235f, q = z + k * .05f; Timber.Round(s, level, [new(-1.2f - w, y - h, q), new(-1.2f - w, y + h * .9f, q + .02f), new(-1.2f - w * .9f, y + h, q + .02f), new(-1.2f + w * .9f, y + h, q + .03f), new(-1.2f + w, y + h * .9f, q + .03f), new(-1.2f + w, y - h, q + .04f)], .021f, .021f, (uint)(880 + k), cell: .12f); } }
        }, StoneLook.Rope);
    }

    /// <summary>Snow and setts on the bridge and the ramp.</summary>
    public static void Ground(Shape s)
    {
        bool Bed(float x, float z) => Abs(x + 1.2f) < .84f && z > GapNorth - 1.32f && z < GapSouth + 1.42f; float Low(float x, float z) => BridgeHeight + .012f + .014f * Relief.Cloud(new(x * 1.6f, 1, z * 1.6f), 2, 5) + .14f * Relief.Smooth(BridgeHalf - .5f, BridgeHalf + .05f, Abs(x));
        Vector4 Skin(float x, float z) => new(.62f + .38f * Relief.Smooth(BridgeHalf + .1f, BridgeHalf - .8f, Abs(x)), Math.Clamp(.42f + .5f * Relief.Smooth(1.2f, 2.5f, Abs(x)) + .3f * Relief.Cloud(new(x * .5f, 4, z * .4f), 2, 6), 0, 1), 1, 1);
        Kit.Floor(s, -BridgeHalf - .04f, BridgeHalf + .04f, GapSouth + .92f, BridgeSouth + .1f, .2f, Low, Skin, Bed, true); Kit.Floor(s, -BridgeHalf - .04f, BridgeHalf + .04f, BridgeNorth, GapNorth - .92f, .2f, Low, Skin, Bed, true);
        Kit.Floor(s, -6.65f, 6.65f, GateSouth - .1f, BridgeNorth + .02f, .2f, (x, z) => Ramp(z) + .006f + .030f * Relief.Smooth(-.1f, .5f, Relief.Cloud(new(x * .45f, 7, z * .6f), 2, 9)) + .012f * Relief.Cloud(new(x * 1.6f, 1, z * 1.6f), 2, 5) + .16f * Relief.Smooth(6, 6.6f, Abs(x)), (x, z) => new(.6f + .4f * Relief.Smooth(6.6f, 5.4f, Abs(x)), Math.Clamp(.44f + .5f * Relief.Smooth(2, 6, Abs(x)) + .3f * Relief.Cloud(new(x * .5f, 4, z * .4f), 2, 6), 0, 1), 1, 1), trail: true);
    }
}
