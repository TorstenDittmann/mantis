using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject;

// How he walks, what he looks at, how he fights and what he calls out.
internal sealed partial class Person
{
    // ---- Walking

    private Vector2 _speed; private float _fall; private List<Vector3>? _path; private int _passed, _stuck, _think; private Footing.Search? _search; private Vector3 _goal, _slot; private bool _placed;
    private readonly List<Vector3> _crumbs = [];

    public override void Put(Vector3 feet, float yaw, World? world = null) { if (Length(feet - Feet) > .8f) { _path = null; _search = null; _speed = default; _crumbs.Clear(); _placed = false; } base.Put(feet, yaw, world); }

    private void Wander(World world)
    {
        var paths = Footing.Of(world.Level); var hero = world.Hero; if (Whom != null) { Accompany(world, paths); return; }
        if (Way.Count > 0) { var at = Way.Peek(); if (Apart(at) < (Way.Count > 1 ? .8f : .35f) || _stuck > 240) { Way.Dequeue(); (_path, _search, _stuck) = (null, null, 0); } else { March(world, paths, at, _dazed > 0 ? Pace * .5f : Pace, Way.Count > 1); return; } }
        // Out of the way of whoever wants to pass.
        if (!(world.Role is Walk) || Doing != null) { Rest(world, paths); return; } var off = Feet - hero.Feet; off.Y = 0; float far = Length(off); if (far < .75f && far > .01f && hero.Speed > .3f) { Move(world, paths, Scale(off, 1.4f / far)); return; } Rest(world, paths);
    }
    private void Rest(World world, Footing paths) { Move(world, paths, default); if (_speed.LengthSquared() < .02f) { if (Facing != null) Turn(Facing() - Feet); else if (Gaze is { } at && Doing == null && MathF.Abs(Bearing(at)) > 1.1f) Turn(at - Feet); } }
    /// <summary>How far to his right something is, in radians.</summary>
    private float Bearing(Vector3 at) { double turn = Math.Atan2(at.X - Feet.X, -(at.Z - Feet.Z)) - Yaw; return (float)(turn - Math.Round(turn / Math.Tau) * Math.Tau); }

