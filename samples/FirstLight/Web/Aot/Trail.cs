sealed partial class Film
{
    static float Trail(float x, float z)
    {
        const float radius = 2.26f;
        float start = Advance(10);
        if (z < start) return Abs(x);
        if (x < -radius) return Abs(z - start - radius);
        return Abs(Sqrt((x + radius) * (x + radius) + (z - start) * (z - start)) - radius);
    }
    static float H(float x, float z) => S(.49f, 2, Min(Abs(x), Trail(x, z))) * (.28f + .22f * Sin(x * 1.13f + z * .72f) + .09f * Cos(2 * x - z * 2) + .04f * Sin(6 * x + 4 * z));
}
