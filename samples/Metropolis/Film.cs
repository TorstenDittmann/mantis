using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>The camera: behind the player's shoulder in play, and a sequence of shots when the trip runs by itself.</summary>
public sealed class Film
{
    private Vector3 _eye, _aim, _eyeBefore, _aimBefore;
    private float _lens, _lensBefore, _since;
    public string Name { get; private set; } = "";
    public int Cuts { get; private set; }
    public CameraPose Pose => new(_eye, _aim, _lens);
    public CameraPose At(float blend) => new(Vector3.Lerp(_eyeBefore, _eye, blend), Vector3.Lerp(_aimBefore, _aim, blend), float.Lerp(_lensBefore, _lens, blend));

    public void Reset(ProjectGame game)
    {
        Name = "";
        Cuts = 0;
        Step(game, 0, -.08f);
        Cuts = 0;
    }

    /// <summary>Whether someone stands in front of the camera and hides the player.</summary>
    public static bool Hides(Vector3 person, CameraPose camera, Vector3 player)
    {
        Vector2 eye = new(camera.Eye.X, camera.Eye.Z), to = new Vector2(player.X, player.Z) - eye, at = new Vector2(person.X, person.Z) - eye;
        if (camera.Eye.Y > person.Y + 3.2f) return false;
        float length = to.Length(), along = Vector2.Dot(at, to) / MathF.Max(length, .01f);
        return at.Length() < 1.15f || length < 6 && along > 0 && along < length - .5f && MathF.Abs(at.X * to.Y - at.Y * to.X) / length < .42f;
    }

    private static float Ease(float t) => (t = Math.Clamp(t, 0, 1)) * t * (3 - 2 * t);
    private static float Smoother(float t) => (t = Math.Clamp(t, 0, 1)) * t * t * (t * (t * 6 - 15) + 10);

    public void Step(ProjectGame game, float yaw, float pitch)
    {
        (_eyeBefore, _aimBefore, _lensBefore) = (_eye, _aim, _lens);
        _since += 1 / 60f;
        var rider = game.Rider;
        var name = game.Alone ? Shot(rider) : "follow";
        bool cut = name != Name;
        if (cut)
        {
            Name = name;
            _since = 0;
            Cuts++;
        }
        var p = rider.Now;
        Vector3 at = p.Position, ahead = p.Forward, right = new(-ahead.Z, 0, ahead.X);
        Vector3 eye, aim;
        float lens = .86f, keep = 0;
        switch (name)
        {
            case "opening":
            {
                // Down between the lanterns into the crowd.
                float t = Smoother(_since / 9.5f);
                eye = Life.Between(new Vector3(-2.6f, 8.6f, 74), at + new Vector3(-1, 2.3f, 3.7f), t);
                aim = Life.Between(new Vector3(1.2f, 4.2f, 34), at + new Vector3(.3f, 1.1f, -6), t);
                lens = Life.Between(.98f, .84f, t);
                break;
            }
            case "scramble":
            {
                float t = _since / 16;
                eye = Life.Between(new Vector3(11, 8.8f, 11), new(10.2f, 8.1f, 9.8f), Ease(t));
                aim = Life.Between(new Vector3(-6, .4f, -4), new(-7, 1.2f, -1), Ease(t));
                lens = .9f;
                break;
            }
            case "crossing":
                eye = at - ahead * 3.7f + right * .8f + new Vector3(0, 2.3f, 0);
                aim = at + ahead * 5 + new Vector3(0, 1.15f, 0);
                keep = .9f;
                break;
            case "avenue":
                // Low beside the front wheel, looking back at the traffic behind.
                eye = at + ahead * 3.7f - right * 1.15f + new Vector3(0, .72f, 0);
                aim = at - ahead * 1.5f + new Vector3(0, 1.12f, 0);
                keep = .8f;
                lens = .82f;
                break;
            case "ramp":
                eye = at - ahead * 5.6f + right * 2.4f + new Vector3(0, 2.6f, 0);
                aim = at + ahead * 9 - right * 7.5f + new Vector3(0, 1.4f, 0);
                keep = .93f;
                lens = .92f;
                break;
            case "bridge":
                eye = at + right * 4.6f - ahead * 1.2f + new Vector3(0, 1.5f, 0);
                aim = at - right * 9 + ahead * 3.4f + new Vector3(0, 1.9f, 0);
                keep = .9f;
                lens = .9f;
                break;
            case "view":
            {
                float t = Smoother(_since / 10);
                var from = Town.Lookout;
                eye = Life.Between(from + new Vector3(5.2f, 1.7f, 4.6f), from + new Vector3(6.6f, 3.1f, 7.6f), t);
                aim = Life.Between(from + new Vector3(-3.4f, 1.5f, -3), from + new Vector3(-20, 5.8f, -15), t);
                lens = Life.Between(.8f, .92f, t);
                break;
            }
            default:
            {
                float distance = rider.Mounted ? 4.6f + .05f * Abs(p.Speed) : 3.1f;
                var way = new Vector3(Sin(yaw) * Cos(pitch), Sin(pitch), -Cos(yaw) * Cos(pitch));
                var pivot = at + new Vector3(0, rider.Mounted ? 1.45f : 1.8f, 0) + new Vector3(Cos(yaw), 0, Sin(yaw)) * (rider.Mounted ? .2f : .5f);
                eye = pivot - way * distance;
                eye.Y = MathF.Max(eye.Y, at.Y + .35f);
                aim = pivot + way * 6;
                keep = .55f;
                lens = .9f + .006f * Abs(p.Speed);
                break;
            }
        }
        if (cut)
        {
            (_eye, _aim, _lens) = (eye, aim, lens);
            (_eyeBefore, _aimBefore, _lensBefore) = (_eye, _aim, _lens);
            return;
        }
        // Follow with a little weight, but keep up at speed.
        var moved = rider.Velocity / 60;
        _eye = Life.Between(eye, _eye + moved, keep);
        _aim = Life.Between(aim, _aim + moved, keep);
        _lens += (lens - _lens) * .05f;
    }

    private string Shot(Rider rider)
    {
        var p = rider.Now.Position;
        if (rider.Done) return "view";
        if (!rider.Mounted)
        {
            if (p.Z > 12.5f) return "opening";
            return p.X < 0 && p.Z > 1.5f && Name != "crossing" ? "scramble" : "crossing";
        }
        if (rider.SinceMount < 4) return "crossing";
        if (p.Z > -104) return "avenue";
        if (p.Z > Town.RampFoot - 4) return "follow";
        return p.Z > Town.RampTop - 40 ? "ramp" : "bridge";
    }
}
