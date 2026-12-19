using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace Mantis.Cli;

/// <summary>Optional offline Sculta-Pipe compiler. Only the GLB crosses into the game.</summary>
internal sealed class Sculta
{
    // Recheck the Pipe import vocabulary and string/comment rules before accepting a new version.
    internal const string RequiredVersion = "0.4.7";
    private const string Setup = "Set MANTIS_SCULTA to an absolute path outside the game project " +
        "to the Sculta " + RequiredVersion + " executable or sculta-3d/bin/sculta.mjs.";
    private readonly string _executable;
    private readonly string? _module;
    internal string Version => RequiredVersion;

    private Sculta(string executable, string? module) => (_executable, _module) = (executable, module);

    internal static Sculta Resolve(CancellationToken token, string? project = null)
    {
        token.ThrowIfCancellationRequested();
        string path = TrustedPath(Environment.GetEnvironmentVariable("MANTIS_SCULTA"));
        string? module = null;
        if (path.EndsWith(".mjs", StringComparison.OrdinalIgnoreCase))
        {
            module = path;
            // Prefer Bun, the repository's JavaScript runtime, and accept Node.js where Bun is absent.
            string suffix = OperatingSystem.IsWindows() ? ".exe" : "";
            var entries = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator)
                .Where(Path.IsPathFullyQualified).ToArray();
            string? found = new[] { "bun", "node" }
                .SelectMany(runtime => entries.Select(p => Path.Combine(p, runtime + suffix)))
                .FirstOrDefault(File.Exists);
            if (found == null) throw new InvalidDataException("Sculta's .mjs launcher requires Bun or Node.js 18+ on PATH.");
            path = TrustedPath(found);
        }
        if (OperatingSystem.IsWindows() ? !path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            : path.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".bat", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(Setup);
        var compiler = new Sculta(path, module);
        compiler.Run(null, token);
        return compiler;

        string TrustedPath(string? file)
        {
            if (string.IsNullOrWhiteSpace(file) || !Path.IsPathFullyQualified(file) || !File.Exists(file))
                throw new InvalidDataException(Setup);
            string resolved = File.ResolveLinkTarget(file, true)?.FullName ?? Path.GetFullPath(file);
            if (project != null && (InProject(file) || InProject(resolved))) throw new InvalidDataException(Setup);
            return resolved;
        }

        bool InProject(string file)
        {
            string relative = Path.GetRelativePath(project!, file);
            return !Path.IsPathRooted(relative) && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
        }
    }

    internal byte[] Compile(byte[] source, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return Run(ValidateSource(source), token);
    }

    internal static ReadOnlyMemory<byte> ValidateSource(byte[] source)
    {
        if (source.Length is 0 or > 1024 * 1024)
            throw new InvalidDataException("Expected a nonempty Sculta-Pipe source of at most 1 MiB.");
        var bytes = source.AsMemory(source.AsSpan().StartsWith(Encoding.UTF8.Preamble) ? 3 : 0);
        string text;
        try { text = new UTF8Encoding(false, true).GetString(bytes.Span); }
        catch (DecoderFallbackException) { throw new InvalidDataException("Sculta-Pipe source must be UTF-8."); }
        if (string.IsNullOrWhiteSpace(text) || text.Contains('\0'))
            throw new InvalidDataException("Expected nonempty Sculta-Pipe text without NUL characters.");

        // Pipe uses # comments, literal single/double quotes and ASCII identifiers.
        // Check identifiers independently of whitespace, continuations and nested expressions.
        for (int i = 0; i < text.Length;)
        {
            char c = text[i++];
            if (c is '#' or '\'' or '"')
            {
                int end = text.IndexOf(c == '#' ? '\n' : c, i);
                if (end < 0) break;
                i = end + 1;
            }
            else if (char.IsAsciiLetter(c) || c == '_')
            {
                int start = i - 1;
                while (i < text.Length && (char.IsAsciiLetterOrDigit(text[i]) || text[i] == '_')) i++;
                if (text.AsSpan(start, i - start) is "load" or "import" or "load_scene" or "load_solid")
                    throw new InvalidDataException($"Sculta-Pipe must be self-contained. Remove '{text[start..i]}' file imports.");
            }
        }
        return bytes;
    }

