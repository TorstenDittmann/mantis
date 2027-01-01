using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Shape;

namespace MantisProject;

/// <summary>The deck with its paint and its towers, and the desert around it. Everything here stands still.</summary>
internal static class Desert
{
    private static readonly Vector4 Cream = Rgb(.78f, .7f, .55f), Coral = Rgb(.8f, .13f, .03f), Slate = Rgb(.035f, .085f, .1f), Under = Rgb(.02f, .035f, .04f),
        Steel = Rgb(.62f, .56f, .45f);

    /// <summary>Rocks as middle, radius and height. They keep clear of the deck.</summary>
    public static readonly (Vector2 At, float Radius, float Height)[] Rocks = Place();

    private static (Vector2, float, float)[] Place()
    {
        var leap = Track.At((Track.Place("leap") + Track.Place("touchdown")) / 2).Position;
        // Two of them make the canyon below the last jump. The others are strewn about.
        var rocks = new List<(Vector2 At, float Radius, float Height)>
        {
            (new(leap.X - 2, leap.Z + 45), 31, 62), (new(leap.X + 6, leap.Z - 43), 28, 50), (new(150, 40), 40, 74)
        };
        var dice = new SeededRandom(41);
        for (int tries = 0; tries < 900 && rocks.Count < 36; tries++)
        {
            float far = rocks.Count < 20 ? 260 : 620;
            var at = new Vector2(dice.Range(-far - 60, far), dice.Range(-far * .8f + 90, far * .8f + 120));
            float radius = dice.Range(16, 52) * (far > 300 ? 1.5f : 1), height = radius * dice.Range(1.2f, 2.3f);
            bool free = rocks.All(r => Vector2.Distance(r.At, at) > (r.Radius + radius) * 1.25f);
            for (int i = 0; free && i < Track.Slices.Length; i += 8)
                free = Vector2.Distance(new(Track.Slices[i].Position.X, Track.Slices[i].Position.Z), at) > radius * 1.45f + 16;
            if (free) rocks.Add((at, radius, height));
        }
        return [.. rocks];
    }

    // The ground is flat where a car can fall, because the physics knows only a plane.
    private static float Dune(Vector2 p)
    {
        float near = float.PositiveInfinity;
        for (int i = 0; i < Track.Slices.Length; i += 24) near = MathF.Min(near, Vector2.Distance(new(Track.Slices[i].Position.X, Track.Slices[i].Position.Z), p));
        float wild = Easing.Smooth((near - 60) / 160);
        float ridge = 1 - MathF.Abs(SeededNoise.Gradient(p * new Vector2(.004f, .009f) + new Vector2(SeededNoise.Fractal(p * .003f, 2, 5)), 9));
        return wild * (ridge * ridge * 15 + SeededNoise.Fractal(p * .012f, 3, 4) * 4 - 7);
    }

    public static Mesh Sand()
    {
        const int Count = 180;
        const float Cell = 11;
        var vertices = new Vertex[(Count + 1) * (Count + 1)];
        var heights = new float[vertices.Length];
        Vector2 At(int i, int j) => new((i - Count / 2) * Cell - 20, (j - Count / 2) * Cell + 150);
        for (int j = 0, n = 0; j <= Count; j++) for (int i = 0; i <= Count; i++) heights[n++] = Dune(At(i, j));
        for (int j = 0, n = 0; j <= Count; j++)
            for (int i = 0; i <= Count; i++, n++)
            {
                var p = At(i, j);
                float H(int x, int y) => heights[Math.Clamp(y, 0, Count) * (Count + 1) + Math.Clamp(x, 0, Count)];
                var normal = Vector3.Normalize(new(H(i - 1, j) - H(i + 1, j), 2 * Cell, H(i, j - 1) - H(i, j + 1)));
                float tone = SeededNoise.Fractal(p * .02f, 4, 77), stony = Easing.Smooth(SeededNoise.Fractal(p * .009f, 3, 78) * 2 - .1f);
                var color = Vector3.Lerp(new Vector3(.62f, .33f, .16f), new(.4f, .19f, .1f), stony) * (1 + .35f * tone);
                vertices[n] = new(new(p.X, heights[n], p.Y), normal, new(color, 1), p / 24);
            }
        var indices = new uint[Count * Count * 6];
        for (int j = 0, n = 0; j < Count; j++)
            for (int i = 0; i < Count; i++)
            {
                uint a = (uint)(j * (Count + 1) + i), b = a + 1, c = a + Count + 1, d = c + 1;
                foreach (uint v in (ReadOnlySpan<uint>)[a, c, b, b, c, d]) indices[n++] = v;
            }
        return new(vertices, indices) { Material = new PbrMaterial(Vector4.One, 0, .95f) };
    }

