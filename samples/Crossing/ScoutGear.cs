using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

internal sealed partial class Scout
{
    private void Portrait(Shapes s, float seconds)
    {
        s.Add(models.Mesh("courier"), Matrix4x4.Identity);
        bool blink = MathF.Sin(seconds * 2.92f) > .992f;
        for (int k = -1; k <= 1; k += 2)
        {
            s.Box(.036f * k, .112f, -.103f, .035f, blink ? .004f : .012f, .008f, blink ? 0x533123 : 0xffdfaf);
            if (!blink) s.Box(.033f * k, .113f, -.109f, .014f, .015f, .007f, 0x34251f);
        }
    }

    private void Scarf(Shapes s, Matrix4x4 root, JointPose neck, float run, float time, float swing, float jump)
    {
        const int Russet = 0xbc3420, Red = 0xe64a27, Shadow = 0x8f2018;
        s.Transform = neck.Matrix * root;
        s.Add(models.Mesh("scarf"), Matrix4x4.Identity);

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
