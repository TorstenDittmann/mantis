using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Mantis.Rendering;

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
        _template = new(() => ReadResource(resource, name));
        // Identifiers the template declares. A parameter macro with one of these names
        // would silently rewrite engine code that follows.
        _reserved = new(() => new HashSet<string>(ShaderTools.Identifiers(_template.Value), StringComparer.Ordinal));
    }

    /// <summary>Lit material functions: void surface(inout Surface s, SurfaceInput i).</summary>
    internal static ShaderKind Surface { get; } = new("surface", "surface-template.frag", "surfaceParameters",
        "void surface(inout Surface s, SurfaceInput i)", ShaderTools.SurfaceFunction());
    /// <summary>Unlit material functions: void unlit(inout Unlit u, SurfaceInput i), against the same template.</summary>
    internal static ShaderKind Unlit { get; } = new("unlit", "surface-template.frag", "surfaceParameters",
        "void unlit(inout Unlit u, SurfaceInput i)", ShaderTools.UnlitFunction());
    /// <summary>Post-process functions: void screen(inout vec3 color, ScreenInput i).</summary>
    internal static ShaderKind Screen { get; } = new("screen", "screen-template.frag", "screenParameters",
        "void screen(inout vec3 color, ScreenInput i)", ShaderTools.ScreenFunction());
    /// <summary>Accumulation resolve functions: void resolve(inout vec4 color, ResolveInput i).</summary>
    internal static ShaderKind Resolve { get; } = new("resolve", "resolve-template.frag", "resolveParameters",
        "void resolve(inout vec4 color, ResolveInput i)", ShaderTools.ResolveFunction());

    internal static string ReadResource(string resource, string name)
    {
        using var stream = typeof(ShaderTools).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException($"Missing {name} template.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd().Replace("\r\n", "\n", StringComparison.Ordinal);
    }

    internal string Name { get; }
    internal string Array { get; }
    internal string Signature { get; }
    internal Regex Function { get; }
    /// <summary>The template with samplers split into the texture and sampler pairs WGSL needs.</summary>
    internal string Template => _template.Value;
    /// <summary>Digest of the engine templates. A template change recompiles every function of this kind.</summary>
    internal string TemplateDigest => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(
        "wgsl\n" + _template.Value)));
    internal IReadOnlySet<string> ReservedNames => _reserved.Value;
}

/// <summary>
/// The engine vertex templates a project vertex function completes: the lit program (color,
/// mapped, shadow and cutout), the motion vector program and the accumulation layer.
/// </summary>
internal static class VertexTemplates
{
    private static readonly Lazy<string> _lit = new(() => ShaderKind.ReadResource("vertex-template.vert", "vertex"));
    private static readonly Lazy<string> _motion = new(() => ShaderKind.ReadResource("motion-template.vert", "motion"));
    private static readonly Lazy<string> _accumulate = new(() => ShaderKind.ReadResource("accumulate-template.vert", "accumulate"));

    internal static string Lit => _lit.Value;
    internal static string Motion => _motion.Value;
    internal static string Accumulate => _accumulate.Value;

    /// <summary>Each prepared program: its template and defines, in SurfaceVertex constructor order.</summary>
    internal static IReadOnlyList<(string Label, Func<string> Template, string Defines)> Programs { get; } =
    [
        ("color", () => Lit, "#define CUSTOM\n"),
        ("color with surface maps", () => Lit, "#define MAPPED\n"),
        ("shadow", () => Lit, "#define SHADOW\n"),
        ("shadow with surface maps", () => Lit, "#define MAPPED\n#define SHADOW\n"),
        ("motion", () => Motion, ""),
        ("motion with surface maps", () => Motion, "#define MAPPED\n"),
        ("accumulate", () => Accumulate, "")
    ];

    /// <summary>Digest of the templates. Only surfaces with a vertex function include it.</summary>
    internal static string Digest => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(
        "vertex\n" + Lit + "\n" + Motion + "\n" + Accumulate)));

    /// <summary>
    /// Names a parameter macro must not take, because the templates define them as macros or
    /// the vertex function's own declarations use them.
    /// </summary>
    internal static IReadOnlySet<string> ReservedNames { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        "model", "previousModel", "surfaceParameters", "vertex", "Vertex", "VertexInput", "hash21", "noise2"
    };
}

