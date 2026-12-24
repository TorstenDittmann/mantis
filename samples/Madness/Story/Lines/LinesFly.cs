using static MantisProject.Line;

namespace MantisProject;

/// <summary>What is said about flying itself, in chapters 5 and 7, where Lines05 and Lines07 have no words yet. By Flight, for Story to make better.</summary>
internal static class LinesFly
{
    public static readonly Line
        Gale = Of("c05.gale", ("mctighe", "There's ice in that cloud."), ("mctighe", "Stay up in it, or go down on the deck and dodge hills. Your choice, sir.")),
        Pump = Of("c05.pump", ("mctighe", "[shouting] Prime her! Let go when the needle's in the green!")),
        Lift = Of("c07.lift", ("danforth", "She's got no more in her."), ("danforth", "Look at the snow. It goes straight up, there, along the wall."), ("danforth", "Circle in that.")),
        Breath = Of("c07.breath", ("danforth", "It breathes. See the plume on the ridge?"), ("danforth", "It blows. And then it stops.")),
        Again = Of("c07.again", ("danforth", "[breathless] Threw us out like a rat."), ("dyer", "Again.")),
        Wall = Of("c07.wall", ("danforth", "It goes up on the left. Along the rock."), ("dyer", "How close?"), ("danforth", "Closer.")),
        Left = Of("c07.left", ("danforth", "[shouting] The caves! On the left! It's coming!")) with { Loud = true },
        Right = Of("c07.right", ("danforth", "[shouting] The caves! On the right! It's coming!")) with { Loud = true },
        Early = Of("c07.early", ("danforth", "[shouting] Now! Now, it's coming!"), ("dyer", "It isn't. Listen to the rock.")) with { Loud = true },
        Plates = Of("c07.plates", ("danforth", "The camera's on its strap. Nobody will believe us without plates."), ("danforth", "Lower. Hold her level, and take them when they fill the glass.")),
        Land = Of("c07.land", ("danforth", "There. Above the last roofs. Flat as a table."), ("danforth", "[lightly] After you, Professor."));
}
