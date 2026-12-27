using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

namespace MantisProject;

/// <summary>
/// Makes things beside the game: houses, bodies, whole places. Always use this instead of <c>Task.Run</c> and <c>Parallel.For</c>. Those take every processor for as long as there is something
/// to make, and then the picture itself has to wait. Here some processors stay free. A browser has no second thread: there <see cref="Run"/> must not be called.
/// A job must not wait for another job.
/// </summary>
internal static class Backstage
{
    // Whoever asks for a single picture waits for everything, so all processors help then.
    private static readonly int Few = Show.Still ? Environment.ProcessorCount : Math.Clamp((Environment.ProcessorCount - 2) / 2, 1, 4);
    private static int Hands => Everybody ? Environment.ProcessorCount : Few;
    /// <summary>Behind the loading bar nobody plays, so all processors help.</summary>
    public static bool Everybody { get; set; }
    private static readonly ConcurrentQueue<Action> Soon = [], Later = []; private static readonly SemaphoreSlim Work = new(0);
    [ThreadStatic] private static bool _mine; private static int _hired;

    /// <summary>One has just been put somewhere else, by a saved game or a road one did not walk. Then the picture waits for what stands close by. Whoever walks there on foot never waits.</summary>
    public static bool Sudden { get; private set; } = true; private static int _pictures;
    public static void Look(bool jumped) { _pictures = jumped ? 0 : _pictures + 1; Sudden = _pictures < 4; }

    /// <summary>How long each file had something made here, for Art/journey.cs. Null as long as nobody asks.</summary>
    public static ConcurrentDictionary<string, double>? Took;

    /// <summary>One job. What is about to come into the picture goes before what is <paramref name="later"/>.</summary>
    public static Task Run(Action make, bool later = false, [CallerFilePath] string from = "") => Parts([make], later, from);

    public static Task<T> Run<T>(Func<T> make, bool later = false, [CallerFilePath] string from = "")
    {
        var done = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        Parts([() => { try { done.SetResult(make()); } catch (Exception e) { done.SetException(e); } }], later, from); return done.Task;
    }

    /// <summary>One job in several parts. Between two of them others get their turn.</summary>
    public static Task Parts(IEnumerable<Action> parts, bool later = true, [CallerFilePath] string from = "")
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); var rest = parts.GetEnumerator(); Next(); return done.Task;
        void Next()
        {
            (later ? Later : Soon).Enqueue(() =>
            {
                long began = System.Diagnostics.Stopwatch.GetTimestamp();
                try { if (!rest.MoveNext()) { rest.Dispose(); done.SetResult(); return; } rest.Current(); } catch (Exception e) { done.SetException(e); return; }
                double ms = System.Diagnostics.Stopwatch.GetElapsedTime(began).TotalMilliseconds; Took?.AddOrUpdate(Path.GetFileNameWithoutExtension(from), ms, (_, all) => all + ms); Next();
            });
            Hire(); Work.Release();
        }
    }

    /// <summary>Like <c>Parallel.For</c>, but inside a job it stays on its own thread.</summary>
    public static void For(int from, int to, Action<int> one) { if (_mine && !Show.Still) for (int i = from; i < to; i++) one(i); else Parallel.For(from, to, one); }
    public static void ForEach<T>(IEnumerable<T> all, Action<T> one) { if (_mine && !Show.Still) foreach (var it in all) one(it); else Parallel.ForEach(all, one); }

    private static void Hire()
    {
        if (Volatile.Read(ref _hired) >= Hands) return; if (Interlocked.Increment(ref _hired) > Hands) { Interlocked.Decrement(ref _hired); return; }
        new Thread(() => { _mine = true; while (true) { Work.Wait(); if (Soon.TryDequeue(out var job) || Later.TryDequeue(out job)) job(); if (Volatile.Read(ref _hired) > Hands) { if (Interlocked.Decrement(ref _hired) >= Hands) return; Interlocked.Increment(ref _hired); } } }) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "beside", }.Start();
    }
}
