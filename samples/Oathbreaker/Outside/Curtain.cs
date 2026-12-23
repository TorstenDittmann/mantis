using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Layout;
using static System.MathF;

namespace MantisProject;

/// <summary>The curtain walls around the ward: the walkway on the west side, the scaffold that leads up to it, and the breach in the east wall.</summary>
internal static class Curtain
{
    private const float West = -WardHalf - WallThick, East = WardHalf + WallThick, South = WardSouth + WallThick, North = WardNorth - 2, NorthTall = 12, Tooth = .92f, GateWide = 13.5f;
    // The breach: its middle, and how wide it gapes at a height.
    public const float BreachZ = 17.5f; private const float BreachLow = 1.7f;
    private static float Gape(float y) => y < BreachLow ? 0 : .7f + .52f * (y - BreachLow) + .55f * Relief.Noise(new(y * .9f, 0, 0), 12);
    private static bool Breached(Vector3 p) => Abs(p.X) > WardHalf - .7f && p.X > 0 && Abs(p.Z - BreachZ - .35f * Relief.Noise(new(p.Y * .7f, 2, 0), 13)) < Gape(p.Y);
    /// <summary>Height of the rubble that slid out of the breach.</summary>
    public static float Heap(float x, float z)
    {
        float d = Sqrt(Pow((x - 23.2f) / (x < 23.2f ? 6.2f : 8), 2) + Pow((z - BreachZ) / 5.2f, 2)); if (d > 1) return 0; float h = 2.3f * Pow(1 - d, 1.25f); return h * (1 + .16f * Relief.Noise(new(x * .8f, 1, z * .8f), 14));
    }

    // The two stages of the scaffold do not overlap, so that the edge of the upper one is free to grip from the lower one.
    private static readonly (float North, float South)[] Stages = [(6.4f, ClimbSouth), (ClimbNorth, 5.8f)];

    public static void Solids(Level level)
    {
        level.Box(-WardHalf, -GateHalf, 0, Walk, WardSouth, South); level.Box(GateHalf, WardHalf, 0, Walk, WardSouth, South);
        level.Box(West, -WardHalf, -8, Walk, TowerSouth, South); level.Box(WardHalf, East, -8, Walk, WardNorth, South);
        // Parapets. Their solids reach higher than the merlons, so that nobody climbs over them into the gorge.
        level.Box(West, West + .5f, Walk, Walk + 3.6f, TowerSouth, South); level.Box(West + .5f, -GateWide, Walk, Walk + 3.6f, South - .5f, South);
        level.Box(-WardHalf, -ChapelHalf - 1, 0, NorthTall, North, WardNorth); level.Box(ChapelHalf + 1, WardHalf, 0, NorthTall, North, WardNorth);
        for (int i = 0; i < Stages.Length; i++) level.Box(-WardHalf, -WardHalf + .85f, Ledges[i] - .3f, Ledges[i], Stages[i].North, Stages[i].South);
        for (float z = BreachZ - 5; z < BreachZ + 5; z++) for (float x = 16.5f; x < WardHalf; x++) { float h = Heap(x + .5f, z + .5f); if (h > .12f) level.Box(x, x + 1, -.5f, h, z, z + 1); }
    }

