using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Project = Mantis.Game.Game;

namespace Mantis.Headless;

/// <summary>Runs in a child process so a long-lived agent can load edited games on every run.</summary>
public static class GameRunner
{
    public static int MainFor(string[] args, Func<Project> create)
    {
        Project? running = null;
        try
        {
            HostConsole.UseUtf8();
            // Keep incidental project logging out of the CLI and MCP result stream.
            var output = Console.Out;
            Console.SetOut(Console.Error);
            // A checker makes its own games.
            if (args is ["score", .. var scoring]) return ScoreCommand.Run(scoring, create, output);
            var game = running = create();
            var assets = Assets.Load(game.GetType().Assembly);
            if (args is ["benchmark", "--headless"])
                return ReplayBenchmark.Run(game, output);
            if (args is ["audit", .. var options])
                return GeometryCommand.Run(options, game, output);
            if (args is ["pick", .. var picking])
                return PickCommand.Run(picking, game, assets, output);
            if (args is ["playtest", .. var playing])
                return PlaytestCommand.Run(playing, game, output);
            if (args is ["play", .. var steps])
                return PlayCommand.Run(steps, game, output);
            if (args is ["bake", .. var baking])
            {
                _ = new GameSession(game);
                return BakeCommand.Run(baking, game, output);
            }
            if (args is ["check"])
            {
                var session = new GameSession(game);
                var initial = session.Snapshot();
                var renderGraph = new Dictionary<string, object>();
                var pbr = new Dictionary<string, object>();
                var mappedMaterials = new Dictionary<string, object>();
                var shaderMaterials = new Dictionary<string, object>();
                var hdrExposure = new Dictionary<string, float?>();
                var bloom = new Dictionary<string, object?>();
                var temporal = new Dictionary<string, object?>();
                var reflections = new Dictionary<string, object?>();
                var postEffects = new Dictionary<string, object?>();
                var localLights = new Dictionary<string, object>();
                var environment = new Dictionary<string, object?>();
                var liveLight = new Dictionary<string, object?>();
                var canvas = new Dictionary<string, object?>();
                foreach (bool depth in new[] { false, true })
                {
                    var scene = game.Draw(depth, 16f / 9f, 0);
                    scene.CheckPanes();
                    foreach (var part in scene.Panes.Select(p => p.Scene).Prepend(scene))
                        if (part.Texture.Pixels.LongLength != 4L * part.Texture.Width * part.Texture.Height
                            || part.Batches.Any(b => b.Mesh.IndexCount % 3 != 0
                                || !b.Mesh.CpuCopyDropped && b.Mesh.Indices.Any(i => i >= b.Mesh.VertexCount)))
                            throw new InvalidDataException("Invalid scene texture or mesh indices.");
                    // The report describes one view: the first player's in a split screen.
                    scene = scene.Shown.First();
                    var view = depth ? "3d" : "2d";
                    renderGraph[view] = RenderGraph.ForScene(scene).Nodes.ToArray().Select(node => new
                    {
                        stage = JsonNamingPolicy.CamelCase.ConvertName(node.Stage.ToString()),
                        reads = Resources(node.Reads), writes = Resources(node.Writes)
                    }).ToArray();
                    (pbr[view], mappedMaterials[view], shaderMaterials[view]) = Materials(scene);
                    hdrExposure[view] = scene.HdrExposure;
                    bloom[view] = scene.Bloom is { } glow ? new
                    {
                        threshold = glow.Threshold, intensity = glow.Intensity, scatter = glow.Scatter, softness = glow.Softness
                    } : null;
                    temporal[view] = scene.Temporal is { } taa ? new { feedback = taa.Feedback, cameraShot = scene.CameraShot } : null;
                    reflections[view] = scene.AmbientOcclusion is null && scene.Reflections is null && scene.ReflectionProbes.Count == 0 && scene.LiveReflections.Count == 0
                        ? null : new
                        {
                            occlusion = scene.AmbientOcclusion is { } ao
                                ? new { radius = ao.Radius, intensity = ao.Intensity, samples = ao.Samples } : null,
                            screen = scene.Reflections is { } ssr ? new
                            {
                                intensity = ssr.Intensity, maxDistance = ssr.MaxDistance, steps = ssr.Steps,
                                thickness = ssr.Thickness, maxRoughness = ssr.MaxRoughness
                            } : null,
                            probes = scene.ReflectionProbes.Select(p => new
                            {
                                center = new[] { p.Center.X, p.Center.Y, p.Center.Z },
                                extents = new[] { p.Extents.X, p.Extents.Y, p.Extents.Z },
                                blend = p.Blend, intensity = p.Intensity, size = p.Map.Size
                            }).ToArray(),
                            live = scene.LiveReflections.Select(p => new
                            {
                                center = new[] { p.Center.X, p.Center.Y, p.Center.Z },
                                extents = new[] { p.Extents.X, p.Extents.Y, p.Extents.Z },
                                blend = p.Blend, intensity = p.Intensity, size = p.Size
                            }).ToArray(),
                            liveBudget = scene.LiveReflectionBudget
                        };
                    postEffects[view] = new
                    {
                        autoExposure = scene.AutoExposure is { } auto ? new
                        {
                            minStops = auto.MinStops, maxStops = auto.MaxStops,
                            lightAdaptation = auto.LightAdaptation, darkAdaptation = auto.DarkAdaptation
                        } : null,
                        grading = scene.Grading is { } grade ? new
                        {
                            temperature = grade.Temperature, tint = grade.Tint, contrast = grade.Contrast,
                            saturation = grade.Saturation, lift = new[] { grade.Lift.X, grade.Lift.Y, grade.Lift.Z },
                            gamma = new[] { grade.Gamma.X, grade.Gamma.Y, grade.Gamma.Z },
                            gain = new[] { grade.Gain.X, grade.Gain.Y, grade.Gain.Z }, darkHue = grade.DarkHue
                        } : null,
                        flowXdog = scene.FlowXdog is { } ink ? new
                        {
                            sigma = ink.Sigma, ratio = ink.Ratio, sharpen = ink.Sharpen, flowSigma = ink.FlowSigma,
                            threshold = ink.Threshold, sharpness = ink.Sharpness, strength = ink.Strength, preserveColor = ink.PreserveColor
                        } : null,
                        depthOfField = scene.DepthOfField is { } focus ? new
                        {
                            focusDistance = focus.FocusDistance, focusRange = focus.FocusRange, radius = focus.Radius
                        } : null,
                        motionBlur = scene.MotionBlur is { } blur ? new { shutter = blur.Shutter } : null,
                        lensFlares = scene.LensFlares is { } flares ? new { strength = flares.Strength, sun = flares.Sun, elements = flares.Elements.Count } : null
                    };
                    canvas[view] = scene.Canvas is { } flat ? new
                    {
                        width = flat.View.Width, height = flat.View.Height, fit = JsonNamingPolicy.CamelCase.ConvertName(flat.View.Fit.ToString()), smooth = flat.View.Smooth,
                        sprites = flat.Count, lamps = flat.Lamps
                    } : null;
                    liveLight[view] = scene.LiveLight is { } live ? LiveStatus(live, scene) : null;
                    environment[view] = scene.Environment is { } env ? new
                    {
                        size = env.Map.Size, width = env.Map.Width, height = env.Map.Height,
                        bytes = env.Map.Pixels.LongLength * sizeof(ushort),
                        rotation = env.Rotation, intensity = env.Intensity
                    } : null;
                    localLights[view] = scene.LocalLights.Select(l => new
                    {
                        kind = l.IsArea ? "area" : l.IsSpot ? "spot" : "point",
                        position = new[] { l.Position.X, l.Position.Y, l.Position.Z },
                        intensity = new[] { l.Intensity.X, l.Intensity.Y, l.Intensity.Z },
                        range = l.Range, shadows = l.Shadows, scatter = l.Scatter, specular = l.Specular,
                        layers = l.Layers, shadowLayers = l.ShadowLayers, falloff = l.Falloff, pattern = l.Pattern?.Name, flare = l.Flare,
                        size = l.IsArea ? new[] { l.Size.X, l.Size.Y } : null,
                        direction = l.IsSpot || l.IsArea || l.Pattern != null ? new[] { l.Direction.X, l.Direction.Y, l.Direction.Z } : null,
                        innerAngle = l.IsSpot ? l.InnerAngle : (float?)null,
                        outerAngle = l.IsSpot ? l.OuterAngle : (float?)null
                    }).ToArray();
                    if (!JsonNode.DeepEquals(initial, session.Snapshot()))
                        throw new InvalidDataException("Draw changed the simulation at tick 0.");
                }
                static object LiveStatus(LiveLight light, Scene scene)
                {
                    var (objects, triangles) = light.Measure(scene);
                    return new { probes = light.Probes, spacing = light.Spacing, reach = light.Reach, objects, triangles };
                }
                // A new game has no recording until somebody has played it, and may be checked before.
                static int? Recorded(GameSession session)
                {
                    try { return session.LastTick; }
                    catch (FileNotFoundException e) { Console.Error.WriteLine(e.Message); return null; }
                }
                static string[] Resources(FrameResource mask) => Enum.GetValues<FrameResource>()
                    .Where(r => (mask & r) != 0)
                    .Select(r => JsonNamingPolicy.CamelCase.ConvertName(r.ToString())).ToArray();
                Assets[] sets = [assets, .. assets.LoadAllGroups()];
                foreach (string warning in TextReport.Warnings(sets)) Console.Error.WriteLine(warning);
                output.WriteLine(JsonSerializer.Serialize(new { scenario = game.Title, build = game.Build, renderGraph, pbr, mappedMaterials, shaderMaterials, hdrExposure, bloom, temporal, postEffects, reflections, localLights, environment, liveLight, canvas, bakedLight = BakeCommand.Status(game, assets), impostors = BakeCommand.ImpostorStatus(game), texts = TextReport.Of(sets) is { } report ? JsonSerializer.SerializeToNode(report, JsonSerializerOptions.Web) : null,
                    assets = assets.Metadata.Concat(sets.Skip(1).SelectMany(g => g.Metadata.Select(m => m with { Group = g.Group }))).ToArray(), replayTicks = Recorded(session), format = TraceData.FormatFor(game), objects = game.State.Select(p => p.Key) }));
                return 0;
            }
            if (args.Length == 0 || args[0] != "run")
                throw new ArgumentException("Expected check, audit, pick, play, bake, playtest, score, benchmark --headless, or run [options].");
            return Run(args, game, create, output, Console.Error);
        }
        catch (Exception ex)
        {
            Explain(ex, running, Console.Error);
            return 2;
        }
    }

