namespace MantisProject;

/// <summary>Holds the ship on her course. She meets a wall of water with the bow.</summary>
public static class Autopilot
{
    /// <summary>What it does with the wheel, from -1 to 1.</summary>
    /// <param name="wall">Bearing of a wall of water from the bow, or NaN.</param>
    public static float Steer(in Ship ship, float wall)
    {
        float course = float.IsFinite(wall) ? ship.Heading + wall : 0;
        return Math.Clamp(Sea.Wrap(course - ship.Heading) * 3.2f - ship.Turning * 45, -1, 1);
    }
}
