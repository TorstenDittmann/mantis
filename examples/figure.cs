// A person who walks, runs, jumps and lands without an animation file: the pose of every tick is computed from the speed.
// Bones, a stride, bent knees, a counter swing and a body that gives way after a fall. It is made of simple rounded shapes.
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

public sealed class ProjectGame : CommandGame
{
    private RigidWorld _world = null!;
    private CharacterCapsule _hero = null!;
    private Vector3 _before;
    private Vector2 _way;
    private float _facing;
    private readonly Walker _walker = new();

    public override string Title => "Figure";
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick == 420;

    // Stand, walk, run, jump over the beam, turn and stop.
    public override Replay<PlayerCommand> CommandReplay { get; } = new([.. Enumerable.Range(1, 420).Select(tick =>
        new ScheduledInput<PlayerCommand>(tick, tick switch
        {
            < 40 => default,
            < 160 => new(MoveX: 1),
            < 300 => new(MoveX: 1, Held: PlayerButtons.Sprint, Pressed: tick == 218 ? PlayerButtons.Jump : 0),
            < 390 => new(MoveX: -.5, MoveY: -.5),
            _ => default
        }))]);

    protected override void OnReset()
    {
        _world = new();
        _world.Add(RigidMotion.Static, [RigidShape.Box(new(40, .5f, 40))], new(0, -.5f, 0));
        _world.Add(RigidMotion.Static, [RigidShape.Box(new(.15f, .2f, 2))], new(3.4f, .2f, 0));
        _hero = new(_world, new(-6, 0, 0), new() { Climb = new() { JumpSpeed = 4.2f, Acceleration = 11 } });
        (_before, _way, _facing) = (_hero.Feet, default, PI / 2);
        _walker.Reset();
    }

    protected override void OnCommand(PlayerCommand input)
    {
        _before = _hero.Feet;
        var push = new Vector2((float)input.MoveX, -(float)input.MoveY);
        // The input is a wish. The body follows it over a few ticks, and that alone makes a figure look alive.
        var wish = push * ((input.Held & PlayerButtons.Sprint) != 0 ? 5 : 1.6f);
        _way += (wish - _way) * .14f;
        _hero.Move(new(_way, Jump: (input.Pressed & PlayerButtons.Jump) != 0));
        _world.Step();
        if (push != default)
        {
            float turn = IEEERemainder(Atan2(push.X, push.Y) - _facing, Tau);
            _facing = Round((_facing + Math.Clamp(turn * .2f, -.16f, .16f)) * 4096) / 4096;
        }
        // Presentation only: nothing in the simulation reads the walker.
        if (_walker.Update(_hero, _facing)) Emit(new("step", "hero"));
    }

    public override SpatialSound? SpatialSoundFor(GameEvent item) => item.Kind == "step" ? new(Step, _hero.Feet, Volume: .4f, ReferenceDistance: 4, Pitch: 1 + .12f * (Tick % 3 - 1)) : null;
    private static readonly SoundClip Step = SoundClip.Sweep(70, 160, 70, .7f, .25f);
    public override AudioListener Listener => new(_hero.Feet + new Vector3(0, 1.5f, 5), Vector3.UnitX);
    public override JsonObject State => new() { ["hero"] = new JsonObject { ["x"] = _hero.Feet.X, ["y"] = _hero.Feet.Y, ["z"] = _hero.Feet.Z, ["grounded"] = _hero.Grounded } };

    /// <summary>Turns speed into a pose. Angles are in radians around the figure's left, and a positive one swings forward.</summary>
    private sealed class Walker
    {
        private const float Dt = 1 / 60f, Thigh = .43f, Shin = .42f, Arm = .29f;
        internal readonly record struct Pose(float Facing, Vector3 Hips, float Lean, float Twist, Vector2 LeftLeg, Vector2 RightLeg, Vector2 LeftArm, Vector2 RightArm);
        private Pose _was, _now;
        private float _phase, _pace, _air, _dip, _dipSpeed;
        private bool _grounded;

        internal void Reset()
        {
            (_phase, _pace, _air, _dip, _dipSpeed, _grounded) = (0, 0, 0, 0, 0, true);
            _was = _now = Stand(PI / 2, 0);
        }

        /// <summary>Returns true when a foot comes down.</summary>
        internal bool Update(CharacterCapsule body, float facing)
        {
            var v = body.Velocity;
            float speed = Sqrt(v.X * v.X + v.Z * v.Z), cycle = .62f + .5f / (1 + speed);
            // Knees give way after a drop and push back up: a spring with little damping.
            if (body.Grounded && !_grounded) _dipSpeed -= .8f + 1.6f * _air;
            _dipSpeed += (-_dip * 150 - _dipSpeed * 15) * Dt;
            _dip = Math.Clamp(_dip + _dipSpeed * Dt, -.3f, .05f);
            _air = body.Grounded ? 0 : _air + Dt;
            _grounded = body.Grounded;
            _pace += (speed - _pace) * .2f;
            float before = _phase;
            if (body.Grounded) _phase += Dt / cycle * Math.Min(1, speed * 1.5f);
            (_was, _now) = (_now, Stand(facing, cycle));
            return body.Grounded && Floor(_phase * 2) > Floor(before * 2) && _pace > .4f;
        }

