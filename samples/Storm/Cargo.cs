using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Where a container is: on its stack, sliding over the deck, in the water, or gone.</summary>
public enum Hold : byte { None, Stowed, Loose, Afloat, Sunk }

/// <summary>One container of 12 meters. Loose ones are in the ship's own meters and floating ones on the map.</summary>
public struct Box
{
    public Hold Hold;
    /// <summary>Its body while it is loose.</summary>
    public int Body;
    public Vector3 At, Speed;
    public Quaternion Turn;
    /// <summary>Seconds since it broke loose or fell into the water. Its speed is that on deck, and later that on the map.</summary>
    public float Age;
    /// <summary>The ship has already hit it.</summary>
    public bool Struck;
}

/// <summary>Something that hit something, for sounds and spray. Places are on the map.</summary>
public readonly record struct Blow(Vector3 At, float Size, BlowKind Kind);
public enum BlowKind : byte { Snap, Bang, Splash, Hull, Wave }

/// <summary>
/// The containers on deck. Lashings wear while the ship throws its stacks from side to side, and a stack whose lashings
/// give way sheds its top containers. They tumble over the deck as rigid bodies in the ship's own frame, where gravity
/// leans and swings, until they go over the side and float.
/// </summary>
public sealed class Cargo
{
    public const int Slots = Plan.Bays * Plan.Rows * Plan.Tiers, MaxLoose = 20, Wrecked = 32;
    private const float Step = 1 / 60f, Hold0 = .30f;
    private static readonly Vector3 HalfBox = new(Plan.BoxLength / 2, Plan.BoxHeight / 2, Plan.BoxWidth / 2);

    /// <summary>All containers by slot, and after them the lost cargo of another ship.</summary>
    public Box[] Boxes { get; } = new Box[Slots + Wrecked];
    /// <summary>What is left of the lashings of each stack, from 1 to 0.</summary>
    public float[] Lashing { get; } = new float[Plan.Bays * Plan.Rows];
    public int Loaded { get; private set; }
    public int Aboard { get; private set; }
    public int Loose { get; private set; }
    public List<Blow> Blows { get; } = [];

    private RigidWorld _world = null!;
    private readonly int[] _stowed = new int[Slots];
    private readonly Vector3[] _before = new Vector3[Slots];

    public static int Slot(int bay, int row, int tier) => (bay * Plan.Rows + row) * Plan.Tiers + tier;
    public static (int Bay, int Row, int Tier) Where(int slot) => (slot / (Plan.Rows * Plan.Tiers), slot / Plan.Tiers % Plan.Rows, slot % Plan.Tiers);

    /// <summary>How many containers a stack starts with. They step down toward the bow, so that the bridge sees it.</summary>
    public static int Height(int bay, int row)
    {
        if (bay == 8 && row is 0 or Plan.Rows - 1) return 0;
        return 5 - bay / 3 - bay / 6 * (bay - 6) / 2 - (Plan.Chance(bay, row + 40) > .7f ? 1 : 0);
    }

    public void Load()
    {
        Array.Clear(Boxes);
        // The storm has worked on the lashings since the last port.
        for (int i = 0; i < Lashing.Length; i++)
        {
            int bay = i / Plan.Rows, side = i % Plan.Rows * 2 / Plan.Rows;
            // A few of them, first close to the door and then farther ahead, need a hand right away.
            bool slack = (bay, side) is (0, 1) or (1, 1) or (3, 1) or (4, 0) or (6, 0) or (2, 0);
            Lashing[i] = (slack ? .34f : .64f) + (slack ? .22f : .36f) * Plan.Chance(i, 72);
        }
        Loaded = 0;
        for (int b = 0; b < Plan.Bays; b++)
            for (int r = 0; r < Plan.Rows; r++)
                for (int t = 0; t < Height(b, r); t++, Loaded++)
                    Boxes[Slot(b, r, t)] = new() { Hold = Hold.Stowed, At = Middle(b, r, t), Turn = Quaternion.Identity };
        (Aboard, Loose) = (Loaded, 0);
        Scatter();
        Build();
    }

    private static Vector3 Middle(int bay, int row, int tier) => Plan.Slot(bay, row, tier) + new Vector3(0, HalfBox.Y, 0);

