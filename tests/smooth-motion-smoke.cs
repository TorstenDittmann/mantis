// Draw every sample between two ticks, on the CPU. A picture at blend 0 must continue the previous tick's
// picture, one at blend 1 must match a whole-tick capture, and one at .5 must differ from both while anything moves.
// Usage: dotnet run tests/smooth-motion-smoke.cs [-- Sample ...]
#:project Support/Mantis.TestSupport.csproj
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
    // Astrolabe draws models that `mantis prepare` bakes with Sculta, so a fresh checkout cannot draw it.
    string[] samples = args.Length > 0 ? args : [.. Directory.GetFiles(Path.Combine(Repo.Root, "samples"), "Game.csproj",
        new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 1 })
        .Select(p => Path.GetFileName(Path.GetDirectoryName(p))!).Where(n => n != "Astrolabe").Order()];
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
            lines.Add(Watch(name, Path.Combine(folder, "obj/mantis/headless/bin/Release/net11.0/Game.dll")));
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
        // A game may spread new ground or plants over several draws. Compare once this tick's are all there.
        Picture last, settled = Take(1);
        int draws = 0;
        do (last, settled) = (settled, Take(1));
        while (!settled.Same(last) && ++draws < 60);
        Picture start = Take(0), half = Take(.5f), end = Take(1), capture = new(game.Draw(true, 16f / 9, 0));
        string at = $"{name} tick {game.Tick}";
        Check.That(end.Same(capture), at + ": a capture must draw the whole tick");
        Check.That(before!.CameraGap(start) < 1e-3, at + $": the camera jumps {before.CameraGap(start)} at blend 0");
        if (before.Same(end)) continue;
        moving++;
        Check.That(!half.Same(before) && !half.Same(end), at + ": the picture does not move between ticks");
    }
    Check.That(moving > 0, name + " never moved");
    return $"{name}: {moving} moving ticks drawn smoothly";
}

// What a scene shows, copied because a game may reuse its scene for the next draw.
internal sealed class Picture
{
    private readonly Matrix4x4 _camera;
    private ulong _hash = 14695981039346656037;

    public Picture(Scene scene)
    {
        _camera = scene.ViewProjection;
        Add(_camera);
        Add(scene.ClearColor);
        if (scene.Lighting is { } light) Add(light);
        if (scene.Environment is { } sky) Add(sky.Rotation);
        foreach (var lamp in scene.LocalLights) Add(lamp);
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
        float most = 0;
        for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) most = MathF.Max(most, MathF.Abs(gap[i, j]));
        return most;
    }

    private void Add<T>(T value) where T : struct
    {
        foreach (byte b in MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref value, 1)))
            _hash = (_hash ^ b) * 1099511628211;
    }
}
