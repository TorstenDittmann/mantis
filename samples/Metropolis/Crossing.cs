using System.Numerics;
using static System.MathF;

namespace MantisProject;

/// <summary>What holds the road over the bay: girders, parapets and rails, two pylons with their cables, and the ramp.</summary>
internal static class Crossing
{
    private const float West = 61.4f, East = 90.6f, Top = 74, South = -405, North = -765, Side = 150, Sag = 20;
    private static readonly Vector4 Pale = new(.62f, .63f, .62f, 1), Grey = new(.3f, .31f, .32f, 1), White = new(2, 2.25f, 2.5f, 1);

    /// <summary>How high the cable hangs.</summary>
    private static float Cable(float z)
    {
        if (z > South) return Between(Top, Town.Deck + 1, Pow((z - South) / Side, .85f));
        if (z < North) return Between(Top, Town.Deck + 1, Pow((North - z) / Side, .85f));
        float t = (z - (South + North) / 2) / ((South - North) / 2);
        return Sag + (Top - Sag) * t * t;
    }
    private static float Between(float a, float b, float t) => a + (b - a) * t;

    public static void Build(Kit k)
    {
        const float y = Town.Deck, right = Town.Highway + 9;
        foreach (var (from, to, left) in Ground.Spans())
            for (float z = from; z > to + .1f; z -= 12)
            {
                float end = Max(to, z - 12);
                k.Box("concrete", left, y - .35f, end, right, y - .02f, z, White, "t");
                foreach (float x in (float[])[left + 1.2f, Town.Highway - 3, Town.Highway + 3, right - 1.6f]) k.Box("steel", x, y - 2.1f, end, x + .4f, y - .35f, z, Grey, "tfb");
                k.Box("steel", left + .6f, y - 1.9f, end, right - .6f, y - .35f, end + .3f, Grey, "t");
                Parapet(left, end, z, 1);
                Parapet(right, end, z, -1);
                // A comb joint every fourth piece.
                if ((int)((from - z) / 12) % 4 == 3) k.Box("duct", left + .3f, y, z - .12f, right - .3f, y + .006f, z + .12f, Grey, "ulrfb");
            }
        // Short walls close the wide places.
        foreach (float z in (float[])[Town.Merge, Ground.Bay0, Ground.Bay1]) k.Box("concrete", Ground.Wide, y - .4f, z - .16f, Town.Highway - 8.7f, y + .82f, z + .16f, White, "");
        for (float z = Town.Quay - 40; z > Town.DeckNorth; z -= 48)
        {
            if (Abs(z - South) < 30 || Abs(z - North) < 30) continue;
            k.Box("concrete", Town.Highway - 8, y - 3.6f, z - 1.3f, Town.Highway + 8, y - 2.1f, z + 1.3f, White, "");
            foreach (float x in (float[])[-5, 5]) k.Pipe("concrete", new(Town.Highway + x, -6, z), new(Town.Highway + x, y - 3.5f, z), 1.25f, White, 14);
            k.Box("concrete", Town.Highway - 8.6f, -4, z - 2.4f, Town.Highway + 8.6f, -.7f, z + 2.4f, White, "u");
        }

        foreach (float z in (float[])[South, North])
        {
            foreach (float x in (float[])[West, East])
            {
                k.Box("concrete", x - 4.4f, -5, z - 6, x + 4.4f, .6f, z + 6, White, "u");
                // Legs taper in steps. Floodlights at their feet light them from below.
                for (int s = 0; s < 28; s++)
                {
                    float low = .6f + s * (Top + 1.4f) / 28, high = .6f + (s + 1) * (Top + 1.4f) / 28, wide = 1.65f - .0225f * s, glow = low < y ? .25f : .1f + .55f * Exp(-(low - y) / 20);
                    k.Box("flood", x - wide, low, z - wide * 1.25f, x + wide, high, z + wide * 1.25f, new(new Vector3(.62f, .66f, .7f) * glow, 1), "tu");
                    if (s > 0 && s % 4 == 0) k.Box("steel", x - wide - .05f, low - .06f, z - wide * 1.25f - .05f, x + wide + .05f, low + .06f, z + wide * 1.25f + .05f, Pale, "");
                }
                k.Box("lamp", x - .35f, Top + 2, z - .35f, x + .35f, Top + 2.7f, z + .35f, new(1, .05f, .03f, 1), "");
            }
            foreach (float at in (float[])[y - 4.4f, 41, Top - 5]) k.Box("flood", West, at, z - 1.35f, East, at + 3, z + 1.35f, new(new Vector3(.62f, .66f, .7f) * (at < y ? .2f : at < 50 ? .24f : .15f), 1), "lr");
        }
        foreach (float x in (float[])[West, East])
        {
            for (float z = South + Side; z > North - Side; z -= 7.5f) k.Pipe("steel", new(x, Cable(z), z), new(x, Cable(z - 7.5f), z - 7.5f), .27f, Pale, 8);
            for (float z = South - 15; z > North + 10; z -= 15)
            {
                k.Pipe("steel", new(x, y - 2, z), new(x, Cable(z), z), .062f, Pale, 5);
                k.Box("lamp", x - .11f, Cable(z) + .3f, z - .11f, x + .11f, Cable(z) + .52f, z + .11f, new(.9f, .95f, 1, 1), "");
                if (x == West) k.Box("steel", West - .3f, y - 2.7f, z - .25f, East + .3f, y - 1.9f, z + .25f, Grey, "");
            }
        }

        // The ramp: a wall in the water as long as it is low, then a slab on piers.
        const float half = Town.RampHalf + .7f, step = 2.5f, x0 = Town.RampX - half, x1 = Town.RampX + half;
        for (float z = Town.RampFoot; z > Town.RampTop; z -= step)
        {
            float end = Max(z - step, Town.RampTop), a = Town.RampHeight(z), b = Town.RampHeight(end), low = a < 4.2f ? -4 : a - 1.5f;
            foreach (float x in (float[])[x0, x1 - .32f])
            {
                k.Beam("concrete", x, x + .32f, new(0, low, z), new(0, a + .82f, z), new(0, a < 4.2f ? -4 : b - 1.5f, end), new(0, b + .82f, end), White);
                k.Pipe("steel", new(x + .16f, a + 1.12f, z), new(x + .16f, b + 1.12f, end), .045f, Pale);
                k.Box("steel", x + .13f, a + .8f, z - .03f, x + .19f, a + 1.12f, z + .03f, Pale, "u");
            }
            if (a >= 4.2f) k.Beam("concrete", x0 + .32f, x1 - .32f, new(0, a - 1.2f, z), new(0, a - .02f, z), new(0, b - 1.2f, end), new(0, b - .02f, end), White);
        }
        for (float z = Town.RampFoot - 88; z > Town.RampTop + 4; z -= 20)
            k.Pipe("concrete", new(Town.RampX, -6, z), new(Town.RampX, Town.RampHeight(z) - 1, z), 1.15f, White, 14);

        void Parapet(float x, float from, float to, int inward)
        {
            // Concrete below, two steel tubes above it.
            k.Box("concrete", x, y - .5f, from, x + .3f * inward, y + .78f, to, White, "uf");
            foreach (float up in (float[])[.95f, 1.16f]) k.Pipe("steel", new(x + .15f * inward, y + up, from), new(x + .15f * inward, y + up, to), .042f, Pale);
            for (float z = from + 1; z < to; z += 2) k.Box("steel", x + .11f * inward, y + .76f, z - .03f, x + .19f * inward, y + 1.18f, z + .03f, Pale, "u");
        }
    }
}
