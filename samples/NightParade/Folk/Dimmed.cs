using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>
/// What Momiji shows of the light on the mill road. While people are afraid of it nobody carries one after dark, and the lamps beside the doors are turned to the wall, so that nothing out there can think that it is meant.
/// When it is over the lamps hang as before. Where it was killed the road stays dark and people are behind their doors early. Where it was bound they come home together, each with a lantern, and quickly. Where it was settled somebody walks home alone and in no hurry.
/// </summary>
internal static class Dimmed
{
    private const string Hunt = "lantern";
    public static bool Fears(ProjectGame w) => Tale.Givers.Fears(w, "momiji") == Hunt;
    private static bool Free(ProjectGame w) => Lane.Free(w) && w.Running is not Tale.Basket && !Tale.Quiet.Here(w);
    /// <summary>Whether people go in before it is night. Something that goes on elsewhere does not bring them out again.</summary>
    public static bool Early(ProjectGame w) => Lane.Free(w) && !Tale.Quiet.Here(w) && Answers.How(w, Hunt) == "killed";

    // ---------------------------------------------------------------- the lamps

    /// <summary>Half a tub of dark boards over the side to the street. What is lit is the wall.</summary>
    private static readonly House Shade = new("dimmed-shade", (m, _, _) =>
    {
        for (int i = 0; i < 5; i++) { float a = (i - 2) * .46f; var at = new Vector3(Sin(a) * .215f, 0, Cos(a) * .215f); m.Box(Looks.Smoked, new(.104f, .47f + .03f * (i % 2), .016f), Matrix4x4.CreateRotationY(a) * Matrix4x4.CreateTranslation(at), new Vector3(.62f, .50f, .44f) * (.85f + .3f * Maker.Dice(i, 8201)), .004f); }
        foreach (float y in (float[])[-.15f, .15f]) m.Tube(Looks.Rope, [.. Enumerable.Range(0, 11).Select(i => { float a = (i - 5) * .21f; return new Vector3(Sin(a) * .232f, y, Cos(a) * .232f); })], _ => .010f, new(1.1f, .95f, .7f), 5);
    }, .5f);
    public static void Shades(Canvas canvas, IEnumerable<(Vector3 At, Vector3 Out)> lamps) => Shade.Many(canvas, [.. lamps.Select(l => new Instance(Matrix4x4.CreateRotationY(Atan2(l.Out.X, l.Out.Z)) * Matrix4x4.CreateTranslation(l.At), Vector4.One))], "all");

    // ---------------------------------------------------------------- the way home