    // A wrong option or a damaged file is clear from its message. A fault in the game's code is not.
    internal static void Explain(Exception error, Project? game, TextWriter output)
    {
        var cause = error.GetBaseException();
        output.WriteLine(cause.Message);
        // The game asks for its recording, which nobody has made yet.
        if (cause is FileNotFoundException && cause.StackTrace?.Contains(nameof(RecordedPlay), StringComparison.Ordinal) == true) return;
        if (!InGame(cause, game) && cause is ArgumentException or InvalidDataException or IOException or JsonException
            or FormatException or NotSupportedException or UnauthorizedAccessException or OperationCanceledException) return;
        output.WriteLine(game is { Tick: > 0 } ? $"{cause.GetType()} at tick {game.Tick}" : cause.GetType());
        output.WriteLine(cause.StackTrace);
    }

    private static bool InGame(Exception error, Project? game) => game != null
        && new System.Diagnostics.StackTrace(error).GetFrames().Any(frame => frame.GetMethod()?.DeclaringType?.Assembly == game.GetType().Assembly);

    public static int Run(string[] args, Project game, Func<Project> create, TextWriter output, TextWriter error)
    {
        int seed = 0;
        int? until = null;
        string? stop = null, save = null, segments = null;
        Expectation? expectation = null;
        Replay<GameInput>? replay = null;
        Replay<PlayerCommand>? commands = null;
        Replay<PartyCommand>? party = null;
        CrashInputs? crash = null;
        int? recordedSeed = null;
        var flags = new HashSet<string>();
        for (int i = 1; i < args.Length; i++)
        {
            var option = args[i];
            if (!flags.Add(option)) throw new ArgumentException($"Repeated option '{option}'.");
            string Next() => ++i < args.Length && !args[i].StartsWith("--", StringComparison.Ordinal)
                ? args[i] : throw new ArgumentException($"Missing value for {option}.");
            int Number() => int.TryParse(Next(), out int n) ? n : throw new ArgumentException($"Expected integer for {option}.");
            switch (option)
            {
                case "--expect": expectation = Expectation.Parse(Next()); break;
                case "--seed": seed = Number(); break;
                case "--until": until = Number(); break;
                case "--replay":
                    (replay, commands, party, crash) = ReadInputs(Next(), game, out recordedSeed);
                    break;
                case "--stop": stop = Next(); break;
                case "--save": save = Next(); break;
                case "--segments": segments = Next(); break;
                case "--verify" or "--expect-complete" or "--trace" or "--json": break;
                default: throw new ArgumentException($"Unknown project run option '{option}'.");
            }
        }
        bool trace = flags.Contains("--trace"), verify = flags.Contains("--verify");
        if (trace && flags.Contains("--json")) throw new ArgumentException("Choose either --json or --trace.");
        if (recordedSeed is { } played && !flags.Contains("--seed")) seed = played;
        if (crash != null)
        {
            if (!flags.Contains("--seed")) seed = crash.Seed;
            if (crash.Build != null && crash.Build != game.Build)
                error.WriteLine("The report comes from another build of this game, so the crash may differ or not happen.");
            if (crash.TextHidden)
                error.WriteLine("The report hides typed text, so the crash may differ if the text mattered.");
        }
        var session = new GameSession(game, seed, replay, commands, party);
        // The report knows how far the game got, even when it was idle at the end.
        int end = until ?? crash?.Tick ?? session.LastTick;
        if (segments != null && (trace || save != null))
            throw new ArgumentException("Use --segments separately from --save and --trace.");
        int maxTick = trace || save != null ? TraceData.MaxTick : TraceArchive.MaxTick;
        if (end < 0 || end > maxTick)
            throw new ArgumentException($"Expected 0..{maxTick} ticks. Use --segments DIR for long recordings.");
        using var writer = segments != null ? new TraceWriter(segments) : null;

        var second = verify ? new GameSession(create(), seed, replay, commands, party) : null;
        var frames = trace || save != null ? new JsonArray() : null;
        var recent = new Queue<(int Tick, GameEvent Event)>(16);
        bool stopped = false;
        while (true)
        {
            var frame = frames != null || verify || writer != null ? session.Snapshot() : null;
            if (second != null && !JsonNode.DeepEquals(frame, second.Snapshot()))
            {
                output.WriteLine(new JsonObject
                {
                    ["verified"] = false, ["scenario"] = game.Title, ["build"] = game.Build,
                    ["tick"] = game.Tick, ["seed"] = seed, ["expected"] = frame, ["actual"] = second.Snapshot()
                }.ToJsonString());
                error.WriteLine($"Replay diverged at tick {game.Tick}.");
                return 1;
            }
            frames?.Add(frame);
            writer?.Append(frame!);
            foreach (var item in game.Events)
            {
                if (recent.Count == 16) recent.Dequeue();
                recent.Enqueue((game.Tick, item));
                if (item.Kind == stop) stopped = true;
            }
            if (stopped || game.Tick >= end) break;
            try
            {
                if (!session.Step()) break;
            }
            catch (Exception e) when (crash != null)
            {
                output.WriteLine(new JsonObject
                {
                    ["reproduced"] = true, ["scenario"] = game.Title, ["build"] = game.Build, ["seed"] = seed, ["tick"] = game.Tick,
                    ["error"] = e.GetType().FullName, ["message"] = e.Message,
                    ["stack"] = new JsonArray([.. e.ToString().Split('\n').Select(line => (JsonNode)line.TrimEnd())])
                }.ToJsonString());
                error.WriteLine($"The crash happened again at tick {game.Tick}. {e.GetType().Name}: {e.Message}");
                return 1;
            }
            second?.Step();
        }

        var history = new JsonArray();
        foreach (var (tick, item) in recent)
            history.Add(new JsonObject { ["tick"] = tick, ["event"] = TraceData.Event(item) });
        var summary = new JsonObject
        {
            ["format"] = TraceData.FormatFor(game), ["scenario"] = game.Title, ["runId"] = Guid.NewGuid().ToString("N"),
            ["build"] = game.Build, ["seed"] = seed, ["ticksPerSecond"] = Project.TicksPerSecond,
            ["tick"] = game.Tick, ["completed"] = game.IsComplete, ["succeeded"] = game.Succeeded, ["state"] = game.State,
            ["verified"] = verify, ["recentEvents"] = history, ["frames"] = frames
        };
        if (crash != null) summary["reproduced"] = false;
        string? failure = null;
        if (stop != null && !stopped) failure = $"Event '{stop}' did not occur by tick {game.Tick}.";
        else if (flags.Contains("--expect-complete") && !(game.IsComplete && game.Succeeded))
            failure = $"Expected successful completion by tick {end}.";
        else if (expectation != null && expectation.Check(summary["state"]!.AsObject()) is { } mismatch)
        {
            summary["failure"] = mismatch;
            failure = $"Expectation failed for {expectation.Name} at tick {game.Tick}.";
        }
        if (writer != null)
        {
            summary.Remove("frames");
            writer.Publish(summary);
        }
        if (save != null)
        {
            using var stream = new FileStream(save, FileMode.CreateNew, FileAccess.Write);
            using var json = new Utf8JsonWriter(stream);
            summary.WriteTo(json);
        }
        if (!trace) summary.Remove("frames");
        output.WriteLine(summary.ToJsonString());
        if (failure == null) return 0;
        error.WriteLine(failure);
        return 1;
    }

