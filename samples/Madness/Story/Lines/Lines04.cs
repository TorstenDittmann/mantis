using static MantisProject.Line;

namespace MantisProject;

/// <summary>What is said in chapter 4. A warm tent, then none. The player is Gedney.</summary>
internal static class Lines04
{
    public static readonly Line Page = new("c04.page", "diary", "Jan. 24, two in the morning, broad daylight.\n\nFourteen of them. Six are broken, eight haven't a scratch. Lake calls them the Elder Ones, for a joke. The dogs won't pull them, so nine of us will.\n\nJuno sat down in the snow and looked at the sledge, and then at me, as if I had done something.\n\nWind getting up.");

    public static readonly Line
        Dogs = Of("c04.dogs", ("gedney", "Juno! Come on, girl. Pull."), ("moulton", "None of them will. It's the smell."), ("lake", "[cheerful] Then we pull.")),
        Heavy = Of("c04.heavy", ("carroll", "[panting] Forty million years dead. You'd think they'd dry out.")),
        Moved = Of("c04.moved", ("moulton", "[stopping] Did you lash that arm down?"), ("gedney", "Yes."), ("moulton", "[after a moment] Do it again.")),
        Knife = Of("c04.knife", ("lake", "[absorbed] Nearer with the lamp."), ("lake", "Tough as leather. After all that time."), ("gedney", "You'll want the saw."), ("lake", "I've broken the saw.")),
        Head = Of("c04.head", ("lake", "[absorbed] Now the head. Hold it over the head.")),
        Wing = Of("c04.wing", ("lake", "[pointing with the steel] There, in the furrow. Something is folded in there.")),
        Under = Of("c04.under", ("lake", "[low] Get down. I want to see what it's lying on.")),
        Brain = Of("c04.brain", ("lake", "[hushed] Five lobes. Nerves everywhere."), ("lake", "This was no simple animal."), ("gedney", "What was it, then?"), ("lake", "[after a pause] Steady with the lamp.")),
        Alive = Of("c04.alive", ("gedney", "It's dripping, Professor."), ("lake", "It's the stove. It's thawing."), ("gedney", "Should it be this soft?"), ("lake", "[a long pause] No.")),
        Flinch = Of("c04.flinch", ("gedney", "[a gasp] It pulled back."), ("lake", "Tendons. The cold lets go of them."), ("gedney", "From the knife?")),
        Wind = Of("c04.wind", ("atwood", "[raising his voice] That's coming straight off the mountains! I want walls!"), ("atwood", "Dogs first. Then the planes.")),
        Looking = Of("c04.looking", ("moulton", "[stacking snow] Why are they all looking the same way?"), ("carroll", "Don't.")),
        Quiet = Of("c04.quiet", ("gedney", "Lake's asleep. First time in three days."), ("moulton", "Listen."), ("gedney", "That's the wind."), ("moulton", "[low] No. The dogs.")),
        Fewer = Of("c04.fewer", ("moulton", "How many can you hear?"), ("gedney", "Fewer.")),
        Barking = Of("c04.barking", ("carroll", "[from outside, shouting] Something's in with the dogs!")) with { Loud = true },
        Empty = Of("c04.empty", ("gedney", "[whispering] The tent cloth's flat."), ("gedney", "There were eight of them under there.")),
        They = Of("c04.they", ("gedney", "[hardly any breath] They're standing up."), ("gedney", "[screaming] Lake! They're standing up!")) with { Loud = true },
        /// <summary>What Gedney says when he puts a paper down again, see <see cref="Papers"/>.</summary>
        List = Of("c04.list", ("gedney", "[low] I folded those wings myself.")),
        DogBook = Of("c04.dogbook", ("gedney", "[quietly] Looking out. Not in.")),
        WindPage = Of("c04.windpage", ("gedney", "[barely] That's not the caves.")),
        Rope = Of("c04.rope", ("atwood", "[lost in the storm] Gedney! Keep hold of the rope!")),
        Lake = Of("c04.lake", ("lake", "[outside the light, astonished] Oh. Look at you."), ("lake", "[gently] It's all right. It's all right. I only wanted to...")),
        /// <summary>The end of the night. The storm drops for one breath.</summary>
        Last = Of("c04.last", ("gedney", "[barely, to the dog] Good girl. Stay."), ("whistle", "[four notes, whistled by Gedney with no breath left]"), ("echo", "[the four notes, answered, close by]"));
}
