using System.Numerics;
using static MantisProject.Layout;

namespace MantisProject;

/// <summary>Something said. The id names it for the voices, and the text is its subtitle.</summary>
internal sealed record Line(string Id, string Who, string Text)
{
    /// <summary>The knight tells it over the picture, and it rings on for a while. Everything else is said in the castle.</summary>
    public bool Told { get; } = Id.StartsWith("opening") || Id.StartsWith("end");
    /// <summary>Ticks that the voice needs, or none without a recording. Each of them ends in a second of silence.</summary>
    public int Spoken { get; } = Math.Max(0, Takes.Ticks("say_" + Id.Replace("-", "")) - (Id.StartsWith("opening") || Id.StartsWith("end") ? 60 + 192 : 60));
    /// <summary>Ticks on screen: time to read it twice, slowly, and never less than it takes to say it.</summary>
    public int Length => Math.Max(70 + 4 * Text.Length, Spoken + 20);
    /// <summary>A card already shows these words, so they need no subtitle.</summary>
    public bool Shown { get; init; }
}

/// <summary>Something written on a stone, a wall or a letter.</summary>
internal sealed record Inscribed(string Id, Vector3 At, string Where, string Text)
{
    /// <summary>Where it gleams until somebody has read it, from the place where one reads it.</summary>
    public Vector3 Gleam { get; init; } = new(0, .9f, 0);
}

/// <summary>Every word in the game.</summary>
internal static class Script
{
    public const string Radu = "Radu", Ilie = "Ilie", Matei = "Matei", Toma = "Toma", Knight = "The knight";

    /// <summary>Who stands behind an id, as the bar under a fight names them. Others have no name any more.</summary>
    public static readonly Dictionary<string, (string Name, string Office)> Names = new()
    {
        ["ilie"] = ("Ilie", "Keeper of the Gate"), ["matei"] = ("Matei", "Ringer of the Hours"), ["toma"] = ("Toma", "Reader of the Office"),
        ["radu"] = ("Radu Corvane", "Voivode of the Pass"),
    };

    /// <summary>The opening, card by card. The oath comes first.</summary>
    public const string Oath = "Fidem servabo vsque ad mortem", OathMeans = "I will keep faith until death";
    public static readonly string[] Opening =
    [
        "We swore it to Radu Corvane, who held the pass for thirty years\nand fed every mouth behind it.",
        "In the winter of the siege he found a way to hold it forever.\nHe drank. His knights drank after him.",
        "There is no death in that house now. So the oath cannot end.",
        "I struck out the first word.\nI have come to keep the last.",
    ];

