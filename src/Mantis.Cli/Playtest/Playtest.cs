using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Game;

namespace Mantis.Cli;

/// <summary>
/// Play a game's replay and report what is likely wrong with it. The headless host plays, listens and looks at the
/// geometry, the desktop host draws, and a browser loads the exported page. Each part works without the others.
/// </summary>
internal sealed partial class GameProject
{
    private const string PlaytestFormat = "mantis.playtest/1", SheetName = "sheet.png", ReportName = "report.json";

    private sealed record PlaytestOptions(string Out, string? From, string? Seed, int? Until, int Pictures, int Players, int Width, int Height, string Quality,
        int Budget, bool Web, string? Page, bool NoBuild, string Cheater);

    private static PlaytestOptions ParsePlaytest(string path, string[] args)
    {
        var values = new Dictionary<string, string>();
        bool web = false, noBuild = false;
        for (int i = 1; i < args.Length; i++)
        {
            string name = args[i];
            if (name == "--web") { web = true; continue; }
            if (name == "--no-build") { noBuild = true; continue; }
            if (name is not ("--out" or "--from" or "--seed" or "--until" or "--pictures" or "--players" or "--cheater" or "--width" or "--height" or "--quality" or "--budget" or "--page"))
                throw new ArgumentException($"Unknown playtest option '{name}'.");
            if (i + 1 == args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal)) throw new ArgumentException($"Missing value for {name}.");
            if (!values.TryAdd(name, args[++i])) throw new ArgumentException($"Repeated option '{name}'.");
        }
        string? Text(string name) => values.GetValueOrDefault(name);
        int? Number(string name, int min, int max) => Text(name) is not { } value ? null
            : int.TryParse(value, CultureInfo.InvariantCulture, out int n) && n >= min && n <= max ? n
            : throw new ArgumentException($"{name} expects an integer from {min} to {max}.");
        if (Text("--from") != null && Text("--seed") != null) throw new ArgumentException("--from already supplies the seed.");
        if (web && Text("--page") != null) throw new ArgumentException("Use --web to export a page, or --page for one that exists.");
        Number("--seed", int.MinValue, int.MaxValue);
        if (Text("--page") is { } page && !File.Exists(Path.Combine(page, "index.html"))) throw new ArgumentException($"No index.html in '{page}'.");
        string quality = Text("--quality") ?? "auto";
        if (quality is not ("auto" or "review" or "standard" or "cinematic")) throw new ArgumentException("--quality expects auto, review, standard or cinematic.");
        string cheater = Text("--cheater") ?? "auto";
        if (cheater is not ("auto" or "on" or "off")) throw new ArgumentException("--cheater expects auto, on or off.");
        string? target = Text("--out");
        if (target != null && Path.Exists(target)) throw new ArgumentException("Choose a new directory for --out.");
        for (int n = 1; target == null; n++)
            if (Path.Combine(path, "artifacts", "playtest", n.ToString("D3")) is var next && !Path.Exists(next)) target = next;
        return new(Path.GetFullPath(target), Text("--from") is { } from ? Path.GetFullPath(from) : null, Text("--seed"), Number("--until", 1, TraceArchive.MaxTick),
            Number("--pictures", 2, 48) ?? 12, Number("--players", 0, 8) ?? 3, Number("--width", 320, 1920) ?? 640, Number("--height", 180, 1080) ?? 360, quality,
            Number("--budget", 10, 3600) ?? 240, web, Text("--page") is { } existing ? Path.GetFullPath(existing) : null, noBuild, cheater);
    }

    private int Playtest(string[] args, TextWriter output, TextWriter error, CancellationToken token)
    {
        var options = ParsePlaytest(_path, args);
        string[] build = options.NoBuild ? ["--no-build"] : [];
        string[] source = options.From != null ? ["--from", options.From] : options.Seed != null ? ["--seed", options.Seed] : [];
        string[] range = options.Until is { } until ? ["--until", until.ToString(CultureInfo.InvariantCulture)] : [];
        int status = Part("headless", ["playtest", .. source, .. range, "--pictures", $"{options.Pictures}",
            "--players", $"{options.Players}", "--cheater", options.Cheater, "--files", options.Out, .. build], out var played, error, token);
        if (played == null) return status;
        Directory.CreateDirectory(options.Out);
        var faults = new List<JsonNode>();
        var skipped = new JsonArray();
        Take(played, faults);
        foreach (var part in played["skipped"]!.AsArray()) skipped.Add(part!.DeepClone());

        string moments = string.Join(',', played["moments"]!.AsArray().Select(m => m!.GetValue<int>()));
        string sheet = Path.Combine(options.Out, SheetName);
        using var trouble = new StringWriter();
        JsonObject? drawn;
        try
        {
            Finishes.Ensure(_path, "desktop", token);
            Part("desktop", ["playtest", .. source, "--moments", moments, "--sheet", sheet, "--width", $"{options.Width}", "--height", $"{options.Height}",
                "--quality", options.Quality, "--budget", $"{options.Budget}", .. build], out drawn, trouble, token);
        }
        catch (Exception e) when (e is IOException or ArgumentException or InvalidDataException)
        {
            (drawn, _) = (null, 0);
            trouble.WriteLine(e.Message);
        }
        if (drawn == null || drawn["skipped"] != null)
        {
            Skip("pictures", (string?)drawn?["skipped"] ?? $"The desktop host failed. {Shorten(trouble.ToString())}");
            drawn = null;
        }
        else Take(drawn, faults);

        JsonObject? web = null;
        if (options.Web || options.Page != null)
        {
            string page = options.Page ?? Path.Combine(options.Out, "web");
            if (options.Web)
            {
                AssetPrep.CheckExport(_path, "web", token);
                Finishes.Ensure(_path, "web", token);
                Export(new("web", page, [], null, false, null), TextWriter.Null, error, token);
            }
            web = new BrowserCheck(page, options.Out).Run(played["moments"]!.AsArray().Select(m => m!.GetValue<int>()).ToArray(), token);
            if ((string?)web["skipped"] is { } reason)
            {
                Skip("browser", reason);
                web = null;
            }
            else Take(web, faults);
        }
        else Skip("browser", "Not asked for. Add --web, or web in the MCP tool, to export the page and load it as a player does.");

        string[] order = [PlaytestFault.Fault, PlaytestFault.Warning, PlaytestFault.Note];
        var sorted = faults.OrderBy(f => Array.IndexOf(order, (string?)f["severity"])).ThenBy(f => (int?)f["tick"] ?? -1).ToArray();
        var measurements = played["measurements"]!.DeepClone().AsObject();
        if (drawn != null) measurements["pictures"] = Without(drawn, "faults", "pictures", "sheet");
        if (web != null) measurements["browser"] = Without(web, "faults", "picture");
        var report = new JsonObject
        {
            ["format"] = PlaytestFormat, ["scenario"] = played["scenario"]!.DeepClone(), ["build"] = played["build"]!.DeepClone(),
            ["runId"] = played["runId"]?.DeepClone(), ["seed"] = played["seed"]!.DeepClone(), ["ticks"] = played["ticks"]!.DeepClone(),
            ["seconds"] = played["seconds"]!.DeepClone(), ["completed"] = played["completed"]!.DeepClone(), ["succeeded"] = played["succeeded"]!.DeepClone(),
            ["directory"] = options.Out, ["sheet"] = drawn?["sheet"]?.DeepClone(), ["browserPicture"] = web?["picture"]?.DeepClone(),
            ["found"] = new JsonObject(order.Select(s => KeyValuePair.Create(s + "s", (JsonNode?)sorted.Count(f => (string?)f["severity"] == s)))),
            ["faults"] = new JsonArray([.. sorted]), ["skipped"] = skipped, ["pictures"] = drawn?["pictures"]?.DeepClone(), ["measurements"] = measurements
        };
        File.WriteAllText(Path.Combine(options.Out, ReportName), report.ToJsonString(new() { WriteIndented = true }) + Environment.NewLine);
        output.WriteLine(report.ToJsonString());
        return sorted.Any(f => (string?)f["severity"] == PlaytestFault.Fault) ? 1 : 0;

        void Skip(string part, string reason) => skipped.Add(new JsonObject { ["part"] = part, ["reason"] = reason });
    }

    // One host's report, or null when it failed before it could write one.
    private int Part(string target, string[] args, out JsonObject? report, TextWriter error, CancellationToken token)
    {
        using var text = new StringWriter();
        int status = Invoke(target, args, text, error, token);
        report = status == 0 && text.ToString().Trim() is { Length: > 0 } json ? JsonNode.Parse(json)!.AsObject() : null;
        return report == null ? 2 : status;
    }

    private static void Take(JsonObject part, List<JsonNode> faults)
    {
        foreach (var fault in part["faults"]!.AsArray())
            // Two hosts can meet the same error in Loading.
            if ((string?)fault!["code"] != "loadingCrash" || !faults.Exists(f => (string?)f["message"] == (string?)fault["message"])) faults.Add(fault.DeepClone());
    }

    private static JsonObject Without(JsonObject report, params string[] names)
    {
        var copy = report.DeepClone().AsObject();
        foreach (string name in names) copy.Remove(name);
        return copy;
    }

    private static string Shorten(string text) => text.Trim() is var t && t.Length > 1500 ? t[..1500] : text.Trim();
}
