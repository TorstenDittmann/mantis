using System.Text.Json;
using System.Text.Json.Nodes;

namespace Mantis.Cli;

internal sealed class AgentTools(string workspace)
{
    private const string DrawHelp = "Draw debug views over the frame: all, or a comma-separated list of colliders, contacts, joints, "
        + "navmesh, routes, sight, sounds, lights and shapes (the game's own DebugDraw calls). The receipt's draw.found counts what each view shows. Not with pass.";

    private sealed record Field(string Type, string Description, bool Required = false, object[]? Choices = null)
    {
        public object Schema => Type == "array" ? new { type = Type, description = Description, items = new { type = "object" } } : Choices is null
            ? new { type = Type, description = Description }
            : new { type = Type, description = Description, @enum = Choices };

        public bool Accepts(JsonNode? value)
        {
            if (Type == "array") return value is JsonArray { Count: > 0 } list && list.All(i => i is JsonObject);
            if (value is not JsonValue item)
                return false;
            return Type switch
            {
                "string" => item.TryGetValue<string>(out var text) && !string.IsNullOrWhiteSpace(text)
                    && !text.StartsWith("--", StringComparison.Ordinal) && (Choices is null || Choices.Contains(text)),
                "integer" => item.TryGetValue<int>(out int number) && (Choices is null || Choices.Contains(number)),
                "boolean" => item.TryGetValue<bool>(out _),
                "number" => item.TryGetValue<double>(out double real) && double.IsFinite(real),
                _ => false
            };
        }
    }

    private sealed record Tool(string Description, Dictionary<string, Field> Fields);

    private static readonly Field RunId = new("string", "Identifier from a previous run.", true);
    private static readonly Field Tick = new("integer", "Simulation tick, including tick zero.");
    private static readonly Field Seed = new("integer", "Random seed for the game simulation.");
    private static readonly Field NoBuild = new("boolean", "Reuse the last headless build. Omit after any edits.");
    private static readonly Field Bookmark = new("string", "Use a named camera from cameras.json for tick, view, yaw and size.");
    private static readonly Field Quality = new("string", "Graphics preset. Defaults to auto.",
        Choices: ["auto", "review", "standard", "cinematic"]);
    private static readonly Field View = new("string", "Camera view.", Choices: ["2d", "3d"]);

