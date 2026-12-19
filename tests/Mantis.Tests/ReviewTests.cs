using System.Text.Json.Nodes;
using Mantis.Cli;
using Xunit;

namespace Mantis.Tests;

public class ReviewTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("mantis-review-");
    private string PathTo(string name) => Path.Combine(_root.FullName, name);

    public ReviewTests()
    {
        foreach (string delay in new[] { "15", "30" })
        {
            using var report = new StringWriter();
            Assert.Equal(0, Command.Execute(["run", "--delay", delay, "--trace"], report, TextWriter.Null));
            File.WriteAllText(PathTo(delay + ".json"), report.ToString());
        }
    }

    public void Dispose() => _root.Delete(recursive: true);

    private string[] Args(params string[] extra) =>
        ["review", PathTo("15.json"), PathTo("30.json"), "--out", PathTo("report"), .. extra];

    private JsonNode Export(params string[] extra)
    {
        using var result = new StringWriter();
        using var error = new StringWriter();
        int code = Command.Execute(Args(extra), result, error);
        Assert.True(code == 0, error.ToString());
        return JsonNode.Parse(result.ToString())!;
    }

    [Fact]
    public void StableIndexChangesButPinnedPageAndEvidenceRemainAvailable()
    {
        var original = Export("--tick", "165", "--view", "2d");
        Assert.Equal("index.html?tick=165&view=2d", original["url"]!.ToString());
        Assert.Equal(150, original["difference"]!["tick"]!.GetValue<int>());
        Assert.Null(original["web"]);
        string pin = original["pinned"]!.ToString().Split('?')[0];
        string page = File.ReadAllText(PathTo("report/" + pin));
        Assert.Equal(page, File.ReadAllText(PathTo("report/index.html")));
        Assert.Contains(pin, page);
        Assert.Contains("move-blocked", page);

        var updated = Export();
        Assert.Equal(150, updated["tick"]!.GetValue<int>());
        Assert.NotEqual(original["pinned"]!.ToString(), updated["pinned"]!.ToString());
        Assert.NotEqual(page, File.ReadAllText(PathTo("report/index.html")));
        Assert.Equal(page, File.ReadAllText(PathTo("report/" + pin)));
        foreach (string key in new[] { "before", "after" })
        {
            string trace = original[key]!.ToString();
            Assert.Equal(trace, updated[key]!.ToString());
            Assert.Contains(trace, page);
            Assert.Equal(225, Command.ReadRun(PathTo("report/" + trace)).Tick);
        }
    }

    [Theory]
    [InlineData("--view", "vr")]
    [InlineData("--tick", "226")]
    [InlineData("--tick", "-1")]
    [InlineData("--unknown", "2")]
    public void RejectsInvalidOptionsBeforeWriting(string option, string value)
    {
        Assert.Equal(2, Command.Execute(Args(option, value), TextWriter.Null, TextWriter.Null));
        Assert.False(Directory.Exists(PathTo("report")));
    }

    [Fact]
    public void RefusesForeignIndexAndModifiedEvidence()
    {
        Directory.CreateDirectory(PathTo("report"));
        string index = PathTo("report/index.html");
        File.WriteAllText(index, "unrelated");
        Assert.Equal(2, Command.Execute(Args(), TextWriter.Null, TextWriter.Null));
        Assert.Equal("unrelated", File.ReadAllText(index));

        File.Delete(index);
        var review = Export();
        string trace = PathTo("report/" + review["after"]);
        File.WriteAllText(trace, "modified");
        Assert.Equal(2, Command.Execute(Args(), TextWriter.Null, TextWriter.Null));
        Assert.Equal("modified", File.ReadAllText(trace));
    }

    [Fact]
    public void EmbeddedTraceCannotInjectMarkupIntoTheReport()
    {
        var trace = JsonNode.Parse(File.ReadAllText(PathTo("15.json")))!;
        trace["frames"]![30]!["events"]![0]!["reason"] = "</script><script>alert(1)</script>";
        File.WriteAllText(PathTo("15.json"), trace.ToJsonString());
        Export();
        string html = File.ReadAllText(PathTo("report/index.html"));
        Assert.DoesNotContain("<script>alert(1)", html);
        Assert.Contains(@"\u003Cscript\u003Ealert(1)", html);
    }

    [Fact]
    public void PreservesAnEditedReviewIndex()
    {
        Export();
        string index = PathTo("report/index.html");
        File.AppendAllText(index, "<!-- local changes -->");
        Assert.Equal(2, Command.Execute(Args(), TextWriter.Null, TextWriter.Null));
        Assert.EndsWith("<!-- local changes -->", File.ReadAllText(index));
    }

    [Fact]
    public void ValidatesCaptureAgainstTheSelectedRunAndCamera()
    {
        var before = Command.ReadRun(PathTo("15.json"));
        string path = PathTo("shot.png");
        File.WriteAllBytes(path, Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jRZkAAAAASUVORK5CYII="));
        var metadata = new
        {
            before.Build,
            before.Delay,
            before.RunId,
            tick = 165,
            view = "2d",
            driver = "SDL / llvmpipe",
            state = before.Frames![165].State,
            width = 1,
            height = 1
        };
        File.WriteAllText(path + ".json", System.Text.Json.JsonSerializer.Serialize(metadata, Command.Json));
        Assert.Equal(2, Command.Execute(Args("--after-png", path), TextWriter.Null, TextWriter.Null));
        Assert.Equal(2, Command.Execute(Args("--before-png", path, "--view", "3d"), TextWriter.Null, TextWriter.Null));
        var accepted = Export("--before-png", path);
        Assert.Equal("index.html?tick=165&view=2d", accepted["url"]!.ToString());
        Assert.Contains("llvmpipe", File.ReadAllText(PathTo("report/index.html")));
        Assert.Single(Directory.GetFiles(PathTo("report"), "*.png"));
    }

    [Fact]
    public void WebExportIsOptionalAndVersionedSeparatelyFromTheTraces()
    {
        string web = PathTo("web");
        Directory.CreateDirectory(PathTo("web/_framework"));
        File.WriteAllText(PathTo("web/index.html"), """<meta name="generator" content="Mantis.Web">""");
        foreach (string file in new[] { "main.js", "style.css", "webgpu.js", "gpu.js", "layout.js", "_framework/dotnet.js", ".env" })
            File.WriteAllText(PathTo("web/" + file), "v1");
        var first = Export("--web", web);
        string original = first["web"]!.ToString();
        Assert.False(File.Exists(PathTo("report/" + original + ".env")));
        File.WriteAllText(PathTo("web/main.js"), "v2");
        var second = Export("--web", web);
        Assert.NotEqual(original, second["web"]!.ToString());
        Assert.Equal("v1", File.ReadAllText(PathTo("report/" + original + "main.js")));
        Assert.Equal("v2", File.ReadAllText(PathTo("report/" + second["web"] + "main.js")));
    }
}
