using System.Diagnostics;

namespace Mantis.Cli;

/// <summary>Serialize CLI and MCP work that shares a project's generated hosts and build outputs.</summary>
internal static class ProjectLease
{
    internal static IDisposable Acquire(string project, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        string folder = Directory.CreateDirectory(Path.Combine(project, "obj", "mantis")).FullName;
        string path = Path.Combine(folder, "project.lock");
        var timer = Stopwatch.StartNew();
        while (true)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                // Leave the file in place. Unlinking it could let a third caller lock a different inode.
                return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException ex) when (IsContention(ex))
            {
                long remaining = 180_000 - timer.ElapsedMilliseconds;
                if (remaining <= 0)
                    throw new IOException($"Timed out after 180 seconds waiting for exclusive access to '{project}'.", ex);
                token.WaitHandle.WaitOne((int)Math.Min(remaining, 50));
            }
        }
    }

    // Windows sharing/lock violations and Unix EWOULDBLOCK (Linux or BSD/macOS).
    // Propagate disk, permission and path failures immediately.
    private static bool IsContention(IOException ex) => OperatingSystem.IsWindows()
        ? (ex.HResult & 0xffff) is 32 or 33
        : ex.HResult is 11 or 35;
}