    public static readonly Dictionary<string, Line> Lines = new Line[]
    {
        // The knight tells how it began. These words stand on cards.
        new("opening-oath", Knight, Oath) { Shown = true }, new("opening-means", Knight, OathMeans) { Shown = true }, new("opening-sworn", Knight, Opening[0]) { Shown = true },
        new("opening-siege", Knight, Opening[1]) { Shown = true }, new("opening-house", Knight, Opening[2]) { Shown = true }, new("opening-word", Knight, Opening[3]) { Shown = true },
        // The castle shows itself, and the house speaks.
        new("castle-1", Radu, "I know that step."),
        new("castle-2", Radu, "Come up. The table is laid. It has been laid since you left."),
        new("road-1", Radu, "Forgive the villagers. I asked them for a little, and they were too polite to stop."),
        new("bridge-1", Radu, "Mind the bridge. We broke it ourselves, to keep them out. It kept us in."),
        new("gate-1", Radu, "Forgive the gate. It is old, and it has missed you."),
        // The first duel.
        new("ilie-1", Ilie, "Halt, and give the word."),
        new("ilie-2", Ilie, "The word was Fidem. You wore it on your brow."),
        new("ilie-3", Ilie, "Then I must keep the gate."),
        new("ilie-parry", Ilie, "You kept your wrist loose. Good."),
        new("ilie-4", Ilie, "Is the watch over?"),
        new("ilie-5", Knight, "It is over, Ilie. Stand down."),
        new("ilie-6", Ilie, "Then someone else can hold the door."),
        new("ward-1", Radu, "He asked for you every evening. I told him you were only late."),
        // The two ways.
        new("walls-1", Radu, "They came up that wall once, forty in a night. I remember their faces better than my own."),
        new("matei-1", Matei, "You have come at no hour at all, brother. We ran out of them."),
        new("matei-2", Matei, "Ring it for me. Once. I never could hear it from inside."),
        new("bell-1", Radu, "The bell. I had forgotten it was so low."),
        new("crypt-1", Radu, "Softly, there. They have not slept so well since the wells froze."),
        new("crypt-2", Radu, "You woke them. Now you must be the one to put them back."),
        // The chapel.
        new("toma-1", Toma, "We still say the office here. Nobody answers. We are very patient men."),
        new("toma-2", Toma, "Amen. How short it is, after all."),
        new("doors-1", Radu, "Let him in."),
        // The great hall.
        new("hall-1", Radu, "I held this pass against forty thousand men."),
        new("hall-2", Radu, "I held it against hunger. I held it against God, who wanted it back."),
        new("hall-3", Radu, "Everything I swore, I kept. You swore it beside me."),
        new("hall-answer", Knight, "I came to end it, my lord."),
        new("hall-4", Radu, "Come, then. Keep your last word."),
        new("duel-1", Radu, "Your guard. You drop it when you are sorry."),
        new("duel-2", Radu, "Again."),
        new("pillars-1", Radu, "You hide behind my house."),
        new("pillars-2", Radu, "Very well. It is only a house."),
        new("dawn-1", Radu, "What is that?"),
        new("dawn-2", Radu, "I had forgotten it was gold."),
        new("kneel-1", Radu, "I swore too, you know. To hold this place until relieved."),
        new("kneel-2", Radu, "No one ever came to relieve me."),
        new("kneel-3", Radu, "Relieve me."),
        // Two endings.
        new("mercy-1", Knight, "My lord. You are relieved."),
        new("sun-1", Radu, "Then stay a little. Watch with me."),
        new("sun-2", Radu, "Look. It lies down behind me, like anyone's."),
        // The one who began it ends it.
        new("end-mercy", Knight, "Until death. That was the word, and I have kept it."),
        new("end-sun", Knight, EndSunMeans) { Shown = true },
        // Radu, when the knight falls.
        new("death-1", Radu, "Not yet."),
        new("death-2", Radu, "Lie still a moment. Then come up again."),
        new("death-3", Radu, "You see how it is. The oath holds."),
    }.ToDictionary(l => l.Id);

    /// <summary>What is written on things. The places must have something to write on at these points.</summary>
    public static readonly Inscribed[] Writings =
    [
        new("coach", new(2.2f, RoadLow + 3.6f, 137), "A letter nailed to the coach", "To the lady Ilinca Corvane.\nThe road will be open by Christmas. Bring the children.\nR.") { Gleam = new(.34f, 1.3f, .35f) },
        new("post", new(-3.1f, RoadLow + 8.1f, 108), "Cut into the milestone", "Here the lord's peace begins.\nBelow it, with a knife: and does not stop.") { Gleam = new(.05f, .75f, .2f) },
        new("cooper", new(-14.9f, 0, 22.3f), "A grave in the ward", "Andrei, cooper.\nHe asked for water. The water was good then.") { Gleam = new(0, 1.0f, .15f) },
        new("rest", new(-17.3f, 0, 20), "The last grave of the row", "Here we meant to put the others.") { Gleam = new(0, .35f, 0) },
        new("well", new(-12, 0, -2.9f), "On the rim of the well", "Do not drink. It is not bad water.\nIt is only that you will want more.\nIlie") { Gleam = new(.35f, .85f, .5f) },
        new("tally", new(-24.5f, Walk, 3), "Scratched into the parapet", "Day 214. Rats, good ones.\nDay 215. No rats.") { Gleam = new(.06f, .75f, .3f) },
        new("bell", new(-25.2f, Walk, -18.2f), "On the lip of the bell", "Vivos voco. I call the living.\nBelow it, scratched: no one came.") { Gleam = new(.3f, .55f, .5f) },
        new("sleeper", new(4, CryptFloor, -25.2f), "A lid that was never closed", "Matei's Ana.\nShe would not drink.") { Gleam = new(0, 1.05f, 0) },
        new("names", new(-6.4f, CryptFloor, -34.6f), "Chalk on the vault", "They sleep better when nobody says their names.") { Gleam = new(.4f, 1.45f, -1.2f) },
        new("saint", new(7.4f, 0, -20), "Under a saint without a face", "He looked away, so we took his eyes.") { Gleam = new(-.2f, .95f, .4f) },
        new("roll", new(-6.6f, 0, -36), "The roll of the order", "Twelve names, in twelve hands.\nThe twelfth is struck out. The ink is not old.") { Gleam = new(.1f, 1.45f, -.5f) },
    ];

