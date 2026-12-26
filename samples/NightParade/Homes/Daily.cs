using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>
/// What the hours do to the street of Momiji. Toward evening somebody goes from the gate to the maple with a long pole and lights one lamp after the other, and in the morning puts them out again. Windows follow house by house,
/// shops slide their boards out of a box at the corner, and between the houses hangs what was washed. All of it follows from the hour alone, so that nobody has to remember anything.
/// </summary>
internal static class Daily
{
    private const string Who = "gonta"; private const float Second = 1 / 150f, Pace = 1.15f, Quick = 1.4f, Reach = 4.2f, Leaves = 16.0f, Rises = 5.45f;
    private static float Dice(int k) => Maker.Dice(k, 2420);
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }

    // ---------------------------------------------------------------- the lamps, one after the other

    /// <summary>A place on the way: when one comes there and when one goes on, in hours since one left the house, and the lamp that is reached from there.</summary>
    private readonly record struct Stop(Vector2 At, float Comes, float Goes, int Lamp);
    private static readonly Lazy<Stop[]> Way = new(() =>
    {
        var lamps = Momiji.LampPlaces; List<(Vector2 At, float Pace, int Lamp)> all = []; Vector2 Before(int i, float off) { var p = lamps[i].Street; return new(p.X, p.Y - Sign(p.Y) * off); }
        int Of(int house) => Array.FindIndex(lamps, l => l.House == house); var home = lamps[Of(Three.Lamps)].Street + new Vector2(1.5f, .8f);
        Vector2[] square = [new(-10.5f, -4.2f), new(-4.6f, -5.4f), new(2, -5.6f), new(6.5f, -3.0f), new(11, -.4f)]; all.Add((home, Quick, -1)); foreach (var p in square) all.Add((p, Quick, -1)); all.Add((new(55.5f, .2f), Quick, -1));
        foreach (int i in Enumerable.Range(0, lamps.Length).Where(i => lamps[i].Street.X > 0).OrderByDescending(i => lamps[i].Street.X)) all.Add((Before(i, 1.55f), Pace, i));
        foreach (var p in square.Reverse()) all.Add((p, Pace, -1)); int head = Of(31), wash = Of(Three.Washing), own = Of(Three.Lamps); all.Add((lamps[head].Street + new Vector2(1.6f, 0), Pace, head)); all.Add((new(-11, 8), Pace, -1)); all.Add((lamps[wash].Street + new Vector2(1.5f, -.8f), Pace, wash)); all.Add((new(-11, 8), Pace, -1)); all.Add((new(-11.5f, -3), Pace, -1)); all.Add((home, Pace, own));
        float t = 0; var way = new List<Stop>(); for (int i = 0; i < all.Count; i++) { if (i > 0) t += Vector2.Distance(all[i].At, all[i - 1].At) / all[i].Pace * Second; float stays = all[i].Lamp >= 0 ? Reach * Second : 0; way.Add(new(all[i].At, t, t + stays, all[i].Lamp)); t += stays; } return [.. way];
    });
    private static float Takes => Way.Value[^1].Goes;
    /// <summary>Whether somebody is out with the pole.</summary>
    public static bool Walks(float hour) => hour > Leaves && hour < Leaves + Takes || hour > Rises && hour < Rises + Takes;
    /// <summary>Whether the lamp beside a door burns at this hour.</summary>
    public static bool Burns(int lamp, float hour)
    {
        float when = Leaves; foreach (var stop in Way.Value) if (stop.Lamp == lamp) when = stop.Goes - Reach * Second * .45f; return hour > Leaves + when || hour < Rises + when;
    }
    /// <summary>Whether there is light behind the paper of a house. In the evening each has its own minute, and at night they go to bed one after the other. In 25 nobody lights any.</summary>
    public static bool Lit(int house, float hour)
    {
        if (house == Three.Nobody) return false; float own = Dice(house), late = Dice(house + 60); if (house == 31) late = 9; if (house == 15) late = 1.4f; if (house == Three.Lamps) own = 1.6f;
        return hour > 16.85f + .55f * own && hour < 21.3f + 2.2f * late || late > 5 && hour < 5.6f || hour > 4.7f + .5f * own && hour < 5.9f + .5f * late;
    }

    private static readonly House Flame = new("pole-flame", (m, _, _) => m.Turned(Looks.Ember, default, [new(0, 0), new(.007f, .008f), new(.008f, .020f), new(.004f, .036f), new(0, .046f)], new(5, 7, 6), 9), 1);
    private static void Lighter(Canvas canvas, ProjectGame w, float glow)
    {
        float hour = w.Hour, t = hour - (hour > 12 ? Leaves : Rises); if (w.Chapter != Chapter.Free || !Walks(hour) || w.Running is Tale.Wake or Tale.Homecoming || !Folk.People.Has(Who)) return; var way = Way.Value; int k = 0; while (k + 1 < way.Length - 1 && way[k + 1].Comes < t) k++;
        var a = way[k]; var b = way[Math.Min(k + 1, way.Length - 1)]; bool stays = t < a.Goes && a.Lamp >= 0; float go = stays ? 0 : Math.Clamp((t - a.Goes) / Max(1e-5f, b.Comes - a.Goes), 0, 1); var s = Vector2.Lerp(a.At, b.At, go); int at = stays ? a.Lamp : t >= b.Comes ? b.Lamp : -1; if (t >= b.Comes) s = b.At;
        var feet = Momiji.On(s.X, s.Y); var to = Momiji.On(b.At.X, b.At.Y) - feet; to.Y = 0; var ahead = to.LengthSquared() > .0004f ? Vector3.Normalize(to) : Vector3.UnitZ; float up = 0; Vector3 lamp = default; float since = (t - (stays ? a.Comes : b.Comes)) / Second;
        // Whoever stands in the way is passed at arm's length.
        var off = (feet - w.Hunter.Feet) with { Y = 0 }; if (off.Length() is < 1.1f and > .01f and var near) { feet += off / near * (1.1f - near); feet = Ground.On(feet); }
        if (at >= 0) { lamp = Momiji.LampPlaces[at].At; up = Smooth(.15f, 1.25f, since) * (1 - Smooth(Reach - 1.0f, Reach - .05f, since)); ahead = Vector3.Normalize((lamp - feet) with { Y = 0 }); }
        // Upright beside the shoulder on the way, and at the lamp with its iron under the paper.
        var side = Vector3.Cross(ahead, Vector3.UnitY); Vector3 low0 = feet + ahead * .26f + side * .13f + new Vector3(0, .10f, 0), way0 = Vector3.Normalize(Vector3.UnitY + ahead * .10f), tip = lamp - new Vector3(0, .20f, 0) - ahead * .055f, hold = feet + ahead * .38f + side * .17f + new Vector3(0, 1.12f, 0), low1 = up > 0 ? tip - Vector3.Normalize(tip - hold) * 2.08f : low0, low = Vector3.Lerp(low0, low1, up), axis = up > 0 ? Vector3.Normalize(Vector3.Lerp(way0, Vector3.Normalize(tip - low1), up)) : way0;
        // The hand slides down the pole while it rises.
        float grip = float.Lerp(Math.Clamp((feet.Y + 1.04f - low.Y) / axis.Y, .4f, 1.6f), Math.Clamp(2.08f - Vector3.Distance(tip, hold), .25f, 1.4f), up); Folk.People.Draw(canvas, new(Who, feet, ahead, up > .1f ? lamp : null, Speed: stays || t >= b.Comes ? 0 : k < 7 ? Quick : Pace, Within: false, Takes: low + axis * grip, Took: 1)); if (Vector3.Distance(canvas.Eye, feet) > 90) return;
        var x = Vector3.Normalize(Vector3.Cross(axis, Vector3.Cross(ahead, axis))); var z = Vector3.Cross(x, axis); var place = new Matrix4x4(x.X, x.Y, x.Z, 0, axis.X, axis.Y, axis.Z, 0, z.X, z.Y, z.Z, 0, low.X, low.Y, low.Z, 1); Three.Long.Draw(canvas, place, moves: true);
        if (hour < 12) return; float flicker = 1 + .12f * Sin(canvas.Time * 11.3f) + .08f * Sin(canvas.Time * 23.1f); var fire = Vector3.Transform(new Vector3(.004f, 2.085f, 0), place); Flame.Draw(canvas, Matrix4x4.CreateScale(1, flicker, 1) * Matrix4x4.CreateTranslation(fire), RenderPass.Color, true); canvas.Lights.Add(LocalLight.Point(fire + new Vector3(0, .05f, 0), new Vector3(1, .54f, .22f) * .10f * Math.Clamp(glow * 1.6f, .25f, 1) * flicker, 5, false) with { Scatter = .3f, Falloff = 1.3f });
    }

    // ---------------------------------------------------------------- the boards of the shops

    private const int Boards = 6; private const float Wide = Townhouse.Ken / Boards, High = 1.70f;
    private static readonly House Board = new("shutter-board", (m, _, _) => { for (int i = 0; i < 2; i++) m.Timber(Looks.Rubbed, new(-Wide / 4 + i * Wide / 2, 0, 0), new(-Wide / 4 + i * Wide / 2, High, 0), Wide / 2 - .002f, .018f, Vector3.UnitX, new Vector3(.62f, .52f, .43f) * (.9f + .2f * i), .002f); foreach (float y in (float[])[.12f, .86f, 1.58f]) m.Timber(Looks.Rubbed, new(-Wide / 2 + .008f, y, .013f), new(Wide / 2 - .008f, y, .013f), .045f, .010f, Vector3.UnitY, new(.52f, .43f, .35f), .001f); }, 2),
        Box = new("shutter-box", (m, _, _) => { for (int i = 0; i < 3; i++) m.Timber(Looks.Rubbed, new(-.115f + i * .115f, 0, .16f), new(-.115f + i * .115f, High + .05f, .16f), .112f, .014f, Vector3.UnitX, new Vector3(.60f, .50f, .42f) * (.85f + .3f * Dice(i)), .002f); foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Smoked, new(s * .175f, -.02f, .085f), new(s * .175f, High + .07f, .085f), .030f, .17f, Vector3.UnitX, null, .002f); foreach (float y in (float[])[-.02f, High + .07f]) m.Timber(Looks.Smoked, new(-.20f, y, .085f), new(.20f, y, .085f), .03f, .20f, Vector3.UnitY, null, .002f); }, 2);
    /// <summary>When a shop shuts and opens, and where its box stands: to the left of its bays or to the right.</summary>
    private static readonly (int House, float Shuts, float Opens, bool Left)[] Shops = [(12, 18.75f, 6.95f, false), (13, 19.25f, 6.45f, true), (22, 18.95f, 6.70f, true), (23, 18.25f, 6.85f, true)];
    private static void Shutters(Canvas canvas, ProjectGame w)
    {
        List<Instance> boards = [], boxes = []; foreach (var (number, shuts, opens, left) in Shops)
        {
            var (h, at) = Momiji.Lot_(number); if (Vector3.Distance(canvas.Eye, at.On(0, 0, 0)) > 110) continue; int[] bays = [.. Enumerable.Range(0, h.Front.Length).Where(i => h.Front[i] == Opening.Shop)]; float x0 = -h.X + bays[0] * Townhouse.Ken, x1 = -h.X + (bays[^1] + 1) * Townhouse.Ken, from = left ? x0 - .22f : x1 + .22f, y = Townhouse.Raised + .02f; int n = bays.Length * Boards;
            boxes.Add(new(Matrix4x4.CreateTranslation(from, y, h.Z + .02f) * at.Place, Vector4.One));
            for (int i = 0; i < n; i++)
            {
                // The first one goes the longest way. In the morning the last one goes home first.
                const float each = 2.3f * Second; float hour = w.Hour, shut = hour > 12 ? Smooth(0, 1.9f * Second, hour - shuts - i * each) : 1 - Smooth(0, 1.9f * Second, hour - opens - (n - 1 - i) * each); if (shut <= 0) continue; float goal = left ? x1 - (i + .5f) * Wide : x0 + (i + .5f) * Wide, x = float.Lerp(from, goal, shut); boards.Add(new(Matrix4x4.CreateTranslation(x, y, h.Z + .055f + .0f * i) * at.Place, new(Vector3.One * (.82f + .36f * Dice(number * 40 + i)), 1)));
                if (shut < 1 && i % 2 == 0 && shut > .9f && Vector3.Distance(canvas.Eye, at.On(x, 1, h.Z)) < 25) { }
            }
        }
        Board.Many(canvas, [.. boards], "all"); Box.Many(canvas, [.. boxes], "all");
    }
    /// <summary>Each board knocks against the one before it.</summary>
    public static void Tick(ProjectGame w)
    {
        if (Exact.Far(w.Hunter.Feet, Momiji.On(30, 0)) > 60) return; foreach (var (number, shuts, opens, _) in Shops)
        {
            long now = (long)Math.Round((w.Hour - (w.Hour > 12 ? shuts : opens)) * 9000) - 105; const int each = 138; if (now < 0 || now % each != 0) continue; var (h, at) = Momiji.Lot_(number); if (now / each >= h.Front.Count(f => f == Opening.Shop) * Boards) continue; w.Cue("wood", at.On(0, 1.2f, h.Z), .30f + .1f * Dice((int)(now / each)));
        }
    }

    // ---------------------------------------------------------------- what hangs out to dry

    private static readonly House[] Clothes =
    [
        Cloth("robe", m => Three.Robe(m, Looks.Quilt, new(1.5f), .92f, 1, 1.10f, true, Looks.Border)), Cloth("smock", m => Three.Robe(m, Looks.Wrap, new(.62f, .50f, .40f), .82f, 5, .92f)), Cloth("child", m => Three.Robe(m, Looks.Persimmon, new(1), .56f, 3, 1.0f)),
        Cloth("sheet", m => m.Sheet(Looks.Linen, (u, v) => new((u - .5f) * .92f, -v * 1.35f, .03f * Sin(u * 11 + 1) * v + .012f * Sin(u * 27) * v), 12, 5, Vector3.UnitZ, (u, v) => new(u, v * 1.4f), (u, v) => new(Vector3.One * (.96f + .08f * Maker.Wave(u * 3, v * 3, 2421)), 1))), Cloth("towels", m => { for (int i = 0; i < 3; i++) { float x = -.36f + i * .36f; int k = i; m.Sheet(i == 1 ? Looks.Quilt : Looks.Linen, (u, v) => new(x + (u - .5f) * .30f, -v * (.62f + .08f * k), .02f * Sin(u * 8 + k) * v), 8, 8, Vector3.UnitZ, (u, v) => new(u * .3f, v * .7f), (_, _) => new(k == 1 ? new Vector3(2.2f) : new(1), 1)); } })
    ];
    private static House Cloth(string id, Action<Maker> make) => new("washing-" + id, (m, _, _) => { m.Spare = true; make(m); }, 2) { Casts = 0b0011 };
    /// <summary>Poles from one point of the street to another, S, L and up, and what hangs on each. Two stand on forks, and those at the upper floors lie on arms.</summary>
    private static readonly (Vector3 A, Vector3 B, bool Up, int[] What)[] Lines =
    [
        (new(22.35f, 2.05f, -4.7f), new(19.75f, 2.05f, -4.75f), false, [0, 2, 3]), (new(17.95f, 2.0f, 4.3f), new(19.3f, 2.0f, 4.35f), false, [1, 4]), (new(46.9f, 4.36f, -2.72f), new(42.5f, 4.36f, -2.72f), true, [3, 0, 2, 1]), (new(41.0f, 4.42f, 2.22f), new(45.4f, 4.42f, 2.22f), true, [1, 3, 0]),
        (new(-8.6f, 2.0f, 17.6f), new(-4.2f, 2.0f, 18.4f), false, [3, 0, 1, 3]), (new(-8.9f, 2.0f, 19.3f), new(-4.5f, 2.0f, 20.1f), false, [2, 4, 1, 0]),
    ];
    private static Vector3 At(Vector3 p) => Momiji.On(p.X, p.Z, p.Y);
    private static readonly House Poles = new("washing-poles", (m, _, _) =>
    {
        var zero = Momiji.On(20, 0); foreach (var (a, b, up, _) in Lines)
        {
            Vector3 p = At(a) - zero, q = At(b) - zero, along = Vector3.Normalize(q - p); m.Spare = true; m.Bamboo(Looks.Bamboo, p - along * .25f, q + along * .25f, .019f, null, 8);
            foreach (var e in (Vector3[])[p, q]) if (!up) { m.Log(Looks.Cedar, e with { Y = Momiji.On(20, 0).Y - zero.Y - .25f } + (e == p ? along : -along) * .02f, e + new Vector3(0, -.03f, 0), .036f, .030f, default, new(.62f, .55f, .48f), .06f, 8); foreach (int s in (int[])[-1, 1]) m.Log(Looks.Cedar, e + new Vector3(0, -.05f, 0), e + Vector3.Cross(along, Vector3.UnitY) * s * .06f + new Vector3(0, .09f, 0), .016f, .011f, default, new(.62f, .55f, .48f), .05f, 6); } else { var wall = a.Z < 0 ? -Townwards : Townwards; m.Timber(Looks.Cedar, e + wall * .72f + new Vector3(0, -.02f, 0), e - wall * .06f + new Vector3(0, -.025f, 0), .045f, .045f, null, new(.55f, .5f, .45f), .002f); }
        }
    }, 34) { Plain = 44, Casts = 0b0011 };
    private static Vector3 Townwards => Vector3.Normalize((Momiji.On(20, 1) - Momiji.On(20, 0)) with { Y = 0 });
    private static void Washing(Canvas canvas, ProjectGame w)
    {
        Poles.Draw(canvas, Matrix4x4.CreateTranslation(Momiji.On(20, 0))); float hour = w.Hour; if (hour is < 8 or > 16.6f || w.Wetted) return; float t = canvas.Time; var hang = Clothes.Select(_ => new List<Instance>()).ToArray(); int k = 0;
        foreach (var (a, b, _, what) in Lines)
        {
            Vector3 p = At(a), q = At(b), along = Vector3.Normalize(q - p); float turn = Atan2(-along.Z, along.X); for (int i = 0; i < what.Length; i++)
            {
                k++; if (hour < 8.1f + 1.1f * Dice(k * 3) || hour > 15.2f + 1.2f * Dice(k * 3 + 1)) continue; float gust = .5f + .5f * Sin(t * .41f + p.X * .3f + i * .5f); var at = Vector3.Lerp(p, q, (i + .5f) / what.Length);
                hang[what[i]].Add(new(Matrix4x4.CreateRotationX((.05f + .13f * gust * gust) * Sin(t * 1.5f + k * 1.9f) + .07f * gust) * Matrix4x4.CreateRotationY(turn + .03f * Sin(t * .8f + k)) * Matrix4x4.CreateTranslation(at), new(Vector3.One * (.75f + .5f * Dice(k + 90)), 1)));
            }
        }
        for (int i = 0; i < Clothes.Length; i++) Clothes[i].Many(canvas, [.. hang[i]], "all", RenderPass.Both);
    }

    public static void Draw(Canvas canvas, ProjectGame w, float glow)
    {
        if (Vector3.Distance(canvas.Eye, Momiji.On(25, 0)) > 150) return; Lighter(canvas, w, glow); Shutters(canvas, w); Washing(canvas, w); Folk.Dusk.Draw(canvas, w);
    }
}
