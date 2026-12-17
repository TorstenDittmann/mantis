using System.Security.Cryptography;
using System.Text;

namespace Mantis.Cli;

/// <summary>
/// A packaged tool owns a read-only SDK. Each game builds its own copy below obj so
/// MSBuild never writes in the NuGet cache or disrupts builds in other projects.
/// </summary>
internal static class InstalledSdk
{
    public static readonly string Source = Path.Combine(AppContext.BaseDirectory, "sdk");

    public static string Prepare(string game)
    {
        string parent = Path.Combine(game, "obj", "mantis");
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var files = new List<(string Name, byte[] Bytes)>();
        foreach (string path in Directory.EnumerateFiles(Source, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            string name = Path.GetRelativePath(Source, path);
            byte[] bytes = File.ReadAllBytes(path);
            digest.AppendData(Encoding.UTF8.GetBytes(name.Replace('\\', '/') + "\0"));
            digest.AppendData(SHA256.HashData(bytes));
            files.Add((name, bytes));
        }
        string destination = Path.Combine(parent, "sdk-" + Convert.ToHexStringLower(digest.GetHashAndReset())[..20]);
        if (Directory.Exists(destination)) return destination;
        string stage = Path.Combine(parent, ".sdk-" + Guid.NewGuid().ToString("N"));
        try
        {
            foreach (var (name, bytes) in files)
            {
                string file = Path.Combine(stage, name);
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                File.WriteAllBytes(file, bytes);
            }
            try { Directory.Move(stage, destination); }
            catch (IOException) when (Directory.Exists(destination)) { } // Another host just installed the same SDK.
        }
        finally
        {
            if (Directory.Exists(stage)) Directory.Delete(stage, true);
        }
        return destination;
    }
}
