namespace MantisProject;

/// <summary>
/// Work that a picture can do without for a while or that is worth sharing between threads.
/// A browser has a single thread, on which nobody can wait for another, so there everything is done at once.
/// </summary>
internal static class Work
{
    /// <summary>Is there only one thread? With MAD_ALONE=1 a desktop behaves like a browser, to measure how long the steps are.</summary>
    public static bool Alone { get; } = OperatingSystem.IsBrowser() || Environment.GetEnvironmentVariable("MAD_ALONE") == "1";
    /// <summary>Must the game do with the 2 GB of a page? With MAD_LIGHT=1 a desktop shows what a browser shows.</summary>
    public static bool Light { get; } = OperatingSystem.IsBrowser() || Environment.GetEnvironmentVariable("MAD_LIGHT") != null;
    public static Task<T> Run<T>(Func<T> make) => Alone ? Task.FromResult(make()) : Task.Run(make);
    /// <summary>
    /// The same for hundreds of things that nobody waits for, like the land far below a plane or walls with fewer triangles. Half of the threads make them one
    /// after the other, and the rest stays free for what a picture does wait for. In one queue for all, the snow of a place stood behind two thousand far walls.
    /// </summary>
    public static Task<T> Later<T>(Func<T> make)
    {
        if (Alone) return Task.FromResult(make()); var task = new Task<T>(make); s_later.Enqueue(task); if (Enters()) ThreadPool.UnsafeQueueUserWorkItem(static _ => Drain(), null); return task;
    }
    private static readonly System.Collections.Concurrent.ConcurrentQueue<Task> s_later = new(); private static int s_busy; private static readonly int s_few = Math.Max(1, Environment.ProcessorCount / 2);
    private static bool Enters() { if (Interlocked.Increment(ref s_busy) <= s_few) return true; Interlocked.Decrement(ref s_busy); return false; }
    // Whoever leaves looks once more, because something may have come while he was counted among the busy ones.
    private static void Drain() { do { while (s_later.TryDequeue(out var task)) task.RunSynchronously(); Interlocked.Decrement(ref s_busy); } while (!s_later.IsEmpty && Enters()); }
    /// <summary>Make one thing of each, in the same order.</summary>
    public static To[] Each<From, To>(IReadOnlyList<From> all, Func<From, To> make) => Alone ? [.. all.Select(make)] : [.. all.AsParallel().AsOrdered().Select(make)];
    /// <summary>The same for a loader: with one thread it yields after each thing, else while the others work. It yields how much is done, from 0 to 1.</summary>
    public static IEnumerable<float> Steps<From, To>(IReadOnlyList<From> all, Func<From, To> make, To[] made)
    {
        if (Alone) { for (int i = 0; i < all.Count; i++) { made[i] = make(all[i]); yield return (i + 1f) / all.Count; } yield break; }
        var work = Task.Run(() => Each(all, make)); while (!work.IsCompleted) { work.Wait(20); yield return .5f; } work.Result.CopyTo(made, 0); yield return 1;
    }
    /// <summary>
    /// The same for things that are large before somebody has taken them: each one is handed on in its order and then forgotten, so that only a few lie in the
    /// memory at once. Whoever takes a mesh says <see cref="Stock.Drawn(Mantis.Rendering.Mesh)"/> right away.
    /// </summary>
    public static IEnumerable<float> Stream<From, To>(IReadOnlyList<From> all, Func<From, To> make, Action<int, To> take)
    {
        if (Alone) { for (int i = 0; i < all.Count; i++) { take(i, make(all[i])); yield return (i + 1f) / all.Count; } yield break; }
        int some = 4 * Environment.ProcessorCount; for (int from = 0; from < all.Count; from += some)
        {
            From[] few = [.. all.Skip(from).Take(some)]; var made = new To[few.Length]; foreach (float done in Steps(few, make, made)) yield return (from + done * few.Length) / all.Count;
            for (int i = 0; i < made.Length; i++) take(from + i, made[i]);
        }
    }
}
