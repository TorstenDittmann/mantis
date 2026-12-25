using System.Numerics;
using static Forms;
using static System.MathF;

/// <summary>What is inside the mouth: two rows of teeth in their gums, and a tongue.</summary>
static class Inside
{
    static Vector3 Arch(float t, bool upper) { float a = t * 1.32f, w = upper ? 21 : 19.5f, d = upper ? 25 : 24; return new(w * Sin(a), 0, (upper ? 4.2f : 2.6f) - d * (1 - Cos(a))); }
    public static Clay Row(bool upper)
    {
        var c = new Clay(); float gum = upper ? -58.5f : -79, edge = upper ? -68.2f : -69.4f; float[] wide = upper ? [4.2f, 3.3f, 3.8f, 3.5f, 3.4f, 4.8f, 4.8f] : [2.7f, 3, 3.4f, 3.5f, 3.5f, 5, 5];
        c.Add(new Tube([.. Enumerable.Range(0, 25).Select(i => new Vector4(Arch(i / 12f - 1, upper) / 1000 + Head.Mm(0, gum, -2.2f), .0036f))]), .002f);
        foreach (int s in (int[])[1, -1])
        {
            float along = 0; for (int k = 0; k < 7; k++)
            {
                float mid = along + wide[k]; along += wide[k] * 2 + .15f; float t = mid / 47; if (Who.Is.Gaps && (upper && s < 0 && k == 3 || !upper && s > 0 && k == 1)) continue; // Two are gone.
                var at = Arch(s * t, upper); var next = Arch(s * t + .02f, upper) - Arch(s * t - .02f, upper); float turn = Atan2(-next.Z, next.X); float h = Hash(k, s + 5, upper ? 1 : 2), tall = Abs(edge - gum) / 2 + 1 - 1.3f * h, thick = k < 3 ? 1.9f : 3.6f;
                var q = Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn + .12f * (h - .5f) + (upper && s > 0 && k == 0 ? Who.Is.Crooked : 0)) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, .09f * (Hash(k, s + 9, 3) - .5f)); var mid_ = (at + new Vector3(0, gum + (upper ? -tall : tall), 0)) / 1000 + (upper && s > 0 && k == 0 ? V(-.0004f, -.0006f, .0022f) * Who.Is.Crooked : default); var half = new Vector3(wide[k] * .93f, tall, thick) / 1000; var back = Quaternion.Conjugate(q); float lean = .22f * (Hash(k, s + 2, 8) - .5f), s_ = upper ? -1 : 1;
                // A tooth is narrow at the gum, round over its face and worn slanting at the edge.
                c.Add(new Free(mid_, half.Length() * 1.1f, p => { var o = Vector3.Transform(p - mid_, back) / half; float up = o.Y * s_, wide_ = 1 - .20f * Smooth(.2f, -1, up) - .10f * Smooth(.55f, 1, up); float x = o.X / wide_, y = (up + lean * x * .35f) / (1 - .10f * x * x), z = o.Z + .30f * x * x + .10f * y * y; float l = Pow(Pow(Abs(x), 5) + Pow(Abs(y), 5) + Pow(Abs(z), 5), .2f); return (l - 1) * half.X * .55f; }), .00005f);
            }
        }
        return c;
    }
    public static Clay Tongue()
    {
        var c = new Clay(); c.Add(new Tube([new(0, -.074f, -.004f, .0062f), new(0, -.0735f, -.012f, .0085f), new(0, -.0745f, -.024f, .010f), new(0, -.079f, -.038f, .011f)], 5, Vector3.UnitY, .62f), 0); c.Line(-.0009f, .003f, Head.Mm(0, -69, -5), Head.Mm(0, -67.5f, -22));
        // The hollow behind the teeth, or one would look out through the back of her head.
        var middle = Head.Mm(0, -71, -25); c.Add(new Free(middle, .034f, p => { var q = (p - middle) / V(.0245f, .0190f, .0270f); float shell = Abs((q.Length() - 1) * .0190f) - .0010f; return Max(shell, p.Z + .0100f) * .7f; }), 0); return c;
    }
}
