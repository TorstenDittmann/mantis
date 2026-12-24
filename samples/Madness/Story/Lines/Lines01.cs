using static MantisProject.Line;

namespace MantisProject;

/// <summary>What is said in chapter 1. Bright adventure, with something under it.</summary>
internal static class Lines01
{
    /// <summary>The page before the chapter, in Dyer's hand.</summary>
    public static readonly Line Page = new("c01.page", "book", "I am forced into speech because men of science have refused to follow my advice without knowing why.\n\nIn 1930 I led the Miskatonic University Expedition to the Antarctic. Twenty men, fifty-five dogs, five aeroplanes and a new kind of drill. We wanted rock from deep down. That was all we wanted.");

    public static readonly Line
        Deck = Of("c01.deck", ("pabodie", "[proud, over the wind] There. Erebus. Twelve thousand feet."), ("danforth", "[quoting, happy] The lavas that restlessly roll..."), ("pabodie", "[dry] Is he always like this?"), ("dyer", "He reads.")),
        Erebus = Of("c01.erebus", ("dyer", "[brisk] Boats away, while it's calm.")),
        /// <summary>In the boat, while something large passes under it.</summary>
        Bump = Of("c01.bump", ("gedney", "[uneasy] Something bumped us."), ("dyer", "Ice."), ("gedney", "Ice doesn't come back.")),
        Orcas = Of("c01.orcas", ("lake", "[shouting] Killer whales! Off the edge!")) with { Loud = true },
        Floe = Of("c01.floe", ("gedney", "[shouting] She's splitting! Jump!")) with { Loud = true },
        Calving = Of("c01.calving", ("pabodie", "[roaring] The cliff's coming down! Row!")) with { Loud = true },
        Wave = Of("c01.wave", ("gedney", "[out of breath, laughing] Does it always do that?"), ("dyer", "I've never been here before either.")),
        Landing = Of("c01.landing", ("lake", "[amused] Mind the penguins. They've never met a professor."), ("gedney", "They think you're one of them, sir.")),
        Juno = Of("c01.juno", ("gedney", "[fond] That's Juno. She picks who she works for."), ("whistle", "[four notes, whistled by Gedney, lightly]"), ("gedney", "See? She comes to that."), ("dyer", "Where did you get that tune?"), ("gedney", "Off the wind, sir. At Cape Adare. You heard it too."), ("dyer", "[a little too quickly] No.")),
        Load = Of("c01.load", ("pabodie", "[anxious] That's my drill. Carry it like your mother.")),
        Barrier = Of("c01.barrier", ("dyer", "Up the ramp. Keep them moving.")),
        Edge = Of("c01.edge", ("lake", "[calling] Stay off the edge! It isn't holding on to anything!")),
        Top = Of("c01.top", ("danforth", "[quietly] There's nothing there."), ("lake", "Five million square miles of it."), ("danforth", "Nobody's ever stood here and looked at it."), ("lake", "[cheerful] Nobody we know of.")),
        Mast = Of("c01.mast", ("danforth", "Last guy rope, sir."), ("danforth", "[listening, then delighted] Arkham hears us. So does Boston!"), ("lake", "Then let's find them something worth hearing."));
}
