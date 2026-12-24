// Prepare a project resolve function, then compare WebGPU frames on the desktop and in the browser with a reference.
//
// The fixture is an orthographic camera at 20 pixels per world unit over a gray wall on the right
// half. Four round splats add into the accumulation layer: two overlap in front of the sky, one sits
// behind the wall's left edge and one fades softly just in front of the wall. The resolve function
// shows the layer, checks its geometry inputs in a probe band at the top and its noise, time and
// filtering helpers in a band at the bottom. A prepared vertex function moves the first splat into
// place and sets the value it adds, so it must land on the same reference.
// Usage: dotnet run tests/accumulation-smoke.cs -- [--out NEW_DIRECTORY]
// CI materials: Prepare a resolve function and compare accumulated splats, depth tests and soft fades with a reference on Vulkan and WebGPU
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const string Source = """
    // Test resolve function.
    void resolve(inout vec4 color, ResolveInput i) {
        if (i.pixel.y < 8.) {
            // Probe band: the wall, the distance and the ray agree with the camera depth.
            vec3 p = scenePoint(i.uv);
            float wall = i.sky ? 0. : step(abs(p.z), .01);
            float consistent = step(abs(i.depth - sceneDistance(i.uv)), .001 * i.depth)
                * step(.9999, dot(i.ray, normalize(p - i.eye)));
            color = vec4(wall, consistent, i.sky ? 1. : 0., 1.);
            return;
        }
        if (i.pixel.y > 88.) {
            // Helper band: lattice values, noise ranges, the time and filtered layer reads.
            vec3 q = floor(vec3(i.pixel, i.time * 8.));
            float lattice = step(abs(noise3(q) - hash31(q)), 1e-4);
            vec3 v = noise33(vec3(i.uv * 9., i.time));
            float f = fbm3(vec3(i.uv * 5., 1.));
            float ranged = step(0., min(min(v.x, v.y), min(v.z, f))) * step(max(max(v.x, v.y), max(v.z, f)), 1.);
            vec2 c = (vec2(30., 38.) + .5) / i.size;
            float filtered = step(abs(layerAt(c).x - layerTexel(ivec2(30, 38)).x), 1e-3);
            color = vec4(fract(i.time), lattice * ranged, filtered, 1.);
            return;
        }
        if (i.layer.a < .01) return;
        float alpha = i.pixel.x < 40. ? 1. : gain.w;
        color = vec4(i.layer.rgb * gain.x, alpha);
    }

    """;
// The first splat's vertex function: the instance sits away from its place with half its value. The
// shift is scaled by the eye's distance from the wall plane, 8, so a wrong eye misplaces the splat.
// Its value also passes through a texture that holds a fifth, which the shift's w makes up for.
const string Mover = """
    // Test vertex function for the accumulation layer.
    void vertex(inout Vertex v, VertexInput i) {
        v.position += shift.xyz * (i.eye.z / 8.);
        v.color = i.color * i.instance * shift.w * textureLod(fifth, i.uv, 0.).g;
    }

    """;
const string PlainSurface = "void surface(inout Surface s, SurfaceInput i) {}\n";
const string Gain = "1.5,0,0,0.5";
const double Time = .25;
const int Plain = 0, Accumulated = 1, Hdr = 2, Fog = 3, Fogged = 4, HalfFogged = 5;
int[] frames = [Plain, Accumulated, Hdr, Accumulated, Fog, Fogged, HalfFogged];
const int Width = 160, Height = 96;
// Accumulation batches in the fixture.
const int Splats = 4;

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "accumulation-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-accumulation-");
    var root = scratch.Path;
    var (resolve, surface) = Prepare(root);
    var prepared = Convert.ToBase64String(resolve);
    var mover = Convert.ToBase64String(surface);
    Diagnostics(root);
    string native = Path.Combine(root, "native"), browser = Path.Combine(root, "browser");
    RenderProbe.Build(native, "accumulation", web: false);
    var request = new JsonObject { ["resolve"] = prepared, ["surface"] = mover, ["gain"] = Gain, ["time"] = Time };
    var stdout = RenderProbe.NativeWithInput(native, TimeSpan.FromSeconds(120), request.ToJsonString(), [.. frames.Select(f => f.ToString())]);
    // One program per world format, kept across frames, and one draw per splat batch.
    var report = RenderProbe.Lines(stdout)[^1];
    Check.Json($$"""{"resolvePipelines": 3, "accumulationDraws": {{Splats}}}""", report);
    // The fixture writes the reference of footprints, depth test, soft fade and blending in C#.
    double[] Reference(string name) => [.. JsonNode.Parse(File.ReadAllText(Path.Combine(native, name)))!.AsArray().Select(v => (double)v!)];
    double[] reference = Reference("reference.json"), fogged = Reference("fogged.json");
    Check.Equal(4 * Width * Height, reference.Length);
    Verify([.. frames.Select((_, i) => File.ReadAllBytes(Path.Combine(native, $"{i}.png")))], "desktop", output, reference, fogged);
    RenderProbe.Build(browser, "accumulation", web: true);
    var pngs = (await RenderProbe.WebGpu(browser, "accumulation",
        [("accumulation", new { frames, resolve = prepared, surface = mover, gain = Gain, time = Time })]))["accumulation"]!.AsArray();
    Verify([.. pngs.Select(p => Convert.FromBase64String((string)p!))], "browser", output, reference, fogged);
});

