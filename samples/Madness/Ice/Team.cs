using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Seven dogs, a trace and a sledge of wood. The dogs pull as well as they feel, the leader turns where you call, and the sledge follows as its weight
/// lets it: it drifts in bends, jumps over edges, tips over, and overtakes the dogs downhill if nobody brakes.
/// </summary>
internal sealed class Team
{
    public const float Trace = 7.4f, Slack = 2.3f, Lazy = .45f;
    private readonly Dog[] _dogs; private readonly float[] _strength = [1, .92f, 1.08f, .85f, 1.1f, .95f, .9f];
    // The way that the leader went, a point every quarter of a metre, the last one first.
    private readonly Vector3[] _trail = new Vector3[64]; private int _first; private float _since;

    // ---- What the driver wants
    /// <summary>1 calls the leader to the right.</summary>
    public float Steer { get; set; }
    /// <summary>From 0, where the dogs only trot, to 1.</summary>
    public float Drive { get; set; } = 1;
    public bool Sprint { get; set; }
    public bool Brake { get; set; }

    // ---- How it goes
    public Vector3 Lead { get; private set; }
    public float LeadYaw { get; private set; }
    /// <summary>Metres per second of the dogs.</summary>
    public float Pace { get; private set; }
    /// <summary>The middle of the sledge on the ground, the way it points, and how it moves.</summary>
    public Vector3 At { get; private set; }
    public float Yaw { get; private set; }
    public Vector3 Move { get; private set; }
    public float Speed => MathF.Sqrt(Move.X * Move.X + Move.Z * Move.Z);
    /// <summary>How far it leans over to the right, in radians. At one it falls.</summary>
    public float Tilt { get; private set; }
    public float Pitch { get; private set; }
    private float _spin;
    public bool Down { get; private set; }
    public bool Flies { get; private set; }
    /// <summary>How hard it slides sideways, from 0 to 1.</summary>
    public float Drift { get; private set; }
    /// <summary>What the dogs have left for a sprint, and how willing they are after the whip, from 0 to 1.</summary>
    public float Wind { get; private set; } = 1;
    public float Will { get; private set; } = 1;
    private int _spur, _balk; public bool Balks => _balk > 0;
    /// <summary>How hard each dog pulls now.</summary>
    public float[] Effort { get; } = new float[7];
    /// <summary>What lies on the sledge. Each piece weighs thirty-six kilograms.</summary>
    public List<string> Loads { get; } = [];
    public float Mass => 150 + 36 * Loads.Count;
    public int Tips { get; private set; }
    /// <summary>Deep snow slows down dogs and runners: 0 for a hard crust, 1 for snow to the belly.</summary>
    public Func<Vector3, float>? Soft { get; set; }
    /// <summary>Bare ice: 0 for snow, 1 for ice on which nothing holds the runners.</summary>
    public Func<Vector3, float>? Slick { get; set; }
    /// <summary>How much of the ground under the sledge is bare ice now, from 0 to 1.</summary>
    public float Glides { get; private set; }
    /// <summary>How much stronger they pull than on a usual day. Fear gives them legs.</summary>
    public float Force { get; set; } = 1;
    /// <summary>What the dogs will not go near. They pull away from it, and run once they are past.</summary>
    public Vector3? Shuns { get; set; }
    /// <summary>Called when the sledge falls over, before a load slides off.</summary>
    public Action<World>? Fell { get; set; }
    public Vector3 Front => At + Scale(Way(Yaw), 1.5f);
    public (Vector3 At, float Yaw, float Tilt, float Pitch) Before { get; private set; }

    // The trace as it is drawn, now and a tick ago: thirteen points of the long one, then for each of six dogs his place and his knot.
    private Vector3[] _line = new Vector3[25], _wasLine = new Vector3[25];
    private void String() { (_wasLine, _line) = (_line, _wasLine); for (int k = 0; k <= 12; k++) _line[k] = Along(Trace * (1 - k / 12f)); for (int i = 1; i < 7; i++) { _line[11 + i * 2] = Post(i); _line[12 + i * 2] = Along((i + 1) / 2 * 2.35f + 1); } }
    /// <summary>A point of the trace between two ticks.</summary>
    public Vector3 Drawn(int k, float blend) => Vector3.Lerp(_wasLine[k], _line[k], blend);

