using System.Numerics;
using static System.MathF;

namespace MantisProject;

internal sealed partial class Workshop
{
    private static Part Wheel()
    {
        var work = new Lathe();
        var hub = -.08f * Z;
        work.Ring(Brass, hub, X * .202f, Y * .202f, .026f, Gold);
        work.Ring(Chrome, hub, X * .172f, Y * .172f, .009f, Silver);
        for (int i = 0; i < 24; i++)
        {
            float a = i * Tau / 24;
            var dir = Polar(a);
            work.Block(Brass, hub + .234f * dir, new(.053f, .028f, .056f), a, Gold);
            if (i % 3 == 0) work.Tube(Brass, hub, hub + .208f * dir, .019f, Honey);
            if (i % 6 == 0) work.Orb(Chrome, hub + .202f * dir + .026f * Z, new(.016f), Silver, 8);
        }
        work.Orb(Steel, hub, new(.082f, .082f, .056f), Blue);
        work.Orb(Chrome, hub + .046f * Z, new(.041f), Silver);
        return work.Finish();
    }

    private static Part ConnectingRod()
    {
        var work = new Lathe();
        var end = Z * Drive.RodLength;
        work.Tube(Chrome, Vector3.Zero, end, .024f, Silver);
        work.Tube(Brass, end * .22f, end * .78f, .033f, Honey);
        foreach (var p in new[] { Vector3.Zero, end })
        {
            work.Orb(Chrome, p, new(.053f), Silver);
            work.Ring(Brass, p, .049f * X, .049f * Y, .011f, Gold, 16);
        }
        return work.Finish();
    }

    private static Part Body()
    {
        var work = new Lathe();
        // Wasp waist, overlapping segmented tail and a split finial.
        for (int k = 0; k < 10; k++)
        {
            float radius = .174f - k * .0086f;
            var p = Y * (-.108f - k * .189f) + Z * (.11f + .13f * Sin(k * .44f));
            work.Orb(Steel, p, new(radius, .164f, radius), Blue, 28);
            work.Ring(Brass, p + .054f * Y, .994f * radius * X, .994f * radius * Z, .019f, Gold);
            work.Ring(Chrome, p + .02f * Y, radius * X, radius * Z, .008f, Silver, 22);
            work.Orb(Glaze, p + .93f * radius * Z - .042f * Y,
                new(radius * .45f, .077f, .032f), k % 2 == 0 ? Enamel : 0x236da6);
        }

        var center = .557f * Y + .08f * Z;
        work.Orb(Steel, center, new(.437f, .698f, .359f), Blue, 40);
        work.Ring(Brass, center + .151f * Z, .429f * X, .68f * Y, .038f, Gold, 60);
        work.Ring(Chrome, center + .193f * Z, .399f * X, .643f * Y, .018f, Silver, 60);
        work.Tube(Brass, center - .71f * Y, center - .48f * Y, .128f, Honey);
        var head = Y * 1.425f + Z * .18f;
        work.Orb(Steel, head, new(.309f, .272f, .299f), 0x245461, 32);
        work.Orb(Brass, head + .15f * Z, new(.222f, .259f, .169f), Gold, 28);
        work.Orb(Glaze, head + .296f * Z, new(.094f, .137f, .063f), Enamel, 24);
        foreach (int s in Signs)
        {
            var x = X * s;
            work.Ring(Brass, new(0, -1.933f, -.04f), x * .14f, -.183f * Y, .021f, Gold, 19, -.3f, 1.35f);
            var eye = head + x * .239f + Z * .167f + Y * .034f;
            work.Orb(Brass, eye, new(.206f, .241f, .219f), Gold, 32);
            work.Orb(Chrome, eye + x * .029f + Z * .063f, new(.188f, .206f, .217f), 0xa9dfff, 36);
            work.Ring(Brass, eye + .066f * Z, .20f * x, .224f * Y, .018f, Honey);
            var prev = head + Y * .188f + .092f * x;
            for (int i = 1; i <= 12; i++)
            {
                float t = i / 12f;
                var next = head + (.092f + t * t * .32f) * x + (.188f + .38f * t) * Y + .19f * t * Z;
                work.Tube(Brass, prev, next, .021f - .011f * t, Gold);
                prev = next;
            }
            work.Orb(Chrome, prev, new(.034f), Silver);
            foreach (float y in new[] { .32f, .8f })
            {
                var pivot = new Vector3(s * Drive.HingeX, y, Drive.HingeZ);
                work.Tube(Chrome, pivot - .15f * Y, pivot + .15f * Y, .068f, Silver);
                work.Ring(Brass, pivot + .117f * Y, .082f * X, .082f * Z, .021f, Gold, 18);
                work.Ring(Brass, pivot - .117f * Y, .082f * X, .082f * Z, .021f, Gold, 18);
                work.Orb(Brass, pivot, new(.089f), Gold);
            }
            for (int k = 0; k < 3; k++)
            {
                var hip = .23f * x + Y * (.3f - k * .143f);
                var knee = x * (.66f + k * .113f) + Y * (.036f - .20f * k) + .22f * Z;
                var ankle = x * (.492f + k * .133f) - Y * (.36f + k * .32f) + .32f * Z;
                work.Tube(Steel, hip, knee, .041f, Blue);
                work.Tube(Brass, hip, Vector3.Lerp(hip, knee, .59f), .058f, Gold);
                work.Orb(Chrome, knee, new(.064f), Silver);
                work.Tube(Brass, knee, ankle, .025f, Gold);
                work.Orb(Steel, ankle, new(.039f), Blue);
                work.Tube(Chrome, ankle, ankle - Y * .117f - .081f * x, .014f, Silver);
            }
        }
        return work.Finish();
    }
}
