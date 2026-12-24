using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Sizes of the ship, in meters. X points to the bow, Y up from the waterline and Z to starboard. Art/ship.py builds the same ship.</summary>
public static class Plan
{
    public const float Deck = 10, Hatch = 12.5f, Bridge = 28, Fore = 13.2f, Stern = -104, Stem = 104, Half = 16, House = -62;
    public const int Bays = 9, Rows = 12, Tiers = 5;
    public const float BoxLength = 12.19f, BoxHeight = 2.59f, BoxWidth = 2.44f;

    public static float Bay(int bay) => -49 + 14.2f * bay;
    public static float Row(int row) => (row - 5.5f) * 2.5f;
    /// <summary>The middle of the floor of a container.</summary>
    public static Vector3 Slot(int bay, int row, int tier) => new(Bay(bay), Hatch + .02f + tier * (BoxHeight + .02f), Row(row));

    /// <summary>A number between 0 and 1 that is the same in every run.</summary>
    public static float Chance(int a, int b)
    {
        uint h = (uint)a * 374761393u + (uint)b * 668265263u + 0x9E3779B9u;
        h = (h ^ h >> 13) * 1274126177u;
        h = (h ^ h >> 16) * 2246822519u;
        return ((h ^ h >> 15) & 0xFFFFFF) / 16777216f;
    }
}

/// <summary>Orders from the bridge: engine from -.3 to 1 and rudder from -1, hard to port, to 1.</summary>
public readonly record struct Orders(float Engine, float Rudder);

/// <summary>
/// The ship on the waves. It heaves and pitches with the water under its whole length, so short waves pass below it and
/// long ones lift it. Its roll swings slowly: waves from the side push again and again in the rhythm of that swing,
/// waves from ahead do not. Without way the rudder has no grip, and the sea turns the ship across.
/// </summary>
public struct Ship
{
    private const float Step = 1 / 60f;
    private const int Stations = 9;
    // Heave and pitch answer in about eight seconds, roll in thirteen.
    private const float Heave = .80f, HeaveDamp = .36f, Pitch = .84f, PitchDamp = .34f, Roll = .47f, RollDamp = .085f;

    /// <summary>The waterline amidships, on the map.</summary>
    public Vector2 Place;
    /// <summary>Angles in radians: heading from +X toward +Z, bow up, starboard down.</summary>
    public float Heading, BowUp, Heel, Height;
    public float Ahead, Aside, Turning, Lifting, Pitching, Rolling;
    /// <summary>What the machinery does now. It follows the orders slowly.</summary>
    public float Engine, Rudder;
    /// <summary>How deep the bow is under water, and how fast it went in.</summary>
    public float BowDepth, BowSpeed;
    /// <summary>Sideways push that a stack on deck feels, in g, with starboard positive.</summary>
    public float Push;

    public readonly Vector2 Way => new(Sea.Cos(Heading), Sea.Sin(Heading));
    public readonly Vector2 Beam => new(-Sea.Sin(Heading), Sea.Cos(Heading));

    public readonly JointPose Pose
    {
        get
        {
            // Half angles from the same sines on every host.
            static Quaternion About(Vector3 axis, float angle) => new(axis * Sea.Sin(angle / 2), Sea.Cos(angle / 2));
            var turn = About(Vector3.UnitY, -Heading) * About(Vector3.UnitZ, BowUp) * About(Vector3.UnitX, Heel);
            return new(new(Place.X, Height, Place.Y), Quaternion.Normalize(turn));
        }
    }

    public readonly Vector3 World(Vector3 local) => Vector3.Transform(local, Pose.Rotation) + Pose.Position;
    public readonly Vector3 Local(Vector3 world) => Vector3.Transform(world - Pose.Position, Quaternion.Conjugate(Pose.Rotation));

