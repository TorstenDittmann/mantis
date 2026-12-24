// Pictures of the sky's work in a forest that stands in for the real one.
// dotnet run -c Release samples/NightParade/Art/sky/shoot.cs -- OUT.png [width] SHOT...   A shot is camera@hour, with /season, /frames and +rain and such.
#:project ../../Game.csproj
#:project ../../../../src/Mantis.Native/Mantis.Native.csproj
#:property AssemblyName=rounds
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using Mantis.Core;
using Mantis.Native;
using Mantis.Rendering;
using MantisProject;
using MantisProject.Island;
using MantisProject.Skies;

string output = args[0]; int width = int.Parse(args[1]), height = width * 9 / 16;
var clock = Stopwatch.StartNew();
var wood = new Wood();
var heaven = new Heaven(Heaven.Lay(Isle.Shape, new(-128, -320), 2, 192));
Console.WriteLine($"made in {clock.ElapsedMilliseconds} ms");
var cameras = new Dictionary<string, (Vector3 Eye, Vector3 To, float View)>
{
    ["litter"] = (Ground.On(new(4.5f, 0, 9), 1.6f), Ground.On(new(-3, 0, -20), 3.2f), 1.05f),
    ["trail"] = (Ground.On(Valley.At(26), 1.6f), Ground.On(Valley.At(50), 2.4f), 1.1f),
    ["stream"] = (Ground.On(new(-9, 0, -50), 1.6f), Ground.On(new(26, 0, -64), 1.2f), 1.1f),
    ["wood"] = (Ground.On(Valley.At(118), 1.6f), Ground.On(Valley.At(140), 3.4f), 1.1f),
    ["back"] = (Ground.On(Valley.At(50), 1.6f), Ground.On(Valley.At(26), 2.4f), 1.1f),
    ["den"] = (Ground.On(Valley.At(244), 1.6f), Ground.On(Valley.Den, 2), 1.1f),
    ["moon"] = (Ground.On(Valley.Den + new Vector3(-3, 0, 9), 1.6f), Ground.On(Valley.Den + new Vector3(5.5f, 0, -8), 9.5f), 1.15f),
    ["up"] = (Ground.On(Valley.At(26), 1.6f), Ground.On(Valley.At(40), 13f), 1.1f),
};
using var host = new NativeHost(width, height, true, "sky", "standard");
int shot = 0;
foreach (string text in args[2..])
{
    clock.Restart();
    var parts = text.Split('@', '/', '+'); float hour = float.Parse(parts[1], CultureInfo.InvariantCulture); int frames = 10, season = 0; var air = Spell.Clear;
    foreach (string p in parts[2..])
        if (p[0] == 'f') frames = int.Parse(p[1..]); else if (p[0] == 's') season = int.Parse(p[1..]);
        else air = p switch { "rain" => air with { Rain = .8f, Clouds = .9f, Mist = .9f }, "snow" => air with { Snow = .7f, Clouds = .8f }, "thick" => air with { Mist = 1 }, "thin" => air with { Mist = .1f }, _ => air };
    var (eye, to, view) = cameras[parts[0]];
    string path = args.Length > 3 ? output.Replace(".png", $"-{shot}.png") : output;
    for (int i = 0; i < frames; i++)
    {
        float seconds = 40 + i / 60f;
        var pose = new CameraPose(eye, to, view); var ahead = Vector3.Normalize(to - eye); var right = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY));
        var scene = new Scene { ViewProjection = pose.ViewProjection((float)width / height, .05f, 4000), CameraShot = shot };
        var sky = heaven.Light(scene, new(eye, ahead, seconds, hour, season) { Spell = air, Wakes = [new(new(eye.X, eye.Z), new(eye.X - ahead.X * 2, eye.Z - ahead.Z * 2), 1.6f)] });
        if (i == 0) Console.WriteLine($"{text}: moon {sky.MoonDirection:F2} sun {sky.SunDirection:F2} light {sky.SunLight:F4} sky {sky.SkyLight:F5} exposure {sky.Exposure:F2}");
        wood.Append(scene, eye, ahead);
        // The lantern of the hunter at the left hip, and the one that the bearers dropped.
        var lamps = new List<LocalLight>();
        if (hour is < 6 or > 17.8f)
        {
            float flicker = 1 + .05f * MathF.Sin(seconds * 11) + .03f * MathF.Sin(seconds * 23);
            lamps.Add(LocalLight.Point(eye - new Vector3(0, .65f, 0) - right * .5f + ahead * .35f, new Vector3(1, .56f, .22f) * .50f * flicker, 14, shadows: true) with { Scatter = .35f, Falloff = 1.3f });
            var dropped = Ground.On(new(.6f, 0, -4.2f), .35f); lamps.Add(LocalLight.Point(dropped, new Vector3(1, .56f, .22f) * .28f * flicker, 14, shadows: true) with { Scatter = .35f, Falloff = 1.3f }); wood.Lamp(scene, dropped);
        }
        scene.LocalLights = [.. lamps];
        host.Draw(scene, i == frames - 1 ? path : null);
    }
    Console.WriteLine($"  {path} {clock.ElapsedMilliseconds} ms, {host.DrawCalls} draws, {host.Triangles} triangles");
    shot++;
}

