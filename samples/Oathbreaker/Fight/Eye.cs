using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The camera of the fight: over the right shoulder, calm, and never inside a wall. With a lock it stands so that the knight
/// is left and the foe right of the middle. It advances with the ticks and hands its picture to a <see cref="CameraDirector"/>,
/// which cutscenes take over.
/// </summary>
internal sealed class Eye
{
    private readonly CameraProbe _walls; private Vector3 _pivot; private float _distance = 3.4f, _reach = 3.4f, _field = .85f, _locked, _quiet, _tall = 1.52f, _side = .42f;
    private Spring _push = new(5.5f, .42f), _turn = new(6.5f, .40f); private bool _cut = true;

    /// <summary>The direction the camera looks along, as a heading and a tilt down.</summary>
    public float Yaw { get; private set; }
    public float Pitch { get; private set; }
    public CameraPose Pose { get; private set; }
    /// <summary>How near the camera stands. Very near, the knight should fade out of the way.</summary>
    public float Reach => _reach;

    public Eye(World world) { _walls = CameraProbes.Boxes(world.Level.Solids); Behind(world.Hero); }

    /// <summary>Stand behind a body at once, as after a death or a cut.</summary>
    public void Behind(Fighter hero) { (Yaw, Pitch) = (hero.Yaw, .17f); _pivot = hero.Feet; _brink = null; _cut = true; _push = new(5.5f, .42f); _turn = new(6.5f, .40f); Place(hero); }

    /// <summary>Advance one tick after the world has moved.</summary>
    public void Tick(World world, Fighter? target, float lookX, float lookY)
    {
        const float dt = 1 / 60f; var hero = world.Hero; bool still = Abs(lookX) + Abs(lookY) < 1e-4f; _quiet = still ? _quiet + dt : 0;
        _locked = Turn.Damp(_locked, target != null ? 1 : 0, .13f, dt);
        var feet = hero.PlacementAt(1).Translation; float far = Vector3.Distance(_pivot with { Y = 0 }, feet with { Y = 0 });
        _pivot = far > 6 ? feet : new(Turn.Damp(_pivot.X, feet.X, .055f, dt), Turn.Damp(_pivot.Y, feet.Y, .11f, dt), Turn.Damp(_pivot.Z, feet.Z, .055f, dt));
        if (target != null)
        {
            // Look a little past the knight's left, which opens the view on the foe to the right.
            var to = target.Feet - _pivot; float apart = Max(.6f, new Vector2(to.X, to.Z).Length()), course = Atan2(to.X, to.Z); _open = Turn.Damp(_open, Room(course, float.Lerp(.46f, .10f, Turn.Smooth(1.3f, 6, apart))), .22f, dt); float yaw = course + _open;
            float height = target.Middle.Y - (_pivot.Y + 1.35f), pitch = Math.Clamp(.20f - .55f * Atan2(height, apart) + .13f * (1 - Turn.Smooth(1.3f, 4.5f, apart)), -.45f, .75f);
            // Slow when the foe is near and swings around quickly, so that a dodge past it does not whip the picture round.
            float ease = float.Lerp(.16f, .085f, Turn.Smooth(1.2f, 4, apart)); Yaw = Turn.Wrap(Yaw + Turn.Wrap(yaw - Yaw) * (1 - Pow(2, -dt / ease)) + lookX * .15f); Pitch = Turn.Damp(Pitch, pitch, .16f, dt);
            _distance = Turn.Damp(_distance, Math.Clamp(2.95f + .22f * (apart - 1.5f) + .6f * (target.Kind.Scale - 1), 2.9f, 4.6f), .30f, dt); _tall = Turn.Damp(_tall, 1.50f, .3f, dt); _side = Turn.Damp(_side, .56f, .25f, dt);
        }
        else
        {
            Yaw = Turn.Wrap(Yaw + lookX); Pitch = Math.Clamp(Pitch + lookY, -.95f, 1.2f); bool walks = hero.Soles.Speed > 1 && hero.Doing == Doing.Free;
            // Left alone, it drifts behind the one who walks.
            if (walks && _quiet > .9f) { float off = Turn.Wrap(hero.Yaw - Yaw); if (Abs(off) < 2.4f) Yaw = Turn.Wrap(Yaw + Sin(off) * .75f * dt * Math.Clamp((_quiet - .9f) * 1.5f, 0, 1)); Pitch = Turn.Damp(Pitch, .16f, 1.6f, dt); }
            bool runs = hero.Soles.Speed > hero.Kind.Run + .6f; _distance = Turn.Damp(_distance, runs ? 3.75f : 3.35f, .35f, dt); _tall = Turn.Damp(_tall, 1.54f, .3f, dt); _side = Turn.Damp(_side, runs ? .30f : .42f, .35f, dt);
        }
        if (hero.Doomed) { Watch(hero); return; }
        _field = Turn.Damp(_field, hero.Soles.Speed > hero.Kind.Run + .6f ? .93f : .85f, .25f, dt);
        foreach (var cue in world.Cues) Feel(cue, hero);
        _push.Tick(dt); _turn.Tick(dt); Place(hero);
    }

