using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

public sealed partial class ProjectGame
{
    private View? _view;
    private Interface? _interface;
    /// <summary>Another place to look from, for the tools in Art/.</summary>
    internal CameraPose? Spectator;
    internal bool ShowHands;

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        _view ??= new();
        var scene = _view.Draw(this, Spectator ?? Seen(blend), aspect, blend, Spectator == null || ShowHands);
        if (Spectator == null) (_interface ??= new()).Draw(scene, this, aspect, blend);
        return scene;
    }

    /// <summary>Everything at once, so that no shader is missing when play needs it.</summary>
    public override IEnumerable<Scene> Looks(bool is3D, float aspect)
    {
        _view ??= new();
        var from = Seen(1);
        yield return _view.Rehearse(this, from, aspect);
        yield return _view.Rehearse(this, new(from.Eye, from.Eye + new Vector3(.1f, -1, -.1f), 1.2f), aspect);
        _view.Begin(this);
    }

    /// <summary>The eyes between two ticks.</summary>
    private CameraPose Seen(float blend)
    {
        float yaw = (float)(_yawBefore + (_yaw - _yawBefore) * blend), pitch = (float)(_pitchBefore + (_pitch - _pitchBefore) * blend);
        var way = new Vector3(Sin(yaw) * Cos(pitch), Sin(pitch), -Cos(yaw) * Cos(pitch));
        var right = new Vector3(Cos(yaw), 0, Sin(yaw));
        float bob = float.Lerp(_bobBefore, _bob, blend) * PI, lift = float.Lerp(_eyeBefore, _eyeOffset, blend);
        var eye = Vector3.Lerp(_feetBefore, _feet, blend) + new Vector3(0, EyeHeight + lift - _fall + .022f * Abs(Sin(bob)), 0) + right * (.011f * Sin(bob));
        return _shake.Apply(new(eye, eye + way, 1.2f, .0035f * Sin(bob)), blend);
    }

    internal Vector2 Lag(float blend) => Vector2.Lerp(_lagBefore, _lag, blend);
    internal float Bob(float blend) => float.Lerp(_bobBefore, _bob, blend) * PI;
}

/// <summary>Draws the cave. It reads the game and never changes it.</summary>
internal sealed class View
{
    public static readonly Vector3[] Tints = [new(.09f, .40f, 1), new(.10f, 1, .50f), new(1, .46f, .09f), new(.60f, .20f, 1)];
    private const int Mine = 2, Lit = 4;
    private static readonly Vector3 Flame = new(1, .56f, .22f), Warm = new(1, .84f, .64f);

    // Too small to see, for the free places of a batch.
    private static readonly Matrix4x4 Gone = CreateScale(1e-4f);

    private readonly Scene _scene = new()
    {
        LocalShadowSize = 512, LocalShadowBudget = 30, ClearColor = new(0, 0, 0, 1),
        Bloom = new(1.15f, .42f, .72f), AmbientOcclusion = new(.6f, 1.5f) { HalfResolution = true }, Temporal = new(.9f),
        Reflections = new(.9f, 26, 24, .5f, .35f), Grading = new(0, 0, 1.06f, 1.08f)
    };
    private readonly Mesh[] _clusters = [.. Enumerable.Range(0, 5).Select(i => Shapes.Cluster(20 + i))], _shards = [.. Enumerable.Range(0, 3).Select(i => Shapes.Shard(50 + i))];
    private readonly Mesh[] _caps = [.. Enumerable.Range(0, 4).Select(i => Shapes.Mushroom(70 + i))], _chips = [.. Enumerable.Range(0, 3).Select(i => Shapes.Chip(90 + i))];
    private readonly DynamicInstances[] _crystals, _splinters = [.. Enumerable.Range(0, 3).Select(_ => new DynamicInstances(160))], _rubble = [.. Enumerable.Range(0, 3).Select(_ => new DynamicInstances(80))];
    private readonly Batch[] _groves;
    private readonly Mesh _heart = Shapes.Heart(), _stick = Shapes.Stick(), _spark = Solid.Sphere(1, 8, 6).With(new PbrMaterial(new(0, 0, 0, 1), 0, 1, new Vector3(1, .7f, .3f) * 22));
    private readonly Mesh _flame = Solid.Sphere(1, 10, 8).With(new PbrMaterial(new(0, 0, 0, 1), 0, 1, new Vector3(1, .60f, .24f) * 14));
    private readonly DynamicInstances _hearts = new(3), _sticks = new(8), _sparks = new(8), _flames = new(Works.Lanterns.Length + 1), _deck = new(1), _hands = new(1), _hands2 = new(1), _tool = new(1);
    private readonly Mesh _frames, _lift, _iron, _gloveRight, _gloveLeft;
    private readonly Mesh[] _pick = Shapes.Model("pick"), _lantern = Shapes.Model("lantern");
    private readonly List<(string Model, Mesh[] Parts, DynamicInstances Place)> _props = [];
    private readonly Batch[] _lanterns, _box;
    private readonly EnvironmentMap _around = Around();
    private readonly ImpactEffects _effects = new(24);
    private readonly ImpactEffect _dust = EffectLibrary.Dust(.42f, new(.34f, .31f, .28f)), _thud = EffectLibrary.Dust(.35f, new(.26f, .23f, .2f)), _sparksHit = EffectLibrary.Sparks(.55f), _hot = EffectLibrary.Sparks(.4f), _blast = EffectLibrary.Explosion(2.1f) with { Light = new(new Vector3(1, .55f, .22f) * 26, 14, .5f, .3f) }, _cloud = EffectLibrary.Dust(2.6f, new(.3f, .27f, .24f));
    private readonly ImpactEffect[] _bursts = [.. Tints.Select(Burst)];
    private readonly ImpactEffect _bloom = Burst(new Vector3(1, .5f, .14f) * 1.6f);
    private ParticleEmitter _motes = new(EffectLibrary.Motes(new(7, 4, 7), 260), 3, default, 0);
    private readonly Dictionary<int, ParticleEmitter> _fuses = [];
    private readonly List<LocalLight> _lights = [];
    private SculptedGeometry? _ground;
    private WaterGeometry? _water;
    private ProjectGame? _for;
    private int _run = -1, _seen;
    private bool _everything;
    private float _last, _lampFar = 7, _lampAt;

