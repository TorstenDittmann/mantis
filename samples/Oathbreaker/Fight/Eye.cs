using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The camera of the fight: over a shoulder, calm, and never inside a wall. With a lock it stands so far to the side that the
/// knight never covers the foe, and lets both move a little before it follows. It advances with the ticks and hands its
/// picture to a <see cref="CameraDirector"/>, which cutscenes take over.
/// </summary>
internal sealed class Eye
{
    private readonly CameraProbe _walls; private Vector3 _pivot; private float _distance = 3.4f, _reach = 3.4f, _field = .85f, _locked, _quiet, _tall = 1.52f, _side = .52f;
    private Spring _push = new(5.5f, .42f), _turn = new(6.5f, .40f), _punch = new(4.5f, .55f); private bool _cut = true;

    /// <summary>The direction the camera looks along, as a heading and a tilt down.</summary>
    public float Yaw { get; private set; }
    public float Pitch { get; private set; }
    public CameraPose Pose { get; private set; }
    /// <summary>Keep both fighters in view when the screen is narrower than the duel.</summary>
    public static CameraPose ForScreen(CameraPose pose, float aspect)
    {
        if (aspect >= 1.5f) return pose;
        // Preserve the horizontal field down to a tablet in portrait. On a phone, limit the
        // vertical field to about 81 degrees at rest so the knight still fills a third of the height.
        float half = Tan(pose.FieldOfView * .5f) * Min(1.9f, 1.5f / aspect);
        return pose with { FieldOfView = 2 * Atan(half) };
    }
    /// <summary>How near the camera stands. Very near, the knight should fade out of the way.</summary>
    public float Reach => _reach;

    public Eye(World world)
    {
        var solids = CameraProbes.Boxes(world.Level.Solids); var veils = CameraProbes.Boxes(world.Level.Veils); _walls = (from, way, most, radius) => veils(from, way, solids(from, way, most, radius), radius); Behind(world.Hero);
    }

    /// <summary>Stand behind a body at once, as after a death or a cut.</summary>
    public void Behind(Fighter hero) { (Yaw, Pitch) = (hero.Yaw, .17f); _pivot = hero.Feet; _brink = null; _cut = true; _push = new(5.5f, .42f); _turn = new(6.5f, .40f); _punch = new(4.5f, .55f); Place(hero); }

    /// <summary>Advance one tick after the world has moved.</summary>
    public void Tick(World world, Fighter? target, float lookX, float lookY)
    {
        const float dt = 1 / 60f; var hero = world.Hero; bool still = Abs(lookX) + Abs(lookY) < 1e-4f; _quiet = still ? _quiet + dt : 0;
        // A riposte is watched from the side and from near by, with a lock or without one.
        if (hero.Partner != null) target = hero.Partner; else target ??= hero.Prey; _near = Turn.Damp(_near, hero.Partner != null ? 1 : 0, hero.Partner != null ? .11f : .28f, dt); _locked = Turn.Damp(_locked, target != null ? 1 : 0, .13f, dt);
        var feet = hero.PlacementAt(1).Translation; bool lies = hero.Doing is Doing.Down or Doing.Dead; _low = Turn.Damp(_low, lies ? 1 : 0, lies ? .25f : .45f, dt);
        var from = _pivot;
        // Whoever lies on the ground is where his body is.
        if (_low > .01f) feet = Vector3.Lerp(feet, hero.Middle with { Y = feet.Y }, _low); float far = Vector3.Distance(_pivot with { Y = 0 }, feet with { Y = 0 });
        // Stairs move it slowly. In a long fall it stays with him.
        float behind = (_pivot.Y - feet.Y) / .5f; _pivot = far > 6 ? feet : new(Turn.Damp(_pivot.X, feet.X, .055f, dt), Turn.Damp(_pivot.Y, feet.Y, .11f / (1 + behind * behind), dt), Turn.Damp(_pivot.Z, feet.Z, .055f, dt));
        _drift = far > 6 ? default : Vector3.Lerp(_drift, (_pivot - from) / dt, .15f);
        if (target != null) { Frame(world, hero, target); if (!still) Yaw = Turn.Wrap(Yaw + lookX * .15f); }
        else
        {
            Yaw = Turn.Wrap(Yaw + lookX); Pitch = Math.Clamp(Pitch + lookY, -.95f, 1.2f); bool walks = hero.Soles.Speed > 1 && hero.Doing == Doing.Free; _swing = 0; _course = Yaw;
            // Left alone, it drifts behind the one who walks.
            if (walks && _quiet > .9f) { float off = Turn.Wrap(hero.Yaw - Yaw); if (Abs(off) < 2.4f) Yaw = Turn.Wrap(Yaw + Sin(off) * .75f * dt * Math.Clamp((_quiet - .9f) * 1.5f, 0, 1)); Pitch = Turn.Damp(Pitch, .16f, 1.6f, dt); }
            bool runs = hero.Soles.Speed > hero.Kind.Dashes + .15f; float aside = Aside(world, hero, runs ? .40f : .52f, out bool fights); _distance = Turn.Damp(_distance, runs ? 3.75f : 3.35f, .35f, dt); _tall = Turn.Damp(_tall, fights ? 1.72f : 1.54f, .3f, dt); _side = Turn.Damp(_side, aside, fights ? .22f : .40f, dt);
        }
        if (hero.Doomed) { Watch(hero); return; }
        _field = Turn.Damp(_field, hero.Soles.Speed > hero.Kind.Dashes + .15f ? .93f : .85f - .10f * _near, float.Lerp(.25f, .10f, _near), dt);
        foreach (var cue in world.Cues) Feel(cue, hero);
        // How the ground rises ahead. A lock looks at the foe instead.
        var step = Turn.Heading(Yaw) * .6f; float rise = 0; if (hero.Doing != Doing.Falling && world.Level.Ground(hero.Feet + step, .6f, .6f, out var ahead) && world.Level.Ground(hero.Feet - step, .6f, .6f, out var behind_)) rise = Atan2(ahead.Height - behind_.Height, 1.2f);
        _slope = Turn.Damp(_slope, (Abs(rise) > .12f ? .8f * rise : 0) * (1 - _locked), .30f, dt); _push.Tick(dt); _turn.Tick(dt); _punch.Tick(dt); Place(hero);
    }

