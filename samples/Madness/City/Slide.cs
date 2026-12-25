using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>On the back down a slope of glazed ice. Left and right steer, the axe brakes. It ends when the player has stopped beyond <paramref name="end"/>.</summary>
/// <param name="ground">Height of the ice over X and Z.</param>
/// <param name="fangs">What stands in the way: X, Z and its radius.</param>
/// <param name="end">The slide goes north. Here (Z) the ice gets level.</param>
/// <param name="lip">Whoever slides beyond this Z falls.</param>
internal sealed class Slide(Func<float, float, float> ground, Vector3[] fangs, float end, float lip) : Role
{
    private Vector3 _at, _speed; private double _lean; private int _numb, _loose; private bool _air; private readonly Arrest _axe = new();
    /// <summary>How hard the axe bites, from 0 to 1, for Hands.</summary>
    public float Bite { get; private set; }
    /// <summary>Metres per second, and how far the body leans to the right, from -1 to 1.</summary>
    public float Speed => Length(_speed);
    public float Lean => (float)_lean;
    public bool Air => _air;

    public override void Begin(World world) { var hero = world.Hero; _at = hero.Feet; _speed = new(0, 0, -2.5f); hero.Crouched = false; world.Say("crack", _at, Vector3.UnitY, 1.2f, "crust", "ice"); }
    public override void Tick(World world, in PlayerCommand command)
    {
        const float dt = World.Dt; var hero = world.Hero; Turn(world, command, -.7f, .8f, 0, 1.1f);
        bool dig = (command.Held & (PlayerButtons.Aim | PlayerButtons.Fire | PlayerButtons.Interact)) != 0 || command.MoveY < -.3; if (_numb > 0) { _numb--; dig = false; }
        Bite += ((dig && !_air ? 1 : 0) - Bite) * .07f; double wish = Math.Clamp(command.MoveX, -1, 1) * (_numb > 0 ? .3 : 1); _lean += (wish - _lean) * .09;
        float x = _at.X, z = _at.Z, h = ground(x, z), gx = (ground(x + .6f, z) - ground(x - .6f, z)) / 1.2f, gz = (ground(x, z + .6f) - ground(x, z - .6f)) / 1.2f, fast = MathF.Sqrt(_speed.X * _speed.X + _speed.Z * _speed.Z);
        if (_air) _speed.Y -= 9.8f * dt;
        else
        {
            // Down the slope, against the drag of the air, the ice and the axe. The faster, the wider the turns.
            _speed.X += (-9.8f * gx + (float)_lean * (4.2f + fast * .22f)) * dt; _speed.Z -= 9.8f * gz * dt; float drag = .16f + fast * fast * .0042f + Bite * 5.2f, keep = fast < .01f ? 0 : MathF.Max(0, 1 - drag * dt / fast); _speed.X *= keep * (1 - .9f * dt); _speed.Z *= keep;
            float climb = _speed.X * gx + _speed.Z * gz; if (climb < _speed.Y - .9f && fast > 7) { _air = true; world.Say("slide-leap", _at, _speed, 1, "hero"); } else _speed.Y = climb;
        }
        _at += _speed * dt; h = ground(_at.X, _at.Z); if (_air && _at.Y <= h) { _air = false; world.Say("land", _at, Vector3.UnitY, MathF.Min(1.5f, -_speed.Y / 6), "hero", "ice"); if (_speed.Y < -9) world.Wound(.12f, _at); _speed.Y = 0; } if (!_air) _at.Y = h;
        foreach (var fang in fangs)
        {
            float dx = _at.X - fang.X, dz = _at.Z - fang.Y, near = MathF.Sqrt(dx * dx + dz * dz), wide = fang.Z + .4f; if (near > wide || near < .01f) { if (near < wide + 1.1f && fast > 8 && world.Tick - _loose > 30) { _loose = world.Tick; world.Say("whoosh", new(fang.X, _at.Y + 1, fang.Y), _speed, fast / 16, "fang"); } continue; }
            float nx = dx / near, nz = dz / near, into = _speed.X * nx + _speed.Z * nz; (_at.X, _at.Z) = (fang.X + nx * wide, fang.Y + nz * wide); if (into > 0) continue;
            _speed.X -= nx * into * 1.35f; _speed.Z -= nz * into * 1.35f; if (into < -2) { _numb = 40; world.Say("impact", _at + new Vector3(0, .8f, 0), new(nx, 0, nz), -into / 6, "hero", "stone"); world.Wound(Math.Clamp((-into - 1.5f) * .075f, .05f, .7f), new(fang.X, _at.Y + 1, fang.Y)); }
        }
        if (world.Tick % 12 == 0) world.Say(Bite > .4f ? "chip" : "slide", _at, -_speed, Math.Clamp(fast / 14, .1f, 1.5f), "hero", "ice");
        hero.Feet = _at; hero.Speed = 0; hero.Noise = 14; hero.Roll = (float)Math.Round(_lean * .16, 5); hero.Eye = _at + new Vector3(0, .95f - .27f * Arrest.Down(Bite), .3f); if (hero.Pitch > -.24) hero.Pitch += (-.24 - hero.Pitch) * .07 * Arrest.Down(Bite);
        _axe.Tick(world, Bite, fast, (float)_lean, _air); if (_at.Z < lip) world.Lose("fell"); else if (_at.Z < end && fast < .5f) world.Be(new Walk());
    }
    public override CameraPose Eyes(World world) => base.Eyes(world) with { FieldOfView = 1.15f + MathF.Min(.3f, Speed * .016f) };
    public override void Draw(Scene scene, World world, in Sight sight) { world.Hero.Limbs.Draw(scene, world, sight); _axe.Draw(scene, world, sight); }
    public override IEnumerable<(string, string)> Prompts(World world) => [("move", "Steer"), ("aim", "Dig the axe in")];
    public override PlayerCommand Guide(World world)
    {
        // Look for the freest line ahead, a second or two away.
        float fast = MathF.Max(4, Speed), best = -1e9f, go = 0; for (int i = -6; i <= 6; i++) { float x = _at.X + i * 1.5f, free = -MathF.Abs(i) * .25f - MathF.Abs(x - 30) * .08f; foreach (var f in fangs) { float ahead = _at.Z - f.Y; if (ahead > -1 && ahead < fast * 2.6f && MathF.Abs(x - f.X) < f.Z + 2) free -= (f.Z + 2 - MathF.Abs(x - f.X)) * 4; } if (free > best) (best, go) = (free, i * 1.5f); }
        bool stop = _at.Z < (end + lip) / 2 + Speed * Speed / 9 + 4; return Walk.Toward(world, _at + new Vector3(0, .9f, -20)) with { MoveX = Math.Clamp(go * .5 - _speed.X * .22, -1, 1), Held = stop || Speed > 15 ? PlayerButtons.Aim : 0 };
    }
}

