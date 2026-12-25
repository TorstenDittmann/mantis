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
        // The way through the ice, by Ice.
        /// <summary>The first strokes, then a gap too narrow for the oars, then a lead that closes and opens.</summary>
        Pull = Of("c01.pull", ("dyer", "Give way together. I have the steering oar.")),
        Gate = Of("c01.gate", ("sailor-1", "Tight one, sir. Say the word and we'll ship oars.")),
        Song = Of("c01.song", ("sailor-2", "She breathes, the ice. Wait till she opens her mouth.")),
        /// <summary>All the seals leave their floes at once, and nothing has frightened them.</summary>
        Seals = Of("c01.seals", ("gedney", "What's got into the seals?")),
        Overboard = Of("c01.overboard", ("lake", "[shouting] Man in the water! Dyer, you're closer!")) with { Loud = true },
        Bite = Of("c01.bite", ("sailor-1", "[shouting] It's got the oars! The hook, sir, the hook!")) with { Loud = true },
        Saved = Of("c01.saved", ("gedney", "[out of breath] Got him. He's breathing.")),
        Taken = Of("c01.taken", ("gedney", "[very quiet] He was there. He was right there.")),
        /// <summary>Both whales turn and are gone.</summary>
        Gone = Of("c01.gone", ("sailor-0", "They've gone. Why would they go?")),
        /// <summary>Along the foot of the berg, where the swell pulls the boat in.</summary>
        Foot = Of("c01.foot", ("sailor-1", "[low] Not too near her, sir. She pulls.")),
        /// <summary>After something longer than the ship has passed below.</summary>
        Deep = Of("c01.deep", ("sailor-2", "[low] Thirty years I've hunted whales. That was no whale.")),
        Home = Of("c01.home", ("dyer", "[shouting] The beach! Pull, all of you!")) with { Loud = true },
        Landing = Of("c01.landing", ("lake", "[amused] Mind the penguins. They've never met a professor."), ("gedney", "They think you're one of them, sir.")),
        Juno = Of("c01.juno", ("gedney", "[fond] That's Juno. She picks who she works for."), ("whistle", "[four notes, whistled by Gedney, lightly]"), ("gedney", "See? She comes to that."), ("dyer", "Where did you get that tune?"), ("gedney", "Off the wind, sir. At Cape Adare. You heard it too."), ("dyer", "[a little too quickly] No.")),
        Load = Of("c01.load", ("pabodie", "[anxious] That's our winter. Carry it like your mother."), ("gedney", "[laughing] Mine knitted me a scarf. Juno's wearing it.")),
        /// <summary>The ice with the loads on it breaks off the beach.</summary>
        Shelf = Of("c01.shelf", ("lake", "[shouting] The ice is going! Our loads are on it!"), ("gedney", "[calling] Throw them, sir! I'll catch!")),
        Kept = Of("c01.kept", ("lake", "[laughing] I've seen porters do worse.")),
        Sunk = Of("c01.sunk", ("lake", "[after a pause] Well. We'll learn to do without.")),
        /// <summary>The gully comes down behind the sledge.</summary>
        Gully = Of("c01.gully", ("dyer", "[shouting to the dogs] It's coming down behind us! Hup! Hup!")) with { Loud = true },
        Barrier = Of("c01.barrier", ("dyer", "Up the ramp. Keep them moving.")),
        Edge = Of("c01.edge", ("lake", "[calling] Stay off the edge! It isn't holding on to anything!")),
        Horn = Of("c01.horn", ("lake", "[cheerful, out of breath] That's the Arkham blowing for us. Show her we're up, Dyer.")),
        Top = Of("c01.top", ("danforth", "[quietly] There's nothing there."), ("lake", "Five million square miles of it."), ("danforth", "Nobody's ever stood here and looked at it."), ("lake", "[cheerful] Nobody we know of.")),
        Mast = Of("c01.mast", ("danforth", "Last guy rope, sir."), ("danforth", "[listening, then delighted] Arkham hears us. So does Boston!"), ("lake", "Then let's find them something worth hearing."));
}
