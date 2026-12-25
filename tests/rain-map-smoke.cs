// Rain and snow in a village without shelter boxes: a room whose roof opens, an archway, a turned roof and 56 more.
// Looking straight down, each pixel of the ground must be as wet as Weather.Cover says there, in the native and browser
// hosts. No drop falls in the closed room, and frames repeat after others. A surface function decides how much water stands on it, and one how wet it gets.
// Usage: dotnet run tests/rain-map-smoke.cs -- [--out NEW_DIRECTORY | --measure]
// CI weather: Compare rain and snow around roofs, a hole and an archway with Weather.Cover on both backends
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 360, Height = 288;
const int Dry = 0, Open = 1, Mapped = 2, Inside = 3, InsideRain = 4, Outside = 5, Asked = 7, Pools = 8, Drained = 9, Dried = 10;
// state, snow, wind in tenths, camera (0 near, 1 the whole village), open roof, wait
List<int[]> frames = [];
int Add(params int[] frame)
{
    frames.Add(frame);
    return frames.Count - 1;
}
var plans = new List<(int Dry, int Open, int Map, int Snow, int Wind, int Camera, int Hole)>();
foreach (var (snow, wind, camera, hole) in new[] { (0, 0, 0, 0), (0, 0, 0, 1), (0, 0, 1, 1), (0, 60, 0, 1), (1, 15, 0, 1), (1, 15, 1, 0) })
    plans.Add((Add(Dry, snow, wind, camera, hole, 1), Add(Open, snow, wind, camera, hole, 1), Add(Mapped, snow, wind, camera, hole, 1),
        snow, wind, camera, hole));
int closed = Add(Inside, 0, 0, 0, 0, 1), closedRain = Add(InsideRain, 0, 0, 0, 0, 1);
int open = Add(Inside, 0, 0, 0, 1, 1), openRain = Add(InsideRain, 0, 0, 0, 1, 1);
// Play on without waiting, then look back.
for (int i = 0; i < 6; i++) Add(Mapped, i % 2, 10 * i, 0, i / 2 % 2, 0);
int again = Add(Mapped, 0, 60, 0, 1, 1), outside = Add(Outside, 0, 20, 0, 1, 1);
// The ground again, colored by the functions that a project's surface can call: red for rain, green for snow.
(int Frame, int Snow)[] asked = [(Add(Asked, 0, 0, 0, 1, 1), 0), (Add(Asked, 0, 60, 0, 1, 1), 0), (Add(Asked, 1, 15, 0, 1, 1), 1)];
// Puddles on plain ground, and on ground whose surface function takes none in the west and half in the middle.
int wetGround = plans[0].Open, pools = Add(Pools, 0, 0, 0, 0, 1), drained = Add(Drained, 0, 0, 0, 0, 1);
// Snow on both: the same surface function keeps it off in the west and halves it in the middle.
int bareGround = Add(Dry, 1, 0, 0, 0, 1), snowed = Add(Pools, 1, 0, 0, 0, 1), swept = Add(Drained, 1, 0, 0, 0, 1);
// Wet ground that its surface function keeps dry in the west and half as wet in the middle.
int dryGround = plans[0].Dry, dried = Add(Dried, 0, 0, 0, 0, 1);

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-rain-map-");
    string native = Path.Combine(scratch.Path, "native"), web = Path.Combine(scratch.Path, "web");
    RenderProbe.Build(native, "rain-map", web: false);
    if (args is ["--measure"])
    {
        foreach (var bricks in new[] { "0", "20000" })
            Console.Write(RenderProbe.Native(native, TimeSpan.FromMinutes(3), "measure", bricks));
        return;
    }
    var output = RenderProbe.OutDirectory(args, "rain-map-smoke.cs");
    var surface = string.Join(',', Prepare(scratch.Path).Select(Convert.ToBase64String));
    var desktop = Verify(native, false, output,
        RenderProbe.Lines(RenderProbe.NativeWithInput(native, TimeSpan.FromMinutes(3), surface, [$"{Width}", $"{Height}", .. frames.Select(f => string.Join(",", f))])));
    RenderProbe.Build(web, "rain-map", web: true);
    var results = await RenderProbe.WebGpu(web, "rain-map", [("village", new { width = Width, height = Height, frames, surface })]);
    var browser = Verify(web, true, output, [.. results["village"]!.AsArray().Select(n => n!)]);
    foreach (var plan in plans)
        Check.That(desktop[plan.Map].CountPixelsDifferingBy(browser[plan.Map], 24) < Width * Height / 200, (plan, "native and web differ"));
});

