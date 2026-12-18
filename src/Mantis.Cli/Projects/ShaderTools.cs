using System.ComponentModel;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Mantis.Cli;

/// <summary>
/// A kind of project function and the engine template it completes.
/// </summary>
internal sealed class ShaderKind
{
    private readonly Lazy<string> _template;
    private readonly Lazy<IReadOnlySet<string>> _reserved;

    private ShaderKind(string name, string resource, string array, string signature, Regex function)
    {
        Name = name;
        Array = array;
        Signature = signature;
        Function = function;
        _template = new(() =>
        {
            using var stream = typeof(ShaderTools).Assembly.GetManifestResourceStream(resource)
                ?? throw new InvalidOperationException($"Missing {name} template.");
            using var reader = new StreamReader(stream, Encoding.UTF8);
            return reader.ReadToEnd().Replace("\r\n", "\n", StringComparison.Ordinal);
        });
        // Identifiers the template declares. A parameter macro with one of these names
        // would silently rewrite engine code that follows in the WebGL program.
        _reserved = new(() => new HashSet<string>(ShaderTools.Identifiers(_template.Value), StringComparer.Ordinal));
    }

    /// <summary>Lit material functions: void surface(inout Surface s, SurfaceInput i).</summary>
    internal static ShaderKind Surface { get; } = new("surface", "surface-template.frag", "surfaceParameters",
        "void surface(inout Surface s, SurfaceInput i)", ShaderTools.SurfaceFunction());
    /// <summary>Post-process functions: void screen(inout vec3 color, ScreenInput i).</summary>
    internal static ShaderKind Screen { get; } = new("screen", "screen-template.frag", "screenParameters",
        "void screen(inout vec3 color, ScreenInput i)", ShaderTools.ScreenFunction());

    internal string Name { get; }
    internal string Array { get; }
    internal string Signature { get; }
    internal Regex Function { get; }
    internal string Template => _template.Value;
    /// <summary>Digest of the engine template. A template change recompiles every function of this kind.</summary>
    internal string TemplateDigest => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(_template.Value)));
    internal IReadOnlySet<string> ReservedNames => _reserved.Value;
}

/// <summary>
/// Optional offline compilers for project surface and screen functions. glslangValidator checks
/// the Vulkan and WebGL forms and emits SPIR-V. SPIRV-Cross translates the module to Metal.
/// Only the prepared file crosses into the game.
/// </summary>
internal sealed partial class ShaderTools
{
    internal const int MaxSourceBytes = 64 * 1024;
    private const string Setup = "Install glslang (glslangValidator) and SPIRV-Cross (spirv-cross), or set " +
        "MANTIS_GLSLANG and MANTIS_SPIRV_CROSS to absolute paths outside the game project.";

    private readonly string _glslang, _crossCompiler;

    private ShaderTools(string glslang, string crossCompiler, string version) =>
        (_glslang, _crossCompiler, Version) = (glslang, crossCompiler, version);

    /// <summary>Both tool versions, recorded in the preparation report.</summary>
    internal string Version { get; }

    /// <summary>Digest of the surface template. A template change recompiles every surface.</summary>
    internal static string TemplateDigest => ShaderKind.Surface.TemplateDigest;

    internal static IReadOnlySet<string> ReservedNames => ShaderKind.Surface.ReservedNames;

    internal static IEnumerable<string> Identifiers(string template) =>
        Identifier().Matches(Comment().Replace(template, " ")).Select(m => m.Value);

    internal static ShaderTools Resolve(CancellationToken token, string project)
    {
        token.ThrowIfCancellationRequested();
        string glslang = Find("MANTIS_GLSLANG", "glslangValidator", project);
        string cross = Find("MANTIS_SPIRV_CROSS", "spirv-cross", project);
        var (code, output, errors) = Run(glslang, ["--version"], null, token, 10);
        string first = (output + errors).Split('\n')[0].Trim();
        if (code != 0 || !first.StartsWith("Glslang Version", StringComparison.Ordinal))
            throw new InvalidDataException($"Unexpected glslangValidator '{first}'. {Setup}");
        var (crossCode, revisionOut, crossErrors) = Run(cross, ["--revision"], null, token, 10);
        string revision = string.IsNullOrWhiteSpace(revisionOut) ? crossErrors : revisionOut;
        if (crossCode != 0) throw new InvalidDataException($"spirv-cross failed: {Trim(crossErrors)} {Setup}");
        return new ShaderTools(glslang, cross, $"glslang {first["Glslang Version:".Length..].Trim()}; spirv-cross {Trim(revision)}");
    }

    /// <summary>Check the source text without starting a compiler.</summary>
    internal static string ValidateSource(byte[] source, string path) => ValidateSource(source, path, ShaderKind.Surface);

