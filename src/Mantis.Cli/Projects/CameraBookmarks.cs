using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Mantis.Cli;

/// <summary>
/// Named cameras stored in a project's cameras.json. A game camera follows the simulation, so a
/// bookmark records the tick, view, yaw and frame size that reproduce it. Commit the file with the game.
/// </summary>
internal static class CameraBookmarks
{
    public const string FileName = "cameras.json";
    public const string Format = "mantis.cameras/1";
    private const int Limit = 256;

    public sealed record Bookmark(string Name, int Tick, string View = "3d", float Yaw = 0, int? Width = null, int? Height = null);

    public static string PathFor(string project) => Path.Combine(project, FileName);

    public static List<Bookmark> Read(string project)
    {
        string file = PathFor(project);
        if (!File.Exists(file)) return [];
        if (new FileInfo(file).LinkTarget != null) throw new IOException($"Refusing symbolic link '{file}'.");
        if (new FileInfo(file).Length > 1024 * 1024) throw new InvalidDataException($"{FileName} exceeds 1 MiB.");
        JsonNode? root;
        try { root = JsonNode.Parse(File.ReadAllText(file), documentOptions: new() { AllowDuplicateProperties = false }); }
        catch (JsonException e) { throw new InvalidDataException($"Invalid {FileName}. {e.Message}"); }
        if (root is not JsonObject document || document["format"]?.GetValue<string>() != Format ||
            document["bookmarks"] is not JsonArray items)
            throw new InvalidDataException($"{FileName} must contain {{\"format\":\"{Format}\",\"bookmarks\":[...]}}.");
        var result = new List<Bookmark>();
        foreach (var item in items)
        {
            var bookmark = item.Deserialize<Bookmark>(Command.Json)
                ?? throw new InvalidDataException($"Invalid bookmark in {FileName}.");
            Validate(bookmark);
            if (result.Any(b => b.Name == bookmark.Name))
                throw new InvalidDataException($"Repeated bookmark '{bookmark.Name}' in {FileName}.");
            result.Add(bookmark);
        }
        return result;
    }

    public static Bookmark Find(string project, string name) =>
        Read(project).FirstOrDefault(b => b.Name == name)
        ?? throw new ArgumentException($"Unknown camera bookmark '{name}'. List them with bookmark --project DIR.");

    /// <summary>bookmark [NAME --tick N [--view V] [--yaw R] [--width W --height H] | NAME --delete]</summary>
    public static int Execute(string project, string[] args, TextWriter output)
    {
        var bookmarks = Read(project);
        if (args.Length == 0)
        {
            output.WriteLine(JsonSerializer.Serialize(new { file = FileName, bookmarks }, Command.Json));
            return 0;
        }
        string name = args[0];
        if (!ValidName(name)) throw new ArgumentException("Bookmark names use 1 to 64 letters, digits, '-', '_' or '.'.");
        int existing = bookmarks.FindIndex(b => b.Name == name);
        if (args is [_, "--delete"])
        {
            if (existing < 0) throw new ArgumentException($"Unknown camera bookmark '{name}'.");
            bookmarks.RemoveAt(existing);
            Write(project, bookmarks);
            output.WriteLine(JsonSerializer.Serialize(new { file = FileName, deleted = name, bookmarks }, Command.Json));
            return 0;
        }
        var options = new Dictionary<string, string>(StringComparer.Ordinal);
        for (int i = 1; i < args.Length; i += 2)
        {
            if (args[i] is not ("--tick" or "--view" or "--yaw" or "--width" or "--height") || i + 1 == args.Length
                || !options.TryAdd(args[i], args[i + 1]))
                throw new ArgumentException("Expected bookmark NAME --tick N [--view 2d|3d] [--yaw RADIANS] [--width N --height N].");
        }
        if (!options.TryGetValue("--tick", out var tickText) || !int.TryParse(tickText, CultureInfo.InvariantCulture, out int tick))
            throw new ArgumentException("A bookmark requires --tick N.");
        float yaw = 0;
        if (options.TryGetValue("--yaw", out var yawText) &&
            !float.TryParse(yawText, CultureInfo.InvariantCulture, out yaw))
            throw new ArgumentException("--yaw expects a finite angle in radians.");
        int? Size(string key) => options.TryGetValue(key, out var text)
            ? int.TryParse(text, CultureInfo.InvariantCulture, out int n) ? n : throw new ArgumentException($"{key} expects an integer.")
            : null;
        var bookmark = new Bookmark(name, tick, options.GetValueOrDefault("--view") ?? "3d", yaw, Size("--width"), Size("--height"));
        Validate(bookmark);
        if (existing >= 0) bookmarks[existing] = bookmark;
        else if (bookmarks.Count >= Limit) throw new ArgumentException($"A project holds at most {Limit} camera bookmarks.");
        else bookmarks.Add(bookmark);
        Write(project, bookmarks);
        output.WriteLine(JsonSerializer.Serialize(new { file = FileName, saved = bookmark, bookmarks }, Command.Json));
        return 0;
    }

