// Check the authored games using their real C# projects, with no graphics device.
// Usage: dotnet run tests/examples-smoke.cs
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

string[] unset = ["DISPLAY", "WAYLAND_DISPLAY"];

return await Check.Run(() =>
{
    using var scratch = new RenderProbe.Scratch("mantis-examples-");
    JsonNode Run(string project, int expected, params object[] args)
    {
        var result = Command.Run("dotnet", [Repo.Cli, "run", "--project", Path.Combine(Repo.Root, "samples", project), .. args],
            Repo.Root, timeout: TimeSpan.FromSeconds(180), unset: unset);
        Check.That(result.Code == expected, (project, result.Output, result.Error));
        return JsonNode.Parse(result.Output)!;
    }
    // Replay a sample, check its verified end tick and return the saved frames.
    (JsonNode End, JsonArray Frames) Replay(string project, int tick, params object[] expect)
    {
        var trace = Path.Combine(scratch.Path, project.ToLowerInvariant() + ".json");
        var end = Run(project, 0, ["--verify", "--expect-complete", .. expect, "--save", trace]);
        Check.That((bool)end["verified"]! && (bool)end["succeeded"]! && (int)end["tick"]! == tick, (project, end["tick"]));
        return (end, JsonNode.Parse(File.ReadAllText(trace))!["frames"]!.AsArray());
    }
    static JsonNode State(JsonArray frames, int tick) => frames[tick]!["state"]!;
    static bool Same(JsonNode? a, JsonNode? b) => JsonNode.DeepEquals(a, b);
    static IEnumerable<JsonNode> Events(JsonArray frames) => frames.SelectMany(f => f!["events"]!.AsArray().Select(e => e!));
    static string Timeline(JsonArray frames, string field = "kind") => string.Join(" ",
        frames.SelectMany(f => f!["events"]!.AsArray().Select(e => $"{f["tick"]}:{e![field]}")));
    // The film loops: the last frame matches the first and differs halfway through.
    static void Loops(string name, JsonArray frames, int middle) =>
        Check.That(Same(State(frames, 0), State(frames, frames.Count - 1)) && !Same(State(frames, 0), State(frames, middle)), name);

    {
        var (_, frames) = Replay("Breakwater", 729, "--expect", "mission.extracted=true");
        Check.Equal("barricade", (string?)frames[102]!["events"]![0]!["reason"]);
        Check.That((bool)State(frames, 120)["barricade"]!["solid"]! && !(bool)State(frames, 121)["barricade"]!["solid"]!, "barricade");
        Check.Equal(8.0, (double)State(frames, 140)["player"]!["x"]!);
        var stunned = frames[178]!["events"]!.AsArray().Where(e => (string?)e!["kind"] == "stunned").Select(e => (string)e!["objectId"]!);
        Check.Equal("sentry,warden", string.Join(",", stunned));
        Check.That((bool)State(frames, 387)["mission"]!["hasIntel"]!, "intel");
        Check.Equal("extracted", (string?)frames[729]!["events"]!.AsArray()[^1]!["kind"]);
        var failed = Run("Breakwater", 1, "--no-build", "--until", 120, "--expect", "barricade.solid=false");
        Check.That(Truthy(failed["failure"]!["actual"]) && !Truthy(failed["failure"]!["expected"]), failed["failure"]);
    }
    {
        var (end, frames) = Replay("Starfall", 1290, "--expect", "mission.victory=true");
        var kinds = Events(frames).Select(e => (string)e["kind"]!).ToList();
        Check.That(kinds.Count(k => k == "wave-cleared") == 2 && kinds.Count(k => k == "boss-arrived") == 1, string.Join(",", kinds));
        Check.That(kinds.Contains("overdrive") && kinds.Contains("pulse") && kinds.Contains("victory"), string.Join(",", kinds));
        Check.Equal(19, (int)end["state"]!["mission"]!["kills"]!);
    }
    {
        var (end, frames) = Replay("Crossing", 1920, "--expect", "courier.arrived=true");
        var kinds = Events(frames).Select(e => (string)e["kind"]!).ToList();
        Check.Equal("jumped vaulted fired breached collapsed crossed arrived", string.Join(" ", kinds.Where(k => k != "step")));
        Check.That(kinds.Count(k => k == "step") is > 35 and < 70, kinds.Count(k => k == "step"));
        var runner = State(frames, 450)["courier"]!;
        Check.That(!(bool)runner["grounded"]! && (double)runner["y"]! > 1 && Math.Abs((double)runner["z"]! - 6) < .1, runner);
        Check.That((bool)State(frames, 481)["courier"]!["grounded"]!, "landed");
        Check.That(!(bool)State(frames, 779)["wall"]!["open"]!, "wall open early");
        Check.Equal(144, (int)State(frames, 780)["wall"]!["movingBlocks"]!);
        Check.That((double)State(frames, 820)["wall"]!["fragmentY"]! > 3, State(frames, 820)["wall"]);
        Check.Equal(0, (int)end["state"]!["wall"]!["movingBlocks"]!);
        Check.That((bool)end["state"]!["wall"]!["crossed"]! && (double)end["state"]!["courier"]!["z"]! == -34, end["state"]);
    }
    {
        var (_, frames) = Replay("Pelagic", 1440);
        Check.That(Same(State(frames, 0), State(frames, frames.Count - 1)), "Pelagic loop");
        Check.Equal(2, (int)State(frames, 120)["manta"]!["phase"]!);
        var expected = string.Join(" ", Enumerable.Range(1, 6).Select(i => $"{240 * i}:wingbeat").Append("1440:returned"));
        Check.Equal(expected, Timeline(frames));
    }
    {
        // Foot sliding and seeks into fades are measured by tests/drillyard-smoke.cs.
        var (end, frames) = Replay("Drillyard", 2880);
        Check.Equal("600:jump 600:state 618:state 639:land 639:state 720:drill 748:state 900:drill 900:state 924:reload",
            Timeline(frames).Split(' ').Where(e => int.Parse(e.Split(':')[0]) is >= 600 and <= 924).Aggregate((a, b) => a + " " + b));
        Check.Equal("reload", (string?)State(frames, 940)["runner"]!["upper"]);
        Check.Equal(2, State(frames, 752)["runner"]!["blend"]!.AsObject().Count);
        Check.That((bool)end["state"]!["feet"]!["left"]!["planted"]! && (string?)end["state"]!["runner"]!["state"] == "move", end["state"]);
    }
    {
        var (_, frames) = Replay("Glasshouse", 960);
        Loops("Glasshouse", frames, 480);
        Check.Equal("480:approached 960:returned", Timeline(frames));
    }
    {
        var (_, frames) = Replay("Foundry", 720);
        Loops("Foundry", frames, 360);
        Check.Equal("360:reversed 720:reversed", Timeline(frames));
    }
    {
        var (_, frames) = Replay("Clerestory", 960);
        Loops("Clerestory", frames, 480);
        double[] stops = [.. new[] { 0, 480, 960 }.Select(t => (double)State(frames, t)["exposure"]!["stops"]!)];
        Check.That(stops.SequenceEqual([.35, -1.65, .35]), string.Join(",", stops));
        Check.Equal("480:dimmed 960:returned", Timeline(frames));
    }
    {
        var (_, frames) = Replay("Lamplighter", 960);
        Loops("Lamplighter", frames, 480);
        var powers = string.Join(" ", Enumerable.Range(0, 5).Select(i => State(frames, 240 * i))
            .Select(s => $"{(double)s["lamp"]!["power"]!},{(double)s["arch"]!["power"]!}"));
        Check.Equal("1,1 1,0 0,1 0,0 1,1", powers);
        Check.That(!Same(State(frames, 0)["lamp"]!["x"], State(frames, 96)["lamp"]!["x"]), "the lamp does not move");
        Check.That(Same(State(frames, 0)["lamp"], State(frames, 192)["lamp"]), "the lamp does not return");
    }
    {
        var (_, frames) = Replay("Ornithopter", 960);
        var (first, moving, half, last) = (State(frames, 0), State(frames, 60), State(frames, 480), State(frames, 960));
        Check.That(Same(first, last) && !Same(first["studio"], half["studio"]), "studio");
        Check.That(Same(first["crank"], half["crank"]) && !Same(half["crank"], moving["crank"]), "crank");
        Check.That(Same(first["camera"], half["camera"]) && !Same(half["camera"], moving["camera"]), "camera");
        Check.Equal(8, Events(frames).Count(e => (string?)e["kind"] == "revolution"));
    }
    {
        var (_, frames) = Replay("Threshold", 960);
        Check.That(Same(State(frames, 0), State(frames, 960)), "Threshold loop");
        Check.That((double)State(frames, 0)["camera"]!["z"]! > 0 && 0 > (double)State(frames, 480)["camera"]!["z"]!, "camera path");
        Check.Equal("219:opened 888:closed 960:returned", Timeline(frames));
    }
    {
        var (_, frames) = Replay("Verdigris", 720);
        Loops("Verdigris", frames, 360);
        Check.Equal("360:reversed 720:reversed", Timeline(frames));
    }
    {
        // The light walks behind the bather before the camera draws back to the cheapest level of detail.
        var (_, frames) = Replay("Onsen", 1500);
        Check.Equal("450:light 1110:camera", Timeline(frames, "objectId"));
        Check.That((double)State(frames, 300)["light"]!["behind"]! == 0 && (double)State(frames, 900)["light"]!["behind"]! == 1, "Onsen light");
        Check.That((int)State(frames, 900)["camera"]!["detail"]! == 0 && (int)State(frames, 1500)["camera"]!["detail"]! == 2, "Onsen detail");
    }
    {
        var (_, frames) = Replay("Meridian", 960);
        // The second walk repeats the camera path under the sunset light.
        Check.That(Same(State(frames, 0), State(frames, 960)) && (string?)State(frames, 240)["sun"] == "noon", "Meridian loop");
        var sunset = State(frames, 240).DeepClone();
        sunset["sun"] = "sunset";
        Check.That(Same(State(frames, 720), sunset), State(frames, 720));
        Check.Equal("480:sunset 960:noon", Timeline(frames, "objectId"));
    }
    {
        var (_, frames) = Replay("Gaslight", 1200);
        // The dark garland moves one step every half second.
        Check.Equal("0,9,8,0", string.Join(",", new[] { 0, 30, 60, 300 }.Select(t => (int)State(frames, t)["darkGarland"]!)));
        Check.That((double)State(frames, 0)["camera"]!["z"]! > 0 && 0 > (double)State(frames, 600)["camera"]!["z"]!, "camera path");
        Check.Equal("600:crane 900:overview", Timeline(frames));
        // Visitors keep walking and stop at the stalls.
        var crowd = State(frames, 1200)["crowd"]!;
        Check.That((int)crowd["browsing"]! is > 5 and < 56 && (double)crowd["walked"]! > 400, crowd);
    }
    {
        var (_, frames) = Replay("Undercroft", 720);
        Check.That(Same(State(frames, 0), State(frames, 720)) && (string?)State(frames, 480)["panel"] == "breached", "Undercroft");
        Check.Equal("420:breached 540:rebuilt", Timeline(frames));
    }
    {
        // The walk ends in the vestry with the door open. tests/cloister-smoke.cs checks the acoustics on the way.
        var (_, frames) = Replay("Cloister", 1080);
        Check.That((string?)State(frames, 1080)["listener"]!["room"] == "vestry" && (double)State(frames, 1080)["door"]!["open"]! == 1,
            State(frames, 1080));
    }
    {
        // The visit ends beside the lit lantern. tests/courtyard-smoke.cs repeats it in every light and weather.
        var (end, _) = Replay("Courtyard", 2731);
        Check.That((bool)end["state"]!["terrace"]!["reached"]! && (bool)end["state"]!["lantern"]!["lit"]!, end["state"]);
    }
    {
        // The walk ends at the tower with all eight lanterns burning. tests/after-rain-smoke.cs repeats it in every weather.
        var (end, _) = Replay("AfterTheRain", 2905);
        Check.That((int)end["state"]!["lanterns"]!["passed"]! == 8 && (int)end["state"]!["lanterns"]!["lit"]! == 8, end["state"]);
    }
    {
        // The guard hears the can, chases the intruder, loses sight at the east wall, searches and resumes its patrol.
        var (_, frames) = Replay("Watchpost", 820);
        Check.Equal("1:patrol route 30:walk to noise 41:chase intruder 387:search last sighting 537:patrol route",
            string.Join(" ", frames.SelectMany(f => f!["events"]!.AsArray().Where(e => (string?)e!["kind"] == "decision")
                .Select(e => $"{f["tick"]}:{e!["objectId"]}"))));
        var lost = State(frames, 387)["decision"]!;
        Check.That((string?)lost["rule"] == "remembers intruder" &&
            ((string?)lost["observations"]![0]!)!.Contains("blocked by the east wall"), lost);
        // Inspect finds the transition and the one before it on the recorded trace, without rerunning the game.
        var inspect = Command.Run("dotnet", [Repo.Cli, "inspect", "--project", Path.Combine(Repo.Root, "samples", "Watchpost"),
            Path.Combine(scratch.Path, "watchpost.json"), "decision", "--tick", 500], Repo.Root, timeout: TimeSpan.FromSeconds(60), unset: unset);
        Check.That(inspect.Code == 0, inspect.Error);
        var change = JsonNode.Parse(inspect.Output)!["lastChange"]!;
        Check.That((int)change["tick"]! == 387 && (string?)change["previous"]!["to"] == "chase intruder", change);
        var resumed = State(frames, 537)["decision"]!;
        Check.That((string?)resumed["rule"] == "otherwise" && resumed["observations"]!.ToJsonString().Contains("151 ticks ago"), resumed);
    }
    {
        // Eight levels, eight golds. The untouched level must not lose a stone before the first ball lands.
        var (end, frames) = Replay("Tumbledown", 6021, "--expect", "medals.level-8=3");
        var events = Events(frames).ToList();
        Check.Equal(8, events.Count(e => (string?)e["kind"] == "won" && (string?)e["reason"] == "gold"));
        Check.That(end["state"]!["medals"]!.AsObject().All(m => (int)m.Value! == 3), end["state"]);
        Check.That(events.Count(e => (string?)e["kind"] is "lost" or "rejected") == 0, "no failures");
        for (int tick = 0; tick < 212; tick++) Check.That((int)State(frames, tick)["banners"]!["red"]! == 2 && (bool?)State(frames, tick)["result"]!["medal"] is null, tick);

        // A browser has no fused multiply-add, so one library call in a level can build another world there. Without hardware
        // intrinsics .NET rounds like a browser. Every tick must still match.
        var plain = Path.Combine(scratch.Path, "tumbledown-plain.json");
        var rounded = Command.Run("dotnet", [Repo.Cli, "run", "--project", Path.Combine(Repo.Root, "samples", "Tumbledown"), "--no-build", "--save", plain],
            Repo.Root, new Dictionary<string, string> { ["DOTNET_EnableHWIntrinsic"] = "0" }, timeout: TimeSpan.FromSeconds(180), unset: unset);
        Check.That(rounded.Code == 0, rounded.Error);
        var other = JsonNode.Parse(File.ReadAllText(plain))!["frames"]!.AsArray();
        int differs = Enumerable.Range(0, frames.Count).FirstOrDefault(t => !Same(frames[t], other[t]), -1);
        Check.Equal(-1, differs);

        // Each step is a command held from its tick for a number of ticks.
        string Script(string name, params (int Tick, int Ticks, string Input, string Press)[] steps)
        {
            var path = Path.Combine(scratch.Path, name);
            var entries = steps.SelectMany(step => Enumerable.Range(0, step.Ticks).Select(i =>
                $$$"""{"tick":{{{step.Tick + i}}},"input":{{{{(i == 0 && step.Press != "" ? $"\"pressed\":[\"{step.Press}\"]," : "")}}}{{{step.Input}}}}}"""));
            File.WriteAllText(path, $"[{string.Join(",", entries)}]");
            return path;
        }
        const string away = "\"lookX\":-0.8,\"lookY\":0.1,\"absoluteLook\":true";
        void Play(string replay, int until, params (string Path, string Value)[] expect)
        {
            var state = Run("Tumbledown", 0, "--no-build", "--replay", replay, "--until", until, "--verify")["state"]!;
            foreach (var (path, value) in expect)
                Check.Equal(value, path.Split('.').Aggregate(state, (node, name) => node[name]!).ToString());
        }
        // A tap costs nothing. Four shots at the cliff lose the first level, and R starts it again.
        Play(Script("tap.json", (1, 5, away + ",\"held\":[\"fire\"]", "fire"), (6, 1, away, "")), 60, ("ammunition.fired", "0"));
        (int, int, string, string)[] wasted = [.. new[] { 1, 120, 240, 360 }.Select(t => (t, 12, away + ",\"held\":[\"fire\"]", "fire"))];
        Play(Script("wasted.json", wasted), 1100, ("result.verdict", "out-of-shots"));
        Play(Script("retry.json", [.. wasted, (1101, 1, away, "reload")]), 1102, ("result.verdict", "none"), ("ammunition.iron", "4"), ("level.number", "1"), ("banners.red", "2"));
        // E moves on to the open levels and stops at the first closed one.
        Play(Script("levels.json", (10, 1, "\"lean\":1", ""), (30, 1, "\"lean\":1", ""), (50, 1, "\"lean\":1", "")), 60, ("level.number", "3"), ("banners.blue", "2"));
        // Knocking a cottage about loses the third level.
        Play(Script("cottage.json", (10, 1, "\"lean\":1", ""), (30, 1, "\"lean\":1", ""), (60, 70, "\"lookX\":0.156,\"lookY\":-0.137,\"absoluteLook\":true,\"held\":[\"fire\"]", "fire")),
            500, ("result.verdict", "blue-fell"));
    }
    {
        // Porters use the gate, then the breach. Once the gate closes, nobody passes where it stands.
        var (_, frames) = Replay("Shortcut", 1487);
        Check.Equal("300:breached 660:closed", string.Join(" ", frames.SelectMany(f => f!["events"]!.AsArray()
            .Where(e => (string?)e!["kind"] != "delivered").Select(e => $"{f["tick"]}:{e!["kind"]}"))));
        int gate = 0, breach = 0;
        for (int tick = 1; tick < frames.Count; tick++)
            for (int i = 0; i < 6; i++)
            {
                var (was, now) = (State(frames, tick - 1)[$"porter-{i}"]!, State(frames, tick)[$"porter-{i}"]!);
                Check.That((bool)now["reachable"]!, (tick, i, now));
                double x = (double)now["x"]!, z = (double)now["z"]!;
                // The feet stay half a body away from the wall, except inside an opening.
                bool atGate = z is > 3.89 and < 5.71, atBreach = z is > -4.71 and < -2.89;
                Check.That(Math.Abs(x) > .499 || (atGate && tick < 660) || (atBreach && tick >= 300), (tick, i, now));
                if ((double)was["x"]! < 0 == x < 0) continue;
                if (atGate) gate++;
                else breach++;
            }
        Check.That(gate >= 6 && breach >= 12, (gate, breach));
        Check.That((int)State(frames, 1487)["mesh"]!["tilesBuilt"]! - (int)State(frames, 0)["mesh"]!["tilesBuilt"]! <= 4, "local updates");
    }
    {
        // The hall stands without one pillar and falls without the second. Nobody walks into the rubble, and the ruin is
        // the same after it was streamed out.
        var (_, frames) = Replay("Keystone", 2040);
        Check.Equal("300:lit 377:fired 445:settled 900:lit 920:fired 1309:settled 1500:left 1560:returned", string.Join(" ",
            frames.SelectMany(f => f!["events"]!.AsArray().Where(e => (string?)e!["kind"] != "delivered").Select(e => $"{f["tick"]}:{e!["kind"]}"))));
        JsonNode HallAt(int tick) => State(frames, tick)["hall"]!;
        Check.That((int)HallAt(0)["loose"]! == 0 && (double)HallAt(0)["stress"]! < .5, HallAt(0));
        // The first blast costs one pillar. The others carry more.
        Check.That((int)HallAt(899)["loose"]! < 8 && (double)HallAt(899)["stress"]! is > .8 and < 1, HallAt(899));
        Check.That((int)HallAt(1309)["loose"]! > 50 && (int)HallAt(1309)["standing"]! > 10, HallAt(1309));
        Check.Equal((string?)HallAt(1499)["stones"], (string?)HallAt(1560)["stones"]);
        Check.That(HallAt(1499)["stones"] is not null && HallAt(1530)["stones"] is null, "streaming");
        Check.Equal((int)State(frames, 1499)["mesh"]!["surfaces"]!, (int)State(frames, 1560)["mesh"]!["surfaces"]!);
        int hall = 0, gate = 0;
        for (int tick = 1; tick < frames.Count; tick++)
            for (int i = 0; i < 6; i++)
            {
                var (was, now) = (State(frames, tick - 1)[$"porter-{i}"]!, State(frames, tick)[$"porter-{i}"]!);
                Check.That((bool)now["reachable"]! && (double)now["y"]! == 0, (tick, i, now));
                double x = (double)now["x"]!, z = (double)now["z"]!;
                // The danger area is empty from each blast until the last stone rests.
                bool closed = tick is (>= 377 and < 445) or (>= 920 and < 1309);
                Check.That(!closed || Math.Abs(x) >= 6.09 || z is <= -6.49 or >= .09, (tick, i, now));
                if ((double)was["x"]! < 0 == x < 0) continue;
                if (z < -1.2) hall++;
                else gate++;
                Check.That(z < -1.2 == tick < 920, (tick, i, now));
            }
        Check.That(hall >= 12 && gate >= 6, (hall, gate));
    }
    {
        // The flame runs down the trail, the store blows up, and nothing of it moves once the wreck burns.
        var (_, frames) = Replay("Tinderbox", 963);
        Check.Equal("150:lit 363:exploded 962:burning", string.Join(" ",
            frames.SelectMany(f => f!["events"]!.AsArray().Select(e => $"{f["tick"]}:{e!["kind"]}"))));
        JsonNode StoreAt(int tick) => State(frames, tick)["store"]!;
        Check.That((int)StoreAt(362)["loose"]! == 0 && (int)StoreAt(362)["landings"]! == 0, StoreAt(362));
        Check.That((int)State(frames, 362)["trail"]!["sparks"]! > 30, "sparks");
        var wreck = StoreAt(963);
        Check.That((int)wreck["loose"]! > 40 && (int)wreck["standing"]! < 10 && (int)wreck["landings"]! is >= 8 and < 48, wreck);
        Check.That(!(bool)wreck["moving"]! && (bool)wreck["burning"]!, wreck);
    }
    {
        // The torch lasts from brazier to brazier, the crate holds the gate open and the sixth fire opens the door.
        var (end, frames) = Replay("Emberdeep", 3512);
        Check.Equal("104:kindle 533:kindle 1934:kindle 2281:press 2423:kindle 2441:flare 2872:kindle 3214:door 3363:home", string.Join(" ",
            Timeline(frames).Split(' ').Where(e => e.Split(':')[1] is "kindle" or "press" or "release" or "flare" or "door" or "hurt" or "home")));
        JsonNode MineAt(int tick) => State(frames, tick)["mine"]!;
        Check.That(!(bool)MineAt(2280)["gate"]! && (bool)MineAt(2400)["gate"]! && (int)MineAt(2400)["braziers"]! == 3, MineAt(2400));
        Check.That((int)end["state"]!["mine"]!["cinders"]! == 11 && (int)end["state"]!["mine"]!["deaths"]! == 0, end["state"]);
    }
    {
        // The courier turns back from its detour once the cut is open, and the cut survives eviction. A year passes meanwhile.
        var (_, frames) = Replay("Ridgeway", 2568);
        var baked = Command.Run("dotnet", [Repo.Cli, "bake", "--check", "--project", Path.Combine(Repo.Root, "samples", "Ridgeway"), "--no-build"], Repo.Root, unset: unset);
        Check.That(baked.Code == 0, (baked.Output, baked.Error));
        Check.Equal("60:dug 120:broken 528:summer 1097:evicted 1108:delivered 1128:autumn 1378:restored 1728:winter 2153:returned 2328:spring", string.Join(" ",
            frames.SelectMany(f => f!["events"]!.AsArray().Select(e => $"{f["tick"]}:{e!["kind"]}"))));
        int crossed = 0;
        for (int tick = 2; tick < frames.Count; tick++)
        {
            var (was, now) = (State(frames, tick - 1)["courier"]!, State(frames, tick)["courier"]!);
            Check.That((bool)now["grounded"]! && Math.Abs((double)now["y"]! - (double)now["ground"]!) < .002, (tick, now));
            if ((double)was["x"]! < 0 == (double)now["x"]! < 0) continue;
            Check.That(Math.Abs((double)now["z"]!) < 2, (tick, now));
            crossed++;
        }
        Check.Equal(2, crossed);
        // The courier leaves the road, walks through the dug cut and crosses the riverbed.
        foreach (var (tick, ground) in new[] { (1, "dirt"), (150, "grass"), (330, "dirt"), (720, "gravel"), (2153, "dirt") })
            Check.Equal(ground, (string)State(frames, tick)["courier"]!["on"]!);
    }
    {
        // The truck delivers its whole load. The mounds twist the suspension from stop to stop, no tire pulls harder than
        // its load and grip allow, and the riverbed is crossed on gravel.
        var (_, frames) = Replay("Overland", 2311);
        Check.Equal("passed passed passed passed passed passed delivered", string.Join(" ",
            frames.SelectMany(f => f!["events"]!.AsArray().Select(e => (string)e!["kind"]!))));
        double twist = 0;
        for (int tick = 0; tick < frames.Count; tick++)
        {
            var state = State(frames, tick);
            Check.That((double)state["truck"]!["upright"]! > .7 && (int)state["load"]!["aboard"]! == 6, (tick, state["truck"]));
            double[] travel = [.. Enumerable.Range(0, 4).Select(i => (double)state[$"wheel-{i}"]!["travel"]!)];
            twist = Math.Max(twist, Math.Abs(travel[0] - travel[1] - travel[2] + travel[3]) / 2);
            for (int i = 0; i < 4; i++)
            {
                var wheel = state[$"wheel-{i}"]!;
                Check.That(travel[i] is > -.2 and < .22, (tick, i, wheel));
                Check.That((bool)wheel["grounded"]! ? (double)wheel["traction"]! <= 1.4 * (double)wheel["load"]! + 1 : (double)wheel["load"]! == 0, (tick, i, wheel));
            }
        }
        Check.That(twist > .28, twist);
        Check.That((double)State(frames, 2311)["truck"]!["along"]! > 244 && Math.Abs((double)State(frames, 2311)["truck"]!["speed"]!) < .1, "parked");
        foreach (var (tick, ground) in new[] { (1, "dirt"), (1100, "gravel"), (1300, "dirt") })
            Check.Equal(ground, (string)State(frames, tick)["truck"]!["on"]!);
    }
    {
        // The river carries the crates to the cove, the tide lifts the boat, and the boulder splashes.
        var (_, frames) = Replay("Tidewater", 2879);
        var events = frames.SelectMany(f => f!["events"]!.AsArray().Select(e => (Tick: (int)f["tick"]!, Kind: (string)e!["kind"]!, Id: (string)e["objectId"]!))).ToArray();
        int At(string kind) => events.Single(e => e.Kind == kind).Tick;
        Check.Equal(60, At("opened"));
        Check.Equal(1500, At("pushed"));
        Check.That(At("splashed") is > 1560 and < 1640 && At("afloat") is > 900 and < 1400 && At("moored") > 2000, string.Join(" ", events));
        Check.Equal(6, events.Count(e => e.Kind == "delivered"));
        double before = (double)State(frames, 200)["boat"]!["z"]!;
        Check.That(Math.Abs((double)State(frames, 800)["boat"]!["z"]! - before) < .05, "the stranded boat moved at low tide");
        for (int i = 0; i < 6; i++)
        {
            // They float at every tick after the first second, and never drown or fly.
            for (int tick = 120; tick < frames.Count; tick += 30)
                Check.That((double)State(frames, tick)[$"crate-{i}"]!["submerged"]! is >= 0 and <= 1 && (double)State(frames, tick)[$"crate-{i}"]!["speed"]! < 7, (tick, i));
            Check.That((double)State(frames, frames.Count - 1)[$"crate-{i}"]!["z"]! > 6, i);
        }
    }
    {
        // Skips and seeks are measured by tests/portcullis-smoke.cs.
        var (_, frames) = Replay("Portcullis", 1327);
        Check.Equal("109:cutscene 259:light 285:light 439:unlatch 669:open 769:watched", string.Join(" ",
            Timeline(frames).Split(' ').Where(e => !e.EndsWith("clank"))));
        Check.That(!(bool)State(frames, 768)["traveller"]!["control"]! && (bool)State(frames, 769)["traveller"]!["control"]!, "control");
    }
    {
        // tests/marble-run-smoke.cs opens the gate at other ticks and compares every tick with the browser.
        var (_, frames) = Replay("MarbleRun", 1913);
        string[] events = Timeline(frames).Split(' '), finished = [.. events.Where(e => e.EndsWith(":finished"))];
        Check.Equal("61:open 865:stairs 1394:finished 1673:finished", $"{events[0]} {events[1]} {finished[0]} {finished[^1]}");
        var frame = Command.Run("dotnet", [Repo.Cli, "audit", "--project", Path.Combine(Repo.Root, "samples", "MarbleRun"), "--no-build", "--tick", 60],
            Repo.Root, timeout: TimeSpan.FromSeconds(60), unset: unset);
        var report = JsonNode.Parse(frame.Output)!["audit"]!;
        Check.That(frame.Code == 0 && !Truthy(report["warnings"]) && !Truthy(report["incomplete"]), (frame.Error, report["issues"]));
    }
    {
        // The courier crosses at a green light and then walks out in front of a car, which brakes.
        // tests/crosstown-smoke.cs compares every tick with the browser.
        var (_, frames) = Replay("Crosstown", 2311);
        Check.Equal("392:stepped-out 558:crossed 2073:stepped-out 2074:braked 2239:crossed 2311:delivered", Timeline(frames));
        Check.That((int)State(frames, 2311)["people"]!["arrivals"]! > 10, State(frames, 2311)["people"]);
    }
    {
        // tests/scan-smoke.cs compares the pictures.
        var (_, frames) = Replay("Kopje", 900);
        Check.Equal("420:arrived 540:left 900:returned", Timeline(frames));
    }
    {
        // The second throw knocks a rival away and the third touches the jack. tests/online-smoke.cs plays it online.
        var (end, frames) = Replay("Boules", 1479);
        Check.That((int)end["state"]!["round"]!["points"]! == 3 && Events(frames).Any(e => (string?)e["kind"] == "hit" && (string?)e["objectId"] == "jack"), end["state"]);
    }
    {
        // tests/storm-smoke.cs repeats the strike and compares the trip with the browser.
        var (_, frames) = Replay("Storm", 2251);
        Check.Equal("742:struck 790:exploded 1067:exploded 1344:exploded 2100:home", string.Join(" ",
            Timeline(frames).Split(' ').Where(e => e.EndsWith("struck") || e.EndsWith("exploded") || e.EndsWith("home"))));
    }
    {
        // The crate holds the gate open, a laser and a blade strike once each, and the block shades the way past the other laser.
        var (_, frames) = Replay("Gauntlet", 1313);
        Check.Equal("128:opened 271:reached 420:hurt 495:recovered 885:reached 953:hurt 1028:recovered 1313:escaped", Timeline(frames));
        Check.Equal("laser blade", string.Join(" ", Events(frames).Where(e => (string?)e["kind"] == "hurt").Select(e => (string)e["reason"]!)));
        Check.That((double)State(frames, 600)["lasers"]!["steadyEnd"]! > 3.3 && (double)State(frames, 780)["lasers"]!["steadyEnd"]! < -2.8, "shadow");
        var frame = Command.Run("dotnet", [Repo.Cli, "audit", "--project", Path.Combine(Repo.Root, "samples", "Gauntlet"), "--no-build", "--tick", 60],
            Repo.Root, timeout: TimeSpan.FromSeconds(60), unset: unset);
        var report = JsonNode.Parse(frame.Output)!["audit"]!;
        Check.That(frame.Code == 0 && !Truthy(report["warnings"]) && !Truthy(report["incomplete"]), (frame.Error, report["issues"]));
    }
    {
        // One cut, plain and then with every effect. Slow motion makes the straw's fall longer, never the way to the cut.
        var (_, frames) = Replay("Haymaker", 620);
        Check.Equal("70:whoosh 77:cut 118:land 340:whoosh 347:cut 347:boom 466:land", Timeline(frames));
        Check.That((double)State(frames, 80)["time"]!["rate"]! == 1 && (double)State(frames, 400)["time"]!["rate"]! < .2, "Haymaker");
    }
    {
        // The lantern, the bell and the key follow from what the traveller says. tests/nightcap-smoke.cs compares the languages.
        var (_, frames) = Replay("Nightcap", 3499);
        Check.Equal("590:soup 1170:wireless 2420:lamp 2620:bell 2800:key 3170:sleep", string.Join(" ",
            Timeline(frames).Split(' ').Where(e => !e.EndsWith("say"))));
    }
    {
        // The run cuts every fruit, statue and pillar. The digest covers all pieces.
        var (end, _) = Replay("Halves", 3752);
        var result = end["state"]!["result"]!;
        Check.That((int)result["score"]! == 3359 && (int)result["perfect"]! == 13 && (int)result["halved"]! == 30 && (int)result["missed"]! == 0, result);
        Check.Equal("9fc1c8c2628ca46a", (string?)end["state"]!["pieces"]!["digest"]);
    }
    {
        // Three castles, and the crown of the last. tests/castellan-smoke.cs compares every tick with the browser.
        var (end, frames) = Replay("Castellan", 2804);
        Check.Equal("0:raised 270:left 320:raised 560:left 610:raised 2167:found 2288:opened 2327:opened 2345:found 2580:opened 2634:crowned", Timeline(frames));
        Check.Equal("Oakbarrow", (string?)end["state"]!["castle"]!["name"]);
    }
    {
        // The recorded race. A change of the track or of its physics moves these ticks.
        var (_, frames) = Replay("Switchback", 2699);
        Check.Equal("90:go 904:smashed 929:smashed 2218:roll 2368:landed 2549:finished 2609:smashed", string.Join(" ", Timeline(frames).Split(' ')
            .Where(e => e.EndsWith("go") || e.EndsWith("smashed") || e.EndsWith("roll") || e.EndsWith("finished") || e == "2368:landed")));
        Check.That((int)State(frames, 2699)["car"]!["rolls"]! == 1 && (double)State(frames, 2699)["race"]!["clock"]! == 40.98, "Switchback");
    }
    // The generators for these films previously collapsed whole rows of triangles.
    foreach (var name in new[] { "Pelagic", "Glasshouse", "Foundry", "Clerestory", "Lamplighter", "Ornithopter", "Threshold",
        "Verdigris", "Meridian", "Gaslight", "Undercroft", "Watchpost", "Shortcut", "Keystone", "Tinderbox", "Cloister", "Courtyard", "Ridgeway", "Overland", "Tidewater", "Tumbledown", "Portcullis", "Crosstown", "Kopje", "Storm", "Haymaker", "Boules", "Halves", "Switchback", "Nightcap", "Emberdeep", "Castellan" })
    {
        var frame = Command.Run("dotnet", [Repo.Cli, "audit", "--project", Path.Combine(Repo.Root, "samples", name), "--no-build", "--tick", 60],
            Repo.Root, timeout: TimeSpan.FromSeconds(60), unset: unset);
        // The audit counts every plant of Ridgeway at full detail, stops at its limit and reports that as a failure.
        bool large = name == "Ridgeway";
        Check.That(frame.Code == 0 || large, (name, frame.Error));
        var report = JsonNode.Parse(frame.Output)!["audit"]!;
        Check.That(large ? (int)report["errors"]! == 0 && report["issues"]!.AsArray().All(i => (string?)i!["code"] == "scanLimit")
            : !Truthy(report["warnings"]) && !Truthy(report["incomplete"]), (name, report["issues"]));
    }
    Console.WriteLine("Verified harbor extraction, Crown, village crossing, Pelagic, Glasshouse, Foundry, Clerestory, Lamplighter, " +
        "Ornithopter, Threshold, Verdigris, Onsen, Meridian, Gaslight, Undercroft, Watchpost, Shortcut, Keystone, Tinderbox, Cloister, Courtyard, Ridgeway, Overland, Tidewater, Tumbledown, Portcullis, Crosstown, Kopje, Storm, Haymaker, Boules, Halves, Switchback, Nightcap, Emberdeep, Castellan and the Drillyard drill.");
    return Task.CompletedTask;
});

static bool Truthy(JsonNode? node) => node switch
{
    null => false,
    JsonArray array => array.Count > 0,
    JsonObject obj => obj.Count > 0,
    JsonValue value when value.TryGetValue(out bool b) => b,
    JsonValue value when value.TryGetValue(out string? s) => !string.IsNullOrEmpty(s),
    JsonValue value when value.TryGetValue(out double d) => d != 0,
    _ => true,
};
