using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// How a strigoi moves. It stands bent on two legs until it wants something, then it runs, circles and leaps on all fours, and
/// it crawls on walls and ceilings. The fighter decides what happens, and this turns it into a <see cref="Beast"/> every tick.
/// </summary>
internal sealed class Prowl
{
    private static readonly ConditionalWeakTable<Fighter, Prowl> All = [];
    public static Prowl Of(Fighter self) => All.GetValue(self, _ => new());

    private Beast _now, _from; private bool _drawn; private float _fade = 1, _fadeFor = 8, _phase, _spin, _upright = 1, _seconds, _asleep, _tilt, _lookYaw, _lookPitch, _alert; private Vector3 _going; private object? _source; private float _at;
    /// <summary>Whether it wants to stand on two legs.</summary>
    public bool Upright { get; set; } = true;
    /// <summary>Curled up in its shroud, a heap of linen.</summary>
    public bool Asleep { get; set; }

    // ------------------------------------------------------------------ walls and ceilings

    /// <summary>The way out of the wall or the ceiling it hangs on, or null while it stands on the ground.</summary>
    public Vector3? Hold { get; private set; }
    private Vector3 _place, _heading = Vector3.UnitZ; private float _fallen, _speed; private bool _drops; private Quaternion _lean = Quaternion.Identity;
    public bool Drops => _drops;

    public void Cling(Fighter self, Vector3 place, Vector3 normal, Vector3 heading) { (Hold, _place, _heading, _drops) = (Vector3.Normalize(normal), place, Vector3.Normalize(heading), false); _lean = Lean(); self.Carry(place, Atan2(heading.X, heading.Z)); }
    /// <summary>Creep along the wall or the ceiling toward a point on it. Returns whether it is there.</summary>
    public bool Creep(Vector3 to, float speed)
    {
        var way = to - _place; if (Hold is { } n) way -= n * Vector3.Dot(way, n); float far = way.Length(); if (far < .06f) { _speed = 0; return true; }
        _speed = Turn.Damp(_speed, Min(speed, far * 4), .06f, 1 / 60f); way /= far; float close = Vector3.Dot(_heading, way); _heading = Vector3.Normalize(_heading + (way - _heading * close) * .16f + (close < -.9f ? Vector3.Cross(Hold ?? Vector3.UnitY, _heading) * .2f : default)); _place += _heading * (_speed / 60 * Math.Clamp(close * 1.3f, .1f, 1)); return false;
    }
    /// <summary>Turn on the spot toward a point.</summary>
    public void Face(Vector3 to) { _speed = 0; var way = to - _place; if (Hold is { } n) way -= n * Vector3.Dot(way, n); if (way.Length() > .2f) { way = Vector3.Normalize(way); _heading = Vector3.Normalize(_heading + (way - _heading * Vector3.Dot(way, _heading)) * .10f + new Vector3(1e-4f, 0, 0)); } }
    public void Drop() { if (Hold != null && !_drops) (_drops, _fallen) = (true, 0); }

    private Quaternion Lean() => Turn.FrameYZ(Hold ?? Vector3.UnitY, _heading);

    /// <summary>Moves the body while it holds on to something or falls from it.</summary>
    public bool Drive(Fighter self, World world)
    {
        if (Hold is not { } n) return false;
        if (!_drops) { _lean = Quaternion.Slerp(_lean, Lean(), .3f); float yaw = Abs(_heading.Y) > .9f ? self.Yaw : Atan2(_heading.X, _heading.Z); self.Carry(_place, yaw); return true; }
        // It lets go, turns over in the air and comes down on all fours.
        _fallen += 18f / 60; var aim = world.Hero.Feet - _place; var drift = new Vector3(aim.X, 0, aim.Z); if (drift.Length() > 1) drift = Vector3.Normalize(drift); _place += new Vector3(drift.X * 2.4f / 60, -_fallen / 60, drift.Z * 2.4f / 60) + n * (Max(0, .9f - _fallen * .2f) / 60);
        var level = drift.Length() > .3f ? Turn.Yaw(Atan2(drift.X, drift.Z)) : Turn.Yaw(self.Yaw); _lean = Quaternion.Slerp(_lean, level, .13f); var f = Vector3.Transform(Vector3.UnitZ, _lean); self.Carry(_place, Atan2(f.X, f.Z));
        if (!world.Level.Ground(_place, .5f, .15f, out var ground)) return true;
        _place.Y = ground.Height; self.Carry(_place, self.Yaw); Hold = null; _drops = false; _lean = Quaternion.Identity; world.Say("land", _place, -Vector3.UnitY, 1.2f, self.Id); self.Start(self.Kind.Moves["slam"]); return true;
    }

