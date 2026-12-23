using System.Numerics;
using static System.MathF;
using static Fittings;
using static Shape;

/// <summary>What stands in the aisles of the great hall: long tables that were laid for a feast four hundred years ago, chairs, and what the guests left.</summary>
static class Feast
{
    const int Tin = Part.Iron + 5;

    /// <summary>One board along X with knife cuts, worn edges and ends that have split.</summary>
    static float Board(Vector3 p, float half, float wide, uint s) =>
        Max(Box(new Vector2(p.Y, p.Z), new(.021f, wide / 2 - .0018f), .005f), Abs(p.X) - half + .020f * Hash((int)s, 3) + .012f * Noise(new(p.Z * 40, s, 0), s)) + .0022f * Noise(p * new Vector3(2, 30, 30), s) + .004f * Smooth(.05f, 0, half - Abs(p.X)) * Smooth(.5f, .9f, Abs(Sin(p.Z * 95 + s)));
    /// <summary>Two pairs of splayed legs under one end of a table, 0.74 m high.</summary>
    static void Trestle(Vector3 p, Pile pile)
    {
        float z = Abs(p.Z); var leg = Turn(new(z - .22f, p.Y - .37f), -.33f); pile.Add(Max(Box(new Vector2(p.X, leg.X), new(.034f, .040f), .006f), Abs(leg.Y) - .375f), Part.OakUp + 3 + (p.Z > 0 ? 1 : 0)); pile.D = Max(pile.D, Max(-p.Y, p.Y - .742f));
        pile.Melt(Box(p - new Vector3(0, .712f, 0), new(.045f, .030f, .43f), .006f), Part.OakAlong + 2, .003f); pile.Melt(Box(p - new Vector3(0, .24f, 0), new(.022f, .035f, .30f), .005f), Part.OakAlong + 4, .003f);
        // A pointed arch is cut into the board between the legs.
        float web = Max(Abs(p.X) - .016f, Max(.42f - p.Y, p.Y - .70f)); web = Max(web, z - .20f); web = Max(web, -Max(Tracery.Pointed(new(p.Z, p.Y), .12f, .50f, .17f), .40f - p.Y)); pile.Melt(web, Part.OakUp + 8, .003f);
        foreach (float y in (float[])[.24f, .66f]) pile.Melt(Sphere(new(Abs(p.X), p.Y, z), new(.032f, y, y > .5f ? .121f : .265f), .009f), Part.Iron + 1, .002f);
    }
    /// <summary>A table for eight, 3.4 m long along X and 0.92 m deep. Its top is at 0.80.</summary>
    static void Table(Vector3 p, Pile pile)
    {
        float k = Math.Clamp(Floor(p.Z / .23f), -2, 1); pile.Add(Board(p - new Vector3(0, .775f + .0025f * Hash((int)k, 9), (k + .5f) * .23f), 1.70f, .23f, (uint)(k + 20)), Part.OakAcross + 4 + (int)k);
        if (p.Y > .82f) return; var q = p with { X = Abs(p.X) - 1.18f }; var under = new Pile(); Trestle(q, under); pile.Add(under.D, under.Id); pile.Melt(Max(Box(new Vector2(p.Y - .24f, p.Z), new(.040f, .018f), .005f), Abs(p.X) - 1.34f), Part.OakAcross + 9, .003f); pile.Melt(Box(new Vector3(Abs(p.X) - 1.245f, p.Y - .24f, p.Z), new(.012f, .060f, .010f), .003f), Part.OakUp + 1, .002f);
        // Straps of iron hold the ends together.
        pile.Melt(Max(Max(Abs(Abs(p.X) - 1.60f) - .022f, Abs(p.Z) - .463f), Abs(p.Y - .775f) - .0262f), Part.Iron, .0015f); float n = Round((p.Z - .115f) / .23f) * .23f + .115f; pile.Melt(Ellipsoid(new(Abs(p.X) - 1.60f, p.Y - .800f, p.Z - n), new(.010f, .006f, .010f)), Part.Iron + 1, .002f);
    }
    /// <summary>Half of a broken board. It lies along X and has splintered at +X.</summary>
    static Action<Vector3, Pile> Plank(int seed) => (p, pile) =>
    {
        uint s = (uint)seed * 17 + 5; float teeth = .16f * Noise(new(1, p.Y * 22, p.Z * 26), s) + .07f * Noise(new(2, p.Y * 60, p.Z * 80), s) + .05f * Smooth(0, .1f, Abs(p.Z)); float d = Board(p, .86f, .23f, s); pile.Add(Max(d, (p.X - .66f + teeth) * .35f), Part.OakAcross + 3 + seed);
        if (seed == 0) pile.Melt(Max(Max(Abs(p.X + .76f) - .022f, Abs(p.Z) - .119f), Abs(p.Y) - .0262f), Part.Iron, .0015f);
    };

