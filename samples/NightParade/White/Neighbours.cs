using System.Numerics;
using System.Runtime.CompilerServices;
using MantisProject.Homes;

namespace MantisProject.White;

/// <summary>What the people of Tokowa say. They are glad of every guest, and there is one thing that they ask each of them.</summary>
internal static class Neighbours
{
    private sealed class Now { public string Who = "", Text = ""; public long At; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static void Forget(ProjectGame w) { Games.Remove(w); Cords.Forget(w); Glass.Forget(w); }
    /// <summary>What somebody says now, and for how many seconds. The lips follow it.</summary>
    public static (string? Text, float Since) Says(ProjectGame w, string who) => Games.TryGetValue(w, out var n) && n.Who == who && w.VoiceTicks > 0 && w.Voice == n.Text ? (n.Text, (w.Tick - n.At) / 60f) : (null, 0);

    private static Vector3 Mouth(ProjectGame w, string id) { if (id == "sen") return Glass.Mouth; var s = Tokowa.Where(w, id); return s.Feet + s.Ahead * .14f + new Vector3(0, s.Sits ? .86f : 1.36f, 0); }
    internal static Vector3? Voice(ProjectGame w, string text) { if (Exact.Far(w.Hunter.Feet, Isle.Of("tokowa").At) > 60) return null; foreach (var (name, id) in Names) if (text.Contains("says " + name)) return Mouth(w, id); return null; }
    private static readonly (string, string)[] Names = [("Sen", "sen"), ("Umeno", "umeno"), ("Kyubei", "kyubei"), ("Kume", "kume"), ("Denzo", "denzo")];
    private static readonly Dictionary<string, string> Called = new() { ["sen"] = "Talk to the woman before the mirror", ["umeno"] = "Talk to the woman who sews", ["kyubei"] = "Talk to the man who carves", ["kume"] = "Talk to the woman who sweeps", ["denzo"] = "Talk to the man at the kettle" };

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (Exact.Far(w.Hunter.Feet, Isle.Of("tokowa").At) > 60) yield break; foreach (var h in Glass.Handles(w)) yield return h;
        foreach (string id in Tokowa.Here(w)) yield return new("talk." + id, Mouth(w, id), Calls(w, id), x => { string text = Line(x, id); var n = Games.GetValue(x, _ => new()); (n.Who, n.Text, n.At) = (id, text, x.Tick); x.Speak(text, 90 + text.Length * 4); }) { Reach = 2.8f };
        yield return new("tokowa.kettle", Yard.On(Yard.Kettle.X, Yard.Kettle.Y, 1.05f), "Look at the kettle", x => { x.Facts["tokowa.kettle"] = "1"; x.Tell("The lid is tied down with new rope over old rope. There is not a grain of soot on the iron.", 300); }) { Reach = 2.6f };
        yield return new("tokowa.bowls", Yard.BowlsAt.Translation + new Vector3(0, .85f, 0), "Count the bowls", x => { x.Facts["tokowa.bowls"] = "1"; x.Tell("Forty-three bowls, washed and turned over. The third row is one short.", 300); }) { Reach = 2.3f };
        yield return new("tokowa.post", Tokowa.Post, "Feel the post of the door", x => { x.Facts["tokowa.post"] = "1"; x.Tell("Somebody has planed it smooth from the knee to the breast. Your thumb still finds nine notches.", 300); }) { Reach = 2.2f };
        yield return new("tokowa.prints", Yard.On(Yard.Stood.X, Yard.Stood.Y - .1f, .05f), "Look at the prints", x => { x.Facts["tokowa.prints"] = "1"; x.Tell("Small bare feet, from last night. They came down the road, stood before the cord, and went away again.", 300); }) { Reach = 2.6f };
    }

    private static string Calls(ProjectGame w, string id) { if (id == "sen") return Called[id]; var s = Tokowa.Where(w, id); return s.Does == Folk.Work.Eats ? id is "kyubei" or "denzo" ? "Talk to the man who eats" : "Talk to the woman who eats" : s.Deed switch { Days.Deed.Chops => "Talk to the man who splits wood", Days.Deed.Hangs or Days.Deed.Takes => "Talk to the woman at the clothes", _ => Called[id] }; }

