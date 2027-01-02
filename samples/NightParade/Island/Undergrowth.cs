using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Island;

/// <summary>What grows and lies below the cedars: ferns, bamboo grass, sprays that fell, stones with moss.</summary>
internal static class Undergrowth
{
    private static readonly Vector4 Frond = new(.02f, .245f, .515f, .985f), Dead = new(.325f, .52f, .70f, .985f), Cane = new(.514f, .748f, .53f, .985f), Other = new(.754f, .988f, .53f, .985f);

    /// <summary>A rosette of fronds that rise, arch over and end near the ground. The two halves of a frond stand at an angle.</summary>
    public static Mesh Fern(ShaderMaterial leaf, SurfaceMaps maps, int level)
    {
        var shape = new Shape(); var dice = new Dice(41); int fronds = level == 0 ? 9 : 6, bits = level == 0 ? 5 : 2;
        for (int k = 0; k < fronds; k++)
        {
            float a = k * 2.39996f + .4f * dice.Around(), l = dice.Between(.62f, .98f) * (k > 6 ? .7f : 1), lift = dice.Between(.95f, 1.35f) + (k > 6 ? .2f : 0); var outward = new Vector3(Cos(a), 0, Sin(a)); var side = new Vector3(-Sin(a), 0, Cos(a)); float wide = l * (Frond.Y - Frond.X) / (Frond.W - Frond.Z) * .62f; uint[] before = []; var at = outward * .02f + new Vector3(0, -.03f, 0);
            for (int j = 0; j <= bits; j++)
            {
                float t = (float)j / bits, lean = lift - t * (lift + .28f); var way = outward * Cos(lean) + new Vector3(0, Sin(lean), 0); if (j > 0) at += way * l / bits; var up = Vector3.Normalize(Vector3.Cross(side, way)); if (up.Y < 0) up = -up;
                float v = float.Lerp(Frond.W, Frond.Z, t), open = .35f + .65f * t, w = wide * (t < .1f ? .5f : 1), fold = .26f * w; var n = Vector3.Normalize(up + new Vector3(0, .5f, 0)); Vector4 c = new(open, open, open, 1);
                uint[] now = [shape.Point(at - side * w + up * fold, Vector3.Normalize(n + side * .3f), c, new(Frond.X, v)), shape.Point(at, n, c * new Vector4(.85f, .85f, .85f, 1), new((Frond.X + Frond.Y) / 2 + .004f, v)), shape.Point(at + side * w + up * fold, Vector3.Normalize(n - side * .3f), c, new(Frond.Y, v))];
                if (j > 0) for (int q = 0; q < 2; q++) { shape.Face(before[q], before[q + 1], now[q]); shape.Face(before[q + 1], now[q + 1], now[q]); } before = now;
            }
        }
        return shape.Done(leaf, maps);
    }

    /// <summary>Bamboo grass, knee high: canes that lean apart, each with its fans of leaves. No two canes are of one age: old ones hang and turn yellow, young ones stand in the middle. There are three plants.</summary>
    public static Mesh Sasa(ShaderMaterial leaf, SurfaceMaps maps, int level, int kind)
    {
        var shape = new Shape(); var dice = new Dice(83 + 7 * (uint)kind); int canes = (level == 0 ? 9 : 5) - (kind == 2 ? 2 : 0);
        for (int k = 0; k < canes; k++)
        {
            float a = k * 2.39996f + dice.Around() * .5f, old = dice.Next(), far = .30f * Sqrt((k + .5f) / canes) * dice.Between(.7f, 1.35f), turn = dice.Next() * Tau, l = kind switch { 0 => dice.Between(.34f, .66f), 1 => dice.Between(.50f, .86f), _ => dice.Between(.26f, .78f) }, lean = dice.Between(.16f, .42f) + .55f * old * old;
            var root = new Vector3(Cos(a) * far, -.04f, Sin(a) * far); var way = Vector3.Normalize(new(Cos(a) * lean, 1, Sin(a) * lean)); int from = shape.Points;
            Cedar.Card(shape, root, way, Vector3.Normalize(Vector3.Cross(way, new(Cos(turn), .2f, Sin(turn)))) * (dice.Between(.80f, 1.25f) * (dice.Next() < .5f ? -1 : 1)), l * 1.12f, (k + kind) % 2 == 0 ? Cane : Other, level == 0 ? 2 : 1, .05f + .26f * old * old, p => (Vector3.Normalize(new(p.X * .6f, .8f, p.Z * .6f)), Math.Clamp(.30f + p.Y * 1.1f, .3f, 1)));
            // Red stays as it is, because it tells how open a place is to the sky.
            shape.Dye(from, new(1, 1.02f - .34f * old * old, 1.1f - .55f * old));
        }
        return shape.Done(leaf, maps);
    }

