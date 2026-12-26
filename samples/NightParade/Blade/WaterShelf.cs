using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>
/// The shelf behind the water, in the gorge between the two roofs (briefs/hands.md). From the basket on the rope one sees something red behind the fall. A dead cedar leans out over the gorge, and whoever has a rope (<see cref="Beams"/>)
/// throws it over the trunk, swings through the water and lets go. A child of stone stands there, and a root has come out of the rock and lies round its shoulders. It has come a long way through the hill, from the hall of roots.
/// Facts: "behind" = one has stood there, "behind.lines" and "behind.root" = what one has looked at.
/// </summary>
internal static class WaterShelf
{
    /// <summary>The middle of the shelf, and how far it goes to each side and forward.</summary>
    public static readonly Vector3 Middle = new(-601.4f, 17, 477.0f); private const float Wide = 3.9f, Back = 474.6f, Front = 479.1f;
    /// <summary>Where one stands at the rim with the trunk above, and which way it goes from there.</summary>
    public static readonly Vector3 Rim = new(-591.6f, 0, 486.5f);
    private static readonly Vector3 Root = new(-589.6f, 31.7f, 470.4f), Tip = new(-599.6f, 26.4f, 486.8f);
    private static Vector3 Trunk(float t) => Vector3.Lerp(Root, Tip, t) + new Vector3(.30f * MathF.Sin(t * 4.2f), .55f * MathF.Sin(t * MathF.PI) - .25f * MathF.Sin(t * 9), 0); private static float Thick(float t) => .56f - .30f * t;
    private const float Lies = .735f;
    public static readonly Beam Beam = new("behind", Trunk(Lies) + new Vector3(0, Thick(Lies), 0), Vector3.Normalize(Trunk(Lies + .02f) - Trunk(Lies - .02f)), Thick(Lies), "the trunk");

    private static bool Close(float x, float z) => x is > -608 and < -595 && z is > 474 and < 482;
    /// <summary>Somebody has broken a floor out of the rock, or the water has.</summary>
    public static float Dig(float x, float z, float land) => Close(x, z) && MathF.Abs(x - Middle.X) < Wide && z > Back && z < Front + .3f ? Middle.Y + .10f * (SeededNoise.Value(new Vector2(x, z), 3401) - .5f) : land;
    /// <summary>The roof over it, with the stream on top.</summary>
    public static void Solids(Plan plan) => plan.Blocks.Add(new(new(Middle.X, Middle.Y + 5.1f, 476.3f), new(4.3f, 1.30f, 2.3f), Vector3.UnitZ, default));
    /// <summary>Where the walls of the gorge leave room for it.</summary>
    public static bool Free(Vector3 p) => MathF.Abs(p.X - Middle.X) < Wide + .5f && p.Z > Front - .9f && p.Z < Front + 2 && p.Y is > 15.9f and < 23.6f;
    /// <summary>In the falling water: it leaves the lip with a little speed, and falls.</summary>
    public static bool Pours(Vector3 p) { float fell = 23.1f - p.Y; if (fell is < .3f or > 26 || p.X < Middle.X - 2.6f || p.X > Middle.X + 1.9f) return false; float out_ = Lip + 1.15f * MathF.Sqrt(2 * fell / 9.8f); return MathF.Abs(p.Z - out_) < .55f; }
    public static bool On(Vector3 p) => Close(p.X, p.Z) && p.Y > Middle.Y - 1.2f && p.Y < Middle.Y + 3 && MathF.Abs(p.X - Middle.X) < Wide + .6f && p.Z < Front + .6f;
    /// <summary>Where the water leaves the rock, over the heads of those who stand there.</summary>
    public const float Lip = 478.9f;

    // ---------------------------------------------------------------- what stands there

