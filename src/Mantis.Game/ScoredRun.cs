using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Core;

namespace Mantis.Game;

/// <summary>
/// A game whose score a server can check. Live hosts hand over every finished run, the game sends it to its server, and
/// <see cref="RunChecker"/> plays it again there. See docs/high-scores.md.
/// </summary>
public interface IScoredGame
{
    /// <summary>The score so far. It may depend only on the seed, the inputs and <see cref="RunSettings"/>.</summary>
    long Score { get; }

    /// <summary>
    /// Whether the score is final. Override it in a game that goes back to its menu after a try and so never completes.
    /// </summary>
    bool RunOver => this is Game { IsComplete: true };

    /// <summary>
    /// Called in live play on the tick that ends a run, for example to send it. Replays, captures, headless runs and the
    /// checker never call it. Do not change the simulation here.
    /// </summary>
    void RunEnded(ScoredRun run) { }

    /// <summary>
    /// What a run starts with besides the seed and may change a tick, such as a look speed from the player's profile.
    /// Read after the reset and sent along with the run. Null when there is nothing.
    /// </summary>
    JsonObject? RunSettings => null;

    /// <summary>
    /// The checker calls this before the reset with the <see cref="RunSettings"/> of a run that has some. They come from a
    /// stranger: throw an <see cref="InvalidDataException"/> for anything that your settings menu does not offer.
    /// </summary>
    void UseRunSettings(JsonObject settings) => throw new InvalidDataException("This game takes no settings.");
}

/// <summary>The seed and every input of one run, with the score that the player's copy of the game counted.</summary>
public sealed class ScoredRun
{
    public const string Format = "mantis.run/1";
    /// <summary>The longest run that a host hands over, one hour.</summary>
    public const int MaxTicks = TraceArchive.MaxTick;
    internal const int MaxSettingsBytes = 4096;
    // Above this, float arithmetic in a game could reach infinity. No device turns this far.
    private const double MaxLook = 100_000;

    private readonly JsonObject? _settings;
    internal ScheduledInput<GameInput>[]? Inputs { get; private init; }
    internal ScheduledInput<PlayerCommand>[]? Commands { get; private init; }
    internal ScheduledInput<PartyCommand>[]? Party { get; private init; }

    public string Title { get; }
    /// <summary>Version from the project file of the game that was played.</summary>
    public string Version { get; }
    public int Seed { get; }
    public int Ticks { get; }
    /// <summary>What the player's copy counted. Only a checker can tell whether it is true.</summary>
    public long Score { get; }
    internal JsonObject? Settings => _settings;

    private ScoredRun(string title, string version, int seed, int ticks, long score, JsonObject? settings) =>
        (Title, Version, Seed, Ticks, Score, _settings) = (title, version, seed, ticks, score, settings);

    internal static ScoredRun Of(Game game, JsonObject? settings, List<ScheduledInput<GameInput>>? inputs,
        List<ScheduledInput<PlayerCommand>>? commands, List<ScheduledInput<PartyCommand>>? party) =>
        new(game.Title, VersionOf(game), game.Seed, game.Tick, ((IScoredGame)game).Score, settings)
        {
            Inputs = inputs?.ToArray(), Commands = commands?.ToArray(), Party = party?.ToArray()
        };

    internal static string VersionOf(Game game) => game.GetType().Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "";

    /// <summary>
    /// The run as JSON. A run with the mouse takes about 100 bytes per tick, so prefer <see cref="ToBytes"/> for sending.
    /// It holds the text that the player typed, if the game asks for any.
    /// </summary>
    public string ToJson() => Encoding.UTF8.GetString(Write(Score));

    /// <summary>The same JSON, compressed with gzip. The checker reads both.</summary>
    public byte[] ToBytes()
    {
        using var small = new MemoryStream();
        using (var gzip = new GZipStream(small, CompressionLevel.Optimal, leaveOpen: true)) gzip.Write(Write(Score));
        return small.ToArray();
    }

    /// <summary>The same for two runs with the same inputs, however they were written and whatever score they claim.</summary>
    internal string Fingerprint() => Convert.ToHexStringLower(SHA256.HashData(Write(0)));