static string Project(string root, string source = Source, JsonObject? parameters = null)
{
    var folder = Path.Combine(root, "project");
    if (Directory.Exists(folder))
        Directory.Delete(folder, recursive: true);
    Directory.CreateDirectory(Path.Combine(folder, "Art"));
    File.WriteAllText(Path.Combine(folder, "Game.csproj"), "<Project />");
    File.WriteAllText(Path.Combine(folder, "Art", "falls.glsl"), source);
    File.WriteAllText(Path.Combine(folder, "Art", "plain.glsl"), PlainSurface);
    File.WriteAllText(Path.Combine(folder, "Art", "mover.glsl"), Mover);
    var recipe = new JsonObject
    {
        ["resolves"] = new JsonObject
        {
            ["falls"] = new JsonObject { ["source"] = "falls.glsl", ["parameters"] = parameters ?? new JsonObject { ["gain"] = new JsonArray(1, 0, 0, 1) } },
        },
        ["surfaces"] = new JsonObject
        {
            ["mover"] = new JsonObject
            {
                ["source"] = "plain.glsl", ["vertex"] = "mover.glsl", ["parameters"] = new JsonObject { ["shift"] = new JsonArray(0, 0, 0, 1) },
                ["textures"] = new JsonObject { ["fifth"] = "2d" },
            },
        },
        ["license"] = "Test fixture",
    };
    File.WriteAllText(Path.Combine(folder, "Art", "prepare.json"), recipe.ToJsonString());
    return folder;
}

static (byte[] Resolve, byte[] Surface) Prepare(string root)
{
    var folder = Project(root);
    var report = Cli.Json("prepare", "--project", folder);
    Check.That((string?)report["status"] == "prepared" && report["resolvesCompiled"]!.ToJsonString() == """["falls"]""", report.ToJsonString());
    Check.Equal("""["mover"]""", report["surfacesCompiled"]!.ToJsonString());
    Check.That((int)report["resolves"]! == 1 && ((string?)report["shaderTools"])?.StartsWith("glslang") == true, report.ToJsonString());
    var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "Assets", "manifest.json")))!;
    var resolve = Path.Combine(folder, "Assets", (string)manifest["resolves"]!["falls"]!);
    Check.That(Path.GetExtension(resolve) == ".resolve", manifest.ToJsonString());
    var data = JsonNode.Parse(File.ReadAllText(resolve))!;
    Check.That((string?)data["format"] == "mantis.resolve/2"
        && data["parameters"]!.AsArray().Select(p => (string)p!["name"]!).SequenceEqual(["gain"]), data["parameters"]!.ToJsonString());
    var surface = Path.Combine(folder, "Assets", (string)manifest["surfaces"]!["mover"]!);
    Check.That(JsonNode.Parse(File.ReadAllText(surface))!["vertex"]!.AsObject().ContainsKey("accumulate"),
        "the vertex function has an accumulation program");

    // A verified unchanged preparation needs no compiler.
    var bare = new Dictionary<string, string> { ["PATH"] = "/nonexistent", ["MANTIS_GLSLANG"] = "", ["MANTIS_NAGA"] = "" };
    var (code, stdout, stderr) = Cli.Run(bare, "prepare", "--project", folder);
    Check.That(code == 0, (stdout, stderr));
    report = JsonNode.Parse(stdout)!;
    Check.That((string?)report["status"] == "current" && report["shaderTools"] is null, report.ToJsonString());
    Console.WriteLine("prepare: compiled once, reused without tools");
    return (File.ReadAllBytes(resolve), File.ReadAllBytes(surface));
}

