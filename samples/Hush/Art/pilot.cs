#!/usr/bin/env dotnet
// Let the pilot play and tell what happens.
// Usage: dotnet run -c Release samples/Hush/Art/pilot.cs -- [first press] [ticks]   or   -- all [games]
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=pilot
using System.Diagnostics;
using System.Numerics;
using MantisProject;

if (args is ["all", ..])
{
    // Different games at once, one line for each.
    Parallel.For(0, args.Length > 1 ? int.Parse(args[1]) : 12, new() { MaxDegreeOfParallelism = 4 }, k =>
    {
        var clock = Stopwatch.StartNew();
        int above = 0, leapt = 0, repelled = 0, ceiling = 0, lit = 0, first = 0;
        var waves = new int[3];
        var before = Deed.None;
        ProjectGame game = null!;
        Pilot.Record(60 * 60 * 12, 200 + k * 17, (g, p) =>
        {
            game = g;
            if (g.Deed != before) { if (g.Deed == Deed.Haul) above++; if (g.Deed == Deed.Bite) leapt++; if (g.Deed == Deed.None && before is Deed.Pounce or Deed.Haul && g.Carried == null) repelled++; }
            before = g.Deed;
            if (g.You.Up.Y < .5f) ceiling++;
            if (g.Beam > .2f) lit++;
            if (first == 0 && g.Taken > 0) first = g.PlayTicks;
            if (g.Phase == Phase.Play) waves[g.Wave]++;
        });
        Console.WriteLine($"{k,3} {game.Phase,-5} visit {game.Wave + 1}, {game.PlayTicks / 3600.0:F1} min ({string.Join(" ", waves.Select(w => $"{w / 3600.0:F1}"))}), first taken {first / 60} s, taken {game.Taken}, escaped {game.Escaped}, deaths {game.Deaths}, hauled {above}, bitten {leapt}, repelled {repelled}, seen {game.Seen}, lamps {game.Snuffed}, climbing {ceiling * 100 / game.Tick}%, lit {lit * 100 / game.Tick}%, {clock.Elapsed.TotalSeconds:F1} s");
    });
    return;
}
bool full = args.Length > 2;
string last = "";
Pilot.Record(args.Length > 1 ? int.Parse(args[1]) : 43200, args.Length > 0 ? int.Parse(args[0]) : 262, (g, p) =>
{
    string now = $"{g.Phase} {g.Wave + 1} {p.Plan} {g.Deed} [{string.Join(" ", g.Men.Where(m => m.Mode is not (Mode.Away or Mode.Gone)).Select(m => $"{m.Who.Name}:{m.Mode}{(m.Lit ? "*" : "")}{(m.HasHeart ? "♥" : "")}{(full ? $"{m.Feet:F1}" : "")}"))}]";
    if (now != last || g.Tick % 600 == 0) Console.WriteLine($"{g.Tick,6} {now} at {g.You.At:F1} {g.Under}{(g.You.Flies ? " flies" : "")} health {g.Health:F2} beam {g.Beam:F2} aims {g.Aimed} prey {g.Prey?.Who.Name}");
    last = now;
});