/// <summary>The wind and season functions a vertex function can call. Only functions that name one include them.</summary>
internal static partial class WindFunctions
{
    private static readonly Lazy<string> _source = new(() => ShaderKind.ReadResource("wind.glsl", "wind"));
    private static readonly Lazy<string> _season = new(() => ShaderKind.ReadResource("season.glsl", "season"));

    /// <summary>Digest of what <see cref="For"/> adds. A function that only calls the wind does not depend on the seasons.</summary>
    internal static string Digest(string source) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(For(source))));

    /// <summary>The text to put before a vertex function, or nothing. A project may define functions with these names.</summary>
    internal static string For(string source)
    {
        var names = ShaderTools.Identifiers(source).ToHashSet(StringComparer.Ordinal);
        string code = ShaderTools.WithoutComments(source);
        // The season comes with the wind's block and hash.
        if ((names.Contains("seasonAt") || names.Contains("seasonTint") || names.Contains("seasonLeaf")) && !DefinedSeason().IsMatch(code))
            return _source.Value + _season.Value;
        return (names.Contains("windAt") || names.Contains("windBend") || names.Contains("windFlag")) && !Defined().IsMatch(code)
            ? _source.Value : "";
    }

    [GeneratedRegex(@"\b(void|float|vec[234])\s+(windAt|windBend|windFlag)\s*\(")]
    private static partial Regex Defined();
    [GeneratedRegex(@"\b(void|float|vec[234])\s+(seasonAt|seasonTint|seasonLeaf)\s*\(")]
    private static partial Regex DefinedSeason();
}

/// <summary>
/// Optional offline compilers for project surface, screen and resolve functions. glslangValidator checks
/// the source and emits SPIR-V. naga translates it to the WGSL that the browser and the desktop run.
/// Only the prepared file crosses into the game.
/// </summary>
internal sealed partial class ShaderTools
{
    internal const int MaxSourceBytes = 64 * 1024;
    private const string Setup = "Install glslang (glslangValidator) and naga (cargo install naga-cli), or set " +
        "MANTIS_GLSLANG and MANTIS_NAGA to absolute paths outside the game project.";

    private readonly string _glslang, _naga;

    private ShaderTools(string glslang, string naga, string version) =>
        (_glslang, _naga, Version) = (glslang, naga, version);

    /// <summary>Both tool versions, recorded in the preparation report.</summary>
    internal string Version { get; }

    /// <summary>Digest of the surface template. A template change recompiles every surface.</summary>
    internal static string TemplateDigest => ShaderKind.Surface.TemplateDigest;

    internal static IReadOnlySet<string> ReservedNames => ShaderKind.Surface.ReservedNames;

    internal static IEnumerable<string> Identifiers(string template) =>
        Identifier().Matches(WithoutComments(template)).Select(m => m.Value);

    internal static string WithoutComments(string source) => Comment().Replace(source, " ");

    internal static ShaderTools Resolve(CancellationToken token, string project)
    {
        token.ThrowIfCancellationRequested();
        string glslang = Find("MANTIS_GLSLANG", "glslangValidator", project);
        string naga = Find("MANTIS_NAGA", "naga", project);
        var (code, output, errors) = Run(glslang, ["--version"], null, token, 10);
        string first = (output + errors).Split('\n')[0].Trim();
        if (code != 0 || !first.StartsWith("Glslang Version", StringComparison.Ordinal))
            throw new InvalidDataException($"Unexpected glslangValidator '{first}'. {Setup}");
        var (nagaCode, nagaOut, nagaErrors) = Run(naga, ["--version"], null, token, 10);
        if (nagaCode != 0) throw new InvalidDataException($"naga failed: {Trim(nagaErrors)} {Setup}");
        string nagaVersion = Trim(nagaOut).Replace("naga-cli", "", StringComparison.Ordinal).Trim();
        return new ShaderTools(glslang, naga, $"glslang {first["Glslang Version:".Length..].Trim()}; naga {nagaVersion}");
    }

