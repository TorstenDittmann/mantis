// Check that one surface shader draws polished and weathered copper in the Verdigris export.
// Usage: dotnet run tests/verdigris-smoke.cs -- [EXPORT_FOLDER | --url URL]
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    var (info, frames, views) = await Cinematic.Exercise(args, "Verdigris", 720, ["shadow", "opaque", "postProcess"]);
    var (opening, reversedLight) = (views[0], views[1]);
    Instances(info);
    Check.That(Cinematic.Events(frames).SequenceEqual(["360 reversed light", "720 reversed light"]), string.Join(", ", Cinematic.Events(frames)));
    Coverage(opening, "tick 0");
    Coverage(reversedLight, "tick 360");
    Check.That((int)opening.Profile["drawCalls"]! == (int)reversedLight.Profile["drawCalls"]!, (opening.Profile["drawCalls"], reversedLight.Profile["drawCalls"]));
    Console.WriteLine("Passed Verdigris CPU replay, shader material instances and browser patina coverage.");
});

static void Instances(JsonNode info)
{
    var shaded = info["shaderMaterials"]!["3d"]!;
    Check.That((int)shaded["count"]! == 2 && !(bool)shaded["truncated"]!, shaded);
    var (polished, weathered) = (shaded["materials"]![0]!, shaded["materials"]![1]!);
    Check.That((string?)polished["surface"] == "copper" && (string?)weathered["surface"] == "copper", shaded);
    Check.That(JsonNode.DeepEquals(polished["factors"], weathered["factors"]), shaded);
    Check.That((double)polished["parameters"]!["patina"]![0]! == 0 && (double)weathered["parameters"]!["patina"]![0]! == 1, shaded);
    Check.That(JsonNode.DeepEquals(polished["parameters"]!["grain"], weathered["parameters"]!["grain"]), shaded);
    var surface = info["assets"]!.AsArray().First(a => (string?)a!["Kind"] == "surface")!;
    Check.That((string?)surface["Id"] == "copper" && surface["Parameters"]!.AsArray().Select(p => (string)p!).SequenceEqual(["patina", "grain"]), surface);
}

// Ratio of mean green to mean red in a patch at 640 x 360.
static double Green(Rgb image, int x, int y, int radius = 12)
{
    var (r, g, _) = image.Crop(x - radius, y - radius, x + radius, y + radius).Mean();
    return g / Math.Max(r, 1);
}

static void Coverage(View view, string label)
{
    var image = view.Image;
    // Large vessels on the pedestals: bare and fully weathered instances of the same mesh.
    double bare = Green(image, 212, 105), weathered = Green(image, 428, 105);
    Check.That(bare < .95 && weathered > 1.2, (label, bare, weathered));
    // The lower row is one batch. Instance.Color.X scales the coverage from 0 to 1.
    var row = new[] { 134, 227, 320, 413, 506 }.Select(x => Green(image, x, 304, 8)).ToArray();
    var shown = string.Join(", ", row.Select(r => r.ToString("0.00")));
    Check.That(row[0] < .95 && row[4] > 1.2 && row[0] < row[2] && row[2] < row[4], (label, shown));
    Check.That(Math.Abs(row[0] - bare) < .12, (label, shown, bare));
    Console.WriteLine($"{label}: bare {bare:0.00}, weathered {weathered:0.00}, row [{shown}]");
}
