using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// An orca of seven tonnes. It goes where its nose points, turns only while it swims, breathes where the water above it is open, passes under ice and boats,
/// and keeps off the land. It circles, stands up in the water to look, runs at a floe or a boat behind its own bow wave and strikes from below, and takes hold of
/// whoever sits at an oar. Creatures makes its body, see <see cref="Figure"/>.
/// </summary>
internal sealed class Orca(string id, Vector3 at, Sea sea, float yaw = 0) : Being(id, at, yaw)
{
    public const float Long = 7.5f;
    /// <summary>Draws one, 7.5 metres long, nose toward -Z. Until somebody sets it a stand-in shows.</summary>
    public static Action<Scene, Orca, Matrix4x4>? Figure;
    /// <summary>Draws the water that it throws up and that runs off it.</summary>
    public static Action<Scene, Orca, Matrix4x4, Sight>? Wash;
    public float Pitch { get; private set; }
    public float Roll { get; private set; }
    /// <summary>How far the body curves in its turn, as an angle. Plus is to the right.</summary>
    public float Bend { get; private set; }
    /// <summary>How far the back arches when it rises and dives, as an angle. Plus is nose down.</summary>
    public float Heave { get; private set; }
    /// <summary>The same two between the last tick (0) and this one (1).</summary>
    public float Bends(float blend) => _was.Bend + (Bend - _was.Bend) * blend;
    public float Heaves(float blend) => _was.Heave + (Heave - _was.Heave) * blend;
    /// <summary>The beat of the tail in turns. It stands nearly still while it glides.</summary>
    public float Beat { get; private set; }
    /// <summary>How far the jaws are open.</summary>
    public float Jaw { get; private set; }
    /// <summary>How high the water stands over it, without the small waves that a body so long does not feel.</summary>
    public float Swell { get; private set; }
    /// <summary>The tick of its age at which it last blew. A new number is a new breath.</summary>
    public int Blows { get; private set; }
    /// <summary>How much water it pushes up before its head, from 0 to 1.</summary>
    public float Bow { get; private set; }
    public override float Tall => 1.6f; public override float Girth => 1.5f;
    public new Vector3 Head => Feet + Direction(Yaw, Pitch) * (Long * .42f);
    public Vector3 Eye => Feet + Direction(Yaw, Pitch) * (Long * .33f);

    /// <summary>Where it breathes, on top of the head.</summary>
    public Vector3 Hole { get { var (s, c) = SinCos(Pitch); return Feet + Direction(Yaw, Pitch) * 2.42f + new Vector3(0, .58f * c, 0); } }

    public enum Aim { Circle, Shadow, Look, Strike, Bite, Dive, Gone }
    public Aim Now { get; private set; }
    /// <summary>Ticks since it began what it does now, or the second half of it.</summary>
    public int Age { get; private set; }
    public bool Biting => Now == Aim.Bite && _held && _grips;
    /// <summary>It stands upright in the water and looks.</summary>
    public bool Looking => Now == Aim.Look && _held;
    /// <summary>Whom the bite holds, as the number of an oar.</summary>
    public int Prey { get; private set; } = -1;
    private Whaleboat? _boat; private Floe? _floe; private Vector3 _around = at, _spot; private float _wide = 16, _pace = 3, _round = 1; private bool _held;

    // How it moves: its speed through the water in the world, how fast it turns and nods, and all of it one tick ago.
    private Vector3 _move = Scale(Direction(yaw, 0), 2); private float _turning, _nodding, _arch; private (Vector3 At, float Yaw, float Pitch, float Roll, float Bend, float Heave) _was = (at, yaw, 0, 0, 0, 0);
    // Its lungs: when the next breath is due, how many of this row are left, and since when it is coming up for one. Its tail: how long it beats, then glides.
    private int _lives, _due = 90, _row = 2, _rises = -1; private bool _blew; private int _strokes; private bool _runs, _turns, _grips; private Vector3 _kick; private float _from = 1;

    // ---- What the chapter says

