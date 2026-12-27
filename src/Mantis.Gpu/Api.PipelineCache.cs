using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using N = Mantis.Gpu.Native;
using W = Mantis.Gpu.Native.Gpu;

namespace Mantis.Gpu;

// A per-device pipeline cache. Every render pipeline the device compiles is recorded as a recipe: the hashes of
// its two WGSL modules and its fixed-function state. The next process on the same adapter and driver compiles
// every recorded pipeline when the cache opens, before the first frame, and hands them out when the renderer
// asks for the same recipe. A recipe's key is a hash of its shader text, so an edited shader never matches a
// stale entry; entries that no session asks for again are pruned. A changed driver, wgpu-native release or
// recipe format discards the whole cache.
public static unsafe partial class Api
{
    /// <summary>A compile at first use longer than one 60 Hz frame is an outlier.</summary>
    private const double SlowCompileMs = 1000.0 / 60;

    /// <summary>Raise when the recipe encoding or key changes, so older caches are discarded.</summary>
    private const int RecipeFormat = 2;

    /// <summary>Pipeline creation counters for a device, with and without a cache.</summary>
    public sealed record GPUPipelineStats
    {
        /// <summary>True when a pipeline cache is open for the device.</summary>
        public bool Enabled { get; init; }
        /// <summary>The cache folder for this adapter, or null.</summary>
        public string? Directory { get; init; }
        /// <summary>Why the stored cache was discarded when it opened: driver, format or unreadable. Null when it was kept or absent.</summary>
        public string? Invalidated { get; init; }
        /// <summary>Entries found when the cache opened, before pruning.</summary>
        public int Loaded { get; init; }
        /// <summary>Entries dropped when the cache opened: unused for too many sessions, missing shader text or failed to compile.</summary>
        public int Pruned { get; init; }
        /// <summary>Pipelines compiled ahead of use, and the time it took: when the cache opened, or since then for a deferred warm-up.</summary>
        public int Warmed { get; init; }
        public double WarmMs { get; init; }
        /// <summary>Pipelines the renderer asked for that came from the warm cache.</summary>
        public int Hits { get; init; }
        /// <summary>Distinct warmed pipelines the renderer asked for. The rest, <see cref="Unused"/>, were compiled for nothing so far.</summary>
        public int Served { get; init; }
        public int Unused => Math.Max(0, Warmed - Served);
        /// <summary>Recorded pipelines a deferred warm-up has yet to compile. Always zero for an eager warm-up.</summary>
        public int Pending { get; init; }
        /// <summary>True when the cache compiles recorded pipelines between frames instead of when it opens.</summary>
        public bool Deferred { get; init; }
        /// <summary>Pipelines compiled when the renderer first asked for them, and the time spent compiling them and their shader modules.</summary>
        public int Compiled { get; init; }
        public double CompileMs { get; init; }
        /// <summary>
        /// The longest single compile at first use, and how many took longer than a 60 Hz frame. The browser compiles
        /// asynchronously, so it reports neither.
        /// </summary>
        public double MaxCompileMs { get; init; }
        public int SlowCompiles { get; init; }
        /// <summary>Shader modules reused from the cache and compiled at use.</summary>
        public int ModulesReused { get; init; }
        public int ModulesCompiled { get; init; }
        /// <summary>
        /// Pipelines compiled ahead of their first draw by <see cref="BuildGPUPlannedPipelines"/>, and the time it took.
        /// <see cref="Compiled"/> leaves them out, except in the browser, where the page counts both.
        /// </summary>
        public int Prepared { get; init; }
        public double PreparedMs { get; init; }
        /// <summary>Entries the cache holds now.</summary>
        public int Entries { get; init; }
        /// <summary>The last error reading or writing the cache folder, which turns the cache off.</summary>
        public string? Error { get; init; }
    }

    private sealed class PipelineCounters
    {
        public int Hits, Compiled, ModulesReused, ModulesCompiled, Loaded, Pruned, Warmed, SlowCompiles, Prepared;
        public double CompileMs, WarmMs, MaxCompileMs, PreparedMs;
        public readonly List<GPUPipelineBuild> Builds = [];
        public string? Invalidated, Error;
    }

    private sealed class CacheEntry
    {
        public string VertexShader = "", FragmentShader = "";
        public byte[] Recipe = [];
        public ulong Fragment, Vertex;
        public int Idle;
    }

