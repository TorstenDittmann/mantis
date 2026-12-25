// Play the Footlight story on the CPU. Check that the lips meet on every p, b and m of the spoken lines and part on the
// open vowels, that no shape jumps between ticks, and that seeks into words, blinks and changing expressions give the
// same face as an uninterrupted run.
// Usage: dotnet run tests/footlight-smoke.cs
// CI headless: Match a storyteller's lips to its words and seek into them
#:project Support/Mantis.TestSupport.csproj
#:project ../samples/Footlight/Game.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.Rendering;
using Mantis.TestSupport;
using MantisProject;

return await Check.Run(() =>
{
    var reference = new GameSession(new ProjectGame());
    reference.ConfigureCheckpoints(maxCount: 0);
    var frames = new List<JsonNode> { reference.Snapshot()["state"]!["storyteller"]! };
    while (reference.Step()) frames.Add(reference.Snapshot()["state"]!["storyteller"]!);
    Check.Equal(ProjectGame.Length + 1, frames.Count);
    double Weight(int tick, string shape) => (double?)frames[tick]["shapes"]![shape] ?? 0;

    int closed = 0, open = 0;
    foreach (var line in ProjectGame.Lines)
    {
        var cues = MouthCues.FromText(line.Text, line.Seconds);
        for (int i = 0; i + 1 < cues.Length; i++)
        {
            // The mouth holds a shape at the middle of its cue. The first tick of a line already moves it.
            int tick = line.Tick - 1 + (int)MathF.Round((cues[i].Seconds + cues[i + 1].Seconds) / 2 * 60);
            if (tick < line.Tick + 6) continue;
            if (cues[i].Shape == Viseme.PP)
            {
                Check.That(Weight(tick, "jawOpen") < .1 && Weight(tick, "mouthPressLeft") > .25, (line.Name, tick, "lips apart", frames[tick]["shapes"]!.ToJsonString()));
                closed++;
            }
            else if (cues[i].Shape == Viseme.AA)
            {
                Check.That(Weight(tick, "jawOpen") > .45, (line.Name, tick, "mouth shut", frames[tick]["shapes"]!.ToJsonString()));
                open++;
            }
        }
        Check.Equal(line.Name, (string?)frames[line.Tick]["line"]);
        int end = line.Tick + (int)MathF.Ceiling(line.Seconds * 60);
        Check.That(frames[end + 1]["line"] == null, (line.Name, end, "still speaking"));
    }
    Check.That(closed >= 6 && open >= 4, (closed, open));

    var names = frames.SelectMany(f => f["shapes"]!.AsObject().Select(s => s.Key)).Distinct().ToArray();
    var (largest, at, which) = (0.0, 0, "");
    foreach (var name in names)
        for (int t = 1; t < frames.Count; t++)
            if (!name.StartsWith("eyeBlink") && Math.Abs(Weight(t, name) - Weight(t - 1, name)) is var step && step > largest) (largest, at, which) = (step, t, name);
    // A full change takes a tenth of a second at the fastest.
    Check.That(largest < .3, (which, at, largest));

    var session = new GameSession(new ProjectGame());
    foreach (int tick in new[] { 700, 95, 330, 331, 268, 1000, 41, 560, 565, 893, 0, 1080 })
    {
        session.Seek(tick);
        for (int t = tick; t < Math.Min(tick + 45, frames.Count - 1); t++)
        {
            Check.That(JsonNode.DeepEquals(frames[t], session.Snapshot()["state"]!["storyteller"]), (tick, t, "a seek changed the face"));
            session.Step();
        }
    }
    int blinks = Enumerable.Range(1, frames.Count - 1).Count(t => Weight(t, "eyeBlinkLeft") >= .99 && Weight(t - 1, "eyeBlinkLeft") < .99);
    Check.That(blinks is >= 4 and <= 7, blinks);
    Console.WriteLine($"Footlight: lips meet on {closed} closures and part on {open} open vowels, {names.Length} shapes in use, largest step {largest:0.00} ({which}, tick {at}), {blinks} blinks, 12 seeks match.");
    return Task.CompletedTask;
});
