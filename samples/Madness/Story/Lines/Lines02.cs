using static MantisProject.Line;

namespace MantisProject;

/// <summary>What is said in chapter 2. Pride and hurry.</summary>
internal static class Lines02
{
    public static readonly Line Page = new("c02.page", "book", "Pabodie's drill went through rock that no one had ever seen. By January we had ferns in stone, seaweed, trilobites: proof that this white waste had once been warm.\n\nWe were pleased with ourselves. Then Lake, our biologist, laid three bits of slate together on a crate, and stopped talking.");

    public static readonly Line
        Drill = Of("c02.drill", ("pabodie", "[fond] Let her do the work."), ("pabodie", "When she sings, ease off.")),
        Sings = Of("c02.sings", ("pabodie", "[sharply] She's singing! Ease off!")) with { Loud = true },
        Core = Of("c02.core", ("pabodie", "[pleased] Granite. Older than fish."), ("atwood", "Older than what?"), ("pabodie", "Than anything, Atwood.")),
        Marks = Of("c02.marks", ("dyer", "There's something in it."), ("atwood", "[flat] The bit does that, sir. They all come up scratched.")),
        Charge = Of("c02.charge", ("atwood", "[calm] Gently. It doesn't like the cold any more than you do.")),
        Blast = Of("c02.blast", ("atwood", "[bellowing] Ears!")) with { Loud = true },
        Seals = Of("c02.seals", ("pabodie", "[low] Clean, if you can. The dogs don't care, but I do.")),
        Wind = Of("c02.wind", ("pabodie", "[calling] Watch the snow! Where it smokes, it goes through!")) with { Loud = true },
        Heave = Of("c02.heave", ("pabodie", "[shouting] The ice is moving! Go, or go around!")) with { Loud = true },
        Bridge = Of("c02.bridge", ("pabodie", "[slowly] Hear that? It's hollow under us.")),
        Crevasse = Of("c02.crevasse", ("dyer", "[shouting] The bridge is going! Hold them!")) with { Loud = true },
        Run = Of("c02.run", ("pabodie", "[shouting] It's opening! Go, go!")) with { Loud = true },
        Rope = Of("c02.rope", ("pabodie", "[from far above] Dyer? Say something!"), ("dyer", "[echoing, slow] It goes on down. It's blue. And then it isn't.")),
        Low = Of("c02.low", ("pabodie", "[low] There are two of them on the old bridge. One rope, Dyer.")),
        Thin = Of("c02.thin", ("pabodie", "[from far above] That end is thin! Lie down on it!")),
        Run2 = Of("c02.opens", ("pabodie", "[from far above, shouting] It's opening! Get on the wall!")) with { Loud = true },
        Gone = Of("c02.gone", ("dyer", "[quietly] He's gone.")),
        Lost = Of("c02.lost", ("pabodie", "[very quietly] They're still alive down there."), ("dyer", "I know."), ("dyer", "Cut the trace.")) with { Or = ("print.saved", Of("c02.saved", ("pabodie", "[a long breath] All of them. By God, all of them."), ("dyer", "[hoarse] Give them something to eat."))) },
        Lake = Of("c02.lake", ("atwood", "[puzzled] He hasn't said a word since noon."), ("pabodie", "Lake?"), ("atwood", "That's what I mean.")),
        Fits = Of("c02.print", ("lake", "[hushed] Three pieces. Look how they fit.")),
        Ripple = Of("c02.print.3", ("dyer", "It's a ripple. Pressure does that.")),
        Print = Of("c02.print.2", ("lake", "A foot across. And it has ribs.")),
        InStep = Of("c02.print.4", ("lake", "The same ripple three times? In step?")),
        West = Of("c02.west", ("lake", "[with growing heat] Something walked here, Dyer. Before there was anything to walk."), ("lake", "I want the planes. All four.")),
        Doubt = Of("c02.doubt", ("dyer", "[tired] There was nothing alive then that you could see."), ("lake", "Then come and prove it."), ("dyer", "I'll stay with the drill."), ("lake", "[kindly] You'll kick yourself."));
}