    public View()
    {
        _crystals = [.. Enumerable.Range(0, _clusters.Length).Select(k => new DynamicInstances(Math.Max(1, Cave.Sprouts.Count(s => s.Seed % _clusters.Length == k))))];
        _groves = [.. Cave.Caps.GroupBy(c => (c.Seed % _caps.Length, (int)Floor(c.At.X / 16), (int)Floor(c.At.Z / 16))).Select(g => new Batch(_caps[g.Key.Item1], [.. g.Select(Grown)]) { StaticTransforms = true, Layers = Lit, Passes = RenderPass.Color, Id = "mushrooms" })];
        var b = new Shapes.Builder();
        int n = 0;
        foreach (var beam in Works.Solids[..^1]) Shapes.Board(b, beam.At, beam.Half, beam.Turn, .8f + .3f * (n * 7 % 5) / 5, n++);
        // Boards behind the posts of the first frame keep the loose rock back.
        _frames = b.Build(Shapes.Timber);
        b = new();
        for (int i = 0; i < 9; i++) Shapes.Board(b, new(-1.55f + i * .3875f, -.05f, 0), new(.186f, .05f, 1.74f), Quaternion.Identity, .75f + .4f * (i * 5 % 7) / 7, i);
        foreach (float z in (float[])[-1.3f, 0, 1.3f]) Shapes.Board(b, new(0, -.17f, z), new(1.75f, .07f, .09f), Quaternion.Identity, .7f, 31);
        foreach (var rail in Works.Rails) Shapes.Board(b, rail.At, rail.Half, Quaternion.Identity, .9f, (int)(rail.At.X * 9 + rail.At.Z * 5) + 40);
        foreach (float y in (float[])[.5f]) { Shapes.Board(b, new(-1.68f, y, 0), new(.03f, .06f, 1.7f), Quaternion.Identity, .8f, 50); Shapes.Board(b, new(1.68f, y, 0), new(.03f, .06f, 1.7f), Quaternion.Identity, .85f, 51); Shapes.Board(b, new(0, y, 1.68f), new(1.7f, .06f, .03f), Quaternion.Identity, .8f, 52); }
        foreach (float z in (float[])[-1.68f, 0, 1.68f]) Shapes.Board(b, new(0, 2.62f, z), new(1.8f, .08f, .08f), Quaternion.Identity, .85f, 60);
        foreach (float x in (float[])[-1.68f, 1.68f]) Shapes.Board(b, new(x, 2.5f, 0), new(.07f, .07f, 1.76f), Quaternion.Identity, .8f, 63);
        Shapes.Board(b, new(0, 1.02f, 1.55f), new(.78f, .035f, .16f), Quaternion.Identity, .8f, 71);
        _lift = b.Build(Shapes.Timber);
        b = new();
        var dark = new Vector4(.09f, .085f, .08f, 1);
        var brass = new Vector4(.42f, .27f, .11f, 1);
        b.Add(Solid.Cylinder(.022f, 70, 8).Mesh, CreateTranslation(0, 37.6f, 0), _ => dark);
        b.Add(Solid.Torus(.12f, .03f, 20, 8).Mesh, CreateRotationX(PI / 2) * CreateTranslation(0, 2.82f, 0), _ => dark);
        foreach (int k in (int[])[-1, 0, 1])
        {
            // A dish with three claws for each heart.
            b.Add(Solid.Turned([new(0, 0), new(.10f, 0), new(.045f, .05f), new(.04f, .10f), new(.13f, .15f), new(.17f, .22f), new(.155f, .22f), new(.11f, .165f), new(0, .14f)], 22, 40).Mesh, CreateTranslation(k * .5f, 1.05f, 1.55f), _ => brass);
        }
        foreach (var (x, z) in ((float, float)[])[(-1.68f, -1.68f), (1.68f, -1.68f), (-1.68f, 1.68f), (1.68f, 1.68f)])
            foreach (float y in (float[])[.08f, 2.4f]) b.Add(Solid.RoundedBox(new(.18f, .1f, .18f), .012f, 2).Mesh, CreateTranslation(x, y, z), _ => dark);
        _iron = b.Build(new PbrMaterial(Vector4.One, 1, .38f));
        var leather = new PbrMaterial(Vector4.One, 0, .62f);
        _gloveRight = Shapes.Glove().With(leather);
        _gloveLeft = Shapes.Glove(_gloveRight);
        foreach (string model in Works.Models.Keys) _props.Add((model, Shapes.Model(model), new(Math.Max(1, Works.Loose.Count(l => l.Model == model)))));
        var burning = Works.Lanterns.Select(l => new Instance(CreateScale(1.25f) * CreateRotationY(l.At.X * 3) * CreateTranslation(l.At), Vector4.One)).ToArray();
        _lanterns = [.. _lantern.Select(m => new Batch(m, burning) { StaticTransforms = true, Passes = RenderPass.Color, Id = "lantern" })];
        var at = CreateScale(1.12f, 1.7f, 1.35f) * CreateFromQuaternion(Works.Solids[^1].Turn) * CreateTranslation(ProjectGame.Box + new Vector3(0, -.05f, 0));
        _box = [.. Shapes.Model("crate").Select(m => new Batch(m, [new(at, new(.8f, .5f, .4f, 1))]) { StaticTransforms = true, Id = "box" })];
    }

