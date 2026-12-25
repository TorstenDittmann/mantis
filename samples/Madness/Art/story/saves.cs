#!/usr/bin/env dotnet
// Save at every beat of the game, open the save in a new game, go on from it, and compare. Also: settings, chapters that were reached, and damaged saves.
// Usage: dotnet run samples/Madness/Art/story/saves.cs
#:property PublishAot=false
#:property AssemblyName=saves
#:project ../../Game.csproj
using System.Text.Json.Nodes;
using Mantis.Game;
using Path = System.IO.Path;
using MantisProject;

string root = Path.Combine(Path.GetTempPath(), $"madness-saves-{Environment.ProcessId}"); int count = 0; var wrong = new List<string>();
(Journey Journey, World World) Open(string folder) { var world = new World(); var journey = new Journey(world); journey.Profile.OpenFiles(folder); journey.Reset(); return (journey, world); }
void Bad(string what) { lock (wrong) wrong.Add(what); }
void Play(Journey journey, World world, int ticks) { for (int i = 0; i < ticks; i++) { world.Cues.Clear(); journey.Tick(journey.Guide()); } }
try
{
    Parallel.ForEach(Book.All.SelectMany(c => c.Beats.Select(b => (c.Number, b.Name))).ToArray(), new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1) }, at =>
    {
        string name = $"{at.Number}:{at.Name}", folder = Path.Combine(root, name.Replace(':', '-')); Directory.CreateDirectory(folder);
        try
        {
            var chapter = Book.Open(at.Number); string[] facts = [.. Journey.Known(chapter, at.Name).Append("graves.lied").Distinct()];
            var first = new GameProfile("madness", 1); first.OpenFiles(folder); first.Save(new() { ["chapter"] = at.Number, ["beat"] = at.Name, ["facts"] = new JsonArray([.. facts.Select(f => JsonValue.Create(f))]), ["settings"] = new JsonObject { ["music"] = .3f, ["hard"] = 2 } }); first.Close();
            var (journey, world) = Open(folder); if (!journey.Saved) { Bad($"{name}: the save is not found"); return; } if (world.Settings.Music != .3f || world.Settings.Hard != 2) Bad($"{name}: the settings are not kept");
            journey.Start(true); int wait = 0; while (journey.Phase != Phase.Play && wait++ < 4000) Play(journey, world, 1); if (journey.Phase != Phase.Play) { Bad($"{name}: play never begins"); return; }
            if (world.Chapter.Number != at.Number || world.Beat.Name != at.Name || !facts.All(world.Facts.Contains)) Bad($"{name}: begins at {world.Chapter.Number}:{world.Beat.Name}"); Play(journey, world, 900); if (journey.Falls > 2) Bad($"{name}: falls {journey.Falls} times in 15 seconds, {world.Lost}");
            var now = (world.Chapter.Number, world.Beat.Name); journey.Keep(); journey.Profile.Close(); var (again, later) = Open(folder); again.Start(true); if ((later.Chapter.Number, later.Beat.Name) != now) Bad($"{name}: was at {now}, and comes back at {later.Chapter.Number}:{later.Beat.Name}");
            if (again.Reached < at.Number) Bad($"{name}: reached chapter {again.Reached}"); again.Profile.Close(); Interlocked.Increment(ref count);
        }
        catch (Exception e) { Bad($"{name}: {e.GetType().Name} {e.Message} {string.Join(" ", (e.StackTrace ?? "").Split('\n').Take(5))}"); }
    });
    foreach (string broken in (string[])["{\"chapter\":99,\"beat\":\"x\",\"facts\":[]}", "{\"chapter\":6,\"beat\":\"gone\",\"facts\":[\"a\"]}", "{\"settings\":{\"music\":\"loud\",\"detail\":9}}", "{}"])
    {
        string folder = Path.Combine(root, "broken" + count++); Directory.CreateDirectory(folder); var first = new GameProfile("madness", 1); first.OpenFiles(folder); first.Save(JsonNode.Parse(broken)!.AsObject()); first.Close();
        try { var (journey, world) = Open(folder); journey.Start(journey.Saved); Play(journey, world, 300); journey.Profile.Close(); } catch (Exception e) { Bad($"{broken}: {e.GetType().Name} {e.Message}"); }
    }
}
finally { Directory.Delete(root, true); }
foreach (string line in wrong.Order()) Console.Error.WriteLine(line); Console.WriteLine($"{count} saves opened, {wrong.Count} wrong"); return wrong.Count == 0 ? 0 : 1;
