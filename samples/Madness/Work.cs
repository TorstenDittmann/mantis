namespace MantisProject;

/// <summary>
/// Work that a picture can do without for a while or that is worth sharing between threads.
/// A browser has a single thread, on which nobody can wait for another, so there everything is done at once.
/// </summary>
internal static class Work
{
    public static Task<T> Run<T>(Func<T> make) => OperatingSystem.IsBrowser() ? Task.FromResult(make()) : Task.Run(make);
    /// <summary>Make one thing of each, in the same order.</summary>
    public static To[] Each<From, To>(IReadOnlyList<From> all, Func<From, To> make) => OperatingSystem.IsBrowser() ? [.. all.Select(make)] : [.. all.AsParallel().AsOrdered().Select(make)];
}