    /// <summary>A guest's chair, 1.32 m tall, looking along +Z: a carved back with a pointed light, arms that end in curls, and a seat of cracked leather.</summary>
    static void Chair(Vector3 p, Pile pile)
    {
        float x = Abs(p.X), y = p.Y, z = p.Z; if (Max(Max(x - .36f, y - 1.4f), Abs(z) - .36f) > .15f) { pile.Add(Max(Max(x - .32f, y - 1.36f), Abs(z) - .32f), Part.OakUp); return; }
        foreach (float at in (float[])[-.235f, .235f]) { float top = at < 0 ? 1.20f : .72f; float post = Box(new Vector2(x - .27f, z - at), new(.024f, .024f), .005f); float turned = .006f * Abs(Sin(y * 24)) * Smooth(.06f, .10f, y) * Smooth(.40f, .36f, y); pile.Add(Max(post + turned, Max(-y, y - top)), Part.OakUp + (at < 0 ? 1 : 2)); }
        pile.Melt(Ellipsoid(new(x - .27f, y - 1.235f, z + .235f), new(.026f, .055f, .026f)), Part.OakUp + 1, .012f);
        // Rails, seat, arms.
        foreach (float r in (float[])[.12f, .41f]) { pile.Melt(Max(Box(new Vector2(y - r, Abs(z) - .235f), new(.030f, .014f), .004f), x - .27f), Part.OakAcross + (int)(r * 10), .003f); pile.Melt(Max(Box(new Vector2(y - r, x - .27f), new(.030f, .014f), .004f), Abs(z) - .235f), Part.OakAlong + (int)(r * 10), .003f); }
        float dish = .018f * Bell(x, .16f) * Bell(z, .16f); pile.Melt(Box(p - new Vector3(0, .455f - dish, 0), new(.262f, .020f, .245f), .014f) + .0015f * Noise(p * 26, 8), Part.Leather + 1, .004f); float nail = Math.Clamp(Round(z / .055f), -3, 3) * .055f; pile.Melt(Sphere(new(x, y, z), new(.262f, .452f, nail), .0075f), Part.Gold + 1, .001f);
        pile.Melt(Bow(new(x, y, z), new(.27f, .76f, -.22f), new(.275f, .72f, .05f), new(.275f, .735f, .27f), .022f, .024f), Part.OakAlong + 6, .006f); { var c = new Vector2(z - .275f, y - .712f); float a = Atan2(c.Y, c.X), r = c.Length(); pile.Melt(Max(Abs(r - .030f) - .012f, x - .305f) + Max(0, .245f - x), Part.OakAlong + 7, .005f); }
        // The back: a frame with a gable, a pointed light with a foil, and small arches under it.
        float gable = 1.16f + .20f * (1 - x / .27f), panel = Max(Max(x - .255f, .47f - y), y - gable); float light = Max(Tracery.Pointed(new(p.X, y), .125f, .82f, .19f), .66f - y); float hole = Max(light, -(Abs(Length(p.X, y - .865f) - .055f) - .010f)); hole = Max(hole, -Max(Abs(p.X) - .009f, y - .80f)); float fretted = Max(Max(panel, -hole), Abs(z + .235f) - .013f); float u = p.X - Math.Clamp(Round(p.X / .085f), -2, 2) * .085f; fretted = Max(fretted, -Max(Max(Tracery.Pointed(new(u, y), .030f, .565f, .045f), .515f - y), -(z + .229f))); pile.Melt(fretted, Part.OakUp + 6, .004f);
        pile.Melt(Max(Abs(y - gable) * .8f - .016f, Max(x - .275f, Abs(z + .235f) - .021f)), Part.OakAcross + 8, .004f); { float cr = Round((x - .05f) / .075f) * .075f + .05f; if (cr is > 0 and < .26f) pile.Melt(Ellipsoid(new(x - cr, y - 1.18f - .20f * (1 - cr / .27f), z + .235f), new(.016f, .022f, .016f)), Part.OakUp + 9, .008f); } pile.Melt(Ellipsoid(new(p.X, y - 1.40f, z + .235f), new(.020f, .042f, .018f)), Part.OakUp + 9, .012f);
    }
    static void Bench(Vector3 p, Pile pile)
    {
        float x = Abs(p.X); pile.Add(Board(p - new Vector3(0, .445f, 0), .95f, .28f, 41), Part.OakAcross + 6); var leg = Turn(new(x - .72f, p.Y - .22f), .10f); float board = Max(Box(new Vector2(leg.X, p.Z), new(.018f, .125f), .004f), Max(-p.Y, p.Y - .43f)); board = Max(board, -Max(Tracery.Pointed(new(p.Z, p.Y), .065f, .10f, .10f), -.1f - p.Y)); pile.Add(board, Part.OakUp + 5); pile.Melt(Max(Box(new Vector2(p.Y - .36f, p.Z), new(.040f, .014f), .004f), x - .74f), Part.OakAcross + 9, .003f);
    }

