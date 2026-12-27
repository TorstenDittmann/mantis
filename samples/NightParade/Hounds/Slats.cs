using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// A monk's box in a hollow tree. Four slats hold the lid. One has been pushed so often that it is thin and shines, the next a little less, and the last is still rough and green. That is the order. After a wrong one all of them jump back, and whoever lives further up drops something on your hat.
/// Inside lies half a paper. The other half has been hanging in the monastery for years, and there one can put them together before nine monks with brooms.
/// Points are metres from the middle of the tree, Z towards whoever comes from the road.
/// Facts: "astray.slats" is open; "slats.half" is read once one knows the half in the monastery, "slats.hung" when both hang there.
/// </summary>
internal sealed class Slats
{
    private static readonly ConditionalWeakTable<ProjectGame, Slats> Games = []; public static Slats Of(ProjectGame w) => Games.GetValue(w, _ => new()); internal static void Forget(ProjectGame w) => Games.Remove(w);
    public const float Level = 3.75f; private static Vector3? _front; private static Vector3 Front => _front ??= Unit(Flat(Astray.Point(Astray.Slats, Astray.Slats.Length - 5) - Astray.Slats.To)); public static Vector3 Middle => Astray.Slats.To with { Y = Level };
    public static Vector3 World(float x, float y, float z) { var f = Front; return Middle + new Vector3(f.Z * x + f.X * z, y, -f.X * x + f.Z * z); } private static Vector3 World(Vector3 p) => World(p.X, p.Y, p.Z);
    public static float Dig(float x, float z, float land) { float dx = x - Astray.Slats.To.X, dz = z - Astray.Slats.To.Z, d = dx * dx + dz * dz; if (d > 36) return land; float t = Math.Clamp((6 - MathF.Sqrt(d)) / 3.2f, 0, 1); return Mix(land, Level, t * t * (3 - 2 * t)); }
    public static bool Bare(Vector3 p) => Far(p, Astray.Slats.To) < 1.2f || Far(p, World(0, 0, 1.35f)) < .5f; public static IEnumerable<Pillar> Solids() { yield return new(Middle, .92f, 5, Pillar.Post); }

    /// <summary>How worn each of them is, from the top down. The most worn one goes first.</summary>
    private static readonly int[] Worn = [2, 0, 3, 1]; private const float Shelf = .98f, Wide = .64f, High = .56f, Deep = .30f, Face = .74f; private static Vector3 Slat(int i) => new(0, Shelf + High - .10f - .12f * i, Face + .02f);
    /// <summary>How far each is out, from 0 to 1.</summary>
    public float[] Out { get; } = new float[4]; private readonly float[] _was = new float[4]; public float Lid { get; private set; } private float _lidWas; private int _pushed, _wrong, _springs = -1, _opens = -1, _nut = 999; private readonly bool[] _in = new bool[4]; private Vector3 _head;

