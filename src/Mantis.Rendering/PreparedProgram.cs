using System.Numerics;
using System.Text.Json;

namespace Mantis.Rendering;

/// <summary>Shared checks and file form of prepared surface and screen functions.</summary>
internal static class PreparedProgram
{
    private const int MaxFileBytes = 4 * 1024 * 1024;

    internal static void Validate(string kind, int limit, string name, IReadOnlyList<string> parameters,
        IReadOnlyList<Vector4> defaults, string wgsl, string glsl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(defaults);
        ArgumentException.ThrowIfNullOrWhiteSpace(glsl);
        CheckWgsl(wgsl, nameof(wgsl));
        if (parameters.Count > limit || defaults.Count != parameters.Count)
            throw new ArgumentException($"Expected at most {limit} parameters, each with one default.");
        for (int i = 0; i < parameters.Count; i++)
        {
            if (!SurfaceShader.IsName(parameters[i]))
                throw new ArgumentException($"Invalid {kind} parameter name '{parameters[i]}'.", nameof(parameters));
            for (int j = 0; j < i; j++)
                if (parameters[i] == parameters[j])
                    throw new ArgumentException($"Duplicate {kind} parameter '{parameters[i]}'.", nameof(parameters));
            Finite(defaults[i], nameof(defaults), kind);
        }
    }

    // A WebGPU fragment module converted from the engine template, with its entry point named main.
    internal static void CheckWgsl(string? wgsl, string argument, string stage = "fragment")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(wgsl, argument);
        if (!wgsl.Contains("@" + stage, StringComparison.Ordinal) || !wgsl.Contains("fn main(", StringComparison.Ordinal))
            throw new ArgumentException($"Expected a WGSL {stage} module with entry point main.", argument);
    }

    internal static void Finite(Vector4 value, string argument, string kind)
    {
        if (!float.IsFinite(value.X) || !float.IsFinite(value.Y) || !float.IsFinite(value.Z) || !float.IsFinite(value.W))
            throw new ArgumentOutOfRangeException(argument, $"Expected finite {kind} parameters.");
    }

    internal static void Save(Stream output, string format, string name, string[] names, Vector4[] defaults,
        string wgsl, string glsl, IReadOnlyList<MaterialTextureSlot>? textures = null)
    {
        using var json = new Utf8JsonWriter(output, new JsonWriterOptions { Indented = true });
        json.WriteStartObject();
        json.WriteString("format", format);
        json.WriteString("name", name);
        json.WriteStartArray("parameters");
        for (int i = 0; i < names.Length; i++)
        {
            json.WriteStartObject();
            json.WriteString("name", names[i]);
            json.WriteStartArray("default");
            var d = defaults[i];
            foreach (float v in (ReadOnlySpan<float>)[d.X, d.Y, d.Z, d.W]) json.WriteNumberValue(v);
            json.WriteEndArray();
            json.WriteEndObject();
        }
        json.WriteEndArray();
        if (textures is { Count: > 0 })
        {
            json.WriteStartArray("textures");
            foreach (var slot in textures)
            {
                json.WriteStartObject();
                json.WriteString("name", slot.Name);
                json.WriteString("kind", SurfaceShader.KindName(slot.Kind));
                json.WriteEndObject();
            }
            json.WriteEndArray();
        }
        json.WriteString("glsl", glsl);
        json.WriteString("wgsl", wgsl);
        json.WriteEndObject();
        json.Flush();
        output.WriteByte((byte)'\n');
    }

    internal static (string Name, List<string> Names, List<Vector4> Defaults, string Wgsl, string Glsl, List<MaterialTextureSlot> Textures)
        Read(Stream input, string format, string kind)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int count;
        while ((count = input.Read(chunk)) > 0)
        {
            if (buffer.Length + count > MaxFileBytes) throw new InvalidDataException($"Prepared {kind} exceeds 4 MiB.");
            buffer.Write(chunk, 0, count);
        }
        try
        {
            using var doc = JsonDocument.Parse(buffer.ToArray(), new JsonDocumentOptions { AllowDuplicateProperties = false });
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object || Text(root, "format") != format)
                throw new InvalidDataException($"Expected a {format} file. Run mantis prepare again.");
            var names = new List<string>();
            var defaults = new List<Vector4>();
            foreach (var parameter in root.GetProperty("parameters").EnumerateArray())
            {
                names.Add(Text(parameter, "name"));
                var values = parameter.GetProperty("default");
                if (values.GetArrayLength() != 4) throw new InvalidDataException("Expected four default values.");
                defaults.Add(new Vector4(values[0].GetSingle(), values[1].GetSingle(), values[2].GetSingle(), values[3].GetSingle()));
            }
            var textures = new List<MaterialTextureSlot>();
            if (root.TryGetProperty("textures", out var declared))
                foreach (var slot in declared.EnumerateArray())
                    textures.Add(new(Text(slot, "name"), SurfaceShader.ParseKind(Text(slot, "kind"))
                        ?? throw new InvalidDataException("Unknown texture kind. Run mantis prepare again.")));
            return (Text(root, "name"), names, defaults, Text(root, "wgsl"), Text(root, "glsl"), textures);
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or FormatException or InvalidOperationException)
        {
            throw new InvalidDataException($"Invalid prepared {kind}. " + e.Message, e);
        }

        static string Text(JsonElement element, string name) =>
            element.GetProperty(name).GetString() ?? throw new InvalidDataException($"Expected string '{name}'.");
    }
}
