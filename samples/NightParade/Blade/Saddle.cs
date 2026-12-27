using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>
/// The saddle in the wind, north of the shut gate (briefs/hands.md). While the gate was shut, those who had waited at the seven fires went over here by night. In the narrowest part a man still stands behind a tall shield, frozen, against the wind,
/// and in his lee the snow has kept the tracks of all who went past behind him. The wind comes in gusts, and each of them throws one back who does not hold it with the guard of the lord (<see cref="Hunter.Gust"/>).
/// Whoever stands before him for three of them lets him go. Then it is still up here.
/// Facts: "saddle" = one has met the wind, "saddle.stood" = how many gusts one has stood before him, "saddle.end" = "held".
/// </summary>
internal static class Saddle
{
    // ---------------------------------------------------------------- the land

    /// <summary>One metre of the way: where, how high, how wide it is to each side, and how high the rock stands beside it.</summary>
    private readonly record struct Bit(Vector2 At, float Floor, float Half, float Rock);
    private static readonly Curve Way = Curve.Through([new(-866, 0, -506.5f), new(-884, 0, -511.5f), new(-900, 0, -514), new(-917, 0, -511.5f), new(-935, 0, -503)]);
    public static readonly float Long = Way.Length; public const float Stands = 34.6f; private const float East = 15, West = 51;
    private static float Smooth(float a, float b, float x) => Easing.Smooth(Math.Clamp((x - a) / (b - a), 0, 1));
    private static readonly Bit[] Bits = [.. Enumerable.Range(0, (int)Long + 1).Select(i =>
    {
        float s = i, floor = 38.2f - .5f * Smooth(8, 20, s) - 1.0f * Smooth(24, 38, s) - 3.2f * Smooth(38, 54, s) - 4.2f * Smooth(52, 70, s); var at = Way.At(MathF.Min(s, Long)).Position; float near = (s - Stands) / 3.4f;
        return new Bit(new(at.X, at.Z), floor, 2.15f - .75f * MathF.Exp(-near * near) + .8f * Smooth(46, 54, s) + .5f * (1 - Smooth(12, 20, s)), (5.6f + 2.2f * SeededNoise.Value(new Vector2(s / 5, 0), 3501)) * Smooth(9, 27, s) * (1 - Smooth(44, 53, s)));
    })];
    public static Vector3 On(float s, float side = 0, float up = 0) { var (at, way) = Line(s); return Ground.On(new Vector3(at.X - way.Y * side, 0, at.Y + way.X * side), up); }
    private static (Vector2 At, Vector2 Way) Line(float s) { s = Math.Clamp(s, 0, Bits.Length - 1.001f); int i = (int)s; var a = Bits[i].At; var b = Bits[i + 1].At; return (Vector2.Lerp(a, b, s - i), Vector2.Normalize(b - a)); }
    /// <summary>To the west, the way that all of them went.</summary>
    public static Vector3 Ahead(float s) { var (_, way) = Line(s); return new(way.X, 0, way.Y); }
    private static bool Close(float x, float z) => x is > -950 and < -852 && z is > -532 and < -490;
    /// <summary>How far along it a point is, and how far to the side: north of it is plus.</summary>
    public static (float S, float Side) Along(float x, float z)
    {
        int best = 0; float least = 1e9f; for (int i = 0; i < Bits.Length; i++) { float dx = x - Bits[i].At.X, dz = z - Bits[i].At.Y, d = dx * dx + dz * dz; if (d < least) (least, best) = (d, i); }
        var a = Bits[Math.Max(0, best - 1)].At; var b = Bits[Math.Min(Bits.Length - 1, best + 1)].At; var way = b - a; float l = way.Length(); way /= l; float t = (x - a.X) * way.X + (z - a.Y) * way.Y; return (Math.Max(0, best - 1) + t, -(x - a.X) * way.Y + (z - a.Y) * way.X);
    }
    private static Bit At(float s) { s = Math.Clamp(s, 0, Bits.Length - 1.001f); int i = (int)s; float t = s - i; var a = Bits[i]; var b = Bits[i + 1]; return new(Vector2.Lerp(a.At, b.At, t), Mix(a.Floor, b.Floor, t), Mix(a.Half, b.Half, t), Mix(a.Rock, b.Rock, t)); }
    /// <summary>A groove between two walls of rock. Beside them the land goes on as it was.</summary>
    public static float Dig(float x, float z, float land)
    {
        if (!Close(x, z)) return land; var (s, side) = Along(x, z); if (s < -1 || s > Long + 1) return land; float off = MathF.Abs(side); if (off > 17) return land; var bit = At(s); float ends = Smooth(0, 12, s) * (1 - Smooth(Long - 14, Long - 1, s));
        float rough = SeededNoise.Value(new Vector2(x / 1.7f, z / 1.7f), 3502) - .5f, wall = bit.Floor + bit.Rock * Smooth(bit.Half + .8f, bit.Half + 2.2f, off) + rough * MathF.Min(1, bit.Rock) * .9f * Smooth(bit.Half + 1.4f, bit.Half + 2.4f, off);
        float up = off < bit.Half + 3.6f ? wall : wall - (off - bit.Half - 3.6f) * 1.9f; bool inside = off < bit.Half + 2.0f; float to = inside ? up : MathF.Max(land, up); return Mix(land, to, ends);
    }
    /// <summary>Metres from the groove and its rock, for trees.</summary>
    public static bool Open(Vector3 p) { if (!Close(p.X, p.Z)) return false; var (s, side) = Along(p.X, p.Z); return s > 0 && s < Long && MathF.Abs(side) < At(s).Half + 4.5f; }
    public static bool Bare(Vector3 p) { if (!Close(p.X, p.Z)) return false; var (s, side) = Along(p.X, p.Z); return s > 0 && s < Long && MathF.Abs(side) < At(s).Half + 1; }
    public static Vector3 Middle { get; } = new(-900, 37, -514);
    /// <summary>He is one, and so are the slabs on both sides, which stand a little before the land rises.</summary>
    public static void Solids(Plan plan)
    {
        for (int side = -1; side <= 1; side += 2) for (float s = 13; s < 51; s += 1.6f) { var bit = At(s); if (bit.Rock < .9f) continue; var (at, way) = Line(s); float off = (bit.Half + .75f) * side; plan.Box(new(at.X - way.Y * off, bit.Floor - .3f, at.Y + way.X * off), new(1.5f, 3.4f, 2.0f), MathF.Atan2(way.X, way.Y), default); }
        plan.Post(new(Bits[(int)Stands].At.X, Bits[(int)Stands].Floor, Bits[(int)Stands].At.Y), .34f, 1.8f);
    }

