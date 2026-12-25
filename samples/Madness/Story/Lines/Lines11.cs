using static MantisProject.Line;

namespace MantisProject;

/// <summary>What one of the Old Ones thinks in chapter 11. Short, plain, in the present. It has no word for "I". Homesick.</summary>
internal static class Lines11
{
    public static readonly Line Page = new("c11.page", "book", "I cannot know this. Nobody told me, and there is nobody left who could.\n\nBut I have read their walls. I have opened their graves. I know how many got up from the snow that night, and how far each of them came.\n\nPoor devils. After all, they were not evil things of their kind.\n\nThis is how I think it was.");

    public static readonly Line
        Wake = Of("c11.wake", ("elder", "Cold."), ("elder", "The air is thin. It is the wrong air."), ("elder", "Small warm animals. They scream.")),
        Table = Of("c11.table", ("elder", "This one was opened. While it slept."), ("elder", "With small knives. With great care."), ("elder", "They wished to know.")),
        Kin = Of("c11.kin", ("elder", "Wake. The sky is wrong."), ("elder", "Wake. We have slept too long.")),
        Six = Of("c11.six", ("elder", "Six do not answer."), ("elder", "Upright, then. And the star. There is time for that.")),
        Lamp = Of("c11.lamp", ("elder", "One of them holds a light."), ("elder", "It is afraid. So is this one.")),
        Word = Of("c11.word", ("whistle", "[four notes, whistled by Gedney with no breath left]"), ("elder", "It has our word."), ("elder", "Where did it hear our word?")),
        Answer = Of("c11.answer", ("piping", "[the four notes, answered by an Old One, gently]"), ("elder", "It says the word, and does not know what it says.")),
        Learn = Of("c11.learn", ("elder", "They opened one of us, to learn."), ("elder", "We open one of them.")),
        Flight = Of("c11.flight", ("elder", "The stars have moved."), ("elder", "The mountains have not.")),
        Image = Of("c11.image", ("elder", "Someone stands in the ice."), ("elder", "So that is what they saw.")),
        Fallen = Of("c11.fallen", ("elder", "The roof has come down here."), ("elder", "That stops only what has bones.")),
        Echo = Of("c11.echo", ("elder", "That was our own voice.")),
        Home = Of("c11.home", ("elder", "No lamp."), ("elder", "No voice."), ("elder", "Ice, up to the third floor.")),
        Toy = Of("c11.toy", ("elder", "This was made for small arms."), ("elder", "It still knows our word.")),
        House = Of("c11.house", ("elder", "This was a door. Someone lived here who sang.")),
        Young = Of("c11.young", ("elder", "They left in order. The young ones first.")),
        Lights = Of("c11.lights", ("elder", "They took their lamps with them."), ("elder", "They meant to light them again.")),
        Deep = Of("c11.deep", ("elder", "The last wall says where they went."), ("elder", "Down. To the water.")),
        /// <summary>It lays down Lake's list on the way, with their names on it. Dyer finds it there in chapter 12.</summary>
        Names = Of("c11.names", ("elder", "The small ones counted us."), ("elder", "We have names.")),
        Voice = Of("c11.voice", ("shoggoth", "[the four notes, from far below]"), ("elder", "There. Someone calls."), ("elder", "Someone is alive.")),
        False = Of("c11.false", ("elder", "It has our voice."), ("elder", "It has no one's face.")),
        Lost = Of("c11.lost", ("elder", "We made you.")) with { Loud = true };
}
