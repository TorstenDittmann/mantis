using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>A light that they want out: where it hangs, how wide its tent is, and what happens when it goes out.</summary>
internal sealed record Beacon(string Name, Vector3 At, float Round, Action<World> Out, Action<World> On) { public bool Lit { get; set; } = true; 
    /// <summary>Its lamp was thrown, so nobody can light it again.</summary>
    public bool Spent { get; set; }
    /// <summary>Somebody pulls at it, and the light jumps. And the ticks since it was lit or went out.</summary>
    public bool Shaken { get; set; } public int Since { get; set; } = 600; public int Tried { get; set; } }

/// <summary>
/// A fight without waves. They work together: one attacks, one runs through the light close to the player, one goes round to a lamp and puts it out.
/// The others stand in the dark where nobody sees them, and come a few steps nearer whenever a light is gone. When all are out it is over.
/// </summary>
internal sealed class Siege(List<Being> kin, List<Beacon> lamps)
{
    /// <summary>Whoever holds out this long has done all that one can do. From then on the wind takes the lamps.</summary>
    public const float Longest = 120;
    private int _tick, _cross = 150, _thief = 60 * 11, _wake = 60 * 6, _gone; private Being? _busy, _runs, _steals; private bool _told;
    public int Alight { get { int n = 0; foreach (var lamp in lamps) if (lamp.Lit) n++; return n; } }