    private static readonly Dictionary<string, Tool> Tools = new()
    {
        ["docs"] = new("Look up what Mantis can do and how, in the guides and examples of the installed version. Use it before writing "
            + "a system yourself: movement, physics, AI, animation, lighting, weather, water, sound, menus, saves and more may exist already. "
            + "Give search for a question, topic to read a guide, section or example, or the name of a class for its members and comments, or nothing for the whole list.", new()
        {
            ["search"] = new("string", "Words to look for, e.g. climb a ledge."),
            ["topic"] = new("string", "A name from the list or a search, e.g. physics, physics#joints or example-walk, or a type or member, e.g. CharacterCapsule or CameraDirector.Turn."),
            ["all"] = new("boolean", "Return a long guide whole instead of its introduction and list of sections, or a type with whole comments.")
        }),
        ["run"] = new("Run the selected game headlessly. Save a trace and return its runId and a compact summary.", new()
        {
            ["until"] = new("integer", "Last tick. Up to 36000 or 216000 with segmented recording."),
            ["seed"] = Seed,
            ["stop"] = new("string", "Stop after the first event of this kind."),
            ["replay"] = new("string", "Workspace-relative JSON input file. Defaults to the built-in inputs."),
            ["verify"] = new("boolean", "Check every tick against a repeat run."),
            ["expectComplete"] = new("boolean", "Fail if the game does not complete."),
            ["segmented"] = new("boolean", "Write an indexed directory for long runs. For native review and inspection only."),
            ["expect"] = new("string", "Expected field at the stop tick, e.g. mission.extracted=true."),
            ["noBuild"] = NoBuild
        }),
        ["play"] = new("Play the game as a player does, a few steps at a time: walk to an object or a point, look at it, press buttons. "
            + "Returns the new state, what each step did, the events and a picture, with a runId. Pass that runId to go on from there, with tick to branch off earlier. "
            + "Use it to try a change, to find out whether a place can be reached, and to record the game's replay with saveAs instead of writing inputs by hand.", new()
        {
            ["steps"] = new("array", "Steps in order, each with: walkTo (ID of an object in State, or {x,y,z}) with within (distance, default 0.5); lookAt (same); "
                + "move [right, forward] from -1 to 1; turn [right, up] in degrees over the step; hold and press (lists of jump, sprint, crouch, prone, aim, fire, interact, "
                + "reload, vault, use, pause, inventory); ticks (60 a second; limit of a walk); until (event that ends the step). "
                + "A game with simple inputs takes input (north, east, south, west, use, none) and ticks. "
                + "Example: [{\"press\":[\"jump\"]},{\"walkTo\":\"key\",\"hold\":[\"sprint\"]},{\"press\":[\"interact\"],\"until\":\"taken\"}]."),
            ["stepsFrom"] = new("string", "Instead of steps: play the steps of a file from saveAs again, for example after the level has changed."),
            ["runId"] = RunId with { Required = false, Description = "Go on from this run. Leave it out to begin a new game." },
            ["tick"] = Tick with { Description = "Branch off at this tick of runId. Defaults to its end." },
            ["seed"] = Seed with { Description = "Random seed for a new game." },
            ["object"] = new("string", "ID of the object in State that the player moves, if the tool cannot tell."),
            ["saveAs"] = new("string", "Also write the whole run from tick 0 to this project file, e.g. Assets/replay.json, for RecordedPlay.Commands(this) in the game and for run's replay."),
            ["picture"] = new("boolean", "Return a picture of the last tick. Defaults to true. Needs a graphics device."),
            ["noBuild"] = NoBuild
        }),
        ["step"] = new("Read a saved trace from the given tick and return the new state and intervening events.", new()
        {
            ["runId"] = RunId,
            ["tick"] = Tick with { Required = true },
            ["by"] = new("integer", "Positive ticks to advance, up to the end of the trace. Defaults to one.")
        }),
        ["inspect"] = new("Inspect a recorded object and its recent events at a specific tick.", new()
        {
            ["runId"] = RunId,
            ["objectId"] = new("string", "Object to inspect.", true),
            ["tick"] = Tick with { Required = true }
        }),
        ["compare"] = new("Find the first changed input, state or ordered event in two saved runs.", new()
        {
            ["before"] = RunId,
            ["after"] = RunId
        }),
        ["capture"] = new("Render a saved tick to PNG with the native host. Returns a captureId for review.", new()
        {
            ["runId"] = RunId,
            ["tick"] = Tick with { Required = true },
            ["view"] = View,
            ["includeImage"] = new("boolean", "Also include the PNG as MCP image content."),
            ["quality"] = Quality,
            ["pass"] = new("string",
                "Draw one debug channel of the lit world instead of the frame. ids lists every draw with its color and source file.",
                Choices: [.. Mantis.Rendering.RenderDebug.Passes]),
            ["draw"] = new("string", DrawHelp),
            ["x"] = new("integer", "With y, report the pixel's value and the draw and source file under it."),
            ["y"] = new("integer", "Pixel row from the top. Use with x.")
        }),
        ["review"] = new("Write a static comparison report, optionally including captures and a playable web build.", new()
        {
            ["before"] = RunId,
            ["after"] = RunId,
            ["tick"] = Tick,
            ["view"] = View,
            ["beforeCaptureId"] = new("string", "Matching captureId from the before run."),
            ["afterCaptureId"] = new("string", "Matching captureId from the after run."),
            ["beforeWebId"] = new("string", "Optional separate export for the earlier build."),
            ["webId"] = new("string", "Export identifier from export_web."),
            ["beforePickId"] = new("string", "pickId of a pick map from the before run at the review tick."),
            ["afterPickId"] = new("string", "pickId of a pick map from the after run at the review tick.")
        }),
        ["export_web"] = new("Build a standalone playable web bundle from the local checkout and return its webId.", new()
        {
            ["player"] = new("boolean", "Export the page for players: the game alone, without replay and debug controls. Leave it out for a bundle that review links to.")
        }),
        ["score"] = new("Check a score as the game's server would: play the run again and accept only the score that its inputs give. "
            + "The game must implement IScoredGame. Without run it checks the game's own replay, which finds a score that depends on the clock, a profile or the picture. See the guide high-scores.", new()
        {
            ["run"] = new("string", "Workspace-relative JSON file with a run from ScoredRun.ToJson. Defaults to the game's own replay."),
            ["seed"] = Seed with { Description = "The seed that the run must have. Defaults to 0." },
            ["noBuild"] = NoBuild
        }),
        ["benchmark"] = new("Measure the selected project's headless replay and verify its final state.", new()),
        ["audit"] = new("Inspect one frame without a GPU. Report geometry and texture errors, name objects with overlapping faces that flicker and how far to move them, and rank dense world draws by subpixel triangle count. Defaults to tick 0 at 1280 by 720.", new()
        {
            ["runId"] = RunId with { Required = false },
            ["tick"] = Tick,
            ["seed"] = Seed,
            ["view"] = View,
            ["width"] = new("integer", "Frame width in pixels, 320 to 4096."),
            ["height"] = new("integer", "Frame height in pixels, 180 to 4096."),
            ["noBuild"] = NoBuild,
            ["bookmark"] = Bookmark
        }),
        ["pick"] = new("Pick one pixel on the CPU without a GPU. Return the visible object ID, source asset, material, visibility decision and the surfaces behind it. With map, store a whole-frame pick map for review and return its pickId. Pixels count from the top left.", new()
        {
            ["runId"] = RunId with { Required = false },
            ["tick"] = Tick,
            ["seed"] = Seed,
            ["view"] = View,
            ["yaw"] = new("number", "Camera yaw in radians for games with an orbit camera."),
            ["width"] = new("integer", "Frame width in pixels, 320 to 4096."),
            ["height"] = new("integer", "Frame height in pixels, 180 to 4096."),
            ["x"] = new("integer", "Pixel column from the left. Required unless map is true."),
            ["y"] = new("integer", "Pixel row from the top. Required unless map is true."),
            ["map"] = new("boolean", "Store every pixel of the frame, up to 1280 by 720, for a review page."),
            ["bookmark"] = Bookmark,
            ["noBuild"] = NoBuild
        }),
        ["bookmark"] = new("List, save or delete named camera bookmarks in the project's cameras.json. Omit name to list. A bookmark stores tick, view, yaw and an optional frame size.", new()
        {
            ["name"] = new("string", "Bookmark name: letters, digits, '-', '_' or '.'."),
            ["tick"] = Tick,
            ["view"] = View,
            ["yaw"] = new("number", "Camera yaw in radians."),
            ["width"] = new("integer", "Frame width in pixels, 320 to 4096."),
            ["height"] = new("integer", "Frame height in pixels, 180 to 4096."),
            ["delete"] = new("boolean", "Delete the named bookmark.")
        }),
        ["playtest"] = new("Play the game and look for faults: crashes, flicker, black or frozen pictures, surfaces that overlap or face the wrong way, broken sound, slow ticks and frames, a stuck player and long stretches without an event. Players who know only the game's CurrentGoal also try it for the first time and report where they get lost. In an online game a cheating player also presses buttons on every tick, uses things from far away and sends extreme numbers, and reports what the rules let through. Returns the faults with their tick and evidence, and one sheet of pictures over time as an image. Takes minutes on a large game.", new()
        {
            ["runId"] = RunId with { Required = false, Description = "Play a saved run. Defaults to the game's own replay." },
            ["seed"] = Seed,
            ["until"] = new("integer", "Last tick to play. Defaults to the whole replay."),
            ["pictures"] = new("integer", "Pictures on the sheet, 2 to 48. Defaults to 12."),
            ["players"] = new("integer", "How many players try the game for the first time, 0 to 8. Defaults to 3."),
            ["cheater"] = new("string", "Whether a player with made-up commands looks for what the rules let through. auto does it for games that play online, on for every command game.", Choices: ["auto", "on", "off"]),
            ["quality"] = Quality,
            ["web"] = new("boolean", "Also export the web page and load it in an installed Chromium browser as a player does, with its loading step. Slow."),
            ["noBuild"] = NoBuild
        }),
        ["profile"] = new("Profile simulation and desktop rendering offscreen. measurements.lastFrame gives tick, camera, per-pass timings and counts, textures and uploads. Requires a Vulkan or Metal device.", new()
        {
            ["runId"] = RunId with { Required = false },
            ["tick"] = Tick,
            ["frames"] = new("integer", "Measured frames after warmup, 1 to 36000. For a single tick N > 0, set tick to N - 1 and frames to 1."),
            ["view"] = View,
            ["quality"] = Quality,
            ["width"] = new("integer", "Frame width in pixels, 320 to 4096."),
            ["height"] = new("integer", "Frame height in pixels, 180 to 4096.")
        }),
        ["sequence"] = new("Render a range of saved ticks into numbered PNGs in one native session.", new()
        {
            ["runId"] = RunId,
            ["tick"] = Tick with { Required = true },
            ["until"] = new("integer", "Inclusive last tick in the trace.", true),
            ["stride"] = new("integer", "Ticks between frames, at least one.", true),
            ["audio"] = new("boolean", "Also mix the range's sound offline into audio.wav beside the frames, 48 kHz stereo."),
            ["quality"] = Quality,
            ["view"] = View,
            ["width"] = new("integer", "Image width in pixels, 320 to 4096."),
            ["height"] = new("integer", "Image height in pixels, 180 to 4096."),
            ["pass"] = new("string", "Draw one debug channel of the lit world on every frame. Motion needs a capture per tick.",
                Choices: [.. Mantis.Rendering.RenderDebug.Passes.Where(p => p != "motion")]),
            ["draw"] = new("string", DrawHelp)
        }),
        ["export_desktop"] = new("Publish a self-contained game for this desktop platform, or for each listed target from this machine.", new()
        {
            ["target"] = new("string", "all, or comma-separated runtimes: win-x64, win-arm64, linux-x64, linux-arm64, osx-arm64, osx-x64, osx (universal app), and xbox-pc (Xbox app on PC, not part of all). Omit for this machine."),
            ["assets"] = new("string", "Embed assets in the game assembly or write asset packs beside it. Defaults to packs when Assets/packs.json exists.",
                Choices: ["embedded", "packs"]),
            ["archive"] = new("boolean", "Also write a .zip or .tar.gz per target. Needs target.")
        }),
        ["export_phone"] = new("Build the game as an app for a phone or tablet. Android gives an .apk to install and an .aab for Google Play, and needs the .NET android workload, the Android SDK and a JDK. iOS gives an .app, and needs a Mac with Xcode and the ios workload. Signing keys come from the environment of this server. The result says signed debug or none without them.", new()
        {
            ["platform"] = new("string", "The system to build for.", true, Choices: ["android", "ios"]),
            ["target"] = new("string", "android-arm64 (default), android-x64 or both with a comma. For ios one of ios-arm64 (default), iossimulator-arm64 and iossimulator-x64.")
        }),
        ["live"] = new("Build the watch-only live page into artifacts/agent/live for a static host. Returns its revision and the files that changed and were removed since the last call, so only those need to be uploaded.", new()
        {
            ["update"] = new("boolean", "When only game code changed, write artifacts/agent/live-update.json for the open page to swap in and leave the page's files alone. The update field of the result is null when a full build was needed."),
            ["note"] = new("string", "What this build changes, in up to 200 characters. Shown on the page.")
        }),
        ["doctor"] = new("Check SDK, project and target prerequisites without a build. Reports omit paths and environment values.", new()),
        ["check"] = new("Validate assets and both camera views. Return the initial render graph, HDR exposure, local lights, environment lighting, the state of baked light and impostors, missing translations, PBR material factors, atlas regions, independent images, UV channels and samplers, object IDs and replay length.", new()),
        ["bake"] = new("Trace indirect light and draw impostors on the CPU into Assets/Baked, for every LightBake and ImpostorBake the game describes. Reports lightmap instances, probes, blocks traced, impostor sizes and time. An unchanged bake is skipped and an edit traces only what it lights.", new()
        {
            ["id"] = new("string", "Bake one LightBake or ImpostorBake by its ID. Defaults to all."),
            ["check"] = new("boolean", "Report missing or stale files without writing. Returns an error for either."),
            ["force"] = new("boolean", "Trace everything again without the cache."),
            ["noBuild"] = NoBuild
        }),
        ["prepare"] = new("Pack the selected project's Art/prepare.json into Assets, including glTF, Sculta-Pipe sources, prepared mesh levels and HDR maps. New .sculta sources require a trusted external MANTIS_SCULTA compiler. Refuses edits to hand-authored files.", new()
        {
            ["target"] = new("string", "Choose the asset variant. Defaults to universal.",
                Choices: ["universal", "web", "desktop", "phone"]),
            ["check"] = new("boolean", "Check for stale prepared assets without writing. Returns an error for stale outputs."),
            ["rebuild"] = new("boolean", "Replace generated files under Assets/Prepared that no longer match their receipt, for example after a merge.")
        })
    };