    public Orca Circle(Vector3 around, float wide, float pace = 3.2f) { (_around, _wide, _pace) = (around, wide, pace); var off = Feet - around; _round = off.X * _move.Z - off.Z * _move.X > 0 ? 1 : -1; Begin(Aim.Circle); return this; }
    /// <summary>What it circles has moved.</summary>
    public void Around(Vector3 at) { if (Now == Aim.Circle) _around = at; }
    /// <summary>Swim beside a boat, just out of reach, with the fin above the water.</summary>
    public Orca Shadow(Whaleboat boat, float beside) { (_boat, _wide) = (boat, beside); Begin(Aim.Shadow); return this; }
    /// <summary>Break a floe from below, or hit the keel of a boat.</summary>
    public Orca Strike(Floe floe) { (_floe, _boat, _held, _runs) = (floe, null, false, false); _lane = Lane(floe); Begin(Aim.Strike); return this; }
    /// <summary>It stays where its run at the floe begins until somebody looks that way.</summary>
    public bool Waits { get; set; }
    /// <summary>It is there, and the run takes three seconds from now.</summary>
    public bool Ready => Now == Aim.Strike && _floe != null && !_runs && Flat(_floe.At - Scale(_lane, 15)) < 10;
    public Orca Strike(Whaleboat boat) { (_boat, _floe, _held) = (boat, null, false); Begin(Aim.Strike); return this; }
    /// <summary>Come at a boat from the side and take the man at an oar.</summary>
    public Orca Bite(Whaleboat boat, int oar) { (_boat, Prey, _held, _runs, _turns, _grips) = (boat, oar, false, false, false, false); Begin(Aim.Bite); return this; }
    /// <summary>Stand up in the water beside the way of a boat without a sound, look at the man at an oar while the boat goes by, and sink again. Whoever strikes it now has it at the oar.</summary>
    public Orca Peer(Whaleboat boat, int oar) { (_boat, Prey, _held) = (boat, oar, false); _spot = Open(boat, Whaleboat.Side(oar)); Begin(Aim.Look); return this; }
    public Orca Leave() { if (Now != Aim.Gone) { _held = false; _around = Away(); Begin(Aim.Gone); } return this; }
    private void Begin(Aim aim) { if (Now != aim) Age = 0; Now = aim; }
    private void Dive() { (_held, _runs, _turns, _grips) = (false, false, false, false); _around = Away(); Begin(Aim.Dive); }
    public float Near(Vector3 at) => MathF.Min(Length(at - Head), Length(at - Feet));

    // ---- What it does

    public override void Tick(World world)
    {
        base.Tick(world); _was = (Feet, Yaw, Pitch, Roll, Bend, Heave); Age++; _lives++; float jaw = 0;
        var nose = Direction(Yaw, 0) with { Y = 0 }; Swell += ((sea.Height(Feet) + sea.Height(Feet + Scale(nose, 2.6f)) + sea.Height(Feet - Scale(nose, 2.6f))) / 3 - Swell) * .07f;
        switch (Now)
        {
            case Aim.Circle:
                // It swims after a point that runs before it on the circle.
                Swim(world, Round(_around, _wide, _round), _pace, 1.3f); break;
            case Aim.Shadow when _boat != null:
                // Level with the bow, where he at the long oar sees it. When it is too far ahead it only glides.
                var beside = _boat.Out(new(_wide, 0, -3)); float lead = Dot(Feet - beside, _boat.Ahead); Swim(world, beside + Scale(_boat.Ahead, 9), Math.Clamp(_boat.Speed - lead * .5f, 1.2f, 6.5f), 1.3f); break;
            case Aim.Strike: Ram(world); break;
            case Aim.Look when _boat != null: Stand(world); break;
            case Aim.Bite when _boat != null: jaw = Seize(world); break;
            case Aim.Dive: Rebound(); Swim(world, _around, 4.5f, 5.2f); if (Age > 300) Circle(_boat?.At ?? _around, 8); break;
            // Down and out to sea. Nobody sees it go.
            case Aim.Gone: Swim(world, _around, 5.5f, 6.5f); if (Age > 420) world.Beings.Remove(this); break;
            default: Swim(world, _around, 2, 2); break;
        }
        Jaw += (jaw - Jaw) * .14f; Row(world);
    }

