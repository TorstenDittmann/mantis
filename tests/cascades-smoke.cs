// Check cascaded sun shadows on SDL and the web: thin casters at noon and sunset, blended cascade
// transitions, contact shadows, local shadow budgets, per-cascade counts, shimmer under motion and
// cached static casters, which must match drawing every caster every frame, and casters limited to some cascades.
// Usage: dotnet run tests/cascades-smoke.cs -- [--out NEW_DIRECTORY]
// CI weather: Compare cascaded sun shadows, shimmer, contact shadows and shadow budgets across Vulkan and the browser
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 241, Height = 161;
const int Yard = 0, Pan = 1, Contact = 2, Budget = 3, Cache = 4, Masked = 5, Retained = 6, Horizon = 7;
const int DistrictSteps = 36;
const int CacheSteps = 15;
const int Noon = 0, Sunset = 1;
// scene, sun, cascades, stable texels, contact shadows, camera step or local shadow budget
int[][] frames =
[
    [Yard, Noon, 4, 1, 0, 0], [Yard, Sunset, 4, 1, 0, 0], [Yard, Sunset, 2, 1, 0, 0], [Yard, Noon, 3, 1, 0, 0],
    .. Enumerable.Range(0, 6).Select(step => new[] { Pan, Sunset, 4, 1, 0, step }),
    .. Enumerable.Range(0, 6).Select(step => new[] { Pan, Sunset, 4, 0, 0, step }),
    [Contact, Sunset, 4, 1, 1, 0], [Contact, Sunset, 4, 1, 0, 0],
    [Budget, Noon, 4, 1, 0, 7], [Budget, Noon, 4, 1, 0, 24], [Budget, Noon, 1, 1, 0, 1],
    // The fifth field turns the static cache on, then off, over the same camera path.
    .. new[] { 1, 0 }.SelectMany(cached => Enumerable.Range(0, CacheSteps).Select(step => new[] { Cache, Sunset, 4, 1, cached, step })),
    // The yard at noon with its casters split between the near cascade and the rest, then in the near one only.
    [Masked, Noon, 4, 1, 0, 0], [Masked, Noon, 4, 1, 0, 1],
    .. new[] { 0, 1 }.SelectMany(gpu => Enumerable.Range(0, DistrictSteps)
        .Select(step => new[] { Retained, Noon, step == 16 ? 0 : 4, 1, gpu, step })),
    .. new[] { 12, 85, -12 }.SelectMany(height => new[] { 0, 1 }
        .Select(on => new[] { Contact, Sunset, 4, 1, on, height })),
    .. Enumerable.Range(0, 12).Select(step => new[] { Horizon, Sunset, 4, 1, 0, step }),
];
var firstCache = Array.FindIndex(frames, f => f.SequenceEqual([Cache, Sunset, 4, 1, 1, 0]));
(double[] Center, double[] Size)[] casters =
[
    ([-1.2, 1.5, 7], [.06, 3, .06]), ([1, 1.5, 3], [.06, 3, .06]), ([-2, 1.5, -8], [.06, 3, .06]),
    ([2, 1.5, -16], [.06, 3, .06]), ([-.5, 1.2, 5.5], [1.6, .8, .03]), ([-4, 2, -28], [.4, 4, .4]),
];
const double Softness = .04, Transition = .15, Exposure = .65;
(double X, double Z)[] disk = [.. new[] { 1, 2, 3 }.SelectMany(r => Enumerable.Range(0, 16)
    .Select(k => (r / 3.0 * Math.Cos(2 * Math.PI * k / 16), r / 3.0 * Math.Sin(2 * Math.PI * k / 16))))];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "cascades-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-cascades-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "cascades", web: false);
    var sdl = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(300),
        [$"{Width}", $"{Height}", .. frames.Select(f => string.Join(",", f))]));
    Verify(native, sdl, output, native: true);
    RenderProbe.Build(browser, "cascades", web: true);
    var web = (await RenderProbe.WebGpu(browser, "cascades", [("yard", new { width = Width, height = Height, frames })]))["yard"]!
        .AsArray().Select(r => r!).ToArray();
    Verify(native, web, output, native: false);
    // The browser runs the same renderer, so its counters match the desktop's frame by frame.
    for (var n = 0; n < sdl.Length; n++)
    {
        foreach (var key in new[] { "cascades", "bypassed", "copyBytes", "faces", "dropped", "targets", "bytes", "releases", "depth" })
        {
            // The browser does not read back indirect instance counts.
            if (key == "cascades" && frames[n][0] == Retained) continue;
            Check.That(JsonNode.DeepEquals(sdl[n][key], web[n][key]), ("counters", n, key, sdl[n][key]?.ToJsonString(), web[n][key]?.ToJsonString()));
        }
        foreach (var key in new[] { "reused", "indirect", "scratch", "candidates", "layered", "moving" })
            Check.That(JsonNode.DeepEquals(sdl[n][key], web[n][key]), (n, key));
        // One depth atlas per cascade set and a depth target with contact shadows stay live.
        Check.That((int)web[n]["live"]! >= 1, ("live depth textures", n, (int)web[n]["live"]!));
    }
    Console.WriteLine($"web counters match SDL in all {web.Length} frames; target releases {web[^1]["releases"]}");
});

