// Draw every sample between two ticks, on the CPU. A picture at blend 0 must continue the previous tick's
// picture, one at blend 1 must match a whole-tick capture, and one at .5 must differ from both while anything moves.
// Usage: dotnet run tests/smooth-motion-smoke.cs [-- Sample ...]
// CI headless -c Release -- Outpost: Check motion between ticks at 60, 120 and 144 Hz
#:project Support/Mantis.TestSupport.csproj
#:project ../src/Mantis.Transport/Mantis.Transport.csproj
#:property PublishAot=false
using System.Collections.Concurrent;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using Mantis.Game;
using Mantis.Rendering;
using Mantis.TestSupport;

return await Check.Run(() =>
{
    // A fresh checkout cannot draw a game whose assets `mantis prepare` still has to make. Such a sample keeps its Assets
    // out of Git, and the visual checks prepare it and name it here.
    static bool Prepared(string folder) => Path.Combine(folder, ".gitignore") is var ignore && File.Exists(ignore) &&
        File.ReadLines(ignore).Any(line => line.TrimStart('/') is "Assets/" or "Assets/manifest.json");
    string[] samples = args.Length > 0 ? args : [.. Directory.GetFiles(Path.Combine(Repo.Root, "samples"), "Game.csproj",
        new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 1 })
        .Select(p => Path.GetDirectoryName(p)!).Where(folder => !Prepared(folder)).Select(folder => Path.GetFileName(folder)!).Order()];
    Check.That(samples.Length > 0);
    var lines = new ConcurrentBag<string>();
    var failures = new ConcurrentBag<string>();
    Parallel.ForEach(samples, new ParallelOptions { MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount - 1, 1, 4) }, name =>
    {
        try
        {
            var folder = Path.Combine(Repo.Root, "samples", name);
            var build = Command.Run("dotnet", [Repo.Cli, "check", "--project", folder], Repo.Root, timeout: TimeSpan.FromSeconds(180));
            Check.That(build.Code == 0, (name, build.Output, build.Error));
            var dll = Path.Combine(folder, "obj/mantis/headless/bin/Release/net11.0/Game.dll");
            lines.Add(Watch(name, dll));
            if (name == "Outpost") foreach (int rate in new[] { 60, 120, 144 }) lines.Add(Refresh(name, dll, rate));
        }
        catch (CheckFailed e) { failures.Add(e.Message); }
    });
    foreach (var line in lines.Order()) Console.WriteLine(line);
    Check.That(failures.IsEmpty, string.Join("\n", failures));
    return Task.CompletedTask;
});

static string Watch(string name, string dll)
{
    // Every sample's assembly has the same name. The engine itself comes from this program.
    var assembly = new AssemblyLoadContext(name).LoadFromAssemblyPath(dll);
    var session = new GameSession((Game)Activator.CreateInstance(assembly.GetType("MantisProject.ProjectGame", true)!)!);
    var game = session.Game;
    session.ConfigureCheckpoints(maxCount: 0);
    Picture Take(float blend) => new(game.Draw(true, 16f / 9, 0, blend));

    // An odd stride keeps the ticks from lining up with a film's shots or a game's timers.
    int stride = Math.Max(7, session.LastTick / 9 | 1), moving = 0;
    while (game.Tick < session.LastTick)
    {
        bool sampled = (game.Tick + 1) % stride == 0;
        var before = sampled ? Take(1) : null;
        if (!session.Step()) break;
        if (!sampled) continue;
        Picture start = Take(0), half = Take(.5f), end = Take(1), capture = new(game.Draw(true, 16f / 9, 0));
        string at = $"{name} tick {game.Tick}";
        Check.That(end.Same(capture), at + ": a capture must draw the whole tick");
        Check.That(before!.CameraGap(start) < 1e-3, at + $": the camera jumps {before.CameraGap(start)} at blend 0");
        if (before.Same(end)) continue;
        moving++;
        Check.That(!half.Same(before) && !half.Same(end), at + ": the picture does not move between ticks");
    }
    // The Breach is a still picture of a wall that falls in one tick.
    Check.That(moving > 0 || name == "Breach", name + " never moved");
    return $"{name}: {moving} moving ticks drawn smoothly";
}

// Follow ticks 1 to 240 on a display of this rate, as the desktop and browser players do, and count what a viewer sees.
// The rate may change neither the steps nor the state, and every refresh must show a new picture while the player walks.
static string Refresh(string name, string dll, int rate)
{
    var assembly = new AssemblyLoadContext($"{name} at {rate} Hz").LoadFromAssemblyPath(dll);
    GameSession Open() => new((Game)Activator.CreateInstance(assembly.GetType("MantisProject.ProjectGame", true)!)!);
    var session = Open();
    var clock = new Mantis.Core.FixedClock(60);
    Picture? last = null;
    int presented = 0, unique = 0, steps = 0;
    for (long shown = 0; ; shown = TimeSpan.TicksPerSecond * ++presented / rate)
    {
        // Whole refresh times, so rounding does not add up over the run.
        int due = clock.Advance(TimeSpan.FromTicks(shown - (presented == 0 ? 0 : TimeSpan.TicksPerSecond * (presented - 1L) / rate)));
        if (steps + due > 240) break;
        for (; due > 0; due--, steps++) Check.That(session.Step(), $"{name} ended at tick {session.Game.Tick}");
        var picture = new Picture(session.Game.Draw(true, 16f / 9, 0, clock.Blend));
        if (last == null || !picture.Same(last)) unique++;
        last = picture;
    }
    var reference = Open();
    for (int i = 0; i < steps; i++) reference.Step();
    Check.Equal(reference.Game.State.ToJsonString(), session.Game.State.ToJsonString());
    Check.That(unique >= presented * .99, $"{name} at {rate} Hz: only {unique} of {presented} frames showed a new picture");
    return $"{name} at {rate} Hz: {steps} ticks, {presented} frames, {unique} unique poses";
}

// What a scene shows, copied because a game may reuse its scene for the next draw.
internal sealed class Picture
{
    private readonly Matrix4x4 _camera;
    private readonly Vector2 _corner;
    private ulong _hash = 14695981039346656037;

    public Picture(Scene scene)
    {
        _camera = scene.ViewProjection;
        Add(_camera);
        Add(scene.ClearColor);
        if (scene.Lighting is { } light) Add(light);
        if (scene.Environment is { } sky) Add(sky.Rotation);
        // The lights have unused bytes between their fields, and those can differ from one copy to the next.
        foreach (var lamp in scene.LocalLights) Add(lamp.GetHashCode());
        if (scene.Canvas is { } canvas)
        {
            Add(_corner = canvas.Corner);
            Add(canvas.Ambient);
            foreach (var sprite in canvas.Sprites) Add(sprite);
            foreach (var lamp in canvas.Lights) Add(lamp.GetHashCode());
        }
        foreach (var batch in scene.Batches)
        {
            foreach (var instance in batch.Instances) Add(instance);
            if (batch.Mesh.Skin is { } skin) foreach (var joint in skin.Palette) Add(joint);
            else if (batch.Mesh.VertexRevision != 0) foreach (var vertex in batch.Mesh.Vertices) Add(vertex.Position);
        }
    }

    public bool Same(Picture other) => _hash == other._hash;

    public float CameraGap(Picture other)
    {
        var gap = _camera - other._camera;
        float most = Vector2.Distance(_corner, other._corner);
        for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) most = MathF.Max(most, MathF.Abs(gap[i, j]));
        return most;
    }

    private void Add<T>(T value) where T : struct
    {
        foreach (byte b in MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref value, 1)))
            _hash = (_hash ^ b) * 1099511628211;
    }
}
