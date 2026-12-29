using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

internal sealed partial class Library
{
    private static PbrMaps FloorMaps()
    {
        const int width = 384, height = 640;
        byte[] tile = new byte[width * height * 4], light = new byte[tile.Length];
        var random = new Random(36);
        for (int j = 0; j < height; j++)
        for (int i = 0; i < width; i++)
        {
            var x = (i + .5f) * HalfWidth * 2 / width - HalfWidth;
            var z = (j + .5f) * Bay * 4 / height + Back;
            float u = Abs(x);
            bool border = u is > 1.21f and < 1.27f or > 1.07f and < 1.11f;
            int color = border ? Gold : u < 1.3f ? 0x80263c :
                (int)(u / .78f) % 2 == (int)((z - Back) / .78f) % 2 ? 0x65727c : 0x43485b;
            if (u > 1.3f && (u % .78f < .018f || (z - Back) % .78f < .018f)) color = 0x272334;
            float baseDistance = Max(0, Max(u - 2.68f, z + 3.92f));
            float contact = 1 - .995f * Exp(-6.8f * baseDistance);
            var pigment = Ink(color);
            if (u < 1.05f)
            {
                float v = Abs((z - Back) % 1.3f - .65f);
                float diamond = u + v;
                float distance = Min(Abs(diamond - .581f), Abs(diamond - .971f));
                float star = Min(u + .25f * v, v + .25f * u);
                float thread = Math.Clamp((.044f - distance) * 27, 0, 1);
                if (diamond < .38f)
                    thread = Max(thread, Math.Clamp((.151f - star) * 24, 0, 1));
                pigment = Vector4.Lerp(pigment, Ink(0xda9855), thread);
            }
            var c = pigment * (contact * (.86f + .24f * random.NextSingle()));
            int index = j * width + i;
            Write(tile, index, new(c.X, c.Y, c.Z));

            // Project the clerestory's broad color bands onto the paving, then add
            // the amber pools beneath each lamp. The arch shadows come from the sun.
            float t = (-HalfWidth - x) / Sun.X;
            float h = t * Sun.Y;
            float arc = Abs((z + Sun.Z * t + 4 * Bay) % Bay - Bay / 2);
            float mask = Math.Clamp(Min(h - 4.14f, 1.71f - Sqrt(arc * arc + Pow(Max(0, h - 6.46f), 2))), 0, 1);
            int jewel = arc < .57f ? 6 : arc < 1.2f ? 1 : 0;
            float nearLamp = (z + 2.5f * Bay - .3f) % Bay - .5f * Bay;
            float warmth = Exp(-.84f * (nearLamp * nearLamp + (u - 3.13f) * (u - 3.13f)));
            var emit = mask * Jewels[jewel] * .096f + new Vector3(.39f, .144f, .026f) * warmth;
            Write(light, index, emit * contact * (.83f + random.NextSingle() * .17f));
        }
        return new(BaseColor: new(width, height, tile), Emissive: new(width, height, light));
    }

    private void Floor(Vector4 region)
    {
        Vertex Corner(float x, float z) => new(new(x * HalfWidth, 0, z * Bay * 2),
            Y, Vector4.One, new((x + 1) / 2, (z + 1) / 2));
        var floor = new Mesh([Corner(-1, -1), Corner(1, -1), Corner(1, 1), Corner(-1, 1)], [0, 2, 1, 0, 3, 2])
        {
            Material = new(Vector4.One, .13f, .45f, Vector3.One, Region: region)
        };
        _scene.Batches.Add(new(floor, Unit) { Passes = RenderPass.Color });
    }

    private readonly List<(Vector3 Position, float Size)> _glows = [];
    private readonly Vector3[] _dust = new Vector3[170];
    private Mesh _haze = null!;

