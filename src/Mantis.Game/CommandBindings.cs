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
        "PadDPadLeft", "PadDPadRight", "Comma", "Period", "Slash", "Semicolon", "Quote", "BracketLeft", "BracketRight",
        "Minus", "Equal", "Enter", .. Enumerable.Range(0, 10).Select(digit => $"Numpad{digit}")
    ]);

    /// <summary>
    /// One player's half of a shared keyboard: WASD and the keys around it. The mouse also belongs to this half. Give the
    /// other half <see cref="RightHand"/>. Controllers keep their default buttons in both.
    /// </summary>
    public static CommandBindings LeftHand { get; } = Create(Pads().Concat(new Dictionary<string, string>
    {
        ["KeyW"] = "Forward", ["KeyS"] = "Backward", ["KeyA"] = "Left", ["KeyD"] = "Right",
        ["KeyQ"] = "LeanLeft", ["KeyE"] = "LeanRight", ["Space"] = "Jump", ["ShiftLeft"] = "Sprint",
        ["KeyC"] = "Crouch", ["ControlLeft"] = "Crouch", ["KeyZ"] = "Prone", ["Mouse2"] = "Aim", ["KeyT"] = "Aim",
        ["Mouse0"] = "Fire", ["KeyG"] = "Fire", ["KeyF"] = "Interact", ["KeyR"] = "Reload", ["KeyV"] = "Vault",
        ["KeyX"] = "Use", ["Pause"] = "Pause", ["Tab"] = "Inventory"
    }));

    /// <summary>The other half: the arrow keys and the keys left of them.</summary>
    public static CommandBindings RightHand { get; } = Create(Pads().Concat(new Dictionary<string, string>
    {
        ["ArrowUp"] = "Forward", ["ArrowDown"] = "Backward", ["ArrowLeft"] = "Left", ["ArrowRight"] = "Right",
        ["Comma"] = "LeanLeft", ["Period"] = "LeanRight", ["Enter"] = "Jump", ["ShiftRight"] = "Sprint",
        ["ControlRight"] = "Crouch", ["KeyN"] = "Prone", ["KeyK"] = "Aim", ["KeyL"] = "Fire", ["Slash"] = "Interact",
        ["Semicolon"] = "Reload", ["KeyJ"] = "Vault", ["Quote"] = "Use", ["BracketRight"] = "Pause",
        ["BracketLeft"] = "Inventory"
    }));

    private static IEnumerable<KeyValuePair<string, string>> Pads() => Default.Map.Where(pair => IsPad(pair.Key));

    public IReadOnlyDictionary<string, string> Map { get; }

    private CommandBindings(Dictionary<string, string> controls) =>
        Map = new ReadOnlyDictionary<string, string>(controls);

    /// <summary>
    /// A project's own map from physical control to action, such as <c>["KeyI"] = "Forward"</c>. Several controls can
    /// share an action, and an action can have none.
    /// </summary>
    public static CommandBindings Create(IEnumerable<KeyValuePair<string, string>> controls)
    {
        var map = new Dictionary<string, string>();
        foreach (var (code, action) in controls)
        {
            if (!Codes.Contains(code)) throw new ArgumentException($"Unknown or reserved control '{code}'.");
            if (!Default.Map.Values.Contains(action)) throw new ArgumentException($"Unknown action '{action}'.");
            if (!map.TryAdd(code, action)) throw new ArgumentException($"'{code}' appears twice.");
        }
        return new(map);
    }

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

    /// <summary>File-safe project identifier, separate for each local player. Reuse the ID across builds to preserve user preferences.</summary>
    public static string StorageKey(string id, int player = 0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        // The first player keeps the key that a game for one player uses.
        if (player > 0) id += $"/player{player + 1}";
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
    public static CommandBindings Parse(string json) => Parse(json, Default);

    /// <summary>Accept only complete maps obtainable by moving or swapping the controls of a project's defaults.</summary>
    public static CommandBindings Parse(string json, CommandBindings defaults)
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
        if (!Slots(map).SequenceEqual(Slots(defaults.Map))) throw new InvalidDataException("Incomplete or invalid bindings.");
        return new(map);
    }
}
