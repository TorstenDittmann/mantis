using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

internal sealed partial class Reef
{
    private sealed class Colony(Mesh mesh)
    {
        public readonly List<Instance> Items = [];
        public readonly List<Instance> Visible = [];

        public void Draw(Scene scene, Vector3 eye)
        {
            Visible.Clear();
            foreach (var item in Items)
            {
                Vector3 p = item.Model.Translation;
                float distance = Vector3.Distance(p, eye);
                var margin = new Vector3(item.Model.GetRow(0).Length() + item.Model.GetRow(1).Length());
                if (!Geometry.Visible(p - margin, p + margin, scene.ViewProjection)) continue;
                float fog = Math.Clamp((distance - 7) / 19, 0, 1);
                var color = Vector4.Lerp(item.Color, Color(0x1397af), fog);
                Visible.Add(new(item.Model, color));
            }
            if (Visible.Count != 0) scene.Add(mesh, Visible.ToArray());
        }
    }

    private readonly Dictionary<Mesh, Colony> _garden = [];
    private readonly Mesh _stone = Boulder();
    private readonly Mesh _cliff = Boulder(distant: true);
    private readonly Mesh _plate = Shelf();
    private readonly Mesh _sponge = Sponge();
    private readonly Mesh _fan = Fan();
    private readonly Mesh _leaf = Frond();

    public Reef()
    {
        // Leave a meandering blue channel in the lee of the outer reef.
        for (int i = 0; i < 56; i++)
        {
            float a = i * Tau / 56;
            float r = Range(21, 29);
            var p = new Vector3(Cos(a) * r, 0, Sin(a) * r);
            float h = Range(1.81f, 4.26f) + 1.78f * Sin(a * 8);
            Place(_cliff, p, new(Range(2, 5), h, Range(2, 5)), 0x21597b, a);
            for (int j = 0; j < 3; j++)
                Place(_cliff, p + new Vector3(Range(-2, 2), 0, Range(-2, 2)), new(1.6f, h * Range(1, 2), 1.6f),
                    0x173a5f, a, Range(-.31f, .31f));
        }
        for (int i = 0; i < 47; i++)
        {
            float a = i * 2.4f, r = i switch
            {
                < 6 => Range(.5f, 2.6f),
                < 17 => Range(3.2f, 5.5f),
                _ => Range(11.8f, 16.7f)
            };
            Atoll(Cos(a) * r, Sin(a) * r, Range(.66f, 1.32f));
        }
        for (int i = 0; i < 170; i++)
        {
            float a = i * 2.39f, r = Range(1, 17), size = Range(.07f, .57f);
            float x = Cos(a) * r, z = Sin(a) * r;
            var p = new Vector3(x, Bed(x, z), z);
            Place(_stone, p, new(size, size * .72f, size * 1.41f), 0x336676, a);
            if (i % 3 == 1)
                Place(_leaf, p, new(size * 1.2f), 0x35ba95, a);
        }
        ShadeBed();
    }

    private void Atoll(float x, float z, float size)
    {
        var anchor = new Vector3(x, Bed(x, z) - .16f, z);
        int hue = _rng.Next(3) switch { 0 => 0xff5365, 1 => 0xcf5cfa, _ => 0xff975a };
        for (int i = 0; i < 5; i++)
        {
            float a = i * 2.4f, d = i == 0 ? 0 : Range(.7f, 1.69f);
            var p = anchor + new Vector3(d * Cos(a), 0, d * Sin(a)) * size;
            float height = (i == 0 ? 1.86f : Range(.4f, 1.33f)) * size;
            float radius = Range(.76f, 1.16f) * size;
            Place(_stone, p, new(radius, height, radius), 0x244965, a, Range(-.24f, .24f));
            var top = p + Vector3.UnitY * height * .81f;
            float crown = Range(.47f, .89f) * size;
            if (i <= 1)
            {
                Place(_fan, top, new(crown), hue, Range(-1.14f, .71f), Range(-.34f, .34f));
                for (int j = 0; j < 4; j++)
                {
                    float s = crown * Range(.59f, .98f);
                    var q = top + new Vector3(Range(-.38f,.38f), -.12f, Range(.12f,.39f)) * radius;
                    Place(_sponge, q, new(s * .61f, s * Range(1, 1.6f), s * .61f), 0xffba4e, a, Range(-.48f,.48f));
                }
            }
            else if (i == 2)
                Place(_leaf, top, new(crown), 0x27b8a2, a);
            else
            {
                for (int j = 0; j < 5; j++)
                {
                    float b = a + 2.4f * j;
                    float scale = crown * Range(.6f, 1.09f);
                    var q = top + new Vector3(.38f * Cos(b), .075f * j, .38f * Sin(b)) * radius;
                    Place(_plate, q, new(scale), i == 3 ? 0xc965a0 : 0xf07254, b, Range(-.23f,.23f));
                }
            }
        }
    }

