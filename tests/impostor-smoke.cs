// Draw leafy trees as meshes and as baked impostors from the same eyes: front lit, back lit, from above, under snow, at
// night and in the wind with temporal anti-aliasing. Compare their outlines, colors, shadows and motion, on the desktop
// and in the browser. Then check how much light two sheets reflect and pass on, and that the crowns of a hedge grow into
// each other rather than cut each other along straight lines, and that no puddles stand on them. Gusts must lighten the cards that ask for it.
// Usage: dotnet run tests/impostor-smoke.cs -- [--out NEW_DIRECTORY]
// CI scenes: Compare trees with their impostors and measure light through thin sheets on both backends
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

string[] modes = ["empty", "mesh", "impostor"];
string[] woods = ["wood-mesh", "wood-simple", "wood-card", "wood-simple-early", "wood-card-early"];
string[] views = ["front", "back", "above", "snow", "night", "sway"];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "impostor-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-impostor-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "impostor", web: false);
    RenderProbe.Build(browser, "impostor", web: true);
    var lines = ByMode(modes, RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromMinutes(3), modes)));
    // A wood of 2,400 trees. Times vary between machines, so only the triangles are checked.
    var wood = ByMode(woods, RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromMinutes(3), woods))).ToDictionary(m => m.Key, m => m.Value[0]);
    var stands = new Dictionary<string, Rgb>();
    foreach (var (mode, report) in wood)
    {
        Console.WriteLine($"desktop {mode}: {Triangles(report)} triangles, {(double)report["ms"]!:0.0} ms on {report["driver"]}");
        stands[mode] = RenderProbe.Frame(report, false, Path.Combine(native, $"{mode}.png"), output, mode);
    }
    // With the camera depth drawn first, a tree behind another one costs no light. That must not change the picture.
    foreach (var mode in (string[])["wood-simple", "wood-card"])
    {
        int changed = stands[mode].CountPixelsDifferingBy(stands[mode + "-early"], 0);
        Check.That(changed == 0, (mode, "drawing the depth first changed the picture", changed));
    }
    Check.That((int)wood["wood-simple-early"]["compares"]! > 0, "the leaves behind the depth pass still write depth");
    Check.That(Triangles(wood["wood-card"]) * 10 < Triangles(wood["wood-simple"]), "expected a tenth of the simplest meshes' triangles");
    Moves(lines["mesh"][10]["motion"]!.AsArray(), lines["impostor"][10]["motion"]!.AsArray());
    Verify(lines, false);
    var pages = await RenderProbe.WebGpu(browser, "impostor", [("all", new { modes })]);
    Verify(modes.ToDictionary(m => m, m => pages["all"]![m]!.AsArray().Select(r => r!).ToArray()), true);

    void Verify(Dictionary<string, JsonNode[]> results, bool web)
    {
        var host = web ? "browser" : "desktop";
        var shots = results.ToDictionary(r => r.Key, r => r.Value.Select((report, i) =>
            RenderProbe.Frame(report, web, Path.Combine(native, $"{r.Key}-{i}.png"), output, $"{host}-{r.Key}-{i}")).ToArray());
        for (int i = 0; i < 11; i++)
        {
            var (empty, mesh, card) = (shots["empty"][i], shots["mesh"][i], shots["impostor"][i]);
            var view = views[Math.Min(i, 5)];
            int either = 0, both = 0;
            var sums = new double[6];
            for (int y = 0; y < mesh.Height; y++)
                for (int x = 0; x < mesh.Width; x++)
                {
                    var (a, b) = (mesh.Pixel(x, y), card.Pixel(x, y));
                    bool one = Differs(a, empty.Pixel(x, y)), two = Differs(b, empty.Pixel(x, y));
                    if (one || two) either++;
                    if (!one || !two) continue;
                    both++;
                    (sums[0], sums[1], sums[2]) = (sums[0] + a.R, sums[1] + a.G, sums[2] + a.B);
                    (sums[3], sums[4], sums[5]) = (sums[3] + b.R, sums[4] + b.G, sums[5] + b.B);
                }
            Check.That(both > 2500, (host, view, "expected trees in view", both));
            double overlap = (double)both / either, worst = Enumerable.Range(0, 3).Max(c => Math.Abs(sums[c] - sums[c + 3])) / both;
            if (i < 6) Console.WriteLine($"{host} {view}: outlines overlap {overlap:P0}, mean color differs by {worst:0.0} of 255");
            Check.That(overlap > .75, (host, view, "the outlines differ", overlap));
            Check.That(worst < 10, (host, view, "the colors differ", worst));

            // Trees and their shadows.
            static bool Differs((byte R, byte G, byte B) p, (byte R, byte G, byte B) q) =>
                Math.Abs(p.R - q.R) + Math.Abs(p.G - q.G) + Math.Abs(p.B - q.B) > 24;
        }
        // Each pixel of the hedge shows a red tree or a blue one. Where crowns grow into each other the colors mix, and flat
        // cards would show only the nearer tree. Blocks of 24 pixels must mix them like the meshes do.
        int blocks = 0;
        double mix = 0;
        for (int top = 0; top + 24 <= 168; top += 24)
            for (int left = 0; left + 24 <= 480; left += 24)
            {
                var (meshSeen, meshRed) = Reds(shots["mesh"][13], left, top);
                var (cardSeen, cardRed) = Reds(shots["impostor"][13], left, top);
                if (Math.Min(meshSeen, cardSeen) <= 300) continue;
                blocks++;
                mix += Math.Abs((double)meshRed / meshSeen - (double)cardRed / cardSeen);
            }
        Console.WriteLine($"{host} hedge: the share of each tree in {blocks} blocks differs by {mix / blocks:P1}");
        Check.That(blocks > 40 && mix / blocks < .07, (host, "the crowns cut each other", blocks, mix / blocks));
        foreach (var mode in (string[])["mesh", "impostor"])
        {
            int changed = shots[mode][13].CountPixelsDifferingBy(shots[mode][17], 0);
            Console.WriteLine($"{host} {mode} hedge: {changed} pixels change when its depth is drawn first");
            Check.That(changed == 0, (host, mode, "drawing the depth first changed the hedge", changed));
        }
        // An averaged normal can look as level as the ground, but water does not stand on a crown. The leaves of this mesh have
        // no surface function that says so, which shows that the puddles are there.
        int pools = shots["impostor"][15].CountPixelsDifferingBy(shots["impostor"][16], 0), leaves = shots["mesh"][15].CountPixelsDifferingBy(shots["mesh"][16], 8);
        Console.WriteLine($"{host} puddles: {pools} pixels of the impostors change and {leaves} of the meshes");
        Check.That(pools == 0 && leaves > 100, (host, "puddles on impostors", pools, leaves));
        // A gust lightens the cards in its way as WindField.Gust says.
        int apart = shots["impostor"][18].CountPixelsDifferingBy(shots["impostor"][19], 2), lit = shots["impostor"][18].CountPixelsDifferingBy(shots["impostor"][20], 6);
        Console.WriteLine($"{host} gusts: {lit} pixels change with the wind, {apart} differ from the same light in C#");
        Check.That(apart < 40 && lit > 2000, (host, "gusts light the cards wrongly", apart, lit));
        // Snow lies on the leaves, unless the bake says that it slides off.
        int[] white = [White(3), White(21)];
        Console.WriteLine($"{host} snow: {white[0]} white pixels on the leaves, {white[1]} on leaves that hold none");
        Check.That(white[0] > 500 && white[1] * 20 < white[0], (host, "the share of the snow", white[0], white[1]));
        int White(int shot)
        {
            int count = 0;
            for (int y = 0; y < shots["empty"][3].Height; y++)
                for (int x = 0; x < shots["empty"][3].Width; x++)
                {
                    var p = shots["impostor"][shot].Pixel(x, y);
                    if (p != shots["empty"][3].Pixel(x, y) && Math.Min(p.R, Math.Min(p.G, p.B)) > 130 && y < 100) count++;
                }
            return count;
        }
        // Without its highlight a glossy card against the sun loses white light, as much of each color.
        double[] lost = [0, 0, 0];
        int dull = 0;
        for (int y = 0; y < shots["empty"][1].Height; y++)
            for (int x = 0; x < shots["empty"][1].Width; x++)
            {
                if (shots["impostor"][22].Pixel(x, y) == shots["empty"][1].Pixel(x, y) || shots["impostor"][23].Pixel(x, y) == shots["empty"][1].Pixel(x, y)) continue;
                var (shiny, plain) = (Light(shots["impostor"][22].Pixel(x, y)), Light(shots["impostor"][23].Pixel(x, y)));
                for (int c = 0; c < 3; c++) lost[c] += shiny[c] - plain[c];
                dull++;
            }
        Console.WriteLine($"{host} highlight: cards without it are darker by {lost[0] / dull:0.0000}, {lost[1] / dull:0.0000} and {lost[2] / dull:0.0000}");
        Check.That(dull > 2500 && lost.Min() / dull > .003 && lost.Max() < 2 * lost.Min(), (host, "the share of the highlight", dull, lost[0] / dull, lost[2] / dull));
        // Fog before the hedge ends at its leaves, in the camera depth too. With the depth of the sky it hides them.
        double[] dim = [Contrast("mesh"), Contrast("impostor")];
        Console.WriteLine($"{host} fog: the hedge stands out by {dim[0]:0.0} as meshes and {dim[1]:0.0} as impostors");
        Check.That(dim[0] > 10 && Math.Abs(dim[0] - dim[1]) < .1 * dim[0], (host, "fog misses the cards", dim[0], dim[1]));
        // How far the hedge is from the fogged sky, over the pixels that it covers without fog.
        double Contrast(string mode)
        {
            double sum = 0;
            int seen = 0;
            for (int y = 0; y < 168; y++)
                for (int x = 0; x < 480; x++)
                {
                    if (shots[mode][13].Pixel(x, y) == shots["empty"][13].Pixel(x, y)) continue;
                    var (p, q) = (shots[mode][14].Pixel(x, y), shots["empty"][14].Pixel(x, y));
                    seen++;
                    sum += (Math.Abs(p.R - q.R) + Math.Abs(p.G - q.G) + Math.Abs(p.B - q.B)) / 3.0;
                }
            return sum / seen;
        }
        (int Seen, int Red) Reds(Rgb shot, int left, int top)
        {
            int seen = 0, red = 0;
            for (int y = top; y < top + 24; y++)
                for (int x = left; x < left + 24; x++)
                {
                    var p = shot.Pixel(x, y);
                    if (p == shots["empty"][13].Pixel(x, y) || Math.Abs(p.R - p.B) <= 30) continue;
                    seen++;
                    if (p.R > p.B) red++;
                }
            return (seen, red);
        }

        var sheets = (Front: shots["mesh"][11], Back: shots["mesh"][12]);
        var full = Light(sheets.Front.Pixel(100, 100));
        var dark = Light(sheets.Back.Pixel(100, 100));
        var reflected = Light(sheets.Front.Pixel(380, 100));
        var passed = Light(sheets.Back.Pixel(380, 100));
        double[] share = [.6, .3, 0];
        // Ambient light also arrives from both sides.
        for (int c = 0; c < 3; c++)
        {
            double sun = full[c] - dark[c], ambient = dark[c] * (1 + share[c]);
            Check.That(Math.Abs((reflected[c] - ambient) / sun - 1) < .05, (host, c, "a thin sheet reflects less", (reflected[c] - ambient) / sun));
            Check.That(Math.Abs((passed[c] - ambient) / sun - share[c]) < .05, (host, c, "a thin sheet passes the wrong share", (passed[c] - ambient) / sun));
        }
    }

    static Dictionary<string, JsonNode[]> ByMode(string[] modes, JsonNode[] lines) =>
        modes.Zip(lines.Chunk(lines.Length / modes.Length)).ToDictionary(m => m.First, m => m.Second);

    static int Triangles(JsonNode report) => (int)report["passes"]!["color"]!["triangles"]!;

    static double[] Light((byte R, byte G, byte B) p) => [Linear(p.R), Linear(p.G), Linear(p.B)];
    static double Linear(byte v) => v <= 10 ? v / 255.0 / 12.92 : Math.Pow((v / 255.0 + .055) / 1.055, 2.4);

    // The camera moves sideways, so nearer pixels move further. Where both show a surface at the same depth, they agree.
    static void Moves(JsonArray mesh, JsonArray card)
    {
        int near = 0;
        double error = 0, moved = 0;
        foreach (var (a, b) in mesh.Zip(card))
        {
            if (Math.Abs((float)a![2]! - (float)b![2]!) > .002f || (float)a[2]! >= 1) continue;
            near++;
            error += Math.Abs((float)a[0]! - (float)b[0]!) * 240;
            moved += Math.Abs((float)a[0]!) * 240;
        }
        Console.WriteLine($"desktop motion: {moved / near:0.00} pixels, differs by {error / near:0.000}");
        Check.That(near > 5000 && moved / near > .5 && error / near < .05, (near, moved / near, error / near));
    }
});
