// dotnet run tests/lighting-transitions.cs
// A backlit surface still receives local lights, weather and ambient lighting.
// Disabling transient effects must not compile a new program for each subset.
// Neither must a start, a camera cut or turning reflections and contact shadows off.
// CI lighting: Verify program reuse as rain and local lights switch off
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
using System.Numerics;
using Mantis.Native;
using Mantis.Rendering;

var eye = new Vector3(0, 0, 4);
var sun = -Vector3.UnitZ;
var scene = new Scene
{
    ViewProjection = Matrix4x4.CreateLookAt(eye, Vector3.Zero, Vector3.UnitY)
        * Matrix4x4.CreatePerspectiveFieldOfView(1, 1, .1f, 20),
    Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, sun, 10, 512),
        new(eye, 0), new(sun, 1), default, default),
    SunShadows = new() { Cascades = 2, Distance = 12, Resolution = 512 },
    ClearColor = new(0, 0, 0, 1)
};
Vertex Corner(float x, float y) => new(new(x, y, 0), Vector3.UnitZ, Vector4.One, default);
var mesh = new Mesh([Corner(-1,-1), Corner(1,-1), Corner(1,1), Corner(-1,1)], [0,1,2,0,2,3])
{
    Material = new PbrMaterial(new(.55f, .5f, .45f, 1), 0, .8f)
};
scene.Batches.Add(new(mesh, [new(Matrix4x4.Identity, Vector4.One)]));
LocalLight[] lamp = [LocalLight.Point(new(0,0,2), new(3,1,0), 5)];
var weather = new Weather { Wetness = .8f, Lightning = .25f };

byte[] Read(NativeHost host, int mask)
{
    scene.Weather = (mask & 1) == 0 ? null : weather;
    scene.LocalLights = (mask & 2) == 0 ? [] : lamp;
    return host.Read(scene).ToArray();
}

var reference = new byte[4][];
using (var cold = new NativeHost(128, 128, true, "Lighting subsets", "standard"))
    for (int mask = 0; mask < 4; mask++) reference[mask] = Read(cold, mask);
for (int mask = 1; mask < 4; mask++)
    if (reference[mask].SequenceEqual(reference[0])) throw new Exception($"Missing lighting for {mask}");

using var warm = new NativeHost(128, 128, true, "Lighting reuse", "standard");
Read(warm, 3);
int initial = warm.SpecializedPipelines;
foreach (int mask in new[] { 0, 1, 2, 3, 2, 0 })
{
    var pixels = Read(warm, mask);
    for (int i = 0; i < pixels.Length; i++)
        if (Math.Abs(pixels[i] - reference[mask][i]) > 1)
            throw new Exception($"Lighting mismatch for {mask} at byte {i}");
    if (warm.SpecializedPipelines != initial)
        throw new Exception($"Compiled an unnecessary variant for {mask}");
}
Console.WriteLine($"All lighting subsets matched within 1/255. Specialized pipeline count stayed at {initial}.");

// Clouds that leave the sky and come back keep the program that shades the ground with them.
Scene Day(bool cloudy)
{
    var high = Vector3.Normalize(new Vector3(.2f, 1, .8f));
    var next = new Scene
    {
        ViewProjection = scene.ViewProjection, ClearColor = scene.ClearColor, SunShadows = scene.SunShadows,
        Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, high, 10, 512), new(eye, 0), new(high, 1), default, default),
        Atmosphere = new() { Density = .001f, Clouds = cloudy ? new() { Coverage = .95f, Base = 60, Thickness = 40, Density = .3f, FeatureSize = 60 } : null }
    };
    next.Batches.Add(new(mesh, [new(Matrix4x4.Identity, Vector4.One)]));
    return next;
}
var skies = new byte[2][];
for (int cloudy = 0; cloudy < 2; cloudy++)
    using (var cold = new NativeHost(128, 128, true, "Sky", "standard")) skies[cloudy] = cold.Read(Day(cloudy == 1)).ToArray();
int Middle(byte[] pixels) => pixels[(64 * 128 + 64) * 4 + 1];
if (Middle(skies[0]) - Middle(skies[1]) < 8) throw new Exception($"The clouds take no light from the ground: {Middle(skies[0])} and {Middle(skies[1])}");
using (var sky = new NativeHost(128, 128, true, "Sky reuse", "standard"))
{
    int kept = 0;
    foreach (int cloudy in new[] { 1, 0, 1, 0 })
    {
        var pixels = sky.Read(Day(cloudy == 1)).ToArray();
        for (int i = 0; i < pixels.Length; i++)
            if (Math.Abs(pixels[i] - skies[cloudy][i]) > 1) throw new Exception($"Sky mismatch at byte {i}, {(cloudy == 1 ? "with" : "without")} clouds");
        if (kept == 0) kept = sky.SpecializedPipelines;
        if (sky.SpecializedPipelines != kept) throw new Exception("Compiled an unnecessary variant for a sky without clouds");
    }
    Console.WriteLine($"Clouds came and went with {kept} specialized pipelines.");
}

