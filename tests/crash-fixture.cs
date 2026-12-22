using System.Reflection;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

// A game that breaks the way CRASH_ON asks: in a tick (main), in a draw, on a worker thread or in an audio effect.
public sealed class ProjectGame : Game, ICrashReportGame
{
    private static readonly string? Kind = Environment.GetEnvironmentVariable("CRASH_ON");
    private static readonly SoundClip Hum = new([.. Enumerable.Range(0, 24_000).Select(i => .2f * MathF.Sin(i * .05f))], 24_000, 1);
    private Thread? _worker;

    public ProjectGame()
    {
        if (Kind != "audio") return;
        var delay = new Delay();
        // No setter allows this. It stands for a bug inside the effect.
        typeof(Delay).GetField("_time", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(delay, 1e9f);
        Audio.Buses[0].Effects.Add(delay);
    }

    public override string Title => "Crash Probe";
    public override bool IsComplete => false;
    public override Replay<GameInput> Replay { get; } = new([]);
    public override JsonObject State => new() { ["probe"] = new JsonObject { ["tick"] = Tick } };
    public void PreviousCrash(CrashReport report) =>
        Console.WriteLine($"previous crash: {report.Error} on {report.Thread} at tick {report.Tick}");
    public override void Loops(AudioLoops loops) => loops.Add("hum", new(Hum));

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        if (Kind == "draw" && Tick >= 20) throw new InvalidOperationException("Crash requested in Draw");
        return new();
    }

    protected override void OnReset() { }
    protected override void OnTick(GameInput input)
    {
        if (Tick == 10) Console.WriteLine($"Reached tick 10 in {Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)}/probe");
        if (Tick != 20) return;
        if (Kind == "main") throw new InvalidOperationException("Crash requested on main");
        if (Kind != "worker") return;
        _worker = new Thread(() => throw new InvalidOperationException("Crash requested on worker")) { Name = "Probe worker" };
        _worker.Start();
    }
}
