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

        ["print:drill"] = new("Forty feet of rock in an hour. Lake looks at every stone that comes up as if it had been posted to him."),
        ["print:ridges"] = new("Driving the dogs over to Lake. Pabodie walks ahead and listens to the ice. He has stopped whistling."),
        ["print:dogs"] = new("It is hollow under us. He can hear it through his boots.", null, .2f),
        ["print:chasm"] = new("Two of them hang on down there. I am the lighter man. That is the whole of the reason.", null, .5f),
        ["print:slab"] = new("It goes on down. It is blue, and then it is not. I shall not tell Lake. He would want to measure it."),

        ["cave:boring"] = new("Everyone alive! Moulton stood on my hand. Half a biscuit for me and half for Juno. She waits till I've finished mine, every time. Better manners than Lake."),
        ["cave:down"] = new("I'm the smallest. I'm always the smallest.", null, .25f),
        ["cave:star"] = new("Bones on bones. Something down here cut one of them clean through. I've got a pocket knife."),
        ["cave:ice"] = new("Five points, and dots. Somebody was counting. Don't know why that's worse than the bones.", null, .2f),
        ["cave:roof"] = new("it has fingers", null, .7f),

        ["night:haul"] = new("Three still to bring in. The dogs go wide around the sledge. One arm had come loose from its lashing. I know I tied it.", "sledge"),
        ["night:haul?juno.offered"] = new("Juno wouldn't take her half. I put mine back in my pocket. Not hungry either."),
        ["night:table"] = new("He's broken the saw on it. Hide like a boot, and under that five of everything. Put my hand on it to steady it. Lake says that's the stove."),
        ["night:walls"] = new("Wind came down off the mountains all at once. Snow walls, dogs first. They sit in a row and look at the tent with the eight in it. Not one of them barks.", null, .3f),
        ["night:walls?night.counted"] = new("Counted them between the blocks. Eight, and they never lie the same way twice. Last time it was seven.", null, .45f),
        ["night:storm"] = new("Lake's asleep. Can't hear the dogs. Going over to see the ei", null, .8f),

        ["silence:wireless"] = new("Ten o'clock. Nothing. He is never late, he is only ever early."),
        ["silence:northwest"] = new("It answered. Four notes, and then the same four. I told them it was the set."),
        ["silence:gale"] = new("Danforth recites. I told him not now. I had been counting on him to go on.", null, .2f),
        ["silence:mirage"] = new("one engine", null, .8f),

        ["graves:arrival"] = new("I called to Lake as if he might be cross with me for coming late."),
        ["graves:traces"] = new("It was the wind. I have said it aloud now, so it will have to be the wind."),
        ["graves:tent"] = new("One, two, three, five, eight. The wind does not count."),
        ["graves:mounds"] = new("I know who it is on the table. I shall not write it here."),
        ["graves:left"] = new("They bury their dead. We had ours lying behind a wall under tent cloth."),
        ["graves:report"] = new("It could have struck first. It held out a tin."),

        ["pass:climb"] = new("21,570 feet, and the pass is still above us. Danforth flies. Those cubes were cut. We have both stopped saying so.", "plane", .15f),
        ["pass:gap"] = new("The caves pipe. He says it's Gedney's tune. I told him to fly the plane. It is Gedney's tune.", null, .55f),
        ["pass:city"] = new("It is not a mirage", null, .35f),

        ["city:landing"] = new("Two hours. I have given my word to Danforth, who did not ask for it."),
        ["city:down"] = new("Five points to everything. No door here was made for anybody who has shoulders."),
        ["city:roofs"] = new("He says there was one step too many. I heard it before he did."),
        ["city:alleys"] = new("He counts them. I wish he would go back to his poems.", null, .3f),
        ["city:square"] = new("it stands when one looks", null, .8f),
        ["city:arch"] = new("Two hours are over. Neither of us has said so."),

        ["walls:coming"] = new("They wanted to be remembered. I can understand that."),
        ["walls:rebellion"] = new("We are in it. Low down, near a corner. Danforth had to kneel."),
        ["walls:maze"] = new("They made a thing that could do everything, and it learned to want.", null, .2f),
        ["walls:wars"] = new("Somebody picks up our paper behind us, and lays it in rows.", null, .4f),
        ["walls:school"] = new("They won every war, and there were fewer of them each time. I have sat on committees like that."),
        ["walls:map"] = new("There is a sea below us. It is warm. Danforth asked who else would want to go there."),

        ["petrol:smell"] = new("Runners in the dust. Three sledges went from Lake's camp."),
        ["petrol:room"] = new("Whoever it was had lit a lamp, and sat, and looked at our pictures."),
        ["petrol:tower"] = new("They have drawn us a better map than ours. Danforth found it beautiful. So it is."),

        ["birds:bird"] = new("We covered him again and tied it as they had tied it. Ours are not such good knots."),
        ["birds:vault"] = new("A penguin. We could have wept."),
        ["birds:tunnel"] = new("They have put in the names. Lake had numbered them."),
        ["birds:near"] = new("Somebody keeps this floor clean", null, .5f),

        ["chase:four"] = new("The other four. I had been afraid of them for nineteen hours. It was not a knife that did this.", null, .3f),
        ["chase:run"] = new("it is not hurt", null, 1),
        ["chase:signs"] = new("five points, ours\nround ones go down", "star", .9f),
        ["chase:birds"] = new("no light", null, 1),
        ["chase:roof"] = new("one stick left", null, 1),
        ["chase:light"] = new("he looked back", null, 1),

        ["last:rim"] = new("He says the stations. As long as he says them he walks."),
        ["last:engine"] = new("He stood still and said that they were beautiful.", null, .5f),
        ["last:flight"] = new("I am not a good pilot", null, .9f),
        ["last:after"] = new("He looked back. I had told him not to. I had told him why not, that is why he did."),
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