    // ---- on the table. Everything stands at zero.
    static float Turned(float r, float y, ReadOnlySpan<Vector2> line, float thick) { float d = 99; for (int i = 1; i < line.Length; i++) d = Min(d, Segment(new(r, y), line[i - 1], line[i])); return d - thick; }
    static float Radius(Vector3 p) => new Vector2(p.X, p.Z).Length();
    static void Goblet(Vector3 p, Pile pile)
    {
        float r = Radius(p); pile.Add(Turned(r, p.Y, [new(.016f, .088f), new(.034f, .102f), new(.041f, .130f), new(.041f, .172f)], .0032f), Tin); pile.Melt(Turned(r, p.Y, [new(0, .088f), new(.016f, .088f)], .004f), Tin, .004f); pile.Melt(Max(r - .0065f - .003f * Bell(p.Y - .055f, .010f) * 2.2f, Abs(p.Y - .045f) - .045f), Tin, .008f); pile.Melt(Max(r - .036f + .55f * Max(0, p.Y - .004f), Abs(p.Y - .004f) - .006f), Tin, .006f); pile.Melt(Length(r - .041f, p.Y - .150f) - .0045f, Tin, .003f);
        pile.Add(Max(r - .036f, Abs(p.Y - .108f) - .006f), Part.Leather); pile.D = Max(pile.D, -p.Y);
    }
    static void Plate(Vector3 p, Pile pile)
    {
        float r = Radius(p); pile.Add(Turned(r, p.Y, [new(0, .0045f), new(.070f, .0045f), new(.082f, .015f), new(.118f, .019f)], .0028f), Tin + 1); pile.Melt(Length(r - .118f, p.Y - .0195f) - .0042f, Tin + 1, .002f);
        // Two ribs and a knuckle, and crumbs that were bread.
        pile.Add(Bow(p, new(-.050f, .013f, -.02f), new(.0f, .022f, .035f), new(.055f, .014f, .010f), .0052f, .0040f), Part.Bone + 1); pile.Add(Bow(p, new(-.040f, .013f, .030f), new(.01f, .018f, -.03f), new(.048f, .013f, -.035f), .0050f, .0040f), Part.Bone + 2); pile.Add(Ellipsoid(p - new Vector3(-.058f, .016f, -.018f), new(.012f, .010f, .010f)), Part.Bone + 1);
    }
    static void Jug(Vector3 p, Pile pile)
    {
        float r = Radius(p); pile.Add(Turned(r, p.Y, [new(.050f, .005f), new(.047f, .018f), new(.076f, .070f), new(.078f, .115f), new(.050f, .175f), new(.034f, .215f), new(.044f, .255f)], .0042f), Tin + 2); pile.Melt(Max(r - .050f, Abs(p.Y - .006f) - .004f), Tin + 2, .003f); foreach (var (y, w) in ((float, float)[])[(.145f, .066f), (.212f, .037f)]) pile.Melt(Length(r - w, p.Y - y) - .0055f, Tin + 2, .004f);
        pile.Melt(Bow(p, new(-.040f, .235f, 0), new(-.150f, .250f, 0), new(-.074f, .100f, 0), .0085f, .0070f), Tin + 2, .006f); pile.Melt(Bow(p, new(.036f, .240f, 0), new(.055f, .245f, 0), new(.070f, .262f, 0), .013f, .005f), Tin + 2, .010f);
    }
    /// <summary>A platter as long as an arm, with the ribs of a boar and its skull.</summary>
    static void Platter(Vector3 p, Pile pile)
    {
        var e = new Vector2(p.X / 1.72f, p.Z); float r = e.Length(); pile.Add(Turned(r, p.Y, [new(0, .005f), new(.120f, .005f), new(.138f, .022f), new(.178f, .027f)], .0034f), Tin + 3); pile.Melt(Length(r - .178f, p.Y - .0275f) - .0048f, Tin + 3, .003f);
        for (int i = 0; i < 7; i++) { float x = -.17f + .036f * i, s = 1 - .06f * Abs(i - 3); foreach (int side in (int[])[-1, 1]) pile.Add(Bow(p with { Z = p.Z * side }, new(x, .122f - .00132f * (i - 3.45f) * (i - 3.45f), 0), new(x - .012f, .128f * s, .088f * s), new(x + .016f * (i % 2), .014f, .070f * s), .0052f, .0042f, 7), Part.Bone + i % 4); }
        for (int i = 0; i < 9; i++) { var q = p - new Vector3(-.19f + .036f * i, .122f - .0022f * (i - 4) * (i - 4) * .6f, 0); pile.Melt(Min(Ellipsoid(q, new(.021f, .0125f, .0125f)), Max(Box(q - new Vector3(-.004f, .018f, 0), new(.006f, .018f, .0028f), .002f), -9)), Part.Bone + 5, .005f); }
        var h = p - new Vector3(.205f, .052f, .012f); float skull = Blend(Ellipsoid(h, new(.055f, .042f, .040f)), Capsule(h, new(.03f, -.008f, 0), new(.125f, -.026f, 0), .026f, .015f), .03f); skull = Carve(skull, Ellipsoid(new(h.X - .030f, h.Y - .012f, Abs(h.Z) - .036f), new(.013f, .011f, .012f)), .006f); skull = Carve(skull, Ellipsoid(new(h.X - .138f, h.Y + .020f, Abs(h.Z) - .006f), new(.010f, .006f, .004f)), .003f); pile.Add(skull, Part.Bone + 7);
        pile.Melt(Bow(new(h.X, h.Y, Abs(h.Z)), new(.095f, -.032f, .015f), new(.118f, -.030f, .036f), new(.108f, .008f, .034f), .0062f, .0022f), Part.Bone + 8, .004f); pile.D = Max(pile.D, -p.Y);
    }
    /// <summary>A holder for three candles, 0.42 m tall without them. Its wicks are in Wicks.Table.</summary>
    static void Holder(Vector3 p, Pile pile)
    {
        float r = Radius(p); pile.Add(Turned(r, p.Y, [new(.070f, .006f), new(.040f, .022f), new(.016f, .050f), new(.010f, .100f)], .0050f), Tin + 4); pile.Melt(Max(r - .009f - .008f * (Bell(p.Y - .14f, .013f) + Bell(p.Y - .25f, .017f)), Abs(p.Y - .20f) - .19f), Tin + 4, .006f);
        pile.Melt(Bow(p with { X = Abs(p.X) }, new(.004f, .24f, 0), new(.125f, .21f, 0), new(.130f, .315f, 0), .0080f, .0068f), Tin + 4, .006f); for (int i = 0; i < 3; i++) { var (foot, tall) = MantisProject.Wicks.Table[i]; Cup(pile, p, foot, .032f); Candle(pile, p, foot, tall, .0125f, i + 20); } pile.D = Max(pile.D, -p.Y);
    }

