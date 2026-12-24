using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Towers on the far shore and behind the town, as one mesh, with the picture of their lights that the water reflects.</summary>
internal static class Skyline
{
    private readonly record struct Tower(Vector3 Foot, Vector3 Size, float Turn, int Seed, int Style);
    public static readonly Vector3 Broadcast = new(-430, 0, -860);

    public const float ShoreFrom = -.95f, ShoreTo = 4;
    /// <summary>A place on the far shore, so many metres from the water.</summary>
    public static Vector3 Shore(float a, float inland) => new(110 - MathF.Cos(a) * (440 + inland), 0, -560 - MathF.Sin(a) * (440 + inland) * 1.25f);

    private static List<Tower> Build()
    {
        var random = new Random(41);
        var towers = new List<Tower>();
        // Around the town, so that no street ends in nothing.
        for (int ring = 0; ring < 5; ring++)
            for (int i = 0; i < 46; i++)
            {
                float a = MathF.Tau * (i + random.NextSingle() * .7f) / 46, r = 215 + ring * 62 + 40 * random.NextSingle();
                var at = new Vector3(MathF.Cos(a) * r * 1.06f, 0, -46 + MathF.Sin(a) * r);
                if (at.Z < Town.Quay + 34 || MathF.Abs(at.X) < 178 && at.Z < 96 || MathF.Abs(at.X - Town.Highway) < 26) continue;
                Add(at, 18 + 26 * random.NextSingle(), 24 + 46 * random.NextSingle() + ring * 13 * random.NextSingle(), 0);
            }
        // The far shore curves around the bay from the west over the north to the east. It is highest behind the broadcast tower.
        for (int row = 0; row < 8; row++)
            for (int i = 0; i < 190; i++)
            {
                float t = (i + random.NextSingle() * .8f) / 190, a = ShoreFrom + (ShoreTo - ShoreFrom) * t;
                var at = Shore(a, 34 + row * 56 + 34 * random.NextSingle());
                float Peak(float where, float wide) => MathF.Exp(-MathF.Pow((a - where) / wide, 2));
                float crest = Peak(.42f, .2f) + .75f * Peak(.86f, .12f) + .55f * Peak(1.36f, .13f) + .3f * Peak(2.4f, .3f);
                float height = 16 + 26 * random.NextSingle() + row * 6 + crest * (45 + 160 * random.NextSingle() * random.NextSingle()) * (row > 0 ? 1 : .3f);
                height *= .55f + .9f * random.NextSingle();
                if (random.Next(6) == 0 || at.Z > Town.Quay - 40 && at.X > -420 || Vector3.Distance(at, Broadcast) < 62) continue;
                Add(at, 17 + 22 * random.NextSingle(), height, random.NextSingle() * .5f - a);
            }
        return towers;

        void Add(Vector3 at, float width, float height, float turn)
        {
            float depth = width * (.6f + .5f * random.NextSingle());
            int seed = random.Next(255), style = random.Next(6);
            if (height < 34)
            {
                towers.Add(new(at, new(width, height, depth), turn, seed, style));
                if (random.Next(2) == 0) towers.Add(new(at + new Vector3(0, height, 0), new(width * .3f, 3.5f, depth * .4f), turn, seed, 6));
                return;
            }
            // A foot, a shaft with setbacks, and a crown with its machines, a lit band or a mast.
            var foot = at;
            int steps = 1 + random.Next(3);
            float w = width, d = depth, left = height;
            if (random.Next(3) == 0) towers.Add(new(at, new(width * 1.35f, 9 + 9 * random.NextSingle(), depth * 1.35f), turn, seed + 1, (style + 1) % 6));
            for (int k = 0; k < steps; k++)
            {
                float part = k == steps - 1 ? left : left * (.45f + .3f * random.NextSingle());
                towers.Add(new(foot, new(w, part, d), turn, seed, style));
                foot.Y += part;
                left -= part;
                w *= .68f + .22f * random.NextSingle();
                d *= .68f + .22f * random.NextSingle();
            }
            int crown = random.Next(4);
            towers.Add(new(foot, new(w * .9f, 2.5f, d * .9f), turn, seed, crown == 0 ? 7 : 6));
            towers.Add(new(foot + new Vector3(0, 2.5f, 0), new(w * .55f, 3 + 4 * random.NextSingle(), d * .5f), turn, seed, 6));
            if (crown == 1 && height > 60) towers.Add(new(foot, new(1.1f, height * .22f, 1.1f), turn, seed, 6));
        }
    }

