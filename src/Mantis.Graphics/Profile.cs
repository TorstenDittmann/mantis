using System.Buffers;
using System.Text;
using System.Text.Json;
using Mantis.Rendering;

namespace Mantis.Graphics;

public partial class GpuHost
{
    private int _profileFrame;
    private ArrayBufferWriter<byte>? _profileBuffer;
    private int _rankedBuilds;
    private Mantis.Gpu.Api.GPUPipelineBuild[] _slowestBuilds = [];

    /// <summary>
    /// The last frame as JSON, in the shape of the desktop profile's lastFrame: stages, per-pass
    /// counts and timings, target and texture bytes and the status of each optional stage.
    /// Written by hand so it survives trimming in the browser.
    /// </summary>
    public string ProfileJson(long tick = 0, double simulationMs = 0)
    {
        var buffer = Interlocked.Exchange(ref _profileBuffer, null) ?? new ArrayBufferWriter<byte>(4096);
        buffer.ResetWrittenCount();
        using (var json = new Utf8JsonWriter(buffer))
        {
            var t = LastTimings;
            json.WriteStartObject();
            json.WriteNumber("frame", ++_profileFrame);
            json.WriteNumber("tick", tick);
            json.WriteNumber("width", Width);
            json.WriteNumber("height", Height);
            json.WriteStartObject("quality");
            json.WriteString("preset", Quality);
            json.WriteNumber("shadowSize", LastFrameLit ? ShadowSize : 0);
            json.WriteNumber("samples", LitSamples);
            // Only scaled or adapting hosts report a render scale, so full-scale profiles keep their shape.
            if (RenderScale < 1 || Resolution.Adapts)
            {
                json.WriteNumber("renderScale", MathF.Round(RenderScale, 3));
                json.WriteNumber("renderWidth", RenderWidth);
                json.WriteNumber("renderHeight", RenderHeight);
                // The interval the scale aims for: the budget, or a pace that a lower scale could not shorten.
                if (Resolution.Adapts) json.WriteNumber("budgetMs", Math.Round(_resolution.EffectiveBudgetMs, 2));
            }
            json.WriteEndObject();
            json.WriteString("driver", Driver);
            json.WriteNumber("simulationMs", simulationMs);
            json.WriteNumber("submissionMs", t.SubmissionMs);
            json.WriteNumber("waitMs", t.WaitMs);
            json.WriteNumber("uploadMs", t.UploadMs);
            json.WriteNumber("uploadedBytes", UploadedBytes);
            Transfers.Write(json);
            json.WriteNumber("paletteUploadBytes", PaletteUploadBytes);
            json.WriteNumber("instanceUploadBytes", InstanceUploadBytes);
            json.WriteNumber("geometryBytes", GeometryBytes);
            var shared = SharedBuffers;
            json.WriteNumber("sharedBuffers", shared.Parts);
            json.WriteNumber("sharedChunks", shared.Chunks);
            json.WriteNumber("sharedChunkBytes", shared.Bytes);
            json.WriteNumber("uploadCacheBytes", UploadCacheBytes);
            json.WriteNumber("uploadCacheHits", UploadCacheHits);
            json.WriteNumber("depthIndexBytes", DepthIndexBytes);
            json.WriteNumber("pinnedBytes", PinnedBytes);
            json.WriteNumber("streamedBytes", StreamedBytes);
            json.WriteBoolean("motionInDepthPass", MotionInDepthPass);
            if (SeparateMotion != null) json.WriteString("separateMotion", SeparateMotion);
            json.WriteNumber("drawCalls", DrawCalls);
            json.WriteNumber("triangles", Triangles);
            json.WriteNumber("culledInstances", CulledInstances);
            if (ResidentCandidates > 0 || ShadowScratchBytes > 0)
            {
                json.WriteNumber("indirectDrawCalls", IndirectDrawCalls);
                json.WriteNumber("residentCandidates", ResidentCandidates);
                json.WriteNumber("residentScratchBytes", ResidentScratchBytes);
                json.WriteNumber("hierarchicalDepthBytes", HierarchicalDepthBytes);
                json.WriteNumber("viewScratchBytes", ViewScratchBytes);
                json.WriteNumber("viewIndirectDrawCalls", ViewIndirectDrawCalls);
                if (ViewVisible is long views) json.WriteNumber("viewVisible", views);
                else json.WriteNull("viewVisible");
                if (ProfileFrames) json.WriteNumber("viewCullingMs", ViewCullingMs);
                json.WriteNumber("shadowScratchBytes", ShadowScratchBytes);
                json.WriteNumber("shadowIndirectDrawCalls", ShadowIndirectDrawCalls);
                json.WriteNumber("shadowCandidates", ShadowCandidates);
                if (ShadowVisible is long casters) json.WriteNumber("shadowVisible", casters);
                else json.WriteNull("shadowVisible");
                if (ResidentVisible is long visible) json.WriteNumber("residentVisible", visible);
                else json.WriteNull("residentVisible");
                json.WriteBoolean("trianglesIncludeIndirect", ResidentVisible.HasValue);
            }
            json.WriteNumber("skinnedParts", SkinnedParts);
            json.WriteNumber("skinnedVertices", SkinnedVertices);
            json.WriteNumber("skinsCulled", SkinsCulled);
            json.WriteNumber("skinBytes", SkinBytes);
            json.WriteNumber("targetCount", TargetCount);
            json.WriteNumber("targetReleases", TargetReleases);
            json.WriteStartArray("stages");
            foreach (var stage in LastPlan.Stages)
                json.WriteStringValue(FrameTrace.Name(stage));
            json.WriteEndArray();
            json.WriteString("gpuStatus", GpuTimingStatus);
            if (GpuTimingReason is string reason) json.WriteString("gpuReason", reason); else json.WriteNull("gpuReason");
            json.WriteNumber("gpuTimedFrames", GpuTimedFrames);
            if (GpuSourceFrame is long source) json.WriteNumber("gpuSourceFrame", source);
            else json.WriteNull("gpuSourceFrame");
            if (GpuSourceTick is long sourceTick) json.WriteNumber("gpuSourceTick", sourceTick);
            else json.WriteNull("gpuSourceTick");
            json.WriteNumber("gpuPlanMask", GpuPlanMask);
            json.WriteNumber("gpuStageMask", GpuStageMask);
            json.WriteNumber("gpuTickNs", GpuTickNanoseconds);
            // Every planned stage's GPU time, including those without an entry under passes, and that of compute passes.
            json.WriteStartObject("gpuStages");
            foreach (var stage in TimedStages) WriteStage(stage);
            void WriteStage(FrameStage stage)
            {
                string key = FrameTrace.Name(stage);
                if (GpuStageMs(stage) is double ms) json.WriteNumber(key, ms); else json.WriteNull(key);
            }
            json.WriteEndObject();
            // WebGPU has timestamps for passes only. Copies hide in the time between them.
            json.WriteStartArray("gpuUnmeasured");
            json.WriteStringValue("copies");
            json.WriteEndArray();
            if (GpuBetweenPassesMs is double between) json.WriteNumber("gpuBetweenMs", between); else json.WriteNull("gpuBetweenMs");
            json.WriteStartObject("passes");
            Pass(json, "shadow", FrameStage.Shadow, t.ShadowMs);
            Pass(json, "depth", FrameStage.Depth, t.DepthMs);
            Pass(json, "motion", FrameStage.Motion, t.MotionMs);
            Pass(json, "views", FrameStage.Views, t.ViewsMs);
            Pass(json, "color", FrameStage.Opaque, t.ColorMs);
            Pass(json, "splats", FrameStage.Splats, t.SplatsMs);
            Pass(json, "transparent", FrameStage.Transparent, t.TransparentMs);
            Pass(json, "accumulation", FrameStage.Accumulate, t.AccumulationMs);
            Pass(json, "resolve", FrameStage.Resolve, t.ResolveMs);
            Pass(json, "occlusion", FrameStage.Occlusion, t.OcclusionMs);
            Pass(json, "atmosphere", FrameStage.Atmosphere, t.AtmosphereMs);
            Pass(json, "postProcess", FrameStage.PostProcess, t.PostProcessMs);
            Pass(json, "overlay", FrameStage.Hud, t.OverlayMs);
            json.WriteEndObject();
            json.WriteStartObject("textures");
            json.WriteNumber("atlasBytes", AtlasBytes);
            json.WriteNumber("environmentBytes", EnvironmentBytes);
            json.WriteNumber("materialBytes", MaterialBytes);
            json.WriteNumber("targetBytes", TargetBytes);
            json.WriteNumber("targetCount", TargetCount);
            json.WriteNumber("renderTextures", RenderTextures);
            json.WriteEndObject();
            json.WriteString("worldFormat", WorldFormat);
            json.WriteString("hdrStatus", HdrStatus);
            if (HdrReason is null) json.WriteNull("hdrReason"); else json.WriteString("hdrReason", HdrReason);
            json.WriteString("hdrOutput", HdrOutputStatus);
            if (HdrOutputReason is null) json.WriteNull("hdrOutputReason"); else json.WriteString("hdrOutputReason", HdrOutputReason);
            json.WriteNumber("hdrHeadroom", HdrHeadroom);
            json.WriteNumber("bloomLevels", BloomLevels);
            json.WriteString("temporalStatus", TemporalStatus);
            json.WriteNumber("temporalResets", TemporalResets);
            json.WriteString("occlusionStatus", OcclusionStatus);
            json.WriteNumber("occlusionSamples", OcclusionSamples);
            json.WriteString("reflectionStatus", ReflectionStatus);
            json.WriteNumber("reflectionProbes", ReflectionProbes);
            json.WriteNumber("reflectionSteps", ReflectionSteps);
            json.WriteNumber("reflectionResets", ReflectionResets);
            if (LiveReflections > 0)
            {
                json.WriteStartObject("liveReflections");
                json.WriteNumber("probes", LiveReflections);
                json.WriteNumber("faces", LiveReflectionFaces.Drawn);
                json.WriteNumber("scenery", LiveReflectionFaces.Scenery);
                json.WriteNumber("age", LiveReflectionAge);
                json.WriteNumber("bytes", LiveReflectionBytes);
                json.WriteEndObject();
            }
            if (LiveProbes > 0)
            {
                var (objects, triangles) = LiveGeometry;
                json.WriteStartObject("liveLight");
                json.WriteNumber("probes", LiveProbes);
                json.WriteNumber("updates", LiveProbeUpdates);
                json.WriteNumber("rays", LiveProbeUpdates * LiveRays);
                json.WriteNumber("unsettled", LiveProbesUnsettled);
                json.WriteNumber("objects", objects);
                json.WriteNumber("triangles", triangles);
                json.WriteNumber("bytes", LiveLightBytes);
                json.WriteEndObject();
            }
            if (LastPlan.Has(FrameStage.Splats))
            {
                json.WriteStartObject("splats");
                json.WriteNumber("drawn", SplatsDrawn);
                json.WriteNumber("resident", SplatsResident);
                json.WriteNumber("pixelError", SplatPixelError);
                json.WriteNumber("bytes", SplatBytes);
                json.WriteEndObject();
            }
            json.WriteStartArray("effects");
            foreach (var effect in ActiveEffects) json.WriteStringValue(effect);
            json.WriteEndArray();
            json.WriteNumber("atmosphereSteps", AtmosphereSteps);
            json.WriteNumber("shadowCascades", ShadowCascades);
            json.WriteBoolean("staticCascadeBypassed", StaticCascadeBypassed);
            json.WriteBoolean("reusedSunDepth", ReusedSunDepth);
            json.WriteBoolean("layeredSunDepth", LayeredSunDepth);
            json.WriteBoolean("movingSunDepth", MovingSunDepth);
            json.WriteNumber("staticCascadeCopyBytes", StaticCascadeCopyBytes);
            json.WriteNumber("localShadowFaces", LocalShadowFaces);
            json.WriteNumber("localShadowRedraws", LocalShadowRedraws);
            json.WriteNumber("localShadowsDropped", LocalShadowsDropped);
            json.WriteStartObject("localLights");
            json.WriteNumber("count", LocalLightCount);
            json.WriteNumber("visible", VisibleLocalLights);
            json.WriteNumber("assignments", LocalLightAssignments);
            json.WriteNumber("peakPerCluster", PeakClusterLights);
            json.WriteNumber("overflow", LocalLightOverflow);
            if (_atmosphere.Active && LocalLightCount > 0)
            {
                json.WriteString("fogSelection", _localLights.FogSelection switch { 0 => "clustered", 1 => "direct", _ => "tiled" });
                if (_localLights.FogSelection > 1) json.WriteNumber("fogCandidates", _localLights.FogCandidates);
            }
            json.WriteNumber("bytes", LocalLightBytes);
            json.WriteNumber("mainBytes", MainLightBytes);
            json.WriteStartArray("viewBytes");
            foreach (int bytes in ViewLightBytes) json.WriteNumberValue(bytes);
            json.WriteEndArray();
            json.WriteStartArray("reflectionBytes");
            foreach (int bytes in ReflectionLightBytes) json.WriteNumberValue(bytes);
            json.WriteEndArray();
            json.WriteStartArray("paneBytes");
            foreach (int bytes in PaneLightBytes) json.WriteNumberValue(bytes);
            json.WriteEndArray();
            json.WriteNumber("buildMs", LocalLightBuildMs);
            json.WriteEndObject();
            if (_panes.Count > 0)
            {
                // The counts above include these. What a pane shares with another one is part of both.
                json.WriteStartArray("panes");
                foreach (var pane in _panes)
                {
                    json.WriteStartObject();
                    json.WriteNumber("width", pane.Width);
                    json.WriteNumber("height", pane.Height);
                    json.WriteNumber("drawCalls", pane.DrawCalls);
                    json.WriteNumber("triangles", pane.Triangles);
                    json.WriteNumber("uploadedBytes", pane.UploadedBytes);
                    json.WriteNumber("geometryBytes", pane.GeometryBytes);
                    json.WriteNumber("materialBytes", pane.MaterialBytes);
                    json.WriteNumber("targetBytes", pane.TargetBytes);
                    json.WriteNumber("samples", pane.LitSamples);
                    json.WriteNumber("shadowCascades", pane.ShadowCascades);
                    json.WriteNumber("atmosphereSteps", pane.AtmosphereSteps);
                    json.WriteString("worldFormat", pane.WorldFormat);
                    json.WriteString("temporalStatus", pane.TemporalStatus);
                    json.WriteString("occlusionStatus", pane.OcclusionStatus);
                    json.WriteString("reflectionStatus", pane.ReflectionStatus);
                    json.WriteStartArray("effects");
                    foreach (var effect in pane.ActiveEffects) json.WriteStringValue(effect);
                    json.WriteEndArray();
                    json.WriteEndObject();
                }
                json.WriteEndArray();
            }
            WritePipelines(json);
            WriteStartup(json);
            if (Windowed) WritePresentation(json);
            json.WriteEndObject();
        }
        string result = Encoding.UTF8.GetString(buffer.WrittenSpan);
        // Retain an ordinary frame's scratch space, but let an unusually large report go.
        if (buffer.Capacity <= 65536) Interlocked.Exchange(ref _profileBuffer, buffer);
        return result;
    }

