using System.Numerics;
using MantisProject;
using static System.MathF;
using static Fittings;
using static Shape;

/// <summary>What the fire has left of the chapel's timber: pews, doors, beams, a piece of the roof, and the organ with its pipes like ribs.</summary>
static class Woodwork
{
    static float Pointed(float x, float y, float half, float spring, float bend) => Tracery.Pointed(new(x, y), half, spring, bend);
    /// <summary>Char breaks oak into small cushions with deep cracks between them.</summary>
    static float Char(Vector3 p, float size, float deep, uint s) { var (near, next, _) = Cells(p / size, s); return deep * Smooth(.13f, .01f, next - near) - deep * .12f; }

    /// <summary>A beam of 32 by 38 cm along X, from zero. The fire has eaten one end of it if it is burnt off.</summary>
    static (Field, Func<Vector3, int>) Beam(int seed, float length, float eaten)
    {
        uint s = (uint)seed * 71 + 3;
        return (p =>
        {
            float thin = eaten > 0 ? Smooth(length - eaten, length, p.X + .22f * Noise(p * 2.2f, s)) : 0, sag = .02f * Sin(p.X * 1.7f + seed); var q = new Vector2(p.Y + sag, p.Z + .015f * Sin(p.X * 2.3f)); float half = 1 - .86f * thin; float d = Box(q, new Vector2(.19f, .16f) * half, .028f); d = Max(d, Max(-p.X, p.X - length)); if (d > .07f) return d;
            return d * .85f + Char(p with { X = p.X * .42f }, .075f, .013f, s) + .010f * Noise(p * 3.1f, s) + .012f * thin * Noise(p * 14, s);
        }, p => Part.OakUp + 3 + seed % 5);
    }