    private void Place(Mesh mesh, Vector3 p, Vector3 size, int color, float yaw, float roll = 0)
    {
        if (!_garden.TryGetValue(mesh, out var colony)) _garden[mesh] = colony = new(mesh);
        var transform = CreateScale(size) * CreateFromYawPitchRoll(yaw, 0, roll) * CreateTranslation(p);
        colony.Items.Add(new(transform, Color(color)));
    }

    private static Mesh Boulder(bool distant = false) => Grid(11, 7, (u, v) =>
    {
        float a = u * Tau, y = (v - .5f) * PI;
        float r = Cos(y) * (1 + .18f * Sin(a * 3 + y * 5) + .13f * Sin(a * 8 - y));
        return new(r * Cos(a), Sin(y), r * Sin(a));
    }, p =>
    {
        float l = .51f + .39f * Max(0, Vector3.Dot(p, Sun)) + p.Y * .26f;
        var light = new Vector4(l, l * (1 + .39f * p.Y), l * 1.14f, 1);
        // Scattering in the outer reef softens the silhouette and washes out the stone grain.
        return distant ? Vector4.Lerp(light, new(.41f, .51f, .68f, 1), .72f) : light;
    }, (u, v) => distant ? Vector2.Zero : new(.501f + u * .498f, .001f + .496f * v));

    private static Mesh Shelf() => Grid(24, 7, (u, v) =>
    {
        float a = u * Tau;
        float r = v * (.84f + .07f * Sin(a * 5) + .069f * Sin(a * 9));
        return new(r * Sin(a), v * v * .27f + .056f * Cos(a * 7) * v, r * Cos(a));
    }, p => new Vector4(.39f, .18f, .44f, 1) + new Vector4(1.24f, 1.14f, 1.48f, 0) * p.Length()
        + new Vector4(.37f, .89f, 1.05f, 0) * Math.Clamp((p.Length() - .72f) * 8, 0, 1),
        (u,v) => new(.501f + u*.498f, .501f + .496f*v));

    private static Mesh Sponge() => Grid(9, 5, (u, v) =>
    {
        float r = v switch { < .19f => .19f, < .52f => .25f, < .76f => .36f, < .91f => .22f, _ => 0 };
        float y = v switch { < .58f => 2 * v, < .91f => 1, _ => .45f };
        return new(r * Cos(u * Tau), y, r * Sin(u * Tau));
    }, p => Vector4.Lerp(Color(0x442449), Color(0xffeecc), p.Y * Min(1, 3.3f * new Vector2(p.X,p.Z).Length())));

    private static Mesh Fan()
    {
        List<Vertex> v = [];
        List<uint> triangles = [];
        var rng = new Random(712);
        void Branch(Vector3 start, float angle, float length, int generation)
        {
            var edge = new Vector3(Sin(angle), Cos(angle), .44f * rng.NextSingle() - .22f);
            Vector3 end = start + edge * length;
            Vector3 side = Vector3.Normalize(Vector3.Cross(Vector3.UnitZ, edge));
            Vector3 outwards = Vector3.Cross(side, edge);
            uint first = (uint)v.Count;
            for (int i = 0; i < 5; i++)
            {
                float a = i * Tau / 5;
                var r = (side * Cos(a) + outwards * Sin(a)) * length;
                float sun = .74f + .25f * Sin(a);
                var tint = new Vector4(sun, sun, sun, 1);
                v.Add(new(start + r * .158f, default, tint * Color(generation == 0 ? 0x773044 : 0xec827f), default));
                v.Add(new(end + r * .117f, default, generation >= 4 ? new(1.4f,1.95f,1.34f,1) : tint, default));
                uint u = first + 2u * (uint)i, w = first + 2u * (uint)((i + 1) % 5);
                triangles.AddRange([u, u+1, w, w, u+1, w+1]);
            }
            if (generation == 4) return;
            float speed = length * .76f;
            Branch(end, angle * .72f + .12f * (rng.NextSingle() - .5f), speed, generation + 1);
            Branch(end, angle + .68f, .92f * speed, generation + 1);
            if (generation < 3 || rng.Next(2) == 0)
                Branch(end, angle - .61f, speed, generation + 1);
        }
        Branch(default, 0, .467f, 0);
        return new(v.ToArray(), triangles.ToArray());
    }

    private static Mesh Frond() => Grid(2, 36, (u, v) =>
    {
        float s = v * 6, y = s - MathF.Floor(s);
        float a = MathF.Floor(s) * 2.399f;
        float w = (u - .5f) * .31f * Sin(y * PI);
        return new(w * Cos(a) + .5f * y * Sin(a) + .16f * Sin(y * Tau),
            y * (1.24f + .19f * Cos(a * 3)), .44f * y * Cos(a) - w * Sin(a));
    }, p => Vector4.Lerp(Color(0x162776), Color(0xaafba8), p.Y));
}
