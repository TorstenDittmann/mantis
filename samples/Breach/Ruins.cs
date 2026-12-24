using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Build each patch of the landscape in world space from a single instanced cut stone.</summary>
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
        // Keep the whole camera orbit clear of branches.
        if (_origin != Vector3.Zero && (_origin + new Vector3(x, 0, z)).LengthSquared() < 17 * 17)
            size *= .28f;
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
            // Contact patches beneath the cypress crowns.
            Box(side * 5.92f, 0, 4.57f, 2.1f, .027f, 1.78f, 0x537a53, .6f);
            Box(side * 1.82f, 0, -7.12f, 2.23f, .022f, 2.06f, 0x537a53);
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

    private void Masonry(bool breached)
    {
        ReadOnlySpan<int> stones = [0xf7dca7, 0xe2bc93, 0xeacf9b, 0xffe9b6, 0xe8ceae, 0xc9ac98];
        for (int y = 0; y < Wall.Rows; y++)
            for (int x = -Wall.Columns / 2; x <= Wall.Columns / 2; x++)
            {
                // Consume the same random sequence for broken stones so adjacent stones never change.
                float depth = Pick(.91f, 1.13f);
                int tint = stones[_random.Next(stones.Length)];
                if (Wall.Solid(x, y, breached))
                    Box(x, y * Wall.Height, 0, 1, Wall.Height, depth, tint);
            }

        if (!breached)
        {
            // An iron diamond marks the center stones that will fall away.
            foreach (int sign in new[] { -1, 1 })
            {
                Bar(sign, 1);
                Bar(sign, -1);
            }

            void Bar(int x, int y)
            {
                var model = Matrix4x4.CreateScale(.11f, 1.38f, .146f)
                    * Matrix4x4.CreateRotationZ(x * y * MathF.PI / 4);
                model.Translation = new(.46f * x, 1.38f + .46f * y, .607f);
                _blocks.Add(new Instance(model, new(.28f, .32f, .39f, 1)));
            }
            Box(0, 1.07f, .63f, .57f, .61f, .16f, 0x36505b);
            Box(0, 1.17f, .739f, .368f, .41f, .11f, 0xffc54a);
            return;
        }

        // Keep rubble clear of the player's corridor.
        for (int i = 0; i < 38; i++)
        {
            float size = Pick(.08f, .46f);
            float x = Pick(.96f, 2.65f) * (i % 2 == 0 ? 1 : -1);
            Box(x, .01f, Pick(.68f, 2.7f), size, .72f * size, size, stones[i % stones.Length], i);
        }
    }
}