    /// <summary>A tuft of grass. Every blade is a shape of its own, bends over and ends in a point.</summary>
    public static Mesh Grass(ShaderMaterial leaf, SurfaceMaps maps, int level)
    {
        // One bright spot on the sheet. The tint gives the colour.
        var shape = new Shape(); var dice = new Dice(97); var spot = new Vector2(.223f, .968f); int blades = level switch { 0 => 22, 1 => 11, _ => 5 }, bits = level switch { 0 => 3, 1 => 2, _ => 1 };
        for (int k = 0; k < blades; k++)
        {
            float a = k * 2.39996f + dice.Around() * .5f, far = .16f * Sqrt((k + .5f) / blades), l = dice.Between(.24f, .52f), lean = dice.Between(.12f, .55f), bow = dice.Between(.3f, 1.1f), wide = dice.Between(.0035f, .0065f) * level switch { 0 => 1, 1 => 1.8f, _ => 4 }, turn = a + dice.Around(), tone = dice.Between(.7f, 1.15f);
            var outward = new Vector3(Cos(turn), 0, Sin(turn)); var side = new Vector3(-Sin(turn), 0, Cos(turn)); var at = new Vector3(Cos(a) * far, -.02f, Sin(a) * far); uint p = 0, q = 0;
            for (int j = 0; j <= bits; j++)
            {
                float t = (float)j / bits, angle = lean + bow * t * t; var way = outward * Sin(angle) + new Vector3(0, Cos(angle), 0); if (j > 0) at += way * l / bits; float w = wide * (1 - .55f * t), open = (.38f + .42f * t) * tone; var n = Vector3.Normalize(Vector3.Cross(side, way) * .5f + new Vector3(0, 1, 0)); Vector4 c = new(open, open, open, 1);
                if (j == bits) { uint tip = shape.Point(at, n, c, spot); shape.Face(p, q, tip); }
                else { uint r = shape.Point(at - side * w, n, c, spot), s = shape.Point(at + side * w, n, c, spot); if (j > 0) { shape.Face(p, q, r); shape.Face(q, s, r); } (p, q) = (r, s); }
            }
        }
        return shape.Done(leaf, maps);
    }

    /// <summary>One bright spot on the sheet of the boughs. The tint and the colour of a point do the rest.</summary>
    internal static readonly Vector2 Spot = new(.223f, .968f);

    /// <summary>A straw or a blade: a strip that may bend down, as wide at its end as this share.</summary>
    internal static void Straw(Shape shape, Vector3 from, Vector3 way, float l, float wide, float drop, int bits, Vector4 color, float end = .5f, Vector3? light = null)
    {
        var side = Vector3.Normalize(Vector3.Cross(way, new(.31f, .22f, .93f))) * wide; var at = from; uint p = 0, q = 0;
        for (int j = 0; j <= bits; j++)
        {
            float t = (float)j / bits; if (j > 0) { way = Vector3.Normalize(way - new Vector3(0, drop / bits, 0)); at += way * l / bits; } float w = 1 - (1 - end) * t; var n = light ?? Vector3.Normalize(Vector3.Cross(side, way) + new Vector3(0, wide * 1.5f, 0)); var c = color * (.72f + .4f * t); c.W = 1;
            uint r = shape.Point(at - side * w, n, c, Spot), s = shape.Point(at + side * w, n, c, Spot); if (j > 0) { shape.Face(p, q, r); shape.Face(q, s, r); } (p, q) = (r, s);
        }
    }

