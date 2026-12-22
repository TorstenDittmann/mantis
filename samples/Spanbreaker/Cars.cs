namespace MantisProject;

internal enum CarKind { Cab, Saloon, Van }

/// <summary>
/// A vehicle on the course. Its place is a function of race time, so nothing has to be simulated. Moving cars share
/// one speed, which keeps the gaps between them as they were laid out.
/// </summary>
internal readonly record struct Car(CarKind Kind, double Start, float Lane, float Speed, double Stop, float Shoulder, float Turn, int Paint)
{
    public const float Cruise = 14.25f;
    private const float Braking = 45;
    public float Width => (Kind == CarKind.Van ? 1.24f : Kind == CarKind.Cab ? .89f : 1.06f) + .9f * Math.Abs(Turn);
    public float HalfLength => Kind == CarKind.Van ? 2.99f : 2.5f;

    /// <summary>Position along the course, distance from the middle and how far it has pulled over.</summary>
    public (double S, float Z, float Halt) At(float time)
    {
        double s = Start + Speed * time;
        float over = (float)(s - (Stop - Braking));
        if (over <= 0) return (s, Lane, 0);
        float u = over / (over + Braking);
        return (Stop - Braking + Braking * u, Lane + (Shoulder - Lane) * u, u);
    }
}

internal static class Queue
{
    /// <summary>
    /// Rows of cars across four lanes. Each row leaves a lane that the last free lane can reach. The bridge is
    /// evacuated on lap two, and lap three passes the cars that were left behind.
    /// </summary>
    public static Car[] Lay(int seed, int level)
    {
        var rng = new Random(seed);
        var cars = new List<Car>();
        int free = 1, left = 0, right = 0;
        double closed = Course.At(1, -640);
        for (double meet = 300; meet < closed; meet += (level switch { 0 => 78, 1 => 66, _ => 56 }) + rng.NextSingle() * (meet < 1500 ? 34 : 24))
        {
            double start = meet - Car.Cruise * (meet / 54 + 3);
            foreach (int lane in Row(rng, ref free, meet < 900 ? 1 : 2))
            {
                // Cars that arrive late pull over, nose to tail, and leave the middle open.
                bool toLeft = lane < 2;
                double stop = Course.At(1, -470) - 8.5 * ((toLeft ? 100 - left++ : 100 - right++) % 14);
                cars.Add(new(Pick(rng), start + rng.NextSingle() * 7 - 3.5, Course.Lanes[lane] + (rng.NextSingle() - .5f) * .5f,
                    Car.Cruise, stop, toLeft ? -4.05f : 4.05f, 0, rng.Next(64)));
            }
        }
        double last = Course.At(2, -390);
        for (double s = Course.At(2, -2290); s < last; s += 78 + rng.NextSingle() * 34)
            foreach (int lane in Row(rng, ref free, 2))
            {
                float turn = (rng.NextSingle() - .5f) * (rng.Next(3) == 0 ? 1.3f : .25f);
                cars.Add(new(Pick(rng), s + rng.NextSingle() * 9 - 4.5, Course.Lanes[lane] + (rng.NextSingle() - .5f) * .7f,
                    0, double.MaxValue, 0, turn, rng.Next(64)));
            }
        return [.. cars];
    }

    private static CarKind Pick(Random rng) => rng.Next(7) switch { < 3 => CarKind.Saloon, < 5 => CarKind.Cab, _ => CarKind.Van };

    private static int[] Row(Random rng, ref int free, int most)
    {
        free = Math.Clamp(free + rng.Next(3) - 1, 0, 3);
        int keep = free, count = most == 1 ? 1 : 1 + rng.Next(2);
        if (most == 2 && rng.Next(6) == 0) count = 3;
        var lanes = Enumerable.Range(0, 4).Where(i => i != keep).ToArray();
        rng.Shuffle(lanes);
        return lanes[..count];
    }

    /// <summary>Charge cells that fill the boost meter.</summary>
    public static (double S, float Z)[] Cells(int seed)
    {
        var rng = new Random(seed * 31 + 7);
        var cells = new List<(double, float)>();
        for (double s = 420; s < Course.Finish - 260; s += 190 + rng.NextSingle() * 130)
        {
            float z = Course.Lanes[rng.Next(4)];
            float x = Course.X(s);
            // Keep the tunnels, the ramp and the gap clear.
            if (x is < -2360 or > 500 or (> -120 and < 60)) continue;
            for (int i = 0; i < 3; i++) cells.Add((s + 9 * i, z));
        }
        return [.. cells];
    }
}