    private void Ram(World world)
    {
        if (_floe is { Gone: true } || _floe == null && _boat == null) { Dive(); return; } var target = _floe?.At ?? _boat!.Out(new(.4f, 0, -1.2f)); var drift = _boat != null ? Scale(_boat.Ahead, _boat.Speed) : default; float flat = Flat(target), under = target.Y - (_floe?.Thick / 2 ?? .55f);
        if (!_held)
        {
            // First at the surface, so that everybody sees who is coming: the fin, and a wave before the head. Then it goes under, and for two seconds there is nothing.
            if (_floe != null && !_runs) { var start = target - Scale(_lane, 15); if (!Waits && (Flat(start) < 6 || Age > 60 * 6)) { _runs = true; Age = 0; } else if (Waits && Flat(start) < 11) { Swim(world, Round(start - Scale(_lane, 3), 5.5f, _round), 3.2f, 1.3f); return; } else { Swim(world, start, 6.5f, 1.8f, _floe, true); return; } }
            bool runs = flat > (_floe != null ? 11 : 15); Swim(world, target + drift, runs ? 7 : 6, runs ? 1.35f : 6.2f, _floe, runs); if (!runs && flat < 5.2f && Toward(target) > .6f) { _held = true; Age = 0; } else if (Age > 60 * 11) Dive(); return;
        }
        // Up from the dark, with everything it has.
        float room = Feet.Y - Bed(Feet.X, Feet.Z), steep = Math.Clamp(.45f + room * .16f, .5f, 1.2f); Nod(steep, 2.4f, 5); Bank(0); var way = Direction(Yaw, Pitch); var side = Shorten((target + drift - Feet) with { Y = 0 }, 1); Thrust(way, 7.5f, 2.2f); _move += Scale(side, 5 * World.Dt); Move(world);
        if (Head.Y < under && Age < 100) return;
        if (_floe is { } floe) sea.Break(world, floe, target, Yaw, 1.6f); else _boat!.Slam(world, _boat.Out(new(.5f, -.2f, -1.6f)), Vector3.Normalize(new(.35f, 1, 0)), 1.5f);
        world.Say("breach", Head, Vector3.UnitY, 1.5f, Id); sea.Water.Ripples!.Splash(new(Head.X, Head.Z), 2.2f, .5f); Dive();
    }

    // What it struck stops it, and it falls away to the side of the boat.
    private void Rebound()
    {
        if (_kick != default) { _move += Scale(_kick - _move, .12f); if (Age > 24) _kick = default; } else if (Age < 14 && _boat != null) _move = Scale(_move, .90f);
    }

    private void Stand(World world)
    {
        // It waits below until the boat is nearly there, or until it has waited long enough.
        if (!_held) { float far = Flat(_spot); if (far > 5 && Age < 60 * 7) { Swim(world, _spot, 4.5f, 5.5f); return; } Hover(world, _spot with { Y = Swell - 5.8f }, .4f); if (Pitch > .3f && far < 3 || Age > 60 * 8) { _held = true; Age = 0; } return; }
        // Slowly up until the eye is above the water, a look all around and at the man, and down as slowly. Real ones stand like this before they hunt.
        float up = South.Smooth(0, 170, Age) * South.Smooth(560, 400, Age); var toward = _boat!.Out(new(0, 0, Whaleboat.Thwarts[Prey])) - Feet; Hover(world, _spot with { Y = Swell - 5.8f + 4.6f * up + .07f * SinCos(Age * .035f).Sin }, 1.42f, MathF.Atan2(toward.X, -toward.Z) + 1.2f * _round);
        if (Age is > 60 and < 500 && Age % 11 == 0) sea.Water.Ripples!.Splash(new(Feet.X, Feet.Z), .9f, .04f); if (Age == 205) Blow(world, .35f); if (Age > 560) Leave();
    }

