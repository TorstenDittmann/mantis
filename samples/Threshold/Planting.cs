using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

internal sealed partial class Garden
{
    // Fold each leaf along the midrib. Shade the root, lighten the growing tip.
    private sealed class Leaves
    {
        private readonly List<Vertex> _vertices = [];
        private readonly List<uint> _indices = [];

        public void Add(Vector3 p, Vector3 d, float w, float lift, int color)
        {
            var across = Vector3.Normalize(Vector3.Cross(d, Y));
            var ridge = p + d * .46f + lift * Y;
            foreach (int s in Signs)
            {
                var n = Vector3.Normalize(Vector3.Cross(across, Vector3.Normalize(d)) + .37f * s * across + .24f * Y);
                uint k = (uint)_vertices.Count;
                _vertices.Add(new(p, n, Pigment(color, .27f), default));
                _vertices.Add(new(ridge + w * (s * across - .39f * Y), n, Pigment(color), default));
                _vertices.Add(new(p + d, n, Pigment(color, 1.36f), default));
                _vertices.Add(new(ridge, n, Pigment(color, 1.28f), default));
                _indices.AddRange([k, k + 1, k + 3, k + 1, k + 2, k + 3]);
            }
        }

        public void Petal(Vector3 center, Vector3 direction, float radius, int tint)
        {
            var side = Vector3.Normalize(Vector3.Cross(direction, Y)) * radius;
            var elbow = center + .53f * direction - .092f * radius * Y;
            var tip = center + direction;
            var normal = Vector3.Normalize(Y - direction * (.4f / radius));
            uint k = (uint)_vertices.Count;
            _vertices.Add(new(center, normal, Pigment(tint, .38f), default));
            _vertices.Add(new(elbow - .44f * side, normal, Pigment(tint), default));
            _vertices.Add(new(tip - .23f * side, normal, Pigment(tint, 1.55f), default));
            _vertices.Add(new(tip + .23f * side, normal, Pigment(tint, 1.55f), default));
            _vertices.Add(new(elbow + .44f * side, normal, Pigment(tint), default));
            _indices.AddRange([k, k + 1, k + 2, k, k + 2, k + 3, k, k + 3, k + 4]);
        }

        public Mesh Finish() => new(_vertices.ToArray(), _indices.ToArray())
        {
            Material = new(Vector4.One, 0, .817f, new(.006f, .01f, .003f))
        };
    }