    /// <summary>Who comes home along the mill road, when they leave the mill, how fast, on which side of the road, and behind which door they live.</summary>
    private readonly record struct Goer(string Who, float From, float Pace, float Side, float Behind, int House);
    private static readonly Goer[] Group = [new("carter/road", 18.55f, 1.62f, .62f, 0, 11), new("aunt/road", 18.55f, 1.62f, -.50f, .8f, 14), new("sada/road", 18.55f, 1.62f, .25f, 2.1f, 23), new("gonta/road", 20.05f, 1.55f, .45f, 0, 24), new("wife/road", 20.05f, 1.55f, -.40f, .5f, 14)], Single = [new("sada/road", 18.25f, 1.02f, .35f, 0, 23), new("carter/road", 19.0f, 1.16f, -.40f, 0, 11), new("aunt/road", 19.85f, .98f, .30f, 0, 14)];
    private static Goer[] All(ProjectGame w) => !Free(w) || w.Walker.Here ? [] : Answers.How(w, Hunt) switch { "bound" => Group, "settled" => Single, _ => [] };
    private const float Gate = 9, Second = 150;
    private static readonly Lazy<float> Mill = new(() => Yokai.Walker.On(Isle.Of("mill").At).S - 24);
    /// <summary>The last piece: the road comes in beside the maple. From there down the street, across to the door, over the slab if there is one, and over the sill.</summary>
    private static Vector3[] Last(Goer g) { var (_, at, out_) = Momiji.Doors.First(d => d.House == g.House); var n = Momiji.Numbers(at); return [Yokai.Walker.At(Gate), Momiji.On(5.6f, -3.4f), Momiji.On(8.4f, g.Side), Momiji.On(n.X - 1.9f, g.Side), at + out_ * .9f, at, at - out_ * 1.1f]; }
    private static readonly Dictionary<Goer, (Vector3[] Way, float Long)> Ways = [];
    private static (Vector3[] Way, float Long) Way(Goer g) { lock (Ways) { if (Ways.TryGetValue(g, out var was)) return was; var way = Last(g); float all = 0; for (int i = 1; i < way.Length; i++) all += Exact.Far(way[i], way[i - 1]); return Ways[g] = (way, all); } }
    /// <summary>How many metres this one still has to go to be inside, or nothing when they are not on the road.</summary>
    private static float? Left(ProjectGame w, Goer g, float blend = 0) { float gone = ((w.Hour - g.From) * Second + blend / 60) * g.Pace - g.Behind, all = Mill.Value - Gate + Way(g).Long; return gone < 0 || gone > all ? null : all - gone; }
    private static Vector3 Place(Goer g, float left)
    {
        var (way, last) = Way(g); if (left >= last) { float s = Gate + left - last; var at = Yokai.Walker.At(s); var along = Exact.Unit(Exact.Flat(Yokai.Walker.At(MathF.Max(0, s - 1.5f)) - Yokai.Walker.At(s + 1.5f))); return Ground.On(at + Exact.Right(along) * g.Side); }
        float s_ = last - left; for (int i = 1; i < way.Length; i++) { float l = Exact.Far(way[i], way[i - 1]); if (s_ <= l || i == way.Length - 1) return Ground.On(Vector3.Lerp(way[i - 1], way[i], Math.Clamp(s_ / l, 0, 1))); s_ -= l; } return way[^1];
    }
    /// <summary>How far a door stands open because one of them comes home.</summary>
    public static float Width(ProjectGame w, int house) { foreach (var g in All(w)) if (g.House == house && Left(w, g) is < 2.6f) return .62f; return 0; }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        foreach (var g in All(w))
        {
            if (Left(w, g, canvas.Blend) is not { } left) continue; var feet = Place(g, left); if (!canvas.Sees(feet, 3, 130)) continue; var to = (Place(g, left - .5f) - Place(g, left + .5f)) with { Y = 0 }; var ahead = to.Length() > .01f ? Vector3.Normalize(to) : Vector3.UnitZ; float speed = g.Pace;
            // They go round you at arm's length.
            var off = (feet - w.Hunter.Feet) with { Y = 0 }; float near = off.Length(); if (near is < 1.5f and > .01f && left > 3) { var side = Exact.Right(ahead) * (Vector3.Dot(off, Exact.Right(ahead)) >= 0 ? 1 : -1); feet = Ground.On(feet + side * Sqrt(Max(0, 1.5f * 1.5f - near * near)) * .8f); }
            bool quick = g.Pace > 1.5f; People.Draw(canvas, new(g.Who, feet, ahead, near < 6 ? canvas.Eye : quick ? feet + ahead * 5 + new Vector3(0, .9f, 0) : feet + ahead * 8 + new Vector3(0, 1.9f, 0), Speed: speed, Lean: quick ? .14f : 0, Lamp: true, Idles: false));
        }
    }
    public static IEnumerable<Action> Parts() { yield return () => { while (Shade.Ahead()) { } }; foreach (var part in People.Ahead(("carter", default, false), ("aunt", default, false), ("sada", default, false), ("gonta", default, false), ("wife", default, false))) yield return part; }

    /// <summary>dimmed, dimmed:killed, dimmed:bound and dimmed:settled: in the gate, with the road before one. With :street one looks the other way, with :lamp at the door of a house.</summary>
    public static (Vector3, double) Stage(ProjectGame w, string[] words)
    {
        string how = words.Contains("killed") ? "killed" : words.Contains("bound") ? "bound" : words.Contains("settled") ? "settled" : ""; (w.Facts["hunt.ape"], w.Facts["hunt.wake"], w.Facts["hunt.home"], w.Facts["hunt.mill"], w.Facts["mill.night"], w.Facts["walker"]) = ("killed", "none", "none", "killed", "over", "passed"); if (how != "") w.Facts["hunt.lantern"] = how;
        bool street = words.Contains("street"), lamp = words.Contains("lamp"); var at = lamp ? Momiji.On(48.2f, -.1f) : street ? Momiji.On(57.5f, 0) : Yokai.Walker.At(66); var to = (lamp ? Momiji.On(44.9f, -2.9f) : street ? Momiji.On(40, 0) : Yokai.Walker.At(86)) - at; return (at, Math.Atan2(-to.X, -to.Z));
    }
}
