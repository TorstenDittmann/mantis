using System.Numerics;
using Mantis.Rendering;

namespace Mantis.Breach;

/// <summary>Build each patch of the landscape in world space from a single instanced cube.</summary>
internal sealed class Ruins
{
    internal const int Size = 18;

    private readonly List<Instance> _blocks = new(384);
    private readonly Vector3 _origin;
    private readonly Random _random;
    private readonly float _mist;

    private Ruins(int x, int z)
    {
        _origin = new Vector3(x * Size, 0, z * Size);
        _random = new Random(781 + 331 * x + 7517 * z);
        _mist = MathF.Min(.78f, _origin.Length() / 85);
    }

    internal static Instance[] Build(int x, int z, bool breached)
    {
        var patch = new Ruins(x, z);
        patch.Meadow();
        if (x == 0 && z == 0)
            patch.Gatehouse(breached);
        else
            patch.Grove();
        return patch._blocks.ToArray();
    }

    private float Pick(float low, float high) => low + _random.NextSingle() * (high - low);

    // The position is the footprint center. All sizes are in metres.
    private void Box(float x, float y, float z, float w, float h, float d, int rgb, float yaw = 0)
    {
        var model = Matrix4x4.CreateScale(w, h, d);
        if (yaw != 0)
            model *= Matrix4x4.CreateRotationY(yaw);
        model.Translation = _origin + new Vector3(x, y + h / 2, z);
        var color = new Vector3(rgb >> 16, rgb >> 8 & 255, rgb & 255) / 255;
        color = Vector3.Lerp(color, new Vector3(.77f, .95f, 1), _mist);
        _blocks.Add(new Instance(model, new Vector4(color, 1)));
    }

    private void Meadow()
    {
        Box(0, -.5f, 0, Size, .5f, Size, 0x82ad63);
        for (int i = 0; i < 56; i++)
        {
            float x = Pick(-8, 8), z = Pick(-8, 8);
            Box(x, 0, z, Pick(.3f, 1.9f), Pick(.003f, .016f), Pick(.3f, 1.3f),
                i % 3 == 0 ? 0x699956 : 0x97bd60);
            if (MathF.Abs(x) > 1.4f)
            {
                Box(x, 0, z, .07f, .22f, .08f, 0x4e854c);
                Box(x + .09f, 0, z, .06f, .14f, .07f, 0xbee477);
                if (i % 3 == 0)
                    Box(x, .2f, z, .12f, .1f, .13f, i % 2 == 0 ? 0xffcf57 : 0xff7773);
            }
        }
    }

    private void Grove()
    {
        for (int z = -6; z <= 6; z += 4)
            for (int x = -6; x <= 6; x += 4)
                Tree(x + Pick(-1, 1), z + Pick(-1, 1), Pick(.6f, 1.8f));
    }

    private void Tree(float x, float z, float size)
    {
        Box(x, 0, z, 2 * size, .026f, 2 * size, 0x537a53);
        Box(x, 0, z, .42f * size, 2.2f * size, .42f * size, 0x855843);
        bool amber = _random.Next(6) == 0;
        Box(x, 1.1f * size, z, 2.1f * size, 1.35f * size, 2.1f * size, amber ? 0xbd6134 : 0x29645e);
        Box(x, 1.65f * size, z, 1.97f * size, 1.4f * size, 1.98f * size, amber ? 0xe8903e : 0x448564);
        Box(x, 2.46f * size, z, 1.48f * size, 1.28f * size, 1.48f * size, amber ? 0xffbf57 : 0x6aae67);
        Box(x, 3.74f * size, z, .77f * size, .74f * size, .77f * size, amber ? 0xffde72 : 0x9cca64);
    }

    private void Gatehouse(bool breached)
    {
        // A winding stone lane through the breach, with the gatehouse shadow across it.
        Box(.28f, 0, -.27f, 17.3f, .02f, 2.9f, 0x44624d);
        for (int i = -13; i <= 13; i++)
            for (int j = -1; j <= 1; j++)
            {
                float z = i * .65f;
                float x = .78f * j + .62f * MathF.Sin(z * .34f);
                Box(x, 0, z, Pick(.68f, .78f), Pick(.03f, .064f), .61f,
                    i is >= -2 and <= 1 ? 0x787664 : i % 3 == 0 ? 0xbba981 : 0xd8c79d);
            }
        foreach (int side in new[] { -1, 1 })
        {
            Tower(side * 5);
            Gate(side * 7);
            Tree(side * 7.7f, 3.25f, .85f);
            Tree(side * 3, -6.6f, 1.3f);
            Tree(side * 4.3f, 5.9f, .53f);
            for (int i = 0; i < 28; i++)
            {
                float x = side * Pick(1.6f, 6), z = Pick(.88f, 4.5f);
                Box(x, 0, z, .07f, Pick(.12f, .33f), .1f, 0x518444);
                Box(x + .08f, 0, z, .06f, .19f, .08f, 0xbfe764);
                if (i % 5 == 0)
                    Box(x, .22f, z, .11f, .13f, .11f, 0xff8960);
            }
        }
        Masonry(breached);
    }

