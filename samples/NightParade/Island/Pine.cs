using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Island;

/// <summary>
/// A black pine by the sea. The wind has bent its trunk inland, which is +X here. Its boughs go out, sag and turn up again, and at their ends lie clouds of needles with air between them.
/// On the side of the sea only bare wood is left.
/// </summary>
internal sealed partial record Broadleaf
{
    /// <summary>Whether it carries needles.</summary>
    public bool Needles => Boughs[0] == Brushes[0];

    /// <summary>The bones of a pine: depth 0 is the trunk, 1 a bough, 2 a twig that ends in the middle of a cloud, and 3 wood that has died.</summary>
    private List<Limb> Bent()
    {
        var all = new List<Limb>(); var dice = new Dice(Seed); float lean = 1 - Lift, swing = dice.Around() * 2; const int Bits = 9; var trunk = new Vector3[Bits + 1];
        for (int j = 0; j <= Bits; j++) { float t = (float)j / Bits; trunk[j] = new(Height * (lean * .62f * Pow(t, 1.35f) + .055f * Sin(t * 8.5f + swing)) - .055f * Height * Sin(swing), -.4f + (Height * .90f + .4f) * (t - lean * .16f * t * t * t), Height * (.050f * Sin(t * 6.3f + swing * 2) - .050f * Sin(swing * 2))); }
        all.Add(new(trunk, Radius * 1.05f, Radius * .30f, 0, Seed * 977)); Vector3 On(float t) { float s = Math.Clamp(t, 0, .999f) * Bits; int i = (int)s; return Vector3.Lerp(trunk[i], trunk[i + 1], s - i); }
        int boughs = 12; float first = dice.Next() * Tau;
        for (int k = 0; k < boughs; k++)
        {
            // The lowest come first. They are the longest and the most bent.
            float s = (float)k / (boughs - 1), t = .36f + .62f * Pow(s, .85f), a = first + k * 2.4f + .5f * dice.Around(); var way = new Vector3(Cos(a), 0, Sin(a)); float sea = Math.Clamp(-way.X * 1.3f - .1f, 0, 1); bool dead = sea > .45f && s < .80f; var from = On(t);
            float length = Height * (.36f - .20f * s) * (1 + .40f * way.X) * dice.Between(.85f, 1.15f) * (dead ? .62f : 1), wide = Radius * (.40f - .20f * s); way = Vector3.Normalize(way + new Vector3(.45f, 0, 0)); if (dead) way = Vector3.Normalize(new(Cos(a), .15f, Sin(a)));
            const int Parts = 6; var line = new Vector3[Parts + 1]; line[0] = from; var side = new Vector3(-way.Z, 0, way.X); float zig = dice.Around(), rise = .30f + .5f * s;
            for (int j = 1; j <= Parts; j++) { float q = (float)j / Parts; line[j] = from + way * length * q + side * length * .10f * zig * Sin(q * 7 + k) + new Vector3(0, length * (rise * q * .5f - .30f * Sin(q * PI) * (1 - s) + .16f * q * q + .03f * Sin(q * 11 + k)), 0); }
            all.Add(new(line, wide, wide * (dead ? .18f : .40f), dead ? 3 : 1, Seed * 977 + (uint)all.Count)); if (dead) { Stub(line[3], side * (dice.Next() < .5f ? 1 : -1) + way, length * .35f, wide * .4f); continue; }
            int clouds = s < .5f ? 4 : 3;
            for (int c = 0; c < clouds; c++)
            {
                bool tip = c == clouds - 1; float q = tip ? .96f : .42f + .44f * c / (clouds - 1); int i = Math.Min((int)(q * Parts), Parts - 1); var at = Vector3.Lerp(line[i], line[i + 1], q * Parts - i); var out_ = tip ? way : Vector3.Normalize(way * .75f + side * (c % 2 == 0 ? 1 : -1) * dice.Between(.7f, 1.1f)); float l = length * (tip ? .14f : dice.Between(.20f, .34f));
                Vector3[] twig = [at, at + out_ * l * .5f + new Vector3(0, l * .06f, 0), at + out_ * l + new Vector3(0, l * .34f + .10f, 0)]; all.Add(new(twig, wide * .36f, wide * .14f, 2, Seed * 977 + (uint)all.Count));
            }
        }
        // The crown ends in a cloud of its own, and between the boughs a few twigs stand on the trunk.
        var top = On(.97f); foreach (var to in (Vector3[])[new(.7f, .55f, .2f), new(-.25f, .75f, -.35f), new(.25f, .35f, .75f)]) all.Add(new([top, top + to * .5f, top + to * (.8f + .04f * Height)], Radius * .16f, Radius * .06f, 2, Seed * 977 + (uint)all.Count));
        return all;
        void Stub(Vector3 from, Vector3 way, float length, float wide) { way = Vector3.Normalize(way); all.Add(new([from, from + way * length * .5f + new Vector3(0, length * .10f, 0), from + way * length + new Vector3(0, length * .05f, 0)], wide, wide * .2f, 3, Seed * 977 + (uint)all.Count)); }
    }

    /// <summary>The clouds: sprays that stand out from the middle of each one, flat below and round above, so that light falls through the edge.</summary>
    private Mesh Clouds(ShaderMaterial leaf, SurfaceMaps maps, int level)
    {
        var shape = new Shape(); int n = 0;
        foreach (var limb in Limbs().Where(l => l.Depth == 2))
        {
            var dice = new Dice(limb.Seed); var middle = limb.Line[^1]; float big = Size * dice.Between(.80f, 1.20f); int count = level switch { 0 => 9, 1 => 4, _ => 2 }; float size = big * level switch { 0 => 1.12f, 1 => 1.45f, _ => 1.80f }, first = dice.Next() * Tau, tone = dice.Between(.80f, 1.12f); n++;
            for (int q = 0; q < count; q++)
            {
                // The outer ring lies almost flat and points outward, and the inner ones stand steeper.
                float t = (q + .5f) / count, a = first + q * 2.4f, tilt = -.06f + .75f * Pow(1 - t, 1.8f) + .16f * dice.Around(), reach = big * (.10f + .34f * t); var flat = new Vector3(Cos(a), 0, Sin(a)); var way = Vector3.Normalize(flat * Cos(tilt) + new Vector3(0, Sin(tilt), 0)); var across = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); var up = Vector3.Cross(across, way);
                float roll = .50f * dice.Around(); var root = middle + flat * reach * .45f + new Vector3(0, big * (.10f * (1 - t) - .03f), 0); var heart = middle - new Vector3(0, big * .45f, 0);
                Cedar.Card(shape, root, way, across * Cos(roll) + up * Sin(roll), size * dice.Between(.80f, 1.12f), Boughs[(int)(dice.Next() * 3.99f)], level == 0 ? 2 : 1, .05f * size, p =>
                {
                    var from = p - heart; float high = Math.Clamp((p.Y - middle.Y) / big + .45f, 0, 1), far = new Vector2(p.X - middle.X, p.Z - middle.Z).Length() / big; return (Vector3.Normalize(from + new Vector3(0, .25f * big, 0)), Math.Clamp(.30f + .52f * high + .30f * far * far, .25f, 1) * tone);
                });
            }
        }
        return shape.Done(leaf, maps);
    }
}
