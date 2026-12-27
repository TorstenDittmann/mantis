using System.Numerics;
using Mantis.Rendering;
using MantisProject.Island;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>
/// The cold smithy on the road to the pass. Genzo's brother forged a blade here that killed a friend and would not stop, and since then no fire has burned. The blades that he never finished hang
/// under the eaves and touch in the wind. What he could not stop is bound to the post beside his door.
/// X runs along the road toward Momiji and Z toward the road, in metres from the middle of the house. The land falls a little, so its floor of clay stands on a row of stones.
/// </summary>
internal static class ColdSmithy
{
    private const float East = 4.2f, West = -4.2f, Door = -1.4f, South = 2.6f, North = -2.6f, F = .24f, Raised = F + .42f, Pole = 2.44f, Out = 2.98f;
    public static readonly Homestead Home = new() { House = null!, At = Isle.Of("smithy").At + new Vector3(3.2f, 0, -8.0f), Turn = -.378f };
    private static float Dice(int k) => Maker.Dice(k, 1910);
    private static float Clamp(float t) => Math.Clamp(t, 0, 1);
    /// <summary>A point on the land, seen from the middle of the house.</summary>
    private static Vector3 G(float x, float z, float up = 0) { var p = Home.On(x, 0, z); return new(x, Ground.Height(p.X, p.Z) - Ground.On(Home.At).Y + up, z); }

    private static readonly ThatchRoof Roof = new() { Long = 5.35f, Deep = 3.65f, Eave = 2.98f, Ridge = 5.85f, Gable = 4.85f, Top = 3.05f, Straw = new("thatch", new Wear(.60f, .05f, .92f) { Uneven = 1, Relief = 1.3f, Tint = new(.74f, .70f, .62f, .75f) }) };
    private static readonly Look Board = new("cedar", new Wear(.55f, .35f, .30f) { Uneven = 1, Relief = 1.3f, Tint = new(.40f, .40f, .39f, .45f) }, .9f), Beam = new("cedar", new Wear(.6f, .3f, .22f) { Uneven = 1, Tint = new(.34f, .31f, .28f, .6f) }, .9f), Mossed = new("fieldstone", new Wear(.5f, .15f, .85f), 1, true), Hearth = new("clay", new Wear(.6f, .2f) { Uneven = 1, Tint = new(.44f, .38f, .34f, .8f) }, .8f),
        Dust = new("ash", new Wear(0, 0) { Uneven = .8f, Tint = new(.95f, .93f, .90f, .7f) }), Rust = new("rust", new Wear(.6f, .3f) { Tint = new(.50f, .42f, .38f, .6f) }), Raws = new("steel", new Wear(.35f, .9f) { Uneven = 1, Tint = new(.95f, .86f, .78f, 1) }), Slag = new("castiron", new Wear(.5f, .2f, .55f) { Uneven = 1, Tint = new(.9f, .74f, .62f, 1) }, .5f, true), Quench = new("ash", default) { Plain = new(new(.010f, .012f, .010f, 1), 0, .10f) },
        Old = new("rope", new Wear(.6f, 0) { Tint = new(.40f, .36f, .31f, 1) }), New = new("rope", new Wear(.1f, 0) { Tint = new(1.05f, .92f, .68f, 1) }), Bevel = new("ash", default) { Plain = new(new(.13f, .125f, .12f, 1), 0, .42f) }, Panes = new("washi", new Wear(.35f, 0) { Uneven = .9f, Relief = .6f, Tint = new(.62f, .54f, .42f, .8f) }, .45f), Bare = new("steel", new Wear(.1f, .5f) { Tint = new(1.1f, 1.08f, 1.05f, .8f) });

    // ---------------------------------------------------------------- the house

    private static readonly Vector3 Trough = new(2.55f, F, -1.40f), Anvil = new(1.15f, F, -.55f), Kept = new(Door, F, .62f);
    /// <summary>Where he sits at the anvil, and where beside his friend.</summary>
    private static readonly Vector3 Seated = Anvil + new Vector3(.64f, 0, 0);
    private const float Leaf = .92f, Sill = -1.45f, Block = .47f;

