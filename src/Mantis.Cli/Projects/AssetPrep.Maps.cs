using Mantis.Game;

namespace Mantis.Cli;

// A tile map names tile sets, images and templates beside it. One prepared file holds them all.
internal sealed partial class AssetPrep
{
    private readonly Dictionary<string, byte[]> _maps = new(StringComparer.Ordinal);

    private void PackMaps(IEnumerable<string> maps, Func<string, byte[]> read, CancellationToken token)
    {
        long bytes = 0;
        foreach (string map in maps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal))
        {
            token.ThrowIfCancellationRequested();
            var used = new SortedDictionary<string, byte[]>(StringComparer.Ordinal);
            try
            {
                MapFile.Load(map, name =>
                {
                    used[name] = read(name);
                    return new MemoryStream(used[name], writable: false);
                });
            }
            catch (InvalidDataException e) { throw e.Message.StartsWith(RecipePath, StringComparison.Ordinal) ? e : Error($"Map 'Art/{map}': {e.Message}"); }
            _maps[map] = MapFile.Pack([(map, used[map]), .. used.Where(f => f.Key != map).Select(f => (f.Key, f.Value))]);
            bytes += _maps[map].Length;
            if (bytes > 128 * MiB) throw Error("Prepared maps exceed 128 MiB.");
        }
    }

    private Dictionary<string, string> KeepMaps(SortedDictionary<string, string> maps)
    {
        var paths = new Dictionary<string, string>();
        foreach (var (id, map) in maps)
        {
            string name = $"Prepared/{Digest(_maps[map])}{MapFile.Packed}";
            _outputs[name] = _maps[map];
            _sources.TryAdd(name, map);
            paths.Add(id, name);
        }
        return paths;
    }
}