    // One tower of layered rock. Hard layers stand out, soft ones have crumbled, and rubble lies at the foot.
    public static Mesh Rock(int index)
    {
        var (at, radius, height) = Rocks[index];
        const int Sides = 88, Rows = 60;
        uint seed = (uint)index * 31 + 7;
        var points = new Vector3[(Rows + 2) * (Sides + 1)];
        var colors = new Vector4[points.Length];
        for (int row = 0; row <= Rows + 1; row++)
        {
            float t = MathF.Min(1, row / (float)Rows), y = t * height;
            // The height of a layer is the same in every rock of the desert.
            float layer = SeededNoise.Value(y * .16f, 3), thin = SeededNoise.Value(y * .85f, 4);
            float step = Easing.Smooth((layer - .35f) * 3.2f);
            for (int side = 0; side <= Sides; side++)
            {
                float angle = MathF.Tau * (side % Sides) / Sides;
                var (sin, cos) = MathF.SinCos(angle);
                var around = new Vector3(cos, 0, sin) * radius * .045f;
                float gully = MathF.Abs(SeededNoise.Fractal(around * 1.3f + new Vector3(0, y * .006f, 0), 4, seed));
                float lump = SeededNoise.Fractal(around * .5f, 2, seed + 1);
                float foot = MathF.Exp(-y / (height * .09f + 2));
                float r = radius * (.74f + .12f * step + .035f * thin + .34f * lump - .42f * gully * (1 - foot) - .12f * t + .55f * foot * (1 + .3f * lump));
                if (row > Rows) r *= .0f;
                float top = row >= Rows ? SeededNoise.Fractal(around * 2, 2, seed + 2) * 2 : 0;
                int n = row * (Sides + 1) + side;
                points[n] = new(at.X + cos * r, y - 1 + top, at.Y + sin * r);
                var hard = Vector3.Lerp(new(.55f, .2f, .08f), new(.68f, .38f, .2f), thin);
                var soft = Vector3.Lerp(new(.36f, .11f, .06f), new(.5f, .23f, .14f), thin);
                var color = Vector3.Lerp(Vector3.Lerp(soft, hard, step), new(.55f, .29f, .15f), foot) * (1.05f - .9f * MathF.Min(.6f, gully) * (1 - foot));
                colors[n] = new(color * (.9f + .2f * SeededNoise.At(side % Sides, row, 0, seed)), 1);
            }
        }
        var normals = new Vector3[points.Length];
        var indices = new List<uint>();
        for (int row = 0; row <= Rows; row++)
            for (int side = 0; side < Sides; side++)
            {
                int a = row * (Sides + 1) + side, b = a + 1, c = a + Sides + 1, d = c + 1;
                foreach (var (i, j, k) in ((int, int, int)[])[(a, c, b), (b, c, d)])
                {
                    var n = Vector3.Cross(points[j] - points[i], points[k] - points[i]);
                    if (n.LengthSquared() < 1e-9f) continue;
                    indices.AddRange([(uint)i, (uint)j, (uint)k]);
                    normals[i] += n; normals[j] += n; normals[k] += n;
                }
            }
        for (int row = 0; row <= Rows + 1; row++)
        {
            int first = row * (Sides + 1), last = first + Sides;
            normals[first] = normals[last] = normals[first] + normals[last];
        }
        return new([.. points.Select((p, i) => new Vertex(p, normals[i] == default ? Vector3.UnitY : Vector3.Normalize(normals[i]), colors[i], default))], [.. indices])
        { Material = new PbrMaterial(Vector4.One, 0, .92f) };
    }

    // Across one road width. Darker rubber marks follow the lanes, with finer aggregate in the paint.
    private static TextureMap Asphalt()
    {
        const int Size = 512;
        var pixels = new byte[Size * Size * 4];
        for (int row = 0; row < Size; row++)
        {
            float angle = row * (MathF.Tau / Size);
            float drift = .019f * MathF.Sin(angle) + .012f * MathF.Sin(angle * 2 + .8f);
            for (int column = 0; column < Size; column++)
            {
                float lane = MathF.Abs(column * (2f / Size) - 1 + drift);
                float wheel = MathF.Abs(MathF.Abs(lane - .44f) - .17f);
                float rubber = 1 - Easing.Smooth(wheel / .105f);
                float grain = SeededNoise.At(column, row, 17);
                float worn = rubber * (.06f + .08f * SeededNoise.At(column, 61));
                float tone = .84f + .18f * grain - worn * (.8f + .2f * MathF.Sin(angle * 3));
                int i = (row * Size + column) * 4;
                pixels[i] = pixels[i + 1] = pixels[i + 2] = (byte)(255 * MathF.Min(tone, 1));
                pixels[i + 3] = 255;
            }
        }
        return new(new Atlas(Size, Size, pixels), Anisotropy: 8);
    }