    /// <param name="sea">The waves at the end of this step.</param>
    /// <param name="list">Angle that flooding or lost cargo leans the ship to.</param>
    /// <param name="grip">How well the rudder works, 0 to 1.</param>
    public void Advance(Orders orders, in SeaState sea, float list, float grip)
    {
        Engine += Math.Clamp(orders.Engine - Engine, -.25f * Step, .16f * Step);
        Rudder += Math.Clamp(orders.Rudder - Rudder, -.55f * Step, .55f * Step);

        // The water along the hull: its mean height, its rise from stern to bow, and its lean from side to side.
        float mean = 0, rise = 0, lean = 0, weight = 0, length = 0, bow = 0;
        Vector2 way = Way, beam = Beam;
        for (int i = 0; i < Stations; i++)
        {
            float x = -88 + 22 * i, w = i is 0 or Stations - 1 ? .6f : 1;
            float port = Sea.Height(Place + way * x - beam * 13, sea), starboard = Sea.Height(Place + way * x + beam * 13, sea);
            float here = (port + starboard) / 2;
            mean += here * w;
            weight += w;
            rise += here * x * w;
            length += x * x * w;
            lean += (port - starboard) / 26 * w;
            if (i == Stations - 1) bow = here;
        }
        (mean, rise, lean) = (mean / weight, rise / length, lean / weight);

        Lifting += (Heave * Heave * (mean - Height) - 2 * HeaveDamp * Heave * Lifting) * Step;
        Height += Lifting * Step;
        float before = BowDepth;
        // A bow that digs in is pushed out again by more water than a small slope would move.
        float dig = MathF.Max(0, BowDepth - 8) * .0072f;
        Pitching += (Pitch * Pitch * (rise * 1.08f + dig - BowUp) - 2 * PitchDamp * Pitch * Pitching) * Step;
        BowUp += Pitching * Step;

        float swing = Rolling;
        // Turning leans the ship outward, and big angles right it harder.
        float upright = lean * .92f + list - Turning * Ahead * .045f;
        Rolling += (Roll * Roll * (upright - Heel - 1.1f * Heel * Heel * Heel) - 2 * RollDamp * Roll * Rolling * (1 + 3 * MathF.Abs(Heel))) * Step;
        Heel += Rolling * Step;
        swing = (Rolling - swing) / Step;
        Push = Sea.Sin(Heel) - swing * 14 / Sea.Gravity;

        BowDepth = bow - (Height + BowUp * 88);
        BowSpeed = (BowDepth - before) / Step;

        // Way through the water. Climbing a wave costs speed, and so does every meter of bow under green water.
        float want = 15.2f * Engine;
        float drag = MathF.Max(0, BowDepth - 8) * .05f + .05f * MathF.Abs(Heel);
        Ahead += ((want - Ahead) * .034f - Sea.Gravity * rise * .22f - drag * MathF.Max(Ahead, 0) * .05f) * Step;
        Ahead = MathF.Max(Ahead, -2);

        // The rudder turns the ship by the water that runs past it. The sea turns it across the waves.
        float flow = Math.Clamp(Ahead / 11, 0, 1.25f);
        float across = -beam.X * way.X;
        // The screw pushes water over the rudder, so she also answers at low speed when the engine works.
        float bite = MathF.Max(flow * flow, .62f * MathF.Max(Engine, 0));
        float rate = Rudder * grip * bite * .0400f + sea.Strength * ((.020f - .008f * flow) * across - .030f * lean);
        Turning += (rate - Turning) * .22f * Step;
        Heading += Turning * Step;
        if (Heading > Sea.Turn / 2) Heading -= Sea.Turn;
        if (Heading < -Sea.Turn / 2) Heading += Sea.Turn;

        // Wind and waves drive the ship sideways when they come from there.
        float drift = -beam.X * 1.9f * sea.Strength - Turning * 30;
        Aside += (drift - Aside) * .08f * Step;
        Place += (way * Ahead + beam * Aside) * Step;
    }
}
