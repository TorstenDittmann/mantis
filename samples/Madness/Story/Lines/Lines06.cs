namespace MantisProject;

/// <summary>What is said in chapter 6. First words, for Story to make better.</summary>
internal static class Lines06
{
    public static readonly Line
        Arrival = new("c06.arrival", "dyer", "Lake! Gedney! Is anybody here?"),
        Dead = new("c06.dead", "ropes", "They are all dead, sir. The dogs too."),
        Plane = new("c06.plane", "dyer", "The metal is polished on one side. The wind did that, with ice for sand."),
        Corral = new("c06.corral", "dyer", "This wall was broken from inside."),
        Tins = new("c06.tins", "dyer", "Opened in the oddest ways, and in places where nobody would sit down to eat."),
        Matches = new("c06.matches", "dyer", "Spent matches everywhere. As if somebody had wanted to see how they work."),
        Furs = new("c06.furs", "dyer", "Slashed. Not where a man would cut to get him out."),
        Book = new("c06.book", "dyer", "Lake's last page. Eight of them perfect. They are gone."),
        Mounds = new("c06.mounds", "danforth", "Professor. Behind the camp. Somebody has buried something."),
        Buried = new("c06.buried", "dyer", "Standing upright, under nine feet of snow, with five points on every mound. The six broken ones. Who buries them like this?"),
        Missing = new("c06.missing", "danforth", "Eleven dead. Gedney is not here. One dog is missing, and three sledges."),
        Noise = new("c06.noise", "danforth", "Did you hear that? At the planes. There is nobody at the planes."),
        Killed = new("c06.killed", "dyer", "Nobody will ever hear of this. Do you understand me? Nobody."),
        World = new("c06.world", "sherman", "Arkham wants a report, sir. Boston is waiting. What shall I send?"),
        Told = new("c06.told", "dyer", "Send that. And God forgive us.");

    /// <summary>What Dyer thinks when he has looked at something.</summary>
    public static Line Of(string trace) => trace switch { "plane" => Plane, "corral" => Corral, "tins" => Tins, "matches" => Matches, "furs" => Furs, _ => Book };
}