    /// <summary>The deck: painted panels, kerbs of two colors, the slab below and the marks at the line, the jumps and the bends.</summary>
    public static Mesh Deck()
    {
        var shape = new Shape();
        var slices = Track.Slices;
        const int Skip = 2;
        for (int i = 0; i + Skip < slices.Length; i += Skip)
        {
            Slice a = slices[i], b = slices[i + Skip];
            if (!a.Deck || !b.Deck) continue;
            float along = i * Track.Step;
            int panel = (int)(along / 4);
            float tone = 1.07f + .20f * SeededNoise.At(panel, 1) - (i % 8 == 0 ? .05f : 0);
            bool lip = !slices[Math.Min(slices.Length - 1, i + 8)].Deck || i >= 8 && !slices[i - 8].Deck;
            var deck = (Slate * tone) with { W = 1 };
            bool dash = panel % 2 == 0;
            Strip(1, .955f, Slate);
            Strip(.955f, .915f, Cream);
            Strip(.915f, .02f, deck);
            Strip(.02f, -.02f, dash ? Cream : deck);
            Strip(-.02f, -.915f, deck);
            Strip(-.915f, -.955f, Cream);
            Strip(-.955f, -1, Slate);
            if (lip)
                for (int k = 0; k < 8; k++)
                    if ((k + i / Skip) % 2 == 0) Paint(k / 4f - 1, k / 4f - .75f, Coral);

            bool kerb = a.Kerb && b.Kerb;
            var block = (int)(along / 3) % 2 == 0 ? Coral : Cream;
            float top = kerb ? Track.KerbHeight : .02f, wide = kerb ? .4f : .12f;
            foreach (int side in (ReadOnlySpan<int>)[-1, 1])
            {
                Vector3 P(Slice s, float beyond, float above) => s.At(side * (s.Half + beyond), above);
                Vector3 inward = a.Left * -side, inwardB = b.Left * -side;
                var edge = kerb ? block : Cream;
                if (kerb) shape.Quad(P(a, 0, 0), P(a, .06f, top), P(b, .06f, top), P(b, 0, 0), inward, inwardB, block, block);
                shape.Quad(P(a, .06f, top), P(a, wide, top), P(b, wide, top), P(b, .06f, top), a.Up, b.Up, edge, edge);
                shape.Quad(P(a, wide, top), P(a, wide, -.5f), P(b, wide, -.5f), P(b, wide, top), -inward, -inwardB, edge, edge);
            }
            shape.Quad(a.At(-a.Half - .4f, -.5f), a.At(a.Half + .4f, -.5f), b.At(b.Half + .4f, -.5f), b.At(-b.Half - .4f, -.5f), -a.Up, -b.Up, Under, Under);
            // The ends of the deck at a gap.
            if (i >= 1 && !slices[i - 1].Deck) End(a, false);
            if (i + 2 * Skip < slices.Length && !slices[i + 2 * Skip].Deck) End(b, true);

            void Strip(float left, float right, Vector4 color) =>
                shape.Quad(a.At(a.Half * right), a.At(a.Half * left), b.At(b.Half * left), b.At(b.Half * right), a.Up, b.Up, color, color,
                    new((1 + right) * .5f, along / 12, (1 + left) * .5f, (along + Skip * Track.Step) / 12));
            void Paint(float right, float left, Vector4 color) =>
                shape.Quad(a.At(a.Half * right * .91f, .012f), a.At(a.Half * left * .91f, .012f), b.At(b.Half * left * .91f, .012f), b.At(b.Half * right * .91f, .012f), a.Up, b.Up, color, color);
        }

        // Chevrons that show the way before and through the bends.
        foreach (var (from, to, turn) in ((float, float, int)[])[(Track.Place("sweep") - 30, Track.Place("kicker") - 20, 1), (Track.Place("helix") - 24, Track.Place("loop") - 70, -1)])
            for (float s = from; s < to; s += 13) Chevron(s, turn);
        foreach (string jump in (ReadOnlySpan<string>)["kicker", "launch"])
            for (int k = 0; k < 3; k++) Arrow(Track.Place(jump) - 14 + k * 9);
        Squares(Track.Start + 3.5f, 2);
        Squares(Track.Finish, 5);
        return shape.Mesh(new(Vector4.One, 0, .76f), Asphalt());

        void End(Slice s, bool front)
        {
            Vector3 a = s.At(s.Half + .4f, 0), b = s.At(-s.Half - .4f, 0), c = s.At(-s.Half - .4f, -.5f), d = s.At(s.Half + .4f, -.5f);
            if (front) shape.Quad(a, b, c, d, Coral);
            else shape.Quad(a, d, c, b, Coral);
        }

        void Mark(float along, float left, float forward, float back, float width, Vector4 color)
        {
            // A slanted stroke that follows the deck in short pieces.
            const int Parts = 4;
            for (int k = 0; k < Parts; k++)
            {
                float t0 = k / (float)Parts, t1 = (k + 1f) / Parts;
                Vector3 P(float t, float w) => Track.At(along + float.Lerp(back, forward, t) + w).At(float.Lerp(left, 0, t), .02f);
                Vector3 a = P(t0, 0), b = P(t1, 0), c = P(t1, width), d = P(t0, width), up = Track.At(along).Up;
                shape.Quad(a, b, c, d, up, up, color, color);
            }
        }
        void Arrow(float along)
        {
            Mark(along, 2.4f, 2.5f, 0, 1.2f, Coral);
            Mark(along, -2.4f, 2.5f, 0, 1.2f, Coral);
        }
        void Chevron(float along, int turn)
        {
            var slice = Track.At(along);
            for (int k = 0; k < 2; k++)
            {
                float edge = -turn * (slice.Half - 1.1f), tip = edge + turn * 1.6f;
                Vector3 P(float left, float ahead) => Track.At(along + k * 2.4f + ahead).At(left, .02f);
                foreach (int way in (ReadOnlySpan<int>)[-1, 1])
                {
                    Vector3 a = P(edge, way * 1.8f), b = P(tip, 0), c = P(tip + turn * .9f, 0), d = P(edge + turn * .9f, way * 1.8f);
                    shape.Quad(a, b, c, d, slice.Up, slice.Up, Coral, Coral);
                }
            }
        }
        void Squares(float along, int rows)
        {
            for (int row = 0; row < rows; row++)
            {
                Slice a = Track.At(along + row), b = Track.At(along + row + 1);
                int count = (int)(a.Half * 2);
                for (int k = 0; k < count; k++)
                {
                    float right = a.Half - k * 2 * a.Half / count, left = right - 2 * a.Half / count;
                    var color = (k + row) % 2 == 0 ? Rgb(.85f, .83f, .78f) : Rgb(.02f, .02f, .02f);
                    shape.Quad(a.At(left, .02f), a.At(right, .02f), b.At(right, .02f), b.At(left, .02f), a.Up, b.Up, color, color);
                }
            }
        }
    }