    internal static string ValidateSource(byte[] source, string path, ShaderKind kind)
    {
        if (source.Length is 0 or > MaxSourceBytes)
            throw new InvalidDataException($"Art/{path} must be nonempty GLSL of at most 64 KiB.");
        int start = source.AsSpan().StartsWith(Encoding.UTF8.Preamble) ? 3 : 0;
        string text;
        try { text = new UTF8Encoding(false, true).GetString(source, start, source.Length - start); }
        catch (DecoderFallbackException) { throw new InvalidDataException($"Art/{path} must be UTF-8."); }
        if (text.Contains('\0') || text.Any(c => c > 127))
            throw new InvalidDataException($"Art/{path} must use ASCII GLSL. Move prose to an external note.");
        // The template fixes the version, extensions and line mapping on every target.
        var directive = Directive().Match(text);
        if (directive.Success)
            throw new InvalidDataException(
                $"Art/{path} line {Line(text, directive.Index)}: remove '#{directive.Groups[1].Value}'. The engine template sets it.");
        if (!kind.Function.IsMatch(text))
            throw new InvalidDataException($"Art/{path} must define '{kind.Signature}'.");
        return text.Replace("\r\n", "\n", StringComparison.Ordinal);
    }

    /// <summary>Text appended to the template: parameter macros, then the source at line 1 of file 1.</summary>
    internal static string Body(string source, IReadOnlyList<string> parameters) => Body(source, parameters, ShaderKind.Surface);

    internal static string Body(string source, IReadOnlyList<string> parameters, ShaderKind kind)
    {
        var text = new StringBuilder();
        for (int i = 0; i < parameters.Count; i++)
            text.Append($"#define {parameters[i]} {kind.Array}[{i}]\n");
        return text.Append("#line 1 1\n").Append(source).Append(source.EndsWith('\n') ? "" : "\n").ToString();
    }

    /// <summary>Compile the SPIR-V and Metal forms and validate the WebGL form.</summary>
    /// <summary>
    /// Compile a surface function's SPIR-V and Metal forms and validate its WebGL form, once for
    /// factor and packed materials and once for meshes with SurfaceMaps.
    /// </summary>
    internal (byte[] Spirv, string Msl, byte[] MappedSpirv, string MappedMsl) Compile(string body, string path,
        CancellationToken token)
    {
        var folder = Directory.CreateTempSubdirectory("mantis-surface-");
        try
        {
            var (spirv, msl) = Variant(folder.FullName, ShaderKind.Surface, "", "", body, path, token);
            var (mappedSpirv, mappedMsl) = Variant(folder.FullName, ShaderKind.Surface, "#define MAPPED\n",
                " with surface maps", body, path, token);
            return (spirv, msl, mappedSpirv, mappedMsl);
        }
        finally { folder.Delete(true); }
    }

    /// <summary>Compile the SPIR-V and Metal forms of a function of another kind and validate its WebGL form.</summary>
    internal (byte[] Spirv, string Msl) Compile(string body, string path, ShaderKind kind, CancellationToken token)
    {
        var folder = Directory.CreateTempSubdirectory($"mantis-{kind.Name}-");
        try { return Variant(folder.FullName, kind, "", "", body, path, token); }
        finally { folder.Delete(true); }
    }

    private (byte[] Spirv, string Msl) Variant(string folder, ShaderKind kind, string defines, string label,
        string body, string path, CancellationToken token)
    {
        {
            string template = kind.Template;
            int split = template.IndexOf('\n') + 1;
            string native = template[..split] + defines + "#define CUSTOM\n" + template[split..] + "\n" + body;
            string web = "#version 300 es\n#define WEB\n" + defines + "#define CUSTOM\n" + template[split..] + "\n" + body;
            File.WriteAllText(Path.Combine(folder, "native.frag"), native);
            File.WriteAllText(Path.Combine(folder, "web.frag"), web);
            File.Delete(Path.Combine(folder, "surface.spv"));
            File.Delete(Path.Combine(folder, "surface.metal"));

            Check("Vulkan" + label, Run(_glslang, ["-V", "native.frag", "-o", "surface.spv"], folder, token, 60));
            Check("WebGL 2" + label, Run(_glslang, ["web.frag"], folder, token, 60));
            var (code, _, errors) = Run(_crossCompiler,
                ["surface.spv", "--msl", "--msl-decoration-binding", "--output", "surface.metal"], folder, token, 60);
            if (code != 0) throw new InvalidDataException($"SPIRV-Cross could not translate Art/{path} to Metal{label}. {Trim(errors)}");
            var spirv = new FileInfo(Path.Combine(folder, "surface.spv"));
            var metal = new FileInfo(Path.Combine(folder, "surface.metal"));
            if (!spirv.Exists || !metal.Exists || spirv.Length > 2 * 1024 * 1024 || metal.Length > 2 * 1024 * 1024)
                throw new InvalidDataException($"Expected compiled {kind.Name} outputs of at most 2 MiB for Art/{path}.");
            return (File.ReadAllBytes(spirv.FullName), File.ReadAllText(metal.FullName).TrimEnd() + "\n");
        }

        void Check(string target, (int Code, string Output, string Errors) result)
        {
            if (result.Code == 0) return;
            // glslang reports file 1 (the project source) as "1:LINE". Name the file instead.
            var lines = (result.Output + "\n" + result.Errors).Split('\n')
                .Where(l => l.StartsWith("ERROR:", StringComparison.Ordinal) && !l.Contains("compilation errors", StringComparison.Ordinal))
                .Select(l => l.Replace("ERROR: 1:", $"Art/{path}:", StringComparison.Ordinal)
                    .Replace("ERROR: 0:", "engine template:", StringComparison.Ordinal).Trim())
                .Take(8).ToArray();
            string detail = lines.Length == 0 ? Trim(result.Output + result.Errors) : string.Join(" ", lines);
            throw new InvalidDataException($"Art/{path} failed to compile for {target}. {detail}");
        }
    }

