using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Coast;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Island;

/// <summary>
/// The ground of Amagaura: pale sand, and in it the ways that feet have made between the pier, the huts, the boats, the frames, the post with the signs and the tower. Beside them stands beach grass, and lies what
/// nobody has carried away. All points are in the numbers of the pier, see <see cref="Amagaura.On"/>.
/// </summary>
internal static class Strandways
{
    /// <summary>Each way with half its width: the ones that everybody goes are wide.</summary>
    private static readonly (float Wide, Vector2[] Line)[] Ways =
    [
        (1.55f, [new(3, -49), new(.6f, -44), new(1.6f, -37), new(.1f, -30), new(0, -26.5f)]),
        (1.15f, [new(.8f, -33), new(7, -34.8f), new(15, -34.6f), new(21.8f, -36.2f), new(25.6f, -39.4f), new(28, -42.6f), new(31, -43)]),
        (1.05f, [new(1, -31), new(-3.5f, -31.4f), new(-9.5f, -30.6f), new(-15, -30.4f), new(-24, -30.8f), new(-30, -34), new(-33.5f, -41), new(-34, -47)]),
        (1.0f, [new(31, -43), new(36, -46), new(37.2f, -51.5f), new(32, -57.6f), new(24, -58.8f), new(15, -57)]),
        (.8f, [new(37.2f, -51.5f), new(40.6f, -50.8f)]),
        (.85f, [new(27, -42), new(19, -48.4f), new(11, -50.5f), new(7, -51.5f)]),
        (.85f, [new(8, -67.4f), new(7.4f, -61), new(9, -54.5f)]),
        (.8f, [new(-5.7f, -73), new(-3.4f, -66), new(1.2f, -58), new(2.6f, -50)]),
        (.95f, [new(-23.8f, -60), new(-20.4f, -55.6f), new(-15.5f, -49.5f)]), (.7f, [new(-20.4f, -55.6f), new(-14.5f, -57.4f), new(-9.5f, -58)]),
        (.9f, [new(-43.4f, -63.4f), new(-40.6f, -57), new(-37, -48.6f)]), (.7f, [new(-40.6f, -57), new(-32, -53.6f), new(-26, -55), new(-22, -57.6f)]),
        (.8f, [new(-6, -32), new(-6.4f, -40), new(-7, -47.6f)]),
    ];
    private static readonly Vector3 Middle = Amagaura.On(0, 0, -50);
    private const float Most = 66;
    private static float Dice(int k, uint row = 0) => Maker.Dice(k, 6100 + row);
    private static float Noise(float x, float z, float size, uint own) => SeededNoise.Value(new Vector2(x / size, z / size), own);
    private static float Smooth(float a, float b, float v) => Easing.Smooth(Math.Clamp((v - a) / (b - a), 0, 1));

    /// <summary>Where a point of the land is, in the numbers of the pier.</summary>
    private static Vector2 Of(float x, float z) { float dx = x - Middle.X, dz = z - Middle.Z; return new(dx * Bay.Out.Z - dz * Bay.Out.X, dx * Bay.Out.X + dz * Bay.Out.Z - 50); }

    /// <summary>How far one is outside the nearest way, in metres. Less than zero on it.</summary>
    private static float Aside(Vector2 p)
    {
        float best = 99; foreach (var (wide, line) in Ways) for (int i = 0; i + 1 < line.Length; i++) { var d = line[i + 1] - line[i]; float t = Math.Clamp(Vector2.Dot(p - line[i], d) / d.LengthSquared(), 0, 1); best = MathF.Min(best, Vector2.Distance(p, line[i] + d * t) - wide); }
        return best;
    }

