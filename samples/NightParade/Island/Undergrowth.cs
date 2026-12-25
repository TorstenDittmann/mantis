using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Island;

/// <summary>What grows and lies below the cedars: ferns, bamboo grass, sprays that fell, stones with moss.</summary>
internal static class Undergrowth
{
    private static readonly Vector4 Frond = new(.02f, .245f, .515f, .985f), Dead = new(.325f, .52f, .70f, .985f), Cane = new(.555f, .965f, .53f, .985f);

    /// <summary>A rosette of fronds that rise, arch over and end near the ground. The two halves of a frond stand at an angle.</summary>
    public static Mesh Fern(ShaderMaterial leaf, SurfaceMaps maps, int level)
    {
        var shape = new Shape(); var dice = new Dice(41); int fronds = level == 0 ? 11 : 7, bits = level == 0 ? 6 : 3;
        for (int k = 0; k < fronds; k++)
        {
            float a = k * 2.39996f + .4f * dice.Around(), l = dice.Between(.62f, .98f) * (k > 7 ? .7f : 1), lift = dice.Between(.95f, 1.35f) + (k > 7 ? .2f : 0); var outward = new Vector3(Cos(a), 0, Sin(a)); var side = new Vector3(-Sin(a), 0, Cos(a)); float wide = l * (Frond.Y - Frond.X) / (Frond.W - Frond.Z) * .5f; uint[] before = []; var at = outward * .02f + new Vector3(0, -.03f, 0);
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

    /// <summary>Bamboo grass, knee high: canes that lean apart, each with its fans of leaves.</summary>
    public static Mesh Sasa(ShaderMaterial leaf, SurfaceMaps maps, int level)
    {
        var shape = new Shape(); var dice = new Dice(83); int canes = level == 0 ? 9 : 5;
        for (int k = 0; k < canes; k++)
        {
            float a = k * 2.39996f, far = .30f * Sqrt((k + .5f) / canes), turn = dice.Next() * Tau, l = dice.Between(.52f, .86f); var root = new Vector3(Cos(a) * far, -.04f, Sin(a) * far); var way = Vector3.Normalize(new(Cos(a) * .38f, 1, Sin(a) * .38f));
            Cedar.Card(shape, root, way, Vector3.Normalize(Vector3.Cross(way, new(Cos(turn), .2f, Sin(turn)))), l, Cane, level == 0 ? 2 : 1, .08f, p => (Vector3.Normalize(new(p.X * .6f, .8f, p.Z * .6f)), Math.Clamp(.30f + p.Y * 1.1f, .3f, 1)));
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
                float t = (float)j / bits, angle = lean + bow * t * t; var way = outward * Sin(angle) + new Vector3(0, Cos(angle), 0); if (j > 0) at += way * l / bits; float w = wide * (1 - .55f * t), open = (.35f + .75f * t) * tone; var n = Vector3.Normalize(Vector3.Cross(side, way) * .5f + new Vector3(0, 1, 0)); Vector4 c = new(open, open, open, 1);
                if (j == bits) { uint tip = shape.Point(at, n, c, spot); shape.Face(p, q, tip); }
                else { uint r = shape.Point(at - side * w, n, c, spot), s = shape.Point(at + side * w, n, c, spot); if (j > 0) { shape.Face(p, q, r); shape.Face(q, s, r); } (p, q) = (r, s); }
            }
        }
        return shape.Done(leaf, maps);
    }

    /// <summary>Three sprays that a storm has thrown down.</summary>
    public static Mesh Fallen(ShaderMaterial leaf, SurfaceMaps maps)
    {
        var shape = new Shape(); var dice = new Dice(17);
        for (int k = 0; k < 3; k++) { float a = k * 2.2f + dice.Next(); var way = Vector3.Normalize(new(Cos(a), .10f, Sin(a))); Cedar.Card(shape, new(dice.Around() * .2f, .022f + .008f * k, dice.Around() * .2f), way, Vector3.Normalize(new(-Sin(a), .12f * dice.Around(), Cos(a))), dice.Between(.38f, .6f), Dead, 2, .03f, _ => (Vector3.UnitY, .9f)); }
        return shape.Done(leaf, maps);
    }

    /// <summary>Leaves of a maple that came down one by one. Some lie flat, some stand on their points.</summary>
    public static Mesh Shed(ShaderMaterial leaf, SurfaceMaps maps, int many)
    {
        var shape = new Shape(); var dice = new Dice(53); ReadOnlySpan<Vector4> cuts = [new(.004f, .052f, .944f, .9925f), new(.199f, .247f, .944f, .9925f)];
        for (int k = 0; k < many; k++)
        {
            float a = dice.Next() * Tau, far = .75f * Sqrt(dice.Next()), size = dice.Between(.055f, .088f); var way = Vector3.Normalize(new(Cos(a), .25f * dice.Around(), Sin(a))); var at = new Vector3(far * Cos(k * 2.4f), .012f + .018f * dice.Next(), far * Sin(k * 2.4f));
            Cedar.Card(shape, at, way, Vector3.Normalize(new(-Sin(a), .45f * dice.Around(), Cos(a))), size, cuts[k % 2], 1, 0, _ => (Vector3.UnitY, dice.Between(.75f, 1)));
        }
        return shape.Done(leaf, maps);
    }

    /// <summary>A young trunk that fell long ago: moss on its back, a torn end, and its thick end a little in the ground.</summary>
    public static Mesh Log(ShaderMaterial bark, uint seed, int level)
    {
        var shape = new Shape(); var dice = new Dice(seed); float l = dice.Between(4.5f, 7.5f), r = dice.Between(.15f, .22f), bend = dice.Between(-.25f, .25f); int sides = level == 0 ? 16 : 7, rows = level == 0 ? 18 : 5;
        shape.Grid(sides, rows + 1, true, (i, j) =>
        {
            float t = Math.Min((float)j / rows, 1), a = i % sides * Tau / sides, thick = j > rows ? .01f : r * (1 - .45f * t) * (1 + .07f * Sin(a * 3 + t * 9 + seed) + .10f * Exp(-t * 14)), x = (t - .5f) * l + (t is 0 or 1 ? .10f * Sin(a * 2 + seed) : 0);
            var at = new Vector3(x, r * .55f + thick * Sin(a), bend * (4 * t * (1 - t)) + thick * Cos(a)); return (at, new Vector4(Math.Clamp(.55f + .45f * Sin(a), .25f, 1), .30f + .75f * Max(Sin(a), 0), .3f, 1), new Vector2((float)i / sides, t * l / 1.8f));
        });
        for (int k = 0; k < 7; k++)
        {
            float t = dice.Between(.15f, .95f), a = dice.Between(-.3f, 3.4f), w = r * .13f, far = dice.Between(.10f, .5f); var from = new Vector3((t - .5f) * l, r * .55f, bend * (4 * t * (1 - t))); var way = Vector3.Normalize(new(.45f, Sin(a), Cos(a))); if (level == 0) Cedar.Tube(shape, [from, from + way * (r + far * .5f), from + way * (r + far) - new Vector3(0, .05f, 0)], [w * 1.5f, w, w * .5f], 5, new(.8f, .5f, .4f, 1), 1.8f);
        }
        return shape.Done(bark);
    }

    /// <summary>A stone that has lain here for a long time: a ball of many small faces, pushed in and out, flat where it broke.</summary>
    public static Mesh Stone(ShaderMaterial shading, uint seed, int columns)
    {
        int rows = columns * 2 / 3; var shape = new Shape(); var dice = new Dice(seed); var cuts = Enumerable.Range(0, 7).Select(_ => (Way: Vector3.Normalize(new(dice.Around(), dice.Around() * .7f + .15f, dice.Around())), Far: dice.Between(.62f, .92f))).ToArray();
        shape.Grid(columns, rows, true, (i, j) =>
        {
            float a = i % columns * Tau / columns, b = (float)j / rows * PI; var d = new Vector3(Cos(a) * Sin(b), -Cos(b), Sin(a) * Sin(b)); float r = 1;
            foreach (var (way, far) in cuts) { float along = Vector3.Dot(d, way); if (along > .05f) { float cut = far / along; float k = Math.Clamp((r - cut) / .14f + .5f, 0, 1); r = float.Lerp(r, Min(r, cut), k); } }
            r *= 1 + .16f * (SeededNoise.Value(d * 1.7f, seed) - .5f) + .09f * (SeededNoise.Value(d * 4.1f, seed + 5) - .5f) + .035f * (SeededNoise.Value(d * 9.7f, seed + 9) - .5f); var at = d * r; float open = Math.Clamp(.45f + .55f * (at.Y + .45f) / .5f, .35f, 1); return (at, new Vector4(open, 1, 1, 1), new Vector2(0, 0));
        });
        return shape.Done(shading);
    }
}
