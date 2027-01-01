#!/usr/bin/env dotnet
// The evening in Momiji, minute by minute: who sits down to eat, who walks home, and whether everybody gets through their own door.
// dotnet run -c Release samples/NightParade/Art/dusk.cs -- [from] [to]
#:project ../Game.csproj
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using System.Numerics;
using MantisProject;
using Mantis.Game;
using MantisProject.Folk;
using static MantisProject.Exact;

float from = args.Length > 0 ? float.Parse(args[0], System.Globalization.CultureInfo.InvariantCulture) : 17.9f, to = args.Length > 1 ? float.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture) : 20.8f; int bad = 0;
foreach (var (place, facts, who) in new[] { ("momiji", "", new[] { "suma", "tadasuke", "kichi", "chiyo", "jinbei", "genzo", "shichi" }), ("momiji", "hunt.ape=settled ape.name=Hihi hunt.wake=none hunt.home=none oyuki.home=suma", new[] { "suma", "tadasuke", "kichi", "chiyo", "jinbei", "genzo", "shichi", "oyuki" }), ("momiji", "hunt.ape=killed hunt.wake=none hunt.home=none hunt.mill=killed mill.night=over hunt.lantern=killed", new[] { "suma", "tadasuke", "kichi", "chiyo", "jinbei", "genzo", "shichi" }), ("mill", "", new[] { "miller", "suzu" }) })
{
    var w = new ProjectGame { Staged = $"place:{place}@{from.ToString(System.Globalization.CultureInfo.InvariantCulture)}" }; w.Reset(); w.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump)); foreach (string fact in facts.Split(' ', StringSplitOptions.RemoveEmptyEntries)) w.Facts[fact.Split('=')[0]] = fact.Split('=')[1]; var here = new Dictionary<string, (Vector3 At, bool Ate, int Goes)>();
    if (place == "momiji") w.Hunter.Feet = w.Hunter.FeetBefore = MantisProject.Tale.Wake.On(6, 0); Console.WriteLine($"{place} {facts}: chapter {w.Chapter}, hour {w.Hour:F2}, running {w.Running?.GetType().Name ?? "nothing"}");
    while (w.Hour < to && w.Hour > 12)
    {
        w.StepCommand(default); foreach (var s in w.Souls) if (Array.IndexOf(who, s.Id) >= 0)
        {
            bool known = here.TryGetValue(s.Id, out var last), eats = s.Here && Dusk.Eats(w, s); if (s.Here && Far(s.Feet, s.Before) > .08f) { Console.WriteLine($"  {w.Hour:F2} {s.Id} jumps {Far(s.Feet, s.Before):F2} m"); if (known) bad++; }
            if (s.Here && !known) Console.WriteLine($"  {w.Hour:F2} {s.Id} is there"); if (eats && !last.Ate) Console.WriteLine($"  {w.Hour:F2} {s.Id} sits down and eats");
            if (s.Here) here[s.Id] = (s.Feet, eats, last.Goes + (Far(s.Feet, s.Before) > .001f ? 1 : 0));
            else if (known) { bool door = MantisProject.Homes.Momiji.Doors.Any(d => Far(d.At, last.At) < 2) || place == "mill"; if (!door) bad++; Console.WriteLine($"  {w.Hour:F2} {s.Id} is gone after {last.Goes / 60} s on foot, {(door ? "through a door" : $"in the middle of the street at {last.At}")}"); here.Remove(s.Id); }
        }
    }
    foreach (var (id, last) in here) { Console.WriteLine($"  {id} is still outside at {last.At}"); bad++; }
}
for (int i = 0; i < 2; i++) Console.WriteLine($"mat {i}: {Dusk.Mat(i)}"); Console.WriteLine($"{bad} mistakes"); return bad > 0 ? 1 : 0;
