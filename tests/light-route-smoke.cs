// Walk the Gaslight route past hundreds of lamps and compare clustered shading with an uncapped sum.
//
// Each frame draws the sample's 888 lamps over a bare floor on the desktop and in the browser. Floor pixels are checked
// against a reference that adds every lamp, with no clusters. The report lists visible lights, cluster
// work, light data, shadow faces and overflow. A last frame overflows the light texture on purpose.
// Pass --hardware on a machine with a GPU to use its Vulkan or Metal device and WebGPU adapter.
// Usage: dotnet run tests/light-route-smoke.cs -- [--out NEW_DIRECTORY] [--hardware]
// CI scenes: Walk the Gaslight route past hundreds of lamps and compare with an uncapped sum
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 320, Height = 180;
// The walk (0–600), the crane (600–900) and the high view (900–1200). -1 is the overflow frame.
int[] ticks = [0, 150, 300, 450, 600, 750, 900, 1050, 1200, -1];
const int Step = 5; // Probe every fifth pixel in both directions.
const int Tolerance = 3;
string[] sources = ["samples/Gaslight/Street.cs"];

return await Check.Run(async () =>
{
    string? output = null;
    var hardware = false;
    for (var i = 0; i < args.Length; i++)
        if (args[i] == "--out" && i + 1 < args.Length)
        {
            output = Path.GetFullPath(args[++i]);
            Check.That(!Directory.Exists(output), $"{output} already exists");
            Directory.CreateDirectory(output);
        }
        else if (args[i] == "--hardware")
            hardware = true;
        else
            Check.That(false, "usage: light-route-smoke.cs [--out NEW_DIRECTORY] [--hardware]");
    using var scratch = new RenderProbe.Scratch("mantis-light-route-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    if (!hardware && string.IsNullOrEmpty(Environment.GetEnvironmentVariable("VK_DRIVER_FILES"))
        && Directory.Exists("/usr/share/vulkan/icd.d")
        && Directory.EnumerateFiles("/usr/share/vulkan/icd.d", "lvp_icd*.json").Order().FirstOrDefault() is { } icd)
        Environment.SetEnvironmentVariable("VK_DRIVER_FILES", icd);
    RenderProbe.Build(native, "light-route", web: false, sources: sources);
    var text = RenderProbe.Native(native, TimeSpan.FromSeconds(600), [$"{Width}", $"{Height}", .. ticks.Select(t => t.ToString())]);
    var polls = RenderProbe.Lines(text);
    var nativeTimes = Times(polls);
    var stats = polls.Where(p => p["late"] is null).ToArray();
    RenderProbe.Build(browser, "light-route", web: true, sources: sources);
    var result = (await RenderProbe.WebGpu(browser, "light-route", [("route", new { width = Width, height = Height, ticks })],
        hardware ? ["--enable-unsafe-webgpu"] : RenderProbe.SoftwareWebGpu))["route"]!;
    if (output is not null)
        File.WriteAllText(Path.Combine(output, "native.jsonl"), text);
    var rows = new List<JsonObject>();
    var webFrames = result["frames"]!.AsArray();
    Check.Equal(stats.Length, webFrames.Count);
    var webTimes = Times([.. webFrames.Concat(result["late"]!.AsArray()).Select(f => f!)]);
    for (var i = 0; i < stats.Length; i++)
    {
        var (nativeFrame, webFrame) = (stats[i], webFrames[i]!);
        var tick = (int)nativeFrame["tick"]!;
        Check.Equal(tick, (int)webFrame["tick"]!);
        var lights = webFrame["lights"]!;
        foreach (var key in new[] { "count", "visible", "overflow" })
            Check.That((int)lights[key]! == (int)nativeFrame[key]!, (tick, key, (int)lights[key]!, (int)nativeFrame[key]!));
        // .NET and WebAssembly round logarithms and arc cosines differently, so a few boundary
        // clusters can list a light on one host only. Both lists stay conservative.
        int webAssignments = (int)lights["assignments"]!, nativeAssignments = (int)nativeFrame["assignments"]!;
        Check.That(Math.Abs(webAssignments - nativeAssignments) <= nativeAssignments / 100, (tick, webAssignments, nativeAssignments));
        Check.That((int)webFrame["faces"]! == (int)nativeFrame["faces"]!, (tick, (int)webFrame["faces"]!, (int)nativeFrame["faces"]!));
        var sdlPng = File.ReadAllBytes(Path.Combine(native, $"{i}.png"));
        var webPng = Convert.FromBase64String((string)webFrame["png"]!);
        var images = new Dictionary<string, Rgb> { ["sdl"] = Rgb.FromPng(sdlPng), ["web"] = Rgb.FromPng(webPng) };
        if (output is not null)
        {
            File.WriteAllBytes(Path.Combine(output, $"sdl-{tick}.png"), sdlPng);
            File.WriteAllBytes(Path.Combine(output, $"web-{tick}.png"), webPng);
        }
        var (worst, probes, misses, parity) = Verify(images, nativeFrame);
        // Near the horizon one pixel spans meters of floor, and the rasterizers interpolate
        // the far end of a tile slightly differently. Allow a few such pixels per frame.
        // Lavapipe and SwiftShader also resolve the depth of a tile's side against its neighbor's top
        // differently at seams, so slivers at seams are left out like the floor probes leave them out.
        var seam = Seams(nativeFrame);
        var (sdl, web) = (images["sdl"], images["web"]);
        var stray = 0;
        for (var p = 0; p < Width * Height; p++)
            if (!seam[p] && Enumerable.Range(0, 3).Max(c => Math.Abs(sdl.Pixels[p * 3 + c] - web.Pixels[p * 3 + c])) > 2)
                stray++;
        Check.That(parity <= Tolerance && stray <= Width * Height / 200, ("desktop vs browser", tick, parity, stray));
        if (tick == -1)
        {
            // Truncated cluster lists drop light. The reference must notice.
            Check.That((int)nativeFrame["overflow"]! > 0 && (long)nativeFrame["bytes"]! <= 2048 * 256 * 16, nativeFrame.ToJsonString());
            Check.That(misses.Count > 0, "Overflow went unnoticed");
        }
        else
        {
            Check.That((int)nativeFrame["count"]! == 888 && (int)nativeFrame["overflow"]! == 0, nativeFrame.ToJsonString());
            // Each of the four gate lanterns takes six faces while its light reaches the view.
            int lanterns = LanternsInView(nativeFrame);
            Check.That(lanterns > 0 && (int)nativeFrame["faces"]! == 6 * lanterns, (tick, lanterns, (int)nativeFrame["faces"]!));
            Check.That(probes > 500, (tick, probes));
            Check.That(misses.Count == 0, (tick, misses.Count, string.Join("; ", misses.Take(5))));
        }
        rows.Add(new JsonObject
        {
            ["tick"] = tick, ["visible"] = (int)nativeFrame["visible"]!, ["assignments"] = nativeAssignments,
            ["peak"] = nativeFrame["peak"]!.DeepClone(), ["overflow"] = (int)nativeFrame["overflow"]!, ["bytes"] = nativeFrame["bytes"]!.DeepClone(),
            ["faces"] = (int)nativeFrame["faces"]!, ["redraws"] = (int)nativeFrame["redraws"]!, ["webRedraws"] = (int)webFrame["redraws"]!,
            ["sdlBuildMs"] = Math.Round((double)nativeFrame["buildMs"]!, 3),
            ["webBuildMs"] = Math.Round((double)lights["buildMs"]!, 3), ["webSubmissionMs"] = Math.Round((double)webFrame["submissionMs"]!, 2),
            ["sdlSubmissionMs"] = Math.Round((double)nativeFrame["submissionMs"]!, 2),
            ["sdlWaitMs"] = Math.Round((double)nativeFrame["waitMs"]!, 2), ["probes"] = probes, ["worst"] = worst, ["parity"] = parity, ["stray"] = stray,
            ["desktopGpu"] = Gpu(nativeFrame, nativeTimes), ["browserGpu"] = Gpu(webFrame, webTimes),
        });
    }
    var route = rows.Where(r => (int)r["tick"]! >= 0).ToArray();
    Check.That(route.Max(r => (int)r["visible"]!) >= 600, route.Max(r => (int)r["visible"]!));
    Check.That(route.Min(r => (int)r["visible"]!) >= 200, route.Min(r => (int)r["visible"]!));
    int desktopSamples = rows.Count(r => r["desktopGpu"]!["ms"] is JsonObject ms && ms.Any(p => p.Value != null));
    int browserSamples = rows.Count(r => r["browserGpu"]!["ms"] is JsonObject ms && ms.Any(p => p.Value != null));
    var report = new JsonObject
    {
        ["sdl"] = stats[0]["driver"]!.DeepClone(), ["web"] = result["renderer"]!.DeepClone(), ["width"] = Width, ["height"] = Height,
        ["frames"] = new JsonArray([.. rows]),
        ["desktopGpuSamples"] = desktopSamples, ["browserGpuSamples"] = browserSamples,
    };
    if (output is not null)
        File.WriteAllText(Path.Combine(output, "route.json"), report.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
    Console.WriteLine(report.ToJsonString());
    var last = rows[^1];
    Console.Error.WriteLine($"{route.Length} route frames with up to {route.Max(r => (int)r["visible"]!)} visible lamps, "
        + $"{route.Sum(r => (int)r["probes"]!)} floor probes within {route.Max(r => (int)r["worst"]!)}/255 "
        + $"of the uncapped sum, desktop and browser within {rows.Max(r => (int)r["parity"]!)}/255; the overflow frame "
        + $"dropped {last["overflow"]} light-cluster pairs and missed {last["worst"]}/255. "
        + $"GPU samples on desktop {desktopSamples}/{rows.Count}, browser {browserSamples}/{rows.Count}.");
});

// A result belongs to the submitting draw, even when it arrives several camera positions later.
static Dictionary<long, JsonNode> Times(JsonNode[] polls)
{
    var times = new Dictionary<long, JsonNode>();
    foreach (var poll in polls)
        if (poll["gpuSourceFrame"] is { } source)
            times.TryAdd((long)source, poll);
    return times;
}

// What a host measured of one of its own frames. Each host reads its own clock.
static JsonObject Gpu(JsonNode frame, Dictionary<long, JsonNode> times)
{
    times.TryGetValue((long)frame["frame"]!, out var measured);
    if (measured != null) Check.Equal((int)frame["tick"]!, (int)measured["gpuSourceTick"]!);
    string status = measured != null ? "timestamps" : (string)frame["gpuStatus"]!;
    if (measured == null && status == "timestamps") status = "pending";
    return new JsonObject
    {
        ["frame"] = frame["frame"]!.DeepClone(), ["status"] = status, ["planMask"] = measured?["gpuPlanMask"]?.DeepClone(),
        ["readAtFrame"] = measured?["frame"]?.DeepClone(), ["tickNs"] = measured?["gpuTickNs"]?.DeepClone(),
        ["stageMask"] = measured?["gpuStageMask"]?.DeepClone(), ["ms"] = measured?["gpuMs"]?.DeepClone()
    };
}

static double[] Transform(double[] point, double[] m) =>
    [.. Enumerable.Range(0, 4).Select(j => Enumerable.Range(0, 4).Sum(i => point[i] * m[4 * i + j]))];

static double Modulo(double a, double b) => ((a % b) + b) % b;

static double[] Numbers(JsonNode node) => [.. node.AsArray().Select(v => (double)v!)];

// Pixel centers whose rays reach the tiled floor, with their world points.
static IEnumerable<((int X, int Y) Pixel, double[] Point)> FloorPoints(JsonNode frame)
{
    var (eye, inverse) = (Numbers(frame["eye"]!), Numbers(frame["inverse"]!));
    for (var py = Step / 2; py < Height; py += Step)
        for (var px = Step / 2; px < Width; px += Step)
        {
            double nx = 2 * (px + .5) / Width - 1, ny = 1 - 2 * (py + .5) / Height;
            var far = Transform([nx, ny, 1, 1], inverse);
            double[] ray = [far[0] / far[3] - eye[0], far[1] / far[3] - eye[1], far[2] / far[3] - eye[2]];
            if (ray[1] >= -1e-6)
                continue;
            var t = -eye[1] / ray[1];
            double[] point = [eye[0] + t * ray[0], eye[1] + t * ray[1], eye[2] + t * ray[2]];
            // Inside the fixture's tiled floor and within 120 m of the eye.
            var inside = Math.Abs(point[0]) <= 56 && -156 <= point[2] && point[2] <= 38;
            // Tile seams at multiples of 4 m can show a sliver of a tile's side.
            inside = inside && new[] { point[0], point[2] }.All(c => .2 < Modulo(c, 4) && Modulo(c, 4) < 3.8);
            if (inside && Math.Sqrt(point.Zip(eye, (p, e) => (p - e) * (p - e)).Sum()) <= 120)
                yield return ((px, py), point);
        }
}

static int LanternsInView(JsonNode frame)
{
    var m = frame["inverse"]!.AsArray().Select(v => (float)v!).ToArray();
    Matrix4x4.Invert(new(m[0], m[1], m[2], m[3], m[4], m[5], m[6], m[7], m[8], m[9], m[10], m[11], m[12], m[13], m[14], m[15]), out var vp);
    Vector4 x = new(vp.M11, vp.M21, vp.M31, vp.M41), y = new(vp.M12, vp.M22, vp.M32, vp.M42);
    Vector4 z = new(vp.M13, vp.M23, vp.M33, vp.M43), w = new(vp.M14, vp.M24, vp.M34, vp.M44);
    return frame["lights"]!.AsArray().Take(4).Count(l => new[] { w + x, w - x, w + y, w - y, z, w - z }.All(plane =>
        Vector4.Dot(plane, new((float)l![0]!, (float)l[1]!, (float)l[2]!, 1)) >= -(float)l[3]! * new Vector3(plane.X, plane.Y, plane.Z).Length()));
}

// Pixels whose footprint on the floor crosses a tile seam, where a sliver of a tile's side can show.
static bool[] Seams(JsonNode frame)
{
    var (eye, inverse) = (Numbers(frame["eye"]!), Numbers(frame["inverse"]!));
    // Intersect the rays through pixel corners with the floor.
    var cells = new (double X, double Z)[(Width + 1) * (Height + 1)];
    for (var ys = 0; ys <= Height; ys++)
        for (var xs = 0; xs <= Width; xs++)
        {
            var far = Transform([2.0 * xs / Width - 1, 1 - 2.0 * ys / Height, 1, 1], inverse);
            double[] ray = [far[0] / far[3] - eye[0], far[1] / far[3] - eye[1], far[2] / far[3] - eye[2]];
            // Rays above the horizon share one cell, so the horizon itself counts as a seam.
            cells[ys * (Width + 1) + xs] = ray[1] < -1e-6
                ? (Math.Floor((eye[0] - eye[1] / ray[1] * ray[0]) / 4), Math.Floor((eye[2] - eye[1] / ray[1] * ray[2]) / 4))
                : (1e9, 1e9);
        }
    var seams = new bool[Width * Height];
    for (var y = 0; y < Height; y++)
        for (var x = 0; x < Width; x++)
        {
            var corner = cells[y * (Width + 1) + x];
            seams[y * Width + x] = cells[(y + 1) * (Width + 1) + x] != corner || cells[y * (Width + 1) + x + 1] != corner
                || cells[(y + 1) * (Width + 1) + x + 1] != corner;
        }
    return seams;
}

static (int Worst, int Probes, List<string> Misses, int Parity) Verify(Dictionary<string, Rgb> images, JsonNode frame)
{
    var reference = new Reference(frame["lights"]!.AsArray().Select(l => Numbers(l!)).ToList(), Numbers(frame["moon"]!));
    var eye = Numbers(frame["eye"]!);
    var (worst, probes, parity) = (0, 0, 0);
    var misses = new List<string>();
    foreach (var (xy, point) in FloorPoints(frame))
    {
        var target = reference.Pixel(point, eye);
        probes++;
        var (s, w) = (images["sdl"].Pixel(xy.X, xy.Y), images["web"].Pixel(xy.X, xy.Y));
        parity = Math.Max(parity, Math.Max(Math.Max(Math.Abs(s.R - w.R), Math.Abs(s.G - w.G)), Math.Abs(s.B - w.B)));
        foreach (var (name, image) in images)
        {
            var (r, g, b) = image.Pixel(xy.X, xy.Y);
            var error = Math.Max(Math.Max(Math.Abs(r - target[0]), Math.Abs(g - target[1])), Math.Abs(b - target[2]));
            worst = Math.Max(worst, error);
            if (error > Tolerance)
                misses.Add($"{name} {xy} {(r, g, b)} [{string.Join(",", target)}]");
        }
    }
    return (worst, probes, misses, parity);
}

/// <summary>Sum every lamp at a floor point. Lamps are bucketed by floor cell only for speed.</summary>
sealed class Reference
{
    private readonly double[] _moon;
    private readonly List<double[]> _wide = [];
    private readonly Dictionary<(int, int), List<double[]>> _cells = [];

    public Reference(List<double[]> lights, double[] moon)
    {
        _moon = moon;
        foreach (var light in lights)
        {
            var (x, y, z, reach) = (light[0], light[1], light[2], light[6]);
            if ((light[3], light[4], light[5]) == (0, 0, 0) || y >= reach)
                continue;
            if (reach > 3)
            {
                _wide.Add(light);
                continue;
            }
            var key = ((int)Math.Floor(x / 3), (int)Math.Floor(z / 3));
            if (!_cells.TryGetValue(key, out var list))
                _cells[key] = list = [];
            list.Add(light);
        }
    }

    private IEnumerable<double[]> Near(double x, double z)
    {
        int cx = (int)Math.Floor(x / 3), cz = (int)Math.Floor(z / 3);
        for (var dx = -1; dx <= 1; dx++)
            for (var dz = -1; dz <= 1; dz++)
                if (_cells.TryGetValue((cx + dx, cz + dz), out var list))
                    foreach (var light in list)
                        yield return light;
        foreach (var light in _wide)
            yield return light;
    }

    public int[] Pixel(double[] point, double[] eye)
    {
        var (x, z) = (point[0], point[2]);
        double[] offset = [eye[0] - x, eye[1], eye[2] - z];
        var distance = Math.Sqrt(offset.Sum(c => c * c));
        var v = offset.Select(c => c / distance).ToArray();
        var nv = v[1];
        var sun = Math.PI * ReflectedLight(v, nv, _moon);
        var lit = .12 * .25 + sun; // ambient times the floor albedo
        double[] color = [lit, lit, lit];
        foreach (var light in Near(x, z))
        {
            var (lx, ly, lz, reach) = (light[0], light[1], light[2], light[6]);
            double dx = lx - x, dz = lz - z;
            var d2 = dx * dx + ly * ly + dz * dz;
            if (d2 >= reach * reach)
                continue;
            var d = Math.Sqrt(d2);
            var ratio = d2 / (reach * reach);
            var incoming = Math.Pow(1 - ratio * ratio, 2) / d2;
            var f = incoming * ReflectedLight(v, nv, [dx / d, ly / d, dz / d]);
            for (var c = 0; c < 3; c++)
                color[c] += light[3 + c] * f;
        }
        return [.. color.Select(EncodeLight)];
    }

    private static double ReflectedLight(double[] v, double nv, double[] l)
    {
        var ly = l[1];
        if (ly <= 0)
            return 0;
        var vl = v[0] * l[0] + v[1] * l[1] + v[2] * l[2];
        var vh = Math.Sqrt(Math.Max(0, (1 + vl) / 2));
        var fresnel = .04 + .96 * Math.Pow(1 - vh, 5);
        // The floor albedo is .25.
        return ly * ((1 - fresnel) * .25 + fresnel / (2 * (nv + ly))) / Math.PI;
    }

    private static int EncodeLight(double radiance)
    {
        var v = Math.Min(1, .65 * radiance); // exposure .65
        return (int)Math.Round(255 * (v <= .0031308 ? 12.92 * v : 1.055 * Math.Pow(v, 1 / 2.4) - .055));
    }
}