// Reflections read the last frame. A start and a cut have none, but they draw with the program of the frames that do.
Scene Shot(int shot, bool rich)
{
    var next = new Scene
    {
        ViewProjection = scene.ViewProjection, Lighting = scene.Lighting, ClearColor = scene.ClearColor, HdrExposure = 1, CameraShot = shot,
        SunShadows = new() { Cascades = 2, Distance = 12, Resolution = 512, ContactLength = rich ? .3f : 0 },
        AmbientOcclusion = rich ? new(.55f, 1.35f, 10) { HalfResolution = true } : null,
        Reflections = rich ? new ScreenReflections(1, 10) : null
    };
    next.Batches.Add(new(mesh, [new(Matrix4x4.Identity, Vector4.One)]));
    return next;
}
Batch stage = new(mesh, [new(Matrix4x4.Identity, Vector4.One)]);
var plain = new byte[2][];
for (int rich = 0; rich < 2; rich++)
    using (var cold = new NativeHost(128, 128, true, "Mirror", "standard")) plain[rich] = cold.Read(Shot(0, rich == 1)).ToArray();
using var mirror = new NativeHost(128, 128, true, "Mirror reuse", "standard");
int begun = 0;
foreach (var (shot, rich, what) in new[] { (0, true, "the first frame"), (0, true, "the next frame"), (1, true, "a cut"), (1, false, "no reflections"), (1, true, "reflections again") })
{
    var pixels = mirror.Read(Shot(shot, rich)).ToArray();
    // A frame without history looks like one of a host that has just opened.
    if (what is "the first frame" or "a cut" or "no reflections")
        for (int i = 0; i < pixels.Length; i++)
            if (Math.Abs(pixels[i] - plain[rich ? 1 : 0][i]) > 1)
                throw new Exception($"Mirror mismatch for {what} at byte {i}");
    if (begun == 0) begun = mirror.SpecializedPipelines;
    if (mirror.SpecializedPipelines != begun)
        throw new Exception($"Compiled an unnecessary variant for {what}");
}
Console.WriteLine($"Starts, cuts and turned off reflections kept {begun} specialized pipelines.");

// A loading screen that prepares a plain title before the richer game behind it builds each program once too.
using var order = new NativeHost(128, 128, true, "Prepared order", "standard");
int title = order.Prepare(Shot(0, false)), both = order.Prepare(Shot(1, true));
using (var alone = new NativeHost(128, 128, true, "Prepared alone", "standard"))
    if (alone.Prepare(Shot(1, true)) is var needed && needed != both)
        throw new Exception($"A plain look first makes {both} pipelines of {needed}. It needs {title} itself.");
int programs = order.SpecializedPipelines;
order.BuildPrepared(wait: true);
int built = order.BuiltPipelines.Count;
foreach (bool rich in new[] { false, true, false })
{
    var pixels = order.Read(Shot(0, rich)).ToArray();
    if (!rich)
        for (int i = 0; i < pixels.Length; i++)
            if (Math.Abs(pixels[i] - plain[0][i]) > 1)
                throw new Exception($"Prepared mismatch at byte {i}");
}
if (order.SpecializedPipelines != programs || order.BuiltPipelines.Count != built)
    throw new Exception("The prepared programs do not cover both looks: " + string.Join(", ", order.BuiltPipelines.Skip(built).Select(b => b.Name)));
Console.WriteLine($"A plain look before a rich one kept {both} pipelines.");

// Reflections come on while the game plays and something moves. Later nothing does, and no program may be missing then.
var walk = new DynamicInstances(1);
var walker = new Mesh(mesh.Vertices, mesh.Indices) { Material = mesh.Material };
Scene Stage(int tick, bool rich, bool moves)
{
    var next = Shot(0, rich);
    next.SunShadows = next.SunShadows! with { ReuseTiles = true, ContactLength = .3f };
    // The same array in each frame, which makes this caster a static one.
    next.Batches[0] = stage;
    if (!moves) return next;
    walk[0] = new(Matrix4x4.CreateTranslation(0, 0, .01f * tick), Vector4.One);
    next.Batches.Add(walk.Bind(walker));
    return next;
}
using var late = new NativeHost(128, 128, true, "Reflections during play", "standard");
for (int tick = 1; tick <= 3; tick++) late.Read(Stage(tick, false, true));
late.Prepare(Stage(4, true, true));
late.BuildPrepared(wait: true);
int ready = late.BuiltPipelines.Count;
for (int tick = 5; tick <= 12; tick++) late.Read(Stage(tick, true, tick < 8));
if (late.BuiltPipelines.Count != ready)
    throw new Exception("Built during play: " + string.Join(", ", late.BuiltPipelines.Skip(ready).Select(b => b.Name)));
Console.WriteLine($"Reflections that came on during play needed none but the {ready} prepared pipelines.");
