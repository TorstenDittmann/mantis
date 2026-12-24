// Walk a figure from a sunny yard into a room with one colored wall, with light baked on the CPU, on the desktop
// and in the browser. Checks occlusion, bounce color, leaks, a floor seam, a repaint and every submission path.
// Usage: dotnet run tests/baked-light-smoke.cs -- [--out NEW_DIRECTORY]
// CI weather: Walk from sunlight into a room with baked light and check bounce color, leaks, seams and a repaint
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 480, Height = 300;
const float Aspect = (float)Width / Height;
var cameras = new Dictionary<string, (float X, Vector3 Eye, Vector3 Target)>
{
    ["yard"] = (-3.2f, new(-6.6f, 2.1f, 2.6f), new(-1.5f, 1.1f, 0)),
    ["door"] = (0, new(-4.2f, 1.9f, .9f), new(1, 1.1f, 0)),
    ["room"] = (3.6f, new(.6f, 1.9f, 2.1f), new(3.9f, 1.1f, -.5f)),
    // Looking back at the side that faces the colored wall.
    ["back"] = (3.4f, new(4.8f, 1.5f, 1.6f), new(3.2f, 1.1f, -.3f)),
};
// Camera, baked, repainted blue and the way static batches reach the renderer.
(string Camera, bool Baked, bool Blue, string Path)[] shots =
[
    ("yard", false, false, "batches"), ("room", false, false, "batches"), ("back", false, false, "batches"),
    ("yard", true, false, "batches"), ("door", true, false, "batches"), ("room", true, false, "batches"), ("back", true, false, "batches"),
    ("room", true, false, "static"), ("room", true, false, "resident"), ("back", true, true, "batches"), ("room", true, false, "batches"),
];
string Name((string Camera, bool Baked, bool Blue, string Path) s) =>
    $"{s.Camera}-{(s.Baked ? s.Blue ? "blue" : "red" : "unbaked")}{(s.Path == "batches" ? "" : "-" + s.Path)}";

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "baked-light-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-baked-light-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "baked-light", web: false);
    object[][] requests = [.. shots.Select(s =>
    {
        var (x, eye, target) = cameras[s.Camera];
        return new object[] { new[] { x, eye.X, eye.Y, eye.Z, target.X, target.Y, target.Z, s.Baked ? 1 : 0, s.Blue ? 1 : 0, Aspect }, s.Path };
    })];
    var stats = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(120),
        [Width.ToString(), Height.ToString(), .. requests.Select(r => JsonSerializer.Serialize(r))]));

    // The repaint traces only blocks that can see the wall and still covers every surface.
    JsonNode full = stats[0]["bake"]!, repaint = stats[1]["bake"]!;
    Check.That((int)full["BlocksBaked"]! == (int)full["Blocks"]!, full.ToJsonString());
    Check.That((int)repaint["BlocksBaked"]! is > 0 and var redone && redone < (int)repaint["Blocks"]!, repaint.ToJsonString());
    Check.That((int)full["LightmapInstances"]! == 9 && (int)full["Probes"]! > 0, full.ToJsonString());
    var first = Verify("sdl", stats[2..], native, output, web: false);

    RenderProbe.Build(browser, "baked-light", web: true);
    var request = new
    {
        width = Width, height = Height, shots = requests,
        bakes = new[] { "red", "blue" }.Select(n => Convert.ToBase64String(File.ReadAllBytes(Path.Combine(native, n + ".mlight")))).ToArray()
    };
    var results = (await RenderProbe.WebGpu(browser, "baked-light", [("walk", request)]))["walk"]!.AsArray().Select(r => r!).ToArray();
    var second = Verify("web", results, browser, output, web: true);
    var worst = 0;
    foreach (var (shot, image) in first)
    {
        // Lavapipe and SwiftShader may cover a silhouette or shadow edge pixel differently.
        var strays = image.CountPixelsDifferingBy(second[shot], 4);
        worst = Math.Max(worst, strays);
        Check.That(strays <= Width * Height / 200, (shot, strays));
    }
    Console.WriteLine($"SDL and web passed {shots.Length} frames. The repaint traced {repaint["BlocksBaked"]} of {repaint["Blocks"]} blocks. At most {worst} pixels differ by more than 4/255");
});

