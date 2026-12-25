using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// A double-ended whaleboat with four oars and a long steering oar at the stern. The men pull in strokes. Whoever steers it says when they pull,
/// when they rest and when the oars come in.
/// </summary>
internal sealed class Whaleboat : Adrift
{
    public const float Long = 8.6f, Wide = 2.1f, Rowlock = 1.0f, Oar = 2.35f;
    /// <summary>Where the four men sit, the first nearest to the bow. They pull port and starboard in turn.</summary>
    public static readonly float[] Thwarts = [-2.1f, -1.05f, 0f, 1.05f];
    /// <summary>Half the width of the hull and the height of its rim at a place along it, from -1 at the bow to 1 at the stern.</summary>
    public static float Beam(float t) => Wide / 2 * MathF.Pow(MathF.Max(0, 1 - MathF.Pow(MathF.Abs(t), 2.6f)), .75f);
    public static float Rim(float t) => .52f + .34f * t * t;
    public static float Keel(float t) => -.30f + .42f * t * t * t * t;

    private readonly RigidWorld _rigid; private readonly Sea _sea;
    public FloodedHull Hull { get; }
    public string Name { get; }

    // ---- What the one at the steering oar wants

    /// <summary>1 pulls ahead, -1 backs water, 0 rests.</summary>
    public float Pull { get; set; }
    public bool Hard { get; set; }
    /// <summary>The steering oar: 1 turns to the right.</summary>
    public float Steer { get; set; }
    /// <summary>Where the steering oar really is, from -1 to 1. It is long and heavy, and comes late.</summary>
    public float Swung { get; private set; }
    private float _swung;
    public float Swings(float blend) => _swung + (Swung - _swung) * blend;
    public bool Shipped { get; set; }

    // ---- How the men do

    /// <summary>Through one stroke, from 0 to 1. The blades are in the water up to <see cref="Drive"/>.</summary>
    public float Stroke { get; private set; }
    public const float Drive = .42f; private const float Dip = .04f; private float _dipped; private readonly List<(Vector2 At, int Age)> _whirls = [];
    /// <summary>How far the oars are out, from 0 to 1.</summary>
    public float Spread { get; private set; } = 1;
    /// <summary>What the men have left, from 0 to 1.</summary>
    public float Wind { get; private set; } = 1;
    /// <summary>Which oars are whole and manned.</summary>
    public bool[] Oars { get; } = [true, true, true, true];
    public bool[] Men { get; } = [true, true, true, true];
    /// <summary>Knocks that an oar has taken. It breaks at the third.</summary>
    public int[] Worn { get; } = [0, 0, 0, 0];
    private readonly int[] _jam = [0, 0, 0, 0];
    /// <summary>Whether an oar is caught on ice right now.</summary>
    public bool Jammed(int oar) => _jam[oar] > 0;
    // How far an oar is swung and dipped: before the last tick, and now.
    private readonly (float Swing, float Dip)[] _laid = new (float, float)[4], _lay = new (float, float)[4];
    /// <summary>How an oar lies between two ticks: its swing along the boat and its dip into the water, both as angles.</summary>
    public (float Swing, float Dip) Laid(int oar, float blend) { var (a, b) = (_laid[oar], _lay[oar]); return (a.Swing + (b.Swing - a.Swing) * blend, a.Dip + (b.Dip - a.Dip) * blend); }
    // An oar swings through the water in the first part of the stroke, and comes back over it. Shipped oars lie along the boat.
    // An oar is long and has weight: when ice catches it, or the men change their minds, it takes a moment to get there.
    private void Lay(int i)
    {
        const float high = .07f, deep = .205f, most = .075f; float t = Stroke, dip, swing; static float Ease(float k) { k = Math.Clamp(k, 0, 1); return k * k * (3 - 2 * k); }
        if (t < Drive) { float k = t / Drive; swing = -.31f + .57f * Ease((k - .04f) / .92f); dip = high + (deep - high) * Ease(MathF.Min(k / .12f, (1.04f - k) / .1f)); } else { float k = (t - Drive) / (1 - Drive); swing = .26f - .57f * Ease((k - .08f) / .86f); dip = high + (deep - high) * .4f * Ease(1 - k / .06f) - .03f * MathF.Sin(k * MathF.PI); }
        if (Pull < 0) swing = -.05f - swing; if (Jammed(i)) (swing, dip) = (.42f, .10f); float ship = 1 - Spread; swing = swing * (1 - ship) + 1.42f * ship; dip = dip * (1 - ship) - .06f * ship;
        var was = _laid[i] = _lay[i]; _lay[i] = (was.Swing + Math.Clamp(swing - was.Swing, -most, most), was.Dip + Math.Clamp(dip - was.Dip, -most, most));
    }
    public static int Side(int oar) => oar % 2 == 0 ? -1 : 1;
    public float Speed { get; private set; }
    public Vector3 Ahead => Rotate(-Vector3.UnitZ, Turn);
    public float Yaw { get { var a = Ahead; return MathF.Atan2(a.X, -a.Z); } }
    /// <summary>Water in the boat, from 0 to 1 for sinking.</summary>
    public float Full => MathF.Min(1, Hull.Volume / 1.5f);
    private int _bump; private Vector3 _was;