    /// <summary>Trestles below the deck, frames beside the loop, arches and flags.</summary>
    public static Mesh Towers()
    {
        var shape = new Shape();
        var slices = Track.Slices;
        for (int i = 20; i < slices.Length; i += 44)
        {
            var s = slices[i];
            if (!s.Deck || s.Up.Y < .75f || !Clear(i)) continue;
            Vector3 left = s.At(s.Half * .7f, -.5f), right = s.At(-s.Half * .7f, -.5f), side = Vector3.Normalize(s.Left with { Y = 0 });
            Vector3 footL = (left + side * left.Y * .09f) with { Y = -1 }, footR = (right - side * right.Y * .09f) with { Y = -1 };
            shape.Bar(left, footL, .5f, Steel);
            shape.Bar(right, footR, .5f, Steel);
            int levels = Math.Max(1, (int)(left.Y / 11));
            for (int k = 0; k < levels; k++)
            {
                float t0 = k / (float)levels, t1 = (k + 1f) / levels;
                Vector3 a = Vector3.Lerp(left, footL, t0), b = Vector3.Lerp(right, footR, t0), c = Vector3.Lerp(left, footL, t1), d = Vector3.Lerp(right, footR, t1);
                shape.Bar(a, b, .28f, Steel);
                shape.Bar(a, d, .16f, Steel);
                shape.Bar(b, c, .16f, Steel);
            }
            shape.Box(footL with { Y = .2f }, new(2, 1.4f, 2), Rgb(.4f, .33f, .27f));
            shape.Box(footR with { Y = .2f }, new(2, 1.4f, 2), Rgb(.4f, .33f, .27f));
        }
        // The loop hangs in frames that stand wide enough for the deck to pass between their legs.
        int from = (int)(Track.Place("loop") / Track.Step), to = (int)((Track.Place("chicane") - 40) / Track.Step);
        for (int i = from; i < to; i += 6)
        {
            var s = slices[i];
            if (s.Up.Y > .25f || i % 18 != from % 18) continue;
            foreach (int side in (ReadOnlySpan<int>)[-1, 1])
            {
                var edge = s.At(side * (s.Half + .5f), -.25f);
                var foot = edge + new Vector3(0, -edge.Y - 1, side * edge.Y * .36f);
                shape.Bar(edge, foot, .55f, Steel);
            }
            shape.Bar(s.At(s.Half + .5f, -.45f), s.At(-s.Half - .5f, -.45f), .45f, Steel);
        }
        Arch(Track.Start + 30, "SWITCHBACK");
        Arch(Track.Finish, "FINISH");
        for (int i = 60; i < slices.Length - 40; i += 52)
        {
            var s = slices[i];
            if (!s.Deck || s.Up.Y < .8f) continue;
            foreach (int side in (ReadOnlySpan<int>)[-1, 1])
            {
                Vector3 foot = s.At(side * (s.Half + .55f), -.3f), top = foot + new Vector3(0, 4.6f, 0);
                shape.Bar(foot, top, .09f, Cream);
                shape.Box((top + new Vector3(0, -.75f, 0)) - s.Ahead * .62f, new(.03f, 1.2f, 1.2f), i / 52 % 2 == 0 ? Coral : Rgb(.03f, .42f, .44f),
                    Matrix4x4.CreateFromQuaternion(s.Rotation));
            }
        }
        return shape.Mesh(new(Vector4.One, 0, .55f));

        // Nothing of the deck lies below this place.
        static bool Clear(int index)
        {
            var s = Track.Slices[index];
            for (int i = 0; i < Track.Slices.Length; i++)
            {
                var other = Track.Slices[i];
                if (Math.Abs(i - index) > 30 && other.Position.Y < s.Position.Y && other.Deck
                    && Vector2.Distance(new(other.Position.X, other.Position.Z), new(s.Position.X, s.Position.Z)) < other.Half + s.Half + 5) return false;
            }
            return true;
        }

        void Arch(float along, string name)
        {
            var s = Track.At(along);
            var frame = Matrix4x4.CreateFromQuaternion(s.Rotation);
            float half = s.Half + 1, height = 7.4f;
            foreach (int side in (ReadOnlySpan<int>)[-1, 1])
            {
                shape.Box(s.At(side * half, height / 2 - .5f), new(.7f, height + 1, .7f), Coral, frame);
                shape.Box(s.At(side * half, height + .4f), new(1, .5f, 1), Cream, frame);
            }
            shape.Box(s.At(0, height - .8f), new(2 * half, 2.1f, .5f), Rgb(.02f, .16f, .18f), frame);
            // The letters stand on both faces, so that a photographer can read them from behind.
            float dot = MathF.Min(.2f, (2 * half - 1.5f) / (name.Length * 6));
            float width = (name.Length * 6 - 1) * dot;
            foreach (int face in (ReadOnlySpan<int>)[-1, 1])
                PixelFont.Runs(name, (x, y, tall) =>
                    shape.Box(s.At(face * (width / 2 - (x + .5f) * dot) * -1, height - .8f + (3.5f - y - tall / 2f) * dot * 1.25f) + s.Ahead * (face * .29f),
                        new(dot, tall * dot * 1.25f, .08f), Cream, frame));
        }
    }

