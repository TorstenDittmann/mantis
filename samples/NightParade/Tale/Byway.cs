using System.Numerics;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// What stands beside the road from Momiji to the pond. In a field a scarecrow wears the clothes of the last hunter, without sandals. And where the land of the town
/// ends, each village has scratched into its own side of the stone how high the water was, one mark for each summer.
/// </summary>
internal static class Byway
{
    private static bool There(ProjectGame w) => w.Chapter == Chapter.Free;
    private static Vector3 Ahead(float s) => Unit(Flat(Yokai.Walker.At(s + 1) - Yokai.Walker.At(s - 1)));
    private static Matrix4x4 Set(Vector3 at, Vector3 face) => Matrix4x4.CreateRotationY(MathF.Atan2(face.X, face.Z)) * Matrix4x4.CreateTranslation(at);

    /// <summary>Where the two stand, for the pictures and the players that play along.</summary>
    public static Vector3 Post => Stone.Value.At;
    public static Vector3 Straw => Stubble.Value;

    // ---------------------------------------------------------------- the last hunter

    private const float Field = 56;
    private static readonly Lazy<Vector3> Stubble = new(() =>
    {
        var road = Yokai.Walker.At(Field); var middle = Fields.Rice.MinBy(f => Far(f.Middle, road)).Middle; var to = Unit(Flat(road - middle)); var at = middle; for (float d = 0; d < 12 && Fields.In(at.X + to.X * .9f, at.Z + to.Z * .9f) > .95f; d += .2f) at += Scale(to, .2f); return Ground.On(at);
    });
    /// <summary>By day it stands where it was put. At night that is another matter, see <see cref="WayBack"/>. Who has given the sandals back sees its back.</summary>
    private static (Vector3 At, Vector3 Face) Crow(ProjectGame w)
    {
        if (WayBack.Crow(w) is { } tonight) return tonight; var at = Stubble.Value; var to = Unit(Flat(Yokai.Walker.At(Yokai.Walker.On(at).S) - at)); return (at, WayBack.Dark(w) && w.Fact("sandals") == "back" ? -to : to);
    }

    // ---------------------------------------------------------------- the stone

    private const float Border = 71.5f;
    private static readonly Lazy<(Vector3 At, Vector3 On)> Stone = new(() => { var on = Ahead(Border); return (Ground.On(Yokai.Walker.At(Border) - Scale(Right(on), 2.0f)), Unit(on + Scale(Right(on), .28f))); });
    // Nine summers, the newest last. Above, the water of the town. Below, the water at the wheel. Until this year they rose and fell together.
    private static readonly float[] Town_ = [.64f, .74f, .60f, .67f, .78f, .57f, .53f, .705f, .20f], Wheel = [.63f, .75f, .59f, .67f, .785f, .56f, .525f, .71f, .97f];

