namespace Mantis.Core;

/// <summary>
/// Speed curves for a value on its way from 0 to 1. Each takes the progress in time and returns the progress in value.
/// Progress outside 0 to 1 is clamped. In curves start slowly, Out curves end slowly and InOut curves do both. Back and
/// Elastic pass the end and return to it. The same input gives the same bits on every runtime, so a tick may use them.
/// </summary>
public static class Easing
{
    /// <summary>
    /// Progress of <paramref name="at"/> on its way from <paramref name="start"/> to <paramref name="end"/>, clamped to
    /// 0 to 1. Pass it to a curve: <c>Easing.OutCubic(Easing.Progress(10, 40, tick))</c>.
    /// </summary>
    public static float Progress(float start, float end, float at) =>
        start == end ? at < start ? 0 : 1 : Clamp((at - start) / (end - start));

    /// <summary>Slow at both ends. The curve most motion wants.</summary>
    public static float Smooth(float t) => (t = Clamp(t)) * t * (3 - 2 * t);
    /// <summary>Like <see cref="Smooth"/>, and its acceleration starts and ends at zero too.</summary>
    public static float Smoother(float t) => (t = Clamp(t)) * t * t * (t * (t * 6 - 15) + 10);

    public static float InQuad(float t) => (t = Clamp(t)) * t;
    public static float OutQuad(float t) => 1 - InQuad(1 - Clamp(t));
    public static float InOutQuad(float t) => Clamp(t) < .5f ? InQuad(2 * t) / 2 : 1 - InQuad(2 - 2 * t) / 2;

    public static float InCubic(float t) => (t = Clamp(t)) * t * t;
    public static float OutCubic(float t) => 1 - InCubic(1 - Clamp(t));
    public static float InOutCubic(float t) => Clamp(t) < .5f ? InCubic(2 * t) / 2 : 1 - InCubic(2 - 2 * t) / 2;

    /// <summary>Doubles its speed every tenth of the way.</summary>
    public static float InExpo(float t)
    {
        // 2^(10t - 10) with multiplications only, shifted to start at exactly zero.
        t = Clamp(t);
        const float least = 1 / 1024f;
        float power = Exp2(t - 1), square = power * power, eighth = square * square;
        eighth *= eighth;
        return t is 0 or 1 ? t : (eighth * square - least) / (1 - least);
    }
    public static float OutExpo(float t) => 1 - InExpo(1 - Clamp(t));
    public static float InOutExpo(float t) => Clamp(t) < .5f ? InExpo(2 * t) / 2 : 1 - InExpo(2 - 2 * t) / 2;

    /// <summary>Draws back by a tenth before it goes.</summary>
    public static float InBack(float t) => (t = Clamp(t)) * t * (2.70158f * t - 1.70158f);
    /// <summary>Passes the end by a tenth and settles.</summary>
    public static float OutBack(float t) => 1 - InBack(1 - Clamp(t));
    public static float InOutBack(float t) => Clamp(t) < .5f ? InBack(2 * t) / 2 : 1 - InBack(2 - 2 * t) / 2;

    /// <summary>Swings wider and wider before it lets go.</summary>
    public static float InElastic(float t) => 1 - OutElastic(1 - Clamp(t));
    /// <summary>Shoots past the end and swings around it three times.</summary>
    public static float OutElastic(float t)
    {
        t = Clamp(t);
        if (t is 0 or 1) return t;
        // 1 + 2^(-10t) * sin((10t - .75) * tau / 3)
        float power = Exp2(-t), square = power * power, eighth = square * square;
        eighth *= eighth;
        return 1 + eighth * square * SinTurns((10 * t - .75f) / 3);
    }
    public static float InOutElastic(float t) => Clamp(t) < .5f ? InElastic(2 * t) / 2 : 1 - InElastic(2 - 2 * t) / 2;

    public static float InBounce(float t) => 1 - OutBounce(1 - Clamp(t));
    /// <summary>Falls to the end and bounces off it three times, like a dropped ball.</summary>
    public static float OutBounce(float t)
    {
        const float n = 7.5625f, d = 2.75f;
        t = Clamp(t);
        if (t < 1 / d) return n * t * t;
        if (t < 2 / d) return n * (t -= 1.5f / d) * t + .75f;
        if (t < 2.5f / d) return n * (t -= 2.25f / d) * t + .9375f;
        return n * (t -= 2.625f / d) * t + .984375f;
    }
    public static float InOutBounce(float t) => Clamp(t) < .5f ? InBounce(2 * t) / 2 : 1 - InBounce(2 - 2 * t) / 2;

    private static float Clamp(float t) => Math.Clamp(t, 0, 1);

    // The platform's Pow and Sin may round differently in a browser, so these use plain arithmetic.
    // 2^x from -1 to 0, within two millionths.
    private static float Exp2(float x)
    {
        float y = x * .34657359f;  // Half of the exponent, times ln 2.
        float e = 1 + y * (1 + y * (1 / 2f + y * (1 / 6f + y * (1 / 24f + y * (1 / 120f + y / 720f)))));
        return e * e;
    }

    // The sine of a number of turns, within a hundred-thousandth.
    private static float SinTurns(float turns)
    {
        turns -= MathF.Floor(turns + .5f);
        if (turns > .25f) turns = .5f - turns;
        else if (turns < -.25f) turns = -.5f - turns;
        float x = turns * 6.2831853f, s = x * x;
        return x * (1 - s * (1 / 6f - s * (1 / 120f - s * (1 / 5040f - s / 362880f))));
    }
}
