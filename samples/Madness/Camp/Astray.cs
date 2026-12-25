using System.Numerics;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The way back over the open snow in chapter 4, with no rope any more. Only the lamps of the tents say where to go, and the great gusts take them away.
/// It is the rhythm he has learned on the rope: seen, heard, felt. Whoever stands still keeps his line. Whoever goes on is carried off it, and whoever
/// runs is thrown down. And each time the white lifts, something is different.
/// </summary>
internal sealed class Astray(Vector3 door, OldOne? one) : Walk
{
    // One round in ticks: when the gust is sent off, when it is here and when it lifts.
    private const int Sent = 200, Here = Sent + 210, Clears = Here + 190, Round = Clears + 150;
    private int _tick, _round, _fallen, _dark; private Vector3 _home; private bool _stands, _braced;
    /// <summary>How hard it blows, from 0 to 1.</summary>
    public float Gust { get; private set; }
    /// <summary>All of it was seen, or he has reached the tents.</summary>
    public bool Over { get; private set; }

    public override void Tick(World world, in PlayerCommand given)
    {
        var hero = world.Hero; var eye = hero.Eye; bool near = hero.Flat(door) < 12;
        if (_tick < Sent && near) Leave(world); _tick++; int since = _tick - Here; Gust = Ease((since + 8) / 28f) * (1 - Ease((_tick - Clears) / 50f));
        var to = door - hero.Feet; to.Y = 0; to = Scale(to, 1 / MathF.Max(1, Length(to))); var side = new Vector3(-to.Z, 0, to.X);
        if (_tick == Sent) { Gale.Strike(world, eye, (Here - Sent) / 60f, 190 / 60f, 1, side - Scale(to, .8f)); world.Say("wind", eye, side, 1); } if (since == -110) world.Say("hush", eye, strength: 1.5f); if (since == -72) world.Say("gust", eye - Scale(side, 6) + Scale(to, 5), side, 1);
        // What the white hides.
        if (since == 90 && !near)
        {
            if (_round == 0 && one != null) { _home = one.Feet; var at = hero.Feet + Scale(to, MathF.Min(8, hero.Flat(door) - 4)) + Scale(side, .7f); one.Put(world.Level.On(at.X, at.Z), MathF.Atan2(-to.X, -to.Z)); one.Act("shadow"); _stands = true; }
            else if (_round == 1) { Leave(world); Lamps(world, false); _dark = 1; }
        }
        if (_dark > 0 && ++_dark > Clears - Here + 110) { _dark = 0; Lamps(world, true); world.Say("light", eye, who: "lamp"); }
        // He does not get near to it. The wind comes back first.
        if (_stands && _tick > Clears && hero.Flat(one!.Feet) < 5 || _stands && _round > 0 && _tick < Sent && hero.Flat(one!.Feet) < 5) { Gale.Strike(world, eye, .6f, 190 / 60f, 1, side - Scale(to, .8f)); world.Say("gust", eye, side, 1); if (_tick > Clears) _round++; _tick = Here - 36; }
        if (_tick >= Round) { _tick = 0; _round++; if (near) Over = true; }

        var command = given; if (_fallen > 0) { _fallen--; command = command with { MoveX = 0, MoveY = 0 }; } bool goes = command.MoveX != 0 || command.MoveY != 0; _braced = !goes || hero.Crouched;
        if (Gust > .5f && hero.Speed > 3 && _fallen == 0) { _fallen = 70; hero.Stumble(1.1f); world.Say("slip", hero.Feet, side, 1, "hero", "snow"); world.Needs.Warmth = MathF.Max(.1f, world.Needs.Warmth - .05f); }
        var way = world.Squall?.Way ?? default; Thrust = way * (Gust * (_fallen > 0 ? 1.2f : hero.Crouched ? .1f : goes ? 1.5f : .12f));
        base.Tick(world, command); hero.Roll += -.05f * Gust + Gust * .025f * SinCos(_tick * .13).Sin;
    }
    public override void End(World world) { Leave(world); if (_dark > 0) { _dark = 0; Lamps(world, true); } Thrust = default; base.End(world); }
    // It stands with the others again, as if it had never been away.
    private void Leave(World world) { if (!_stands) return; _stands = false; one!.Put(_home, 0); one.Act("frozen"); }
    private static void Lamps(World world, bool on) { var camp = CampGround.Of(world); camp.Glow = on ? 1 : 0; foreach (string tent in (string[])["mess", "wireless"]) if (on) camp.Out.Remove(tent); else camp.Out.Add(tent); }
    private static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    public override IEnumerable<(string, string)> Prompts(World world)
    {
        if (_round == 0 && _tick is > Here - 60 and < Clears && !_braced) yield return ("crouch", "Get down and wait"); foreach (var one in base.Prompts(world)) yield return one;
    }
    public override PlayerCommand Guide(World world) { var command = base.Guide(world); return _tick is > Here - 20 and < Clears + 30 || _dark > 0 ? command with { MoveX = 0, MoveY = 0 } : command; }
}
