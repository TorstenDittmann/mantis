// A hammer blow that feels heavy: anticipation, hit stop, camera shake, sparks, dust, a dent that springs back and three layers of sound.
// Press the action to strike. The second blow of the replay lands harder than the first, with the same code.
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

public sealed class ProjectGame : CommandGame
{
    // Ticks of a swing: draw back, fall, stay down, lift again.
    private const int Raise = 22, Fall = 6, Rest = 16, Lift = 26;
    private static readonly Vector3 Anvil = new(0, .8f, 0);
    private static readonly ImpactEffect Sparks = EffectLibrary.Sparks(1.6f, floor: 0), Dust = EffectLibrary.Dust(.9f, new(.35f, .3f, .25f), floor: 0);
    private static readonly Spring Dent = new(Hertz: 7, Damping: .25f);

    private readonly GameClock _clock = new();
    private readonly CameraShake _shake = new();
    private CameraDirector _camera = null!;
    private readonly List<ImpactEvent> _blows = [];
    private double _started;
    private bool _swinging, _landed;
    private int _count;
    private float _squash, _squashSpeed, _squashBefore;

    public override string Title => "Impact";
    public override string ActionLabel => "Strike";
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick == 300;
    public override Replay<PlayerCommand> CommandReplay { get; } = new([new(40, new(Pressed: PlayerButtons.Fire)), new(160, new(Pressed: PlayerButtons.Fire)), new(300, default)]);

    protected override void OnReset()
    {
        _clock.Reset();
        _shake.Clear();
        _blows.Clear();
        _camera = new(CameraRig.Fixed(new(2.6f, 2.1f, 3.4f), .7f), new(new(0, -.5f, 0)));
        (_started, _swinging, _landed, _count, _squash, _squashSpeed, _squashBefore) = (0, false, false, 0, 0, 0, 0);
    }

    protected override void OnCommand(PlayerCommand input)
    {
        _clock.Advance();
        Audio.Speed = _clock.SoundSpeed;
        if (!_swinging && (input.Pressed & (PlayerButtons.Fire | PlayerButtons.Use)) != 0)
        {
            (_swinging, _landed, _started) = (true, false, _clock.Time);
            Emit(new("raised", "hammer"));
        }
        double at = _clock.Time - _started;
        if (_swinging && !_landed && at >= Raise + Fall) Land();
        if (_swinging && at >= Raise + Fall + Rest + Lift) _swinging = false;
        _squashBefore = _squash;
        Dent.Step(ref _squash, ref _squashSpeed, 0, _clock.Seconds);
        _camera.Tick(new(new(0, -.5f, 0)));
        _shake.Tick();
    }

    private void Land()
    {
        _landed = true;
        _count++;
        float force = MathF.Min(1, .45f * _count);
        // Everything stands still for a moment, and the eye reads that as weight.
        _clock.HitStop(3 + (int)(5 * force));
        _shake.Add(Shake.Hit, force, push: new(0, -.06f * force, 0));
        _squashSpeed = 5 * force;
        _blows.Add(new((ulong)_count, (float)Tick / 60, Anvil, Vector3.UnitY, Seed: (uint)_count));
        Emit(new("struck", "anvil", force > .7f ? "hard" : null));
    }

    public override SpatialSound? SpatialSoundFor(GameEvent item) => item.Kind switch
    {
        "struck" => new(Clips.Blow, Anvil, Volume: item.Reason == "hard" ? 1 : .55f, ReferenceDistance: 4, Pitch: item.Reason == "hard" ? .88f : 1),
        "raised" => new(Clips.Whoosh, Anvil, Volume: .5f, ReferenceDistance: 4),
        _ => null
    };

    private static class Clips
    {
        private static readonly Random Dice = new(4);
        internal static readonly SoundClip Whoosh = SoundClip.Sweep(260, 150, 480, .95f, .1f);
        // Low for the weight, noise for the contact, a ring for the material. One of them alone would sound thin.
        internal static readonly SoundClip Blow = new([.. Enumerable.Range(0, SoundClip.SampleRate * 3 / 2).Select(i =>
        {
            float t = (float)i / SoundClip.SampleRate, ring = 0;
            float weight = MathF.Sin(MathF.Tau * (52 * t + 1.6f * (1 - MathF.Exp(-t * 28)))) * MathF.Exp(-t * 11);
            float contact = (Dice.NextSingle() * 2 - 1) * MathF.Exp(-t * 170);
            // Metal rings at tones that are no multiples of each other, and the high ones die first.
            foreach (var (hz, loud, fade) in ((float, float, float)[])[(523, .5f, 3.2f), (1187, .4f, 4.5f), (2093, .3f, 7), (3391, .22f, 11), (5077, .15f, 18)])
                ring += MathF.Sin(MathF.Tau * hz * t) * loud * MathF.Exp(-t * fade);
            return MathF.Tanh(.75f * weight + .5f * contact + .28f * ring);
        })]);
    }

