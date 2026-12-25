#!/usr/bin/env dotnet
// Measure the steps in which the places of a chapter are laid and built, without a picture. A step that is too long stops the browser, which has one thread and is slower.
// Usage: MAD_ALONE=1 dotnet run -c Release samples/Madness/Art/steps.cs -- CHAPTER... [PLACE]     Lists the longest steps of each place. With MAD_ALONE=1 as in a browser.
#:property PublishAot=false
#:property AssemblyName=play
#:project ../Game.csproj
using System.Diagnostics;
using MantisProject;

foreach (string stage in args.Where(a => char.IsLower(a[0])))
{
    var world = new World(); new Journey(world).Reset(stage); string? only = args.FirstOrDefault(a => char.IsUpper(a[0]));
    Stock.Fetch([.. world.Chapter.Packs, .. Desk.Packs, .. Wardrobe.Packs(world.Chapter.Number)], true); foreach (var place in world.Level.Places)
    {
        string name = place.GetType().Name; if (only != null && name != only) continue; var steps = new List<double>(); var watch = new Stopwatch(); using var load = place.Load(world).GetEnumerator();
        while (true) { watch.Restart(); bool more = load.MoveNext(); steps.Add(watch.Elapsed.TotalMilliseconds); if (!more) break; }
        Console.WriteLine($"{stage} {name}: {steps.Count} steps, {steps.Sum():0} ms, longest {string.Join(", ", steps.Select((ms, i) => (ms, i)).OrderByDescending(s => s.ms).Take(10).Select(s => $"{s.ms:0} (#{s.i})"))}");
    }
}
