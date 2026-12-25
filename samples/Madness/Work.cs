namespace MantisProject;

/// <summary>
/// Work that a picture can do without for a while or that is worth sharing between threads.
/// A browser has a single thread, on which nobody can wait for another, so there everything is done at once.
/// </summary>
internal static class Work
{
    /// <summary>Is there only one thread? With MAD_ALONE=1 a desktop behaves like a browser, to measure how long the steps are.</summary>
    public static bool Alone { get; } = OperatingSystem.IsBrowser() || Environment.GetEnvironmentVariable("MAD_ALONE") == "1";
    public static Task<T> Run<T>(Func<T> make) => Alone ? Task.FromResult(make()) : Task.Run(make);
    /// <summary>Make one thing of each, in the same order.</summary>
    public static To[] Each<From, To>(IReadOnlyList<From> all, Func<From, To> make) => Alone ? [.. all.Select(make)] : [.. all.AsParallel().AsOrdered().Select(make)];
    /// <summary>The same for a loader: with one thread it yields after each thing, else while the others work. It yields how much is done, from 0 to 1.</summary>
    public static IEnumerable<float> Steps<From, To>(IReadOnlyList<From> all, Func<From, To> make, To[] made)
    {
        if (Alone) { for (int i = 0; i < all.Count; i++) { made[i] = make(all[i]); yield return (i + 1f) / all.Count; } yield break; }
        var work = Task.Run(() => Each(all, make)); while (!work.IsCompleted) { work.Wait(20); yield return .5f; } work.Result.CopyTo(made, 0); yield return 1;
    }
}
