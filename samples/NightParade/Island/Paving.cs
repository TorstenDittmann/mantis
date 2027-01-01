using System.Numerics;
using MantisProject.Homes;
using MantisProject.Hounds;

namespace MantisProject.Island;

/// <summary>
/// Where the old road is still paved: flat stones that somebody laid side by side, so that nobody sank in when it rained. One stretch lies between the cedars behind Amagaura, and one before the thousand steps.
/// At both ends stones are missing, and in the joints stands what grows between the wheels elsewhere. They lie so low that feet take no notice.
/// </summary>
internal static class Paving
{
    private const float Wide = 1.35f, Each = 11;
    /// <summary>The road, and from which metre to which.</summary>
    private static readonly (int Road, float From, int Many)[] Ways = [(5, 54, 4), (7, 112, 4)];
    private static float Dice(int k, uint of) => Maker.Dice(k, 5200 + of);

    private sealed record Piece(Vector3 At, House House);
    private static readonly Lazy<Piece[][]> All = new(() => [.. Ways.Select((way, n) => (Piece[])[.. Enumerable.Range(0, way.Many).Select(k =>
    {
        float from = way.From + k * Each; var middle = Roadside.On(way.Road, from + Each / 2);
        return new Piece(middle, new House($"paving-{n}-{k}", (m, _, _) => Lay(m, way.Road, from, way.From, way.From + way.Many * Each, middle), Each / 2 + 1) { Casts = 0 });
    })])]);

    private static void Lay(Maker m, int road, float from, float first, float last, Vector3 middle)
    {
        int id = (int)(from * 40) + road * 7000; float s = from;
        while (s < from + Each - .2f)
        {
            // One row: stones of one depth but of every width, until the way is full.
            float deep = MathF.Min(.38f + .26f * Dice(id, 1), from + Each - s), x = -Wide + .25f * (Dice(id, 2) - .5f), edge = MathF.Min(s - first, last - s);
            var here = Roadside.On(road, s + deep / 2); var ahead = Roadside.On(road, s + deep / 2 + .6f) - here; float turn = MathF.Atan2(ahead.X, ahead.Z);
            while (x < Wide - .15f)
            {
                id++; float wide = .34f + .42f * Dice(id, 3) * (.5f + Dice(id, 4)), side = x + wide / 2; x += wide + .035f + .03f * Dice(id, 5);
                // Towards the ends more and more of them are gone, and at the sides here and there one.
                if (Dice(id, 6) > .28f + edge / 4.5f || MathF.Abs(side) > Wide * .72f && Dice(id, 7) < .22f) continue;
                var at = Roadside.On(road, s + deep / 2, side) - middle; float worn = MathF.Abs(MathF.Abs(side) - .72f) < .26f ? 1 : 0, grey = .74f + .46f * Dice(id, 8) + .10f * worn, green = Dice(id, 9) < .24f - .12f * worn ? 1 : 0;
                Flat(m, id, at + new Vector3(0, .012f + .022f * Dice(id, 10) - .010f * worn, 0), new(wide / 2, (deep - .03f - .05f * Dice(id, 11)) / 2), turn + .14f * (Dice(id, 12) - .5f), Vector3.Lerp(new Vector3(1.02f, 1, 1.04f), new(.66f, .86f, .46f), .7f * green) * grey);
            }
            id++; s += deep + .02f;
        }
    }

    /// <summary>One stone: seven corners, flat above, and a round edge that goes into the ground.</summary>
    private static void Flat(Maker m, int id, Vector3 at, Vector2 half, float turn, Vector3 tint)
    {
        var (sin, cos) = MathF.SinCos(turn); const int Corners = 7; float tip = .03f * (Dice(id, 13) - .5f), lean = .03f * (Dice(id, 14) - .5f);
        m.Sheet(Looks.Field, (u, v) =>
        {
            int k = (int)MathF.Round(u * Corners) % Corners; float a = (k + .5f * (Dice(id, 20 + (uint)k) - .5f)) / Corners * MathF.Tau; var (s, c) = MathF.SinCos(a); float box = 1 / MathF.Pow(MathF.Pow(MathF.Abs(s), 5) + MathF.Pow(MathF.Abs(c), 5), .2f), r = v < .25f ? 0 : v < .75f ? .90f : 1.02f;
            float x = c * box * r * half.X, z = s * box * r * half.Y; return at + new Vector3(x * cos + z * sin, v > .75f ? -.07f : tip * x / half.X + lean * z / half.Y, z * cos - x * sin);
        }, Corners, 2, Vector3.UnitY, (u, v) => new(u, v), (_, v) => new(tint, v > .75f ? .3f : 1), (u, v, n) => v < .75f ? Vector3.UnitY : n.Y < 0 ? -n : n);
    }

    /// <summary>Between the stones nothing tall grows.</summary>
    public static bool Bare(Vector3 p)
    {
        foreach (var (road, from, many) in Ways)
        {
            var middle = Middles.Value[road == 5 ? 0 : 1]; if (Exact.Far(p, middle) > many * Each * .6f) continue;
            var (s, off) = Roadside.Along(road, p); if (MathF.Abs(off) < Wide && s > from + 1 && s < from + many * Each - 1) return true;
        }
        return false;
    }
    private static readonly Lazy<Vector3[]> Middles = new(() => [.. Ways.Select(w => Roadside.On(w.Road, w.From + w.Many * Each / 2))]);

    public static Vector3 Middle(int way) => Middles.Value[way];
    public static IEnumerable<Action> Parts(int way) { foreach (var one in All.Value[way]) yield return () => { while (one.House.Ahead()) { } }; }
    public static void Draw(Canvas canvas, int way) { if (Exact.Far(canvas.Eye, Middle(way)) < 110) foreach (var one in All.Value[way]) if (canvas.Sees(one.At, Each / 2 + 1, 75)) one.House.Draw(canvas, Matrix4x4.CreateTranslation(one.At)); }
}