    /// <summary>A strip of velvet across a table, 1.1 m wide, that hangs down on both long sides.</summary>
    static Cloth.Sheet Cover()
    {
        const uint s = 611; const float half = .463f, drop = .40f; float Lost(float x, float l) => Max(Abs(x) - .53f + .010f * Noise(new(x * 8, l * 11, 0), s) + .006f * Noise(new(x * 31, l * 37, 1), s), Max(Abs(l) - half - drop + .11f * Noise(new(x * 5, l > 0 ? 1 : 5, 2), s) + .035f * Noise(new(x * 27, l > 0 ? 1 : 5, 3), s), (Noise(new(x * 3.1f, l * 3.3f, 4), s) + .35f * Noise(new(x * 13, l * 12, 5), s) - .70f) * .15f));
        return new(-.56f, .56f, -half - drop, half + drop, (x, l) =>
        {
            float over = Abs(l) - half, side = Sign(l), fold = Smooth(0, .3f, over) * (.030f * Sin(x * 17 + 2 * side) + .014f * Sin(x * 41 + side)); float flat = .8035f + .0035f * (1 + Noise(new(x * 5, l * 5, 6), s)); if (over < 0) return new(x, flat - .012f * Smooth(-.03f, 0, over), l + .02f * Sin(x * 3)); return new(x, flat - .012f - over, side * (half + .012f + .03f * Smooth(0, .1f, over) + Abs(fold) * .8f + fold * .2f));
        }, Lost);
    }