    // ---------------------------------------------------------------- the wind

    /// <summary>Behind him it is still.</summary>
    private const float Lee = 7.2f, Still = Stands - Lee, Before_ = Stands + 6;
    public const int Every = 290, Narrow = 215, Gathers = 66, Takes = 22;
    private sealed class Now { public int Ticks, Fell, Since = 999; public float Blows, Was; public bool Held; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new()); public static void Forget(ProjectGame w) => Games.Remove(w);
    /// <summary>Where one stands to take the wind from him.</summary>
    public static Vector3 Front => On(Stands + 2.6f, 0, 0);
    public static bool Held(ProjectGame w) => w.Fact("saddle.end") == "held";
    private static int Stood(ProjectGame w) => int.TryParse(w.Fact("saddle.stood"), out int n) ? n : 0;
    /// <summary>How much of the storm there is, from 0 to 1.</summary>
    public static float Blows(ProjectGame w) => Games.TryGetValue(w, out var n) ? n.Blows : 0;
    /// <summary>Whether the wind gathers itself now, and in how many ticks it is there. For the tests.</summary>
    public static int Comes(ProjectGame w) => Games.TryGetValue(w, out var n) && n.Ticks > 0 ? n.Ticks : 999;

    public static void Tick(ProjectGame w)
    {
        var n = Of(w); var h = w.Hunter; n.Was = n.Blows; n.Since++; var (s, side) = Close(h.Feet.X, h.Feet.Z) ? Along(h.Feet.X, h.Feet.Z) : (-9, 99); bool within = MathF.Abs(side) < 4 && h.Feet.Y < At(s).Floor + 2.5f && s is > East and < West;
        bool lee = !n.Held && s is > Still and < Stands, blown = within && !lee && !Held(w); float wants = 0;
        if (Held(w)) { if (n.Fell < 900) Falls(w, n); }
        else if (blown)
        {
            bool narrow = s > Stands && s < Before_; if (n.Ticks <= 0) n.Ticks = narrow && n.Since < 900 ? Narrow : Every; n.Ticks--; wants = n.Ticks < Gathers ? .30f + .55f * (1 - n.Ticks / (float)Gathers) : .30f; var from = Ahead(s);
            // It stands against whoever walks, all the time, and then it takes a breath.
            if (!h.Guarding && h.Act is not (Act.Thrown or Act.Down)) h.Feet = Ground.Walk(h.Feet, Scale(from, -.0125f), .34f);
            if (n.Ticks == Gathers) w.Cue("saddle-gathers", h.Eyes + Scale(from, 9), 1); if (n.Ticks == Gathers && Hands.Has(w, "guard")) w.Once("[guard] Stand against it", 150);
            if (n.Ticks == 0)
            {
                wants = 1; n.Blows = 1; w.Facts["saddle"] = "met"; w.Cue("saddle-gust", h.Eyes + Scale(from, 2), 1); bool stands = h.Gust(from, s > Stands ? 7.5f : 4.6f);
                if (!stands) { if (w.Fact("saddle.thrown") == "") w.Tell(Hands.Has(w, "guard") ? "It has taken your feet away." : "It has taken your feet away. One would have to stand against it as against a blow, and no guard of yours holds that much.", 380); w.Facts["saddle.thrown"] = "1"; }
                else if (narrow) { int many = Stood(w) + 1; w.Facts["saddle.stood"] = $"{many}"; n.Since = 0; if (many == 1) w.Tell("Behind you the board has stopped shaking.", 260); if (many >= 3) { w.Facts["saddle.end"] = "held"; n.Held = false; n.Fell = 0; } }
            }
        }
        else { n.Ticks = MathF.Abs(side) < 12 && s is > -10 and < 80 ? Math.Max(n.Ticks, Every / 2) : 0; wants = lee && within ? 0 : MathF.Abs(side) < 5 && s is > 8 and < 60 && !Held(w) ? .12f : 0; }
        n.Blows += Math.Clamp(wants - n.Blows, lee ? -.05f : -.018f, .05f);
    }
    /// <summary>He has held it for so long that he does not notice at once.</summary>
    private static void Falls(ProjectGame w, Now n)
    {
        n.Fell++; var at = On(Stands, 0, .8f); switch (n.Fell)
        {
            case 90: w.Tell("The wind has gone down.", 240); break; case Tips: w.Cue("saddle-board", at, .5f); break; case Tips + 34: w.Cue("thud", at, 1.1f); w.Quake(at, .3f); break;
            case Sinks: w.Cue("saddle-sinks", at, 1); break; case Sinks + 200: w.Cue("breath", at, .5f); break;
        }
    }
    private const int Tips = 210, Sinks = 330, Lies = 520;