/// <summary>Cedars of blades, ferns and stones, only good enough to judge light by.</summary>
sealed class Wood
{
    private static readonly PbrMaterial Bark = new(Vector4.One, 0, .9f), Leaf = new(Vector4.One, 0, .75f) { Translucency = new(.35f), TranslucencyDepth = .3f }, Stone = new(Vector4.One, 0, .8f), Glow = new(new(0, 0, 0, 1), 0, 1, new(.5f, .24f, .07f));
    private static readonly Pillar[] Stand = [.. Enumerable.Range(-6, 14).SelectMany(x => Enumerable.Range(-18, 21).SelectMany(z => Ground.In(x, z).Pillars))];
    private static Terrain Soil() { var t = new Terrain(Isle.Shape, 1, 256); for (int x = -3; x <= 3; x++) for (int z = -9; z <= 1; z++) t.Load(new(x, z)); return t; }
    private readonly TerrainGeometry _ground = new(Soil(), (p, n) =>
    {
        float path = Math.Clamp((Valley.Near(p).Off - .7f) / 1.4f, 0, 1), speck = SeededNoise.Value(new Vector2(p.X * .8f, p.Z * .8f), 9), patch = SeededNoise.Value(new Vector2(p.X * .13f, p.Z * .13f), 19);
        return new(Vector3.Lerp(new(.10f, .075f, .05f), Vector3.Lerp(new(.055f, .075f, .03f), new(.12f, .07f, .035f), patch), path) * (.6f + .8f * speck), 1);
    }) { Material = Bark };
    private readonly Mesh[] _crowns = [Crown(1), Crown(2), Crown(3)];
    private readonly Mesh _trunk = Solid.Cone(1, .3f, 1, 12).With(Bark), _stone = Solid.Sphere(1, 14, 9).With(Stone), _fern = Fern(), _water = Solid.Box(new(1)).With(new PbrMaterial(new(.012f, .016f, .018f, 1), 0, .06f)), _lamp = Solid.Sphere(1, 12, 8).With(Glow);

    private static Mesh Blades(Action<Action<Vector3, Vector3, Vector3>> make)
    {
        var v = new List<Vertex>(); var ix = new List<uint>();
        make((root, tip, side) =>
        {
            var n = Vector3.Normalize(Vector3.Cross(tip - root, side) + new Vector3(0, .001f, 0)); if (n.Y < 0) n = -n; uint a = (uint)v.Count; var mid = Vector3.Lerp(root, tip, .45f);
            foreach (var p in new[] { root, mid - side, mid + side, tip }) v.Add(new(p, n, Vector4.One, default));
            ix.AddRange([a, a + 1, a + 2, a + 1, a + 3, a + 2, a, a + 2, a + 1, a + 1, a + 2, a + 3]);
        });
        return new Mesh([.. v], [.. ix]) { Material = Leaf };
    }

    // One unit high. Boughs hang down from a straight stem and carry blades on both sides.
    private static Mesh Crown(int seed) => Blades(add =>
    {
        for (int b = 0; b < 46; b++)
        {
            float R(int k) => SeededNoise.At(b, k, seed); float h = .34f + .64f * (b + R(1)) / 46, reach = .155f * MathF.Pow(1 - h, .62f) * (.65f + .6f * R(2)) + .012f, turn = b * 2.399f + R(3);
            var way = new Vector3(MathF.Sin(turn), 0, MathF.Cos(turn)); var across = new Vector3(way.Z, 0, -way.X);
            for (int k = 0; k < 11; k++)
            {
                float t = (k + .6f) / 11; float Q(int m) => SeededNoise.At(b * 31 + k, m, seed + 9); var at = new Vector3(0, h - .10f * reach * 6 * t * t * .5f, 0) + way * (reach * t); int s = k % 2 * 2 - 1; float size = reach * (.42f - .2f * t);
                add(at, at + across * (s * size) + way * (size * .7f) - new Vector3(0, size * (.35f + .5f * Q(1)), 0), way * (size * .28f) + new Vector3(0, size * .1f * (Q(2) - .5f), 0));
                add(at, at + way * size * .9f - new Vector3(0, size * .8f, 0) + across * (size * .3f * (Q(3) - .5f)), across * (size * .3f));
            }
        }
    });