    private static string Find(string variable, string executable, string project)
    {
        string? file = Environment.GetEnvironmentVariable(variable);
        if (string.IsNullOrWhiteSpace(file))
        {
            string name = OperatingSystem.IsWindows() ? executable + ".exe" : executable;
            file = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator)
                .Where(Path.IsPathFullyQualified).Select(p => Path.Combine(p, name)).FirstOrDefault(File.Exists);
        }
        if (string.IsNullOrWhiteSpace(file) || !Path.IsPathFullyQualified(file) || !File.Exists(file))
            throw new InvalidDataException($"Surface shaders need {executable}. {Setup}");
        string resolved = File.ResolveLinkTarget(file, true)?.FullName ?? Path.GetFullPath(file);
        foreach (string candidate in new[] { file, resolved })
        {
            string relative = Path.GetRelativePath(project, candidate);
            if (!Path.IsPathRooted(relative) && !relative.StartsWith("..", StringComparison.Ordinal))
                throw new InvalidDataException($"Use a {executable} outside the game project. {Setup}");
        }
        return resolved;
    }

    private static (int Code, string Output, string Errors) Run(string tool, string[] args, string? folder,
        CancellationToken token, int seconds)
    {
        var info = new ProcessStartInfo(tool)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
            WorkingDirectory = folder ?? Path.GetTempPath()
        };
        foreach (string arg in args) info.ArgumentList.Add(arg);
        try
        {
            using var process = Process.Start(info) ?? throw new InvalidDataException(Setup);
            try
            {
                var output = process.StandardOutput.ReadToEndAsync(token);
                var errors = process.StandardError.ReadToEndAsync(token);
                process.WaitForExitAsync(token).WaitAsync(TimeSpan.FromSeconds(seconds), token).GetAwaiter().GetResult();
                return (process.ExitCode, output.GetAwaiter().GetResult(), errors.GetAwaiter().GetResult());
            }
            finally
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                    process.WaitForExit(2000);
                }
            }
        }
        catch (TimeoutException) { throw new InvalidDataException($"{Path.GetFileName(tool)} timed out."); }
        catch (Exception e) when (e is Win32Exception or IOException or UnauthorizedAccessException)
        {
            throw new InvalidDataException($"{Path.GetFileName(tool)} failed to start. {e.Message} {Setup}");
        }
    }

    private static string Trim(string text) => text.Trim()[..Math.Min(text.Trim().Length, 512)];
    private static int Line(string text, int index) => text.AsSpan(0, index).Count('\n') + 1;

    [GeneratedRegex(@"//[^\n]*|/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex Comment();
    [GeneratedRegex(@"[A-Za-z_][A-Za-z0-9_]*")]
    private static partial Regex Identifier();
    [GeneratedRegex(@"^[ \t]*#[ \t]*(version|extension|include|line|pragma)\b", RegexOptions.Multiline)]
    private static partial Regex Directive();
    [GeneratedRegex(@"\bvoid\s+surface\s*\(\s*inout\s+Surface\s+\w+\s*,\s*(in\s+)?SurfaceInput\s+\w+\s*\)")]
    internal static partial Regex SurfaceFunction();
    [GeneratedRegex(@"\bvoid\s+screen\s*\(\s*inout\s+vec3\s+\w+\s*,\s*(in\s+)?ScreenInput\s+\w+\s*\)")]
    internal static partial Regex ScreenFunction();
}
