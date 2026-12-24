namespace Mantis.Core;

/// <summary>
/// What a story remembers: whole numbers by name, such as coins, a met character or a promise. A variable that was never
/// set is 0. Keep one in game state, share it between dialogues, and set its variables from the game too. Nothing in it
/// depends on the player's language.
/// </summary>
public sealed class StoryState
{
    private readonly SortedDictionary<string, long> _values = new(StringComparer.Ordinal);

    public long this[string name]
    {
        get => _values.GetValueOrDefault(Named(name));
        // Two stories with the same values are the same, whether or not a variable was ever touched.
        set { if (value == 0) _values.Remove(Named(name)); else _values[Named(name)] = value; }
    }

    /// <summary>Every variable that is not 0, by name. Save these in a profile or a checkpoint and list them in the game's state.</summary>
    public IReadOnlyDictionary<string, long> Values => _values;

    public void Clear() => _values.Clear();

    /// <summary>Replace every variable with saved ones.</summary>
    public void Restore(IEnumerable<KeyValuePair<string, long>> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var saved = values.ToArray();
        _values.Clear();
        foreach (var (name, value) in saved) this[name] = value;
    }

    private static string Named(string name) =>
        StoryExpression.ValidName(name) ? name : throw new ArgumentException($"Invalid variable '{name}'. Start with a letter and use letters, digits, _ and dots.");
}