    /// <summary>The wreck field: containers across the route, with a winding way between them.</summary>
    private void Scatter()
    {
        for (int i = 0, k = 0; i < Wrecked; k++)
        {
            float x = 960 + 440 * Plan.Chance(k, 501), z = -260 + 760 * Plan.Chance(k, 502);
            if (MathF.Abs(z - Harbour.Route(x)) < 70) continue;
            // A few lie close to the way, so that the wheel is needed.
            if (i < 14 && MathF.Abs(z - Harbour.Route(x)) > 130) continue;
            float turn = Sea.Turn * Plan.Chance(k, 503);
            Boxes[Slots + i++] = new() { Hold = Hold.Afloat, At = new(x, 0, z), Turn = Tilt(turn, .2f * (Plan.Chance(k, 504) - .5f), .3f * (Plan.Chance(k, 505) - .5f)), Age = -10000 };
        }
    }

    private static Quaternion Tilt(float yaw, float a, float b)
    {
        static Quaternion About(Vector3 axis, float angle) => new(axis * Sea.Sin(angle / 2), Sea.Cos(angle / 2));
        return Quaternion.Normalize(About(Vector3.UnitY, yaw) * About(Vector3.UnitX, a) * About(Vector3.UnitZ, b));
    }

    /// <summary>The deck, the hatches, the house and every stowed container as bodies.</summary>
    private void Build()
    {
        _world = new RigidWorld { Substeps = 3, MaxPushVelocity = 4, AngularDamping = .15f };
        void Fixed(Vector3 half, Vector3 at) => _world.Add(RigidMotion.Static, [RigidShape.Box(half)], at, friction: .32f);
        Fixed(new(104, 1, 16), new(0, Plan.Deck - 1, 0));
        for (int b = 0; b < Plan.Bays; b++) Fixed(new(6.55f, 1.25f, b < 8 ? 12.5f : 10), new(Plan.Bay(b), Plan.Hatch - 1.25f, 0));
        Fixed(new(7, 12, 13), new(-69, 22, 0));
        Fixed(new(13.5f, 2.6f, 14), new(91, Plan.Deck + 1.4f, 0));
        for (int i = 0; i < Slots; i++)
        {
            _stowed[i] = -1;
            if (Boxes[i].Hold == Hold.Stowed) _stowed[i] = _world.Add(RigidMotion.Static, [RigidShape.Box(HalfBox)], Boxes[i].At, friction: .3f);
            if (Boxes[i].Hold == Hold.Loose) Boxes[i].Hold = Hold.Sunk;
        }
        Loose = 0;
    }

    /// <param name="gale">Wind of the waterspouts around each bay, from 0 to 1 and beyond.</param>
    /// <param name="green">Water that runs over the bow with this force.</param>
    public void Advance(in Ship ship, in Ship before, in SeaState sea, ReadOnlySpan<float> gale, float green)
    {
        Blows.Clear();
        var pose = ship.Pose;
        float push = MathF.Abs(ship.Push);
        for (int b = 0; b < Plan.Bays; b++)
            for (int r = 0; r < Plan.Rows; r++)
            {
                int stack = b * Plan.Rows + r, top = Top(b, r);
                if (top < 0) continue;
                // Tall stacks and the outer rows carry the most. No two lashings are alike.
                float load = push * (.82f + .06f * top + (r is 0 or Plan.Rows - 1 ? .10f : 0)) + .55f * gale[b] + (b >= 7 ? green * .5f : 0);
                float wear = MathF.Max(0, load - Hold0) * (.20f + .75f * Plan.Chance(stack, 71));
                Lashing[stack] -= wear * Step;
                if (Lashing[stack] <= 0) Part(ship, b, r, top);
            }
        if (Loose > 0) Tumble(ship, before, pose, sea);
        Float(ship, pose, sea);
    }

    /// <summary>The weakest lashing that the walk on one side of a bay reaches, or 1 where nothing is left to hold.</summary>
    public float Weakest(int bay, int side)
    {
        float least = 1;
        for (int r = 0; r < Plan.Rows / 2; r++)
            if (Top(bay, side < 0 ? r : Plan.Rows - 1 - r) >= 0) least = MathF.Min(least, Lashing[bay * Plan.Rows + (side < 0 ? r : Plan.Rows - 1 - r)]);
        return least;
    }

