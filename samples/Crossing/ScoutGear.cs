using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

internal sealed partial class Scout
{
    private static void Portrait(Shapes s, float seconds)
    {
        const int Skin = 0xd79766, Cheek = 0xbd7852, Shade = 0x965438, Hair = 0x533123;
        s.Box(0, .01f, 0, .116f, .107f, .116f, Shade);
        s.Box(0, .128f, -.006f, .164f, .157f, .181f, Skin);
        s.Box(0, .077f, -.024f, .146f, .119f, .145f, Cheek);
        s.Box(0, .035f, -.056f, .114f, .044f, .092f, 0x94583e);
        s.Box(0, .041f, -.079f, .072f, .031f, .058f, Cheek);
        s.Box(0, .062f, -.094f, .06f, .009f, .018f, Hair);
        s.Box(0, .099f, -.103f, .028f, .055f, .031f, Skin);
        s.Box(0, .08f, -.112f, .034f, .019f, .029f, Cheek);
        s.Box(0, .131f, .059f, .165f, .126f, .086f, Hair);
        s.Box(0, .076f, .07f, .131f, .075f, .047f, 0x71412a);
        bool blink = MathF.Sin(seconds * 2.92f) > .992f;
        for (int k = -1; k <= 1; k += 2)
        {
            s.Box(.052f * k, .085f, -.087f, .052f, .042f, .032f, Skin);
            s.Box(.037f * k, .113f, -.097f, .049f, .028f, .011f, Shade);
            s.Box(.036f * k, .128f, -.104f, .054f, .012f, .012f, Hair, roll: .15f * k);
            if (!blink)
            {
                s.Box(.036f * k, .11f, -.103f, .034f, .011f, .008f, 0xe5bc8e);
                s.Box(.033f * k, .112f, -.109f, .014f, .014f, .007f, 0x34251f);
            }
            s.Box(.086f * k, .088f, 0, .028f, .059f, .036f, Cheek);
            s.Box(.082f * k, .126f, -.015f, .018f, .073f, .025f, Hair);
            s.Beam(new(.107f * k, .144f, -.031f), new(.078f * k, .035f, -.052f), .015f, .023f, Hide);
            s.Beam(new(.081f * k, .04f, -.052f), new(.045f * k, .009f, -.071f), .018f, .023f, Leather);
            s.Box(.092f * k, .059f, -.05f, .014f, .021f, .027f, Brass);
        }
        s.Box(0, .007f, -.073f, .103f, .013f, .031f, Leather);

        // Stepped steel brim, worn edge, crown and canvas helmet band.
        void Shell(float y, float h, float w, float d, int color)
        {
            s.Box(0, y, 0, w, h, d * .63f, color);
            s.Box(0, y, 0, w * .865f, h, d * .855f, color);
            s.Box(0, y, 0, w * .58f, h, d, color);
        }
        Shell(.147f, .024f, .248f, .29f, 0x363e32);
        Shell(.171f, .042f, .241f, .276f, 0x555c40);
        Shell(.195f, .026f, .237f, .267f, 0x393d2d);
        Shell(.218f, .035f, .219f, .248f, 0x626a48);
        Shell(.242f, .024f, .184f, .212f, 0x717550);
        Shell(.259f, .017f, .132f, .146f, 0x797d55);
        s.Box(0, .147f, -.135f, .171f, .016f, .049f, Fold, pitch: -.103f);
        s.Box(0, .129f, .095f, .172f, .046f, .062f, 0x414632);
        s.Box(0, .139f, .126f, .133f, .026f, .018f, 0x5c6446);
        s.Box(-.041f, .181f, .139f, .041f, .031f, .009f, 0xd1c49a);
        s.Box(.041f, .181f, .139f, .041f, .031f, .009f, 0xd1c49a);
        s.Box(.048f, .149f, -.16f, .032f, .005f, .005f, 0xa7a37c);
        for (int k = -1; k <= 1; k += 2)
        {
            s.Box(k * .12f, .19f, .032f, .014f, .037f, .033f, Buckle);
            s.Box(k * .127f, .193f, .032f, .005f, .012f, .012f, 0x939475);
            s.Box(k * .125f, .143f, -.062f, .006f, .006f, .035f, 0x8c8960);
        }
    }