static double[] Normalize(double[] v)
{
    var n = Math.Sqrt(v.Sum(c => c * c));
    return [.. v.Select(c => c / n)];
}

static double[] Cross(double[] a, double[] b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];

static double Dot(double[] a, double[] b) => a.Zip(b, (x, y) => x * y).Sum();

static double[] Sun(int kind) => Normalize(kind == Noon ? [.25, 1, .15] : [-.8, .2, .3]);

static (double[] Eye, double[] Target, double[] Up) Camera(int scene, int step)
{
    if (scene == Pan)
    {
        var pixel = 2 * 8 * Math.Tan(Math.PI / 6) / Height;
        return ([step * pixel, 8, 0], [step * pixel, 7, 0], [0, 0, -1]);
    }
    return ([0, 3, 10], [0, 0, 5], [0, 1, 0]);
}

// World point on the floor under the center of pixel (i, j), or null.
static double[]? FloorPoint(int scene, int step, int i, int j)
{
    var (eye, target, up) = Camera(scene, step);
    var z = Normalize([.. eye.Zip(target, (e, t) => e - t)]);
    var x = Normalize(Cross(up, z));
    var y = Cross(z, x);
    var ys = 1 / Math.Tan(Math.PI / 6);
    var xs = ys / ((double)Width / Height);
    double nx = (i + .5) / Width * 2 - 1, ny = 1 - (j + .5) / Height * 2;
    double[] view = [nx / xs, ny / ys, -1];
    double[] ray = [.. Enumerable.Range(0, 3).Select(k => x[k] * view[0] + y[k] * view[1] + z[k] * view[2])];
    if (ray[1] >= -1e-6)
        return null;
    var t = -eye[1] / ray[1];
    double[] p = [.. eye.Zip(ray, (e, r) => e + t * r)];
    return -29 < p[0] && p[0] < 29 && -60 < p[2] && p[2] < 24 ? p : null;
}

bool Blocked(double[] p, double[] l)
{
    foreach (var (center, size) in casters)
    {
        double near = 0, far = 1e9;
        var missed = false;
        for (var k = 0; k < 3 && !missed; k++)
        {
            double lo = center[k] - size[k] / 2, hi = center[k] + size[k] / 2;
            if (Math.Abs(l[k]) < 1e-9)
            {
                missed = !(lo <= p[k] && p[k] <= hi);
                continue;
            }
            double a = (lo - p[k]) / l[k], b = (hi - p[k]) / l[k];
            (near, far) = (Math.Max(near, Math.Min(a, b)), Math.Min(far, Math.Max(a, b)));
        }
        if (!missed && near <= far)
            return true;
    }
    return false;
}

static int Encode(double radiance)
{
    var v = Math.Min(1, Exposure * radiance);
    return (int)Math.Round(255 * (v <= .0031308 ? 12.92 * v : 1.055 * Math.Pow(v, 1 / 2.4) - .055));
}

// The .25 stone dielectric at roughness 1 under the sun, matching directBrdf.
static int FloorValue(double[] p, double[] eye, double[] l, bool lit)
{
    var v = Normalize([.. eye.Zip(p, (e, c) => e - c)]);
    var h = Normalize([.. v.Zip(l, (a, b) => a + b)]);
    double nl = Math.Max(0, l[1]), nv = Math.Max(0, v[1]), vh = Math.Max(0, Dot(v, h));
    var fresnel = .04 + .96 * Math.Pow(1 - vh, 5);
    var direct = lit ? Math.PI * nl * ((1 - fresnel) * .25 / Math.PI + fresnel / Math.PI * .5 / (nl + nv)) : 0;
    return Encode(.12 * .25 + direct);
}