    // ------------------------------------------------------------------ the pose of a tick

    public void Shape(Fighter self, World world, Span<Bone> local)
    {
        float yaw = self.Yaw; var root = self.PlacementAt(1).Translation; _seconds += 1 / 60f;
        var going = Vector3.Transform((self.Feet - self.Before) * 60, Turn.Yaw(-yaw)) / self.Kind.Scale; if (Hold != null) going = new(0, 0, _drops ? 0 : _speed); _going = Turn.Damp(_going, going with { Y = 0 }, .045f, 1 / 60f); _spin = Turn.Damp(_spin, Turn.Wrap(self.Yaw - self.YawBefore) * 60, .06f, 1 / 60f);
        _upright = Turn.Damp(_upright, Upright && Hold == null && going.Length() < 2.6f ? 1 : 0, .10f, 1 / 60f); _asleep = Turn.Damp(_asleep, Asleep ? 1 : 0, Asleep ? .2f : .07f, 1 / 60f); float speed = _going.Length() + Abs(_spin) * .25f; _phase = (_phase + Max(speed, .25f * Turn.Smooth(.05f, .4f, speed)) / Stride(speed) / 60) % 1;
        Look(self, root);

        Beast want; object source; Sole left = self.Soles.Sole(0, root, yaw), right = self.Soles.Sole(1, root, yaw); float fade = 9;
        if (Hold != null && _drops) (want, source) = (Falling(Math.Clamp(_fallen / 9, 0, 1)), typeof(World));
        else if (self.Doing is Doing.Moving or Doing.Caught && self.Motion is { } move && Take.All.TryGetValue(move.Name, out var take)) { want = take.At(self.At, left, right); source = move; fade = self.At < _at && _source == source ? 7 : 6; if (self.At < _at - 4) _source = null; }
        else if (self.Dying is { } end && Take.All.TryGetValue(end.Move.Name, out var last)) (want, source) = (last.At(end.At, left, right), end.Move);
        else if (self.Doing is Doing.Free) (want, source) = (Resting(left, right), this);
        else { want = Beast.Of(self.Shown, left, right); want.Jaw = .35f; source = self.Doing; fade = 5; }
        if (_drawn && !Equals(source, _source)) (_from, _fade, _fadeFor) = (_now, 0, fade); (_source, _drawn, _at) = (source, true, self.At);
        _fade = Min(1, _fade + 1 / _fadeFor); if (_fade < 1) want = Beast.Lerp(_from, want, Turn.Smooth(_fade));
        if (self.Doing is Doing.Free) want.Head += new Vector3(_lookYaw, _lookPitch, _tilt); _now = want; want.Solve(Frame.Strigoi, local);
        if (Hold != null) { var turn = Quaternion.Normalize(Quaternion.Conjugate(Turn.Yaw(yaw)) * _lean); local[0] = local[0] with { Rotation = turn }; }
    }

