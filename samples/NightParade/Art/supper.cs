#!/usr/bin/env dotnet
// The evening in Amagaura, minute by minute: whether the nets come in, whether everybody gets to the fire and home again, and whether anybody jumps or is stuck.
// dotnet run -c Release samples/NightParade/Art/supper.cs
#:project ../Game.csproj
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using System.Numerics;
using Mantis.Game;
using MantisProject;
using MantisProject.Coast;
using static MantisProject.Exact;

int bad = 0;
foreach (var (from, to, facts) in new[] { (8.0f, 21.5f, "moon.night=1 hunt.ladle=settled coast.seat=sat hunt.seat=settled"), (16.2f, 19.4f, "moon.night=1"), (16.2f, 19.4f, "moon.night=0") })
{
    var w = new ProjectGame { Staged = $"place:amagaura@{from.ToString(System.Globalization.CultureInfo.InvariantCulture)}" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); foreach (string fact in facts.Split(' ')) w.Facts[fact.Split('=')[0]] = fact.Split('=')[1];
    w.Hunter.Feet = w.Hunter.FeetBefore = Ground.On(Amagaura.On(-10, 0, -27)); var all = Neighbours.Of(w); var last = Neighbours.Hours.Day; var still = new Dictionary<string, (Vector3 At, int Since)>(); var known = new HashSet<string>(); Console.WriteLine($"{facts}: chapter {w.Chapter}, running {w.Running?.GetType().Name ?? "nothing"}");
    while (w.Hour < to)
    {
        w.StepCommand(default); if (all.Now != last) { Console.WriteLine($"  {w.Hour:F2} {last} becomes {all.Now}: {string.Join(", ", all.All.Where(a => a.Here).Select(a => a.Id + (a.Settled ? "" : " on the way")))}"); last = all.Now; }
        foreach (var a in all.All)
        {
            if (!a.Here) { still.Remove(a.Id); known.Remove(a.Id); continue; } if (known.Add(a.Id)) continue; if (Far(a.Feet, a.Before) > .08f) { Console.WriteLine($"  {w.Hour:F2} {a.Id} jumps {Far(a.Feet, a.Before):F2} m to {a.Feet}"); bad++; }
            if (a.Settled || a.Waits > 0) { still.Remove(a.Id); continue; } var (at, since) = still.GetValueOrDefault(a.Id, (a.Feet, 0)); if (Far(at, a.Feet) > .5f) (at, since) = (a.Feet, 0); if (since == 400) { Console.WriteLine($"  {w.Hour:F2} {a.Id} is stuck at {a.Feet - Amagaura.On(0, 0, 0)}, goes to {a.Road.FirstOrDefault()}"); bad++; } still[a.Id] = (at, since + 1);
        }
    }
    Console.WriteLine($"  {w.Hour:F2} at the end {all.Now}: {string.Join(", ", all.All.Where(a => a.Here).Select(a => a.Id + (a.Settled ? "" : " on the way")))}");
}
Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