    private static Instance Grown(Cap c)
    {
        var up = Vector3.Normalize(Vector3.Lerp(c.Out, Vector3.UnitY, .65f));
        float turn = c.Seed % 628 / 100f;
        var tint = c.At.X < -20 ? new Vector3(.10f, .85f, .55f) : c.At.Y < -8 ? new Vector3(.45f, .3f, 1) : new Vector3(.12f, .62f, .95f);
        return new(CreateScale(c.Size) * CreateRotationY(turn) * CreateFromQuaternion(ProjectGame.Between(Vector3.UnitY, up)) * CreateTranslation(c.At - c.Out * .04f), new(tint, 1.1f));
    }

    /// <summary>What wet stone reflects where the screen has no answer: a dim blue room.</summary>
    private static EnvironmentMap Around()
    {
        const int size = 32;
        var pixels = new Vector3[size * 2 * size];
        for (int v = 0; v < size; v++)
            for (int u = 0; u < size * 2; u++)
            {
                float y = Sin((.5f - (v + .5f) / size) * PI), a = u * PI / size;
                float patch = Pow(.5f + .5f * Sin(a * 3 + 1.3f * Sin(a * 2)), 4) * Exp(-6 * (y - .1f) * (y - .1f));
                pixels[v * size * 2 + u] = Vector3.Lerp(new(.010f, .012f, .015f), new(.012f, .021f, .035f), Math.Clamp(y + .5f, 0, 1)) + new Vector3(.02f, .06f, .11f) * patch;
            }
        return EnvironmentMap.Bake(size * 2, size, pixels, size, samples: 32);
    }

    private static ImpactEffect Burst(Vector3 tint) => new()
    {
        Ribbons = new() { Count = 16, Spread = 1.4f, Speed = new(2, 6.5f), Lifetime = new(.2f, .55f), Drag = 1.6f, Length = .04f, Width = .014f, HeadColor = Vector3.Lerp(tint, Vector3.One, .5f) * 9, TailColor = tint * 3 },
        Particles =
        [
            new(new ParticleEffect
            {
                Capacity = 90, Bursts = [new(0, 90)], Lifetime = new(.7f, 2.6f), Shape = ParticleShape.Sphere, ShapeSize = new(.3f), Spread = 1.6f, Speed = new(.3f, 3.4f), Drag = 2.2f, Gravity = new(0, -.5f, 0),
                Size = new(.010f, .034f), Opacity = new(1, 1, .7f, 0), StartColor = Vector3.Lerp(tint, Vector3.One, .35f) * 9, EndColor = tint * 2.5f, Stretch = .012f
            })
        ],
        Light = new(tint * 5, 7, .5f, .3f)
    };

    public void Begin(ProjectGame game)
    {
        (_for, _run, _seen, _last) = (game, game.Run_, 0, 0);
        _ground?.Dispose();
        _ground = new(game.Ground, m => m switch { Cave.Rubble => new(1, 0, 0, 1), Cave.Fresh => new(0, 1, 0, 1), Cave.Vein => new(0, 0, 1, 1), Cave.Hard => new(0, 0, 0, 0), _ => new(0, 0, 0, 1) }) { Shading = Shapes.CaveRock, ShadowError = .1f };
        _water = new(game.Lake) { Sea = new(new(.55f, .16f, .11f), new(.006f, .045f, .06f), .03f, 0, .6f) };
        _effects.Clear();
        _fuses.Clear();
    }