    private static readonly RigidFilter Still = new() { Dynamic = false };
    public static Vector3 Way(float yaw) { var (s, c) = SinCos(yaw); return new(s, 0, -c); }
    private static float Turned(Vector3 from, Vector3 to) { float cross = from.X * to.Z - from.Z * to.X, dot = from.X * to.X + from.Z * to.Z; return dot < 0 ? cross < 0 ? -1.4f : 1.4f : cross; }

    public Team(World world, Vector3 at, float yaw, Dog[] dogs)
    {
        _dogs = dogs; At = world.Level.Floor(at, 3, 8); (Yaw, LeadYaw) = (yaw, yaw); var way = Way(yaw); Lead = At + Scale(way, 1.5f + Slack + Trace); for (int i = 0; i < _trail.Length; i++) _trail[i] = Lead - Scale(way, i * .25f); Before = (At, Yaw, 0, 0); Array.Fill(Effort, 1); for (int i = 0; i < dogs.Length; i++) { var p = Post(i); dogs[i].Put(world.Level.Floor(p, 3, 8), yaw); } String(); String();
    }

    /// <summary>A point on the trace, so many metres behind the leader.</summary>
    public Vector3 Along(float back) { float k = MathF.Max(0, (back - _since) / .25f + 1); if (back <= _since) return Exact.Lerp(Lead, _trail[_first], back / MathF.Max(.001f, _since)); k -= 1; int i = Math.Min((int)k, _trail.Length - 2); return Exact.Lerp(_trail[(_first + i) % _trail.Length], _trail[(_first + i + 1) % _trail.Length], Math.Clamp(k - i, 0, 1)); }
    /// <summary>Where a dog runs: the leader alone, the others in pairs on both sides of the trace.</summary>
    public Vector3 Post(int dog) { if (dog == 0) return Lead; int pair = (dog + 1) / 2, side = dog % 2 == 1 ? -1 : 1; float back = pair * 2.35f; var at = Along(back); var way = Along(back - .4f) - Along(back + .4f); float n = MathF.Max(.01f, MathF.Sqrt(way.X * way.X + way.Z * way.Z)); return at + new Vector3(-way.Z / n, 0, way.X / n) * (side * .48f); }

    /// <summary>They stop and will not go on for so many ticks, whatever anybody calls.</summary>
    public void Stop(int ticks) => _balk = ticks;
    public void Whip(World world)
    {
        if (_spur > 150 || _balk > 0 || Down) return; world.Say("whip", Lead, Way(LeadYaw), 1, "hero"); Will -= .27f; if (Will < 0) { _balk = 150; Will = .35f; world.Say("tangle", Lead, who: "dogs"); foreach (var dog in _dogs) dog.Act("bark"); return; } _spur = 260;
    }
    /// <summary>Set it upright again after it fell.</summary>
    /// <summary>The leader leaps aside from something wide that comes down on him, and does not end up inside it.</summary>
    public void Dodge(Level level, Vector3 at, float wide)
    {
        var off = Lead - at; off.Y = 0; float far = Length(off); if (far >= wide) return; if (far < .05f) (off, far) = (new(1, 0, 0), 1); Lead = level.Floor(at + Scale(off, wide / far), 3, 6); Pace *= .5f;
    }
    public void Right() { if (!Down) return; Down = false; (Tilt, _spin) = (0, 0); }
    public void Tip(World world, float side)
    {
        if (Down) return; Down = true; Tips++; Tilt = side < 0 ? -1.45f : 1.45f; Move = Scale(Move, .25f); world.Say("tip", At, Vector3.UnitY, 1, "sledge"); Fell?.Invoke(world);
    }

