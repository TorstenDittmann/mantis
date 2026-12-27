using System.Diagnostics;
using N = Mantis.Gpu.Native;
using W = Mantis.Gpu.Native.Gpu;

namespace Mantis.Gpu;

// Finding out which pipelines a frame needs without compiling them. While a device plans, commands record as usual
// but draw nothing, and every pipeline a draw would have to compile joins a queue instead. BuildGPUPlannedPipelines
// then compiles the queue on other threads, so a loading screen can keep drawing.
public static unsafe partial class Api
{
    /// <summary>One pipeline the device compiled.</summary>
    /// <param name="Name">What the renderer called it, such as the program, its state and the features it keeps.</param>
    /// <param name="Ms">The time spent on it, with its shader modules. A browser page that compiles in the background reports only the call.</param>
    /// <param name="Prepared">True when it was compiled ahead of its first draw.</param>
    public readonly record struct GPUPipelineBuild(string Name, double Ms, bool Prepared)
    {
        /// <summary>Binding signatures distinguish texture and vertex layouts with the same program name.</summary>
        public ulong FragmentSignature { get; init; }
        public ulong VertexSignature { get; init; }
        /// <summary>Whether an actual draw has bound this build since compilation. Planning does not count.</summary>
        public bool Drawn { get; init; }
    }

    private sealed class PipelinePlan
    {
        public bool Recording;
        public readonly Queue<(Pipeline Pipeline, ulong Fragment, ulong Vertex)> Queue = [];
        public readonly HashSet<(Pipeline, ulong, ulong)> Queued = [];
    }

    /// <summary>How many threads compile pipelines at once: half of the processor's threads and at most four, unless changed.</summary>
    public static int GetGPUPipelineThreads(nint device) => Get<Device>(device).Builder.Limit;