    private static void Walls(Maker m, Maker fine)
    {
        // Stones under the sills, and the floor of clay that he once beat flat.
        for (int s = 0; s < 4; s++) { bool along = s < 2; float at = along ? s == 0 ? South : North : s == 2 ? East : West, from = along ? West : North, to = along ? East : South; for (float q = from; q < to; q += .86f) { float x = along ? q + .43f : at, z = along ? at : q + .43f; m.Stone(Mossed, G(x, z, .06f), new Vector3(along ? .98f : .50f, .50f, along ? .50f : .98f) * (.92f + .16f * Dice((int)(q * 9) + s * 70)), 0, .75f, new(.72f), m.Coarse ? 5 : 8); } }
        m.Log(Beam, new(Door - .05f, F - .035f, South), new(East + .05f, F - .035f, South), .085f, .080f, default, new(.8f, .76f, .7f), .05f, 11);
        m.Sheet(Looks.Doma, (u, v) => { float x = float.Lerp(Door, East, u), z = float.Lerp(North, South, v); return new(x, F + .012f * Maker.Wave(x * 1.7f, z * 1.7f, 1911) + .005f * Maker.Wave(x * 6, z * 6, 1912) - .03f * Exp(-Pow((x - .65f) / .5f, 2) - Pow((z - South) / .5f, 2)), z); }, 44, 40, Vector3.UnitY, (u, v) => new(u * 5.6f, v * 5.2f), (u, v) => { float w = .5f + .5f * Maker.Wave(u * 9, v * 9, 1913), d = Vector2.Distance(new(float.Lerp(Door, East, u), float.Lerp(North, South, v)), new(Anvil.X, Anvil.Z)); return new(new Vector3(1, .96f, .90f) * (.85f + .5f * w) * float.Lerp(.45f, 1, Clamp(d / 1.6f)), 1); });
        // Four frames of posts and beams.
        float[] frames = [West, Door, 1.4f, East]; foreach (float x in frames) foreach (int s in (int[])[-1, 1])
        {
            if (x == 1.4f && s > 0) continue; m.Log(Beam, new(x, F - .06f, s * South), new(x, 3.02f, s * South), .098f, .086f, new(.02f, 0, .01f * s), new(1.0f, .96f, .90f), .05f, 11);
        }
        foreach (float x in frames) { m.Log(Looks.Smoked, new(x, 2.98f, North - .25f), new(x, 2.96f, South + .30f), .115f, .10f, new(0, .07f, 0), new(.60f, .54f, .49f), .06f, 11); if (Abs(x) < 2) m.Log(Looks.Smoked, new(x, 3.0f, 0), new(x, 5.05f, 0), .075f, .065f, default, new(.40f, .36f, .33f), .05f, 9); if (Abs(x) < 2) foreach (int s in (int[])[-1, 1]) m.Log(Looks.Smoked, new(x, 3.05f, s * 2.45f), new(x, 5.10f, s * .04f), .06f, .05f, default, new(.36f, .33f, .30f), .05f, 8); }
        foreach (int s in (int[])[-1, 1]) m.Log(Beam, new(West - .25f, 3.10f, s * South), new(East + .25f, 3.10f, s * South), .10f, .095f, new(0, -.03f, 0), new(.9f, .86f, .8f), .05f, 11);
        for (float x = West - .7f; x < East + .8f; x += .62f) foreach (int s in (int[])[-1, 1]) { float top = Roof.Under(Min(Abs(x), 2.6f), .1f) - .05f; if (Abs(x) < 2.8f) m.Log(Looks.Smoked, new(x, Roof.Under(x, 3.3f) - .05f, s * 3.3f), new(x, top, s * .1f), .042f, .034f, default, new(.44f, .40f, .36f), .05f, 7); }
        // Boards, black from forty years of a fire that is out, and green from ten years without one.
        void Side(Vector3 from, Vector3 to, Vector3 out_, int seed, Func<int, bool>? gone = null, float low = .30f, Func<int, float>? foot = null)
        {
            var way = Vector3.Normalize(to - from); float wide = Vector3.Distance(from, to); int n = (int)(wide / .236f); float step = wide / n;
            for (int i = 0; i < n; i++)
            {
                if (gone?.Invoke(i) == true) continue; int k = seed + i; var p = from + way * ((i + .5f) * step) + out_ * (.02f + .008f * (Dice(k) - .5f)); float under = foot?.Invoke(i) ?? low - .06f * Dice(k + 40); float t = Dice(k + 80); var tone = t < .07f ? new Vector3(1.7f, 1.55f, 1.35f) : t > .76f ? new(.40f, .42f, .40f) : Vector3.Lerp(new(1.15f, 1.17f, 1.14f), new(.62f, .60f, .56f), Dice(k + 120));
                m.Timber(Board, p with { Y = under }, p with { Y = 3.20f }, step - .010f - .02f * Dice(k + 160), .024f, way, tone, .0028f); m.Flat(Board, p + way * (step * .42f) - out_ * .028f + new Vector3(0, under - p.Y, 0), way * (step * .16f), new(0, 3.20f - under, 0), out_, new(.22f));
            }
            foreach (float y in (float[])[.95f, 2.05f]) m.Timber(Looks.Smoked, from + new Vector3(0, y, 0) - out_ * .035f, to + new Vector3(0, y, 0) - out_ * .035f, .085f, .05f, Vector3.UnitY, new(.6f, .54f, .48f), .003f);
        }
        var room = m; m = new Maker { Coarse = room.Coarse };
        // Behind the hearth four boards end above the ground: there he threw out the cinders. Through it one sees the wood.
        Side(new(West, 0, North), new(East, 0, North), -Vector3.UnitZ, 1000, i => i is 29, foot: i => i is >= 18 and <= 21 ? 1.32f + .03f * Dice(i) : .28f); m.Timber(Looks.Smoked, new(.05f, 1.33f, North), new(1.1f, 1.33f, North), .07f, .07f, Vector3.UnitY, new(.7f, .6f, .5f)); for (float x = .13f; x < 1.05f; x += .13f) m.Bamboo(Looks.Cane, new(x, .30f, North), new(x, 1.32f, North), .014f, null, 7);
        Side(new(East, 0, North), new(East, 0, South), Vector3.UnitX, 1100, i => i is 14 or 15); Side(new(West, 0, North), new(West, 0, South), -Vector3.UnitX, 1200);
        // Forty years of smoke are still on the boards over the hearth and under the roof.
        m.Tone(p => { if (p.Z > North + .04f && Abs(p.X - East) > .06f) return Vector3.One; float side = (p.X - Trough.X) / (1.0f + .35f * Max(0, p.Y - .9f)), w = Maker.Wave(p.X * 2.1f + p.Z, p.Y * 1.1f, 1923), soot = Exp(-side * side * 1.6f) * Clamp((p.Y - F - .55f) / .5f) * Clamp((1.2f - p.Z) / 3) + .55f * Clamp((p.Y - 2.3f) / .7f); return Vector3.One * float.Lerp(1, .10f, Clamp(soot * 1.25f + .12f * w * Min(1, soot * 4))); }); room.Take(m); m = room;
        // The room beside the hearth: clay over boards, a window that is shut, and a door.
        m.Flat(Looks.Sooty, new(West, 1.10f, South - .02f), new(Door - West, 0, 0), new(0, 1.96f, 0), Vector3.UnitZ, new(.95f, .92f, .88f), 16, 12, .010f, p => new(Vector3.One * (.66f + .34f * Clamp((p.Y - 1.1f) / .7f)), 1)); m.Flat(Looks.Sooty, new(West, F, South - .10f), new(Door - West, 0, 0), new(0, 2.8f, 0), -Vector3.UnitZ, new(.5f));
        for (int i = 0; i < 12; i++) { float x = West + .12f + i * .236f; m.Timber(Board, new(x, .30f, South + .02f), new(x, 1.13f, South + .02f), .222f, .024f, Vector3.UnitX, Vector3.One * (.7f + .6f * Dice(i + 1300)), .0028f); } m.Timber(Looks.Smoked, new(West, 1.14f, South + .03f), new(Door, 1.14f, South + .03f), .10f, .06f, Vector3.UnitY, new(.7f, .62f, .55f));
        var pane = new Vector3((West + Door) / 2, 1.86f, South + .02f); m.Box(Looks.Dark, new(1.24f, .78f, .02f), pane); foreach (int s in (int[])[-1, 1]) { m.Timber(Looks.Smoked, pane + new Vector3(-.70f, s * .42f, .02f), pane + new Vector3(.70f, s * .42f, .02f), .075f, .08f, Vector3.UnitY, new(.75f, .66f, .58f)); m.Timber(Looks.Smoked, pane + new Vector3(s * .64f, -.42f, .02f), pane + new Vector3(s * .64f, .42f, .02f), .075f, .08f, Vector3.UnitX, new(.75f, .66f, .58f)); }
        for (int i = 0; i < 6; i++) m.Timber(Board, pane + new Vector3(-.52f + i * .206f, -.40f, .03f), pane + new Vector3(-.52f + i * .206f, .40f, .03f), .200f, .022f, Vector3.UnitX, Vector3.One * (.8f + .5f * Dice(i + 1320)), .003f); foreach (int s in (int[])[-1, 1]) m.Timber(Board, pane + new Vector3(-.72f, .22f * s - .05f, .055f), pane + new Vector3(.74f, .22f * s + .06f, .055f), .085f, .024f, Vector3.UnitY, new(1.7f, 1.45f, 1.2f), .003f);
        Room(m, fine); Roof.Build(m, fine, 2600);
        // What grows up there where it has begun to rot.
        for (int i = 0; i < 26; i++) { float t = Dice(i + 1340) * 1.7f - .85f, s = .10f + .62f * Dice(i + 1370); int side = i % 3 == 0 ? -1 : 1; var p = Roof.Slope(side, t, s); for (int k = 0; k < 8; k++) { float a = Dice(i * 8 + k + 1400) * Tau, l = .10f + .20f * Dice(i * 8 + k + 1620); fine.Stalk(k % 4 == 0 ? Looks.Straw : Looks.Green, p, p + new Vector3(Cos(a) * l * .6f, l, Sin(a) * l * .6f), .0045f, k % 4 == 0 ? new(.8f, .66f, .42f) : new(.65f, .85f, .5f), new(0, -l * .1f, 0)); } }
        for (int i = 0; i < 130; i++) { var p = Roof.Slope(i % 3 == 0 ? -1 : 1, Dice(i + 1900) * 1.9f - .95f, Pow(Dice(i + 2200), 1.4f) * .9f); Ruin.Leaf(fine, p + new Vector3(0, .02f, 0), Dice(i + 2500) * Tau, .075f + .025f * Dice(i + 2800), i + 3100); }
    }

