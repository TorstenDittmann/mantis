using System.Diagnostics;
using System.Text.Json;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject;

// Measure the same public game and draw list as the visual hosts without a window.
// Keep serialization, snapshots, startup, warmup and any renderer work outside the interval.
if (args is not ([] or ["--check"]))
    throw new ArgumentException("Expected no arguments or --check.");

var game = new ProjectGame();
var session = new GameSession(game);
var samples = new long[session.LastTick];
int count = 0, draws = 0;
long triangles = 0;
void Play()
{
    count = draws = 0;
    triangles = 0;
    session.Seek(0);
    while (count < samples.Length)
    {
        long start = Stopwatch.GetTimestamp();
        if (!session.Step()) throw new InvalidOperationException("Early completion.");
        var scene = game.Draw(true, 16f / 9f, 0);
        RenderGraph.ForScene(scene);
        samples[count++] = Stopwatch.GetTimestamp() - start;
        foreach (var batch in scene.Batches)
        {
            if ((batch.Passes & (RenderPass.Color | RenderPass.Transparent)) == 0) continue;
            draws++;
            triangles += (long)batch.Mesh.Indices.Length / 3 * batch.Instances.Length;
        }
    }
}

Play();
Play();
long bytes = GC.GetAllocatedBytesForCurrentThread();
Play();
bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
Array.Sort(samples);
double Milliseconds(long value) => Math.Round(value * 1000.0 / Stopwatch.Frequency, 5);
Console.WriteLine(JsonSerializer.Serialize(new
{
    game = game.Title, frames = count, worldDraws = draws, worldTriangles = triangles,
    allocatedBytes = bytes, medianMs = Milliseconds(samples[count / 2]),
    p95Ms = Milliseconds(samples[(count * 95 + 99) / 100 - 1]), maxMs = Milliseconds(samples[^1])
}));
if (count != 960 || !game.IsComplete || draws < 17 * count || triangles < 19623L * count)
    throw new InvalidOperationException("Missing frames or garden geometry.");
if (args.Length > 0 && bytes != 0)
    throw new InvalidOperationException("Expected no managed allocation on the warmed game thread.");
