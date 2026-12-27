using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// A table for five under the last cherry. Four cups are full and one is dry. At four places lies something that belonged to somebody, and the cushions there are as good as new. The fifth cushion is worn through: it is his, who sets the table, and nobody has ever poured for him.
/// One can pour the fifth cup, or drink one of the four, or leave it all as it is. Whoever comes by again after a while sees what he has made of it. He himself is never there.
/// Points are metres from the middle of the table, Z towards the fifth place.
/// Facts: "astray.five" is poured, drunk or left; "five.away" is set once one has been far away since; "five.sixth" when one has drunk what he poured for you.
/// </summary>
internal static class Five
{
    public const float Level = 4.80f; private static Vector3? _front; private static Vector3 Front => _front ??= Unit(Flat(Astray.Point(Astray.Five, Astray.Five.Length - 5) - Astray.Five.To)); public static Vector3 Middle => Astray.Five.To with { Y = Level };
    public static Vector3 World(float x, float y, float z) { var f = Front; return Middle + new Vector3(f.Z * x + f.X * z, y, -f.X * x + f.Z * z); } private static Vector3 World(Vector3 p) => World(p.X, p.Y, p.Z);
    public static float Dig(float x, float z, float land) { float dx = x - Astray.Five.To.X, dz = z - Astray.Five.To.Z, d = dx * dx + dz * dz; if (d > 49) return land; float t = Math.Clamp((7 - MathF.Sqrt(d)) / 3.6f, 0, 1); return Mix(land, Level, t * t * (3 - 2 * t)); }
    public static bool Bare(Vector3 p) => Far(p, Astray.Five.To) < 1.7f;
    private static readonly Vector3 Trunk = new(-1.55f, 0, -2.5f); private const float Top = .36f;
    public static PlacedPlant Crown { get { var at = World(Trunk); return new(at.X, at.Z) { Height = Level - .05f, Scale = 1.02f, Turn = 2.4f, Tint = new(1.12f, .74f, .80f), Rank = 0 }; } }
    public static IEnumerable<Pillar> Solids() { yield return new(World(Trunk), .5f, 5, Pillar.Post); foreach (float x in (float[])[-.55f, 0, .55f]) yield return new(World(x, 0, 0), .42f, .4f, Pillar.Post); }

    /// <summary>Where each of them sits, and the way to the table. The last one is his.</summary>
    private static readonly (Vector3 At, float Turn)[] Places = [(new(-.52f, 0, -.80f), 0), (new(.52f, 0, -.80f), 0), (new(-1.22f, 0, .02f), MathF.PI / 2), (new(1.22f, 0, -.02f), -MathF.PI / 2), (new(.05f, 0, .82f), MathF.PI)];
    private static Vector3 Cup(int i) { var (at, turn) = Places[i]; return at + new Vector3(MathF.Sin(turn), 0, MathF.Cos(turn)) * .50f + new Vector3(0, Top, 0); } private static readonly Vector3 Jug = new(.20f, Top, -.02f), Sixth = new(.58f, Top, .24f);
    private static readonly (string Text, string What)[] Things_ = [("Look at the pipe", "Filled, and never lit."), ("Look at the comb", "Three grey hairs. They have been left in it."), ("Look at the top", "A child's top. The cord is wound, ready to be pulled."), ("Look at the whetstone", "Wetted this morning. There is no knife.")];

