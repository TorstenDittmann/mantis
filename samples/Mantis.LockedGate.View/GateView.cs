using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;

namespace Mantis.LockedGate.View;

/// <summary>Presentation only. Both cameras use the same state, tick, and gate schedule.</summary>
public sealed class GateView
{
    private readonly PixelArt _sprites = new();
    private readonly Scene _scene = new();
    private readonly Mesh _island = Diorama.Island();
    private readonly Mesh _player = Diorama.Player();
    private readonly Mesh _gate = Diorama.Gate();
    private readonly Mesh _key = Diorama.Key();
    private readonly Mesh _shadow;

    // Submit all glows and sparkles in two draws. A mesh with unchanged transforms
    // retains its instance buffer across frames on both hosts.
    private readonly Dictionary<Mesh, Instance[]> _instances = [];
    private readonly List<Instance> _glows = new(6);
    private readonly List<Instance> _sparks = new(5);
    private readonly Instance[] _static = [new(Identity, Vector4.One)];
    private Matrix4x4 _clipToWorld;
    private float _height, _width;

    public GateView()
    {
        _scene.Texture = _sprites.Atlas;
        var g = new ModelBuilder();
        g.Disc(new(0, .022f, 0), .33f, .24f, 0x3f3259);
        _shadow = g.Build();
    }

    public Scene Draw(GateGame game, bool is3D, float aspect, float yaw, float time, string? feedback)
    {
        _scene.Batches.Clear();
        _glows.Clear();
        _sparks.Clear();
        float azimuth = yaw + .49f;
        _height = Math.Max(224, 256 / aspect);
        _width = _height * aspect;
        _scene.ViewProjection = is3D ? Camera(aspect, azimuth) : Identity;
        Invert(_scene.ViewProjection, out _clipToWorld);
        float scale = Math.Max(_height / 240, _width / 512);
        Sprite(_sprites.Sky, 0, 0, .999f, scale);

        var state = game.State;
        // Retain a visible barrier right up to the tick that collision clears.
        float barrier = state.OpensAt is int end
            ? Math.Clamp((end - game.Tick) / (float)game.Delay, 0, 1) : 1;
        if (is3D)
            DrawWorld(state, azimuth, time, barrier);
        else
            DrawTiles(state, time, barrier);

        Submit(_sprites.Light, CollectionsMarshal.AsSpan(_glows));
        Submit(_sprites.Spark, CollectionsMarshal.AsSpan(_sparks));

        string? label = feedback switch
        {
            "locked" when state.Key == KeyStatus.Held => "USE KEY",
            "missing-key" or "locked" => "NEED KEY",
            "not-adjacent" => "MOVE CLOSER",
            "solid" => "WALL",
            "open" => "OPEN",
            _ => null
        };
        if (state.Completed)
            label = "GATE CLEARED";
        else if (state.Gate == GatePhase.Opening)
            label = "OPENING";
        else if (label == null && state.Key == KeyStatus.Held)
            label = (state.X, state.Y) == GateMap.Start ? "USE KEY" : "KEY FOUND";
        if (label != null)
            Sprite(_sprites.Labels[label], 0, _height / 2 - 14, .001f);

        return _scene;
    }

    private static Matrix4x4 Camera(float aspect, float azimuth)
    {
        float height = Math.Max(7.85f, 9.7f / aspect);
        var eye = new Vector3(MathF.Sin(azimuth), .76f, MathF.Cos(azimuth));
        var focus = new Vector3(0, .34f, 0);
        return CreateLookAt(focus + eye * 12, focus, Vector3.UnitY) *
            CreateOrthographic(height * aspect, height, .1f, 40);
    }

    private void DrawTiles(GateState state, float time, float barrier)
    {
        Sprite(_sprites.Island, 0, 0, .85f);
        if (state.Gate != GatePhase.Open)
        {
            int index = Math.Min((int)((1 - barrier) * _sprites.Bars.Length), _sprites.Bars.Length - 1);
            Sprite(_sprites.Bars[index], 0, -8, .8f);
            if (state.Gate == GatePhase.Locked)
                Sprite(_sprites.Lock, 0, -8, .75f);
        }
        if (state.Key == KeyStatus.OnFloor)
            FloatingKey(new(-32, 24), time, .78f);
        Sprite(_sprites.Player, (state.X - 3) * 32, (state.Y - 2) * 32 - 11, .57f);
        for (int i = -1; i <= 1; i += 2)
        {
            Glow(new(i * 96, -87), .56f, .25f, 0xff922c, time);
            Glow(new(i * 96, 41), .56f, .25f, 0xff922c, time);
        }
        Portal(new(64, -10), time, state.Completed);
    }