    /// <summary>His side of the wall: clay, the door that stays shut, and what somebody has put before it.</summary>
    private static void Room(Maker m, Maker fine)
    {
        Vector4 Soot(Vector3 p) { float w = .5f + .5f * Maker.Wave(p.Z * 1.6f, p.Y * 1.6f, 1914); return new(Vector3.One * float.Lerp(1.05f, .40f, Clamp((p.Y - 1.3f + .5f * w) / 1.5f)), 1); }
        float z1 = Sill, z2 = Sill + Leaf * 2; m.Flat(Looks.Sooty, new(Door, Raised + 1.80f, z1), new(0, 0, z2 - z1), new(0, .66f, 0), Vector3.UnitX, new(.9f), 10, 5, .008f, Soot); m.Flat(Looks.Sooty, new(Door, F, z2), new(0, 0, South - z2), new(0, 2.8f, 0), Vector3.UnitX, new(.9f), 14, 16, .010f, Soot); m.Flat(Looks.Sooty, new(Door, F, North), new(0, 0, z1 - North), new(0, 2.8f, 0), Vector3.UnitX, new(.9f), 7, 16, .010f, Soot); m.Flat(Looks.Dark, new(Door - .10f, F, North), new(0, 0, South - North), new(0, 2.8f, 0), -Vector3.UnitX);
        m.Timber(Looks.Smoked, new(Door + .02f, Raised - .05f, z1 - .1f), new(Door + .02f, Raised - .05f, z2 + .1f), .16f, .10f, Vector3.UnitY, new(1.0f, .86f, .74f), .003f); m.Timber(Looks.Smoked, new(Door + .02f, Raised + 1.82f, z1 - .1f), new(Door + .02f, Raised + 1.82f, z2 + .1f), .12f, .10f, Vector3.UnitY, new(.7f, .62f, .55f), .003f); foreach (float z in (float[])[z1 - .05f, z2 + .05f]) m.Timber(Looks.Smoked, new(Door + .02f, F, z), new(Door + .02f, 3.0f, z), .10f, .10f, null, new(.7f, .62f, .55f), .003f); m.Flat(Looks.Smoked, new(Door + .012f, F, z1), new(0, 0, z2 - z1), new(0, .40f, 0), Vector3.UnitX, new(.35f));
        // Two leaves of old paper, mended with whatever was there.
        for (int i = 0; i < 2; i++)
        {
            float x = Door + (i == 0 ? .005f : .040f), z = z1 + i * (Leaf - .02f), high = 1.76f; foreach (float q in (float[])[.018f, Leaf - .018f]) m.Timber(Looks.Hinoki, new(x, Raised, z + q), new(x, Raised + high, z + q), .036f, .030f, Vector3.UnitZ, new(.70f, .60f, .50f), .0008f); foreach (float y in (float[])[.02f, .47f, high - .02f]) m.Timber(Looks.Hinoki, new(x, Raised + y, z + .03f), new(x, Raised + y, z + Leaf - .03f), .040f, .028f, Vector3.UnitY, new(.70f, .60f, .50f), .0008f);
            m.Flat(Panes, new(x - .006f, Raised + .47f, z + .02f), new(0, 0, Leaf - .04f), new(0, high - .49f, 0), Vector3.UnitX, null, 8, 10, 0, p => { float w = .5f + .5f * Maker.Wave(p.Z * 3.1f + i * 7, p.Y * 2.7f, 1921), low = Clamp((p.Y - Raised - .45f) / .5f); return new(Vector3.Lerp(new(.50f, .40f, .28f), new(1.0f, .92f, .78f), .25f + .45f * low + .3f * w), 1); });
            m.Flat(Board, new(x - .004f, Raised + .03f, z + .03f), new(0, 0, Leaf - .06f), new(0, .43f, 0), Vector3.UnitX, new(.9f, .78f, .66f)); for (int k = 1; k < 4; k++) m.Timber(Looks.Hinoki, new(x + .002f, Raised + .48f, z + k * Leaf / 4), new(x + .002f, Raised + high - .03f, z + k * Leaf / 4), .014f, .016f, Vector3.UnitZ, new(.66f, .56f, .47f), .0002f); for (int k = 1; k < 6; k++) m.Timber(Looks.Hinoki, new(x + .002f, Raised + .47f + k * .212f, z + .03f), new(x + .002f, Raised + .47f + k * .212f, z + Leaf - .03f), .014f, .016f, Vector3.UnitY, new(.66f, .56f, .47f), .0002f);
            for (int k = 0; k < 7; k++) { int d = i * 20 + k; float s = .07f + .07f * Dice(d + 1650); m.Flat(Looks.Sheet, new(x + .0125f, Raised + .56f + .92f * Dice(d + 1660), z + .08f + .62f * Dice(d + 1670)), new(0, s * .2f * (Dice(d + 1680) - .5f), s), new(0, s * 1.1f, s * .2f * (Dice(d + 1690) - .5f)), Vector3.UnitX, new Vector3(1.0f, .93f, .80f) * (.62f + .38f * Dice(d + 1695))); }
        }
        // The step, a pair of sandals that have never been worn, and today's rice.
        m.Slab(Looks.Field, new(Door + .42f, F + .06f, -.55f), new(.62f, .30f, 1.25f), 0, new(.60f, .57f, .54f)); foreach (int s in (int[])[-1, 1]) Put(fine, new(Door + .42f, F + .215f, -.28f + s * .055f), .05f * s, q => Sandal(q, .25f));
        Put(fine, new(Door + .40f, F + .21f, -.86f), PI / 2, q => { Tray(q, true); Put(q, new(-.06f, .115f, .02f), 0, w => Bowl(w, Looks.Bowl, .056f, .052f)); Put(q, new(.055f, .115f, .03f), 0, w => { Bowl(w, Looks.Clay, .050f, .045f); w.Turned(Looks.Water, new(0, .0435f, 0), [new(0, 0), new(.0480f, 0), new(.0480f, .001f), new(0, .001f)], null, 20); }); Put(q, new(-.06f, .135f, .02f), .4f, w => w.Stone(Looks.Sheet, default, new(.085f, .075f, .075f), 0, .3f, new(1.05f, 1.0f, .92f), 16)); });
    }

    // ---------------------------------------------------------------- the hearth that is out