    private float Seize(World world)
    {
        // While it still turns before the bow it may come out on the other side, and then it takes the man who sits there.
        if (!_held && _boat!.In(Feet) is { Z: < -6 } own_ && own_.X * Whaleboat.Side(Prey) < -.4f && _boat.Men[Prey ^ 1]) Prey ^= 1;
        int side = Whaleboat.Side(Prey); float along = Whaleboat.Thwarts[Prey]; var seat = _boat!.Out(new(side * 1.5f, .72f, along)); if (!_runs && !_held) { var own = _boat.In(Feet); _from = Math.Clamp(MathF.Atan2(own.X * side - 1.45f, along - own.Z), .40f, 1.7f); }
        if (_held) _from += (1.15f - _from) * .09f;
        // It lies along the line on which it came: past the bow and down the side, or straight at it.
        var (fs, fc) = SinCos(_from); var outward = Rotate(new(side * fs, 0, -fc), _boat.Turn) with { Y = 0 }; outward = Scale(outward, 1 / MathF.Max(.1f, Length(outward)));
        if (!_held)
        {
            // It comes in at the surface from before the bow, on that side, where everybody who steers sees it. If it is elsewhere it goes there first, under water. One has about three seconds.
            var off = Feet - seat; float far = Flat(seat), out_ = Dot(off, outward); if (!_runs && out_ > .5f * far && far > 6.5f && Toward(seat) > .55f && far < 22) _runs = true; else if (_runs && (Toward(seat) < .1f || out_ < .5f)) _runs = false; bool turned = _runs;
            if (turned) Swim(world, seat + Scale(outward, far > 6 ? Math.Clamp(far * .6f, 0, 9) : -5) + Scale(_boat.Ahead, _boat.Speed * MathF.Min(2.5f, far / 6)), 5.8f, far < 8 ? 1.3f : 1.45f, null, true, _boat); else
            {
                // First it gains room to turn, up the open water before the boat. It turns there, and comes back down the same lane.
                var lane = South.Ahead(_boat.At, 17); float left = Flat(lane), room = Flat(_boat.At); if (left < 5 || room > 19 || room > 12 && Age > 60 * 4) _turns = true; else if (room < 7) _turns = false; if (_turns) Swim(world, seat, 5, 1.5f); else Swim(world, lane, 6.8f, 2.6f);
            }
            if (turned && Length(Head - seat) < 3.6f && Dot(off, outward) > 2.2f && _boat.In(Feet).X * side > 1.3f) { _held = true; Age = 0; } else if (Age > 60 * 14) Dive(); return turned && far < 7 ? .9f : 0;
        }
        // The last two metres it throws itself at the rim. If the man is out of its reach by then it comes again.
        if (!_grips) { if (Length(Head - seat) < 1.35f) { _grips = true; Age = 0; world.Say("breach", seat, Vector3.UnitY, 1, Id, "bite"); _boat.Shove(-outward, .55f); sea.Water.Ripples!.Splash(new(Head.X, Head.Z), 1.8f, .4f); } else if (Age > 80) { _held = _runs = _turns = false; Age = 0; return 0; } }
        Bow *= .95f;
        // Its head lies over the rim for as long as the man can hold on, and its weight pulls the boat down on that side. It tears in jerks and rests between them.
        var (tug, _) = SinCos(Age * .19f); float tears = !_grips ? 0 : MathF.Max(0, SinCos(Age / 60f * 2.6f).Sin); var bite = seat + new Vector3(0, .10f * tug * tears, 0); float pitch = .62f + .10f * tug * tears; Nod(pitch, 1.6f, 4); Steer(MathF.Atan2(-outward.X, outward.Z) + .16f * tug * tears, _grips ? 1.5f : 2.4f, 7); Roll += (.38f * tug * tears - Roll) * .10f; Bend += (-.30f * tug * tears - Bend) * .08f; Heave += (.25f - Heave) * .05f;
        // The jaws hold on to the boat, and the rest hangs from them.
        var goal = bite + Scale(outward, Long * .42f * SinCos(Pitch).Cos) - new Vector3(0, Long * .42f * SinCos(Pitch).Sin, 0); var pull = (_grips ? Scale(goal - Feet, 7) : Shorten(Scale(goal - Feet, 5), 5)) + Scale(_boat.Ahead, _boat.Speed); _move += Scale(Shorten(pull - _move, (_grips ? 26 : 20) * World.Dt), .5f); Feet += Scale(_move, World.Dt); if (tears > .5f) _boat.Shove(outward, .012f);
        if (_grips && Age % 40 == 5) { world.Say("claw", Head, -outward, .8f, Id, "boat"); _boat.Hull.Pour(0, .035f); sea.Water.Ripples!.Splash(new(Feet.X, Feet.Z), 1.4f, .22f); }
        if (Age > 270) { _boat.Men[Prey] = false; world.Say("taken", Head, outward, 1, Id, $"sailor-{Prey}"); LetGo(outward); } return !_grips || Age < 14 ? 1 : .5f;
    }
    // It slides back off the rim on its side, and sinks.
    private void LetGo(Vector3 outward) { Dive(); _kick = Scale(outward, 3.6f) - new Vector3(0, 1.4f, 0); _around = Feet + Scale(outward, 25); }

    // ---- How it swims