    private void Tower(float x)
    {
        Box(x, 0, 0, 1.83f, .55f, 1.98f, 0x756d71);
        for (int i = 0; i < 8; i++)
            Box(x, .55f + i * .48f, 0, 1.52f, .48f, Pick(1.5f, 1.65f), i % 2 == 0 ? 0xbab0a5 : 0xd1c4ad);
        Box(x, 4.39f, 0, 1.76f, .19f, 1.86f, 0x716568);
        Box(x, 4.58f, 0, 1.92f, .34f, 1.96f, 0xe3d6b4);
        for (int i = -1; i <= 1; i += 2)
            for (int j = -1; j <= 1; j += 2)
            {
                Box(x + i * .65f, 4.92f, j * .65f, .61f, .58f, .61f, 0xc7bca3);
                Box(x + i * .65f, 5.5f, j * .65f, .63f, .09f, .63f, 0x85a74f);
            }

        // Crimson pennant with a golden lozenge.
        Box(x, 4, .94f, 1.36f, .11f, .13f, 0x714530);
        Box(x, 1.79f, .94f, .94f, 2.23f, .05f, 0xcb3841);
        for (int i = -2; i <= 2; i++)
        {
            Box(x + i * .18f, 1.37f + Math.Abs(i) * .16f, .94f, .18f, .43f, .04f, 0xcb3841);
            Box(x, 2.64f + i * .14f, .98f, .72f - Math.Abs(i) * .25f, .145f, .035f, 0xffd665);
        }
        Box(x, 2.59f, 1, .23f, .23f, .035f, 0xad343a);
    }

    private void Gate(float x)
    {
        // Dark recessed oak doors with iron straps and stepped stone arches.
        Box(x, 0, -.15f, 2.6f, 3, .46f, 0x3e3839);
        for (int i = -3; i <= 3; i++)
            Box(x + i * .31f, .05f, .11f, .28f, 2.7f, .13f, i % 2 == 0 ? 0x8c5636 : 0xaa693a);
        for (int i = 0; i < 2; i++)
        {
            Box(x, .45f + 1.51f * i, .21f, 2.2f, .17f, .12f, 0x49434c);
            float side = i == 0 ? -1 : 1;
            Box(x + 1.42f * side, 0, 0, .67f, 3.37f, 1.14f, 0xbbb3a2);
            Box(x + .92f * side, 2.25f, 0, .54f, .57f, 1.23f, 0xb7aa94);
        }
        Box(x, 2.79f, 0, 3.43f, .53f, 1.32f, 0xe2d2ae);
        Box(x, 3.32f, 0, 3.5f, .16f, 1.36f, 0x88ab52);
    }

    private void Masonry(bool breached)
    {
        ReadOnlySpan<int> stones = [0xd9c9a7, 0xb3aca0, 0xc2b799, 0xe1d7b7, 0xb2ac9e, 0xaca39a];
        for (int y = 0; y < Wall.Rows; y++)
            for (int x = -Wall.Columns / 2; x <= Wall.Columns / 2; x++)
            {
                // Consume the same random sequence for broken stones so adjacent stones never change.
                float depth = Pick(.91f, 1.13f);
                int tint = stones[_random.Next(stones.Length)];
                if (Wall.Solid(x, y, breached))
                    Box(x, y * Wall.Height, 0, 1, Wall.Height, depth, tint);
            }
        for (int x = -4; x <= 4; x++)
        {
            Box(x, 3.6f, 0, 1, .16f, 1.34f, 0x756f66);
            Box(x, 3.76f, 0, 1, .26f, 1.48f, 0xe6d4b1);
            Box(x, 4.02f, 0, 1, Pick(.07f, .19f), 1.5f, 0x88b84e);
            if (Math.Abs(x) >= 2)
            {
                for (int i = 0; i < 6; i++)
                {
                    float length = Pick(.23f, 1.32f);
                    Box(x + i * .15f - .38f, 4.04f - length, .75f, .15f, length, .08f,
                        i % 2 == 0 ? 0x678c40 : 0x98b649);
                }
            }
        }
        if (!breached)
            return;

        // Keep rubble clear of the player's corridor.
        for (int i = 0; i < 38; i++)
        {
            float size = Pick(.08f, .46f);
            float x = Pick(.96f, 2.65f) * (i % 2 == 0 ? 1 : -1);
            Box(x, .01f, Pick(.68f, 2.7f), size, .72f * size, size, stones[i % stones.Length], i);
        }
    }
}