    private static void Cold(Maker m, Maker fine)
    {
        // A long trough between two walls of clay, as one builds it for long blades. Behind the higher one stands the box that gave it air.
        float x = Trough.X, z = Trough.Z; foreach (int s in (int[])[-1, 1]) m.Box(Hearth, new(1.72f, s < 0 ? .86f : .44f, .19f), new Vector3(x, F + (s < 0 ? .43f : .22f), z + s * .30f), new(.92f, .84f, .78f), .06f); m.Box(Hearth, new(.20f, .60f, .78f), new Vector3(x + .86f, F + .30f, z), new(.8f, .74f, .68f), .06f);
        m.Sheet(Dust, (u, v) => { float px = x + (u - .5f) * 1.66f, pz = z + (v - .5f) * .46f; return new(px, F + .27f + .05f * Exp(-Pow((px - x - .2f) / .4f, 2)) + .014f * Maker.Wave(px * 7, pz * 7, 1915) - .20f * Pow(Clamp((x - .55f - px) / .3f), 2), pz); }, 40, 14, Vector3.UnitY, (u, v) => new(u * 1.7f, v * .5f), (u, v) => new(Vector3.One * (.72f + .30f * Maker.Wave(u * 9, v * 5, 1916)), 1));
        // One bird has walked through the ash. It was years ago.
        for (int i = 0; i < 9; i++) { var p = new Vector3(x - .45f + i * .125f, F + .318f, z + .05f * Sin(i * 1.3f)); for (int k = -1; k <= 1; k++) fine.Tube(Looks.Dark, [p, p + new Vector3(.026f, .001f, k * .013f)], _ => .0016f, null, 4); }
        m.Box(Looks.Sootboard, new(1.30f, .50f, .36f), new Vector3(x + .05f, F + .27f, North + .42f), new(.66f, .60f, .54f), .010f); m.Box(Looks.Sootboard, new(1.35f, .030f, .40f), new Vector3(x + .05f, F + .535f, North + .42f), new(.95f, .86f, .76f), .006f); foreach (float q in (float[])[-.5f, .58f]) m.Box(Looks.Smoked, new(.05f, .53f, .405f), new Vector3(x + q, F + .275f, North + .42f), new(.7f), .005f); m.Tube(Looks.Hinoki, [new(x - .6f, F + .30f, North + .42f), new(x - .98f, F + .30f, North + .43f)], _ => .018f, new(.95f, .78f, .62f), 9); m.Tube(Looks.Hinoki, [new(x - .98f, F + .30f, North + .29f), new(x - .98f, F + .30f, North + .57f)], _ => .022f, new(1.0f, .84f, .68f), 9, null, 0, true);
        // Paper over its handle. It says stop.
        m.Sheet(Looks.Sheet, (u, v) => new(x - .605f - .001f * v, F + .52f - v * .34f, North + .36f + u * .11f), 2, 5, -Vector3.UnitX, (u, v) => new(u * .1f, v * .34f), (_, v) => new(.95f, .88f, .74f, 1)); Brushed.Write(m, "止", new(x - .609f, F + .44f, North + .375f), new(0, 0, .085f), new(0, -.105f, 0), .13f);
        // The anvil on its block. Everything here has ten years of dust on it. This has none.
        m.Turned(Looks.Cedar, Anvil, [new(0, 0), new(.31f, 0), new(.32f, .04f), new(.29f, .20f), new(.295f, .27f), new(0, .27f)], new(.55f, .47f, .39f), 24, null, .03f); foreach (float y in (float[])[.07f, .21f]) m.Tube(Rust, [.. Enumerable.Range(0, 25).Select(i => Anvil + new Vector3(Cos(i * Tau / 24) * .303f, y, Sin(i * Tau / 24) * .303f))], _ => .009f, null, 6);
        Put(m, Anvil, .28f, q => { q.Box(Looks.Iron, new(.20f, .24f, .40f), new Vector3(0, .34f, 0), new(.9f, .84f, .8f), .014f); q.Box(Bare, new(.188f, .010f, .388f), new Vector3(0, Block - .008f, 0), new(2.2f), .004f); });
        // The hammer that he puts down last lies on the floor with its handle toward the seat.
        Put(m, Anvil + new Vector3(.34f, .045f, .52f), .5f, q => { q.Box(Looks.Iron, new(.085f, .085f, .20f), default(Vector3), new(1.05f), .010f); q.Log(Looks.Hinoki, new(.03f, 0, .02f), new(.72f, -.015f, .03f), .016f, .014f, default, new(.60f, .52f, .45f), .02f, 8); }); Put(m, Seated + new Vector3(0, .004f, 0), .2f, q => Seat(q));
        // Three long hammers for the men who struck for him. One was the friend's.
        for (int i = 0; i < 3; i++) { var foot = new Vector3(East - .26f, F + .08f, -1.0f + i * .30f); var up = new Vector3(East - .08f, F + 1.10f, -1.04f + i * .31f); m.Log(Looks.Hinoki, foot, up, .018f, .015f, default, new(.50f, .46f, .42f), .02f, 8); m.Box(Looks.Iron, new(.10f, .11f, .24f), foot, new(.9f), .012f); if (i == 1) m.Lash(Looks.Thread, Vector3.Lerp(foot, up, .72f), up - foot, .016f, .0035f, 5); }
        // Water for the last bath of a blade. Nobody has drunk from it, and the leaves of ten autumns lie on its ground.
        Put(m, new(.62f, F, -2.10f), .04f, q => { q.Box(Looks.Damp, new(1.45f, .05f, .40f), new Vector3(0, .03f, 0), new(.6f)); foreach (int s in (int[])[-1, 1]) { q.Box(Looks.Damp, new(1.45f, .40f, .045f), new Vector3(0, .21f, s * .18f), new(.72f, .68f, .60f), .008f); q.Box(Looks.Damp, new(.045f, .40f, .40f), new Vector3(s * .70f, .21f, 0), new(.72f, .68f, .60f), .008f); } q.Flat(Quench, new(-.69f, .33f, -.165f), new(1.38f, 0, 0), new(0, 0, .33f), Vector3.UnitY); for (int i = 0; i < 17; i++) Ruin.Leaf(q, new(-.62f + 1.24f * Dice(i + 3300), .333f, .30f * (Dice(i + 3320) - .5f)), Dice(i + 3340) * Tau, .04f, i + 3360); });
        // Tongs on their rail, brown from ten summers, and one empty nail.
        m.Tube(Rust, [new(1.55f, 1.86f, North + .09f), new(3.55f, 1.84f, North + .09f)], _ => .011f, null, 7); for (int i = 0; i < 9; i++) { if (i == 5) continue; float px = 1.72f + i * .205f, l = .56f + .26f * Dice(i + 1700); foreach (int s in (int[])[-1, 1]) { Vector3 P(float t, float o) => new(px + s * o, 1.87f - l * t, North + .115f + .006f * s); m.Tube(Rust, [P(0, .030f), P(.35f, .024f), P(.66f, .010f), P(.72f, 0), P(.80f, -.018f), P(.90f, -.034f), P(1, -.006f)], t => .0082f - .002f * t, new(.8f), 6, null, 0, true); } }
        // The shelf of the god of the fire: a rope, a small house, two dry twigs.
        var god = new Vector3(2.55f, 2.36f, North + .17f); m.Timber(Looks.Smoked, god - new Vector3(.48f, 0, 0), god + new Vector3(.48f, 0, 0), .26f, .028f, Vector3.UnitZ, new(.9f, .8f, .7f)); m.Box(Looks.Rubbed, new(.20f, .19f, .13f), god + new Vector3(0, .115f, -.02f), new(.75f, .66f, .56f), .004f); foreach (int s in (int[])[-1, 1]) { m.Timber(Looks.Rubbed, god + new Vector3(0, .30f, -.02f), god + new Vector3(s * .165f, .195f, -.02f), .20f, .014f, Vector3.UnitZ, new(.7f, .6f, .5f)); Put(fine, god + new Vector3(s * .30f, .014f, 0), 0, q => { q.Turned(Looks.Clay, default, [new(.022f, 0), new(.030f, .03f), new(.014f, .07f), new(.018f, .085f)], null, 14); for (int k = 0; k < 5; k++) { float a = k * 1.3f; q.Tube(Looks.Smoked, [new(0, .07f, 0), new(Cos(a) * .05f, .20f + .03f * k, Sin(a) * .04f)], _ => .0016f, null, 4); } }); }
        m.Cord(Old, .014f, god + new Vector3(-.46f, -.03f, .14f), god + new Vector3(0, -.10f, .16f), god + new Vector3(.46f, -.03f, .14f)); foreach (int s in (int[])[-1, 1]) Put(m, god + new Vector3(s * .2f, -.09f, .17f), 0, q => Strip(q, .15f));
        // Leaves that ten autumns have blown in. Where he sat, and round the anvil, there is none.
        for (int i = 0; i < 110; i++) { float px = Door + .1f + 5.3f * Dice(i + 3400), pz = South - 5.0f * Pow(Dice(i + 3700), 1.5f); if (Vector2.Distance(new(px, pz), new(Anvil.X, Anvil.Z)) < .92f || px is > 1.6f and < 3.6f && pz < -.85f) continue; Ruin.Leaf(fine, new(px, F + .018f + .02f * Dice(i + 4000), pz), Dice(i + 4300) * Tau, .045f + .02f * Dice(i + 4600), i + 4900); }
        for (int i = 0; i < 44; i++) { float t = Dice(i + 1720) * Tau, r = .34f + .8f * Pow(Dice(i + 1850), 1.6f); m.Stone(i % 5 == 0 ? Looks.Coal : Rust, Anvil + new Vector3(Cos(t) * r, .012f, Sin(t) * r), new Vector3(.046f, .012f, .034f) * (.5f + 1.1f * Dice(i + 1980)), t, .9f, new(.5f), 5); }
    }

    // ---------------------------------------------------------------- the one that would not stop