    // ---------------------------------------------------------------- what one sees there

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (Far(w.Hunter.Feet, On(Stands)) > 9) yield break; bool gone = Held(w); if (gone && Of(w).Fell is > 0 and < Lies) yield break;
        yield return new("saddle.tracks", On(Stands - 3.4f, 0, .1f), "Look at the snow", g => { g.Facts["saddle.tracks"] = "1"; g.Tell("Feet, and all of them go the same way. Some are no longer than your hand.", 340); }) { Reach = 2.4f };
        if (!gone) yield return new("saddle.back", On(Stands - .25f, .1f, 1.0f), "Look at his back", g => { g.Facts["saddle.back"] = "1"; g.Tell("As high as his belt the snow on his back is pressed flat, by hands. By many hands, one after the other.", 380); }) { Reach = 2.0f };
        else yield return new("saddle.hat", On(Stands, 0, .45f), "Look at the hat", g => { g.Facts["saddle.hat"] = "1"; g.Tell("Straw, with a band of blue cloth. You have seen one like it, not far from here.", 340); }) { Reach = 2.2f };
        yield return new("saddle.board", On(Stands + 1.0f, gone ? .1f : -.45f, gone ? .15f : 1.1f), "Look at the shield", g => { g.Facts["saddle.board"] = "1"; g.Tell(gone ? "On the inside two places are worn smooth, where the hands were." : "The wind has polished the wood. The grain stands out like the veins of a hand.", 340); }) { Reach = 2.0f };
    }

    // ---------------------------------------------------------------- the picture

    private static float Dice(int k, uint row) => Maker.Dice(k, 3510 + row);
    private static readonly Look Rock = new("granite", new Wear(.45f, .30f, .10f) { Uneven = 1, Relief = 1.3f, Tint = new(.34f, .355f, .38f, .55f) }, 1, true), Board = new("cedar", new Wear(.65f, .45f, .05f) { Uneven = .9f, Relief = 1.6f, Tint = new(.42f, .39f, .35f, .6f) });
    private static Vector3 Own(float s, float side, float up, bool low = false) { var p = On(s, side, up) - Middle; return low ? p with { Y = MathF.Min(p.Y, At(s).Floor + .08f + up - Middle.Y) } : p; }
    private static readonly House Walls = new("saddle-walls", (m, fine, _) =>
    {
        // Few great slabs that stand on their edges, as the mountain broke them. No two are as wide or as high as each other, and all of them lean the way the wind goes. Behind each gap a higher one looks through, and broken pieces lie at the foot.
        void Slab(int id, int side, float s, float wide, float high, float back, float low)
        {
            var bit = At(s); if (bit.Rock < .9f) return; var ahead = Ahead(s); var out_ = new Vector3(-ahead.Z, 0, ahead.X) * -side; float deep = .8f + .3f * Dice(id, 4), off = bit.Half + deep - .06f + back + .30f * Dice(id, 5); var (at, way) = Line(s);
            var lean = Quaternion.CreateFromAxisAngle(out_, -side * (.20f + .22f * (Dice(id, 2) - .5f))) * Quaternion.CreateFromAxisAngle(ahead, side * .09f * (Dice(id, 3) - .1f)); high = MathF.Max(.5f, high * bit.Rock); var p = new Vector3(at.X - way.Y * off * side, bit.Floor - low + high / 2, at.Y + way.X * off * side) - Middle;
            Chasm.Block(m, Rock, p, Vector3.Transform(ahead, lean), Vector3.Transform(Vector3.UnitY, lean), Vector3.Transform(out_, lean), new(wide, (high + low) / 2, deep), id, Vector3.One * (.75f + .6f * Dice(id, 9)));
        }
        for (int side = -1; side <= 1; side += 2)
        {
            int id = 4000 + (side + 1) * 500; for (float s = 12.5f; s < 52; id += 4)
            {
                // Two narrow ones, then a broad one.
                float wide = id / 4 % 3 == 0 ? 1.7f + .5f * Dice(id, 1) : .75f + .45f * Dice(id, 1), high = .62f + .55f * Dice(id, 8); s += wide; Slab(id, side, s, wide * 1.12f, high, 0, .5f); Slab(id + 1, side, s + wide, wide * 1.15f, high + .28f, 1.0f, .3f);
                if (Dice(id, 10) > .5f) Slab(id + 2, side, s + wide * .6f, .45f + .3f * Dice(id, 11), .17f, -.15f, .3f); s += wide;
            }
        }
    }, 30) { Plain = 90, Casts = 0b0111 };

    /// <summary>He stands here, looks along Z, and leans against the board. His feet are at the origin.</summary>
    private static readonly House Man = new("saddle-man", (m, fine, _) =>
    {
        var lean = Matrix4x4.CreateRotationX(.17f); m.At = lean; fine.At = lean; Pass.Forty.One(m, fine, -1);
        foreach (int s in (int[])[-1, 1]) { var arm = Curve.Through([new(s * .17f, 1.21f, .02f), new(s * .27f, 1.08f, .17f), new(s * .24f, 1.13f, .33f), new(s * .20f, 1.17f, .43f)]); m.Tube(Looks.Indigo, [.. Enumerable.Range(0, 9).Select(i => arm.At(arm.Length * i / 8f).Position)], t => .064f - .018f * t, new Vector3(.8f), 9); m.Stone(Looks.Hemp, new(s * .20f, 1.17f, .45f), new(.09f, .10f, .10f), 1, .2f, new(.45f, .40f, .34f)); }
        m.At = fine.At = Matrix4x4.Identity;
    }, 6) { Plain = 60, Casts = 0b0011 };
    /// <summary>A shield as they stand in rows before archers: three planks, two bars, and a leg that folds. Its foot is at the origin, and it leans back against him.</summary>
    private static readonly House Shield = new("saddle-shield", (m, fine, _) =>
    {
        for (int i = 0; i < 3; i++) m.Box(Board, new(.335f, 1.78f - .05f * (i % 2), .035f), new Vector3((i - 1) * .342f, .89f, 0), new Vector3(.85f + .25f * Dice(i, 20)), .006f);
        foreach (float y in (float[])[.42f, 1.24f]) m.Box(Board, new(1.0f, .07f, .045f), new Vector3(0, y, -.04f), new(.7f), .006f);
        foreach (int s in (int[])[-1, 1]) for (int k = 0; k < 2; k++) fine.Lash(Looks.Rope, new(s * .20f, k == 0 ? .42f : 1.24f, -.045f), Vector3.UnitX, .045f, .007f, 4);
        foreach (int s in (int[])[-1, 1]) fine.Cord(Looks.Rope, .010f, new Vector3(s * .20f, 1.24f, -.07f), new Vector3(s * .22f, 1.12f, -.13f), new Vector3(s * .20f, 1.00f, -.05f));
        for (int i = 0; i < 9; i++) fine.Stone(Looks.Iron, new((i % 3 - 1) * .342f + .1f * (Dice(i, 21) - .5f), .42f + .82f * (i / 3 % 2), .02f), new(.022f, .022f, .012f), i, .2f, null, 8);
    }, 5) { Plain = 60, Casts = 0b0011 };
    private static readonly House Hat = new("saddle-hat", (m, _, _) => { m.At = Matrix4x4.CreateScale(1.12f) * Matrix4x4.CreateRotationX(-MathF.PI / 2); Things.Hat(m); m.At = Matrix4x4.Identity; }, 4) { Plain = 45 };

    /// <summary>The floor in his lee, with the feet in it, and what the wind has laid against the other side of the board.</summary>
    private static readonly Lazy<(Mesh Floor, Mesh Bank, Mesh Mound)> Snows = new(() =>
    {
        var feet = new List<(float S, float Side, float Long, float Deep)>(); for (int i = 0; i < 26; i++) { bool small = i % 3 == 1; float step = small ? .30f : .52f, lane = .95f * (Dice(i, 30) - .5f) - .10f, s = Stands - Lee + step * Dice(i, 31); for (int k = 0; s < Stands - .35f; k++, s += step * (.9f + .2f * Dice(i * 40 + k, 32))) feet.Add((s, lane + (k % 2 == 0 ? .08f : -.08f) + .05f * MathF.Sin(k * .4f + i) + .75f * Smooth(Stands - 2.2f, Stands - .4f, s) * (lane > 0 ? 1 : .55f), small ? .15f : .25f, small ? .045f : .065f)); }
        float Print(float s, float side) { float d = 0; foreach (var f in feet) { float a = (s - f.S) / (f.Long * .5f), b = (side - f.Side) / (f.Long * .20f), r = a * a + b * b; if (r < 2.4f) d = MathF.Max(d, f.Deep * (1 - Smooth(.55f, 1.3f, r))); } return d; }
        static float Rim(float v) => .14f * MathF.Pow(MathF.Abs(v * 2 - 1), 4);
        var floor = new Pass.Snow(); floor.Sheet(210, 96, (u, v) => { float s = Stands - Lee + (Lee - .1f) * u, half = At(s).Half + .7f, side = (v * 2 - 1) * half, edge = MathF.Min(1, MathF.Min(u, 1 - u) * 14); return Own(s, side, .04f + .05f * edge + Rim(v) - Print(s, side), true); }, (u, v) => { float s = Stands - Lee + (Lee - .1f) * u, d = Print(s, (v * 2 - 1) * (At(s).Half + .7f)); return new(0, d > .02f ? .8f : 0, d > .02f ? 1 : 0, 1 - 4 * d); });
        var bank = new Pass.Snow(); bank.Sheet(34, 16, (u, v) => { float a = u * MathF.PI, r = 1 - v, tall = .85f * MathF.Pow(1 - r, 1.4f) * (.8f + .35f * SeededNoise.Value(new Vector2(u * 5, v * 2), 3511)); return new Vector3(MathF.Cos(a) * (.62f + .45f * r), tall - .05f, .52f + .06f + MathF.Sin(a) * 1.35f * r); });
        var mound = new Pass.Snow(); mound.Sheet(28, 12, (u, v) => { float a = u * MathF.Tau, r = v * (.62f + .10f * SeededNoise.Value(new Vector2(MathF.Cos(a) * 2, MathF.Sin(a) * 2), 3512)); return new(MathF.Sin(a) * r, .42f * MathF.Pow(MathF.Cos(v * MathF.PI / 2), 1.3f) - .04f, MathF.Cos(a) * r * 1.25f); });
        // Before and behind that, the snow that the wind has swept, in long low ribs across the way.
        // Out in the open it ends in a ragged line under the snow of the land, and is as blue there as that is.
        void Swept(float from, float to)
        {
            float Open(float s, float side) => MathF.Min(1, (from < 20 ? s - from : to - s) / 5 + .5f * (SeededNoise.Value(new Vector2(s * .5f, side * .9f), 3514) - .5f));
            floor.Sheet((int)((to - from) * 3), 14, (u, v) => { float s = from + (to - from) * u, side = (v * 2 - 1) * (At(s).Half + .7f), open = Open(s, side); return Own(s, side, .03f + .05f * MathF.Pow(.5f + .5f * MathF.Sin(s * 3.1f + side * .8f + 2 * SeededNoise.Value(new Vector2(s, side), 3513)), 3) + Rim(v) * open - .22f * (1 - Smooth(0, .6f, open)), true); },
                (u, v) => { float s = from + (to - from) * u; return new(0, .30f * (1 - Smooth(.2f, 1, Open(s, (v * 2 - 1) * (At(s).Half + .7f)))), 0, 1); });
        }
        Swept(13, Stands - Lee + .05f); Swept(Stands - .40f, 55); return (floor.Done(), bank.Done(), mound.Done());
    });
    private static ParticleEmitter? _flag, _streams;
    public static IEnumerable<Action> Parts() { for (int i = 0; i < 3; i++) yield return () => Walls.Ahead(); foreach (var h in (House[])[Man, Shield, Hat]) for (int i = 0; i < 2; i++) yield return () => h.Ahead(); yield return () => _ = Snows.Value; }
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        float far = Vector3.Distance(canvas.Eye, Middle); if (far > 420) return; var middle = Matrix4x4.CreateTranslation(Middle); Walls.Draw(canvas, middle); bool gone = Held(w); var n = Of(w); float t = gone ? n.Fell == 0 ? 9999 : n.Fell + canvas.Blend : 0; if (gone && n.Fell >= 900) t = 9999;
        // From the road one sees a flag of snow over the saddle, day and night, as long as he stands.
        if (!gone && far < 300) { var blows = -Ahead(20); (_flag ??= new(new ParticleEffect { Capacity = 130, Rate = 30, Lifetime = new(2.2f, 4.2f), Shape = ParticleShape.Box, ShapeSize = new(1.6f, .8f, 1.6f), Direction = Vector3.Normalize(blows + new Vector3(0, .16f, 0)), Spread = .16f, Speed = new(5, 9), Gravity = new(0, -.35f, 0), Drag = .25f, Size = new(1.1f, 2.2f), SizeCurve = new(.5f, 1.2f, 2.0f, 2.8f), Opacity = new(0, .16f, .09f, 0), StartColor = new(.86f, .90f, .96f), EndColor = new(.86f, .90f, .96f), Look = ParticleLook.Puff, Erosion = .75f, Billows = 2.2f, Translucency = 1, SoftDistance = .5f }, 3520, new Vector3(Bits[21].At.X, Bits[21].Floor + 4.6f, Bits[21].At.Y), 0)).Advance(canvas.Time); _flag.Draw(canvas.Scene); }
        if (far > 120) return; var ahead = Ahead(Stands); float yaw = MathF.Atan2(ahead.X, ahead.Z); var here = Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(On(Stands)); var still = new Instance(middle, Vector4.One);
        canvas.Scene.Batches.Add(new(Snows.Value.Floor, [still]) { StaticTransforms = true, Id = "saddle-floor", ShadowCascades = 0 });
        float shake = gone ? 0 : (.25f + n.Blows) * .012f * MathF.Sin(canvas.Time * 31) * MathF.Sin(canvas.Time * 7.3f), falls = Easing.InQuad(Math.Clamp((t - Tips) / 34f, 0, 1)), sinks = Easing.Smooth(Math.Clamp((t - Sinks) / 170f, 0, 1));
        Shield.Draw(canvas, Matrix4x4.CreateRotationX(-.02f + shake + (MathF.PI / 2 - .04f) * falls) * Matrix4x4.CreateTranslation(0, .02f + .16f * falls, .67f) * here);
        if (sinks < 1) Man.Draw(canvas, Matrix4x4.CreateRotationX(shake * .5f + .55f * sinks) * Matrix4x4.CreateTranslation(0, -1.32f * sinks, 0) * here);
        if (!gone || t < Tips) canvas.Scene.Batches.Add(new(Snows.Value.Bank, [new(here, Vector4.One)]) { Id = "saddle-bank", ShadowCascades = 1 });
        if (sinks > 0) { canvas.Scene.Batches.Add(new(Snows.Value.Mound, [new(Matrix4x4.CreateScale(.4f + .6f * sinks, MathF.Max(.02f, sinks), .4f + .6f * sinks) * here, Vector4.One)]) { Id = "saddle-mound", ShadowCascades = 1 }); if (sinks >= 1) Hat.Draw(canvas, Matrix4x4.CreateRotationZ(.16f) * Matrix4x4.CreateRotationX(.12f) * Matrix4x4.CreateTranslation(0, .33f, .05f) * here); }
        // What the wind carries through the groove: quick streaks close to the floor.
        if (n.Blows > .02f && far < 45) { (_streams ??= new(new ParticleEffect { Capacity = 700, Rate = 420, Lifetime = new(.35f, .8f), Shape = ParticleShape.Box, ShapeSize = new(9, 1.7f, 3), Direction = -Ahead(30), Spread = .10f, Speed = new(13, 24), Gravity = new(0, -.6f, 0), Drag = .05f, Size = new(.010f, .024f), Opacity = new(0, .85f, .8f, 0), StartColor = new(.85f, .9f, .97f), EndColor = new(.85f, .9f, .97f), Look = ParticleLook.Lit, Stretch = .035f }, 3521, canvas.Eye, 0)).Position = canvas.Eye + Ahead(30) * 5; _streams.Advance(canvas.Time); _streams.Draw(canvas.Scene); }
    }

    public static (Vector3, double) Stage(ProjectGame w, string[] words)
    {
        string how = words.Contains("taken") ? "taken" : words.Contains("bound") ? "bound" : words.Contains("none") ? "" : "given"; if (how != "") { w.Facts["hands.guard"] = how; if (!words.Contains("goes")) w.Facts["hunt.lord"] = how == "given" ? "settled" : how == "taken" ? "killed" : "bound"; }
        if (words.Contains("held")) { w.Facts["saddle.end"] = "held"; w.Facts["saddle.stood"] = "3"; Of(w).Fell = 900; } if (words.Contains("last")) w.Facts["saddle.stood"] = "2";
        float s = words.Contains("man") ? Stands - 4.2f : words.Contains("before") || words.Contains("last") ? Stands + 2.2f : words.Contains("west") ? 56 : words.Contains("road") ? -26 : 3; var at = On(MathF.Max(s, 0)); if (s < 0) at = Ground.On(new(-876, 0, -481)); var to = s > Stands ? s > 50 ? -Ahead(s) : Ahead(s) : s < 0 ? On(24) - at : Ahead(s); return (at, Math.Atan2(-to.X, -to.Z));
    }
}

