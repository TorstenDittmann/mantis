using System.Diagnostics;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    // The first frame has no history and no cached shadows. The second has both. In the third something casts a moving
    // shadow. The fourth is a camera cut in the middle of that. Each keeps other features of the lit programs.
    private const int PlannedFrames = 4;
    private bool _preparing, _planMovers;

    /// <summary>
    /// Find the pipelines a scene needs without showing it, and queue those that do not exist yet. Returns how many are
    /// left to build over all prepared scenes, for a loading bar. <see cref="BuildPrepared"/> then builds them. Prepare
    /// every look the game can change to, such as each kind of weather, behind a loading screen or at a cut.
    /// Batches outside the camera and lights out of view count too, but a batch without instances does not.
    /// It also uploads the scene's geometry and images, which the next <see cref="Draw"/> releases if it does not use
    /// them, and restarts temporal histories. The counters of the last draw describe the prepared scene until then.
    /// </summary>
    public int Prepare(Scene scene)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(scene);
        ApplySampleCap();
        _preparing = true;
        PlanGPUPipelines(_device, true);
        try
        {
            for (int frame = 0; frame < PlannedFrames; frame++)
            {
                _planMovers = frame >= 2;
                if (frame == 3) ResetHistory();
                DrawScene(scene, null, 0);
            }
        }
        finally
        {
            PlanGPUPipelines(_device, false);
            _preparing = _planMovers = false;
            // The planned frames drew nothing, so no later frame may reuse what they would have left behind.
            ReleaseStaticCascades();
            ReleaseLocalAtlas();
            ResetHistory();
            _trace.Enter(FramePhase.Game);
        }
        return PendingPipelines;
    }

    /// <summary>
    /// Build pipelines that <see cref="Prepare"/> queued, until about <paramref name="budgetMs"/> passed, and return how
    /// many are left. It builds at least one, and a single one can take longer than the budget. Call it between frames
    /// of a loading screen until it returns 0, or once with <see cref="double.PositiveInfinity"/> to wait for all. A
    /// browser page compiles in the background instead, so there the count falls between calls.
    /// </summary>
    public int BuildPrepared(double budgetMs = 8)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (double.IsNaN(budgetMs) || budgetMs < 0) throw new ArgumentOutOfRangeException(nameof(budgetMs));
        int left = BuildGPUPlannedPipelines(_device, budgetMs);
        // Record them for the next run, also when the game closes during its loading screen.
        if (left == 0) FlushGPUPipelineCache(_device);
        return left;
    }

    /// <summary>Pipelines that <see cref="Prepare"/> found and that are not built yet.</summary>
    public int PendingPipelines => GetGPUPlannedPipelines(_device);

    /// <summary>
    /// Every pipeline built since the host opened, by name, oldest first. Compare the count before and after a change to
    /// the scene to see which pipelines it needed. A name lists the surface shader, the program, its state and the
    /// features it keeps. In a browser the list also holds pipelines that came from the page's cache.
    /// </summary>
    public IReadOnlyList<GPUPipelineBuild> BuiltPipelines => GetGPUPipelineBuilds(_device);
}