Dictionary<string, Rgb> Verify(string host, JsonNode[] results, string folder, string? output, bool web)
{
    Check.Equal(shots.Length, results.Length);
    var views = new Dictionary<string, Rgb>();
    for (var i = 0; i < shots.Length; i++)
    {
        var image = RenderProbe.Frame(results[i], web, Path.Combine(folder, $"{i}.png"), output, $"{host}-{i}-{Name(shots[i])}");
        Check.That((long)results[i]["bytes"]! > (shots[i].Baked ? 200_000 : 0), (host, shots[i], results[i].ToJsonString()));
        if (views.TryGetValue(Name(shots[i]), out var before))
            Check.That(before.SameAs(image), (host, Name(shots[i]), "changed after another bake was drawn"));
        views[Name(shots[i])] = image;
    }

    // In the open, probes and lightmaps agree with the sky that lights an unbaked scene.
    var (yard, open) = (Head("yard-red"), Head("yard-unbaked"));
    Check.That(Math.Abs(Sum(yard) - Sum(open)) < .12 * Sum(open), (host, yard, open));

    // Indoors the sky is gone, and the shaded parts of the figure and the wall take the red wall's color.
    foreach (var (shot, bare) in new[] { (Head("back-red"), Head("back-unbaked")), (Patch("room-red", new(4.4f, 1.6f, -2.5f)), Patch("room-unbaked", new(4.4f, 1.6f, -2.5f))) })
    {
        Check.That(Sum(shot) < .75 * Sum(bare), (host, "occlusion", shot, bare));
        Check.That(shot.R > 1.25 * shot.B && bare.R < 1.1 * bare.B, (host, "bounce", shot, bare));
    }
    var blue = Head("back-blue");
    Check.That(blue.B > 1.05 * blue.R, (host, "repaint", blue));

    // The top of the side wall meets a roof that carries full sun outside. A leak would brighten the corner.
    var (corner, middle) = (Patch("room-red", new(3, 2.9f, -2.5f)), Patch("room-red", new(3, 2.3f, -2.5f)));
    Check.That(Sum(corner) < 1.15 * Sum(middle), (host, "leak", corner, middle));

    // The floor is two boxes that meet at x = 2, here in shade.
    var (left, right) = (Patch("room-red", new(1.9f, 0, -1.9f)), Patch("room-red", new(2.1f, 0, -1.9f)));
    Check.That(Math.Abs(Sum(left) - Sum(right)) < .08 * Sum(left), (host, "seam", left, right));

    // Clustered and resident submission regroup instances. The light must follow each one.
    foreach (var path in new[] { "static", "resident" })
    {
        var strays = views["room-red"].CountPixelsDifferingBy(views["room-red-" + path], 2);
        Check.That(strays <= 24, (host, path, strays));
    }
    Console.WriteLine(FormattableString.Invariant($"{host} head near the wall: unbaked {Head("back-unbaked")}, red {Head("back-red")}, blue {blue}"));
    return views;

    (double R, double G, double B) Head(string name) => Patch(name, new(cameras[name.Split('-')[0]].X, 1.62f, 0));

    // The mean color of a small square around a world point.
    (double R, double G, double B) Patch(string name, Vector3 point)
    {
        var (_, eye, target) = cameras[name.Split('-')[0]];
        var clip = Vector4.Transform(new Vector4(point, 1), Matrix4x4.CreateLookAt(eye, target, Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(1.05f, Aspect, .1f, 60));
        int x = (int)((clip.X / clip.W * .5f + .5f) * Width), y = (int)((.5f - clip.Y / clip.W * .5f) * Height);
        Check.That(clip.W > 0 && x is >= 2 and < Width - 2 && y is >= 2 and < Height - 2, (name, point, x, y));
        var sum = new double[3];
        for (var py = y - 1; py <= y + 1; py++)
            for (var px = x - 1; px <= x + 1; px++)
                for (var c = 0; c < 3; c++) sum[c] += views[name].Pixels[(py * Width + px) * 3 + c] / 9.0;
        return (Math.Round(sum[0], 1), Math.Round(sum[1], 1), Math.Round(sum[2], 1));
    }
}

static double Sum((double R, double G, double B) c) => c.R + c.G + c.B;
