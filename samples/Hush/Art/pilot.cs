// Let the pilot play and tell what happens.  dotnet run -c Release samples/Hush/Art/pilot.cs -- [first press] [ticks] or -- all
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=pilot
using System.Diagnostics;
using MantisProject;

if (args is ["all", ..])
{
    // Sixteen different games at once, one line for each.
    Parallel.For(0, args.Length > 1 ? int.Parse(args[1]) : 16, new() { MaxDegreeOfParallelism = 4 }, k =>
    {
        var clock = Stopwatch.StartNew();
        int hits = 0, hid = 0, closet = -1, lit = 0, chased = 0, chases = 0, near = 0;
        var before = Mood.Rest;
        ProjectGame game = null!;
        Pilot.Record(28000, 90 + k * 17, (g, c) =>
        {
            game = g;
            if (g.Hunter.Mood == Mood.Reel && before != Mood.Reel) hits++;
            if (g.Closet >= 0 && closet < 0) hid++;
            closet = g.Closet;
            if (g.Exposure > .2f) lit++;
            if (g.Hunter.Mood == Mood.Chase) chased++;
            if (System.Numerics.Vector3.Distance(g.Hunter.Feet, g.Feet) < 6) near++;
            if (g.Hunter.Mood == Mood.Alert && before != Mood.Alert) chases++;
            before = g.Hunter.Mood;
        });
        Console.WriteLine($"{k,3} {game.Phase,-8} {game.PlayTicks / 60 / 60.0:F1} min, caught {game.CaughtTimes}, torn {game.Wounds}, lamps {game.Snuffed}, thrown {game.Throws}, hits {hits}, hid {hid}, keys {game.Found}, seen {chases}, chased {chased * 100 / game.Tick}%, near {near * 100 / game.Tick}%, lit {lit * 100 / game.Tick}%, at {game.Feet:F1}, {clock.Elapsed.TotalSeconds:F1} s");
    });
    return;
}
string last = "";
Pilot.Record(args.Length > 1 ? int.Parse(args[1]) : 43200, args.Length > 0 ? int.Parse(args[0]) : 90, (g, c) =>
{
    string now = $"{g.Phase} {g.Hunter.Mood} keys {g.Found} {g.Aimed} held {g.Held?.Name}";
    if (now != last) Console.WriteLine($"{g.Tick,6} {now} at {g.Feet:F1} in {House.At(g.Feet + new System.Numerics.Vector3(0, .3f, 0))} hunter {g.Hunter.Feet:F1} exposure {g.Exposure:F2} doubt {g.Hunter.Doubt:F2}");
    last = now;
});