    // It listens like a bird: the head stays still, then jumps to a new angle.
    private void Look(Fighter self, Vector3 root)
    {
        float yaw = 0, pitch = 0; bool looks = self.Target is { Alive: true } && !Asleep;
        if (looks)
        {
            var back = Hold != null ? Quaternion.Conjugate(_lean) : Turn.Yaw(-self.Yaw); var to = Vector3.Transform(self.Target!.Middle + new Vector3(0, .3f, 0) - self.Joint(Rig.Head).Position, back); yaw = Math.Clamp(Atan2(to.X, to.Z), -1.2f, 1.2f); if (to.Z < 0 && Abs(to.X) < -to.Z * .3f) yaw = 0;
            pitch = Math.Clamp(-Atan2(to.Y, Sqrt(to.X * to.X + to.Z * to.Z)), -1.1f, .7f);
        }
        _lookYaw = Turn.Damp(_lookYaw, yaw, .06f, 1 / 60f); _lookPitch = Turn.Damp(_lookPitch, pitch, .06f, 1 / 60f);
        if ((_alert -= 1) <= 0) { uint h = (uint)(self.Id.Length * 7919 + (int)(_seconds * 60)) * 2654435761u; h = (h ^ h >> 15) * 2246822519u; h ^= h >> 13; _alert = 35 + h % 70; _tiltTo = Asleep ? 0 : ((h >> 8) % 100 / 50f - 1) * .34f; } _tilt = Turn.Damp(_tilt, _tiltTo, .035f, 1 / 60f);
    }
    private float _tiltTo;

    private Beast Resting(in Sole left, in Sole right)
    {
        var fours = Fours(_phase, _going, _spin, _seconds, Hold != null);
        if (_upright > .002f)
        {
            float t = Turn.Smooth(_upright);
            fours = Beast.Lerp(fours, Standing(left, right, _seconds, _going), t);
            // Reach around the knees as they tuck up under the chest.
            float reach = 4 * t * (1 - t);
            fours.PalmL += V(.20f, 0, .12f) * reach;
            fours.PalmR += V(-.20f, 0, .12f) * reach;
        }
        return _asleep > .002f ? Beast.Lerp(fours, Curled(_seconds), Turn.Smooth(_asleep)) : fours;
    }

    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    /// <summary>The length of a whole cycle of all four limbs at a speed.</summary>
    private static float Stride(float v) => v < 2 ? float.Lerp(.55f, 1.10f, v / 2) : float.Lerp(1.10f, 2.48f, Min(1, (v - 2) / 5.5f));

