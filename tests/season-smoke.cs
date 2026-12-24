// Take six trees and a meadow through the year on the desktop and in the browser.
//
// seasonLeaf on the GPU must draw what Season and PlantSeason say in C#, with the same shadows. Trees drawn as impostors
// must have the outline and the color of their meshes on every date, also half bare and bare. Kept sun shadows must
// stand while the season holds and be drawn again when leaves have fallen.
// Usage: dotnet run tests/season-smoke.cs -- [--out NEW_DIRECTORY]
// CI materials: Take trees and a meadow through the year and match Season in C#, impostors and kept shadows on Vulkan and WebGPU
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const string Surface = """
    void surface(inout Surface s, SurfaceInput i) {
        s.baseColor *= i.instance.rgb;
        // Wood lets no light through.
        if (i.color.a < 0.) s.translucency = vec3(0.);
        s.alpha = 1.;
    }

    """;
const string Vertex = """
    // fall holds the autumn color and 1 for plants that shed their leaves. Vertex alpha is the order, or -1 on wood.
    void vertex(inout Vertex v, VertexInput i) {
        if (fall.w == 0.) seasonLeaf(v, i, -1., fall.rgb);
        else if (i.color.a >= 0.) seasonLeaf(v, i, i.color.a, fall.rgb);
    }

    """;
(string Name, float Year)[] dates = [("spring", .1f), ("summer", .35f), ("autumn", .575f), ("late autumn", .665f), ("winter", .85f)];
const int Width = 640, Height = 360;
string[] modes = ["gpu", "cpu", "none", "wood", "card", "ground", "wood-mesh", "wood-blend"];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "season-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-season-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    var fixture = Prepare(scratch.Path);
    RenderProbe.Build(native, "season", web: false);
    var report = RenderProbe.Lines(RenderProbe.NativeWithInput(native, TimeSpan.FromMinutes(4), fixture.ToJsonString(), [$"{Width}", $"{Height}", .. modes]))[^1];
    Verify("desktop", (mode, i) => File.ReadAllBytes(Path.Combine(native, $"{mode}-{i}.png")));
    int Redraws(string moment) => (int)report[moment]!;
    Check.That(Redraws("held") == 0 && Redraws("minutes") == 0, ("kept shadows were drawn again", report["held"], report["minutes"]));
    Check.That(Redraws("week") != 0 && Redraws("after") == 0, ("shadows did not follow the season", report["week"], report["after"]));
    var (held, week) = (Rgb.FromPng(File.ReadAllBytes(Path.Combine(native, "held.png"))), Rgb.FromPng(File.ReadAllBytes(Path.Combine(native, "week.png"))));
    Check.That(held.CountPixelsDifferingBy(week, 10) > 500, "a week in autumn changed nothing");
    Console.WriteLine("sun shadows stand while the season holds and follow it a week later");

    RenderProbe.Build(browser, "season", web: true);
    var pages = await RenderProbe.WebGpu(browser, "season",
        [("all", new JsonObject { ["width"] = Width, ["height"] = Height, ["fixture"] = fixture.DeepClone(), ["modes"] = new JsonArray([.. modes.Select(m => JsonValue.Create(m))]) })]);
    Verify("browser", (mode, i) => Convert.FromBase64String((string)pages["all"]![mode]![i]!));

    void Verify(string host, Func<string, int, byte[]> shot)
    {
        for (int i = 0; i < dates.Length; i++)
        {
            var label = $"{host} {dates[i].Name}";
            if (output != null)
                foreach (var mode in modes) File.WriteAllBytes(Path.Combine(output, $"{host}-{mode}-{i}.png"), shot(mode, i));
            Rgb Load(string mode) => Rgb.FromPng(shot(mode, i));
            var (gpu, cpu, none, mesh, card, ground) = (Load("gpu"), Load("cpu"), Load("none"), Load("wood"), Load("card"), Load("ground"));
            double apart = Share(gpu, cpu, 10), changed = Share(gpu, none, 10);
            Check.That(apart < .006, (label, "the GPU and C# show different seasons", apart));
            Check.That(dates[i].Name == "summer" ? changed < .001 : changed > .1, (label, "unexpected change from summer", changed));
            // A wood whose trees dissolve into their impostors keeps its look.
            var (near, blend) = (Load("wood-mesh").Mean(), Load("wood-blend").Mean());
            double shift = new[] { near.R - blend.R, near.G - blend.G, near.B - blend.B }.Max(Math.Abs), share = Share(Load("wood-mesh"), Load("wood-blend"), 10);
            Check.That(shift < 4 && share > .01, (label, "the wood changes with its impostors", shift, share));
            Console.WriteLine($"{label}: a wood with impostors differs by {shift:0.0} of 255 on average, in {share:0.0%} of its pixels");
            // Compare the crowns, which stand before the sky.
            int either = 0, both = 0, one = 0, two = 0;
            var sums = new double[6];
            for (int y = 0; y < Height / 2 - 4; y++)
                for (int x = 0; x < Width; x++)
                {
                    var (sky, a, b) = (ground.Pixel(x, y), mesh.Pixel(x, y), card.Pixel(x, y));
                    bool inMesh = Differs(a, sky), inCard = Differs(b, sky);
                    if (inMesh) one++;
                    if (inCard) two++;
                    if (inMesh || inCard) either++;
                    if (inMesh && inCard) both++;
                    if (inMesh) (sums[0], sums[1], sums[2]) = (sums[0] + a.R, sums[1] + a.G, sums[2] + a.B);
                    if (inCard) (sums[3], sums[4], sums[5]) = (sums[3] + b.R, sums[4] + b.G, sums[5] + b.B);
                }
            double overlap = (double)both / either, cover = (double)two / one, worst = Enumerable.Range(0, 3).Max(c => Math.Abs(sums[c] / one - sums[c + 3] / two));
            Console.WriteLine($"{label}: {apart:0.00%} of pixels differ from C#, {changed:0.0%} from summer; impostors cover {cover:P0} of the meshes, "
                + $"overlap {overlap:P0} and differ in color by {worst:0.0} of 255");
            Check.That(both > 3000 && overlap > .55 && cover is > .85 and < 1.2, (label, "the outlines of the impostors differ", overlap, cover));
            Check.That(worst < 10, (label, "the colors of the impostors differ", worst));
        }
    }
});

