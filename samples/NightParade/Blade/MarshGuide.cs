using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>Somebody in the marsh, for the pictures and the tests. "walk" goes along the dike with the blade in its sheath, "gong" looks for both gongs, and "north", "south" and "both" fight. Skill is how often a blow is answered in time.</summary>
internal sealed class MarshGuide(string how, float skill = .75f, int seed = 1)
{
    private readonly SeededRandom _dice = new(seed, 67); private bool _held, _parries; private int _seen = -1, _cut, _back, _since = -1; private Host? _with; private double _look, _pitch;

    private double Aim(Hunter h, Vector3 at, double most = .09)
    {
        // For a picture one turns the head like a person does.
        double share = .16; if (Show.Stage != null) (most, share) = (.03, .07);
        var to = at - h.Eyes; double turn = Math.IEEERemainder(Math.Atan2(-to.X, -to.Z) - h.Yaw, Math.Tau); _look = -Math.Clamp(turn * share, -most, most); _pitch = Math.Clamp((Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)) - h.Pitch) * share, -most, most); return Math.Abs(turn);
    }
    public PlayerCommand Press(ProjectGame w)
    {
        var h = w.Hunter; (_look, _pitch) = (0, 0); double x = 0, y = 0; PlayerButtons press = 0, hold = 0; var truce = Truce.Of(w); var host = truce.Hosts.FirstOrDefault(o => o.Fights);
        if (h.Act == Act.Down) return default;
        if (host != null && how is not ("gong" or "walk")) Fight(w, h, host, ref x, ref y, ref press, ref hold);
        else if (how == "walk") { Go(h, Marsh.Mound, ref y); }
        else if (how == "gong") Search(w, h, truce, ref y, ref press);
        else
        {
            int side = how == "south" || how == "both" && truce.End(-1) != "" ? 1 : -1; if (truce.End(side) == "") { var post = truce[side].Post; if (Far(h.Feet, post) > 9.2f) Go(h, post, ref y); else { Aim(h, post + new Vector3(0, 1, 0)); if (w.Tick % 50 == 0) press = PlayerButtons.Fire; } }
        }
        var pressed = _held ? 0 : press; _held = press != 0; return new(MoveX: x, MoveY: y, LookX: _look, LookY: _pitch, Held: press | hold, Pressed: pressed);
    }
    private void Go(Hunter h, Vector3 to, ref double y) { double off = Aim(h, to with { Y = h.Eyes.Y - .25f }); y = Far(h.Feet, to) < .7f ? 0 : off > 1 ? .1 : .8; }

    private void Search(ProjectGame w, Hunter h, Truce truce, ref double y, ref PlayerButtons press)
    {
        foreach (int side in (int[])[-1, 1])
        {
            string name = Truce.Name(side); if (truce.End(side) != "") continue; Vector3 to = truce.Gong(side) == "" ? Ground.On(Marsh.Hole(side), .1f) : Truce.Bell(side); string id = truce.Gong(side) == "" ? "marsh.lift." : w.Fact("marsh.frame." + name) == "" ? "marsh.hang." : "marsh.strike.";
            if (Far(h.Feet, to) > 1.4f) Go(h, to, ref y); else Aim(h, to); if (w.Offer?.Id == id + name && w.Tick % 30 == 0) press = PlayerButtons.Interact; return;
        }
    }
    private void Fight(ProjectGame w, Hunter h, Host host, ref double x, ref double y, ref PlayerButtons press, ref PlayerButtons hold)
    {
        var near = host.Up.Where(m => m.Reachable).OrderBy(m => Far(m.Feet, h.Feet) - (m.Open ? .8f : 0) - (m.Leads && host.Up.Count() < 4 ? .5f : 0)).FirstOrDefault(); if (near == null) { Aim(h, host.Middle + new Vector3(0, 1, 0)); return; }
        float far = Far(near.Feet, h.Feet); Aim(h, near.Heart); if (_cut > 0) _cut--; if (_back > 0) _back--;
        // The points come together. One answers the first of them or steps back.
        var blow = host.Up.Where(m => m.Mood is Soldiers.Thrusts or Soldiers.Shoves && Far(m.Feet, h.Feet) < 4.4f).OrderBy(m => m.Mood == Soldiers.Shoves ? Soldier.Shove - m.Ticks : Soldier.Arrives - m.Ticks).FirstOrDefault(m => m.Mood == Soldiers.Shoves ? m.Ticks < Soldier.Shove + 3 : m.Ticks < Soldier.Arrives + 3);
        if (blow != null)
        {
            int left = (blow.Mood == Soldiers.Shoves ? Soldier.Shove - 2 : Soldier.Arrives - 4) - blow.Ticks, key = blow.Number * 100000 + blow.Age - blow.Ticks; if (key != _seen) { _seen = key; _parries = _dice.Chance(skill); }
            Aim(h, blow.Heart); if (left < 14) { if (_parries && left is <= 5 and > -8) hold |= PlayerButtons.Aim; else if (!_parries) y = -.8; if (left < 8) return; }
        }
        // Some go round the side, to the one with the fan, and give that up when it does not work.
        if (_with != host) (_with, _since) = (host, host.Age);
        if (seed % 5 == 0 && host.Age - _since < 1500 && host.Chief is { Stands: true } chief && host.Up.Count() > 1) { near = chief; far = Far(chief.Feet, h.Feet); var d = Flat(h.Feet - host.Middle); var r = Right(host.Face); float side = Dot(d, r) < 0 ? -1 : 1; if (Dot(d, host.Face) > -2 && far > 2.2f) { Aim(h, host.Middle + Scale(r, side * 4.6f) - Scale(host.Face, 4) + new Vector3(0, 1.2f, 0)); y = 1; hold |= PlayerButtons.Sprint; if (MathF.Abs(Dot(d, r)) < 3.2f) x = side * (Dot(host.Face, h.Ahead) < 0 ? -1 : 1); return; } Aim(h, near.Heart); }
        if (far > 1.75f) y = blow == null || near.Open ? .9 : .2; else if (far < 1.1f) y = -.4; if (host.Order == Orders.Forward && blow == null && far is > 1.8f and < 4) x = seed % 2 == 0 ? .7 : -.7;
        if (far < 2.15f && _cut == 0) { press = PlayerButtons.Fire; _cut = 30 + _dice.Next(0, 12); }
    }
}