    /// <summary>On all fours in any direction: a creeping walk with crossed limbs, and a gallop when it is fast.</summary>
    /// <param name="going">Metres a second in the body's frame.</param>
    public static Beast Fours(float phase, Vector3 going, float spin, float seconds, bool clings)
    {
        float s = going.Length(), run = Turn.Smooth(3.4f, 5.8f, s), moves = Turn.Smooth(.05f, .7f, s + Abs(spin) * .3f), period = Stride(s + Abs(spin) * .25f) / Max(.3f, s + Abs(spin) * .25f), lateral = Abs(going.X) / Max(1, s);
        Span<float> start = [float.Lerp(0, .88f - 1, run), float.Lerp(.5f, 0, run), float.Lerp(.56f, .40f, run), float.Lerp(.06f, .50f, run)];
        Span<Vector3> home = [V(.33f, 0, .48f), V(-.33f, 0, .48f), V(.23f, 0, -.44f), V(-.23f, 0, -.44f)]; Span<Vector3> at = stackalloc Vector3[4]; Span<float> roll = stackalloc float[4];
        for (int i = 0; i < 4; i++)
        {
            float q = phase - start[i]; q -= Floor(q); var h = home[i]; if (i >= 2) h.X += CopySign(.06f * lateral, h.X); h.X *= 1 - .12f * run; h.X += .015f * Sin(i * 2.4f); h.Z += .035f * Sin(i * 1.7f + 1); var travel = (going + new Vector3(spin * h.Z, 0, -spin * h.X)) * period;
            // Lift off sooner to clear the rising knee and keep the feet on their own sides when circling.
            float reach = Max(travel.Length() / .58f, Abs(travel.X) / (.27f + .10f * lateral));
            float duty = Min(float.Lerp(.52f, .25f, run), 1 / Max(1, reach));
            travel *= duty;
            if (q < duty) { float t = q / duty; at[i] = h + travel * (.5f - t); roll[i] = Turn.Smooth(.55f, 1, t) * moves * .8f; }
            else { float t = (q - duty) / (1 - duty), e = Turn.Smooth(t); at[i] = h + travel * (e - .5f) + V(0, Sin(PI * Pow(t, .8f)) * float.Lerp(.085f, .22f, run) * moves, 0); roll[i] = (1.35f * Sin(PI * Min(1, t * 1.35f)) * (1 - t * .3f)) * moves + .8f * moves * (1 - Turn.Smooth(0, .25f, t)); }
        }
        float wave = Tau * phase, flex = -Cos(wave - .1f) * run, sway = Sin(wave) * moves * (1 - run), breath = Sin(seconds * 2.3f), side = Math.Clamp(going.X / 4, -1, 1);
        Vector3 hips = V(.03f * sway - .02f * side, .50f + .10f * run + .035f * Cos(2 * wave) * run + .012f * Cos(2 * wave) * moves * (1 - run) + .008f * breath, -.30f + .06f * flex + .03f * run), pelvis = V(-.12f * sway - .12f * spin * .3f, .86f + .20f * run - .36f * flex, -.09f * sway + .12f * side), chest = V(.15f * sway + .10f * spin * .3f + .10f * side, 1.24f + .10f * run + .20f * flex - .02f * breath, .10f * sway + .10f * side);
        float low = clings ? -.12f : 0; hips.Y += low; if (clings) { pelvis.Y += .22f; chest.Y += .10f; }
        // Fingers lie flat, roll off at the end of a step and hang while the hand swings.
        static Quaternion Hand(float roll, bool left) { float a = left ? 1 : -1; var fingers = Vector3.Transform(Vector3.Normalize(V(.26f * a, -.04f, 1)), Quaternion.CreateFromAxisAngle(Vector3.UnitX, roll)); return Beast.Hand(fingers, Vector3.Transform(-Vector3.UnitY, Quaternion.CreateFromAxisAngle(Vector3.UnitX, roll)), left); }
        Vector3 Palm(int i, Span<Vector3> at, Span<float> roll) => at[i] + V(0, .048f + .24f * Sin(Min(roll[i], 1.5f)), -.03f * roll[i]);
        return new()
        {
            Hips = hips, Pelvis = pelvis, Chest = chest, Head = V(0, .12f + .10f * run, 0), PalmL = Palm(0, at, roll), PalmR = Palm(1, at, roll), HandL = Hand(roll[0], true), HandR = Hand(roll[1], false), ElbowL = .92f - .35f * run, ElbowR = .92f - .35f * run,
            SoleL = new(at[2], .42f * (1 - run), .45f + .75f * roll[2]), SoleR = new(at[3], -.42f * (1 - run), .45f + .75f * roll[3]), Jaw = .18f + .10f * run + .05f * breath, GripL = -.20f, GripR = -.20f,
        };
    }

    /// <summary>Bent and swaying on two legs, the hands hanging to the knees.</summary>
    public static Beast Standing(in Sole left, in Sole right, float seconds, Vector3 going)
    {
        float breath = Sin(seconds * 1.6f), sway = Sin(seconds * .7f), walk = Math.Clamp(going.Length(), 0, 1), step = Sin((left.At.Z - right.At.Z) * 3) * walk;
        return new()
        {
            Hips = V(.012f * sway, .865f - .006f * breath, -.05f), Pelvis = V(-.10f * step, .12f, 0), Chest = V(.06f + .05f * sway + .16f * step, .60f - .03f * breath, .03f * sway), Head = V(.03f, .10f, .06f),
            PalmL = V(.36f + .10f * walk, .63f + .008f * breath, .29f - .14f * step), PalmR = V(-.36f - .10f * walk, .58f + .008f * breath, .25f + .14f * step), HandL = Beast.Hand(V(.06f, -.96f, .24f), V(-.8f, 0, -.3f), true), HandR = Beast.Hand(V(-.08f, -.96f, .20f), V(.8f, 0, -.3f), false), ElbowL = .26f, ElbowR = .22f,
            SoleL = left, SoleR = right, Jaw = .12f + .03f * breath, GripL = .22f + .05f * Sin(seconds * 2.9f), GripR = .16f + .05f * Sin(seconds * 2.3f + 1),
        };
    }

