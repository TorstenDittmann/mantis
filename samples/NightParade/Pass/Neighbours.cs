using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Pass;

/// <summary>What the people of Yunomori say, by day and after that night. Everybody knows what happened, and everybody talks about something else.</summary>
internal static class Neighbours
{
    private sealed class Now { public string Who = "", Text = ""; public long At; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static void Forget(ProjectGame w) => Games.Remove(w);

    /// <summary>What somebody says now, and for how many seconds. The lips follow it.</summary>
    public static (string? Text, float Since) Says(ProjectGame w, string who) => Games.TryGetValue(w, out var n) && n.Who == who && w.VoiceTicks > 0 && w.Voice == n.Text ? (n.Text, (w.Tick - n.At) / 60f) : (null, 0);
    /// <summary>Where the mouth is that says this.</summary>
    public static Vector3? Mouth(ProjectGame w, string text) => Games.TryGetValue(w, out var n) && n.Text == text && w.VoiceTicks > 0 ? People(w).FirstOrDefault(p => p.Id == n.Who).Mouth is var at && at != default ? at : null : null;

    private static IEnumerable<(string Id, string Name, Vector3 Mouth)> People(ProjectGame w)
    {
        if (Bathers.Stokes(w)) yield return ("yasu", "Talk to the man at the stove", Bathers.Stoker + new Vector3(0, 1.5f, 0));
        if (Rooms.Counts(w)) yield return ("shino", "Talk to the woman who counts", Rooms.Shino + new Vector3(0, .85f, 0));
        if (Rooms.Sits(w) && w.Running is not Tale.Evening) yield return ("isaku", "Talk to the old man at the fire", Rooms.AtFire + new Vector3(0, .85f, 0));
        if (Yunomori.Outside(w)) { bool sits = Footbath.Isaku(w), both = Footbath.Koyuki(w); yield return ("isaku", "Talk to the old man", sits ? Footbath.Old + new Vector3(0, 1.05f, -.25f) : Yunomori.Isaku + new Vector3(0, 1.45f, 0)); yield return ("koyuki", "Talk to the child", both ? Footbath.Child + new Vector3(0, .75f, -.2f) : (sits ? Yunomori.Asks : Yunomori.Koyuki) + new Vector3(0, 1.05f, 0)); }
    }

    /// <summary>The paper on the post of the gate, on the side toward the street.</summary>
    private static Vector3 Notice => BathYard.On(-.24f, -1.79f, 1.52f);
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (Far(w.Hunter.Feet, Isle.Of("yunomori").At) > 60) yield break; string end = w.Fact("hunt.water");
        if (end is not ("killed" or "bound" or "settled")) yield return new("water.notice", Notice, "Read the notice", x => { x.Facts["water.read"] = "1"; x.Tell("“Sixty mon for a dead woman of the snow. She knocks at night. No questions. Shino, in the bath.”", 330); }) { Reach = 2.6f };
        // By night she who counts sleeps. Whoever has to talk to her can wait on the bench at the water.
        if (Mornings(w)) yield return new("water.morning", ColdWater.Bench - new Vector3(0, .1f, 0), "Sit down and wait for the morning", x => { x.Hour = 6.2f; x.Cue("wood", x.Hunter.Feet, .4f); x.Tell("The steam turns grey, then pink. In the hall somebody begins to count.", 260); }) { Reach = 2.6f };
        foreach (var (id, name, mouth) in People(w)) yield return new("talk." + id, mouth, name, x => { string text = Line(x, id); var n = Games.GetValue(x, _ => new()); (n.Who, n.Text, n.At) = (id, text, x.Tick); x.Speak(text, 90 + text.Length * 4); }) { Reach = 2.7f };
    }

    /// <summary>One needs the woman who counts, and she sleeps.</summary>
    internal static bool Mornings(ProjectGame w) => w.Running == null && !Rooms.Counts(w) && !Tale.Quiet.Here(w) && (w.Fact("water.asked") == "" && w.Fact("hunt.water") == "" || w.Fact("hunt.water") is "killed" or "bound" or "settled" && w.Fact("water.paid") == "");