    public Whaleboat(string name, Sea sea, RigidWorld rigid, Vector3 at, float yaw) : base(Build(rigid, at, yaw), rigid)
    {
        (Name, _sea, _rigid) = (name, sea, rigid); var inside = new List<Vector3>(); foreach (float t in (ReadOnlySpan<float>)[-.86f, -.45f, 0, .45f, .86f]) foreach (int s in (ReadOnlySpan<int>)[-1, 1]) { inside.Add(new(s * Beam(t) * .92f, Rim(t) - .02f, t * Long / 2)); inside.Add(new(s * Beam(t) * .45f, Keel(t) + .1f, t * Long / 2)); }
        Hull = sea.Floats.AddHull(Body, [ConvexHull.FromPoints([.. inside])], [new(new(-.95f, .53f, 0), .10f), new(new(.95f, .53f, 0), .10f), new(new(0, .76f, -3.6f), .06f), new(new(0, .76f, 3.6f), .06f)]); sea.Boats.Add(this); _was = default; for (int i = 0; i < 80; i++) Lay(i % 4);
    }
    private static int Build(RigidWorld rigid, Vector3 at, float yaw)
    {
        var points = new List<Vector3>(); for (int i = 0; i <= 8; i++) { float t = i / 4f - 1, z = t * Long / 2; if (i is 0 or 8) { points.Add(new(0, Rim(t), z)); points.Add(new(0, .1f, z * .97f)); continue; } foreach (int s in (ReadOnlySpan<int>)[-1, 1]) { points.Add(new(s * Beam(t), Rim(t), z)); points.Add(new(s * Beam(t) * .82f, Keel(t) * .3f + .06f, z)); points.Add(new(s * Beam(t) * .28f, Keel(t), z)); } }
        return rigid.Add(RigidMotion.Dynamic, [RigidShape.Convex(ConvexHull.FromPoints([.. points]), density: .19f), RigidShape.Box(new(.12f, .06f, 2.4f), new(0, -.26f, 0), density: 5)], at with { Y = .05f }, Exact.Turn(Vector3.UnitY, -yaw), friction: .12f, restitution: .15f, layer: Sea.BoatLayer);
    }

