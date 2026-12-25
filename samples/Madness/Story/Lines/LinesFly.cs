using static MantisProject.Line;

namespace MantisProject;

/// <summary>What is said about flying itself, in chapters 5 and 7, where Lines05 and Lines07 have no words yet. By Flight, for Story to make better.</summary>
internal static class LinesFly
{
    public static readonly Line
        Gale = Of("c05.gale", ("mctighe", "There's ice in that cloud."), ("mctighe", "Stay up in it, or go down on the deck and dodge hills. Your choice, sir.")),
        // Said before in the hut, by both of them. The recordings are the same, and that is the point of it.
        Answer = Of("c05.call", ("dyer", "[into the microphone] Lake, this is Dyer. Come in.")) with { Then = [new Line("c05.signal.4", "radio", "[the four notes, in exactly the same way]")] },
        Pump = Of("c05.pump", ("mctighe", "[shouting] Prime her! Let go when the needle's in the green!")),
        Lift = Of("c07.lift", ("danforth", "She's got no more in her."), ("danforth", "Look at the snow. It goes straight up, there, along the wall.")),
        Breath = Of("c07.breath", ("danforth", "It breathes. See the plume on the ridge?"), ("danforth", "It blows. And then it stops.")),
        Again = Of("c07.again", ("danforth", "[breathless] Threw us out like a rat."), ("dyer", "Again.")),
        Wall = Of("c07.wall", ("danforth", "It goes up on the left. Along the rock."), ("dyer", "How close?"), ("danforth", "Closer.")),
        Left = Of("c07.left", ("danforth", "[shouting] Left! The caves on the left!")) with { Loud = true },
        Right = Of("c07.right", ("danforth", "[shouting] Right! The caves on the right!")) with { Loud = true },
        Early = Of("c07.early", ("danforth", "[shouting] Now! It's coming now!"), ("dyer", "It isn't. Listen to the rock.")) with { Loud = true },
        Plates = Of("c07.plates", ("danforth", "The camera's on its strap. Nobody will believe us without plates."), ("danforth", "Lower. Hold her level, and take them when they fill the glass.")),
        Land = Of("c07.land", ("danforth", "There. Above the last roofs. Flat as a table."), ("danforth", "[lightly] After you, Professor.")),
        Edge = Of("c07.edge", ("danforth", "The snow pours over it. Don't go in under that."), ("danforth", "And keep off the ribs. Where it's smooth.")),
        Down = Of("c07.down", ("dyer", "[breathing out] Switch her off.")),
        Nothing = Of("c07.nothing", ("danforth", "[very low] Listen."), ("dyer", "There's nothing."), ("danforth", "No.")),
        Ski = Of("c14.ski", ("dyer", "The left ski is bent. She will pull."));
}
