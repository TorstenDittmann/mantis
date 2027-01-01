using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>The camera and the faces. None of it changes the simulation.</summary>
public sealed partial class ProjectGame
{
    /// <summary>A face slides over the surface to where the creature looks, however it is bent.</summary>
    internal struct Face
    {
        public Vector3 Left, Right, Mouth;
        public Vector2 Look;
        public float Open, Squint, Size;

        public static Face Lerp(in Face a, in Face b, float t) => new()
        {
            Left = Vector3.Lerp(a.Left, b.Left, t), Right = Vector3.Lerp(a.Right, b.Right, t), Mouth = Vector3.Lerp(a.Mouth, b.Mouth, t),
            Look = Vector2.Lerp(a.Look, b.Look, t), Open = float.Lerp(a.Open, b.Open, t), Squint = float.Lerp(a.Squint, b.Squint, t),
            Size = float.Lerp(a.Size, b.Size, t)
        };
    }

    private readonly Face[] _faces = new Face[3], _facesBefore = new Face[3];
    private Vector3 _eye, _eyeBefore, _target, _targetBefore;

    internal Face FaceAt(int i, float blend) => Face.Lerp(_facesBefore[i], _faces[i], blend);

    private void ResetView()
    {
        Array.Clear(_faces);
        for (int i = 0; i < 3; i++) Read(i, 1);
        Array.Copy(_faces, _facesBefore, 3);
        var (eye, target) = Wish();
        (_eye, _eyeBefore, _target, _targetBefore) = (eye, eye, target, target);
    }

    private void TickView()
    {
        Array.Copy(_faces, _facesBefore, 3);
        for (int i = 0; i < 3; i++) Read(i, .3f);
        (_eyeBefore, _targetBefore) = (_eye, _target);
        var (eye, target) = Wish();
        _eye += (eye - _eye) * .055f;
        _target += (target - _target) * .09f;
    }

    private (Vector3 Eye, Vector3 Target) Wish()
    {
        var me = _jelly.Bodies[_jelly.Me];
        var here = Pipes.Places[_jelly.Place];
        var at = me.Center with { Z = 0 };
        // Look a little ahead, and step back in a tank to show all of it.
        if (_phase == Phase.Served) return (Pipes.Plate + new Vector3(-.2f, 1.7f, 5.6f), Pipes.Plate + new Vector3(0, .75f, 0));
        var ahead = Pipes.Places[Math.Min(_jelly.Place + 14, Pipes.Places.Length - 1)].At - here.At;
        float back = 5.65f + 1.85f * MathF.Min(1.6f, here.Radius);
        // Follow a reversal and let the camera fall away from the tap with the player.
        float look = Math.Clamp(.31f + .07f * Vector3.Dot(here.Along, me.Velocity), -.1f, .5f);
        if (!_jelly.Out) at = Vector3.Lerp(at, here.At, MathF.Min(.6f, here.Radius * .3f)) + ahead * look;
        return (at + new Vector3(.34f, .84f, back), at);
    }

    internal CameraPose Camera(float blend, float aspect)
    {
        var (eye, target) = (Vector3.Lerp(_eyeBefore, _eye, blend), Vector3.Lerp(_targetBefore, _target, blend));
        // On a tall screen it steps back until as much fits beside the creature.
        float more = MathF.Max(1, 1.25f / MathF.Max(.4f, aspect));
        return new(target + (eye - target) * more, target, .72f);
    }

    private void Read(int i, float quick)
    {
        int id = i == 0 ? _jelly.Me : _jelly.Friends[i - 1];
        var body = _jelly.Bodies[id];
        ref var face = ref _faces[i];
        Vector2 look;
        if (i == 0) look = new(Math.Clamp(body.Velocity.X * .3f, -1, 1), Math.Clamp(body.Velocity.Y * .25f, -1, 1));
        else
        {
            var to = _jelly.Center - body.Center;
            look = new(Math.Clamp(to.X * .5f, -1, 1), Math.Clamp(to.Y * .4f, -1, 1));
        }
        // The guests look over to the tap.
        face.Look += (look - face.Look) * (.4f * quick);
        float width = body.Max.X - body.Min.X, height = body.Max.Y - body.Min.Y;
        float apart = Math.Clamp(width * .185f, .07f, .195f), x = body.Center.X + face.Look.X * width * .115f, y = body.Center.Y + height * .105f + face.Look.Y * height * .08f;
        // Leave room between the eyes when the jelly is squeezed vertically.
        face.Size = Math.Clamp(MathF.Min(apart / .15f, height * 1.55f), .42f, i == 0 ? 1 : .72f);
        face.Left += (Surface(id, x - apart, y, body.Center.Z) - face.Left) * MathF.Max(quick, .75f);
        face.Right += (Surface(id, x + apart, y, body.Center.Z) - face.Right) * MathF.Max(quick, .75f);
        face.Mouth += (Surface(id, x, y - height * .2f, body.Center.Z) - face.Mouth) * MathF.Max(quick, .75f);
        bool wide = i == 0 && !_jelly.Tight && MathF.Abs(body.Velocity.Y) > 2.5f || i > 0 && _phase == Phase.Served && Since < 120;
        face.Open += ((wide ? 1 : 0) - face.Open) * .25f * quick / .3f;
        // Eyes narrow while it squeezes, and close for a moment now and then.
        bool blink = (Tick + 37 + i * 71) % 230 < 7;
        face.Squint += ((blink ? 1 : i == 0 ? .36f * _jelly.Softness : 0) - face.Squint) * MathF.Min(1, .4f * quick / .3f);
    }

    private Vector3 Surface(int id, float x, float y, float z) =>
        _jelly.Bodies.CastRay(new(x, y, z + 2), new(x, y, z - 1), out var hit) && hit.Body == id ? hit.Point : new(x, y, z + .3f);
}