    /// <summary>One tick of rowing. Call it once a tick for every boat that has men in it.</summary>
    public void Row(World world)
    {
        var state = _rigid[Body]; var turn = state.Orientation; var ahead = Rotate(-Vector3.UnitZ, turn) with { Y = 0 }; ahead /= MathF.Max(.01f, Length(ahead)); Vector3 right = new(-ahead.Z, 0, ahead.X); float speed = Speed = Dot(state.Velocity, ahead), mass = state.Mass;
        // A hit on ice is what the player feels first.
        var jolt = state.Velocity - _was; _was = state.Velocity; float hit = MathF.Sqrt(jolt.X * jolt.X + jolt.Z * jolt.Z); if (_bump > 0) _bump--; else if (hit > .35f) { _bump = 25; world.Say("bump", state.Position + ahead * 3, -ahead, MathF.Min(2, hit), Name, "ice"); if (hit > 1.5f) Hull.Pour(0, .10f * hit); }
        Spread = Math.Clamp(Spread + (Shipped ? -1 : 1) * World.Dt / .35f, 0, 1);
        bool pulls = MathF.Abs(Pull) > .1f && Spread > .85f; float tempo = Hard && Wind > .02f && Pull > 0 ? 1.28f : 1.85f;
        if (pulls || Stroke is > 0 and < 1 && Stroke > .001f) { float before = Stroke; Stroke += World.Dt / tempo; if (before < .02f && Stroke >= .02f && pulls) world.Say("oar", state.Position, ahead, Hard ? 1 : .6f, Name, "in"); if (before < Drive && Stroke >= Drive) world.Say("oar", state.Position, ahead, .4f, Name, "out"); if (Stroke >= 1) Stroke = pulls ? Stroke - 1 : 0; }
        Wind = Math.Clamp(Wind + (Hard && pulls && Pull > 0 ? -1 / 11f : pulls ? 1 / 22f : 1 / 9f) * World.Dt, 0, 1);
        for (int i = 0; i < 4; i++)
        {
            if (_jam[i] > 0) _jam[i]--; if (!Oars[i] || !Men[i]) continue; int side = Side(i); var lockAt = Out3(new(side * Rowlock, .5f, Thwarts[i]));
            // The blade must find water. Ice in its way stops it, twists the boat, and breaks the oar in the end.
            float reach = .35f + Oar * Spread; if (Spread > .3f && _jam[i] == 0)
            {
                var tip = lockAt + right * (side * reach) - new Vector3(0, .38f, 0); foreach (var floe in _sea.Floes) if (Sea.Gap(floe, tip) < -.25f)
                {
                    float force = MathF.Abs(speed); if (force < .5f && !pulls) break; _jam[i] = 70; Worn[i]++; if (Worn[i] >= 3 && Spare(i)) { Oars[i] = false; world.Say("snap", tip, -ahead, 1, Name, "oar"); } else world.Say("knock", tip, -ahead, .5f + force * .3f, Name, "oar");
                    _rigid.ApplyImpulse(Body, ahead * (-speed * .22f * mass)); _rigid.SetVelocity(Body, _rigid[Body].Velocity, _rigid[Body].AngularVelocity + new Vector3(0, -side * .16f * force, 0)); break;
                }
            }
            // Every blade leaves a ring where it goes in, water that it drags along, and a whirl with foam where it comes out.
            if (Spread > .85f && _jam[i] == 0 && Stroke > .001f)
            {
                float sweep = float.Lerp(-.31f, .26f, Math.Clamp(Stroke / Drive, 0, 1)); if (Pull < 0) sweep = -.05f - sweep; var blade = lockAt + right * (side * (Oar + .1f)) - ahead * (Oar * sweep); var on = new Vector2(blade.X, blade.Z);
                if (_dipped < Dip && Stroke >= Dip && Stroke < Drive) _sea.Water.Ripples!.Splash(on, .45f, .18f); else if (_dipped < Drive && Stroke >= Drive) _whirls.Add((on, 0)); else if (Stroke > Dip && Stroke < Drive && world.Tick % 4 == i) _sea.Water.Ripples!.Splash(on, .42f, .06f);
            }
            if (!pulls || _jam[i] > 0 || Stroke > Drive) continue; float push = MathF.Sin(Stroke / Drive * MathF.PI) * (Hard && Wind > .02f && Pull > 0 ? 1.75f : 1.0f) * Pull * (Pull < 0 ? .7f : 1); _rigid.ApplyForce(Body, ahead * (push * mass * .74f), state.CenterOfMass + right * (side * .5f));
        }
        // With the oars in, the men fend off with their hands and the looms, as long as there is ice beside them to push at.
        if (Spread < .3f && MathF.Abs(Pull) > .1f && speed * Pull < 1.5f && (Side_(1) || Side_(-1))) { _rigid.ApplyForce(Body, ahead * (mass * .52f * Pull)); if (world.Tick % 52 == 0) world.Say("shove", Out3(new(world.Tick % 104 == 0 ? 1.1f : -1.1f, .4f, -1)), -ahead, .5f, Name, "ice"); }
        bool Side_(int s) { foreach (float z in (ReadOnlySpan<float>)[-2.4f, 0, 2.4f]) { var at = Out3(new(s * 2.1f, 0, z)); foreach (var floe in _sea.Floes) if (Sea.Gap(floe, at) < .3f) return true; } return false; }
        // What was pulled out swings up and down a few times, and each time a ring runs out from it.
        for (int i = _whirls.Count - 1; i >= 0; i--) { var (at, age) = _whirls[i]; if (age % 9 == 0) _sea.Water.Ripples!.Splash(at, .55f, (age / 9 % 2 == 0 ? .30f : -.30f) * (1 - age / 54f)); if (age >= 45) _whirls.RemoveAt(i); else _whirls[i] = (at, age + 1); }
        for (int i = 0; i < 4; i++) Lay(i);
        _dipped = Stroke; _swung = Swung; Swung += (Steer - Swung) * .075f;
        // The steering oar works by the water that passes it, and by sculling when there is none.
        float bite = .55f + .55f * MathF.Min(2.6f, MathF.Abs(speed)); if (speed < -.2f) bite = -bite * .7f; var spin = state.AngularVelocity; float inertia = mass * (Long * Long + Wide * Wide) / 12; _rigid.ApplyTorque(Body, new(0, inertia * (-Steer * bite * .62f - spin.Y * 1.15f), 0));
        // The keel holds the line, the hull slows down by itself, and four backs keep her upright.
        float slip = Dot(state.Velocity, right); _rigid.ApplyForce(Body, right * (-slip * mass * .9f) + ahead * (-speed * MathF.Abs(speed) * mass * .055f)); var up = Rotate(Vector3.UnitY, turn); _rigid.ApplyTorque(Body, new Vector3(up.Z, 0, -up.X) * (-inertia * .9f));
        // They bail with their feet and their caps.
        if (Hull.Volume > 0) Hull.Pour(0, -.010f * World.Dt * (pulls && Hard ? .3f : pulls ? 1 : 2.4f));
        Vector3 Out3(Vector3 local) => state.Position + Rotate(local, turn);
    }