    /// <summary>Every tick. True when the last lamp is out, or the player lies in the snow.</summary>
    public bool Tick(World world)
    {
        _tick++; var hero = world.Hero; var fray = world.Fray; var dice = fray.Dice; int alight = Alight; if (alight == 0 && world.Arms.Count(Weapon.Lamp) == 0 && !fray.Missiles.Exists(m => m.Kind == "lamp") && !fray.Flames.Exists(f => world.Tick < f.Until)) { foreach (var one in kin) if (!one.Dead && one.Foe) one.Fight.Wait(true); return ++_gone > 150 || world.Needs.Life <= 0; }
        if (world.Needs.Life <= 0) return true; if (_tick == 1) { Reach(world); fray.Beacons.AddRange(lamps); for (int i = 0; i < kin.Count; i++) kin[i].Fight.Stance = Stances[i % Stances.Length]; }
        foreach (var lamp in lamps) { lamp.Since++; lamp.Shaken = lamp == _wanted && _steals?.Fight.Works == true; }
        var alive = kin.FindAll(k => !k.Dead && k.Foe && !k.Fight.Beaten); if (_tick == 1) foreach (var one in alive) one.Fight.Wait(true);
        // Nobody is left who could put a lamp out. A short silence, and it is over.
        if (alive.Count == 0) return ++_gone > 240;
        if (Free(_busy)) _busy = null; if (Free(_runs) || _runs is { Fight.Sent: false }) _runs = null; if (Free(_steals) || _steals is { Fight.Sent: false }) _steals = null;
        // Somebody always keeps him busy. The next one lets him breathe first.
        if (_busy == null) { if (--_wake <= 0 && Pick(alive, hero.Feet, true) is { } next) { _busy = next; next.Fight.Wait(false); _wake = 60 * 5; } }
        if (--_cross <= 0 && _runs == null && Pick(alive, hero.Feet, false) is { } runner) { Cross(world, runner); _runs = runner; _cross = dice.Next(330, 520); }
        // Without a round left nobody needs to wait for the end.
        if (world.Arms.Count(Weapon.Rifle) == 0 && world.Arms.Count(Weapon.Flare) == 0) _thief -= 2;
        if (--_thief <= 0 && _steals == null)
        {
            // The light that he does not look at. Every lamp that they tried in vain makes them quicker.
            Beacon? pick = null; float best = float.MaxValue; foreach (var lamp in lamps) if (lamp.Lit) { float cost = (fray.Faces(lamp.At, .7f) ? 14 : 0) - hero.Flat(lamp.At) * .4f + lamp.Tried * 6; if (cost < best) (best, pick) = (cost, lamp); }
            if (pick != null && Pick(alive, pick.At, false) is { } thief) { Steal(world, thief, pick); _steals = thief; _wanted = pick; _thief = Math.Max(60 * 9, 60 * 20 - _tick / 12); }
        }
        // The rest stand around him, just too far to be seen. Under a red star they do not dare to move.
        if (_tick % 90 == 1 && fray.Lit <= 0) { float ring = 9.5f + 2.2f * alight; int i = 0; foreach (var one in alive) { i++; if (one == _busy || one == _runs || one == _steals || one.Fight.Sent) continue; var to = hero.Feet + Scale(Direction(i * 2.399 + _tick * .0002, 0), ring + i % 3); to = world.Level.Floor(to, 3, 8); if (Length((to - one.Feet) with { Y = 0 }) > 2.5f && !Inside(to)) one.Fight.Send(world, [.. Round(one.Feet, to)], one.Fight.Style.Walk * 1.2f); else one.Fight.Wait(true); } }
        if (!_told && _tick > 60 * 14 && fray.Stars == 0 && world.Arms.Count(Weapon.Flare) > 0) { _told = true; world.Aim("Fire a flare into the sky"); world.Mark(WhiteSouth.Overhead); } else if (_told && fray.Stars > 0) { _told = false; world.Aim("Keep the lamps burning"); world.Mark(Marks); }
        if (_tick > Longest * 60 && _tick % 540 == 0) foreach (var lamp in lamps) if (lamp.Lit) { Douse(world, lamp); break; }
        return false;
    }
    /// <summary>The lamps that he can still save: one that went out, or one that somebody pulls at. When all is well, those that burn.</summary>
    public static IEnumerable<Vector3> Marks(World world) { var need = world.Fray.Beacons.FindAll(b => !b.Lit && !b.Spent || b.Shaken); return (need.Count > 0 ? need : world.Fray.Beacons.FindAll(b => b.Lit)).Select(b => b.At + new Vector3(0, 2.6f, 0)); }
    private int _matches = 4;
    // Lamps are light, and when the rounds are gone they are the last thing to fight with. Whoever lights one stands with his back to them.
    private void Reach(World world)
    {
        foreach (var lamp in lamps)
        {
            var at = lamp.At + new Vector3(0, 1.55f, 0);
            world.Level.Add(new Handle($"light-{lamp.Name}", at, "Light the lamp again", w => { _matches--; (lamp.Lit, lamp.Since) = (true, 0); w.Fray.Glows.Add(lamp.At); lamp.On(w); w.Say("light", at, who: "lamp"); }) { Hold = 5, Reach = 3, Grip = "strike", Fine = true, Again = true, When = _ => !lamp.Lit && !lamp.Spent && _matches > 0 && Alight > 0 });
            world.Level.Add(new Handle($"take-{lamp.Name}", at, "Take the lamp to throw", w => { lamp.Spent = true; (lamp.Lit, lamp.Since) = (false, 0); w.Fray.Glows.RemoveAll(g => Length((g - lamp.At) with { Y = 0 }) < 1); lamp.Out(w); w.Arms.Give(Weapon.Lamp, 1); w.Arms.Take(Weapon.Lamp); w.Say("take", at, who: "hero", what: "lamp"); }) { Hold = .5f, Reach = 3, Grip = "take", When = w => lamp.Lit && w.Arms.Count(Weapon.Rifle) == 0 && w.Arms.Count(Weapon.Flare) == 0 });
        }
    }
    private Beacon? _wanted; private static readonly string[] Stances = ["shadow", "prowl", "examine", "pipe", "stand", "warm", "mourn"];
    private static bool Free(Being? who) => who == null || who.Dead || !who.Foe || who.Fight.Beaten;
    private Being? Pick(List<Being> alive, Vector3 near, bool any) { Being? best = null; float far = float.MaxValue; foreach (var one in alive) { if (one == _busy || one == _runs || one == _steals || !any && !one.Fight.Idle && !one.Fight.Sent) continue; float to = Length((one.Feet - near) with { Y = 0 }); if (to < far) (far, best) = (to, one); } return best; }
    private void Douse(World world, Beacon lamp) { if (!lamp.Lit) return; (lamp.Lit, lamp.Since) = (false, 0); world.Fray.Glows.RemoveAll(g => Length((g - lamp.At) with { Y = 0 }) < 1); lamp.Out(world); world.Say("dark", lamp.At, default, 1, "lamp"); world.Say("piping", lamp.At, default, 1, "elder"); }