    /// <summary>
    /// The pipeline cache's counters as a JSON object named pipelines. Totals since the host started: compiled and
    /// compileMs count pipelines built when first drawn, served and unused split the warmed ones by whether a frame used them.
    /// </summary>
    public void WritePipelines(Utf8JsonWriter json)
    {
        var pipelines = Pipelines;
        json.WriteStartObject("pipelines");
        json.WriteBoolean("cache", pipelines.Enabled);
        json.WriteNumber("warmed", pipelines.Warmed);
        json.WriteNumber("warmMs", pipelines.WarmMs);
        json.WriteNumber("hits", pipelines.Hits);
        json.WriteNumber("compiled", pipelines.Compiled);
        json.WriteNumber("compileMs", pipelines.CompileMs);
        if (pipelines.Invalidated is null) json.WriteNull("invalidated"); else json.WriteString("invalidated", pipelines.Invalidated);
        json.WriteNumber("served", pipelines.Served);
        json.WriteNumber("unused", pipelines.Unused);
        json.WriteNumber("pending", pipelines.Pending);
        json.WriteBoolean("deferred", pipelines.Deferred);
        json.WriteNumber("maxCompileMs", pipelines.MaxCompileMs);
        json.WriteNumber("slowCompiles", pipelines.SlowCompiles);
        json.WriteNumber("prepared", pipelines.Prepared);
        json.WriteNumber("preparedMs", pipelines.PreparedMs);
        // The builds that hurt most, by name. BuiltPipelines has them all.
        json.WriteStartArray("slowest");
        // A device only appends completed builds. The order cannot change between appends.
        var builds = BuiltPipelines;
        if (_rankedBuilds != builds.Count)
        {
            _rankedBuilds = builds.Count;
            _slowestBuilds = [.. builds.Where(b => !b.Prepared).OrderByDescending(b => b.Ms).Take(8)];
        }
        foreach (var build in _slowestBuilds)
        {
            json.WriteStartObject();
            json.WriteString("name", build.Name);
            json.WriteNumber("ms", Math.Round(build.Ms, 3));
            json.WriteEndObject();
        }
        json.WriteEndArray();
        json.WriteEndObject();
    }

