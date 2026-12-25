using static MantisProject.Line;

namespace MantisProject;

/// <summary>What is said in chapter 4. A warm tent, then none. The player is Gedney.</summary>
internal static class Lines04
{
    public static readonly Line Page = new("c04.page", "diary", "Jan. 24, two in the morning, broad daylight.\n\nFourteen of them. Six are broken, eight haven't a scratch. Lake calls them the Elder Ones, for a joke. The dogs won't pull them, so nine of us will.\n\nJuno sat down in the snow and looked at the sledge, and then at me, as if I had done something.\n\nWind getting up.");

    public static readonly Line
        Dogs = Of("c04.dogs", ("gedney", "Juno! Come on, girl. Pull.")),
        /// <summary>After she has not taken her half of his biscuit.</summary>
        Smell = new("c04.dogs.2", "moulton", "None of them will. It's the smell.") { Then = [new("c04.dogs.3", "lake", "Then we pull.") { How = "cheerful" }] },
        Heavy = Of("c04.heavy", ("carroll", "[panting] Forty million years dead. You'd think they'd dry out.")),
        Moved = Of("c04.moved", ("moulton", "[stopping] Did you lash that arm down?"), ("gedney", "Yes."), ("moulton", "[after a moment] Do it again.")),
        Knife = Of("c04.knife", ("lake", "[absorbed] Nearer with the lamp."), ("gedney", "You'll want the saw."), ("lake", "I've broken the saw.")),
        Head = Of("c04.head", ("lake", "[absorbed] Now the head. Hold it over the head.")),
        Wing = Of("c04.wing", ("lake", "[pointing with the steel] There, in the furrow. Something is folded in there.")),
        Under = Of("c04.under", ("lake", "[low] Get down. I want to see what it's lying on.")),
        Brain = Of("c04.brain", ("lake", "[hushed] Five lobes."), ("gedney", "Is that a lot?"), ("lake", "[after a pause] We manage with two.")),
        Alive = Of("c04.alive", ("gedney", "[low] Should it be warm?"), ("lake", "That's the stove."), ("gedney", "The stove's behind me."), ("lake", "[a long pause] Hold the lamp still.")),
        Flinch = Of("c04.flinch", ("gedney", "[a gasp] It pulled back."), ("lake", "Tendons. The cold lets go of them."), ("gedney", "From the knife?")),
        Wind = Of("c04.wind", ("atwood", "[raising his voice] Walls! I want walls!"), ("atwood", "Dogs first! Then the planes!")),
        Looking = Of("c04.looking", ("moulton", "[stacking snow] When did they stop barking?"), ("carroll", "Don't.")),
        Quiet = Of("c04.quiet", ("gedney", "Lake's asleep. First time in three days."), ("moulton", "Listen."), ("gedney", "That's the wind."), ("moulton", "[low] No. The dogs.")),
        Fewer = Of("c04.fewer", ("moulton", "How many can you hear?"), ("gedney", "Fewer.")),
        Barking = Of("c04.barking", ("carroll", "[from outside, shouting] Something's in with the dogs!")) with { Loud = true },
        Empty = Of("c04.empty", ("gedney", "There were eight of them under there.")) with
        { Or = ("night.counted", Of("c04.empty.counted", ("gedney", "[whispering] Seven. I counted seven."))) },
        They = Of("c04.they", ("gedney", "[hardly any breath] Professor?"), ("gedney", "[screaming into the storm] Lake!")) with { Loud = true },
        /// <summary>What Gedney says when he puts a paper down again, see <see cref="Papers"/>.</summary>
        List = Of("c04.list", ("gedney", "[low] I folded those wings myself.")),
        DogBook = Of("c04.dogbook", ("gedney", "[quietly] Looking out. Not in.")),
        WindPage = Of("c04.windpage", ("gedney", "[barely] That's not the caves.")),
        Rope = Of("c04.rope", ("atwood", "[lost in the storm] Gedney! Keep hold of the rope!")),
        Lake = Of("c04.lake", ("lake", "[outside the light, astonished] Oh. Look at you."), ("lake", "[gently] It's all right. It's all right. I only wanted to...")),
        /// <summary>The end of the night. The storm drops for one breath.</summary>
        Last = Of("c04.last", ("gedney", "[barely, to the dog] Good girl. Stay."), ("whistle", "[four notes, whistled by Gedney with no breath left]"), ("echo", "[the four notes, answered, close by]"));
}