    /// <summary>What is left of rice: a square of 1.2 m with three rows of short cut tufts.</summary>
    /// <summary>Reeds of the last and of this year: a tuft of a metre with stalks of up to three metres, long leaves that all lean the same way, and brown plumes on some.</summary>
    public static Mesh Reeds(ShaderMaterial leaf, SurfaceMaps maps, int level)
    {
        var shape = new Shape(); var dice = new Dice(431); int stalks = level switch { 0 => 13, 1 => 9, 2 => 5, _ => 3 }; float broad = level switch { 0 => 2, 1 => 2.7f, 2 => 4.2f, _ => 7 };
        for (int k = 0; k < stalks; k++)
        {
            float a = k * 2.39996f + dice.Around() * .4f, far = .52f * Sqrt((k + .5f) / stalks), tall = dice.Between(1.2f, 3.2f), turn = dice.Around(); bool old = dice.Between(0, 1) < .32f, plume = dice.Between(0, 1) < .45f;
            var foot = new Vector3(Cos(a) * far, -.5f, Sin(a) * far); var way = Vector3.Normalize(new(.05f + .07f * Cos(turn), 1, .04f + .07f * Sin(turn))); float tone = dice.Between(.75f, 1.15f); var green = old ? new Vector3(1.75f, 1.35f, .82f) * tone : new Vector3(.74f, 1.02f, .46f) * tone;
            Straw(shape, foot, way, tall + .5f, .0065f * broad, .10f, level switch { 0 => 4, 3 => 1, _ => 2 }, new(green * .8f, 1), .5f);
            int leaves = level switch { 0 => 4, 1 => 3, _ => 2 };
            for (int i = 0; i < leaves; i++)
            {
                float up = .28f + .66f * (i + dice.Between(0, .8f)) / leaves, round = turn + i * 2.6f + dice.Between(-.4f, .4f); var out_ = Vector3.Normalize(new(Cos(round) * .7f + .35f, dice.Between(.8f, 1.5f), Sin(round) * .7f + .25f));
                Straw(shape, foot + way * (tall + .5f) * up, out_, dice.Between(.38f, .72f), .0125f * broad, old ? 2.3f : 1.35f, level switch { 0 => 4, 3 => 1, _ => 2 }, new(green, 1), .12f);
            }
            if (plume && level < 2) for (int i = 0; i < (level == 0 ? 5 : 2); i++) Straw(shape, foot + way * (tall + .44f), Vector3.Normalize(new(.30f + dice.Between(-.16f, .16f), 1, dice.Between(-.16f, .22f))), dice.Between(.18f, .30f), .016f * broad, .9f, level == 0 ? 3 : 1, new(new Vector3(1.25f, .92f, .72f) * tone, 1), .25f);
        }
        return shape.Done(leaf, maps);
    }

    /// <summary>What stands in the wet fields of the white valley: a square of 1.2 m. Kind 0 is rice that was set this spring, 1 is ripe and hangs its ears, 2 is what comes up when nobody plants.</summary>
    /// <remarks>What a far step has less in blades it has in their width, and a field has the same colour from everywhere.</remarks>
    public static Mesh Paddy(ShaderMaterial leaf, SurfaceMaps maps, int kind, int level)
    {
        var shape = new Shape(); var dice = new Dice(311 + 7 * (uint)kind); int rows = kind == 2 ? 3 : 4; float gap = 1.2f / rows; int blades = (kind, level) switch { (0, 0) => 5, (_, 0) => 7, (0, _) => 3, (_, 1) => 4, _ => 3 }; float broad = (level, kind) switch { (0, _) => 2.4f, (1, 2) => 2.5f, (1, _) => 3.8f, (_, 1) => 7.2f, _ => 5.2f };
        // A blade is broad below its middle, bends there, and ends in a point. A far one does not bend.
        void Blade(Vector3 from, Vector3 way, float l, float wide, float drop, Vector4 foot, Vector4 top, bool bends)
        {
            var side = Vector3.Normalize(Vector3.Cross(way, new(.31f, .22f, .93f))) * wide; var light = Vector3.Normalize(new(way.X, 1.4f, way.Z)); uint Put(Vector3 at, Vector4 c) => shape.Point(at, light, c, Spot); var mid = from + way * l * .5f; var end = mid + Vector3.Normalize(way - new Vector3(0, drop, 0)) * l * .5f;
            // Ripe rice is heavy at its head, so there the broad end is the upper one.
            if (!bends && kind == 1) { shape.Face(Put(from, foot), Put(from + way * l + side, top), Put(from + way * l - side, top)); return; }
            uint a = Put(from - side * .7f, foot), b = Put(from + side * .7f, foot), tip = Put(end, top); if (!bends) { shape.Face(a, b, tip); return; }
            var middle = (foot + top) / 2; uint c = Put(mid - side, middle), d = Put(mid + side, middle); shape.Face(a, b, c); shape.Face(b, d, c); shape.Face(c, d, tip);
        }
        for (int row = 0; row < rows; row++) for (int k = 0; k < rows; k++)
        {
            float loose = kind == 2 ? .30f : .025f; var at = new Vector3((row - (rows - 1) * .5f) * gap + dice.Around() * loose, .0f, (k - (rows - 1) * .5f) * gap + dice.Around() * loose); float big = kind == 2 ? dice.Between(.5f, 1.5f) : 1, tone = dice.Between(.75f, 1.12f);
            for (int i = 0; i < blades; i++)
            {
                float a = i * 2.39996f + dice.Next(), lean = kind switch { 0 => .22f, 1 => .30f, _ => .55f } * dice.Between(.4f, 1.3f), l = kind switch { 0 => dice.Between(.26f, .38f), 1 => dice.Between(.66f, .86f), _ => dice.Between(.3f, .75f) * big }; var way = Vector3.Normalize(new(Cos(a) * lean, 1, Sin(a) * lean)); var from = at + new Vector3(Cos(a), 0, Sin(a)) * .018f; bool ear = kind == 1 && i % 2 == 0;
                Vector4 foot = new(tone * .72f, tone * .72f, tone * .72f, 1), top = new(tone * 1.1f, tone * 1.1f, tone * 1.1f, 1), gold = new(tone * 1.5f, tone * 1.22f, tone * .74f, 1);
                Blade(from, way, l, (kind == 0 ? .0045f : .0065f) * broad, kind switch { 0 => .30f, 1 => ear ? 1.1f : .5f, _ => .55f }, foot, ear && level > 0 ? gold : top, level < 2);
                // The ears hang over from the top of their stalks.
                if (ear && level < 2) for (int e = 0; e < (level == 0 ? 2 : 1); e++) Blade(from + way * l * .86f, Vector3.Normalize(new(Cos(a + e * .5f - .2f) * .9f, .30f - .25f * e, Sin(a + e * .5f - .2f) * .9f)), .21f, .0075f * broad, 1.5f, top, gold, level == 0);
            }
        }
        return shape.Done(leaf, maps);
    }