    /// <summary>The host's <see cref="Startup"/> timings as a JSON object named startup, in milliseconds.</summary>
    public void WriteStartup(Utf8JsonWriter json)
    {
        var s = Startup;
        json.WriteStartObject("startup");
        Number(json, "processMs", s.ProcessMs);
        json.WriteNumber("deviceMs", Math.Round(s.DeviceMs, 3));
        json.WriteNumber("pipelineCacheMs", Math.Round(s.PipelineCacheMs, 3));
        json.WriteNumber("hostMs", Math.Round(s.HostMs, 3));
        Number(json, "firstDrawMs", s.FirstDrawMs);
        json.WriteNumber("firstDrawCompiled", s.FirstDrawCompiled);
        json.WriteNumber("firstDrawCompileMs", Math.Round(s.FirstDrawCompileMs, 3));
        Number(json, "firstPresentMs", s.FirstPresentMs);
        Number(json, "processToFirstPresentMs", s.ProcessToFirstPresentMs);
        json.WriteEndObject();
    }

    /// <summary>The window's <see cref="Presentation"/> counts as a JSON object named presentation.</summary>
    public void WritePresentation(Utf8JsonWriter json)
    {
        var p = Presentation;
        json.WriteStartObject("presentation");
        json.WriteNumber("presented", p.Presented);
        json.WriteNumber("missed", p.Missed);
        json.WriteNumber("skipped", p.Skipped);
        json.WriteNumber("submissions", p.Submissions);
        json.WriteNumber("visibleDrawCalls", p.VisibleDrawCalls);
        json.WriteNumber("hiddenDrawCalls", p.HiddenDrawCalls);
        json.WriteNumber("restores", p.Restores);
        Number(json, "lastRestoreMs", p.LastRestoreMs);
        json.WriteNumber("maxRestoreMs", Math.Round(p.MaxRestoreMs, 3));
        json.WriteBoolean("lost", DrawableLost);
        json.WriteEndObject();
    }

