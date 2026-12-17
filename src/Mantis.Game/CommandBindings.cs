using System.Collections.ObjectModel;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Mantis.Game;

/// <summary>Immutable physical control assignments for the live hosts of a CommandGame.</summary>
public sealed class CommandBindings
{
    public static CommandBindings Default { get; } = new(new()
    {
        ["KeyW"] = "Forward", ["ArrowUp"] = "Forward",
        ["KeyS"] = "Backward", ["ArrowDown"] = "Backward",
        ["KeyA"] = "Left", ["ArrowLeft"] = "Left",
        ["KeyD"] = "Right", ["ArrowRight"] = "Right",
        ["KeyQ"] = "LeanLeft", ["PadLeftShoulder"] = "LeanLeft",
        ["KeyE"] = "LeanRight", ["PadRightShoulder"] = "LeanRight",
        ["Space"] = "Jump", ["PadSouth"] = "Jump",
        ["ShiftLeft"] = "Sprint", ["ShiftRight"] = "Sprint", ["PadLeftStick"] = "Sprint",
        ["KeyC"] = "Crouch", ["ControlLeft"] = "Crouch", ["ControlRight"] = "Crouch", ["PadEast"] = "Crouch",
        ["KeyZ"] = "Prone", ["PadRightStick"] = "Prone",
        ["Mouse2"] = "Aim", ["PadLeftTrigger"] = "Aim",
        ["Mouse0"] = "Fire", ["PadRightTrigger"] = "Fire",
        ["KeyF"] = "Interact", ["PadNorth"] = "Interact",
        ["KeyR"] = "Reload", ["PadWest"] = "Reload",
        ["KeyV"] = "Vault", ["PadDPadUp"] = "Vault",
        ["KeyX"] = "Use", ["PadDPadDown"] = "Use",
        ["Pause"] = "Pause", ["PadStart"] = "Pause",
        ["Tab"] = "Inventory", ["PadBack"] = "Inventory"
    });

    // Only portable physical controls, excluding system keys and player shortcuts.
    public static IReadOnlyList<string> Codes { get; } = Array.AsReadOnly<string>([
        .. "ABCDEFGHIJKLNOQRSTUVWXYZ".Select(letter => $"Key{letter}"),
        .. Default.Map.Keys.Where(key => !key.StartsWith("Key", StringComparison.Ordinal)),
        "PadDPadLeft", "PadDPadRight"
    ]);

    public IReadOnlyDictionary<string, string> Map { get; }

    private CommandBindings(Dictionary<string, string> controls) =>
        Map = new ReadOnlyDictionary<string, string>(controls);

    public static bool IsPad(string code) => code.StartsWith("Pad", StringComparison.Ordinal);

    /// <summary>Move one assignment to an unused control, or explicitly exchange two assignments.</summary>
    public CommandBindings Remap(string from, string to, bool swap = false)
    {
        if (!Map.ContainsKey(from)) throw new ArgumentException($"'{from}' has no binding.");
        if (!Codes.Contains(to)) throw new ArgumentException($"Unknown or reserved control '{to}'.");
        if (IsPad(from) != IsPad(to)) throw new ArgumentException("Choose a control on the same device.");
        if (from == to) return this;
        if (Map.TryGetValue(to, out string? other) && !swap)
            throw new ArgumentException($"'{to}' already controls {other}. Swap explicitly to exchange the bindings.");
        return new(Map.ToDictionary(pair => pair.Key == from ? to : pair.Key == to ? from : pair.Key, pair => pair.Value));
    }

    /// <summary>File-safe project identifier. Reuse the ID across builds to preserve user preferences.</summary>
    public static string StorageKey(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return "mantis.bindings.v1." + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(id)));
    }

    public string ToJson()
    {
        var result = new JsonObject();
        foreach (var pair in Map) result[pair.Key] = pair.Value;
        return result.ToJsonString();
    }

    public const int MaxLength = 8192;

    /// <summary>Accept only complete maps obtainable by moving or swapping valid controls.</summary>
    public static CommandBindings Parse(string json)
    {
        if (json.Length > MaxLength) throw new InvalidDataException("Bindings too large.");
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("Expected a bindings object.");
        var map = new Dictionary<string, string>();
        foreach (var pair in document.RootElement.EnumerateObject())
        {
            if (!Codes.Contains(pair.Name) || pair.Value.ValueKind != JsonValueKind.String ||
                !map.TryAdd(pair.Name, pair.Value.GetString()!))
                throw new InvalidDataException($"Invalid or duplicate binding for '{pair.Name}'.");
        }
        // Preserve the number of aliases per action and per device family.
        static IEnumerable<(string, bool)> Slots(IReadOnlyDictionary<string, string> entries) =>
            entries.Select(pair => (pair.Value, IsPad(pair.Key))).Order();
        if (!Slots(map).SequenceEqual(Slots(Default.Map))) throw new InvalidDataException("Incomplete or invalid bindings.");
        return new(map);
    }
}
