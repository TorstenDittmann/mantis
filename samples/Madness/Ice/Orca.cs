using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// An orca. It swims in the water of <see cref="Sea"/>, circles, comes up to breathe, looks over the ice, strikes a floe or a boat from below and
/// takes hold of whoever leans out too far. Creatures makes its body, see <see cref="Figure"/>.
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
    /// <summary>The beat of the tail in turns, and how far the jaws are open.</summary>
    public float Beat { get; private set; }
    public float Jaw { get; private set; }
    public override float Tall => 1.6f; public override float Girth => 1.5f;
    public new Vector3 Head => Feet + Direction(Yaw, Pitch) * (Long * .42f);

    public enum Aim { Circle, Shadow, Look, Strike, Bite, Dive, Gone }
    public Aim Now { get; private set; }
    public int Age { get; private set; }
    public bool Biting => Now == Aim.Bite && _held;
    /// <summary>Whom the bite holds, as the number of an oar.</summary>
    public int Prey { get; private set; } = -1;
    private Whaleboat? _boat; private Floe? _floe; private Vector3 _around = at; private float _wide = 16, _pace = 3.4f, _angle, _surge; private bool _held; private float _go; private Vector3 _last = at; private float _pitch0, _roll0, _yaw0; private int _blown;

    // ---- What the chapter says

    public Orca Circle(Vector3 around, float wide, float pace = 3.6f) { (_around, _wide, _pace) = (around, wide, pace); Begin(Aim.Circle); _angle = MathF.Atan2(Feet.X - around.X, Feet.Z - around.Z); return this; }
    /// <summary>Swim beside a boat, just out of reach, with the fin above the water.</summary>
    public Orca Shadow(Whaleboat boat, float beside) { (_boat, _wide) = (boat, beside); Begin(Aim.Shadow); return this; }
    /// <summary>Break a floe from below, or hit the keel of a boat.</summary>
    public Orca Strike(Floe floe) { (_floe, _boat) = (floe, null); Begin(Aim.Strike); return this; }
    public Orca Strike(Whaleboat boat) { (_boat, _floe) = (boat, null); Begin(Aim.Strike); return this; }
    /// <summary>Come up beside a boat and take the man at an oar.</summary>
    public Orca Bite(Whaleboat boat, int oar) { (_boat, Prey, _held) = (boat, oar, false); Begin(Aim.Bite); return this; }
    /// <summary>Come up beside a boat without a sound, stand in the water, look at the man at an oar, and go. Whoever strikes it now has it at the oar.</summary>
    public Orca Peer(Whaleboat boat, int oar) { (_boat, Prey, _held) = (boat, oar, false); Begin(Aim.Look); return this; }
    /// <summary>It stands beside the boat and looks.</summary>
    public bool Looking => Now == Aim.Look && _held;
    public Vector3 Eye => Feet + Direction(Yaw, Pitch) * (Long * .33f);
    public Orca Leave() { Begin(Aim.Gone); return this; }
    private void Begin(Aim aim) { if (Now != aim) Age = 0; Now = aim; }
    public float Near(Vector3 at) => MathF.Min(Length(at - Head), Length(at - Feet));

    public override void Tick(World world)
    {
        base.Tick(world); (_last, _pitch0, _roll0, _yaw0) = (Feet, Pitch, Roll, Yaw); Age++; Beat += World.Dt * (.35f + _go * .16f); if (Beat > 1) Beat -= 1; float jaw = 0;
        switch (Now)
        {
            case Aim.Circle:
                // Round and round, and up for a breath every few seconds.
                _angle += _pace / _wide * World.Dt; var (s, c) = SinCos(_angle); float up = Breath(7.5f); Swim(world, _around + new Vector3(s * _wide, -1.9f + 1.75f * up, c * _wide), _pace); break;
            case Aim.Shadow when _boat != null:
                float rise = Breath(6); Swim(world, _boat.Out(new(_wide, 0, -4 + 2 * MathF.Sin(Age * .01f))) with { Y = -1.7f + 1.5f * rise }, MathF.Max(3, _boat.Speed + 2)); break;
            case Aim.Strike:
                var target = _floe is { Gone: false } f ? f.At : _boat?.At ?? Feet; float flat = Flat(target);
                if (_surge == 0 && (flat > 3 || Feet.Y > -4)) { Swim(world, target with { Y = -5.5f }, 6.5f); if (Age > 600) Dive(); break; }
                // Straight up from the dark.
                _surge += World.Dt; Pitch += (1.25f - Pitch) * .12f; Feet += new Vector3(0, 7.5f * World.Dt, 0); if (Feet.Y < -1.9f) break;
                if (_floe is { Gone: false } floe) sea.Break(world, floe, target, Yaw, 1.6f); else _boat?.Slam(world, _boat.Out(new(.5f, -.2f, -1.6f)), Vector3.Normalize(new(.35f, 1, 0)), 1.5f);
                world.Say("breach", Feet, Vector3.UnitY, 1.5f, Id); Dive(); break;
            case Aim.Look when _boat != null:
                int at = Whaleboat.Side(Prey); float along = Whaleboat.Thwarts[Prey] - 1.7f;
                if (!_held) { var below = _boat.Out(new(at * 2.3f, 0, along)) with { Y = -4.6f }; Swim(world, below, 6.5f); if (Length(Feet - below) < 1.3f || Age > 420) { _held = true; Age = 0; } break; }
                // It rises upright with its side to the boat, so that one eye is on the man. Then it sinks as it came.
                float up_ = South.Smooth(0, 90, Age) * South.Smooth(390, 300, Age); var toward = _boat.At - Feet; double side_ = Math.Atan2(toward.X, -toward.Z) + at * 1.25 - Yaw; side_ -= Math.Round(side_ / Math.Tau) * Math.Tau; Yaw += (float)side_ * .06f; Pitch += (1.38f - Pitch) * .08f; Roll *= .94f; var spot = _boat.Out(new(at * (2.15f + .15f * SinCos(Age * .03f).Sin), 0, along)) with { Y = -4.8f + 2.95f * up_ }; Feet += (spot - Feet) * .10f; Speed = 0;
                if (Age is > 40 and < 330 && Age % 9 == 0) sea.Water.Ripples!.Splash(new(Feet.X, Feet.Z), .9f, .05f); if (Age == 70) world.Say("blow", Head, Vector3.UnitY, .35f, Id); if (Age > 400) { _held = false; Leave(); } break;
            case Aim.Bite when _boat != null:
                int side = Whaleboat.Side(Prey); var seat = _boat.Out(new(side * 2.0f, .1f, Whaleboat.Thwarts[Prey]));
                if (!_held) { Swim(world, _boat.Out(new(side * 3.2f, -1.4f, Whaleboat.Thwarts[Prey])), 6.5f); if (Length(Feet - _boat.Out(new(side * 3.2f, -1.4f, Whaleboat.Thwarts[Prey]))) < 1.6f) { _held = true; Age = 0; world.Say("breach", seat, Vector3.UnitY, 1, Id, "bite"); } else if (Age > 720) Dive(); break; }
                // Its head stands over the rim for as long as the man can hold on.
                jaw = Age < 30 ? 1 : .55f; var inward = _boat.At - seat; Yaw = MathF.Atan2(inward.X, -inward.Z); Pitch += (.85f - Pitch) * .2f; var (fy, _) = SinCos(Age * .35f); Feet += (seat + Rotate(new Vector3(side * 1.7f, -1.9f + .08f * fy, 0), _boat.Turn) - Feet) * .22f;
                if (Age % 40 == 5) { world.Say("claw", Head, inward, .8f, Id, "boat"); _boat.Hull.Pour(0, .035f); }
                if (Age > 270) { _boat.Men[Prey] = false; world.Say("taken", Head, -inward, 1, Id, $"sailor-{Prey}"); Dive(); }
                break;
            case Aim.Dive: Swim(world, Feet + Direction(Yaw, -.6) * 8, 6); if (Age > 330) Circle(_around, 24); break;
            case Aim.Gone: Swim(world, Feet + Direction(Yaw, -.25) * 9, 7.5f); if (Age > 420) world.Beings.Remove(this); break;
        }
        Jaw += (jaw - Jaw) * .18f;
        // Breath stands over the water like smoke.
        if (_blown > 0) _blown--; else if (Feet.Y > -.55f && Now is Aim.Circle or Aim.Shadow && Feet.Y > -.55f) { _blown = 260; world.Say("blow", Feet + Direction(Yaw, 0) * 2.4f, Vector3.UnitY, 1, Id); }
        float Breath(float every) { var (wave, _) = SinCos(Age / 60f / every * MathF.Tau + Id.Length + Id[^1]); return South.Smooth(.35f, .95f, wave); }
    }
    private void Dive() { (_surge, _held) = (0, false); Begin(Aim.Dive); }
    private float Flat(Vector3 to) { float x = to.X - Feet.X, z = to.Z - Feet.Z; return MathF.Sqrt(x * x + z * z); }

    private void Swim(World world, Vector3 to, float pace)
    {
        var way = to - Feet; float far = Length(way); if (far < .05f) return; double yaw = Math.Atan2(way.X, -way.Z) - Yaw; yaw -= Math.Round(yaw / Math.Tau) * Math.Tau; float turn = (float)Math.Clamp(yaw * 2.4, -1.5, 1.5) * World.Dt; Yaw += turn; Roll += (Math.Clamp(-turn * 60 * .4f, -.6f, .6f) - Roll) * .06f;
        float pitch = MathF.Atan2(way.Y, MathF.Max(3, Flat(to))); Pitch += (Math.Clamp(pitch, -.9f, .5f) - Pitch) * .06f; _go += (MathF.Min(pace, .5f + far * 1.4f) - _go) * .05f; Speed = _go; var ahead = Direction(Yaw, 0); var next = Feet + ahead * (_go * World.Dt); next.Y += Math.Clamp(way.Y, -1, 1) * MathF.Min(3, _go) * .55f * World.Dt;
        // It keeps below ice and above the ground.
        if (sea.Under(next, 1.5f) != null) next.Y = MathF.Min(next.Y, -2.6f); if (world.Level.Ground is { } ground) next.Y = MathF.Max(next.Y, ground.Height(next.X, next.Z) + 1.1f); Feet = next;
        if (Feet.Y > -1.3f && world.Tick % 5 == 0) sea.Water.Ripples!.Splash(new(Feet.X, Feet.Z), 1.2f, .10f);
    }
    protected override Vector3 Settle(World world, Vector3 at) => at;
    protected override void Hunt(World world) { }

    public override float Hurt(World world, in Hit hit)
    {
        world.Say("hurt", hit.At, hit.Way, hit.Harm, Id, hit.Kind); if (Now is Aim.Bite) { _boat!.Hull.Pour(0, .02f); Dive(); } else if (Now is Aim.Look) Bite(_boat!, Prey); else if (hit.Harm > .9f) Dive(); return hit.Harm;
    }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        float b = sight.Blend; float L(float from, float to) => from + (to - from) * b; var pose = Matrix4x4.CreateRotationZ(L(_roll0, Roll)) * Matrix4x4.CreateRotationX(L(_pitch0, Pitch)) * Matrix4x4.CreateRotationY(-L(_yaw0, Yaw)) * Matrix4x4.CreateTranslation(Vector3.Lerp(_last, Feet, b)); Wash?.Invoke(scene, this, pose, sight); if (Figure != null) { Figure(scene, this, pose); return; }
        Vector4 black = new(.012f, .013f, .016f, 1), white = new(.75f, .77f, .78f, 1);
        scene.Batches.Add(new(Ball, [new(Matrix4x4.CreateScale(.85f, .95f, 3.7f) * pose, black), new(Matrix4x4.CreateScale(.62f, .6f, 2.4f) * Matrix4x4.CreateTranslation(0, -.38f, -.6f) * pose, white), new(Matrix4x4.CreateScale(.09f, 1.05f, .45f) * Matrix4x4.CreateRotationX(.35f) * Matrix4x4.CreateTranslation(0, 1.35f, .3f) * pose, black),
            new(Matrix4x4.CreateScale(1.2f, .09f, .4f) * Matrix4x4.CreateTranslation(0, .15f * MathF.Sin(Beat * MathF.Tau), 3.7f) * pose, black), new(Matrix4x4.CreateScale(.12f, .16f, .34f) * Matrix4x4.CreateTranslation(.70f, .28f, -2.1f) * pose, white), new(Matrix4x4.CreateScale(.12f, .16f, .34f) * Matrix4x4.CreateTranslation(-.70f, .28f, -2.1f) * pose, white)]) { Id = Id });
    }
    private static readonly Mesh Ball = Geometry.Hull(ConvexHull.Ellipsoid(Vector3.One), new PbrMaterial(Vector4.One, 0, .25f));
}
