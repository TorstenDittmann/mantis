using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// An Old One over the lamp that it has woken. Each stroke of the wings lifts it higher above the roofs, and it sinks back as slowly as a leaf. When the
/// lamp has burned down nothing carries it any more, and it comes down where it was.
/// </summary>
/// <param name="foot">Where it stood.</param>
/// <param name="top">How many metres it can rise.</param>
internal sealed class AboveRoofs(Vector3 foot, float top) : Elder
{
    private float _high, _rises, _since, _most; private int _cool, _flap, _ticks;
    /// <summary>The lamp is dying. The wings carry no longer.</summary>
    public bool Falls { get; set; }
    /// <summary>It stands on the ground again.</summary>
    public bool Landed { get; private set; }

    public override void Tick(World world, in PlayerCommand command)
    {
        if (Landed) return; var hero = world.Hero; bool beats = (command.Pressed & (PlayerButtons.Jump | PlayerButtons.Sprint)) != 0;
        if (_high <= 0 && _rises <= 0)
        {
            // Whoever does not want to fly walks about as always. It rises only where nothing hangs over it.
            _ticks++; _since = 0; if (_cool > 0) _cool--; if (Falls) { Landed = true; world.Be(new Elder()); return; }
            if (!beats || _cool > 0) { base.Tick(world, command); return; } foot = hero.Feet; var from = foot + new Vector3(0, Tall * .5f, 0); _most = world.Level.Rigid.CastRay(from, from + new Vector3(0, top + 6, 0), out var hit, new RigidFilter { Dynamic = false }) ? MathF.Max(0, (top + 6) * hit.Fraction - Tall) : top;
            if (_most < 4) { base.Tick(world, command); return; }
        }
        Turn(world, command, -1.1f, 1.0f); _ticks++; if (_cool > 0) _cool--; if (_flap > 0) _flap--; Stroke = 1 - _flap / 44f;
        if (beats && _cool == 0 && !Falls) { (_cool, _flap) = (40, 44); _rises = MathF.Min(9.5f, _rises + 7.5f); world.Say("wings", hero.Eye, hero.Forward, 1, "hero"); }
        // It rises in long soft steps. Near the top the air carries it less and less, and near the ground it brakes.
        if (Falls && _flap == 0 && _high > 6 && _cool == 0) { (_cool, _flap) = (70, 44); world.Say("wings", hero.Eye, hero.Forward, .4f, "hero"); }
        float sinks = Falls ? -Math.Clamp(_high * .75f, .8f, 7) : -.55f; _rises += (sinks - _rises) * (Falls ? .035f : .022f); float up = _rises > 0 ? _rises * Math.Clamp((_most - _high) / 7, 0, 1) : _rises; _high = MathF.Max(0, _high + up * World.Dt); _since += ((_high > .4f ? 1 : 0) - _since) * .06f;
        var sway = Scale(new(SinCos(_ticks * .013).Sin, .4f * SinCos(_ticks * .021).Sin, SinCos(_ticks * .009).Sin), .7f * Math.Clamp(_high / 8, 0, 1)); Aloft = _since; hero.Feet = foot + new Vector3(0, _high, 0) + sway; hero.Eye = hero.Feet + new Vector3(0, Tall, 0); hero.Speed = MathF.Abs(up); hero.Pace = default; hero.Grounded = _high <= 0; Body.Tick(world, this);
        if (_high <= .02f && _rises < 0) { _high = _rises = 0; hero.Grounded = true; hero.Place(world, world.Level.Floor(foot + new Vector3(0, .4f, 0)), hero.Yaw); world.Say("land", hero.Feet, Vector3.UnitY, .4f, "hero", "ice"); }
        if (Falls && _high <= 0) { Landed = true; world.Be(new Elder()); }
    }
    public override CameraPose Eyes(World world) { var hero = world.Hero; if (_high <= 0) return base.Eyes(world); return new(hero.Eye, hero.Eye + hero.Forward, 1.36f * world.Settings.Field / 1.15f); }
    public override IEnumerable<(string, string)> Prompts(World world) { if (!Falls && (_high <= 0 || _high < _most * .75f)) yield return ("jump", "Beat your wings"); }
    // Up first, and then once along the edge of the whole city.
    public override PlayerCommand Guide(World world) { float s = _ticks / 60f, turn = -.95f + 1.05f * Range.Smooth(4, 13, s); var (sin, cos) = SinCos(turn); return Toward(world, world.Hero.Eye + new Vector3(sin * 60, s < 2 ? 14 : -9, -cos * 60)) with { MoveX = 0, MoveY = 0, Held = 0, Pressed = _cool == 0 && !Falls && (_high <= 0 || _high < _most - 5) ? PlayerButtons.Jump : 0 }; }
}