    // Report unique factors in first-use order. Bound the response for procedurally generated scenes.
    private static (object Factors, object Mapped, object Shaded) Materials(Scene scene)
    {
        const int limit = 64;
        var seen = new Dictionary<PbrMaterial, int>();
        var instances = new HashSet<ShaderMaterial>(ReferenceEqualityComparer.Instance);
        var shaded = new List<object>();
        var maps = new HashSet<(int, SurfaceMaps)>();
        var images = new Dictionary<Atlas, int>();
        var materials = new List<object>();
        var mapped = new List<object>();
        foreach (var batch in scene.Batches)
        {
            if (batch.Mesh.Material is not { } mat) continue;
            if (!seen.TryGetValue(mat, out int index))
            {
                seen.Add(mat, index = seen.Count);
                if (index < limit) materials.Add(Factors(mat));
            }
            if (batch.Mesh.Shading is { } shading && instances.Add(shading) && instances.Count <= limit)
                shaded.Add(new
                {
                    surface = shading.Shader.Name, factors = index,
                    lighting = shading.Shader.Unlit ? "unlit" : "lit",
                    state = new
                    {
                        blend = shading.State.Blend.ToString().ToLowerInvariant(), depthTest = shading.State.DepthTest,
                        depthWrite = shading.State.DepthWrite, cull = shading.State.Cull.ToString().ToLowerInvariant(),
                        fog = shading.State.Fog, order = shading.State.Order
                    },
                    parameters = shading.Shader.Parameters.ToDictionary(n => n, n =>
                    {
                        var v = shading[n];
                        return new[] { v.X, v.Y, v.Z, v.W };
                    })
                });
            if (batch.Mesh.Maps is not { } m || !maps.Add((index, m)) || maps.Count > limit) continue;
            mapped.Add(new
            {
                // Inline the factors in case earlier unmapped draws exhausted the first list.
                factors = Factors(mat), alpha = m.Alpha.ToString().ToLowerInvariant(),
                cutoff = m.Cutoff, doubleSided = m.DoubleSided, transmission = m.Transmission, ior = m.Ior,
                thickness = m.Thickness, baseColor = Slot(m.BaseColor, true),
                normal = Slot(m.Normal, false), metallicRoughness = Slot(m.MetallicRoughness, false),
                occlusion = Slot(m.Occlusion, false), emissive = Slot(m.Emissive, true)
            });
        }
        return (new { count = seen.Count, materials, truncated = seen.Count > limit },
            new { count = maps.Count, materials = mapped, truncated = maps.Count > limit },
            new { count = instances.Count, materials = shaded, truncated = instances.Count > limit });

        object? Slot(TextureMap? map, bool srgb)
        {
            if (map == null) return null;
            if (!images.TryGetValue(map.Image, out int image)) images.Add(map.Image, image = images.Count);
            return new
            {
                image, width = map.Image.Width, height = map.Image.Height, srgb, texCoord = map.TexCoord,
                wrapS = map.WrapS, wrapT = map.WrapT, minFilter = map.MinFilter, magFilter = map.MagFilter,
                anisotropy = map.Anisotropy,
                // Prepared images list their encodings in host preference order. Others generate mips at upload.
                prepared = map.Image.Prepared is { } p ? new
                {
                    role = p.Role.ToString().ToLowerInvariant(), levels = p.Levels,
                    formats = p.Chains.Select(c => c.Format.ToString().ToLowerInvariant())
                } : null
            };
        }

        static object Factors(PbrMaterial mat)
        {
            var c = mat.BaseColor;
            var e = mat.Emissive;
            return new
            {
                baseColor = new[] { c.X, c.Y, c.Z, c.W }, metallic = mat.Metallic, roughness = mat.Roughness,
                emissive = new[] { e.X, e.Y, e.Z }, translucency = new[] { mat.Translucency.X, mat.Translucency.Y, mat.Translucency.Z },
                scatter = new[] { mat.Scatter.X, mat.Scatter.Y, mat.Scatter.Z, mat.ScatterDepth }, hair = mat.Hair, clearCoat = mat.ClearCoat, clearCoatRoughness = mat.ClearCoatRoughness, normalScale = mat.NormalScale, occlusionStrength = mat.OcclusionStrength,
                region = mat.Region is { } r ? new[] { r.X, r.Y, r.Z, r.W } : null
            };
        }
    }