    /// <summary>One leaf of a door, its hinge at X zero and its free edge at <paramref name="wide"/>. Boards outside, a braced frame inside, bands of iron on both.</summary>
    static (Field, Func<Vector3, int>) Leaf(int seed, float wide, Func<float, float> top, bool carved) => Of((p, pile) =>
    {
        float up = top(p.X), edge = Max(Max(-p.X, p.X - wide), Max(.015f - p.Y, (p.Y - up) * .8f)); if (edge > .15f || Abs(p.Z) > .3f) { pile.Add(Max(edge, Abs(p.Z) - .1f), Part.OakUp); return; }
        // Boards that have shrunk away from each other.
        float board = wide / 6, k = Math.Clamp(Floor(p.X / board), 0, 5), u = p.X - (k + .5f) * board; pile.Add(Max(Max(Max(Abs(u) - board / 2 + .003f, Abs(p.Z + .004f * Hash((int)k, seed)) - .034f + .25f * Max(0, Abs(u) - board / 2 + .012f)), edge), -9), Part.OakUp + 1 + (int)k);
        // The frame on the inner side, +Z.
        float rim = Max(Max(edge, -(edge + .115f)), Abs(p.Z - .052f) - .022f); pile.Melt(rim, Part.OakUp + 9, .004f);
        foreach (float y in (float[])[.62f, 1.95f, 3.25f]) pile.Melt(Max(Max(Abs(p.Y - y) - .085f, Abs(p.Z - .052f) - .024f), edge), Part.OakAcross + (int)y, .004f);
        if (!carved) foreach (float y in (float[])[.62f, 1.95f]) { var a = new Vector2(p.X - .1f, p.Y - y - .08f); float brace = Max(Abs(a.X * .72f - a.Y * .69f + (1.13f * .69f - (wide - .2f) * .72f) * 0) - .06f, Max(Abs(p.Y - y - .665f) - .60f, Abs(p.Z - .050f) - .019f)); pile.Melt(Max(brace, edge), Part.OakUp + 11, .004f); }
        else foreach (var (low, high) in ((float, float)[])[(.70f, 1.86f), (2.03f, 3.16f)])
        {
            // Blind lights with cusped heads in the panels.
            float n = 3, pitch = (wide - .24f) / n, c = Math.Clamp(Floor((p.X - .12f) / pitch), 0, n - 1), x = p.X - .12f - (c + .5f) * pitch; float light = Max(Pointed(x, p.Y, pitch / 2 - .025f, high - .30f, pitch * .62f), low + .04f - p.Y); float web = Max(Max(low - p.Y, p.Y - high), Max(-light, Abs(p.Z - .046f) - .014f)); pile.Melt(Max(web, edge), Part.OakUp + 13, .003f);
            float foil = Max(light, -Min(Circle(new(x, p.Y - high + .30f), new(0, .06f), pitch * .27f), Max(Abs(x) - pitch * .36f, p.Y - high + .34f))); pile.Melt(Max(Max(foil, high - .5f - p.Y), Max(Abs(p.Z - .042f) - .009f, edge)), Part.OakUp + 14, .002f);
        }
        // Bands of iron with split ends, on both faces, and nails.
        foreach (float y in carved ? (float[])[.36f, 3.40f] : [.40f, 1.55f, 2.75f])
        {
            float reach = wide * .86f, band = Max(Abs(p.Y - y) - .042f + .016f * Smooth(0, reach, p.X), Max(-p.X, p.X - reach)); foreach (int f in (int[])[-1, 1]) band = Min(band, Bow(new(p.X, p.Y, 0), new(reach - .02f, y, 0), new(reach + .10f, y + f * .02f, 0), new(reach + .05f, y + f * .14f, 0), .017f, .009f, 6)); foreach (int f in (int[])[-1, 1]) band = Min(band, Bow(new(p.X, p.Y, 0), new(reach * .45f, y, 0), new(reach * .62f, y + f * .03f, 0), new(reach * .60f, y + f * .17f, 0), .014f, .007f, 6));
            pile.Melt(Max(Max(band, Abs(Abs(p.Z + .004f) - .038f) - (p.Z > 0 && carved == false ? .046f : .010f)), edge - .0f), Part.Iron, .002f); float m = Round(p.X / .19f) * .19f; if (m > .02f && m < reach) pile.Melt(Ellipsoid(new(p.X - m, p.Y - y, Abs(p.Z) - (p.Z > 0 && !carved ? .084f : .048f)), new(.016f, .016f, .012f)), Part.Iron + 1, .003f);
        }
        // A ring to pull, and on the barred door the hook that holds the bar.
        foreach (int f in (int[])[-1, 1]) { var h = p - new Vector3(wide - .17f, 1.18f, f * .062f); pile.Melt(Max(new Vector2(h.X, h.Y).Length() - .048f, Abs(h.Z) - .012f), Part.Iron + 2, .003f); pile.Melt(Torus(new(h.X, h.Z - f * .016f, h.Y + .085f), .078f, .0095f), Part.Iron + 1, .003f); }
        if (!carved) { var h = p - new Vector3(wide * .45f, 1.28f, 0); float hook = Max(Min(Min(Box(new Vector2(h.Z - .105f, h.Y + .10f), new(.075f, .010f)), Box(new Vector2(h.Z - .175f, h.Y + .02f), new(.010f, .13f))), Box(new Vector2(h.Z - .078f, h.Y), new(.008f, .19f))), Abs(h.X) - .032f); pile.Melt(hook, Part.Iron + 2, .004f); }
        // Whoever was locked in has tried to get out.
        if (p.Z > .02f && p.Y is > .8f and < 1.9f) { var g = Turn(new(p.X - wide * .62f, p.Y - 1.45f), .22f); float claw = 9; for (int i = 0; i < 4; i++) claw = Min(claw, Abs(g.X - (i - 1.5f) * .045f + .01f * Sin(g.Y * 9 + i)) + .05f * Max(0, Abs(g.Y) - .28f + .05f * i)); pile.D += .009f * Smooth(.012f, .002f, claw); }
    }, (uint)seed * 31, .0016f);

