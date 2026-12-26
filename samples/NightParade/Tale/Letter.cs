using System.Numerics;
using System.Runtime.CompilerServices;
using MantisProject.Folk;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// Whoever could go up to the hut and does not hears of it once more. A little later the runner comes after them, on whatever road they are, even after four, when he otherwise stops. He has a letter without a name in it, and nobody says who has written it.
/// He only stops when he has got rid of it. It obliges nobody to anything. Facts: "letter" is "waits" for three minutes in which nothing else happens, then "runs", "has" when one has taken it, and "none" when one has been up there without it.
/// </summary>
internal static class Letter
{
    private sealed class Now { public Travellers.Walker? He; public bool Calls, Speaks, Leaves; public int Stood, Rests; public long Tried; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    internal static Travellers.Walker? Runner(ProjectGame w) => Games.TryGetValue(w, out var n) ? n.He : null;

    internal const string Shouts = "“Letter!” somebody calls behind you.", Late = "“It is long past four,” says Matahachi. “So it has to be important.”", Early = "“They told me to wait until you come by,” says Matahachi. “Then they told me not to wait.”", Goes = "“I only carry them,” says Matahachi.";
    private const string Reads = "No name on it. Inside is one sign, drawn with a brush, and it lacks the last stroke.";

    /// <summary>As long as he is after the hunter he is on no other road.</summary>
    internal static bool Busy(ProjectGame w) => w.Fact("letter") == "runs" || Runner(w) != null;

    internal static void Tick(ProjectGame w)
    {
        Eve.Reminds(w); string state = w.Fact("letter"); var h = w.Hunter;
        if (state is not ("has" or "none"))
        {
            if (!Eve.Called(w)) return; if (Far(h.Feet, Isle.Of("hermit").At) < 45) { w.Facts["letter"] = "none"; Forget(w); return; }
            if (state == "") w.Facts["letter"] = "waits"; if (state == "waits" && w.Running == null && w.Rival == null && ++Games.GetValue(w, _ => new()).Rests > 60 * 180 && Far(Travellers.Of(w, "matahachi").Feet, h.Feet) > 90) w.Facts["letter"] = "runs";
        }
        var n = Games.GetValue(w, _ => new()); if (n.He is not { } he) { if (state == "runs" && w.Tick % 40 == 0) Begins(w, n); return; }
        he.Was = he.Feet; float far = Far(he.Feet, h.Feet); var to = Flat(h.Feet - he.Feet); if (w.VoiceTicks <= 0 || w.Voice != he.Text) he.Text = "";
        if (n.Leaves)
        {
            // Back the way that he has come, and soon nobody sees him any more.
            if (n.Stood-- > 0) { he.Pace = 0; return; } he.Looks = false; Runs(he, Road(he.Feet) is { } back ? back.On(back.S + (he.Back ? -6 : 6)) : he.Feet - Scale(Unit(to), 6), 4.4f); if (far > 80 || far > 34 && Dot(h.Ahead, Unit(Scale(to, -1))) < .2f || ++n.Tried > 60 * 60) Forget(w); return;
        }
        if (w.Running != null || w.Chapter != Chapter.Free || far > 130 || w.Hour is > 23.5f or < 7) { if (far > 26) { Forget(w); return; } }
        if (!n.Calls && far < 24 && w.VoiceTicks <= 0) { n.Calls = true; Says(w, he, Shouts); }
        if (far > 2.1f && !(he.Pace == 0 && far < 3.4f)) { var goal = h.Feet; if (far > 14 && Road(he.Feet) is { } own && Road(h.Feet) is { } theirs && own.Bed == theirs.Bed) goal = own.On(own.S + Math.Sign(theirs.S - own.S) * MathF.Min(6, MathF.Abs(theirs.S - own.S))); Runs(he, goal, far > 9 ? 6.4f : 4.4f); return; }
        he.Pace = 0; he.Looks = true; if (Length(to) > .1f) he.Ahead = Turn(he.Ahead, Unit(to), .12f); if (!n.Speaks && w.VoiceTicks <= 0) { n.Speaks = true; Says(w, he, w.Hour > 16 ? Late : Early); }
    }

    /// <summary>He comes from behind, on the same road, and from further away than one can see him begin.</summary>
    private static void Begins(ProjectGame w, Now n)
    {
        var h = w.Hunter; if (w.Hour is < 7.5f or > 22 || w.Running != null || w.Rival != null || w.Chapter != Chapter.Free || h.Seated || w.VoiceTicks > 0 || Road(h.Feet) is not { } road || road.Off > 6) return;
        foreach (float s in (float[])[road.S - 62, road.S + 62])
        {
            if (s < 0 || s > road.Long) continue; var at = Ground.On(road.On(s)); var way = Unit(Flat(at - h.Feet)); if (Dot(way, h.Ahead) > -.2f) continue;
            n.He = new(Travellers.Of("matahachi")) { There = true, Feet = at, Was = at, Ahead = Scale(way, -1), Back = s > road.S, Pace = 4.4f }; return;
        }
    }
    private static void Runs(Travellers.Walker he, Vector3 to, float pace)
    {
        var way = Flat(to - he.Feet); if (Length(way) < .05f) return; he.Pace += Math.Clamp(pace - he.Pace, -.2f, .08f); he.Ahead = Turn(he.Ahead, Unit(way), .14f); he.Feet = Ground.Walk(he.Feet, Scale(Unit(way), he.Pace / 60), .26f); he.S += he.Pace / 60;
    }
    private static void Says(ProjectGame w, Travellers.Walker he, string text) { w.Speak(text, 130 + text.Length * 4); (he.Text, he.Since, he.Looks) = (text, (int)w.Tick, true); }

    private readonly record struct Bed_(int Bed, float S, float Off, float Long) { public Vector3 On(float s) => Onward.Point(Beds[Bed], Math.Clamp(s, 0, Long)); }
    private static readonly Vector3[][] Beds = [.. Isle.Beds.Select(b => b.ToArray())];
    private static Bed_? Road(Vector3 p)
    {
        Bed_? best = null; for (int i = 0; i < Beds.Length; i++) { var (s, off) = Onward.On(Beds[i], p); if (best is { } b && b.Off <= MathF.Abs(off)) continue; float long_ = 0; for (int k = 1; k < Beds[i].Length; k++) long_ += Far(Beds[i][k - 1], Beds[i][k]); best = new(i, s, MathF.Abs(off), long_); } return best is { Off: < 12 } ? best : null;
    }

    internal static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (Runner(w) is not { } he || Of(w).Leaves || !Of(w).Speaks || he.Pace > 0 || w.Tick - he.Since < 70) yield break;
        yield return new("letter.take", he.Feet + new Vector3(0, 1.25f, 0), "Take the letter", g =>
        {
            var n = Of(g); n.Leaves = true; n.Stood = 330; n.Tried = 0; g.Facts["letter"] = "has"; g.Cue("paper", he.Mouth, .8f); Says(g, he, Goes); g.Tell(Reads, 460);
            Heard.Mind(g, "hermit", "One sign, and it lacks a stroke.\nA letter without a name");
        }) { Reach = 3.2f };
    }
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static Vector3? Mouth(ProjectGame w, string text) => Runner(w) is { } he && he.Text == text && text != "" ? he.Mouth : null;
    internal static void Draw(Canvas canvas, ProjectGame w) { if (Runner(w) is { } he) Travellers.One(canvas, w, he); }
}