    /// <summary>Push off with the boat hook.</summary>
    public void Shove(Vector3 way, float speed) { var state = _rigid[Body]; _rigid.ApplyImpulse(Body, way * (speed * state.Mass)); }
    /// <summary>Something struck the hull from below or from the side.</summary>
    public void Slam(World world, Vector3 at, Vector3 way, float speed) { var state = _rigid[Body]; _rigid.ApplyImpulse(Body, way * (speed * state.Mass), at); Hull.Pour(0, .16f * speed); world.Say("slam", at, way, speed, Name, "hull"); }
    // The last oar of a side is pulled in before it breaks. Without it a boat would lie still for good.
    private bool Spare(int oar) { for (int i = 0; i < 4; i++) if (i != oar && Side(i) == Side(oar) && Oars[i] && Men[i]) return true; return false; }
    public int Rowing { get { int n = 0; for (int i = 0; i < 4; i++) if (Oars[i] && Men[i]) n++; return n; } }

    /// <summary>Whether ice lies where the blades would go, here or a few metres further on.</summary>
    public bool Tight(float early = 3)
    {
        for (int s = -1; s <= 1; s += 2) for (float z = 1.5f; z > -2.2f - early; z -= 1.2f) { var at = Out(new(s * 3.45f, 0, z)); foreach (var floe in _sea.Floes) if (Sea.Gap(floe, at) < .25f) return true; } return false;
    }

    /// <summary>Steer along the lead, as somebody who knows it.</summary>
    public (float Pull, float Steer, bool Ship) Pilot(Vector3 toward, float early = 3)
    {
        var way = toward - At; float turn = MathF.Atan2(way.X, -way.Z) - Yaw; turn -= MathF.Round(turn / MathF.Tau) * MathF.Tau; float spin = -_rigid[Body].AngularVelocity.Y;
        return (MathF.Abs(turn) > 1.2f ? .3f : 1, Math.Clamp(turn * 2.2f - spin * 1.4f, -1, 1), Tight(early));
    }
}