    // How far below the walkway the course under its edge begins.
    private const float Lip = .40f;
    public static void Build(Masonry st)
    {
        var inner = new Masonry.Way(3, p => p.Y < 1.5f ? .75f : .10f, p => Breached(p) ? 1 : p.Y > 7 ? .04f : .006f, p => Relief.Smooth(1.3f, 0, p.Y) * .7f); var outer = inner with { Seed = 4, Boss = p => p.Y < 1 ? .8f : .16f };
        // West.
        st.Wall(new(-WardHalf, WardSouth), new(-WardHalf, TowerSouth), -.3f, Walk - Lip + .01f, inner); st.Wall(new(West, TowerSouth), new(West, South), -9, Walk, outer);
        // South, on both sides of the gatehouse.
        st.Wall(new(-GateWide, WardSouth), new(-WardHalf, WardSouth), -.3f, Walk - Lip + .01f, inner); st.Wall(new(WardHalf, WardSouth), new(GateWide, WardSouth), -.3f, Walk - Lip + .01f, inner); st.Wall(new(West, South), new(-GateWide, South), -5, Walk, outer); st.Wall(new(GateWide, South), new(East, South), -5, Walk, outer);
        // East.
        st.Wall(new(WardHalf, WardNorth), new(WardHalf, WardSouth), -.3f, Walk - .28f, inner); st.Wall(new(East, South), new(East, North), -9, Walk, outer);
        // North, higher, beside the chapel.
        st.Wall(new(-WardHalf + .8f, WardNorth), new(-ChapelHalf - 1, WardNorth), -.3f, NorthTall, inner); st.Wall(new(ChapelHalf + 1, WardNorth), new(WardHalf, WardNorth), -.3f, NorthTall, inner); st.Wall(new(-ChapelHalf - 1, North), new(TowerEast, North), -2.4f, NorthTall, outer); st.Wall(new(East, North), new(CryptEast + 1, North), -4, NorthTall, outer);
        // The crypt lies under the rest, and its vault must stay free.
        st.Wall(new(CryptEast + 1, North), new(ChapelHalf + 1, North), -1, NorthTall, outer);
        // The corners, and what shows of the ends.
        Kit.Corner(st, West, South, 1, -1, -9, Walk, 2001); Kit.Corner(st, East, South, -1, -1, -9, Walk, 2002); Kit.Corner(st, East, North, -1, 1, -9, NorthTall, 2003); st.Wall(new(East, WardNorth + .6f), new(East, North), Walk, NorthTall, outer); st.Wall(new(WardHalf, WardNorth + .6f), new(East, WardNorth + .6f), Walk - .3f, NorthTall, outer);

        // Walkway edges: a string course on the inside, battlements outside.
        Kit.Icicles(st, Kit.Line(new(-WardHalf, WardSouth), new(-WardHalf, TowerSouth)), 0, WardSouth - TowerSouth, _ => Walk - Lip, .10f, 2015, .62f, .52f); Kit.Icicles(st, Kit.Line(new(-GateWide, WardSouth), new(-WardHalf, WardSouth)), 0, WardHalf - GateWide, _ => Walk - Lip, .10f, 2016, .5f, .5f); Kit.Icicles(st, Kit.Line(new(WardHalf, WardNorth), new(WardHalf, BreachZ - 4.5f)), 0, BreachZ - 4.5f - WardNorth, _ => Walk - .29f, .10f, 2017, .5f, .45f);
        Kit.String(st, Kit.Line(new(-WardHalf, WardSouth), new(-WardHalf, TowerSouth)), 0, WardSouth - TowerSouth, Walk - Lip, 2010, .12f, .28f); Kit.String(st, Kit.Line(new(-GateWide, WardSouth), new(-WardHalf, WardSouth)), 0, WardHalf - GateWide, Walk - Lip, 2011, .12f, .28f); Kit.String(st, Kit.Line(new(WardHalf, WardSouth), new(GateWide, WardSouth)), 0, WardHalf - GateWide, Walk - Lip, 2012, .12f, .28f);
        // Worn slabs lie on that course and carry the edge of the walkway.
        foreach (var (from, to, seed) in (ReadOnlySpan<(Vector2, Vector2, uint)>)[(new(-WardHalf, WardSouth), new(-WardHalf, TowerSouth), 2014), (new(-GateWide, WardSouth), new(-WardHalf, WardSouth), 2018), (new(WardHalf, WardSouth), new(GateWide, WardSouth), 2019)])
            Kit.Row(st, Kit.Line(from, to), 0, Vector2.Distance(from, to), Walk - Lip + .275f, Lip - .245f, .46f, .035f, .84f, seed, bevel: .034f, rough: .014f, chips: .7f);
        Kit.Row(st, Kit.Line(new(WardHalf, WardNorth), new(WardHalf, WardSouth)), 0, WardSouth - WardNorth, Walk - .29f, .28f, .3f, .12f, .95f, 2013, gone: Breached);
        Kit.Battlement(st, Kit.Line(new(West, TowerSouth), new(West, South)), .05f, South - TowerSouth, Walk, 2020, over: 0, parapet: Parapet - Walk, merlon: Tooth, thick: .5f, loss: .22f); Kit.Battlement(st, Kit.Line(new(West, South), new(-GateWide, South)), .5f, -GateWide - West, Walk, 2030, over: 0, parapet: Parapet - Walk, merlon: Tooth, thick: .5f, loss: .2f);
        Kit.Battlement(st, Kit.Line(new(GateWide, South), new(East, South)), 0, East - GateWide, Walk, 2040, loss: .3f); Kit.Battlement(st, Kit.Line(new(East, South), new(East, WardNorth + .6f)), 0, South - WardNorth - .6f, Walk, 2050, loss: .3f, gone: p => Abs(p.Z - BreachZ) < Gape(8) + .3f);
        Kit.Battlement(st, Kit.Line(new(TowerEast, WardNorth), new(-ChapelHalf - 1.1f, WardNorth)), 0, -ChapelHalf - 1.1f - TowerEast, NorthTall, 2060, over: .30f, loss: .35f); Kit.Battlement(st, Kit.Line(new(ChapelHalf + 1.1f, WardNorth), new(East, WardNorth)), 0, East - ChapelHalf - 1.1f, NorthTall, 2070, over: .30f, loss: .35f);

        // Their dark insides. The breach takes a bite out of the eastern one.
        st.Core(new(West + .13f, -9, TowerSouth), new(-WardHalf - .13f, Walk - .05f, South - .13f)); st.Core(new(-WardHalf - .13f, -5, WardSouth + .13f), new(-GateWide + .5f, Walk - .05f, South - .13f)); st.Core(new(GateWide - .5f, -5, WardSouth + .13f), new(East - .13f, Walk - .05f, South - .13f));
        st.Core(new(TowerEast - .5f, -2, North + .13f), new(-ChapelHalf - 1, NorthTall - .05f, WardNorth - .13f)); st.Core(new(ChapelHalf + 1, -1, North + .13f), new(East - .13f, NorthTall - .05f, WardNorth - .13f)); st.Core(new(WardHalf + .13f, -2, WardNorth - .2f), new(East - .13f, NorthTall - .05f, WardNorth + .47f));
        st.Core(new(WardHalf + .13f, -9, North + .13f), new(East - .13f, BreachLow, South - .13f));
        for (float y = BreachLow; y < Walk - .1f; y += .45f)
        {
            float top = Min(y + .45f, Walk - .05f), wide = Gape(y + .2f), mid = BreachZ + .35f * Relief.Noise(new((y + .2f) * .7f, 2, 0), 13); st.Core(new(WardHalf + .13f, y, WardNorth), new(East - .13f, top, mid - wide - .3f)); st.Core(new(WardHalf + .13f, y, mid + wide + .3f), new(East - .13f, top, South - .5f));
            // The torn section shows the rubble that fills a wall.
            foreach (int e in (int[])[-1, 1]) for (int k = 0; k < 5; k++) { var dice = new Dice((int)(y * 20), e, k, 8); var size = new Vector3(dice.Range(.5f, .8f), dice.Range(.36f, .58f), dice.Range(.45f, .8f)); st.Block(new Vector3(WardHalf + .25f + k * .62f, y + .2f, mid + e * (wide + .28f + dice.Swing(.14f))), size, Quaternion.CreateFromYawPitchRoll(dice.Swing(.5f), dice.Swing(.22f), dice.Swing(.22f)), dice.Roll() & 0xffff, .05f, .03f, .9f, look: StoneLook.Rubble); }
        }
        // What fell lies in a heap on both sides.
        var fall = new Dice(2100); for (int k = 0; k < 150; k++)
        {
            float x = fall.Range(16.8f, 29.5f), z = BreachZ + fall.Swing(5), h = Heap(x, z); if (h < .06f && !fall.Chance(.25f)) continue; if (x > WardHalf + .3f && x < East && Abs(z - BreachZ) > 1.4f) continue; float big = fall.Range(.28f, .78f) * (h > .5f ? 1 : .8f); var size = new Vector3(big, big * fall.Range(.45f, .8f), big * fall.Range(.6f, 1.05f));
            float ground = x > East ? h - 2.2f * Relief.Smooth(East, 30, x) : h; st.Block(new Vector3(x, ground + size.Y * fall.Range(-.15f, .22f), z), size, Quaternion.CreateFromYawPitchRoll(fall.Range(0, 6.2f), fall.Swing(.45f), fall.Swing(.45f)), 2200 + (uint)k, .04f, .022f, .7f, look: fall.Chance(.4f) ? StoneLook.Weathered : StoneLook.Rubble);
        }
        Scaffold(st);
    }

