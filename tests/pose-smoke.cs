// Check retained model transforms, immutable copies and GPU residency on SDL and the web.
// Usage: dotnet run tests/pose-smoke.cs -- [--out NEW_DIRECTORY]
// CI motion: Compare live pose revisions and shared instance uploads
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Rest = 0, Parent = 1, Child = 2, Undo = 3, Mirror = 4, Move = 5, Hide = 6, Empty = 7, Static = 8, Place = 9;
// (Pose operation, number of distinct instance buffers to send.) A changed
// node always requires exactly 80 bytes, despite two materials and two passes.
(int Mode, int Changed)[] steps =
[
    (Rest, 4), (Rest, 0), (Parent, 2), (Parent, 0), (Child, 1), (Child, 0),
    (Undo, 0), (Mirror, 2), (Move, 1), (Place, 2), (Place, 0), (Move, 2),
    (Hide, 0), (Move, 2), (Static, 2), (Static, 0), (Move, 2), (Rest, 2),
    (Empty, 0), (Rest, 4), (Empty, 0),
];
var frames = steps.Select(s => s.Mode).ToArray();
// Each primitive has six vertices, indices and secondary UVs. Every copy of
// the model shares both primitives, even when its transforms are independent.
int[] mesh = [6 * 48, 6 * 4, 6 * 8, 6 * 48, 6 * 4, 6 * 8];

return await Check.Run(async () =>
{
    string? output = null;
    if (args is ["--out", var dir])
        Directory.CreateDirectory(output = Path.GetFullPath(dir));
    else
        Check.That(args.Length == 0, "usage: pose-smoke.cs [--out NEW_DIRECTORY]");
    using var scratch = new RenderProbe.Scratch("mantis-pose-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "pose", web: false, game: true);
    var lines = RenderProbe.Native(native, TimeSpan.FromSeconds(90), [.. frames.Select(f => f.ToString())]);
    Verify(native, [.. lines.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => JsonNode.Parse(l)!)], output, web: false);
    RenderProbe.Build(browser, "pose", web: true, game: true);
    var results = await RenderProbe.WebGpu(browser, "pose", [("poses", new { frames })]);
    Verify(browser, [.. results["poses"]!.AsArray().Select(n => n!)], output, web: true);
    Console.WriteLine($"SDL and web passed {steps.Length} retained pose frames, 80 bytes per moved node, zero for repeats.");
});

static Rgb Expected(int mode)
{
    const int Width = 192, Height = 96;
    var pixels = new byte[Width * Height * 3];
    void Fill(int left, int top, int right, int bottom, (byte, byte, byte) color)
    {
        for (var y = Math.Max(top, 0); y < Math.Min(bottom, Height); y++)
            for (var x = Math.Max(left, 0); x < Math.Min(right, Width); x++)
                (pixels[(y * Width + x) * 3], pixels[(y * Width + x) * 3 + 1], pixels[(y * Width + x) * 3 + 2]) = color;
    }
    (byte, byte, byte) blue = (0, 0, 255), red = (255, 0, 0), lime = (0, 255, 0);
    Fill(0, 0, Width, Height, blue);
    void Card(int x, int y, bool mirrored = false)
    {
        var center = 96 + 16 * x;
        Fill(center - 16, y - 8, center, y + 8, mirrored ? lime : red);
        Fill(center, y - 8, center + 16, y + 8, mirrored ? red : lime);
    }
    if (mode != Empty)
    {
        Card(4, 24);
        Card(4, 72);
    }
    // Independent world-space positions of the moving parent and child.
    if (mode is not (Hide or Empty))
    {
        var (parent, child) = mode switch
        {
            Rest or Static => (-4, -4), Parent => (0, 0), Child or Undo or Place => (0, -2),
            Mirror => (-1, 1), Move => (-1, -3), _ => throw new ArgumentOutOfRangeException(nameof(mode)),
        };
        var mirrored = mode is Mirror or Move or Place;
        Card(parent, 24, mirrored);
        Card(child, 72, mirrored);
    }
    return new Rgb(Width, Height, pixels);
}

void Verify(string folder, JsonNode[] results, string? output, bool web)
{
    var host = web ? "web" : "sdl";
    var resident = false;
    var shots = new Dictionary<int, Rgb>();
    Check.Equal(steps.Length, results.Length);
    for (var i = 0; i < steps.Length; i++)
    {
        var (mode, changed) = steps[i];
        var data = results[i].AsObject();
        byte[] png;
        if (web)
        {
            png = Convert.FromBase64String((string)data["png"]!);
            data.Remove("png");
        }
        else
            png = File.ReadAllBytes(Path.Combine(folder, $"{i}.png"));
        var rgb = Rgb.FromPng(png);
        Check.That(rgb.Width == 192 && rgb.Height == 96, (host, i, rgb.Width, rgb.Height));
        if (output is not null)
            File.WriteAllBytes(Path.Combine(output, $"{host}-{i:00}.png"), png);
        var peak = rgb.MaxChannelDifference(Expected(mode));
        Check.That(peak <= 2, (host, i, mode, peak));
        if (shots.TryGetValue(mode, out var shot))
            Check.That(shot.SameAs(rgb), (host, i, "repeated pose changed"));
        shots[mode] = rgb;

        var nodes = mode == Empty ? 0 : mode == Hide ? 2 : 4;
        var writes = Enumerable.Repeat(80, changed).Concat(nodes > 0 && !resident ? mesh : []).ToArray();
        resident = nodes > 0;
        var buffers = resident ? mesh.Length + nodes : 0;
        if (web)
        {
            var sent = data["writes"]!.AsArray().Select(w => (int)w!).Order();
            Check.That(sent.SequenceEqual(writes.Order()), (host, i, string.Join(",", writes), data.ToJsonString()));
            data.Remove("writes");
        }
        var counters = new JsonObject
        {
            ["buffers"] = buffers,
            ["bytes"] = (resident ? mesh.Sum() : 0) + nodes * 80,
            ["upload"] = writes.Sum() + (i == 0 ? 4 : 0), // one white atlas texel
            ["draws"] = nodes * 4,
            ["triangles"] = nodes * 8,
        };
        Check.That(JsonNode.DeepEquals(data, counters), (host, i, mode, counters.ToJsonString(), data.ToJsonString()));
    }
}