    public static void Make(Yard yard)
    {
        int[] small = [3600, 900, 220]; void One(string name, Action<Vector3, Pile> shape, Vector3 low, Vector3 high, float cell, float[] levels, float far = .3f, uint seed = 1, float rough = .0008f) => yard.Cut(name, Of(shape, seed, rough), low, high, cell, levels, far: far, edge: cell * 1.3f);
        One("table", Table, new(-1.74f, 0, -.50f), new(1.74f, .83f, .50f), .0088f, [15000, 4000, 900], .5f, 71, .0012f); One("trestle", Trestle, new(-.08f, 0, -.48f), new(.08f, .76f, .48f), .0066f, [4200, 1100, 260], .3f, 72, .0012f); for (int i = 0; i < 2; i++) One($"plank{i}", Plank(i), new(-.90f, -.05f, -.14f), new(.84f, .05f, .14f), .0062f, [2600, 700, 160], .3f, 73 + (uint)i, .0012f);
        One("chair", Chair, new(-.34f, 0, -.30f), new(.34f, 1.46f, .34f), .0060f, [16000, 4200, 900], .4f, 75, .0010f); One("bench", Bench, new(-.98f, 0, -.17f), new(.98f, .49f, .17f), .0066f, [4800, 1200, 280], .4f, 76, .0012f);
        One("goblet", Goblet, new(-.06f, 0, -.06f), new(.06f, .19f, .06f), .0026f, [3600, 900, 220]); One("plate", Plate, new(-.13f, 0, -.13f), new(.13f, .045f, .13f), .0028f, [3600, 900, 200]); One("jug", Jug, new(-.14f, 0, -.10f), new(.10f, .29f, .10f), .0034f, [5000, 1300, 300]); One("platter", Platter, new(-.33f, 0, -.20f), new(.36f, .18f, .20f), .0042f, [15000, 3800, 850], .25f); One("holder", Holder, new(-.19f, 0, -.09f), new(.19f, .60f, .09f), .0034f, [9000, 2300, 520], .3f);
        yard.Lay("cover", () => { var s = Cloth.Cut("cover", Cover(), .0125f); s.Id = [.. s.Id.Select(_ => (byte)Part.Velvet)]; return s; }, [4200, 1200, 280], .4f, .004f);
        yard.Pack("feast"); yard.Show();
    }
}
