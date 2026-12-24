using static MantisProject.Line;

namespace MantisProject;

/// <summary>What is said in chapter 8. Being watched.</summary>
internal static class Lines08
{
    public static readonly Line Page = new("c08.page", "book", "We came down at half past twelve on hard, smooth snow.\n\nWe took rope, torches, one camera, and a bag of paper to tear up and drop behind us, as boys do when they play hare and hounds.\n\nWe meant to stay two hours.");

    public static readonly Line
        Landed = Of("c08.landed", ("dyer", "Two hours. No more."), ("dyer", "Rope. Torches. Tear up the spare notebook."), ("danforth", "[trying to be light] Hare and hounds. Which are we?")),
        Rampart = Of("c08.rampart", ("dyer", "Six feet by eight. No mortar."), ("danforth", "Five points."), ("dyer", "[shortly] I can count.")),
        Walk = Of("c08.walk", ("danforth", "There's a book at Miskatonic they keep locked."), ("dyer", "I've read it."), ("danforth", "Then you know what it calls this place."), ("dyer", "[walking on] Mind the ice.")),
        Steps = Of("c08.steps", ("danforth", "[stopping] Walk again."), ("danforth", "Now stop."), ("danforth", "[whispering] That was one too many.")),
        Print = Of("c08.print", ("danforth", "Wait. There, in the snow."), ("dyer", "Wind."), ("danforth", "Three-cornered wind.")),
        Below = Of("c08.below", ("danforth", "You can see down. There are streets."), ("dyer", "Don't stand on it.")),
        Piping = Of("c08.piping", ("danforth", "That's not from the mountains."), ("danforth", "It's from underneath.")),
        Roof = Of("c08.roof", ("danforth", "[very low] On the roof. Don't look up."), ("dyer", "Since when?"), ("danforth", "Since the rampart.")),
        Bridge = Of("c08.bridge", ("danforth", "[shouting] The bridge! It's coming down!")) with { Loud = true },
        Two = Of("c08.two", ("danforth", "That's two."), ("dyer", "Don't count them."), ("danforth", "Somebody should.")),
        Arch = Of("c08.arch", ("dyer", "Ten feet high. Six wide."), ("danforth", "[softly] Not our kind of door."), ("dyer", "Drop a piece of paper."));
}
