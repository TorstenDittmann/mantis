// Prepare and replay a turned urn, optionally comparing its the desktop and the browser silhouettes.
// Usage: dotnet run tests/mesh-details-smoke.cs -- [--native] [--web] [--out DIRECTORY]
//   --native  compare six SDL frames
//   --web     compare one browser export in Chromium
//   --out     retain audit reports and PNGs
// CI scenes -- --native --web: Compare prepared mesh silhouettes and ray hits at two camera ranges
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const string Title = "Turned Clay";
const int Slices = 96, Rows = 48, Stride = 20;
object[] size = ["--width", 640, "--height", 360];
int[] ticks = [.. Enumerable.Range(0, 6).Select(i => i * Stride)];
double[] ratios = [0.5, 0.2];
var indented = new JsonSerializerOptions { WriteIndented = true };

return await Check.Run(async () =>
{
    bool native = false, web = false;
    string? output = null;
    for (var i = 0; i < args.Length; i++)
        switch (args[i])
        {
            case "--native": native = true; break;
            case "--web": web = true; break;
            case "--out" when i + 1 < args.Length: output = Path.GetFullPath(args[++i]); break;
            default: throw new CheckFailed("usage: mesh-details-smoke.cs [--native] [--web] [--out DIRECTORY]");
        }
    if (output is not null)
        Directory.CreateDirectory(output);
    using var scratch = new RenderProbe.Scratch("mantis-mesh-");
    var work = scratch.Path;
    File.Copy(Path.Combine(Repo.Root, "global.json"), Path.Combine(work, "global.json"));
    var project = GameProject.Create(Path.Combine(work, Title));
    File.Copy(Path.Combine(Repo.Tests, "mesh-details-game.cs"), Path.Combine(project.Folder, "Game.cs"), overwrite: true);
    var art = Directory.CreateDirectory(Path.Combine(project.Folder, "Art")).FullName;
    File.WriteAllText(Path.Combine(art, "urn.obj"), Urn());
    var recipe = new JsonObject
    {
        ["meshes"] = new JsonObject
        {
            ["urn"] = new JsonObject { ["source"] = "urn.obj", ["lod"] = new JsonArray(ratios[0], ratios[1]), ["collision"] = true },
        },
        ["license"] = "Original fixture",
    };
    File.WriteAllText(Path.Combine(art, "prepare.json"), recipe.ToJsonString());
    var prepared = project.Json("prepare");
    Check.That(prepared["meshesBaked"]!.AsArray().Select(m => (string)m!).SequenceEqual(["urn"]), prepared["meshesBaked"]);
    var assets = project.Json("check")["assets"]!.AsArray();
    Check.Equal(1, assets.Count);
    var mesh = assets[0]!;
    Check.That((string?)mesh["Id"] == "urn" && (int)mesh["CollisionTriangles"]! == 2 * Slices * Rows, mesh);
    var levels = mesh["Levels"]!.AsArray().Select(l => l!).ToArray();
    Check.Equal((Slices + 2) * (Rows + 1), (int)levels[0]["Vertices"]!);
    Check.That(levels.All(l => (int)l["Tangents"]! == (int)l["Vertices"]!), mesh["Levels"]);
    var frames = CheckHits(project.Json("run", "--no-build", "--trace", "--verify", "--expect-complete"));

    var reports = new List<JsonNode>();
    foreach (var tick in ticks)
    {
        var shot = project.Json("audit", ["--no-build", "--tick", tick, "--view", "3d", .. size]);
        Check.That((string?)shot["scenario"] == Title && (int)shot["tick"]! == tick && (string?)shot["view"] == "3d", shot["scenario"]);
        var report = shot["audit"]!;
        Check.That((int)report["batchCount"]! == 1 && (int)report["inspectedDraws"]! == 1, report["batchCount"]);
        Check.That(new[] { "errors", "warnings", "incomplete", "truncated" }.All(k => !Truthy(report[k])), report);
        reports.Add(report);
        if (output is not null)
            File.WriteAllText(Path.Combine(output, $"audit-{tick}.json"), report.ToJsonString(indented));
    }

    long Value(JsonNode node, string key) => (long)node[key]!;
    long[] triangles = [.. reports.Take(3).Select(r => Value(r, "triangles"))];
    Check.Equal(2L * Slices * Rows, triangles[0]);
    Check.That(triangles.SequenceEqual(levels.Select(l => Value(l, "Triangles"))), string.Join(",", triangles));
    for (var i = 0; i < ratios.Length; i++)
        Check.That(Math.Abs((double)triangles[i + 1] / triangles[0] - ratios[i]) < .01, string.Join(",", triangles));
    Check.That(Value(reports[0], "bytes") > Value(reports[1], "bytes") && Value(reports[1], "bytes") > Value(reports[2], "bytes"), "bytes");
    Check.That(triangles.SequenceEqual(reports.Skip(3).Select(r => Value(r, "triangles"))), "far triangles");
    double Pixels(JsonNode report) => (double)report["projectedPixels"]!;
    Check.That(Pixels(reports[0]) > 3 * Pixels(reports[3]) && Pixels(reports[3]) > 0, (Pixels(reports[0]), Pixels(reports[3])));
    for (var i = 0; i < reports.Count; i++)
        Check.That(Math.Abs(Pixels(reports[i]) / Pixels(reports[3 * (i / 3)]) - 1) < .02, reports[i]);
    long[] subpixel = [.. reports.Skip(3).Select(r => Value(r, "subpixelTriangles"))];
    Check.That(subpixel[0] > subpixel[1] && subpixel[1] > subpixel[2], string.Join(",", subpixel));
    var result = new JsonObject
    {
        ["triangles"] = new JsonArray([.. triangles.Select(t => (JsonNode)t)]),
        ["vertices"] = new JsonArray([.. levels.Select(l => (JsonNode)Value(l, "Vertices"))]),
        ["farSubpixelTriangles"] = new JsonArray([.. subpixel.Select(s => (JsonNode)s)]),
        ["verifiedHits"] = frames.Count,
    };

    if (native)
    {
        var folder = Path.Combine(work, "native");
        var sequence = project.Json("sequence", ["--tick", 0, "--until", ticks[^1], "--stride", Stride, "--quality", "review", .. size,
            "--out", folder]);
        Check.That((int)sequence["frames"]! == ticks.Length
            && sequence["stages"]!.AsArray().Select(s => (string)s!).SequenceEqual(["opaque"]), sequence);
        var images = Enumerable.Range(0, ticks.Length).Select(i => Rgb.Load(Path.Combine(folder, $"{i:000000}.png"))).ToArray();
        result["sdl"] = Silhouettes("sdl", images, output);
    }
    if (web)
    {
        var folder = Path.Combine(work, "web");
        project.Json("export", "web", "--out", folder);
        await using var site = await StaticSite.Start(folder);
        var views = await Cinematic.BrowserViews(site.Url, Title, frames, ["opaque"], ticks);
        for (var i = 0; i < views.Length; i++)
            Check.That((long)views[i].Profile["triangles"]! == Value(reports[i], "triangles"), views[i].Profile);
        result["webgl"] = Silhouettes("webgl", [.. views.Select(v => v.Image)], output);
    }
    Console.WriteLine(result.ToJsonString(indented));

    JsonObject Silhouettes(string host, Rgb[] images, string? output)
    {
        Check.Equal(ticks.Length, images.Length);
        Check.Equal(ticks.Length, images.Select(i => Convert.ToBase64String(i.Pixels)).Distinct().Count());
        var differences = new JsonArray();
        var areas = new List<int>();
        bool[] reference = [];
        for (var i = 0; i < ticks.Length; i++)
        {
            var (tick, image) = (ticks[i], images[i]);
            Check.That(image.Width == 640 && image.Height == 360, (host, tick, image.Width, image.Height));
            if (output is not null)
                File.WriteAllBytes(Path.Combine(output, $"{host}-{tick}.png"), image.Png());
            // The darkest shaded clay is still well above the black clear color.
            var mask = new bool[640 * 360];
            for (var p = 0; p < mask.Length; p++)
                mask[p] = image.Pixels[p * 3 + 1] >= 64;
            if (tick % 60 == 0)
            {
                reference = mask;
                areas.Add(mask.Count(m => m));
                Check.That(areas[^1] is > 4000 and < 40000 && mask[180 * 640 + 320], (host, tick, string.Join(",", areas)));
            }
            else
            {
                var changed = mask.Zip(reference).Count(p => p.First != p.Second);
                var error = (double)changed / areas[^1];
                Check.That(error < .02, (host, tick, changed, areas[^1], error));
                differences.Add(Math.Round(error, 6));
            }
        }
        Check.That(3 * areas[1] < areas[0] && areas[0] < 5 * areas[1], (host, string.Join(",", areas)));
        return new JsonObject
        {
            ["referencePixels"] = new JsonArray([.. areas.Select(a => (JsonNode)a)]), ["symmetricDifferenceRatio"] = differences,
        };
    }
});