    private float Flat(Vector3 to) { float x = to.X - Feet.X, z = to.Z - Feet.Z; return MathF.Sqrt(x * x + z * z); }
    /// <summary>1 when the nose points at a place, -1 when the tail does.</summary>
    private float Toward(Vector3 to) { var way = (to - Feet) with { Y = 0 }; return Dot(way, Direction(Yaw, 0)) / MathF.Max(.1f, Length(way)); }
    // The floor of the water, and what stands in it.
    private static float Bed(float x, float z) => Berg.Stands(x, z) ? 9 : South.Height(x, z);
    // Where to leave: the way with the deepest water, away from whoever could see it.
    private Vector3 Away()
    {
        var best = Feet; float most = -999; for (int i = 0; i < 16; i++) { var way = Direction(i * MathF.Tau / 16, 0); float worth = .6f * Dot(way, Direction(Yaw, 0)); for (int k = 1; k <= 5; k++) worth -= MathF.Max(0, Bed(Feet.X + way.X * k * 7, Feet.Z + way.Z * k * 7) + 9) * (k < 3 ? 1.6f : .7f); foreach (var boat in sea.Boats) { var to = (boat.At - Feet) with { Y = 0 }; worth -= Dot(way, to) / MathF.Max(1, Length(to)); } if (worth > most) (most, best) = (worth, Feet + Scale(way, 45)); }
        return best;
    }
    /// <summary>The man at an oar whom it can reach best: there must be water before the bow on his side to come from.</summary>
    public int Choose(Whaleboat boat)
    {
        int best = 0; float least = 999; var own = boat.In(Feet); bool before = own.Z < 0; for (int i = 0; i < 4; i++) { if (!boat.Men[i]) continue; int side = Whaleboat.Side(i); float cost = .5f * (3 - i) + (own.X * side < 0 ? 3 : 0); if (!before) foreach (float far in (ReadOnlySpan<float>)[6, 11, 16]) { var at = boat.Out(new(side * (1.5f + far * .85f), 0, Whaleboat.Thwarts[i] - far * .5f)); if (Bed(at.X, at.Z) > -4) cost += 30; if (sea.Under(at, 1) != null) cost += far < 9 ? 14 : 5; if (far > 15) cost += Flat(at) * 1.6f; } if (cost < least) (least, best) = (cost, i); }
        return best;
    }
    // A point that runs before it on a circle.
    private Vector3 Round(Vector3 around, float wide, float way) { var off = (Feet - around) with { Y = 0 }; float far = MathF.Max(.5f, Length(off)); var (s, c) = SinCos(MathF.Min(1.1f, 6.5f / wide) * way); return around + Scale(new(off.X * c - off.Z * s, 0, off.X * s + off.Z * c), wide / far); }
    // The way over a floe that has deep and open water before and behind it. In a bay that is along the beach, and not up onto it.
    private Vector3 _lane; private Vector3 Lane(Floe floe)
    {
        var best = Vector3.UnitZ; float most = -999; for (int i = 0; i < 16; i++) { var way = Direction(i * MathF.Tau / 16, 0); float worth = -.12f * Flat(floe.At - Scale(way, 15)); foreach (int k in (ReadOnlySpan<int>)[-16, -12, -8, 6, 10, 14]) { var p = floe.At + Scale(way, k); worth -= MathF.Max(0, Bed(p.X, p.Z) + 5) * 2; if (sea.Under(p, 1.5f) is { } other && other != floe) worth -= k > 0 ? 3 : 1; } if (worth > most) (most, best) = (worth, way); }
        return best;
    }
    // Open water beside the way of a boat, some metres ahead of it. The other side does as well when ice lies on this one.
    private Vector3 Open(Whaleboat boat, int side)
    {
        var best = boat.At; float most = -99; foreach (int s in (ReadOnlySpan<int>)[side, -side]) for (float ahead = 13; ahead <= 23; ahead += 2) for (float off = 3.0f; off <= 5; off += 1)
        {
            var at = South.Ahead(boat.At, ahead); var next = South.Ahead(boat.At, ahead + 3) - at; float far = MathF.Max(.1f, Length(next)); at += new Vector3(-next.Z, 0, next.X) * (s * off / far); float room = 9; foreach (var floe in sea.Floes) room = MathF.Min(room, Sea.Gap(floe, at)); if (Bed(at.X, at.Z) > -7) room = -9;
            float worth = MathF.Min(room, 2) * 2 + (s == side ? .8f : 0) - .15f * MathF.Abs(ahead - 19) - .3f * off; if (worth > most) (most, best, _round) = (worth, at, s);
        }
        return best;
    }