    public static Mesh Stubble(ShaderMaterial leaf, SurfaceMaps maps, int level)
    {
        var shape = new Shape(); var dice = new Dice(211); int straws = level switch { 0 => 4, 1 => 2, _ => 1 };
        for (int row = 0; row < 3; row++) for (int k = 0; k < 3; k++)
        {
            var at = new Vector3((row - 1) * .40f + dice.Around() * .03f, -.02f, (k - 1) * .40f + dice.Around() * .09f); float tall = dice.Between(.13f, .24f), tone = dice.Between(.7f, 1.1f);
            for (int i = 0; i < straws; i++) { float a = i * Tau / straws + dice.Next(); var way = Vector3.Normalize(new(Cos(a) * .28f, 1, Sin(a) * .28f)); Straw(shape, at + new Vector3(Cos(a), 0, Sin(a)) * (level == 0 ? .035f : 0), way, tall * dice.Between(.75f, 1.15f), level switch { 0 => .015f, 1 => .030f, _ => .060f }, 0, 1, new(tone, tone, tone, 1), .9f, Vector3.Normalize(new(way.X, 1.6f, way.Z))); }
        }
        return shape.Done(leaf, maps);
    }

    /// <summary>Sheaves of rice that hang over a bar to dry, their ears down. The bar runs along X.</summary>
    public static Mesh Sheaves(ShaderMaterial leaf, SurfaceMaps maps, int level)
    {
        var shape = new Shape(); var dice = new Dice(223); int many = level switch { 0 => 15, 1 => 9, _ => 6 }, straws = level switch { 0 => 7, 1 => 4, _ => 2 };
        for (int k = 0; k < many; k++) for (int s = -1; s <= 1; s += 2)
        {
            float x = (k + .5f) / many * 4.9f - 2.45f + dice.Around() * .04f, tone = dice.Between(.58f, 1.14f), sag = dice.Between(.70f, 1.10f);
            for (int i = 0; i < straws; i++)
            {
                float u = straws == 1 ? 0 : (float)i / (straws - 1) * 2 - 1, bright = tone * dice.Between(.78f, 1.15f); var from = new Vector3(x + u * .06f, 1.47f + dice.Around() * .02f, s * .02f); var way = Vector3.Normalize(new(u * .55f + dice.Around() * .12f, .35f, s * dice.Between(.55f, 1.0f)));
                Straw(shape, from, way, sag * dice.Between(.85f, 1.1f), level switch { 0 => .032f, 1 => .065f, _ => .17f }, level < 2 ? 6.5f : 2.6f, level switch { 0 => 4, 1 => 3, _ => 2 }, new(bright, bright, bright * .95f, 1), level == 0 ? 1.5f : 1.8f, Vector3.Normalize(new(u * .7f, .45f, s)));
            }
        }
        return shape.Done(leaf, maps);
    }

