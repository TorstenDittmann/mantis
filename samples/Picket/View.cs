using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;

namespace Picket;

/// <summary>
/// Draws the yard from the sentry's eyes, blended between the previous and current tick. The ground uses the
/// unlit turf function from Art/turf.glsl, which reads the project global mow. mantis prepare compiles it.
/// </summary>
public sealed class View
{
    private static readonly Vector3 Sun = Vector3.Normalize(new(.4f, 1, .3f));
    private readonly Scene _scene = new() { ClearColor = new(.53f, .66f, .78f, 1) };
    private readonly List<Instance> _parts = [];
    private Instance[] _yard = [];
    private Mesh _turf = null!;
    private (double X, double Z, double Height, double Yaw, double Pitch, int Lean, bool Low) _previous, _current;

    // Splinters from a hit target. Each hit is recorded with the tick it happened on, and the effects rebuild from that.
    private static readonly ImpactEffect Splinters = new()
    {
        Ribbons = new ImpactRibbons { Count = 14, Lifetime = new(.12f, .35f), Speed = new(3, 8), Width = .02f },
        Debris = new ImpactDebris(Geometry.Cube)
        {
            Count = 22, Size = new(.02f, .08f), Speed = new(1.5f, 4.5f), Lifetime = new(2.5f, 4), Floor = 0,
            Colors = [Color(0xc23b22), Color(0x8a6a3d), Color(0xf2e8d0)]
        }
    };
    private readonly ImpactEffects _impacts = new();
    private int _tick;

    public View() => Rebuild();

    /// <summary>Rebuild cached geometry, for example after the assets changed.</summary>
    public void Rebuild()
    {
        var assets = Assets.Load(typeof(View).Assembly);
        var turf = assets.Surface("turf").CreateMaterial(new PbrMaterial(Linear(0x5d6b3a), 0, 1),
            new MaterialState { Blend = MaterialBlend.Opaque });
        _turf = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Shading = turf };
        _scene.Globals = assets.CreateGlobals();
        _parts.Clear();
        for (int i = 0; i < 18; i++) Box(-10.5f, .6f, -4 + i * 1.8f, .15f, 1.2f, .15f, 0x6b5a43);
        for (int i = 0; i < 18; i++) Box(10.5f, .6f, -4 + i * 1.8f, .15f, 1.2f, .15f, 0x6b5a43);
        Box(-10.5f, 1, 12, .05f, .08f, 32, 0x8c8577);
        Box(10.5f, 1, 12, .05f, .08f, 32, 0x8c8577);
        Box(-4, .5f, 8, 1, 1, 1, 0x8a6a3d, .3f);
        Box(4.5f, .45f, 6, 1.2f, .9f, .9f, 0x7f6236, -.2f);
        Box(1.5f, .4f, 20, 3, .8f, .6f, 0x857f73);
        _yard = [.. _parts];
    }

    /// <summary>Remember the state after a tick, so the next frames can blend from it.</summary>
    public void Advance(Sim sim)
    {
        _previous = _current;
        _current = (sim.X, sim.Z, sim.Height, sim.Yaw, sim.Pitch, sim.Lean, sim.Crouched || sim.Prone);
        _tick = sim.Tick;
        foreach (var item in sim.Events)
        {
            if (item.Kind != SimEventKind.Hit || item.Target < 0) continue;
            var (x, z) = Sim.Targets[item.Target];
            _impacts.Record(new((ulong)item.Target, _tick / (float)Sim.TicksPerSecond, new((float)x, 1.45f, (float)z - .04f), -Vector3.UnitZ,
                Seed: (uint)item.Target), Splinters);
        }
    }

    public void Reset(Sim sim)
    {
        Advance(sim);
        _previous = _current;
    }

    public Scene Draw(Sim sim, float aspect, float blend)
    {
        double Mix(double a, double b) => a + (b - a) * blend;
        double eye = (sim.Prone ? .45 : _current.Low ? 1.1 : 1.65) + Mix(_previous.Height, _current.Height);
        double yaw = Mix(_previous.Yaw, _current.Yaw), pitch = Mix(_previous.Pitch, _current.Pitch);
        var forward = new Vector3((float)(Math.Sin(yaw) * Math.Cos(pitch)), (float)Math.Sin(pitch), (float)(Math.Cos(yaw) * Math.Cos(pitch)));
        var right = new Vector3((float)Math.Cos(yaw), 0, (float)-Math.Sin(yaw));
        var position = new Vector3((float)Mix(_previous.X, _current.X), (float)eye, (float)Mix(_previous.Z, _current.Z))
            + right * (_current.Lean * .3f);
        var up = Vector3.Normalize(Vector3.UnitY - right * (_current.Lean * .12f));
        float fov = sim.Aiming ? .6f : 1.15f;
        _scene.ViewProjection = CreateLookAt(position, position + forward, up) * CreatePerspectiveFieldOfView(fov, aspect, .05f, 120);
        // The view shows the time between the last two ticks.
        float seconds = Math.Max(0, _tick - 1 + blend) / Sim.TicksPerSecond;
        // The turf is a material draw, which reads the eye and the exposure from the scene's lighting.
        _scene.Lighting = new(Lighting.DirectionalShadow(new(0, 0, 12), Sun, 40), new(position, seconds), new(Sun, 1), default, default);

        _scene.Batches.Clear();
        _scene.Add(_turf, CreateScale(24, .1f, 36) * CreateTranslation(0, -.05f, 12), Vector4.One);
        _scene.Add(Geometry.Cube, _yard);
        _parts.Clear();
        for (int i = 0; i < Sim.Targets.Length; i++)
        {
            var (x, z) = Sim.Targets[i];
            if (sim.Hit[i]) Box((float)x, .05f, (float)z + .6f, .6f, .05f, 1.2f, 0x6e6e6e);
            else
            {
                Box((float)x, .6f, (float)z, .06f, 1.2f, .06f, 0x5a4a35);
                Box((float)x, 1.45f, (float)z, .6f, .7f, .04f, 0xc23b22);
                Box((float)x, 1.45f, (float)z - .03f, .2f, .2f, .02f, 0xf2e8d0);
            }
        }
        // The weapon, held lower when it is not aimed, and one colour per slot.
        int[] colors = [0x2e2e2e, 0x4b3a2a, 0x3a4b2a, 0x2a3a4b, 0x4b2a3a];
        var hold = position + forward * .55f + right * (sim.Aiming ? 0 : .22f) - Vector3.UnitY * (sim.Aiming ? .12f : .24f);
        var model = CreateScale(.07f, .09f, .6f) * CreateRotationX((float)-pitch) * CreateRotationY((float)yaw) * CreateTranslation(hold);
        _parts.Add(new(model, Color(colors[sim.Weapon - 1])));
        _scene.Add(Geometry.Cube, [.. _parts]);
        _impacts.Advance(seconds);
        _impacts.Draw(_scene);
        return _scene;
    }

    private void Box(float x, float y, float z, float w, float h, float d, int rgb, float turn = 0) =>
        _parts.Add(new(CreateScale(w, h, d) * CreateRotationY(turn) * CreateTranslation(x, y, z), Color(rgb)));

    private static Vector4 Linear(int rgb)
    {
        var c = Color(rgb);
        return new(MathF.Pow(c.X, 2.2f), MathF.Pow(c.Y, 2.2f), MathF.Pow(c.Z, 2.2f), 1);
    }

    private static Vector4 Color(int rgb) => new((rgb >> 16) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, 1);
}