    private byte[] Write(long score)
    {
        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer))
        {
            json.WriteStartObject();
            json.WriteString("format", Format);
            json.WriteString("title", Title);
            json.WriteString("version", Version);
            json.WriteNumber("seed", Seed);
            json.WriteNumber("ticks", Ticks);
            json.WriteNumber("score", score);
            if (_settings != null)
            {
                json.WritePropertyName("settings");
                _settings.WriteTo(json);
            }
            json.WriteStartArray("inputs");
            if (Party != null) Lines(json, Party, input => input.ToJson());
            else if (Commands != null) Lines(json, Commands, input => input.ToJson());
            else Lines(json, Inputs ?? [], input => JsonValue.Create(TraceData.Name(input)));
            json.WriteEndArray();
            json.WriteEndObject();
        }
        return buffer.ToArray();
    }

    // Equal neighbors share an entry, as in a RecordedPlay.
    private static void Lines<T>(Utf8JsonWriter json, ScheduledInput<T>[] inputs, Func<T, JsonNode> write) where T : struct
    {
        for (int i = 0; i < inputs.Length;)
        {
            int from = i;
            while (++i < inputs.Length && inputs[i].Tick == inputs[i - 1].Tick + 1
                && EqualityComparer<T>.Default.Equals(inputs[i].Input, inputs[from].Input)) { }
            json.WriteStartObject();
            json.WriteNumber("tick", inputs[from].Tick);
            json.WriteNumber("ticks", i - from);
            json.WritePropertyName("input");
            write(inputs[from].Input).WriteTo(json);
            json.WriteEndObject();
        }
    }

    /// <summary>
    /// Read a run from a stranger. Everything is checked against the policy before it takes memory or time. Throws a
    /// <see cref="RefusedRun"/> for a run that is not for this game and policy, and other exceptions for damaged data.
    /// </summary>
    internal static ScoredRun Parse(ReadOnlyMemory<byte> data, Game game, RunPolicy policy)
    {
        if (data.Length > policy.MaxBytes) throw TooLarge(policy);
        if (data.Span is [0x1f, 0x8b, ..]) data = Unpack(data, policy);
        using var document = JsonDocument.Parse(data, new() { AllowDuplicateProperties = false, MaxDepth = 16 });
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || Text("format") != Format)
            throw new InvalidDataException($"Expected a {Format} object.");
        if (Text("title") != game.Title) throw new RefusedRun(RunProblem.OtherGame, $"The run is not from {game.Title}.");
        string version = VersionOf(game);
        if (Text("version") != version) throw new RefusedRun(RunProblem.OtherVersion, $"The run is not from version {version} of the game.");
        int seed = Number("seed"), ticks = Number("ticks");
        if (policy.Seed is { } wanted && seed != wanted) throw new RefusedRun(RunProblem.WrongSeed, $"Expected seed {wanted}.");
        if (ticks < 1) throw new InvalidDataException("A run has at least one tick.");
        if (ticks > policy.MaxTicks) throw new RefusedRun(RunProblem.TooLong, $"A run may have at most {policy.MaxTicks} ticks.");
        if (!root.TryGetProperty("score", out var claim) || claim.ValueKind != JsonValueKind.Number || !claim.TryGetInt64(out long score))
            throw new InvalidDataException("Missing or invalid 'score'.");
        JsonObject? settings = null;
        if (root.TryGetProperty("settings", out var given))
        {
            if (given.ValueKind != JsonValueKind.Object || given.GetRawText().Length > MaxSettingsBytes)
                throw new InvalidDataException($"Expected settings of at most {MaxSettingsBytes} bytes.");
            settings = (JsonObject)JsonNode.Parse(given.GetRawText())!;
        }
        if (!root.TryGetProperty("inputs", out var list) || list.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException("Missing or invalid 'inputs'.");
        return new(game.Title, version, seed, ticks, score, settings)
        {
            Party = game is PartyGame ? Read(list, ticks, node => Limited(PartyCommand.Parse(node))) : null,
            Commands = game is CommandGame and not PartyGame ? Read(list, ticks, node => Limited(PlayerCommand.Parse(node))) : null,
            Inputs = game is CommandGame ? null : Read(list, ticks, TraceData.Input)
        };

        string? Text(string name) => root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() : throw new InvalidDataException($"Missing or invalid '{name}'.");
        int Number(string name) => root.TryGetProperty(name, out var value) ? Whole(value, name) : throw new InvalidDataException($"Missing '{name}'.");
    }

    private static int Whole(JsonElement value, string name) => value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number)
        ? number : throw new InvalidDataException($"Invalid '{name}'.");

    private static ScheduledInput<T>[] Read<T>(JsonElement list, int last, Func<JsonNode?, T> parse) where T : struct
    {
        var inputs = new List<ScheduledInput<T>>();
        int next = 1;
        foreach (var item in list.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty("tick", out var from)
                || !item.TryGetProperty("ticks", out var length) || !item.TryGetProperty("input", out var value))
                throw new InvalidDataException("An input needs tick, ticks and input.");
            int tick = Whole(from, "tick"), ticks = Whole(length, "ticks");
            // This also bounds the number of entries and what they unfold to.
            if (tick < next || ticks < 1 || ticks > last || tick > last - ticks + 1)
                throw new InvalidDataException($"The input at tick {tick} is out of order.");
            var input = parse(value.ValueKind == JsonValueKind.Object ? JsonObject.Create(value) : JsonValue.Create(value));
            next = tick + ticks;
            if (EqualityComparer<T>.Default.Equals(input, default)) continue;
            for (int i = 0; i < ticks; i++) inputs.Add(new(tick + i, input));
        }
        return [.. inputs];
    }

    private static PlayerCommand Limited(PlayerCommand command) => Math.Abs(command.LookX) <= MaxLook && Math.Abs(command.LookY) <= MaxLook
        ? command : throw new InvalidDataException("No device turns this far in one tick.");

    private static PartyCommand Limited(PartyCommand party)
    {
        for (int i = 0; i < PartyCommand.MaxPlayers; i++) Limited(party[i]);
        return party;
    }

    // A few kilobytes of gzip can hold gigabytes.
    private static byte[] Unpack(ReadOnlyMemory<byte> data, RunPolicy policy)
    {
        using var gzip = new GZipStream(new MemoryStream(data.ToArray()), CompressionMode.Decompress);
        return ReadAtMost(gzip, policy) ?? throw TooLarge(policy);
    }

    /// <summary>Everything in a stream, or null when it holds more than the policy allows.</summary>
    internal static byte[]? ReadAtMost(Stream stream, RunPolicy policy)
    {
        using var bytes = new MemoryStream();
        var part = new byte[64 * 1024];
        for (int n; (n = stream.Read(part)) > 0;)
        {
            if (bytes.Length + n > policy.MaxBytes) return null;
            bytes.Write(part, 0, n);
        }
        return bytes.ToArray();
    }

    internal static RefusedRun TooLarge(RunPolicy policy) => new(RunProblem.TooLarge, $"A run may have at most {policy.MaxBytes} bytes.");
}

