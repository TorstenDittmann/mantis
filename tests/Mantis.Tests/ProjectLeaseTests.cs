using Mantis.Cli;
using Xunit;

namespace Mantis.Tests;

public sealed class ProjectLeaseTests
{
    [Fact]
    public void ContentionIsCancellableAndReleasePreservesTheLockFile()
    {
        var project = Directory.CreateTempSubdirectory("mantis-lease-");
        try
        {
            string file = Path.Combine(project.FullName, "obj", "mantis", "project.lock");
            using (ProjectLease.Acquire(project.FullName, CancellationToken.None))
            {
                using var other = ProjectLease.Acquire(project.CreateSubdirectory("other").FullName, CancellationToken.None);
                Assert.Throws<IOException>(() => File.Open(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None));
                using var timeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(150));
                var ex = Assert.Throws<OperationCanceledException>(() =>
                    ProjectLease.Acquire(Path.Combine(project.FullName, "."), timeout.Token));
                Assert.Equal(timeout.Token, ex.CancellationToken);
            }
            Assert.True(File.Exists(file));
            using var next = ProjectLease.Acquire(project.FullName, CancellationToken.None);
        }
        finally { project.Delete(recursive: true); }
    }

    [Fact]
    public void PreCancelledRequestCreatesNoOutputs()
    {
        var project = Directory.CreateTempSubdirectory("mantis-lease-");
        try
        {
            Assert.Throws<OperationCanceledException>(() =>
                ProjectLease.Acquire(project.FullName, new CancellationToken(canceled: true)));
            Assert.Empty(project.EnumerateFileSystemInfos());
        }
        finally { project.Delete(recursive: true); }
    }
}
