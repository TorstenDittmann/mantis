using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>
/// The stones in the wind: pillars of rock below the east rim of the monastery, each lower than the last. One sees them on the way in, with a strip of cloth on each that somebody has hung up there, and nobody can say who.
/// Whoever has learnt the leap (<see cref="Hands"/>) gets across. On the last large one the abbot has kept the answers that he could not contradict. In three hundred years there were four.
/// Facts: "windstones" = the paper that was read last, "windstones.all" when all four are read.
/// </summary>
internal static class WindStones
{
    /// <summary>One pillar: its middle and the height of its top, how wide it is up there, and how steep.</summary>
    private readonly record struct Stone(float X, float Top, float Z, float Wide, float Steep);
    private static readonly Stone[] Stones = [new(-473.5f, 46.0f, -191.5f, 2.3f, 11), new(-478.0f, 41.0f, -203.0f, 2.2f, 11), new(-484.0f, 36.0f, -213.5f, 3.0f, 10), new(-480.0f, 30.5f, -225.0f, 2.0f, 8), new(-484.6f, 25.0f, -234.9f, 2.0f, 6)];
    /// <summary>A tongue of rock at the rim, from which one lets go.</summary>
    private static readonly Vector3 Root = new(-489.5f, 55.2f, -167.5f), Tip = new(-477.2f, 51.0f, -180.2f); private const float Tongue = 2.0f;
    public static Vector3 Middle => On(2); private static Vector3 On(int i) => new(Stones[i].X, Stones[i].Top, Stones[i].Z);
    internal static Vector3 Spot(int i) => i < 0 ? Tip : On(i);
    /// <summary>Whoever has stepped a hand too far to the side of the tongue stands on a slope that nobody climbs. There one pulls oneself up again, and whoever runs is over it before that.</summary>
    internal static void Tick(ProjectGame w)
    {
        var h = w.Hunter; var p = h.Feet; if (!Close(p.X, p.Z) || h.Act != Act.Ready || h.Leaping || h.Grips || h.Roped) return; var (off, along) = Beside(p.X, p.Z); float top = Mix(Root.Y, Tip.Y, along);
        if (along is < .1f or > .99f || off < Tongue - 1.1f || off > Tongue + 1.6f || p.Y > top - .18f || p.Y < top - 2.2f || p.Y > Ground.Height(p.X, p.Z) + .1f) return;
        var on = Vector3.Lerp(Root, Tip, along); var q = p + Scale(Unit(Flat(on - p)), .035f); h.Feet = q with { Y = MathF.Max(p.Y, Ground.Height(q.X, q.Z)) };
    }
    /// <summary>The way down for whoever stands out there and has seen enough: from stone to stone. Null where one can walk again.</summary>
    internal static (string Do, Vector3 At)? Down(Vector3 feet)
    {
        if (!Close(feet.X, feet.Z) || Length(Flat(feet - Tip)) < 3 || feet.Y < Stones[^1].Top - 1.5f || From(feet) > 1.5f && feet.Y <= Ground.Floor(feet) + .5f) return null;
        for (int i = 0; i < Stones.Length; i++) if (Stones[i].Top < feet.Y - .6f) return ("[leap] Run and leap down to the next stone", On(i)); return null;
    }
    /// <summary>The next leap on the way to the papers, from wherever one stands: out on the tongue, then down from one stone to the next. The papers lie on the third.</summary>
    public static (string Do, Vector3 At) Onward(Vector3 feet)
    {
        bool flies = feet.Y > Ground.Floor(feet) + .5f, out_ = Length(Flat(feet - Tip)) < 3 || Enumerable.Range(0, 2).Any(i => Length(Flat(feet - On(i))) < Stones[i].Wide + 1.5f);
        if (Close(feet.X, feet.Z) && (flies || out_)) for (int i = 0; i < 3; i++) if (Stones[i].Top < feet.Y - .6f) return (i == 0 ? "[leap] Run and leap down to the first stone" : "[leap] Run and leap down to the next stone", On(i));
        return ("Climb to the rim and go out on the tongue of rock", Tip);
    }
    private static bool Close(float x, float z) => x is > -502 and < -462 && z is > -247 and < -158;
    private static float Rough(float x, float z) => 1.1f * (SeededNoise.Value(new Vector2(x / 2.3f, z / 2.3f), 3301) - .5f);

