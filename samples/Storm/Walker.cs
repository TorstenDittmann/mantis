using System.Numerics;

namespace MantisProject;

/// <summary>The parts of the ship. Each one has floors of its own, and doors lead from one to the next.</summary>
public enum Area : byte { Bridge, Deck, Hold }

/// <summary>The captain, in the ship's own meters. Yaw 0 looks to the bow and grows to starboard.</summary>
public struct Walker
{
    public const float Eyes = 1.72f, Radius = .3f;
    private const float Step = 1 / 60f;
    public Vector3 Feet;
    /// <summary>The height of the eyes over the feet. It follows a stair smoothly.</summary>
    public float Rise;
    public Vector2 Speed;
    public float Yaw, Pitch;
    /// <summary>Meters walked, for steps.</summary>
    public float Stride;
    /// <summary>Seconds until the captain stands again after a fall.</summary>
    public float Down;
    public Area Area;
    public bool Holding;
    /// <summary>How far the knees have bent to brace against a wave.</summary>
    public float Brace;
    /// <summary>Where the captain expects to stop when reaching for a handhold.</summary>
    public Vector3? Stance;

    public readonly bool OnDeck => Area == Area.Deck;
    public readonly Vector2 Ahead => new(Sea.Cos(Yaw), Sea.Sin(Yaw));
    /// <summary>The eyes sink when the captain falls.</summary>
    public readonly Vector3 Eye => Feet + new Vector3(0, Eyes + Rise - 1.15f * Sea.Smooth(0, .5f, Down), 0);

    /// <param name="move">Steps to the right and ahead, up to 1.</param>
    /// <param name="slope">How the ship tips the captain along X and Z, in g.</param>
    /// <param name="water">Meters of water around the legs.</param>
    /// <param name="moving">What stands in the way just now.</param>
    public void Walk(Vector2 move, bool run, bool hold, Vector2 slope, float water, ReadOnlySpan<Block> moving)
    {
        Holding = hold && Down <= 0 && Route.Grip(this) is not null;
        Brace = Math.Clamp(Brace + (Holding ? 4 : -3) * Step, 0, 1);
        Down = MathF.Max(0, Down - Step);
        if (move.LengthSquared() > 1) move = Vector2.Normalize(move);
        if (Down > .25f || Holding) move = default;
        Vector2 ahead = Ahead, right = new(-ahead.Y, ahead.X);
        var want = (ahead * move.Y + right * move.X) * ((run ? 5.4f : 3.2f) * (1 - .34f * Math.Clamp(water, 0, 1.2f)));
        // Wet steel gives way when the deck leans. Down on the deck a person slides.
        var slip = new Vector2(Slide(slope.X), Slide(slope.Y));
        if (!Holding) want += slip * (Down > 0 ? 9 : Area == Area.Deck ? 4 : 2);
        const float braking = 9;
        Speed += (want - Speed) * (Down > 0 ? 2.2f : braking) * Step;
        var from = Feet;
        Feet = Route.Move(Area, Feet, new Vector2(Feet.X, Feet.Z) + Speed * Step, moving);
        Speed = new Vector2(Feet.X - from.X, Feet.Z - from.Z) / Step;
        // With movement released the remaining steps form a geometric series.
        // Pick one handhold before the hand enters view, even on a running stop.
        if (Brace < .4f)
            Stance = Holding ? Feet + new Vector3(Speed.X, 0, Speed.Y) * (1 / braking - Step) : null;
        if (Down <= 0) Stride += Route.Far(Feet, from);
        Rise = (Rise - (Feet.Y - from.Y)) * .86f;

        static float Slide(float g) => MathF.Abs(g) < .10f ? 0 : g - (g < 0 ? -.10f : .10f);
    }

    /// <summary>Something knocks the captain over and carries them along.</summary>
    public void Fall(Vector2 push)
    {
        Down = 2.1f;
        Holding = false;
        Speed = push;
    }

    /// <summary>Puts the captain behind a door.</summary>
    public void Enter(Area area, Vector3 feet, float yaw)
    {
        (Area, Feet, Speed, Down, Rise, Brace, Holding) = (area, feet, default, 0, 0, 0, false);
        Stance = null;
        (Yaw, Pitch) = (yaw, 0);
    }
}
