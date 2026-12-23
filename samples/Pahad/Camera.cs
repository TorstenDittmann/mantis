using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>The camera over the hill. It belongs to the rules, because a click means the ground under the pointer.</summary>
public sealed partial class ProjectGame
{
    internal const float Lens = 38 * PI / 180;

    private readonly record struct Look(Vector2 Focus, float Height, float Yaw, float Pitch, float Distance, float Vista);

    private Look _look, _lastLook, _want;

    private void ResetCamera()
    {
        _want = new(new(1.5f, 2), Hill.Height(1.5f, 2), .12f, .47f, 41, 1);
        _look = _lastLook = _want;
    }

    private void RememberCamera() => _lastLook = _look;

    private void StepCamera(PlayerCommand input)
    {
        bool vista = _phase == Phase.Title || _phase == Phase.Feast && Since is > 60 and < 470;
        if (!vista)
        {
            float reach = _want.Distance * Tan(Lens / 2);
            Vector2 right = new(Cos(_want.Yaw), -Sin(_want.Yaw)), ahead = new(-Sin(_want.Yaw), -Cos(_want.Yaw));
            var move = (right * (float)input.MoveX + ahead * (float)input.MoveY) * .022f * reach;
            var slide = _over && _wasOver ? _pointer - _dragged : default;
            if ((input.Held & PlayerButtons.Aim) != 0 && (input.Pressed & PlayerButtons.Aim) == 0)
                _want = _want with { Yaw = _want.Yaw + slide.X * 1.5f, Pitch = Math.Clamp(_want.Pitch - slide.Y * .9f, .16f, 1.1f) };
            // A mouse drags the ground. So does a finger with empty hands.
            else if (_pressed && _dragging && (!_finger || _held < 0)) move -= right * slide.X * reach + ahead * slide.Y * reach / Max(Sin(_want.Pitch + .1f), .4f);
            var focus = _want.Focus + move;
            focus = new(Math.Clamp(focus.X, -30, 32), Math.Clamp(focus.Y, -34, 28));
            _want = _want with { Focus = focus, Height = Hill.Height(focus), Distance = Math.Clamp(_want.Distance * Exp(-.09f * (float)input.Lean), 13, 74) };
        }
        // The view goes along with the lamps, until the player looks around.
        if (_phase == Phase.Feast && Since is >= 470 and < MarchEnd + 60 && !_pressed)
        {
            var goal = Vector2.Lerp(_want.Focus, Since < MarchEnd ? Head : Hill.Heart, .012f);
            _want = _want with { Focus = goal, Height = Hill.Height(goal), Distance = float.Lerp(_want.Distance, 34, .01f) };
        }
        _dragged = _pointer;
        _want = _want with { Vista = vista ? 1 : 0 };
        float quick = .2f, slow = .06f;
        _look = new(Vector2.Lerp(_look.Focus, _want.Focus, quick), float.Lerp(_look.Height, _want.Height, slow), float.Lerp(_look.Yaw, _want.Yaw, quick),
            float.Lerp(_look.Pitch, _want.Pitch, quick), float.Lerp(_look.Distance, _want.Distance, .14f), Math.Clamp(_look.Vista + (vista ? .0052f : -.0075f), 0, 1));
    }

    private static CameraPose Pose(Look look, double tick)
    {
        var target = new Vector3(look.Focus.X, look.Height + 1.2f, look.Focus.Y);
        var back = new Vector3(Sin(look.Yaw) * Cos(look.Pitch), Sin(look.Pitch), Cos(look.Yaw) * Cos(look.Pitch));
        var eye = target + back * look.Distance;
        eye.Y = Max(eye.Y, Hill.Height(eye.X, eye.Z) + 1.6f);
        if (look.Vista <= 0) return new(eye, target, Lens);
        // The wide view shows the hill below the mountains and drifts slowly.
        float t = look.Vista * look.Vista * (3 - 2 * look.Vista), sway = (float)Math.Sin(tick * .0016) * 4;
        Vector3 far = new(-25 + sway, 19, 52), goal = new(1.5f + sway * .3f, 16.2f, -12);
        return new(Vector3.Lerp(eye, far, t), Vector3.Lerp(target, goal, t), Lens);
    }

    internal CameraPose View(float blend)
    {
        if (_raid != null) return _raid.Pose(blend);
        var pose = Above(blend);
        // Waking up is a flight back to where the dream began.
        float up = Math.Clamp((Tick - 1 + blend - _wokeTick) / 40, 0, 1);
        return up >= 1 ? pose : CameraPose.Lerp(_wokeFrom, pose with { Target = pose.Eye + Vector3.Normalize(pose.Target - pose.Eye) }, up * up * (3 - 2 * up));
    }

    private CameraPose Above(float blend)
    {
        var (a, b) = (_lastLook, _look);
        return Pose(new(Vector2.Lerp(a.Focus, b.Focus, blend), float.Lerp(a.Height, b.Height, blend), float.Lerp(a.Yaw, b.Yaw, blend),
            float.Lerp(a.Pitch, b.Pitch, blend), float.Lerp(a.Distance, b.Distance, blend), float.Lerp(a.Vista, b.Vista, blend)), TickAt(blend));
    }

    /// <summary>The ray under a point of the view, in halves of its height from the middle. The window's shape does not matter.</summary>
    private (Vector3 From, Vector3 Way) Ray(Vector2 at)
    {
        var pose = Pose(_look, Tick);
        var ahead = Vector3.Normalize(pose.Target - pose.Eye);
        var right = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY));
        var up = Vector3.Cross(right, ahead);
        float t = Tan(pose.FieldOfView / 2);
        return (pose.Eye, Vector3.Normalize(ahead + right * at.X * t + up * at.Y * t));
    }
}