    /// <summary>How much of a point belongs to the sand of the village, from 0 to 1. Its edge to the meadow runs in and out.</summary>
    public static float Sand(float x, float z)
    {
        float far = Exact.Far(new(x, 0, z), Middle); if (far > Most) return 0; float edge = 46 + 9 * (Noise(x, z, 13, 611) - .5f) + 5 * (Noise(x, z, 4, 612) - .5f); return 1 - Smooth(edge - 2.2f, edge + 1.6f, far);
    }
    /// <summary>How much feet have trodden a point, from 0 to 1. The middle of a way is firm, its edge is loose sand that has slid back.</summary>
    public static float Worn(float x, float z)
    {
        if (Exact.Far(new(x, 0, z), Middle) > Most) return 0; float road = Isle.RoadOff(x, z) - 1.5f, off = MathF.Min(Aside(Of(x, z)), road) + .8f * (Noise(x, z, 2.6f, 613) - .5f); return 1 - Smooth(-.10f, .75f, off);
    }
    /// <summary>Islands of beach grass: never on a way, and none where the last storm still reached.</summary>
    private static float Grown(float x, float z, float up) { float off = MathF.Min(Aside(Of(x, z)), Isle.RoadOff(x, z) - 1.5f); return Smooth(.5f, 1.8f, off) * Smooth(1.75f, 2.05f, up) * Smooth(.50f, .62f, .7f * Noise(x, z, 6.5f, 615) + .3f * Noise(x, z, 2.1f, 616) + .16f * Smooth(24, 46, Exact.Far(new(x, 0, z), Middle))); }
    /// <summary>How much sand lies there: less where a way is, and where roots hold the earth.</summary>
    public static float Loose(float x, float z) => Sand(x, z) is > 0 and var sand ? sand * (1 - Worn(x, z)) * (1 - .80f * Grown(x, z, Ground.Height(x, z) - Isle.Sea)) : 0;
    /// <summary>The colour of all this for the land from afar.</summary>
    public static Vector3 Tinted(Vector3 p, Vector3 before)
    {
        if (Sand(p.X, p.Z) is not (> 0 and var sand) || p.Y < Isle.Sea + 1.2f) return before; float mid = Noise(p.X, p.Z, 5, 617), green = Grown(p.X, p.Z, p.Y - Isle.Sea);
        var c = Vector3.Lerp(new Vector3(.300f, .264f, .206f), new(.355f, .315f, .250f), mid); c = Vector3.Lerp(c, new(.135f, .150f, .060f), .75f * green); return Vector3.Lerp(before, Vector3.Lerp(c, new(.165f, .118f, .080f), Worn(p.X, p.Z)), sand);
    }

    /// <summary>The grass of the beach, tuft by tuft.</summary>
    public static PlacedPlant[] Tufts()
    {
        var all = new List<PlacedPlant>(); int n = 0; const float Step = .62f;
        for (float dz = -50; dz <= 50; dz += Step) for (float dx = -50; dx <= 50; dx += Step)
        {
            n++; float x = Middle.X + dx + Step * (Dice(n) - .5f), z = Middle.Z + dz + Step * (Dice(n, 1) - .5f); if (Sand(x, z) < .5f || Bay.Off(x, z) < 8) continue; float up = Ground.Height(x, z), much = Grown(x, z, up - Isle.Sea);
            if (Dice(n, 2) > .72f * much || Harbour.Bare(new(x, up, z)) || Amagaura.Taken(x, z)) continue; all.Add(new(x, z) { Height = up, Turn = Dice(n, 3), Scale = (.55f + .75f * Dice(n, 4)) * (.7f + .5f * much), Stretch = 1.1f + .5f * Dice(n, 5), Rank = Dice(n, 6) });
        }
        return [.. all];
    }

    // ---------------------------------------------------------------- what lies there

    private static readonly Look Grey = new("cedar", new Wear(.7f, .16f, .30f, .5f) { Uneven = 1, Relief = 1.2f, Tint = new(1.02f, .98f, .93f, 1) }), Old = new("cedar", new Wear(.75f, .5f, .25f, .6f) { Uneven = 1, Relief = 1.3f, Tint = new(.62f, .58f, .54f, 1) }), Strake = new("cedar", new Wear(.75f, .5f, .25f, .6f) { Uneven = 1, Both = true, Tint = new(.66f, .62f, .57f, 1) });
    private static readonly Vector2 Hull = new(-38.5f, -38.5f), Anchor = new(8.2f, -37.6f); private const float Lies = .95f, Long = 7.4f;