    public static float Dig(float x, float z, float land)
    {
        if (!Close(x, z)) return land; float rough = Rough(x, z), up = land;
        foreach (var s in Stones) { float far = MathF.Sqrt((x - s.X) * (x - s.X) + (z - s.Z) * (z - s.Z)) + rough; if (far < 9) up = MathF.Max(up, s.Top - MathF.Max(0, far - s.Wide) * s.Steep); }
        var (off, along) = Beside(x, z); if (off < 7) up = MathF.Max(up, Mix(Root.Y, Tip.Y, along) - MathF.Max(0, off + rough * .25f - Tongue) * (along < .35f ? 1.2f : 9)); return up;
    }
    private static (float Off, float Along) Beside(float x, float z) { float dx = Tip.X - Root.X, dz = Tip.Z - Root.Z, t = Math.Clamp(((x - Root.X) * dx + (z - Root.Z) * dz) / (dx * dx + dz * dz), 0, 1); float ox = x - Root.X - dx * t, oz = z - Root.Z - dz * t; return (MathF.Sqrt(ox * ox + oz * oz), t); }
    /// <summary>How much of the haze over the valley the wind has blown away for somebody who stands or flies up here and has the leap, from 0 to 1.</summary>
    public static float Free(ProjectGame w) { if (!Hands.Has(w, "leap") || !Close(w.Hunter.Feet.X, w.Hunter.Feet.Z)) return 0; return Easing.Smooth((8 - From(w.Hunter.Feet)) / 5) * Easing.Smooth((w.Hunter.Feet.Y - 20) / 6); }
    /// <summary>Metres from the rock, for trees and grass.</summary>
    public static float From(Vector3 p) { if (!Close(p.X, p.Z)) return 99; float best = Beside(p.X, p.Z).Off - Tongue; foreach (var s in Stones) best = MathF.Min(best, MathF.Sqrt((p.X - s.X) * (p.X - s.X) + (p.Z - s.Z) * (p.Z - s.Z)) - s.Wide - .5f); return best; }

    // ---------------------------------------------------------------- what lies on the last one