    private static string End(ProjectGame w) => w.Fact("astray.five"); private static bool Again(ProjectGame w) => w.Fact("five.away") == "1";
    public static void Tick(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return; float far = Far(w.Hunter.Feet, Middle); if (far > 190 && End(w) != "" && !Again(w)) w.Facts["five.away"] = "1";
        if (far > 14 || w.Rival != null) return; if (End(w) == "" && w.Fact("five.seen") == "1" && far > 11) w.Facts["astray.five"] = "left"; if (far < 3) w.Facts["five.seen"] = "1"; if (Again(w) && far < 3.4f) { if (End(w) == "poured") w.Once("Five are full. A sixth one stands at the corner, and it does not match.", 330); else if (End(w) == "drunk") w.Once("Four are full. The one you drank from has been washed, and stands upside down.", 330); }
    }
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Rival != null || Far(w.Hunter.Feet, Middle) > 4) yield break; string end = End(w); bool again = Again(w);
        for (int i = 0; i < 4; i++) { int k = i; var c = Cup(i); yield return new("five.thing." + i, World(Thing(i)), Things_[i].Text, g => { g.Cue("wood", World(Thing(k)), .2f); g.Tell(Things_[k].What, 260); }) { Reach = 2.3f }; if (end is "" or "left") yield return new("five.drink." + i, World(c + new Vector3(0, .05f, 0)), "Drink it", g => { g.Facts["astray.five"] = "drunk"; g.Facts["five.which"] = k.ToString(); g.Facts.Remove("five.away"); g.Cue("water", g.Hunter.Eyes, .4f); g.Hunter.Health = MathF.Min(100, g.Hunter.Health + 20); g.Tell("Good wine. The dog looks away.", 260); }) { Reach = 2.0f }; }
        yield return new("five.seat", World(Places[4].At + new Vector3(0, .06f, 0)), "Look at the cushion", g => g.Tell("The other four are as good as new. In this one the straw comes through.", 300)) { Reach = 1.6f };
        if (end is "" or "left") yield return new("five.pour", World(Jug + new Vector3(0, .16f, 0)), "Pour the fifth cup", g => { g.Facts["astray.five"] = "poured"; g.Facts.Remove("five.away"); g.Cue("water", World(Cup(4)), .8f); g.Tell("The jug is lighter than it looked. It is enough for one.", 280); }) { Reach = 2.0f };
        if (again && end == "poured" && w.Fact("five.sixth") == "") yield return new("five.sixth", World(Sixth + new Vector3(0, .05f, 0)), "Drink with them", g => { g.Facts["five.sixth"] = "1"; g.Hunter.Health = 100; g.Cue("water", g.Hunter.Eyes, .4f); g.Tell("It is still warm.", 240); }) { Reach = 2.0f };
    }
    private static Vector3 Thing(int i) { var (at, turn) = Places[i]; return Cup(i) + new Vector3(MathF.Cos(turn), 0, -MathF.Sin(turn)) * .19f + new Vector3(0, .02f, 0); }

    // ---------------------------------------------------------------- for the eye

    private static float Dice(int k, uint row) => Maker.Dice(k, 8300 + row); private static Vector3 V(float x, float y, float z) => new(x, y, z);
    private static readonly Look Wood = new("cedar", new Wear(.4f, .4f, .06f) { Uneven = .8f, Tint = new(.42f, .30f, .27f, 1) }), Mat = new("straw", new Wear(.3f, 0) { Uneven = .7f, Both = true, Tint = new(.62f, .60f, .42f, .85f) }), Fresh = new("canvas", new Wear(.05f, 0) { Both = true, Uneven = .5f, Tint = new(.15f, .24f, .42f, .85f) }), Worn = new("canvas", new Wear(.4f, 0) { Both = true, Uneven = .9f, Tint = new(.42f, .40f, .42f, .85f) }), Glaze = new("glaze", new Wear(0, .1f) { Tint = new(.42f, .56f, .62f, .85f) }), White = new("glaze", new Wear(0, .1f) { Tint = new(1.0f, .98f, .92f, .8f) }), Odd = new("glaze", new Wear(.1f, .2f) { Tint = new(.50f, .26f, .16f, .9f) }), Wine = new("ash", default) { Plain = new(new(.82f, .80f, .66f, 1), 0, .06f) }, Petal = new("washi", new Wear(.05f, 0) { Uneven = .5f, Both = true, Tint = new(1.05f, .70f, .74f, .9f) }), Brass = new("brass", default) { Plain = new(new(.72f, .48f, .16f, 1), .4f, .4f) };
    private static readonly House Table = new("five-table", (m, fine, _) =>
    {
        // A straw mat, its corner turned up by the wind, and a table that has been carried here in one piece.
        m.Sheet(Mat, (u, v) => { float x = (u - .5f) * 3.3f, z = (v - .5f) * 2.7f, up = MathF.Pow(MathF.Max(0, u + v - 1.72f), 2) * 2.6f; return V(x - up * .5f, .022f + .012f * MathF.Sin(x * 5 + z * 3) + up, z - up * .5f); }, 22, 18, Vector3.UnitY, (u, v) => new(u * 3, v * 2.5f), (u, v) => new(((int)(v * 18) % 2 == 0 ? 1.12f : .92f) * V(1, 1, 1) * (u is < .03f or > .97f ? .6f : 1), 1));
        m.Timber(Wood, V(-.86f, Top - .03f, 0), V(.86f, Top - .03f, 0), .78f, .06f, Vector3.UnitZ, V(1.2f, 1.05f, 1), .012f); foreach (int x in (int[])[-1, 1]) { m.Timber(Wood, V(x * .70f, 0, -.28f), V(x * .74f, Top - .05f, -.28f), .10f, .09f, Vector3.UnitX, null, .01f); m.Timber(Wood, V(x * .70f, 0, .28f), V(x * .74f, Top - .05f, .28f), .10f, .09f, Vector3.UnitX, null, .01f); m.Timber(Wood, V(x * .72f, Top - .09f, -.33f), V(x * .72f, Top - .09f, .33f), .06f, .07f, Vector3.UnitY, V(.8f, .8f, .9f), .008f); }
        for (int i = 0; i < 5; i++) { var (at, turn) = Places[i]; bool his = i == 4; m.Sheet(his ? Worn : Fresh, (u, v) => { float a = u * MathF.Tau, sq = 1 / MathF.Pow(MathF.Pow(MathF.Abs(MathF.Cos(a)), 5) + MathF.Pow(MathF.Abs(MathF.Sin(a)), 5), .2f), r = .27f * MathF.Min(1, v * 1.25f) * sq, up = his ? .045f + .030f * MathF.Sin(MathF.PI * MathF.Min(1, v)) : .12f * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(v, 4))) + .02f; return at + V(MathF.Cos(a + turn) * r, v >= 1 ? .02f : up, MathF.Sin(a + turn) * r); }, 24, 8, Vector3.UnitY, (u, v) => new(u * 2, v), (u, v) => new(V(1, 1, 1) * (1.15f - .35f * v), 1)); if (his) for (int k = 0; k < 14; k++) { float a = k * 2.4f, r = .11f * MathF.Sqrt(k / 14f); fine.Stalk(Looks.Straw, at + V(MathF.Cos(a) * r, .06f, MathF.Sin(a) * r), at + V(MathF.Cos(a) * (r + .06f), .10f + .03f * Dice(k, 1), MathF.Sin(a) * (r + .05f)), .008f, V(1.1f, .95f, .65f)); } }
        Things.Put(m, Jug, 0, q => { q.Turned(White, default, [new(0, 0), new(.055f, 0), new(.085f, .05f), new(.088f, .11f), new(.055f, .17f), new(.030f, .205f), new(.028f, .235f), new(.044f, .262f), new(.034f, .262f), new(.022f, .23f), new(0, .20f)], null, 18); q.Turned(Fresh, V(0, .098f, 0), [new(.0895f, 0), new(.0895f, .020f)], null, 18); });
        // The four things.
        var pipe = Thing(0); m.Tube(Wood, [pipe + V(-.10f, .0f, 0), pipe + V(.05f, .0f, .01f)], _ => .010f, V(.8f, .7f, .7f), 7); m.Tube(Brass, [pipe + V(.05f, 0, .01f), pipe + V(.10f, 0, .013f), pipe + V(.115f, .028f, .014f)], t => .011f + .008f * t, null, 8); m.Tube(Brass, [pipe + V(-.15f, 0, 0), pipe + V(-.10f, 0, 0)], t => .007f + .004f * t, null, 7);
        var comb = Thing(1); m.Sheet(Looks.Clean, (u, v) => comb + V((u - .5f) * .15f, -.008f, -.02f + .055f * v * (1 - .5f * MathF.Pow(2 * u - 1, 2))), 10, 2, Vector3.UnitY, (u, v) => new(u * .1f, v * .1f), (_, _) => new(1.2f, .85f, .55f, 1)); for (int k = 0; k < 11; k++) m.Tube(Looks.Clean, [comb + V(-.065f + .013f * k, -.008f, -.018f), comb + V(-.065f + .013f * k, -.009f, -.060f)], _ => .004f, V(1.2f, .85f, .55f), 4);
        Things.Put(m, Thing(2) + V(0, .012f, 0), .4f, q => { q.Turned(Brass, default, [new(0, -.045f), new(.012f, -.030f), new(.058f, .004f), new(.060f, .024f), new(.012f, .030f), new(.010f, .058f), new(0, .060f)], V(1.3f, .8f, .4f), 14); q.Lash(Mat, V(0, .042f, 0), Vector3.UnitY, .013f, .006f, 3); }, .9f); m.Timber(Looks.Field, Thing(3) + V(-.01f, 0, -.085f), Thing(3) + V(0, 0, .085f), .065f, .036f, Vector3.UnitY, V(.8f, .85f, 1.0f), .004f);
        // Petals lie on everything. It has stood here since the morning.
        for (int i = 0; i < 120; i++) { bool on = i < 24; float x = (Dice(i, 2) - .5f) * (on ? 1.6f : 4.6f), z = (Dice(i, 3) - .5f) * (on ? .68f : 4.2f); if (!on && MathF.Abs(x) < .9f && MathF.Abs(z) < .42f) continue; float t = Dice(i, 4) * 6, l = .030f + .022f * Dice(i, 5); var at = V(x, on ? Top + .004f : .045f, z); (on ? fine : m).Sheet(Petal, (u, v) => at + V(MathF.Cos(t), 0, MathF.Sin(t)) * (l * (v - .5f)) + V(-MathF.Sin(t), 0, MathF.Cos(t)) * ((u - .5f) * l * .9f * MathF.Sin(MathF.PI * (.1f + .85f * v))) + V(0, .008f * MathF.Abs(v - .5f), 0), 2, 2, Vector3.UnitY, (u, v) => new(u * .1f, v * .1f), (_, _) => new(V(1, 1, 1) * (.85f + .3f * Dice(i, 6)), 1)); }
        // A paper lamp on a crooked stick, for whoever stays longer.
        m.Tube(Wood, [V(1.55f, -.2f, -1.35f), V(1.60f, .9f, -1.38f), V(1.50f, 1.6f, -1.30f), V(1.22f, 1.82f, -1.12f)], t => .034f - .014f * t, V(1.1f, 1, 1), 7, null, 4, true);
    }, 3f) { Casts = 0b0011, Plain = 26 };
    private static readonly House Cup_ = new("five-cup", (m, _, _) => m.Turned(Glaze, default, [new(0, 0), new(.032f, 0), new(.034f, .010f), new(.056f, .034f), new(.062f, .066f), new(.054f, .066f), new(.046f, .034f), new(0, .020f)], null, 16), .1f) { Casts = 0b0011, Joined = 0 }, Guest = new("five-cup-odd", (m, _, _) => m.Turned(Odd, default, [new(0, 0), new(.040f, 0), new(.050f, .020f), new(.054f, .092f), new(.045f, .090f), new(.040f, .02f), new(0, .016f)], null, 14), .1f) { Casts = 0b0011, Joined = 0 }, Full = new("five-wine", (m, _, _) => m.Turned(Wine, V(0, .050f, 0), [new(0, 0), new(.051f, 0), new(.051f, .001f), new(0, .001f)], null, 14), .1f) { Casts = 0b0011, Joined = 0 }, Paper = Lamp("five-lamp", Looks.Glow), Lit = Lamp("five-lamp-lit", Looks.Lit), Falls = new("five-petal", (m, _, _) => m.Sheet(Petal, (u, v) => V((u - .5f) * .032f * MathF.Sin(MathF.PI * (.1f + .85f * v)), .010f * MathF.Abs(u - .5f), (v - .5f) * .040f), 2, 2, Vector3.UnitY, (u, v) => new(u * .1f, v * .1f)), .1f) { Casts = 0b0011, Joined = 0 };

    private static House Lamp(string name, Look look) => new(name, (m, _, _) =>
    {
        // Hoops of split bamboo stand dark against the light, so that it is round and not a disc.
        Dress.Lantern(m, V(1.22f, 1.47f, -1.12f), .15f, look, .16f); for (int k = -3; k <= 3; k++) { float y = k * .046f, r = .15f * MathF.Sqrt(1 - .84f * MathF.Pow(y / .1875f, 2)) + .012f; m.Turned(Looks.Black, V(1.22f, 1.47f + y, -1.12f), [new(r, -.0045f), new(r + .004f, 0), new(r, .0045f)], V(1.6f, 1.1f, .8f), 16); }
    }, 3f) { Casts = 0b0011, Joined = 0 };

    public static IEnumerable<Action> Parts() { yield return () => { while (Table.Ahead()) { } }; yield return () => { foreach (var h in (House[])[Cup_, Guest, Full, Paper, Lit, Falls]) while (h.Ahead()) { } }; }
    private static readonly Instance[] _falls = new Instance[34];
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!canvas.Sees(Middle, 4, 120)) return; var place = Matrix4x4.CreateRotationY(MathF.Atan2(Front.X, Front.Z)) * Matrix4x4.CreateTranslation(Middle); Table.Draw(canvas, place); bool late = w.Hour is > 17.2f or < 5.6f; if (late) { float flicker = 1 + .05f * MathF.Sin(canvas.Time * 7.3f) + .04f * MathF.Sin(canvas.Time * 17.1f); Lit.Draw(canvas, place, RenderPass.Color, light: Homestead.Glow(canvas) * .5f * flicker); canvas.Lights.Add(LocalLight.Point(World(1.22f, 1.50f, -1.12f), new Vector3(1, .60f, .28f) * (.30f * flicker), 6) with { Scatter = 0 }); } else Paper.Draw(canvas, place, RenderPass.Color); if (Far(canvas.Eye, Middle) > 26) return;
        string end = End(w); bool again = Again(w); int which = int.TryParse(w.Fact("five.which"), out int q) ? q : -1;
        for (int i = 0; i < 5; i++) { bool mine = end == "drunk" && i == which, full = i == 4 ? end == "poured" : !mine; var at = Matrix4x4.CreateTranslation(Cup(i)) * place; Cup_.Draw(canvas, mine && again ? Matrix4x4.CreateRotationX(MathF.PI) * Matrix4x4.CreateTranslation(0, .066f, 0) * at : at); if (full) Full.Draw(canvas, at); }
        if (again && end == "poured") { var at = Matrix4x4.CreateTranslation(Sixth) * place; Guest.Draw(canvas, at); if (w.Fact("five.sixth") == "") Full.Draw(canvas, Matrix4x4.CreateScale(.86f, 1.4f, .86f) * at); }
        float t = canvas.Time; for (int i = 0; i < _falls.Length; i++) { float age = (t * (.075f + .04f * Dice(i, 7)) + Dice(i, 8)) % 1, a = t * (1.2f + Dice(i, 9)) + i; int round = (int)(t * (.075f + .04f * Dice(i, 7)) + Dice(i, 8)); var p = V((Dice(i + round * 34, 10) - .5f) * 7 + .35f * MathF.Sin(a) + age * 1.1f, 4.2f * (1 - age) + .03f, (Dice(i + round * 34, 11) - .5f) * 6 + .3f * MathF.Cos(a * .8f)); _falls[i] = new(Matrix4x4.CreateRotationX(a * 1.7f) * Matrix4x4.CreateRotationY(a) * Matrix4x4.CreateTranslation(p) * place, Vector4.One); } Falls.Many(canvas, _falls, "five-petals");
    }
    /// <summary>For looks: "close" before it, "poured" when one comes by again, "drunk" likewise.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        Astray.Eager = true; if (words.FirstOrDefault(x => x is "poured" or "drunk") is { } how) { w.Facts["astray.five"] = how; w.Facts["five.away"] = "1"; w.Facts["five.which"] = "1"; } else if (!words.Contains("close")) return Astray.Stage(w, Astray.Five, words); var at = Ground.On(World(.05f, 0, 1.65f)); var to = Middle - at; return (at, Math.Atan2(-to.X, -to.Z));
    }
}
