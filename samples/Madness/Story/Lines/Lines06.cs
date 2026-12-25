using static MantisProject.Line;

namespace MantisProject;

/// <summary>What is said in chapter 6. Grief and disgust. Dyer begins to lie here.</summary>
internal static class Lines06
{
    public static readonly Line Page = new("c06.page", "book", "What follows was never printed as it happened.\n\nI have the photographs. I take them out on the nights when I begin to doubt it, and then I put them back, and leave the lamp on.\n\nTwelve men had gone with Lake.");

    public static readonly Line
        Arrival = Of("c06.arrival", ("dyer", "[calling] Lake!"), ("dyer", "[calling, less loud] Gedney! Anybody!")),
        Dead = Of("c06.dead", ("ropes", "[flat] I've found them, sir. In the plane shelter."), ("dyer", "All of them?"), ("ropes", "[a long pause] It wasn't the wind."), ("dyer", "It was the wind, Ropes.")),
        Shelter = Of("c06.shelter", ("danforth", "[sick] There's salt."), ("dyer", "From the stores. It spilled."), ("danforth", "In a ring?")),
        Plane = Of("c06.plane", ("dyer", "Polished like a mirror. The wind did that."), ("danforth", "And wound the coil into a star?"), ("danforth", "[quietly] The screws are in heaps.")),
        Corral = Of("c06.corral", ("dyer", "The dogs broke out."), ("danforth", "On the side of the tents."), ("danforth", "They weren't running away from it.")),
        Tins = Of("c06.tins", ("dyer", "Opened from the side."), ("danforth", "By somebody who'd never seen a tin.")),
        Matches = Of("c06.matches", ("danforth", "Forty. Fifty. All burnt to the end."), ("danforth", "Like a child would.")),
        Furs = Of("c06.furs", ("dyer", "Somebody's cut it up."), ("danforth", "[holding it out] Five sleeves."), ("dyer", "[sharply] Put it down.")),
        Heaps = Of("c06.heaps", ("danforth", "One. Two. Three. Five. Eight."), ("dyer", "What?"), ("danforth", "The tins. The matches. The screws."), ("danforth", "[very quietly] Somebody was counting.")),
        Stone = Of("c06.stone", ("dyer", "[to himself] One. Two. Three. Five. Eight."), ("dyer", "Lake had this one's owner on the table.")),
        Tent = Of("c06.tent", ("dyer", "[after a long silence] Nobody else comes in here."), ("danforth", "[outside] Is it Lake?"), ("dyer", "I'm not going to say who it is."), ("dyer", "[to himself] They cleaned the knives.")),
        Book = Of("c06.book", ("dyer", "[reading] 'Eight of them perfect.'"), ("danforth", "Where are the eight?"), ("dyer", "Blown away."), ("danforth", "[gently] It took three men to lift one.")),
        Prints = Of("c06.prints", ("danforth", "There. In the lee of the wall."), ("danforth", "Three-cornered."), ("dyer", "[rubbing it out with his boot] I don't see anything.")),
        Mounds = Of("c06.mounds", ("danforth", "Professor. Behind the tents."), ("danforth", "Somebody's been burying.")),
        Dots = Of("c06.dots", ("danforth", "Six of them. Stars."), ("danforth", "There are dots under the snow. Have you still got that stone?")),
        Other = Of("c06.other", ("danforth", "[turning away] That's one of the broken ones."), ("danforth", "That's not the name, Professor. Look at the order.")),
        Named = Of("c06.named", ("dyer", "This is Lake's. The one he cut."), ("danforth", "They've put him back together."), ("danforth", "[after a silence] It isn't a pattern. It's his name.")),
        Buried = Of("c06.buried", ("dyer", "Nine feet down. Upright."), ("danforth", "Six. The six that were broken."), ("danforth", "[softly] Somebody gave them a funeral.")),
        Missing = Of("c06.missing", ("mctighe", "Eleven, sir. No Gedney."), ("mctighe", "One dog short. Three sledges gone."), ("danforth", "Which dog?"), ("mctighe", "The one he whistled for."), ("dyer", "[slowly] Then Gedney did this."), ("danforth", "You don't believe that.")),
        Noise = Of("c06.noise", ("danforth", "[low] Somebody's at the planes."), ("dyer", "That's Ropes."), ("danforth", "Ropes is behind you.")),
        Offers = Of("c06.offers", ("danforth", "[whispering] It's holding something out.")),
        Waited = Of("c06.waited", ("danforth", "It was holding a tin."), ("ropes", "[hoarse] I thought it had you, sir."), ("dyer", "So did I."), ("danforth", "[shaking] It was only holding a tin."), ("dyer", "Nobody hears of this. Nobody.")),
        Killed = Of("c06.killed", ("dyer", "[fighting for breath] Is it dead?"), ("danforth", "It was holding a tin."), ("danforth", "[shaking] It was only holding a tin."), ("dyer", "Nobody hears of this. Nobody.")),
        Row = Of("c06.row", ("danforth", "[quietly] That wasn't there this morning."), ("danforth", "One for each of them."), ("danforth", "And it had one left.")),
        World = Of("c06.world", ("mctighe", "Arkham's asking, sir. So is Boston."), ("mctighe", "What do I send?")),
        Told = Of("c06.told", ("dyer", "[dictating] Frightful wind. Eleven dead. Gedney missing."), ("mctighe", "And the rest of it?"), ("dyer", "Every word of that is true.")) with
        { Or = ("graves.honest", Of("c06.honest", ("dyer", "[dictating] They were not killed by the wind."), ("mctighe", "[after a silence] They'll say the cold got to you, sir."), ("dyer", "Send it."))) };

    /// <summary>What Dyer thinks when he has looked at something.</summary>
    public static Line At(string trace) => trace switch { "plane" => Plane, "corral" => Corral, "tins" => Tins, "matches" => Matches, "furs" => Furs, "tent" => Tent, "shelter" or "salt" => Shelter, "stone" => Stone, "prints" => Prints, _ => Book };
}