    /// <summary>The bar of the south door: a squared trunk with iron shoes, 3.3 m long and centred.</summary>
    static void Bar(Vector3 p, Pile pile)
    {
        float d = Box(new Vector2(p.Y, p.Z), new(.082f, .062f), .014f) + .006f * Noise(p * 4, 4); pile.Add(Max(d, Abs(p.X) - 1.65f), Part.OakAcross + 3); foreach (float x in (float[])[.36f, 1.50f]) pile.Melt(Max(Box(new Vector2(p.Y, p.Z), new(.090f, .070f), .012f), Abs(Abs(p.X) - x) - .045f), Part.Iron, .002f); pile.Melt(Max(Box(new Vector2(p.Y, p.Z), new(.088f, .068f), .012f), Abs(Abs(p.X) - 1.63f) - .035f), Part.Iron + 1, .002f);
    }

    /// <summary>A bench for five, 2.5 m long along X, looking toward -Z. The burnt one has lost an end.</summary>
    static (Field, Func<Vector3, int>) Pew(int seed, bool burnt)
    {
        uint s = (uint)seed * 41 + 1; const float half = 1.25f;
        return Of((p, pile) =>
        {
            float x = Abs(p.X), y = p.Y, z = p.Z; if (Max(Max(x - half - .15f, y - 1.3f), Abs(z) - .45f) > .2f) { pile.Add(Max(Max(x - half - .1f, y - 1.2f), Abs(z) - .4f), Part.OakUp); return; }
            pile.Add(Max(Box(new Vector2(y - .455f, z + .035f), new(.024f, .215f), .010f), x - half), Part.OakAcross + 1); pile.Melt(Max(Length(Max(Abs(y - .44f) - .02f, 0), z + .25f) - .020f, x - half), Part.OakAcross + 2, .006f);
            var back = Turn(new(z - .20f, y - .45f), -.13f); pile.Add(Max(Max(Abs(back.X) - .016f, Abs(back.Y - .24f) - .235f), x - half), Part.OakAcross + 5); pile.Melt(Max(Box(back - new Vector2(0, .49f), new(.040f, .030f), .012f), x - half), Part.OakAcross + 7, .006f);
            // Panels in the back, and a rail to kneel on behind it.
            float u = p.X / .5f, m = (u - Round(u)) * .5f; pile.Melt(Max(Max(Abs(Abs(m) - .235f) - .022f, Abs(back.X) - .026f), Max(Abs(back.Y - .24f) - .235f, x - half)), Part.OakUp + 6, .004f); if (back.X > 0) pile.Melt(Max(Max(Abs(Max(Pointed(m, back.Y, .17f, .22f, .21f), .06f - back.Y)) - .010f, Abs(back.X - .018f) - .010f), x - half), Part.OakUp + 7, .004f);
            pile.Add(Max(Box(new Vector2(y - .20f, z - .36f), new(.020f, .07f), .008f), x - half), Part.OakAcross + 9); pile.Add(Max(Max(Abs(y - .23f) - .21f, Abs(z + .17f) - .015f), x - half + .02f), Part.OakAcross + 11);
            // The ends: boards with a blind window, a scrolled arm and a tuft of leaves on top.
            float e = x - half - .028f, line = Max(Box(new Vector2(z - .02f, y - .40f), new(.29f, .40f), .02f), -Circle(new(z + .33f, y - .78f), default, .20f)); line = Min(line, Box(new Vector2(z - .19f, y - .78f), new(.10f, .24f), .02f)); float board = Max(line, Abs(e) - .032f); board = Max(board, -Max(Max(Pointed(z - .03f, y, .19f, .42f, .24f), .10f - y), .020f - e)); pile.Melt(board, Part.OakUp + 12, .004f);
            float leaf = Ellipsoid(new(e, y - 1.115f, z - .19f), new(.042f, .115f, .085f)); leaf = Blend(leaf, Ellipsoid(new(e, y - 1.075f, Abs(z - .19f) - .085f), new(.036f, .060f, .050f)), .03f); leaf += .008f * Abs(Sin((z - .19f) * 60) * Cos((y - 1.1f) * 22)); pile.Melt(leaf, Part.OakUp + 14, .015f); pile.Melt(Length(Length(y - 1.02f, z - .19f) - .055f, e) - .012f, Part.OakUp + 14, .008f);
            float fire = p.X * .9f + .9f * (y - .45f) + .30f * Noise(p * 3.2f, s) + .10f * Noise(p * 9, s + 1); if (burnt) pile.D = Max(Max(pile.D, (fire - .62f) * .7f), -9) + Char(p with { X = p.X * .4f }, .052f, .006f, s) * Smooth(-.5f, .3f, fire); else pile.D += Char(p with { X = p.X * .4f }, .052f, .005f, s) * Smooth(.2f, .9f, fire); pile.D = Max(pile.D, -y);
        }, s, .0016f);
    }