    private sealed class PipelineCache
    {
        public string Directory = "";
        public string Driver = "";
        public readonly Dictionary<string, CacheEntry> Entries = [];
        // Pipelines compiled when the cache opened, by key, and shader modules by the hash of their text.
        public readonly Dictionary<string, nint> Warm = [];
        // Lock Modules to use it, since builder threads share it.
        public readonly Dictionary<string, nint> Modules = [];
        // Shader text read for recorded recipes, until the warm-up finished.
        public readonly Dictionary<string, ShaderSource> Sources = [];
        // Keys a deferred warm-up has yet to compile, in order, and the warm keys handed out at least once.
        public readonly Queue<string> Pending = [];
        public readonly HashSet<string> Served = [];
        public bool Deferred, Dirty;
        // The build of the game whose looks were all prepared with what this cache holds.
        public string? Looks;
        // What the renderer noted about the pipelines of those looks.
        public Dictionary<string, int[]> Notes = [];
        public string Shaders => Path.Combine(Directory, "shaders");
        public string Index => Path.Combine(Directory, "index.json");
    }

    /// <summary>
    /// Open the pipeline cache for this device in <paramref name="root"/>, which should name the application,
    /// and compile every pipeline it recorded for this adapter before returning. Entries that no session used
    /// for <paramref name="keepSessions"/> sessions are dropped first. Call it right after creating the device,
    /// before any shader or pipeline. In the browser the page owns the cache (see gpu.js) and this only reports it.
    /// With <paramref name="deferWarmup"/> nothing is compiled yet: <see cref="WarmGPUPipelines"/> compiles the
    /// recorded pipelines a few at a time, and a pipeline asked for first is compiled where it is used.
    /// </summary>
    public static GPUPipelineStats OpenGPUPipelineCache(nint device, string root, int keepSessions = 4, bool deferWarmup = false)
    {
        var owner = Get<Device>(device);
        if (W.IsBrowser || owner.Cache != null) return GetGPUPipelineStats(device);
        var cache = new PipelineCache
        {
            Directory = Path.Combine(root, owner.AdapterKey),
            Driver = owner.DriverStamp
        };
        var counters = owner.Pipelines;
        try
        {
            System.IO.Directory.CreateDirectory(cache.Shaders);
            Load(cache, counters);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            counters.Error = e.Message;
            return GetGPUPipelineStats(device);
        }
        owner.Cache = cache;

        // Age every entry by one session. Using an entry resets its age.
        foreach (var (key, entry) in cache.Entries.ToArray())
        {
            if (++entry.Idle <= keepSessions && File.Exists(ShaderPath(cache, entry.VertexShader))
                && File.Exists(ShaderPath(cache, entry.FragmentShader))) continue;
            // Without its text it would be missing, so all looks have to be prepared again.
            if (entry.Idle <= keepSessions) cache.Looks = null;
            cache.Entries.Remove(key);
            counters.Pruned++;
        }
        cache.Deferred = deferWarmup;
        foreach (var key in cache.Entries.Keys) cache.Pending.Enqueue(key);
        if (!deferWarmup) WarmGPUPipelines(device, double.PositiveInfinity);
        RemoveUnusedShaders(cache);
        cache.Dirty = true;
        FlushGPUPipelineCache(device);
        return GetGPUPipelineStats(device);
    }

