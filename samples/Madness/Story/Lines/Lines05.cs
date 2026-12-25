using static MantisProject.Line;

namespace MantisProject;

/// <summary>What is said in chapter 5. Worry, far from everybody.</summary>
internal static class Lines05
{
    public static readonly Line Page = new("c05.page", "book", "Lake signed off after four in the morning. We were to speak again at ten.\n\nAt ten there was nothing. Nor at noon, when the wind nearly took our own tents. Nor at three, when it had dropped, and there was no more excuse for him.\n\nHe had four aeroplanes, and a wireless set in each.");

    public static readonly Line
        Call = Of("c05.call", ("dyer", "[into the microphone] Lake, this is Dyer. Come in."), ("dyer", "Lake. Come in.")),
        Signal = Of("c05.signal", ("radio", "[through static, four notes]"), ("danforth", "[starting up] There! That was him!"), ("dyer", "Say that again, Lake."), ("radio", "[the four notes, in exactly the same way]"), ("danforth", "[uncertain] Gedney whistles that. For the dogs."), ("dyer", "[after a moment] It's the set. Go on turning.")),
        Nothing = Of("c05.nothing", ("danforth", "Four planes. Four sets."), ("danforth", "You'd think one of them would be lucky."), ("pabodie", "The storm took his masts."), ("danforth", "All four?")),
        Go = Of("c05.go", ("dyer", "[quietly] Wake McTighe.")),
        Flight = Of("c05.flight", ("mctighe", "Ten men, seven dogs, one sledge."), ("mctighe", "[dry] Nobody walk about.")),
        Shaft = Of("c05.shaft", ("danforth", "Down there. That's where Lake drilled on the way."), ("pabodie", "Neat work."), ("pabodie", "[softly] He always fills them in.")),
        Ice = Of("c05.ice", ("mctighe", "[shouting] Ice on the wings! Rock her loose!")) with { Loud = true },
        Engine = Of("c05.engine", ("mctighe", "[shouting] Number two's gone! Keep her level!")) with { Loud = true },
        Larsen = Of("c05.larsen", ("larsen", "[shouting, a Norwegian] Land! There! Mountains!"), ("mctighe", "How far?"), ("pabodie", "[slowly] That can't be right.")),
        // The poem of chapter 1 goes on. In chapter 7 he loses the end of a line, and in chapter 14 he does not know it any more.
        Poem = Of("c05.poem", ("danforth", "[too lightly] Their sulphurous currents down Yaanek, in the ultimate climes of the pole."), ("dyer", "[not unkindly] Not now.")),
        Mirage = Of("c05.mirage", ("danforth", "Professor. Above the peaks.")),
        Mirage2 = Of("c05.mirage2", ("dyer", "Ice dust. It's a mirage."), ("danforth", "Of what?")),
        Smoke = Of("c05.smoke", ("ropes", "I see the camp."), ("ropes", "[after a pause] Nobody's waving."));
}
