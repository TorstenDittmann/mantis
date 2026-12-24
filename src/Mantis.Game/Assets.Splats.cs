using System.Text.Json;
using Mantis.Rendering;

namespace Mantis.Game;

public sealed partial class Assets
{
    private readonly Dictionary<string, SplatCloud> _splats = new(StringComparer.Ordinal);

    /// <summary>A captured scene from the manifest's splats section. See docs/splats.md.</summary>
    public SplatCloud Splats(string id) => Lookup(static a => a._splats, "splats", id);

    private void AddSplats(string id, JsonElement value, Func<string, Stream?> open, Dictionary<string, SplatCloud> files)
    {
        string path = PathFor(value, id, ".msplat");
        if (!files.TryGetValue(path, out var cloud))
            files.Add(path, cloud = Decode(id, path, open, static stream => SplatCloud.Load(stream)));
        _splats.Add(id, cloud);
        _metadata.Add(new("splats", id, path) { Splats = [.. cloud.Detail.Select(static l => l.Splats)] });
    }
}