    /// <summary>
    /// Compile recorded pipelines that a deferred warm-up has not reached yet, on other threads. This call only hands
    /// them over and takes the finished ones, for about <paramref name="budgetMs"/>, so a slow driver does not hold the
    /// frame. With an infinite budget it returns when all are ready. Returns how many remain. Cheap when none do.
    /// </summary>
    public static int WarmGPUPipelines(nint device, double budgetMs)
    {
        var owner = Get<Device>(device);
        var builder = owner.Builder;
        if (owner.Cache is not { } cache || cache.Pending.Count + builder.Warming.Count == 0) return 0;
        var counters = owner.Pipelines;
        bool wait = double.IsPositiveInfinity(budgetMs);
        long start = Stopwatch.GetTimestamp();
        double before = counters.WarmMs;
        int usual = builder.Limit;
        // Nothing else runs while the caller waits, and it builds too.
        if (wait) builder.Allow(Math.Max(usual, Environment.ProcessorCount - 1));
        foreach (var job in builder.Warming.Values.Where(j => j.Done).ToArray()) FinishWarm(owner, cache, job);
        while ((wait || builder.Warming.Count < 4 * builder.Limit) && cache.Pending.TryDequeue(out var key))
        {
            // Pipelines compiled at first use in the meantime, or pruned, need nothing more.
            if (cache.Entries.TryGetValue(key, out var entry) && !cache.Warm.ContainsKey(key) && !cache.Served.Contains(key))
            {
                Pipeline? pipeline = null;
                try { pipeline = FromRecipe(owner, cache, entry.Recipe); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
                if (pipeline == null) Prune(owner, cache, key);
                else
                {
                    var job = new PipelineJob(pipeline, entry.Fragment, entry.Vertex, Layouts(pipeline, entry.Fragment, entry.Vertex)) { Key = key };
                    builder.Warming.Add(key, job);
                    builder.Start(job);
                }
            }
            if (Stopwatch.GetElapsedTime(start).TotalMilliseconds >= budgetMs) break;
        }
        if (wait)
        {
            foreach (var job in builder.Warming.Values.ToArray())
            {
                job.Finish();
                FinishWarm(owner, cache, job);
            }
            builder.Allow(usual);
            // Several threads worked on it, so report what the caller waited.
            counters.WarmMs = before + Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        }
        int left = cache.Pending.Count + builder.Warming.Count;
        if (left == 0) DropSources(cache);
        return left;
    }

    /// <summary>Recorded pipelines that <see cref="WarmGPUPipelines"/> has yet to finish.</summary>
    public static int GetGPUPendingWarmup(nint device)
    {
        var owner = Get<Device>(device);
        return (owner.Cache?.Pending.Count ?? 0) + owner.Builder.Warming.Count;
    }

    private static void FinishWarm(Device device, PipelineCache cache, PipelineJob job)
    {
        device.Builder.Warming.Remove(job.Key!);
        device.Pipelines.WarmMs += job.Ms;
        if (job.Handle == 0) Prune(device, cache, job.Key!);
        else cache.Warm[job.Key!] = job.Handle;
        device.Pipelines.Warmed = cache.Warm.Count;
    }

    private static void Prune(Device device, PipelineCache cache, string key)
    {
        cache.Entries.Remove(key);
        cache.Looks = null;
        device.Pipelines.Pruned++;
        cache.Dirty = true;
    }

    private static void DropSources(PipelineCache cache)
    {
        foreach (var source in cache.Sources.Values) source.Release();
        cache.Sources.Clear();
    }

    // A draw wants a pipeline the deferred warm-up handed over. Finish that one instead of compiling it twice.
    private static void TakeWarm(Device device, PipelineCache cache, string key)
    {
        if (!device.Builder.Warming.TryGetValue(key, out var job)) return;
        long start = Stopwatch.GetTimestamp();
        job.Finish();
        device.Pipelines.CompileMs += Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        FinishWarm(device, cache, job);
    }

    /// <summary>
    /// Whether an earlier session prepared every look of this <paramref name="build"/> of a game and the cache still has
    /// all of their pipelines. They then keep for another session, although nobody may ask for them in this one.
    /// </summary>
    public static bool KnowsGPULooks(nint device, string build)
    {
        if (Get<Device>(device).Cache is not { } cache || cache.Looks != build) return false;
        // Opening the cache made everything a session older. What the last session used, or kept like this, has an age of one.
        foreach (var entry in cache.Entries.Values)
            if (entry.Idle == 1) entry.Idle = 0;
        cache.Dirty = true;
        return true;
    }

    /// <summary>
    /// Remember that every look of this <paramref name="build"/> has been prepared and built, with <paramref name="notes"/>
    /// about the pipelines for <see cref="GetGPULookNotes"/> of the next session.
    /// </summary>
    public static void RememberGPULooks(nint device, string build, Dictionary<string, int[]>? notes = null)
    {
        if (Get<Device>(device).Cache is not { } cache) return;
        cache.Looks = build;
        cache.Notes = notes ?? [];
        cache.Dirty = true;
        FlushGPUPipelineCache(device);
    }

    /// <summary>The notes that came with the looks an earlier session remembered.</summary>
    public static IReadOnlyDictionary<string, int[]> GetGPULookNotes(nint device) =>
        Get<Device>(device).Cache?.Notes ?? (IReadOnlyDictionary<string, int[]>)new Dictionary<string, int[]>();

    /// <summary>A name for what a pipeline draws with, its shaders and state, that is the same in every session. Null without a cache.</summary>
    public static string? GetGPUPipelineRecipe(nint pipeline) =>
        Get<Pipeline>(pipeline).Recipe is { } recipe ? Convert.ToHexString(SHA256.HashData(recipe).AsSpan(0, 16)) : null;

    /// <summary>Write the cache index if pipelines were recorded or used since the last write. Cheap otherwise.</summary>
    public static void FlushGPUPipelineCache(nint device)
    {
        var owner = Get<Device>(device);
        if (owner.Cache is not { Dirty: true } cache) return;
        try
        {
            var buffer = new MemoryStream();
            using (var json = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = true }))
            {
                json.WriteStartObject();
                json.WriteNumber("format", RecipeFormat);
                json.WriteString("driver", cache.Driver);
                if (cache.Looks != null) json.WriteString("looks", cache.Looks);
                if (cache.Notes.Count > 0)
                {
                    json.WriteStartObject("notes");
                    foreach (var (name, values) in cache.Notes)
                    {
                        json.WriteStartArray(name);
                        foreach (int value in values) json.WriteNumberValue(value);
                        json.WriteEndArray();
                    }
                    json.WriteEndObject();
                }
                json.WriteStartArray("entries");
                foreach (var (key, entry) in cache.Entries)
                {
                    json.WriteStartObject();
                    json.WriteString("key", key);
                    json.WriteString("vertexShader", entry.VertexShader);
                    json.WriteString("fragmentShader", entry.FragmentShader);
                    json.WriteNumber("fragment", entry.Fragment);
                    json.WriteNumber("vertex", entry.Vertex);
                    json.WriteNumber("idle", entry.Idle);
                    json.WriteBase64String("recipe", entry.Recipe);
                    json.WriteEndObject();
                }
                json.WriteEndArray();
                json.WriteEndObject();
            }
            WriteAtomic(cache.Index, buffer.ToArray());
            cache.Dirty = false;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            owner.Pipelines.Error = e.Message;
            cache.Dirty = false;
        }
    }

    /// <summary>
    /// Whether the commands recorded since the last call left out draws because a browser page was still compiling
    /// their pipelines. Such a frame is incomplete and should not be shown. Always false on the desktop, which
    /// compiles a pipeline where it is first used.
    /// </summary>
    public static bool TakeGPUHeldDraws() => W.IsBrowser && N.Browser.TakeHeldDraws();

    /// <summary>
    /// Pipelines compiled at first use since the device opened, and the time that took, without the cost of
    /// <see cref="GetGPUPipelineStats"/>. The browser compiles on its own threads, so it reports only the time of the calls.
    /// </summary>
    public static (int Compiled, double CompileMs) GetGPUPipelineCompiles(nint device) =>
        Get<Device>(device).Pipelines is var c ? (c.Compiled, c.CompileMs) : default;

    /// <summary>Pipeline creation counters for the device. In the browser they come from the page's cache.</summary>
    public static GPUPipelineStats GetGPUPipelineStats(nint device)
    {
        var owner = Get<Device>(device);
        var c = owner.Pipelines;
        if (W.IsBrowser) return BrowserStats(c);
        return new GPUPipelineStats
        {
            Enabled = owner.Cache != null,
            Directory = owner.Cache?.Directory,
            Invalidated = c.Invalidated,
            Loaded = c.Loaded,
            Pruned = c.Pruned,
            Warmed = c.Warmed,
            WarmMs = c.WarmMs,
            Hits = c.Hits,
            Served = owner.Cache?.Served.Count(owner.Cache.Warm.ContainsKey) ?? 0,
            Pending = (owner.Cache?.Pending.Count ?? 0) + owner.Builder.Warming.Count,
            Deferred = owner.Cache?.Deferred ?? false,
            Compiled = c.Compiled,
            CompileMs = c.CompileMs,
            MaxCompileMs = c.MaxCompileMs,
            SlowCompiles = c.SlowCompiles,
            ModulesReused = c.ModulesReused,
            ModulesCompiled = c.ModulesCompiled,
            Prepared = c.Prepared,
            PreparedMs = c.PreparedMs,
            Entries = owner.Cache?.Entries.Count ?? 0,
            Error = c.Error
        };
    }

    private static GPUPipelineStats BrowserStats(PipelineCounters local)
    {
        using var json = JsonDocument.Parse(N.Browser.PipelineCacheStats());
        var root = json.RootElement;
        int Int(string name) => root.TryGetProperty(name, out var value) ? value.GetInt32() : 0;
        double Number(string name) => root.TryGetProperty(name, out var value) ? value.GetDouble() : 0;
        string? Text(string name) => root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        return new GPUPipelineStats
        {
            Enabled = root.TryGetProperty("enabled", out var enabled) && enabled.GetBoolean(),
            Directory = Text("store"),
            Invalidated = Text("invalidated"),
            Loaded = Int("loaded"),
            Pruned = Int("pruned"),
            Warmed = Int("warmed"),
            WarmMs = Number("warmMs"),
            Hits = Int("hits"),
            Served = Int("served"),
            Pending = Int("pending"),
            Deferred = root.TryGetProperty("deferred", out var deferred) && deferred.GetBoolean(),
            // The browser compiles off the calling thread, so only the page knows which pipelines were new.
            Compiled = Int("compiled"),
            CompileMs = local.CompileMs,
            Prepared = local.Prepared,
            PreparedMs = local.PreparedMs,
            ModulesReused = Int("modulesReused"),
            ModulesCompiled = Int("modulesCompiled"),
            Entries = Int("entries"),
            Error = Text("error")
        };
    }

    private static string ShaderPath(PipelineCache cache, string hash) => Path.Combine(cache.Shaders, hash + ".wgsl");

    private static void Load(PipelineCache cache, PipelineCounters counters)
    {
        if (!File.Exists(cache.Index)) return;
        try
        {
            using var json = JsonDocument.Parse(File.ReadAllBytes(cache.Index));
            var root = json.RootElement;
            if (!root.TryGetProperty("format", out var format) || format.GetInt32() != RecipeFormat)
            {
                counters.Invalidated = "format";
                return;
            }
            if (root.GetProperty("driver").GetString() != cache.Driver)
            {
                counters.Invalidated = "driver";
                return;
            }
            if (root.TryGetProperty("looks", out var looks)) cache.Looks = looks.GetString();
            if (root.TryGetProperty("notes", out var notes))
                foreach (var note in notes.EnumerateObject()) cache.Notes[note.Name] = [.. note.Value.EnumerateArray().Select(v => v.GetInt32())];
            foreach (var item in root.GetProperty("entries").EnumerateArray())
            {
                cache.Entries[item.GetProperty("key").GetString()!] = new CacheEntry
                {
                    VertexShader = item.GetProperty("vertexShader").GetString()!,
                    FragmentShader = item.GetProperty("fragmentShader").GetString()!,
                    Fragment = item.GetProperty("fragment").GetUInt64(),
                    Vertex = item.GetProperty("vertex").GetUInt64(),
                    Idle = item.GetProperty("idle").GetInt32(),
                    Recipe = item.GetProperty("recipe").GetBytesFromBase64()
                };
            }
            counters.Loaded = cache.Entries.Count;
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            cache.Entries.Clear();
            cache.Notes.Clear();
            cache.Looks = null;
            counters.Invalidated = "unreadable";
        }
    }

    // Shader text no remaining entry refers to. Also clears every shader after an invalidation.
    private static void RemoveUnusedShaders(PipelineCache cache)
    {
        var used = new HashSet<string>(cache.Entries.Values.SelectMany(e => new[] { e.VertexShader, e.FragmentShader }));
        foreach (var file in System.IO.Directory.EnumerateFiles(cache.Shaders, "*.wgsl"))
            if (!used.Contains(Path.GetFileNameWithoutExtension(file)))
                try { File.Delete(file); }
                catch (IOException) { }
    }

    private static void WriteAtomic(string path, byte[] data)
    {
        string temporary = $"{path}.{Environment.ProcessId}.tmp";
        File.WriteAllBytes(temporary, data);
        File.Move(temporary, path, overwrite: true);
    }

    private static string Hash(ReadOnlySpan<byte> data) => Convert.ToHexStringLower(SHA256.HashData(data));

    private static string Key(byte[] recipe, ulong fragment, ulong vertex)
    {
        var data = new byte[recipe.Length + 16];
        recipe.CopyTo(data, 0);
        BitConverter.TryWriteBytes(data.AsSpan(recipe.Length), fragment);
        BitConverter.TryWriteBytes(data.AsSpan(recipe.Length + 8), vertex);
        return Hash(data);
    }

    // A shader module for this WGSL, and the time it took. With a cache, identical text shares one module and its text
    // is stored. Builder threads call this too. A module a warm-up loads for a recorded recipe counts as neither new nor reused.
    private static nint Module(Device device, ReadOnlySpan<byte> code, string? hash, out double ms, bool recorded = false)
    {
        ms = 0;
        var cache = device.Cache;
        if (cache != null && hash != null)
            lock (cache.Modules)
                if (cache.Modules.TryGetValue(hash, out var shared))
                {
                    W.ShaderModuleAddRef(shared);
                    if (!recorded) Interlocked.Increment(ref device.Pipelines.ModulesReused);
                    return shared;
                }
        long start = Stopwatch.GetTimestamp();
        nint module = CompileModule(device, code);
        ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        if (module == 0) return 0;
        if (!recorded) Interlocked.Increment(ref device.Pipelines.ModulesCompiled);
        if (cache != null && hash != null)
            lock (cache.Modules)
            {
                // Another thread may have compiled the same text meanwhile.
                if (!cache.Modules.TryAdd(hash, module)) return module;
                W.ShaderModuleAddRef(module);
                StoreText(device, cache, hash, code);
            }
        return module;
    }

    // Keep the shader text that a recipe names. Lock Modules, since builder threads store text too.
    private static void StoreText(Device device, PipelineCache cache, string hash, ReadOnlySpan<byte> code)
    {
        try
        {
            string path = ShaderPath(cache, hash);
            if (!File.Exists(path)) WriteAtomic(path, code.ToArray());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            device.Pipelines.Error = e.Message;
        }
    }

    private static nint CompileModule(Device device, ReadOnlySpan<byte> code)
    {
        fixed (byte* text = code)
        {
            var source = new N.ShaderSourceWGSL
            {
                Chain = new N.ChainedStruct { SType = N.SType.ShaderSourceWGSL },
                Code = W.Text(text, code.Length)
            };
            var descriptor = N.ShaderModuleDescriptor.Init;
            descriptor.NextInChain = &source.Chain;
            return PopScopes(device, PushScopes(device) ? W.DeviceCreateShaderModule(device.Handle, &descriptor) : 0, W.ShaderModuleRelease);
        }
    }

    // The fixed-function state and the shader identities of a pipeline, field by field so padding never enters a key.
    private static byte[]? Recipe(Pipeline pipeline)
    {
        if (pipeline.Vertex.Hash is not { } vertex || pipeline.Fragment.Hash is not { } fragment) return null;
        var buffer = new MemoryStream();
        using (var w = new BinaryWriter(buffer, Encoding.UTF8, leaveOpen: true))
        {
            w.Write(RecipeFormat);
            foreach (var (shader, hash) in new[] { (pipeline.Vertex, vertex), (pipeline.Fragment, fragment) })
            {
                w.Write(hash);
                w.Write(shader.Entry);
                w.Write(shader.Samplers);
                w.Write(shader.Uniforms);
                w.Write(shader.Multisampled);
                // 16 texture slots per stage. Earlier recipes have zeroes in the high half.
                w.Write(shader.Volumes | (shader.DepthArrays << 16));
            }
            var i = pipeline.Info;
            w.Write((int)i.PrimitiveType);
            var r = i.RasterizerState;
            w.Write((int)r.CullMode); w.Write((int)r.FrontFace);
            w.Write(r.DepthBiasConstantFactor); w.Write(r.DepthBiasClamp); w.Write(r.DepthBiasSlopeFactor);
            w.Write(r.EnableDepthBias); w.Write(r.EnableDepthClip);
            w.Write((int)i.MultisampleState.SampleCount);
            w.Write((int)i.DepthStencilState.CompareOp);
            w.Write(i.DepthStencilState.EnableDepthTest); w.Write(i.DepthStencilState.EnableDepthWrite);
            w.Write((int)i.TargetInfo.DepthStencilFormat); w.Write(i.TargetInfo.HasDepthStencilTarget);
            w.Write(pipeline.Buffers.Length);
            foreach (var b in pipeline.Buffers)
            {
                w.Write(b.Slot); w.Write(b.Pitch); w.Write((int)b.InputRate); w.Write(b.InstanceStepRate);
            }
            w.Write(pipeline.Attributes.Length);
            foreach (var a in pipeline.Attributes)
            {
                w.Write(a.Location); w.Write(a.BufferSlot); w.Write((int)a.Format); w.Write(a.Offset);
            }
            w.Write(pipeline.Targets.Length);
            foreach (var t in pipeline.Targets)
            {
                var s = t.BlendState;
                w.Write((int)t.Format);
                w.Write((int)s.SrcColorBlendFactor); w.Write((int)s.DstColorBlendFactor); w.Write((int)s.ColorBlendOp);
                w.Write((int)s.SrcAlphaBlendFactor); w.Write((int)s.DstAlphaBlendFactor); w.Write((int)s.AlphaBlendOp);
                w.Write((byte)s.ColorWriteMask); w.Write(s.EnableBlend); w.Write(s.EnableColorWriteMask);
            }
        }
        return buffer.ToArray();
    }

    // Rebuild the pipeline a recipe describes, on modules compiled from the stored shader text.
    private static Pipeline? FromRecipe(Device device, PipelineCache cache, byte[] recipe)
    {
        using var r = new BinaryReader(new MemoryStream(recipe), Encoding.UTF8);
        if (r.ReadInt32() != RecipeFormat) return null;
        var shaders = new Shader[2];
        for (int s = 0; s < 2; s++)
        {
            string hash = r.ReadString();
            var shader = new Shader
            {
                Hash = hash,
                Entry = r.ReadString(),
                Samplers = r.ReadUInt32(),
                Uniforms = r.ReadUInt32(),
                Multisampled = r.ReadUInt32(),
                Volumes = r.ReadUInt16(),
                DepthArrays = r.ReadUInt16(),
                Stage = s == 0 ? GPUShaderStage.Vertex : GPUShaderStage.Fragment
            };
            // Entries share most of their shaders, so read each file once.
            if (!cache.Sources.TryGetValue(hash, out var source))
            {
                byte[] code = File.ReadAllBytes(ShaderPath(cache, hash));
                if (Hash(code) != hash) return null;
                cache.Sources.Add(hash, source = new(code, hash) { Recorded = true });
            }
            shader.Source = source;
            shaders[s] = shader;
        }
        var info = new GPUGraphicsPipelineCreateInfo { PrimitiveType = (GPUPrimitiveType)r.ReadInt32() };
        info.RasterizerState = new GPURasterizerState
        {
            CullMode = (GPUCullMode)r.ReadInt32(), FrontFace = (GPUFrontFace)r.ReadInt32(),
            DepthBiasConstantFactor = r.ReadSingle(), DepthBiasClamp = r.ReadSingle(), DepthBiasSlopeFactor = r.ReadSingle(),
            EnableDepthBias = r.ReadBoolean(), EnableDepthClip = r.ReadBoolean()
        };
        info.MultisampleState = new GPUMultisampleState { SampleCount = (GPUSampleCount)r.ReadInt32() };
        info.DepthStencilState = new GPUDepthStencilState
        {
            CompareOp = (GPUCompareOp)r.ReadInt32(), EnableDepthTest = r.ReadBoolean(), EnableDepthWrite = r.ReadBoolean()
        };
        info.TargetInfo = new GPUGraphicsPipelineTargetInfo
        {
            DepthStencilFormat = (GPUTextureFormat)r.ReadInt32(), HasDepthStencilTarget = r.ReadBoolean()
        };
        var buffers = new GPUVertexBufferDescription[r.ReadInt32()];
        for (int i = 0; i < buffers.Length; i++)
            buffers[i] = new GPUVertexBufferDescription
            {
                Slot = r.ReadUInt32(), Pitch = r.ReadUInt32(), InputRate = (GPUVertexInputRate)r.ReadInt32(), InstanceStepRate = r.ReadUInt32()
            };
        var attributes = new GPUVertexAttribute[r.ReadInt32()];
        for (int i = 0; i < attributes.Length; i++)
            attributes[i] = new GPUVertexAttribute
            {
                Location = r.ReadUInt32(), BufferSlot = r.ReadUInt32(), Format = (GPUVertexElementFormat)r.ReadInt32(), Offset = r.ReadUInt32()
            };
        var targets = new GPUColorTargetDescription[r.ReadInt32()];
        for (int i = 0; i < targets.Length; i++)
        {
            targets[i].Format = (GPUTextureFormat)r.ReadInt32();
            targets[i].BlendState = new GPUColorTargetBlendState
            {
                SrcColorBlendFactor = (GPUBlendFactor)r.ReadInt32(), DstColorBlendFactor = (GPUBlendFactor)r.ReadInt32(),
                ColorBlendOp = (GPUBlendOp)r.ReadInt32(), SrcAlphaBlendFactor = (GPUBlendFactor)r.ReadInt32(),
                DstAlphaBlendFactor = (GPUBlendFactor)r.ReadInt32(), AlphaBlendOp = (GPUBlendOp)r.ReadInt32(),
                ColorWriteMask = (GPUColorComponentFlags)r.ReadByte(), EnableBlend = r.ReadBoolean(), EnableColorWriteMask = r.ReadBoolean()
            };
        }
        var pipeline = new Pipeline
        {
            Device = device, Vertex = shaders[0], Fragment = shaders[1], Info = info,
            Buffers = buffers, Attributes = attributes, Targets = targets, Recipe = recipe
        };
        pipeline.VertexUniforms = UniformLayout(device, N.ShaderStage.Vertex, (int)shaders[0].Uniforms);
        pipeline.FragmentUniforms = UniformLayout(device, N.ShaderStage.Fragment, (int)shaders[1].Uniforms);
        return pipeline;
    }

    // The variant for these signatures: from the warm cache, or compiled now and recorded.
    private static Variant? Obtain(Pipeline pipeline, ulong fragmentSignature, ulong vertexSignature)
    {
        var device = pipeline.Device;
        var cache = device.Cache;
        string? key = cache != null && pipeline.Recipe != null ? Key(pipeline.Recipe, fragmentSignature, vertexSignature) : null;
        if (key != null) TakeWarm(device, cache!, key);
        if (key != null && cache!.Warm.TryGetValue(key, out var warm))
        {
            var (vertexTextures, fragmentTextures, _) = Layouts(pipeline, fragmentSignature, vertexSignature);
            W.RenderPipelineAddRef(warm);
            device.Pipelines.Hits++;
            cache.Served.Add(key);
            if (cache.Entries.TryGetValue(key, out var used) && used.Idle != 0)
            {
                used.Idle = 0;
                cache.Dirty = true;
            }
            return new Variant { Handle = warm, VertexTextures = vertexTextures, FragmentTextures = fragmentTextures };
        }
        var (vertexLayout, fragmentLayout, layout) = Layouts(pipeline, fragmentSignature, vertexSignature);
        double fragmentMs = 0;
        nint vertexModule = LoadVertexModule(pipeline, LayoutOf(vertexSignature), out double vertexMs);
        nint fragmentModule = vertexModule == 0 ? 0 : LoadModule(device, pipeline.Fragment, out fragmentMs);
        long start = Stopwatch.GetTimestamp();
        nint handle = fragmentModule == 0 ? 0 : Compile(pipeline, layout, LayoutOf(vertexSignature), vertexModule, fragmentModule);
        double ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        if (vertexModule != 0) W.ShaderModuleRelease(vertexModule);
        if (fragmentModule != 0) W.ShaderModuleRelease(fragmentModule);
        double modules = vertexMs + fragmentMs;
        device.Pipelines.CompileMs += modules;
        if (handle == 0) return null;
        CountFirstUse(device.Pipelines, ms);
        Record(pipeline, fragmentSignature, vertexSignature, ms + modules, prepared: false);
        return new Variant { Handle = handle, VertexTextures = vertexLayout, FragmentTextures = fragmentLayout,
            BuildNumber = device.Pipelines.Builds.Count };
    }

    private static void CountFirstUse(PipelineCounters counters, double ms)
    {
        counters.Compiled++;
        counters.CompileMs += ms;
        counters.MaxCompileMs = Math.Max(counters.MaxCompileMs, ms);
        if (ms > SlowCompileMs) counters.SlowCompiles++;
    }

    // Report a pipeline this run compiled and remember its recipe for the next one.
    private static void Record(Pipeline pipeline, ulong fragmentSignature, ulong vertexSignature, double ms, bool prepared)
    {
        pipeline.Device.Pipelines.Builds.Add(new(pipeline.Info.Name ?? "unnamed", ms, prepared)
        {
            FragmentSignature = fragmentSignature, VertexSignature = vertexSignature
        });
        if (pipeline.Device.Cache is not { } cache || pipeline.Recipe == null) return;
        string key = Key(pipeline.Recipe, fragmentSignature, vertexSignature);
        // A deferred warm-up skips a recipe compiled here.
        cache.Served.Add(key);
        cache.Entries[key] = new CacheEntry
        {
            VertexShader = pipeline.Vertex.Hash!, FragmentShader = pipeline.Fragment.Hash!,
            Recipe = pipeline.Recipe, Fragment = fragmentSignature, Vertex = vertexSignature
        };
        cache.Dirty = true;
    }

    private static void CloseCache(Device device)
    {
        if (device.Cache is not { } cache) return;
        foreach (var handle in cache.Warm.Values) W.RenderPipelineRelease(handle);
        DropSources(cache);
        foreach (var module in cache.Modules.Values) W.ShaderModuleRelease(module);
        cache.Warm.Clear();
        cache.Modules.Clear();
        device.Cache = null;
    }
}
