using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

public sealed class ProjectGame : Game
{
    public override string Title => "Lamplighter";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick >= Shot.Length;
    public override Replay<GameInput> Replay { get; } = new([new(Shot.Length, GameInput.None)]);
    private Shot _shot;
    private Square? _square;

    protected override void OnReset() => _shot = Shot.At(0);
    protected override void OnTick(GameInput input)
    {
        var before = _shot;
        _shot = Shot.At(Tick);
        if (_shot.Amber == 0 && before.Amber > 0) Emit(new("extinguished", "lamp"));
        if (_shot.Amber > 0 && before.Amber == 0) Emit(new("lit", "lamp"));
        if (_shot.Blue == 0 && before.Blue > 0) Emit(new("extinguished", "arch"));
        if (_shot.Blue > 0 && before.Blue == 0) Emit(new("lit", "arch"));
        if (IsComplete) Emit(new("returned", "camera"));
    }

    private static JsonObject Position(Vector3 p) => new()
    {
        ["x"] = Round(p.X, 3), ["y"] = Round(p.Y, 3), ["z"] = Round(p.Z, 3)
    };

    public override JsonObject State
    {
        get
        {
            var lamp = Position(_shot.Lamp);
            lamp["power"] = Round(_shot.Amber, 5);
            return new()
            {
                ["lamp"] = lamp, ["arch"] = new JsonObject { ["power"] = Round(_shot.Blue, 5) },
                ["camera"] = Position(_shot.Eye)
            };
        }
    }

    public override Scene Draw(bool is3D, float aspect, float yaw) => (_square ??= new()).Draw(_shot, aspect);
}

internal readonly record struct Shot(Vector3 Eye, Vector3 Lamp, float Swing, float Amber, float Blue, float Phase)
{
    public const int Length = 960;
    public const float Arm = 2.51f, Bearing = -.19f;
    public static readonly Vector3 Hook = new(-.6f, 4.67f, .09f);

    public static Shot At(int tick)
    {
        int t = tick % Length;
        double a = t * (Math.Tau / Length);
        // Five swings in 16 seconds. For a 2.51 m chain, 2π sqrt(L/g) ≈ 3.18 s.
        double swing = -.326 * Math.Cos(a * 5 + .32);
        double reach = Arm * Math.Sin(swing);
        var lamp = Hook + new Vector3((float)(reach * Math.Cos(Bearing)), (float)(-Arm * Math.Cos(swing)),
            (float)(-reach * Math.Sin(Bearing)));
        var eye = new Vector3((float)(.3 + 1.28 * Math.Sin(a)), (float)(1.91 - .48 * Math.Cos(a)),
            (float)(4.96 + .51 * Math.Cos(a)));
        float Fade(int start, int end)
        {
            float u = Math.Clamp((t - start) / (float)(end - start), 0, 1);
            return u * u * (3 - 2 * u);
        }
        float amber = 1 - Fade(300, 420) + Fade(744, 840);
        float blue = 1 - Fade(108, 204) + Fade(288, 384) - Fade(552, 648) + Fade(792, 888);
        return new(eye, lamp, (float)swing, amber, blue, (float)a);
    }
}

internal sealed partial class Square
{
    private static readonly Vector3 Moon = Vector3.Normalize(new(.08f, .068f, -1f));
    private static readonly Vector3 BlueLamp = new(5.2f, 4.42f, .84f);
    private static readonly Vector3 BlueAim = new(2.53f, 1.39f, -3.62f);
    private static readonly Vector3 Well = new(-.59f, 0, .07f);
    private readonly Scene _scene = new() { HdrExposure = 0, ClearColor = new(.006f, .009f, .028f, 1), PostTint = new(.85f, .94f, 1), LocalLights = new LocalLight[2] };
    private readonly Matrix4x4 _shadows = Lighting.DirectionalShadow(Vector3.Zero, Moon, 14);
    private readonly Random _random = new(64);
    private float Range(float low, float high) => float.Lerp(low, high, _random.NextSingle());
    private readonly int _fixed;

    public Square()
    {
        var atlas = Patterns.Pack();
        _scene.Texture = atlas.Texture;
        CreateSurfaces(atlas);
        Paving();
        Courtyard();
        Fountain();
        foreach (var group in _groups)
        {
            if (group.Items.Count != 0)
                _scene.Batches.Add(new(group.Mesh, group.Items.ToArray()) { Passes = group.Passes });
            group.Items.Clear();
        }
        _fixed = _scene.Batches.Count;
        MakeLantern();
    }

    public Scene Draw(Shot shot, float aspect)
    {
        var camera = new CameraPose(shot.Eye, new(-.09f, 1.18f, -.88f),
            Min(1.65f, Max(.932f, 2 * Atan(.638f / aspect))));
        _scene.ViewProjection = camera.ViewProjection(aspect, .05f, 90);
        _scene.Lighting = new(_shadows, new(shot.Eye, 0), new(Moon, .7f), default, default);
        _scene.LocalLights[0] = LocalLight.Point(shot.Lamp, shot.Amber * new Vector3(85, 35, 8), 6.5f, shadows: true);
        _scene.LocalLights[1] = LocalLight.Spot(BlueLamp, shot.Blue * new Vector3(39, 137, 310),
            10.2f, BlueAim - BlueLamp, .195f, .432f, shadows: true);
        _scene.Batches.RemoveRange(_fixed, _scene.Batches.Count - _fixed);
        SwingLantern(shot);
        return _scene;
    }
}
