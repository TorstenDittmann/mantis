// dotnet run tests/shader-stalls.cs
// What builds shaders in the middle of play, and what must not (see docs/pipeline-cache.md):
// a menu without lighting between two lit frames, weather and lamps that Prepare has seen, a camera that turns to them,
// water that leaves the view, a live reflection, terrain grids that start to move,
// and temporal antialiasing on a window that would otherwise multisample.
// CI weather: Check that menus, prepared weather and antialiasing build no shaders in play
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Numerics;
using Mantis.Core;
using Mantis.Native;
using Mantis.Rendering;

// The sample count hardware gets, on a software renderer.
Environment.SetEnvironmentVariable("MANTIS_MSAA", "auto");
Environment.SetEnvironmentVariable("MANTIS_PIPELINE_CACHE", "0");

Vertex Corner(float x, float z) => new(new(x, 0, z), Vector3.UnitY, Vector4.One, default);
var quad = new Mesh([Corner(-1, -1), Corner(1, -1), Corner(1, 1), Corner(-1, 1)], [0, 2, 1, 0, 3, 2])
    { Material = new PbrMaterial(new(.55f, .5f, .45f, 1), 0, .8f) };
var glass = new Mesh([.. quad.Vertices], [.. quad.Indices]) { Material = new PbrMaterial(new(.6f, .8f, .9f, .4f), 0, .1f) };
Instance[] ground = [new(Matrix4x4.CreateScale(12, 1, 12), Vector4.One)];
var menu = new Scene { ClearColor = new(.1f, .1f, .2f, 1) };
menu.Batches.Add(new(new Mesh([.. quad.Vertices], [.. quad.Indices]), [new(Matrix4x4.CreateRotationX(MathF.PI / 2), Vector4.One)]));

// A mapped sign that only shows from closer than three units.
var sign = new Mesh([.. quad.Vertices], [.. quad.Indices]) { Material = quad.Material, Maps = new SurfaceMaps(), Uv1 = new Vector2[4] };
var near = new ResidentScene();
near.Add(new(sign, [new(Matrix4x4.CreateTranslation(1, 1.2f, 5), Vector4.One)]), until: 3);

