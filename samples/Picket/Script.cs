using System.Text.Json.Nodes;
using Mantis.Platform;

namespace Picket;

/// <summary>
/// Platform events to inject at given frames, so a test can drive the real event path on the desktop and
/// the same events headless. Each entry has a frame and one of key, mouse, motion, wheel, pad or axis,
/// for example <c>{"frame": 3, "key": "W", "down": true}</c> or <c>{"frame": 9, "motion": [40, 0]}</c>.
/// Keys, mouse buttons, pad buttons and axes use the names of the Mantis.Platform enums.
/// </summary>
public sealed class Script
{
    private readonly Dictionary<int, List<Event>> _frames = [];

    public IReadOnlyList<Event> At(int frame) => _frames.TryGetValue(frame, out var list) ? list : [];

    public static Script Load(string path)
    {
        var script = new Script();
        if (JsonNode.Parse(File.ReadAllText(path)) is not JsonArray entries) throw new InvalidDataException("Expected a list of events.");
        foreach (var node in entries)
        {
            if (node is not JsonObject entry) throw new InvalidDataException("Expected an event object.");
            int frame = (int)entry["frame"]!;
            bool down = entry["down"]?.GetValue<bool>() ?? true;
            T Parse<T>(string key) where T : struct, Enum =>
                Enum.TryParse<T>((string)entry[key]!, out var value) ? value : throw new InvalidDataException($"Unknown {key} '{entry[key]}'.");
            Event e = entry switch
            {
                _ when entry.ContainsKey("key") => down ? Event.KeyDown(Parse<Key>("key")) : Event.KeyUp(Parse<Key>("key")),
                _ when entry.ContainsKey("mouse") => down ? Event.MouseDown(Parse<MouseButton>("mouse")) : Event.MouseUp(Parse<MouseButton>("mouse")),
                _ when entry["motion"] is JsonArray { Count: 2 } m => Event.Motion((double)m[0]!, (double)m[1]!),
                _ when entry.ContainsKey("wheel") => new Event { Kind = EventKind.MouseWheel, Y = (double)entry["wheel"]! },
                _ when entry.ContainsKey("pad") => new Event
                {
                    Kind = down ? EventKind.PadButtonDown : EventKind.PadButtonUp, PadButton = Parse<PadButton>("pad")
                },
                _ when entry.ContainsKey("axis") => new Event
                {
                    Kind = EventKind.PadAxisMotion, PadAxis = Parse<PadAxis>("axis"), AxisValue = (short)(int)entry["value"]!
                },
                _ => throw new InvalidDataException("Each event needs key, mouse, motion, wheel, pad or axis.")
            };
            if (!script._frames.TryGetValue(frame, out var list)) script._frames[frame] = list = [];
            list.Add(e);
        }
        return script;
    }
}
