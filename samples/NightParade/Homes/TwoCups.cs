using System.Numerics;
using Mantis.Rendering;
using MantisProject.Tale;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>
/// In the morning on which the two old men go home, each by his own road, two cups stay behind on the boards of the teahouse where they have sat, see Tale/Parting.cs. Tokuji's is empty. Genpachi has not touched his.
/// Whoever remains in the street while both of them go has something to do with his hands. Fact: "roads.cup".
/// </summary>
internal static class TwoCups
{
    private static readonly House Empty = new("two-cups-empty", (m, _, _) => { Cup(m); Put(m, new(.11f, .012f, .03f), .6f, q => q.Turned(Looks.Clean, default, [new(0, .002f), new(.040f, .003f), new(.043f, .007f), new(0, .008f)], new(.9f, .7f, .5f), 16)); }, .3f) { Casts = 1 },
        Full = new("two-cups-full", (m, _, _) => { Cup(m); m.Turned(Looks.Clean, new(0, .072f, 0), [new(.040f, 0), new(0, .001f)], new(.62f, .50f, .16f), 18); }, .3f) { Casts = 1 };
    private static void Cup(Maker m) => m.Turned(Looks.Celadon, default, [new(0, .003f), new(.026f, 0), new(.029f, .008f), new(.041f, .030f), new(.044f, .082f), new(.041f, .083f), new(.037f, .032f), new(0, .014f)], new(1.1f, 1.1f, 1.05f), 20);

    internal static void Tick(ProjectGame w) { if (w.Tick < 40 && w.Fact("cups.stage") != "") w.Hunter.Pitch = w.Hunter.PitchBefore = -.52f; }
    /// <summary>As long as one of them can still be seen on his road.</summary>
    private static bool Stand(ProjectGame w) => w.Chapter == Chapter.Free && w.Hour is > 5 and < 12 && (w.Fact("cups.stage") != "" || Parting.Walks(w, "tokuji") || Parting.Walks(w, "genpachi"));
    private static Vector3 Place(Parting.Man man) => man.Seat + Exact.Scale(Wake.Across, .16f) + Exact.Scale(Exact.Right(Wake.Across), .40f);

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Fact("roads.cup") != "" || !Stand(w)) yield break; var at = Place(Parting.Of(w).Genpachi) + new Vector3(0, .08f, 0); if (Exact.Far(w.Hunter.Feet, at) > 8) yield break;
        yield return new("roads.cup", at, "Drink the tea that he has left", g => { g.Facts["roads.cup"] = "1"; g.Hunter.Health = MathF.Min(100, g.Hunter.Health + 30); g.Cue("cup", at, .6f); g.Cue("gulp", g.Hunter.Eyes, .5f); g.Tell("It is cold. He held it for an hour and did not drink, so that the other would not get up.", 380); }) { Reach = 3.2f };
    }
    /// <summary>"cups": before the boards, as both of them go.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words) { (w.Facts["cups.stage"], w.Facts["hunt.wake"], w.Facts["hunt.roads"]) = ("1", "none", "none"); var at = Place(Parting.Of(w).Genpachi); var from_ = Ground.On(at + Exact.Scale(Wake.Across, 1.9f) + Exact.Scale(Exact.Right(Wake.Across), .05f)); var way = at - from_; return (from_, Math.Atan2(-way.X, -way.Z)); }
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!Stand(w)) return; var men = Parting.Of(w); var at = Place(men.Genpachi); if (!canvas.Sees(at, 2, 60)) return; var turn = Matrix4x4.CreateRotationY(MathF.Atan2(Wake.Across.X, Wake.Across.Z));
        Empty.Draw(canvas, Matrix4x4.CreateScale(1.2f) * turn * Matrix4x4.CreateTranslation(Place(men.Tokuji))); (w.Fact("roads.cup") == "" ? Full : Empty).Draw(canvas, Matrix4x4.CreateScale(1.2f) * turn * Matrix4x4.CreateTranslation(at), copy: 1);
    }
    public static IEnumerable<Action> Parts() { foreach (var one in (House[])[Empty, Full]) yield return () => { while (one.Ahead()) { } }; }
}
