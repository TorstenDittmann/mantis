using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Towers on the far shore and behind the town, as one mesh, with the picture of their lights that the water reflects.</summary>
internal static class Skyline
{
    private readonly record struct Tower(Vector3 Foot, Vector3 Size, float Turn, int Seed, int Style);
    public static readonly Vector3 Broadcast = new(-430, 0, -860);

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
        // The far shore curves around the bay to the west and north. It is highest behind the broadcast tower.
        for (int row = 0; row < 7; row++)
            for (int i = 0; i < 74; i++)
            {
                float t = (i + random.NextSingle() * .8f) / 74, a = float.Lerp(-.12f, 1.62f, t);
                float r = 460 + row * 58 + 34 * random.NextSingle();
                var at = new Vector3(110 - MathF.Cos(a) * r, 0, -560 - MathF.Sin(a) * r * 1.25f);
                float crest = MathF.Exp(-MathF.Pow((t - .3f) / .13f, 2)) + .75f * MathF.Exp(-MathF.Pow((t - .56f) / .07f, 2)) + .4f * MathF.Exp(-MathF.Pow((t - .84f) / .08f, 2));
                float height = 20 + 30 * random.NextSingle() + (row + 1) * 6 + crest * (45 + 150 * random.NextSingle() * random.NextSingle()) * (row > 0 ? 1 : .4f);
                height *= .55f + .9f * random.NextSingle();
                if (random.Next(6) == 0) continue;
                if (Vector3.Distance(at, Broadcast) < 62) continue;
                Add(at, 20 + 24 * random.NextSingle(), height, random.NextSingle() - .5f);
            }
        return towers;

        void Add(Vector3 at, float width, float height, float turn)
        {
            float depth = width * (.6f + .5f * random.NextSingle());
            int seed = random.Next(255), style = random.Next(4);
            towers.Add(new(at, new(width, height, depth), turn, seed, style));
            // Setbacks, plant rooms and crowns break up the tops.
            if (random.Next(3) > 0)
                towers.Add(new(at + new Vector3(0, height, 0), new(width * (.3f + .5f * random.NextSingle()), 3 + height * .22f * random.NextSingle(), depth * (.4f + .4f * random.NextSingle())), turn, seed, style));
        }
    }

    public static (Mesh Mesh, TextureMap Lights) Create(ShaderMaterial shading, Vector3 seenFrom)
    {
        var towers = Build();
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        const int width = 768, height = 96;
        var light = new Vector3[width * height];
        var random = new Random(8);
        foreach (var t in towers)
        {
            var turn = Matrix4x4.CreateRotationY(t.Turn) * Matrix4x4.CreateTranslation(t.Foot);
            var h = t.Size with { X = t.Size.X / 2, Z = t.Size.Z / 2 };
            var color = new Vector4(t.Seed / 255f, t.Style / 4f, 0, 1);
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
                    light[y * width + x] = tone * (.4f + .9f * random.NextSingle());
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
                if (up < 225) for (int k = -(int)(3 * (1 - up / 240)); k <= (int)(3 * (1 - up / 240)); k++) light[y * width + x + k] = new Vector3(1.6f, .62f, .22f);
            }
        }
        var pixels = new byte[width * height * 4];
        for (int i = 0; i < light.Length; i++)
            for (int c = 0; c < 3; c++) pixels[i * 4 + c] = (byte)(255 * MathF.Pow(Math.Clamp(light[i][c], 0, 1), 1 / 2.2f));
        for (int i = 3; i < pixels.Length; i += 4) pixels[i] = 255;
        return (new([.. vertices], [.. indices]) { Shading = shading }, new(new Atlas(width, height, pixels), WrapT: 33071, MinFilter: 9729));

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
