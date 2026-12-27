using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// The first great contract, before it begins: a strip on the board of Momiji, and a litter that stands in the street with the bride of this year beside it.
/// Nobody has to take it. The island is open, and whoever gets in waits in the forest until night: <see cref="ProjectGame.Ride"/>.
/// </summary>
internal static class Bride
{
    /// <summary>Whether the ape still waits for its bride.</summary>
    public static bool Waits(ProjectGame w) => w.Fact("hunt.ape") == "";
    /// <summary>Where the litter stands in the street, and where Chiyo stands beside it.</summary>
    public static Vector3 Stands => Wake.On(19.5f, -1.3f);
    public static Vector3 Beside => Wake.On(21.6f, .2f);
    private const float Round = 1.15f;

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!Waits(w) || w.Running != null || Far(w.Hunter.Feet, Stands) > 40) yield break;
        if (w.Fact("ape.terms") == "") yield return new("board.bride", Town.Board(-.16f, 1.62f), "Take it: “For tonight: a blade, to sit where the bride sits. Forty mon.”", g =>
        {
            g.Facts["ape.terms"] = "1"; g.Cue("paper", Town.Board(), .9f); g.Speak("Behind you the street has gone quiet. “The litter is over there,” says somebody.", 260);
        }) { Reach = 2.2f };
        else yield return new("bride.ride", Stands + new Vector3(0, .9f, 0), "Get in, and wait for the night", g => g.Ride()) { Reach = 2.6f };
    }

    /// <summary>Nobody walks through it.</summary>
    public static void Tick(ProjectGame w)
    {
        if (!Waits(w) && !Again.Stands(w) || w.Hunter.Seated) return; var h = w.Hunter; var off = Flat(h.Feet - Stands); float far = Length(off);
        if (far is > .01f and < Round && h.Feet.Y < Stands.Y + 1.5f) h.Feet = Ground.Walk(h.Feet, Scale(off, (Round - far) / far), .3f);
    }

    /// <summary>Where somebody goes next who wants this contract: a point, and what is offered there. Null once it has begun.</summary>
    public static (Vector3 At, string Id)? Next(ProjectGame w)
    {
        if (!Waits(w) || w.Chapter != Chapter.Free || w.Running != null) return null;
        var to = w.Fact("ape.terms") == "" ? (At: Town.Board(-.16f, 1.62f), Id: "board.bride") : (At: Stands + new Vector3(0, .9f, 0), Id: "bride.ride");
        var feet = w.Hunter.Feet; if (Far(feet, to.At) < 26) return to;
        var road = Isle.Beds.First(); int near = Enumerable.Range(0, road.Count).MinBy(i => Far(road[i], feet));
        return near + 2 < road.Count ? (road[near + 2], "") : to;
    }

    public static void Draw(ProjectGame w, Canvas canvas)
    {
        if (!Waits(w) && !Again.Stands(w) || w.Chapter != Chapter.Free || !canvas.Sees(Stands, 3, 140)) return;
        var u = Wake.Along; Homes.Litter.Stand(canvas, Matrix4x4.CreateRotationY(MathF.Atan2(-u.Z, u.X)) * Matrix4x4.CreateTranslation(Stands));
    }
}
