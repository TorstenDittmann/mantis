// CI materials: Compare the vGPU shader primitives with their CPU values on Vulkan and WebGPU
// Usage: dotnet run tests/shader-primitives-smoke.cs
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Rendering;
using Mantis.TestSupport;
using static Mantis.Rendering.ShaderPrimitives;

const int Width = 256, Height = 16 * 8;
const string Source = """
    void unlit(inout Unlit u, SurfaceInput i) {
        float x = i.uv.x - .5;
        float v = x * 2. + .5;
        float band = vgpuBandedDiffuse(v, vec3(.22, .5, .77), vec4(.15, .35, .85, 1.));
        float ramp = vgpuSteppedGradient(v, 6);
        float ink = vgpuStripeMask(16. * x, .3);
        float fading = vgpuStripeMask(96. * x, .3);
        float distant = vgpuStripeMask(144. * x, .3);
        int row = int(16. * i.uv.y);
        if (row == 0) u.color = vec3(band, ramp, ink);
        else if (row == 1) u.color = vgpuWarmCoolTone(2. * x, vec3(.8, .25, .125));
        else if (row == 2) u.color = vec3(ink, fading, distant);
        else if (row == 3) u.color = vec3(vgpuSteppedGradient(v, 8, .6), vgpuStripeMask(x, .25, 0.), i.color.b);
        else if (row == 4) u.color = vgpuBlackbodyColor(1550. + 300. * x, 1900.);
        else if (row == 5) u.color = vgpuBlackbodyColor(3500. + 2400. * x) * .4;
        else if (row == 6) {
            VgpuInteriorHit h = vgpuInteriorMapping(vec2(.35, .6), vec2(x, .12), 2.);
            u.color = vec3(h.uv, float(h.face) * .25);
        }
        else if (row == 7) u.color = vgpuThinFilmFresnel(.5 + x, 400. + 500. * x, 1.55, 1.33);
        else if (row == 8) u.color = .8 * vgpuThinFilmFresnel(.5 + x, 220., 1.45, vec3(.2, .4, .9), vec3(3.4, 2.4, 1.9));
        else if (row == 9) u.color = .5 + .08 * vgpuCurlNoise(vec3(3. * x, -.5, 2.), .75, 117u);
        else if (row == 10) u.color = .5 + .04 * vgpuBrushedGrain(vec3(x, .2, .3), vec2(3., 4.), vec3(5., 2., .25), 117u).xyw;
        else if (row == 11) u.color = .5 + .04 * vgpuBrushedGrain(vec3(x, .2, .3), vec3(5., 2., .25), 117u).yzw;
        else if (row == 12) u.color = vgpuOklabMix(vec3(.9, .3, .1), vec3(.05, .4, .8), x + .5);
        else if (row == 13) u.color = vec3(
            vgpuToneRamp(.45, v, vec3(.2, .4, .6), vec4(.1, .2, .5, .6), vec3(.3, .7, .8), vec4(.2, .4, .6, 1.), .15),
            vgpuTonalHatching(v, vec3(.1, .2, .4), vec3(.6, .75, .95)), vgpuXdogThreshold(x, .13, 4.));
        else if (row == 14) u.color = vec3(vgpuStylisedHighlight(vec3(0,0,1), vec3(0), normalize(vec3(x,.35,1)),
            vec3(0,0,1), vec2(.1,.04), vec2(.1,.35), vec2(.08,.03), .5, .27, .014, .04));
        else u.color = vec3(vgpuXdogSharpen(.5, .5 + .04 * x, 10.));
    }
    """;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-primitives-");
    string root = scratch.Path, art = Directory.CreateDirectory(Path.Combine(root, "Art")).FullName;
    File.WriteAllText(Path.Combine(root, "Game.csproj"), "<Project />");
    File.WriteAllText(Path.Combine(art, "prepare.json"), """
        {
          "surfaces": { "probe": { "source": "probe.glsl", "lighting": "unlit", "vertex": "vertex.glsl" } },
          "screens": { "scan": "scan.glsl" },
          "resolves": { "bands": "bands.glsl" }
        }
        """);
    File.WriteAllText(Path.Combine(art, "probe.glsl"), Source);
    File.WriteAllText(Path.Combine(art, "vertex.glsl"),
        "void vertex(inout Vertex v, VertexInput i) { v.color.b = vgpuSteppedGradient(.34, 5, 0.); }");
    // Exercise a project-supplied dependency of a library function in the screen template.
    File.WriteAllText(Path.Combine(art, "scan.glsl"), """
        vec3 vgpuOklabFromLinear(vec3 rgb) { return rgb; }
        void screen(inout vec3 color, ScreenInput i) {
            color = vgpuOklabMix(screenColor(i.uv), color, vgpuStripeMask(i.uv.y * 24., .4));
        }
        """);
    File.WriteAllText(Path.Combine(art, "bands.glsl"),
        "void resolve(inout vec4 color, ResolveInput i) { color.a = vgpuSteppedGradient(i.layer.x, 4); }");
    Cli.Json("prepare", "--project", root);
    Check.Equal("current", (string?)Cli.Json("prepare", "--project", root, "--check")["status"]);
    var assets = Path.Combine(root, "Assets");
    var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(assets, "manifest.json")))!;
    using var scan = File.OpenRead(Path.Combine(assets, (string)manifest["screens"]!["scan"]!));
    Check.That(ScreenShader.Load(scan).ReadsPicture);
    var surface = File.ReadAllBytes(Path.Combine(assets, (string)manifest["surfaces"]!["probe"]!));
    // Reuse the surface grid fixture with one quad covering the frame.
    var white = new[] { 1, 1, 1, 1 };
    var grid = new
    {
        Columns = 1, Eye = new[] { 0, 0, 2 }, Suns = new[] { new[] { 0, 0, 1, 1 } },
        VertexTint = white, Surface = Convert.ToBase64String(surface),
        Rows = new[] { new { Base = white, Metal = 0, Rough = 1, Glow = new int[3], Parameters = new { }, Instances = new[] { white } } }
    };
    string native = Path.Combine(root, "native"), web = Path.Combine(root, "web");
    RenderProbe.Build(native, "surface", web: false);
    RenderProbe.NativeWithInput(native, TimeSpan.FromSeconds(90), JsonSerializer.Serialize(grid), $"{Width}", $"{Height}", "1");
    Verify(Rgb.Load(Path.Combine(native, "0.png")), "Vulkan");
    RenderProbe.Build(web, "surface", web: true);
    var result = await RenderProbe.WebGpu(web, "surface", [("grid", new { width = Width, height = Height, grid })]);
    Verify(Rgb.FromPng(Convert.FromBase64String((string)result["grid"]![0]!)), "WebGPU");
});