Rgb[] Verify(string folder, bool isWeb, string? output, JsonNode[] results)
{
    var platform = isWeb ? "web" : "native";
    Check.Equal(frames.Count, results.Length);
    var images = results.Select((r, i) => RenderProbe.Frame(r, isWeb, Path.Combine(folder, $"{i}.png"), output, $"{platform}-{i}")).ToArray();
    foreach (var plan in plans)
    {
        var (dry, wet, map) = (images[plan.Dry], images[plan.Open], images[plan.Map]);
        var cover = (string)results[plan.Map]["cover"]!;
        int covered = 0, uncovered = 0, edges = 0, told = 0;
        for (int p = 0; p < cover.Length; p++)
        {
            int Off(Rgb from) => Enumerable.Range(0, 3).Max(c => Math.Abs(from.Pixels[p * 3 + c] - map.Pixels[p * 3 + c]));
            if (cover[p] == '2') { edges++; continue; }
            // Under cover the ground keeps its dry color, elsewhere it is as wet as without any shelter.
            Check.That(Off(cover[p] == '1' ? dry : wet) <= 1, (platform, plan, p % Width, p / Width, cover[p]));
            if (cover[p] == '1') covered++;
            else uncovered++;
            if (Off(cover[p] == '1' ? wet : dry) > 8) told++;
        }
        Check.That(covered > 5000 && uncovered > 20000 && edges < cover.Length / 4, (platform, plan, covered, uncovered, edges));
        Check.That(told > .9 * (covered + uncovered), (platform, plan, told, "wet and dry ground look alike"));
        Console.WriteLine($"{platform}: {(plan.Snow == 1 ? "snow" : "rain")}, wind {plan.Wind / 10.0}, {(plan.Hole == 1 ? "open" : "closed")} roof: "
            + $"{covered} covered and {uncovered} open pixels agree with Weather.Cover");
    }
    foreach (var (frame, snow) in asked)
    {
        var cover = (string)results[frame]["cover"]!;
        int covered = 0, uncovered = 0;
        for (int p = 0; p < cover.Length; p++)
        {
            if (cover[p] == '2') continue;
            byte says = images[frame].Pixels[p * 3 + snow];
            Check.That(cover[p] == '1' ? says >= 254 : says <= 1, (platform, frame, p % Width, p / Width, cover[p], says));
            if (cover[p] == '1') covered++;
            else uncovered++;
        }
        Check.That(covered > 5000 && uncovered > 20000, (platform, frame, covered, uncovered));
        Console.WriteLine($"{platform}: {(snow == 1 ? "snowShelter" : "rainShelter")} agrees with Weather.Cover on {covered + uncovered} pixels");
    }
    // West: only wet. Middle: water that is half there. East: the puddles of plain ground.
    var water = new int[3];
    for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width; x++)
        {
            double east = ((x + .5) / Width * 2 - 1) * 12 * Width / Height;
            if (Math.Min(Math.Abs(east + 5), Math.Abs(east - 5)) < .2) continue;
            int band = east < -5 ? 0 : east < 5 ? 1 : 2, p = (y * Width + x) * 3;
            int Off(int frame) => Enumerable.Range(0, 3).Max(c => Math.Abs(images[frame].Pixels[p + c] - images[drained].Pixels[p + c]));
            bool pool = Enumerable.Range(0, 3).Max(c => Math.Abs(images[wetGround].Pixels[p + c] - images[pools].Pixels[p + c])) > 12;
            if (pool) water[band]++;
            if (band != 1) Check.That(Off(band == 0 ? wetGround : pools) <= 1, (platform, "standing water", x, y, band));
            else if (pool) Check.That(Off(wetGround) > 1 && Off(pools) > 1, (platform, "half the water", x, y, Off(wetGround), Off(pools)));
        }
    Check.That(water.Min() > 2000, (platform, "no puddles", string.Join(",", water)));
    Console.WriteLine($"{platform}: a surface keeps {water[0]} pixels of puddles off, halves {water[1]} and leaves {water[2]}");
    // Snow in the same three bands.
    var white = new int[3];
    for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width; x++)
        {
            double east = ((x + .5) / Width * 2 - 1) * 12 * Width / Height;
            if (Math.Min(Math.Abs(east + 5), Math.Abs(east - 5)) < .2) continue;
            int band = east < -5 ? 0 : east < 5 ? 1 : 2, p = (y * Width + x) * 3;
            int Off(int frame) => Enumerable.Range(0, 3).Max(c => Math.Abs(images[frame].Pixels[p + c] - images[swept].Pixels[p + c]));
            if (band != 1) Check.That(Off(band == 0 ? bareGround : snowed) <= 1, (platform, "snow", x, y, band, Off(bareGround), Off(snowed)));
            if (band == 0 ? Off(snowed) > 12 : band == 1 ? Off(bareGround) > 8 && Off(snowed) > 1 : Off(bareGround) > 12) white[band]++;
        }
    Check.That(white.Min() > 5000, (platform, "no snow", string.Join(",", white)));
    Console.WriteLine($"{platform}: a surface keeps {white[0]} pixels of snow off, takes less on {white[1]} and all on {white[2]}");
    // Wetness in the same three bands.
    var damp = new int[3];
    for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width; x++)
        {
            double east = ((x + .5) / Width * 2 - 1) * 12 * Width / Height;
            if (Math.Min(Math.Abs(east + 5), Math.Abs(east - 5)) < .2) continue;
            int band = east < -5 ? 0 : east < 5 ? 1 : 2, p = (y * Width + x) * 3;
            int Off(int frame) => Enumerable.Range(0, 3).Max(c => Math.Abs(images[frame].Pixels[p + c] - images[dried].Pixels[p + c]));
            if (band != 1) Check.That(Off(band == 0 ? dryGround : wetGround) <= 1, (platform, "wet", x, y, band, Off(dryGround), Off(wetGround)));
            if (band == 0 ? Off(wetGround) > 8 : band == 1 ? Off(dryGround) > 2 && Off(wetGround) > 2 : Off(dryGround) > 8) damp[band]++;
        }
    Check.That(damp.Min() > 5000, (platform, "no wetness", string.Join(",", damp)));
    Console.WriteLine($"{platform}: a surface keeps {damp[0]} pixels dry, wets {damp[1]} by half and {damp[2]} fully");
    // The hole itself: the middle of the room is dry before and wet after.
    char Middle(int index) => ((string)results[index]["cover"]!)[Height / 2 * Width + Width / 2];
    Check.Equal(('1', '0'), (Middle(plans[0].Map), Middle(plans[1].Map)));
    Check.That(images[closed].SameAs(images[closedRain]), (platform, "rain falls in a closed room", images[closed].CountPixelsDifferingBy(images[closedRain], 0)));
    int drops = images[open].CountPixelsDifferingBy(images[openRain], 4);
    Check.That(drops > 200, (platform, drops, "no rain falls through the hole"));
    Check.That(images[again].SameAs(images[plans[3].Map]), (platform, "a frame differs after a seek"));
    Check.That(images[outside].CountPixelsDifferingBy(images[open], 8) > 1000, (platform, "empty picture"));
    return images;
}

