using W = Mantis.Gpu.Native.Gpu;

namespace Mantis.Gpu;

public static unsafe partial class Api
{
    /// <summary>
    /// Finishes, submits and presents window frames on its own thread, so the next frame can be recorded meanwhile. It
    /// holds one frame at a time: acquiring the next window image, or submitting anything else, waits for it first.
    /// </summary>
    private sealed class Submitter : IDisposable
    {
        private readonly SemaphoreSlim _work = new(0), _done = new(0);
        private readonly Thread _thread;
        private CommandBuffer? _frame;
        private bool _pending;
        private volatile bool _closed;
        private Exception? _failure;

        public Submitter()
        {
            _thread = new Thread(Run) { IsBackground = true, Name = "Mantis submit" };
            _thread.Start();
        }

        public void Take(CommandBuffer frame)
        {
            Drain();
            _frame = frame;
            _pending = true;
            _work.Release();
        }

        public void Drain()
        {
            if (!_pending) return;
            _done.Wait();
            _pending = false;
            if (_failure is { } failure)
            {
                _failure = null;
                throw new InvalidOperationException("The submit thread failed.", failure);
            }
        }

        private void Run()
        {
            while (true)
            {
                _work.Wait();
                if (_closed) return;
                try { FinishAndPresent(_frame!, out _); }
                catch (Exception e) { _failure = e; }
                _frame = null;
                _done.Release();
            }
        }

        public void Dispose()
        {
            Drain();
            _closed = true;
            _work.Release();
            _thread.Join();
        }
    }

    // macOS paces window frames by their submission and presents on the main thread.
    private static readonly bool SubmitThread = !W.IsBrowser && !OperatingSystem.IsMacOS() &&
        Environment.GetEnvironmentVariable("MANTIS_SUBMIT_THREAD") == "1";

    // Wait until the frame on the submit thread is submitted and presented.
    private static void Drain(Device device) => device.Submitter?.Drain();

    private static bool FinishAndPresent(CommandBuffer commands, out long presentTicks)
    {
        presentTicks = 0;
        bool ok = Finish(commands, submit: true);
        foreach (var (window, texture) in commands.Presents)
        {
            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            if (ok) W.SurfacePresent(window.Surface);
            presentTicks += System.Diagnostics.Stopwatch.GetTimestamp() - start;
            ReleaseTexture(texture);
        }
        foreach (var handle in commands.PresentHandles) Free(handle);
        return ok;
    }
}
