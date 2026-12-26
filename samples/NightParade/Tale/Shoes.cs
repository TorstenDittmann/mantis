using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// The days after they came into the town and were fed. Chiyo has put out a pair of small sandals, because one of them had no shoes. By day they stand on the step of the headman. By night somebody wears them:
/// one hears two kinds of feet go down the street, short steps of straw and one single foot of wood beside them, and one sees nobody.
/// Whoever goes along quietly hears them all the way out of the town. They go when one goes, and stand when one stands. Whoever runs hears nothing any more, and after the third time not on this evening. Whoever loses them stands still, and then the wood knocks once.
/// Outside, where the earth is soft, the sandals stand side by side at the edge of the road, with the toes to the town, and beside them two kinds of prints go on: naked ones, and a single tooth of wood.
/// One can take them back to the step, or turn them round, as one does for a guest who is to find them when he leaves. Nobody says which is right.
/// Fact "shoes": nothing while they stand on the step, "left" outside, "turned", "back", and "gone" the evening after somebody has turned them. "shoes.night" is the last night on which they were heard to the end or lost.
/// </summary>
internal static class Shoes
{
    private const float First = 37.2f, Last = -46.5f, Speed = 1.05f;
    private sealed class Now { public bool Goes; public float S, Sand, Wood; public int Hush, Scares, Waits, Ticks; public bool Trail; public Vector3 At, Stood; public float Pace; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    /// <summary>Whether they go down the street now, how far they are, and how often somebody has frightened them. For the tests.</summary>
    internal static (bool Goes, Vector3 At, int Scares, bool Quiet) Walks(ProjectGame w) { var n = Games.GetValue(w, _ => new()); return (n.Goes, n.At, n.Scares, n.Hush > 0); }

    private static bool Here(ProjectGame w) => After.How(w) == "town";
    private static string Day(ProjectGame w) => w.Fact("after.days") is { Length: > 0 } d ? d : "0";
    private static bool Evening(ProjectGame w) => w.Hour is > 20.2f or < 3.2f;
    /// <summary>On the step they stand as she has put them, with the toes to the street.</summary>
    internal static (Vector3 At, Vector3 Toes) Step { get { var (at, out_) = Doors.Step(31); return (Ground.On(at + Scale(out_, .34f) + Scale(Right(out_), -.60f)), out_); } }
    /// <summary>Outside at the edge of the road, behind the gate.</summary>
    internal static (Vector3 At, Vector3 Town) Place => (Ground.On(Doors.On(Last, 1.15f)), Wake.Along);
    private static Vector3 Way(float s) => Ground.On(Doors.On(s, -.35f));

    internal static void Tick(ProjectGame w)
    {
        if (!Here(w)) { if (Games.TryGetValue(w, out var old)) old.Goes = false; return; } var n = Games.GetValue(w, _ => new()); var h = w.Hunter; n.Pace += (Far(h.Feet, n.Stood) * 60 - n.Pace) * .12f; n.Stood = h.Feet; string now = w.Fact("shoes");
        if (now == "turned" && w.Fact("shoes.night") != Day(w) && Evening(w) && Far(h.Feet, Place.At) > 24) { w.Facts["shoes"] = now = "gone"; n.Trail = false; }
        if (now is "left" or "turned" or "gone" && !n.Trail && Far(h.Feet, Place.At) < 40) Goes(w, n, now == "gone");
        if (now is not ("" or "back") || w.Running != null || w.Chapter != Chapter.Free) { n.Goes = false; return; }
        if (!n.Goes)
        {
            if (!Evening(w) || w.Fact("shoes.night") == Day(w) || w.Rival != null || Far(h.Feet, Step.At) is var far && (far > 46 || far < 7)) return;
            // Nobody sees how they are put on.
            if (Dot(Unit(Flat(Step.At - h.Feet)), h.Ahead) > .5f && far < 22) return; (n.Goes, n.S, n.Hush, n.Scares, n.Waits, n.Ticks, n.At) = (true, First, 90, 0, 0, 0, Way(First)); return;
        }
        n.Ticks++; n.At = Way(n.S); float off = Far(h.Feet, n.At), pace = n.Pace; bool behind = Dot(Flat(h.Feet - n.At), Wake.Along) > 0;
        if (off > 70) { n.Goes = false; return; }
        if (n.Hush > 0) { if (pace < 2.6f || off > 16) n.Hush--; return; }
        if (pace > 2.9f && off < 15)
        {
            // Half a step more, as always, and then nothing.
            if (n.Scares++ == 0 || n.Sand < .3f) w.Cue("sandal", n.At, .75f); n.Hush = 200; if (n.Scares < 3) return; n.Goes = false; w.Facts["shoes.night"] = Day(w); return;
        }
        // Whoever comes too near finds them a little faster. Whoever stays behind is waited for, but not for ever.
        bool waits = behind && (off > 15 || pace < .25f && off > 5.5f); if (!waits) n.Waits = 0; else if (n.Waits++ < 1500) { if (n.Waits % 230 == 120) w.Cue("geta", n.At, .85f); return; }
        float go = Speed * (behind && off < 6 ? 1.45f : 1) / 60; n.S -= go; n.Sand += go; n.Wood += go;
        if (n.Sand > .41f) { n.Sand -= .41f; w.Cue("sandal", n.At, .70f); } if (n.Wood > .82f) { n.Wood -= .82f; w.Cue("geta", n.At + Scale(Wake.Across, .5f), .75f); }
        if (n.S > Last) return; n.Goes = false; n.Trail = false; w.Facts["shoes"] = "left"; w.Facts["shoes.night"] = Day(w); w.Cue("cloth", Place.At, .3f); Goes(w, n, false);
    }

