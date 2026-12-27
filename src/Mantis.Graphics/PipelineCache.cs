using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    /// <summary>
    /// Where pipelines are cached between runs, or null when caching is off. A windowed desktop host caches in the
    /// user's cache folder under the application's name and a hash of its folder; offscreen hosts, such as review captures and tests, do not
    /// unless MANTIS_PIPELINE_CACHE names a folder. MANTIS_PIPELINE_CACHE=0 turns caching off everywhere. The
    /// browser page keeps its own cache in IndexedDB (see gpu.js).
    /// </summary>
    public static string? PipelineCacheFolder(bool windowed)
    {
        string? setting = Environment.GetEnvironmentVariable("MANTIS_PIPELINE_CACHE");
        if (setting is "0" or "off") return null;
        if (OperatingSystem.IsBrowser()) return null;
        // Every game's desktop host assembly is called Desktop, so the folder the game runs from tells games apart.
        string app = Assembly.GetEntryAssembly()?.GetName().Name ?? "Mantis";
        foreach (char invalid in Path.GetInvalidFileNameChars()) app = app.Replace(invalid, '_');
        // A phone gives each app a folder of its own, and the app itself moves with every update.
        if (!OperatingSystem.IsAndroid() && !OperatingSystem.IsIOS())
            app += "-" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(AppContext.BaseDirectory)))[..12];
        if (!string.IsNullOrEmpty(setting)) return Path.Combine(Path.GetFullPath(setting), app);
        if (!windowed) return null;
        string root = OperatingSystem.IsWindows() ? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
            : OperatingSystem.IsMacOS() || OperatingSystem.IsIOS() ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Caches")
            : Environment.GetEnvironmentVariable("XDG_CACHE_HOME") is { Length: > 0 } xdg ? xdg
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache");
        return string.IsNullOrEmpty(root) ? null : Path.Combine(root, "Mantis", "pipelines", app);
    }

    // Sessions an unused cache entry survives. MANTIS_PIPELINE_CACHE_KEEP changes it, for example to test pruning.
    private static int CacheSessions =>
        int.TryParse(Environment.GetEnvironmentVariable("MANTIS_PIPELINE_CACHE_KEEP"), out int keep) && keep >= 0 ? keep : 4;

    /// <summary>
    /// Pipeline creation since the host started: pipelines compiled ahead of use from the cache, served from it,
    /// and compiled when first drawn, with the time each took.
    /// </summary>
    public GPUPipelineStats Pipelines => GetGPUPipelineStats(_device);

    /// <summary>
    /// About how long a frame spends handing recorded pipelines to other threads during a deferred warm-up, after it
    /// was submitted. No frame waits for one to compile.
    /// </summary>
    public const double DeferredWarmupBudgetMs = 2;

    /// <summary>
    /// True when MANTIS_PIPELINE_WARMUP=deferred: the cache compiles recorded pipelines a few per frame after each
    /// submission instead of all of them before the first frame. The default, eager, compiles them when the host opens,
    /// unless a host that shows a loading screen sets this before it opens and then waits for <see cref="PendingWarmup"/>.
    /// </summary>
    public static bool DeferredPipelineWarmup
    {
        get => Environment.GetEnvironmentVariable("MANTIS_PIPELINE_WARMUP") is { Length: > 0 } setting
            ? setting.Equals("deferred", StringComparison.OrdinalIgnoreCase) : field;
        set;
    }

    /// <summary>Recorded pipelines that a deferred warm-up still has to compile. Each frame hands some of them to other threads.</summary>
    public int PendingWarmup => GetGPUPendingWarmup(_device);

    // Open the cache and compile what earlier runs on this device recorded, before any pipeline is created.
    private void OpenPipelineCache(bool windowed)
    {
        if (PipelineCacheFolder(windowed) is { } folder)
            OpenGPUPipelineCache(_device, folder, CacheSessions, DeferredPipelineWarmup);
    }

    // Spend a little of each frame on a deferred warm-up. Cheap once it finished or when it never started.
    private void WarmPipelines() => WarmGPUPipelines(_device, DeferredWarmupBudgetMs);
}
