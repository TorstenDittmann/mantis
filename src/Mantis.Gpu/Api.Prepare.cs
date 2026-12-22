using System.Diagnostics;
using N = Mantis.Gpu.Native;
using W = Mantis.Gpu.Native.Gpu;

namespace Mantis.Gpu;

// Finding out which pipelines a frame needs without compiling them. While a device plans, commands record as usual
// but draw nothing, and every pipeline a draw would have to compile joins a queue instead. BuildGPUPlannedPipelines
// then compiles the queue a little at a time, so a loading screen can keep drawing between calls.
public static unsafe partial class Api
{
    /// <summary>One pipeline the device compiled.</summary>
    /// <param name="Name">What the renderer called it, such as the program, its state and the features it keeps.</param>
    /// <param name="Ms">The time spent on it, with its shader modules. A browser page that compiles in the background reports only the call.</param>
    /// <param name="Prepared">True when it was compiled ahead of its first draw.</param>
    public readonly record struct GPUPipelineBuild(string Name, double Ms, bool Prepared);

    private sealed class PipelinePlan
    {
        public bool Recording;
        public readonly Queue<(Pipeline Pipeline, ulong Fragment, ulong Vertex)> Queue = [];
        public readonly HashSet<(Pipeline, ulong, ulong)> Queued = [];
    }

    /// <summary>
    /// Start or stop planning. In between, draws are left out, and the pipelines they need are queued for
    /// <see cref="BuildGPUPlannedPipelines"/> instead of compiled. The commands stay valid and can be submitted.
    /// </summary>
    public static void PlanGPUPipelines(nint device, bool plan) => Get<Device>(device).Plan.Recording = plan;

    /// <summary>
    /// Planned pipelines that are not ready yet. A browser page that compiles in the background also counts those it is
    /// still compiling.
    /// </summary>
    public static int GetGPUPlannedPipelines(nint device)
    {
        var plan = Get<Device>(device).Plan;
        while (plan.Queue.TryPeek(out var next) && !Wanted(next)) Drop(plan);
        return plan.Queue.Count + (W.IsBrowser ? N.Browser.CompilingPipelines() : 0);
    }

    /// <summary>
    /// Compile planned pipelines until about <paramref name="budgetMs"/> passed, at least one. Returns how many remain,
    /// as <see cref="GetGPUPlannedPipelines"/> does. Throws when one does not compile; the rest stay queued.
    /// </summary>
    public static int BuildGPUPlannedPipelines(nint device, double budgetMs)
    {
        var owner = Get<Device>(device);
        var plan = owner.Plan;
        var counters = owner.Pipelines;
        long start = Stopwatch.GetTimestamp();
        while (plan.Queue.TryPeek(out var next))
        {
            Drop(plan);
            if (!Wanted(next)) continue;
            // Compiles at first use are the ones that stall play, so these count on their own.
            var (compiled, ms, worst, slow) = (counters.Compiled, counters.CompileMs, counters.MaxCompileMs, counters.SlowCompiles);
            counters.Preparing = true;
            try
            {
                if (Build(next.Pipeline, next.Fragment, next.Vertex) == null)
                    throw new InvalidOperationException($"Pipeline '{next.Pipeline.Info.Name}' failed to compile. {GetError()}");
            }
            finally
            {
                counters.Preparing = false;
                counters.Prepared += counters.Compiled - compiled;
                counters.PreparedMs += counters.CompileMs - ms;
                (counters.Compiled, counters.CompileMs, counters.MaxCompileMs, counters.SlowCompiles) = (compiled, ms, worst, slow);
            }
            if (Stopwatch.GetElapsedTime(start).TotalMilliseconds >= budgetMs) break;
        }
        return GetGPUPlannedPipelines(device);
    }

    /// <summary>
    /// Every pipeline compiled since the device opened, oldest first. A browser answers from its page's cache without
    /// saying so, so there the list also holds the pipelines that came from it.
    /// </summary>
    public static IReadOnlyList<GPUPipelineBuild> GetGPUPipelineBuilds(nint device) => Get<Device>(device).Pipelines.Builds;

    private static void Drop(PipelinePlan plan)
    {
        var (pipeline, fragment, vertex) = plan.Queue.Dequeue();
        plan.Queued.Remove((pipeline, fragment, vertex));
    }

    // A frame may have compiled or released it since it was planned.
    private static bool Wanted((Pipeline Pipeline, ulong Fragment, ulong Vertex) planned) =>
        !planned.Pipeline.Released && !planned.Pipeline.Variants.ContainsKey((planned.Fragment, planned.Vertex));

    // Queue what this draw needs, unless it exists or an earlier run's cache has it.
    private static void PlanVariant(Pipeline pipeline, ulong fragmentSignature, ulong vertexSignature)
    {
        if (pipeline.Variants.ContainsKey((fragmentSignature, vertexSignature))) return;
        var device = pipeline.Device;
        if (device.Cache is { } cache && pipeline.Recipe != null
            && cache.Warm.ContainsKey(Key(pipeline.Recipe, fragmentSignature, vertexSignature)))
        {
            Build(pipeline, fragmentSignature, vertexSignature);
            return;
        }
        var planned = (pipeline, fragmentSignature, vertexSignature);
        if (device.Plan.Queued.Add(planned)) device.Plan.Queue.Enqueue(planned);
    }

    // Shaders created while planning keep their text. Compile it once a pipeline needs the module.
    private static bool LoadModule(Device device, Shader shader)
    {
        if (shader.Module != 0) return true;
        shader.Module = Module(device, shader.Code, out _);
        if (shader.Module == 0) return false;
        shader.Code = null;
        return true;
    }
}
