using System.Text.Json.Nodes;

namespace Mantis.Game;

/// <summary>
/// One thing a playtest found. A fault is almost certainly wrong, a warning probably is, and a note is worth a look.
/// Tick is where to look first. See docs/playtest.md.
/// </summary>
internal sealed record PlaytestFault(string Code, string Severity, int? Tick, string Message, string Fix, JsonObject? Evidence = null, int? Until = null)
{
    public const string Fault = "fault", Warning = "warning", Note = "note";

    public JsonObject ToJson()
    {
        var json = new JsonObject { ["code"] = Code, ["severity"] = Severity };
        if (Tick is { } tick) (json["tick"], json["time"]) = (tick, Time(tick));
        if (Until is { } until) json["until"] = until;
        json["message"] = Message;
        json["fix"] = Fix;
        if (Evidence != null) json["evidence"] = Evidence;
        return json;
    }

    public static double Round(double value, int digits = 2) => double.IsFinite(value) ? Math.Round(value, digits) : 0;

    /// <summary>Minutes and seconds of a tick, as the sheet shows them.</summary>
    public static string Time(int tick) => FormattableString.Invariant($"{tick / 3600}:{tick / 60 % 60:00}.{tick % 60 / 6}");

    public static JsonArray List<T>(IEnumerable<T> items) => new([.. items.Select(Node)]);

    // Games built ahead of time have no serializer to ask, so name the types that lists hold.
    private static JsonNode? Node<T>(T item) => item switch
    {
        int n => JsonValue.Create(n), double d => JsonValue.Create(d), float f => JsonValue.Create(f), _ => JsonValue.Create(item?.ToString())
    };
}
