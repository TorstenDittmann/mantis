using System.Diagnostics;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    // The first frame has no history, and no cached shadows either unless the host drew this scene before. The second has
    // both. Nothing casts a moving shadow in these two, whatever the scene holds. In the third something does. The fourth
    // is a camera cut in the middle of that. Each keeps other features of the lit programs.
    private const int PlannedFrames = 4;
    private bool _preparing, _planMovers;

    /// <summary>
    /// Find the pipelines a scene needs without showing it, and queue those that do not exist yet. Returns how many are
    /// left to build over all prepared scenes, for a loading bar. <see cref="BuildPrepared"/> then builds them. Prepare
    /// every look the game can change to, such as each kind of weather, behind a loading screen or at a cut.
    /// Batches outside the camera and lights out of view count too, but a batch without instances does not.
    /// It also uploads the scene's geometry and images, which the next <see cref="Draw"/> releases if it does not use
    /// them, and restarts temporal histories. The counters of the last draw describe the prepared scene until then.
    /// The count can fall, because a program that tests for reflections, lamps or rain also draws an earlier scene without.
    /// </summary>
    /// <param name="scene">The look.</param>
    /// <param name="known">
    /// The pipelines of this look exist already, see <see cref="KnowsLooks"/>, so only its meshes and images matter. That
    /// takes a quarter of the time. Pipelines of its first frame that are missing all the same still count.
    /// </param>
    public int Prepare(Scene scene, bool known = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(scene);
        ApplySampleCap();
        ApplyHdrOutput();
        _preparing = true;
        PreparePanes(scene);
        PlanGPUPipelines(_device, true);
        try
        {
            BeginClusters(scene);
            BeginDetails(scene);
            for (int frame = 0; frame < (known ? 1 : PlannedFrames); frame++)
            {
                ClearCounts();
                _planMovers = frame >= 2;
                if (frame == 3) ResetHistory();
                DrawScene(scene, null, 0);
            }
        }
        finally
        {
            EndDetails(scene);
            EndClusters(scene);
            MergePlannedPrograms();
            PlanGPUPipelines(_device, false);
            _preparing = _planMovers = false;
            // The planned frames drew nothing, so no later frame may reuse what they would have left behind.
            ReleaseStaticCascades();
            ReleaseLocalAtlas();
            ResetHistory();
            foreach (var pane in _panes) pane.EndPlanning();
            _trace.Enter(FramePhase.Game);
        }
        return PendingPipelines;
    }

    /// <summary>
    /// Build the pipelines that <see cref="Prepare"/> queued while the game keeps drawing, and return how many are left.
    /// Call it once per frame of a loading screen until it returns 0. It only hands them to other threads and takes the
    /// finished ones, so a pipeline that takes the driver seconds does not hold the frame. A draw that needs one before
    /// it is ready waits for it. With <paramref name="wait"/> it returns when all are ready, except in a browser page
    /// that compiles in the background.
    /// </summary>
    public int BuildPrepared(bool wait = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        int left = BuildGPUPlannedPipelines(_device, wait);
        // Record them for the next run, also when the game closes during its loading screen.
        if (left == 0) FlushGPUPipelineCache(_device);
        return left;
    }

    /// <summary>
    /// Whether an earlier start of this <paramref name="build"/> of a game prepared all its looks on this device, so that
    /// the pipeline cache has their pipelines. A loading screen then only needs the looks whose meshes and images come
    /// first. If one of those still queues a pipeline, a setting has changed, and the rest is worth preparing again.
    /// </summary>
    public bool KnowsLooks(string build)
    {
        if (!KnowsGPULooks(_device, build)) return false;
        _remembered = GetGPULookNotes(_device);
        return true;
    }

    /// <summary>Remember for the next start that all looks of this <paramref name="build"/> are prepared and built.</summary>
    public void RememberLooks(string build) => RememberGPULooks(_device, build, Copies());

    /// <summary>
    /// How many threads <see cref="BuildPrepared"/> uses at once: by default half of the processor's threads and at most
    /// four, which leaves room for a game that plays on. Raise it behind a loading screen and set it back to 0, the
    /// default, before play. Calls that wait use all threads. A browser page decides for itself and ignores it.
    /// </summary>
    public int PipelineThreads
    {
        get => GetGPUPipelineThreads(_device);
        set => SetGPUPipelineThreads(_device, value);
    }

    /// <summary>Pipelines that <see cref="Prepare"/> found and that are not built yet.</summary>
    public int PendingPipelines => GetGPUPlannedPipelines(_device);

    /// <summary>Those of <see cref="PendingPipelines"/> that no earlier run recorded. The rest comes with a deferred warm-up.</summary>
    public int UnknownPipelines => GetGPUUnknownPipelines(_device);

    /// <summary>
    /// Every pipeline built since the host opened, by name, oldest first. Compare the count before and after a change to
    /// the scene to see which pipelines it needed. A name lists the surface shader, the program, its state and the
    /// features it keeps. In a browser the list also holds pipelines that came from the page's cache.
    /// </summary>
    public IReadOnlyList<GPUPipelineBuild> BuiltPipelines => GetGPUPipelineBuilds(_device);
}