    /// <summary>One of the seven parts into which a pew breaks: its ends, the halves of its seat and of its back, and the rail to kneel on. Together they are the pew.</summary>
    static (Field, Func<Vector3, int>) Broken(int seed, bool burnt, int part)
    {
        var (whole, id) = Pew(seed, burnt); uint s = (uint)seed * 91 + 7;
        return (p =>
        {
            // Oak tears along its grain, so the break is a row of long teeth.
            float teeth = .17f * Noise(new(1, p.Y * 23, p.Z * 23), s) + .06f * Noise(new(2, p.Y * 62, p.Z * 62), s), rail = Max(p.Y - .42f, .24f - p.Z), back = Max(.487f - p.Y, .05f - p.Z), seat = Max(-rail, -back), inside = Abs(p.X) - 1.188f;
            float own = part switch { 0 => p.X + 1.186f, 1 => 1.186f - p.X, 2 => Max(Max(seat, inside), (p.X - .16f + teeth) * .35f), 3 => Max(Max(seat, inside), (.17f - p.X - teeth) * .35f), 4 => Max(Max(back, inside), (p.X + .24f + teeth) * .35f), 5 => Max(Max(back, inside), (-.23f - p.X - teeth) * .35f), _ => Max(rail, inside) };
            return Max(whole(p), own);
        }, id);
    }
    // A coffin breaks at its corners: two ends, two boards on one side and three on the other, and a floor in two halves with the earth on it.
    private static readonly (Vector3, Vector3)[] CoffinBoxes = [(new(-1.02f, .01f, -.27f), new(-.95f, .45f, .27f)), (new(.95f, .01f, -.22f), new(1.02f, .45f, .22f)), (new(-1.0f, .01f, .20f), new(-.42f, .45f, .38f)), (new(-.48f, .01f, .15f), new(1.0f, .45f, .38f)), (new(-1.0f, .01f, -.38f), new(-.42f, .45f, -.20f)), (new(-.48f, .01f, -.38f), new(.50f, .45f, -.20f)), (new(.10f, .01f, -.34f), new(1.0f, .45f, -.15f)), (new(-1.02f, 0, -.38f), new(.40f, .22f, .38f)), (new(-.15f, 0, -.38f), new(1.02f, .22f, .38f))];
    static (Field, Func<Vector3, int>) Coffin(int part)
    {
        var (whole, id) = Fittings.Of(Crypt.Coffin, 21, .0016f);
        return (p =>
        {
            float wide = p.X < -.45f ? .24f + (p.X + 1.0f) * .22f : .361f - (p.X + .45f) * .125f, inner = Max((Abs(p.Z) - wide) * .98f, Abs(p.X) - 1.0f) + .0262f, floor = Max(Min(inner, p.Y - .024f), p.Y - .19f), end = .9735f - Abs(p.X), side = Max(-floor, -end);
            float along = .16f * Noise(new(3, p.Y * 21, p.Z * 6), 77) + .05f * Noise(new(4, p.Y * 57, p.Z * 57), 78), across = .16f * Noise(new(5, 0, p.Z * 19), 79) + .05f * Noise(new(6, p.Y * 50, p.Z * 57), 80);
            float own = part switch { 0 => Max(Max(-floor, end), p.X), 1 => Max(Max(-floor, end), -p.X), 2 => Max(Max(side, -p.Z), p.X + .452f), 3 => Max(Max(side, -p.Z), -.448f - p.X), 4 => Max(Max(side, p.Z), p.X + .452f), 5 => Max(Max(side, p.Z), Max(-.448f - p.X, (p.X - .30f + along) * .35f)), 6 => Max(Max(side, p.Z), (.31f - p.X - along) * .35f), 7 => Max(floor, (p.X - .12f + across) * .35f), _ => Max(floor, (.13f - p.X - across) * .35f) };
            return Max(whole(p), own);
        }, id);
    }
    static (Field, Func<Vector3, int>) Lid(int half)
    {
        var (whole, id) = Fittings.Of(Crypt.CoffinLid, 22, .0016f);
        return (p => { float teeth = .15f * Noise(new(7, 0, p.Z * 17), 81) + .05f * Noise(new(8, p.Y * 50, p.Z * 55), 82); return Max(whole(p), (half == 0 ? p.X - .09f + teeth : .10f - p.X - teeth) * .35f); }, id);
    }
    public static void Break(Yard yard)
    {
        (Vector3 Low, Vector3 High)[] boxes = [(new(-1.36f, 0, -.36f), new(-1.15f, 1.26f, .46f)), (new(1.15f, 0, -.36f), new(1.36f, 1.26f, .46f)), (new(-1.2f, 0, -.32f), new(.45f, .56f, .26f)), (new(-.15f, 0, -.32f), new(1.2f, .56f, .26f)), (new(-1.2f, .46f, .03f), new(.05f, 1.06f, .40f)), (new(-.55f, .46f, .03f), new(1.2f, 1.06f, .40f)), (new(-1.2f, .10f, .22f), new(1.2f, .44f, .46f))];
        for (int k = 0; k < 2; k++) for (int part = 0; part < 7; part++) if (k == 0 || part != 1) yard.Cut($"pew{k}_{part}", Broken(k + 1, k == 1, part), boxes[part].Low, boxes[part].High, .0088f, part is > 1 and < 6 ? [7000, 2000, 450] : [3400, 1000, 260], far: .4f, edge: .008f);
        for (int part = 0; part < 9; part++) { var (low, high) = CoffinBoxes[part]; yard.Cut($"coffin_{part}", Coffin(part), low, high, .0070f, part is 7 or 8 ? [6000, 1700, 420] : [3000, 900, 240], far: .3f, edge: .006f); }
        for (int half = 0; half < 2; half++) yard.Cut($"lid_{half}", Lid(half), new(half == 0 ? -1.03f : -.12f, -.01f, -.39f), new(half == 0 ? .30f : 1.03f, .10f, .39f), .0070f, [4200, 1200, 300], far: .3f, edge: .006f);
        yard.Pack("wreck"); yard.Show();
    }

