// Let the pilot play and tell what happens. Usage: dotnet run -c Release --file samples/Deepglow/Art/pilot.cs
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=look
using System.Diagnostics;
using MantisProject;

var clock = Stopwatch.StartNew();
double worst = 0, last = 0;
int seen = 0;
string before = "";
ProjectGame? end = null;
Pilot.Record(60 * 60 * 8, g =>
{
    end = g;
    double now = clock.Elapsed.TotalMilliseconds;
    if (!g.StillLoading) worst = Math.Max(worst, now - last);
    last = now;
    foreach (var m in g.Marks.Where(m => m.Id > seen && m.Kind is "shatter" or "blast" or "heart" or "placed").ToArray()) if (m.Id > seen) Console.WriteLine($"{g.Tick,6} {m.Kind} {m.Hue} at {m.At:F1}, player {g.Feet:F1}");
    if (g.Marks.Count > 0) seen = g.Marks[^1].Id;
    string state = $"{g.Now} hearts {g.Carried}+{g.Placed}";
    if (state != before || g.Tick % 600 == 0 && g.Tick < 20000) Console.WriteLine($"{g.Tick,6} {before = state} at {g.Feet:F1} aims {g.Aimed} light {g.Light} rock {g.RockHeld:F0} sticks {g.Dynamite} {clock.Elapsed.TotalSeconds:F1} s");
});
Console.WriteLine($"{end!.State.ToJsonString()} worst tick {worst:F1} ms");