    /// <summary>Replace --bookmark NAME with the stored camera options. Explicit camera options conflict.</summary>
    public static string[] Expand(string project, string[] args)
    {
        int index = Array.IndexOf(args, "--bookmark");
        if (index < 0) return args;
        if (index + 1 == args.Length || Array.LastIndexOf(args, "--bookmark") != index)
            throw new ArgumentException("Supply --bookmark NAME once.");
        foreach (string option in new[] { "--tick", "--view", "--yaw", "--width", "--height" })
            if (args.Contains(option)) throw new ArgumentException($"--bookmark already supplies {option}.");
        var b = Find(project, args[index + 1]);
        var camera = new List<string> { "--tick", b.Tick.ToString(CultureInfo.InvariantCulture), "--view", b.View };
        if (b.Yaw != 0) camera.AddRange(["--yaw", b.Yaw.ToString("R", CultureInfo.InvariantCulture)]);
        if (b.Width is int width && b.Height is int height)
            camera.AddRange(["--width", width.ToString(CultureInfo.InvariantCulture), "--height", height.ToString(CultureInfo.InvariantCulture)]);
        return [.. args[..index], .. camera, .. args[(index + 2)..]];
    }

    private static void Validate(Bookmark b)
    {
        if (!ValidName(b.Name)) throw new InvalidDataException($"Invalid bookmark name '{b.Name}'.");
        if (b.Tick < 0 || b.Tick > Mantis.Game.TraceArchive.MaxTick)
            throw new ArgumentException($"Bookmark tick must lie from 0 to {Mantis.Game.TraceArchive.MaxTick}.");
        if (b.View is not ("2d" or "3d")) throw new ArgumentException("Bookmark view must be 2d or 3d.");
        if (!float.IsFinite(b.Yaw)) throw new ArgumentException("Bookmark yaw must be finite.");
        if (b.Width.HasValue != b.Height.HasValue) throw new ArgumentException("Give bookmark width and height together.");
        if (b.Width is < 320 or > 4096 || b.Height is < 180 or > 4096)
            throw new ArgumentException("Bookmark size must be 320 to 4096 by 180 to 4096 pixels.");
    }

    private static bool ValidName(string name) => name.Length is > 0 and <= 64 && char.IsAsciiLetterOrDigit(name[0])
        && name.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.');

    private static void Write(string project, List<Bookmark> bookmarks)
    {
        string file = PathFor(project);
        if (new FileInfo(file).LinkTarget != null) throw new IOException($"Refusing symbolic link '{file}'.");
        var document = new JsonObject
        {
            ["format"] = Format,
            ["bookmarks"] = JsonSerializer.SerializeToNode(bookmarks, Command.Json)
        };
        string staging = Path.Combine(project, Path.GetRandomFileName());
        File.WriteAllText(staging, document.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
        File.Move(staging, file, overwrite: true);
    }
}