    private byte[] Run(ReadOnlyMemory<byte>? source, CancellationToken token)
    {
        var folder = Directory.CreateTempSubdirectory("mantis-sculta-");
        try
        {
            var info = new ProcessStartInfo(_executable)
            {
                UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = folder.FullName,
                RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true
            };
            if (_module != null)
            {
                info.Environment.Remove("NODE_OPTIONS");
                info.Environment.Remove("NODE_PATH");
                info.ArgumentList.Add(_module);
            }
            if (source == null) info.ArgumentList.Add("--version");
            else foreach (string arg in new[] { "eval", "--strict", "--scene", "--json", "--out", "model.glb", "-" })
                info.ArgumentList.Add(arg);

            using var tool = Process.Start(info) ?? throw new InvalidDataException(Setup);
            try
            {
                var (output, errors) = Transfer(tool, source.GetValueOrDefault())
                    .WaitAsync(TimeSpan.FromSeconds(source == null ? 10 : 60), token).GetAwaiter().GetResult();
                if (source == null)
                {
                    if (tool.ExitCode != 0 || output.Trim() != "sculta " + RequiredVersion)
                        throw new InvalidDataException($"Unexpected Sculta version '{Message(output, errors)}'. {Setup}");
                    return [];
                }
                if (tool.ExitCode != 0)
                    throw new InvalidDataException($"Sculta evaluation failed (exit {tool.ExitCode}). {Message(output, errors)}");
                using var json = JsonDocument.Parse(output, new JsonDocumentOptions { AllowDuplicateProperties = false });
                if (json.RootElement.ValueKind != JsonValueKind.Object ||
                    !json.RootElement.TryGetProperty("ok", out var ok) || ok.ValueKind != JsonValueKind.True)
                    throw new InvalidDataException("Sculta rejected the model. " + Message(output, errors));
            }
            finally
            {
                if (!tool.HasExited)
                {
                    tool.Kill(entireProcessTree: true);
                    tool.WaitForExit(2000);
                }
            }

            var glb = new FileInfo(Path.Combine(folder.FullName, "model.glb"));
            if (!glb.Exists || glb.LinkTarget != null || glb.Length is < 28 or > 64 * 1024 * 1024)
                throw new InvalidDataException("Expected a Sculta GLB of at most 64 MiB.");
            return File.ReadAllBytes(glb.FullName);
        }
        catch (TimeoutException) { throw new InvalidDataException("Sculta timed out. Simplify the model and retry."); }
        catch (JsonException) { throw new InvalidDataException("Invalid Sculta JSON observation. " + Setup); }
        catch (Exception e) when (e is Win32Exception or IOException or UnauthorizedAccessException)
        {
            throw new InvalidDataException($"Sculta process failed. {e.Message} {Setup}");
        }
        finally { folder.Delete(true); }
    }

    private static string Message(string output, string errors)
    {
        string text = string.IsNullOrWhiteSpace(errors) ? output : errors;
        return text[..Math.Min(text.Length, 512)].Trim();
    }

    private static async Task<(string Output, string Errors)> Transfer(Process tool, ReadOnlyMemory<byte> source)
    {
        var output = Read(tool.StandardOutput.BaseStream, 4 * 1024 * 1024);
        var errors = Read(tool.StandardError.BaseStream, 64 * 1024);
        using (var input = tool.StandardInput.BaseStream)
            await input.WriteAsync(source).ConfigureAwait(false);
        await tool.WaitForExitAsync().ConfigureAwait(false);
        return (await output.ConfigureAwait(false), await errors.ConfigureAwait(false));

        static async Task<string> Read(Stream stream, int limit)
        {
            byte[] buffer = new byte[8192];
            using var data = new MemoryStream();
            int count;
            // Keep draining oversized responses so a full pipe cannot stall the compiler.
            while ((count = await stream.ReadAsync(buffer).ConfigureAwait(false)) != 0)
                if (data.Length <= limit) data.Write(buffer, 0, count);
            if (data.Length > limit) throw new InvalidDataException("Sculta output exceeds the diagnostic size budget.");
            return Encoding.UTF8.GetString(data.GetBuffer(), 0, (int)data.Length);
        }
    }
}