/// <summary>A friend hangs over the edge on the rope around the player's waist. Dig in when his weight comes, and pull while it is off the rope.</summary>
/// <param name="edge">Where the rope runs over the edge. It is north of the player.</param>
internal sealed class Rescue(string friend, Vector3 edge, Vector3 safe) : Role
{
    private const float Deep = 7.5f; private float _slip = 3.6f, _slide; private int _tick, _late; private Vector3 _side; private readonly Arrest _axe = new(); private readonly Vector3[] _grip = new Vector3[2], _wasGrip = new Vector3[2]; private float _came;
    /// <summary>Metres of rope that are in, from 0 to 1, how hard the axe bites, and how hard he pulls just now.</summary>
    public float Share { get; private set; }
    public float Bite { get; private set; }
    public float Pull { get; private set; }
    private const int Swing = 170, Warn = 34, Hang = 62;
    public bool Coming => _tick % Swing > Swing - Hang - Warn && _tick % Swing <= Swing - Hang + 20;
    public override void Begin(World world) { _side = world.Hero.Feet - edge; _side.Y = 0; _slip = MathF.Max(3.6f, Length(_side)); _side = Scale(_side, 1 / MathF.Max(.1f, Length(_side))); world.Say("rope", edge, -Vector3.UnitY, 1.5f, friend, "jerk"); world.Hero.Pitch = -.2; }
    public override void Tick(World world, in PlayerCommand command)
    {
        const float dt = World.Dt; var hero = world.Hero; Turn(world, command, -1, .8f, 0, 1); _tick++; int at = _tick % Swing; bool warn = at == Swing - Hang - Warn, heavy = at >= Swing - Hang, dig = (command.Held & (PlayerButtons.Aim | PlayerButtons.Crouch)) != 0, haul = (command.Held & (PlayerButtons.Interact | PlayerButtons.Fire)) != 0 && !dig;
        if (warn) world.Say("rope", edge, -Vector3.UnitY, .7f, friend, "creak"); if (at == Swing - Hang) world.Say("rope", edge, -Vector3.UnitY, 1.4f, friend, "jerk");
        Bite += ((dig ? 1 : 0) - Bite) * .16f; Pull += ((heavy ? 1 : .2f) - Pull) * .25f; float hold = 1 - Bite; _slide += ((heavy ? 2.1f * hold : 0) - _slide) * .3f; _slip -= _slide * dt; if (heavy && hold > .5f && _late++ % 14 == 0) world.Say("slide", hero.Feet, new(0, 0, -1), 1, "hero", "ice");
        // The first jerk drags the player to the edge.
        if (_slip > 3.7f) { _slip = MathF.Max(3.6f, _slip - 11 * dt); _tick = 0; if (world.Tick % 8 == 0) world.Say("slide", hero.Feet, new(0, 0, -1), 1.3f, "hero", "ice"); }
        else if (haul && !heavy) { Share = MathF.Min(1, Share + dt / 7.5f); if (_tick % 26 == 0) { world.Say("haul", hero.Eye, _side, Share, "hero"); _slip = MathF.Min(3.6f, _slip + .06f); } }
        hero.Feet = new Vector3(edge.X, hero.Feet.Y, edge.Z) + Scale(_side, _slip); hero.Eye = hero.Feet + new Vector3(0, .85f - .2f * Arrest.Down(Bite), 0); if (hero.Pitch > -.24) hero.Pitch += (-.24 - hero.Pitch) * .07 * Arrest.Down(Bite); hero.Roll = 0; hero.Speed = 0;
        Hands(world, haul && !heavy);
        if (world.Find<Person>(friend) is { } man) { man.Stop(); man.Put(edge + new Vector3(0, -2.2f - (1 - Share) * Deep, -.5f), 3.14f, world); if (Share >= 1) man.Put(world.Level.Floor(edge + Scale(_side, 1.4f)), 3.14f); }
        if (_slip < .1f) { world.Lose("fell"); return; } if (Share >= 1) { hero.Feet = safe; world.Say("land", edge, Vector3.UnitY, .6f, friend, "ice"); world.Be(new Walk()); }
    }
    // Hand over hand with the back, and when he swings back the axe goes into the ice and one hand keeps the rope.
    private void Hands(World world, bool hauls)
    {
        var hero = world.Hero; var from = hero.Eye - new Vector3(0, .30f, 0); var to = edge + new Vector3(0, .04f, 0) - from; var line = Scale(to, 1 / MathF.Max(.1f, Length(to))); var right = new Vector3(_side.Z, 0, -_side.X); float phase = hauls ? _tick % 52 / 52f : 0; if (hauls) _came += .0148f;
        for (int i = 0; i < 2; i++)
        {
            // Each one draws half a metre of rope to the chest, and reaches over the other for more.
            float t = (phase + i * .5f) % 1, along = !hauls ? i == 0 ? .58f : .36f : t < .62f ? .66f - .40f * Smooth_(t / .62f) : .26f + .40f * Smooth_((t - .62f) / .38f), over = hauls && t > .62f ? .07f * SinCos((t - .62f) / .38f * Math.PI).Sin : 0; along += .07f * Pull * (1 - Bite) + .004f * SinCos(world.Tick * 1.9 + i).Sin * Pull;
            _wasGrip[i] = _grip[i]; _grip[i] += (from + Scale(line, along) - _grip[i]) * (_grip[i] == default ? 1 : .35f); if (_wasGrip[i] == default) _wasGrip[i] = _grip[i]; if (i == 1 && Bite > .25f) continue;
            hero.Limbs.GripWorld(world, i == 0, _grip[i] + new Vector3(0, over, 0) + Scale(right, i == 0 ? -.4f * over : .4f * over), i == 0 ? line : -line, new Vector3(0, .7f, 0) + Scale(right, i == 0 ? -.7f : .7f), "stick", 3.4f);
        }
        if (Bite > .25f) _axe.Tick(world, Bite, _slide * 3, rope: true);
    }
    private static float Smooth_(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        world.Hero.Limbs.Draw(scene, world, sight); if (Bite > .25f) _axe.Draw(scene, world, sight); if (_grip[0] == default) return; var a = Vector3.Lerp(_wasGrip[0], _grip[0], sight.Blend); var b = Vector3.Lerp(_wasGrip[1], _grip[1], sight.Blend); if (Vector3.Distance(a, edge) > Vector3.Distance(b, edge)) (a, b) = (b, a);
        var waist = sight.Eye + new Vector3(0, -.62f, 0) + _side * .06f; var lip = edge + new Vector3(0, .03f, 0); var points = new List<Vector3>(); if (world.Find<Person>(friend) is { } man) points.Add(man.At(sight.Blend) + new Vector3(0, 1.05f, 0)); points.Add(edge + new Vector3(0, -.12f, 0) - _side * .10f); points.AddRange(Cord.Hang(lip, a, .10f * (1 - Pull))); if (Bite < .5f) points.Add(b); points.AddRange(Cord.Hang(Bite < .5f ? b : a, waist, .10f, 8)); Cord.Draw(scene, points, .0065f, -_came);
    }
    public override IEnumerable<(string, string)> Prompts(World world) => [("aim", "Dig in"), ("interact", $"Haul  {(int)(Share * 100)} %")];
    public override PlayerCommand Guide(World world) => Walk.Toward(world, edge) with { Held = _tick % Swing > Swing - Hang - Warn + 8 ? PlayerButtons.Aim : PlayerButtons.Interact };
}