    /// <summary>How often somebody has already answered. The last answer stays.</summary>
    private static string Next(ProjectGame w, string id, params string[] lines) { int i = int.TryParse(w.Fact("said." + id), out int n) ? n : 0; w.Facts["said." + id] = $"{i + 1}"; return lines[Math.Min(i, lines.Length - 1)]; }
    private static string Line(ProjectGame w, string id)
    {
        if (Tale.Givers.First(w, id) is { } first) return first;
        bool night = Tokowa.Where(w, id == "sen" ? "denzo" : id) is { Sits: true, Does: Folk.Work.None }, over = w.Fact("hunt.roots") is not ("" or null);
        if (over) return id == "sen" ? "“I look at her every morning now,” says Sen. “We get on.”" : "“Kume went first,” says Denzo. “We had forgotten how one digs.”";
        if (night) return id switch { "umeno" => "“It stands there and does not cry,” says Umeno. “I would like it better if it cried.”", "kyubei" => "“Somebody has to look,” says Kyubei. He looks at the road, and not at you.", _ => "“Last night it came as far as the cord,” says Kume." };
        switch (id)
        {
            case "sen": if (Glass.Shows(w)) return Next(w, "sen.turned", "“So she is still there,” says Sen. She does not lift her eyes.", "“Turn her round again, please,” says Sen. “She is always cold.”"); return w.Fact("tokowa.saw") != "" ? "“You have seen how old I am,” says Sen. “Do not tell the others. They know.”" : Next(w, "sen", "“Is it a good back?” says Sen. “I polish it every day. Two cranes, for a long life.”", "“I know what I look like,” says Sen. “I looked like this yesterday.”", "“Leave it as it hangs,” says Sen.");
            case "umeno": return w.Fact("tokowa.prints") != "" ? Next(w, "umeno.prints", "“How small?” says Umeno. She has stopped sewing.", "“Then this will be too large,” says Umeno, and undoes the seam.") : Next(w, "umeno", "“They are for the bridge,” says Umeno. She bites off the thread. “It is cold there, over the water.”", "“No, there are no children here,” says Umeno. “We have bells against that.”", "“This one would be thirty-nine now,” says Umeno.");
            case "kyubei": return Next(w, "kyubei", "“One each day,” says Kyubei. “I have no use for a spoon.”", "“I split wood until noon, and then I carve,” says Kyubei. “In the evening I count.”", "“Fourteen thousand six hundred and four,” says Kyubei. “You may check.”");
            case "kume": if (w.Fact("kume.bowl") is "set") return Next(w, "kume.set", "“That was on my table,” says Kume. “No. Leave it there.”"); if (w.Fact("kume.bowl") is "eaten" or "seen") return Next(w, "kume.eaten", "“Licked clean,” says Kume. She has stopped sweeping. “I have shut my door too early. All these years.”", "“I leave it open now,” says Kume. “Let them look.”"); return Next(w, "kume", "“It is always the same spring,” says Kume, and sweeps. “They fall every day.”", "“Did the bells ring for you?” says Kume. “Or was something with you?”", "“Mind the heap,” says Kume.");
            default: return w.Fact("tokowa.bowls") != "" && w.Fact("said.denzo.bowl") == "" ? Next(w, "denzo.bowl", "“The one who cooked it did not eat,” says Denzo. “He digs. You will find him at the graves.”") : w.Fact("tokowa.kettle") != "" ? Next(w, "denzo.kettle", "“It was a hungry winter,” says Denzo. “Somebody brought meat. In a hungry winter one does not ask.”", "“It was sweet,” says Denzo. “We tied the lid on afterwards.”") : Next(w, "denzo", "“Nobody dies here,” says Denzo. “Ask the others. They will tell you the same, and they will tell it for a long time.”", "“You are young,” says Denzo. “Do you have children? No? Good. Then come in.”", "“Stay as long as you like,” says Denzo. “We did.”");
        }
    }
}