static void Verify(Rgb image, string host)
{
    static double Srgb(float x) => 255 * (x <= .0031308 ? 12.92 * x : 1.055 * Math.Pow(x, 1 / 2.4) - .055);
    double max = 0;
    for (int px = 0; px < Width; px++)
    {
        float x = (px + .5f) / Width - .5f, v = 2 * x + .5f;
        float Ink(float cycles) => StripeMask(x * cycles, .3f, cycles / Width);
        Compare(0, new(BandedDiffuse(v, new(.22f, .5f, .77f), new(.15f, .35f, .85f, 1), 2f / Width),
            SteppedGradient(v, 6, 2f / Width), Ink(16)));
        Compare(1, WarmCoolTone(2 * x, new(.8f, .25f, .125f)));
        Compare(2, new(Ink(16), Ink(96), Ink(144)));
        Compare(3, new(SteppedGradient(v, 8, .6f), StripeMask(x, .25f), .25f));
        Compare(4, BlackbodyColor(1550 + 300 * x, 1900));
        Compare(5, BlackbodyColor(3500 + 2400 * x) * .4f);
        var hit = InteriorMapping(new(.35f, .6f), new(x, .12f), 2);
        Compare(6, new(hit.Uv, hit.Face * .25f));
        Compare(7, ThinFilmFresnel(.5f + x, 400 + 500 * x, 1.55f, 1.33f));
        Compare(8, .8f * ThinFilmFresnel(.5f + x, 220, 1.45f, new(.2f, .4f, .9f), new(3.4f, 2.4f, 1.9f)));
        Compare(9, new Vector3(.5f) + .08f * CurlNoise(new(3 * x, -.5f, 2), .75f, 117));
        Vector3 p = new(x, .2f, .3f), f = new(5, 2, .25f);
        var straight = BrushedGrain(p, new Vector2(3, 4), f, 117);
        var dial = BrushedGrain(p, f, 117);
        Compare(10, new Vector3(.5f) + .04f * new Vector3(straight.X, straight.Y, straight.W));
        Compare(11, new Vector3(.5f) + .04f * new Vector3(dial.Y, dial.Z, dial.W));

        Compare(12, OklabMix(new(.9f, .3f, .1f), new(.05f, .4f, .8f), x + .5f));
        Compare(13, new(ToneRamp(.45f, v, new(.2f, .4f, .6f), new(.1f, .2f, .5f, .6f),
            new(.3f, .7f, .8f), new(.2f, .4f, .6f, 1), .15f),
            TonalHatching(v, new(.1f, .2f, .4f), new(.6f, .75f, .95f)), XdogThreshold(x, .13f, 4)));
        Compare(14, new(StylisedHighlight(Vector3.UnitZ, default, Vector3.Normalize(new(x, .35f, 1)),
            Vector3.UnitZ, new(.1f, .04f), new(.1f, .35f), new(.08f, .03f), .5f, .27f, .014f, .04f)));
        Compare(15, new(XdogSharpen(.5f, .5f + .04f * x, 10)));

        void Compare(int row, Vector3 expected)
        {
            int py = row * 8 + 4;
            var (r, g, b) = image.Pixel(px, py);
            double error = Math.Max(Math.Abs(r - Srgb(expected.X)),
                Math.Max(Math.Abs(g - Srgb(expected.Y)), Math.Abs(b - Srgb(expected.Z))));
            Check.That(error <= 2, (host, px, py, r, g, b, expected, error));
            max = Math.Max(max, error);
        }
    }
    Console.WriteLine($"{host} matched {16 * Width} pixels. Largest sRGB error {max:F2} of 255.");
}