// A street looking north. The lamp, the pane and the sign stand behind the camera until it turns and walks to them.
Scene Street(string sky, float x = 0, bool turned = false, bool temporal = true)
{
    var eye = new Vector3(0, 2, turned ? 3 : 0);
    var sun = Vector3.Normalize(new Vector3(-.5f, .8f, .3f));
    var scene = new Scene
    {
        ViewProjection = Matrix4x4.CreateLookAt(eye, new(0, 1, turned ? 6 : -6), Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(.9f, 1.5f, .1f, 60),
        Lighting = new Lighting(Matrix4x4.Identity, new(eye, x), new(sun, 1.5f), default, new(.5f, .55f, .6f, .02f)),
        SunShadows = new() { Cascades = 2, Distance = 20, Resolution = 512, ReuseTiles = true },
        Temporal = temporal ? new TemporalAntialiasing(.85f) : null,
        HdrExposure = 0,
        Bloom = new Bloom(1, .8f, .7f, .5f),
        AmbientOcclusion = new AmbientOcclusion(.5f, 1),
        Reflections = new ScreenReflections(1, 20),
        LocalLights = [LocalLight.Point(new(0, 1.5f, 5), new(6, 4, 2), 3, true)],
        ClearColor = new(.4f, .5f, .6f, 1)
    };
    scene.Batches.Add(new(quad, ground));
    scene.Batches.Add(new(quad, [new(Matrix4x4.CreateTranslation(x, 1, -5), Vector4.One)]));
    scene.Batches.Add(new(glass, [new(Matrix4x4.CreateTranslation(0, 1, 5), Vector4.One)]) { Passes = RenderPass.Transparent });
    near.AppendTo(scene);
    if (sky == "rain") scene.Weather = new Weather { Rain = .7f, Wetness = .8f, Puddles = .4f };
    if (sky == "fog") scene.Atmosphere = new Atmosphere { Density = .03f, Albedo = new(.9f), SunIntensity = 1, Ambient = new(.05f), Distance = 40 };
    return scene;
}

NativeHost Open() => new(240, 160, true, "Shader stalls", "auto");
void Expect(bool ok, string message) { if (!ok) throw new Exception(message); }
void Quiet(NativeHost host, string what, Action play)
{
    int before = host.Pipelines.Compiled, from = host.BuiltPipelines.Count;
    play();
    int built = host.Pipelines.Compiled - before;
    Expect(built == 0, $"{what} built {built} pipelines: {string.Join("; ", host.BuiltPipelines.Skip(from).Select(b => b.Name))}");
}

// Draw the menu until nothing is left. Returns the length of each frame with its call, and the longest call.
(List<double> Frames, double LongestCall) LoadingFrames(NativeHost host, Func<int> build)
{
    var frames = new List<double>();
    double longest = 0;
    for (int left = 1; left > 0;)
    {
        long begin = Stopwatch.GetTimestamp();
        left = build();
        longest = Math.Max(longest, Stopwatch.GetElapsedTime(begin).TotalMilliseconds);
        host.Draw(menu);
        frames.Add(Stopwatch.GetElapsedTime(begin).TotalMilliseconds);
    }
    return (frames, longest);
}

// Without Prepare: lit frames, a menu, and the same lit frames again.
string[] skies = ["clear", "rain", "fog"];
var reference = new Dictionary<string, byte[]>();
double cold;
using (var host = Open())
{
    long start = Stopwatch.GetTimestamp();
    host.Draw(Street("clear"));
    cold = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    // Both occlusion passes read the same depth format. An eager all-filterable layout
    // would compile a second pipeline that neither draw can use.
    int occlusion = host.BuiltPipelines.Count(b => b.Name.StartsWith("ssao (", StringComparison.Ordinal));
    Expect(occlusion == 1, $"Expected one occlusion pipeline, built {occlusion}.");
    host.Draw(Street("clear", .1f));
    Expect(host.LitSamples == 1, $"A scene with temporal antialiasing got {host.LitSamples} samples.");
    host.Draw(menu);
    Expect(host.WorldFormat == "rgba8", host.WorldFormat);
    int targets = host.TargetCount;
    Quiet(host, "A menu between lit frames", () =>
    {
        for (int i = 0; i < 3; i++)
        {
            host.Draw(Street("clear"));
            host.Draw(Street("clear", .1f));
            host.Draw(menu);
        }
    });
    Expect(host.TargetCount == targets, $"Targets grew from {targets} to {host.TargetCount}.");
    // Turning temporal antialiasing off brings multisampling back, once.
    for (int i = 0; i < 3; i++) host.Draw(Street("clear", temporal: false));
    Expect(host.LitSamples == 4, $"A scene without it got {host.LitSamples} samples.");
    Quiet(host, "Switching antialiasing back and forth", () =>
    {
        for (int i = 0; i < 3; i++) host.Draw(Street("clear"));
        for (int i = 0; i < 3; i++) host.Draw(Street("clear", temporal: false));
        Expect(host.LitSamples == 4, "The choice follows the scene.");
    });
}
foreach (string sky in skies)
{
    using var host = Open();
    foreach (float x in new[] { 0, .1f, .2f }) host.Draw(Street(sky, x));
    reference[sky] = host.Read(Street(sky, .3f));
}

// The planned frames draw no shadows, so the first frame after them must not take the lamp's or the sun's as kept.
using (var host = Open())
{
    byte[] Lamp(bool prepare)
    {
        host.Draw(menu);
        if (prepare) host.Prepare(Street("clear", turned: true));
        return (byte[])host.Read(Street("clear", turned: true)).Clone();
    }
    byte[] plain = Lamp(false), prepared = Lamp(true);
    int worst = plain.Zip(prepared, (a, b) => Math.Abs(a - b)).Max();
    Expect(worst <= 1, $"The first frame after Prepare differs by {worst}.");
}

// Water or glass that bends the world behind it, leaving the view and coming back.
using (var host = Open())
{
    var pane = new Mesh([.. quad.Vertices], [.. quad.Indices])
        { Material = quad.Material, Maps = new SurfaceMaps { Transmission = 1, Ior = 1.33f, Thickness = .1f }, Uv1 = new Vector2[4] };
    Scene Pool(bool water, float x)
    {
        var scene = Street("clear", x);
        if (water) scene.Batches.Add(new(pane, [new(Matrix4x4.CreateTranslation(0, .5f, -4), Vector4.One)]) { Passes = RenderPass.Transparent });
        return scene;
    }
    host.Prepare(Pool(true, 0));
    host.BuildPrepared(wait: true);
    host.Draw(menu);
    Quiet(host, "Water that leaves the view and returns", () =>
    {
        foreach (bool water in new[] { true, false, true })
            for (int i = 0; i < 3; i++) host.Draw(Pool(water, i * .1f));
    });

    // Neither look covers the other. The lamp and the refracting pane arrive together in dry weather,
    // then the camera cuts to them in rain. The two sun layouts must remain separate.
    var sheet = new Mesh([.. quad.Vertices], [.. quad.Indices])
        { Material = quad.Material, Maps = new SurfaceMaps(Alpha: AlphaMode.Blend), Uv1 = new Vector2[4] };
    Scene Change(int mask)
    {
        var scene = Street((mask & 1) != 0 ? "rain" : "clear", turned: true);
        scene.CameraShot = mask;
        bool lamp = (mask & 2) != 0;
        if (!lamp) scene.LocalLights = [];
        scene.Batches.Add(new(lamp ? pane : sheet, [new(Matrix4x4.CreateTranslation(0, .5f, 6), Vector4.One)]) { Passes = RenderPass.Transparent });
        return scene;
    }
    var pictures = new byte[4][];
    for (int mask = 0; mask < 4; mask++)
    {
        using var coldHost = Open();
        pictures[mask] = coldHost.Read(Change(mask)).ToArray();
    }
    foreach (int first in new[] { 1, 2 })
    {
        using var prepared = Open();
        prepared.Prepare(Change(first));
        prepared.Prepare(Change(3 - first));
        prepared.BuildPrepared(wait: true);
        var lit = prepared.BuiltPipelines.Where(b => b.Name.StartsWith("lit (", StringComparison.Ordinal)).ToArray();
        Expect(lit.Length > 0 && lit.All(b => b.Prepared && !b.Drawn && b.Name.Contains("Weather") && b.Name.Contains("LocalLights")),
            $"Expected only joint lighting programs, got {string.Join(", ", lit.Select(b => b.Name))}.");
        prepared.Draw(menu);
        Quiet(prepared, "Combining separately prepared rain and lights", () =>
        {
            foreach (int mask in new[] { first, 0, 3, 3 - first })
            {
                prepared.ResetHistory();
                var pixels = prepared.Read(Change(mask));
                int worst = pixels.Zip(pictures[mask], (a, b) => Math.Abs(a - b)).Max();
                Expect(worst <= 1, $"Combined look {mask} differs by {worst}.");
                prepared.Draw(menu);
            }
        });
        Expect(prepared.BuiltPipelines.Any(b => b.Drawn && b.Prepared && b.Name.StartsWith("lit (", StringComparison.Ordinal)),
            "The prepared lighting program was never used.");
    }
}

// A live reflection or the mirror of a floor that comes into view, something that moves in it, a seek and its end.
foreach (var puddle in new[] { new LiveReflection(new(0, 1.5f, -2), new(4, 4, 4), size: 32), LiveReflection.Floor(new(0, 0, -2), new(4, .05f, 4), size: 256) })
{
    using var host = Open();
    var sky = EnvironmentMap.Bake(2, 1, [new(.4f, .5f, .6f), new(.2f, .2f, .2f)], 8, 4);
    Scene Wet(bool live, float x)
    {
        var scene = Street("clear", x);
        scene.Environment = new EnvironmentLighting(sky);
        if (live) scene.LiveReflections.Add(puddle);
        return scene;
    }
    host.Prepare(Wet(true, 0));
    host.BuildPrepared(wait: true);
    host.Draw(menu);
    Quiet(host, $"A {(puddle.IsFloor ? "mirror" : "live reflection")} that starts and ends", () =>
    {
        foreach (bool live in new[] { false, true, false, true })
        {
            for (int i = 0; i < 4; i++) host.Draw(Wet(live, i * .1f));
            Expect(host.LiveReflections == (live ? 1 : 0) && host.LiveReflectionFaces.Drawn > 0 == live, "The probe follows the scene.");
        }
        host.ResetHistory();
        host.Draw(Wet(true, 0));
        Expect(host.LiveReflectionFaces == (puddle.IsFloor ? (1, 1) : (6, 6)), $"A seek drew {host.LiveReflectionFaces}.");
    });
}

// Terrain grids that stand still are stored in another layout than those that move between two levels. Prepare sees one kind.
foreach (bool startsMoving in new[] { false, true })
{
    using var host = Open();
    host.CompactGeometry = true;
    var hills = new TerrainNoise(280, 0, new(90, 14, 4), new(40, 6, 3, Ridged: true));
    var land = new Terrain((x, z) => hills.Height(x, z));
    land.Stream(default, 120);
    using var geometry = new TerrainGeometry(land, (p, n) => new(.3f, .5f, .2f, 1)) { Material = new PbrMaterial(new(1, 1, 1, 1), 0, .9f) };
    Scene Walk(bool moving, float x)
    {
        var scene = Street("clear", x);
        scene.Batches.Clear();
        var eye = new Vector3(x, 22, 0);
        scene.ViewProjection = Matrix4x4.CreateLookAt(eye, eye + new Vector3(1, -.25f, .4f), Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(1, 1.5f, .2f, 300);
        scene.Lighting = scene.Lighting!.Value with { EyeTime = new(eye, 0) };
        // Without an allowed error every grid stays at its finest and still.
        scene.LodPixelError = moving ? 3 : 0;
        geometry.AppendVisible(scene, 240, 160);
        int moved = scene.Batches.Count(b => b.Mesh.VertexRevision != 0);
        Expect(moving ? moved > 0 && moved < scene.Batches.Count : moved == 0, $"{moved} of {scene.Batches.Count} grids move.");
        return scene;
    }
    host.Prepare(Walk(startsMoving, 0));
    // Change the number of threads while they build. Every pipeline still comes out once.
    int usual = host.PipelineThreads, planned = host.PendingPipelines, turn = 0;
    Expect(usual == Math.Clamp(Environment.ProcessorCount / 2, 1, 4), $"{usual} threads build by default.");
    while (host.BuildPrepared() > 0)
    {
        host.PipelineThreads = turn++ % 3 == 0 ? 8 : 1;
        Thread.Sleep(20);
    }
    host.PipelineThreads = 0;
    Expect(host.PipelineThreads == usual && host.BuiltPipelines.Count(b => b.Prepared) == planned,
        $"{host.BuiltPipelines.Count(b => b.Prepared)} of {planned} pipelines built, {host.PipelineThreads} threads.");
    host.Draw(menu);
    Quiet(host, $"Terrain that {(startsMoving ? "stops" : "starts")} changing its grids", () =>
    {
        foreach (bool moving in new[] { startsMoving, !startsMoving })
            for (int i = 0; i < 3; i++) host.Draw(Walk(moving, i));
    });
}

// An explicit choice holds for every scene.
using (var fixedHost = new LoopHost(new() { Width = 64, Height = 64, Offscreen = true, Mute = true, AntialiasLitScenes = true }))
{
    fixedHost.Renderer.Draw(Street("clear"));
    Expect(fixedHost.Renderer.LitSamples == 4, "LoopOptions.AntialiasLitScenes = true keeps multisampling.");
}
using (var fixedHost = new LoopHost(new() { Width = 64, Height = 64, Offscreen = true, Mute = true, AntialiasLitScenes = false }))
{
    fixedHost.Renderer.Draw(Street("clear", temporal: false));
    Expect(fixedHost.Renderer.LitSamples == 1, "LoopOptions.AntialiasLitScenes = false turns it off.");
}

using (var host = Open())
{
    // The host opens with the program of unlit scenes.
    int opened = host.Pipelines.Compiled;
    long start = Stopwatch.GetTimestamp();
    int left = 0, total = 0;
    foreach (string sky in skies)
    {
        int more = host.Prepare(Street(sky));
        // Rain's programs also draw the clear sky, so they can take the place of the ones planned for it.
        Expect(more > 0 && more >= left, $"{sky} lost pipelines: {left}, then {more}.");
        total = left = more;
    }
    double found = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    Expect(host.Pipelines.Compiled == opened, $"Prepare compiled {host.Pipelines.Compiled - opened} pipelines itself.");
    Expect(host.Prepare(Street("clear")) == total, "Preparing a scene twice adds nothing.");
    host.Draw(menu);
    int menuPipelines = host.Pipelines.Compiled;
    // The loading screen draws on while other threads build.
    var (loading, longestCall) = LoadingFrames(host, () =>
    {
        int next = host.BuildPrepared();
        Expect(next <= left, $"The count left rose from {left} to {next}.");
        return left = next;
    });
    double worstBuild = host.BuiltPipelines.Max(b => b.Ms);
    Expect(loading.Count > 20 && loading.Max() < worstBuild,
        $"{loading.Count} loading frames, the longest {loading.Max():0} ms, while one pipeline took up to {worstBuild:0} ms.");
    Expect(longestCall < worstBuild / 2, $"BuildPrepared held the frame for {longestCall:0} ms.");
    var stats = host.Pipelines;
    Expect(stats.Prepared == total && stats.Compiled == menuPipelines, $"{stats.Prepared} of {total} prepared, {stats.Compiled} compiled in play.");
    Expect(host.BuiltPipelines.Count(b => b.Prepared) == total && host.BuiltPipelines.All(b => b.Name is not ("" or "unnamed")), "Every pipeline has a name.");
    double slowest = 0;
    foreach (string sky in skies)
    {
        Quiet(host, $"The first {sky} frames", () =>
        {
            host.ResetHistory();
            foreach (float x in new[] { 0, .1f, .2f })
            {
                long frame = Stopwatch.GetTimestamp();
                host.Draw(Street(sky, x));
                slowest = Math.Max(slowest, Stopwatch.GetElapsedTime(frame).TotalMilliseconds);
            }
            var pixels = host.Read(Street(sky, .3f));
            int worst = 0;
            for (int i = 0; i < pixels.Length; i++) worst = Math.Max(worst, Math.Abs(pixels[i] - reference[sky][i]));
            Expect(worst <= 1, $"{sky} differs from an unprepared run by {worst}.");
        });
        Quiet(host, $"Turning to the lamp, the pane and the sign in {sky}", () => { for (int i = 0; i < 3; i++) host.Draw(Street(sky, 0, turned: true)); });
    }
    Console.WriteLine($"Prepare found {total} pipelines for {skies.Length} skies in {found:0} ms and built them in {stats.PreparedMs:0} ms. " +
        $"The first frame without it took {cold:0} ms, the slowest one with it {slowest:0} ms.");
    Console.WriteLine($"Meanwhile the menu drew {loading.Count} frames, the median {loading.Order().ElementAt(loading.Count / 2):0.0} ms and the longest " +
        $"{loading.Max():0} ms. The longest BuildPrepared took {longestCall:0.0} ms, the longest pipeline {worstBuild:0} ms.");
    foreach (var build in host.BuiltPipelines.Take(12)) Console.WriteLine($"  {build.Ms,6:0.0} ms  {build.Name}");
}
// A deferred warm-up compiles what an earlier run recorded, also without holding a frame, and a scene that asks for some
// of it early gets the same pixels. Closing in the middle of it is fine.
string cache = Path.Combine(Path.GetTempPath(), $"mantis-stalls-{Environment.ProcessId}");
Environment.SetEnvironmentVariable("MANTIS_PIPELINE_CACHE", cache);
try
{
    using (var host = Open())
    {
        foreach (string sky in skies) host.Prepare(Street(sky));
        Expect(host.BuildPrepared(wait: true) == 0, "Waiting leaves nothing to build.");
    }
    Environment.SetEnvironmentVariable("MANTIS_PIPELINE_WARMUP", "deferred");
    using (var host = Open()) host.Draw(menu);
    using (var host = Open())
    {
        Expect(host.Pipelines is { Deferred: true, Pending: > 10 }, $"{host.Pipelines.Pending} pipelines are deferred.");
        int opened = host.Pipelines.Compiled;
        var (frames, _) = LoadingFrames(host, () => host.Pipelines.Pending);
        Expect(host.Pipelines.Compiled == opened && frames.Count > 20, $"{frames.Count} frames during the warm-up, {host.Pipelines.Compiled - opened} compiled.");
        Expect(host.Prepare(Street("rain")) == 0, $"Prepare finds {host.PendingPipelines} pipelines after a full warm-up.");
        Quiet(host, "Rain after the warm-up", () => { foreach (float x in new[] { 0, .1f, .2f }) host.Draw(Street("rain", x)); });
        Console.WriteLine($"A deferred warm-up of {host.Pipelines.Warmed} pipelines let {frames.Count} frames through, the longest {frames.Max():0} ms.");
    }
    using (var host = Open())
    {
        foreach (float x in new[] { 0, .1f, .2f }) host.Draw(Street("clear", x));
        var pixels = host.Read(Street("clear", .3f));
        Expect(pixels.Zip(reference["clear"], (a, b) => Math.Abs(a - b)).Max() <= 1, "Drawing during the warm-up changes no pixel.");
    }
    // A loading screen that prepares scenes while the warm-up still has most of its pipelines ahead builds each one once.
    using (var host = Open())
    {
        foreach (string sky in skies) host.Prepare(Street(sky));
        while (host.BuildPrepared() > 0 || host.Pipelines.Pending > 0) host.Draw(menu);
        var once = host.Pipelines;
        Expect(once.Prepared > 5 && once.Warmed + once.Prepared + once.Compiled == once.Loaded,
            $"{once.Warmed} warmed, {once.Prepared} prepared and {once.Compiled} compiled of {once.Loaded} recorded pipelines.");
    }
}
finally { if (Directory.Exists(cache)) Directory.Delete(cache, true); }
Console.WriteLine("Menus, prepared weather, camera turns and antialiasing changes built no shaders in play.");