    public static void Tick(ProjectGame w) { if (w.Chapter != Chapter.Free) return; float far = Far(w.Hunter.Feet, Middle); if (far > 60) { if (Games.TryGetValue(w, out _)) Games.Remove(w); return; } Of(w).Lives(w); }
    private void Lives(ProjectGame w)
    {
        bool open = w.Fact("astray.slats") != ""; Array.Copy(Out, _was, 4); _lidWas = Lid; _nut++; if (open && _opens < 0) { _opens = 999; Lid = 1; Array.Fill(Out, 1); Array.Fill(_in, true); }
        for (int i = 0; i < 4; i++) Out[i] += ((_in[i] ? 1 : 0) - Out[i]) * (_in[i] ? .16f : .5f);
        if (_springs >= 0 && ++_springs == 22) { Array.Clear(_in); _pushed = 0; w.Cue("bar-knock", World(Slat(1)), .9f); w.Cue("wood", World(Slat(2)), .7f); }
        if (_springs == 70) { _head = w.Hunter.Eyes + new Vector3(0, .16f, 0); _nut = 0; w.Cue("acorn", _head, 1); w.Hunter.Shake = MathF.Max(w.Hunter.Shake, .05f); if (_wrong == 3) w.Tell("The dog has sat down.", 200); else w.Once(_wrong == 1 ? "Something small hits your hat." : "The same place on the hat.", 200); _springs = -1; }
        if (_opens is >= 0 and < 900) { _opens++; if (_opens > 30) Lid = MathF.Min(1, Lid + .035f); if (_opens == 30) w.Cue("bar-grip", World(Slat(0)), .8f); if (_opens == 80) { w.Cue("paper", World(Slat(0)), .7f); w.Facts["astray.slats"] = "open"; w.Tell(w.Fact("slats.half") == "1" ? "“… always right.\n… never once swept the yard.”\nThe torn edge fits the one in the monastery." : "Half a paper, torn from top to bottom.\n“… always right.\n… never once swept the yard.”", 420); } }
    }
    /// <summary>The slat that goes next: the one that hands have worn most.</summary>
    internal static Vector3? Next(ProjectGame w) => Games.TryGetValue(w, out var n) && n._pushed < 4 && n._springs < 0 && n._opens < 0 ? World(Slat(Array.IndexOf(Worn, n._pushed))) : null;
    private void Push(ProjectGame w, int i)
    {
        w.Cue("wood", World(Slat(i)), .6f); _in[i] = true; if (Worn[i] == _pushed) { if (++_pushed == 4) _opens = 0; else w.Cue("knock", World(Slat(i)), .25f); return; } _wrong++; _springs = 0;
    }
    /// <summary>Where the other half hangs: on the post of the rack with the fans, at the height of the eyes.</summary>
    internal static Vector3 Half => LongWind.Home.On(LongYard.RackX + .075f, 1.62f, LongYard.RackZ + .33f);
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Rival != null) yield break;
        if (Far(w.Hunter.Feet, Half) < 4)
        {
            bool has = w.Fact("astray.slats") == "open", hung = w.Fact("slats.hung") == "1"; yield return new("slats.half", Half, hung ? "Read it once more" : has ? "Hang the other half beside it" : "Read the torn paper", g =>
            {
                g.Facts["slats.half"] = "1"; g.Cue("paper", Half, .7f); if (!has) { g.Tell("“He is …\nHe has …”\nThe right half has been torn off.", 330); return; } g.Facts["slats.hung"] = "1"; g.Tell(hung ? "“He is always right.\nHe has never once swept the yard.”" : "“He is always right.\nHe has never once swept the yard.”\nNine brooms stop. Then they go on, a little faster.", 420);
            }) { Reach = 2.0f }; yield break;
        }
        if (Far(w.Hunter.Feet, Middle) > 4 || !Games.TryGetValue(w, out var n) || n._springs >= 0 || n._opens >= 0) yield break;
        for (int i = 0; i < 4; i++) { int k = i; if (!n._in[i]) yield return new("slats." + i, World(Slat(i)), "Push the slat", g => Of(g).Push(g, k)) { Reach = 1.9f }; }
    }

    // ---------------------------------------------------------------- for the eye

    private static float Dice(int k, uint row) => Maker.Dice(k, 8500 + row); private static Vector3 V(float x, float y, float z) => new(x, y, z);
    private static readonly Look Bark = new("cedar", new Wear(.6f, .4f, .2f) { Uneven = 1, Tint = new(.44f, .42f, .42f, 1) }, .8f), Rotten = new("cedar", new Wear(.5f, .2f) { Uneven = 1, Tint = new(.24f, .16f, .17f, 1) }), Box = new("cedar", new Wear(.3f, .4f, .05f) { Uneven = .7f, Tint = new(.40f, .33f, .34f, 1) }), Bar = new("cedar", new Wear(.1f, .3f) { Uneven = .5f, Tint = new(.66f, .52f, .40f, 1) }), Moss = new("washi", new Wear(.2f, 0) { Uneven = .5f, Both = true, Tint = new(.15f, .27f, .07f, .8f) }), Nut = new("lacquer", new Wear(.1f, .2f) { Uneven = .4f, Tint = new(.50f, .27f, .09f, 1) });
    private static float Round(float a, float y) => .70f + .06f * MathF.Cos(a * 5 + 1) + .05f * MathF.Sin(a * 3 + y * 1.1f) - .05f * y + (.14f + .42f * MathF.Pow(MathF.Abs(MathF.Cos(a * 2.5f + .9f)), 3)) * MathF.Exp(-y * 2.6f); private static float Tall(float a) => 3.4f + 1.1f * MathF.Cos(a - 2.6f) + .5f * MathF.Pow(MathF.Abs(MathF.Sin(a * 3.5f)), 2) + .16f * MathF.Sin(a * 11);
    private static float Gap(float y) { float t = (y - 1.52f) / .56f; return MathF.Abs(t) >= 1 ? 0 : .62f * MathF.Pow(1 - t * t, .5f); }
    private static readonly House Tree = new("slats-tree", (m, fine, _) =>
    {
        Few.Steps(m, fine);
        // An old oak that lightning has opened. What is left of it is a chimney, split down to the height of a chest.
        static Vector3 At(float a, float r, float y) => V(MathF.Sin(a) * r, y, MathF.Cos(a) * r); Vector3 Skin(float u, float v, bool inside) { float around = u * MathF.Tau, y = v < .6f ? -.15f + v * 4 : 2.25f + (v - .6f) * 2.5f * (Tall(around) - 2.25f), side = u < .5f ? around : MathF.Tau - around, open = side + Gap(y) * MathF.Max(0, 1 - side / 1.6f), a = u < .5f ? open : MathF.Tau - open; float r = Round(a, MathF.Max(0, y)); return At(a, inside ? r - .12f * MathF.Min(1, (1 - v) * 9) : r, y); }
        m.Sheet(Bark, (u, v) => Skin(u, v, false), 44, 25, Vector3.UnitY, (u, v) => new(v * 3.6f, u * 4), (u, v) => { var p = Skin(u, v, false); float a = u * MathF.Tau, moss = Math.Clamp(1.3f - p.Y * .7f, 0, 1) * Math.Clamp(.45f + 1.3f * Maker.Wave(a * 2, p.Y, 8532), 0, 1), burnt = Math.Clamp((v - .82f) * 6, 0, 1); var tone = Vector3.Lerp(V(1.2f, 1.02f, .90f), V(.66f, .62f, .90f), Math.Clamp(.5f + .9f * Maker.Wave(a * 4, p.Y * 1.1f, 8533), 0, 1)); return new(Vector3.Lerp(Vector3.Lerp(tone, V(.66f, 1.05f, .34f), moss * .85f), V(.20f, .19f, .26f), burnt * .8f), 1); }, (u, _, n) => n.X * MathF.Sin(u * MathF.Tau) + n.Z * MathF.Cos(u * MathF.Tau) < 0 ? -n : n);
        m.Sheet(Rotten, (u, v) => Skin(u, v, true), 44, 20, Vector3.UnitY, (u, v) => new(v * 3.6f, u * 4), (_, v) => new(Vector3.One * (.55f + .8f * v * v), 1), (u, _, n) => n.X * MathF.Sin(u * MathF.Tau) + n.Z * MathF.Cos(u * MathF.Tau) > 0 ? -n : n);
        foreach (int s in (int[])[-1, 1]) m.Tube(Bark, [.. Enumerable.Range(0, 11).Select(i => { float y = .97f + 1.10f * i / 10, a = s * Gap(y); return At(a, Round(a, y) - .03f, y); })], t => .055f + .02f * MathF.Sin(t * 13 + s), V(1.15f, 1.0f, .9f), 7, null, 3 + s);
        // The bark is worn smooth where a hand has held on, and below it lies a flat stone to stand on.
        m.Stone(Bar, At(.82f, .69f, 1.35f), V(.16f, .30f, .06f), .82f, .1f, V(1.15f, 1, .9f), 10); m.Stone(Looks.Field, V(.05f, .02f, 1.32f), V(.95f, .20f, .60f), .1f, .35f, V(.95f, .95f, 1.1f), 14); m.Stone(Moss, V(-.30f, .09f, 1.26f), V(.36f, .10f, .34f), 1, .6f, V(.9f, 1, .8f), 9);
        for (int i = 0; i < 6; i++) { float a = 1.0f + i * .85f; m.Stone(Moss, At(a, Round(a, .15f) + .02f, .10f), V(.5f, .26f, .32f), a, .6f, V(.85f, .95f, .75f), 9); }
        // Three steps of shelf fungus, and a stump of a branch with a hole in it. That is where the acorns come from.
        for (int i = 0; i < 3; i++) { float a = -1.05f - .10f * i, y = 1.5f + .22f * i; m.Stone(Looks.Clean, At(a, Round(a, y) + .05f, y), V(.30f - .05f * i, .07f, .22f), a, .2f, V(1.2f, .95f, .68f), 11); } float b = -.55f; m.Tube(Bark, [At(b, .55f, 2.45f), At(b, .80f, 2.55f), At(b - .1f, 1.05f, 2.72f)], t => .17f - .05f * t, null, 9, null, 5, true); m.Turned(Rotten, At(b - .1f, 1.06f, 2.725f), [new(0, .004f), new(.085f, .004f), new(.085f, 0), new(0, 0)], V(.3f, .3f, .4f), 12, Quaternion.CreateFromAxisAngle(Vector3.Normalize(V(.8f, 0, .4f)), 1.0f));
        // The box: walls, floor and back, as deep as an arm.
        float z = Face - Deep / 2; m.Box(Box, V(Wide + .05f, .04f, Deep), V(0, Shelf, z), V(1.1f, 1, .95f)); m.Box(Box, V(Wide, High, .03f), V(0, Shelf + High / 2, Face - Deep), V(.4f, .4f, .5f)); foreach (int s in (int[])[-1, 1]) { m.Box(Box, V(.04f, High, Deep), V(s * Wide / 2, Shelf + High / 2, z), V(1, .95f, .95f)); m.Box(Box, V(.055f, High + .02f, .035f), V(s * (Wide / 2 - .03f), Shelf + High / 2, Face + .035f), V(1.25f, 1.1f, 1)); }
    }, 3.2f) { Casts = 0b0011, Plain = 26 };
    private static readonly House Lid_ = new("slats-lid", (m, _, _) => { m.Box(Box, V(Wide + .10f, .045f, Deep + .10f), V(0, .02f, (Deep + .02f) / 2), V(1.3f, 1.15f, 1.05f), .008f); m.Stone(Moss, V(-.18f, .045f, .10f), V(.26f, .05f, .18f), 0, .6f, V(1, 1.1f, .8f), 9); }, .6f) { Casts = 0b0011, Joined = 0 };
    /// <summary>From the one that shines and has a hollow for two fingers to the one that has not been touched for years.</summary>
    private static readonly House[] Bars = [.. Enumerable.Range(0, 4).Select(rank => new House("slat" + rank, (m, _, _) =>
    {
        float worn = 1 - rank / 3f; var tone = Vector3.Lerp(V(.40f, .46f, .42f), V(1.75f, 1.42f, 1.05f), worn); m.Sheet(Bar, (u, v) => { float x = (u - .5f) * (Wide - .06f), a = v * MathF.Tau, hollow = worn * .024f * MathF.Exp(-MathF.Pow((x - .10f) / .075f, 2)); float hy = .050f - .010f * worn - hollow, hz = .022f - hollow * .4f; return V(x, MathF.Sign(MathF.Sin(a)) * MathF.Pow(MathF.Abs(MathF.Sin(a)), .45f) * hy, MathF.Sign(MathF.Cos(a)) * MathF.Pow(MathF.Abs(MathF.Cos(a)), .45f) * hz); }, 18, 16, Vector3.UnitZ, (u, v) => new(u * .6f, v * .2f), (u, _) => new(tone * (1 + .35f * worn * MathF.Exp(-MathF.Pow((u - .67f) / .16f, 2)) - .12f * MathF.Abs(MathF.Sin(u * 9 + rank))), 1)); foreach (int s in (int[])[-1, 1]) m.Box(Bar, V(.006f, .07f, .035f), V(s * (Wide / 2 - .032f), 0, 0), tone * .8f, .001f);
        if (rank >= 2) for (int i = 0; i < 3 * (rank - 1); i++) m.Stone(Moss, V(-.22f + .085f * i + .03f * Dice(i, 1), .034f, .010f), V(.085f, .035f, .045f), i, .6f, V(.9f, 1, .8f), 8);
    }, .5f) { Casts = 0b0011, Joined = 0 })];
    private static readonly House Inside = new("slats-in", (m, _, _) => m.Box(Looks.Paper, V(.16f, .004f, .24f), V(.04f, Shelf + .026f, Face - Deep / 2), V(.95f, .92f, .84f), .001f), 1.2f) { Casts = 0b0011, Joined = 0 };
    private static readonly House Acorn = new("slats-nut", (m, _, _) => { m.Stone(Nut, default, V(.026f, .036f, .026f), 0, 0, null, 8); m.Stone(Bar, V(0, .012f, 0), V(.030f, .016f, .030f), 0, .1f, V(.7f, .6f, .5f), 8); }, .1f) { Casts = 0b0011, Joined = 0 };
    /// <summary>Half a sheet, torn on one side. On the left one two lines begin, on the right one they end.</summary>
    private static House Sheet_(int s) => new("slats-half" + s, (m, _, _) => { m.Sheet(Looks.Paper, (u, v) => { float torn = .012f * MathF.Sin(v * 23) + .008f * MathF.Sin(v * 51 + 1), x = s < 0 ? -.13f + (.13f + torn) * u : torn + (.13f - torn) * u; return V(x, .17f - .34f * v, .004f + .010f * MathF.Sin(v * 5 + s) * MathF.Abs(x) * 7); }, 6, 22, Vector3.UnitZ, (u, v) => new(u * .13f, v * .34f), (_, v) => new(V(.95f, .90f, .78f) * (1 - .14f * v), 1)); for (int k = 0; k < 2; k++) for (int i = 0; i < 4; i++) { float x = s * (.042f + .046f * k), y = .115f - .068f * i; m.Tube(Looks.Black, [V(x - .013f, y + .010f, .015f), V(x + .002f, y + .013f, .016f), V(x + .013f, y + .006f, .015f)], t => .0035f - .002f * t, null, 5); m.Tube(Looks.Black, [V(x + .003f, y + .021f, .015f), V(x - .001f * i, y, .016f), V(x - .009f, y - .017f, .015f)], t => .0035f - .0022f * t, null, 5); } }, .3f) { Casts = 0b0011, Joined = 0 };
    private static readonly House Left = Sheet_(-1), Right_ = Sheet_(1);

    public static IEnumerable<Action> Parts() { yield return () => { while (Tree.Ahead()) { } }; yield return () => { foreach (var h in (House[])[Lid_, .. Bars, Acorn, Inside, Left, Right_]) while (h.Ahead()) { } }; }
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (Vector3.Distance(canvas.Eye, Half) < 24) { var hangs = Matrix4x4.CreateRotationY(MathF.PI / 2 + LongWind.Home.Turn) * Matrix4x4.CreateTranslation(Half); Left.Draw(canvas, hangs); if (w.Fact("slats.hung") == "1") Right_.Draw(canvas, hangs); }
        if (!canvas.Sees(Middle, 5, 130)) return; var place = Matrix4x4.CreateRotationY(MathF.Atan2(Front.X, Front.Z)) * Matrix4x4.CreateTranslation(Middle); Tree.Draw(canvas, place); if (Far(canvas.Eye, Middle) > 24) return; Games.TryGetValue(w, out var n); bool open = w.Fact("astray.slats") != ""; if (!open) Inside.Draw(canvas, place);
        for (int i = 0; i < 4; i++) { float out_ = n == null ? open ? 1 : 0 : float.Lerp(n._was[i], n.Out[i], canvas.Blend); Bars[Worn[i]].Draw(canvas, Matrix4x4.CreateTranslation(Slat(i) + V(-.20f * out_, 0, 0)) * place, moves: out_ is > .01f and < .99f); }
        float lid = n == null ? open ? 1 : 0 : float.Lerp(n._lidWas, n.Lid, canvas.Blend); Lid_.Draw(canvas, Matrix4x4.CreateRotationX(-1.15f * Easing.Smooth(lid)) * Matrix4x4.CreateTranslation(0, Shelf + High, Face - Deep) * place, moves: lid is > .01f and < .99f);
        if (n != null && n._nut < 50) { float t = (n._nut + canvas.Blend) / 60; Acorn.Draw(canvas, Matrix4x4.CreateRotationX(t * 14) * Matrix4x4.CreateTranslation(n._head + Front * (-.35f - .8f * t) + V(0, .10f + 1.3f * t - 5 * t * t, 0)), moves: true); }
    }
    /// <summary>For looks: "close" before it, "two" with two slats pushed, "open", and "half" before the other half in the monastery ("other"), with "hung" before both.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        Astray.Eager = true; if (words.Contains("other") || words.Contains("hung")) { if (words.Contains("hung")) w.Facts["slats.hung"] = "1"; var by = LongWind.Home.On(LongYard.RackX + 1.3f, 0, LongYard.RackZ + .4f); var on = Half - by; return (Ground.On(by), Math.Atan2(-on.X, -on.Z)); }
        if (words.Contains("open")) w.Facts["astray.slats"] = "open"; else if (words.Contains("two")) { var n = Of(w); n._in[1] = n._in[3] = true; n._pushed = 2; } else if (!words.Contains("close")) return Astray.Stage(w, Astray.Slats, words); var at = Ground.On(World(.02f, 0, 1.75f)); var to = Middle - at; return (at, Math.Atan2(-to.X, -to.Z));
    }
}