    private static void Number(Utf8JsonWriter json, string name, double? value)
    {
        if (value is double v) json.WriteNumber(name, Math.Round(v, 3));
        else json.WriteNull(name);
    }

    private void Pass(Utf8JsonWriter json, string name, FrameStage stage, double? ms)
    {
        if (!LastPlan.Has(stage))
        {
            json.WriteNull(name);
            return;
        }
        var counts = PassStats(stage);
        json.WriteStartObject(name);
        if (ms is double cpu) json.WriteNumber("cpuMs", cpu); else json.WriteNull("cpuMs");
        // The accumulation entry covers the layer and the resolve function, as its CPU time does.
        double? gpu = GpuStageMs(stage);
        if (stage == FrameStage.Accumulate) gpu += GpuStageMs(FrameStage.Resolve);
        if (gpu is double g) json.WriteNumber("gpuMs", g); else json.WriteNull("gpuMs");
        json.WriteNumber("drawCalls", counts.DrawCalls);
        json.WriteNumber("triangles", counts.Triangles);
        if (stage == FrameStage.Shadow && ShadowCascades > 0)
        {
            json.WriteStartArray("cascades");
            for (int i = 0; i < ShadowCascades; i++)
            {
                var c = CascadeStats(i);
                json.WriteStartObject();
                json.WriteNumber("drawCalls", c.DrawCalls);
                json.WriteNumber("triangles", c.Triangles);
                // Static casters kept from the cache, and whether they were drawn again this frame.
                json.WriteBoolean("redrawn", (StaticCascadeRedraws & (1 << i)) != 0);
                json.WriteNumber("cachedTriangles", CachedCascadeStats(i).Triangles);
                json.WriteEndObject();
            }
            json.WriteEndArray();
        }
        json.WriteEndObject();
    }
}