internal sealed class RefusedRun(RunProblem problem, string message) : Exception(message)
{
    public RunProblem Problem => problem;
}

public sealed partial class GameSession
{
    // Whether to hand over runs, whether part of this one came from a recording, and whether it was over a tick ago.
    private bool _reports, _followed, _over;
    private JsonObject? _runSettings;

    /// <summary>
    /// Hand each run that a player finishes to <see cref="IScoredGame.RunEnded"/>. Hosts call it once before live play.
    /// It does nothing for other games. Runs that followed a recording or took longer than
    /// <see cref="ScoredRun.MaxTicks"/> are left out.
    /// </summary>
    public void ReportRuns()
    {
        if (Game is not IScoredGame || _reports) return;
        _reports = true;
        // Keep more than a crash report needs. Zero already keeps everything.
        if (!_history || _historyLimit != 0) _historyLimit = ScoredRun.MaxTicks;
        _history = true;
        if (Game.Tick == 0) RestartHistory();
    }

    /// <summary>The run up to the current tick, recorded or live. Null for a game without a score or an incomplete history.</summary>
    internal ScoredRun? CaptureRun()
    {
        lock (_historyGate)
            return Game is IScoredGame && HasInputHistory ? ScoredRun.Of(Game, _runSettings, _inputLog, _commandLog, _partyLog) : null;
    }

    private void StartRun()
    {
        (_followed, _over) = (Game.Tick != 0, false);
        _runSettings = Game.Tick == 0 && Game is IScoredGame scored ? scored.RunSettings?.DeepClone() as JsonObject : null;
    }

    private void ReportRun()
    {
        if (!_reports || Game is not IScoredGame game) return;
        bool over = game.RunOver;
        if (over && !_over && !_followed && Game.Tick <= ScoredRun.MaxTicks && CaptureRun() is { } run) game.RunEnded(run);
        _over = over;
    }
}