    /// <summary>What a boat leaves when nobody mends it any more: the keel, the stem, and ribs that stand out of the sand on both sides, the lee side deeper.</summary>
    private static readonly House Ribs = new("strand-ribs", (m, fine, _) =>
    {
        int k = 0; Vector3 Tone() => new Vector3(1, .98f, .95f) * (.72f + .45f * Dice(++k, 20)); static float Half(float t) => 1.30f * Pow(Sin(PI * (.10f + .80f * t)), .75f);
        m.Timber(Old, new(0, .02f, -Long / 2), new(0, .10f, Long / 2 - .4f), .20f, .24f, Vector3.UnitX, Tone(), .012f); m.Log(Old, new(0, .02f, Long / 2 - .7f), new(0, 2.25f, Long / 2 + .85f), .16f, .10f, new(0, -.12f, .10f), Tone(), .06f, 8);
        for (int i = 0; i < 9; i++) foreach (int s in (int[])[-1, 1])
        {
            float t = (i + .5f) / 9, z = -Long / 2 + Long * t, w = Half(t), high = (s > 0 ? 1.05f : 1.75f) * (.62f + .55f * Dice(i * 2 + (s + 1) / 2, 21)); if (Dice(i * 2 + (s + 1) / 2, 22) < .12f) high = .30f;
            Vector3 At(float v) => new(s * (w * Pow(v, .55f) + .10f * v * v), .06f + high * Pow(v, 1.6f), z + .05f * Sin(i * 2.1f) * v); m.Tube(Old, [At(0), At(.25f), At(.5f), At(.75f), At(1)], v => .085f - .030f * v, Tone(), 7, null, i, true);
        }
        // Three planks still hold on the high side, and one has come down.
        foreach (var (y, from, to) in ((float, float, float)[])[(.24f, .06f, .94f), (.52f, .12f, .86f), (.80f, .22f, .74f), (1.08f, .40f, .66f)])
            m.Sheet(Strake, (u, v) => { float t = from + (to - from) * u, w = Half(t), high = y + .25f * (v - .5f) + .03f * Sin(u * 17 + y * 9) * v; return new(-(w * Pow(Math.Clamp(high / 1.5f, 0, 1), .34f) + .12f), high, -Long / 2 + Long * t); }, 14, 1, -Vector3.UnitX, (u, v) => new(u * Long * (to - from), v * .24f), (u, _) => new(new Vector3(1, .97f, .93f) * (.75f + .3f * Dice((int)(y * 50), 23)), 1));
        m.Timber(Old, new(1.35f, .05f, -1.7f), new(1.9f, .09f, .9f), .22f, .035f, Vector3.UnitX, Tone(), .01f);
        // Sand that the wind has laid against it.
        for (int i = 0; i < 4; i++) fine.Stone(Looks.Field, new(.5f + .6f * Dice(i, 24), .02f, -2.6f + 1.7f * i), new Vector3(.24f, .14f, .20f) * (.7f + .8f * Dice(i, 25)), i, .5f, new(.8f), 8);
    }, 4.6f) { Plain = 40 };

