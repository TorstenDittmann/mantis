using System.Numerics;
using Mantis.Rendering;

namespace Mantis.Game;

public static class FreeCameraControls
{
    /// <summary>
    /// Fly with a player's command: move and look as on foot, up with Jump, down with Crouch, tilt with lean, four times as
    /// fast with Sprint, and a closer view with Aim, a wider one with Prone.
    /// </summary>
    public static void Fly(this FreeCamera camera, PlayerCommand command)
    {
        ArgumentNullException.ThrowIfNull(camera);
        float On(PlayerButtons button) => (command.Held & button) != 0 ? 1 : 0;
        float speed = camera.Speed;
        camera.Speed = speed * (1 + 3 * On(PlayerButtons.Sprint));
        try
        {
            camera.Move(new((float)command.MoveX, On(PlayerButtons.Jump) - On(PlayerButtons.Crouch), (float)command.MoveY),
                command.AbsoluteLook ? 0 : (float)command.LookX, command.AbsoluteLook ? 0 : (float)command.LookY,
                (float)command.Lean * .02f, (On(PlayerButtons.Aim) - On(PlayerButtons.Prone)) * .02f);
        }
        finally { camera.Speed = speed; }
    }
}