    /// <summary>The bar of a rack and its three pairs of legs.</summary>
    public static Mesh Rack(ShaderMaterial bark, int level)
    {
        var shape = new Shape(); int sides = level switch { 0 => 7, 1 => 4, _ => 3 }; var tone = new Vector4(.85f, .1f, .4f, 1); Cedar.Tube(shape, [new(-2.75f, 1.47f, 0), new(0, 1.44f, .01f), new(2.75f, 1.48f, 0)], [.036f, .034f, .030f], sides, tone, 1.7f);
        foreach (float x in (float[])[-2.2f, 0, 2.2f]) for (int s = -1; s <= 1; s += 2) Cedar.Tube(shape, [new(x + s * .03f, -.15f, s * .52f), new(x, .75f, s * .22f), new(x - s * .03f, 1.68f, -s * .09f)], [.030f, .027f, .022f], sides, tone, 1.7f);
        return shape.Done(bark);
    }

    /// <summary>Straw stacked round a pole, layer on layer, with a cap that sheds the rain.</summary>
    public static Mesh Stack(ShaderMaterial leaf, SurfaceMaps maps, int level)
    {
        var shape = new Shape(); var dice = new Dice(227); int sides = level switch { 0 => 22, 1 => 9, _ => 7 }; ReadOnlySpan<(float Y, float R)> form = [(-.1f, .78f), (.5f, .80f), (1.0f, .74f), (1.45f, .70f), (1.52f, .86f), (1.95f, .42f), (2.35f, .05f)]; var rows = form.ToArray();
        shape.Grid(sides, rows.Length - 1, true, (i, j) => { float a = i % sides * Tau / sides, r = rows[j].R * (1 + .05f * Sin(a * 3 + j)); float dark = j == 3 ? .30f : .52f; return (new Vector3(Cos(a) * r, rows[j].Y, Sin(a) * r), new Vector4(dark, dark, dark, 1), Spot); });
        int many = level switch { 0 => 170, 1 => 60, _ => 0 };
        for (int k = 0; k < many; k++)
        {
            float a = k * 2.39996f + dice.Around() * .1f, t = (k + .5f) / many; bool cap = t > .55f; float y = cap ? 1.5f + (t - .55f) / .45f * .85f : .28f + t / .55f * 1.2f, r = cap ? .84f * (1 - (y - 1.5f) / .87f) + .03f : .80f, tone = dice.Between(.62f, 1.12f); var out_ = new Vector3(Cos(a), 0, Sin(a));
            Straw(shape, out_ * r + new Vector3(0, y, 0), Vector3.Normalize(out_ * (cap ? .95f : .30f) + new Vector3(-out_.Z, 0, out_.X) * dice.Around() * .18f - new Vector3(0, 1, 0)), dice.Between(.34f, .56f), level == 0 ? .026f : .050f, .4f, level == 0 ? 2 : 1, new(tone, tone, tone, 1), .7f, Vector3.Normalize(out_ + new Vector3(0, cap ? 1 : .35f, 0)));
        }
        return shape.Done(leaf, maps);
    }

    /// <summary>Sprays that a storm has thrown down. Each lies on its tips and its broken end, and its middle stands free of the ground.</summary>
    public static Mesh Fallen(ShaderMaterial leaf, SurfaceMaps maps, int level)
    {
        var shape = new Shape(); var dice = new Dice(17); int bits = level == 0 ? 4 : 2;
        for (int k = 0; k < 2; k++)
        {
            float a = k * 2.2f + dice.Next(), size = dice.Between(.30f, .46f), lift = dice.Between(.22f, .38f), roll = .5f * dice.Around(); var way = Vector3.Normalize(new(Cos(a), lift, Sin(a)));
            Cedar.Card(shape, new(dice.Around() * .16f, .004f, dice.Around() * .16f), way, Vector3.Normalize(new(-Sin(a), roll, Cos(a))), size, Dead, bits, size * lift * .95f, _ => (Vector3.UnitY, .9f));
        }
        return shape.Done(leaf, maps);
    }