    /// <summary>Change how many threads compile pipelines at once, from now on. Zero goes back to the default.</summary>
    public static void SetGPUPipelineThreads(nint device, int threads)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(threads);
        if (!W.IsBrowser) Get<Device>(device).Builder.Allow(threads == 0 ? PipelineBuilder.Default : threads);
    }

    // A browser that is told to block compiles where it is asked, so it gets a slice of the queue per call.
    private const double BrowserBuildMs = 8;

    /// <summary>
    /// Start or stop planning. In between, draws are left out, and the pipelines they need are queued for
    /// <see cref="BuildGPUPlannedPipelines"/> instead of compiled. The commands stay valid and can be submitted.
    /// </summary>
    public static void PlanGPUPipelines(nint device, bool plan) => Get<Device>(device).Plan.Recording = plan;

    /// <summary>Planned pipelines that are not ready yet, with those that are still compiling.</summary>
    public static int GetGPUPlannedPipelines(nint device)
    {
        var owner = Get<Device>(device);
        return owner.Plan.Queue.Count(Wanted) + owner.Builder.Planned.Values.Count(j => !j.Done)
            + (W.IsBrowser ? N.Browser.CompilingPipelines() : 0);
    }

    /// <summary>Planned pipelines that the cache does not hold either, so that no warm-up brings them.</summary>
    public static int GetGPUUnknownPipelines(nint device)
    {
        var owner = Get<Device>(device);
        bool Unknown((Pipeline, ulong, ulong) planned) => KeyOf(planned) is not { } key || !owner.Cache!.Entries.ContainsKey(key);
        return owner.Plan.Queue.Count(p => Wanted(p) && Unknown(p)) + owner.Builder.Planned.Keys.Count(Unknown);
    }

    // A pass may bind a program without ever drawing with it. Only queued draws should influence specialization.
    internal static bool IsGPUPlannedPipeline(nint device, nint pipeline)
    {
        var owner = Get<Device>(device);
        var candidate = Get<Pipeline>(pipeline);
        return candidate.Variants.Count == 0 && owner.Plan.Queue.Any(q => q.Pipeline == candidate)
            && !owner.Builder.Planned.Keys.Any(k => k.Item1 == candidate);
    }

    /// <summary>
    /// Plan one pipeline for all that another one was planned for, and release the other one. The caller must know that
    /// both draw the same. Returns false and changes nothing when the other one is compiled or about to be.
    /// </summary>
    public static bool ReplaceGPUPlannedPipeline(nint device, nint planned, nint replacement)
    {
        var owner = Get<Device>(device);
        var (from, to) = (Get<Pipeline>(planned), Get<Pipeline>(replacement));
        if (from.Variants.Count > 0 || owner.Builder.Planned.Keys.Any(k => k.Item1 == from)) return false;
        foreach (var next in owner.Plan.Queue.Where(q => q.Pipeline == from).ToArray()) PlanVariant(to, next.Fragment, next.Vertex);
        ReleaseGPUGraphicsPipeline(device, planned);
        return true;
    }

    /// <summary>
    /// Compile planned pipelines on other threads while frames continue. Each call hands over what was planned since the
    /// last one and takes what is finished, so it returns at once, however long one pipeline takes. With
    /// <paramref name="wait"/> it helps and returns when all are ready. A page cannot wait for its background work.
    /// Returns how many remain. Throws when one did not compile; the rest continue.
    /// </summary>
    public static int BuildGPUPlannedPipelines(nint device, bool wait)
    {
        var owner = Get<Device>(device);
        var (plan, builder) = (owner.Plan, owner.Builder);
        long start = Stopwatch.GetTimestamp();
        int usual = builder.Limit;
        // Nothing else runs while the caller waits, and it builds too.
        if (wait && !W.IsBrowser) builder.Allow(Math.Max(usual, Environment.ProcessorCount - 1));
        while (plan.Queue.TryDequeue(out var next))
        {
            plan.Queued.Remove(next);
            if (!Wanted(next)) continue;
            if (W.IsBrowser)
            {
                var job = new PipelineJob(next.Pipeline, next.Fragment, next.Vertex, Layouts(next.Pipeline, next.Fragment, next.Vertex));
                job.Finish();
                FinishPlanned(job);
                if (!wait && Stopwatch.GetElapsedTime(start).TotalMilliseconds >= BrowserBuildMs) break;
                continue;
            }
            // The warm-up may have finished it since, or be at it now.
            if (KeyOf(next) is { } key)
            {
                if (owner.Cache!.Warm.ContainsKey(key) || builder.Warming.ContainsKey(key))
                {
                    if (builder.Warming.TryGetValue(key, out var warming) && !warming.Done && !wait)
                    {
                        builder.Hurry(warming);
                        builder.Delayed.Add(next);
                    }
                    else Build(next.Pipeline, next.Fragment, next.Vertex);
                    continue;
                }
                // The warm-up has not come to it. Leave it out there, or it would build a second time.
                owner.Cache.Served.Add(key);
            }
            var planned = new PipelineJob(next.Pipeline, next.Fragment, next.Vertex, Layouts(next.Pipeline, next.Fragment, next.Vertex));
            builder.Planned.Add(next, planned);
            builder.Start(planned, first: true);
        }
        foreach (var later in builder.Delayed)
            if (plan.Queued.Add(later)) plan.Queue.Enqueue(later);
        builder.Delayed.Clear();
        if (wait && !W.IsBrowser)
        {
            foreach (var job in builder.Planned.Values) job.Finish();
            builder.Allow(usual);
        }
        foreach (var job in builder.Planned.Values.ToArray())
            if (job.Done) FinishPlanned(job);
        return GetGPUPlannedPipelines(device);
    }

    /// <summary>
    /// Every pipeline compiled since the device opened, oldest first. A browser answers from its page's cache without
    /// saying so, so there the list also holds the pipelines that came from it.
    /// </summary>
    public static IReadOnlyList<GPUPipelineBuild> GetGPUPipelineBuilds(nint device) => Get<Device>(device).Pipelines.Builds;

    // Hand a finished pipeline to its owner, unless that was released meanwhile.
    private static Variant? FinishPlanned(PipelineJob job, bool stalled = false)
    {
        var (pipeline, fragment, vertex) = (job.Pipeline, job.Fragment, job.Vertex);
        var counters = pipeline.Device.Pipelines;
        pipeline.Device.Builder.Planned.Remove((pipeline, fragment, vertex));
        if (pipeline.Released)
        {
            if (job.Handle != 0) W.RenderPipelineRelease(job.Handle);
            return null;
        }
        if (job.Handle == 0) throw new InvalidOperationException($"Pipeline '{pipeline.Info.Name}' failed to compile. {job.Error}");
        if (!stalled)
        {
            counters.Prepared++;
            counters.PreparedMs += job.Ms;
        }
        Record(pipeline, fragment, vertex, job.Ms, prepared: !stalled);
        var variant = new Variant
        {
            Handle = job.Handle, VertexTextures = job.Layouts.VertexTextures, FragmentTextures = job.Layouts.FragmentTextures,
            BuildNumber = counters.Builds.Count
        };
        pipeline.Variants[(fragment, vertex)] = variant;
        return variant;
    }

    // A draw wants a pipeline that was handed over. If it is not finished, the frame waits for it, and that counts as a
    // compile at first use.
    private static Variant? TakePlanned(Pipeline pipeline, ulong fragmentSignature, ulong vertexSignature)
    {
        var device = pipeline.Device;
        if (!device.Builder.Planned.TryGetValue((pipeline, fragmentSignature, vertexSignature), out var job)) return null;
        bool stalled = !job.Done;
        long start = Stopwatch.GetTimestamp();
        job.Finish();
        if (stalled) CountFirstUse(device.Pipelines, Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        return FinishPlanned(job, stalled);
    }

    // A frame may have compiled or released it since it was planned.
    private static bool Wanted((Pipeline Pipeline, ulong Fragment, ulong Vertex) planned) =>
        !planned.Pipeline.Released && !planned.Pipeline.Variants.ContainsKey((planned.Fragment, planned.Vertex));

    private static string? KeyOf((Pipeline Pipeline, ulong Fragment, ulong Vertex) planned) =>
        planned.Pipeline.Device.Cache == null || planned.Pipeline.Recipe == null ? null
            : Key(planned.Pipeline.Recipe, planned.Fragment, planned.Vertex);

    // Queue what this draw needs, unless it exists or an earlier run's cache has it.
    private static void PlanVariant(Pipeline pipeline, ulong fragmentSignature, ulong vertexSignature)
    {
        var planned = (pipeline, fragmentSignature, vertexSignature);
        var device = pipeline.Device;
        if (pipeline.Variants.ContainsKey((fragmentSignature, vertexSignature)) || device.Builder.Planned.ContainsKey(planned)
            || device.Plan.Queued.Contains(planned)) return;
        if (KeyOf(planned) is { } key && device.Cache!.Warm.ContainsKey(key)) Build(pipeline, fragmentSignature, vertexSignature);
        else if (device.Plan.Queued.Add(planned)) device.Plan.Queue.Enqueue(planned);
    }
}