static double DepthOf(double[] p, int scene, int step)
{
    var (eye, target, _) = Camera(scene, step);
    var forward = Normalize([.. target.Zip(eye, (t, e) => t - e)]);
    return Dot([.. p.Zip(eye, (a, b) => a - b)], forward);
}

// Compare floor pixels with certain lit or shadowed classifications. Return per-cascade counts.
(int[] Checked, int Worst) CheckYard(Rgb image, int[] frame, double[] fars, double[] texels)
{
    var (scene, kind, step) = (frame[0], frame[1], frame[5]);
    var (l, eye) = (Sun(kind), Camera(scene, step).Eye);
    var count = new int[fars.Length];
    var worst = 0;
    var last = fars[^1];
    var fade = last - (last - (fars.Length > 1 ? fars[^2] : 1)) * Transition;
    for (var j = 0; j < Height; j += 2)
        for (var i = 0; i < Width; i += 2)
        {
            var p = FloorPoint(scene, step, i, j);
            var q = FloorPoint(scene, step, i + 1, j);
            if (p is null || q is null)
                continue;
            var depth = DepthOf(p, scene, step);
            if (depth >= fade)
                continue;
            var c = Array.FindIndex(fars, far => depth <= far);
            var footprint = Math.Sqrt(p.Zip(q, (a, b) => (a - b) * (a - b)).Sum());
            // Cover penumbra, normal offset, two texels of the coarser blended cascade and the pixel.
            var texel = texels[Math.Min(c + 1, fars.Length - 1)];
            var margin = Softness + 3 * texel + 1.5 * footprint;
            var shadowed = Blocked(p, l);
            // Thin shadows are narrower than the margin, so search the whole disk.
            if (disk.Any(d => Blocked([p[0] + d.X * margin, p[1], p[2] + d.Z * margin], l) != shadowed))
                continue;
            var (r, g, b) = image.Pixel(i, j);
            var target = FloorValue(p, eye, l, !shadowed);
            var error = Math.Max(Math.Max(Math.Abs(r - target), Math.Abs(g - target)), Math.Abs(b - target));
            Check.That(error <= 3, ("pixel", string.Join(",", frame), (i, j), string.Join(",", p), shadowed, (r, g, b), target));
            worst = Math.Max(worst, error);
            count[c]++;
        }
    return (count, worst);
}

// Pixels that change after shifting the previous frame by the camera's one-pixel step.
static List<int> Shimmer(List<Rgb> images)
{
    var changed = new List<int>();
    for (var n = 1; n < images.Count; n++)
    {
        var (a, b) = (images[n - 1], images[n]);
        var count = 0;
        for (var j = 0; j < Height; j++)
            for (var i = 0; i < Width - 1; i++)
            {
                var (pa, pb) = (a.Pixel(i + 1, j), b.Pixel(i, j));
                if (Math.Max(Math.Max(Math.Abs(pa.R - pb.R), Math.Abs(pa.G - pb.G)), Math.Abs(pa.B - pb.B)) > 2)
                    count++;
            }
        changed.Add(count);
    }
    return changed;
}

// Per-cascade counts of the cache scene: four static poles, a moving pole and, from step 5, a plate.
static int CheckCache(string name, int n, int[] frame, JsonNode result)
{
    var (cached, step) = (frame[4] != 0, frame[5]);
    bool bypassed = (bool)result["bypassed"]!;
    Check.That(bypassed == (cached && step is 7 or 8 or 11 or 12), (name, step, bypassed));
    const long atlas = 4L * 1024 * 1024 * 4;
    long copied = cached && step > 0 && !bypassed ? atlas : 0;
    Check.That((long)result["copyBytes"]! == copied, (name, step, copied, result["copyBytes"]));
    Check.That(!(bool)result["depth"]!, (name, n, result.ToJsonString()));
    var moving = 12 * (1 + (step == 5 ? 1 : 0));
    var stat = 12 * (4 + (step >= 6 ? 1 : 0));
    var cascades = result["cascades"]!.AsArray().Select(c => c!).ToArray();
    // Instance block culling leaves out casters outside a cascade, so a cascade draws at most these.
    foreach (var c in cascades)
    {
        int draws = (int)c["drawCalls"]!, triangles = (int)c["triangles"]!, cachedTriangles = (int)c["cachedTriangles"]!;
        var redrawn = (bool)c["redrawn"]!;
        var later = step >= 5 ? 1 : 0;
        if (!cached || step == 0 || bypassed)
            // Without the cache, or before any caster arrived twice, every caster in range draws every frame.
            Check.That(draws <= 3 + later && triangles <= 12 * (5 + later) && !redrawn && cachedTriangles == 0, (name, n, result["cascades"]!.ToJsonString()));
        else if (redrawn)
            Check.That(triangles <= moving + stat && cachedTriangles == 0, (name, n, result["cascades"]!.ToJsonString()));
        else
            Check.That(triangles <= moving && 0 < cachedTriangles && cachedTriangles <= stat, (name, n, result["cascades"]!.ToJsonString()));
    }
    // The widest cascade covers the whole scene.
    var widest = cascades[^1];
    Check.That((int)widest["triangles"]! + (int)widest["cachedTriangles"]! == moving + stat, (name, n, result["cascades"]!.ToJsonString()));
    var bytes = atlas * (cached && step > 0 ? 2 : 1) + 8 * Width * Height;
    Check.That((long)result["bytes"]! == bytes, (name, n, (long)result["bytes"]!, bytes));
    return cascades.Select((c, i) => (bool)c["redrawn"]! ? 1 << i : 0).Sum();
}