    /// <summary>From one side to the other between him and the lamp that he looks at, close enough to hear its feet.</summary>
    private void Cross(World world, Being who)
    {
        var hero = world.Hero; var ahead = Direction(hero.Yaw, 0); float look = -1; var way = ahead; float room = 9;
        foreach (var lamp in lamps) { if (!lamp.Lit) continue; var to = (lamp.At - hero.Feet) with { Y = 0 }; float far = Length(to); if (far < 5) continue; float cos = Dot(to, ahead) / far; if (cos > .5f && cos > look) (look, way, room) = (cos, Scale(to, 1 / far), far - lamp.Round); }
        float near = Math.Clamp(room - 1.2f, 3.6f, 5.6f); var side = new Vector3(-way.Z, 0, way.X); if (Dot(who.Feet - hero.Feet, side) < 0) side = Scale(side, -1);
        Vector3 On(float ahead, float aside) => world.Level.Floor(hero.Feet + Scale(way, ahead) + Scale(side, aside), 3, 8); var from = On(near + 2, 11); var to2 = On(near + 3, -12); who.Fight.Send(world, [.. Round(who.Feet, from), On(near, 3), On(near, -3), to2], who.Fight.Style.Run * 1.15f);
    }
    private void Steal(World world, Being who, Beacon lamp)
    {
        lamp.Tried++; var off = (lamp.At - world.Hero.Feet) with { Y = 0 }; float far = MathF.Max(.1f, Length(off)); double away = Math.Atan2(off.X, -off.Z); Vector3 best = default; float cost = float.MaxValue;
        // The side of the tent that the player cannot see, if one can stand there.
        for (int i = 0; i < 8; i++) { var at = world.Level.Floor(lamp.At + Scale(Direction(away + i * Math.PI / 4, 0), lamp.Round + .9f), 3, 8); float turn = MathF.Min(i, 8 - i), c = turn + (world.Level.Sees(at + new Vector3(0, .9f, 0), at + new Vector3(0, 1.9f, 0)) ? 0 : 20); if (c < cost) (cost, best) = (c, at); }
        world.Say("piping", who.Head, default, .8f, who.Id, "elder"); who.Fight.Send(world, [.. Round(who.Feet, best), best], who.Fight.Style.Run * .7f, 60 * 5, lamp.At, w => Douse(w, lamp));
    }
    private bool Inside(Vector3 at) { foreach (var lamp in lamps) if (Length((at - lamp.At) with { Y = 0 }) < lamp.Round + .6f) return true; return false; }
    /// <summary>The way around the tents to a place.</summary>
    private IEnumerable<Vector3> Round(Vector3 from, Vector3 to)
    {
        foreach (var lamp in lamps)
        {
            var way = (to - from) with { Y = 0 }; float far = Length(way); if (far < 1) break; way = Scale(way, 1 / far); var off = (lamp.At - from) with { Y = 0 }; float along = Dot(off, way), room = lamp.Round + 1.1f; if (along < .5f || along > far + room * .4f) continue; var by = off - Scale(way, along); float miss = Length(by); if (miss >= room) continue;
            var side = miss > .05f ? Scale(by, -1 / miss) : new Vector3(-way.Z, 0, way.X); from = lamp.At + Scale(side, room + .3f); yield return from;
        }
        yield return to;
    }
}
