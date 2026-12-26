using System.Numerics;
using System.Runtime.CompilerServices;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// The town counts the strokes of the bell in bed. At each stroke somebody says the number behind their shutters, and puts out the lamp at their door. They have always counted to four. When it rings once more nobody
/// says anything, and the lamp of a house in which nobody lives goes on burning. Whoever stands in the street can say the number aloud. Then that lamp goes out as well, and from the next evening on somebody counts it.
/// When it rings once less, the last of them counts alone, and has to stop.
/// Facts: "bell.known" is how far the town counts, "bell.morning" what the boy has to say about it: more, said or less. Of the bell this reads "bell.rang", the tick of the last stroke, and "bell.left", how many still come.
/// Nobody ever says what the bell counts.
/// </summary>
internal static class Count
{
    internal const int First = 4;
    private static readonly string[] Said = ["“One.”", "“Two.”", "“Three.”", "“Four.”", "“Five.”", "“Six.”", "“Seven.”", "“Eight.”"], Yours = ["", "", "", "", "“... five.”", "“... six.”", "“... seven.”", "“... eight.”"];
    /// <summary>Whose number it is. The last one is the house in which nobody lives.</summary>
    private static readonly int[] Houses = [14, 24, 22, 13, 11, 23, 31, 34]; private const int Nobody = 25;

    private sealed class Now { public long Rang = -1, At = -1; public int Stroke, All, Apart = 420, Offers; public string Text = ""; public int House; public readonly HashSet<int> Dark = []; public bool Alone, Mine; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    private static int Number(ProjectGame w, string fact, int none) => int.TryParse(w.Fact(fact), out int n) ? n : none;
    internal static int Known(ProjectGame w) => Math.Clamp(Number(w, "bell.known", First), 0, Said.Length);
    /// <summary>In the town, and nobody there has something else to talk about.</summary>
    private static bool Hears(ProjectGame w) => Far(w.Hunter.Feet, Wake.On(6, 0)) < 95 && w.Rival == null && w.Running is not (Wake or Homecoming) && Wake.Leaving(w).Count == 0;
    private static Vector3 Door(int house) => Homes.Momiji.Doors.FirstOrDefault(d => d.House == house) is { House: > 0 } d ? d.At + new Vector3(0, 1.3f, 0) - Scale(d.Out, .4f) : Wake.On(6, 0);

    /// <summary>Whether the lamp beside this door has been put out for the night.</summary>
    internal static bool Dark(ProjectGame w, int house) => Games.TryGetValue(w, out var n) && n.Dark.Contains(house) || Doors.Dark(w, house);
    internal static Vector3? Voice(ProjectGame w, string text) => Games.TryGetValue(w, out var n) && n.Text == text ? Door(n.House) : null;
    /// <summary>What the hunter says is in their own ears.</summary>
    internal static bool Own(string text) => text.StartsWith("“... ", StringComparison.Ordinal) && Array.IndexOf(Yours, text) > 0;

    public static void Tick(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return; long rang = long.TryParse(w.Fact("bell.rang"), out long r) ? r : -1; if (rang < 0 && !Games.TryGetValue(w, out _)) return; var n = Of(w); if (n.Offers > 0) n.Offers--;
        if (n.Dark.Count > 0 && w.Hour is > 7 and < 16.5f) n.Dark.Clear();
        // A stroke that was rung before somebody loaded the game is no stroke.
        if (rang != n.Rang)
        {
            bool now = rang >= 0 && w.Tick - rang is >= 0 and < 30; long apart = rang - n.Rang; bool next = now && n.Stroke > 0 && n.Rang >= 0 && apart is > 0 and < 1500; n.Rang = rang; if (!now) return;
            if (next) { n.Stroke++; n.Apart = (int)Math.Clamp(apart, 150, 1500); } else { n.Stroke = 1; n.Dark.Clear(); n.Alone = false; w.Facts.Remove("bell.morning"); } n.All = n.Stroke + Number(w, "bell.left", 0); n.At = w.Tick; n.Offers = 0; n.Mine = false;
        }
        if (n.Stroke == 0) return; long since = w.Tick - n.At; int known = Known(w), k = n.Stroke;
        if (since == 75 && k <= known) { Says(w, n, k); return; }
        if (since == 75 && k > known) { w.Facts["bell.morning"] = "more"; if (k <= Said.Length && k == known + 1 && Hears(w)) n.Offers = Math.Min(n.Apart - 90, 330); }
        if (since == 170 && k <= known && !n.Mine && n.All > 1) Puts(w, n, Houses[k - 1]);
        // It rings once when something has died. Somebody says one, and lies there waiting for two.
        if (k != n.All || n.All == 1) return;
        // One of them is used to one more, and says it before he has noticed.
        if (since == n.Apart + 75 && k < known) { n.Alone = true; Says(w, n, k + 1); } if (n.Alone && since == n.Apart + 330) { Puts(w, n, Houses[k]); w.Facts["bell.known"] = k.ToString(); w.Facts["bell.morning"] = "less"; }
        if (since > n.Apart + 700) n.Stroke = 0;
    }

    private static void Says(ProjectGame w, Now n, int k) { if (!Hears(w) || w.VoiceTicks > 0 && w.Voice != n.Text) return; (n.Text, n.House) = (Said[k - 1], Houses[k - 1]); w.Speak(n.Text, 110); }
    private static void Puts(ProjectGame w, Now n, int house) { if (n.Dark.Add(house) && Hears(w)) w.Cue("blow", Door(house), .35f); }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!Games.TryGetValue(w, out var n) || n.Offers <= 0 || !Hears(w)) yield break; int k = n.Stroke;
        yield return new("bell.count", w.Hunter.Eyes + Scale(w.Hunter.Sight, .8f), "Count it", g =>
        {
            var now = Of(g); now.Offers = 0; now.Mine = true; now.Text = ""; g.Speak(Yours[k - 1], 110); g.Facts["bell.known"] = k.ToString(); g.Facts["bell.morning"] = "said"; Puts(g, now, Nobody);
        }) { Reach = 2 };
    }

    /// <summary>What the boy says about it in the morning, once.</summary>
    internal static string? Morning(ProjectGame w)
    {
        if (w.Fact("bell.morning") is not { Length: > 0 } how || w.Hour is < 6 or > 18.5f) return null; w.Facts.Remove("bell.morning");
        return how switch { "said" => "“Somebody counted it,” says Kichi. “Then it is true.”", "less" => "“One is missing,” says Kichi, and looks at his fingers.", _ => "“Father stops before the end,” says Kichi. “I can count further.”" };
    }
}