    private static void Rucksack(Shapes s)
    {
        const int Bag = 0x8c7d51, Flap = 0xa69967;
        s.Box(0, 0, 0, .356f, .333f, .191f, 0x5c593a);
        s.Box(0, .006f, .034f, .324f, .352f, .16f, Bag);
        s.Box(0, .121f, .075f, .344f, .12f, .105f, Flap);
        s.Box(0, .058f, .114f, .279f, .045f, .039f, Canvas);
        s.Box(0, .035f, .114f, .177f, .029f, .032f, Khaki);
        s.Box(0, -.077f, .117f, .148f, .123f, .074f, 0x6a6442);
        s.Box(0, -.043f, .143f, .151f, .071f, .045f, Bag);
        s.Box(0, -.073f, .166f, .03f, .084f, .011f, Leather);
        s.Box(0, -.091f, .175f, .022f, .016f, .01f, Brass);
        // A bedroll tied above the main pack, with the spiral visible from either side.
        s.Box(0, .219f, .026f, .424f, .161f, .109f, Serge);
        s.Box(0, .219f, .026f, .424f, .106f, .162f, Serge);
        for (int k = -1; k <= 1; k += 2)
        {
            s.Box(k * .214f, .219f, .026f, .01f, .106f, .10f, Fold);
            s.Box(k * .22f, .219f, .026f, .008f, .071f, .07f, Seam);
            s.Box(k * .225f, .219f, .026f, .005f, .042f, .044f, Serge);
            s.Box(k * .229f, .215f, .026f, .005f, .015f, .024f, Seam);
            s.Box(k * .122f, .214f, .026f, .037f, .183f, .147f, Leather);
            s.Box(k * .122f, .222f, .026f, .037f, .128f, .177f, Leather);
            s.Box(k * .122f, .013f, .132f, .034f, .308f, .021f, Leather);
            s.Box(k * .122f, .02f, .145f, .047f, .054f, .013f, Brass);
            s.Box(k * .122f, .021f, .153f, .032f, .034f, .009f, Hide);
            s.Box(k * .122f, .013f, .16f, .039f, .01f, .009f, Cord);
            s.Box(k * .179f, -.032f, .029f, .058f, .171f, .134f, Fold);
            s.Box(k * .18f, .016f, .025f, .073f, .082f, .149f, Khaki);
            s.Box(k * .217f, -.02f, .028f, .015f, .055f, .033f, Hide);
            s.Box(k * .226f, -.028f, .028f, .007f, .014f, .014f, Brass);
        }
        // Pale enamel mess cup hanging from a D-ring.
        s.Box(-.167f, -.137f, .091f, .033f, .083f, .017f, Hide);
        s.Box(-.17f, -.182f, .095f, .094f, .096f, .089f, 0x788077);
        s.Box(-.17f, -.141f, .095f, .103f, .017f, .095f, 0xb1b6a5);
        s.Box(-.17f, -.134f, .095f, .085f, .009f, .077f, Iron);
    }

    private static void Rifle(Shapes s)
    {
        s.Box(-.038f, -.348f, 0, .091f, .254f, .055f, Leather, roll: -.078f);
        s.Box(-.046f, -.471f, 0, .1f, .021f, .059f, Iron);
        s.Box(-.051f, -.342f, .023f, .048f, .189f, .016f, 0x85492a, roll: -.078f);
        s.Box(-.012f, -.178f, 0, .055f, .144f, .049f, Hide, roll: -.28f);
        s.Box(-.003f, .052f, 0, .052f, .414f, .057f, 0x8c4a29);
        s.Box(.021f, .086f, 0, .025f, .562f, .032f, Iron);
        s.Box(.026f, -.069f, .014f, .034f, .168f, .041f, 0x515148);
        s.Box(.044f, -.073f, .035f, .026f, .022f, .033f, Buckle);
        s.Box(-.035f, -.068f, 0, .036f, .091f, .039f, Iron);
        s.Box(-.031f, -.145f, 0, .021f, .048f, .025f, Iron);
        s.Box(.02f, .421f, 0, .026f, .245f, .027f, Iron);
        s.Box(.037f, .507f, 0, .036f, .031f, .037f, 0x272d29);
        s.Box(.02f, .544f, 0, .031f, .018f, .032f, 0x252521);
        for (int i = 0; i < 3; i++)
            s.Box(0, .035f + i * .105f, 0, .073f, .019f, .066f, Iron);
        for (int k = -1; k <= 1; k += 2)
        {
            s.Box(0, k * .174f, -.029f, .083f, .036f, .124f, Leather);
            s.Box(0, k * .174f, .035f, .04f, .027f, .018f, Brass);
        }
        s.Beam(new(-.049f, -.388f, 0), new(-.12f, -.046f, 0), .022f, .023f, Hide);
        s.Beam(new(-.12f, -.046f, 0), new(-.021f, .201f, 0), .022f, .023f, Hide);
    }

    private static void Scarf(Shapes s, Matrix4x4 root, JointPose neck, float run, float time, float swing, float jump)
    {
        const int Russet = 0xbc3420, Red = 0xe64a27, Shadow = 0x8f2018;
        s.Transform = neck.Matrix * root;
        s.Box(0, 0, 0, .23f, .074f, .184f, Russet);
        s.Box(0, .022f, 0, .221f, .031f, .202f, Red, roll: .078f);
        s.Box(0, -.029f, -.066f, .177f, .037f, .087f, Shadow, roll: -.136f);
        s.Box(-.015f, -.028f, -.105f, .122f, .046f, .032f, Russet, roll: -.226f);
        s.Box(-.094f, .016f, .08f, .094f, .097f, .083f, Red, roll: .21f);

        // Fixed-length ribbons. A traveling wave delays each link behind its neighbor.
        for (int tail = 0; tail < 2; tail++)
        {
            var point = neck.Child(new(-.103f, .046f, .095f)).Position;
            int count = tail == 0 ? 13 : 8;
            for (int i = 0; i < count; i++)
            {
                float u = (float)i / count;
                float gust = time * 9 - 6 * u + 1.4f * tail;
                float sweep = -.67f + .32f * MathF.Sin(gust * .42f) - .31f * tail + .18f * swing;
                float fall = -.30f + u * (1.76f - 1.37f * run) + .28f * MathF.Sin(gust) - jump * .2f;
                var collar = Quaternion.Slerp(neck.Rotation, Quaternion.Identity, MathF.Min(1, u * 2));
                var pose = new JointPose(point, collar * Quaternion.CreateFromYawPitchRoll(sweep, fall, .5f * MathF.Cos(gust) + tail));
                s.Transform = pose.Matrix * root;
                float width = (tail == 0 ? .086f : .065f) - .019f * u;
                s.Box(0, 0, .027f, width, .022f, .064f, i == count - 2 ? Shadow : tail == 0 ? Red : Russet);
                s.Box(-width * .44f, .008f, .027f, .012f, .017f, .064f, tail == 0 ? 0xff7641 : Red);
                point = pose.Child(new(0, 0, .054f)).Position;
            }
        }
    }
}