    /// <summary>How often somebody has already answered. The last answer stays.</summary>
    private static string Next(ProjectGame w, string id, params string[] lines) { int i = int.TryParse(w.Fact("said." + id), out int n) ? n : 0; w.Facts["said." + id] = $"{i + 1}"; return lines[Math.Min(i, lines.Length - 1)]; }
    private static string Line(ProjectGame w, string id)
    {
        string end = w.Fact("hunt.water"); bool comb = w.Fact("water.sign.comb") != "", towel = w.Fact("water.sign.towel") != "", asked = w.Fact("water.asked") != "";
        if (end is "killed" or "bound" or "settled")
        {
            if (id == "shino" && w.Fact("water.paid") == "") { w.Facts["water.paid"] = "1"; if (end != "settled") Tale.Town.Pay(w, end == "killed" ? 60 : 30); return end switch { "killed" => "Shino counts sixty mon onto the mat. “I ask you nothing either,” she says.", "bound" => "“It said dead,” says Shino, and counts out thirty.", _ => "“Then I owe you nothing,” says Shino. She pours you a cup of cold water." }; }
            return (id, end) switch
            {
                ("yasu", "killed") => "“It has never been so hot,” says Yasu. “I put no more wood on it, and it does not get colder.”", ("yasu", "bound") => "“May I see the paper?” says Yasu. “No. Leave it rolled up. She does not like the light.”", ("yasu", _) => "“I sleep with the window open,” says Yasu. “One gets used to it.”",
                ("shino", "killed") => "“Good for business,” says Shino, and does not look at the towels.", ("shino", "bound") => "“Lukewarm,” says Shino. “For lukewarm nobody walks over a pass.”", ("shino", _) => "“I have taken the bar off the gate,” says Shino. “It made good firewood.”",
                ("isaku", "killed") => "“The fish have gone,” says Isaku. “Too warm for them.”", ("isaku", "bound") => "“Half the houses are dark,” says Isaku. “I count them every evening. It does not take long any more.”", ("isaku", _) => "“She asked me how the fishing is,” says Isaku. “After eight winters.”",
                ("koyuki", "killed") => "“Father says it was nobody,” says Koyuki.", ("koyuki", "bound") => "“I can hear her,” says Koyuki. “She sings the wrong song.”", _ => "“She showed me how one does it,” says Koyuki. She blows on her soup, and it has a skin of ice."
            };
        }
        switch (id)
        {
            case "shino":
                bool more = w.Fact("water.first") is not ("" or "cup"), his = Tale.Remains.Counted(w);
                if (!asked) { w.Facts["water.asked"] = "1"; if (his) w.Facts["left.shino"] = "1"; return (more, his) switch { (false, false) => "“Three are dead,” says Shino. “Two gave her tea and froze with the pot in their hands. Sixty mon, and no questions.”", (true, true) => "“Five are dead,” says Shino. “Two gave her tea and froze with the pot in their hands. Sixty mon, and no questions.”", _ => "“Four are dead,” says Shino. “Two gave her tea and froze with the pot in their hands. Sixty mon, and no questions.”" }; }
                if (his && w.Fact("left.shino") == "") { w.Facts["left.shino"] = "1"; return "“Then it is one more,” says Shino. “The price stays the same.”"; }
                return towel || comb ? "“You are asking questions,” says Shino." : Next(w, id, "“She knocks after dark,” says Shino. “Sit by the rail. Everybody hears it there.”", "“Sixty mon,” says Shino.");
            case "yasu":
                if (comb) return Next(w, "yasu.comb", "“Where was that?” says Yasu. He holds the comb as if it were hot.", "“She was always cold,” says Yasu. “Everybody meant well.”", "“They sang,” says Yasu. “I sang loudest.”");
                if (towel) return Next(w, "yasu.towel", "“That is the draught,” says Yasu. “It comes through there.”", "“She left me,” says Yasu. “Eight winters ago. I keep it for her in case.”", "“It is the draught,” says Yasu.");
                return Next(w, id, "“The water is hot,” says Yasu. “It is always hot. I see to that.”", "“My wife left me,” says Yasu, and puts on more wood.", "He puts another piece of wood into the fire.");
            case "isaku":
                if (comb) return "“That is a big one,” says Isaku, and looks past the comb. “There are big ones under the ice in the last month.”";
                return Next(w, id, "“They bite best when it is quiet,” says Isaku.", "“The child eats well,” says Isaku. “She eats it cold. Children are like that.”", "“Ask me about fish,” says Isaku.");
            default:
                if (comb) return "“That is Mother's,” says Koyuki. “She has long hair. I have only short hair.”";
                return Next(w, id, "“That one is hers,” says Koyuki. “I bring it soup. It does not want any.”", "“I am never cold,” says Koyuki. “Grandfather says that is lucky.”", "“Your dog does not like me,” says Koyuki.");
        }
    }

    // ---------------------------------------------------------------- what lies and hangs there

