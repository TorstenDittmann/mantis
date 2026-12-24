namespace MantisProject;

/// <summary>
/// What whoever holds the notebook has written into it on the way, one entry for each beat. It is his private view: shorter than the page before a
/// chapter, and it says what he would not say aloud. A new entry is written while the player looks at it.
/// </summary>
/// <param name="Sketch">A small drawing beside it, see Art/story/sketch.cs.</param>
/// <param name="Haste">0 is a calm hand and 1 is somebody who writes while he runs.</param>
internal sealed record Jotting(string Text, string? Sketch = null, float Haste = 0)
{
    private static readonly Dictionary<string, Jotting> All = new()
    {
        ["south:deck"] = new("Erebus smoking on the left hand. Danforth recites at it. Pabodie counts his crates."),
        ["south:floes"] = new("Something went under the boat, and came back, and went under it again. I said it was ice."),
        ["south:beach"] = new("All ashore, nobody lost. The penguins take us for penguins. Gedney's dog has chosen him, not the other way about.", "juno"),
        ["south:barrier"] = new("Two hundred feet of ice, and one ramp up it. It groans at night. Lake sleeps through it."),
        ["south:camp"] = new("Mast is up. Arkham hears us."),

        ["night:haul"] = new("Three still to bring in. The dogs go wide around the sledge. One arm had come loose from its lashing. I know I tied it.", "sledge"),
        ["night:table"] = new("He's broken the saw on it. Hide like a boot, and under that five of everything. Put my hand on it to steady it. Lake says that's the stove."),
        ["night:walls"] = new("Wind came down off the mountains all at once. Snow walls, dogs first. They sit in a row and look at the tent with the eight in it. Not one of them barks.", null, .3f),
        ["night:walls?night.counted"] = new("Counted them between the blocks. Eight, and they never lie the same way twice. Last time it was seven.", null, .45f),
        ["night:storm"] = new("Lake's asleep. Can't hear the dogs. Going over to see the ei", null, .8f),

        ["pass:climb"] = new("21,570 feet, and the pass is still above us. Danforth flies. Those cubes were cut. We have both stopped saying so.", "plane", .15f),
        ["pass:gap"] = new("The caves pipe. He says it's Gedney's tune. I told him to fly the plane. It is Gedney's tune.", null, .55f),
        ["pass:city"] = new("It is not a mirage", null, .35f),

        ["chase:four"] = new("The other four. I had been afraid of them for nineteen hours. It was not a knife that did this.", null, .3f),
        ["chase:run"] = new("it is not hurt", null, 1),
        ["chase:signs"] = new("five points, ours\nround ones go down", "star", .9f),
        ["chase:birds"] = new("no light", null, 1),
        ["chase:roof"] = new("one stick left", null, 1),
        ["chase:light"] = new("he looked back", null, 1),
    };

    /// <summary>
    /// The entries of a chapter up to one of its beats, oldest first. A key such as "night:walls?night.counted" is one more entry after that beat, and
    /// only for a player who has done or seen it.
    /// </summary>
    public static List<(string Beat, Jotting Note)> Until(Chapter chapter, Beat beat, HashSet<string> facts)
    {
        var list = new List<(string, Jotting)>(); foreach (var b in chapter.Beats) { if (All.TryGetValue($"{chapter.Name}:{b.Name}", out var note)) list.Add(($"{chapter.Name}:{b.Name}", note)); foreach (var (key, more) in All) if (key.StartsWith($"{chapter.Name}:{b.Name}?") && facts.Contains(key[(key.IndexOf('?') + 1)..])) list.Add((key, more)); if (b == beat) break; } return list;
    }
}