    private void DrawWorld(GateState state, float yaw, float time, float barrier)
    {
        _scene.Add(_island, _static);
        if (state.Gate != GatePhase.Open)
            Submit(_gate, [new(CreateScale(1, .28f + barrier * .72f, 1), Vector4.One)]);

        var player = new Vector3(state.X - 3, 0, state.Y - 2);
        Instance playerShadow = new(CreateTranslation(player), Vector4.One);
        if (state.Key == KeyStatus.OnFloor)
            Submit(_shadow, [playerShadow, new(CreateTranslation(-1, 0, 1), Vector4.One)]);
        else
            Submit(_shadow, [playerShadow]);
        float bob = .025f * MathF.Sin(time * 4);
        var pose = CreateRotationX(-.25f, new Vector3(0, .56f, 0)) * CreateRotationY(yaw + .25f);
        Submit(_player, [new(pose * CreateTranslation(player + new Vector3(0, .04f + bob, 0)), Vector4.One)]);
        if (state.Key == KeyStatus.OnFloor)
        {
            float y = .47f + .05f * MathF.Sin(time * 3);
            var rotation = CreateRotationX(-.55f) * CreateRotationY(yaw + .3f * MathF.Sin(time));
            Submit(_key, [new(rotation * CreateTranslation(-1, y, 1), Vector4.One)]);
            Vector2 p = Project(-1, y, 1);
            Glow(p, .84f, .4f, 0xffbc31, time);
            Sprite(_sprites.Spark, p.X + 7, p.Y - 7, .1f, .92f, 0xfffdc8);
        }

        for (int side = -1; side <= 1; side += 2)
        {
            Glow(Project(side * 3, .68f, 2), .62f, .32f, 0xff922c, time);
            Glow(Project(side * 2, .9f, -2), .62f, .32f, 0xff922c, time);
        }
        Portal(Project(2, .58f, -.16f), time, state.Completed);
    }

    private void Portal(Vector2 position, float time, bool complete)
    {
        Glow(position, 1.22f, complete ? .19f : .44f, 0x38ffce, time);
        for (int i = 0; i < 4; i++)
        {
            float t = (time * .46f + i * .25f) % 1;
            Sprite(_sprites.Spark, position.X + MathF.Sin(i * 5 + t * 2) * 11, position.Y - t * 28, .1f,
                .43f, 0xbcffeb, MathF.Sin(MathF.PI * t));
        }
    }

    private void FloatingKey(Vector2 p, float time, float z)
    {
        Glow(p, .89f, .52f, 0xffaf24, time, z);
        Sprite(_sprites.Key, p.X, p.Y + MathF.Round(MathF.Sin(time * 3) * 2) - 2, z - .01f, .77f);
        Sprite(_sprites.Spark, p.X + 10, p.Y - 10, z - .02f, .9f, 0xfff6d0, .6f + .4f * MathF.Sin(time * 5));
    }

    private void Glow(Vector2 p, float scale, float alpha, int color, float time, float z = .2f) =>
        Sprite(_sprites.Light, p.X, p.Y, z, scale, color, alpha * (.88f + .12f * MathF.Sin(time * 4 + p.X)));

    private Vector2 Project(float x, float y, float z)
    {
        var point = Vector3.Transform(new(x, y, z), _scene.ViewProjection);
        return new(point.X * _width / 2, -point.Y * _height / 2);
    }

    private void Sprite(Mesh mesh, float x, float y, float z, float scale = 1, int tint = 0xffffff, float alpha = 1)
    {
        var model = CreateScale(scale * 2 / _width, scale * 2 / _height, 1) *
            CreateTranslation(x * 2 / _width, -y * 2 / _height, z);
        Instance sprite = new(model * _clipToWorld, ModelBuilder.Tint(tint, alpha));
        if (mesh == _sprites.Light)
            _glows.Add(sprite);
        else if (mesh == _sprites.Spark)
            _sparks.Add(sprite);
        else
            Submit(mesh, [sprite]);
    }

    private void Submit(Mesh mesh, ReadOnlySpan<Instance> transforms)
    {
        if (!_instances.TryGetValue(mesh, out var cached) || !transforms.SequenceEqual(cached))
            _instances[mesh] = cached = transforms.ToArray();
        _scene.Add(mesh, cached);
    }
}