    /// <summary>Whatever ate the ends has laid something on the stone for them, once the road has been empty for a while.</summary>
    private static bool Gift(ProjectGame w) => w.Fact("otter") == "fed" && w.Fact("hunt.suzu") != "" && w.Running is not Basket && (w.Hour > 16 || w.Hour < 5);

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!There(w)) yield break; var h = w.Hunter; foreach (var eel in Trap.Handles(w)) yield return eel;
        var (at, on) = Stone.Value;
        if (Far(h.Feet, at) < 5)
        {
            // Each side can only be read by who stands before it.
            bool wheel = Dot(h.Feet - at, on) > 0; string id = wheel ? "stone.wheel" : "stone.town";
            if (WayBack.Dark(w)) { if (w.Fact("stone.wet") == "") yield return new("road.wetstone", at + new Vector3(0, .85f, 0), "Touch it", g => { g.Facts["stone.wet"] = "1"; g.Cue("rub", at, .3f); g.Tell("Wet, up to here.", 190); }) { Reach = 2.6f }; }
            else if (w.Fact(id) == "") yield return new("road." + id, at + Scale(on, wheel ? .2f : -.2f) + new Vector3(0, .75f, 0), "Look closely", g => { g.Facts[id] = "1"; g.Cue("rub", at, .3f); g.Tell(wheel ? "Nine scratches, one for each summer. The last one is the highest." : "Nine scratches, one for each summer. The last one is the lowest.", 230); }) { Reach = 2.6f };
        }
        if (Gift(w) && Far(h.Feet, at) < 5) yield return new("road.wet", at + new Vector3(0, 1.17f, 0), "Take the paper", g => { g.Facts["otter"] = "even"; g.Charms++; g.Cue("paper", at, .8f); g.Tell("It is wet.", 170); }) { Reach = 2.6f };
        var (crow, face) = Crow(w); if (Far(h.Feet, crow) > 5) yield break;
        if (w.Fact("sandals") == "1") yield return new("road.barefoot", crow + new Vector3(0, .42f, 0), WayBack.Dark(w) ? "Put the sandals down" : "Hang the sandals back", g => { g.Facts["sandals"] = "back"; g.Cue("cloth", crow, .7f); }) { Reach = 2.6f };
        if (w.Fact("crow.sleeve") == "") yield return new("road.sleeve", crow + Scale(Right(face), -.55f) + new Vector3(0, 1.08f, 0), "Reach into the sleeve", g => { g.Facts["crow.sleeve"] = "1"; g.Charms++; g.Cue("paper", crow, .8f); g.Tell("A paper, and nothing on it yet.", 190); }) { Reach = 2.6f };
    }

    /// <summary>What a curious player has not looked at yet: the handle, where one stands for it, and where one looks.</summary>
    public static (string Id, Vector3 Stand, Vector3 Look)? Next(ProjectGame w, bool gives)
    {
        var (crow, face) = Crow(w); var (at, on) = Stone.Value; var up = new Vector3(0, .75f, 0);
        if (w.Fact("crow.sleeve") == "") return ("road.sleeve", crow + Scale(face, .9f) - Scale(Right(face), .55f), crow - Scale(Right(face), .55f) + new Vector3(0, 1.08f, 0));
        if (gives && w.Fact("sandals") == "1") return ("road.barefoot", crow + Scale(face, 1.1f), crow + new Vector3(0, .42f, 0));
        if (w.Fact("stone.town") == "") return ("road.stone.town", at - Scale(on, 1.2f), at + up - Scale(on, .2f));
        return w.Fact("stone.wheel") == "" ? ("road.stone.wheel", at + Scale(on, 1.2f), at + up + Scale(on, .2f)) : null;
    }

    // ---------------------------------------------------------------- the picture

    private static readonly Look Coat = new("canvas", new Wear(.45f, .5f) { Both = true, Uneven = 1, Tint = new(.058f, .082f, .150f, .35f) }), Lining = new("canvas", new Wear(.5f, .2f) { Both = true, Uneven = .8f, Tint = new(.16f, .13f, .10f, .4f) });
    private static float Fold(float a, float v, float k) => .012f * MathF.Sin(a * 5 + k) * v + .008f * MathF.Sin(a * 11 + v * 3 + k * 2) * v;
    private static readonly House Figure = new("scarecrow", (m, fine, _) =>
    {
        m.Tube(Looks.Bamboo, [new(.01f, -.3f, 0), new(0, .7f, .004f), new(-.012f, 1.60f, 0)], _ => .024f, null, 14, null, 0, true); m.Tube(Looks.Bamboo, [new(-.80f, 1.265f, .012f), new(.80f, 1.225f, .012f)], _ => .017f, null, 12, null, 0, true); foreach (float y in (float[])[1.262f, 1.244f, 1.226f]) m.Tube(Looks.Rope, [new(-.030f, y, .030f), new(0, y + .004f, .040f), new(.030f, y, .030f), new(.030f, y, -.026f), new(-.030f, y, -.026f), new(-.030f, y, .030f)], _ => .0055f, null, 7);
        // The coat hangs from the bar. It is open in front, one side a little lower than the other, and has been out in the rain since the summer.
        static float Gap(float v) => .62f - .92f * Math.Clamp(v / .42f, 0, 1);
        Vector3 Body(float u, float v) { float gap = Gap(v), a = gap + u * (MathF.Tau - 2 * gap), low = .50f + .035f * MathF.Sin(a) + .012f * MathF.Sin(a * 9), y = float.Lerp(1.30f, low, v), wide = .205f + .055f * v - .045f * MathF.Exp(-MathF.Pow((y - .88f) / .07f, 2)), deep = .095f + .070f * v - .025f * MathF.Exp(-MathF.Pow((y - .88f) / .07f, 2)), f = Fold(a, .3f + v, 1) + .010f * u; return new(MathF.Sin(a) * (wide + f), y - .05f * MathF.Abs(MathF.Sin(a)) * (1 - v), MathF.Cos(a) * (deep + f)); }
        m.Sheet(Coat, Body, 44, 16, Vector3.UnitZ, (u, v) => new(u * 1.4f, v * .8f), (u, v) => new(Vector3.One * (1 - .35f * MathF.Max(0, v - .7f) / .3f), 1), (u, v, n) => { float a = Gap(v) + u * (MathF.Tau - 2 * Gap(v)); var o = new Vector3(MathF.Sin(a), 0, MathF.Cos(a)); return Vector3.Dot(n, o) < 0 ? -n : n; });
        // Four claws went in below the ribs. Nobody has mended that.
        for (int k = 0; k < 4; k++)
        {
            int c = k; float Along(float v) => .20f + c * .022f + .25f * v; m.Sheet(Looks.Smoked, (u, v) => { var p = Body(.052f + c * .034f + .034f * v + (u - .5f) * .021f * MathF.Pow(MathF.Sin(PI_ * Math.Clamp(v, .02f, .98f)), .6f), Along(v)); return p + Vector3.Normalize(p with { Y = 0 }) * .007f; }, 2, 5, Vector3.UnitZ, (u, v) => new(u, v), (_, _) => new(.05f, .04f, .04f, 1), (_, _, n) => n.Z < 0 ? -n : n);
            for (int i = 0; i < 4; i++) { float v = .2f + .2f * i; var p = Body(.052f + c * .034f + .034f * v, Along(v)); var o = Vector3.Normalize(p with { Y = 0 }); m.Stalk(Looks.Straw, p, p + o * (.03f + .04f * Maker.Dice(i + c * 9, 714)) + new Vector3(.04f * (Maker.Dice(i + c * 9, 715) - .5f), -.05f * Maker.Dice(i + c * 9, 716), 0), .0055f, new(.80f, .64f, .36f), new(0, -.008f, 0)); }
        }
        // The collar runs down on both sides of the opening.
        foreach (int s in (int[])[-1, 1]) m.Sheet(Lining, (u, v) => { var p = Body(s > 0 ? 0 : 1, u * (s > 0 ? .30f : .49f)); return p + new Vector3(s * (-.030f + .05f * v), .004f, .010f + .006f * MathF.Sin(v * MathF.PI)); }, 8, 2, Vector3.UnitZ, (u, v) => new(u * .5f, v * .05f));
        foreach (int s in (int[])[-1, 1])
        {
            // Sleeves with nobody in them: a sack that hangs over the bar, open at its end.
            Vector3 Arm(float u, float v) { float a = v * MathF.Tau, x = s * float.Lerp(.15f, .60f, u), bar = 1.262f - s * .025f * u, drop = .20f + .035f * u + .010f * MathF.Sin(u * 9 + s), y = bar + .028f - drop * (1 - MathF.Cos(a)), z = MathF.Sin(a) * (.040f + .020f * MathF.Sin(a * .5f) + .010f * MathF.Sin(u * 14 + a * 2)) + .012f; return new(x + .012f * s * MathF.Sin(a * 3), y, z); }
            m.Sheet(Coat, Arm, 9, 14, Vector3.UnitZ, (u, v) => new(u * .5f, v * .9f), (u, _) => new(Vector3.One * (1 - .25f * u), 1), (u, v, n) => { float a = v * MathF.Tau; var o = new Vector3(0, MathF.Cos(a), MathF.Sin(a)); return Vector3.Dot(n, o) < 0 ? -n : n; });
            // Mending in white thread, short stitches in rows, as on your own sleeve.
            for (int row = 0; row < 3; row++) for (int k = 0; k < 7 - row; k++) { float u = .34f + k * .075f + .010f * Maker.Dice(k * 9 + row, 705), v = .20f + row * .060f + .003f * Maker.Dice(k * 9 + row, 706); var (a, b) = (Arm(u, v), Arm(u + .045f, v)); fine.Tube(Looks.Linen, [a + new Vector3(0, .001f, .003f), b + new Vector3(0, .001f, .003f)], _ => .0045f, null, 4); }
            for (int k = 0; k < 22; k++) { float d = Maker.Dice(k * 3 + s, 701), e = Maker.Dice(k * 5 + s, 702); var p = new Vector3(s * .56f, 1.225f - s * .025f - .17f * Maker.Dice(k * 11 + s, 717), .012f + .05f * (Maker.Dice(k * 13 + s, 718) - .5f)); m.Stalk(Looks.Straw, p, p + new Vector3(s * (.10f + .10f * d), -.05f - .10f * e, .10f * (Maker.Dice(k * 7, 703) - .5f)), .0068f, new(.80f, .64f, .36f), new(0, -.02f, 0)); }
        }
        // A red cord round the middle, and in it a sheath without a sword.
        for (int ring = 0; ring < 3; ring++) { float y = .895f - ring * .016f; var path = new Vector3[17]; for (int i = 0; i < 17; i++) { float a = i * MathF.Tau / 16; path[i] = new(MathF.Sin(a) * .192f, y + .006f * MathF.Sin(a + ring), MathF.Cos(a) * .128f); } m.Tube(Looks.Thread, path, _ => .0085f, null, 5); }
        foreach (int s in (int[])[-1, 1]) m.Cord(Looks.Thread, .006f, new Vector3(.03f, .88f, .134f), new Vector3(.03f + s * .03f, .78f, .150f), new Vector3(.03f + s * .036f, .64f + .03f * s, .148f));
        m.Tube(Looks.Black, [new(-.170f, .985f, .150f), new(-.200f, .86f, -.06f), new(-.245f, .73f, -.30f), new(-.285f, .635f, -.52f)], _ => .0165f, null, 14, null, 0, true); m.Tube(Looks.Dark, [new(-.1690f, .989f, .157f), new(-.170f, .985f, .150f)], _ => .0100f, null, 10, null, 0, true);
        // Its head is a bag of straw. Nobody has given it a face.
        m.Sheet(Looks.Linen, (u, v) => { float a = u * MathF.Tau, b = v * MathF.PI, r = .098f + .006f * MathF.Sin(a * 3 + v * 5) + .004f * MathF.Sin(a * 8); return new(-.012f + MathF.Cos(a) * MathF.Sin(b) * r, 1.475f + MathF.Cos(b) * r * 1.22f, MathF.Sin(a) * MathF.Sin(b) * r); }, 16, 9, Vector3.UnitY, (u, v) => new(u * .6f, v * .3f), (_, v) => new(new Vector3(.74f, .66f, .52f) * (1 - .3f * v), 1), (u, v, n) => { float a = u * MathF.Tau, b = v * MathF.PI; return Vector3.Dot(n, new(MathF.Cos(a) * MathF.Sin(b), MathF.Cos(b), MathF.Sin(a) * MathF.Sin(b))) < 0 ? -n : n; });
        for (int ring = 0; ring < 2; ring++) { var path = new Vector3[17]; for (int i = 0; i < 17; i++) { float a = i * MathF.Tau / 16; path[i] = new(-.012f + MathF.Sin(a) * .050f, 1.362f - ring * .010f, MathF.Cos(a) * .050f); } m.Tube(Looks.Rope, path, _ => .006f, null, 7); }
        // Two loops at the foot of the pole, where something hung.
        foreach (int s in (int[])[-1, 1]) m.Cord(Looks.Hemp, .0035f, new Vector3(s * .012f, .50f, .026f), new Vector3(s * .045f, .43f, .034f), new Vector3(s * .060f, .385f, .036f), new Vector3(s * .036f, .40f, .036f), new Vector3(s * .012f, .49f, .028f));
    }, 2), Brim = new("scarecrow-hat", (m, _, _) => Things.Hat(m), 1), Hung = new("scarecrow-sandals", (m, _, _) => { foreach (int s in (int[])[-1, 1]) { int k = s; Things.Put(m, new(s * .050f, .30f, .050f), 0, q => { q.At = Matrix4x4.CreateRotationX(MathF.PI / 2) * q.At; Offering.Sandal(q, k); }); } }, 1);

    private static readonly Look Soaked = new("granite", new Wear(.35f, .3f, .2f, .75f), 1, true);
    private static readonly House Marker = Border_(false), Wet = Border_(true);
    // By night only the sky lights the face that one sees, and the stone would be a black block. In steps, since every new colour is a new picture of it.
    private const float PI_ = MathF.PI;
    private static float Pale(float hour) => 1 + 2.4f * MathF.Round(8 * Math.Clamp((MathF.Abs(hour - 12) - 6.9f) / 1.2f, 0, 1)) / 8;
    private static House Border_(bool wet) => new(wet ? "border-stone-wet" : "border-stone", (m, fine, _) =>
    {
        // A post of granite, hewn on four sides, its head rounded by the hands of everybody who has rested here.
        Vector3 Skin(float u, float v)
        {
            float a = u * MathF.Tau, c = MathF.Cos(a), s = MathF.Sin(a), k = MathF.Pow(MathF.Pow(MathF.Abs(c), 7) + MathF.Pow(MathF.Abs(s), 7), -1 / 7f), top = Math.Clamp((v - .82f) / .18f, 0, 1), y = v < .82f ? float.Lerp(-.25f, 1.06f, v / .82f) : 1.06f + .10f * MathF.Sin(top * MathF.PI / 2), in_ = MathF.Cos(top * MathF.PI / 2), taper = 1 - .07f * Math.Clamp(y, 0, 1);
            float chip = MathF.Max(0, MathF.Cos(a - .72f)) * MathF.Exp(-MathF.Pow((y - .98f) / .09f, 2)); float rough = 1 + .010f * MathF.Sin(a * 7 + y * 9) + .008f * MathF.Sin(y * 23 + a * 2) - .16f * MathF.Pow(chip, 6) + .012f * (Mantis.Core.SeededNoise.Value(new Vector2(c * 9 + s * 3, y * 14), 5) - .5f); return new(c * k * .165f * taper * in_ * rough, y, s * k * .120f * taper * in_ * rough);
        }
        // Hands and sleeves have worn the head and the four edges pale, so that the stone keeps its form by moonlight.
        static Vector4 Stained(float u, float v)
        {
            float a = u * MathF.Tau, edge = MathF.Exp(-MathF.Pow((MathF.Abs(MathF.Cos(a)) - MathF.Abs(MathF.Sin(a))) / .13f, 2)), worn = MathF.Max(edge * .7f, Math.Clamp((v - .78f) / .1f, 0, 1)) * Math.Clamp(v * 2 - .2f, 0, 1);
            return new((new Vector3(.50f, .53f, .54f) + new Vector3(.75f, .75f, .70f) * worn) * (.55f + .45f * Math.Clamp(v * 2.4f, 0, 1)) + new Vector3(-.02f, .02f, -.05f) * MathF.Max(0, .4f - v), 1);
        }
        // Tonight the water has stood at it, up to the highest line on either side.
        if (wet)
        {
            static float Wetted(float u) => (.25f + .955f + .024f * MathF.Sin(MathF.Round(u * 32) * 2.4f)) * .82f / 1.31f;
            Vector3 Film(float u, float v) { var p = Skin(u, v); return p + Vector3.Normalize(p with { Y = 0 }) * .0030f; }
            m.Sheet(Soaked, (u, v) => Film(u, v * Wetted(u)), 32, 12, Vector3.UnitZ, (u, v) => new(u * 1.6f, v * 2.1f), (u, v) => Stained(u, v * Wetted(u)) * new Vector4(.62f, .64f, .68f, 1), (u, v, n) => { var o = Skin(u, v) - new Vector3(0, .5f, 0); o.Y = v > .85f ? .4f : 0; return Vector3.Dot(n, o) < 0 ? -n : n; });
        }
        m.Sheet(Looks.Granite, Skin, 32, 18, Vector3.UnitZ, (u, v) => new(u * 1.6f, v * 2.1f), (u, v) => Stained(u, v), (u, v, n) => { var o = Skin(u, v) - new Vector3(0, .5f, 0); o.Y = v > .85f ? .4f : 0; return Vector3.Dot(n, o) < 0 ? -n : n; });
        foreach (int side in (int[])[-1, 1])
        {
            var marks = side < 0 ? Town_ : Wheel; Vector3 Face(float x, float y) { float t = 1 - .07f * y, z = .120f * t * MathF.Pow(MathF.Max(0, 1 - MathF.Pow(MathF.Abs(x) / (.165f * t), 7)), 1 / 7f), a = side * MathF.PI / 2; return new(x, y, side * (z * (1 + .010f * MathF.Sin(a * 7 + y * 9) + .008f * MathF.Sin(y * 23 + a * 2)) + .0014f)); }
            for (int i = 0; i < marks.Length; i++)
            {
                // Old scratches are dark and full of moss, and the last one is still white.
                bool last = i == marks.Length - 1; float x = .022f * (Maker.Dice(i + side * 20, 708) - .5f), y = marks[i] * 1.02f, half = last ? .128f : .085f + .030f * Maker.Dice(i + side * 20, 709), tilt = .010f * (Maker.Dice(i + side * 20, 710) - .5f); var path = new Vector3[7]; for (int k = 0; k < 7; k++) { float t = k / 3f - 1; path[k] = Face(x + half * t, y + tilt * t + .0022f * (Maker.Dice(i * 11 + k, 707) - .5f)); }
                m.Tube(last ? Looks.Cake : Looks.Dark, path, t => (last ? .0082f : .0068f) * MathF.Sqrt(MathF.Max(.04f, 1 - MathF.Pow(t * 2 - 1, 4))), last ? new Vector3(.85f) : null, 5);
            }
        }
        for (int i = 0; i < 5; i++) { float a = i * 1.3f + .4f; m.Stone(Looks.Field, new(MathF.Cos(a) * .25f, -.01f, MathF.Sin(a) * .21f), new(.20f + .05f * (i % 2), .10f, .16f), a, .9f, new(.5f, .5f, .46f)); }
    }, 1);

    internal static House[] Shown => [Figure, Marker, Wet];
    private static readonly House Paper = new("border-paper", (m, _, _) => { m.Sheet(Looks.Paper, (u, v) => { float x = (u - .5f) * .075f, z = (v - .5f) * .20f; return new(x + z * .3f, 1.168f - 2.6f * z * z - 3.2f * x * x + .002f * MathF.Sin(u * 9 + v * 13), z - x * .3f); }, 10, 22, Vector3.UnitY, (u, v) => new(u * .1f, v * .3f), (_, v) => new(Vector3.One * (.62f + .2f * v), 1)); m.Stone(Looks.Pebble, new(.004f, 1.176f, 0), new(.045f, .024f, .034f), .4f, .3f, new(.4f, .4f, .4f)); }, 1);

    public static void Draw(ProjectGame w, Canvas canvas)
    {
        if (!There(w)) return; WayBack.Draw(w, canvas); var (at, on) = Stone.Value; if (canvas.Sees(at, 2, 90)) { (WayBack.Dark(w) ? Wet : Marker).Draw(canvas, Matrix4x4.CreateRotationZ(.045f) * Matrix4x4.CreateRotationX(-.03f) * Set(at, on), light: Pale(w.Hour)); if (Gift(w)) Paper.Draw(canvas, Set(at, on)); }
        var (crow, face) = Crow(w); if (!canvas.Sees(crow, 2.5f, 160)) return;
        float wind = .012f * MathF.Sin(canvas.Time * 1.1f) + .006f * MathF.Sin(canvas.Time * 2.7f); var place = Matrix4x4.CreateRotationX(wind) * Matrix4x4.CreateRotationZ(-.035f + wind) * Set(crow, face); Figure.Draw(canvas, place);
        Brim.Draw(canvas, Matrix4x4.CreateScale(1.05f) * Matrix4x4.CreateRotationX(-MathF.PI / 2 + .16f) * Matrix4x4.CreateRotationZ(.10f) * Matrix4x4.CreateTranslation(-.012f, 1.485f, .012f) * place); if (w.Fact("sandals") == "back") Hung.Draw(canvas, place);
    }
}
