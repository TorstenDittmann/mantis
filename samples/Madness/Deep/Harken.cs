using static MantisProject.Exact;
using System.Numerics;

namespace MantisProject;

/// <summary>
/// The rule of the deep: the birds hear it first. When they fall silent it listens, and whoever moves then, or runs, or shines down the tunnel at it, is heard.
/// It answers, and it remembers. A chapter opens a silence with <see cref="Begin"/> and asks <see cref="Over"/> on every tick.
/// </summary>
internal sealed class Harken
{
    /// <summary>How often it has heard somebody. Every time makes it surer later.</summary>
    public int Heard { get; private set; }
    /// <summary>Whether it listens now.</summary>
    public bool Listens { get; private set; }
    /// <summary>A light counts too: it is near enough to see one.</summary>
    public bool Sees { get; private set; }
    private Vector3 _from; private int _left, _late, _moved; private bool _told;

    /// <param name="from">Where it is.</param>
    /// <param name="seconds">How long it listens to somebody who gives it nothing to hear.</param>
    public void Begin(World world, Vector3 from, float seconds, bool sees = false)
    {
        (_from, _left, _late, _moved, _told, Listens, Sees) = (from, (int)(seconds * 60), 75, 0, false, true, sees); world.Say("gust", from, Vector3.UnitZ, .8f, "it"); world.Play("dread", .8f);
        world.Aim(sees ? "Put out the light, and stand still until the bird moves" : "Stand still until they talk again");
    }
    public bool Over(World world)
    {
        if (!Listens) return true; if (_late > 0) { _late--; _left--; return false; } var hero = world.Hero;
        // A step may slip. A second of steps does not.
        _moved = Math.Max(0, _moved + (hero.Speed > 3 || hero.Noise > 6 ? 4 : hero.Speed > .5f || Sees && hero.Lit ? 1 : -2));
        if (_moved > 45 && !_told) { _told = true; Heard++; _left = Math.Max(_left, 200); world.Say("piping", _from, Vector3.UnitZ, 1.2f, "it"); world.Play("dread", 1); world.Know("birds.heard"); }
        if (--_left > 0) return false; Listens = false; world.Play("dread", .3f); return true;
    }
}