    // Beside the player if there is room, behind him if not, never in a door and never in the picture's middle.
    private void Accompany(World world, Footing paths)
    {
        var whom = Whom!(); var hero = world.Hero; bool him = Length(whom - hero.Feet) < .05f; float far = Apart(whom);
        if (_crumbs.Count == 0 || Length(_crumbs[^1] - whom) > .7f) { _crumbs.Add(whom); if (_crumbs.Count > 120) _crumbs.RemoveAt(0); }
        if (!him) { if (far > Keep) March(world, paths, whom, MathF.Min(Pace, 1 + (far - Keep) * 1.4f), false); else Rest(world, paths); return; }
        bool crowds = far < .8f; if (--_think <= 0 || crowds && _think < 24) { _think = 30; Choose(world, paths, whom); }
        // He was left behind, by a rope, a gap or a leap. He comes after by himself and is there when the player looks round.
        if (_stuck > 200 || far > 45) { if (Rejoin(world, paths)) return; }
        float gap = Apart(_slot); bool moves = hero.Speed > .4f; if (gap < (moves ? .35f : .9f) && !crowds) { if (moves) Move(world, paths, Scale(Heading(world), MathF.Min(hero.Speed, Pace)), true); else Rest(world, paths); return; }
        March(world, paths, _slot, MathF.Min(MathF.Max(Pace, hero.Speed + .8f), (moves ? hero.Speed : .5f) + gap * 1.3f), moves);
    }
    private static Vector3 Heading(World world) { var (s, c) = SinCos(world.Hero.Yaw); return new(s, 0, -c); }
    private void Choose(World world, Footing paths, Vector3 whom)
    {
        var ahead = Heading(world); var right = new Vector3(-ahead.Z, 0, ahead.X); float best = float.MaxValue; bool moves = world.Hero.Speed > .4f; var was = _slot; float near = Math.Clamp(Keep * .65f, 1.3f, 2.4f);
        // Right and left of him, a little back, or half a step ahead where it is wide, and behind.
        foreach (var (x, z, worth) in (ReadOnlySpan<(float, float, float)>)[(1, -.15f, 0), (-1, -.15f, .1f), (.8f, -.8f, .5f), (-.8f, -.8f, .6f), (1.05f, .35f, .5f), (-1.05f, .35f, .6f), (0, -1.5f, 1.3f), (0, -2.4f, 1.8f), (1.6f, -1.6f, 1.6f), (-1.6f, -1.6f, 1.7f), (.5f, 2.2f, 3.5f), (-.5f, 2.2f, 3.6f)])
        {
            var to = whom + Scale(right, x * near) + Scale(ahead, z * near); if (!paths.Straight(whom, to, out var end)) continue;
            float room = MathF.Min(paths.Room(end, ahead), paths.Room(end, right)), cost = worth + Apart(end) * .22f + (_placed ? Length(end - was) * .12f : 0) + (room < 1.7f ? (1.7f - room) * (moves ? .8f : 3) : 0);
            // The way there must not lead through the player.
            var way = end - Feet; way.Y = 0; float length = Length(way); if (length > .3f) { var to3 = whom - Feet; to3.Y = 0; float along = Math.Clamp(Dot(to3, way) / (length * length), 0, 1); if (Length(to3 - Scale(way, along)) < .55f) cost += 1; }
            foreach (var other in world.Beings) if (other != this && !other.Dead && Length(other.Feet - end) < .9f) cost += 1.5f;
            if (cost < best) (best, _slot, _placed) = (cost, end, true);
        }
        if (best == float.MaxValue) _slot = _crumbs.Count > 3 ? _crumbs[^3] : whom;
    }
    private bool Rejoin(World world, Footing paths)
    {
        var hero = world.Hero; bool Seen(Vector3 at) { var way = at + new Vector3(0, 1.2f, 0) - hero.Eye; float far = Length(way); return far < 60 && Dot(way, hero.Forward) > far * .55f && world.Level.Sees(hero.Eye, at + new Vector3(0, 1.4f, 0)); }
        if (Seen(Feet) && Apart(hero.Feet) < 45) return false; for (int i = _crumbs.Count - 2; i >= 0; i--) if (Length(_crumbs[i] - hero.Feet) is > 2.2f and < 14 && !Seen(_crumbs[i]) && paths.Stand(_crumbs[i].X, _crumbs[i].Z, _crumbs[i].Y, out float y)) { var was = _crumbs.ToArray(); Put(_crumbs[i] with { Y = y }, (float)hero.Yaw); _crumbs.AddRange(was); _stuck = 0; return true; }
        return false;
    }

    /// <summary>Go there by whatever way there is.</summary>
    private void March(World world, Footing paths, Vector3 to, float pace, bool flows)
    {
        if (Length(to - _goal) > 1.2f || _path == null && _search == null) { if (_search == null || Length(to - _search.To) > 4) { _goal = to; _search = null; _path = paths.Straight(Feet, to, out _, 18) ? [to] : null; _passed = 0; if (_path == null) _search = new(paths, Feet, to); } }
        if (_search != null && _search.Go()) { (_path, _passed, _search) = (_search.Way, 0, null); }
        if (_path == null) { Move(world, paths, default); return; }
        while (_passed < _path.Count - 1 && (Apart(_path[_passed]) < .4f || world.Tick % 10 == 0 && paths.Straight(Feet, _path[_passed + 1], out _, 10))) _passed++;
        var at = _passed >= _path.Count - 1 && Length(_path[^1] - to) < 1.5f ? to : _path[Math.Min(_passed, _path.Count - 1)]; var way = at - Feet; way.Y = 0; float far = Length(way); bool last = _passed >= _path.Count - 1;
        if (last && far < .3f && Length(at - to) > 1) { _path = null; _stuck += 20; return; } if (last && !flows) pace = MathF.Min(pace, .35f + far * 2.2f); if (far < .02f) { Move(world, paths, default); return; }
        // Around others who stand in the way.
        way = Scale(way, 1 / far); foreach (var other in world.Beings) { if (other == this || other.Dead && other.Tall < 1) continue; Aside(other.Feet, other.Girth + .35f); } if (Whom == null) Aside(world.Hero.Feet, .6f);
        var was = Feet; Move(world, paths, Scale(way, pace)); _stuck = Length(Feet - was) < pace * World.Dt * .25f ? _stuck + 1 : Math.Max(0, _stuck - 2); if (_stuck is 50 or 130) (_path, _search) = (null, new(paths, Feet, to));
        void Aside(Vector3 him, float room) { var off = him - Feet; off.Y = 0; float along = Dot(off, way); if (along < 0 || along > 1.6f + room || along > far + .2f || MathF.Abs(him.Y - Feet.Y) > 1.5f) return; float beside = off.X * -way.Z + off.Z * way.X; if (MathF.Abs(beside) > room + .25f) return; float push = (beside > 0 ? -1 : 1) * (1 - MathF.Abs(beside) / (room + .25f)) * .9f; way = new(way.X - way.Z * push, 0, way.Z + way.X * push); float n = Length(way); way = Scale(way, 1 / n); }
    }