    // Nobody falls with him. The camera steps to the brink and looks after him.
    private void Watch(Fighter hero)
    {
        const float dt = 1 / 60f; var eye = Pose.Eye; if (_brink == null) (_brink, _sight) = (hero.Feet + Vector3.UnitY * 2.6f - Turn.Heading(Yaw) * .9f, Vector3.Normalize(Pose.Target - eye)); var goal = _brink.Value;
        var step = new Vector3(Turn.Damp(eye.X, goal.X, .30f, dt), Turn.Damp(eye.Y, goal.Y, .30f, dt), Turn.Damp(eye.Z, goal.Z, .30f, dt)) - eye; float far = step.Length(); if (far > 1e-4f) eye += step / far * Clamp(_walls(eye, step / far, far, .20f), far);
        _sight = Vector3.Normalize(Vector3.Lerp(_sight, Vector3.Normalize(hero.Middle - eye), 1 - Pow(2, -dt / .07f))); Pose = new(eye, eye + _sight * 3, _field) { Roll = Pose.Roll * .95f };
    }
    private Vector3? _brink; private Vector3 _sight;

    // How far from the knight's spine the view on the foe has to pass, so that neither helmet nor shoulders cover him.
    private const float Clear = .74f;

    // Stand beside the line from the knight to the foe and look at a point between both.
    private void Frame(World world, Fighter hero, Fighter foe)
    {
        const float dt = 1 / 60f; var to = foe.Feet - _pivot; float apart = Max(.7f, new Vector2(to.X, to.Z).Length()), course = Atan2(to.X, to.Z), size = Max(1, Max(foe.Kind.Scale, hero.Kind.Scale)); _course = Turn.Wrap(_course + Turn.Wrap(course - _course) * (1 - Pow(2, -dt / .05f)));
        int others = 0; bool blows = Strikes(hero); foreach (var other in world.Foes) if (other.Alive && Vector3.DistanceSquared(other.Feet, hero.Feet) < 30) { if (other != foe && other.Mind != null) others++; blows |= Strikes(other); }
        // Where it stands now, seen from the knight.
        var flat = Turn.Heading(Yaw) * (_distance * Cos(Pitch)) - new Vector3(-Cos(Yaw), 0, Sin(Yaw)) * _side; float bearing = Atan2(flat.X, flat.Z), radius = Max(.5f, flat.Length()), tall = _tall + Sin(Pitch) * _distance, lean = Turn.Wrap(Yaw - bearing);
        float back = 2.65f + .9f * _low - .75f * _near + .16f * Math.Clamp(apart - 1.5f, 0, 8) + .5f * (size - 1) + .22f * Math.Min(others, 3), aside = Min(2.2f, Clear * size * (apart + back) / apart), least = Atan2(aside, back) + .22f * _near, wide = Sqrt(aside * aside + back * back);
        float turn = Room(course, bearing, least, wide, 2.05f, blows), off = Turn.Wrap(course + turn - bearing);
        // Slow when the foe is near and swings around quickly, so that a dodge past him does not whip the picture round.
        float haste = .693f / float.Lerp(.15f, .10f, Turn.Smooth(1.2f, 4, apart)); _swing = Turn.Damp(_swing, Math.Clamp(off * haste, -3.4f, 3.4f), .035f, dt); bearing += _swing * dt; radius = Turn.Damp(radius, wide, .26f, dt); tall = Turn.Damp(tall, 2.05f - .30f * _near + .25f * (size - 1) + .08f * Math.Min(others, 3), .20f, dt);
        // One who stands high above, as on the wall the knight fell from, must not draw the view away from him.
        float his = Math.Clamp(foe.Middle.Y - .08f - _pivot.Y, .5f - .45f * apart, 1.2f + .35f * apart);
        var eye = -Turn.Heading(bearing) * radius; var middle = Turn.Heading(course) * (Min(apart, 5) * float.Lerp(.62f, .34f, _low)); var see = middle - eye; float height = float.Lerp(float.Lerp(1.22f, .35f, _low), hero.Partner != null ? Max(.88f, his) : his, float.Lerp(.6f, .4f, _low)); lean = Turn.Damp(lean, Turn.Wrap(Atan2(see.X, see.Z) - bearing), .10f, dt);
        Pitch = Turn.Damp(Pitch, Math.Clamp(Atan2(tall - height, new Vector2(see.X, see.Z).Length()), -.45f, .75f), .16f, dt); Yaw = Turn.Wrap(bearing + lean); _distance = radius * Cos(lean) / Cos(Pitch); _side = radius * Sin(-lean); _tall = tall - Sin(Pitch) * _distance;
        _ahead = Turn.Damp(_ahead, Max(1.2f, new Vector2(see.X, see.Z).Length() / Cos(Pitch) - _distance), .10f, dt);
    }
    private float _ahead = 2, _swing, _course, _low, _near; private int _hand = 1; private float _open;
    private static bool Strikes(Fighter one) => one.Doing == Doing.Moving && one.Motion is { Cuts.Length: > 0 } move && one.At < move.Cuts[^1].To;