    private sealed record Expectation(string ObjectId, string? Field, JsonNode? Expected)
    {
        public string Name => Field == null ? ObjectId : $"{ObjectId}.{Field}";

        public static Expectation Parse(string text)
        {
            int equal = text.IndexOf('=');
            int dot = equal < 0 ? -1 : text.IndexOf('.', 0, equal);
            if (equal < 1 || dot == 0 || dot == equal - 1 || equal == text.Length - 1)
                throw new ArgumentException("Expected --expect OBJECT.FIELD=JSON, or OBJECT=JSON for a plain value in State.");
            return new(text[..(dot < 0 ? equal : dot)], dot < 0 ? null : text[(dot + 1)..equal], JsonNode.Parse(text[(equal + 1)..]));
        }

        public JsonObject? Check(JsonObject state)
        {
            JsonNode? value = null;
            bool found = Field == null ? state.TryGetPropertyValue(ObjectId, out value)
                : state[ObjectId] is JsonObject fields && fields.TryGetPropertyValue(Field, out value);
            if (found && JsonNode.DeepEquals(value, Expected)) return null;
            return new JsonObject
            {
                ["objectId"] = ObjectId, ["field"] = Field, ["expected"] = Expected, ["actual"] = value?.DeepClone(),
                ["missing"] = !found
            };
        }
    }

