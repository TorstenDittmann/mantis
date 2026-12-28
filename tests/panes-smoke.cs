// Check that each pane of a split screen looks exactly like the same view drawn alone, on the desktop and in the browser.
//
// The fixture plays one world for a few frames while players join and leave: four panes, three, one view without panes
// and two halves. Every pane is compared with a run of its own at the pane's size that starts when the player
// joined. The world has cascaded shadows, haze, fog, clouds, a 2D canvas, ambient occlusion, reflections, bloom, temporal
// anti-aliasing and motion blur, so a history that went to another player or a buffer that changed too early shows up as
// a difference.
// Usage: dotnet run tests/panes-smoke.cs -- [--out NEW_DIRECTORY]
// CI input: Compare every pane of a split screen with the same view drawn alone on Vulkan and WebGPU
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

// An odd size: the panes on the right and at the bottom are not as large as the others.
const int Width = 321, Height = 181;
const int Columns = 161, Rows = 91;

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "panes-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-panes-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "panes", web: false);

    // Player 3 leaves after frame 4, all but player 2 after frame 7, and player 1 comes back at frame 10.
    var split = Study("split", [(5, [0, 1, 2, 3]), (3, [0, 1, 3]), (3, [1]), (4, [0, 1])]);
    Alone[] alone =
    [
        new(0, 0, 8, Quarter(0)), new(1, 0, 8, Quarter(1)), new(2, 0, 5, Quarter(2)),
        // The fourth player moves to the third quarter, which is another size, as when a window is resized.
        new(3, 0, 8, Quarter(3), 5, Quarter(2)), new(1, 8, 11, (0, 0, Width, Height)),
        new(0, 11, 15, (0, 0, Width, Rows)), new(1, 11, 15, (0, Rows, Width, Height - Rows))
    ];
    foreach (var quality in new[] { "review", "cinematic" })
    {
        var runs = new[] { split }.Concat(alone.Select((a, i) => a.Run($"alone{i}")));
        var lines = RenderProbe.Lines(RenderProbe.NativeWithInput(native, TimeSpan.FromSeconds(600),
            string.Join('\n', runs.Select(r => r.ToJsonString())) + "\n", quality));
        Verify(quality, lines[..15], i => File.ReadAllBytes(Path.Combine(native, $"split-{i}.png")), alone,
            (a, i) => File.ReadAllBytes(Path.Combine(native, $"alone{a}-{i}.png")), output);
        Statuses(lines[..15]);
    }

    RenderProbe.Build(browser, "panes", web: true);
    var shorter = Study("split", [(3, [0, 1, 2, 3]), (2, [1])]);
    Alone[] some = [new(0, 0, 3, Quarter(0)), new(3, 0, 3, Quarter(3)), new(1, 3, 5, (0, 0, Width, Height))];
    var requests = new List<(string, object?)> { ("split", new JsonObject { ["quality"] = "review", ["run"] = shorter }) };
    for (int i = 0; i < some.Length; i++)
        requests.Add(($"alone{i}", new JsonObject { ["quality"] = "review", ["run"] = some[i].Run($"alone{i}") }));
    var results = await RenderProbe.WebGpu(browser, "panes", requests);
    Verify("web", [.. results["split"]!.AsArray().Select(r => r!)], i => Png(results["split"]![i]!), some,
        (a, i) => Png(results[$"alone{a}"]![i - some[a].First]!), output);
});

static byte[] Png(JsonNode result) => Convert.FromBase64String((string)result["png"]!);

static (int X, int Y, int Width, int Height) Quarter(int index)
{
    int right = index % 2, below = index / 2;
    return (right * Columns, below * Rows, right == 0 ? Columns : Width - Columns, below == 0 ? Rows : Height - Rows);
}

static JsonObject Study(string name, (int Frames, int[] Players)[] parts)
{
    var steps = new JsonArray();
    foreach (var (frames, players) in parts)
        for (int i = 0; i < frames; i++)
            steps.Add(new JsonObject { ["Frame"] = steps.Count, ["Width"] = Width, ["Height"] = Height, ["Players"] = new JsonArray([.. players.Select(p => (JsonNode)p)]) });
    return new() { ["Name"] = name, ["Split"] = true, ["Player"] = 0, ["Steps"] = steps };
}

