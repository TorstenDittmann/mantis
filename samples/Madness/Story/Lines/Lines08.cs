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
        Arch = Of("c08.arch", ("dyer", "Ten feet high. Six wide."), ("danforth", "[softly] Not our kind of door."), ("dyer", "Drop a piece of paper.")),
        Hang = Of("c08.hang", ("danforth", "[shouting, over the edge] I'm hanging! Dyer!"), ("dyer", "[strained] I have you. Climb.")) with { Loud = true },
        Up = Of("c08.up", ("danforth", "[panting] I looked down. I shouldn't have."), ("dyer", "Give me your hand. Good.")),
        Down = Of("c08.down", ("danforth", "I'll go first. You keep looking."), ("dyer", "I'm looking."), ("danforth", "Don't blink, Professor.")),
        Cut = Of("c08.cut", ("danforth", "[screaming, below] It's at the rope! It's cutting the rope!"), ("danforth", "[screaming] Slide! Slide!")) with { Loud = true },
        Panes = Of("c08.panes", ("dyer", "White ice holds. Clear ice doesn't."), ("danforth", "And grey?"), ("dyer", "Walk quickly.")),
        Quiet = Of("c08.quiet", ("danforth", "[whispering] Stop. Listen."), ("dyer", "[after a pause] That's only us."), ("danforth", "[whispering] We stopped, Professor."));
    /// <summary>They grasp the rule: it comes only while nobody looks.</summary>
    public static readonly Line Still = Of("c08.still", ("danforth", "[slowly] That pillar was on the other roof."), ("dyer", "Pillars don't walk."), ("danforth", "[whispering] No. Not while we look at it."));
    /// <summary>Danforth stares at it. Dyer may go on.</summary>
    public static readonly Line[] Held = [Of("c08.held", ("danforth", "[tight] I have it. Go.")), Of("c08.held2", ("danforth", "[tight] I see it. Move.")), Of("c08.held3", ("danforth", "[through his teeth] Go. Go on."))];
    /// <summary>Danforth can look no longer, and runs.</summary>
    public static readonly Line[] Run = [Of("c08.run", ("danforth", "[breaking] I can't. Your turn!")), Of("c08.run2", ("danforth", "[running] You look! You look!")), Of("c08.run3", ("danforth", "[running] My eyes. Take it, take it!"))];
    public static readonly Line[] Close = [Of("c08.close", ("danforth", "[shouting] Behind you! Turn round!")) with { Loud = true }, Of("c08.close2", ("danforth", "[shouting] Professor! It's right there!")) with { Loud = true }, Of("c08.close3", ("danforth", "[shouting] Look at it! Now!")) with { Loud = true }];
    /// <summary>Snow hides it.</summary>
    public static readonly Line[] Blind = [Of("c08.blind", ("danforth", "[afraid] Snow. I've lost it.")), Of("c08.blind2", ("danforth", "[afraid] I can't see. Can you see it?")), Of("c08.blind3", ("danforth", "[whispering] Where is it? Where is it?"))];
}