    /// <summary>The name of a stage and what the knight means to do there.</summary>
    public static readonly Dictionary<string, (string Name, string Task)> Stages = new()
    {
        ["pass"] = ("The pass", "Follow the road up to the castle"), ["bridge"] = ("The broken bridge", "Cross to the gate"),
        ["ward"] = ("The ward", "Get past the keeper of the gate"), ["walls"] = ("The west wall", "Take the wall to the chapel roof"),
        ["tower"] = ("The bell tower", "Cross the roof bridge to the chapel"), ["crypt"] = ("The crypt", "Find the stair up to the chapel"),
        ["chapel"] = ("The chapel", "Open the way to the hall"), ["hall"] = ("The great hall", "Keep the last word"),
    };
    /// <summary>What there is to do in the ward once its keeper has fallen.</summary>
    public const string WayOn = "The chapel is barred from inside. Climb the west wall, or go down to the crypt";

    public const string Died = "The oath holds", EndMercy = "Vsque ad mortem", EndMercyMeans = "Until death", EndSun = "Fidem servavi", EndSunMeans = "I have kept faith";

    private static readonly string[] Numbers = ["none", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve"];
    private static string Number(int n) => n < Numbers.Length ? Numbers[n] : $"{n}";

    /// <summary>What the last page tells about a night: how it went, and what there still is to find in another one.</summary>
    public static string[] Told(IReadOnlySet<string> facts, int ticks, int deaths)
    {
        int minutes = Math.Max(1, (int)Math.Round(ticks / 3600f)), read = Writings.Count(w => facts.Contains("read-" + w.Id));
        return
        [
            $"The watch took you {Number(minutes)} minute{(minutes == 1 ? "" : "s")}, and you fell {deaths switch { 0 => "not once", 1 => "once", 2 => "twice", _ => Number(deaths) + " times" }}.",
            facts.Contains("said-crypt") ? "You came by the crypt. The west wall leads there too, and Matei keeps it." : "You came over the west wall. The crypt leads there too, for those who do not mind the dark.",
            facts.Contains("mercy") ? "He fell by your hand. The morning would have come for him as well." : "You gave him the morning. He had asked for your hand.",
            read == Writings.Length ? "You read every word that was left here." : $"You read {Number(read)} of the {Number(Writings.Length)} things that were left in writing.",
        ];
    }

    public static readonly (string Role, string Names)[] Credits =
    [
        ("Oathbreaker", "A game made with Mantis"), ("Directed by", "Torsten Dittmann"), ("Built by", "Claude, in eight hands at once"),
        ("Armour, stone and bone", "Written as text and forged in Sculta"), ("Every sound and every note", "Made from nothing, for this castle"), ("The voices", "Nobody's. Described in words and spoken by VoxCPM2"),
        ("Set in", "The Fell Types, revived by Igino Marini"), ("For", "Everyone who was only late"),
    ];
}