    /// <summary>Swim to a place, so deep below the waves. It makes its own way under ice and boats, and up for air.</summary>
    /// <param name="spare">What it means to touch.</param>
    /// <param name="hunts">It does not breathe now, and hurries.</param>
    private void Swim(World world, Vector3 to, float pace, float deep, Floe? spare = null, bool hunts = false, Whaleboat? prey = null)
    {
        var ahead = Direction(Yaw, 0); float want = MathF.Atan2(to.X - Feet.X, Feet.Z - to.Z), roof = 0, clear = 1; bool open = true;
        // What lies over the next seconds of its way. Ice asks for four metres, for the fin is long.
        for (float f = -3; f <= 17; f += 2) { var p = Feet + Scale(ahead, f); if (sea.Under(p, .9f) is { } floe && floe != spare) { roof = MathF.Max(roof, 3.9f * South.Smooth(18, 9, f)); open = false; } foreach (var boat in sea.Boats) if (boat != prey && !(Now == Aim.Strike && boat == _boat)) { var q = boat.In(p with { Y = boat.At.Y }); if (MathF.Abs(q.X) < 2.6f && MathF.Abs(q.Z) < 5.6f) { roof = MathF.Max(roof, 3.7f * South.Smooth(18, 9, f)); open = false; } } }
        // Where it may choose it stays where the sky is open.
        if (deep < 2 && !hunts && !open) { bool Ice(float turn) { var way = Direction(Yaw + turn, 0); return sea.Under(Feet + Scale(way, 9), .9f) != null || sea.Under(Feet + Scale(way, 5), .9f) != null; } if (Ice(0)) { bool left = Ice(-.75f), right = Ice(.75f); if (left != right) want = Yaw + (left ? .9f : -.9f); } }
        // It turns away from shallow water and from the berg before it gets there, toward the side that is deeper. For what it hunts it comes as far in as it can swim.
        float dares = spare != null ? -2.5f : -4.2f; for (float f = 3; f <= 12; f += 3) { float Floor(float turn) { var way = Direction(Yaw + turn, 0); return Bed(Feet.X + way.X * f, Feet.Z + way.Z * f); } float here = Floor(0); if (here < dares) continue; float left = Floor(-.8f), right = Floor(.8f); clear = MathF.Min(clear, f / 12); float likes = .8f * MathF.Sign(MathF.IEEERemainder(want - Yaw, MathF.Tau)); want = Yaw + (left + likes < right ? -1.5f : 1.5f) * South.Smooth(dares - .2f, dares + 1, here); break; }
        // And out of the way of the others.
        foreach (var being in world.Beings) if (being is Orca other && other != this) { var gap = Feet - other.Feet; float far = Length(gap); if (far > 9 || far < .01f) continue; if (far < 4) _move += Scale(gap, 3 * (4 - far) / far * World.Dt); want += .5f * South.Smooth(9, 5, far) * MathF.Sign(gap.X * -ahead.Z + gap.Z * ahead.X); if (string.CompareOrdinal(Id, other.Id) > 0) roof = MathF.Max(roof, MathF.Min(6, Swell - other.Feet.Y + 2.6f) * South.Smooth(9, 5, far)); }
        float turned = MathF.IEEERemainder(want - Yaw, MathF.Tau); pace *= .55f + .45f * clear; if (MathF.Abs(turned) > 1) pace *= .75f;

        // A breath: up, the head first, a blow, the back rolls over, and the fin goes under last.
        float rises = 0; bool shallow = deep < 3.5f; if (_rises < 0 && _lives > _due && open && !hunts && shallow && MathF.Abs(turned) < 1.2f) { _rises = 0; _blew = false; }
        if (_rises >= 0) { _rises++; float t = _rises / 60f; rises = South.Smooth(-.4f, 1.1f, t) * South.Smooth(3.4f, 1.8f, t); if (roof > 1 && t < 1.2f || t > 3.6f) { bool drew = _blew; _rises = -1; uint seed = SeededNoise.Hash(Id[^1], _lives, 3, 71); float luck = seed % 1000 / 1000f; if (--_row <= 0) { _row = 2 + (int)(seed / 1000 % 3); _due = _lives + (int)(60 * (8 + 6 * luck)); } else _due = _lives + (int)(60 * (drew ? 2.6f + 2 * luck : 1)); } }
        float level = MathF.Max(roof, deep + (.30f - deep) * rises); level = MathF.Min(level, Swell - Bed(Feet.X, Feet.Z) - 1.3f); float off = Swell - level - Feet.Y, hurry = rises > 0 || roof > 1 || hunts || deep > 3 ? 1 : 0, climb = Math.Clamp(off * (.55f + .5f * hurry), -.7f - 1.5f * hurry, .7f + 1.5f * hurry) - .35f * _move.Y * (1 - hurry), speed = MathF.Max(1.2f, Length(_move));
        Nod(MathF.Asin(Math.Clamp(climb / speed, -.55f, .42f)), 1.1f, 3.2f); Steer(want, Math.Clamp(speed * .24f, .1f, 1.15f), 3.4f); Bank(1);
        _arch += ((_rises >= 0 ? .55f * South.Smooth(1.2f, 2.1f, _rises / 60f) * South.Smooth(3.7f, 2.7f, _rises / 60f) - .16f * South.Smooth(0, .7f, _rises / 60f) * South.Smooth(1.5f, .9f, _rises / 60f) : 0) - _arch) * .10f; Heave += (_arch - _nodding * .35f - Heave) * .12f;
        Thrust(Direction(Yaw, Pitch), pace, pace > speed ? .9f : .5f); Move(world);
        if (_rises > 0 && !_blew && Hole.Y > Swell + .10f) { _blew = true; Blow(world, 1); }
    }
    private void Blow(World world, float strength) { Blows = _lives; world.Say("blow", Hole, Vector3.UnitY, strength, Id); }