    /// <summary>The heading that the stick's forward means: towards the foe with a lock, and else along the view.</summary>
    public float Way => Turn.Wrap(Yaw + Turn.Wrap(_course - Yaw) * _locked);

    // The angle beside the line to the foe at which to stand. It may drift a little before the camera follows. With a wall in
    // the way it goes further round, or over to the other shoulder, but never while a blow is on its way.
    private float Room(float course, float bearing, float least, float wide, float tall, bool blows)
    {
        const float Loose = .24f; float best = float.NegativeInfinity, chosen = _open, now = Turn.Wrap(bearing - course); int hand = _hand; var pivot = _pivot + Vector3.UnitY * 1.62f;
        for (int side = -1; side <= 1; side += 2) for (int step = 0; step <= 4; step++)
        {
            if (side != _hand && blows && Abs(now) < 1.3f) continue;
            float turn = step == 0 ? side * Math.Clamp(now * side, least, least + Loose) : side * (least + .3f * step); var back = Vector3.Normalize(-Turn.Heading(course + turn) * wide + Vector3.UnitY * (tall - 1.62f));
            float free = Clamp(_walls(pivot, back, wide, .25f), wide) / wide, score = Min(1, free * 1.12f) - .08f * step - .07f * Abs(Turn.Wrap(turn - now)) - (side != _hand ? .16f : 0) + (step == 0 ? .03f : 0); if (score > best) (best, chosen, hand) = (score, turn, side);
        }
        _hand = hand; return _open = chosen;
    }

    // Without a lock the player turns the view. The camera only steps aside when the knight covers the foe he fights.
    private float Aside(World world, Fighter hero, float usual, out bool fights)
    {
        fights = false; Fighter? foe = null; float near = 5.5f; foreach (var other in world.Foes) { float far = Vector3.Distance(other.Feet, hero.Feet) - (other == hero.Target ? 1 : 0); if (other.Alive && other.Mind != null && far < near) (near, foe) = (far, other); }
        if (foe == null) { _hand = 1; return usual; }
        var to = foe.Feet - _pivot; float ahead = Vector3.Dot(to, Turn.Heading(Yaw)), beside = Vector3.Dot(to, new(-Cos(Yaw), 0, Sin(Yaw))), back = _distance * Cos(Pitch); if (ahead < .5f) return usual; fights = true;
        // The view on the foe passes the knight at side + (beside - side) * back / (back + ahead).
        float By(int hand) => hand * Math.Clamp(hand * (hand * Clear * (back + ahead) - beside * back) / ahead, hand > 0 ? .30f : .45f, 1.05f); float right = By(1), left = By(-1); if (!Strikes(hero) && !Strikes(foe) && Abs(_hand > 0 ? right : left) > Abs(_hand > 0 ? left : right) + .35f) _hand = -_hand;
        return _hand > 0 ? right : left;
    }

