using System.Text.Json;
using Mantis.Rendering;

namespace Mantis.Game;

// Sprite sheets and tile maps for 2D games. See docs/2d.md.
public sealed partial class Assets
{
    private readonly Dictionary<string, SpriteSheet> _sheets = new(StringComparer.Ordinal);
    private readonly Dictionary<string, IReadOnlyList<TileArt>> _maps = new(StringComparer.Ordinal);

    /// <summary>The pictures and clips of an Aseprite file from the manifest's sheets section.</summary>
    public SpriteSheet Sheet(string id) => Lookup(static a => a._sheets, "sheet", id);

    /// <summary>
    /// A level from the manifest's maps section, which holds Tiled and LDtk files. Every call returns cells of their own, so a
    /// game may change them and start again from the file.
    /// </summary>
    /// <param name="id">The map's ID in the manifest.</param>
    /// <param name="level">The level of an LDtk project. Without a name it is the first one.</param>
    public TileArt Map(string id, string? level = null)
    {
        var levels = Lookup(static a => a._maps, "map", id);
        if (level == null) return levels[0].Copy();
        return levels.FirstOrDefault(l => l.Map.Name == level)?.Copy()
            ?? throw new KeyNotFoundException($"Map '{id}' has no level '{level}'. It has: {string.Join(", ", levels.Select(l => l.Map.Name))}.");
    }

    /// <summary>The names of a map's levels in the order of the file.</summary>
    public IReadOnlyList<string> Levels(string id) => [.. Lookup(static a => a._maps, "map", id).Select(l => l.Map.Name)];

    private void AddSheet(string id, JsonElement value, Func<string, Stream?> open, Dictionary<string, SpriteSheet> files)
    {
        string path = PathFor(value, id, ".aseprite", ".ase");
        if (!files.TryGetValue(path, out var sheet)) files.Add(path, sheet = Decode(id, path, open, AsepriteFile.Load));
        _sheets.Add(id, sheet);
        _metadata.Add(new("sheet", id, path, Width: sheet.Width, Height: sheet.Height)
        {
            Clips = sheet.Clips.Values.OrderBy(c => c.Name, StringComparer.Ordinal).ToDictionary(c => c.Name, c => c.Milliseconds / 1000f)
        });
    }

    private void AddMap(string id, JsonElement value, Func<string, Stream?> open)
    {
        string path = PathFor(value, id, ".tmx", ".tmj", ".ldtk", MapFile.Packed);
        var levels = Decode(id, path, file => MapFile.Load(file, open));
        _maps.Add(id, levels);
        _metadata.Add(new("map", id, path, Width: (int)levels[0].Map.PixelSize.X, Height: (int)levels[0].Map.PixelSize.Y) { Parts = [.. levels.Select(l => l.Map.Name)] });
    }
}