    /// <summary>A dead branch as long as an arm, with the stumps and twigs that are left of it, and small ones around it.</summary>
    public static Mesh Twigs(ShaderMaterial bark, uint seed, int level)
    {
        var shape = new Shape(); var dice = new Dice(seed); int sides = level == 0 ? 5 : 3;
        void Stick(Vector3 from, float turn, float l, float r, int deep)
        {
            int bits = level == 0 && deep == 0 ? 6 : 2; var line = new Vector3[bits + 1]; var wide = new float[bits + 1]; float rise = deep == 0 ? 0 : dice.Between(-.05f, .5f), bend = dice.Around() * .5f, wave = dice.Next() * 6;
            for (int j = 0; j <= bits; j++)
            {
                float t = (float)j / bits, a = turn + 1.6f * bend * (t - .5f) + .28f * Sin(t * 9 + wave); if (j == 0) line[0] = from; else line[j] = line[j - 1] + new Vector3(Cos(a), rise * (1 - t), Sin(a)) * l / bits; if (deep == 0) line[j].Y = r * .8f + .025f * Sin(t * PI) * l; wide[j] = r * (1 - .6f * t);
                if (level == 0 && deep == 0 && j is > 1 && j < bits && dice.Next() < .75f) Stick(line[j], a + (j % 2 == 0 ? 1 : -1) * dice.Between(.5f, 1.0f), l * dice.Between(.14f, .34f), r * .5f, 1);
            }
            float grey = dice.Between(.75f, 1.1f); Cedar.Tube(shape, line, wide, deep == 0 ? sides : 3, new(grey, .10f, .5f, 1), 1.8f);
        }
        Stick(new(-.38f, .01f, 0), dice.Around() * .2f, dice.Between(.45f, .85f), dice.Between(.009f, .016f), 0);
        for (int k = 0; k < (level == 0 ? 5 : 2); k++) { float a = dice.Next() * Tau, far = dice.Between(.1f, .55f); Stick(new(Cos(a) * far, .008f, Sin(a) * far), dice.Next() * Tau, dice.Between(.10f, .28f), dice.Between(.004f, .008f), 0); }
        return shape.Done(bark);
    }

    /// <summary>Small green that covers the ground between the ferns: young fronds, a hand high, that lie close to the moss.</summary>
    public static Mesh Sprouts(ShaderMaterial leaf, SurfaceMaps maps, int level)
    {
        var shape = new Shape(); var dice = new Dice(67); int many = level == 0 ? 4 : 2, fronds = level == 0 ? 5 : 3;
        for (int m = 0; m < many; m++)
        {
            float b = m * 2.39996f, off = .19f * Sqrt(m); var root = new Vector3(Cos(b) * off, -.01f, Sin(b) * off); float big = dice.Between(.11f, .20f);
            for (int k = 0; k < fronds; k++) { float a = k * Tau / fronds + dice.Around() * .5f; var way = Vector3.Normalize(new(Cos(a), dice.Between(.35f, .95f), Sin(a))); Cedar.Card(shape, root, way, new(-Sin(a), 0, Cos(a)), big * dice.Between(.8f, 1.15f), Frond, level == 0 ? 2 : 1, big * .45f, _ => (Vector3.UnitY, dice.Between(.7f, 1))); }
        }
        return shape.Done(leaf, maps);
    }

    /// <summary>Leaves of a maple that came down one by one. Some lie flat, some stand on their points.</summary>
    public static Mesh Shed(ShaderMaterial leaf, SurfaceMaps maps, int many, float large = 1)
    {
        var shape = new Shape(); var dice = new Dice(53); ReadOnlySpan<Vector4> cuts = [new(.004f, .052f, .944f, .9925f), new(.199f, .247f, .944f, .9925f)];
        for (int k = 0; k < many; k++)
        {
            float a = dice.Next() * Tau, far = .75f * Sqrt(dice.Next()), size = large * dice.Between(.055f, .088f); var way = Vector3.Normalize(new(Cos(a), .25f * dice.Around(), Sin(a))); var at = new Vector3(far * Cos(k * 2.4f), .012f + .018f * dice.Next(), far * Sin(k * 2.4f));
            Cedar.Card(shape, at, way, Vector3.Normalize(new(-Sin(a), .45f * dice.Around(), Cos(a))), size, cuts[k % 2], 1, 0, _ => (Vector3.UnitY, dice.Between(.75f, 1)));
        }
        return shape.Done(leaf, maps);
    }

    /// <summary>How long and how thick a fallen trunk is, and how far its middle lies aside. What one bumps into has the same numbers.</summary>
    internal static (float Long, float Thick, float Bend) Felled(ref Dice dice) => (dice.Between(3.6f, 6.2f), dice.Between(.31f, .40f), dice.Between(-.25f, .25f));