byte[][] Prepare(string root)
{
    var folder = Path.Combine(root, "project");
    Directory.CreateDirectory(Path.Combine(folder, "Art"));
    File.WriteAllText(Path.Combine(folder, "Art", "asked.glsl"),
        "void unlit(inout Unlit u, SurfaceInput i) { u.color = vec3(rainShelter(i.position), snowShelter(i.position), 0.); }");
    File.WriteAllText(Path.Combine(folder, "Art", "drained.glsl"),
        "void surface(inout Surface s, SurfaceInput i) { s.baseColor *= i.instance.rgb; float keeps = i.position.x < -5. ? 0. : i.position.x < 5. ? .5 : 1.; s.puddles *= keeps; s.snow *= keeps; }");
    File.WriteAllText(Path.Combine(folder, "Art", "dried.glsl"),
        "void surface(inout Surface s, SurfaceInput i) { s.baseColor *= i.instance.rgb; s.wet *= i.position.x < -5. ? 0. : i.position.x < 5. ? .5 : 1.; }");
    File.WriteAllText(Path.Combine(folder, "Game.csproj"), "<Project />");
    File.WriteAllText(Path.Combine(folder, "Art", "prepare.json"),
        """{ "surfaces": { "asked": { "source": "asked.glsl", "lighting": "unlit" }, "drained": { "source": "drained.glsl" }, "dried": { "source": "dried.glsl" } }, "license": "Test fixture" }""");
    Check.Equal("prepared", (string?)Cli.Json("prepare", "--project", folder)["status"]);
    var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "Assets", "manifest.json")))!;
    return [.. new[] { "asked", "drained", "dried" }.Select(name => File.ReadAllBytes(Path.Combine(folder, "Assets", (string)manifest["surfaces"]![name]!)))];
}
