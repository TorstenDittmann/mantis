namespace Mantis.Cli;

internal sealed partial class AssetPrep
{
    // Include the compiler version and invocation semantics even when the script bytes match.
    // A verified cache hit never starts Sculta, including during an export preflight.
    private const string ScultaFilter = "mantis.sculta/1/strict/scene/" + Sculta.RequiredVersion;
    private readonly Dictionary<string, byte[]> _compiled = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _priorModels = new(StringComparer.Ordinal);
    private readonly List<string> _scultaCompiled = [];
    private Sculta? _sculta;
    private int _scultaRemaining = 128 * MiB;

    private static bool IsSculta(string source) =>
        source.EndsWith(".sculta", StringComparison.OrdinalIgnoreCase);

    private byte[] ModelBytes(string source, CancellationToken token)
    {
        if (!IsSculta(source)) return _inputs[source];
        string digest = _dependencies[source].Sha256;
        if (_compiled.TryGetValue(digest, out var data)) return data;
        try
        {
            if (_priorModels.TryGetValue(digest, out var name))
            {
                data = ReadSmall(SafePath(_assets, name), _scultaRemaining);
                _outputs.TryAdd(name, data);
            }
            else
            {
                _sculta ??= Sculta.Resolve(token, project);
                data = _sculta.Compile(_inputs[source], token);
                _scultaCompiled.Add(source);
            }
            if (data.Length > _scultaRemaining)
                throw new InvalidDataException("Generated Sculta models exceed 128 MiB.");
            _scultaRemaining -= data.Length;
            _compiled.Add(digest, data);
            return data;
        }
        catch (InvalidDataException ex)
        {
            throw new InvalidDataException($"Art/{source} failed Sculta preparation. {ex.Message}");
        }
    }
}