    // Two stages of planks on beams that are let into the wall. The masons were mending it when the end came.
    private static void Scaffold(Masonry st)
    {
        for (int stage = 0; stage < 2; stage++)
        {
            float top = Ledges[stage]; const float face = -WardHalf; var (north, south) = Stages[stage]; var at = new Vector3(face + .4f, top, (north + south) / 2); int number = stage;
            st.Work(at, (s, level) =>
            {
                uint seed = 2300 + (uint)number * 50; for (int k = 0; k < 4; k++)
                {
                    float z = north + .18f + k * (south - north - .36f) / 3; Timber.Beam(s, level, new(face - .3f, top - .115f, z), new(face + .84f, top - .125f, z + .02f), .13f, .13f, ++seed); if (k % 3 == 0) Timber.Beam(s, level, new(face + .02f, top - .85f, z), new(face + .66f, top - .20f, z), .10f, .10f, ++seed);
                }
                // Planks meet end to end above the beams; their ends are never level.
                for (int row = 0; row < 3; row++) { float x = face + .145f + row * .265f, z = north; var dice = new Dice(number, row, 6); while (z < south - .1f) { float end = Min(south, z + dice.Range(1.5f, 2.4f)); if (south - end < .8f) end = south; Timber.Beam(s, level, new(x, top - .025f, z + .01f), new(x, top - .025f, end - .01f), .25f, .05f, ++seed, sag: .006f, rough: .004f, jagA: z == north && row == 2 ? .1f : 0, jagB: end == south && row == 1 ? .12f : 0); z = end; } }
            }, StoneLook.Wood);
            st.Work(at, (s, level) => { for (int k = 0; k < 4; k++) { float z = north + .18f + k * (south - north - .36f) / 3; for (int j = 0; j < 2; j++) Timber.Ring(s, level, new(face + .70f + j * .035f, top - .12f, z), Vector3.UnitX, .105f, .028f, .028f, (uint)(2390 + k + j), round: 1); } }, StoneLook.Rope);
        }
    }

