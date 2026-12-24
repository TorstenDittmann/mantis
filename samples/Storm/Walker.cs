using System.Numerics;

namespace MantisProject;

/// <summary>The captain, in the ship's own meters. Yaw 0 looks to the bow and grows to starboard.</summary>
public struct Walker
{
    public const float Eyes = 1.72f, Radius = .3f;
    private const float Step = 1 / 60f;
    public Vector3 Feet;
    public Vector2 Speed;
    public float Yaw, Pitch;
    /// <summary>Meters walked, for steps.</summary>
    public float Stride;
    /// <summary>Seconds until the captain stands again after a fall.</summary>
    public float Down;
    public bool OnDeck, Holding;

    public readonly Vector2 Ahead => new(Sea.Cos(Yaw), Sea.Sin(Yaw));
    /// <summary>The eyes sink when the captain falls.</summary>
    public readonly Vector3 Eye => Feet + new Vector3(0, Eyes - 1.15f * Sea.Smooth(0, .5f, Down), 0);

    /// <summary>Where the captain starts, comes out on deck and comes in again.</summary>
    public static readonly Vector3 Start = new(-65.6f, Plan.Bridge, 6.6f), WingDoor = new(-68.3f, Plan.Bridge, 14.4f), DeckDoor = new(-61.2f, Plan.Deck, 11.9f);
    /// <summary>The breaker is on the port side of the sixth bay.</summary>
    public static readonly Vector3 Breaker = new(Plan.Bay(5) + 2, Plan.Deck, -13.2f);
    /// <summary>Containers that came down with the lightning close the walk in these two gaps.</summary>
    public static readonly Vector3[] Blocks = [new(Plan.Bay(3) + 7.1f, 13.2f, 14.7f), new(Plan.Bay(1) + 7.1f, 13.2f, -14.7f)];

    /// <summary>Boxes that stop a person: from X, from Z, to X, to Z.</summary>
    private static readonly Vector4[] Room = [
        new(-80, 12.9f, -69, 20), new(-80, -20, -69, -12.9f),                  // behind the wings
        new(-63.75f, -.32f, -63.2f, .32f), new(-63.45f, -3.45f, -61, 3.45f),   // the wheel and the console
        new(-62.5f, 3.4f, -61, 15.8f), new(-62.5f, -15.8f, -61, -3.4f),        // shelves
        new(-65.2f, 2.05f, -64.4f, 2.65f), new(-65.2f, -2.65f, -64.4f, -2.05f), // chairs
        new(-71.1f, 3.0f, -69.7f, 6.2f), new(-70.8f, -6.3f, -70, -2.9f),       // chart table and radios
        new(-75.4f, -12.2f, -74.75f, -7.9f), new(-75.4f, 8.1f, -74.75f, 12.4f)];
    private static readonly Vector4[] Out = Deck();

    private static Vector4[] Deck()
    {
        var all = new List<Vector4>();
        for (int b = 0; b < Plan.Bays; b++)
        {
            float x = Plan.Bay(b), wide = b < 8 ? 12.78f : 10.3f;
            all.Add(new(x - 6.55f, -wide, x + 6.55f, wide));
            foreach (int s in new[] { -1, 1 })
            {
                if (b < 8) foreach (float v in new[] { -5.9f, 5.9f }) all.Add(new(x + v - .2f, s * 14.6f - .2f, x + v + .2f, s * 14.6f + .2f));
                foreach (float v in new[] { -3f, 3f }) all.Add(new(x + v - .2f, s * 15.2f - .2f, x + v + .2f, s * 15.2f + .2f));
            }
        }
        foreach (var block in Blocks) all.Add(new(block.X - 1.4f, block.Z - 2, block.X + 1.4f, block.Z + 2));
        return [.. all];
    }

    /// <param name="move">Steps to the right and ahead, up to 1.</param>
    /// <param name="slope">How the ship tips the captain along X and Z, in g.</param>
    /// <param name="blocked">Containers that came down with the lightning lie on the walk.</param>
    public void Walk(Vector2 move, bool run, bool hold, Vector2 slope, bool blocked)
    {
        Holding = hold && OnDeck && Down <= 0;
        Down = MathF.Max(0, Down - Step);
        if (move.LengthSquared() > 1) move = Vector2.Normalize(move);
        if (Down > .25f || Holding) move = default;
        Vector2 ahead = Ahead, right = new(-ahead.Y, ahead.X);
        var want = (ahead * move.Y + right * move.X) * (run ? 5.4f : 3.1f);
        // Wet steel gives way when the deck leans. Down on the deck a person slides.
        var slip = new Vector2(Slide(slope.X), Slide(slope.Y));
        if (!Holding) want += slip * (Down > 0 ? 9 : OnDeck ? 4 : 2);
        Speed += (want - Speed) * (Down > 0 ? 2.2f : 9) * Step;
        var from = new Vector2(Feet.X, Feet.Z);
        var to = from + Speed * Step;
        if (OnDeck) to = Vector2.Clamp(to, new(-61.55f, -15.45f), new(62, 15.45f));
        else to = Vector2.Clamp(to, new(-75.0f, -15.4f), new(-61, 15.4f));
        foreach (var wall in OnDeck ? blocked ? Out : Out.AsSpan(..^Blocks.Length) : Room) to = Clear(to, wall);
        Speed = (to - from) / Step;
        if (Down <= 0) Stride += Vector2.Distance(to, from);
        (Feet.X, Feet.Y, Feet.Z) = (to.X, OnDeck ? Plan.Deck : Plan.Bridge, to.Y);

        static float Slide(float g) => MathF.Abs(g) < .10f ? 0 : g - (g < 0 ? -.10f : .10f);
    }

    private static Vector2 Clear(Vector2 p, Vector4 wall)
    {
        Vector2 near = Vector2.Clamp(p, new(wall.X, wall.Y), new(wall.Z, wall.W)), off = p - near;
        float d = off.LengthSquared();
        if (d >= Radius * Radius) return p;
        if (d > 1e-8f) return near + off * (Radius / MathF.Sqrt(d));
        // Inside: leave over the nearest side.
        float left = p.X - wall.X, right = wall.Z - p.X, up = p.Y - wall.Y, down = wall.W - p.Y, least = MathF.Min(MathF.Min(left, right), MathF.Min(up, down));
        return least == left ? new(wall.X - Radius, p.Y) : least == right ? new(wall.Z + Radius, p.Y) : least == up ? new(p.X, wall.Y - Radius) : new(p.X, wall.W + Radius);
    }

    /// <summary>A wave knocks the captain over and carries them along.</summary>
    public void Fall(Vector2 push)
    {
        Down = 2.4f;
        Speed = push;
    }
}