    // Stand still in the water, or rise and sink in it. It never pulls harder than a tail can.
    private void Hover(World world, Vector3 to, float pitch, float? turn = null)
    {
        Nod(pitch, .8f, 2); if (turn is { } want) Steer(want, .5f, 1.2f); else Steer(Yaw, .5f, 2); Bank(0); Heave += (0 - Heave) * .05f; var push = Scale(to - Feet, 1.5f) - Scale(_move, 2.3f); _move += Scale(Shorten(push, 3.2f), World.Dt); Feet += Scale(_move, World.Dt); Settles();
    }
    // Turning is a spring with a limit: it starts slowly, and it swings a little past.
    private void Steer(float want, float most, float quick) { float off = MathF.IEEERemainder(want - Yaw, MathF.Tau), rate = Math.Clamp(off * 1.3f, -most, most); _turning += Math.Clamp((rate - _turning) * quick, -3, 3) * World.Dt; Yaw += _turning * World.Dt; }
    private void Nod(float want, float most, float quick) { float rate = Math.Clamp((want - Pitch) * 2.6f, -most, most); _nodding += Math.Clamp((rate - _nodding) * quick, -5, 5) * World.Dt; Pitch += _nodding * World.Dt; }
    // It leans into a turn like a plane, and its body follows the curve.
    private void Bank(float share) { float speed = Length(_move); Roll += (Math.Clamp(-_turning * speed * .20f, -.85f, .85f) * (Bow > .15f ? .45f : 1) * share - Roll) * .045f; Bend += (Math.Clamp(_turning * .62f, -.55f, .55f) - Bend) * .07f; }
    // The tail pushes along the body. Water holds a body that slips sideways, air does not, and whatever sticks out of the water is heavy.
    private void Thrust(Vector3 ahead, float pace, float quick)
    {
        float wet = 0; for (int i = -2; i <= 2; i++) wet += Math.Clamp(Swell + .95f - (Feet.Y + ahead.Y * i * 1.5f), 0, 1) / 5; float along = Dot(_move, ahead); var slip = _move - Scale(ahead, along); along += (pace - along) * MathF.Min(1, quick * wet * World.Dt); _move = Scale(ahead, along) + Scale(slip, 1 - MathF.Min(1, 2.6f * wet * World.Dt)); _move.Y -= 9.81f * MathF.Max(0, .72f - wet) * World.Dt;
    }
    private void Move(World world)
    {
        // Planks give way to nobody. It rubs along them and is pushed off to the side on which it is.
        foreach (var boat in sea.Boats) { if (Feet.Y < Swell - 2.2f) continue; var q = boat.In(Feet); if (MathF.Abs(q.X) > 2.3f || MathF.Abs(q.Z) > 5.8f) continue; float s = boat == _boat && Now == Aim.Bite ? Whaleboat.Side(Prey) : q.X < 0 ? -1 : 1, deep = 2.3f - q.X * s; var out_ = Rotate(new(s, 0, 0), boat.Turn) with { Y = 0 }; float want = MathF.Min(3, deep * 2.4f), has = Dot(_move, out_); if (has < want) _move += Scale(out_, (want - has) * .16f); if (deep > 1) _move.Y -= 3 * World.Dt; }
        Feet += Scale(_move, World.Dt); Settles(); float speed = Length(_move), shallow = South.Smooth(-2.3f, -1.2f, Feet.Y - Swell); Bow += (shallow * South.Smooth(3.2f, 6.5f, speed) - Bow) * .06f;
        // Its fin cuts the water, and when it hurries the water stands up before its head and runs off to both sides.
        var ahead = Direction(Yaw, 0); if (shallow > .1f && world.Tick % 4 == 0) sea.Water.Ripples!.Splash(new(Feet.X, Feet.Z), .7f, .05f + .05f * speed / 6); if (Bow > .08f && world.Tick % 2 == 0) { var head = Feet + Scale(ahead, 3.1f); sea.Water.Ripples!.Splash(new(head.X, head.Z), 1.5f, .26f * Bow); }
    }
    private void Settles() { float floor = Bed(Feet.X, Feet.Z) + 1.15f; if (floor < 2 && Feet.Y < floor) { Feet = Feet with { Y = Feet.Y + (floor - Feet.Y) * .2f }; if (_move.Y < 0) _move.Y *= .8f; } }
    // Three or four strokes, then it glides. When it hurries it does not glide at all.
    private void Row(World world)
    {
        float speed = Length(_move); Speed = speed; bool rests = speed < 4.2f && _strokes > 0; if (Now == Aim.Look && Pitch > .8f) rests = false; if (_strokes > 0 && speed < 4.2f) _strokes--;
        float rate = Biting ? .55f : Now == Aim.Look && Pitch > .8f ? .28f : rests ? .03f : Math.Clamp(.12f + .10f * speed, .2f, 1.05f); _beating += (rate - _beating) * .05f; Beat += World.Dt * _beating; if (Beat > 1) { Beat -= 1; if (++_count >= 3) { _count = 0; _strokes = 100 + (int)(SeededNoise.Hash(Id[^1], _lives, 5, 71) % 70); } }
    }
    private float _beating = .3f; private int _count;
    protected override Vector3 Settle(World world, Vector3 at) => at;
    protected override void Hunt(World world) { }