    /// <summary>A stretch of roof that has come down in one piece: two rafters, battens and the slates that still hang on them. Z runs along the rafters.</summary>
    static (Field, Func<Vector3, int>) Slates(int seed)
    {
        uint s = (uint)seed * 51 + 1; const float half = .76f, length = 2.4f, row = .30f, wide = .255f;
        return Of((p, pile) =>
        {
            float ends = Abs(p.Z) - length / 2; foreach (int k in (int[])[-1, 1]) pile.Add(Max(Box(new Vector2(p.X - k * .50f, p.Y + .185f), new(.065f, .095f), .012f), ends) + Char(p with { Z = p.Z * .42f }, .06f, .007f, s), Part.OakAlong + 4 + k); float b = p.Z / row, at = Round(b) * row; pile.Add(Max(Box(new Vector2(p.Z - at, p.Y + .073f), new(.026f, .018f), .005f), Abs(p.X) - half + .05f * Noise(new(at, seed, 2), s)), Part.OakAcross + 6);
            // Each slate lies on the two rows below it.
            for (int k = (int)Floor(p.Z / row) - 1; k <= (int)Floor(p.Z / row) + 1; k++)
            {
                float shift = (k & 1) * wide / 2, u = (p.X + shift) / wide; int i = (int)Floor(u); if (Hash(i, k, 7, s) < .14f) continue; float x = p.X + shift - (i + .5f) * wide, z = p.Z - (k + .5f) * row; if (Abs(p.X) > half + .02f + .05f * Hash(k, 3, 3, s)) continue; var q = Turn(new(x, z), .05f * (Hash(i, k, 9, s) - .5f));
                float lift = p.Y + .030f - .055f * q.Y - .010f * Hash(i, k, 4, s), plate = Max(Box(q, new(wide / 2 - .004f, row * .86f), .006f) + .012f * Max(0, Noise(p * 16, s)), Abs(lift) - .0075f - .003f * Noise(p * 30, s)); pile.Add(plate * .9f, Part.Stone + 1 + (i * 7 + k * 3 & 15));
            }
            pile.D = Max(pile.D, ends);
        }, s, .0010f);
    }