    private static PbrMaps HazeMaps()
    {
        byte[] mist = new byte[256 * 128 * 4];
        for (int i = 0; i < 256; i++)
        for (int j = 0; j < 128; j++)
        {
            float x = (i % 128 - 63.5f) / 63.5f, y = (j - 63.5f) / 63.5f;
            float alpha = i < 128 ? Pow(Max(0, 1 - Sqrt(x * x + y * y)), 4) :
                (1 - Abs(y)) * Pow(1 - x * x, 3) * (.89f + .11f * Cos(19 * x));
            Write(mist, j * 256 + i, default, alpha);
        }
        return new(BaseColor: new(256, 128, mist));
    }

    private void PrepareHaze(Vector4 region)
    {
        for (int i = 0; i < _dust.Length; i++)
            _dust[i] = new(Range(-4, 4), Range(.75f, 8.4f), Range(-8, 7));
        int count = _glows.Count + _dust.Length + 8;
        uint[] indices = new uint[6 * count];
        for (int i = 0; i < count; i++)
        {
            uint n = (uint)i * 4;
            indices[6 * i] = indices[6 * i + 3] = n;
            indices[6 * i + 1] = n + 1;
            indices[6 * i + 2] = indices[6 * i + 4] = n + 2;
            indices[6 * i + 5] = n + 3;
        }
        _haze = new(new Vertex[4 * count], indices)
        {
            Material = new(Vector4.One, 0, 1, new(2.65f, .99f, .23f), Region: region)
        };
        _scene.Batches.Add(new(_haze, Unit) { Passes = RenderPass.Transparent });
    }

    private void AnimateHaze(ProjectGame.Shot shot)
    {
        int index = 0;
        void Light(Vector3 p, Vector3 x, Vector3 y, float alpha, float u = 0)
        {
            Vector4 color = new(1, 1, 1, alpha);
            _haze.Vertices[index++] = new(p - x - y, Z, color, new(u + .004f, .005f));
            _haze.Vertices[index++] = new(p + x - y, Z, color, new(u + .496f, .005f));
            _haze.Vertices[index++] = new(p + x + y, Z, color, new(u + .496f, .995f));
            _haze.Vertices[index++] = new(p - x + y, Z, color, new(u + .004f, .995f));
        }
        for (int i = 0; i < 8; i++)
        {
            var p = new Vector3(.3f, 0, (i / 2 - 1.5f) * Bay + 3 + (i % 2 - .5f) * 1.4f);
            Light(p + 5.15f * Sun, Z * 1.13f, Sun * 5.15f, .055f, .5f);
        }
        var right = Vector3.Normalize(Vector3.Cross(shot.Target - shot.Eye, Y));
        for (int i = 0; i < _glows.Count; i++)
        {
            var (p, size) = _glows[i];
            var origin = p + .23f * size * Vector3.Normalize(shot.Eye - p);
            // Only the lamps flicker. The large rose gives a steady backlight.
            float light = size > 4 ? .32f : .24f + .026f * Sin(shot.Phase * 9 + i) + .014f * Sin(shot.Phase * 21 - i);
            Light(origin, right * size, Y * size, light);
        }
        for (int i = 0; i < _dust.Length; i++)
        {
            // Nearby motes drift at different rates. Whole cycles keep both
            // position and velocity continuous where the dolly loop repeats.
            var (s, c) = SinCos(shot.Phase * (1 + i % 3) + i * 2.4f);
            float shimmer = 2 * c * c - 1;
            var p = _dust[i] + new Vector3(.23f * s, .18f * c, .17f * Sin(shot.Phase + .4f * i));
            // Fade out nearby motes before they cover the lens on the return trip.
            float fade = Math.Clamp(Vector3.DistanceSquared(shot.Eye, p) - .64f, 0, 1);
            float r = .032f + .014f * c;
            float along = p.Z - Sun.Z * p.Y - 3;
            float beam = .5f - .5f * Cos(Tau * along / Bay);
            Light(p, r * right, r * Y, fade * (.14f + .86f * beam) * (.54f + .37f * shimmer));
        }
        _haze.MarkVerticesChanged();
    }
}
