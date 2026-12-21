using System.Diagnostics;
using System.Text.Json.Nodes;
using Mantis.Native;
using Mantis.Rendering;
using Rookery;

// Rookery owns its loop like Picket, but it exists to be measured. It builds a dense town of instanced
// houses and props, walks a fixed camera route through it and reports, for each shot of the route, what
// the game submitted, what the renderer drew and where the frame's time went.
//
//   rookery [loop options] [--start FRAME] [--blocks N] [--lights N] [--occlusion on|off] [--lod on|off]
//           [--proxies on|off] [--effects on|off] [--cull on|off] [--casters culled|all] [--shadow-lod on|off] [--taa on|off]
//
// Offscreen, every presented frame is the next frame of the route and --frames defaults to the rest of the
// route from --start. In a window the route plays at 60 frames a second and repeats until the window closes.
// Profiling is always on. Temporal antialiasing is on in a window and off offscreen unless --taa says otherwise.
try
{
    var loop = LoopOptions.Parse(args, out var rest, new LoopOptions { Title = "Rookery", Profile = true });
    var options = new Dictionary<string, string>();
    for (int i = 0; i < rest.Length; i += 2)
        if (i + 1 == rest.Length || !rest[i].StartsWith("--", StringComparison.Ordinal) || !options.TryAdd(rest[i], rest[i + 1]))
            throw new ArgumentException($"Unexpected argument '{rest[i]}'.");
    string? Take(string key) => options.Remove(key, out var value) ? value : null;
    bool Switch(string key, bool fallback) => Take(key) switch
    {
        null => fallback, "on" => true, "off" => false, var v => throw new ArgumentException($"Expected on or off for {key}, not '{v}'.")
    };
    int start = int.Parse(Take("--start") ?? "0");
    var townOptions = new TownOptions
    {
        Blocks = int.Parse(Take("--blocks") ?? "12"), Lod = Switch("--lod", true), Proxies = Switch("--proxies", false),
        AllCasters = Take("--casters") switch { null or "culled" => false, "all" => true, var v => throw new ArgumentException($"Expected culled or all for --casters, not '{v}'.") },
        ShadowLod = Switch("--shadow-lod", false)
    };
    int lights = int.Parse(Take("--lights") ?? LocalLight.Limit.ToString());
    bool occlusion = Switch("--occlusion", true), effects = Switch("--effects", true), cull = Switch("--cull", true),
        temporal = Switch("--taa", !loop.Offscreen);
    if (options.Count > 0) throw new ArgumentException($"Unknown option '{options.Keys.First()}'.");
    // Offscreen runs measure the route once, one route frame per presented frame. A window follows the
    // wall clock at 60 Hz whatever the display's refresh rate, and repeats the route until it is closed.
    if (loop.Offscreen) loop = loop with { Lockstep = true, Frames = loop.Frames ?? Route.Length - start };

    long built = Stopwatch.GetTimestamp();
    var town = new Town(townOptions);
    double buildMs = Stopwatch.GetElapsedTime(built).TotalMilliseconds;
    var view = new View(town, lights, occlusion, effects, temporal);

    using var host = new LoopHost(loop);
    host.Renderer.CullInstances = cull;
    var shots = new Dictionary<string, List<(Dictionary<string, double> Values, Dictionary<string, double> Gpu)>>();
    while (host.Running)
    {
        host.BeginFrame();
        // Blend is 1 offscreen, so a measured frame is always a whole frame of the route.
        float frame = (float)(Math.Max(0, start + host.Ticks - 1 + (double)host.Blend) % Route.Length);
        long begin = Stopwatch.GetTimestamp();
        var scene = view.Draw(frame, (float)host.Renderer.Width / host.Renderer.Height, out var submitted);
        host.Present(scene);
        double frameMs = Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
        var r = host.Renderer;
        var t = r.LastTimings;
        var gpu = new Dictionary<string, double>();
        foreach (var stage in r.LastPlan.Stages)
            if (r.GpuStageMs(stage) is double ms) gpu[stage.ToString()] = ms;
        var sample = new Dictionary<string, double>
        {
            ["frameMs"] = frameMs, ["visibilityMs"] = submitted.VisibilityMs,
            ["submissionMs"] = t.SubmissionMs, ["uploadMs"] = t.UploadMs, ["waitMs"] = t.WaitMs,
            ["shadowCpuMs"] = t.ShadowMs ?? 0, ["colorCpuMs"] = t.ColorMs, ["depthCpuMs"] = t.DepthMs ?? 0,
            ["drawCalls"] = r.DrawCalls, ["triangles"] = r.Triangles, ["culledInstances"] = r.CulledInstances,
            ["shadowDraws"] = r.PassStats(FrameStage.Shadow).DrawCalls, ["shadowTriangles"] = r.PassStats(FrameStage.Shadow).Triangles,
            ["opaqueDraws"] = r.PassStats(FrameStage.Opaque).DrawCalls, ["opaqueTriangles"] = r.PassStats(FrameStage.Opaque).Triangles,
            ["depthTriangles"] = r.PassStats(FrameStage.Depth).Triangles,
            ["batches"] = scene.Batches.Count, ["groups"] = submitted.Groups, ["cameraGroups"] = submitted.CameraDraws,
            ["occludedGroups"] = submitted.Occluded, ["distantGroups"] = submitted.Distant, ["skippedGroups"] = submitted.Skipped,
            ["proxies"] = submitted.Proxies, ["shadowGroups"] = submitted.ShadowDraws,
            ["occluderPolygons"] = submitted.Occlusion.Polygons, ["occluderPixels"] = submitted.Occlusion.Pixels,
            ["visibleLights"] = r.VisibleLocalLights, ["lightBuildMs"] = r.LocalLightBuildMs,
            ["localShadowFaces"] = r.LocalShadowFaces,
            ["staticRedrawCascades"] = System.Numerics.BitOperations.PopCount((uint)r.StaticCascadeRedraws),
            ["staticBypassed"] = r.StaticCascadeBypassed ? 1 : 0,
            ["cachedShadowTriangles"] = Enumerable.Range(0, r.ShadowCascades).Sum(i => (double)r.CachedCascadeStats(i).Triangles)
        };
        for (int i = 0; i < r.ShadowCascades; i++) sample[$"cascade{i}Triangles"] = r.CascadeStats(i).Triangles;
        // The first ten frames of a run create pipelines and upload the town, so they stay out of the summary.
        if (host.Frame <= 10) continue;
        var name = Route.ShotAt(frame).Name;
        if (!shots.TryGetValue(name, out var list)) shots[name] = list = [];
        list.Add((sample, gpu));
    }

    var report = new JsonObject
    {
        ["town"] = new JsonObject
        {
            ["blocks"] = town.Blocks.Count, ["houses"] = town.Houses, ["props"] = town.Props, ["trees"] = town.Trees,
            ["lights"] = town.Lights.Length, ["lightsUsed"] = Math.Min(lights, town.Lights.Length),
            ["occluders"] = town.Occluders.PolygonCount, ["groups"] = town.Blocks.Sum(b => b.Groups.Count),
            ["fullDetailTriangles"] = town.Triangles, ["buildMs"] = Math.Round(buildMs, 1)
        },
        ["settings"] = new JsonObject
        {
            ["start"] = start, ["lod"] = townOptions.Lod, ["proxies"] = townOptions.Proxies, ["occlusion"] = occlusion,
            ["casters"] = townOptions.AllCasters ? "all" : "culled", ["shadowLod"] = townOptions.ShadowLod,
            ["effects"] = effects, ["taa"] = temporal, ["cullInstances"] = cull, ["gpuStatus"] = host.Renderer.GpuTimingStatus
        },
        ["shots"] = new JsonObject([.. shots.Select(s => KeyValuePair.Create(s.Key, (JsonNode?)Summary(s.Value)))]),
        ["host"] = host.Report()
    };
    Console.WriteLine(report.ToJsonString());
    return 0;
}
catch (Exception e) when (e is ArgumentException or FormatException or IOException)
{
    Console.Error.WriteLine($"Rookery: {e.Message}");
    return 1;
}

// Means of every number over a shot, the 95th percentile of the timings, and the GPU stages that reported.
static JsonObject Summary(List<(Dictionary<string, double> Values, Dictionary<string, double> Gpu)> kept)
{
    var summary = new JsonObject { ["frames"] = kept.Count };
    foreach (var key in kept[0].Values.Keys)
    {
        var values = kept.Select(s => s.Values[key]).Order().ToArray();
        summary[key] = Math.Round(values.Average(), 3);
        if (key.EndsWith("Ms", StringComparison.Ordinal))
            summary[key + "P95"] = Math.Round(values[Math.Min(values.Length - 1, (int)Math.Ceiling(.95 * values.Length) - 1)], 3);
    }
    var gpu = new JsonObject();
    foreach (var stage in kept.SelectMany(s => s.Gpu.Keys).Distinct())
        gpu[stage] = Math.Round(kept.Where(s => s.Gpu.ContainsKey(stage)).Average(s => s.Gpu[stage]), 3);
    if (gpu.Count > 0)
    {
        gpu["total"] = Math.Round(gpu.Sum(p => p.Value!.GetValue<double>()), 3);
        summary["gpuMs"] = gpu;
    }
    return summary;
}
