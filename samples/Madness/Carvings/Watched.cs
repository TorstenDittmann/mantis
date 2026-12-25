using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// What happens at the newest carvings, see <see cref="Fresh"/>. While the birds are silent for the first time, somebody chips at the stone far down the tunnel, and stops.
/// When they get there Danforth's lamp rests on the third panel. He says nothing, and goes on faster than before. Nobody has to notice any of it.
/// </summary>
internal sealed class Watched
{
    private const string Touch = "fresh-stone"; private int _chips, _wait = 130, _white, _gone; private bool _seen, _said;
    /// <summary>How long the player has looked at the panel that is not finished, in ticks.</summary>
    public int Looked { get; private set; }
    /// <summary>The tick of the last hand on the stone, or 0.</summary>
    public int Rubbed { get; private set; }
    /// <summary>The place on the third panel where the last cut is.</summary>
    public static Vector3 Last => Fresh.At(2, 1.60f, .86f);

    public void Tick(World world, Harken harken)
    {
        if (world.Beat.Name != "tunnel") return; var hero = world.Hero; var last = Last; float away = hero.Feet.Z - last.Z;
        // Three blows, a look at the work, two more. Then it has heard them, too.
        if (_chips < 5 && harken.Listens && away is > 14 and < 40 && --_wait <= 0) { world.Say("chip", last, Vector3.UnitX, .34f, "fresh", "stone"); _wait = ++_chips == 3 ? 74 : 27 + _chips * 2; }
        if (away is > -9 and < 9 && world.Level.Handle(Touch) == null) world.Level.Add(new(Touch, last, "Touch the stone", w => { (_white, Rubbed) = (40, w.Tick); w.Say("rub", Last, Vector3.UnitX, .8f, "hero"); }) { Hold = .5f, Reach = 1.9f, Grip = "wipe" });
        // What he brushes off falls on his mitten, and does not melt.
        if (_white > 0) { _white--; var side = hero.Limbs.Right; side.Frost += MathF.Max(0, .76f - side.Frost) * .10f; } else if (Rubbed > 0) hero.Limbs.Right.Frost = MathF.Max(.50f, hero.Limbs.Right.Frost);
        var to = last - hero.Eye; float far = Length(to); if (far < 3.6f && Vector3.Dot(hero.Forward, to) > far * .86f)
        {
            // Whoever stands there for more than four seconds hears it said, once, and never into the silence.
            Looked++; if (!_said && Looked > 240 && !harken.Listens && world.Talk.Now == null) { _said = true; world.Speak(Lines12.Unfinished); }
        }
        if (_gone > 900 || world.Find<Person>("danforth") is not { } man) return; float his = man.Feet.Z - last.Z;
        if (_gone > 0) { if (++_gone > 900 || _gone > 90 && (man.Arrived && hero.Flat(man.Feet) < 5 || hero.Feet.Z < man.Feet.Z - 1)) { _gone = 901; man.Follow(() => world.Hero.Feet, 2.4f); } return; }
        if (!_seen && his < 2.6f && away < 9 && world.Talk.Now == null) (_seen, _wait) = (true, 100);
        if (!_seen) return; if (_wait > 0 || harken.Listens) { _wait--; man.Notice(last, .4f); return; }
        // He keeps his lead for some steps, and then he is beside them again.
        _gone = 1; man.Go(2.9f, world.Level.Floor(Cavern.Way(MathF.Min(man.Feet.Z, hero.Feet.Z) - 7.5f) + new Vector3(.9f, .5f, 0)));
    }
}