    private static readonly float[] Turns = [.62f, .76f, .90f, 1.04f, 1.18f, 1.32f, 1.46f];
    private static void Post(Maker m, Maker fine)
    {
        m.Log(Looks.Pillar, Kept + new Vector3(.01f, -.05f, 0), Kept with { Y = 3.0f }, .118f, .105f, new(.02f, 0, .02f), new(.62f, .52f, .44f), .05f, 16);
        // Where it has bitten into the wood.
        for (int i = 0; i < 13; i++) { float y = F + .5f + 1.25f * Dice(i + 2050), a = 1.9f * (Dice(i + 2070) - .5f), l = .035f + .05f * Dice(i + 2090), r = .110f; var o = new Vector3(Cos(a), 0, Sin(a)); var side = new Vector3(-Sin(a), 0, Cos(a)); var p = Kept + new Vector3(.015f, y - F, 0) + o * r; var way = Vector3.Normalize(side + new Vector3(0, .9f * (Dice(i + 2110) - .5f), 0)); m.Timber(Looks.Dark, p - way * l, p + way * l, .007f, .012f, Vector3.UnitY, null, .0001f); m.Timber(Looks.Comb, p - way * l * .9f + new Vector3(0, .006f, 0), p + way * l * .9f + new Vector3(0, .006f, 0), .007f, .012f, Vector3.UnitY, new(1.1f, .9f, .7f), .0001f); }
    }
    /// <summary>A long blade without a guard, with a rag around its tang. It hangs against the post with the point down, X runs across and Y up.</summary>
    private static void Edge(Maker m)
    {
        const float high = .86f; foreach (int s in (int[])[-1, 1]) m.Sheet(Bare, (u, v) => { float y = high - v * high, bend = .030f * 4 * v * (1 - v), w = .036f * (v > .95f ? Sqrt(Max(0, (1 - v) / .05f)) : 1); return new((u - .5f) * w + bend, y, s * .0042f * (1 - u)); }, 4, 26, new(0, 0, s), (u, v) => new(v * high, u * .036f), (u, _) => new(Vector3.One * (u > .7f ? 1.35f : .62f), 1));
        m.Tube(Looks.Hemp, [new(0, high - .01f, 0), new(-.004f, high + .12f, 0), new(-.010f, high + .24f, 0)], t => .0165f - .002f * t, new(.45f, .38f, .32f), 9, (t, turn) => 1 + .10f * Sin(t * 60 + turn), 0, true); m.Tube(Looks.Thread, [new(-.002f, high + .03f, .017f), new(.018f, high - .04f, .03f), new(.012f, high - .16f, .03f)], _ => .003f, null, 5, null, 0, true);
    }
    private static Matrix4x4 Bound => Matrix4x4.CreateRotationY(PI / 2) * Matrix4x4.CreateTranslation(Kept + new Vector3(.135f, .54f, 0));
    /// <summary>Seven ropes. Three are cut through, and from the inside.</summary>
    private static void Ropes(Maker m, bool free)
    {
        for (int i = 0; i < Turns.Length; i++)
        {
            var at = Kept with { Y = F + Turns[i] - .10f } + new Vector3(.01f, 0, 0); bool cut = i is 1 or 3 or 6 || free; if (!cut) { m.Tube(i == 5 ? New : Old, [.. Enumerable.Range(0, 73).Select(k => { float a = k * Tau / 24, r = .122f + .025f * Exp(-Pow(Sin(a / 2) * 3.2f, 2)); return at + new Vector3(Cos(a) * r, .017f * (k / 24f - 1.5f) * 1.4f, Sin(a) * r); })], _ => .0105f, null, 7, null, 0, true, .06f); if (i % 2 == 0) Put(m, at + new Vector3(.158f, -.025f, i % 4 == 0 ? .055f : -.055f), PI / 2 + (i % 4 == 0 ? .35f : -.35f), q => Strip(q, .075f)); continue; }
            foreach (int s in (int[])[-1, 1]) m.Cord(Old, .010f, at + new Vector3(-.10f, .01f, s * .075f), at + new Vector3(.055f, 0, s * .122f), at + new Vector3(.125f, -.05f, s * (.10f + .02f * Dice(i))), at + new Vector3(.135f, -.17f - .10f * Dice(i * 2 + s + 3), s * (.12f + .03f * Dice(i + 9))));
        }
        foreach (int i in (int[])[0, 1, 2]) { var p = Kept + new Vector3(.30f + .13f * i, .016f, .22f - .17f * i); m.Cord(Old, .010f, p, p + new Vector3(.07f, .005f, .06f), p + new Vector3(.16f, 0, .02f + .04f * i)); }
    }

    // ---------------------------------------------------------------- what stands outside

