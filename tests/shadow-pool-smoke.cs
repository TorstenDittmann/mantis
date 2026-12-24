// Draw a night street whose 30 lamps all ask for a shadow. Kept shadow maps must match fresh ones after every change,
// and only the maps a change reaches may redraw. Compare the desktop with the browser.
// Usage: dotnet run tests/shadow-pool-smoke.cs -- [--out NEW_DIRECTORY]
// CI lighting: Keep, fade and redraw the shadows of 30 street lamps and match a fresh seek
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 384, Height = 288;
const int All = -1, Some = -2;
// What each step changes and how many shadow projections it may redraw: every one, some of them or an exact number.
(string Name, int Redraws)[] steps =
[
    ("first frame", All), ("nothing changed", 0), ("a far wall on the same page fell", 0), ("the wall by a lamp fell", Some),
    ("nothing changed", 0), ("a cart arrived", Some), ("the cart moved", Some), ("the cart stopped", 0), ("the cart left", Some),
    ("nothing changed", 0), ("a lamp moved", 6), ("the lamp moved back", 6), ("the budget fell to 24", All),
    ("the camera moved a little", 0), ("the camera moved on", Some), ("the wall went up again", Some), ("no lamp asks", 0), ("the maps got finer", All),
];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "shadow-pool-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-shadow-pool-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "shadow-pool", web: false);
    var lines = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(120),
        [Width.ToString(), Height.ToString(), .. Enumerable.Range(0, steps.Length).Select(i => i.ToString())]));
    var frames = lines.Select((line, i) => RenderProbe.Frame(line, false, Path.Combine(native, $"{i}.png"), output, $"native-{i:00}")).ToArray();
    Check.Equal(steps.Length, frames.Length);
    int seekWorst = 0, webWorst = 0;
    for (var i = 0; i < steps.Length; i++)
    {
        var (name, expected) = steps[i];
        int faces = (int)lines[i]["faces"]!, redraws = (int)lines[i]["redraws"]!;
        Check.That(expected switch { All => redraws == faces, Some => redraws > 0 && redraws < faces, _ => redraws == expected },
            (i, name, lines[i].ToJsonString()));
        Check.That(i == 16 ? faces == 0 : i is >= 12 and <= 15 ? faces is > 12 and <= 24 : faces is > 80 and <= 96, (i, name, faces));
        // Reaching the step from the other side, without kept maps and with the lights on other tiles, gives the same frame.
        var seek = Rgb.Load(Path.Combine(native, $"seek-{i}.png"));
        var strays = frames[i].CountPixelsDifferingBy(seek, 1);
        seekWorst = Math.Max(seekWorst, strays);
        Check.That(strays <= 4, ("kept vs fresh", i, name, strays, frames[i].MaxChannelDifference(seek)));
    }
    // Steps without a visible change draw the same picture. The other ones do not.
    Check.That(frames[0].SameAs(frames[1]) && frames[3].SameAs(frames[4]) && frames[6].SameAs(frames[7]) && frames[4].SameAs(frames[9]), "still frames changed");
    // The floor of the house behind the fallen wall gets the light of the street lamp at once.
    var gained = frames[3].CountChanged(frames[2], 20);
    Check.That(gained > 400, ("light through the opened wall", gained));
    Check.That(frames[16].CountChanged(frames[1], 20) > 400, "shadows do not show");
    // Finer maps only move the edges of the shadows. The street is the one of the step before the budget fell.
    int edges = frames[17].CountChanged(frames[11], 4), moved = frames[17].CountChanged(frames[11], 60);
    Check.That(edges > 40 && moved < 1200, ("finer maps", edges, moved));

    RenderProbe.Build(browser, "shadow-pool", web: true);
    var results = (await RenderProbe.WebGpu(browser, "shadow-pool",
        [("street", new { width = Width, height = Height, frames = Enumerable.Range(0, steps.Length) })]))["street"]!.AsArray();
    Check.Equal(steps.Length, results.Count);
    for (var i = 0; i < steps.Length; i++)
    {
        var result = results[i]!;
        var image = RenderProbe.Frame(result, true, "", output, $"web-{i:00}");
        Check.That(JsonNode.DeepEquals(result, lines[i]), (i, result.ToJsonString(), lines[i].ToJsonString()));
        // Software rasterizers round isolated texels at shadow edges differently.
        var strays = image.CountPixelsDifferingBy(frames[i], 4);
        webWorst = Math.Max(webWorst, strays);
        Check.That(strays <= Width * Height / 100, ("native vs web", i, steps[i].Name, strays));
    }
    Console.WriteLine($"{steps.Length} steps passed. Faces and redraws: " +
        string.Join(", ", lines.Select(l => $"{l["faces"]}/{l["redraws"]}")));
    Console.WriteLine($"At most {seekWorst} pixels differ by more than 1/255 from a fresh seek and {webWorst} by more than 4/255 in the browser. " +
        $"The opened wall changes {gained} pixels.");
});