    /// <summary>Check the source text without starting a compiler.</summary>
    internal static string ValidateSource(byte[] source, string path) => ValidateSource(source, path, ShaderKind.Surface);

    /// <summary>Check a vertex function's source text without starting a compiler.</summary>
    internal static string ValidateVertexSource(byte[] source, string path) =>
        ValidateSource(source, path, VertexFunction(), "void vertex(inout Vertex v, VertexInput i)");

    internal static string ValidateSource(byte[] source, string path, ShaderKind kind) =>
        ValidateSource(source, path, kind.Function, kind.Signature);

    private static string ValidateSource(byte[] source, string path, Regex function, string signature)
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
        if (!function.IsMatch(text))
            throw new InvalidDataException($"Art/{path} must define '{signature}'.");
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

    /// <summary>
    /// Compile a surface function to WGSL, once for factor and packed materials and once for
    /// meshes with SurfaceMaps.
    /// </summary>
    internal (string Wgsl, string? MappedWgsl) Compile(string body, string path, CancellationToken token, bool unlit = false,
        bool mapped = true)
    {
        var folder = Directory.CreateTempSubdirectory("mantis-surface-");
        try
        {
            var kind = unlit ? ShaderKind.Unlit : ShaderKind.Surface;
            string define = unlit ? "#define UNLIT\n" : "";
            string wgsl = Variant(folder.FullName, kind, define, "", body, path, token);
            string? mappedWgsl = mapped
                ? Variant(folder.FullName, kind, define + "#define MAPPED\n", " with surface maps", body, path, token) : null;
            return (wgsl, mappedWgsl);
        }
        finally { folder.Delete(true); }
    }

    /// <summary>Compile a vertex function into each engine vertex program that can draw a shaded mesh.</summary>
    internal SurfaceVertex CompileVertex(string body, string path, CancellationToken token)
    {
        var folder = Directory.CreateTempSubdirectory("mantis-vertex-");
        try
        {
            var programs = new string[VertexTemplates.Programs.Count];
            // Only a function that may read i.data takes the transforms apart for it.
            bool data = Identifiers(body).Contains("data");
            for (int i = 0; i < programs.Length; i++)
            {
                token.ThrowIfCancellationRequested();
                var (label, template, defines) = VertexTemplates.Programs[i];
                string text = template();
                int line = text.IndexOf('\n') + 1;
                string source = text[..line] + "#define VERTEX\n" + (data ? "#define DATA\n" : "") + defines + text[line..] + "\n" + body;
                programs[i] = Translate(folder.FullName, source, "vert", $"vertex function ({label})", path, token);
            }
            return new SurfaceVertex(body, programs[0], programs[1], programs[2], programs[3], programs[4], programs[5],
                programs[6]);
        }
        finally { folder.Delete(true); }
    }

    // Compile one GLSL stage to SPIR-V and translate it to WGSL.
    private string Translate(string folder, string source, string stage, string target, string path, CancellationToken token)
    {
        string input = $"shader.{stage}";
        File.WriteAllText(Path.Combine(folder, input), source);
        File.Delete(Path.Combine(folder, "shader.spv"));
        File.Delete(Path.Combine(folder, "shader.wgsl"));
        Check(path, target, Run(_glslang, ["-V", input, "-o", "shader.spv"], folder, token, 60));
        // The templates already use WebGPU's clip space, so keep naga from flipping Y.
        var (code, output, errors) = Run(_naga, ["--keep-coordinate-space", "shader.spv", "shader.wgsl"], folder, token, 60);
        if (code != 0) throw new InvalidDataException($"naga could not translate Art/{path} to WGSL for the {target}. {Trim(errors + output)}");
        var wgsl = new FileInfo(Path.Combine(folder, "shader.wgsl"));
        if (!wgsl.Exists || wgsl.Length > 2 * 1024 * 1024)
            throw new InvalidDataException($"Expected compiled output of at most 2 MiB for Art/{path}.");
        string text = File.ReadAllText(wgsl.FullName).TrimEnd() + "\n";
        foreach (string table in CopiedTables(text))
            _warnings.Add($"Art/{path}: reads a constant table of {table} with an index known only while drawing, so the shader " +
                "copies the whole table before each read. Compute the values, or read them from a texture.");
        return text;
    }