    // Blows push the camera the way they go. Small, or it makes people sick.
    private void Feel(in Cue cue, Fighter hero)
    {
        bool near = Vector3.DistanceSquared(cue.At, hero.Feet) < 36, mine = cue.Who == hero.Id, by = cue.By == hero.Id; if (!near) return;
        var local = Vector3.Transform(cue.Direction, Turn.Yaw(-Yaw)); float s = Min(cue.Strength, 2);
        switch (cue.Name)
        {
            case "hit":
                // What he deals goes deep: the harder the blow, the more the view drops with it.
                float deep = by ? Max(0, Min(cue.Strength, 2.5f) - .8f) : 0;
                _push.Kick(cue.Direction * ((mine ? 1.3f : 1.5f) * s) - Vector3.UnitY * (1.3f * deep)); _turn.Kick(new Vector3(local.X * .40f, .34f, -local.X * .50f) * s + new Vector3(0, .50f * deep, 0)); if (by) _punch.Kick(new(-1.0f * s - .8f * deep, 0, 0)); break;
            case "thud": if (mine) { _push.Kick(new(0, -.75f * s, 0)); _turn.Kick(new(0, .16f * s, 0)); } break;
            case "clash": _push.Kick(cue.Direction * (.9f * s)); _turn.Kick(new Vector3(local.X * .22f, .22f, -local.X * .30f) * s); if (by) _punch.Kick(new(-.6f * s, 0, 0)); break;
            case "parry": _push.Kick(-Turn.Heading(Yaw) * .9f); _turn.Kick(new(.10f, -.28f, .22f)); break;
            case "break": _push.Kick(new(0, -.8f, 0)); _turn.Kick(new(0, .35f, .2f)); break;
            case "clang": if (by || mine) _turn.Kick(new(0, .16f, .16f)); break;
            // Forty kilos of steel come down with every step.
            case "step": if (mine && hero.Kind.Heavy > 0) { _push.Kick(new(0, -.17f * s * hero.Kind.Heavy, 0)); _turn.Kick(new(0, .022f * s * hero.Kind.Heavy, 0)); } break;
            case "land": if (mine) { _push.Kick(new(0, -1.1f * s, 0)); _turn.Kick(new(0, .20f * s, 0)); } break;
            case "rubble": _push.Kick(new(0, -.9f * s, 0)); _turn.Kick(new(.1f, .3f * s, .15f * s)); break;
            case "timber": _push.Kick(new(0, -.5f * s, 0)); _turn.Kick(new(.08f, .14f * s, .10f * s)); break;
        }
    }

