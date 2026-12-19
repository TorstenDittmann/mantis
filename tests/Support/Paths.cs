namespace Mantis.TestSupport;

public static class Paths
{
    /// <summary>The absolute path with every symbolic link resolved, like Python's Path.resolve.</summary>
    public static string Real(string path)
    {
        var full = Path.GetFullPath(path);
        var root = Path.GetPathRoot(full)!;
        var current = root;
        foreach (var part in full[root.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            var next = Path.Combine(current, part);
            FileSystemInfo info = Directory.Exists(next) ? new DirectoryInfo(next) : new FileInfo(next);
            current = info.LinkTarget is null ? next : Real(Path.Combine(current, info.LinkTarget));
        }
        return current;
    }
}
