using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using MantisProject.Great;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// Whoever has settled with the ape hears in Momiji that it sits at the edge of the wood in the evening and pretends that it does not wait. Here it sits, beside the road to the ridge, where the last field ends, and for a while
/// Chiyo stands beside the road. One can tell it the one with the two monks. Whoever cuts near it does not find it there on the next evening, and then it comes again.
/// Facts: "edge.told" once it has laughed, "edge.cut" the evening for which it stays away, as "now" and then "next".
/// </summary>
internal static class WoodsEdge
{
    private sealed class Now { public bool Here; public int Age, Laughs = -1; public Ape? It; public readonly SkinPose?[] Poses = new SkinPose?[3]; public bool Said; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    public static void Forget(ProjectGame w) => Games.Remove(w);

    private static IReadOnlyList<Vector3> Bed => field ??= [.. Isle.Beds.First()];
    /// <summary>A point of the road between the ridge and the town, so many metres before the middle of the town, and so many to its side.</summary>
    private static Vector3 Road(float before, float side) { float all = 0; for (int i = 0; i + 1 < Bed.Count; i++) all += Far(Bed[i], Bed[i + 1]); var at = Yokai.Walker.At(Bed, all - before); var on = Unit(Flat(Yokai.Walker.At(Bed, all - before + 1) - at)); return Ground.On(at + Scale(Right(on), side)); }
    /// <summary>The first place beside the road on which something as large can sit, and from which nothing stands between it and the road.</summary>
    private static readonly Lazy<(Vector3 At, Vector3 Road)> Spot = new(() =>
    {
        foreach (float side in (float[])[9, -9, 11, -11, 7.5f, -7.5f]) for (float before = 78; before < 128; before += 2)
        {
            Vector3 at = Road(before, side), road = Road(before, MathF.Sign(side) * 1.6f); if (MathF.Abs(at.Y - road.Y) > 1.6f) continue;
            bool room = true; for (int k = 0; k < 8 && room; k++) { var (s, c) = MathF.SinCos(k * MathF.Tau / 8); room = Far(Ground.Walk(at, new(s * 1.3f, 0, c * 1.3f), .4f), at) > 1.1f; } if (!room) continue;
            var p = road; var way = Scale(Flat(at - road), 1 / 30f); for (int i = 0; i < 30; i++) p = Ground.Walk(p, way, .35f); if (Far(p, at) < .6f) return (at, road);
        }
        return (Road(90, 9), Road(90, 1.6f));
    });
    /// <summary>For the list of places. It is asked while the land is still being made, and then nobody can walk there to look for a seat.</summary>
    public static Vector3 Near => Road(90, 0);
    public static Vector3 Sits => Spot.Value.At;
    /// <summary>Where Chiyo stands, on her own side of the road.</summary>
    public static Vector3 Beside => Ground.On(Spot.Value.Road + Scale(Right(Unit(Flat(Sits - Spot.Value.Road))), 2.2f));

    private static bool Friend(ProjectGame w) => w.Chapter == Chapter.Free && w.Fact("hunt.ape") == "settled" && w.Fact("hunt.wake") == "none" && w.Fact("hunt.home") == "none";
    private static bool Evening(ProjectGame w) => w.Hour is > 17.4f and < 21.5f;
    /// <summary>Chiyo goes up when her day in the street is over.</summary>
    internal static bool Goes(ProjectGame w) => Friend(w) && w.Fact("wake.told") == "settled" && w.Hour is > 19.05f and < 20.7f;
    internal static (bool Here, int Laughs) Is(ProjectGame w) => (Of(w).Here, Of(w).Laughs);

    public static void Tick(ProjectGame w)
    {
        var n = Of(w); var h = w.Hunter; if (!Friend(w)) { n.Here = false; return; }
        if (w.Hour is > 8 and < 9 && w.Fact("edge.cut") != "") { if (w.Fact("edge.cut") == "now") w.Facts["edge.cut"] = "next"; } else if (w.Hour is > 22 && w.Fact("edge.cut") == "next") w.Facts.Remove("edge.cut");
        bool wants = Evening(w) && w.Running == null && w.Fact("edge.cut") != "next"; float far = Far(h.Feet, Sits);
        // It comes and goes while nobody looks.
        if (wants != n.Here && (far > 55 || Dot(Unit(Flat(Sits - h.Feet)), h.Ahead) < .1f && far > 12 || n.Age == 0)) { n.Here = wants; n.It = null; n.Laughs = -1; n.Said = false; } n.Age++;
        if (!n.Here || far > 90) return;
        if (n.It == null) { n.It = new(w, w.Ape.Kind, 5); n.It.Place(Ground.On(Sits), Unit(Flat(Spot.Value.Road - Sits)), Mood.Rest); for (int i = 0; i < 90; i++) n.It.Study(Mood.Rest, null, i, 0); }
        if (h.Act == Blade.Act.Cut && far < 12 && w.Fact("edge.cut") == "") { w.Facts["edge.cut"] = "now"; n.Laughs = -1; w.Tell("It looks at the steel, and then at you.", 220); }
        if (n.Laughs >= 0) { n.Laughs++; if (n.Laughs is > 150 and <= 255) n.It.Study(Mood.Laugh, null, n.Laughs - 150, 105); else n.It.Study(Mood.Rest, null, 100 + n.Age, 0); if (n.Laughs == 151) { w.Cue("laugh", Sits + new Vector3(0, 1.8f, 0), .8f); w.Facts["edge.told"] = "1"; } if (n.Laughs > 330) n.Laughs = -1; }
        else n.It.Study(Mood.Rest, null, 100 + n.Age, 0);
    }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); if (!n.Here || n.It == null || n.Said || w.Fact("edge.cut") != "" || Far(w.Hunter.Feet, Sits) > 6) yield break;
        yield return new("edge.tell", Sits + new Vector3(0, 1.4f, 0), "Tell it the one with the two monks", g => { var now = Of(g); now.Laughs = 0; now.Said = true; g.Tell("You tell it, and you tell it badly.", 150); }) { Reach = 6 };
    }

    public static void Draw(Canvas canvas, ProjectGame w) { var n = Of(w); if (n.Here && n.It != null && canvas.Sees(Sits + new Vector3(0, 1.2f, 0), 2.4f, 130)) ApeLook.Draw(canvas, n.It, n.Poses); }

    /// <summary>woodsedge:sits comes up the road from the town, :near stands before it.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        w.Facts["hunt.ape"] = "settled"; w.Facts["ape.name"] = "Hihi"; w.Facts["wake.told"] = "settled"; foreach (string id in (string[])["hunt.wake", "hunt.home", "hunt.night"]) w.Facts[id] = "none"; w.Facts["hunt.mill"] = "settled"; w.Facts["mill.paid"] = "1";
        bool near = words.Length > 1 && words[1] == "near"; var road = Spot.Value.Road; var out_ = Unit(Flat(road - Sits)); var from = near ? Ground.On(Sits + Scale(out_, 5)) : Ground.On(road + Scale(out_, 1.5f) + Scale(Unit(Flat(Isle.Of("momiji").At - road)), 14)); var d = Sits - from; return (from, Math.Atan2(-d.X, -d.Z));
    }
}