    private void Place(Fighter hero)
    {
        // Squeezed against a wall, it looks over the shoulder from higher up. With no room at all it looks down over the helmet.
        float tight = _tight = Turn.Damp(_tight, 1 - Turn.Smooth(1.1f, 2.5f, _reach), .16f, 1 / 60f), press = _press = Turn.Damp(_press, 1 - Turn.Smooth(.45f, 1.15f, _reach), .14f, 1 / 60f);
        float yaw = Yaw + _turn.Value.X; var right = new Vector3(-Cos(yaw), 0, Sin(yaw)); const float Skin = .20f;
        float size = float.Lerp(1, hero.Kind.Scale, .8f), lift = .42f * tight * float.Lerp(1 - Turn.Smooth(.05f, .30f, _bend - _slope), 1, press) + .45f * press; var pivot = _pivot + Vector3.UnitY * (1.54f * size); lift = Clamp(_walls(pivot, Vector3.UnitY, lift + .01f, Skin), lift); pivot.Y += lift;
        // From the head to the shoulder, and from there straight to its place.
        (Vector3 Origin, Vector3 Forward, Vector3 Way, float Most, float Free) Back(float bend, float share, Vector3 on = default)
        {
            float side = (_side + Sign(_side) * .12f * tight) * share, shoulder = Math.Clamp(side, -.45f, .45f); var out_ = right * Sign(shoulder); var head = pivot + on; var origin = head + out_ * Clamp(_walls(head, out_, Abs(shoulder), Skin + .01f), Abs(shoulder));
            float pitch = Math.Clamp(Pitch + _turn.Value.Y + .22f * tight * (1 - Turn.Smooth(.05f, .30f, bend - _slope)) + .15f * press - bend * (1 - press), -1.2f, 1.3f); var forward = Turn.Heading(yaw) * Cos(pitch) - Vector3.UnitY * Sin(pitch);
            var way = _pivot + on + Vector3.UnitY * (_tall * size + lift) + right * side - forward * _distance - origin; float most = Max(.1f, way.Length()); way /= most; return (origin, forward, way, most, Clamp(_walls(origin, way, most, Skin), most));
        }
        // On stairs it looks along them. Under a low arch it goes down and behind the knight until it has room.
        float low = _slope, beside = 1; var soon = _cut ? default : _drift * (.4f - .2f * _locked); float Room(float bend, float share) { var now = Back(bend, share); return soon == default ? now.Free : Min(now.Free, Back(bend, share, soon).Free); }
        float best = Room(low, 1); if (best < float.Lerp(2.6f, 1.9f, _locked))
        {
            best += .3f; for (int s = 0; s < 4; s++) for (int k = 0; k <= 4; k++) { float share = s switch { 0 => 1, 1 => .4f, 2 => -.3f, _ => -1 }, bend = _slope + .11f * k, score = Room(bend, share) - .16f * k - (.12f + .18f * _locked) * s; if (score > best) (best, low, beside) = (score, bend, share); }
        }
        _bend = _cut ? low : Turn.Damp(_bend, low, .20f, 1 / 60f); _beside = _cut ? beside : Turn.Damp(_beside, beside, .20f, 1 / 60f); var (origin, forward, way, most, free) = Back(_bend, _beside);
        // Feel for walls beside the way back and come in gently before one of them blocks the view.
        float ahead = free; foreach (float turn in (ReadOnlySpan<float>)[-.30f, .30f]) ahead = Min(ahead, Max(1.6f, Clamp(_walls(origin, Vector3.Transform(way, Turn.Yaw(turn)), most, Skin), most) + .5f));
        if (hero.Doing == Doing.Falling || hero.Plunges)
        {
            // The ledge behind one who falls must not come between. Feel for it below his feet, before it does.
            float Below(float height) { var from = _pivot + Vector3.UnitY * height; var line = origin + way * most - from; float whole = line.Length(); return Clamp(_walls(from, line / whole, whole, .12f), whole) / whole * most; }
            ahead = Min(ahead, Max(1.3f, Below(-.9f))); free = Min(free, Max(.9f, Below(.8f)));
        }
        _reach = _cut ? free : Min(free, Turn.Damp(_reach, ahead, ahead < _reach ? .14f : .32f, 1 / 60f));
        var eye = origin + way * _reach;
        // The edge of a pillar can move its place at once. When nothing stands in between it glides there. Turning the view is no such move.
        var turned = Quaternion.CreateFromYawPitchRoll(yaw, Pitch, 0);
        if (!_cut)
        {
            var was = Vector3.Transform(_stood, turned); var gap = eye - _pivot - was; float jump = gap.Length();
            if (jump > .16f)
            {
                var line = _pivot + was + gap * ((.16f + .25f * (jump - .16f)) / jump) - pivot;
                float whole = line.Length();
                // The smoothed position needs the same clearance as the initial
                // sweep, including at the edge of a pillar.
                if (whole > .05f && _walls(pivot, line / whole, whole, Skin) >= whole - .001f) eye = pivot + line;
            }
        }
        _stood = Vector3.Transform(eye - _pivot, Quaternion.Conjugate(turned)); _cut = false;
        var push = _push.Value; float length = push.Length(); if (length > 1e-4f) eye += push / length * Clamp(_walls(eye, push / length, length, .12f), length);
        // With a lock it keeps looking at the same point between both, however far a wall has pushed it in.
        if (_locked > .001f)
        {
            float pitch = Math.Clamp(Pitch + _turn.Value.Y, -1.2f, 1.3f); var line = Turn.Heading(yaw) * Cos(pitch) - Vector3.UnitY * Sin(pitch); var focus = _pivot + Vector3.UnitY * (_tall * size) + right * _side + line * _ahead - Vector3.UnitY * (.20f * press);
            forward = Vector3.Normalize(Vector3.Lerp(forward, Vector3.Normalize(focus - eye), _locked));
        }
        Pose = new(eye, eye + forward * Max(1, _reach), _field + _punch.Value.X + .10f * tight + .17f * press) { Roll = _turn.Value.Z * .6f };
    }
    private float _tight, _press, _bend, _slope, _beside = 1; private Vector3 _drift, _stood;
    private static float Clamp(float free, float most) => Math.Clamp(free, 0, most);
}