    /// <summary>Asleep: knees drawn up, the forehead on them, both arms around the shins.</summary>
    public static Beast Curled(float seconds)
    {
        float breath = Sin(seconds * .55f); return new()
        {
            Hips = V(0, .235f, -.13f), Pelvis = V(0, .28f, .04f), Chest = V(.05f, .98f - .03f * breath, .03f), Head = V(.10f, 1.35f - .02f * breath, .10f), PalmL = V(-.10f, .30f, .36f), PalmR = V(.12f, .22f, .33f),
            HandL = Beast.Hand(V(-.85f, -.45f, .1f), V(.05f, -.2f, -1), true), HandR = Beast.Hand(V(.85f, -.50f, .1f), V(0, -.2f, -1), false), ElbowL = .30f, ElbowR = .30f, SoleL = new(V(.13f, 0, .17f), .15f, .05f), SoleR = new(V(-.13f, 0, .14f), -.15f, .05f), Jaw = .02f, GripL = .5f, GripR = .5f,
        };
    }

    private static Beast Falling(float t) => new()
    {
        Hips = V(0, .55f, -.24f), Pelvis = V(0, .70f, 0), Chest = V(0, .95f, 0), Head = V(0, .35f, 0), PalmL = V(.52f, .62f - .2f * t, .52f), PalmR = V(-.52f, .62f - .2f * t, .52f), HandL = Beast.Hand(V(.45f, -.3f, .8f), V(0, -1, -.2f), true), HandR = Beast.Hand(V(-.45f, -.3f, .8f), V(0, -1, -.2f), false),
        ElbowL = 1, ElbowR = 1, SoleL = new(V(.30f, .12f, -.36f), .5f, .8f), SoleR = new(V(-.28f, .20f, -.24f), -.5f, .8f), Jaw = .55f, GripL = -.2f, GripR = -.2f,
    };
}

/// <summary>A move of a strigoi, drawn as whole bodies at a few ticks.</summary>
internal sealed class Take
{
    /// <param name="Air">How far the drawing also owns the feet. At zero they stay locked to the ground where the fighter's steps put them.</param>
    public readonly record struct Shot(float At, Beast Body, float Air = 0, bool Still = false);
    public static readonly Dictionary<string, Take> All = [];
    private readonly Track[] _places; private readonly Spin _left, _right; private readonly Track _air, _bits;

    public Take(params Shot[] shots)
    {
        Track T(Func<Beast, Vector3> read) => new([.. shots.Select(s => (s.At, read(s.Body), s.Still))]); _places = [T(b => b.Hips), T(b => b.Pelvis), T(b => b.Chest), T(b => b.Head), T(b => b.PalmL), T(b => b.PalmR), T(b => b.SoleL.At), T(b => b.SoleR.At), T(b => new(b.SoleL.Yaw, b.SoleL.Heel, 0)), T(b => new(b.SoleR.Yaw, b.SoleR.Heel, 0)), T(b => new(b.ElbowL, b.ElbowR, b.Jaw)), T(b => new(b.GripL, b.GripR, 0))];
        _left = new([.. shots.Select(s => (s.At, s.Body.HandL, s.Still))]); _right = new([.. shots.Select(s => (s.At, s.Body.HandR, s.Still))]); _air = new([.. shots.Select(s => (s.At, new Vector3(s.Air, 0, 0), true))]); _bits = _air;
    }

    public Beast At(float t, in Sole left, in Sole right)
    {
        Vector3 a = _places[8].At(t), b = _places[9].At(t), c = _places[10].At(t), g = _places[11].At(t); float air = Math.Clamp(_air.At(t).X, 0, 1);
        return new()
        {
            Hips = _places[0].At(t), Pelvis = _places[1].At(t), Chest = _places[2].At(t), Head = _places[3].At(t), PalmL = _places[4].At(t), PalmR = _places[5].At(t), HandL = _left.At(t), HandR = _right.At(t), ElbowL = c.X, ElbowR = c.Y, Jaw = c.Z, GripL = g.X, GripR = g.Y,
            SoleL = Sole.Lerp(left, new(_places[6].At(t), a.X, a.Y), air), SoleR = Sole.Lerp(right, new(_places[7].At(t), b.X, b.Y), air),
        };
    }
}