    /// <summary>The organ's loft over the northern door: a floor on curved brackets and a parapet of carved panels. Its floor is at zero, the wall at Z zero.</summary>
    static void Loft(Vector3 p, Pile pile)
    {
        const float half = ChapelPlan.LoftHalf, deep = ChapelPlan.LoftDeep; float x = Abs(p.X), y = p.Y, z = p.Z; float board = z / .27f; pile.Add(Max(Max(Abs(y + .03f) - .03f + .004f * Smooth(.45f, .49f, Abs(board - Round(board))), x - half), Max(-z, z - deep)), Part.OakAcross + (int)Floor(board) % 9 + 9); pile.Add(Max(Box(new Vector2(z - deep + .10f, y + .20f), new(.10f, .15f), .02f), x - half), Part.OakAcross + 2);
        float joist = x / .82f; pile.Add(Max(Max(Abs((joist - Round(joist)) * .82f) - .055f, Abs(y + .14f) - .09f), Max(-z, z - deep + .1f)), Part.OakAlong + 3);
        pile.Melt(Max(Length(y + .335f, z - deep + .02f) - .035f, x - half), Part.OakAcross + 4, .01f); pile.Melt(Max(Length(y + .055f, z - deep - .012f) - .030f, x - half - .01f), Part.OakAcross + 4, .006f);
        // Brackets like the ribs of a ship.
        foreach (float at in (float[])[2.45f, 3.18f]) { var q = p with { X = x - at }; float rib = Max(Abs(Length(z - 1.95f, y + 2.05f) - 1.86f) - .085f, Max(Abs(q.X) - .075f, Max(z - 1.95f, -2.1f - y))); pile.Melt(rib, Part.OakUp + 8, .02f); pile.Add(Max(Box(new Vector2(q.X, z - .08f), new(.08f, .08f), .012f), Max(y + .15f, -2.25f - y)), Part.OakUp + 9); }
        // Parapet: posts, panels with a pointed light and a wheel each, and a rail worn by hands.
        foreach (float line in (float[])[0, 1])
        {
            float run = line == 0 ? p.X : z - deep / 2, off = line == 0 ? z - deep + .06f : x - half + .06f, end = line == 0 ? half : deep / 2; if (Abs(off) > .25f) continue; float n = line == 0 ? 8 : 3, pitch = 2 * end / n, c = Math.Clamp(Floor((run + end) / pitch), 0, n - 1), u = run + end - (c + .5f) * pitch;
            float panel = Max(Max(Abs(off) - .018f, Abs(run) - end), Max(-y, y - .92f)); float light = Max(Pointed(u, y, pitch / 2 - .09f, .50f, pitch * .55f), .14f - y); var w = Turn(new(u, y - .56f), .3f + c); float wheel = 9; for (int k = 0; k < 3; k++) wheel = Min(wheel, Circle(Turn(w, k * Tau / 3), new(.075f, 0), .062f)); panel = Max(panel, -Max(Min(wheel, Max(light, y - .42f)), .004f - Abs(off)));
            pile.Melt(panel, Part.OakUp + 2 + (int)c, .004f); pile.Melt(Max(Abs(light) - .014f, Abs(off) - .032f), Part.OakUp + 11, .004f); float post = Max(Max(Abs(Abs(u) - pitch / 2) - .045f, Abs(off) - .045f), Max(-y - .3f, y - .98f)); pile.Melt(Max(post, Abs(run) - end - .03f), Part.OakUp + 12, .006f); pile.Melt(Max(Box(new Vector2(off, y - .96f), new(.075f, .035f), .02f), Abs(run) - end - .04f), (line == 0 ? Part.OakAcross : Part.OakAlong) + 7, .008f);
        }
    }

