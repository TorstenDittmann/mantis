using System.Text.Json;
using System.Text.Json.Nodes;

namespace Mantis.Game;

/// <summary>
/// Opt in to hearing about the crash that ended the previous run. The generated desktop host calls
/// <see cref="PreviousCrash"/> once, before the first reset of standalone live play. Show a message in Draw, for
/// example, and never let the report change the simulation. Replays, captures and headless runs never call it.
/// </summary>
public interface ICrashReportGame
{
    void PreviousCrash(CrashReport report);
}

/// <summary>The summary of a crash report file. The file at <see cref="Path"/> holds everything else as JSON.</summary>
/// <param name="Path">The report on this computer, for a player to attach to a bug report.</param>
/// <param name="Time">When the game crashed.</param>
/// <param name="Error">The exception's type, such as System.InvalidOperationException.</param>
/// <param name="Message">The exception's message, with user folders removed.</param>
/// <param name="Thread">The thread that threw, such as main.</param>
/// <param name="Tick">The tick the game had reached, or null before the first.</param>
public sealed record CrashReport(string Path, DateTimeOffset Time, string Error, string Message, string Thread, long? Tick)
{
    public const string Format = "mantis.crash/1";

    /// <summary>Read a report, or return null when the file is missing, damaged or something else.</summary>
    public static CrashReport? Read(string path)
    {
        try
        {
            if (JsonNode.Parse(File.ReadAllText(path)) is not JsonObject root || (string?)root["format"] != Format) return null;
            return new(System.IO.Path.GetFullPath(path), DateTimeOffset.Parse((string)root["time"]!, System.Globalization.CultureInfo.InvariantCulture),
                (string)root["error"]!["type"]!, (string)root["error"]!["message"]!, (string)root["thread"]!["name"]!, (long?)root["tick"]);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or FormatException
            or NullReferenceException or InvalidOperationException or ArgumentException)
        {
            return null;
        }
    }
}
