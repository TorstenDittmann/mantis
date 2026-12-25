using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The camera that a player flies around the scene while it stands still, to take a picture of it. It only changes what is seen. The world
/// and the tale know nothing of it but that the page of the menu is open.
/// </summary>
internal sealed class Photo
{
    /// <summary>Metres from where it began, and how near it comes to a wall.</summary>
    private const float Range = 30, Gap = .18f;
    private FreeCamera? _camera; private PlayerButtons _old; private bool _bare; private int _age;

    public bool Open => _camera != null;
    /// <summary>How well the list of buttons can be seen. It goes by itself, so that nothing is in the way of the picture.</summary>
    public float Help => !Open || _bare ? 0 : 1 - Turn.Smooth(420, 480, _age);

    /// <summary>Call it in every tick with the player's own command and the view that the game has.</summary>
    public void Tick(Tale tale, PlayerCommand input, CameraPose view)
    {
        if (tale.Page != Page.Photo) { _camera = null; return; }
        if (_camera == null)
        {
            var level = tale.World.Level; (_old, _bare, _age) = (input.Held, false, 0);
            _camera = new(view) { Speed = 2.6f, HalfLife = .09f, Range = Range, Constrain = (from, to) => Keep(level, from, to) }; return;
        }
        // The button that chose the line in the menu does nothing here until it has been let go.
        _old &= input.Held; _age++;
        if ((input.Pressed & PlayerButtons.Interact) != 0) { _bare = Help > 0; _age = 0; }
        var s = tale.World.Settings; double speed = s.LookSpeed * Math.Clamp(_camera.FieldOfView, .1, 1);
        _camera.Fly(input with { Held = input.Held & ~_old, LookX = input.LookX * speed, LookY = input.LookY * speed * (s.Invert ? -1 : 1) });
    }

    public CameraPose Pose(float blend) => _camera!.Pose(blend);

    // Along a wall it slides. Where the game's own view already stood too near to one, it may only go away from it.
    internal static Vector3 Keep(Level level, Vector3 from, Vector3 to)
    {
        var at = from;
        for (int i = 0; i < 3; i++) { var next = at; next[i] = to[i]; if (Deep(level, next) <= Deep(level, at)) at = next; }
        return at;
    }

    // How far a point lies inside something solid, with the gap around it.
    private static float Deep(Level level, Vector3 at)
    {
        float most = 0;
        foreach (var solid in level.Solids)
        {
            var low = at - solid.Min + new Vector3(Gap); var high = solid.Max + new Vector3(Gap) - at;
            float inside = MathF.Min(MathF.Min(MathF.Min(low.X, high.X), MathF.Min(low.Y, high.Y)), MathF.Min(low.Z, high.Z)); if (inside > most) most = inside;
        }
        return most;
    }
}
