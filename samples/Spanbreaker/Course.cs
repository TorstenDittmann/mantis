namespace MantisProject;

/// <summary>
/// Three laps of the bridge. Each lap runs from the mouth of the west tunnel to the east tunnel, which leads back to
/// the start. Rules use arithmetic and square roots only, so every platform steps to the same bits.
/// </summary>
internal static class Course
{
    public const float West = -2434, East = 577;
    public const double Length = East - West;
    /// <summary>Metres from the west tunnel to the back of the starting grid.</summary>
    public const double Grid = 104;
    public const int Laps = 3;
    /// <summary>The race ends in the air, at the lip of the broken span on the last lap.</summary>
    public const double Finish = 2 * Length - West - Grid;
    public const float Rail = 4.93f;
    public static readonly float[] Lanes = [-3.63f, -1.26f, 1.26f, 3.63f];

    public static int Lap(double s) => (int)Math.Floor((s + Grid) / Length);
    public static float X(double s)
    {
        double u = s + Grid;
        return (float)(West + u - Length * Math.Floor(u / Length));
    }
    public static double At(int lap, float x) => lap * Length + x - West - Grid;

    /// <summary>Film time at which the original rider passes this point.</summary>
    public static float FilmTime(float x)
    {
        float lo = 0, hi = 75;
        for (int i = 0; i < 24; i++)
        {
            float t = (lo + hi) * .5f;
            if (DistanceAt(t) < x) lo = t; else hi = t;
        }
        return hi;
    }

    /// <summary>Height of the road, or null over the open gap. The span lifts into a ramp while the deck fails.</summary>
    public static float? Deck(float x, float story)
    {
        if (x is < -18 or > Gap) return 0;
        if (x >= 0) return story < Rip ? 0 : null;
        float rise = 1 + x / 18;
        return S(49, 54, story) * Rise * rise * rise;
    }
}

/// <summary>
/// The film's clock, driven by the rider. The mantis climbs up during lap one and stands over the road. On lap two it
/// runs the rider down and breaks the bridge. On lap three it waits at the gap.
/// </summary>
internal static class Story
{
    public const float Dormant = 24.4f, Standing = 37.4f, Broken = 55.75f;

    private static readonly (float X, float T)[] Arrival =
        [(-850, Dormant), (-500, 30.25f), (-499, 35.4f), (-445, 36.25f), (-380, Standing)];

    public static float Target(double s)
    {
        float x = Course.X(s);
        switch (Course.Lap(s))
        {
            case < 0: return Dormant;
            case 0:
                if (x <= Arrival[0].X) return Dormant;
                for (int i = 1; i < Arrival.Length; i++)
                    if (x < Arrival[i].X)
                    {
                        var (a, b) = (Arrival[i - 1], Arrival[i]);
                        return a.T + (b.T - a.T) * (x - a.X) / (b.X - a.X);
                    }
                return Standing;
            case 1:
                return Math.Clamp(Course.FilmTime(x), Standing, Broken);
            default: return Broken;
        }
    }

    /// <summary>The clock follows the rider but never jumps, stops in mid-blow or runs backwards.</summary>
    public static float Step(float now, double s)
    {
        float target = Target(s);
        // A bolt of lightning covers the cut from the climb to the charge.
        if (now < 35 && target >= 35.4f) return 35.4f;
        bool moving = now > Standing + .1f && now < Broken || now > Dormant + .1f && now < Standing;
        float rate = Math.Clamp((target - now) * 5, moving ? .3f : 0, 2.7f);
        return Min(Course.Lap(s) < 1 ? Standing : Broken, now + rate / 60);
    }

    // What the machine does at each moment, for sound, shaking and warnings.
    public static readonly (int Tick, string Kind, string Id)[] Beats = Script();
    private static (int, string, string)[] Script()
    {
        var beats = new List<(int, string, string)>
        {
            (Clasp(1), "grapple", "track"), (Clasp(-1), "grapple", "track"), (1597, "blink", "beacons"), (1685, "blink", "beacons"),
            (2124, "charge", "intakes"), (2175, "roar", "throat"), (2754, "thunder", "sky"),
            (2904, "break", "deck"), (2964, "scrape", "girder"), (2991, "break", "deck"), (3024, "snag", "brace"),
            (3105, "break", "deck"), (3153, "impact", "brace")
        };
        for (int leg = 0; leg < 4; leg++)
        {
            beats.Add((Board(leg), "foot", "pier"));
            for (int j = 0; j < 6; j++) beats.Add((Footfall(leg, j), "stride", leg < 2 ? "left" : "right"));
        }
        foreach (var fixture in Hangers)
        {
            beats.Add((fixture.Release, "shear", fixture.Id));
            beats.Add((fixture.Ground, "ricochet", fixture.Id));
        }
        beats.Sort();
        return [.. beats];
    }

    // The rest of the film, once the race has handed over to it. The bike is down again on tick 3931.
    public static readonly (int Tick, string Kind)[] Ending =
    [
        (UnlockTick, "unlock"), (EjectTick, "eject"), (CrushTick, "implode"), (PryNear, "tear"), (EngulfTick, "engulf"), (PryFar, "tear"),
        (ShearTick(0), "wrench"), (ShearTick(2), "wrench"), (GoneTick, "consumed"), (BurstTick, "shock"), (3931, "land")
    ];
}
