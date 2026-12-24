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
        Promise = Of("c14.promise", ("dyer", "We found rocks. Rocks and wind."), ("danforth", "Rocks and wind."), ("dyer", "[after a while] What did you see?"), ("danforth", "[politely] Nothing, sir.")),
        Warning = Of("c14.warning", ("book", "I told the world that it was the wind."), ("book", "I told it well. Nobody was frightened."), ("book", "And so they are going back.")) with
        { Or = ("graves.honest", Of("c14.warning.honest", ("book", "I told the world the truth. The world was very kind about it."), ("book", "It was the cold, they said, and the loss of my friends."), ("book", "And so they are going back."))) },
        Sail = Of("c14.sail", ("book", "The Starkweather-Moore Expedition has ships, and better drills than ours. They mean to melt the ice, and go down.")),
        Mother = Of("c14.mother", ("book", "I have a letter from Gedney's mother. She asks if he was cold.")),
        Danforth = Of("c14.danforth", ("book", "Danforth will not tell me what he saw. At night he says a few words. 'The carven rim.' 'The eyes in darkness.' Then he asks me what station this is.")),
        End = Of("c14.end", ("book", "I know what curiosity is. It took me down that tunnel when I had every reason to turn back."), ("book", "Let it sleep."), ("book", "If anything down there still calls, do not answer.")),
        /// <summary>After the credits: the same flight, from the other seat. What he sees is the end of the game.</summary>
        Seat = Of("c14.seat", ("danforth", "[calm] He's flying very well."), ("danforth", "He told me not to look back."), ("danforth", "[after a long while] It isn't the caves."), ("danforth", "It isn't them at all."), ("danforth", "[as one recognizes somebody] Oh.")),
        Seen = Of("c14.seen", ("danforth", "[whispering] The black pit. The carven rim."), ("danforth", "[whispering] The windowless solids. The wings. The eyes in darkness."), ("danforth", "[whispering] The original. The eternal. The undying.")),
        Tower = Of("c14.tower", ("dyer", "Eyes on the snow. Only the snow."), ("danforth", "[tonelessly] Only the snow."));
    /// <summary>On the way to the plane Danforth stands still and looks at the violet mountains.</summary>
    public static readonly Line[] Stops = [Of("c14.stops", ("danforth", "[far away] They're higher than ours. Look.")), Of("c14.stops2", ("danforth", "[far away] Even they were afraid of those.")), Of("c14.stops3", ("danforth", "[softly] Something is lit up, back there."))];
    /// <summary>Dyer pulls him on.</summary>
    public static readonly Line[] Drag = [Of("c14.drag", ("dyer", "[hard] No. Walk.")), Of("c14.drag2", ("dyer", "[panting] Danforth! The plane! Look at the plane!")), Of("c14.drag3", ("dyer", "[shouting] It's behind us, boy! Run!"))];
}
