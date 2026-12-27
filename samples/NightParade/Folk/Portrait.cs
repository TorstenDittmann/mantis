using System.Numerics;
using Mantis.Rendering;

namespace MantisProject.Folk;

/// <summary>
/// Somebody in the street of Momiji, sixty centimetres before the eye of the picture, in the light that the island has at that hour. Everybody's eyes are at the same height, so that ten faces can lie beside each other.
/// NIGHT_STAGE=faces:NAME@HOUR, or faces:NAME+NAME+NAME@HOUR for one after the other, twelve ticks each from the sixtieth on. After the name follow "lamp" for a paper lantern on the right, "rain" for rain, "walks" for going across the picture, "begins" for rain that begins at the ninetieth tick and stops again, "fact=hunt.mill=settled" for something that has happened, "sign" for the sign over whom one has to talk to, "open" for the end of the street, where nothing is stretched over it, "talk" for a line that is being said, "says" for one of their own, "lies" for one that is not true, and "sits" for sitting down after a while and getting up again, "habit" for what the hands do by themselves, and in a "group" "stands" for sticks, bundles and sitting on the heels, "comes" for you coming near from eleven metres on, and "asked" for a line that all of them say from the hundred and twentieth tick on.
/// </summary>
internal static class Portrait
{
    private static string[]? _words;
    private static readonly Vector3 Street = Tale.Wake.On(4.5f, -.2f); private static Vector3 At => _words?.Contains("open") == true ? Homes.Momiji.On(50, 1) : Street;
    /// <summary>Where they look: along the street, with the sun of the morning on one side.</summary>
    private static readonly Vector3 Ahead = Vector3.Normalize(Tale.Wake.On(5.5f, .25f) - Tale.Wake.On(4.5f, -.2f));