    public bool HasTool(string name) => Tools.ContainsKey(name);

    public IEnumerable<object> Descriptions => Tools.Select(t => new
    {
        name = t.Key,
        description = t.Value.Description,
        inputSchema = new
        {
            type = "object",
            properties = t.Value.Fields.ToDictionary(p => p.Key, p => p.Value.Schema),
            required = t.Value.Fields.Where(p => p.Value.Required).Select(p => p.Key),
            additionalProperties = false
        }
    });

    public (JsonObject Data, bool IsError) Call(string name, JsonObject args, CancellationToken token = default)
    {
        var fields = Tools[name].Fields;
        foreach (var (key, value) in args)
            if (!fields.TryGetValue(key, out var field) || !field.Accepts(value))
                throw new ArgumentException($"Invalid argument '{key}' for {name}.");
        foreach (var (key, field) in fields)
            if (field.Required && !args.ContainsKey(key))
                throw new ArgumentException($"Missing argument '{key}' for {name}.");

        if (name == "docs") return Docs(args);

        var command = new List<string> { name };
        string id = Guid.NewGuid().ToString("N");
        using var staging = name is "run" or "play" ? new StagedRun(Artifact("runs", id, ".tmp")) : null;
        string? pending = null;
        bool segmented = name == "run" && args["segmented"]?.GetValue<bool>() == true;
        switch (name)
        {
            case "doctor":
                command.Add("--json");
                break;
            case "prepare":
                Option("target");
                if (args["check"]?.GetValue<bool>() == true) command.Add("--check");
                if (args["rebuild"]?.GetValue<bool>() == true) command.Add("--rebuild");
                break;
            case "run":
                pending = staging!.Destination;
                command.AddRange(["--json", segmented ? "--segments" : "--save", pending]);
                Option("until");
                Option("seed");
                Option("stop");
                Option("expect");
                if (args["noBuild"]?.GetValue<bool>() == true) command.Add("--no-build");
                if (args["replay"] is { } replay)
                    command.AddRange(["--replay", ReplayFile(replay.ToString())]);
                if (args["verify"]?.GetValue<bool>() == true) command.Add("--verify");
                if (args["expectComplete"]?.GetValue<bool>() == true) command.Add("--expect-complete");
                break;
            case "play":
                if (args.ContainsKey("steps") == args.ContainsKey("stepsFrom")) throw new ArgumentException("Give steps, or stepsFrom with a file.");
                pending = staging!.Destination;
                string steps = args["stepsFrom"] is { } again ? ReplayFile(again.ToString()) : pending + "-steps";
                if (args["steps"] is { } list) File.WriteAllText(steps, list.ToJsonString());
                command.AddRange(["--steps", steps, "--save", pending]);
                if (args["runId"] != null) command.AddRange(["--from", Trace("runId")]);
                Option("tick");
                Option("seed");
                Option("object");
                if (args["saveAs"] is { } route) command.AddRange(["--route", RouteFile(route.ToString())]);
                if (args["noBuild"]?.GetValue<bool>() == true) command.Add("--no-build");
                break;
            case "step":
                command.AddRange(["--from", Trace("runId")]);
                Option("tick");
                Option("by");
                break;
            case "inspect":
                command.AddRange([Trace("runId"), args["objectId"]!.ToString()]);
                Option("tick");
                break;
            case "compare":
            case "review":
                command.AddRange([Trace("before"), Trace("after")]);
                if (name == "compare")
                    break;
                command.AddRange(["--out", CheckedPath("artifacts", "agent", "reviews", "game")]);
                Option("tick");
                Option("view");
                if (args["beforeCaptureId"] is { } before)
                    command.AddRange(["--before-png", Capture(before.ToString())]);
                if (args["afterCaptureId"] is { } after)
                    command.AddRange(["--after-png", Capture(after.ToString())]);
                if (args["beforeWebId"] is { } earlierWeb)
                    command.AddRange(["--before-web", Artifact("web", earlierWeb.ToString())]);
                if (args["webId"] is { } web)
                    command.AddRange(["--web", Artifact("web", web.ToString())]);
                if (args["beforePickId"] is { } beforePick)
                    command.AddRange(["--before-pick", Artifact("picks", beforePick.ToString(), ".json")]);
                if (args["afterPickId"] is { } afterPick)
                    command.AddRange(["--after-pick", Artifact("picks", afterPick.ToString(), ".json")]);
                break;
            case "pick":
                if (args["runId"] != null) command.AddRange(["--from", Trace("runId")]);
                Option("seed");
                Option("tick");
                Option("view");
                Option("yaw");
                Option("width");
                Option("height");
                Option("bookmark");
                if (args["map"]?.GetValue<bool>() == true)
                {
                    if (args["x"] != null || args["y"] != null) throw new ArgumentException("Use map without x and y.");
                    command.AddRange(["--map", Artifact("picks", id, ".json")]);
                }
                else
                {
                    Option("x");
                    Option("y");
                }
                if (args["noBuild"]?.GetValue<bool>() == true) command.Add("--no-build");
                break;
            case "bookmark":
                if (args["name"] is { } bookmarkName) command.Add(bookmarkName.ToString());
                else if (args.Count != 0) throw new ArgumentException("Give a bookmark name to save or delete.");
                if (args["delete"]?.GetValue<bool>() == true) command.Add("--delete");
                Option("tick");
                Option("view");
                Option("yaw");
                Option("width");
                Option("height");
                break;
            case "bake":
                Option("id");
                if (args["check"]?.GetValue<bool>() == true) command.Add("--check");
                if (args["force"]?.GetValue<bool>() == true) command.Add("--force");
                if (args["noBuild"]?.GetValue<bool>() == true) command.Add("--no-build");
                break;
            case "score":
                if (args["run"] is { } scored) command.Add(ReplayFile(scored.ToString()));
                Option("seed");
                if (args["noBuild"]?.GetValue<bool>() == true) command.Add("--no-build");
                break;
            case "playtest":
                command.AddRange(["--out", Artifact("playtests", id)]);
                if (args["runId"] != null) command.AddRange(["--from", Trace("runId")]);
                Option("seed");
                Option("until");
                Option("pictures");
                Option("players");
                Option("cheater");
                Option("quality");
                if (args["web"]?.GetValue<bool>() == true) command.Add("--web");
                if (args["noBuild"]?.GetValue<bool>() == true) command.Add("--no-build");
                break;
            case "audit":
                if (args["runId"] != null) command.AddRange(["--from", Trace("runId")]);
                Option("bookmark");
                Option("seed");
                Option("tick");
                Option("view");
                Option("width");
                Option("height");
                if (args["noBuild"]?.GetValue<bool>() == true) command.Add("--no-build");
                break;
            case "profile":
            case "sequence":
                if (name == "profile")
                {
                    command = ["benchmark"];
                    if (args["runId"] != null) command.AddRange(["--from", Trace("runId")]);
                    Option("frames");
                }
                else
                {
                    string sequenceOut = Artifact("sequences", id);
                    command.AddRange(["--from", Trace("runId"), "--out", sequenceOut]);
                    Option("until");
                    Option("stride");
                    Option("pass");
                    Option("draw");
                    if (args["audio"]?.GetValue<bool>() == true) command.AddRange(["--audio", Path.Combine(sequenceOut, "audio.wav")]);
                }
                Option("tick");
                Option("quality");
                Option("view");
                Option("width");
                Option("height");
                break;
            case "capture":
                command.AddRange(["--from", Trace("runId"), "--out", Capture(id)]);
                Option("quality");
                Option("pass");
                Option("draw");
                Option("x");
                Option("y");
                Option("tick");
                Option("view");
                break;
            case "export_desktop":
                command = ["export", "desktop", "--out", Artifact("desktop", id)];
                Option("target");
                Option("assets");
                if (args["archive"]?.GetValue<bool>() == true) command.Add("--archive");
                break;
            case "export_phone":
                string platform = args["platform"]!.GetValue<string>();
                command = ["export", platform, "--out", Artifact(platform, id)];
                Option("target");
                break;
            case "live":
                command = ["live", "--out", CheckedPath("artifacts", "agent", "live")];
                if (args["update"]?.GetValue<bool>() == true) command.AddRange(["--update", CheckedPath("artifacts", "agent", "live-update.json")]);
                Option("note");
                break;
            case "export_web":
                command = ["export", "web", "--out", Artifact("web", id)];
                if (args["player"]?.GetValue<bool>() == true) command.Add("--player");
                break;
            case "benchmark":
                command.Add("--headless");
                break;
        }

        // Only the process launching this server can choose which game code to build and run.
        command.AddRange(["--project", workspace]);
        using var output = new StringWriter();
        using var error = new StringWriter();
        int status = Command.Execute(command.ToArray(), output, error, discover: false, token: token);
        token.ThrowIfCancellationRequested();
        string diagnostics = error.ToString().Trim();
        if (status == 2 || output.GetStringBuilder().Length == 0)
            throw new ArgumentException(diagnostics.Length > 0 ? diagnostics : $"{name} failed.");
        var data = JsonNode.Parse(output.ToString())!.AsObject();
        if (pending is not null && data["runId"] is { } runId)
        {
            if (segmented) Directory.Move(pending, Artifact("runs", runId.ToString(), ".segments"));
            else File.Move(pending, Artifact("runs", runId.ToString(), ".json"));
        }
        if (name == "play" && status == 0 && args["picture"]?.GetValue<bool>() != false)
        {
            // The steps are played and saved. A machine without a graphics device still gets that.
            try { data["captureId"] = Call("capture", new() { ["runId"] = data["runId"]!.ToString(), ["tick"] = data["tick"]!.GetValue<int>() }, token).Data["captureId"]?.ToString(); }
            catch (Exception e) when (e is ArgumentException or IOException) { data["picture"] = "None: " + e.Message; }
        }
        if (name == "capture" && status == 0) data["captureId"] = id;
        if (name == "export_web" && status == 0) data["webId"] = id;
        if (name == "pick" && status == 0 && data["map"] != null)
        {
            data.Remove("map");
            data["pickId"] = id;
        }
        if (diagnostics.Length > 0) data["diagnostics"] = diagnostics;
        // A comparison that differs, a playtest that finds faults and a check that refuses a run have all done their work.
        return (data, status != 0 && name is not ("compare" or "playtest" or "score"));

        string Trace(string key)
        {
            string run = args[key]!.ToString();
            string file = Artifact("runs", run, ".json");
            return !File.Exists(file) ? Artifact("runs", run, ".segments") : file;
        }

        void Option(string key)
        {
            if (args[key] is { } value)
                command.AddRange(["--" + key, value.ToString()]);
        }
    }

