using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// A quiet room to look at the vampires in. OATH_STAGE=foes:strigoi:crouch shows one of them in one pose, seen from
/// OATH_EYE or walking around it: tick 0 is the front and 360 ticks are one turn. A dash instead of a pose is the bind pose.
/// </summary>
internal sealed class Cabinet
{
    private readonly Scene _scene = new() { HdrExposure = .1f };
    private readonly EnvironmentMap _room = Armoury.Room();
    private readonly SkinPose _pose; private readonly float _tall;

    public Cabinet(string stage)
    {
        var words = stage.Split(':'); string who = words.Length > 1 ? words[1] : "strigoi", how = words.Length > 2 ? words[2] : "-"; var wardrobe = Wardrobe.Shared;
        bool plated = Bodies.Models.ContainsKey(who) && !who.StartsWith("strigoi") && !who.StartsWith("thrall"); var frame = who.StartsWith("strigoi") ? Frame.Strigoi : who.StartsWith("thrall") ? Frame.Plain : Frame.Man; _pose = (Bodies.Models.TryGetValue(who, out var known) ? known() : wardrobe.Body(who, frame)).CreatePose(SkinningMode.Gpu); _tall = 1.86f;
        var local = plated ? [.. Rig.Bind] : frame.Bind.ToArray(); if (how != "-" && Studies.Of(how) is { } beast) beast.Solve(frame, local); _pose.SetLocal(local);
        var floor = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(.020f, .019f, .019f, 1), 0, 1) };
        _scene.Add(floor, [new(Matrix4x4.CreateScale(16, .1f, 16) * Matrix4x4.CreateTranslation(0, -.05f, 0), Vector4.One), new(Matrix4x4.CreateScale(16, .1f, 16) * Matrix4x4.CreateTranslation(0, 6, 0), Vector4.One),
            new(Matrix4x4.CreateScale(.1f, 12, 16) * Matrix4x4.CreateTranslation(-8, 0, 0), Vector4.One), new(Matrix4x4.CreateScale(.1f, 12, 16) * Matrix4x4.CreateTranslation(8, 0, 0), Vector4.One), new(Matrix4x4.CreateScale(16, 12, .1f) * Matrix4x4.CreateTranslation(0, 0, -8), Vector4.One), new(Matrix4x4.CreateScale(16, 12, .1f) * Matrix4x4.CreateTranslation(0, 0, 8), Vector4.One)]); _pose.AddTo(_scene, Matrix4x4.Identity, Vector4.One);
    }

    public Scene Draw(float tick, float aspect)
    {
        float turn = tick / 360 * Tau; var pose = Studio.Eye ?? new CameraPose(new(3.4f * Sin(turn), 1.35f, 3.4f * Cos(turn)), new(0, _tall * .5f, 0), 38 * PI / 180);
        _scene.ViewProjection = pose.ViewProjection(aspect, .05f, 40); var sun = Vector3.Normalize(new(-.75f, .8f, .72f));
        _scene.Lighting = new(Lighting.DirectionalShadow(new(0, .95f, 0), sun, 3f), new(pose.Eye, tick / 60), new(sun, 1), default, default); _scene.SunLight = new(2.6f, 2.4f, 2.1f); _scene.Environment = new EnvironmentLighting(_room, 0, 1); return _scene;
    }
}

/// <summary>Poses to judge a sculpture by.</summary>
internal static class Studies
{
    public static Beast? Of(string name) => name switch
    {
        "stand" => new()
        {
            Hips = new(0, .86f, -.04f), Pelvis = new(0, .10f, 0), Chest = new(.08f, .62f, 0), Head = new(.05f, .05f, .08f), PalmL = new(.34f, .62f, .30f), PalmR = new(-.33f, .55f, .24f),
            HandL = Beast.Hand(new(.10f, -.95f, .30f), new(-.8f, 0, -.3f), true), HandR = Beast.Hand(new(-.12f, -.95f, .22f), new(.8f, 0, -.3f), false), ElbowL = .28f, ElbowR = .22f, SoleL = new(new(.15f, 0, .10f), .25f, .05f), SoleR = new(new(-.16f, 0, -.14f), -.35f, .20f), Jaw = .12f, GripL = .25f, GripR = .15f,
        },
        "crouch" => new()
        {
            Hips = new(0, .52f, -.30f), Pelvis = new(0, .85f, 0), Chest = new(.12f, 1.25f, .05f), Head = new(.05f, .18f, .12f), PalmL = new(.36f, .055f, .52f), PalmR = new(-.34f, .055f, .30f),
            HandL = Beast.Hand(new(.25f, -.05f, 1), new(0, -1, 0), true), HandR = Beast.Hand(new(-.35f, -.05f, 1), new(0, -1, 0), false), ElbowL = .95f, ElbowR = .85f, SoleL = new(new(.24f, 0, -.42f), .45f, .55f), SoleR = new(new(-.24f, 0, -.18f), -.45f, .45f), Jaw = .30f, GripL = -.12f, GripR = -.12f,
        },
        "lunge" => new()
        {
            Hips = new(0, .74f, .10f), Pelvis = new(-.25f, .35f, 0), Chest = new(-.45f, .75f, -.10f), Head = new(-.05f, .15f, 0), PalmL = new(.42f, 1.55f, .72f), PalmR = new(-.48f, 1.05f, -.05f),
            HandL = Beast.Hand(new(-.1f, .35f, 1), new(-.2f, -1, .1f), true), HandR = Beast.Hand(new(-.4f, -.6f, .3f), new(.3f, -.2f, .9f), false), ElbowL = .9f, ElbowR = .8f, SoleL = new(new(.14f, 0, .52f), .1f, 0), SoleR = new(new(-.20f, 0, -.48f), -.5f, .8f), Jaw = .42f, GripL = .30f, GripR = .45f,
        },
        _ => null
    };
}