    private static Mesh Fern() => Blades(add =>
    {
        for (int f = 0; f < 9; f++)
        {
            float turn = f * 2.399f; var way = new Vector3(MathF.Sin(turn), 0, MathF.Cos(turn)); var across = new Vector3(way.Z, 0, -way.X); float l = .7f + .3f * SeededNoise.At(f, 2);
            Vector3 On(float t) => way * (l * t) + new Vector3(0, 1.1f * l * t * (1.05f - t), 0);
            for (int k = 1; k < 12; k++) { float t = k / 12f, w = .22f * l * MathF.Sin(MathF.PI * MathF.Pow(t, .7f)); foreach (int s in (int[])[-1, 1]) add(On(t), On(t) + across * (s * w) + way * (w * .4f) - new Vector3(0, w * .3f, 0), way * .022f); }
        }
    });

    public void Lamp(Scene scene, Vector3 at) => scene.Batches.Add(new(_lamp, [new(Matrix4x4.CreateScale(.1f, .14f, .1f) * Matrix4x4.CreateTranslation(at), Vector4.One)]) { Passes = RenderPass.Color });

    private Batch[]? _still; private (Vector3, Vector3) _from;
    public void Append(Scene scene, Vector3 eye, Vector3 ahead)
    {
        _ground.AppendVisible(scene, 1280, 720);
        if (_from != (eye, ahead)) (_from, _still) = ((eye, ahead), Still(p => { var d = p - eye; float far = d.Length(), along = Vector3.Dot(d, ahead); return far < 26 || far < 105 && along > far * .55f; }));
        scene.Batches.AddRange(_still!);
    }

    private Batch[] Still(Func<Vector3, bool> near)
    {
        static Batch All(Mesh mesh, IEnumerable<Instance> all) => new(mesh, [.. all]) { StaticTransforms = true };
        var trunks = Stand.Where(p => p.Kind == Pillar.Trunk && near(p.Foot)).ToArray();
        var ferns = new List<Instance>();
        for (int i = 0; i < 5200; i++)
        {
            var p = Ground.On(new(-60 + 130 * SeededNoise.At(i, 1), 0, 24 - 270 * SeededNoise.At(i, 2))); float off = Valley.Near(p).Off; if (off < 1.6f || off > 46 || SeededNoise.Value(new Vector2(p.X * .12f, p.Z * .12f), 31) < .42f || MathF.Abs(p.Z - Valley.StreamZ) < 3) continue;
            if (!near(p) || Vector3.DistanceSquared(p, _from.Item1) > 2500) continue; float s = .45f + .6f * SeededNoise.At(i, 3); ferns.Add(new(Matrix4x4.CreateScale(s) * Matrix4x4.CreateRotationY(i) * Matrix4x4.CreateTranslation(p), new(new Vector3(.05f, .085f, .025f) * (.7f + .6f * SeededNoise.At(i, 4)), 1)));
        }
        return
        [
            All(_trunk, trunks.Select(p => new Instance(Matrix4x4.CreateScale(p.Radius * 1.05f, p.Height * 1.25f, p.Radius * 1.05f) * Matrix4x4.CreateTranslation(p.Foot + new Vector3(0, p.Height * .625f - .4f, 0)), new(.105f, .068f, .048f, 1)))),
            .. Enumerable.Range(0, 3).Select(k => All(_crowns[k], trunks.Where((_, i) => i % 3 == k).Select((p, i) => new Instance(Matrix4x4.CreateScale(p.Height * 1.3f * (.9f + p.Radius * .7f), p.Height * 1.3f, p.Height * 1.3f * (.9f + p.Radius * .7f)) * Matrix4x4.CreateRotationY(i * 1.7f) * Matrix4x4.CreateTranslation(p.Foot), new(new Vector3(.030f, .052f, .022f) * (.8f + .4f * SeededNoise.At(i, 8)), 1))))),
            All(_stone, Stand.Where(p => p.Kind == Pillar.Boulder).Select((p, i) => new Instance(Matrix4x4.CreateScale(p.Radius * 1.04f, p.Height, p.Radius * 1.04f) * Matrix4x4.CreateRotationY(i * 1.3f) * Matrix4x4.CreateTranslation(p.Foot), new(.10f, .11f, .09f, 1)))),
            All(_fern, ferns),
            All(_water, Enumerable.Range(-9, 20).Select(i => { float x = i * 5; float z = Valley.StreamZ + (SeededNoise.Value(new Vector2(x / 14, 3), 8) - .5f) * 5; return new Instance(Matrix4x4.CreateScale(5.4f, .1f, 4.2f) * Matrix4x4.CreateTranslation(Ground.On(new(x, 0, z), .12f)), Vector4.One); })),
        ];
    }
}
