using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;

namespace Mantis.TestSupport;

/// <summary>
/// Follow the log of an app on a device, emulator or simulator and read the reports that it writes when it starts with
/// MANTIS_REPORT_FRAMES. See Mantis.Native's PhonePlayer.
/// </summary>
public sealed class PhoneReports : IDisposable
{
    private readonly Process _process;
    private readonly StringBuilder _log = new(), _parts = new();
    private readonly Lock _gate = new();
    private JsonNode? _latest;

    public PhoneReports(string file, IEnumerable<string> args, IReadOnlyDictionary<string, string>? environment = null)
    {
        var start = new ProcessStartInfo(file, args) { RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true };
        foreach (var (key, value) in environment ?? new Dictionary<string, string>()) start.Environment[key] = value;
        _process = Process.Start(start)!;
        _process.OutputDataReceived += (_, e) => Read(e.Data);
        _process.ErrorDataReceived += (_, e) => Read(e.Data);
        _process.BeginOutputReadLine();
        _process.BeginErrorReadLine();
    }

    private void Read(string? line)
    {
        if (line == null) return;
        lock (_gate)
        {
            const string Mark = "MANTIS-REPORT ";
            int at = line.IndexOf(Mark, StringComparison.Ordinal);
            if (at < 0)
            {
                _log.AppendLine(line);
                return;
            }
            var fields = line[(at + Mark.Length)..].TrimEnd('\r').Split(' ', 3);
            if (fields[0] == "0") _parts.Clear();
            _parts.Append(fields[2]);
            if (fields[1] != "end") return;
            // The log can lose a line. The next report comes soon.
            try { _latest = JsonNode.Parse(_parts.ToString()); }
            catch (System.Text.Json.JsonException) { }
        }
    }

    /// <summary>Everything else the app logged.</summary>
    public string Log { get { lock (_gate) return _log.ToString(); } }

    /// <summary>Wait for a report for which something holds.</summary>
    public JsonNode Until(string what, Func<JsonNode, bool> holds, int seconds = 120, Action? again = null)
    {
        var timer = Stopwatch.StartNew();
        JsonNode? last = null;
        for (int turn = 1; timer.Elapsed.TotalSeconds < seconds; turn++)
        {
            lock (_gate) last = _latest?.DeepClone();
            if (last != null && holds(last)) return last;
            Thread.Sleep(200);
            if (turn % 50 == 0) again?.Invoke();
        }
        string log = Log;
        throw new InvalidOperationException($"Waited {seconds} seconds in vain: {what}.\nLast report: {last?.ToJsonString()}\nLog: {log[Math.Max(0, log.Length - 12000)..]}");
    }

    /// <summary>Fail unless a picture of the screen shows more than one flat color.</summary>
    public static void HasPicture(Rgb picture, string what)
    {
        var colors = new HashSet<int>();
        for (int y = 0; y < picture.Height; y += 8)
            for (int x = 0; x < picture.Width; x += 8)
            {
                var (r, g, b) = picture.Pixel(x, y);
                colors.Add(r >> 3 << 10 | g >> 3 << 5 | b >> 3);
            }
        Check.That(colors.Count > 60, $"{what} shows only {colors.Count} colors");
    }

    public void Dispose()
    {
        if (!_process.HasExited) _process.Kill(entireProcessTree: true);
        _process.WaitForExit();
        _process.Dispose();
    }
}