    private static float Noise(float t)
    {
        float i = Floor(t), f = t - i;
        static float H(float n) => (Sin(n * 127.1f) * 43758.55f % 1 + 1) % 1;
        return float.Lerp(H(i), H(i + 1), f * f * (3 - 2 * f));
    }

    /// <summary>A picture with one of each thing in it, so that all of their shaders are built.</summary>
    public Scene Rehearse(ProjectGame game, CameraPose camera, float aspect)
    {
        Begin(game);
        var way = Vector3.Normalize(camera.Target - camera.Eye);
        float seconds = game.Tick / 60f;
        ulong id = ulong.MaxValue - 100;
        foreach (var effect in (ImpactEffect[])[_dust, _thud, _sparksHit, _hot, _blast, _cloud, _bloom, .. _bursts])
            _effects.Record(new(id++, seconds - .12f, camera.Eye + way * 1.4f, -way, default, 5), effect);
        _everything = true;
        var scene = Draw(game, camera, aspect, 1, true);
        _everything = false;
        return scene;
    }

    public Scene Draw(ProjectGame game, CameraPose camera, float aspect, float blend, bool hands)
    {
        if (_for != game || _run != game.Run_) Begin(game);
        var eye = camera.Eye;
        var way = Vector3.Normalize(camera.Target - camera.Eye);
        float seconds = (float)((game.Tick - 1 + blend) / 60.0);
        var batches = _scene.Batches;
        batches.Clear();
        _lights.Clear();
        _scene.ViewProjection = camera.ViewProjection(aspect, .03f, 150);
        _scene.Lighting = new(Identity, new(eye, seconds), new(0, 1, 0, 1), default, default);
        _scene.SunLight = default;
        _scene.Environment = new(_around, Intensity: 2.2f);
        _scene.HdrExposure = 1.35f;
        // Mist lies on the lake and in the garden.
        _scene.Atmosphere = new()
        {
            Density = .016f, Falloff = 0, Ambient = new(.004f, .008f, .014f), SunIntensity = 0, LocalLights = .55f, Distance = 60, Anisotropy = .35f, HalfResolution = true,
            Volumes =
            [
                FogVolume.Box(new(5, Cave.Water + .5f, -49), new(13, .8f, 12), .09f, new(.7f, .85f, .95f), .8f) with { Drift = new(.12f, .02f, .05f) },
                FogVolume.Box(new(-31, -1.6f, -39), new(9, .9f, 8), .07f, new(.7f, .95f, .85f), .8f) with { Drift = new(.05f, .02f, .1f) },
                FogVolume.Box(new(-4, -15.4f, -82), new(12, 1.1f, 11), .10f, new(.8f, .75f, .95f), .8f) with { Drift = new(.08f, .02f, -.05f) }
            ]
        };
        Lift(game, seconds, batches, blend);
        Crystals(game, eye, seconds, batches, blend);
        Pieces(game, seconds, batches, blend);
        batches.Add(new(_frames, [new(Identity, Vector4.One)]) { StaticTransforms = true, Id = "timber" });
        batches.AddRange(_lanterns);
        batches.AddRange(_box);
        foreach (var grove in _groves) batches.Add(grove);
        if (hands) Hands(game, camera, way, blend, batches);
        Lamp(game, eye, way, seconds, blend, hands);
        Effects(game, eye, seconds, blend);
        _scene.LocalLights = [.. _lights];
        // After the lamps, because they choose which ground throws shadows.
        _ground!.AppendVisible(_scene, 1600, 900);
        _water!.Append(_scene, blend);
        _scene.SortTransparent(eye);
        Mood(game, blend);
        return _scene;
    }

    private void Mood(ProjectGame game, float blend)
    {
        float t = game.Since + blend;
        // The shaft is dim on the way down. On the way up the day comes closer until it is all there is.
        float day = game.Now is Phase.Leave or Phase.Over ? Math.Clamp((t - ProjectGame.LeaveTicks + 190) / 200, 0, 1) : 0;
        float ride = game.Now == Phase.Ride ? Math.Clamp((t - 430) / 110, 0, 1) : 1;
        _scene.HdrExposure = 1.35f * (game.Now is Phase.Leave or Phase.Over ? .7f : .34f + .66f * ride * ride) * (1 + 11 * day * day * day);
        _scene.Lens = new(Vignette: .3f);
        _scene.PostTint = game.Now switch
        {
            Phase.Ride => new Vector3(Math.Clamp(t / 70, 0, 1)),
            _ => null
        };
    }

