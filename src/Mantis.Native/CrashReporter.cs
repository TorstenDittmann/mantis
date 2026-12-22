using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.Graphics;

namespace Mantis.Native;

/// <summary>
/// Writes one JSON file when the game crashes, on any thread, and tells the next start about it. The generated
/// desktop host and <see cref="LoopHost"/> create one. A report stays on the player's computer: nothing sends it.
/// It holds the error, versions, system, graphics device, recent frame times, recent console output and, for a
/// game on the generated host, the inputs to play the crash again. User folders are cut from every text.
/// </summary>
public sealed class CrashReporter : IDisposable
{
    /// <summary>Reports kept per game. The oldest are deleted.</summary>
    public const int KeptReports = 10;
    private const int KeptFrames = 60, KeptFaults = 3;
    private const string Crash = "crash-", Fault = "audio-", Seen = "seen.txt";
    // Written for people first. Every value is data in a local file, never markup.
    private static readonly JsonWriterOptions Layout = new() { Indented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private static readonly JsonSerializerOptions Line = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private readonly Assembly? _assembly;
    private readonly int _main = Environment.CurrentManagedThreadId;
    private readonly Lock _gate = new();
    private readonly HashSet<string> _faults = [];
    private readonly LogTail _log = new();
    private readonly TextWriter _error, _output, _teedError, _teedOutput;
    private string _title;
    private string? _folder, _graphics, _graphicsVersion, _written;
    private readonly bool _ownFolder;
    private long _tick = -1;
    private bool _disposed;

    /// <summary>Start watching for crashes on every thread and remember recent console output.</summary>
    /// <param name="title">The game's title. It names the folder.</param>
    /// <param name="assembly">The assembly whose version the report names. Defaults to the entry assembly.</param>
    /// <param name="folder">Where reports go instead of <see cref="DefaultFolder"/>.</param>
    public CrashReporter(string title, Assembly? assembly = null, string? folder = null)
    {
        _title = title;
        _assembly = assembly ?? Assembly.GetEntryAssembly();
        _ownFolder = folder != null;
        _folder = folder != null ? Path.GetFullPath(folder) : DefaultFolder(title);
        (_error, _output) = (Console.Error, Console.Out);
        Console.SetError(new Tee(_error, _log));
        _teedError = Console.Error;
        Console.SetOut(ReferenceEquals(_output, _error) ? _teedError : new Tee(_output, _log));
        _teedOutput = Console.Out;
        AppDomain.CurrentDomain.UnhandledException += Unhandled;
        TaskScheduler.UnobservedTaskException += Unobserved;
    }

    /// <summary>
    /// <c>Mantis/Crashes/&lt;title&gt;</c> in the user's local application data, or null when the system has no such
    /// folder. The title is lowercase with dashes between words.
    /// </summary>
    public static string? DefaultFolder(string title)
    {
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify);
        if (string.IsNullOrEmpty(local)) return null;
        var name = new System.Text.StringBuilder();
        foreach (char c in title.ToLowerInvariant())
            if (char.IsLetterOrDigit(c)) name.Append(c);
            else if (name.Length > 0 && name[^1] != '-') name.Append('-');
        string slug = name.ToString(0, Math.Min(name.Length, 64)).Trim('-');
        return Path.Combine(local, "Mantis", "Crashes", slug.Length == 0 ? "game" : slug);
    }

    /// <summary>The folder with this game's reports, which exists once there is one. Null when the system offers none.</summary>
    public string? Folder => _folder;

    /// <summary>The game's title. A host that learns it late sets it here, which moves <see cref="Folder"/> with it.</summary>
    public string Title
    {
        get => _title;
        set
        {
            _title = value;
            if (!_ownFolder) _folder = DefaultFolder(value);
        }
    }

    /// <summary>A session that keeps its inputs. A crash report then holds them, for <c>mantis run --replay</c>.</summary>
    public GameSession? Session { get; set; }

    /// <summary>
    /// The game's own facts for the report, such as the level, the seed or its recorded commands. It runs on the
    /// thread that crashed while others may still run, so read simple values, take no locks and leave out anything
    /// personal. If it throws, the report says so and is written anyway.
    /// </summary>
    public Func<JsonNode?>? Details { get; set; }