    private static readonly Vector3 Child = new(-600.8f, Middle.Y, 475.9f), Lines = new(-598.9f, Middle.Y + 1.15f, 475.35f);
    private static string How(ProjectGame w) => w.Fact("hunt.roots");
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!On(w.Hunter.Feet)) yield break;
        yield return new("behind.root", Child + new Vector3(-.10f, .75f, 0), "Look at the root", g =>
        {
            g.Facts["behind.root"] = "1"; g.Cue("cloth", Child, .5f); g.Tell(How(g) switch
            {
                "killed" => "It has come through the whole hill to lie round these shoulders. It is dry, and breaks where you touch it.",
                "settled" => "It has come through the whole hill to lie round these shoulders. At its end there is a green leaf, as large as the nail of a child.",
                "bound" => "It has come through the whole hill to lie round these shoulders. It is warm, and it does not move.",
                _ => "A root has come out of the rock and lies round the shoulders of the child, like an arm.",
            }, 420);
        });
        yield return new("behind.lines", Lines, "Look at the wall", g => { g.Facts["behind.lines"] = "1"; g.Cue("rub", Lines, .4f); g.Tell("Nineteen lines, scratched into the rock with a nail, and one that somebody began.", 460); });
    }
    public static void Tick(ProjectGame w)
    {
        // Whoever goes through the water is wet to the skin, and for a moment there is nothing else.
        var h = w.Hunter; if (Pours(h.Eyes)) { h.Wade(.8f); h.Lamp.Lit = false; if (!Pours(h.Eyes + h.FeetBefore - h.Feet)) { w.Cue("splash", h.Eyes, 1.3f); w.Cue("dive", h.Eyes, .6f); h.Shake = MathF.Max(h.Shake, 1.1f); } }
        if (w.Tick % 20 == 0 && w.Fact("behind") == "" && !w.Hunter.Hanging && On(w.Hunter.Feet)) { w.Facts["behind"] = "1"; w.Tell("Behind the water it is quiet.", 240); }
    }

    // ---------------------------------------------------------------- the picture

    private static float Dice(int k, uint row) => Maker.Dice(k, 3420 + row);
    private static readonly Look Dead = new("cedar", new Wear(.75f, .35f, .46f) { Uneven = 1, Relief = 1.8f, Tint = new(.40f, .37f, .33f, .80f) }), Bast = new("rope", new Wear(.6f, 0, .15f) { Uneven = .8f, Tint = new(.52f, .40f, .26f, .9f) });
    private static readonly House Tree = new("behind-trunk", (m, fine, _) =>
    {
        Vector3 On_(float t) => Trunk(t) - Middle;
        Vector3 Out(float u, float v) { var ahead = Vector3.Normalize(Trunk(v + .01f) - Trunk(v - .01f)); var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, ahead)); var (sin, cos) = MathF.SinCos(MathF.Tau * u); return side * cos + Vector3.Cross(ahead, side) * sin; }
        float Rough(float u, float v) { float a = MathF.Tau * u; return 1 + .10f * MathF.Sin(a * 3 + v * 5) + .07f * MathF.Sin(a * 7 - v * 9) + .16f * (SeededNoise.Value(new Vector2(v * 26, MathF.Cos(a) * 1.5f + 9), 3431) - .5f) + .35f * MathF.Exp(-v * 22); }
        m.Sheet(Pass.Roots.Dry, (u, v) => On_(v) + Out(u, v) * (Thick(v) * Rough(u, v)), m.Coarse ? 9 : 34, m.Coarse ? 12 : 90, Vector3.UnitY, (u, v) => new(u * 3, -v * 11.4f), (u, v) => new(1, .35f + .5f * MathF.Exp(-v * 5) + .25f * Out(u, v).Y, 1, 1), (u, v, _) => Out(u, v));
        // Its crown broke off when it fell, and long splinters are left.
        var way = Vector3.Normalize(Tip - Root); for (int i = 0; i < 9; i++) { float a = i * 2.4f; var off = new Vector3(MathF.Cos(a), MathF.Sin(a), 0) * (.12f * MathF.Sqrt(Dice(i, 1))); m.Tube(Dead, [On_(.985f) + off, On_(1) + off * 1.1f + way * (.25f + .7f * Dice(i, 2))], t => .055f * (1.05f - t), null, 5, null, i, true); }
        // Small brown shelves of fungus sit in a row where it is damp.
        for (int i = 0; i < 22 && !m.Coarse; i++) { float t = .16f + .30f * Dice(i, 88), a = .2f + .9f * Dice(i, 89); var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, way)) * (i % 2 * 2 - 1); var off = side * MathF.Cos(a) - Vector3.UnitY * (MathF.Sin(a) - .5f); m.Stone(Looks.Damp, On_(t) + off * Thick(t) * 1.02f, new Vector3(.20f, .045f, .16f) * (.5f + Dice(i, 90)), i, .1f, new(1.1f, .66f, .38f), 10); }
        // What is left of its branches, all on the way down to the light.
        for (int i = 0; i < 13; i++)
        {
            float t = .30f + .66f * i / 13f; if (MathF.Abs(t - Lies) < .05f) continue; float a = i * 2.2f + .6f, long_ = .25f + 1.5f * Dice(i, 3) * Dice(i, 4); var out_ = Vector3.Normalize(new Vector3(MathF.Cos(a), MathF.Sin(a) * .8f, 0) + way * .55f); var from = On_(t) + out_ * Thick(t) * .5f;
            m.Tube(Dead, [from, from + out_ * long_ * .5f + new Vector3(0, -.05f, 0), from + out_ * long_ + new Vector3(0, -.14f * long_, 0)], u => .075f * (1.1f - u) * (1 - .4f * t), null, m.Coarse ? 5 : 9, null, 50 + i, true);
        }
        // The roots stand in the air, with earth between them.
        for (int i = 0; i < 17; i++)
        {
            float a = i * 2.399f, r = .5f + 1.3f * Dice(i, 5); var out_ = new Vector3(MathF.Cos(a), MathF.Sin(a), -.25f - .5f * Dice(i, 6)); var from = On_(.02f); m.Tube(Dead, [from - out_ * .1f, from + out_ * (r * .45f) + new Vector3(0, .10f * Dice(i, 7), 0), from + out_ * r + new Vector3(.2f * (Dice(i, 8) - .5f), -.30f * Dice(i, 9), -.2f)], u => .15f * (1.05f - u) * (.5f + .7f * Dice(i, 10)), new(.72f, .62f, .52f), m.Coarse ? 5 : 9, null, 80 + i, true);
        }
        m.Stone(Looks.Damp, On_(0) + new Vector3(0, -.1f, -.25f), new(1.5f, 1.4f, .7f), .3f, .4f, new(.45f, .36f, .28f), m.Coarse ? 9 : 20);
        // A rope has lain here before yours. It has worn a groove, and the end of it is still there.
        var at = On_(Lies); var along = Beam.Along; fine.Lash(Bast, at + along * .16f, along, Thick(Lies) * 1.03f, .016f, 5); fine.Cord(Bast, .015f, at + along * .20f - new Vector3(Thick(Lies), 0, 0), at + along * .21f - new Vector3(Thick(Lies) + .03f, .35f, 0), at + along * .20f - new Vector3(Thick(Lies) - .02f, .74f, 0));
        for (int i = 0; i < 9; i++) fine.Stalk(Bast, at + along * .20f - new Vector3(Thick(Lies) - .02f, .72f, 0), at + along * (.20f + .06f * (Dice(i, 11) - .5f)) - new Vector3(Thick(Lies) - .02f + .10f * (Dice(i, 12) - .5f), .92f + .14f * Dice(i, 13), 0), .006f, new(.9f, .8f, .6f));
        for (int i = 0; i < 6; i++) Chasm.Fern(fine, On_(.10f + .07f * i) + new Vector3(0, Thick(.2f) * .8f, 0), new Vector3(i % 2 * 2 - 1, .4f, 0), .22f + .2f * Dice(i, 14), 700 + i);
    }, 20) { Casts = 0b0111 };

    private static readonly Look Wet = new("granite", new Wear(.35f, .20f, .30f, .40f) { Uneven = 1, Relief = 1.5f, Tint = new(.235f, .25f, .25f, .45f) }, 1, true);
    private static readonly House Room = new("behind-room", (m, fine, _) =>
    {
        // Slabs that lie as they broke, and the edge of the shelf.
        for (int i = 0; i < 11; i++) { float x = -Wide - .2f + (2 * Wide + .4f) * i / 10f; var turn = Quaternion.CreateFromYawPitchRoll(.35f * (Dice(i, 22) - .5f), .08f * (Dice(i, 23) - .5f), .07f * (Dice(i, 24) - .5f)); Chasm.Block(m, Wet, new(x, -.62f + .10f * Dice(i, 25), Front - Middle.Z + .05f + .35f * Dice(i, 21)), Vector3.Transform(Vector3.UnitX, turn), Vector3.Transform(-Vector3.UnitZ, turn), Vector3.Transform(Vector3.UnitY, turn), new(.52f, .75f + .3f * Dice(i, 26), .74f), 3500 + i, Vector3.One * (1.15f + .5f * Dice(i, 27))); }
        for (int i = 0; i < 7; i++) { float a = i * 2.4f; m.Slab(Wet, new(-2.9f + 5.6f * Dice(i, 28), .0f, -1.4f + 2.4f * Dice(i, 29)), new(.7f + .7f * Dice(i, 30), .17f, .6f + .5f * Dice(i, 34)), a, new Vector3(1, 1, .92f) * (1.9f + .6f * Dice(i, 35)), 4, null, m.Coarse ? 7 : 14); }
        // The roof: layers of the same rock that did not fall, and the water runs over the top one.
        for (int row = 0; row < 4; row++) for (int i = 0; i < 5; i++)
        {
            int id = 3600 + row * 10 + i; float x = -Wide - .3f + (2 * Wide + .6f) * (i + .5f * Dice(id, 61)) / 4.4f, up = 6.35f - .62f * row, out_ = Lip - Middle.Z - .30f - .75f * row + .5f * (Dice(id, 62) - .5f) + (MathF.Abs(x + .8f) > 2.2f ? -.35f : 0); var turn = Quaternion.CreateFromYawPitchRoll(.14f * (Dice(id, 63) - .5f), .05f, .05f * (Dice(id, 64) - .5f)); const float deep = 2.6f;
            Chasm.Block(m, Wet, new(x, up - .38f, out_ - deep), Vector3.Transform(Vector3.UnitX, turn), Vector3.Transform(Vector3.UnitY, turn), Vector3.Transform(Vector3.UnitZ, turn), new(1.12f, .36f, deep), id, Vector3.One * (.75f + .4f * Dice(id, 65)), true); if (row == 0 && i is 0 or 1 or 4 && row == 0) Chasm.Fern(fine, new(x, up, out_ - .1f), Vector3.UnitZ, .55f, id);
        }
        // The back of it, where the land itself would show.
        for (int row = 0; row < 5; row++) for (int i = 0; i < 6; i++) { int id = 3700 + row * 10 + i; float x = -Wide - .2f + (2 * Wide + .4f) * (i + .7f * Dice(id, 71)) / 5.6f; var turn = Quaternion.CreateFromYawPitchRoll(.22f * (Dice(id, 72) - .5f), .12f * (Dice(id, 73) - .3f), .10f * (Dice(id, 74) - .5f)); Chasm.Block(m, Wet, new(x, .35f + .82f * row + .25f * Dice(id, 75), Back - Middle.Z - .45f + .35f * Dice(id, 76)), Vector3.Transform(Vector3.UnitX, turn), Vector3.Transform(Vector3.UnitY, turn), Vector3.Transform(Vector3.UnitZ, turn), new(.85f + .35f * Dice(id, 77), .50f + .12f * Dice(id, 78), .6f), id, Vector3.One * (.95f + .5f * Dice(id, 79))); }
        var c = Child - Middle; const float tall = 1.45f; Things.Put(m, c, .06f, q => Island.Finds.Child(q, default, 3), 0, 0, tall);
        // The root: out of a crack at the back, down the wall, and round the shoulders of the child.
        Vector3[] arm = [.. ((Vector3[])[new(-1.05f, 1.75f, -.95f), new(-.92f, 1.42f, -.60f), new(-.70f, 1.02f, -.40f), new(-.40f, .66f, -.30f), new(-.16f, .52f, -.215f), new(.10f, .505f, -.20f), new(.215f, .475f, -.03f), new(.175f, .42f, .135f), new(.06f, .375f, .185f), new(-.03f, .35f, .195f)]).Select(p => c + p * tall)];
        var bends = Curve.Through(arm); m.Tube(Pass.Roots.Wood, [.. Enumerable.Range(0, 56).Select(i => bends.At(bends.Length * i / 55f).Position)], t => .088f * (1 - t) + .014f, new(1, .30f, .4f), m.Coarse ? 6 : 14, (t, a) => 1 + .13f * MathF.Sin(a * 3 + t * 20) + .10f * MathF.Sin(t * 47), 5, true);
        for (int i = 0; i < 9; i++) { float s = i / 8f * .60f; int k = (int)(s * 9); var from = Vector3.Lerp(arm[k], arm[k + 1], s * 9 - k); var go = new Vector3(Dice(i, 31) - .5f, -.35f - .4f * Dice(i, 32), .05f + .2f * Dice(i, 33)) * 1.1f; m.Tube(Pass.Roots.Wood, [from, from + go * .5f + new Vector3(.06f, 0, .04f), from + go], u => .022f * (1.08f - u), new(1, .15f, .4f), m.Coarse ? 4 : 7, null, 9 + i, true); }
        // Nineteen lines and one, in a face of the rock that somebody has rubbed clean.
        var wall = Lines - Middle; Chasm.Block(m, Wet, wall + new Vector3(0, -.15f, -.75f), Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, new(.95f, 1.05f, .70f), 3551, Vector3.One * 1.25f); if (m.Coarse) return;
        for (int i = 0; i < 19; i++) { float x = -.44f + .097f * (i % 10) + .02f * Dice(i, 41), y = i < 10 ? .14f : -.17f, l = .19f + .05f * Dice(i, 42), lean = .05f * (Dice(i, 43) - .5f); Cut(m, wall + new Vector3(x, y, .012f), wall + new Vector3(x + lean, y + l, .012f), .013f); } Cut(m, wall + new Vector3(-.40f, -.46f, .012f), wall + new Vector3(-.39f, -.39f, .012f), .012f);
        for (int i = 0; i < 5; i++) Chasm.Fern(fine, new(-Wide + .5f + 1.5f * i + .4f * Dice(i, 51), .05f + (i % 2) * 1.6f, -2.05f + (i % 2) * .1f), Vector3.UnitZ, .30f + .25f * Dice(i, 52), 760 + i);
    }, 6) { Plain = 45 };
    /// <summary>A bowl lies there, turned over, so that nothing falls into it. When she lies in her grave, one stands before the child, and it is full.</summary>
    private static readonly House[] Bowls = [new("behind-bowl", (m, _, _) => m.Turned(Looks.Jar, Child - Middle + new Vector3(.62f, .02f, .40f), [new(.075f, 0), new(.066f, .030f), new(.040f, .052f), new(.036f, .062f), new(0, .060f)], null, 18), 6) { Plain = 45 }, new("behind-full", (m, _, _) => Things.Put(m, Child - Middle + new Vector3(.03f, .035f, .50f), .4f, q => Things.Rice(q, true), 0, 0, 1.25f), 6) { Plain = 45 }];
    private static void Cut(Maker m, Vector3 a, Vector3 b, float wide) => m.Tube(Pale, [a, Vector3.Lerp(a, b, .5f) + new Vector3(.004f, 0, 0), b], t => wide * .5f * (.5f + MathF.Sin(MathF.PI * Math.Clamp(t, .1f, .9f)) * .6f), null, 5, null, 0, true);
    private static readonly Look Pale = new("granite", new Wear(.1f, 0) { Uneven = .4f, Tint = new(.62f, .62f, .59f, .8f) }, 1, true);

    public static IEnumerable<Action> Parts() { for (int i = 0; i < 2; i++) { yield return () => Tree.Ahead(); yield return () => Room.Ahead(); foreach (var bowl in Bowls) yield return () => bowl.Ahead(); } }
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (Vector3.Distance(canvas.Eye, Middle) > 220) return; Tree.Draw(canvas, Matrix4x4.CreateTranslation(Middle)); if (Vector3.Distance(canvas.Eye, Middle) < 90) { Room.Draw(canvas, Matrix4x4.CreateTranslation(Middle)); if (Vector3.Distance(canvas.Eye, Middle) < 25) Bowls[w.Fact("roots.grave") == "closed" ? 1 : 0].Draw(canvas, Matrix4x4.CreateTranslation(Middle)); Shines(canvas, w); }
    }

    /// <summary>The water is as bright as the sky that it falls from, and it lights what is behind it. It never does that evenly.</summary>
    private static void Shines(Canvas canvas, ProjectGame w)
    {
        if (Vector3.Distance(canvas.Eye, Middle) > 40) return; float day = Easing.Smooth(Math.Clamp((MathF.Min(w.Hour - 5.6f, 18.6f - w.Hour)) / 1.6f, 0, 1)), t = canvas.Time; var light = Vector3.Lerp(new Vector3(.030f, .045f, .075f), new Vector3(3.6f, 4.3f, 4.9f), day);
        for (int i = 0; i < 2; i++) canvas.Lights.Add(LocalLight.Point(new Vector3(Middle.X - 1.5f + 2.3f * i, Middle.Y + 1.9f, Front - .5f), light * (1 + .10f * MathF.Sin(t * 7.3f + i * 2) + .07f * MathF.Sin(t * 12.1f + i)), 7.5f, false) with { Scatter = 0, Specular = .3f });
    }

    public static (Vector3, double) Stage(ProjectGame w, string[] words)
    {
        string how = words.Contains("taken") ? "taken" : words.Contains("bound") ? "bound" : words.Contains("none") ? "" : "given"; if (how != "") { w.Facts["hands.rope"] = how; w.Facts["hunt.roots"] = how == "given" ? "settled" : how == "taken" ? "killed" : "bound"; } if (words.Contains("leap")) w.Facts["hands.leap"] = "given";
        bool shelf = words.Contains("shelf"); var at = shelf ? Middle + new Vector3(1.6f, 0, .9f) : Ground.On(Rim); var to = (shelf ? Child : Beam.At) - at; return (at, Math.Atan2(-to.X, -to.Z));
    }
}