    // Needs no project, so it also answers while the game or its SDK selection is broken.
    private static (JsonObject, bool) Docs(JsonObject args)
    {
        string? search = args["search"]?.ToString(), topic = args["topic"]?.ToString();
        if (search != null && topic != null) throw new ArgumentException("Give search or topic, not both.");
        using var output = new StringWriter();
        var command = new List<string> { "--json" };
        if (search != null) command.AddRange(["search", search]);
        if (topic != null) command.Add(topic);
        if (args["all"]?.GetValue<bool>() == true) command.Add("--all");
        Guides.Execute([.. command], output);
        return (JsonNode.Parse(output.ToString())!.AsObject(), false);
    }

    // A segmented recording writes its own temporary directory beside its
    // destination. Enclose both so a killed game never leaves stray segments.
    private sealed class StagedRun(string directory) : IDisposable
    {
        public string Destination { get; } = Path.Combine(Directory.CreateDirectory(directory).FullName, "trace");

        public void Dispose()
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }

    public string CaptureImage(string id) => Convert.ToBase64String(File.ReadAllBytes(Capture(id)));

    private string Capture(string id)
    {
        Artifact("captures", id, ".png.json");
        return Artifact("captures", id, ".png");
    }

    private string Artifact(string group, string id, string suffix = "")
    {
        if (!Guid.TryParseExact(id, "N", out var parsed) || id != parsed.ToString("N"))
            throw new ArgumentException($"Invalid identifier for {group}.");
        string file = CheckedPath("artifacts", "agent", group, id + suffix);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        return file;
    }

