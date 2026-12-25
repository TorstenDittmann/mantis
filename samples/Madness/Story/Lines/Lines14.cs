using static MantisProject.Line;

namespace MantisProject;

/// <summary>What is said in chapter 14. Relief that does not hold.</summary>
internal static class Lines14
{
    public static readonly Line Page = new("c14.page", "book", "I do not remember the way back. I remember the ramp, and daylight, and that Danforth had begun again with the stations.\n\nWe had still to find the aeroplane, and start it, and fly it through that pass, past every one of those caves.\n\nDanforth was a better pilot than I shall ever be. I have often wished that I had let him fly. He would have had to look ahead.");

    public static readonly Line
        Out = Of("c14.out", ("danforth", "[under his breath] Kendall. Central. Harvard."), ("dyer", "Up. Just go up.")),
        West = Of("c14.west", ("danforth", "[calm, suddenly] The sky's cleared."), ("dyer", "[slowly] Those are the ones they wouldn't carve."), ("danforth", "They're beautiful."), ("dyer", "Don't look at them.")),
        Engine = Of("c14.engine", ("danforth", "She's frozen solid! Two minutes!"), ("dyer", "[loading] You'll have them.")),
        Hurry = Of("c14.hurry", ("danforth", "[shouting] She's catching! Hold them off!")),
        Starts = Of("c14.starts", ("danforth", "[shouting] She's running! Get in! Get in!")) with { Loud = true },
        Fly = Of("c14.fly", ("dyer", "Change seats."), ("danforth", "I can fly."), ("dyer", "Your hands."), ("danforth", "[looking at them, mildly] So they are.")),
        Caves = Of("c14.caves", ("danforth", "There's mist in the caves."), ("dyer", "Look at the floor, Danforth.")),
        Scream = Of("c14.scream", ("danforth", "[shrieking] Tekeli-li! Tekeli-li!"), ("dyer", "[fighting the controls] Danforth! Sit down!")) with { Loud = true },
        /// <summary>Behind the pass, with long silences between them. The words are from the last page of the book, and nobody explains them.</summary>
        Pit = Of("c14.pit", ("danforth", "[whispering] The black pit."), ("dyer", "[after a moment] Danforth?")),
        Rim = Of("c14.rim", ("danforth", "[whispering] The carven rim."), ("dyer", "[quietly] What did you see?"), ("danforth", "[politely] Nothing, sir.")),
        Wings = Of("c14.wings", ("danforth", "[whispering, to himself] The wings. The moon-ladder."), ("dyer", "[low] Look ahead, boy.")),
        Eyes = Of("c14.eyes", ("danforth", "[barely audible] The eyes in darkness.")),
        Promise = Of("c14.promise", ("dyer", "[after a long while] We found rocks. Rocks and wind."), ("danforth", "Rocks and wind, sir.")) with
        { Or = ("graves.honest", Of("c14.promise.honest", ("dyer", "[after a long while] They won't believe us."), ("danforth", "[gently] No, sir."))) },
        /// <summary>When the player turns round to see for himself. There is only sky.</summary>
        Dont = Of("c14.dont", ("danforth", "[quick, quiet] Don't, sir.")),
        /// <summary>He gives him the first line of his own poem.</summary>
        Poem = Of("c14.poem", ("dyer", "[slowly, offering it] The lavas that restlessly roll..."), ("danforth", "[politely] I don't know that one, sir.")),
        /// <summary>In the dark, after the engines have stopped.</summary>
        Undying = Of("c14.undying", ("danforth", "[whispering] The original. The eternal. The undying.")),
        Tower = Of("c14.tower", ("dyer", "Eyes on the snow. Only the snow."), ("danforth", "[tonelessly] Only the snow."));
    /// <summary>On the way to the plane Danforth stands still and looks at the violet mountains.</summary>
    public static readonly Line[] Stops = [Of("c14.stops", ("danforth", "[far away] They're higher than ours. Look.")), Of("c14.stops2", ("danforth", "[far away] Even they were afraid of those.")), Of("c14.stops3", ("danforth", "[softly] Something is lit up, back there."))];
    /// <summary>Dyer pulls him on.</summary>
    public static readonly Line[] Drag = [Of("c14.drag", ("dyer", "[hard] No. Walk.")), Of("c14.drag2", ("dyer", "[panting] Danforth! The plane! Look at the plane!")), Of("c14.drag3", ("dyer", "[shouting] It's behind us, boy! Run!"))];
}