    // Nobody falls with him. The camera steps to the brink and looks after him.
    private void Watch(Fighter hero)
    {
        const float dt = 1 / 60f; var eye = Pose.Eye; if (_brink == null) (_brink, _sight) = (hero.Before.Y, Vector3.Normalize(Pose.Target - eye)); var goal = new Vector3(hero.Feet.X, Max(_brink.Value + 2.1f, hero.Feet.Y + 2.1f), hero.Feet.Z) - Turn.Heading(Yaw) * .9f;
        var step = new Vector3(Turn.Damp(eye.X, goal.X, .30f, dt), Turn.Damp(eye.Y, goal.Y, .30f, dt), Turn.Damp(eye.Z, goal.Z, .30f, dt)) - eye; float far = step.Length(); if (far > 1e-4f) eye += step / far * Clamp(_walls(eye, step / far, far, .20f), far);
        _sight = Vector3.Normalize(Vector3.Lerp(_sight, Vector3.Normalize(hero.Middle - eye), 1 - Pow(2, -dt / .07f))); Pose = new(eye, eye + _sight * 3, _field) { Roll = Pose.Roll * .95f };
    }
    private float? _brink; private Vector3 _sight;

    // With a wall behind the knight the camera swings to the side where there is room, instead of creeping into the armour.
    private float Room(float course, float open)
    {
        float best = float.NegativeInfinity, chosen = open; var pivot = _pivot + Vector3.UnitY * _tall;
        foreach (float turn in (ReadOnlySpan<float>)[open, open + .3f, open + .6f, open + .9f, open + 1.2f, -open, -open - .3f, -open - .6f, -open - .9f])
        {
            var back = -(Turn.Heading(course + turn) * .96f - Vector3.UnitY * .28f); float free = Clamp(_walls(pivot, back, _distance, .25f), _distance) / _distance; float score = Min(1, free * 1.15f) - .26f * Abs(turn - open) - .10f * Abs(turn - _open); if (score > best) (best, chosen) = (score, turn);
        }
        return chosen;
    }
    private float _open;

    // Blows push the camera the way they go. Small, or it makes people sick.
    private void Feel(in Cue cue, Fighter hero)
    {
        bool near = Vector3.DistanceSquared(cue.At, hero.Feet) < 36, mine = cue.Who == hero.Id, by = cue.By == hero.Id; if (!near) return;
        var local = Vector3.Transform(cue.Direction, Turn.Yaw(-Yaw)); float s = Min(cue.Strength, 2);
        switch (cue.Name)
        {
            case "hit": _push.Kick(cue.Direction * ((mine ? 1.1f : .45f) * s)); _turn.Kick(new Vector3(local.X * .25f, .18f, -local.X * .22f) * (s * (mine ? 1 : .55f))); break;
            case "clash": _push.Kick(cue.Direction * ((mine ? .7f : .4f) * s)); _turn.Kick(new Vector3(local.X * .14f, .12f, -local.X * .12f) * s); break;
            case "parry": _push.Kick(-Turn.Heading(Yaw) * .9f); _turn.Kick(new(.10f, -.28f, .22f)); break;
            case "break": _push.Kick(new(0, -.8f, 0)); _turn.Kick(new(0, .35f, .2f)); break;
            case "clang": if (by || mine) _turn.Kick(new(0, .16f, .16f)); break;
            case "land": if (mine) { _push.Kick(new(0, -1.1f * s, 0)); _turn.Kick(new(0, .20f * s, 0)); } break;
            case "rubble": _push.Kick(new(0, -.9f * s, 0)); _turn.Kick(new(.1f, .3f * s, .15f * s)); break;
        }
    }

    private void Place(Fighter hero)
    {
        // Squeezed against a wall, it looks over the shoulder from higher up.
        float tight = _tight = Turn.Damp(_tight, 1 - Turn.Smooth(1.1f, 2.5f, _reach), .16f, 1 / 60f);
        float yaw = Yaw + _turn.Value.X, pitch = Math.Clamp(Pitch + _turn.Value.Y + .22f * tight, -1.2f, 1.3f); var forward = Turn.Heading(yaw) * Cos(pitch) - Vector3.UnitY * Sin(pitch); var right = new Vector3(-Cos(yaw), 0, Sin(yaw)); const float Clear = .20f;
        var pivot = _pivot + Vector3.UnitY * (_tall * float.Lerp(1, hero.Kind.Scale, .8f)); float lift = .42f * tight; pivot.Y += Clamp(_walls(pivot, Vector3.UnitY, lift + .01f, Clear), lift); float side = Clamp(_walls(pivot, right, _side + .12f * tight, Clear + .01f), _side + .12f * tight); var origin = pivot + right * side;
        float free = Clamp(_walls(origin, -forward, _distance, Clear), _distance);
        // Feel for walls beside the way back and come in gently before one of them blocks the view.
        float ahead = free; foreach (float turn in (ReadOnlySpan<float>)[-.30f, .30f]) { var way = -Vector3.Transform(forward, Turn.Yaw(turn)); ahead = Min(ahead, Max(1.6f, Clamp(_walls(origin, way, _distance, Clear), _distance) + .5f)); }
        _reach = _cut ? free : Min(free, Turn.Damp(_reach, ahead, ahead < _reach ? .14f : .32f, 1 / 60f)); _cut = false;
        var eye = origin - forward * _reach; var push = _push.Value; float length = push.Length(); if (length > 1e-4f) eye += push / length * Clamp(_walls(eye, push / length, length, .05f), length);
        Pose = new(eye, eye + forward * Max(1, _reach), _field + .10f * tight) { Roll = _turn.Value.Z * .6f };
    }
    private float _tight;
    private static float Clamp(float free, float most) => Math.Clamp(free, 0, most);
}