    public void Tick(World world)
    {
        const float dt = World.Dt; Before = (At, Yaw, Tilt, Pitch); var level = world.Level; if (_spur > 0) _spur--; if (_balk > 0) _balk--; Will = MathF.Min(1, Will + dt / 26);

        // ---- The dogs
        float deep = Soft?.Invoke(Lead) ?? 0, pull = 0, uneven = 0; bool fast = Sprint && Wind > .02f && Drive > .1f; Wind = Math.Clamp(Wind + (fast ? -1 / 10f : 1 / 13f) * dt, 0, 1);
        for (int i = 0; i < 7; i++)
        {
            // Each dog has its moods. The whip ends them for a while.
            float mood = SeededNoise.Value(world.Tick / 210f + i * 17.3f, 811), want = _balk > 0 || Down ? 0 : _spur > 0 ? 1.12f : Lazy + (1 - Lazy) * South.Smooth(.22f, .5f, mood); Effort[i] += (want - Effort[i]) * .04f; float force = Effort[i] * _strength[i]; pull += force; if (i > 0) uneven += force * (i % 2 == 1 ? -1 : 1);
        }
        // Afraid of a place, they press to the other side of the way, and nobody has to tell them to run.
        float dread = 0; if (Shuns is { } bad) { var off = bad - Lead; float far = MathF.Sqrt(off.X * off.X + off.Z * off.Z), past = off.Z; dread = South.Smooth(27, 12, far) * South.Smooth(9, 2, past); if (past > -6) fast = true; if (past > 24) Shuns = null; dread *= off.X < 0 ? 1 : -1; }
        float top = (fast ? 10.5f : 7.2f) * (1 - .45f * deep) * MathF.Max(.0f, Drive), power = pull * Force * (fast ? 600 : 370) * MathF.Max(0, 1 - Pace / MathF.Max(.5f, top)) * MathF.Max(0, Drive);

        // ---- The trace between them and the sledge
        var tail = Along(Trace); var line = tail - Front; line.Y = 0; float length = MathF.Max(.05f, Length(line)); line = Scale(line, 1 / length); float along = Move.X * line.X + Move.Z * line.Z, tension = length > Slack ? Math.Clamp((length - Slack) * 5200 + (Pace - along) * 620, 0, 7000) : 0; if (Down) along = 0;
        var lead = Way(LeadYaw); float rise = 0; { var ahead = level.Floor(Lead + Scale(lead, .6f), 1.6f, 4); rise = (ahead.Y - Lead.Y) / .6f; }
        Pace += (power - tension * .92f - 260 * 9.81f * Math.Clamp(rise, -.6f, .9f) * .35f - Pace * 60 * (1 + 3 * deep)) / 260 * dt; if (Drive <= 0 || Down || _balk > 0) Pace -= MathF.Min(Pace, 5 * dt); Pace = Math.Clamp(Pace, 0, 13);
        // The leader turns at a call, and by himself before a wall. One side that pulls harder draws the team over.
        float call = Steer * 1.15f + uneven * .055f + dread * .95f; var nose = Lead + new Vector3(0, .5f, 0); for (int s = -1; s <= 1; s += 2) { var feel = Way(LeadYaw + s * .5f); if (level.Rigid.CastRay(nose, nose + Scale(feel, 2.6f), out var wall, Still) && wall.Normal.Y < .55f) call -= s * 1.6f * (1 - wall.Fraction); }
        LeadYaw += Math.Clamp(call, -1.7f, 1.7f) * MathF.Min(1, Pace / 2.5f) * dt; lead = Way(LeadYaw); var step = Scale(lead, Pace * dt); if (level.Rigid.CastRay(nose, nose + step + Scale(lead, .5f), out var hit, Still) && hit.Normal.Y < .55f) 
        {
            // Ice that fell in front of his nose: he turns along it, to the side that is called, else to the nearer one.
            Pace *= .97f; var beside = Vector3.Normalize(new Vector3(-hit.Normal.Z, 0, hit.Normal.X)); if (Dot(beside, MathF.Abs(Steer) > .25f ? Scale(new Vector3(-lead.Z, 0, lead.X), Steer) : lead) < 0) beside = -beside; LeadYaw += Math.Clamp(Turned(lead, beside) * 3, -2.4f, 2.4f) * dt; lead = Way(LeadYaw);
            step = Scale(beside, MathF.Max(.8f, Pace * .6f) * dt); if (level.Rigid.CastRay(nose, nose + step + Scale(beside, .5f), out var corner, Still) && corner.Normal.Y < .55f) step = default;
        }
        _since += Length(step); Lead = level.Floor(Lead + step, 1.4f, 5); while (_since >= .25f) { _since -= .25f; _first = (_first + _trail.Length - 1) % _trail.Length; _trail[_first] = Lead - Scale(lead, _since); }

        // ---- The sledge
        var way = Way(Yaw); var right = new Vector3(-way.Z, 0, way.X); var ground = level.Floor(At, 1.5f, 9); var fore = level.Floor(At + Scale(way, 1.1f), 1.6f, 6); var aft = level.Floor(At - Scale(way, 1.1f), 1.6f, 6); var port = level.Floor(At - Scale(right, .4f), 1.6f, 6); var star = level.Floor(At + Scale(right, .4f), 1.6f, 6);
        float slope = Math.Clamp((fore.Y - aft.Y) / 2.2f, -1.2f, 1.2f), cant = Math.Clamp((star.Y - port.Y) / .8f, -.8f, .8f), soft = Soft?.Invoke(At) ?? 0, mass = Mass; float vf = Dot(Move, way), vs = Dot(Move, right);
        float was = Glides; Glides = Flies ? 0 : Slick?.Invoke(At) ?? 0;
        // Where the ice ends the runners bite again. Whoever comes off it sideways is thrown.
        if (was - Glides is var bites && bites > 0 && MathF.Abs(vs) > 1) _spin += vs * bites * .55f;
        float high = At.Y, fall = Move.Y;
        if (high > ground.Y + .06f && fall > -9) { Flies = true; fall -= 9.81f * dt; high += fall * dt; if (high <= ground.Y) { float land = -fall; high = ground.Y; fall = 0; Flies = false; if (land > 1.6f) { world.Say("slam", At, Vector3.UnitY, land / 5, "sledge", "snow"); _spin += (vs * .16f + (SeededNoise.At(world.Tick, 3, 5) - .5f) * .5f) * land * .5f; vf *= MathF.Max(.5f, 1 - land * .05f); } } }
        else { float climb = (ground.Y - high) / dt; high = ground.Y; fall = Math.Clamp(MathF.Min(climb, slope * vf + 1.2f), -3, 4.5f); Flies = false; }
        if (!Flies)
        {
            float grip = Down ? .5f : (Brake ? .36f : .028f + .10f * soft) * (1 - .70f * Glides); vf += (tension / mass * Dot(line, way) - 9.81f * slope * .9f) * dt; vf -= MathF.Min(MathF.Abs(vf), grip * 9.81f * dt) * MathF.Sign(vf); vf -= vf * MathF.Abs(vf) * .003f * dt;
            // Runners hold the line until the pull across them is too strong. Then she slides.
            vs += (tension / mass * Dot(line, right) - 9.81f * cant * .8f) * dt; float hold = (Brake ? 9 : 6.2f) * (1 - .86f * Glides) * dt; float slip = MathF.Abs(vs) > hold ? MathF.Abs(vs) - hold : 0; Drift += (Math.Clamp(slip * (.55f - .33f * Glides), 0, 1) - Drift) * .2f; vs = MathF.Sign(vs) * slip * .995f;
            float turn = Turned(way, line) * (length > Slack * .6f ? 2.4f - 1.3f * Glides : .8f) + Steer * .30f + Glides * .9f * (SeededNoise.Value(world.Tick / 47f, 813) - .5f); float yaw = Math.Clamp(turn, -2.2f, 2.2f) * MathF.Min(1, MathF.Abs(vf) / 2) * dt; Yaw += yaw;
            // Bends push her over to the outside, but hardly on ice, where nothing catches the runners; slopes to the low side, and the weight on top makes it worse. The driver leans against it.
            float outward = (-vf * yaw / dt - vs * 1.4f) * (1 - .62f * Glides), heavy = .055f + .011f * Loads.Count; if (!Down) { float want = outward * heavy - cant * .55f + Steer * .10f; _spin += ((want - Tilt) * 26 - _spin * 5.2f) * dt; if (MathF.Abs(Tilt) > .55f) _spin += MathF.Sign(Tilt) * (MathF.Abs(Tilt) - .55f) * 34 * dt; Tilt += _spin * dt; if (MathF.Abs(Tilt) > .95f) Tip(world, Tilt); }
        }
        else if (!Down) { Tilt += _spin * dt * .4f; Drift *= .9f; }
        way = Way(Yaw); right = new(-way.Z, 0, way.X); Move = Scale(way, vf) + Scale(right, vs); var go = Scale(Move, dt); var from = new Vector3(At.X, high + .55f, At.Z); var toward = Speed > .3f ? Scale(Move, 1 / Speed) : way;
        if (level.Rigid.CastRay(from, from + go + Scale(toward, 1.35f), out var block, Still) && block.Normal.Y < .5f)
        {
            var n = block.Normal with { Y = 0 }; float nn = MathF.Max(.01f, Length(n)); n = Scale(n, 1 / nn); float into = -Dot(Move, n); if (into > 0) { Move += Scale(n, into * 1.25f); go = Scale(Move, dt); if (into > 1.2f) { world.Say("crash", block.Point, n, into / 4, "sledge", level.Of(block.Body, block.Point).ToString().ToLowerInvariant()); _spin += Dot(right, n) * into * .75f; if (into > 5.5f) Tip(world, Dot(right, n)); } }
            // The dogs drag her along the ice and past it, else she would hang there for good.
            if (tension > 60 && !Down) { var past = new Vector3(-n.Z, 0, n.X); if (Dot(past, line) < 0) past = -past; go += Scale(past, .9f * dt); Yaw += Math.Clamp(Turned(way, past), -1, 1) * .7f * dt; }
        }
        At = new(At.X + go.X, high, At.Z + go.Z); Move = Move with { Y = fall }; float dip = MathF.Atan(slope); Pitch += ((Flies ? .12f : dip) - Pitch) * .22f;

        for (int i = 0; i < _dogs.Length; i++)
        {
            var dog = _dogs[i]; var post = Post(i); var to = post - dog.Feet; to.Y = 0; float far = Length(to); if (far > .02f) dog.Go(MathF.Min(14, far / dt), post + Scale(to, 1.5f / far)); else dog.Stop(); dog.Act(_balk > 0 ? "bark" : Pace > .3f || tension > 300 ? "pull" : null); if (far < .3f && Pace > .5f) dog.Yaw += Math.Clamp(Turned(Way(dog.Yaw), Way(i == 0 ? LeadYaw : Heading(i))), -.1f, .1f);
        }
        String();
        if (world.Tick % 20 == 0 && Speed > 1 && !Flies) world.Say("runners", At, way, MathF.Min(1.5f, Speed / 7), "sledge", Glides > .5f ? "ice" : Drift > .3f ? "drift" : "snow");
        float Heading(int i) { int pair = (i + 1) / 2; var d = Along(pair * 2.35f - .4f) - Along(pair * 2.35f + .4f); return Yawn(d); }
    }
    // The angle of a way, by the arc tangent as a short series that is the same everywhere.
    private static float Yawn(Vector3 d) { double x = d.X, y = -d.Z; if (Math.Abs(x) + Math.Abs(y) < 1e-6) return 0; bool swap = Math.Abs(x) > Math.Abs(y); double t = swap ? y / x : x / y, a = t / (1 + .28086 * t * t); if (swap) a = (x > 0 ? Math.PI / 2 : -Math.PI / 2) - a; else if (y < 0) a += x >= 0 ? Math.PI : -Math.PI; return (float)a; }

    /// <summary>The frame of the sledge for drawing, with its runners on the ground.</summary>
    public Matrix4x4 Pose(float blend)
    {
        var (at, yaw, tilt, pitch) = Before; at = Vector3.Lerp(at, At, blend); yaw += (Yaw - yaw) * blend; tilt += (Tilt - tilt) * blend; pitch += (Pitch - pitch) * blend; float side = tilt > 0 ? .30f : -.30f;
        return Matrix4x4.CreateTranslation(-side, 0, 0) * Matrix4x4.CreateRotationZ(-tilt) * Matrix4x4.CreateTranslation(side, 0, 0) * Matrix4x4.CreateRotationX(pitch) * Matrix4x4.CreateRotationY(-yaw) * Matrix4x4.CreateTranslation(at);
    }
}