    private readonly SortedSet<string> _warnings = new(StringComparer.Ordinal);
    /// <summary>What compiled but will draw slowly, for the preparation report.</summary>
    internal IReadOnlyCollection<string> Warnings => _warnings;

    /// <summary>
    /// The constant arrays of more than 64 bytes that a module copies into a variable to read one element, as in "16 vec3 (192 bytes)".
    /// SPIR-V has no other way to index a constant, and glslang names each such variable indexable.
    /// </summary>
    internal static IEnumerable<string> CopiedTables(string wgsl)
    {
        foreach (Match match in CopiedTable().Matches(wgsl))
        {
            string type = match.Groups[1].Value, count = match.Groups[2].Value;
            int parts = type.StartsWith("vec", StringComparison.Ordinal) ? type[3] - '0'
                : type.StartsWith("mat", StringComparison.Ordinal) ? (type[3] - '0') * (type[5] - '0') : 1;
            long bytes = long.Parse(count, CultureInfo.InvariantCulture) * parts * 4;
            string name = type[0] switch { 'f' => "float", 'i' => "int", 'u' => "uint", 'm' => type[..6], _ => type[..4] };
            if (bytes > 64) yield return $"{count} {name} ({bytes} bytes)";
        }
    }

    /// <summary>Compile a function of another kind to WGSL.</summary>
    internal string Compile(string body, string path, ShaderKind kind, CancellationToken token)
    {
        var folder = Directory.CreateTempSubdirectory($"mantis-{kind.Name}-");
        try { return Variant(folder.FullName, kind, "", "", body, path, token); }
        finally { folder.Delete(true); }
    }

    private string Variant(string folder, ShaderKind kind, string defines, string label,
        string body, string path, CancellationToken token)
    {
        string template = kind.Template;
        int line = template.IndexOf('\n') + 1;
        return Translate(folder, template[..line] + defines + "#define CUSTOM\n" + template[line..] + "\n" + body,
            "frag", $"{kind.Name} function{label}", path, token);
    }

    private static void Check(string path, string target, (int Code, string Output, string Errors) result)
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
    [GeneratedRegex(@"^\s*var indexable\w*: array<((?:vec[234]|mat[234]x[234])<\w+>|[fiu]32), (\d+)>;", RegexOptions.Multiline)]
    private static partial Regex CopiedTable();
    [GeneratedRegex(@"[A-Za-z_][A-Za-z0-9_]*")]
    private static partial Regex Identifier();
    [GeneratedRegex(@"^[ \t]*#[ \t]*(version|extension|include|line|pragma)\b", RegexOptions.Multiline)]
    private static partial Regex Directive();
    [GeneratedRegex(@"\bvoid\s+surface\s*\(\s*inout\s+Surface\s+\w+\s*,\s*(in\s+)?SurfaceInput\s+\w+\s*\)")]
    internal static partial Regex SurfaceFunction();
    [GeneratedRegex(@"\bvoid\s+unlit\s*\(\s*inout\s+Unlit\s+\w+\s*,\s*(in\s+)?SurfaceInput\s+\w+\s*\)")]
    internal static partial Regex UnlitFunction();
    [GeneratedRegex(@"\bvoid\s+vertex\s*\(\s*inout\s+Vertex\s+\w+\s*,\s*(in\s+)?VertexInput\s+\w+\s*\)")]
    internal static partial Regex VertexFunction();
    [GeneratedRegex(@"\bvoid\s+screen\s*\(\s*inout\s+vec3\s+\w+\s*,\s*(in\s+)?ScreenInput\s+\w+\s*\)")]
    internal static partial Regex ScreenFunction();
    [GeneratedRegex(@"\bvoid\s+resolve\s*\(\s*inout\s+vec4\s+\w+\s*,\s*(in\s+)?ResolveInput\s+\w+\s*\)")]
    internal static partial Regex ResolveFunction();
}