    /// <summary>Note the graphics device and follow the host's frames, so a report can describe both after the host is gone.</summary>
    public void Attach(GpuHost host) => (_graphics, _graphicsVersion, Trace) = (host.Driver, host.DriverVersion, host.Trace);

    /// <summary>Where the report's recent frames come from.</summary>
    internal FrameTrace? Trace { get; set; }

    /// <summary>Call once per drawn frame with the current tick.</summary>
    public void Frame(long tick) => Volatile.Write(ref _tick, tick);

    /// <summary>Add a line to the log in the next report without printing it.</summary>
    public void Log(string message) => _log.Add(message);

    /// <summary>
    /// The newest crash since the last call that returned one, or null. Asking marks it as seen first, so a game
    /// that crashes while showing the message does not repeat it forever.
    /// </summary>
    public CrashReport? TakePrevious()
    {
        try
        {
            if (_folder == null || !Directory.Exists(_folder)) return null;
            string marker = Path.Combine(_folder, Seen);
            string seen = File.Exists(marker) ? File.ReadAllText(marker).Trim() : "";
            // Names start with the time, so they sort by it.
            string? newest = Reports(Crash).LastOrDefault();
            if (newest == null || string.CompareOrdinal(Path.GetFileName(newest), seen) <= 0) return null;
            File.WriteAllText(marker, Path.GetFileName(newest) + "\n");
            return CrashReport.Read(newest);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>
    /// Write the crash report for an exception that ends the game, and return its path. Errors that no code catches
    /// arrive here by themselves. Call it from a handler of your own that catches everything. Only the first crash of
    /// a run is written, and later calls return the same path. Returns null if the file cannot be written.
    /// </summary>
    public string? Report(Exception error)
    {
        // A second thread that crashes at the same time waits here, so the process outlives the first report.
        lock (_gate) return _written ??= Write(Crash, error, ThreadName(), fatal: true);
    }

    /// <summary>
    /// Report an audio error the game survived: a line on standard error, and one file per distinct error, at most
    /// three a run. <see cref="TakePrevious"/> skips these files.
    /// </summary>
    public string? Report(AudioFault fault)
    {
        lock (_gate)
        {
            string? path = null;
            if (_faults.Count < KeptFaults && _faults.Add($"{fault.Source} {fault.Error.GetType()} {fault.Error.TargetSite()}"))
                path = Write(Fault, fault.Error, "audio", fatal: false, fault.Source);
            return path;
        }
    }

    /// <summary>Report every error the mixer survived since the last call. Hosts call it once per frame.</summary>
    internal static void Drain(NativeAudio? audio, CrashReporter? reporter)
    {
        while (audio != null && audio.TryTakeFault(out var fault))
        {
            Console.Error.WriteLine($"Mantis audio: the {fault.Source} failed and was silenced. {fault.Error.GetType().Name}: {fault.Error.Message}");
            if (reporter?.Report(fault) is { } path) Console.Error.WriteLine($"Report: {path}");
        }
    }

    /// <summary>Report the audio errors the game survived since the last call.</summary>
    public void Check(NativeAudio audio) => Drain(audio, this);

    private void Unhandled(object sender, UnhandledExceptionEventArgs e)
    {
        var error = e.ExceptionObject as Exception ?? new InvalidOperationException($"Thrown object: {e.ExceptionObject}");
        if (Report(error) is { } path) _error.WriteLine($"Crash report: {path}");
    }

    // .NET keeps running after these, so they are only worth a line.
    private void Unobserved(object? sender, UnobservedTaskExceptionEventArgs e) =>
        _log.Add($"Unobserved task exception: {e.Exception.GetBaseException()}");

    private string ThreadName()
    {
        var thread = Thread.CurrentThread;
        return Environment.CurrentManagedThreadId == _main ? "main" : thread.IsThreadPoolThread ? "thread pool"
            : thread.Name is { Length: > 0 } name ? name : "unnamed worker";
    }

    private string[] Reports(string prefix) =>
        [.. Directory.GetFiles(_folder!, prefix + "*.json").Order(StringComparer.Ordinal)];

    private string? Write(string prefix, Exception error, string thread, bool fatal, string? source = null)
    {
        if (_folder == null) return null;
        try
        {
            Directory.CreateDirectory(_folder);
            var time = DateTimeOffset.UtcNow;
            // Two faults can fall in one millisecond. The later one takes the next free name, which still sorts by time.
            string path;
            for (var stamp = time; ; stamp = stamp.AddMilliseconds(1))
            {
                path = Path.Combine(_folder, string.Create(CultureInfo.InvariantCulture,
                    $"{prefix}{stamp:yyyyMMdd-HHmmss-fff}-{Environment.ProcessId}.json"));
                if (!File.Exists(path)) break;
            }
            // An interrupted write leaves a .tmp file, never half a report.
            string temporary = path + ".tmp";
            using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write))
            {
                using (var json = new Utf8JsonWriter(stream, Layout)) Write(json, time, error, thread, fatal, source);
                stream.WriteByte((byte)'\n');
                stream.Flush(flushToDisk: fatal);
            }
            File.Move(temporary, path);
            foreach (string old in Reports(prefix).SkipLast(KeptReports)) File.Delete(old);
            return path;
        }
        catch (Exception e)
        {
            // Failing to describe a crash must not hide the crash itself.
            try { _error.WriteLine($"Mantis could not write a crash report. {e.Message}"); } catch (Exception) { }
            return null;
        }
    }

