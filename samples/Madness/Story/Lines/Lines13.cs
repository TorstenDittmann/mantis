using static MantisProject.Line;

namespace MantisProject;

/// <summary>What is said in chapter 13. Panic.</summary>
internal static class Lines13
{
    public static readonly Line Page = new("c13.page", "book", "Eight had got up from the snow at Lake's camp. Two men had accounted for four of them, and I have told nobody until now.\n\nI had been listening for the others all evening. I want it written down what I was afraid of, one hour before I knew better.");

    // Nobody has breath for more than four words while he runs. From his fall on, Danforth answers somebody who is not there.
    public static readonly Line
        Four = Of("c13.four", ("danforth", "[slowly] That's all of them, then."), ("dyer", "[a long breath] They only wanted to go home."), ("dyer", "Whatever they were, Danforth, they were men.")),
        Slime = Of("c13.slime", ("danforth", "It's still wet."), ("danforth", "[rising] Professor. It can write."), ("dyer", "Quietly."), ("danforth", "[a scream that breaks out of him]")),
        Voice = Of("c13.voice", ("shoggoth", "[piping over a wide range] Tekeli-li! Tekeli-li!"), ("danforth", "[shouting] One's still alive!"), ("dyer", "Run.")) with { Loud = true },
        Hurt = Of("c13.hurt", ("danforth", "[running] It's slow! It's hurt!"), ("dyer", "[running] Save your breath!")) with { Loud = true },
        /// <summary>He has fallen.</summary>
        Down = Of("c13.down", ("dyer", "[shouting] Up! Danforth! Up!"), ("danforth", "[polite, to somebody else] Mind the doors.")) with { Loud = true },
        /// <summary>Where the ways part.</summary>
        Which = Of("c13.which", ("dyer", "[shouting] Left or right?"), ("danforth", "[light, running] Change at Park Street."), ("dyer", "[shouting] The star! There!")) with { Loud = true },
        /// <summary>When the player has run past a sign with four points, or with six. Five is right.</summary>
        Astray = Of("c13.astray", ("danforth", "Four points. Wrong train.")), Astray6 = Of("c13.astray6", ("danforth", "Six points. Wrong train.")),
        Birds = Of("c13.birds", ("dyer", "[hissing] Light out. Now."), ("danforth", "[whispering, pleased] This is our stop."), ("dyer", "[hissing] Quiet.")),
        Roof = Of("c13.roof", ("dyer", "[shouting] Bring it down!")) with { Loud = true },
        Torches = Of("c13.torches", ("dyer", "[shouting] Its eyes! Both torches!")) with { Loud = true },
        Look = Of("c13.look", ("danforth", "[no voice left] That's not..."), ("dyer", "[shouting] Don't look! Run!")) with { Loud = true },
        Subway = Of("c13.subway", ("danforth", "[chanting, light, not himself] South Station Under. Washington Under."), ("danforth", "[chanting] Park Street Under. Kendall."), ("danforth", "[chanting] Central. Harvard."));
}