    /// <summary>A striped balloon of one unit in radius.</summary>
    public static Mesh Balloon()
    {
        var shape = new Shape();
        var profile = new (float, float)[17];
        for (int i = 0; i < profile.Length; i++)
        {
            float t = i / 16f, angle = t * MathF.PI;
            // Round above and drawn out to a mouth below.
            profile[i] = (MathF.Sin(angle) * (t < .5f ? .82f + .18f * MathF.Sin(angle) : 1) + (i == 0 ? .16f : 0), -MathF.Cos(angle) * (t < .5f ? 1.3f : 1));
        }
        shape.Lathe(default, Vector3.UnitY, 48, (p, s) => (s / 4 + (p is > 6 and < 9 ? 1 : 0)) % 2 == 0 ? Coral : Cream, profile);
        shape.Box(new(0, -1.75f, 0), new(.22f, .2f, .22f), Rgb(.3f, .16f, .07f));
        foreach (int x in (ReadOnlySpan<int>)[-1, 1]) foreach (int z in (ReadOnlySpan<int>)[-1, 1]) shape.Bar(new(x * .1f, -1.68f, z * .1f), new(x * .13f, -1.26f, z * .13f), .012f, Rgb(.1f, .08f, .06f));
        return shape.Mesh(new(Vector4.One, 0, .7f));
    }
}