static bool Truthy(JsonNode? node) => node switch
{
    null => false,
    JsonArray array => array.Count > 0,
    JsonObject obj => obj.Count > 0,
    JsonValue value when value.TryGetValue(out bool b) => b,
    JsonValue value when value.TryGetValue(out string? s) => !string.IsNullOrEmpty(s),
    JsonValue value when value.TryGetValue(out double d) => d != 0,
    _ => true,
};

static double Radius(double y) => .53 + .19 * Math.Cos(Math.PI * y) + .055 * Math.Cos(Math.Tau * y) - .08 * y;

// Revolve an open vessel. Fold U at both sides so adjacent faces share one
// position, normal and UV along each seam but have opposite handedness.
static string Urn()
{
    var obj = new StringBuilder();
    string F(double v) => v.ToString("F8", CultureInfo.InvariantCulture);
    for (var row = 0; row <= Rows; row++)
    {
        var y = 2.0 * row / Rows - 1;
        var slope = -.19 * Math.PI * Math.Sin(Math.PI * y) - .055 * Math.Tau * Math.Sin(Math.Tau * y) - .08;
        for (var col = 0; col < Slices; col++)
        {
            var angle = Math.Tau * col / Slices;
            double x = Math.Cos(angle), z = Math.Sin(angle);
            var u = 1 - Math.Abs(2.0 * col / Slices - 1);
            obj.Append($"v {F(Radius(y) * x)} {F(y)} {F(Radius(y) * z)}\n");
            obj.Append($"vn {F(x)} {F(-slope)} {F(z)}\n");
            obj.Append($"vt {F(u)} {F((double)row / Rows)}\n");
        }
    }
    for (var row = 0; row < Rows; row++)
        for (var col = 0; col < Slices; col++)
        {
            int a = 1 + row * Slices + col, b = 1 + row * Slices + (col + 1) % Slices;
            obj.Append("f " + string.Join(' ', new[] { a, a + Slices, b + Slices, b }.Select(i => $"{i}/{i}/{i}")) + "\n");
        }
    return obj.ToString();
}

static JsonArray CheckHits(JsonNode run)
{
    Check.That((bool)run["verified"]! && (bool)run["completed"]! && (int)run["tick"]! == 120, run["tick"]);
    var frames = run["frames"]!.AsArray();
    Check.That(frames.Count == 121 && JsonNode.DeepEquals(frames[0]!["state"], frames[^1]!["state"]), frames.Count);
    // Interpolate the front triangle at x = y = .01. This is a reference
    // against the original profile, independent of the generated collider.
    var dy = 2.0 / Rows;
    var z = Radius(0) - .01 * Math.Tan(Math.PI / Slices) + .01 / dy * (Radius(dy) - Radius(0));
    var triangle = 2 * ((Rows / 2) * Slices + Slices / 4 - 1) + 1;
    for (var tick = 0; tick < frames.Count; tick++)
    {
        var shot = frames[tick]!["state"]!["urn"]!;
        var distance = tick % 120 < 60 ? 4 : 8;
        Check.That((int)shot["level"]! == tick / 20 % 3 && (double)shot["range"]! == distance, frames[tick]);
        Check.That((int)shot["triangle"]! == triangle && Math.Abs((double)shot["hitDistance"]! / 10000 - (distance - z)) < .0001, frames[tick]);
    }
    return frames;
}