    // The one tool that writes where a game keeps its files. It never replaces anything else than an earlier route.
    private string RouteFile(string relative)
    {
        if (!relative.EndsWith(".json", StringComparison.OrdinalIgnoreCase) || Path.IsPathRooted(relative))
            throw new ArgumentException("saveAs is a workspace-relative .json file, e.g. Assets/replay.json.");
        string file = CheckedPath(relative.Split('/', '\\'));
        if (!Directory.Exists(Path.GetDirectoryName(file))) throw new ArgumentException($"There is no folder for {relative}.");
        if (File.Exists(file)) Mantis.Game.RecordedPlay.Parse(File.ReadAllText(file));
        return file;
    }

    private string ReplayFile(string relative)
    {
        if (!relative.EndsWith(".json", StringComparison.OrdinalIgnoreCase) || Path.IsPathRooted(relative))
            throw new ArgumentException("Expected a workspace-relative JSON input file.");
        string file = CheckedPath(relative.Split('/', '\\'));
        const int limit = 64;
        if (new FileInfo(file).Length > limit * 1024 * 1024)
            throw new ArgumentException($"Replay exceeds {limit} MiB.");
        return file;
    }

    private string CheckedPath(params string[] components)
    {
        string path = workspace;
        foreach (string part in components)
        {
            if (part == ".") continue;
            if (part is "" or ".." || part.Contains(':') || Path.IsPathRooted(part))
                throw new ArgumentException("Paths must stay within the workspace.");
            path = Path.Combine(path, part);
            if (new FileInfo(path).LinkTarget is not null)
                throw new ArgumentException("Symbolic links are not allowed in MCP paths.");
        }
        return path;
    }
}