    public static void Ground(Shape s)
    {
        Vector4 Skin(float x, float z) => new(.75f, Math.Clamp(.40f + .45f * Relief.Smooth(-23.3f, West + .5f, x) + .30f * Relief.Cloud(new(x * .6f, 4, z * .5f), 2, 6), 0, 1), 1, 1);
        float Top(float x, float z) => Walk + .008f + .010f * Relief.Cloud(new(x * 1.6f, 1, z * 1.6f), 2, 5) + .18f * Relief.Smooth(West + 1.1f, West + .5f, x);
        // Snow lies in patches over the slabs of the edge, and ends before their rim.
        float Rim(float inward, float along) => Relief.Smooth(.66f, .42f, inward) * (.026f + .042f * Relief.Cloud(new(along * .8f, 3, inward * 1.6f), 2, 9)) - .12f * Relief.Smooth(.20f, .02f, inward);
        Vector4 Edge(float x, float z, float inward) { var skin = Skin(x, z); skin.Y = Min(1, skin.Y + .45f * Relief.Smooth(.8f, .5f, inward)); return skin; }
        const float West0 = -WardHalf - .01f;
        Kit.Floor(s, West + .45f, West0, TowerSouth, South - .45f, .2f, (x, z) => Top(x, z) + (z < WardSouth ? Rim(West0 - x, z) : 0), (x, z) => Edge(x, z, z < WardSouth ? West0 - x : 9));
        Kit.Floor(s, West0, -GateWide, WardSouth + .01f, South - .45f, .2f, (x, z) => Walk + .008f + .18f * Relief.Smooth(South - 1.1f, South - .5f, z) + Rim(z - WardSouth - .01f, x), (x, z) => Edge(x, z, z - WardSouth));
        Vector4 Deep(float x, float z) => new(.8f, .85f, 1, 1); Kit.Floor(s, GateWide, East - .45f, WardSouth + .3f, South - .1f, .4f, (_, _) => Walk + .02f, Deep); Kit.Floor(s, WardHalf - .1f, East, WardNorth + .6f, WardSouth, .3f, (_, _) => Walk + .02f, Deep, (x, z) => Abs(z - BreachZ) < Gape(8) + .1f);
        Kit.Floor(s, TowerEast, -ChapelHalf - 1, North, WardNorth, .4f, (_, _) => NorthTall + .02f, Deep); Kit.Floor(s, ChapelHalf + 1, East, North, WardNorth, .4f, (_, _) => NorthTall + .02f, Deep);
    }
}
