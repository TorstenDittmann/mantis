using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.Native;
// Only this name, so that a type of the game called Task or Program does not hide one that the host uses.
using ProjectGame = MantisProject.ProjectGame;

// Applies assets prepared by `mantis play --watch`. The CLI writes a small signal file after each
// preparation. The host loads the named snapshot, rebuilds the game at the current tick and keeps
// the running version whenever any step fails, so the last good frame stays on screen.
internal sealed class Reloader(string signal, string? captures, string? profiles, GameSession session, NativeHost host,
    TextWriter output, Func<(bool Is3D, float Aspect, float Yaw)> view, Action<Mantis.Game.Game> adopt, string title)
{
    internal sealed class Outcome
    {
        public required long Revision { get; init; }
        public required JsonObject Event { get; set; }
        public Assets? PreviousAssets { get; init; }
        public Mantis.Game.Game? PreviousGame { get; init; }
    }

    // Compiler messages quote source text. Keep them readable in the JSON lines.
    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(100);
    private DateTime _stamp;
    private TimeSpan _next;
    private long _revision;

    public Outcome? Poll(TimeSpan now)
    {
        if (now < _next) return null;
        _next = now + Interval;
        JsonObject? signalData;
        DateTime stamp;
        try
        {
            if (!File.Exists(signal)) return null;
            stamp = File.GetLastWriteTimeUtc(signal);
            if (stamp == _stamp) return null;
            signalData = JsonNode.Parse(File.ReadAllText(signal)) as JsonObject;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return null; // The CLI replaces the file atomically. Try again at the next poll.
        }
        _stamp = stamp;
        if (signalData?["revision"]?.GetValue<long>() is not long revision || revision <= _revision) return null;
        _revision = revision;
        if (signalData["status"]?.GetValue<string>() != "ready")
            return Rejected(revision, signalData["error"]?.GetValue<string>() ?? "Preparation failed.");

        var assembly = typeof(ProjectGame).Assembly;
        var previous = Assets.Load(assembly);
        var running = session.Game;
        var profile = profiles != null && running is IProfileGame { Profile.Enabled: true } saved ? saved.Profile : null;
        Mantis.Game.Game? fresh = null;
        try
        {
            string directory = signalData["assets"]?.GetValue<string>() ?? throw new InvalidDataException("No assets directory.");
            var edited = Assets.LoadDirectory(directory);
            // Groups the running game loaded come back from the edited files before the game is rebuilt,
            // so its LoadGroup calls complete at once and the reload lands on the same tick.
            edited.RestoreGroups(previous);
            Assets.Replace(assembly, edited);
            fresh = new ProjectGame();
            if (profile != null && fresh is IProfileGame next)
            {
                profile.Close();
                next.Profile.OpenFiles(profiles!);
            }
            var (is3D, aspect, yaw) = view();
            var result = session.Reload(fresh, game =>
            {
                game.Output = new(host.Width, host.Height);
                game.Draw(is3D, aspect, yaw);
            });
            adopt(session.Game);
            return new Outcome
            {
                Revision = revision, PreviousAssets = previous, PreviousGame = running,
                Event = new JsonObject
                {
                    ["event"] = "reloaded", ["revision"] = revision, ["tick"] = result.Tick,
                    ["method"] = JsonNamingPolicy.CamelCase.ConvertName(result.Method.ToString()),
                    ["elapsedMs"] = Math.Round(result.ElapsedMs, 3), ["state"] = session.Game.State
                }
            };
        }
        catch (Exception e)
        {
            Assets.Replace(assembly, previous);
            if (profile != null)
            {
                (fresh as IProfileGame)?.Profile.Close();
                if (!profile.Enabled) profile.OpenFiles(profiles!);
            }
            return Rejected(revision, Describe(e));
        }
    }

    /// <summary>Draw the first frame after an outcome. A new version that cannot draw is rolled back.</summary>
    public void Present(Outcome outcome, float blend)
    {
        string? capture = captures == null ? null : Path.Combine(captures, $"{outcome.Revision:D4}.png");
        if (capture != null)
        {
            Directory.CreateDirectory(captures!);
            File.Delete(capture);
        }
        try
        {
            Draw(capture, blend);
        }
        catch (Exception e) when (outcome.PreviousGame != null)
        {
            Assets.Replace(typeof(ProjectGame).Assembly, outcome.PreviousAssets!);
            session.Reload(outcome.PreviousGame);
            adopt(session.Game);
            outcome.Event = Rejected(outcome.Revision, Describe(e)).Event;
            Draw(capture, blend);
        }
        if (capture != null) outcome.Event["capture"] = capture;
        bool failed = outcome.Event["event"]!.GetValue<string>() == "rejected";
        host.SetTitle(failed ? $"{title} · reload failed, showing the last good version" : title);
        if (failed) Console.Error.WriteLine($"Mantis hot reload: {outcome.Event["error"]}");
        output.WriteLine(outcome.Event.ToJsonString(Json));
        output.Flush();
    }

    private void Draw(string? capture, float blend)
    {
        var (is3D, aspect, yaw) = view();
        session.Game.Output = new(host.Width, host.Height);
        host.Draw(session.Game.DrawFrame(is3D, aspect, yaw, blend), capture);
    }

    private Outcome Rejected(long revision, string error) => new()
    {
        Revision = revision,
        Event = new JsonObject
        {
            ["event"] = "rejected", ["revision"] = revision, ["tick"] = session.Game.Tick, ["error"] = error
        }
    };

    private static string Describe(Exception e) => e.GetBaseException().Message;
}