    public static (Mesh Mesh, TextureMap Lights) Create(ShaderMaterial shading, Vector3 seenFrom)
    {
        var towers = Build();
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        const int width = 2048, height = 192;
        var light = new Vector3[width * height];
        var random = new Random(8);
        foreach (var t in towers)
        {
            var turn = Matrix4x4.CreateRotationY(t.Turn) * Matrix4x4.CreateTranslation(t.Foot);
            var h = t.Size with { X = t.Size.X / 2, Z = t.Size.Z / 2 };
            var color = new Vector4(t.Seed / 255f, t.Style / 8f, 0, 1);
            Quad(new(-h.X, 0, h.Z), new(h.X, 0, h.Z), h.Y, t.Size.X);
            Quad(new(h.X, 0, h.Z), new(h.X, 0, -h.Z), h.Y, t.Size.Z);
            Quad(new(h.X, 0, -h.Z), new(-h.X, 0, -h.Z), h.Y, t.Size.X);
            Quad(new(-h.X, 0, -h.Z), new(-h.X, 0, h.Z), h.Y, t.Size.Z);
            uint k = (uint)vertices.Count;
            foreach (var p in (Vector3[])[new(-h.X, h.Y, h.Z), new(h.X, h.Y, h.Z), new(h.X, h.Y, -h.Z), new(-h.X, h.Y, -h.Z)])
                vertices.Add(new(Vector3.Transform(p, turn), Vector3.UnitY, color, default));
            indices.AddRange([k, k + 1, k + 2, k, k + 2, k + 3]);
            if (t.Size.Y + t.Foot.Y > 75)
                foreach (int s in (int[])[-1, 1]) Lamp(Vector3.Transform(new(h.X * s, h.Y + .8f, h.Z * s), turn), t.Seed);

            var to = t.Foot - seenFrom;
            float away = MathF.Sqrt(to.X * to.X + to.Z * to.Z), azimuth = MathF.Atan2(to.X, -to.Z) / MathF.Tau + .5f, half = MathF.Atan2(t.Size.X * .55f, away) / MathF.Tau;
            float low = (t.Foot.Y - seenFrom.Y) / away, high = (t.Foot.Y + t.Size.Y - seenFrom.Y) / away;
            var tone = Vector3.Lerp(new(1, .6f, .27f), new(.72f, .87f, 1), t.Style is 0 or 2 ? .8f * random.NextSingle() : .25f * random.NextSingle()) * (.25f + .5f * random.NextSingle());
            for (int x = (int)((azimuth - half) * width); x <= (int)((azimuth + half) * width); x++)
                for (int y = 0; y < height; y++)
                {
                    float up = (1 - (y + .5f) / height) * .6f;
                    if (up < low || up > high || x < 0 || x >= width) continue;
                    light[y * width + x] = tone * (.3f + 1.1f * MathF.Pow(random.NextSingle(), 3));
                }

            void Quad(Vector3 a, Vector3 b, float up, float length)
            {
                uint q = (uint)vertices.Count;
                var normal = Vector3.TransformNormal(Vector3.Normalize(new Vector3(-(b - a).Z, 0, (b - a).X)), turn);
                normal = Vector3.Dot(normal, Vector3.TransformNormal(a + b, turn)) < 0 ? -normal : normal;
                float foot = t.Foot.Y;
                vertices.Add(new(Vector3.Transform(a, turn), normal, color, new(0, foot)));
                vertices.Add(new(Vector3.Transform(b, turn), normal, color, new(length, foot)));
                vertices.Add(new(Vector3.Transform(b + new Vector3(0, up, 0), turn), normal, color, new(length, foot + up)));
                vertices.Add(new(Vector3.Transform(a + new Vector3(0, up, 0), turn), normal, color, new(0, foot + up)));
                indices.AddRange([q, q + 1, q + 2, q, q + 2, q + 3]);
            }
        }
        // The broadcast tower is floodlit.
        {
            var to = Broadcast - seenFrom;
            float away = new Vector2(to.X, to.Z).Length();
            int x = (int)((MathF.Atan2(to.X, -to.Z) / MathF.Tau + .5f) * width);
            for (int y = 0; y < height; y++)
            {
                float up = (1 - (y + .5f) / height) * .6f * away;
                if (up < 225) for (int k = -(int)(5 * (1 - up / 240)); k <= (int)(5 * (1 - up / 240)); k++) light[y * width + x + k] = new Vector3(1.6f, .62f, .22f);
            }
        }
        // The water never shows a single window, so the picture is soft.
        for (int pass = 0; pass < 2; pass++)
        {
            var soft = new Vector3[light.Length];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    Vector3 sum = default;
                    for (int k = -2; k <= 2; k++) sum += pass == 0 ? light[y * width + (x + k + width) % width] : light[Math.Clamp(y + k, 0, height - 1) * width + x];
                    soft[y * width + x] = sum / 5;
                }
            light = soft;
        }
        var pixels = new byte[width * height * 4];
        for (int i = 0; i < light.Length; i++)
            for (int c = 0; c < 3; c++) pixels[i * 4 + c] = (byte)(255 * MathF.Pow(Math.Clamp(light[i][c], 0, 1), 1 / 2.2f));
        for (int i = 3; i < pixels.Length; i += 4) pixels[i] = 255;
        // The land they stand on: a wall at the water, a street along it, and the ground behind.
        const int parts = 96;
        for (int i = 0; i < parts; i++)
        {
            float a = ShoreFrom + (ShoreTo - ShoreFrom) * i / parts, b = ShoreFrom + (ShoreTo - ShoreFrom) * (i + 1) / parts;
            Land(Shore(a, 0) - new Vector3(0, 3, 0), Shore(b, 0) - new Vector3(0, 3, 0), Shore(b, 0) + new Vector3(0, 1.6f, 0), Shore(a, 0) + new Vector3(0, 1.6f, 0));
            Land(Shore(a, 0) + new Vector3(0, 1.6f, 0), Shore(b, 0) + new Vector3(0, 1.6f, 0), Shore(b, 1500) + new Vector3(0, 1.6f, 0), Shore(a, 1500) + new Vector3(0, 1.6f, 0));
            // Trees on the promenade are one dark crown after another, with a lamp between them.
            for (int k = 0; k < 5; k++)
            {
                float at = a + (b - a) * (k + random.NextSingle() * .6f) / 5;
                var foot = Shore(at, 9 + 5 * random.NextSingle()) + new Vector3(0, 1.5f, 0);
                Crown(foot, 3.5f + 3 * random.NextSingle(), 6 + 5 * random.NextSingle(), random.Next(255));
                if (k % 2 == 0) Lantern(Shore(at, 4) + new Vector3(0, 8.5f, 0));
            }
        }
        return (new([.. vertices], [.. indices]) { Shading = shading }, new(new Atlas(width, height, pixels), WrapT: 33071, MinFilter: 9987));