    public override float Hurt(World world, in Hit hit)
    {
        world.Say("hurt", hit.At, hit.Way, hit.Harm, Id, hit.Kind); if (Now is Aim.Bite) { _boat!.Hull.Pour(0, .02f); if (_held) LetGo(Rotate(new(Whaleboat.Side(Prey), 0, 0), _boat.Turn) with { Y = 0 }); else Dive(); } else if (Now is Aim.Look) Bite(_boat!, Prey); else if (hit.Harm > .9f) Dive(); return hit.Harm;
    }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        float b = sight.Blend; float L(float from, float to) => from + (to - from) * b; var pose = Matrix4x4.CreateRotationZ(L(_was.Roll, Roll)) * Matrix4x4.CreateRotationX(L(_was.Pitch, Pitch)) * Matrix4x4.CreateRotationY(-L(_was.Yaw, Yaw)) * Matrix4x4.CreateTranslation(Vector3.Lerp(_was.At, Feet, b)); Wash?.Invoke(scene, this, pose, sight); if (Figure != null) { Figure(scene, this, pose); return; }
        Vector4 black = new(.012f, .013f, .016f, 1), white = new(.75f, .77f, .78f, 1);
        scene.Batches.Add(new(Ball, [new(Matrix4x4.CreateScale(.85f, .95f, 3.7f) * pose, black), new(Matrix4x4.CreateScale(.62f, .6f, 2.4f) * Matrix4x4.CreateTranslation(0, -.38f, -.6f) * pose, white), new(Matrix4x4.CreateScale(.09f, 1.05f, .45f) * Matrix4x4.CreateRotationX(.35f) * Matrix4x4.CreateTranslation(0, 1.35f, .3f) * pose, black),
            new(Matrix4x4.CreateScale(1.2f, .09f, .4f) * Matrix4x4.CreateTranslation(0, .15f * MathF.Sin(Beat * MathF.Tau), 3.7f) * pose, black), new(Matrix4x4.CreateScale(.12f, .16f, .34f) * Matrix4x4.CreateTranslation(.70f, .28f, -2.1f) * pose, white), new(Matrix4x4.CreateScale(.12f, .16f, .34f) * Matrix4x4.CreateTranslation(-.70f, .28f, -2.1f) * pose, white)]) { Id = Id });
    }
    private static readonly Mesh Ball = Geometry.Hull(ConvexHull.Ellipsoid(Vector3.One), new PbrMaterial(Vector4.One, 0, .25f));
}