    /// <summary>One tick on foot. He gathers speed, turns where he goes, slides along walls and falls where there is no floor.</summary>
    private void Move(World world, Footing paths, Vector3 want, bool looks = false)
    {
        float most = 7 * World.Dt, dx = want.X - _speed.X, dz = want.Z - _speed.Y, n = MathF.Sqrt(dx * dx + dz * dz); if (n > most) (dx, dz) = (dx * most / n, dz * most / n); _speed = new(_speed.X + dx, _speed.Y + dz); float go = MathF.Sqrt(_speed.X * _speed.X + _speed.Y * _speed.Y);
        if (go < .02f) { (_speed, Speed) = (default, 0); Drop(world, paths); return; }
        float x = _speed.X * World.Dt, z = _speed.Y * World.Dt; var was = Feet;
        if (Step(x, z) || Step(x, 0) || Step(0, z) || Step(z * .7f, -x * .7f) || Step(-z * .7f, x * .7f)) { } else if (!paths.Stand(Feet.X, Feet.Z, Feet.Y, out _)) Feet = new(Feet.X + x, Feet.Y, Feet.Z + z); // He began inside of something, so let him out.
        float mx = Feet.X - was.X, mz = Feet.Z - was.Z; Speed = MathF.Sqrt(mx * mx + mz * mz) / World.Dt; if (Speed < go * .5f) _speed *= .8f; if (!looks || Speed > 1.2f) Turn(Backs ? new(-_speed.X, 0, -_speed.Y) : new(_speed.X, 0, _speed.Y)); Drop(world, paths);
        bool Step(float sx, float sz) { if (sx * sx + sz * sz < 1e-9f || !paths.Stand(Feet.X + sx, Feet.Z + sz, Feet.Y, out float y) || MathF.Abs(y - Feet.Y) > .75f) return false; Feet = new(Feet.X + sx, Feet.Y, Feet.Z + sz); return true; }
    }
    private void Drop(World world, Footing paths)
    {
        float floor = Settle(world, Feet).Y, off = floor - Feet.Y; if (off >= -.35f) { Feet = Feet with { Y = Feet.Y + off * .3f }; _fall = 0; return; }
        _fall += 9.81f * World.Dt; float y = Feet.Y - _fall * World.Dt; if (y <= floor) { if (_fall > 5) world.Say("land", Feet, Vector3.UnitY, _fall / 8, Id); (y, _fall) = (floor, 0); } Feet = Feet with { Y = y };
    }

    // ---- Seeing

