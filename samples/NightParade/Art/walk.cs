#!/usr/bin/env dotnet
// Walks along the roads of one region and tells where one goes for long without seeing, hearing or deciding anything.
// Usage: dotnet run -c Release --file samples/NightParade/Art/walk.cs -- REGION [hour] [seconds]     REGION is Red, Rain, White, Shut, Dark, or All for whole roads across the borders.
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using System.Globalization;
using System.Numerics;
using MantisProject;
using MantisProject.Island;

// One walks here faster than the machine makes houses, so every picture waits for all that belongs into it.
Environment.SetEnvironmentVariable("NIGHT_STAGE", "at:0,0,0");

// What one hears everywhere is nothing: the wood, the wind and the own dog.
string[] Common = ["foot", "paw", "twig", "trunk", "pant", "sniff", "whine", "cloth", "leaves", "howl-dog", "splash", "snow-gives", "shake", "bark", "snow-step", "dog-step"];
bool whole = args.Length > 0 && args[0].Equals("All", StringComparison.OrdinalIgnoreCase); var region = Enum.Parse<Region>(args.Length > 0 && !whole ? args[0] : "Shut", true); string hour = args.Length > 1 ? args[1] : "10"; float most = args.Length > 2 ? float.Parse(args[2], CultureInfo.InvariantCulture) : 40;
{ var first = new ProjectGame(); first.Reset(); foreach (float _ in first.Loading()) { } } const float speed = 4.4f; // Between a walk and a run, as people go who look around.
int road = -1; var gaps = new List<(float Long, string Text)>(); float total = 0;
foreach (var line in Isle.Beds.Select(b => b.ToArray()))
{
    road++; var bed = line.Where(p => whole || Isle.At(p) == region).ToArray(); if (bed.Length < 3) continue; var c = CultureInfo.InvariantCulture;
    var game = new ProjectGame { Staged = string.Create(c, $"at:{bed[0].X:F1},{bed[0].Z:F1},0@{hour}") }; game.Reset(); var p = Ground.On(bed[0]); float ran = 0, last = 0; Vector3 from = p; string before = "the beginning"; var way = Exact.Unit(Exact.Flat(bed[1] - bed[0])); var told = new List<string>(); string said = "";
    for (int i = 0; i < 200; i++) game.StepCommand(i % 60 == 30 ? new(Held: Mantis.Game.PlayerButtons.Jump, Pressed: Mantis.Game.PlayerButtons.Jump) : default); for (int i = 0; i < 40; i++) game.DrawFrame(true, 16 / 9f, 0, .5f); game.Told.Clear();
    void Event(string what) { if (told.Count == 0 || told[^1] != what) told.Add(what); float s = (ran - last) / speed; if (s > most) gaps.Add((s, $"road {road,2} {Isle.At(Exact.Scale(from + p, .5f)),-5}: {s,4:F0} s from {from.X:F0},{from.Z:F0} ({before}) to {p.X:F0},{p.Z:F0} ({what})")); (last, from, before) = (ran, p, what); }
    for (int k = 1; k < bed.Length; k++)
        while (Exact.Far(Exact.Flat(p), Exact.Flat(bed[k])) > .15f)
        {
            var ahead = Exact.Unit(Exact.Flat(bed[k] - p)); way = Exact.Unit(way + Exact.Scale(ahead, .06f)); p = Ground.On(p + Exact.Scale(ahead, MathF.Min(speed / 60, Exact.Far(Exact.Flat(p), Exact.Flat(bed[k]))))); ran += speed / 60;
            game.Hunter.FeetBefore = game.Hunter.Feet; game.Hunter.Feet = p; game.Hunter.Yaw = MathF.Atan2(-way.X, -way.Z); game.Hunter.Health = 100; game.StepCommand(default);
            if (game.Offer is { } offer) Event("one can: " + offer.Text); if (game.LineTicks > 0 && game.Line != said) Event("text: " + (said = game.Line)); if (game.VoiceTicks > 0 && game.Voice != said) Event("voice: " + (said = game.Voice)); if (game.Foes.Any(f => Exact.Far(f.Feet, p) < 45)) Event("a beast");
            foreach (var cue in game.Told) { var words = cue.Split(' '); int at = Array.IndexOf(words, "at"); if (at < 1 || !float.TryParse(words[at + 1], c, out float far) || far < 2.2f || far > 70 || Common.Contains(words[0]) || words[0].StartsWith("foot") || words[0].StartsWith("paw")) continue; Event("sound: " + words[0]); } game.Told.Clear();
            if (game.Tick % 20 != 0) continue;
            // A great place is seen from further away than what lies beside the road.
            foreach (var place in Isle.Places) if (Exact.Far(place.At, p) < 50 && Exact.Dot(Exact.Unit(Exact.Flat(place.At - p)), way) > .3f) Event("the place: " + place.Id);
             var scene = game.DrawFrame(true, 16 / 9f, 0, .5f);
            foreach (var batch in scene.Batches)
            {
                if (batch.Id is not { } id || !id.StartsWith("home-", StringComparison.Ordinal) || id.Contains("steps", StringComparison.Ordinal)) continue;
                foreach (var one in batch.Instances) { var at = one.Model.Translation; if (Exact.Far(at, p) > 38) continue; var to = Exact.Flat(at - p); if (Exact.Dot(Exact.Unit(to), way) < .1f && Exact.Length(to) > 8) continue; Event("sees: " + id[5..].Split("-0")[0]); break; }
            }
        }
    Event("the end"); total += ran; Console.WriteLine($"road {road}: {ran:F0} m, {ran / speed:F0} s. {string.Join(" | ", told.Distinct().Take(60))}");
}
Console.WriteLine($"{total:F0} m of road, {gaps.Count} stretches of more than {most:F0} s in which nothing happens"); foreach (var (_, text) in gaps.OrderByDescending(g => g.Long)) Console.WriteLine(text);