    /// <summary>A trunk that fell long ago: moss on its back, a torn end, and the plate of its roots standing up at the thick one.</summary>
    public static Mesh Log(ShaderMaterial bark, uint seed, int level)
    {
        var shape = new Shape(); var dice = new Dice(seed); var (l, r, bend) = Felled(ref dice); int sides = level == 0 ? 11 : 6, rows = level == 0 ? 10 : 4;
        shape.Grid(sides, rows + 1, true, (i, j) =>
        {
            float t = Math.Min((float)j / rows, 1), a = i % sides * Tau / sides, thick = j > rows ? .01f : r * (1 - .45f * t) * (1 + .07f * Sin(a * 3 + t * 9 + seed) + .10f * Exp(-t * 14)), x = (t - .5f) * l + (t is 0 or 1 ? .10f * Sin(a * 2 + seed) : 0);
            var at = new Vector3(x, r * .55f + thick * Sin(a), bend * (4 * t * (1 - t)) + thick * Cos(a)); at.Y -= r * .30f; return (at, new Vector4(Math.Clamp(.55f + .45f * Sin(a), .25f, 1), .30f + .75f * Max(Sin(a), 0), .3f, 1), new Vector2((float)i / sides, t * l / 1.8f));
        });
        for (int k = 0; k < 6; k++)
        {
            float a = k * Tau / 6 + .4f * dice.Around(), far = r * dice.Between(2.0f, 3.4f), w = r * dice.Between(.36f, .52f); if (Sin(a) < -.55f) continue; var way = Vector3.Normalize(new(-.45f, Sin(a), Cos(a))); var from = new Vector3(-.47f * l, r * .25f, 0);
            Cedar.Tube(shape, [from, from + way * far * .55f, from + way * far + new Vector3(.12f * dice.Around(), -.25f * far * Max(Sin(a), 0), .2f * far * dice.Around())], [w, w * .7f, w * .18f], level == 0 ? 5 : 3, new(.8f, .55f, .2f, 1), 1.8f);
        }
        for (int k = 0; k < 5; k++)
        {
            float t = dice.Between(.25f, .95f), a = dice.Between(-.3f, 3.4f), w = r * .16f, far = dice.Between(.15f, .7f); var from = new Vector3((t - .5f) * l, r * .25f, bend * (4 * t * (1 - t))); var way = Vector3.Normalize(new(.45f, Sin(a), Cos(a))); if (level == 0) Cedar.Tube(shape, [from, from + way * (r + far * .5f), from + way * (r + far) - new Vector3(0, .05f, 0)], [w * 1.5f, w, w * .5f], 5, new(.8f, .5f, .4f, 1), 1.8f);
        }
        return shape.Done(bark);
    }

    /// <summary>
    /// A block of rock as one would cut it out of clay with few blows: every face is a plane with a hard edge. The middle is where <paramref name="at"/> says, and it reaches about half of <paramref name="size"/> to each side.
    /// </summary>
    /// <param name="cuts">How many of its eight corners are broken off.</param>
    /// <param name="ground">Where the ground is on the axis up. Below it less light comes to the stone.</param>
    public static void Block(Shape shape, Vector3 at, Vector3 size, Quaternion turn, Dice dice, int cuts, float ground = 0, float moss = 1)
    {
        var planes = new List<(Vector3 Way, float Far)>(); Vector3 Off(float much) => new(much * dice.Around(), much * dice.Around(), much * dice.Around());
        foreach (var way in (ReadOnlySpan<Vector3>)[Vector3.UnitY, Vector3.UnitX, -Vector3.UnitX, Vector3.UnitZ, -Vector3.UnitZ, -Vector3.UnitY]) planes.Add((Vector3.Normalize(way + Off(.24f)), dice.Between(.74f, 1)));
        int first = (int)(dice.Next() * 8); for (int k = 0; k < cuts; k++) { int c = (first + 3 * k) & 7; planes.Add((Vector3.Normalize(new Vector3((c & 1) * 2 - 1, (c & 2) - 1 + .35f, (c & 4) / 2 - 1) + Off(.75f)), dice.Between(.82f, 1.12f))); }
        for (int k = 0; k < planes.Count; k++)
        {
            var (n, far) = planes[k]; var x = Vector3.Normalize(Vector3.Cross(n, Abs(n.Y) < .8f ? Vector3.UnitY : Vector3.UnitX)); var y = Vector3.Cross(n, x); List<Vector3> face = [n * far - x * 4 - y * 4, n * far + x * 4 - y * 4, n * far + x * 4 + y * 4, n * far - x * 4 + y * 4];
            for (int o = 0; o < planes.Count && face.Count > 2; o++)
            {
                if (o == k) continue; var (m, d) = planes[o]; var kept = new List<Vector3>();
                for (int i = 0; i < face.Count; i++) { Vector3 a = face[i], b = face[(i + 1) % face.Count]; float u = Vector3.Dot(a, m) - d, v = Vector3.Dot(b, m) - d; if (u <= 0) kept.Add(a); if (u <= 0 != v <= 0) kept.Add(Vector3.Lerp(a, b, u / (u - v))); }
                face = kept;
            }
            if (face.Count < 3) continue; for (int i = 0; i < face.Count; i++) face[i] = at + Vector3.Transform(face[i] * size * .5f, turn);
            var up = Vector3.Zero; for (int i = 1; i + 1 < face.Count; i++) up += Vector3.Cross(face[i] - face[0], face[i + 1] - face[0]); if (up.LengthSquared() < 1e-8f || up.Y < -.8f * up.Length() || face.All(p => p.Y < ground - .25f * size.Y)) continue; up = Vector3.Normalize(up);
            float own = dice.Next(); uint from = (uint)shape.Points; foreach (var p in face) shape.Point(p, up, new(Math.Clamp(.50f + .50f * (p.Y - ground) / Max(.35f * size.Y, .05f), .38f, 1), own, moss, 1), default);
            for (int i = 1; i + 1 < face.Count; i++) shape.Face(from, from + (uint)i, from + (uint)i + 1);
        }
    }