    /// <summary>Somebody makes the lashings on one side of a bay fast again.</summary>
    public void Fasten(int bay, int side)
    {
        for (int r = 0; r < Plan.Rows / 2; r++) Lashing[bay * Plan.Rows + (side < 0 ? r : Plan.Rows - 1 - r)] = 1;
    }

    /// <summary>Fire eats the lashings of the outer stacks.</summary>
    public void Burn(int bay, int side)
    {
        for (int r = 0; r < 2; r++) Lashing[bay * Plan.Rows + (side < 0 ? r : Plan.Rows - 1 - r)] = 0;
    }

    public int Top(int bay, int row)
    {
        for (int t = Plan.Tiers - 1; t >= 0; t--)
            if (Boxes[Slot(bay, row, t)].Hold == Hold.Stowed) return t;
        return -1;
    }

    /// <summary>A stack loses its top one or two containers, and its fall wears the lashings beside it.</summary>
    private void Part(in Ship ship, int bay, int row, int top)
    {
        int stack = bay * Plan.Rows + row, side = ship.Push < 0 ? -1 : 1;
        Lashing[stack] = .55f;
        for (int t = top, n = 0; t >= 0 && n < (Plan.Chance(stack, top) > .5f ? 2 : 1); t--, n++)
        {
            int slot = Slot(bay, row, t);
            ref var box = ref Boxes[slot];
            _world.SetEnabled(_stowed[slot], false);
            Aboard--;
            if (Loose >= MaxLoose)
            {
                box.Hold = Hold.Sunk;
                continue;
            }
            box.Hold = Hold.Loose;
            box.Age = 0;
            box.Body = _world.Add(RigidMotion.Dynamic, [RigidShape.Box(HalfBox * .985f, density: .3f)], box.At + new Vector3(0, .05f, 0), friction: .22f, restitution: .05f);
            _world.SetVelocity(box.Body, new(1.2f * (Plan.Chance(slot, 3) - .5f), 1.4f + n * .3f, side * (2.6f + 1.5f * Plan.Chance(slot, 4))), new(side * .5f, .5f * (Plan.Chance(slot, 5) - .5f), 0));
            _before[slot] = default;
            Loose++;
        }
        Blows.Add(new(ship.World(Middle(bay, row, top)), 1, BlowKind.Snap));
        int next = row + side;
        if (next is >= 0 and < Plan.Rows) Lashing[bay * Plan.Rows + next] -= .30f;
    }

    private void Tumble(in Ship ship, in Ship before, JointPose pose, in SeaState sea)
    {
        // Gravity in the frame of the ship, with the swing of the roll and the rise and fall of the deck.
        float fall = Sea.Gravity + (ship.Lifting - before.Lifting) / Step;
        var down = Vector3.Transform(new Vector3(0, -fall, 0), Quaternion.Conjugate(pose.Rotation));
        down.Z += (ship.Push - Sea.Sin(ship.Heel)) * Sea.Gravity;
        _world.Gravity = down;
        _world.Step(Step);
        for (int i = 0; i < Slots; i++)
        {
            ref var box = ref Boxes[i];
            if (box.Hold != Hold.Loose) continue;
            var body = _world[box.Body];
            box.Age += Step;
            box.At = body.Position;
            box.Turn = body.Orientation;
            var jolt = body.Velocity - _before[i];
            if (jolt.LengthSquared() > 7 && box.Age > .1f) Blows.Add(new(ship.World(box.At), Math.Clamp(jolt.Length() / 9, .2f, 1), BlowKind.Bang));
            _before[i] = box.Speed = body.Velocity;
            // The sea takes what has come to rest on the walk.
            if (box.Age > 4 && body.Velocity.LengthSquared() < 1 && (int)(box.Age / 1.5f) != (int)((box.Age - Step) / 1.5f))
                _world.SetVelocity(box.Body, new(0, 2.4f, MathF.Sign(box.At.Z) * 4.5f), new(MathF.Sign(box.At.Z) * .8f, 0, 0));
            var at = ship.World(box.At);
            bool outside = MathF.Abs(box.At.Z) > Plan.Half + .3f || box.At.X is < Plan.Stern or > Plan.Stem;
            if (outside && at.Y < Sea.Height(new(at.X, at.Z), sea) + .6f || box.At.Y < -30)
            {
                Remove(ref box);
                box.Hold = Hold.Afloat;
                box.Turn = Quaternion.Normalize(pose.Rotation * box.Turn);
                box.Speed = Vector3.Transform(body.Velocity, pose.Rotation) + new Vector3(ship.Way.X, 0, ship.Way.Y) * ship.Ahead;
                box.At = at;
                box.Age = 0;
                Blows.Add(new(at, 1, BlowKind.Splash));
            }
            else if (box.Age > 25)
            {
                // It stays where it is, wedged between the others.
                Remove(ref box);
                box.Hold = Hold.Sunk;
            }
        }
    }