        private Pose Stand(float facing, float cycle)
        {
            float go = Easing.Smooth(Math.Clamp(_pace / 1.2f, 0, 1)), run = Easing.Smooth(Math.Clamp((_pace - 2) / 2, 0, 1)), fly = Easing.Smooth(Math.Clamp(_air / .15f, 0, 1));
            float hips = Mix(.868f, .848f - .02f * run, go) + Mix(.012f, .045f, run) * go * Cos(4 * PI * _phase + .6f) + _dip;
            // A foot stays on the ground while it moves back at the speed of the body, and then swings forward through the air.
            Vector2 Leg(float phase, float rest)
            {
                phase -= Floor(phase);
                float stance = Mix(.6f, .38f, run), stride = _pace * stance * cycle, along, height = 0;
                if (phase < stance) along = stride * (.5f - phase / stance);
                else
                {
                    float q = (phase - stance) / (1 - stance);
                    along = stride * (Easing.Smooth(q) - .5f);
                    height = Mix(.1f, .3f, run) * Sin(PI * q);
                }
                var foot = Vector2.Lerp(new(rest, 0), new(along, height), go);
                foot = Vector2.Lerp(foot, new(rest * 4 + .05f, .22f + rest), fly);
                // Two lengths and a distance give the knee.
                float x = foot.X, y = hips - .02f - foot.Y, reach = Math.Clamp(Sqrt(x * x + y * y), .3f, Thigh + Shin - .001f);
                float knee = PI - Acos((Thigh * Thigh + Shin * Shin - reach * reach) / (2 * Thigh * Shin));
                float hip = Atan2(x, y) + Asin(Math.Clamp(Shin * Sin(knee) / reach, -1, 1));
                return new(hip, -knee);
            }
            float swing = Cos(Tau * _phase) * go * Mix(.4f, .85f, run) * (1 - fly), elbow = Mix(.2f, 1.35f, run * go);
            return new(facing, new(0, hips, 0), Mix(.03f, .24f, run) * go - _dip * .9f, .13f * Cos(Tau * _phase) * go,
                Leg(_phase, .04f), Leg(_phase + .5f, -.04f), new(-swing - .5f * fly, elbow + .5f * fly), new(swing - .7f * fly, elbow + .5f * fly));
        }

        private static float Mix(float a, float b, float t) => a + (b - a) * t;

        /// <summary>Every part of the figure between two joints: from, to and a kind.</summary>
        internal IEnumerable<(string Part, Matrix4x4 Placement)> Parts(Vector3 feet, float blend)
        {
            Pose a = _was, b = _now;
            float facing = a.Facing + IEEERemainder(b.Facing - a.Facing, Tau) * blend, lean = Mix(a.Lean, b.Lean, blend), twist = Mix(a.Twist, b.Twist, blend);
            var root = Matrix4x4.CreateRotationY(facing) * Matrix4x4.CreateTranslation(feet);
            var hips = Matrix4x4.CreateTranslation(Vector3.Lerp(a.Hips, b.Hips, blend)) * root;
            var chest = Matrix4x4.CreateRotationY(twist) * Matrix4x4.CreateRotationX(lean) * Matrix4x4.CreateTranslation(0, .1f, 0) * hips;
            yield return ("hips", Matrix4x4.CreateRotationY(-twist) * hips);
            yield return ("chest", chest);
            yield return ("head", Matrix4x4.CreateRotationX(-lean * .7f) * Matrix4x4.CreateRotationY(-twist) * Matrix4x4.CreateTranslation(0, .47f, .01f) * chest);
            foreach (var (side, leg, arm) in ((float, Vector2, Vector2)[])[(.1f, Vector2.Lerp(a.LeftLeg, b.LeftLeg, blend), Vector2.Lerp(a.LeftArm, b.LeftArm, blend)),
                (-.1f, Vector2.Lerp(a.RightLeg, b.RightLeg, blend), Vector2.Lerp(a.RightArm, b.RightArm, blend))])
            {
                // Each bone hangs down from its joint. The next joint is at its end.
                var thigh = Matrix4x4.CreateRotationX(-leg.X) * Matrix4x4.CreateTranslation(side, -.02f, 0) * hips;
                var shin = Matrix4x4.CreateRotationX(-leg.Y) * Matrix4x4.CreateTranslation(0, -Thigh, 0) * thigh;
                yield return ("thigh", thigh);
                yield return ("shin", shin);
                yield return ("shoe", Matrix4x4.CreateRotationX(Math.Clamp(leg.X + leg.Y, -.9f, .3f) * .7f) * Matrix4x4.CreateTranslation(0, -Shin + .03f, 0) * shin);
                var upper = Matrix4x4.CreateRotationZ(side * 1.3f) * Matrix4x4.CreateRotationX(-arm.X) * Matrix4x4.CreateTranslation(side * 2, .36f, 0) * chest;
                var fore = Matrix4x4.CreateRotationX(-arm.Y) * Matrix4x4.CreateTranslation(0, -Arm, 0) * upper;
                yield return ("arm", upper);
                yield return ("fore", fore);
                yield return ("hand", Matrix4x4.CreateTranslation(0, -.29f, 0) * fore);
            }
        }
    }