    private Vector3 _noticed; private int _notice, _bored;
    /// <summary>He looks at something for a while, and is silent. Before a danger this says more than a scream.</summary>
    public Person Notice(Vector3 at, float seconds = 3) { (_noticed, _notice) = (at, (int)(seconds * 60)); return this; }
    private void Watch(World world)
    {
        // Whatever makes a noise draws his eyes, and some noises cost nerve.
        foreach (var cue in world.Heard)
        {
            if (cue.Name == "grip" && cue.Who != "hero" && cue.Strength > .8f && Speed > 1.5f && Length(cue.At - Feet) < 40) _body?.Stumble(Own(world.Tick));
            var (loud, fear) = cue.Name switch { "piping" => (60, .10f), "howl" or "tear" => (45, .05f), "crack" or "blast" => (50, .04f), "squawk" => (25, .02f), "claw" => (15, .05f), "impact" or "land" => (10, 0), "shot" => (12, 0), _ => (0, 0f) };
            if (loud == 0 || cue.Who == Id || cue.Who == "hero" && cue.Name != "blast") continue; float far = Length(cue.At - Head); if (far > loud * cue.Strength) continue; Nerve = MathF.Max(0, Nerve - fear); if (far > 1.5f) Notice(cue.At, 1.6f + Own(world.Tick) * 1.6f);
        }
        // Who runs for his life looks over his shoulder now and then, never for long, and the shaking ground makes him miss a step.
        if (Speed > 2.2f && world.Role is Flee)
        {
            int beat = world.Tick + (int)(Own(7) * 300); float share = Own(beat / 260); int back = beat % 260 - (int)(share * 150);
            if (back is >= 0 and < 46) { Gaze = Head - Scale(new Vector3(SinCos(Yaw + (share < .5f ? .9f : -.9f)).Sin, .05f, -SinCos(Yaw + (share < .5f ? .9f : -.9f)).Cos), 5); return; }
        }
        if (_foe != null) Gaze = _foe.Head; else if (_notice > 0) { _notice--; Gaze = _noticed; }
        else if (Facing != null) Gaze = Facing(); else if (Talker(world) is { } who) Gaze = who;
        else { if (--_bored < 0) { _bored = 120 + (int)(Own(world.Tick) * 260); _choice = Own(world.Tick + 1); } bool close = Length(world.Hero.Eye - Head) < 3.2f; Gaze = close && _choice < .4f ? world.Hero.Eye : Whom != null && _choice < .8f ? world.Hero.Eye + Scale(world.Hero.Forward, 12) : null; }
    }
    private float _choice = 1;
    private Vector3? Talker(World world) { if (world.Talk.Now is not { } line || line.Who == Id) return line0(world); if (line.Who == (world.Chapter.Eyes)) return Length(world.Hero.Eye - Head) < 12 ? world.Hero.Eye : null; foreach (var being in world.Beings) if (being.Id == line.Who && Length(being.Head - Head) < 12) return being.Head; return null; Vector3? line0(World w) => w.Talk.Now?.Who == Id && Length(w.Hero.Eye - Head) < 8 ? w.Hero.Eye : null; }

    // His lamp follows the player's eyes, a little late, so that both light one thing.
    private Vector3 _beam, _beamWas; private bool _shone;
    private void Shine(World world)
    {
        _beamWas = _beam; if (!Lit) { _shone = false; return; } var hero = world.Hero; Vector3 to;
        if (Gaze is { } seen && (_notice > 0 || _foe != null)) to = seen;
        else if (Whom != null && Length(hero.Feet - Feet) < 9) { var end = hero.Eye + Scale(hero.Forward, 14); to = world.Level.Rigid.CastRay(hero.Eye, end, out var hit, new RigidFilter { Dynamic = false }) ? hit.Point : end; }
        else to = Head + Scale(new Vector3(SinCos(Yaw).Sin, -.12f, -SinCos(Yaw).Cos), 9);
        // What is almost beside him would twist his arm off.
        var way = to - Head; float far = Length(way); if (far < 1.5f) way = Scale(way, 1.5f / MathF.Max(.01f, far)); if (MathF.Abs(Bearing(Head + way)) > 2) way = Scale(new Vector3(SinCos(Yaw).Sin, 0, -SinCos(Yaw).Cos), 6); float shake = (1 - Nerve) * .012f * Length(way); way += new Vector3(SinCos(world.Tick * .71).Sin, SinCos(world.Tick * .93).Cos, SinCos(world.Tick * .83).Sin) * shake;
        _beam = _shone ? _beam + Scale(Head + way - _beam, .11f) : Head + way; if (!_shone) (_shone, _beamWas) = (true, _beam);
    }

    // ---- Fighting

    /// <summary>What he shoots with, or null for empty hands, and what is left. He fights the way of <see cref="MantisProject.Ally"/>.</summary>
    public Weapon? Gun => Ally?.Weapon;
    public (int In, int Spare) Rounds => Ally is { } ally ? (ally.In, ally.Spare) : default;
    /// <summary>Ticks since he began to load, or 0, and ticks for which the last shot still shakes him.</summary>
    public int Loads => Ally is { Doing: "load" } ally ? ally.Since + 1 : 0;
    public int Kick { get; private set; }
    /// <summary>He has the gun at his shoulder.</summary>
    public bool Aims => _foe != null && Ally is { Doing: "aim" or "ready" or "back" };
    private Being? _foe; private int _look, _wind, _dry;

    /// <summary>Give him a gun and rounds. He then fights whatever attacks, and is as good as his nerve.</summary>
    public Person Armed(Weapon gun, int rounds) { Arm(gun, rounds); return this; }