static bool Differs((byte R, byte G, byte B) p, (byte R, byte G, byte B) q) => Math.Abs(p.R - q.R) + Math.Abs(p.G - q.G) + Math.Abs(p.B - q.B) > 24;

static double Share(Rgb a, Rgb b, int threshold) => (double)a.CountPixelsDifferingBy(b, threshold) / (a.Width * a.Height);

JsonObject Prepare(string root)
{
    var folder = Path.Combine(root, "project");
    Directory.CreateDirectory(Path.Combine(folder, "Art"));
    void Write(string name, string text) => File.WriteAllText(Path.Combine(folder, "Art", name), text);
    File.WriteAllText(Path.Combine(folder, "Game.csproj"), "<Project />");
    Write("plant.glsl", Surface);
    Write("fall.glsl", Vertex);
    Write("prepare.json", new JsonObject
    {
        ["surfaces"] = new JsonObject
        {
            ["plant"] = new JsonObject { ["source"] = "plant.glsl", ["vertex"] = "fall.glsl", ["parameters"] = new JsonObject { ["fall"] = new JsonArray(1, 1, 1, 0) } },
            ["still"] = "plant.glsl",
        },
        ["license"] = "Test fixture",
    }.ToJsonString());
    Cli.Json("prepare", "--project", folder);
    var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "Assets", "manifest.json")))!;
    string Prepared(string name) => Convert.ToBase64String(File.ReadAllBytes(Path.Combine(folder, "Assets", (string)manifest["surfaces"]![name]!)));
    return new() { ["Plant"] = Prepared("plant"), ["Still"] = Prepared("still"), ["Years"] = new JsonArray([.. dates.Select(d => JsonValue.Create(d.Year))]) };
}