static void Verify(string label, JsonNode[] reports, Func<int, byte[]> split, Alone[] alone, Func<int, int, byte[]> single, string? output)
{
    int compared = 0;
    for (int frame = 0; frame < reports.Length; frame++)
    {
        var png = split(frame);
        if (output != null) File.WriteAllBytes(Path.Combine(output, $"{label}-{frame}.png"), png);
        var whole = Rgb.FromPng(png);
        Check.That((whole.Width, whole.Height) == (Width, Height), (label, frame, whole.Width, whole.Height));
        for (int a = 0; a < alone.Length; a++)
        {
            int player = alone[a].Player;
            if (frame < alone[a].First || frame >= alone[a].End) continue;
            var area = alone[a].At(frame);
            var expected = Rgb.FromPng(single(a, frame));
            Check.That((expected.Width, expected.Height) == (area.Width, area.Height), (label, frame, a));
            int different = 0, worst = 0;
            for (int y = 0; y < area.Height; y++)
                for (int x = 0; x < area.Width; x++)
                {
                    // The frame's own interface marks the middle of a split screen.
                    int fx = area.X + x, fy = area.Y + y;
                    if (area != (0, 0, Width, Height) && Math.Abs(fx - Width / 2) <= 3 && Math.Abs(fy - Height / 2) <= 3) continue;
                    var (r, g, b) = whole.Pixel(fx, fy);
                    var (er, eg, eb) = expected.Pixel(x, y);
                    int by = Math.Max(Math.Abs(r - er), Math.Max(Math.Abs(g - eg), Math.Abs(b - eb)));
                    if (by != 0) different++;
                    worst = Math.Max(worst, by);
                }
            Check.That(different == 0, $"{label} frame {frame}, player {player + 1}: {different} pixels differ from the view alone, by up to {worst}/255");
            compared++;
        }
        if (reports[frame]["Panes"]!.AsArray().Count == 0) continue;
        Check.Equal(((byte)0, (byte)255, (byte)0), whole.Pixel(Width / 2, Height / 2));
        // The quarter that nobody plays in shows the frame's own background.
        if (reports[frame]["Panes"]!.AsArray().Count == 3) Check.Equal(((byte)230, (byte)26, (byte)204), whole.Pixel(Width - 20, Height - 20));
    }
    Console.WriteLine($"{label}: {compared} panes in {reports.Length} frames match the same view drawn alone");
}

// The panes share what is uploaded and built, and none of them leaves a stage out.
static void Statuses(JsonNode[] reports)
{
    foreach (var report in reports)
        foreach (var pane in report["Panes"]!.AsArray())
        {
            Check.Equal("active", (string?)pane!["Occlusion"]);
            Check.Equal("active", (string?)pane["Temporal"]);
            Check.Equal("rgba16f", (string?)pane["Format"]);
        }
    var first = reports[0]["Panes"]!.AsArray();
    long own = (long)first[0]!["Uploaded"]!;
    for (int i = 1; i < 4; i++) Check.That((long)first[i]!["Uploaded"]! < own / 4, ("a pane uploaded the world again", i, first.ToJsonString()));
    // Someone who joins builds no new program.
    string[] Names(int frame) => [.. reports[frame]["Names"]!.AsArray().Select(n => (string)n!)];
    Check.Equal(string.Join("; ", Names(10)), string.Join("; ", Names(14)));
}

/// <summary>One player's view on its own, from the frame in which its pane appeared. It can move to another area once.</summary>
internal sealed record Alone(int Player, int First, int End, (int X, int Y, int Width, int Height) Area, int Moves = int.MaxValue,
    (int X, int Y, int Width, int Height) Later = default)
{
    public (int X, int Y, int Width, int Height) At(int frame) => frame < Moves ? Area : Later;

    public JsonObject Run(string name) => new()
    {
        ["Name"] = name, ["Split"] = false, ["Player"] = Player,
        ["Steps"] = new JsonArray([.. Enumerable.Range(First, End - First).Select(f => new JsonObject
        {
            ["Frame"] = f, ["Width"] = At(f).Width, ["Height"] = At(f).Height, ["Players"] = new JsonArray(Player)
        })])
    };
}