    private void Write(Utf8JsonWriter json, DateTimeOffset time, Exception error, string thread, bool fatal, string? source)
    {
        json.WriteStartObject();
        json.WriteString("format", CrashReport.Format);
        json.WriteString("time", time.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture));
        json.WriteBoolean("fatal", fatal);
        long tick = Volatile.Read(ref _tick);
        if (Session is { } running) tick = running.Game.Tick;
        Section(json, "tick", () => tick < 0 ? null : JsonValue.Create(tick));
        Section(json, "error", () => new JsonObject
        {
            ["type"] = error.GetType().FullName, ["message"] = Scrub(error.Message), ["source"] = source,
            ["stack"] = Lines(error.ToString())
        });
        Section(json, "thread", () => new JsonObject { ["name"] = thread });
        Section(json, "game", () => new JsonObject
        {
            ["title"] = Title, ["version"] = Version(_assembly), ["build"] = Session?.Game.Build,
            ["module"] = _assembly?.ManifestModule.ModuleVersionId.ToString("N")
        });
        Section(json, "mantis", () => new JsonObject { ["version"] = Version(typeof(CrashReporter).Assembly) });
        Section(json, "assets", AssetVersion);
        Section(json, "system", () => new JsonObject
        {
            ["os"] = RuntimeInformation.OSDescription, ["runtimeIdentifier"] = RuntimeInformation.RuntimeIdentifier,
            ["architecture"] = RuntimeInformation.ProcessArchitecture.ToString(), ["runtime"] = RuntimeInformation.FrameworkDescription,
            ["processors"] = Environment.ProcessorCount,
            ["memoryMB"] = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes >> 20,
            ["processMB"] = Environment.WorkingSet >> 20, ["managedMB"] = GC.GetTotalMemory(false) >> 20
        });
        Section(json, "graphics", () => _graphics == null ? null : new JsonObject { ["device"] = _graphics, ["driver"] = _graphicsVersion });
        Frames(json);
        Section(json, "log", () => new JsonArray([.. _log.Snapshot().Select(line => (JsonNode)Scrub(line))]));
        Section(json, "details", () => Details?.Invoke() is { } details ? Clean(details) : null);
        if (fatal) Replay(json);
        json.WriteEndObject();
    }

    private void Frames(Utf8JsonWriter json)
    {
        json.WriteStartObject("frames");
        json.WriteNumber("drawn", Trace?.Frame ?? 0);
        // Oldest first and one frame per line, so the times before a crash can be compared at a glance.
        json.WriteStartArray("recent");
        try
        {
            var buffer = new MemoryStream();
            using (var recent = new Utf8JsonWriter(buffer))
            {
                recent.WriteStartObject();
                if (Trace is { } trace) trace.WriteRecent(recent, KeptFrames);
                recent.WriteEndObject();
            }
            if (JsonNode.Parse(buffer.ToArray())!["recentFrames"] is JsonArray frames)
                foreach (var frame in frames) json.WriteRawValue(frame!.ToJsonString());
        }
        catch (Exception) { /* Another thread may still be drawing. The rest of the report matters more. */ }
        json.WriteEndArray();
        json.WriteEndObject();
    }

    // One input per line. A few minutes of play stay readable and well under a megabyte.
    private void Replay(Utf8JsonWriter json)
    {
        JsonObject? replay;
        try { replay = Session?.CaptureInputs(); }
        catch (Exception) { replay = null; }
        if (replay == null)
        {
            json.WriteNull("replay");
            return;
        }
        json.WriteStartObject("replay");
        foreach (var (name, value) in replay)
        {
            if (name == "inputs") continue;
            json.WritePropertyName(name);
            value!.WriteTo(json);
        }
        json.WriteStartArray("inputs");
        foreach (var input in replay["inputs"]!.AsArray()) json.WriteRawValue(input!.ToJsonString(Line));
        json.WriteEndArray();
        json.WriteEndObject();
    }

    // A broken part of the game can break one section. The rest of the report still matters.
    private static void Section(Utf8JsonWriter json, string name, Func<JsonNode?> read)
    {
        JsonNode? value;
        try { value = read(); }
        catch (Exception e) { value = new JsonObject { ["unavailable"] = Scrub($"{e.GetType().Name}: {e.Message}") }; }
        json.WritePropertyName(name);
        if (value == null) json.WriteNullValue();
        else value.WriteTo(json);
    }

    private static string? Version(Assembly? assembly) =>
        assembly?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? assembly?.GetName().Version?.ToString();

    // Packs have a table of content hashes, so a hash of the tables names exactly what the player has installed.
    // Embedded assets are part of the game's module, which the report names already.
    private static JsonObject AssetVersion()
    {
        if (AssetPacks.Location is not { } folder) return new JsonObject { ["source"] = "embedded" };
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (string file in Directory.GetFiles(folder, "*" + AssetPack.Extension).Order(StringComparer.Ordinal))
        {
            using var stream = File.OpenRead(file);
            foreach (var entry in AssetPack.ReadTable(stream, stream.Length).Entries)
            {
                hash.AppendData(System.Text.Encoding.UTF8.GetBytes(entry.Path + "\0"));
                hash.AppendData(entry.Sha256);
            }
        }
        return new JsonObject { ["source"] = "packs", ["version"] = Convert.ToHexStringLower(hash.GetHashAndReset())[..16] };
    }

    private static JsonArray Lines(string text) =>
        new([.. Scrub(text).Split('\n').Select(line => line.TrimEnd()).Where(line => line.Length > 0).Select(line => (JsonNode)line)]);

    private static JsonNode? Clean(JsonNode? node) => node switch
    {
        JsonObject o => new JsonObject(o.Select(p => KeyValuePair.Create(p.Key, Clean(p.Value)))),
        JsonArray a => new JsonArray([.. a.Select(Clean)]),
        JsonValue v when v.TryGetValue<string>(out var text) => Scrub(text),
        _ => node?.DeepClone()
    };

    private static string Scrub(string text) =>
        Scrub(text, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile, Environment.SpecialFolderOption.DoNotVerify));

    /// <summary>Replace this user's folder, and any other user's folder in a path, with ~.</summary>
    internal static string Scrub(string text, string home)
    {
        home = home.TrimEnd('/', '\\');
        if (home.Length > 1)
            foreach (string form in new[] { home, home.Replace('\\', '/'), home.Replace("\\", "\\\\") }.Distinct())
                for (int at = 0; (at = text.IndexOf(form, at, StringComparison.OrdinalIgnoreCase)) >= 0;)
                {
                    int end = at + form.Length;
                    if (end < text.Length && (char.IsLetterOrDigit(text[end]) || text[end] is '-' or '_' or '.')) at = end;
                    else text = string.Concat(text.AsSpan(0, at++), "~", text.AsSpan(end));
                }
        foreach (string parent in new[] { "/Users/", "/home/", "\\Users\\", "\\\\Users\\\\" })
            for (int at = 0; (at = text.IndexOf(parent, at, StringComparison.OrdinalIgnoreCase)) >= 0;)
            {
                int start = at, name = at + parent.Length;
                if (start >= 2 && text[start - 1] == ':' && char.IsAsciiLetter(text[start - 2])) start -= 2;
                // A folder of this name inside another path, such as assets/home/, is not a user's.
                else if (start > 0 && (char.IsLetterOrDigit(text[start - 1]) || text[start - 1] is '~' or '.' or '_' or '-'))
                {
                    at = name;
                    continue;
                }
                // Names can hold spaces, so prefer the next separator on the line over the next space.
                int end = name, stop = -1;
                while (end < text.Length && text[end] is not ('/' or '\\' or '\n' or '\r' or '"' or '\'' or ':' or '<' or '>' or '|'))
                {
                    if (stop < 0 && char.IsWhiteSpace(text[end])) stop = end;
                    end++;
                }
                if (stop >= 0 && (end == text.Length || text[end] is not ('/' or '\\'))) end = stop;
                text = string.Concat(text.AsSpan(0, start), "~", text.AsSpan(end));
                at = start + 1;
            }
        return text;
    }

    /// <summary>Stop watching. An exception that is thrown later leaves no report.</summary>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        AppDomain.CurrentDomain.UnhandledException -= Unhandled;
        TaskScheduler.UnobservedTaskException -= Unobserved;
        if (ReferenceEquals(Console.Error, _teedError)) Console.SetError(_error);
        if (ReferenceEquals(Console.Out, _teedOutput)) Console.SetOut(_output);
    }

    /// <summary>The last lines written, each cut to a sensible length.</summary>
    private sealed class LogTail
    {
        private const int KeptLines = 100, MaxLine = 400;
        private readonly Queue<string> _lines = [];
        private readonly System.Text.StringBuilder _open = new();

        public void Append(ReadOnlySpan<char> text)
        {
            lock (_lines)
                while (!text.IsEmpty)
                {
                    int end = text.IndexOf('\n');
                    var part = end < 0 ? text : text[..end];
                    _open.Append(part[..Math.Min(part.Length, MaxLine - _open.Length)]);
                    if (end < 0) return;
                    Close();
                    text = text[(end + 1)..];
                }
        }

        public void Add(string message)
        {
            lock (_lines)
            {
                if (_open.Length > 0) Close();
                Append(message);
                Close();
            }
        }

        private void Close()
        {
            if (_lines.Count == KeptLines) _lines.Dequeue();
            _lines.Enqueue(_open.ToString().TrimEnd('\r'));
            _open.Clear();
        }

        public string[] Snapshot()
        {
            lock (_lines) return _open.Length == 0 ? [.. _lines] : [.. _lines, _open.ToString()];
        }
    }

    private sealed class Tee(TextWriter inner, LogTail log) : TextWriter(inner.FormatProvider)
    {
        public override System.Text.Encoding Encoding => inner.Encoding;
        public override void Write(char value)
        {
            inner.Write(value);
            log.Append([value]);
        }
        public override void Write(char[] buffer, int index, int count) => Write(buffer.AsSpan(index, count));
        public override void Write(ReadOnlySpan<char> buffer)
        {
            inner.Write(buffer);
            log.Append(buffer);
        }
        public override void Write(string? value) => Write(value.AsSpan());
        public override void WriteLine() => Write(CoreNewLine);
        public override void WriteLine(string? value)
        {
            inner.WriteLine(value);
            log.Append(value);
            log.Append("\n");
        }
        public override void Flush() => inner.Flush();
    }
}

file static class ExceptionSite
{
    /// <summary>The top frame's text, which tells two errors of one type apart without reflection.</summary>
    public static string TargetSite(this Exception error) => error.StackTrace is { } stack ? stack.Split('\n', 2)[0].Trim() : "";
}