/// <summary>Down a wall on a rope. Hold crouch to let the rope run, kick off from ledges with jump. Somebody above may cut it.</summary>
/// <param name="cut">Seconds until the rope goes, or null.</param>
internal sealed class Descend(Vector3 top, Vector3 foot, Vector3 wall, float? cut = null) : Role
{
    private float _down, _speed, _out, _push; private int _tick; private bool _gone; private readonly Vector3[] _grip = new Vector3[2], _wasGrip = new Vector3[2]; private int _fell;
    /// <summary>Metres of rope that are out, how fast it runs, and how far the feet are from the wall.</summary>
    public float Out => _down;
    public float Runs => _speed;
    public float Off => _out;
    public override void Begin(World world) { world.Hero.Yaw = Math.Atan2(-wall.X, wall.Z); world.Say("rope", top, -Vector3.UnitY, .6f, "hero", "creak"); }
    public override void Tick(World world, in PlayerCommand command)
    {
        const float dt = World.Dt; var hero = world.Hero; float deep = top.Y - foot.Y; Turn(world, command); _tick++;
        if (!_gone && cut is { } c && _tick > c * 60) { _gone = true; world.Say("rope", top, -Vector3.UnitY, 2, "hero", "snap"); }
        bool run = (command.Held & PlayerButtons.Crouch) != 0 || command.MoveY < -.3 || (command.Held & PlayerButtons.Sprint) != 0; float want = run ? _out > .15f ? 5.4f : 2.6f : 0; _speed = _gone ? _speed + 9.8f * dt : _speed + (want - _speed) * .09f;
        if ((command.Pressed & PlayerButtons.Jump) != 0 && _out < .1f && !_gone) { _push = 2.4f; world.Say("land", hero.Feet, wall, .5f, "hero", "stone"); } _push -= 4.2f * dt; _out = MathF.Max(0, _out + _push * dt); if (_out == 0) { if (_push < -1) world.Say("land", hero.Feet, wall, .4f, "hero", "stone"); _push = 0; }
        _down += _speed * dt; if (_tick % 30 == 0 && _speed > .5f) world.Say("rope", hero.Eye, Vector3.UnitY, _speed / 4, "hero", "runs"); hero.Feet = top + new Vector3(0, -_down, 0) + Scale(wall, .55f + _out); hero.Eye = hero.Feet + new Vector3(0, 1.4f, 0); hero.Roll = 0; hero.Speed = 0;
        Hands(world); if (_down < deep) return; if (_speed > 4.2f) world.Wound(MathF.Min(.75f, (_speed - 3.6f) * .11f), foot); world.Say("land", foot, Vector3.UnitY, _speed / 5, "hero", "ice"); hero.Feet = foot; if (world.Needs.Life > 0) world.Be(new Walk());
    }
    // One hand above the face, one at the hip that brakes. It opens a little when the rope runs, and both clutch at nothing when it is cut.
    private void Hands(World world)
    {
        var hero = world.Hero; var into = Scale(wall, -1); var right = new Vector3(-into.Z, 0, into.X); if (_gone) _fell++; float runs = Math.Clamp(_speed / 5, 0, 1), hum = .005f * runs * SinCos(_tick * 1.7).Sin; for (int i = 0; i < 2; i++) _wasGrip[i] = _grip[i];
        _grip[0] = hero.Eye + Scale(into, .47f) + Scale(right, -.11f + hum) + new Vector3(0, .05f + .04f * runs + .42f * (float)Math.Clamp(hero.Pitch, -.8, 0), 0); _grip[1] = hero.Eye + Scale(into, .36f + .05f * runs) + Scale(right, .17f + .06f * runs) + new Vector3(0, -.36f + hum - .06f * runs, 0); if (_wasGrip[0] == default) (_wasGrip[0], _wasGrip[1]) = (_grip[0], _grip[1]);
        if (_fell > 5) { var (s, c) = SinCos(_fell * .34); hero.Limbs.Reach(true, new(-.24f + .05f * s, .02f + .07f * c, -.46f), new(-.2f, .9f, -.5f), new(-.3f, .2f, 1), "open", 3); hero.Limbs.Reach(false, new(.24f + .05f * c, -.02f - .07f * s, -.46f), new(.2f, .9f, -.5f), new(.3f, .2f, 1), "open", 3); return; }
        hero.Limbs.GripWorld(world, true, _grip[0], Vector3.UnitY, wall + Scale(right, -.8f), "stick", 3); hero.Limbs.GripWorld(world, false, _grip[1], Vector3.UnitY + Scale(right, .5f), wall + Scale(right, .8f), runs > .55f ? "bottle" : "stick", 3);
    }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        world.Hero.Limbs.Draw(scene, world, sight); if (_grip[0] == default) return; var a = Vector3.Lerp(_wasGrip[0], _grip[0], sight.Blend); var b = Vector3.Lerp(_wasGrip[1], _grip[1], sight.Blend); float t = _fell / 60f, off = 4.9f * t * t; var points = new List<Vector3>();
        var knob = top + Vector3.UnitY * .05f + wall * .30f; if (_gone) { points.AddRange(Cord.Hang(a + new Vector3(0, MathF.Max(.1f, 3.2f - off * .5f), 0) + wall * .5f, a, -.35f, 14)); } else { points.Add(knob); points.Add(a); } var low = new Vector3(b.X, MathF.Max(foot.Y + .02f, b.Y - 9), b.Z) + wall * .05f; if (!_gone) { points.Add(b); points.AddRange(Cord.Hang(b, low, 0, 6)); } Cord.Draw(scene, points, .0075f, _down, near: false);
    }
    public override IEnumerable<(string, string)> Prompts(World world) => [("crouch", "Let the rope run"), ("jump", "Kick off")];
    public override PlayerCommand Guide(World world) => new(Held: PlayerButtons.Crouch, Pressed: _tick % 50 == 20 && top.Y - foot.Y - _down > 6 ? PlayerButtons.Jump : 0);
}
