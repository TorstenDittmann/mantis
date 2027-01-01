using System.Numerics;
using System.Runtime.CompilerServices;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>
/// The hall behind the orchard, when its god is gone. If it was killed, those who danced for it still come down the posts at night, get as far as the third step, and stand. Whoever claps the next beat
/// gives them the rest of the dance. Steel near them, and they are up the posts again. If it is in the scroll, somebody has filled the baskets, and nobody comes for them.
/// Facts: "orchard.left" once one has gone away after the hunt, "orchard.danced" once they know it to the end.
/// </summary>
internal static class ThirdStep
{
    /// <summary>All of them stand in the ring then, and the next beat begins.</summary>
    private const int Begins = 10 * Troop.Beat, Three = 3 * Troop.Beat, Waits = 260;
    private sealed class Now { public readonly Troop Troop = new() { Stops = int.MaxValue }; public int T = -1, Stop = Begins + Three, Still; public bool Goes, Rests; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    public static void Forget(ProjectGame w) => Games.Remove(w);
    private static bool Ended(ProjectGame w, string how) => w.Chapter == Chapter.Free && w.Fact("hunt.sarugami") == how;
    private static bool Danced(ProjectGame w) => w.Fact("orchard.danced") != "";
    internal static (int T, bool Waits, bool Goes) Is(ProjectGame w) { var n = Of(w); return (n.T, n.T >= n.Stop, n.Goes); }

    public static void Tick(ProjectGame w)
    {
        if (!Ended(w, "killed") || w.Running != null) { if (w.Running != null) Games.Remove(w); return; }
        var h = w.Hunter; float far = Far(h.Feet, Shrine.Middle); if (far > 62) { w.Facts["orchard.left"] = "1"; Games.Remove(w); return; }
        var n = Of(w); if (w.Fact("orchard.left") == "" || n.Rests) return;
        if (n.T < 0) { if (far < 34 && w.Rival == null && w.Hour is > 19.5f or < 4.6f) n.T = 0; else return; }
        bool steel = far < 14 && h.Act == Blade.Act.Cut; if (!n.Goes && (steel || w.Rival != null || w.Hour is > 5.2f and < 19)) { n.Goes = true; n.T = Math.Min(n.T, n.Stop); w.Cue("claws-bark", Shrine.On(2, -2, 2), .6f); }
        if (n.Goes) { n.T -= 2; if (n.T % 18 == 0) w.Cue("claws-bark", Shrine.On(4 * MathF.Sin(n.T * 1.7f), 3 * MathF.Cos(n.T * 1.7f), 2), .3f); if (n.T <= 0) { n.Rests = true; n.T = -1; return; } }
        else if (n.T < n.Stop)
        {
            n.T++; n.Still = 0; if (n.T < 170 && n.T % 9 == 0) w.Cue("claws-bark", Shrine.On(4 * MathF.Sin(n.T * 1.7f), 3 * MathF.Cos(n.T * 1.7f), 2), .3f);
            if (n.T > 110 && n.T % Troop.Beat == Troop.Beat / 2) w.Cue("foot-board", Shrine.On(1.8f * MathF.Sin(n.T), 1.6f * MathF.Cos(n.T)), .5f);
        }
        // They stand with the hands up, and begin again with the first step. At the end of the whole dance they go.
        else if (++n.Still > Waits) { if (n.Stop >= Whole) n.Goes = true; else n.Stop += Three; }
        if (Danced(w) && n.Stop < Whole) n.Stop = Whole; n.Troop.Tick(n.T);
    }
    private const int Whole = Begins + 24 * Troop.Beat;

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (Far(w.Hunter.Feet, Shrine.Middle) > 7.5f || w.Running != null) yield break; var n = Of(w);
        if (Ended(w, "killed") && !Danced(w) && n.T >= n.Stop && !n.Goes) yield return new("orchard.clap", Shrine.Middle + new Vector3(0, .9f, 0), "Clap the next beat", g =>
        {
            var now = Of(g); g.Facts["orchard.danced"] = "1"; now.Stop = Math.Max(Whole, now.T + 12 * Troop.Beat); g.Cue("wood", g.Hunter.Eyes + Scale(g.Hunter.Ahead, .4f), .9f);
        }) { Reach = 7.5f };
        if (Ended(w, "bound") && w.Fact("orchard.full") == "") yield return new("orchard.full", Full + new Vector3(0, .35f, 0), "Look at the baskets", g => { g.Facts["orchard.full"] = "1"; g.Cue("rub", Full, .3f); g.Tell("Chestnuts, up to the rim. The lowest have begun to sprout.", 220); }) { Reach = 2.6f };
    }

    private static Vector3 Full => Shrine.On(-1.55f, 2.05f);
    private static readonly House Baskets = new("shrine-full", (m, fine, _) => Fill(m, fine, 3, -.62f), 1) { Casts = 0b0001 }, Tenth = new("shrine-tenth", (m, fine, _) => Fill(m, fine, 1, 0), .5f) { Casts = 0b0001 };
    private static void Fill(Maker m, Maker fine, int many, float from)
    {
        for (int b = 0; b < many; b++)
        {
            var at = new Vector3(from + b * .62f, .01f, .10f * (b % 2)); Things.Put(fine, at, b * .9f, q => Things.Basket(q, .27f, .22f));
            for (int i = 0; i < 34; i++) { float a = i * 2.39996f, r = .235f * MathF.Sqrt((i + .5f) / 34); m.Stone(Looks.Fruit, at + new Vector3(MathF.Cos(a) * r, .215f + .07f * (1 - r * r / .055f) + .012f * Maker.Dice(i, 2320u + (uint)b), MathF.Sin(a) * r), new(.058f, .044f, .052f), a, .2f, new Vector3(.40f, .16f, .07f) * (.8f + .5f * Maker.Dice(i, 2330u + (uint)b)), 8); }
        }
    }
    public static IEnumerable<Action> Parts() { yield return () => { while (Baskets.Ahead()) { } while (Tenth.Ahead()) { } }; }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (Ended(w, "bound"))
        {
            if (!canvas.Sees(Full, 2.5f, 45)) return; Baskets.Draw(canvas, Matrix4x4.CreateTranslation(Full));
            // The aunt of Otama writes that they still carry the tenth one up every day, and in the evening down again.
            if (w.Hour is > 7.5f and < 18) Tenth.Draw(canvas, Matrix4x4.CreateTranslation(Shrine.On(.95f, -1.05f))); return;
        }
        if (!Ended(w, "killed") || w.Running != null) return; var n = Of(w); if (n.T <= 0) return; float t = n.Goes ? n.T - 2 * canvas.Blend : Math.Min(n.Stop, n.T + canvas.Blend); n.Troop.Draw(canvas, Math.Max(0, t));
    }

    /// <summary>thirdstep:killed comes upon them, :waits finds them after the third step, and :bound is the other ending.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        string word = words.Length > 1 ? words[1] : "killed"; w.Facts["hunt.sarugami"] = word == "bound" ? "bound" : "killed"; w.Facts["orchard.left"] = "1"; w.Facts["hunt.ape"] = "killed"; foreach (string id in (string[])["hunt.wake", "hunt.home", "hunt.night"]) w.Facts[id] = "none"; w.Facts["hunt.mill"] = "settled"; w.Facts["mill.paid"] = "1";
        if (word == "waits") Of(w).T = Begins - 60; return (Ground.On(Shrine.On(word == "bound" ? -1.55f : 0, word == "bound" ? -1.2f : word == "waits" ? -4.9f : -8.6f)), Math.PI);
    }
}
