sealed partial class Film
{
    Vector2 kneeAngles;
    // Measure in chest space, so camera and character travel don't count as cloth movement.
    public void MotionReport()
    {
        Reset();
        Vector2 lastKnees = kneeAngles;
        float extension = 180, flexion = 0, peakChange = 0;
        Vector3 tips = default, hem = default;
        float fastest = 0, fastestHair = 0;
        Vector3 lo = new(100), hi = new(-100), lowHair = lo, highHair = hi;
        for (int t = 0; t < End; t++)
        {
            Step();
            if (t >= 390 && t <= 1160)
            {
                var delta = Vector2.Abs(kneeAngles - lastKnees);
                peakChange = Max(peakChange, Max(delta.X, delta.Y) * 180 / PI);
                extension = Min(extension, Min(kneeAngles.X, kneeAngles.Y) * 180 / PI);
                flexion = Max(flexion, Max(kneeAngles.X, kneeAngles.Y) * 180 / PI);
                if (t == 1160) Console.WriteLine($"Walking knee flexion {extension:F2} to {flexion:F2} degrees, maximum change {peakChange:F2} degrees per tick");
            }
            lastKnees = kneeAngles;
            Vector3 hairEnd = default, end = default, center = default;
            for (int s = 1; s <= Guides; s++) hairEnd += cloth[W * N + s * Steps - 1] / Guides;
            for (int x = 0; x < W; x++)
            {
                end += cloth[(N - 1) * W + x] / W;
                center += cloth[N / 2 * W + x] / W;
            }
            if (t > 390)
            {
                lo = Vector3.Min(lo, end); hi = Vector3.Max(hi, end);
                lowHair = Vector3.Min(lowHair, hairEnd); highHair = Vector3.Max(highHair, hairEnd);
                fastest = Max(fastest, (end - hem).Length()); fastestHair = Max(fastestHair, (hairEnd - tips).Length());
                if (t % 30 == 0) Console.WriteLine(FormattableString.Invariant($"{t} hem {end.X:F2} {end.Y:F2} {end.Z:F2} mid {center.X:F2} {center.Y:F2} {center.Z:F2} hair {hairEnd.X:F2} {hairEnd.Y:F2} {hairEnd.Z:F2}"));
                if (t == 1170 || t == End - 1)
                {
                    Console.WriteLine($"Peak-to-peak displacement in metres until tick {t} hem {hi - lo}, hair {highHair - lowHair}, maximum per tick {fastest:F3}, {fastestHair:F3}");
                    lo = lowHair = new(100); hi = highHair = new(-100); fastest = fastestHair = 0;
                }
            }
            tips = hairEnd; hem = end;
        }
    }
}
