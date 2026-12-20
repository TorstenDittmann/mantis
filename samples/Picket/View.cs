using System.Numerics;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;

namespace Picket;

/// <summary>Draws the yard from the sentry's eyes, blended between the previous and current tick.</summary>
public sealed class View
{
    private readonly Scene _scene = new() { ClearColor = new(.53f, .66f, .78f, 1) };
    private readonly List<Instance> _parts = [];
    private Instance[] _yard = [];
    private (double X, double Z, double Height, double Yaw, double Pitch, int Lean, bool Low) _previous, _current;

    public View() => Rebuild();

    /// <summary>Rebuild cached geometry, for example after the assets changed.</summary>
    public void Rebuild()
    {
        _parts.Clear();
        Box(0, -.05f, 12, 24, .1f, 36, 0x5d6b3a);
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

        _scene.Batches.Clear();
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
        return _scene;
    }

    private void Box(float x, float y, float z, float w, float h, float d, int rgb, float turn = 0) =>
        _parts.Add(new(CreateScale(w, h, d) * CreateRotationY(turn) * CreateTranslation(x, y, z), Color(rgb)));

    private static Vector4 Color(int rgb) => new((rgb >> 16) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, 1);
}
