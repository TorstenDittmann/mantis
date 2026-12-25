using static MantisProject.Line;

namespace MantisProject;

/// <summary>What is said in chapter 12. Blind and warm.</summary>
internal static class Lines12
{
    public static readonly Line Page = new("c12.page", "book", "We covered Gedney again, and stood there like fools.\n\nThen, out of the dark, from the direction of the tunnel, came the most ordinary sound in the world. I think that if it had been any other sound, we should have run.");

    public static readonly Line
        Sound = Of("c12.sound", ("danforth", "[rigid] What was that?"), ("dyer", "[almost laughing] A penguin."), ("danforth", "Down here?")),
        Penguin = Of("c12.penguin", ("danforth", "It's as tall as I am."), ("danforth", "It's got no eyes."), ("dyer", "It never needed them.")),
        Birds = Of("c12.birds", ("dyer", "[low] Watch the birds. They hear it before we do.")),
        /// <summary>The bird that walks before them has stopped, and there is a light at the end of the tunnel.</summary>
        Bird = Of("c12.bird", ("danforth", "[whispering] It's stopped. The light. Put it out!")),
        /// <summary>Lake's list again. Beside each number there is a small pattern of dots.</summary>
        Names = Of("c12.names", ("danforth", "Lake gave them numbers."), ("danforth", "[slowly] They've put in the names."), ("dyer", "[after a long silence] Lay it back.")),
        Vault = Of("c12.vault", ("dyer", "There. Just where they carved it.")),
        Warm = Of("c12.warm", ("danforth", "The air's warm."), ("danforth", "It comes and goes."), ("dyer", "Don't.")),
        Floor = Of("c12.floor", ("dyer", "No dust. No rubble."), ("danforth", "Who sweeps it?")),
        Carvings = Of("c12.carvings", ("danforth", "These are wrong. They're copies."), ("dyer", "By a bad workman."), ("danforth", "By something that had only watched.")),
        // Said only to somebody who stands before the third of the new panels for a while. The dust below it is still white.
        Unfinished = Of("c12.unfinished", ("dyer", "[low] It isn't finished.")),
        Quiet = Of("c12.quiet", ("danforth", "[hardly a breath] The birds have stopped.")),
        Smell = Of("c12.smell", ("danforth", "That isn't them. That's something else."), ("danforth", "Light out. Light out!")) with { Loud = true },
        After = Of("c12.after", ("danforth", "Did you see it?"), ("dyer", "No."), ("danforth", "[after a pause] No. Nor did I.")),
        /// <summary>What it has shed calls with voices that it has heard. Each line is one that Lake or Gedney said in chapter 4.</summary>
        False = Of("c12.false", ("shed-lake", "[Lake's voice, every word right and the tune wrong] Nearer with the lamp."), ("danforth", "That's Lake."), ("dyer", "Lake's dead."), ("shed-lake", "[again, exactly the same] Nearer with the lamp.")),
        False2 = Of("c12.false2", ("shed-gedney", "[Gedney's voice, from low on the floor] Good girl. Stay.")),
        Burn = Of("c12.burn", ("dyer", "[shouting] Burn it! Don't listen, burn it!")) with { Loud = true };
}