/// <summary>Somebody who walks through the saddle from the east, holds each gust with the guard, and stands before the man until it is over. Then on to the west. With "careless" this one never raises it.</summary>
internal sealed class SaddleGuide(bool careless = false)
{
    public bool Through { get; private set; } public int Thrown { get; private set; } private bool _was;
    public PlayerCommand Press(ProjectGame w)
    {
        var h = w.Hunter; var (s, side) = Saddle.Along(h.Feet.X, h.Feet.Z); bool down = h.Act == Act.Thrown; if (down && !_was) Thrown++; _was = down; if (s > 58) Through = true; bool waits = !Saddle.Held(w) && s > Saddle.Stands + 2; int soon = Saddle.Comes(w);
        float to = s > Saddle.Stands - 2.5f && s < Saddle.Stands + 1.2f ? .85f : 0; var goal = Saddle.On(MathF.Min(s + 1.6f, Saddle.Long - 1), to); var way = goal - h.Eyes; if (waits) way = Saddle.Ahead(s); double yaw = Math.IEEERemainder(Math.Atan2(-way.X, -way.Z) - h.Yaw, Math.Tau);
        bool guards = !careless && soon < 26 && (s < Saddle.Stands - 7.2f || s > Saddle.Stands); return new(MoveY: waits || guards || Math.Abs(yaw) > .5 ? 0 : 1, LookX: -Math.Clamp(yaw * .12, -.06, .06), LookY: Math.Clamp((-.06 - h.Pitch) * .06, -.03, .03), Held: guards ? PlayerButtons.Aim : 0);
    }
}