    private void Planting()
    {
        int[] greens = [0x3a7234, 0x588332, 0x6d963d, 0x2b6145, 0x7b9f4c, 0xa7ba59];
        int[] petals = [0xf72862, 0xff6749, 0xe52680, 0xfff0cc, 0xac64eb];
        var bed = new Leaves();

        void Flower(Vector3 p, float r, int tint)
        {
            for (int k = 0; k < 6; k++)
                bed.Petal(p, (Around(k * Tau / 6) + Y * Range(.24f, .64f)) * r, r, tint);
            bed.Add(p, r * (.44f * Y + .18f * Z), .35f * r, 0, 0xffb01a);
        }

        void Bush(Vector3 p, float size, int tint)
        {
            for (int j = 0; j < 72; j++)
            {
                var d = Around(j * 2.4f);
                float f = Range(.24f, .85f);
                var tip = size * (f * d + Y * (1.27f - 1.76f * f));
                bed.Add(p + d * .083f * size, tip, Range(.067f, .149f) * size,
                    size * (.13f + .28f * f), greens[j % 6]);
                if (j % 5 != 0) continue;
                var head = p + size * (d * Range(.13f, .594f) + Y * Range(.48f, 1.06f));
                Bar(_trim, p, head, .009f, 0x448736);
                Flower(head, size * Range(.076f, .162f), j % 3 == 0 ? 0xffb784 : tint);
            }
        }

        void Pot(Vector3 p, float h, int flower)
        {
            Place(_pot, p, new(h), 0xffffff);
            Place(_contact, p + .009f * Y, new(h * .3f), 0);
            Bush(p + h * .96f * Y, h * .92f, flower);
        }

        void Trail(Vector3 p, int steps, int flower)
        {
            float a = Range(0, Tau);
            for (int j = 0; j < steps; j++)
            {
                a += 2.4f;
                var q = p - .081f * Y + .035f * Around(a);
                Bar(_trim, p, q, .012f, 0x586329);
                bed.Add(q, Around(a) * Range(.123f, .194f) - Y * .086f, .071f, .035f, greens[j % 6]);
                if (j % 3 == 0)
                    Flower(q + .074f * Z - .032f * Y, Range(.038f, .064f), flower);
                p = q;
            }
        }

        foreach (int s in Signs)
        {
            Pot(new(1.31f * s, 0, .484f), s < 0 ? .744f : .617f, petals[1 + s]);
            Pot(new(2.133f * s, 0, .31f), .45f, 0xb55aca);
            Bush(new(s * 2.691f, 1.258f, .269f), .446f, petals[2]);
            foreach (int end in Signs)
            {
                var pos = new Vector3(s * 2.691f + .29f * end, 1.267f, .319f);
                for (int i = 0; i < 17; i++)
                    bed.Add(pos, Around(i * 1.921f) * .162f + (.1f + .1f * Sin(i)) * Y,
                        .039f, .041f, greens[i % 6]);
                for (int i = 0; i < 5; i++)
                    bed.Petal(pos + .124f * Y, (Around(i * Tau / 5) + .35f * Y) * .069f, .069f, petals[0]);
            }
            for (int j = 0; j < 10; j++)
            {
                float z = -1.03f - j * .715f;
                float x = j < 4 ? 1.627f : 2.008f;
                Bush(new(s * x, .044f, z), Range(.68f, 1.01f), petals[j % 5]);
                if (j % 3 == 0) Pot(new(s * 2.898f, 0, z), Range(.729f, 1.318f), petals[j % 4]);
            }
            for (int j = 0; j < 26; j++)
            {
                var p = new Vector3(s * Range(.936f, 2.68f), .031f, Range(.212f, .856f));
                bed.Add(p, Around(j) * Range(.072f, .181f) + Range(.036f, .163f) * Y, .026f, .037f, greens[j % 5]);
            }

            // Climbing bougainvillea follows the stone arch and trails over the coping.
            for (int j = 0; j < 42; j++)
            {
                float x = Range(.612f, 3.96f);
                int count = (int)(Range(4, 18) * Min(1, x * x * .66f));
                Trail(new(x * s, 3.812f, Range(.195f, .341f)), count, j % 3 == 0 ? 0xfe7580 : 0xf32e69);
            }
            for (int j = 0; j < 7; j++)
                Trail(new(s * Range(1.66f, 1.94f), 3.04f, .244f), _rng.Next(12, 25), 0xc92778);
            for (int j = 0; j < 34; j++)
            {
                float x = Range(.15f, 4.09f);
                int count = _rng.Next(4, 20);
                Trail(new(s * x, 3.776f, Range(-8.12f, -7.267f)), count, j % 3 == 0 ? 0xbe82ff : 0xf34583);
            }
            for (int j = 0; j < 16; j++)
                Trail(new(s * 3.657f, 2.741f, Range(-8.4f, -2.41f)), _rng.Next(7, 18), 0xeda6ec);
        }

        for (int j = 0; j < 185; j++)
        {
            float z = Range(-4.3f, 2.22f);
            var pos = new Vector3(Range(z < 0 ? -1.33f : -2.49f, z < 0 ? 1.33f : 2.49f), .011f, z);
            bed.Add(pos, Around(j) * Range(.026f, .071f), Range(.012f, .028f), .008f, petals[j % 5]);
        }
        for (int j = 0; j < 11; j++)
            Bush(new(j * .646f - 3.25f, .19f, -8.94f), Range(.5f, .842f), j % 2 == 0 ? 0xff8391 : 0xf5d89a);
        _scene.Add(bed.Finish(), Unit);
    }
}
