// A street at night: moonlight, warm lamps with shadows, fog that carries the light, glowing windows, wet ground and slow drifting dust.
// Light is what makes a plain shape look good. Change one of the numbered steps in Draw at a time and look at the result.
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

public sealed class ProjectGame : CommandGame
{
    private static readonly Vector3[] Lamps = [new(-2.6f, 3.1f, 1), new(2.6f, 3.1f, -6), new(-2.6f, 3.1f, -13)];

    public override string Title => "Night";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick == 600;
    public override Replay<PlayerCommand> CommandReplay { get; } = new([new(600, default)]);
    protected override void OnReset() { }
    protected override void OnCommand(PlayerCommand input) { }
    public override JsonObject State => new() { ["street"] = new JsonObject { ["lamps"] = Lamps.Length } };

    // A quiet bed of wind. The sound example shows how to make rich ones.
    public override void Loops(AudioLoops loops) => loops.Add("wind", new(Wind, Volume: .6f + .3f * SeededNoise.Value(new Vector2(Tick / 180f, 0), 3), Group: AudioGroup.Ambience));
    private static readonly SoundClip Wind = SoundClip.Hum(6000, 50, noise: .97f, volume: .1f);

    private static Mesh Box(PbrMaterial material) => Solid.Box(Vector3.One).With(material);
    private static Mesh Glow(Vector3 light) => Box(new(new(.02f, .02f, .02f, 1), 0, 1, light));
    private readonly Mesh _brick = Box(new(Vector4.One, 0, .9f)), _wet = Box(new(Vector4.One, 0, .28f)), _iron = Box(new(new(.05f, .055f, .06f, 1), .6f, .5f));
    // An emissive color above 1 is what bloom picks up.
    private readonly Mesh _warm = Glow(new(1.5f, .62f, .17f)), _bulb = Glow(new(16, 8, 2.8f)), _sign = Glow(new(.3f, 5, 4));
    private readonly Instance[] _houses = Houses(), _stones = Stones(), _windows = Windows();
    private ParticleEmitter? _dust;

    private static Instance At(Vector3 center, Vector3 size, Vector3 color) => new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(center), new(color, 1));

    // Blocks of slightly different depth and tone catch the light at their edges. A flat wall would not.
    private static Instance[] Houses() => [.. from side in new[] { -1, 1 } from row in Enumerable.Range(0, 12) from i in Enumerable.Range(0, 26)
        where !IsWindow(side, row, i)
        let own = SeededNoise.At(i, row, side, 4)
        select At(new(side * (4.6f - .09f * own - (row % 4 == 3 ? .12f : 0)), .3f + row * .6f, 5 - i * 1.02f - row % 2 * .5f), new(1, .57f, .98f), new Vector3(.16f, .1f, .085f) * (.6f + .7f * own))];
    private static bool IsWindow(int side, int row, int i) => row % 4 is 1 or 2 && i % 5 == 2 && row / 4 < 3;
    private static Instance[] Windows() => [.. from side in new[] { -1, 1 } from row in Enumerable.Range(0, 12) from i in Enumerable.Range(0, 26)
        where IsWindow(side, row, i) && SeededNoise.At(i, row / 4, side, 11) > .45f
        select At(new(side * 4.7f, .3f + row * .6f, 5 - i * 1.02f - row % 2 * .5f), new(.9f, .6f, .9f), Vector3.One)];
    private static Instance[] Stones() => [.. from x in Enumerable.Range(-8, 17) from z in Enumerable.Range(0, 60)
        let own = SeededNoise.At(x, z, 6)
        select At(new(x * .52f + z % 2 * .26f, -.1f + .025f * own, 6 - z * .47f), new(.5f, .2f, .45f), new Vector3(.055f, .058f, .066f) * (.6f + .8f * own))];

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        float seconds = (float)TickAt(blend) / 60;
        var eye = new Vector3(.5f * MathF.Sin(seconds * .25f), 1.55f, 5.5f - .45f * seconds);
        var scene = new Scene { ViewProjection = new CameraPose(eye, eye + new Vector3(-.03f, .07f, -1), .95f).ViewProjection(aspect), ClearColor = new(.004f, .006f, .012f, 1) };

        // 1. A weak, cool main light. It shows the shapes that no lamp reaches.
        var moon = Vector3.Normalize(new(.35f, .9f, .4f));
        scene.Lighting = new(Lighting.DirectionalShadow(new(0, 2, -5), moon, 30), new(eye, seconds), new(moon, 1), default, default);
        scene.SunLight = new(.05f, .075f, .13f);
        scene.SunShadows = new() { Distance = 40 };

        // 2. Small, warm lights with a short range. Dark places between them make the bright ones count.
        float Flicker(int i) => i == 1 ? .8f + .3f * SeededNoise.Value(seconds * 9) : 1;
        scene.LocalLights =
        [
            .. Lamps.Select((lamp, i) => LocalLight.Point(lamp - new Vector3(MathF.Sign(lamp.X) * .1f, .25f, 0), new Vector3(13, 6.6f, 2.4f) * Flicker(i), 9, shadows: true)),
            LocalLight.Point(new(3.4f, 2.6f, 1.6f), new(.4f, 3.4f, 2.8f), 5)
        ];

        // 3. Fog shows the beams and separates near from far. 4. Darkness in the corners. 5. Glow around what is brighter than white.
        scene.Atmosphere = new() { Density = .035f, Falloff = .25f, Ambient = new(.004f, .006f, .011f) };
        scene.AmbientOcclusion = new(Radius: .6f, Intensity: 1.3f);
        scene.Bloom = new(Threshold: 1.1f, Intensity: .45f);
        // In stops: 1 is twice as bright as 0. A DaySky sets it by itself, and then a lamp needs another intensity.
        scene.HdrExposure = 1;

        scene.Batches.Add(new(_brick, _houses));
        scene.Batches.Add(new(_wet, _stones));
        scene.Batches.Add(new(_warm, _windows));
        scene.Batches.Add(new(_sign, [At(new(3.95f, 2.6f, 1.6f), new(.08f, .9f, .3f), Vector3.One)]));
        scene.Batches.Add(new(_iron, [.. Lamps.SelectMany(l => new[]
        {
            At(new(l.X, l.Y / 2, l.Z), new(.09f, l.Y, .09f), Vector3.One), At(l with { Y = .1f }, new(.24f, .35f, .24f), Vector3.One),
            At(l + new Vector3(0, .2f, 0), new(.42f, .06f, .42f), Vector3.One)
        })]));
        scene.Batches.Add(new(_bulb, [.. Lamps.Select(l => At(l + new Vector3(0, .05f, 0), new(.17f, .22f, .17f), Vector3.One))]));

        // 6. Something always moves, even when nothing happens. The dust started long before the game.
        if (_dust == null || seconds < _dust.Time) _dust = new(EffectLibrary.Motes(new(4, 2, 9), 260).Brighten(.5f), 7, new(0, 2, -4), start: -8);
        _dust.Advance(seconds);
        _dust.Draw(scene);
        return scene;
    }
}
