using static MantisProject.Line;

namespace MantisProject;

/// <summary>What is said in chapter 7. Thin air, too high.</summary>
internal static class Lines07
{
    public static readonly Line Page = new("c07.page", "book", "Danforth would not stay in that camp, and I could not.\n\nWith nothing aboard but fuel, one aeroplane might just get over. The lowest pass lay at more than twenty-three thousand feet. We told the others that we wanted samples of the rock.\n\nWe thought we had seen the worst.");

    public static readonly Line
        Start = Of("c07.start", ("danforth", "Nineteen thousand. She climbs like an elevator."), ("danforth", "[a thin laugh] Nothing left to throw out but us.")),
        Poem = Of("c07.poem", ("danforth", "[trying to be light] That groan as they roll down... down..."), ("dyer", "Mount Yaanek."), ("danforth", "[after a pause] I knew that.")),
        Cubes = Of("c07.cubes", ("dyer", "Those cubes on the slope."), ("danforth", "You're the geologist."), ("dyer", "[after a pause] Yes.")),
        Windows = Of("c07.windows", ("dyer", "It's wind and rock."), ("danforth", "With windows?")),
        Caves = Of("c07.caves", ("danforth", "Hear that? In the caves?"), ("danforth", "Up and down. That's Gedney's tune."), ("dyer", "Fly the plane.")),
        Take = Of("c07.take", ("danforth", "[shouting] Downdraft! Help me hold her!")) with { Loud = true },
        Rudder = Of("c07.rudder", ("danforth", "[shouting] Rudder's gone soft! Use the engines!")) with { Loud = true },
        Weight = Of("c07.weight", ("danforth", "[shouting] We're too heavy! Throw it out!"), ("dyer", "Throw what out?"), ("danforth", "Anything! The food!")),
        Piping = Of("c07.piping", ("dyer", "Don't listen to it. Nose up.")),
        City = Of("c07.city", ("dyer", "[barely a voice] Oh, God.")),
        City2 = Of("c07.city2", ("danforth", "[after a long while] 'Of what,' I said.")),
        River = Of("c07.river", ("dyer", "There was a river here. Through the middle."), ("danforth", "Where did it go?"), ("dyer", "Down."));
}