static void Rejected(string root, string source, JsonObject? parameters, string fragment)
{
    var folder = Project(root, source, parameters);
    var (code, stdout, stderr) = Cli.Run(null, "prepare", "--project", folder);
    Check.That(code != 0 && (stderr + stdout).Contains(fragment), (fragment, stdout, stderr));
    Check.That(!File.Exists(Path.Combine(folder, "Assets", "manifest.json")), folder);
}

static void Diagnostics(string root)
{
    Rejected(root, Source.Replace("return;\n    }\n    if (i.layer", "return\n    }\n    if (i.layer"), null, "Art/falls.glsl:");
    Rejected(root, "void screen(inout vec3 color, ScreenInput i) {}\n", null,
        "must define 'void resolve(inout vec4 color, ResolveInput i)'");
    Rejected(root, Source, new JsonObject { ["eye"] = new JsonArray(1) }, "Rename 'resolves.falls.parameters.eye'");
    Rejected(root, Source.Replace("gain.x", "missing.x"), null, "'missing' : undeclared identifier");
    Console.WriteLine("prepare: diagnostics name the source line and leave no outputs");
}

static void Verify(byte[][] pngs, string host, string? output, double[] reference, double[] fogged)
{
    var rgb = pngs.Select(Rgb.FromPng).ToArray();
    for (var i = 0; i < rgb.Length; i++)
    {
        Check.That(rgb[i].Width == Width && rgb[i].Height == Height, (host, i, rgb[i].Width, rgb[i].Height));
        if (output is not null)
            File.WriteAllBytes(Path.Combine(output, $"{host}-{i:00}.png"), pngs[i]);
    }
    var plain = rgb[0];
    var shown = rgb[1];
    int worst = Compare(plain, shown, reference, .99);
    // An effect with a distance takes the fog in front of it, also when half as many rays march the fog.
    int worstFogged = Math.Max(Compare(rgb[4], rgb[5], fogged, .8), Compare(rgb[4], rgb[6], fogged, .8));
    // Nearly nothing of the wall and the sky shows through this fog, yet the splats do.
    Check.That(rgb[4].Pixel(30, 38) != rgb[5].Pixel(30, 38), host);
    // The splats changed the frame where the reference says they should.
    Check.That(shown.Pixel(30, 38) != plain.Pixel(30, 38), host);
    Check.That(shown.Pixel(90, 50) == plain.Pixel(90, 50), (host, "the wall hides the splat behind it"));
    // HDR blends the same result into the half-float world before tone mapping: 1 maps to 232.
    var hdr = rgb[2];
    foreach (var (x, want) in new[] { (10, (R: 0, G: 232, B: 232)), (150, (R: 232, G: 232, B: 0)) })
    {
        var got = hdr.Pixel(x, 3);
        var peak = Math.Max(Math.Max(Math.Abs(want.R - got.R), Math.Abs(want.G - got.G)), Math.Abs(want.B - got.B));
        Check.That(peak <= 4, (host, "hdr", x, want, got));
    }
    Check.That(rgb[3].SameAs(shown), (host, "repeat changed"));
    Console.WriteLine($"{host}: {rgb.Length} frames match the reference, worst error {worst}, in fog {worstFogged}");

    int Compare(Rgb before, Rgb after, double[] reference, double share)
    {
        int worst = 0, compared = 0;
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
            {
                // The fixture's C# reference: added color plus the kept share of the plain frame, or none.
                var at = 4 * (y * Width + x);
                var keep = reference[at + 3];
                if (keep < 0)
                    continue;
                var (pr, pg, pb) = before.Pixel(x, y);
                var (r, g, b) = after.Pixel(x, y);
                double[] want = [Math.Min(255, reference[at] + pr * keep), Math.Min(255, reference[at + 1] + pg * keep), Math.Min(255, reference[at + 2] + pb * keep)];
                var error = Math.Max(Math.Max(Math.Abs(want[0] - r), Math.Abs(want[1] - g)), Math.Abs(want[2] - b));
                worst = Math.Max(worst, (int)Math.Ceiling(error));
                compared++;
                Check.That(error <= 3, (host, x, y, string.Join(",", want), (r, g, b)));
            }
        Check.That(compared > share * Width * Height, (host, compared));
        return worst;
    }
}
