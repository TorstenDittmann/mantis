using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Cli;
using Xunit;

namespace Mantis.Tests;

public class ProjectReviewTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("mantis-project-review-");
    private string PathTo(string name) => Path.Combine(_root.FullName, name);

    public ProjectReviewTests()
    {
        SaveTrace("before", 7);
        SaveTrace("after", 9);
    }

    public void Dispose() => _root.Delete(recursive: true);

    private void SaveTrace(string name, int energy)
    {
        var start = new { pilot = new { energy = 10, cargo = new[] { "ice", "fuel" } } };
        var state = new { pilot = new { energy, cargo = new[] { "ice" } } };
        var trace = new
        {
            format = "mantis.game/1",
            scenario = "Solar ferry",
            runId = Guid.NewGuid().ToString("N"),
            build = "build-" + name,
            seed = 23,
            ticksPerSecond = 60,
            tick = 1,
            state,
            completed = false,
            frames = new object[]
            {
                new { tick = 0, input = "none", state = start, completed = false, events = Array.Empty<object>() },
                new
                {
                    tick = 1,
                    input = "use",
                    state,
                    completed = false,
                    events = new[] { new { kind = "launch", objectId = "pilot", reason = "</script><script>alert(1)" } }
                }
            }
        };
        File.WriteAllText(PathTo(name + ".json"), JsonSerializer.Serialize(trace));
    }

    private string[] Args(params string[] options) =>
        ["review", PathTo("before.json"), PathTo("after.json"), "--out", PathTo("report"), .. options];

    private JsonObject Export(params string[] options)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int code = Command.Execute(Args(options), output, error);
        Assert.True(code == 0, error.ToString());
        return JsonNode.Parse(output.ToString())!.AsObject();
    }

    [Fact]
    public void ProjectReportPinsTheWholeTraceAndStartsAtTheFirstObjectChange()
    {
        var result = Export();
        Assert.Equal(1, result["tick"]!.GetValue<int>());
        Assert.Equal("pilot", result["difference"]!["objectId"]!.ToString());
        Assert.Equal("energy", result["difference"]!["field"]!.ToString());
        Assert.Equal(7, result["difference"]!["expected"]!.GetValue<int>());
        Assert.Equal(9, result["difference"]!["actual"]!.GetValue<int>());
        var html = File.ReadAllText(PathTo("report/index.html"));
        Assert.Contains("Solar ferry", html);
        Assert.DoesNotContain("</script><script>alert", html);
        foreach (string side in new[] { "before", "after" })
        {
            var pinned = File.ReadAllText(PathTo("report/" + result[side]));
            Assert.True(JsonNode.DeepEquals(JsonNode.Parse(File.ReadAllText(PathTo(side + ".json"))), JsonNode.Parse(pinned)));
        }
        var second = Export("--tick", "0", "--view", "2d");
        Assert.Equal("index.html?tick=0&view=2d", second["url"]!.ToString());
        Assert.Equal(html, File.ReadAllText(PathTo("report/" + result["pinned"]!.ToString().Split('?')[0])));
    }

    [Fact]
    public void PlayLinksCanPinSeparateWebBuildsForEachVersion()
    {
        string Bundle(string version)
        {
            string path = PathTo(version);
            Directory.CreateDirectory(Path.Combine(path, "_framework"));
            File.WriteAllText(Path.Combine(path, "index.html"), """<meta name="generator" content="Mantis.Web">""");
            foreach (var name in new[] { "style.css", "main.js", "webgpu.js", "gpu.js", "layout.js", "_framework/dotnet.js" })
                File.WriteAllText(Path.Combine(path, name), version);
            return path;
        }

        var result = Export("--before-web", Bundle("v1"), "--web", Bundle("v2"));
        Assert.Equal("v1", File.ReadAllText(PathTo("report/" + result["beforeWeb"] + "main.js")));
        Assert.Equal("v2", File.ReadAllText(PathTo("report/" + result["web"] + "main.js")));
        string html = File.ReadAllText(PathTo("report/index.html"));
        Assert.Contains(result["beforeWeb"]!.ToString(), html);
        Assert.Contains(result["web"]!.ToString(), html);

        var shared = Export("--web", PathTo("v2"));
        Assert.Equal(shared["web"]!.ToString(), shared["beforeWeb"]!.ToString());
    }

    [Fact]
    public void CaptureMustMatchTheCustomGameStateAndSeed()
    {
        var run = ProjectTrace.Read(PathTo("after.json"));
        string image = PathTo("after.png");
        File.WriteAllBytes(image, Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jRZkAAAAASUVORK5CYII="));
        void Receipt(int seed, int stateTick)
        {
            var metadata = new
            {
                run.Scenario,
                run.Build,
                run.RunId,
                seed,
                tick = 1,
                view = "2d",
                driver = "Mantis software renderer",
                state = run.Frame(stateTick)["state"],
                completed = false
            };
            File.WriteAllText(image + ".json", JsonSerializer.Serialize(metadata, Command.Json));
        }

        Receipt(42, 1);
        Assert.Equal(2, Command.Execute(Args("--after-png", image), TextWriter.Null, TextWriter.Null));
        Receipt(23, 0);
        Assert.Equal(2, Command.Execute(Args("--after-png", image), TextWriter.Null, TextWriter.Null));
        Receipt(23, 1);
        var result = Export("--after-png", image);
        Assert.Equal("index.html?tick=1&view=2d", result["url"]!.ToString());
        Assert.Contains("Mantis software renderer", File.ReadAllText(PathTo("report/index.html")));
    }
}