    private static readonly House Comb = new("yunomori-comb", (m, _, _) =>
    {
        // A half moon of boxwood, dark from the water, with two teeth gone.
        m.Sheet(Looks.Hinoki, (u, v) => { float x = (u - .5f) * .105f, top = .040f * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(x / .056f, 2))); return new(x, .004f, -.008f - top * v); }, 20, 4, Vector3.UnitY, (u, v) => new(u * .1f, v * .04f), (_, v) => new(.40f, .27f, .16f, 1)); m.Sheet(Looks.Hinoki, (u, v) => { float x = (u - .5f) * .105f, top = .040f * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(x / .056f, 2))); return new(x, .004f * (1 - v), -.008f - top); }, 20, 2, -Vector3.UnitZ, (u, v) => new(u * .1f, v * .04f), (_, _) => new(.30f, .20f, .12f, 1));
        for (int i = 0; i < 24; i++) if (i is not (7 or 16)) { float x = (i - 11.5f) * .0042f; m.Box(Looks.Hinoki, new(.0021f, .0040f, .036f), new Vector3(x, .002f, .010f), new(.38f, .26f, .15f), .0004f); }
        // Hair, as it comes out of a drain.
        for (int i = 0; i < 9; i++) { float a = Maker.Dice(i, 1101) * .05f - .025f, b = Maker.Dice(i, 1102); m.Tube(Looks.Black, [new(a, .005f, .02f), new(a * .4f + .02f * b, .007f, -.01f), new(a + .05f * (b - .5f), .004f, .06f + .05f * b), new(a * 2 + .02f, .001f, .13f + .09f * b), new(a * 2.4f + .06f * (b - .5f), -.004f, .22f + .10f * b)], t => .00055f, new(.05f, .05f, .06f), 4); }
    }, 1);
    private static readonly House Paper = new("yunomori-notice", (m, _, _) =>
    {
        // Nailed on in the wind: a corner hangs over. What is written on it stands in four columns.
        Vector3 At(float u, float v) { float bent = MathF.Pow(MathF.Max(0, u * .8f + v - 1.25f), 2) * .35f; return new((u - .5f) * .21f, .17f - v * .34f, .004f + bent + .003f * MathF.Sin(v * 9 + u * 4)); }
        foreach (int s in (int[])[1, -1]) m.Sheet(Looks.Sheet, (u, v) => At(u, v) - new Vector3(0, 0, s < 0 ? .0006f : 0), s < 0 ? 8 : 60, s < 0 ? 12 : 96, Vector3.UnitZ * s, (u, v) => new(u * .21f, v * .34f), (u, v) =>
        {
            int column = (int)MathF.Floor((1 - u) * 5.2f - .1f); float x = ((1 - u) * 5.2f - .1f) - column - .5f, y = v * 11.5f - .6f; int sign = (int)MathF.Floor(y); float q = y - sign - .5f; int k = column * 31 + sign * 7; bool ink = s > 0 && column is >= 0 and < 5 && sign >= (column == 0 ? 0 : 1) && sign < (column switch { 0 => 7, 4 => 5, _ => 10 - column % 2 }) && MathF.Abs(x) < .34f && MathF.Abs(q) < .40f && (MathF.Abs(q - .24f * (Maker.Dice(k, 1110) - .5f) * 2) < .055f || MathF.Abs(x - .22f * (Maker.Dice(k, 1111) - .5f) * 2) < .055f || MathF.Abs(q * .7f + x * (Maker.Dice(k, 1112) > .5f ? 1 : -1) - .1f) < .05f || MathF.Abs(q + .27f) < .045f && Maker.Dice(k, 1113) > .4f);
            return ink ? new(.05f, .045f, .045f, 1) : new(new Vector3(.86f, .80f, .68f) * (.92f + .1f * Maker.Wave(u * 6, v * 9, 1114)), 1);
        });
        m.Box(Looks.Steel, new(.010f, .010f, .012f), new Vector3(-.09f, .155f, .008f), null, .002f); m.Box(Looks.Steel, new(.010f, .010f, .012f), new Vector3(.09f, .155f, .008f), null, .002f);
    }, 1) { Casts = 0b0001 };
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        string end = w.Fact("hunt.water"); if (end is not ("killed" or "bound" or "settled") && canvas.Sees(Notice, 1, 40)) Paper.Draw(canvas, Matrix4x4.CreateRotationY(MathF.Atan2(.9f, 2.8f)) * Matrix4x4.CreateTranslation(Notice));
        if (w.Fact("water.sign.comb") == "" && BathYard.On(ColdWater.Drain.X, ColdWater.Drain.Y, .185f) is var at && canvas.Sees(at, 1, 25)) Comb.Draw(canvas, Matrix4x4.CreateRotationX(.10f) * Matrix4x4.CreateRotationY(-.5f) * Matrix4x4.CreateTranslation(at));
    }
}