    /// <summary>The organ. Its pipes rise from the chest, swell outward and close again on a spine. The fire has bent some and dropped others.</summary>
    static void Organ(Vector3 p, Pile pile)
    {
        float x = Abs(p.X), y = p.Y, z = p.Z; int side = p.X < 0 ? 0 : 1; uint s = 77;
        // The case below, its panels, and the desk with two rows of keys.
        float body = Max(Max(x - 2.35f, Max(-y, y - 1.55f)), Max(-z, z - .72f)); if (body < .3f)
        {
            float u = p.X / .47f, m = p.X - Math.Clamp(Round(u), -4, 4) * .47f; float light = Max(Pointed(m, y, .16f, 1.05f, .19f), .28f - y); float front = Max(body, -Max(light, .68f - z)); pile.Add(front, Part.OakUp + 1 + (int)Abs(Round(u))); pile.Melt(Max(Abs(light + .008f) - .012f, Abs(z - .725f) - .016f), Part.OakUp + 6, .004f); foreach (float at in (float[])[.09f, 1.47f]) pile.Melt(Max(Box(new Vector2(z - .73f, y - at), new(.045f, .07f), .02f), x - 2.40f), Part.OakAcross + 1, .01f); pile.Melt(Max(Length(z - .78f, y - 1.40f) - .018f, x - 2.4f), Part.Gold, .004f);
            pile.D = Max(pile.D, -Box(p - new Vector3(0, 1.02f, .62f), new(.62f, .30f, .26f), .01f)); for (int k = 0; k < 2; k++) { var q = p - new Vector3(0, .84f + k * .11f, .66f - k * .13f); pile.Add(Box(q, new(.60f, .022f, .075f), .004f), Part.OakAcross + 3); float key = q.X / .0235f; int n = (int)Floor(key); if (Hash(n, k, 1, s) < .87f) { float drop = Hash(n, k, 2, s) > .8f ? .012f : 0; pile.Add(Max(Max(Abs((key - n - .5f) * .0235f) - .0105f, Abs(q.Y - .030f + drop) - .009f), Abs(q.Z - .012f) - .062f) * .9f, Part.Bone + (n & 7)); } }
        }
        // The spine.
        if (x < .5f && y > 1.4f) { float k = Round((y - 1.75f) / .235f); k = Math.Clamp(k, 0, 23); var q = p - new Vector3(0, 1.75f + k * .235f, .30f); float bone = Ellipsoid(q, new(.095f, .085f, .085f)); bone = Blend(bone, Capsule(q with { X = x }, new(.05f, 0, 0), new(.20f, .035f, -.03f), .032f, .018f), .03f); bone = Blend(bone, Capsule(q, new(0, 0, .05f), new(0, -.06f, .17f), .028f, .012f), .03f); pile.Melt(bone, Part.OakUp + 16 + (int)k % 6, .03f); pile.Melt(Max(Length(p.X, 0, z - .28f) - .052f, Max(1.5f - y, y - 7.2f)), Part.OakUp + 15, .03f); }
        // The pipes, from the short ones in the middle to the long ones outside.
        if (y > 1.4f) for (int k = 0; k < 11; k++)
        {
            if (side == 1 && k is 5 or 8 && side == 1) continue; if (side == 0 && k == 9) continue; float t = k / 10f, foot = .20f + .205f * k, r = .042f + .046f * t, height = 1.2f + 4.55f * Pow(t, .85f), reach = foot * (1.02f + .10f * t); if (x > reach + .5f) continue;
            var o = p with { X = x }; float bent = side == 1 && k == 6 ? .35f : 0; Vector3 a = new(foot, 1.55f, .42f), b = new(foot, 1.84f, .42f), c = new(reach + .10f * t, 1.84f + height * .42f, .50f), d = new(reach * .98f + bent, 1.84f + height * .74f, .52f), e = new(.17f + bent * 2, 1.84f + height, .34f);
            float pipe = Capsule(o, a, b, .018f, r); float tube = Min(Capsule(o, b, b + new Vector3((c.X - foot) * .22f, height * .10f, .01f), r, r), Bow(o, b + new Vector3((c.X - foot) * .22f, height * .10f, .01f), new Vector3(reach + .14f * t, 1.84f + height * .55f, .56f), Vector3.Lerp(d, e, .30f) + new Vector3(.04f, .04f * height, 0), r, r * .94f, 18)); tube = Min(tube, Bow(o, Vector3.Lerp(d, e, .30f) + new Vector3(.04f, .04f * height, 0), Vector3.Lerp(d, e, .62f) + new Vector3(0, .11f * height, 0), e, r * .94f, r * .72f, 16)); pipe = Min(pipe, tube);
            // The mouth: a flat lip and a dark slot.
            var m = o - new Vector3(foot + (c.X - foot) * .05f, 1.99f, .42f); float cut = Max(Abs(m.X) - r * .62f, Max(Abs(m.Y) - .020f - .15f * r, r * .35f - m.Z)); pipe = Max(pipe, -cut); pipe = Min(pipe, Max(Max(Abs(m.X) - r * .66f, Abs(m.Y - .055f - .3f * r) - .035f - .2f * r), Abs(m.Z - r * .93f) - .006f)); pipe += .010f * Max(0, Noise(p * 5, s + (uint)k)) * Smooth(.45f, .9f, t);
            pile.Add(pipe, Part.Iron + 5 + k % 5);
        }
        pile.D = Max(pile.D, Max(-y, -z));
    }

