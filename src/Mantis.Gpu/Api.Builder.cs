using System.Diagnostics;
using N = Mantis.Gpu.Native;
using W = Mantis.Gpu.Native.Gpu;

namespace Mantis.Gpu;

// Compiling pipelines off the calling thread. One pipeline can keep a driver busy for seconds, so checking a budget
// between two of them does not keep a window alive. A job holds everything one compile reads. Threads run jobs and
// nothing else: the device's tables, its cache and its counters stay with the thread that draws, which also takes the
// results. wgpu creates modules and pipelines from any thread, and its error scopes belong to the thread that opened them.
// Browsers compile in the background themselves, so there a job runs where it is made.
public static unsafe partial class Api
{
    // WGSL text whose module is compiled when the first pipeline needs it. Every shader and job that names it owns it.
    private sealed class ShaderSource(Func<byte[]> code, string? hash)
    {
        public ShaderSource(byte[] code, string? hash) : this(() => code, hash) { }

        private Func<byte[]>? _code = code;
        private int _owners = 1;
        private nint _module;
        // Leave it out of the module counts.
        public bool Recorded { get; init; }

        public void AddRef() => Interlocked.Increment(ref _owners);

        public void Release()
        {
            if (Interlocked.Decrement(ref _owners) == 0 && _module != 0) W.ShaderModuleRelease(_module);
        }

        // The caller owns the reference it gets. Threads that ask at the same time wait for one compile.
        public nint Load(Device device, out double ms)
        {
            ms = 0;
            lock (this)
            {
                if (_module == 0) _module = Module(device, _code!(), hash, out ms, Recorded);
                if (_module != 0)
                {
                    // Nothing reads the text again, and that of a large game takes tens of megabytes.
                    _code = null;
                    W.ShaderModuleAddRef(_module);
                }
                return _module;
            }
        }
    }

    private static void AddModuleRef(Shader shader)
    {
        if (shader.Source != null) shader.Source.AddRef();
        else W.ShaderModuleAddRef(shader.Module);
    }

    private static void ReleaseModule(Shader shader)
    {
        if (shader.Source != null) shader.Source.Release();
        else W.ShaderModuleRelease(shader.Module);
    }

    // The shader's module with a reference for the caller, or 0 when it does not compile.
    private static nint LoadModule(Device device, Shader shader, out double ms)
    {
        ms = 0;
        if (shader.Source != null) return shader.Source.Load(device, out ms);
        W.ShaderModuleAddRef(shader.Module);
        return shader.Module;
    }

    private sealed class PipelineJob
    {
        public readonly Pipeline Pipeline;
        public readonly ulong Fragment, Vertex;
        public readonly (nint VertexTextures, nint FragmentTextures, nint Layout) Layouts;
        // The cache entry a warm-up compiles.
        public string? Key { get; init; }
        // Read these once Done is true.
        public nint Handle;
        public double Ms;
        public string? Error;
        // Only the drawing thread uses it.
        public bool Hurried;
        private int _claimed;
        private volatile bool _done;
        public bool Done => _done;

        public PipelineJob(Pipeline pipeline, ulong fragment, ulong vertex, (nint, nint, nint) layouts)
        {
            (Pipeline, Fragment, Vertex, Layouts) = (pipeline, fragment, vertex, layouts);
            // The pipeline may be released before a thread gets here.
            AddModuleRef(pipeline.Vertex);
            AddModuleRef(pipeline.Fragment);
        }

        // Compile it, unless another thread took it first.
        public void Run()
        {
            if (Interlocked.Exchange(ref _claimed, 1) != 0) return;
            nint vertex = 0, fragment = 0;
            try
            {
                long start = Stopwatch.GetTimestamp();
                vertex = LoadVertexModule(Pipeline, Vertex, out _);
                if (vertex != 0) fragment = LoadModule(Pipeline.Device, Pipeline.Fragment, out _);
                if (fragment != 0) Handle = Compile(Pipeline, Layouts.Layout, Vertex, vertex, fragment);
                Ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                if (Handle == 0) Error = GetError();
            }
            catch (Exception e) { Error = e.Message; }
            Complete(vertex, fragment);
        }

        // Compile it here, or wait for the thread that is at it.
        public void Finish()
        {
            Run();
            if (_done || OperatingSystem.IsBrowser()) return;
            lock (this)
                while (!_done) Monitor.Wait(this);
        }

        // Leave it out if no thread began it.
        public void Cancel()
        {
            if (Interlocked.Exchange(ref _claimed, 1) == 0) Complete(0, 0);
        }

        private void Complete(nint vertex, nint fragment)
        {
            if (vertex != 0) W.ShaderModuleRelease(vertex);
            if (fragment != 0) W.ShaderModuleRelease(fragment);
            ReleaseModule(Pipeline.Vertex);
            ReleaseModule(Pipeline.Fragment);
            lock (this)
            {
                _done = true;
                if (!OperatingSystem.IsBrowser()) Monitor.PulseAll(this);
            }
        }
    }

    private sealed class PipelineBuilder
    {
        // Leave half of the machine to the game and the driver's own threads.
        public static readonly int Default = Math.Clamp(Environment.ProcessorCount / 2, 1, 4);
        // How many threads may build at once. Only the drawing thread changes it.
        public int Limit { get; private set; } = Default;
        // Jobs whose results the drawing thread has not taken yet. Only that thread uses these.
        public readonly Dictionary<string, PipelineJob> Warming = [];
        public readonly Dictionary<(Pipeline, ulong, ulong), PipelineJob> Planned = [];
        public readonly List<(Pipeline, ulong, ulong)> Delayed = [];
        // What a look or a draw asked for goes before the rest of a warm-up, which may be a hundred others.
        private readonly Queue<PipelineJob> _first = [], _jobs = [];
        private int _threads;

        public void Start(PipelineJob job, bool first = false)
        {
            if (OperatingSystem.IsBrowser()) return;
            lock (_jobs)
            {
                (first ? _first : _jobs).Enqueue(job);
                if (_threads >= Limit) return;
                _threads++;
            }
            Begin();
        }

        // Put a job that waits in front. Whoever comes to it a second time leaves it.
        public void Hurry(PipelineJob job)
        {
            if (job.Hurried) return;
            job.Hurried = true;
            lock (_jobs) _first.Enqueue(job);
        }

        // More threads join waiting jobs at once. With fewer, a thread leaves after the job it is at.
        public void Allow(int threads)
        {
            int more;
            lock (_jobs)
            {
                Limit = threads;
                more = Math.Clamp(Limit - _threads, 0, _first.Count + _jobs.Count);
                _threads += more;
            }
            for (int i = 0; i < more; i++) Begin();
        }

        private void Begin() =>
            new Thread(Work) { IsBackground = true, Name = "Mantis pipelines", Priority = ThreadPriority.BelowNormal }.Start();

        // A thread ends with the queue, so an idle game keeps none.
        private void Work()
        {
            while (true)
            {
                PipelineJob? job;
                lock (_jobs)
                    if (_threads > Limit || !_first.TryDequeue(out job) && !_jobs.TryDequeue(out job))
                    {
                        _threads--;
                        return;
                    }
                job.Run();
            }
        }

        // Before the device goes: drop what no thread began and wait for the rest.
        public void Close()
        {
            var jobs = Warming.Values.Concat(Planned.Values).ToArray();
            foreach (var job in jobs) job.Cancel();
            foreach (var job in jobs)
            {
                job.Finish();
                if (job.Handle != 0) W.RenderPipelineRelease(job.Handle);
            }
            Warming.Clear();
            Planned.Clear();
        }
    }
}