    private static Vector3 Lies(int k) { var (y, x) = SinCos(.7f + k * .82f); return On(2) + new Vector3(x * 1.55f, .04f, y * 1.55f); }
    private static string Paper(ProjectGame w, int k) => k switch
    {
        0 => "“Ask me again tomorrow.” The letters are large, and one of them is the wrong way round. It was a child.",
        1 => "“No.” Nothing else. The paper has been folded and opened so often that it is soft as cloth.",
        2 => "Nothing is written on this one. Somebody has set a bowl of tea down on it, and gone home.",
        _ => Hands.Given(w, "leap") ? "The ink is still fresh, and it is his own hand. “You are right.” Under it, smaller: “I had to write it down, or I would have argued.”" : w.Fact("hunt.tengu") == "killed" ? "The fourth stone lies ready, and no paper is under it. He was sure that somebody would come." : "The fourth paper is only half full. “What moves,” it says, and then a line that runs off the edge."
    };
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (Far(w.Hunter.Feet, On(2)) > 6 || w.Hunter.Feet.Y < Stones[2].Top - 1.5f) yield break;
        for (int k = 0; k < 4; k++) { int me = k; yield return new("windstones." + k, Lies(k) + new Vector3(0, .12f, 0), k == 3 ? "Look under the last stone" : "Read what is under the stone", g => { g.Facts["windstones." + me] = "1"; g.Facts["windstones"] = me.ToString(); g.Cue("paper", Lies(me), .7f); g.Tell(Paper(g, me), 420); if (g.Facts.ContainsKey("windstones.0") && g.Facts.ContainsKey("windstones.1") && g.Facts.ContainsKey("windstones.2") && g.Facts.ContainsKey("windstones.3")) g.Facts["windstones.all"] = "1"; }) { Reach = 1.9f }; }
    }

    // ---------------------------------------------------------------- the picture

    private static float Dice(int k, uint row) => Maker.Dice(k, 3310 + row);
    private static readonly Look Rock = new("granite", new Wear(.55f, .35f, .42f) { Uneven = 1, Relief = 1.3f, Tint = new(.44f, .44f, .42f, .55f) }, 1, true), Pale = new("granite", new Wear(.50f, .30f, .20f) { Uneven = 1, Relief = 1.2f, Tint = new(.58f, .57f, .53f, .5f) }, 1, true);

    /// <summary>The land under it is a plain cone. Layers of split rock stand round it: thin ones where the rain has got in, tall ones that split from top to bottom, and some hang over. All of them lean the way they were once laid down.</summary>
    private static void Clad(Maker m, Maker plants, Stone s, int seed)
    {
        float y = s.Top - .25f; int id = seed * 1000; for (int row = 0; row < 44; row++)
        {
            float thick = Dice(id + row, 1), h = (thick < .30f ? .35f + .4f * Dice(id + row, 2) : thick < .8f ? .9f + .9f * Dice(id + row, 2) : 2.0f + 1.3f * Dice(id + row, 2)) * (1 + row * .02f), mid = y - h / 2, r = s.Wide + (s.Top - mid) / s.Steep; int many = (int)(MathF.Tau * r / (thick < .3f ? 1.9f : 1.0f + .9f * Dice(id + row, 3))) + 1; bool any = false; float back = thick < .3f ? -.22f : .25f * Dice(id + row, 15);
            for (int k = 0; k < many; k++)
            {
                int me = id + row * 40 + k; float a = (k + .5f * Dice(id + row, 4) + .5f * (Dice(me, 5) - .5f)) / many * MathF.Tau; var (sin, cos) = MathF.SinCos(a); var out_ = new Vector3(cos, 0, sin); var on = new Vector3(s.X + cos * r, 0, s.Z + sin * r); float land = Under(on.X + cos * 1.2f, on.Z + sin * 1.2f); if (mid + h < land) continue; any = true;
                // Bulges and hollows as high as a man go across the layers.
                float mass = SeededNoise.Value(new Vector2(a * 1.6f + seed * 7, y / 3.6f), 3340), forth = .20f + back + .55f * Dice(me, 6) * Dice(me, 7) - Rough(on.X, on.Z) * .5f + 1.5f * MathF.Max(0, mass - .48f) * MathF.Min(1, row / 2f), slip = (Dice(me, 16) - .5f) * h * .45f; var along = new Vector3(-sin, 0, cos);
                var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitX, .17f) * Quaternion.CreateFromAxisAngle(out_, .10f * (Dice(me, 8) - .5f)) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, .6f * (Dice(me, 9) - .5f)) * Quaternion.CreateFromAxisAngle(along, .22f * (Dice(me, 10) - .5f)); float lean = -.17f * sin * r;
                float wide = MathF.Tau * r / many * (.58f + .30f * Dice(me, 11)), tall = h * (.56f + .5f * Dice(me, 12)); var at = new Vector3(on.X, MathF.Min(mid + slip + lean, s.Top + .06f - tall * 1.02f), on.Z) - Middle; Chasm.Block(m, Dice(me, 13) < .22f ? Pale : Rock, at - out_ * (.9f - forth), Vector3.Transform(along, turn), Vector3.Transform(Vector3.UnitY, turn), Vector3.Transform(out_, turn), new(wide, tall, 1.0f), me, Vector3.One * (.70f + .5f * Dice(me, 14)) * (1 + .25f * (mass - .5f)));
                if (forth > .62f && Dice(me, 17) < .5f || Dice(me, 17) < .05f) Chasm.Fern(plants, at + new Vector3(0, tall * .95f, 0) + out_ * (forth * .5f), out_, .30f + .45f * Dice(me, 18), me);
            }
            y -= h; if (!any) break;
        }
    }
    /// <summary>A pine that the wind has bent all its life, no higher than a man, with its needles in flat cushions.</summary>
    private static void Pine(Maker m, Maker fine, Vector3 at, Vector3 way, int seed)
    {
        var side = Right(way); Vector3 On(float t) => at + way * (1.9f * t * t + .15f * MathF.Sin(t * 5)) + side * (.22f * MathF.Sin(t * 7 + seed)) + new Vector3(0, 1.75f * t - .25f * t * t - .15f, 0);
        m.Tube(Looks.Damp, [.. Enumerable.Range(0, 15).Select(i => On(i / 14f))], t => .115f * (1 - .75f * t) * (1 + .15f * MathF.Sin(t * 40)), new(.95f, .72f, .58f), 9);
        for (int b = 0; b < 9; b++)
        {
            float t = .42f + .60f * b / 8f; var from = On(MathF.Min(1, t)); float a = b * 2.4f + seed; var reach = way * (.30f + .55f * Dice(seed + b, 41)) + side * (.75f * MathF.Sin(a)) + new Vector3(0, .06f + .12f * Dice(seed + b, 42), 0); var end = from + reach * (b == 8 ? .3f : .95f); m.Tube(Looks.Damp, [from, Vector3.Lerp(from, end, .5f) - new Vector3(0, .05f, 0), end], u => .034f * (1 - .7f * u), new(.95f, .72f, .58f), 6);
            for (int k = 0; k < (m.Coarse ? 14 : 46); k++)
            {
                int me = seed * 77 + b * 60 + k; float r = .44f * MathF.Sqrt(Dice(me, 43)), c = MathF.Tau * Dice(me, 44); var tuft = end + new Vector3(MathF.Cos(c) * r, .10f * (1 - r * 2) + .05f * Dice(me, 45), MathF.Sin(c) * r); var tone = Vector3.Lerp(new(.10f, .17f, .07f), new(.22f, .30f, .10f), Dice(me, 46));
                for (int n = 0; n < (m.Coarse ? 4 : 12); n++) { float q = n * 2.4f + Dice(me, 47) * 6, up = .35f + .65f * Dice(me + n * 13, 48); var needle = Vector3.Normalize(new Vector3(MathF.Cos(q), up, MathF.Sin(q)) + way * .35f); fine.Stalk(Needles, tuft, tuft + needle * (.075f + .045f * Dice(me + n, 49)), m.Coarse ? .014f : .0035f, tone); }
            }
        }
    }
    private static readonly Look Needles = new("canvas", new Wear(.05f, 0) { Uneven = .4f, Both = true, Thin = new(.10f, .16f, .03f) });
    /// <summary>The land beside a pillar, without the pillar.</summary>
    private static float Under(float x, float z) { float low = Ground.Height(x, z); for (int i = 1; i < 3; i++) low = MathF.Min(low, Ground.Height(x + i * 1.5f * MathF.Sign(x - Middle.X), z)); return low - 1; }
    /// <summary>The flat top: two or three slabs that broke along the same layer.</summary>
    private static void Top(Maker m, Stone s, int seed)
    {
        for (int k = 0; k < 7; k++)
        {
            int me = seed * 100 + k; float a = k * MathF.Tau / 6 + Dice(me, 21), r = k == 6 ? 0 : s.Wide * .62f; var at = new Vector3(s.X + MathF.Cos(a) * r, s.Top - .30f + .05f * Dice(me, 22), s.Z + MathF.Sin(a) * r) - Middle; var turn = Quaternion.CreateFromYawPitchRoll(a + Dice(me, 23), .04f * (Dice(me, 24) - .5f), .04f * (Dice(me, 25) - .5f));
            Chasm.Block(m, k % 3 == 0 ? Pale : Rock, at, Vector3.Transform(Vector3.UnitX, turn), Vector3.Transform(-Vector3.UnitZ, turn), Vector3.Transform(Vector3.UnitY, turn), new(s.Wide * .55f, s.Wide * .50f, .34f), me, Vector3.One * (.85f + .25f * Dice(me, 26)));
        }
    }

    private static readonly House Body = new("windstones", (m, fine, _) =>
    {
        for (int i = 0; i < Stones.Length; i++) { Clad(m, fine, Stones[i], i + 1); Top(m, Stones[i], i + 1); Pole(fine, On(i) - Middle + Post(i), i); }
        var leans = Unit(Flat(LongWind.Home.At - Middle)); foreach (int i in (int[])[0, 2, 3]) Pine(m, m, On(i) - Middle + Right(leans) * (Stones[i].Wide * (i == 2 ? -.86f : .86f)) - leans * .3f, Vector3.Normalize(leans + Right(leans) * (i == 2 ? -.5f : .5f)), 11 + i);
        // The tongue at the rim: the same rock, in layers, broken off at its end.
        for (int k = 0; k < 46; k++) { float t = .25f + .78f * Dice(k, 31), side = k % 3 == 2 ? 0 : k % 3 * 2 - 1; var along = Unit(Flat(Tip - Root)); var out_ = side == 0 ? along : Right(along) * side; if (side == 0) t = 1; float down = 5.5f * Dice(k, 32) * t; var at = Mix(Root, Tip, MathF.Min(1, t)) + out_ * (Tongue - .7f + down * .10f) + (side == 0 ? Right(along) * (3.4f * (Dice(k, 33) - .5f)) : default) - new Vector3(0, .45f + down, 0); var turn = Quaternion.CreateFromAxisAngle(out_, .2f * (Dice(k, 34) - .5f)); Chasm.Block(m, k % 4 == 0 ? Pale : Rock, at - Middle, Vector3.Transform(Vector3.Normalize(Vector3.Cross(Vector3.UnitY, out_)), turn), Vector3.Transform(Vector3.UnitY, turn), out_, new(.7f + .7f * Dice(k, 35), .4f + .5f * Dice(k, 36), .8f), 7000 + k, Vector3.One * (.8f + .35f * Dice(k, 37))); }
        // Where he sat: a cushion, flat in the middle, and the papers under their stones.
        fine.Box(Looks.Dyed, new(.62f, .09f, .58f), new Vector3(-.3f, .05f, -.5f), new(.62f, .34f, .20f), .04f);
        for (int k = 0; k < 4; k++) { var at = Lies(k) - Middle; var turn = new Vector3(MathF.Cos(k * 1.9f), 0, MathF.Sin(k * 1.9f)); if (k < 3) fine.Flat(Looks.Paper, at - turn * .13f - Right(turn) * .09f, turn * .26f, Right(turn) * .18f, Vector3.UnitY, new(.92f, .84f, .66f), 6, 4, .004f); fine.Stone(Looks.Field, at + new Vector3(0, .035f, 0), new(.11f, .08f, .10f), k * 7, .8f, null, 14); }
    }, 34) { Plain = 90, Casts = 0b0011 };
    private static Vector3 Post(int i) => i == 2 ? new(-1.9f, 0, -1.5f) : new Vector3(-.7f, 0, .9f) * (Stones[i].Wide / 2.2f);
    private static void Pole(Maker m, Vector3 at, int k) { m.Log(Looks.Damp, at - new Vector3(0, .4f, 0), at + new Vector3(.10f, 2.05f, .05f), .045f, .030f, default, new(1.1f, 1.05f, 1), .03f, 8); for (int s = 0; s < 5; s++) { float a = s * 1.26f + k; m.Stone(Looks.Field, at + new Vector3(.17f * MathF.Cos(a), .05f, .17f * MathF.Sin(a)), new(.15f, .13f, .13f), s + k * 9, .7f, null, 12); } }

    private static readonly House Cloth = new("windstones-cloth", (m, _, _) => m.Sheet(Looks.Silk, (u, v) => new(u * 1.25f, -v * .20f * (1 - .25f * u) - .22f * u * u, .055f * MathF.Sin(u * 7) * u), 26, 5, Vector3.UnitZ, (u, v) => new(u * 2, v * .3f), (u, _) => new(.95f, .22f + .1f * u, .12f, 1)), 2);
    public static bool Beside() => Body.Beside();
    public static IEnumerable<Action> Parts() { for (int i = 0; i < 4; i++) yield return () => Body.Ahead(); yield return () => Cloth.Ahead(); }
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        Body.Draw(canvas, Matrix4x4.CreateTranslation(Middle)); if (Vector3.Distance(canvas.Eye, Middle) > 130) return;
        // The wind goes the way the woods lean, and never lies still up here, until the abbot is gone.
        float still = w.Fact("hunt.tengu") == "killed" ? .12f : 1, t = canvas.Time; var blows = LongWind.Blows(w); float heads = MathF.Atan2(-blows.Z, blows.X);
        for (int i = 0; i < Stones.Length; i++) { var at = On(i) + Post(i) + new Vector3(.10f, 2.0f, .05f); float gust = MathF.Sin(t * 1.3f + i * 2) * .5f + MathF.Sin(t * 3.7f + i) * .25f; Cloth.Draw(canvas, Matrix4x4.CreateRotationX(.5f * gust * still) * Matrix4x4.CreateRotationZ(-1.35f * (1 - still) + .18f * MathF.Sin(t * 5.3f + i * 3) * still) * Matrix4x4.CreateRotationY(heads + .30f * gust * still) * Matrix4x4.CreateTranslation(at)); }
    }
    public static (Vector3, double) Stage(ProjectGame w, string[] words)
    {
        string how = words.Contains("taken") ? "taken" : words.Contains("bound") ? "bound" : words.Contains("none") ? "" : "given"; if (how != "") { w.Facts["hands.leap"] = how; if (!words.Contains("goes")) w.Facts["hunt.tengu"] = how == "given" ? "settled" : how == "taken" ? "killed" : "bound"; }
        int on = words.Contains("first") ? 0 : words.Contains("last") ? 2 : -1; var at = on < 0 ? Mix(Root, Tip, words.Contains("tip") ? .95f : 0) : On(on); var to = (on < 0 ? On(0) : On(on + 1)) - at; return (at, Math.Atan2(-to.X, -to.Z));
    }
}