    private sealed record CrashInputs(int Seed, int Tick, string? Build, bool TextHidden);

    // A plain array of inputs, or a crash report that holds the array with its seed and last tick.
    private static (Replay<GameInput>?, Replay<PlayerCommand>?, Replay<PartyCommand>?, CrashInputs?) ReadInputs(
        string path, Project game, out int? recordedSeed)
    {
        recordedSeed = null;
        using var stream = File.OpenRead(path);
        if (stream.Length > 64 * 1024 * 1024) throw new InvalidDataException("Replay exceeds 64 MiB.");
        using var document = JsonDocument.Parse(stream, new() { AllowDuplicateProperties = false, MaxDepth = 64 });
        var array = document.RootElement;
        CrashInputs? crash = null;
        if (array.ValueKind == JsonValueKind.Object)
        {
            var root = JsonObject.Create(array)!;
            if (root["format"] is not JsonValue format || !format.TryGetValue(out string? name) || name is not (CrashReport.Format or RecordedPlay.Format))
                throw new InvalidDataException("Expected a JSON array of inputs, a played run or a crash report.");
            if (name == RecordedPlay.Format)
            {
                if (game is PartyGame) throw new InvalidDataException("A played run has the inputs of one player.");
                var played = RecordedPlay.Parse(root.ToJsonString());
                recordedSeed = played["seed"]!.GetValue<int>();
                return game is CommandGame ? (null, new([.. RecordedPlay.Entries(played, PlayerCommand.Parse)]), null, null)
                    : (new([.. RecordedPlay.Entries(played, TraceData.Input)]), null, null, null);
            }
            if (root["replay"] is not JsonObject recorded) throw new InvalidDataException("This crash report holds no inputs.");
            if (!TraceData.Required<bool>(recorded["complete"], "complete"))
                throw new InvalidDataException("This crash report holds only the last inputs of a long run, so it cannot be played from the start.");
            string expected = TraceData.FormatFor(game);
            if (TraceData.Required<string>(recorded["format"], "format") != expected)
                throw new InvalidDataException($"The crash report's inputs are for another kind of game. Expected {expected}.");
            crash = new(TraceData.Required<int>(recorded["seed"], "seed"), TraceData.Required<int>(recorded["tick"], "tick"),
                (string?)root["game"]?["build"], TraceData.Required<bool>(recorded["textHidden"], "textHidden"));
            array = array.GetProperty("replay").GetProperty("inputs");
        }
        if (array.ValueKind != JsonValueKind.Array || array.GetArrayLength() > TraceArchive.MaxTick)
            throw new InvalidDataException($"Expected a JSON array with at most {TraceArchive.MaxTick} inputs.");
        var inputs = new List<ScheduledInput<GameInput>>();
        var commands = new List<ScheduledInput<PlayerCommand>>();
        var party = new List<ScheduledInput<PartyCommand>>();
        foreach (var element in array.EnumerateArray())
        {
            if (element.ValueKind != JsonValueKind.Object || JsonObject.Create(element) is not { } item || item.Count != 2)
                throw new InvalidDataException("A replay entry needs tick and input.");
            int tick = TraceData.Required<int>(item["tick"], "tick");
            if (tick > TraceArchive.MaxTick) throw new InvalidDataException($"Replay exceeds {TraceArchive.MaxTick} ticks.");
            if (game is PartyGame) party.Add(new(tick, PartyCommand.Parse(item["input"])));
            else if (game is CommandGame) commands.Add(new(tick, PlayerCommand.Parse(item["input"])));
            else inputs.Add(new(tick, TraceData.Input(item["input"])));
        }
        return game switch
        {
            PartyGame => (null, null, new(party.ToArray()), crash),
            CommandGame => (null, new(commands.ToArray()), null, crash),
            _ => (new(inputs.ToArray()), null, null, crash)
        };
    }
}