    public override Rumble? RumbleFor(GameEvent item) => item.Kind == "struck" ? new(.9f, .5f, 180) : null;
    public override AudioListener Listener => new(_camera.Pose.Eye, Vector3.UnitX);

    public override JsonObject State => new()
    {
        ["hammer"] = new JsonObject { ["blows"] = _count, ["swinging"] = _swinging },
        ["world"] = new JsonObject { ["rate"] = _clock.Rate, ["time"] = Math.Round(_clock.Time, 3) }
    };

    // The angle of the hammer, from 0 on the anvil to 1 fully raised.
    private static float Raised(double at)
    {
        if (at < Raise) return .35f + .65f * Easing.OutCubic((float)at / Raise);
        if (at < Raise + Fall) return 1 - Easing.InQuad((float)(at - Raise) / Fall);
        if (at < Raise + Fall + Rest) return 0;
        return .35f * Easing.Smooth((float)(at - Raise - Fall - Rest) / Lift);
    }

    private readonly Mesh _iron = Solid.RoundedBox(new(1.1f, .35f, .5f), .05f).With(new(new(.2f, .2f, .21f, 1), 1, .42f));
    private readonly Mesh _block = Solid.Cylinder(.42f, .62f).With(new(new(.12f, .065f, .03f, 1), 0, .85f));
    private readonly Mesh _head = Solid.RoundedBox(new(.26f, .28f, .52f), .03f).With(new(new(.28f, .28f, .3f, 1), 1, .33f));
    private readonly Mesh _handle = Solid.Cylinder(.035f, 1.5f).With(new(new(.2f, .1f, .04f, 1), 0, .6f));
    private readonly Mesh _floor = Solid.Box(new(20, 1, 20)).With(new(new(.07f, .06f, .055f, 1), 0, .9f));
    private readonly ImpactEffects _effects = new();

    // Sparks and dust need shaders of their own. Show them while the game loads, so that the first blow does not stutter.
    public override IEnumerable<Scene> Looks(bool is3D, float aspect)
    {
        var ahead = new ProjectGame();
        ahead.Reset();
        ahead.StepCommand(new(Pressed: PlayerButtons.Fire));
        while (ahead._blows.Count == 0) ahead.StepCommand(default);
        for (int i = 0; i < 3; i++) ahead.StepCommand(default);
        yield return ahead.Draw(is3D, aspect, 0, 1);
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        float seconds = (float)TickAt(blend) / 60;
        var moon = Vector3.Normalize(new(.4f, .8f, .3f));
        var scene = new Scene
        {
            ClearColor = new(.006f, .007f, .01f, 1), HdrExposure = .6f, Bloom = new(Threshold: 1.1f, Intensity: .4f), AmbientOcclusion = new(),
            SunLight = new(.16f, .2f, .3f), Atmosphere = new() { Density = .02f }
        };
        scene.Lighting = new(Lighting.DirectionalShadow(default, moon, 12), new(_camera.Pose.Eye, seconds), new(moon, 1), default, default);
        _camera.Apply(scene, aspect, blend, _shake);

        float squash = PortableMath.Lerp(_squashBefore, _squash, blend) * .6f, raised = Raised(_swinging ? _clock.TimeAt(blend) - _started : 1e9);
        scene.Batches.Add(new(_floor, [new(Matrix4x4.CreateTranslation(0, -.5f, 0), Vector4.One)]));
        scene.Batches.Add(new(_block, [new(Matrix4x4.CreateTranslation(0, .31f, 0), Vector4.One)]));
        scene.Batches.Add(new(_iron, [new(Matrix4x4.CreateTranslation(0, .175f, 0) * Matrix4x4.CreateScale(1 + squash * .4f, 1 - squash, 1 + squash * .4f) * Matrix4x4.CreateTranslation(0, .62f, 0), Vector4.One)]));
        // The hand is the pivot. The head lies on the anvil when the angle is zero.
        var swing = Matrix4x4.CreateRotationZ(-raised * 1.9f) * Matrix4x4.CreateTranslation(1.45f, Anvil.Y + .31f, 0);
        scene.Batches.Add(new(_handle, [new(Matrix4x4.CreateRotationZ(MathF.PI / 2) * Matrix4x4.CreateTranslation(-.75f, 0, 0) * swing, Vector4.One)]));
        scene.Batches.Add(new(_head, [new(Matrix4x4.CreateTranslation(-1.42f, 0, 0) * swing, Vector4.One)]));

        foreach (var blow in _blows)
        {
            _effects.Record(blow, Sparks);
            _effects.Record(blow with { Id = blow.Id + 1000 }, Dust);
        }
        _effects.Advance(seconds);
        _effects.Draw(scene);
        scene.LocalLights = [LocalLight.Point(new(-1.8f, 1.6f, 1.2f), new Vector3(9, 3.8f, 1.2f) * 1.4f, 9, shadows: true), .. _effects.Lights()];
        return scene;
    }
}
