using System.Text;
using System.Text.Json;

namespace Mantis.Core;

/// <summary>Strict reading shared by dialogue and text files. Every error is an InvalidDataException that names the place.</summary>
internal static class StoryJson
{
    private const int MaxBytes = 4 << 20;

    public static T Read<T>(Stream input, Func<JsonElement, T> read)
    {
        ArgumentNullException.ThrowIfNull(input);
        using var copy = new MemoryStream();
        var buffer = new byte[16384];
        for (int count; (count = input.Read(buffer)) > 0;)
        {
            copy.Write(buffer, 0, count);
            if (copy.Length > MaxBytes) throw new InvalidDataException("Dialogue and text files are limited to 4 MiB.");
        }
        // Editors on Windows like to start a UTF-8 file with a byte order mark.
        var bytes = copy.GetBuffer().AsMemory(0, (int)copy.Length);
        if (bytes.Span.StartsWith(Encoding.UTF8.Preamble)) bytes = bytes[Encoding.UTF8.Preamble.Length..];
        try
        {
            using var document = JsonDocument.Parse(bytes, new JsonDocumentOptions
            {
                AllowDuplicateProperties = false, CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true
            });
            return read(document.RootElement);
        }
        catch (JsonException e)
        {
            throw new InvalidDataException($"Invalid JSON. {e.Message}", e);
        }
    }

    public static JsonElement.ObjectEnumerator Object(JsonElement value, string where) =>
        value.ValueKind == JsonValueKind.Object ? value.EnumerateObject() : throw new InvalidDataException($"Expected an object in {where}.");

    public static JsonElement.ArrayEnumerator List(JsonElement value, string where) =>
        value.ValueKind == JsonValueKind.Array ? value.EnumerateArray() : throw new InvalidDataException($"Expected a list in {where}.");

    public static string Text(JsonElement value, string where) =>
        value.ValueKind == JsonValueKind.String ? value.GetString()! : throw new InvalidDataException($"Expected text in {where}.");

    /// <summary>A name that is not empty: a key, a node or an ID.</summary>
    public static string Name(JsonElement value, string where) =>
        Text(value, where) is { Length: > 0 } name && !char.IsWhiteSpace(name[0]) && !char.IsWhiteSpace(name[^1])
            ? name : throw new InvalidDataException($"Expected a name without spaces around it in {where}.");
}