        void Land(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            uint k = (uint)vertices.Count;
            var normal = Vector3.Normalize(Vector3.Cross(b - a, c - a));
            if (normal.Y < -.1f || MathF.Abs(normal.Y) < .1f && Vector3.Dot(normal, new Vector3(110, 0, -560) - a) < 0) normal = -normal;
            foreach (var v in (Vector3[])[a, b, c, d]) vertices.Add(new(v, normal, new(.5f, 6 / 8f, 0, 1), new(v.X + v.Z, v.Y)));
            indices.AddRange([k, k + 1, k + 2, k, k + 2, k + 3]);
        }
        void Crown(Vector3 foot, float wide, float tall, int seed)
        {
            const int n = 7;
            uint k = (uint)vertices.Count;
            var color = new Vector4(seed / 255f, 0, .3f, 1);
            foreach (var (up, out_) in ((float, float)[])[(.2f, .55f), (.55f, 1), (.85f, .6f)])
                for (int i = 0; i < n; i++)
                {
                    float a = MathF.Tau * i / n, r = wide * out_ * (.75f + .5f * random.NextSingle());
                    var side = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
                    vertices.Add(new(foot + side * r + new Vector3(0, tall * up, 0), Vector3.Normalize(side + new Vector3(0, up - .3f, 0)), color, default));
                }
            vertices.Add(new(foot + new Vector3(0, tall, 0), Vector3.UnitY, color, default));
            for (uint ring = 0; ring < 2; ring++)
                for (uint i = 0; i < n; i++)
                {
                    uint a = k + ring * n + i, b = k + ring * n + (i + 1) % n;
                    indices.AddRange([a, a + n, b, b, a + n, b + n]);
                }
            for (uint i = 0; i < n; i++) indices.AddRange([k + 2 * n + i, k + 3 * n, k + 2 * n + (i + 1) % n]);
        }
        void Lantern(Vector3 at)
        {
            uint k = (uint)vertices.Count;
            var color = new Vector4(0, 0, .6f, 1);
            Vector3[] p = [at + new Vector3(0, .5f, 0), at + new Vector3(.45f, 0, 0), at + new Vector3(0, 0, .45f), at - new Vector3(.45f, 0, 0), at - new Vector3(0, 0, .45f)];
            foreach (var v in p) vertices.Add(new(v, Vector3.Normalize(v - at), color, default));
            indices.AddRange([k, k + 2, k + 1, k, k + 3, k + 2, k, k + 4, k + 3, k, k + 1, k + 4]);
        }

        void Lamp(Vector3 at, int seed)
        {
            uint k = (uint)vertices.Count;
            var color = new Vector4(seed / 255f, 0, 1, 1);
            Vector3[] p = [at + new Vector3(0, 1.1f, 0), at + new Vector3(.8f, 0, 0), at + new Vector3(0, 0, .8f), at - new Vector3(.8f, 0, 0), at - new Vector3(0, 0, .8f)];
            foreach (var v in p) vertices.Add(new(v, Vector3.Normalize(v - at), color, default));
            indices.AddRange([k, k + 2, k + 1, k, k + 3, k + 2, k, k + 4, k + 3, k, k + 1, k + 4]);
        }
    }
}