    public static void Carve(Yard yard)
    {
        float[] some = [12000, 3400, 800], more = [26000, 7000, 1600]; const float leaf = 1.485f; float South(float x) => ChapelPlan.DoorSpring + ChapelPlan.Rise(ChapelPlan.DoorHalf - x, ChapelPlan.DoorHalf, ChapelPlan.DoorBend) - .02f; float North(float x) => ChapelPlan.NorthSpring + ChapelPlan.Rise(ChapelPlan.NorthHalf - x, ChapelPlan.NorthHalf, ChapelPlan.NorthBend) - .02f;
        void Cut(string name, (Field, Func<Vector3, int>) of, Vector3 low, Vector3 high, float cell, float[] levels, float far = .4f) => yard.Cut(name, of, low, high, cell, levels, far: far, edge: .008f);
        Cut("beam0", Beam(1, 4.5f, 0), new(0, -.24f, -.21f), new(4.5f, .24f, .21f), .0135f, [6000, 1700, 400]); Cut("beam1", Beam(2, 3.6f, 1.5f), new(0, -.24f, -.21f), new(3.7f, .24f, .21f), .0125f, [6000, 1700, 400]); Cut("beam2", Beam(3, 2.2f, 0), new(0, -.24f, -.21f), new(2.2f, .24f, .21f), .0125f, [3600, 1000, 300]);
        Cut("leaf_south", Leaf(1, leaf, South, false), new(-.02f, 0, -.16f), new(leaf + .02f, 5.05f, .22f), .0088f, more); Cut("leaf_north", Leaf(2, leaf, North, true), new(-.02f, 0, -.16f), new(leaf + .02f, 4.05f, .16f), .0080f, more);
        Cut("bar", Of(Bar, 5, .0016f), new(-1.68f, -.11f, -.09f), new(1.68f, .11f, .09f), .0075f, [5000, 1400, 400]);
        Cut("pew0", Pew(1, false), new(-1.36f, 0, -.36f), new(1.36f, 1.26f, .46f), .0088f, more); Cut("pew1", Pew(2, true), new(-1.36f, 0, -.36f), new(1.36f, 1.26f, .46f), .0088f, some);
        for (int i = 0; i < 2; i++) Cut($"slates{i}", Slates(i + 1), new(-.85f, -.31f, -1.2f), new(.85f, .06f, 1.2f), .0085f, [16000, 4200, 900]);
        Cut("loft", Of(Loft, 6, .0018f), new(-3.45f, -2.3f, 0), new(3.45f, 1.03f, 2.30f), .0150f, [38000, 10000, 2200], .6f);
        Cut("organ", Of(Organ, 7, .0014f), new(-2.80f, 0, 0), new(2.80f, 7.35f, .90f), .0135f, [70000, 18000, 4000], .6f);
        yard.Pack("woodwork"); yard.Show();
    }
}