    /// <summary>An anchor as the old boats had them: a fork of oak, and a long stone tied across it that keeps it down. Its rope lies beside it in rings.</summary>
    private static readonly House Fork = new("strand-anchor", (m, fine, _) =>
    {
        m.Log(Grey, new(0, .10f, -.85f), new(0, .34f, .75f), .062f, .05f, new(0, .03f, 0), new(.9f), .06f, 9); foreach (int s in (int[])[-1, 1]) m.Log(Grey, new(0, .11f, -.80f), new(s * .42f, s > 0 ? .62f : .04f, -.18f), .055f, .025f, new(s * .08f, 0, -.10f), new(.85f), .06f, 8);
        m.Slab(Looks.Granite, new(0, .24f, .42f), new(1.05f, .15f, .19f), .05f, new(.8f, .82f, .84f)); foreach (float x in (float[])[-.05f, .05f]) m.Lash(Looks.Rope, new(x, .30f, .42f), Vector3.UnitX, .11f, .013f, 3);
        var turn = new Vector3[46]; for (int i = 0; i < turn.Length; i++) { float a = i * .42f, r = .36f - .0042f * i + .02f * Sin(i * 1.7f); turn[i] = new(.95f + r * Cos(a), .02f + .0022f * i, .15f + r * Sin(a)); } m.Cord(Looks.Rope, .017f, turn); m.Cord(Looks.Rope, .017f, new(.02f, .36f, .72f), new(.22f, .10f, .78f), new(.52f, .02f, .60f), new(.70f, .02f, .42f));
    }, 1.4f);

    /// <summary>Stakes beside the way that goes from the pier to the post with the signs, with a rope between them, for nights when one does not see one's hand.</summary>
    private static readonly Vector2[] Row = [new(3.0f, -31.5f), new(3.9f, -35.4f), new(3.5f, -39.0f), new(2.9f, -42.6f)];
    private static Vector3 On(Vector2 p, float up = 0) { var q = Amagaura.On(p.X, 0, p.Y); return q with { Y = Ground.Height(q.X, q.Z) + up }; }
    private static readonly Vector3 Origin = On(Row[0]);
    private static readonly House Stakes = new("strand-stakes", (m, fine, _) =>
    {
        for (int i = 0; i < Row.Length; i++) { var foot = On(Row[i]) - Origin; float lean = .10f * (Dice(i, 30) - .5f); m.Log(Old, foot - new Vector3(0, .3f, 0), foot + new Vector3(lean, 1.12f, .06f * (Dice(i, 31) - .5f)), .075f, .062f, default, new Vector3(.8f + .4f * Dice(i, 32)), .06f, 8); fine.Lash(Looks.Rope, foot + new Vector3(lean * .85f, .98f, 0), Vector3.UnitY, .078f, .017f, 4); }
        for (int i = 0; i + 1 < Row.Length; i++) { Vector3 a = On(Row[i]) - Origin + new Vector3(0, .98f, 0), b = On(Row[i + 1]) - Origin + new Vector3(0, .98f, 0); m.Cord(Looks.Rope, .023f, a, Vector3.Lerp(a, b, .25f) - new Vector3(0, .17f, 0), Vector3.Lerp(a, b, .5f) - new Vector3(0, .24f, 0), Vector3.Lerp(a, b, .75f) - new Vector3(0, .18f, 0), b); }
    }, 7) { Casts = 0b0011 };

    public static void Solids(Plan plan)
    {
        var none = new Vector4(1, 1, 1, 0); plan.Box(On(Hull, -.3f), new(2.5f, 1.7f, Long), Amagaura.Turn + Lies, none); foreach (var at in Row) plan.Post(On(at), .10f, 1.1f); plan.Box(On(Anchor, -.2f), new(.9f, .6f, 1.4f), Amagaura.Turn + .7f, none);
    }
    public static IEnumerable<Action> Parts() { foreach (var one in (House[])[Ribs, Fork, Stakes]) yield return () => { while (one.Ahead()) { } }; }
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        static Matrix4x4 Set(Vector2 at, float turn, float down = 0) => Matrix4x4.CreateRotationY(Amagaura.Turn + turn) * Matrix4x4.CreateTranslation(On(at, -down));
        if (canvas.Sees(On(Hull, 1), 5, 190)) Ribs.Draw(canvas, Matrix4x4.CreateRotationZ(-.10f) * Set(Hull, Lies, -.04f)); if (canvas.Sees(On(Anchor), 2, 70)) Fork.Draw(canvas, Set(Anchor, .7f)); if (canvas.Sees(On(Row[1]), 7, 90)) Stakes.Draw(canvas, Matrix4x4.CreateTranslation(Origin));
    }
}
