using System.Text.Json.Nodes;
using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Tumbledown : Example
{
    protected override void Verify()
    {
        // Eight levels, eight golds. The untouched level must not lose a stone before the first ball lands.
        var (end, frames) = Replay(6021, "--expect", "medals.level-8=3");
        var events = Events(frames).ToList();
        Check.Equal(8, events.Count(e => (string?)e["kind"] == "won" && (string?)e["reason"] == "gold"));
        Check.That(end["state"]!["medals"]!.AsObject().All(m => (int)m.Value! == 3), end["state"]);
        Check.That(events.Count(e => (string?)e["kind"] is "lost" or "rejected") == 0, "no failures");
        for (int tick = 0; tick < 212; tick++) Check.That((int)State(frames, tick)["banners"]!["red"]! == 2 && (bool?)State(frames, tick)["result"]!["medal"] is null, tick);

        // A browser has no fused multiply-add, so one library call in a level can build another world there. Without hardware
        // intrinsics .NET rounds like a browser. Every tick must still match.
        var plain = Path.Combine(Scratch, "tumbledown-plain.json");
        var rounded = Tool("run", ["--no-build", "--save", plain], new Dictionary<string, string> { ["DOTNET_EnableHWIntrinsic"] = "0" });
        Check.That(rounded.Code == 0, rounded.Error);
        var other = JsonNode.Parse(File.ReadAllText(plain))!["frames"]!.AsArray();
        int differs = Enumerable.Range(0, frames.Count).FirstOrDefault(t => !Same(frames[t], other[t]), -1);
        Check.Equal(-1, differs);

        // Each step is a command held from its tick for a number of ticks.
        string Script(string name, params (int Tick, int Ticks, string Input, string Press)[] steps)
        {
            var path = Path.Combine(Scratch, name);
            var entries = steps.SelectMany(step => Enumerable.Range(0, step.Ticks).Select(i =>
                $$$"""{"tick":{{{step.Tick + i}}},"input":{{{{(i == 0 && step.Press != "" ? $"\"pressed\":[\"{step.Press}\"]," : "")}}}{{{step.Input}}}}}"""));
            File.WriteAllText(path, $"[{string.Join(",", entries)}]");
            return path;
        }
        const string away = "\"lookX\":-0.8,\"lookY\":0.1,\"absoluteLook\":true";
        void Play(string replay, int until, params (string Path, string Value)[] expect)
        {
            var state = Run(0, "--no-build", "--replay", replay, "--until", until, "--verify")["state"]!;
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
}