    private bool Battle(World world)
    {
        if (Kick > 0) Kick--; if (--_look <= 0 || _foe is { Dead: true } or { Foe: false }) { _look = 15; var was = _foe; _foe = Pick(world); if (was is { Dead: true }) Call(world, "killed"); if (_foe != null && was == null) Call(world, MathF.Abs(Side(world, _foe)) < .5f ? "foe" : Side(world, _foe) > 0 ? "right" : "left"); }
        if (_foe is { } near) Nerve = MathF.Max(0, Nerve - (Apart(near.Feet) < 6 ? .0006f : .0001f));
        // Some acts hold him where he is: he is out of his mind, or a chapter needs him there.
        if (Doing is "frozen" or "shine" or "cover" or "sit" or "lie" or "row" or "overboard" or "dissect" || Doing?.StartsWith("lake-") == true) return false;
        // Who runs for his life with the player does not stop to shoot.
        if (world.Role is Flee && (Way.Count > 0 || Whom != null || Doing is "hurt" or "kneel")) return false;
        if (Ally is { } ally)
        {
            // What a chapter told him goes first as long as nothing is close.
            if (_dazed > 0 || Way.Count > 0 && (_foe == null || Apart(_foe.Feet) > 7)) return false; ally.Skill = .15f + .4f * Nerve; int had = ally.In; string did = ally.Doing; if (!ally.Tick(world)) return false;
            if (ally.In < had) Kick = 14; if (ally.Doing != did && ally.Doing == "load") Call(world, "load"); if (ally.Doing == "empty" && _dry++ == 0) Call(world, "empty"); _speed = default; return true;
        }
        if (_foe is not { } foe) return false; var paths = Footing.Of(world.Level); float far = Apart(foe.Feet);
        // With empty hands he keeps away from it, and close to the player if he follows him. He runs for a breath, then he stands.
        var away = Feet - foe.Feet; away.Y = 0; away = Scale(away, 1 / MathF.Max(.1f, Length(away))); float safe = foe.Girth + 9; var want = Vector3.Zero;
        if (_wind < 0) _wind++; else if (far < safe * .6f) { if (++_wind > 100) _wind = -200; } else if (_wind > 0) _wind--;
        if (far < safe) { want = Scale(away, _wind >= 0 ? 3.4f : 1.4f); var side = new Vector3(-away.Z, 0, away.X); if (!paths.Straight(Feet, Feet + away * 1.2f, out _)) want = Scale(side, (paths.Straight(Feet, Feet + side * 1.5f, out _) ? 1 : -1) * Length(want)); }
        else if (Whom != null && Apart(Whom()) > MathF.Max(6, Keep + 2)) { March(world, paths, Whom(), MathF.Max(Pace, 3.4f), true); return true; }
        else if (Way.Count > 0) { Wander(world); return true; }
        if (_dazed > 0) want = Scale(want, .4f); bool runs = Length(want) > 3; Move(world, paths, want, !runs); if (!runs) Turn(foe.Feet - Feet); return true;
    }
    private Being? Pick(World world)
    {
        Being? best = null; float near = MathF.Min(45, world.Fray.View * 1.15f);
        foreach (var being in world.Beings) { if (!being.Foe || being.Dead) continue; float far = Apart(being.Feet) + (being == _foe ? -3 : 0); if (far < near && (far < 6 || world.Level.Sees(Head, being.Feet + new Vector3(0, being.Tall * .6f, 0)))) (best, near) = (being, far); }
        return best;
    }
    /// <summary>How far to the player's right something is, in radians.</summary>
    private static float Side(World world, Being foe) { var way = foe.Feet - world.Hero.Feet; double turn = Math.Atan2(way.X, -way.Z) - world.Hero.Yaw; return (float)(turn - Math.Round(turn / Math.Tau) * Math.Tau); }

    // ---- Calling out

    private int _called = -9999;
    /// <summary>A short word in a fight. The words are in Story/Lines/Calls.cs. Nobody talks over the story, and nobody chatters.</summary>
    public void Call(World world, string what, bool always = false)
    {
        if (!always && (world.Tick - _called < 420 || Nerve < .15f) || Calls.Of(Id, what, (int)(Own(world.Tick) * 97)) is not { } line || what == "killed" && !world.Talk.Hushed) return; _called = world.Tick; if (world.Talk is { Now: null, Hushed: true }) world.Speak(line); else world.Say("call", Head, default, 1, Id, line.Id);
    }
}
