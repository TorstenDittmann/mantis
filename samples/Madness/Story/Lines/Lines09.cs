using static MantisProject.Line;

namespace MantisProject;

/// <summary>What is said in chapter 9. Reverence, then guilt.</summary>
internal static class Lines09
{
    public static readonly Line Page = new("c09.page", "book", "I must explain about the walls.\n\nThey hung no pictures in that city. The walls were the pictures, floor to ceiling, room after room, cut two inches deep by people who wished to be remembered. Anybody could have read them.\n\nI wish to Heaven that we had been stupider men.");

    public static readonly Line
        Bands = Of("c09.bands", ("danforth", "It goes all the way round."), ("danforth", "It's a story. Where does it start?"), ("dyer", "[lifting the torch] With the stars.")),
        Made = Of("c09.made", ("dyer", "There was nothing here when they came."), ("dyer", "They made it. All of it. To eat."), ("danforth", "And us?"), ("dyer", "[after a pause] By mistake.")),
        Slaves = Of("c09.slaves", ("danforth", "These have no shape."), ("danforth", "Here it's a crane. Here it's a wall."), ("dyer", "A tool."), ("danforth", "It's got eyes.")),
        Rose = Of("c09.rose", ("dyer", "Shoggoths."), ("danforth", "The book swears there were never any here."), ("dyer", "The book was being kind."), ("danforth", "[close to the wall] Look what they did. No heads.")),
        Enemies = Of("c09.enemies", ("dyer", "A war."), ("danforth", "Out of the sea. And then out of the sky.")),
        Lost = Of("c09.lost", ("danforth", "They win. They always win."), ("danforth", "And every time there are fewer of them.")),
        Graves = Of("c09.graves", ("danforth", "They're burying somebody. Upright."), ("danforth", "Under a star with five points."), ("dyer", "[quietly] I see it."), ("danforth", "Professor, who dug those graves?")),
        Shunned = Of("c09.shunned", ("danforth", "They never finished this one."), ("danforth", "Mountains. And everybody's looking away.")),
        Snow = Of("c09.snow", ("dyer", "[softly] It's snowing in the pictures.")),
        Down = Of("c09.down", ("dyer", "They didn't die out. They moved."), ("danforth", "Where to?"), ("dyer", "Down. There's a sea.")),
        /// <summary>A tin from the camp stands in a dish of stone, where nobody of the camp has ever been.</summary>
        Dots = Of("c09.dots", ("danforth", "Two dots, over that one. Three over this."), ("dyer", "They've numbered the doors."), ("danforth", "Then we want three.")),
        Went = Of("c09.went", ("danforth", "[whispering] Something went past. There."), ("dyer", "[whispering] Which way?"), ("danforth", "[whispering] Ours.")),
        Fell = Of("c09.fell", ("danforth", "[shouting] Professor! Are you hurt?"), ("dyer", "[in pain] No. Go round. Follow the threes!")) with { Loud = true },
        /// <summary>He has fallen into a room below, and is alone with five of them.</summary>
        Alone = Of("c09.alone", ("dyer", "[hardly a breath] That's my paper.")),
        Counted = Of("c09.counted", ("danforth", "That's our paper."), ("dyer", "I left it behind us."), ("danforth", "[very quietly] They've counted it.")),
        Shelf = Of("c09.shelf", ("danforth", "That's one of ours."), ("dyer", "Lake never came this far."), ("danforth", "[slowly] No. He didn't.")),
        Map = Of("c09.map", ("danforth", "That's us. That's the tunnel."), ("dyer", "Copy it.")),
        Abyss = Of("c09.abyss", ("dyer", "A mile, and steep."), ("danforth", "We've light for four hours."), ("dyer", "One torch at a time, then."), ("danforth", "You're not going to say we should turn back?"), ("dyer", "Are you?")),
        /// <summary>Something went past behind them while they copied the map. They were alone when they came in.</summary>
        Floor = Of("c09.floor", ("danforth", "[very low] Professor. The floor."), ("danforth", "That wasn't there when we came in.")),
        Warm = Of("c09.warm", ("dyer", "[drawing back his hand] It's warm."), ("danforth", "We were standing right here."));
    public static readonly Line[] Before = [Bands, Slaves, Enemies, Snow];
    public static readonly Line[] After = [Made, Rose, Lost, Down];
}
