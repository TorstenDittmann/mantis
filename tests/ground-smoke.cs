// Compare drawn terrain materials with the shares that gameplay reads, across tile corners, detail levels, a carved
// ditch and eviction, on the desktop and in the browser.
// Usage: dotnet run tests/ground-smoke.cs -- [--out NEW_DIRECTORY]
// CI geometry: Compare drawn terrain materials with the shares that gameplay reads on both backends
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Far = 1, Dug = 2, Returned = 3;
int[] frames = [0, Far, Dug, Returned];
// Undo the display encoding, so a pixel holds the shares themselves.
const string Source = """
    void unlit(inout Unlit u, SurfaceInput i) {
        vec3 c = texture(weights, i.instance.zw + i.position.xz * i.instance.xy).rgb;
        u.color = mix(c / 12.92, pow((c + .055) / 1.055, vec3(2.4)), step(.04045, c));
        u.alpha = 1.;
    }

    """;

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "ground-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-ground-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    var surface = Convert.ToBase64String(Prepare(Path.Combine(scratch.Path, "project")));
    RenderProbe.Build(native, "ground", web: false);
    RenderProbe.Build(browser, "ground", web: true);
    Verify(RenderProbe.Lines(RenderProbe.NativeWithInput(native, TimeSpan.FromSeconds(90), surface, [.. frames.Select(f => f.ToString())])), false);
    var pages = await RenderProbe.WebGpu(browser, "ground", [("run", new { surface, frames })]);
    Verify([.. pages["run"]!.AsArray().Select(r => r!)], true);

    void Verify(JsonNode[] results, bool web)
    {
        var host = web ? "browser" : "desktop";
        Check.Equal(frames.Length, results.Length);
        var shots = frames.Select((f, i) => RenderProbe.Frame(results[i], web, Path.Combine(native, $"{i}.png"), output, $"{host}-{f}")).ToArray();
        foreach (var frame in frames)
        {
            var expected = Convert.FromBase64String((string)results[frame]["expected"]!);
            var actual = shots[frame].Pixels;
            // Software rasterizers snap corners to 1/16 of a pixel, which is 6 cm in the far frame.
            int worst = 0, wrong = 0, allowed = frame == Far ? 16 : 3;
            var most = new int[3];
            for (int i = 0; i < actual.Length; i++)
            {
                int difference = Math.Abs(actual[i] - expected[i]);
                worst = Math.Max(worst, difference);
                if (difference > allowed) wrong++;
                most[i % 3] = Math.Max(most[i % 3], actual[i]);
            }
            Console.WriteLine($"{host} frame {frame}: worst difference {worst}/255, {results[frame]["triangles"]} triangles");
            Check.That(wrong == 0, (host, frame, wrong, worst));
            Check.That(most.All(m => m > 200), (host, frame, "a material is missing", string.Join(" ", most)));
        }
        // The far frame has to cover coarse meshes to prove that the weights do not depend on them.
        Check.That((int)results[Far]["triangles"]! < 64 * 2048 / 2, (host, "expected coarse tiles"));
        Check.That(shots[Dug].CountChanged(shots[0], 8) > 2000, (host, "digging changed too little"));
        Check.That(shots[Returned].SameAs(shots[Dug]), (host, "the ground changed after leaving and returning"));
    }
});

static byte[] Prepare(string folder)
{
    Directory.CreateDirectory(Path.Combine(folder, "Art"));
    File.WriteAllText(Path.Combine(folder, "Game.csproj"), "<Project />");
    File.WriteAllText(Path.Combine(folder, "Art", "ground.glsl"), Source);
    File.WriteAllText(Path.Combine(folder, "Art", "prepare.json"), """
        { "surfaces": { "ground": { "source": "ground.glsl", "lighting": "unlit", "textures": { "weights": "2d" } } }, "license": "Test fixture" }
        """);
    Check.Equal("prepared", (string)Cli.Json("prepare", "--project", folder)["status"]!);
    var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "Assets", "manifest.json")))!;
    return File.ReadAllBytes(Path.Combine(folder, "Assets", (string)manifest["surfaces"]!["ground"]!));
}
