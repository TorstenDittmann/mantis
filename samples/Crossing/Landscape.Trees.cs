using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

internal sealed partial class Landscape
{
    private static readonly int[] Forest = [0x455d31, 0x566c35, 0x536435, 0x6a782f, 0x768e38, 0x496131];
    private static readonly int[] Grass = [0x849835, 0xa4b451, 0x919b3d, 0xc2bd64, 0x6a8130, 0x76932f];
    private static readonly int[] Bloom = [0xf23d22, 0xea4220, 0xc93220, 0xffcc46, 0xffeee1];

    private void Clump(Shapes s, float x, float y, float z, float w, float h, float d, int tint, float angle)
    {
        s.Add(models.Mesh("leaves"), CreateScale(w, h, d) * CreateRotationY(angle) * CreateTranslation(x, y, z), tint, Leaf);
    }

    private void Trees(Shapes s)
    {
        // Two reusable crowns with a dark core, warm new growth and a broken outline.
        var oak = Crown(full: true);
        var orchard = Crown(full: false);
        Oak(s, oak, -8.88f, 10.72f, 1.18f, 0xfff5c9);
        Oak(s, oak, 7.4f, 10.59f, 1.11f, 0xe6ffc2);
        Oak(s, oak, -6.74f, 28.7f, 1.36f, 0xd9ffc1);
        Oak(s, oak, 7.42f, 28.15f, 1.53f, 0xffeeb3);
        Oak(s, oak, -9.6f, -33.2f, 1.26f, 0xf9f7c7);
        Oak(s, oak, 9.85f, -32.56f, 1.18f, 0xfaffdb);
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 4; i++)
                Oak(s, orchard, side * Range(15, 16.7f), 6.1f - 8.24f * i, Range(1.06f, 1.58f), 0xf6f8d8);
            for (int i = 0; i < 5; i++)
            {
                float x = side * (12 + i * 5.6f + Offset(.8f));
                Oak(s, orchard, x, i % 2 == 0 ? 10.25f : 28.7f, Range(.85f, 1.41f), 0xf3f9d6);
            }
            // Poplars by the water, flanking the lane and behind the church.
            for (int row = 0; row < 3; row++)
            {
                int count = row == 1 ? 8 : 6;
                for (int i = 0; i < count; i++)
                {
                    float x = side * (row switch { 0 => 16 + i * 4.4f, 1 => 7.2f, _ => 26.4f }) + Offset(.65f);
                    float z = row switch { 0 => 28.77f, 1 => 34 + i * 3.1f, _ => -58 + 4.5f * i };
                    Poplar(s, x, z + Offset(.51f), Range(8.3f, 15.7f));
                }
            }
        }

        // Group distant crowns in uneven thickets instead of a perimeter of evenly spaced trees.
        for (int i = 0; i < 62; i++)
        {
            float x = Offset(144), z = Range(-146, 130);
            if (Abs(x) < 40 && z is > -76 and < 65) continue;
            for (int j = 0; j < 11; j++)
            {
                float px = x + Offset(14), pz = z + Offset(6);
                if (pz is > 9 and < 30 || Abs(px) < 27 && pz is > -66 and < 61) continue;
                float y = Ground(px, pz), h = Range(4.8f, 13), w = h * Range(.28f, .62f);
                s.Box(px, y + h * .14f, pz, .48f, h * .65f, .53f, 0x51463b);
                Clump(s, px, y + h * .56f, pz, w, h * .48f, w, Pick(Forest), Offset(PI));
                Clump(s, px - .44f, y + h * .81f, pz, w * .72f, h * .32f, w * .71f, Pick(Forest), Offset(PI));
            }
        }
    }

    private Mesh Crown(bool full)
    {
        var canopy = new GeometryPatch();
        var leaves = models.Mesh("leaves");
        int[] tones = [0x355b3c, 0x426f39, 0x548939, 0x749841, 0x95ad42, 0xb4be50];
        int clusters = full ? 29 : 17;
        for (int i = 0; i < clusters; i++)
        {
            float t = 2.39996f * i;
            float u = i / (float)clusters;
            float width = Range(1.37f, 2.3f);
            float radius = Sqrt(1 - u) * Range(2.3f, 3.42f);
            Vector3 center = new(Cos(t) * radius, 4.38f + u * 4.15f + Offset(.39f), Sin(t) * radius);
            int shade = (int)(u * 4);
            canopy.Cluster(leaves, center, new(width * 1.28f, width, width * 1.29f), tones[shade], t);
            // Small shoots break the crown silhouette and catch the low sun.
            for (int j = 0; j < (full ? 7 : 3); j++)
            {
                float phase = j * 2.39996f;
                float size = Range(.41f, 1.23f);
                Vector3 offset = new(Cos(phase) * width * .55f, Range(-.58f, .71f), Sin(phase) * width * .55f);
                canopy.Cluster(leaves, center + offset, new(size * 1.26f, size * Range(.65f, 1.17f), size * 1.16f),
                    tones[shade + (offset.Y > 0 ? 2 : 1)], t + phase);
            }
        }
        return canopy.Finish();
    }

    private void Oak(Shapes s, Mesh crown, float x, float z, float scale, int tint)
    {
        var previous = s.Transform;
        s.Transform = CreateScale(scale) * CreateRotationY(Range(0, Tau)) * CreateTranslation(x, 0, z) * previous;
        const int bark = 0x604636, brown = 0x4c382b;
        s.Add(crown, Identity, tint, Leaf);
        s.Beam(new(0, -.15f, 0), new(.22f, 3.1f, 0), .58f, .63f, bark, Wood);
        s.Beam(new(.22f, 2.82f, 0), new(-.15f, 7.2f, .4f), .37f, .39f, brown, Wood);
        for (int i = 0; i < 9; i++)
        {
            float t = 2.39996f * i;
            var axis = new Vector3(Cos(t), 0, Sin(t));
            s.Beam(new(0, .47f, 0), axis * Range(.56f, 1.12f), .22f, .23f, brown, Wood);
            var start = new Vector3(.16f, 2.18f + i * .28f, 0);
            var joint = start + new Vector3(0, Range(.53f, .83f), 0) + axis * 1.49f;
            s.Beam(start, joint, .225f, .227f, bark, Wood);
            s.Beam(joint, joint + axis * 1.19f + Vector3.UnitY * 1.61f, .15f, .174f, brown, Wood);
            s.Beam(joint, joint + new Vector3(-axis.Z, 1.35f, axis.X) * .76f, .113f, .12f, brown, Wood);
            s.Box(axis.X * .34f + .08f, .79f, axis.Z * .34f, .145f, 1.63f, .126f,
                i % 2 == 0 ? brown : 0x74513a, -t, roll: -.064f, material: Wood);
            s.Box(axis.X * .64f, .082f, axis.Z * .64f, .72f, .25f, .71f, Pick(Moss), t, material: Leaf);
        }
        s.Transform = previous;
    }

    private void Poplar(Shapes s, float x, float z, float h)
    {
        float y = Ground(x, z);
        s.Box(x, y + h * .37f, z, .31f, h * .77f, .32f, 0x60543f, material: Wood);
        float phase = Range(0, PI);
        for (int j = 0; j < 9; j++)
        {
            float radius = (1.25f - .072f * j) * Range(.78f, 1.16f);
            float offset = (j % 2 == 0 ? .25f : -.25f) * radius;
            Clump(s, x + offset, y + h * (.26f + .082f * j), z - offset,
                1.86f * radius, h * .166f, 1.74f * radius, j >= 7 ? Pick(Pasture) : Pick(Forest),
                phase + .7f * j);
        }
    }

    private void Meadows(Shapes s)
    {
        // A clump of six folded blades is one instance. Vary its height, angle and hue when planting.
        var tuft = new GeometryPatch();
        for (int i = 0; i < 6; i++)
        {
            float t = i * 2.39996f;
            var dir = new Vector3(Cos(t), 0, Sin(t));
            var width = new Vector3(-dir.Z, 0, dir.X) * .038f;
            var basePoint = dir * Range(.03f, .18f);
            var tip = basePoint + Vector3.UnitY * Range(.22f, .53f) + dir * .13f;
            tuft.Quad(basePoint - width, basePoint + width, tip + width * .43f, tip - width * .31f, 0xffffff);
        }
        var grass = tuft.Finish();
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 790; i++)
            {
                float x, z, y = -.05f;
                if (i < 280)
                {
                    x = side * Range(3.85f, 9.25f);
                    z = Range(27.2f, 40);
                }
                else if (i < 450)
                {
                    x = side * Range(5.92f, 14.2f);
                    z = Range(8.1f, 12.04f);
                }
                else
                {
                    x = side * Range(4.72f, 35.1f);
                    z = i % 2 == 0 ? Range(11.57f, 12.14f) : Range(26.9f, 28.05f);
                    y = -.02f;
                }
                float size = Range(.66f, 1.58f);
                s.Add(grass, CreateScale(size) * CreateRotationY(Range(0, Tau)) * CreateTranslation(x, y, z), Pick(Grass), Leaf);
                if (_rng.Next(8) == 0)
                {
                    float h = Range(.26f, .6f);
                    s.Box(x, h / 2, z, .018f, h, .017f, 0x69802e, material: Leaf);
                    s.Box(x, h, z, .097f, .064f, .11f, Pick(Bloom), Offset(PI), .15f, Offset(.22f), Leaf);
                }
            }

            // Wild hedges around the fields and the ends of the bridge.
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 44; i++)
                {
                    float x = row == 0 ? 6.1f : 5 + i * .68f;
                    float z = row switch { 0 => 29 + i * .66f, 1 => 27.95f, _ => 11.12f };
                    x *= side;
                    float h = Range(.62f, 1.48f);
                    Clump(s, x, h * .32f, z, 1.37f, h * 1.06f, 1.36f, Pick(Forest), Offset(.38f));
                    for (int j = 0; j < 3; j++)
                        Clump(s, x + Offset(.48f), h * .78f, z + Offset(.46f), .66f, .58f, .7f,
                            Pick(Pasture), Offset(.4f));
                }
        }
    }
}