    public static (Vector3, double) Stage(ProjectGame w, string[] words)
    {
        _words = words; if (words.Contains("rain")) Blade.Drill.Rains = true; if (words.Contains("sign")) Needed.Forced = words[1].Split('+')[0]; foreach (string fact in words) if (fact.StartsWith("fact=", StringComparison.Ordinal) && fact.Split('@')[0].Split('=') is [_, var name, var value]) w.Facts[name] = value; var from = At + Ahead * 3.4f; return (from, Math.Atan2(Ahead.X, Ahead.Z));
    }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (_words is not { Length: > 1 } words || Show.Stage?.StartsWith("faces:", StringComparison.Ordinal) != true) return;
        var all = words[1].Split('+'); string id = all[(int)Math.Clamp((w.Tick - 60) / 12, 0, all.Length - 1)]; var ground = Ground.On(At); float tall = id == "nobody" ? 1 : Likeness.High(id); var feet = ground + new Vector3(0, words.Contains("whole") ? 0 : 1.45f - 1.40f * tall, 0); var side = new Vector3(Ahead.Z, 0, -Ahead.X);
        if (_told != ground) { _told = ground; var up_ = Ground.On(Tale.Wake.On(15, .4f)) + new Vector3(0, 1.6f, 0); var down_ = Ground.On(Tale.Wake.On(4, -.4f)) + new Vector3(0, .9f, 0); File.WriteAllText(Path.Combine(Path.GetTempPath(), "night-eye-street"), FormattableString.Invariant($"{up_.X:0.000},{up_.Y:0.000},{up_.Z:0.000}:{down_.X:0.000},{down_.Y:0.000},{down_.Z:0.000}:44")); var eye = ground + Ahead * .74f + side * .10f + new Vector3(0, 1.47f, 0); var to = ground + new Vector3(0, 1.44f, 0) + Ahead * .1f; File.WriteAllText(Path.Combine(Path.GetTempPath(), "night-eye"), FormattableString.Invariant($"{eye.X:0.000},{eye.Y:0.000},{eye.Z:0.000}:{to.X:0.000},{to.Y:0.000},{to.Z:0.000}:32")); var whole = ground + Ahead * 2.6f + side * .75f + new Vector3(0, 1.25f, 0); var middle = ground + new Vector3(0, .84f, 0); File.WriteAllText(Path.Combine(Path.GetTempPath(), "night-eye-whole"), FormattableString.Invariant($"{whole.X:0.000},{whole.Y:0.000},{whole.Z:0.000}:{middle.X:0.000},{middle.Y:0.000},{middle.Z:0.000}:36")); }
        if (words.Contains("begins")) Blade.Drill.Rains = w.Tick is > 90 and < 200;
        Chores.Alone = words.Contains("task"); Greets.Comes = words.Contains("comes") ? Math.Max(1.6f, 11 - (w.Tick - 60) / 60f * 2.4f) : null;
        if (id == "nobody") return; // the street without anybody, to cut an outline from
        // All of them beside each other, to see whether one can tell them apart.
        if (words.Contains("group")) { for (int k = 0; k < all.Length; k++) { var stands = Ground.On(At + side * ((k - (all.Length - 1) / 2f) * .92f + .30f) + Ahead * (k % 2 * .35f)); if (words.Contains("walks")) { People.Draw(canvas, new(all[k] + "/face", Ground.On(stands - side * (canvas.Time * 1.1f % 5 - 3.2f)), -side, Speed: 1.1f)); continue; } People.Draw(canvas, new(all[k] + "/face", stands, Vector3.Normalize(Ahead + side * ((all.Length - 1) / 2f - k) * .12f), canvas.Eye, Says: words.Contains("asked") && w.Tick > 120 ? Lines["suma"] : null, Since: canvas.Time - 2, Idles: words.Contains("task"), Keeps: words.Contains("stands"))); } return; }
        if (words.Contains("lamp")) canvas.Lights.Add(LocalLight.Point(ground + Ahead * .62f - side * .42f + new Vector3(0, 1.10f, 0), new Vector3(1, .56f, .24f) * .13f, 7, shadows: true));
        // The name of a work, such as faces:heita:beats, for films of it.
        if (words.Length > 2 && Enum.TryParse<Work>(words[2].Split('@')[0], true, out var work) && work != Work.None) { bool sits = work is Work.Mends or Work.Sews or Work.Carves or Work.Forges or Work.Pastes or Work.Eats; float turned = .5f; People.Draw(canvas, new(id + "/work", ground, Vector3.Normalize(Ahead + side * turned), Sits: sits, Does: work)); return; }
        // One sentence after the other, each with a feeling of its own, for the names in the list.
        if (words.Contains("feels")) { int k = (int)Math.Clamp((w.Tick - 60) / 60, 0, all.Length - 1); string line = Felt[k % Felt.Length]; People.Draw(canvas, new(id + "/feels" + k, feet, Ahead, canvas.Eye, Says: line, Since: .15f + (w.Tick - 60 - 60 * k) / 60f, Idles: false)); return; }
        string? says = words.Contains("lies") ? "“I was at home,” says somebody. “I heard nothing at all.”" : words.Contains("says") ? Lines.GetValueOrDefault(id, Lines["oyuki"]) : words.Contains("talk") ? "“We were four,” says somebody. “If I had not let go, we would be four.”" : null;
        People.Draw(canvas, new(id + "/face", feet, words.Contains("back") ? -Ahead : words.Contains("half") ? Vector3.Normalize(side + Ahead * .15f) : Ahead, words.Contains("back") ? null : words.Contains("side") ? ground + Ahead * 2 + new Vector3(0, 1.45f, 0) : canvas.Eye, words.Contains("sits") && w.Tick is > 100 and < 520, Says: says, Since: canvas.Time - .4f, Stance: words.Contains("habit") ? Habits.At(id, (w.Tick - 60) % 12 / 12f + .04f) : null, Idles: words.Contains("task") || words.Contains("meets")));
    }
    private static Vector3 _told;
    // A sentence for each of the eight feelings, in their order, and one without.
    private static readonly string[] Felt = ["“We only wanted you to be warm tonight.”", "“My wife says that I laugh in my sleep.”", "“You never told me about it, never.”", "“Somebody stood before my door tonight.”", "“The village made the bargain, not I.”", "“I have measured it with my own hand.”", "“That is not what I saw up there.”", "“Upstairs is let, to somebody else.”", "“The road goes down to the river there.”"];
    // One line each that they really say, for films of how they talk.
    private static readonly Dictionary<string, string> Lines = new()
    {
        ["oyuki"] = "“I have to be up there before it gets dark,” says Oyuki. “It does not light the lamp when it is alone.”", ["genzo"] = "“His wheel turned all summer,” says the smith. “I heard it every night.”",
        ["otama"] = "“In Tokowa nobody has died for forty years,” says Otama. “I had an aunt there. She does not write.”", ["suma"] = "“My sister married down to Amagaura,” says Granny Suma. “She writes that they still sing, and that nobody sleeps.”",
        ["tadasuke"] = "“Everybody has gone by there today,” says the headman. “Nobody has said good morning.”", ["jinbei"] = "“I have nailed it shut,” says Jinbei. “From inside. Now I cannot get out either.”", ["tokuji"] = "“My wife says that I laugh in my sleep,” says Tokuji. “She sleeps at her sister’s now.”"
    };
}