    /// <summary>A boulder: one heavy block, and what has broken off it at its foot.</summary>
    public static Mesh Stone(ShaderMaterial shading, uint seed)
    {
        var shape = new Shape(); var dice = new Dice(seed); Block(shape, new(0, .02f, 0), new(1.95f, 1.75f, 1.75f), Quaternion.CreateFromYawPitchRoll(dice.Next() * Tau, .22f * dice.Around(), .22f * dice.Around()), dice, 7, -.45f);
        float a = dice.Next() * Tau; Block(shape, new(.80f * Cos(a), -.42f, .80f * Sin(a)), new(.70f, .46f, .55f), Quaternion.CreateFromYawPitchRoll(dice.Next() * Tau, .3f * dice.Around(), .3f * dice.Around()), dice, 4, -.45f); return shape.Done(shading);
    }

    /// <summary>
    /// Rock that stands out of a slope: a large ledge, two smaller ones that lie on the same layer beside and over it, and pieces that have come down. It lies along the slope and its tops lean back to the level. Its front looks along Z, which has to point down the slope. It is some four metres wide.
    /// </summary>
    public static Mesh Crag(ShaderMaterial shading, uint seed, int level)
    {
        var shape = new Shape(); var dice = new Dice(seed); float side = dice.Next() < .5f ? -1 : 1; var layer = Quaternion.CreateFromYawPitchRoll(.25f * dice.Around(), -.42f + .1f * dice.Around(), side * dice.Between(.08f, .24f));
        void Lay(float x, float y, float z, float w, float h, float d, int cuts) => Block(shape, new(x * side, y, z), new(w, h, d), Quaternion.CreateFromYawPitchRoll(.35f * dice.Around(), 0, .06f * dice.Around()) * layer, dice, level == 0 ? cuts : 1, -.1f);
        Lay(0, .05f, 0, dice.Between(2.3f, 2.9f), 1.55f, 1.8f, 6); Lay(1.75f, -.18f, .15f, dice.Between(1.3f, 1.8f), 1.0f, 1.5f, 5); if (level > 0) return shape.Done(shading); Lay(-.55f, .72f, -.55f, dice.Between(1.3f, 1.7f), .85f, 1.2f, 5); Lay(-1.55f, -.12f, .30f, .95f, .75f, .9f, 4);
        Lay(.65f, -.06f, 1.35f, .62f, .45f, .55f, 4); Lay(-.7f, -.08f, 1.75f, .36f, .30f, .34f, 3); return shape.Done(shading);
    }

    /// <summary>Roots that hold a slope: they come out of the ground above, run down along it, go under and come up again. Their way is Z.</summary>
    public static Mesh Roots(ShaderMaterial bark, uint seed, int level)
    {
        var shape = new Shape(); var dice = new Dice(seed); int many = level == 0 ? 5 : 3, bits = level == 0 ? 7 : 4;
        for (int k = 0; k < many; k++)
        {
            float a = (k - (many - 1) * .5f) * (level == 0 ? .36f : .6f) + .15f * dice.Around(), l = dice.Between(1.3f, 2.5f) * (k == many / 2 ? 1.25f : 1), r = (k == many / 2 ? .15f : dice.Between(.055f, .10f)), wave = dice.Next() * Tau; var line = new Vector3[bits + 1]; var wide = new float[bits + 1]; var at = new Vector3(.12f * (k - many / 2), 0, -.9f);
            for (int j = 0; j <= bits; j++) { float t = (float)j / bits; line[j] = at with { Y = .06f - .22f * (1 - Easing.Smooth(t * 4)) + r * .5f * Sin(wave + t * 7) - .20f * Easing.Smooth((t - .75f) * 4) }; float turn = a * (1 - .5f * t) + .55f * Sin(wave + t * 5); at += new Vector3(Sin(turn), 0, Cos(turn)) * l / bits; wide[j] = r * (1.25f - 1.0f * t); }
            Cedar.Tube(shape, line, wide, level == 0 ? 5 : 3, new(.95f, .62f, .4f, 1), 1.8f);
        }
        return shape.Done(bark);
    }
}