    private void Lamp(ProjectGame game, Vector3 eye, Vector3 way, float seconds, float blend, bool hands)
    {
        var right = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY));
        // The lamp on the helmet. It sits beside the eyes, so that things throw shadows that can be seen.
        // Its beam opens up over a distance: a wall in front of the nose does not burn out.
        float ahead = game.Ground.Raycast(eye, way, 7, out var wall) ? wall.Distance : 7;
        float step = Math.Clamp(MathF.Abs(seconds - _lampAt) * 7, 0, 1);
        (_lampFar, _lampAt) = (float.Lerp(_lampFar, ahead, step), seconds);
        float beam = .22f + .78f * Math.Clamp((_lampFar - .8f) / 6, 0, 1);
        if (hands) _lights.Add(LocalLight.Spot(eye + right * .16f + new Vector3(0, .17f, 0), Warm * 34 * beam, 34, Vector3.Normalize(way + new Vector3(0, -.03f, 0)), 0.10f, .74f, shadows: true) with { Scatter = .1f, Layers = LocalLight.AllLayers & ~Mine });
        else _lights.Add(LocalLight.Spot(eye + right * .3f + new Vector3(0, .3f, 0), Warm * 30, 34, way, .2f, .8f, shadows: true) with { Scatter = .1f });
        // What the player holds would burn out in its beam, so it gets a small light of its own.
        if (hands) _lights.Add(LocalLight.Point(eye + right * -.12f + new Vector3(0, .22f, 0) + way * .02f, Warm * .10f, 2) with { Scatter = 0, Layers = Mine });
        // Eyes that are used to the dark make out what is close.
        _lights.Add(LocalLight.Point(eye - way * .3f + new Vector3(0, .4f, 0), new Vector3(.42f, .5f, .62f) * .55f, 7) with { Scatter = 0, Specular = 0, Layers = LocalLight.AllLayers & ~Mine });
        for (int i = 0; i < Works.Lanterns.Length; i++)
        {
            var lantern = Works.Lanterns[i];
            float power = 4.2f * (1 + .22f * (Noise(seconds * 7 + i * 13) - .5f) + .08f * (Noise(seconds * 21 + i * 5) - .5f));
            var at = lantern.At + new Vector3(0, .17f, 0);
            _flames[i] = new(CreateScale(.014f, .030f + .008f * Noise(seconds * 9 + i), .014f) * CreateTranslation(at), Vector4.One);
            _lights.Add(LocalLight.Point(at, Flame * power, 9.5f, shadows: Vector3.DistanceSquared(at, eye) < 190) with { Scatter = .8f });
        }
        float deck = game.DeckAt(blend);
        var lamp = new Vector3(1.35f, deck + 2.1f, -1.35f);
        _flames[Works.Lanterns.Length] = new(CreateScale(.014f, .033f, .014f) * CreateTranslation(lamp + new Vector3(0, .17f, 0)), Vector4.One);
        _lights.Add(LocalLight.Point(lamp + new Vector3(-.06f, .1f, .06f), Flame * 4.4f, 9, shadows: true) with { Scatter = .7f });
        // Day falls into the shaft from far above.
        _lights.Add(LocalLight.Spot(new(.7f, 47, .5f), new Vector3(.75f, .88f, 1) * 900, 46, new(-.02f, -1, -.012f), .02f, .07f, shadows: true) with { Scatter = 1.2f });
        _scene.Batches.Add(_flames.Bind(_flame, RenderPass.Color) with { Id = "flames" });
    }

    private void Lift(ProjectGame game, float seconds, List<Batch> batches, float blend)
    {
        float y = game.DeckAt(blend);
        _deck[0] = new(CreateTranslation(0, y, 0), Vector4.One);
        batches.Add(_deck.Bind(_lift) with { Id = "lift" });
        batches.Add(_deck.Bind(_iron) with { Id = "lift" });
        foreach (var part in _lantern)
        {
            batches.Add(new(part, [new(CreateScale(1.25f) * CreateTranslation(1.35f, y + 2.1f, -1.35f), Vector4.One)]) { Passes = RenderPass.Color, Id = "lamp" });
        }
        for (int i = 0; i < 3; i++)
        {
            var heart = game.Hearts[i];
            float age = (game.Tick - heart.Since - 1 + blend) / 60f, beat = Pow(.5f + .5f * Sin(seconds * 2.2f + i * 2), 3);
            var at = Vector3.Lerp(heart.Before, heart.At, blend) + new Vector3(0, .05f * Sin(seconds * 1.3f + i), 0);
            float size = 1;
            if (heart.State == HeartState.Placed)
            {
                int k = game.Hearts.Count(h => h.State == HeartState.Placed && h.Since < heart.Since);
                float t = Math.Clamp(age / .5f, 0, 1);
                t = t * t * (3 - 2 * t);
                at = Vector3.Lerp(game.Eye + new Vector3(0, -.5f, 0), new((k - 1) * .5f, y + 1.45f, 1.55f), t) + new Vector3(0, .5f * Sin(t * PI), 0);
                size = .72f;
            }
            else if (heart.State == HeartState.Carried) size = Math.Clamp(1 - age * 5, 1e-4f, 1);
            _hearts[i] = new(CreateScale(size * (.95f + .08f * beat)) * CreateRotationY(seconds * .35f + i) * CreateRotationX(.3f) * CreateTranslation(at), new(new Vector3(1, .40f, .07f) * (1 + 1.1f * beat) * Eased(Vector3.Distance(at, game.Eye)), 0));
            if (size > .01f) _lights.Add(LocalLight.Point(at + new Vector3(0, .1f, 0), new Vector3(1, .47f, .13f) * (heart.State == HeartState.Placed ? 4 : 8) * (.8f + .5f * beat) * Eased(Vector3.Distance(at, game.Eye)), 11, shadows: Vector3.DistanceSquared(at, game.Eye) < 200) with { Scatter = Eased(Vector3.Distance(at, game.Eye)) });
        }
        batches.Add(_hearts.Bind(_heart, RenderPass.Color) with { Id = "hearts" });
    }

    /// <summary>Eyes close a little in front of a bright thing, so it does not burn out when it fills the view.</summary>
    private static float Eased(float far) => .24f + .76f * Math.Clamp((far - 1) / 6, 0, 1);

    private void Crystals(ProjectGame game, Vector3 eye, float seconds, List<Batch> batches, float blend)
    {
        Span<int> used = stackalloc int[_clusters.Length];
        foreach (var c in game.Clusters)
        {
            int k = c.Sprout.Seed % _clusters.Length;
            var s = c.Sprout;
            var tint = Tints[(int)s.Hue];
            float hit = Exp(-(game.Tick - c.StruckAt - 1 + blend) / 9f), cracked = c.Cracks / (float)c.Strength;
            float shake = hit * .035f * Sin((game.Tick + blend) * 2.6f);
            _crystals[k][used[k]++] = c.Broken ? new(Gone, Vector4.One)
                : new(CreateScale(s.Size) * CreateRotationY(s.Seed % 628 / 100f) * CreateRotationX(shake) * CreateFromQuaternion(ProjectGame.Between(Vector3.UnitY, s.Out)) * CreateTranslation(s.At - s.Out * .06f), new(tint * (1 + 1.4f * hit) * Eased(Vector3.Distance(s.At, eye)), MathF.Min(1, cracked * .5f + hit * .7f)));
            if (c.Broken) continue;
            float far = Vector3.Distance(s.At, eye), range = 4 + 4.6f * s.Size;
            if (far > 60) continue;
            float breath = (.9f + .1f * Sin(seconds * .8f + s.At.X + s.At.Z)) * Eased(far);
            _lights.Add(LocalLight.Point(s.At + s.Out * (.62f * s.Size), Vector3.Lerp(tint, Vector3.One, .08f) * (3.6f * s.Size * s.Size + 1.4f) * (s.Hue == Hue.Green ? .55f : s.Hue == Hue.Blue ? 1.35f : 1) * breath * (1 + 1.5f * hit), range * 1.25f, shadows: s.Size > 1.6f && far < 26) with { Scatter = Eased(far), Specular = .6f, Layers = LocalLight.AllLayers & ~Lit });
        }
        for (int k = 0; k < used.Length; k++) batches.Add(_crystals[k].Bind(_clusters[k], RenderPass.Color) with { Layers = Lit, Id = "crystals" });
        // Groups of mushrooms share a light.
        foreach (var (at, tint, power) in Glows)
            if (Vector3.DistanceSquared(at, eye) < 1600) _lights.Add(LocalLight.Point(at, tint * power, 5.5f) with { Scatter = .8f, Specular = .4f, Layers = LocalLight.AllLayers & ~Lit });
    }

    private static readonly (Vector3 At, Vector3 Tint, float Power)[] Glows = [.. Cave.Caps.GroupBy(c => ((int)Floor(c.At.X / 3.6f), (int)Floor(c.At.Z / 3.6f), c.At.Y < -8)).Select(g =>
        (g.Aggregate(Vector3.Zero, (a, c) => a + c.At + c.Out * c.Size) / g.Count() + new Vector3(0, .15f, 0), g.First().At.X < -20 ? new Vector3(.12f, .9f, .6f) : g.Key.Item3 ? new Vector3(.45f, .3f, 1) : new Vector3(.12f, .6f, .95f), MathF.Min(1.3f, .25f + g.Sum(c => c.Size) * .3f)))];

    private void Pieces(ProjectGame game, float seconds, List<Batch> batches, float blend)
    {
        Span<int> chips = stackalloc int[3], shards = stackalloc int[3];
        int glows = 0;
        foreach (var bit in game.Bits)
        {
            int k = bit.Seed % 3;
            var at = Vector3.Lerp(bit.Before, bit.Now, blend);
            var turn = CreateFromQuaternion(Quaternion.Slerp(bit.TurnBefore, bit.Turn, blend));
            float age = (game.Tick - bit.Born + blend) / 60f;
            if (bit.Kind == BitKind.Chip)
            {
                if (chips[k] >= _rubble[k].Count) continue;
                float size = bit.Size * Math.Clamp((14 - age) * 1.5f, 1e-4f, 1);
                _rubble[k][chips[k]++] = new(CreateScale(size) * turn * CreateTranslation(at), new(new Vector3(.24f + .2f * (bit.Seed % 97) / 97f), 1));
                continue;
            }
            if (shards[k] >= _splinters[k].Count) continue;
            var tint = Tints[(int)bit.Hue] * (bit.FlyAt >= 0 ? 1.5f : .9f) * Eased(Vector3.Distance(at, game.Eye));
            // What flies to the player gets smaller, so that it does not fill the view.
            float wide = bit.FlyAt >= 0 ? .7f * Math.Clamp((Vector3.Distance(at, game.Eye) - .25f) / 2, .12f, 1) : 1;
            _splinters[k][shards[k]++] = new(CreateScale(bit.Size * wide) * turn * CreateTranslation(at), new(tint, .1f));
            if (++glows <= 14) _lights.Add(LocalLight.Point(at, Tints[(int)bit.Hue] * (bit.FlyAt >= 0 ? .3f : .25f), 2.6f) with { Scatter = .3f, Specular = 0, Layers = LocalLight.AllLayers & ~(Lit | Mine) });
        }
        for (int k = 0; k < 3; k++)
        {
            for (int i = chips[k]; i < _rubble[k].Count; i++) _rubble[k][i] = new(Gone, Vector4.One);
            for (int i = shards[k]; i < _splinters[k].Count; i++) _splinters[k][i] = new(Gone, Vector4.One);
            if (chips[k] > 0 || _everything) batches.Add(_rubble[k].Bind(_chips[k], RenderPass.Color) with { Id = "chips" });
            if (shards[k] > 0 || _everything) batches.Add(_splinters[k].Bind(_shards[k], RenderPass.Color) with { Layers = Lit, Id = "shards" });
        }
        foreach (var (model, parts, place) in _props)
        {
            int k = 0;
            foreach (var thing in game.LooseThings)
                if (thing.Model == model) place[k++] = new(CreateTranslation(-thing.Offset) * CreateFromQuaternion(Quaternion.Slerp(thing.TurnBefore, thing.Turn, blend)) * CreateTranslation(Vector3.Lerp(thing.Before, thing.Now, blend)), Vector4.One);
            foreach (var part in parts) batches.Add(place.Bind(part) with { Id = model });
        }
        for (int i = 0; i < _sticks.Count; i++)
        {
            if (i >= game.Sticks.Count) { _sticks[i] = _sparks[i] = new(Gone, Vector4.One); continue; }
            var stick = game.Sticks[i];
            var pose = CreateFromQuaternion(Quaternion.Slerp(stick.TurnBefore, stick.Turn, blend)) * CreateTranslation(Vector3.Lerp(stick.Before, stick.Now, blend));
            _sticks[i] = new(pose, Vector4.One);
            var tip = Vector3.Transform(new(.035f, .175f, .01f), pose);
            float t = (game.Tick - stick.Born + blend) / ProjectGame.FuseTicks, flicker = .7f + .6f * Noise(seconds * 31 + i);
            _sparks[i] = new(CreateScale(.014f * flicker) * CreateTranslation(tip), Vector4.One);
            // It blinks faster and faster toward its end.
            float blink = .5f + .5f * Sin(60 * t * t * t);
            _lights.Add(LocalLight.Point(tip + new Vector3(0, .06f, 0), new Vector3(1, .5f, .18f) * (1.6f + 5 * t * blink) * flicker, 6, shadows: true));
            if (!_fuses.TryGetValue(stick.Body, out var fuse)) _fuses[stick.Body] = fuse = new(EffectLibrary.Embers(.12f) with { Rate = 60, Capacity = 60, Speed = new(.6f, 2.2f), Lifetime = new(.12f, .4f), Spread = 1.4f, Size = new(.006f, .014f), StartColor = new(14, 8, 3) }, (uint)stick.Body, tip, seconds);
            fuse.Position = tip;
        }
        batches.Add(_sticks.Bind(_stick) with { Id = "dynamite" });
        batches.Add(_sparks.Bind(_spark, RenderPass.Color) with { Id = "dynamite" });
    }

    private void Effects(ProjectGame game, Vector3 eye, float seconds, float blend)
    {
        foreach (var mark in game.Marks)
        {
            if (mark.Id <= _seen) continue;
            _seen = mark.Id;
            float at = (mark.Tick - 1) / 60f;
            void Show(ImpactEffect effect, int layer = 0) => _effects.Record(new((ulong)(mark.Id * 4 + layer), at, mark.At, mark.Out, default, (uint)mark.Id), effect);
            switch (mark.Kind)
            {
                case "dig": Show(_dust); break;
                case "vein": Show(_dust); Show(_hot, 1); break;
                case "put": Show(_thud); break;
                case "clink": Show(_sparksHit); break;
                case "ring": Show(_hot); break;
                case "shatter": Show(_bursts[(int)mark.Hue]); break;
                case "blast": Show(_blast); Show(_cloud, 1); break;
                case "heart" or "placed": Show(_bloom); break;
            }
        }
        _effects.Advance(seconds);
        _effects.Draw(_scene);
        _lights.AddRange(_effects.Lights());
        if (seconds < _last || seconds > _last + 5) { _motes = new(EffectLibrary.Motes(new(7, 4, 7), 260), 3, eye, MathF.Max(0, seconds - 6)); _fuses.Clear(); }
        _last = seconds;
        _motes.Position = eye;
        _motes.Advance(seconds);
        _motes.Draw(_scene);
        foreach (var (body, fuse) in _fuses.ToArray())
        {
            if (game.Sticks.All(s => s.Body != body)) { _fuses.Remove(body); continue; }
            fuse.Advance(seconds);
            fuse.Draw(_scene);
        }
    }

    private readonly record struct Hold(Vector3 At, float Tilt, float Turn, float Roll, float Twist)
    {
        public static Hold Mix(Hold a, Hold b, float t)
        {
            t = Math.Clamp(t, 0, 1);
            t = t * t * (3 - 2 * t);
            return new(Vector3.Lerp(a.At, b.At, t), float.Lerp(a.Tilt, b.Tilt, t), float.Lerp(a.Turn, b.Turn, t), float.Lerp(a.Roll, b.Roll, t), float.Lerp(a.Twist, b.Twist, t));
        }
    }

    private void Hands(ProjectGame game, CameraPose camera, Vector3 way, float blend, List<Batch> batches)
    {
        // The pick at rest, drawn back, in the rock, and away.
        Hold rest = new(new(.40f, -.50f, -.66f), .30f, 0, .16f, -.75f), back = new(new(.36f, -.30f, -.62f), -.22f, -.12f, -.05f, -.2f), hit = new(new(.20f, -.42f, -.72f), 1.05f, .06f, .20f, 0), away = new(new(.40f, -.92f, -.45f), .9f, -.3f, .6f, -.6f);
        float t = game.Swing < 0 ? -1 : game.Swing + blend;
        var hold = rest;
        if (t >= 0)
        {
            float blow = ProjectGame.BlowAt, end = ProjectGame.SwingTicks;
            if (t < 6) hold = Hold.Mix(rest, back, t / 6);
            else if (t < blow) { float k = (t - 6) / (blow - 6); hold = Hold.Mix(back, hit, k * k); }
            else if (t < blow + 5) hold = Hold.Mix(hit, hit with { Tilt = 1.02f, At = hit.At + new Vector3(0, .015f, .03f) }, (t - blow) / 5);
            else hold = Hold.Mix(hit with { Tilt = 1.02f, At = hit.At + new Vector3(0, .015f, .03f) }, rest, (t - blow - 5) / (end - blow - 5));
        }
        float busy = MathF.Max(Bump((game.Tick - game.ThrowAt - 1 + blend) / 26f), .55f * Bump((game.Tick - game.FillAt - 1 + blend) / 15f));
        if (game.Now != Phase.Play) busy = game.Now == Phase.Ride ? 1 - Math.Clamp((game.Since - ProjectGame.RideTicks + 60) / 50f, 0, 1) : Math.Clamp(game.Since / 40f, 0, 1);
        hold = Hold.Mix(hold, away, busy);
        static float Bump(float x) => x is < 0 or > 1 ? 0 : Sin(x * PI);

        var lag = game.Lag(blend);
        float bob = game.Bob(blend), breath = Sin((game.Tick + blend) * .028f);
        var at = hold.At + new Vector3(-lag.X * .5f + .011f * Sin(bob), .009f * Cos(bob * 2) + lag.Y * -.3f + .004f * breath, 0);
        var pose = CreateRotationX(-hold.Tilt) * CreateRotationZ(hold.Roll) * CreateRotationY(hold.Turn - lag.X) * CreateTranslation(at);
        var right = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY));
        var up = Vector3.Cross(right, way);
        // Small and close to the eye, so that it never pokes into a wall.
        const float size = .42f;
        var world = new Matrix4x4(right.X, right.Y, right.Z, 0, up.X, up.Y, up.Z, 0, -way.X, -way.Y, -way.Z, 0, 0, 0, 0, 1) * CreateScale(size) * CreateRotationX(0) * CreateTranslation(camera.Eye);
        _tool[0] = new(CreateRotationY(PI / 2 + hold.Twist) * pose * world, Vector4.One);
        foreach (var part in _pick) batches.Add(_tool.Bind(part, RenderPass.Color) with { Layers = Mine, Id = "pick" });
        // The arm keeps its direction while the pick turns in the fist.
        var wrist = CreateRotationX((hold.Tilt - rest.Tilt) * .85f);
        _hands[0] = new(CreateScale(1.12f) * CreateRotationY(-.35f) * wrist * CreateTranslation(0, .16f, 0) * pose * world, Vector4.One);
        _hands2[0] = new(CreateScale(1.12f) * CreateRotationY(.45f) * wrist * CreateTranslation(0, -.16f, 0) * pose * world, Vector4.One);
        batches.Add(_hands.Bind(_gloveRight, RenderPass.Color) with { Layers = Mine, Id = "hands" });
        batches.Add(_hands2.Bind(_gloveLeft, RenderPass.Color) with { Layers = Mine, Id = "hands" });
    }
}