    private void Remove(ref Box box)
    {
        _world.SetEnabled(box.Body, false);
        Loose--;
    }

    /// <summary>Containers float for a minute or so, low in the water, and turn with it.</summary>
    private void Float(in Ship ship, JointPose pose, in SeaState sea)
    {
        for (int i = 0; i < Boxes.Length; i++)
        {
            ref var box = ref Boxes[i];
            if (box.Hold != Hold.Afloat) continue;
            // Far away nobody sees or hits it.
            if (MathF.Abs(box.At.X - ship.Place.X) > 900) continue;
            box.Age += Step;
            box.At.X += box.Speed.X * Step;
            box.At.Z += box.Speed.Z * Step;
            box.Speed.X -= box.Speed.X * .5f * Step;
            box.Speed.Z -= box.Speed.Z * .5f * Step;
            Vector2 at = new(box.At.X, box.At.Z);
            float water = Sea.Height(at, sea), sink = MathF.Max(0, box.Age - 45 - 60 * Plan.Chance(i, 9)) * .12f;
            if (sink > 5)
            {
                box.Hold = Hold.Sunk;
                continue;
            }
            float want = water - .55f - sink;
            // Under water it is pushed up, above it falls.
            box.Speed.Y += (Math.Clamp((want - box.At.Y) * 5, -Sea.Gravity, 14) - box.Speed.Y * 1.6f) * Step;
            box.At.Y += box.Speed.Y * Step;
            const float Reach = 4;
            Vector3 up = Vector3.Normalize(new((water - Sea.Height(at + new Vector2(Reach, 0), sea)) / Reach, 1, (water - Sea.Height(at + new Vector2(0, Reach), sea)) / Reach));
            var own = Vector3.Transform(Vector3.UnitY, box.Turn);
            if (own.Y < 0) own = -own;
            var lean = Vector3.Cross(own, up);
            var turn = new Quaternion(lean * (.5f * 1.4f * Step), 1) * new Quaternion(0, .5f * .12f * (Plan.Chance(i, 12) - .5f) * Step, 0, 1);
            box.Turn = Quaternion.Normalize(turn * box.Turn);
            Collide(ref box, ship, i);
        }
    }

    private void Collide(ref Box box, in Ship ship, int i)
    {
        var local = ship.Local(box.At);
        if (local.X is < -106 or > 106) return;
        float half = Side(local.X) + 1.4f;
        if (MathF.Abs(local.Z) > half) return;
        int side = local.Z < 0 ? -1 : 1;
        if (!box.Struck && (i >= Slots || box.Age > 6) && ship.Ahead > 2)
        {
            box.Struck = true;
            Blows.Add(new(box.At, 1, BlowKind.Hull));
        }
        // The hull shoves it aside.
        var beam = ship.Beam * side;
        box.At += new Vector3(beam.X, 0, beam.Y) * ((half - MathF.Abs(local.Z)) * .2f);
        box.Speed.X += beam.X * 6 * Step + ship.Way.X * Step;
        box.Speed.Z += beam.Y * 6 * Step + ship.Way.Y * Step;
    }

    /// <summary>Half of the width of the hull at the waterline.</summary>
    public static float Side(float x)
    {
        float bow = Math.Clamp((x - 44) / 56, 0, 1), aft = Math.Clamp((-62 - x) / 42, 0, 1);
        return Plan.Half * (1 - bow * bow) * (1 - .35f * aft);
    }

    public Cargo Copy()
    {
        var copy = new Cargo();
        copy.Take(this);
        return copy;
    }

    /// <summary>Go back to a saved state. Containers that were tumbling then are lost.</summary>
    public void Take(Cargo from)
    {
        from.Boxes.CopyTo(Boxes, 0);
        from.Lashing.CopyTo(Lashing, 0);
        (Loaded, Aboard) = (from.Loaded, from.Aboard);
        Blows.Clear();
        Build();
    }
}