    /// <summary>From here on they are in the earth: beside each other, away from the town, and then into the grass. After one has turned the sandals, one of the two wears them.</summary>
    private static void Goes(ProjectGame w, Now n, bool shod)
    {
        n.Trail = true; var on = Scale(Wake.Along, -1); var side = Right(on); var from = Place.At; var prints = Prints.Of(w); object small = "shoes small", one = "shoes one";
        Vector3 Line(float t, float off) => from + Scale(on, .35f + t) + Scale(side, off - .10f + .020f * t * t);
        for (int i = 0; i < 22; i++) { float t = i * .40f; bool left = i % 2 == 0; prints.Leave(small, shod ? Mark.Sandal : Mark.Bare, Line(t, left ? -.07f : .07f), Line(t + .2f, 0) - Line(t, 0), left, .34f, .68f).Lasts = true; }
        for (int i = 0; i < 11; i++) { float t = .2f + i * .80f; prints.Leave(one, Mark.Geta, Line(t, .52f), Line(t + .2f, 0) - Line(t, 0), true, .50f, 1.1f).Lasts = true; }
    }

    internal static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!Here(w) || w.Fact("shoes") != "left" || Far(w.Hunter.Feet, Place.At) > 3) yield break; var (at, town) = Place;
        yield return new("shoes.turn", at + Scale(town, .10f) + new Vector3(0, .08f, 0), "Turn the sandals round", g => { g.Facts["shoes"] = "turned"; g.Facts["shoes.night"] = Day(g); g.Cue("cloth", at, .5f); g.Cue("sandal", at, .3f); }) { Reach = 2.4f };
        yield return new("shoes.take", at + Scale(town, -.42f) + new Vector3(0, .30f, 0), "Carry them back to the step", g => { g.Facts["shoes"] = "back"; g.Facts["shoes.night"] = Day(g); g.Cue("cloth", at, .7f); }) { Reach = 2.4f };
    }

    /// <summary>She says what she sees, and she sees only the step.</summary>
    internal static string? Says(ProjectGame w, string id) => !Here(w) || After.First(w) ? null : (id, w.Fact("shoes")) switch
    {
        ("chiyo", "") => "“Every morning there is sand in them,” says Chiyo.",
        ("chiyo", "left") => "“They are gone,” says Chiyo. “I hope they fit.”",
        ("chiyo", "back") => "“Here they are again,” says Chiyo. “Perhaps I should have asked first.”",
        ("chiyo", "turned") => "“They are gone,” says Chiyo. “I hope they fit.”",
        ("chiyo", "gone") => "“I am making the next pair larger,” says Chiyo. “One grows out of them.”",
        ("tadasuke", "" or "back") => "“Somebody goes down the street at night,” says the headman. “One and a half people, if you ask me.”",
        ("kichi", "gone") => "“I can do it too,” says Kichi, and stands on one leg.",
        _ => null
    };

    private static readonly House Pair = new("chiyo-sandals", (m, _, _) => { foreach (int s in (int[])[-1, 1]) Things.Put(m, new(s * .052f, 0, .008f * s), -MathF.PI / 2 + .05f * s, q => Things.Sandal(q, .165f)); }, .3f);
    internal static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!Here(w)) return; string now = w.Fact("shoes"); if (now == "gone") return;
        var (at, toes) = now is "left" or "turned" ? Place : Step; if (now == "turned") toes = Scale(toes, -1); if (now is "" or "back" && Games.TryGetValue(w, out var n) && n.Goes || !canvas.Sees(at, 1, 45)) return;
        Pair.Draw(canvas, Matrix4x4.CreateRotationY(MathF.Atan2(toes.X, toes.Z)) * Matrix4x4.CreateTranslation(at + new Vector3(0, .006f, 0)));
    }

    /// <summary>Stage "shoes": the second evening in the street, "shoes:left" outside before the sandals, "shoes:gone" where somebody has put them on, "shoes:step" by day before the step.</summary>
    internal static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        string how = words.Length > 1 ? words[1].Split('@')[0] : ""; foreach (var (fact, value) in ((string, string)[])[("parade.end", "town"), ("after.days", "1"), ("street.fed", "23"), ("hunt.wake", "none"), ("hunt.home", "none"), ("hunt.parade", "settled")]) w.Facts[fact] = value;
        if (how is "left" or "turned" or "gone") (w.Facts["shoes"], w.Facts["shoes.night"]) = (how, "1"); w.Hour = how switch { "" => 21.2f, "step" => 9, _ => 6.6f };
        var at = how switch { "" => Doors.On(24), "step" => Step.At + Scale(Step.Toes, 1.8f), _ => Place.At + Scale(Place.Town, 1.5f) + Scale(Wake.Across, .3f) }; var to = (how == "" ? Doors.On(0) : how == "step" ? Step.At : Place.At) - at; return (Ground.On(at), Math.Atan2(-to.X, -to.Z));
    }
}