    // A side view turned around the bone, from the joint down, gives calves and shoulders that a plain capsule lacks.
    private static Mesh Limb(Vector3 color, float roughness, params Vector2[] profile) => Solid.Turned(profile, 20, 70).With(new(new(color, 1), 0, roughness));
    private static readonly Vector3 Coat = new(.23f, .06f, .035f), Cloth = new(.04f, .05f, .075f), Skin = new(.5f, .27f, .17f), Leather = new(.05f, .028f, .017f);
    private readonly Dictionary<string, Mesh> _parts = new()
    {
        ["hips"] = Limb(Cloth, .85f, new(0, -.13f), new(.1f, -.11f), new(.155f, -.02f), new(.15f, .1f), new(0, .13f)),
        ["chest"] = Limb(Coat, .8f, new(0, -.06f), new(.16f, -.05f), new(.15f, .08f), new(.185f, .26f), new(.17f, .36f), new(.07f, .43f), new(.06f, .5f), new(0, .5f)),
        ["head"] = Limb(Skin, .55f, new(0, 0), new(.05f, .005f), new(.082f, .06f), new(.098f, .14f), new(.088f, .21f), new(.05f, .255f), new(0, .265f)),
        ["hair"] = Limb(Leather, .7f, new(.1f, .1f), new(.108f, .15f), new(.097f, .222f), new(.055f, .27f), new(0, .28f)),
        ["thigh"] = Limb(Cloth, .85f, new(0, -.47f), new(.058f, -.45f), new(.066f, -.32f), new(.092f, -.1f), new(.085f, 0), new(0, .06f)),
        ["shin"] = Limb(Cloth, .85f, new(0, -.43f), new(.04f, -.42f), new(.045f, -.3f), new(.063f, -.13f), new(.058f, 0), new(0, .045f)),
        ["shoe"] = Solid.RoundedBox(new(.095f, .085f, .27f), .038f).With(new(new(Leather, 1), 0, .45f)),
        ["arm"] = Limb(Coat, .8f, new(0, -.31f), new(.046f, -.29f), new(.054f, -.14f), new(.065f, 0), new(0, .07f)),
        ["fore"] = Limb(Coat, .8f, new(0, -.26f), new(.036f, -.255f), new(.047f, -.09f), new(.046f, 0), new(0, .04f)),
        ["hand"] = Solid.RoundedBox(new(.05f, .11f, .085f), .024f).With(new(new(Skin, 1), 0, .55f)),
    };
    private readonly Mesh _floor = Solid.Box(new(80, 1, 80)).With(new(new(.11f, .115f, .1f, 1), 0, .9f));
    private readonly Mesh _beam = Solid.RoundedBox(new(.3f, .4f, 4), .03f).With(new(new(.2f, .1f, .04f, 1), 0, .8f));
    private readonly DaySky _sky = new();

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        var feet = Vector3.Lerp(_before, _hero.Feet, blend);
        var camera = new CameraPose(new(feet.X * .92f + .8f, 1.5f, feet.Z + 4.2f), new(feet.X, .95f, feet.Z), .75f);
        var scene = new Scene { ViewProjection = camera.ViewProjection(aspect), SunShadows = new() { Distance = 25 }, AmbientOcclusion = new() };
        var sky = _sky.At(16.8);
        scene.Lighting = new(Lighting.DirectionalShadow(feet, sky.LightDirection, 16), new(camera.Eye, (float)TickAt(blend) / 60), new(0, 1, 0, 1), default, default);
        sky.Apply(scene);
        scene.Batches.Add(new(_floor, [new(Matrix4x4.CreateTranslation(0, -.5f, 0), Vector4.One)]));
        scene.Batches.Add(new(_beam, [new(Matrix4x4.CreateTranslation(3.4f, .2f, 0), Vector4.One)]));
        foreach (var part in _walker.Parts(feet, blend).GroupBy(p => p.Part, p => new Instance(p.Placement, Vector4.One)))
        {
            // The chest is wider than it is deep.
            Instance[] items = part.Key is "chest" or "hips" ? [.. part.Select(i => i with { Model = Matrix4x4.CreateScale(1.05f, 1, .68f) * i.Model })]
                : part.Key == "shoe" ? [.. part.Select(i => i with { Model = Matrix4x4.CreateTranslation(0, 0, .055f) * i.Model })] : [.. part];
            scene.Batches.Add(new(_parts[part.Key], items));
            if (part.Key == "head") scene.Batches.Add(new(_parts["hair"], [.. items.Select(i => i with { Model = Matrix4x4.CreateTranslation(0, 0, -.012f) * i.Model })]));
        }
        return scene;
    }
}