    /// <summary>A small stone for the friend. He comes here at night, if he comes out at all.</summary>
    private static readonly Vector2 Friend = new(6.65f, 1.85f);
    private static void Yard(Maker m, Maker fine)
    {
        foreach (var (x, z, s) in ((float, float, float)[])[(.65f, 3.25f, 1.15f), (.80f, 4.15f, .85f), (.45f, 4.95f, .9f), (.85f, 5.75f, .8f), (.50f, 6.5f, .85f)]) m.Slab(Mossed, G(x, z, x == .65f && z < 3.5f ? .06f : .015f), new Vector3(.78f, z < 3.5f ? .28f : .14f, .52f) * s, .3f * Sin(z * 5), new(.8f), 5, null, m.Coarse ? 7 : 12);
        // The bench where he made edges: two stones hollow from use, and a tub that holds rain.
        Put(m, G(2.75f, 3.0f), 0, q => { foreach (int s in (int[])[-1, 1]) foreach (int d in (int[])[-1, 1]) q.Log(Looks.Cedar, new(s * 1.02f, -.1f, d * .17f), new(s * .98f, .40f, d * .14f), .05f, .045f, default, null, .06f, 9); foreach (int d in (int[])[-1, 1]) q.Timber(Looks.Cedar, new(-1.18f, .43f, d * .115f), new(1.16f, .42f, d * .115f), .215f, .055f, Vector3.UnitZ, new(.86f, .84f, .80f), .006f); foreach (float x in (float[])[-.45f, .12f]) { q.Slab(Looks.Mill, new(x, .50f, 0), new(.40f, .10f, .15f), .06f * x, new(.9f, .84f, .72f), 6, p => .32f * (1 - p.X * p.X)); q.Box(Looks.Damp, new(.05f, .06f, .24f), new Vector3(x - .23f, .47f, 0), new(.7f), .005f); q.Box(Looks.Damp, new(.05f, .06f, .24f), new Vector3(x + .23f, .47f, 0), new(.7f), .005f); } });
        Aged(m, G(2.75f, 3.0f) + new Vector3(.78f, .45f, 0), 0, w => Tub(w, .15f, .19f, false, .16f));
        Aged(m, G(4.05f, 3.35f), .3f, q => Tub(q, .34f, .58f, false, .55f));
        // Charcoal for a winter that did not come. A maple has made its home in it.
        (float X, float Z, float Up, float Turn)[] bales = [(-2.2f, 3.42f, .22f, .06f), (-3.0f, 3.46f, .20f, -.05f), (-3.75f, 3.40f, .21f, .10f), (-2.62f, 3.36f, .56f, .02f), (-3.42f, 3.38f, .50f, .12f), (-1.72f, 4.05f, .19f, 1.1f)]; foreach (var (x, z, up, turn) in bales) Put(m, G(x, z, up), turn, q => q.Join(Sacked(q), Matrix4x4.CreateScale(1.0f, .92f, 1.0f)));
        for (int i = 0; i < 22; i++) { float a = Dice(i + 2130) * Tau, r = .15f + .75f * Dice(i + 2180); m.Stone(Looks.Coal, G(-1.65f + Cos(a) * r, 4.2f + Sin(a) * r * .6f, .02f), new Vector3(.15f, .09f, .11f) * (.5f + 1.0f * Dice(i + 2230)), a, .9f, new(1.1f), 7); }
        Sapling(fine, G(-3.02f, 3.62f, .35f), 1.75f, 3); Sapling(fine, G(-4.9f, 2.0f), 1.1f, 5); Sapling(fine, G(5.4f, -1.4f), 2.1f, 8); Sapling(fine, G(5.9f, 3.3f), .7f, 11);
        // Slag and what went wrong: bars, a pot, a plough that nobody has fetched.
        for (int i = 0; i < 26; i++) { float a = i * 2.399f, r = .95f * Sqrt((i + .5f) / 26), s = .20f + .20f * Dice(i + 2280); m.Stone(Slag, G(5.55f + Cos(a) * r, -.35f + Sin(a) * r * .8f, .36f * (1 - r * r) + .02f), new Vector3(s * 1.4f, s, s * 1.15f), a, 1, new(1.1f + .8f * Dice(i + 2340)), 7); } for (int i = 0; i < 7; i++) { float a = 2.0f * Dice(i + 2400) - .6f; var p = G(5.4f + .5f * Dice(i + 2410), .05f + .5f * Dice(i + 2420), .20f + .10f * Dice(i + 2430)); m.Timber(Rust, p - new Vector3(Cos(a), .12f, Sin(a)) * .32f, p + new Vector3(Cos(a), .2f, Sin(a)) * .36f, .035f, .012f, Vector3.UnitY, null, .001f); }
        // His sign by the road. He has turned it round, and written nothing on its back.
        var sign = G(1.95f, 6.55f); m.Log(Looks.Cedar, sign - new Vector3(0, .3f, 0), sign + new Vector3(.03f, 2.15f, 0), .062f, .052f, default, new(.8f), .06f, 10); m.Log(Looks.Cedar, sign + new Vector3(-.30f, 2.02f, 0), sign + new Vector3(.86f, 2.06f, 0), .042f, .036f, default, new(.8f), .05f, 9); foreach (float x in (float[])[.18f, .66f]) m.Cord(Old, .006f, sign + new Vector3(x, 2.03f, 0), sign + new Vector3(x + .01f, 1.86f, .005f)); m.Box(Board, new(.54f, .74f, .030f), Matrix4x4.CreateRotationZ(.045f) * Matrix4x4.CreateTranslation(sign + new Vector3(.43f, 1.48f, 0)), new(1.15f, 1.1f, 1.0f), .006f); Brushed.Write(m, "鍛冶", sign + new Vector3(.565f, 1.79f, -.0165f), new(-.27f, 0, 0), new(0, -.27f, 0), .13f);
        // The friend.
        var f = G(Friend.X, Friend.Y); m.Slab(Mossed, f + new Vector3(0, .03f, 0), new(.72f, .22f, .58f), .1f, new(.8f)); m.Slab(Looks.Field, f + new Vector3(.01f, .40f, -.04f), new(.30f, .64f, .22f), .12f, new(.72f, .70f, .68f), 3.4f); Put(fine, f + new Vector3(-.10f, .135f, .17f), 0, q => Cup(q)); Put(fine, f + new Vector3(.12f, .135f, .16f), .5f, q => q.Tube(Looks.Smoked, [new(0, .006f, 0), new(.10f, .012f, .02f), new(.17f, .01f, .01f)], _ => .003f, null, 5));
        for (int i = 0; i < 128; i++)
        {
            // Grass takes the walls first, and leaves the way to the door open.
            float t = Dice(i + 2440); int side = i % 4; float tall = .8f + .9f * Dice(i + 2660); float x = side switch { 0 or 1 => float.Lerp(West - .5f, East + .6f, t), 2 => East + .35f + .5f * Dice(i + 2520), _ => West - .35f - .5f * Dice(i + 2520) }, z = side switch { 0 => South + .28f + .5f * Dice(i + 2600), 1 => North - .35f - .4f * Dice(i + 2600), _ => float.Lerp(North, South, t) }; if (side == 0 && Abs(x - .65f) < .85f) continue;
            var p = G(x, z, -.02f); for (int k = 0; k < 3; k++) { float q = Dice(i * 10 + k + 5200) * Tau, l = (.18f + .36f * Dice(i * 10 + k + 6000)) * tall; var o = new Vector3(Cos(q), 0, Sin(q)); fine.Stalk(k % 3 == 0 ? Looks.Straw : Looks.Green, p + o * .03f, p + o * l * .42f + new Vector3(0, l, 0), .022f, k % 3 == 0 ? new(.85f, .7f, .45f) : new(.55f, .75f, .42f), o * -.05f); }
        }
        for (int i = 0; i < 170; i++) { float a = Dice(i + 7000) * Tau, r = 1 + .55f * Dice(i + 7400); float x = Cos(a) * 4.6f * r, z = Sin(a) * 3.1f * r + .3f; Ruin.Leaf(fine, G(x, z, .02f + .02f * Dice(i + 7800)), Dice(i + 8200) * Tau, .070f + .025f * Dice(i + 8600), i + 9000); }
    }
    /// <summary>Things from the farmhouse, after ten years in the rain.</summary>
    private static void Aged(Maker m, Vector3 at, float turn, Action<Maker> make) { var one = new Maker { Coarse = m.Coarse }; make(one); one.Tone(p => Vector3.Lerp(new(.12f, .16f, .17f), new(.26f, .33f, .38f), Clamp(p.Y * 3 + .4f * Maker.Wave(p.X * 9, p.Z * 9, 1920)))); m.Join(one, Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at)); }
    private static Maker Sacked(Maker like) { var m = new Maker { Coarse = like.Coarse }; Bale(m); m.Tone(p => Vector3.Lerp(new(.40f, .43f, .33f), new(.20f, .19f, .17f), Clamp(.55f - p.Y * 2.2f + .5f * Maker.Wave(p.X * 5, p.Z * 7, 1919)))); return m; }
    private static void Sapling(Maker m, Vector3 foot, float high, int seed)
    {
        Vector3 Stem(float t) => foot + new Vector3(.12f * high * Sin(t * 2.2f + seed), high * t, .08f * high * Sin(t * 2.7f + seed * 2)); m.Tube(Looks.Smoked, [Stem(0), Stem(.25f), Stem(.5f), Stem(.75f), Stem(1)], t => .005f + .010f * high * (1 - t), new(1.5f, 1.2f, 1.0f), 7);
        int twigs = 5 + (int)(high * 9); for (int k = 0; k < twigs; k++) { float t = .25f + .75f * (k + .5f) / twigs, a = k * 2.4f + seed, l = .10f + .32f * high * (1.15f - t); var p = Stem(t); var tip = p + new Vector3(Cos(a), .25f, Sin(a)) * l; m.Tube(Looks.Smoked, [p, tip], q => .0026f * (1.3f - q), new(1.5f, 1.1f, .9f), 4); for (int n = 0; n < 8; n++) Ruin.Leaf(m, Vector3.Lerp(p, tip, .22f + .11f * n) + new Vector3(0, .012f + .03f * (Dice(n + k) - .5f), 0), a + (n % 2 * 2 - 1) * .9f, .070f + .035f * Dice(seed * 60 + k * 8 + n), seed * 60 + k * 8 + n); }
    }

    // ---------------------------------------------------------------- the blades

    /// <summary>Unfinished and without an edge: a tang with a hole and a back that is already bent. It hangs from its hole, X is across and Y up.</summary>
    private static readonly Lazy<Mesh[]> Raw = new(() => Unmade(true)), Sunk = new(() => Unmade(false));
    private static Mesh[] Unmade(bool hangs)
    {
        var m = new Maker(); const float l = .80f, tang = .15f; if (hangs) m.Cord(Looks.Hemp, .0032f, new(0, .11f, 0), new(.002f, .05f, .003f), new(0, .008f, 0));
// A back, a ridge along each side, and below it the bevel that was to become an edge. It catches the light when the blade turns.
        foreach (int s in (int[])[-1, 1]) foreach (bool bevel in (bool[])[false, true]) m.Sheet(bevel ? Bevel : Raws, (u, v) =>
        {
            float y = -v * l, bend = .022f * 4 * v * (1 - v), w = v * l < tang ? .030f : .050f, ridge = .36f, cross = bevel ? float.Lerp(ridge, 1, u) : ridge * u, tip = Clamp((v - .90f) / .10f); cross = float.Lerp(cross, cross * .06f, tip * tip);
            return new((cross - .5f) * w + bend, y, s * (bevel ? float.Lerp(.0052f, .0009f, u) : float.Lerp(.0036f, .0052f, u)) * (1 - .8f * tip));
        }, 1, 18, new(0, 0, s), (u, v) => new(v * l, u * .04f), (u, v) => new((v * l < tang ? new Vector3(.34f, .27f, .22f) : bevel ? new Vector3(1.7f, 1.65f, 1.6f) : new(.95f, .80f, .68f)) * (.8f + .4f * Maker.Wave(v * 7, u, 1922)), 1)); return m.Done();
    }
    private static readonly (float X, float Long, float Turn)[] Hung = [.. Enumerable.Range(0, 26).Where(i => i is < 7 or > 13).Select(i => (Door + .10f + i * .217f, .84f + .34f * Dice(i + 2700), .5f * (Dice(i + 2740) - .5f)))];
    /// <summary>In the earth they stand in three rows about his friend, each one as it went in.</summary>
    private static readonly Lazy<Instance[]> Sown = new(() => [.. Hung.Select((h, i) => { int row = i / 7; float a = -.95f + (i % 7) * .33f + .12f * (Dice(i + 2780) - .5f), r = .95f + .62f * row; var at = G(Friend.X + Sin(a) * r, Friend.Y + Cos(a) * r, .55f + .12f * (Dice(i + 2800) - .5f)); return new Instance(Matrix4x4.CreateScale(1, h.Long, 1) * Matrix4x4.CreateRotationY(h.Turn * 3 + a) * Matrix4x4.CreateRotationX(.16f * (Dice(i + 2820) - .5f)) * Matrix4x4.CreateRotationZ(.16f * (Dice(i + 2840) - .5f)) * Matrix4x4.CreateTranslation(at) * Home.Place, Vector4.One); })]);

    private static readonly House House = new("cold-smithy", (m, fine, _) => { Hounds.Few.Steps(m, fine); Walls(m, fine); Cold(m, fine); Post(m, fine); Yard(m, fine); m.Bamboo(Looks.Cane, new(Door - .5f, Pole + .13f, Out), new(East + .55f, Pole + .11f, Out), .026f, null, 9); foreach (float x in (float[])[Door, 1.4f, East]) { m.Cord(Old, .008f, new(x, Pole + .10f, Out), new(x + .02f, 2.95f, Out - .06f)); m.Lash(Old, new(x, Pole + .12f, Out), Vector3.UnitX, .028f, .007f, 3, false); } }, 8) { Plain = 46 },
        Blade = new("cold-edge", (m, _, _) => Edge(m), 1), Tied = new("cold-ropes", (m, _, _) => Ropes(m, false), 2), Loose = new("cold-loose", (m, _, _) => Ropes(m, true), 2),
        Tools = new("cold-tools", (m, _, _) => { for (int i = 0; i < 11; i++) { float x = Door + .22f + (i < 4 ? i * .40f : 1.55f + i * .335f); Put(m, new(x, Pole - .06f, Out), PI / 2 + .3f * (Dice(i + 2860) - .5f), Sickle, .1f); } }, 4);

    // ---------------------------------------------------------------- the place

    public static bool Tended(Vector3 p)
    {
        var o = p - Home.At; var (s, c) = MathF.SinCos(Home.Turn); float x = o.X * c - o.Z * s, z = o.X * s + o.Z * c; return x is > -6.2f and < 8.6f && z is > -4.4f and < 7.5f;
    }
    /// <summary>What was decided: "fire", "earth", or nothing yet. What follows from it comes while nobody looks.</summary>
    private static string End(ProjectGame w) => w.Fact("smithy.end"); private static bool Later(ProjectGame w) => w.Fact("smithy.later") != "";
    private static int Knocked(ProjectGame w) => int.TryParse(w.Fact("smithy.knock"), out int n) ? n : 0;
    // He works in stretches of eleven seconds, and looks into the fire for as long as it takes.
    private const int Round = 1800, Stretch = 680, Stroke = 40;
    private static int Clock(ProjectGame w) => (int)(w.Tick % Round);
    /// <summary>Whether he has come out from behind his door, and where he is then.</summary>
    private static (Vector3 Feet, Vector3 Ahead)? Muneji(ProjectGame w)
    {
        if (!Later(w) || w.Hour is < 6 or > 21 || !Folk.People.Has("muneji")) return null; Vector3 at, to; if (End(w) == "fire") (at, to) = (Home.On(Seated.X, F, Seated.Z), Home.On(Anvil.X, F, Anvil.Z)); else { var g = G(Friend.X - .92f, Friend.Y + .10f); (at, to) = (Home.On(g.X, g.Y, g.Z), Home.On(Friend.X, g.Y, Friend.Y)); }
        return (at, Exact.Unit(Exact.Flat(to - at)));
    }
    private static readonly Vector3 Shut = new(Door - .3f, Raised + 1.1f, -.2f);
    /// <summary>Where his voice comes from: behind the door, or out of his mouth.</summary>
    public static Vector3? Voice(ProjectGame w, string text) => text.Contains("behind the door") && Exact.Far(w.Hunter.Feet, Home.At) < 30 ? Home.On(Shut.X, Shut.Y, Shut.Z) : text.Contains("says Muneji") && Muneji(w) is { } he ? he.Feet + new Vector3(0, .95f, 0) : null;

    public static void Step(ProjectGame w)
    {
        if (w.Tick % 20 != 0) return; float far = Exact.Far(w.Hunter.Feet, Home.At); if (End(w) != "" && !Later(w) && far > 90) w.Facts["smithy.later"] = "1"; if (far > 45 || w.Rival != null) return;
        // The wind goes through them, and here and there two of them touch.
        int beat = (int)(w.Tick / 20); if (!Later(w) && Dice(beat + 20000) < .085f) { int i = (int)(Dice(beat + 40000) * Hung.Length); w.Cue("blades-touch", Home.On(Hung[i].X, Pole - .5f, Out), .35f + .65f * Dice(beat + 60000)); }
        if (End(w) == "fire" && Later(w) && w.Hour is > 6 and < 21 && Clock(w) is < Stretch and var c && c % Stroke == 0) w.Cue("anvil", Home.On(Anvil.X, F + .5f, Anvil.Z), .55f + .3f * Dice(beat));
    }

    public static void Solids(Plan plan)
    {
        void Solid(float x, float z, float wide, float deep, float low, float high) => Home.Solid(plan, x, z, wide, deep, low, high);
        Solid((Door + East) / 2, 0, East - Door + .3f, South - North + .3f, -.6f, F); Solid((West + Door) / 2, 0, Door - West, South - North + .2f, -.6f, 3); Solid(.65f, 3.05f, 1.1f, .62f, -.4f, .12f);
        Solid(0, North, 8.5f, .2f, -.4f, 3); Solid(East, 0, .2f, 5.3f, -.4f, 3); Solid(Door + .42f, -.55f, .62f, 1.25f, F, F + .21f); Solid(Kept.X + .05f, Kept.Z, .26f, .26f, F, 3);
        Solid(Trough.X, Trough.Z, 1.9f, .80f, F, F + .60f); Solid(Trough.X, North + .42f, 1.35f, .45f, F, F + .56f); Solid(Anvil.X, Anvil.Z, .56f, .56f, F, F + .47f); Solid(.62f, -2.10f, 1.45f, .42f, F, F + .42f);
        // One does not walk through what hangs there. Behind the short row stands a trestle, behind the long one the bench.
        Solid(-.70f, Out, 1.35f, .24f, 0, 2.6f); Solid(2.85f, Out + .02f, 2.75f, .46f, -.3f, 2.6f); Solid(4.05f, 3.35f, .66f, .66f, -.3f, .6f); Solid(-2.95f, 3.42f, 2.5f, .62f, -.3f, .8f); Solid(1.95f, 6.55f, .14f, .14f, -.3f, 2.1f); Solid(Friend.X, Friend.Y, .5f, .40f, -.2f, .75f); Solid(5.55f, -.35f, 1.4f, 1.1f, -.2f, .4f);

        var door = Home.On(Door + .06f, Raised + 1.0f, -.15f); plan.Handles.Add(new("smithy.knock", door, "Knock", g =>
        {
            int n = Knocked(g); g.Cue("knock", door, .8f); bool warm = g.Fact("smithy.warm") != "", asked = g.Fact("smithy.asked") != "";
            if (End(g) == "fire") { g.Speak("“Not now,” says the man behind the door. “It is in the coals. I am watching it.”", 280); return; } if (End(g) == "earth") { g.Speak("“Listen,” says the man behind the door. There is nothing. “Yes,” he says.", 280); return; }
            if (warm && !asked) { g.Facts["smithy.asked"] = "1"; g.Speak("“Warm. Every morning,” says the man behind the door. “I sleep with the hammer in my arms, so that I know that it was not me.”", 420); return; }
            g.Facts["smithy.knock"] = Math.Min(n + 1, 3).ToString(); g.Speak(n switch { 0 => "“The fire is out,” says a man behind the door. “Ten years now. My brother in Momiji has one.”", 1 => "“I made it for a friend. It killed him,” says the man behind the door. “I held it with both hands. It would not stop.”", _ => "“Burn it or bury it. I cannot,” says the man behind the door. “I made it.”" }, 380);
        }) { Reach = 2.3f, When = g => Muneji(g) == null });
        foreach (string end in (string[])["fire", "earth"]) { var g0 = G(Friend.X - .92f, Friend.Y + .10f, .9f); plan.Handles.Add(new("smithy.muneji." + end, end == "fire" ? Home.On(Seated.X, F + .9f, Seated.Z) : Home.On(g0.X, g0.Y, g0.Z), "Talk to him", g => { bool again = g.Fact("met.muneji") != ""; g.Facts["met.muneji"] = "1"; g.Speak(end == "fire" ? again ? "“A hoe,” says Muneji. “It shall go into the ground every day, and hurt nobody.”" : "“It screamed when it got hot,” says Muneji. “After that it was iron, like any other.”" : again ? "“He was always late,” says Muneji. “So I wait here a while.”" : "“It is quiet,” says Muneji. “I had forgotten that one can hear the water from here.”", 380); }) { Reach = 2.6f, When = g => End(g) == end && Muneji(g) != null }); }
        var top = Home.On(Anvil.X, F + Block, Anvil.Z); plan.Handles.Add(new("smithy.warm", top, "Lay a hand on the anvil", g => { g.Facts["smithy.warm"] = "1"; g.Cue("rub", top, .4f); g.Tell("The anvil is warm.", 260); }) { Reach = 2.2f, When = g => g.Fact("smithy.warm") == "" && End(g) == "" });
        var tied = Home.On(Kept.X + .15f, F + 1.05f, Kept.Z); plan.Handles.Add(new("smithy.ropes", tied, "Count the ropes", g => { g.Facts["smithy.ropes"] = "1"; g.Cue("rub", tied, .5f); g.Tell("Seven ropes. Three are cut through, from the inside.", 300); }) { Reach = 2.2f, When = g => g.Fact("smithy.ropes") == "" && End(g) == "" });
        plan.Handles.Add(new("smithy.bury", tied, "Cut it loose, and bury it", g => { g.Facts["smithy.end"] = "earth"; g.Cue("cut", tied, .6f); g.Tell("It goes into the earth beside the stone by itself, as if somebody pulled. You let go in time.", 420); }) { Reach = 2.2f, When = g => g.Fact("smithy.ropes") != "" && Knocked(g) >= 2 && End(g) == "" });
        var ash = Home.On(Trough.X - .35f, F + .42f, Trough.Z + .1f); plan.Handles.Add(new("smithy.ash", ash, "Feel the ash", g => { g.Facts["smithy.ash"] = "1"; g.Cue("rub", ash, .4f); g.Tell("Cold, and soft as flour. Only a bird has been in it.", 280); }) { Reach = 2.3f, When = g => g.Fact("smithy.ash") == "" && End(g) == "" });
        plan.Handles.Add(new("smithy.fire", ash, "Lay the blade in, and light it with your lantern", g => { g.Facts["smithy.end"] = "fire"; g.Cue("kindle", ash, 1); g.Speak("“Then let it lie where I can see it,” says the man behind the door. For the first time he is close to it.", 420); }) { Reach = 2.3f, When = g => g.Fact("smithy.ash") != "" && Knocked(g) >= 2 && End(g) == "" && g.Hunter.Lamp is { Lit: true, Yours: true } });
        // Without a flame of one's own it cannot be done, and then the place itself says what is missing.
        plan.Handles.Add(new("smithy.dark", ash, "Your lantern has to burn for this", g => { g.Cue("rub", ash, .3f); g.Tell("There is charcoal enough. What is missing is a flame: light your lantern first, and keep it on you.", 300); }) { Reach = 2.3f, When = g => g.Fact("smithy.ash") != "" && Knocked(g) >= 2 && End(g) == "" && g.Hunter.Lamp is not { Lit: true, Yours: true } });
        // Whoever has seen everything and has not asked him yet is sent to his door.
        foreach (var (id, at) in ((string, Vector3)[])[("smithy.whose", ash), ("smithy.whose.ropes", tied)]) plan.Handles.Add(new(id, at, "Ask the man behind the door first", g => g.Tell("It is his. He is behind the door, knock until he says what he wants.", 280)) { Reach = 2.2f, When = g => g.Fact(id == "smithy.whose" ? "smithy.ash" : "smithy.ropes") != "" && Knocked(g) < 2 && End(g) == "" });
        var friend = Home.On(Friend.X, .55f, Friend.Y); plan.Handles.Add(new("smithy.friend", friend, "Look at the stone", g => { g.Facts["smithy.friend"] = "1"; g.Tell("No name. A cup, and a pipe that has been filled.", 280); }) { Reach = 2.3f, When = g => g.Fact("smithy.friend") == "" });
    }

    // ---------------------------------------------------------------- the picture

    private static ParticleEmitter[]? _fire, _smoke; private static ParticleEmitter? _haze;
    private static bool _coming;
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        var middle = Home.On(0, 1.5f, 0); float far = Vector3.Distance(canvas.Eye, middle); if (far > 420) return; if (Show.Stage == null && !w.Wetted && House.Beside()) return; if (!canvas.Sees(middle, 11, 420)) return;
        var place = Home.Place; House.Draw(canvas, place); string end = End(w); bool later = Later(w); if (far > 90) return;
        if (end == "") Blade.Draw(canvas, Bound * place); (end == "" ? Tied : Loose).Draw(canvas, place); if (end == "earth") Blade.Draw(canvas, Matrix4x4.CreateRotationX(.10f) * Matrix4x4.CreateTranslation(G(Friend.X - .36f, Friend.Y + .16f, -.38f)) * place);
        if (later && end == "fire") Tools.Draw(canvas, place);
        else
        {
            Instance[] all; if (later) all = Sown.Value; else
            {
                // A gust runs along the row. Each has its own weight, and turns on its cord.
                float t = canvas.Time; all = [.. Hung.Select((h, i) => { float gust = .5f + .5f * Sin(t * .47f + h.X * .55f + 1.3f * Sin(t * .19f)); gust *= gust; float own = 3.6f / Sqrt(h.Long), a = (.02f + .07f * gust) * Sin(t * own + i * 1.9f), b = (.02f + .10f * gust) * Sin(t * own * .94f + i * 2.7f) + .06f * gust; return new Instance(Matrix4x4.CreateScale(1, h.Long, 1) * Matrix4x4.CreateRotationY(h.Turn + .9f * gust * Sin(t * .8f + i)) * Matrix4x4.CreateRotationZ(a) * Matrix4x4.CreateRotationX(b) * Matrix4x4.CreateTranslation(h.X, Pole, Out) * place, new(Vector3.One * (.8f + .5f * Dice(i + 2880)), 1)); })];
            }
            var shape = later ? Sunk.Value : Raw.Value; for (int i = 0; i < shape.Length; i++) canvas.Scene.Batches.Add(new(shape[i], all) { Id = "home-cold-blades" + i, ShadowCascades = 0b0011 });
        }
        // On a cold day one could see it, if one looked for it: the air over the anvil is not still.
        if (end == "" && far < 14) { var haze = _haze ??= new(EffectLibrary.Smoke(.055f, .30f).Layers[0].Effect, 43, Home.On(Anvil.X, F + Block, Anvil.Z), 0); haze.Advance(canvas.Time); haze.Draw(canvas.Scene); }
        // His body is made beside the game once his fate is settled, so that no picture waits for it.
        if (end != "" && !_coming && !OperatingSystem.IsBrowser()) { _coming = true; Backstage.Run(() => { foreach (var piece in Folk.People.Ahead(("muneji", Folk.Likeness.Kind.Out, true))) piece(); }); }
        if (far < 70 && Muneji(w) is { } he) { float beat = (Clock(w) - 1 + canvas.Turns) / Stroke; bool works = end == "fire" && Clock(w) is > 0 and <= Stretch - Stroke; Folk.People.Draw(canvas, new("muneji", he.Feet, he.Ahead, works ? null : end == "fire" ? Home.On(Trough.X, F + .3f, Trough.Z) : Home.On(Friend.X, .3f, Friend.Y), true, Within: true, Does: works ? Folk.Work.Forges : Folk.Work.None, Beat: works ? beat : null)); }
        if (end != "fire") return; var fire = Home.On(Trough.X + .05f, F + .34f, Trough.Z); if (later) { var gable = Home.On(3.0f, 5.3f, 0); (_smoke ??= [new(EffectLibrary.Smoke(.85f, .8f).Layers[0].Effect, 41, gable, 0)])[0].Advance(canvas.Time); _smoke[0].Draw(canvas.Scene); }
        if (far > 60) return; float f = canvas.Time, flicker = 1 + .16f * (.5f * Sin(f * 8.3f) + .3f * Sin(f * 21.7f) + .4f * Sin(f * 2.9f)), glow = Homestead.Glow(canvas); canvas.Lights.Add(LocalLight.Point(fire + new Vector3(0, .32f, .02f), new Vector3(1, .42f, .13f) * .55f * Math.Clamp(glow * 1.6f, .38f, 1) * flicker, 9, far < 14) with { Scatter = .3f, Falloff = 1.6f });
        if (far < 32) foreach (var one in _fire ??= [new(EffectLibrary.Flames(.17f), 51, fire, 0), new(EffectLibrary.Embers(.18f), 53, fire, 0)]) { one.Advance(canvas.Time); one.Draw(canvas.Scene); }
    }
}