// Cached frames equal the uncached frames of the same step. Check when the cache redraws.
void CheckCachedImages(string name, List<Rgb> images, List<int> masks)
{
    // The first cached frame draws every caster. The second fills the cache, holding the camera
    // redraws nothing, a small move refits only some maps and a new static caster redraws all.
    Check.That(masks[0] == 0 && masks[1] == 15 && masks[3] == 0 && masks[4] == 0 && masks[6] == 15, (name, string.Join(",", masks)));
    Check.That(masks.Any(m => 0 < m && m < 15), ("no partial redraw", name, string.Join(",", masks)));
    // The moving sun refits all maps, bypasses twice, then holds for a refill and a hit.
    Check.That(masks.Skip(7).SequenceEqual([0, 0, 15, 15, 0, 0, 15, 0]), (name, string.Join(",", masks)));
    for (var step = 0; step < CacheSteps; step++)
        Check.That(images[firstCache + step].SameAs(images[firstCache + CacheSteps + step]), ("cached frame differs", name, step));
}

void Verify(string nativeDir, JsonNode[] results, string? output, bool native)
{
    var name = native ? "sdl" : "web";
    var images = new List<Rgb>();
    var reports = new List<string>();
    var masks = new List<int>();
    var horizon = new List<int>();
    var parity = 0;
    Check.Equal(frames.Length, results.Length);
    for (var n = 0; n < frames.Length; n++)
    {
        var (frame, result) = (frames[n], results[n]);
        var (scene, kind, count, contact, parameter) = (frame[0], frame[1], frame[2], frame[4], frame[5]);
        var nativeFile = Path.Combine(nativeDir, $"{n}.png");
        var image = RenderProbe.Frame(result, !native, nativeFile, output, $"{name}-{n:00}");
        Check.That(image.Width == Width && image.Height == Height, (name, n, image.Width, image.Height));
        images.Add(image);
        if (scene == Contact && parameter != 0)
        {
            Check.Equal(contact != 0, (bool)result["depth"]!);
            Check.That(image.Pixels.Count(b => b > 32) > Width * Height, (name, n, "expected a lit plane"));
            if (contact != 0)
            {
                var changed = image.Difference(images[n - 1]).CountAtLeast(3);
                Check.That(changed == 0, (name, parameter, "receiver shadows itself", changed, image.MaxChannelDifference(images[n - 1])));
            }
            continue;
        }
        if (scene == Retained)
        {
            if (contact == 0) continue;
            var reference = results[n - DistrictSteps];
            Check.That(image.SameAs(images[n - DistrictSteps]), (name, parameter, "resident shadow image"));
            Check.That((string)result["depthHash"]! == (string)reference["depthHash"]!, (name, parameter, "resident depth"));
            Check.Equal(parameter is 24 or 25 ? 4L * 256 * 256 * sizeof(float) : 0, (long)result["copyBytes"]!);
            Check.Equal(parameter is not (15 or 16 or 23 or 24 or 25), (bool)result["layered"]!);
            if (parameter is 3 or 4 or 19 or 20 or 27 or 28 or 33 or 34)
                Check.That((bool)result["moving"]!, (name, parameter, "no overlay"));
            if (parameter is 31 or 33)
            {
                Check.That(!(bool)result["bypassed"]!, (name, parameter, "cut bypassed"));
                Check.That(result["cascades"]!.AsArray().All(t => (bool)t!["redrawn"]!), (name, parameter, "cut fit"));
                Check.Equal(parameter == 33, (bool)result["moving"]!);
            }
            // Step 7 replaces a page, whose successor joins the same redraw, so step 8 has nothing left to do.
            if (parameter is 2 or 5 or 6 or 8 or 12 or 22 or 29 or 30 or 32 or 35)
            {
                Check.That((bool)result["reused"]!, (name, parameter, "no sun reuse"));
                Check.That(!(bool)result["moving"]!, (name, parameter, "stale overlay"));
                Check.Equal(0L, (long)result["copyBytes"]!);
                if (parameter != 12) Check.Equal(0, (int)result["indirect"]!);
            }
            if (parameter is 3 or 4 or 7 or 9 or 10 or 14 or 15 or 16 or 17 or 19 or 20 or 21)
                Check.That(!(bool)result["reused"]!, (name, parameter, "stale sun"));
            if (parameter is 19 or 20)
            {
                Check.That(result["cascades"]!.AsArray().All(t => !(bool)t!["redrawn"]!), (name, parameter, "streaming arrival"));
                Check.Equal(1, (int)result["indirect"]!);
            }
            if (parameter is 7 or 9 or 21)
            {
                var tiles = result["cascades"]!.AsArray();
                Check.That((bool)tiles[0]!["redrawn"]! && tiles.Skip(1).All(t => !(bool)t!["redrawn"]!), (name, parameter, "edit mask"));
            }
            if (parameter is 0 or 12 or 16)
            {
                Check.That((int)result["indirect"]! > 0, (name, parameter, "expected shadow draws"));
                if (native)
                {
                    long visible = (long)result["visible"]!;
                    Check.That(visible > 0 && visible < (long)result["candidates"]!, (name, parameter, visible));
                    Check.Equal(visible * 12, (long)result["shadowTriangles"]!);
                }
            }
            if (parameter is 13 or 34)
            {
                Check.Equal(0L, (long)result["scratch"]!);
                Check.Equal(0, (int)result["indirect"]!);
            }
            continue;
        }
        var splits = result["splits"]!.AsArray().Select(s => s!).ToArray();
        var fars = splits.Select(s => (double)s["far"]!).ToArray();
        Check.That(fars.Length == count && fars.Zip(fars.Skip(1)).All(p => p.First < p.Second), result.ToJsonString());
        if (scene == Cache)
        {
            var mask = CheckCache(name, n, frame, result);
            if (frame[4] != 0)
                masks.Add(mask);
            continue;
        }
        if (scene == Masked)
        {
            // Splitting the casters between cascades draws the same depth as one batch in all of them.
            // Kept to the near cascade, the others draw nothing and its shadows end at its split.
            var cascades = result["cascades"]!.AsArray();
            var reference = results[Array.FindIndex(frames, f => f.SequenceEqual([Yard, Noon, 4, 1, 0, 0]))];
            if (parameter == 0)
            {
                Check.That(JsonNode.DeepEquals(cascades, reference["cascades"]), (name, n, cascades.ToJsonString()));
                Check.That(image.SameAs(images[0]), ("split casters differ from one batch", name));
            }
            else
            {
                Check.That(JsonNode.DeepEquals(cascades[0], reference["cascades"]![0]), (name, n, cascades.ToJsonString()));
                Check.That(cascades.Skip(1).All(c => (int)c!["drawCalls"]! == 0 && (int)c["triangles"]! == 0), (name, n, cascades.ToJsonString()));
                Check.That(!image.SameAs(images[0]), ("far cascades kept casters outside their mask", name));
            }
            continue;
        }
        // Every cascade draws the same casters. The counts appear in the profile. New arrays every
        // frame never enter the static cache.
        var drawn = scene == Contact ? 2 : 1;
        var expectedCascades = new JsonArray([.. Enumerable.Range(0, count).Select(_ => (JsonNode)new JsonObject
        {
            ["drawCalls"] = drawn, ["triangles"] = 12 * (scene == Contact ? 2 : 6), ["redrawn"] = false, ["cachedTriangles"] = 0,
        })]);
        Check.That(JsonNode.DeepEquals(result["cascades"], expectedCascades), (name, n, result["cascades"]!.ToJsonString()));
        Check.That((bool)result["depth"]! == (contact != 0), (name, n, result.ToJsonString()));
        if (scene == Budget)
        {
            // Point lights cost six faces, the spot one. The nearest casters keep their shadows first.
            var expected = parameter switch { 7 => (7, 1), 24 => (13, 0), _ => (1, 2) };
            Check.That(((int)result["faces"]!, (int)result["dropped"]!) == expected, (name, n, result.ToJsonString()));
        }
        if (scene == Horizon && parameter % 2 == 1)
        {
            // Both horizons are beyond the 40 m shadow distance. Allow isolated depth ties.
            Check.That(image.Pixels.Count(b => b is >= 35 and <= 45) > 60, (name, parameter, "missing shadow"));
            horizon.Add(image.CountPixelsDifferingBy(images[n - 1], 2));
        }
        if (scene == Yard)
        {
            var (probes, worst) = CheckYard(image, frame, fars, [.. splits.Select(s => (double)s["texel"]!)]);
            Check.That(probes.All(c => c >= 40), ("cascade coverage", name, string.Join(",", frame), string.Join(",", probes)));
            reports.Add($"{(kind == Noon ? "noon" : "sunset")} x{count}: {probes.Sum()} probes [{string.Join(", ", probes)}] max error {worst}");
        }
        var atlas = 4L * 1024 * 1024 * count;
        var local = scene == Budget && (int)result["faces"]! != 0 ? 4 * 128 * 128 * 24 : 0;
        var extra = contact != 0 ? 4 * Width * Height : 0;
        Check.That((long)result["bytes"]! == atlas + local + extra + 8 * Width * Height, (name, n, result.ToJsonString()));
        if (!native)
        {
            var sdl = Rgb.Load(nativeFile);
            var over = image.Difference(sdl).CountAtLeast(6);
            // Both run the same WebGPU renderer. Allow isolated texel ties along shadow edges.
            Check.That(over <= Width * Height / 400, ("SDL vs web", n, string.Join(",", frame), image.MaxChannelDifference(sdl), over));
            parity = Math.Max(parity, over);
        }
    }
    CheckCachedImages(name, images, masks);
    Console.WriteLine($"{name} pixels changed by extending the horizon [{string.Join(", ", horizon)}]");
    Check.That(horizon.Max() <= 3, (name, "shadow moved with the far plane", string.Join(",", horizon)));
    var held = results[firstCache + 3]["cascades"]!.AsArray();
    Check.That((int)held[0]!["cachedTriangles"]! < (int)held[^1]!["cachedTriangles"]!, ("expected far poles culled", name));
    for (int step = 0; step < CacheSteps; step++)
    {
        var hash = (string?)results[firstCache + step]["depthHash"];
        Check.That(!string.IsNullOrEmpty(hash) && hash == (string?)results[firstCache + CacheSteps + step]["depthHash"],
            ("cached depth differs", name, step));
        var cached = results[firstCache + step]["cascades"]!.AsArray();
        var reference = results[firstCache + CacheSteps + step]["cascades"]!.AsArray();
        for (int i = 0; i < cached.Count; i++)
            Check.That((int)cached[i]!["triangles"]! + (int)cached[i]!["cachedTriangles"]! == (int)reference[i]!["triangles"]!,
                ("cached triangles differ", name, step, i));
    }
    var stable = Shimmer(images[4..10]);
    var unstable = Shimmer(images[10..16]);
    Check.That(stable.Max() <= 3, ("shimmer", name, string.Join(",", stable)));
    Check.That(unstable.Min() > 3 * Math.Max(1, stable.Max()), ("unsnapped control", name, string.Join(",", unstable)));
    var (on, off) = (images[16], images[17]);
    int darker = 0, brighter = 0;
    for (var p = 0; p < Width * Height; p++)
    {
        int a = Math.Max(Math.Max(on.Pixels[p * 3], on.Pixels[p * 3 + 1]), on.Pixels[p * 3 + 2]);
        int b = Math.Max(Math.Max(off.Pixels[p * 3], off.Pixels[p * 3 + 1]), off.Pixels[p * 3 + 2]);
        darker += b - a > 4 ? 1 : 0;
        brighter += a - b > 2 ? 1 : 0;
    }
    Check.That(darker >= 20 && brighter == 0, ("contact shadows", name, darker, brighter));
    Console.WriteLine($"{name}: {string.Join("; ", reports)}");
    Console.WriteLine($"{name}: shimmer pixels per step [{string.Join(", ", stable)}] snapped, [{string.Join(", ", unstable)}] unsnapped; "
        + $"contact shadows darkened {darker} pixels");
    Console.WriteLine($"{name}: cached frames match uncached ones exactly; static redraws per step [{string.Join(", ", masks)}]");
    if (!native)
        Console.WriteLine($"SDL and web frames agree, at most {parity} pixels differ by more than 5/255");
}
