using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;
using static MantisProject.Shape;

namespace MantisProject;

/// <summary>The vegetable garden as someone sees it who is as tall as a radish. Everything here stands still, apart from the wind in the leaves.</summary>
internal sealed class Garden
{
    private static readonly Vector4 Wood = Rgb(.3f, .185f, .1f), Pale = Rgb(.52f, .37f, .22f), Clay = Rgb(.62f, .22f, .1f), Rope = Rgb(.6f, .48f, .3f),
        Leaf = Rgb(.13f, .32f, .06f), Stem = Rgb(.16f, .3f, .07f), Cream = Rgb(.85f, .78f, .62f), Steel = Rgb(.45f, .5f, .52f);
    private const float Planks = 3.1f;

    private static readonly Vector2[] Middle = [.. Track.Slices.Where((_, i) => i % 3 == 0).Select(s => new Vector2(s.Position.X, s.Position.Z))];

    // A piece of the garden with a fine mesh for whoever is close to it, and a coarse one.
    private sealed record Crop(Batch Near, Batch Far, Vector2 Middle, Vector2 Reach, float Until);

    private readonly List<Batch> _batches = [];
    private readonly List<Crop> _crops = [];
    private readonly ShaderMaterial _plant, _earth;
    private readonly SeededRandom _dice = new(12);

    public Garden(Assets assets, Font font)
    {
        _plant = assets.Surface("plant").CreateMaterial(new PbrMaterial(Vector4.One, 0, .62f) { Translucency = new(.5f, .55f, .25f) });
        _earth = assets.Surface("earth").CreateMaterial(new PbrMaterial(Vector4.One, 0, .94f));
        Still(Ground());
        Still(Path());
        Still(Bridge());
        Still(Hoses());
        Still(Woodwork(font));
        Still(Gnome(new(-11.5f, 0, 6), 2.2f));
        Still(Can(new(17, 0, -38), 2.6f));
        Pots();
        Beds();
        Meadow();
        Fence();
        Trees();
        Clouds();
    }

    /// <summary>The same batches go to every player's view, so the garden is uploaded once.</summary>
    public void Append(Scene scene, Vector3 eye)
    {
        scene.Batches.AddRange(_batches);
        foreach (var crop in _crops)
        {
            var apart = Vector2.Max(Vector2.Abs(new Vector2(eye.X, eye.Z) - crop.Middle) - crop.Reach, Vector2.Zero);
            scene.Batches.Add(apart.Length() < crop.Until ? crop.Near : crop.Far);
        }
    }

    private void Still(Mesh mesh) => Still(mesh, [new(Identity, Vector4.One)]);
    private void Still(Mesh mesh, List<Instance> places)
    {
        if (places.Count > 0) _batches.Add(new(mesh, [.. places]) { StaticTransforms = true });
    }

    /// <summary>Plants in squares of the garden. Their shadows do not change with the distance, so the maps stay cached.</summary>
    private void Grow(Func<float, Mesh> build, List<Instance> places, float until, float detail, bool coarseShadow = false)
    {
        Mesh near = build(1), far = build(detail);
        foreach (var square in places.GroupBy(p => ((int)MathF.Floor(p.Model.M41 / 64), (int)MathF.Floor(p.Model.M43 / 64))))
        {
            Instance[] here = [.. square];
            Vector2 low = new(here.Min(p => p.Model.M41), here.Min(p => p.Model.M43)), high = new(here.Max(p => p.Model.M41), here.Max(p => p.Model.M43));
            Batch Seen(Mesh mesh) => new(mesh, here) { StaticTransforms = true, Passes = RenderPass.Color };
            _batches.Add(new(coarseShadow ? far : near, here) { StaticTransforms = true, Passes = RenderPass.Shadow });
            _crops.Add(new(Seen(near), Seen(far), (low + high) / 2, (high - low) / 2, until));
        }
    }

    /// <summary>Units from the middle of the nearest part of the track.</summary>
    private static float Away(Vector2 p)
    {
        float least = float.PositiveInfinity;
        foreach (var m in Middle) least = MathF.Min(least, Vector2.DistanceSquared(m, p));
        return MathF.Sqrt(least);
    }

    // The track crosses itself once, so whoever crosses it an odd number of times stands in one of the two beds.
    private static bool Inside(Vector2 p)
    {
        bool inside = false;
        for (int i = 0, j = Middle.Length - 1; i < Middle.Length; j = i++)
        {
            Vector2 a = Middle[i], b = Middle[j];
            if (a.Y > p.Y != b.Y > p.Y && p.X < (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X) inside = !inside;
        }
        return inside;
    }

    private Mesh Ground()
    {
        const int Count = 190;
        var vertices = new Vertex[(Count + 1) * (Count + 1)];
        // Fine near the track and coarse beyond the fence.
        static float At(int i) => i * 2f / Count - 1 is var t && MathF.Abs(t) < .8f ? t * 170 : MathF.Sign(t) * (136 + (MathF.Abs(t) - .8f) * 2300);
        for (int j = 0, n = 0; j <= Count; j++)
            for (int i = 0; i <= Count; i++, n++)
            {
                var p = new Vector2(At(i), At(j) - 10);
                bool near = MathF.Abs(p.X) < 125 && MathF.Abs(p.Y + 10) < 130;
                float away = near ? Away(p) : 99;
                float soil = near && Inside(p) ? 1 : Easing.Smooth((Track.Edge + 4 - away) / 3);
                float furrow = near && Inside(p) ? .5f + .5f * MathF.Sin(p.Y * MathF.Tau / 7) : .5f;
                var lawn = Vector3.Lerp(new(.1f, .2f, .035f), new(.17f, .27f, .05f), SeededNoise.Value(p * .05f, 3));
                var earth = Vector3.Lerp(new(.075f, .042f, .024f), new(.16f, .095f, .055f), furrow);
                vertices[n] = new(new(p.X, 0, p.Y), Vector3.UnitY, new(Vector3.Lerp(lawn, earth, soil), soil), default);
            }
        var indices = new uint[Count * Count * 6];
        for (int j = 0, n = 0; j < Count; j++)
            for (int i = 0; i < Count; i++)
            {
                uint a = (uint)(j * (Count + 1) + i), b = a + 1, c = a + Count + 1, d = c + 1;
                foreach (uint v in (ReadOnlySpan<uint>)[a, c, b, b, c, d]) indices[n++] = v;
            }
        return new(vertices, indices) { Shading = _earth.With("grain", new Vector4(.12f, 1, 0, 0)) };
    }

    private static bool Planked(int i) => Track.Of(i).Position.Y > Planks;

    // Trodden earth between two ruts of darker soil.
    private Mesh Path()
    {
        var shape = new Shape();
        const int Across = 14;
        for (int i = 0; i < Track.Slices.Length; i++)
        {
            if (Planked(i)) continue;
            Slice a = Track.Of(i), b = Track.Of(i + 1);
            for (int k = 0; k < Across; k++)
            {
                float right = (k / (float)Across * 2 - 1) * Track.Edge, left = ((k + 1f) / Across * 2 - 1) * Track.Edge;
                shape.Quad(a.At(right), a.At(left), b.At(left), b.At(right), a.Up, b.Up, Tint(i, k), Tint(i + 1, k));
            }
        }
        return shape.Mesh(_earth.With("grain", new Vector4(.3f, .55f, 0, 0)));

        static Vector4 Tint(int i, int k)
        {
            float side = MathF.Abs((k + .5f) / Across * 2 - 1), rut = MathF.Exp(-MathF.Pow((side - .42f) * 5, 2));
            float tone = 1.08f - .3f * rut - .32f * MathF.Pow(side, 6) + .12f * (SeededNoise.Value(i * .11f, (uint)k / 2 + 9) - .5f);
            return Rgb(.5f * tone, .33f * tone, .185f * tone);
        }
    }

    // Planks where the track leaves the ground, boards along its sides and pillars of upturned pots.
    private Mesh Bridge()
    {
        var shape = new Shape();
        var slices = Track.Slices;
        for (int i = 0; i < slices.Length; i += 2)
        {
            Slice a = Track.Of(i), b = Track.Of(i + 2);
            int board = i / 2;
            float low = Planked(i) ? -.7f : 0;
            if (Planked(i))
            {
                float tone = .75f + .5f * SeededNoise.At(board, 4);
                var color = Vector4.Lerp(Tone(Pale, tone), Tone(Wood, tone), SeededNoise.At(board, 5) * .5f);
                Vector3 P(float along, float left, float above) => Vector3.Lerp(a.At(left, above), b.At(left, above), along);
                float w = Track.Edge + .12f + .14f * SeededNoise.At(board, 6);
                // Grain runs across the road, fading into the bevels along either edge.
                const int strips = 7;
                float Along(int row) => .018f + .964f * row / strips;
                Vector4 Grain(int row) => Tone(color, row is 0 or strips ? .76f : .9f + .2f * SeededNoise.At(board, row + 7));
                for (int row = 0; row < strips; row++)
                {
                    float start = Along(row), end = Along(row + 1);
                    shape.Quad(P(start, w, 0), P(start, -w, 0), P(end, -w, 0), P(end, w, 0), a.Up, b.Up, Grain(row), Grain(row + 1));
                }
                shape.Quad(P(.018f, w, -.14f), P(.018f, -w, -.14f), P(.018f, -w, 0), P(.018f, w, 0), Tone(color, .5f));
                shape.Quad(P(0, w, -.12f), P(0, -w, -.12f), P(1, -w, -.12f), P(1, w, -.12f), a.Up, b.Up, Tone(Wood, .36f), Tone(Wood, .36f));
                foreach (float x in (ReadOnlySpan<float>)[-4.4f, -1.5f, 1.5f, 4.4f])
                    foreach (float z in (ReadOnlySpan<float>)[.3f, .7f]) shape.Box(P(z, x, .008f), new(.065f, .02f, .065f), Rgb(.17f, .12f, .08f));
                shape.Quad(a.At(-w, -.7f), b.At(-w, -.7f), b.At(w, -.7f), a.At(w, -.7f), Tone(Wood, .5f));
            }
            // The boards at the side reach down to the soil, or are the beams of the bridge.
            foreach (int side in (ReadOnlySpan<int>)[-1, 1])
            {
                Vector3 top = a.At(side * (Track.Edge + .5f), .06f), topB = b.At(side * (Track.Edge + .5f), .06f), inner = a.At(side * (Track.Edge - .02f), .06f), innerB = b.At(side * (Track.Edge - .02f), .06f);
                for (int row = 0; row < 4; row++)
                {
                    float from = Planked(i) ? -row * .2f : -row * 1.05f;
                    Vector3 c = top + new Vector3(0, from, 0), d = topB + new Vector3(0, from, 0), e = top + new Vector3(0, from - (low < 0 ? .2f : 1), 0), f = topB + new Vector3(0, from - (low < 0 ? .2f : 1), 0);
                    if (c.Y < .02f) break;
                    e.Y = MathF.Max(e.Y, -.05f); f.Y = MathF.Max(f.Y, -.05f);
                    var color = Tone(Wood, (.75f + .5f * SeededNoise.At(board / 7, row + 7, side)) * (board % 7 == 0 ? .5f : 1));
                    if (side > 0) shape.Quad(c, e, f, d, color); else shape.Quad(d, f, e, c, color);
                }
                if (side > 0) shape.Quad(inner, top, topB, innerB, Tone(Pale, .8f)); else shape.Quad(top, inner, innerB, topB, Tone(Pale, .8f));
            }
        }
        return shape.Painted(0, .78f);
    }

    // The garden hose that lies along both edges.
    private static Mesh Hoses()
    {
        var shape = new Shape();
        const int Sides = 9, Skip = 2;
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            for (int i = 0; i < Track.Slices.Length; i += Skip)
            {
                Slice a = Track.Of(i), b = Track.Of(i + Skip);
                // Blocks of color show which way a bend goes.
                float bend = Track.Dot(Track.Of(i + 16).Ahead - Track.Of(i - 16).Ahead, a.Left) * side;
                bool warn = bend < -.32f;
                var body = warn ? (i / 6 % 2 == 0 ? Rgb(.75f, .06f, .03f) : Cream) : Rgb(.03f, .27f, .1f);
                for (int k = 0; k < Sides; k++)
                {
                    var (n0, p0) = Ring(a, k);
                    var (n1, p1) = Ring(a, k + 1);
                    var (n2, p2) = Ring(b, k + 1);
                    var (n3, p3) = Ring(b, k);
                    var color = !warn && k == 2 ? Rgb(.8f, .62f, .05f) : body;
                    Vector3 near = Vector3.Normalize(n0 + n1), far = Vector3.Normalize(n2 + n3);
                    shape.Quad(p0, p1, p2, p3, near, far, color, color);
                }
            }
            (Vector3, Vector3) Ring(Slice s, int k)
            {
                var (sin, cos) = MathF.SinCos(MathF.Tau * (k % Sides) / Sides);
                var n = s.Left * cos + s.Up * sin;
                return (n, s.At(side * (Track.Edge + .28f), .32f) + n * .3f);
            }
        }
        return shape.Painted(0, .32f);
    }

    // The gate of two canes with its board, the line, the grid and signs in the beds.
    private static Mesh Woodwork(Font font)
    {
        var shape = new Shape();
        for (int row = 0; row < 3; row++)
            for (int k = 0; k < 14; k++)
            {
                Slice a = Track.At(row * .8f), b = Track.At(row * .8f + .8f);
                float right = (k / 7f - 1) * Track.Edge, left = ((k + 1) / 7f - 1) * Track.Edge;
                shape.Quad(a.At(left, .03f), a.At(right, .03f), b.At(right, .03f), b.At(left, .03f), (k + row) % 2 == 0 ? Rgb(.8f, .78f, .72f) : Rgb(.03f, .03f, .03f));
            }
        for (int i = 0; i < ProjectGame.Field; i++)
        {
            float way = -4 - 3.4f * i + 1.4f, x = i % 2 == 0 ? 1.8f : -1.8f;
            Slice a = Track.At(way), b = Track.At(way + .22f), c = Track.At(way - 1);
            shape.Quad(a.At(x + 1.1f, .03f), a.At(x - 1.1f, .03f), b.At(x - 1.1f, .03f), b.At(x + 1.1f, .03f), Cream);
            foreach (float e in (ReadOnlySpan<float>)[-1.1f, .88f]) shape.Quad(c.At(x + e + .22f, .03f), c.At(x + e, .03f), a.At(x + e, .03f), a.At(x + e + .22f, .03f), Cream);
        }

        var gate = Track.At(1.2f);
        var frame = CreateFromQuaternion(gate.Rotation);
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            Vector3 foot = gate.At(side * 7.2f, -1), top = gate.At(side * 6.9f, 10.4f);
            for (int k = 0; k < 6; k++)
            {
                Vector3 a = Vector3.Lerp(foot, top, k / 6f), b = Vector3.Lerp(foot, top, (k + .97f) / 6f);
                shape.Rod([a, b], .3f, .28f, Rgb(.62f, .5f, .2f), 12);
                shape.Rod([b - new Vector3(0, .1f, 0), b + new Vector3(0, .1f, 0)], .35f, .35f, Rgb(.4f, .3f, .1f), 12);
            }
            for (int k = 0; k < 4; k++) shape.Lathe(gate.At(side * 7f, 8.1f + k * .16f), Vector3.UnitY, 12, (_, _) => Rope, (.32f, 0), (.38f, .07f), (.32f, .14f));
        }
        shape.Rod([gate.At(-8.4f, 9.9f), gate.At(8.4f, 9.9f)], .24f, .24f, Rgb(.62f, .5f, .2f), 12);
        shape.Box(gate.At(0, 8.3f), new(13, 2.5f, .3f), Rgb(.86f, .8f, .66f), frame);
        shape.Box(gate.At(0, 9.6f), new(13.3f, .22f, .5f), Clay, frame);
        shape.Box(gate.At(0, 7f), new(13.3f, .22f, .5f), Clay, frame);
        var word = Solid.Text("KERFUFFLE", font, 2, .16f, centered: true).Mesh;
        float low = word.Vertices.Min(v => v.Position.Y), high = word.Vertices.Max(v => v.Position.Y);
        foreach (int face in (ReadOnlySpan<int>)[-1, 1])
            shape.Add(word, CreateTranslation(0, -(low + high) / 2, 0) * CreateRotationY(face < 0 ? MathF.PI : 0) * CreateTranslation(0, 8.3f, face * .2f) * frame * CreateTranslation(gate.Position), Rgb(.1f, .33f, .08f));

        // Signs on sticks say what grows here.
        Sign(new(45, 40), .5f, Rgb(.35f, .55f, .16f), "KALE");
        Sign(new(30, 15), .2f, Rgb(.8f, .1f, .05f), "TOMATO");
        Sign(new(-60, -52), -.4f, Rgb(.9f, .4f, .04f), "CARROT");
        Sign(new(-16, -40), 2.7f, Rgb(.85f, .35f, .05f), "PUMPKIN");
        return shape.Painted(0, .55f);

        void Sign(Vector2 at, float turn, Vector4 color, string name)
        {
            var place = CreateRotationX(-.12f) * CreateRotationY(turn) * CreateTranslation(at.X, 0, at.Y);
            Vector3 P(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), place);
            shape.Rod([P(0, -1, -.2f), P(0, 5, -.2f)], .22f, .22f, Pale, 10);
            shape.Box(P(0, 6.6f, 0), new(4.6f, 5.4f, .16f), Cream, place with { M41 = 0, M42 = 0, M43 = 0 });
            foreach (int face in (ReadOnlySpan<int>)[-1, 1])
            {
                shape.Box(P(0, 5.9f, face * .09f), new(3.9f, 3.2f, .04f), color, place with { M41 = 0, M42 = 0, M43 = 0 });
                var text = Solid.Text(name, font, 1.05f, .05f, centered: true).Mesh;
                float wide = text.Vertices.Max(v => v.Position.X) * 2, scale = MathF.Min(1, 4 / wide);
                shape.Add(text, CreateScale(scale, scale, 1) * CreateRotationY(face < 0 ? MathF.PI : 0) * CreateTranslation(0, 7.95f, face * .1f) * place, Rgb(.08f, .06f, .05f));
                shape.Ball(P(0, 5.8f, face * .12f), new(1, 1.05f, .12f), name == "KALE" ? Rgb(.12f, .3f, .08f) : Rgb(.98f, .8f, .55f), 16, turn: place with { M41 = 0, M42 = 0, M43 = 0 });
            }
        }
    }

    private static Mesh Gnome(Vector3 at, float scale)
    {
        var shape = new Shape();
        Vector4 skin = Rgb(.8f, .45f, .3f), red = Rgb(.75f, .05f, .03f), blue = Rgb(.05f, .16f, .45f), white = Rgb(.85f, .83f, .78f), black = Rgb(.03f, .025f, .02f);
        shape.Lathe(default, Vector3.UnitY, 28, (p, _) => p < 3 ? blue : p < 4 ? black : red, (.0f, .3f), (.75f, .3f), (.85f, .7f), (.82f, 1.15f), (.8f, 1.35f), (.7f, 1.8f), (.45f, 2.15f), (.2f, 2.25f));
        shape.Box(new(0, 1.24f, .82f), new(.32f, .24f, .06f), Rgb(.85f, .6f, .1f));
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            shape.Ball(new(side * .38f, .16f, .2f), new(.32f, .26f, .52f), black, 16);
            shape.Ball(new(side * .23f, 2.64f, .47f), new(.07f, .09f, .05f), black, 10);
            shape.Ball(new(side * .32f, 2.42f, .42f), new(.14f, .11f, .08f), Rgb(.85f, .3f, .2f), 10);
        }
        shape.Ball(new(0, 2.5f, 0), new(.56f, .55f, .52f), skin, 24);
        shape.Ball(new(0, 2.42f, .56f), new(.16f, .15f, .15f), Rgb(.85f, .38f, .26f), 14);
        shape.Ball(new(0, 1.95f, .3f), new(.55f, .75f, .36f), white, 24, d => 1 + .06f * MathF.Sin(d.X * 22));
        shape.Lathe(new(0, 2.72f, -.04f), new(0, 1, -.12f), 28, (p, _) => p == 0 ? Tone(red, .7f) : red, (.72f, 0), (.7f, .12f), (.5f, .75f), (.28f, 1.35f), (.1f, 1.8f), (0, 1.95f));
        // One hand on the hip, the other one swings the flag.
        shape.Rod([new(.68f, 1.8f, 0), new(1.1f, 1.45f, .1f), new(.8f, 1.2f, .45f)], .2f, .17f, red, 12);
        shape.Ball(new(.76f, 1.2f, .5f), new(.18f, .18f, .18f), skin, 12);
        shape.Rod([new(-.68f, 1.8f, 0), new(-1.15f, 2.2f, .2f), new(-1.3f, 2.8f, .3f)], .2f, .17f, red, 12);
        shape.Ball(new(-1.32f, 2.95f, .32f), new(.18f, .18f, .18f), skin, 12);
        shape.Rod([new(-1.25f, 2.3f, .3f), new(-1.6f, 5.2f, .4f)], .06f, .05f, Pale, 8);
        for (int x = 0; x < 6; x++)
            for (int y = 0; y < 5; y++)
            {
                Vector3 P(int i, int j) => new Vector3(-1.58f, 5.05f, .4f) + new Vector3(-i * .3f, -j * .3f - i * .03f, MathF.Sin(i * .9f) * .14f) + new Vector3(j * .036f, 0, 0);
                var color = (x + y) % 2 == 0 ? white : black;
                shape.Quad(P(x, y), P(x + 1, y), P(x + 1, y + 1), P(x, y + 1), color);
                shape.Quad(P(x, y + 1), P(x + 1, y + 1), P(x + 1, y), P(x, y), color);
            }
        return Placed(shape.Painted(0, .4f), CreateScale(scale) * CreateRotationY(1.9f) * CreateTranslation(at));
    }

    private static Mesh Can(Vector3 at, float scale)
    {
        var shape = new Shape();
        shape.Lathe(default, Vector3.UnitY, 40, (p, _) => p is 2 or 5 ? Tone(Steel, .7f) : Steel, (0, .02f), (1.5f, .02f), (1.6f, .1f), (1.62f, .3f), (1.55f, .38f), (1.4f, 2.4f), (1.48f, 2.46f), (1.45f, 2.6f), (1.3f, 2.62f), (1.25f, 2.3f), (0, 2.25f));
        shape.Rod([new(0, .7f, 1.3f), new(0, 1.3f, 2.2f), new(0, 2.5f, 3.3f), new(0, 3, 3.75f)], .28f, .17f, Steel, 14);
        shape.Lathe(new(0, 3, 3.75f), new(0, .5f, .55f), 24, (p, s) => p == 2 && s % 2 == 0 ? Rgb(.1f, .1f, .1f) : Steel, (.17f, 0), (.55f, .5f), (.58f, .56f), (0, .7f));
        var handle = new Vector3[14];
        for (int i = 0; i < handle.Length; i++)
        {
            var (sin, cos) = MathF.SinCos(i / 13f * MathF.PI * 1.1f - .3f);
            handle[i] = new(0, 1.6f + sin * 2.1f, -.4f - cos * -1.5f - .5f);
        }
        shape.Rod(handle, .12f, .12f, Tone(Steel, .8f), 10);
        return Placed(shape.Painted(.75f, .38f), CreateScale(scale) * CreateRotationY(-2.2f) * CreateTranslation(at));
    }

    private static Mesh Placed(Mesh mesh, Matrix4x4 frame) => new([.. mesh.Vertices.Select(v => v with
    {
        Position = Vector3.Transform(v.Position, frame), Normal = Vector3.Normalize(Vector3.TransformNormal(v.Normal, frame))
    })], [.. mesh.Indices])
    { Material = mesh.Material };

    // Upturned pots carry the bridge, and others stand around.
    private void Pots()
    {
        var shape = new Shape();
        shape.Lathe(default, Vector3.UnitY, 32, (p, _) => p is 3 or 4 or 5 ? Tone(Clay, 1.1f) : p > 6 ? Rgb(.05f, .03f, .02f) : Clay,
            (0, 0), (.62f, 0), (.68f, .06f), (.92f, 1.36f), (1.06f, 1.38f), (1.1f, 1.44f), (1.1f, 1.86f), (1.02f, 1.92f), (.94f, 1.88f), (.86f, 1.5f), (0, 1.48f));
        var pot = shape.Painted(0, .82f);
        var places = new List<Instance>();
        for (int i = 0; i < Track.Slices.Length; i += 26)
        {
            var s = Track.Of(i);
            if (!Planked(i)) continue;
            foreach (int side in (ReadOnlySpan<int>)[-1, 1])
            {
                var at = s.At(side * 4.2f, -.7f);
                // Nothing may stand in the way below the bridge.
                bool free = true;
                for (int k = 0; k < Track.Slices.Length && free; k += 2)
                    free = Track.Of(k).Position.Y > 1.5f || Vector2.Distance(new(Track.Of(k).Position.X, Track.Of(k).Position.Z), new(at.X, at.Z)) > Track.Edge + 2.4f;
                if (!free) continue;
                float tall = at.Y / 2, tone = .85f + .3f * SeededNoise.At(i, side);
                places.Add(new(CreateScale(1.35f, tall / 1.92f, 1.35f) * CreateRotationX(MathF.PI) * CreateRotationY(i) * CreateTranslation(at.X, tall, at.Z), new(tone, tone, tone, 1)));
                places.Add(new(CreateScale(1.35f, tall / 1.92f, 1.35f) * CreateRotationX(MathF.PI) * CreateRotationY(i + 1) * CreateTranslation(at.X, 2 * tall, at.Z), new(tone, tone * .95f, tone * .92f, 1)));
            }
        }
        foreach (var (x, z, size, tilt) in ((float, float, float, float)[])[(-13, 34, 2.6f, 0), (-16, 41, 1.7f, 0), (-10.5f, 45, 1.5f, 1.45f), (14, 62, 2, 0), (54, 101, 2.6f, 0), (-38, -98, 2.4f, 0), (-108, -84, 3, 0), (12, -118, 2, 1.4f)])
            places.Add(new(CreateScale(size) * CreateRotationX(tilt) * CreateRotationY(x) * CreateTranslation(x, tilt > 0 ? size : 0, z), Vector4.One));
        Still(pot, places);
    }

    private ShaderMaterial Plant(Vector4 bend, float height, float rate, float up = 0, float veins = .6f) =>
        _plant.With("leaf", new Vector4(up, 1, veins, 0)).With("bend", bend).With("stem", new Vector4(height, rate, 0, 0));

    /// <summary>A leaf from the origin along +Z that hangs down at its end, with a pale rib and a wavy edge.</summary>
    private static void Blade(Shape shape, Matrix4x4 frame, float length, float width, float droop, float cup, float waves, Vector4 color, Vector4 rib, int along = 7, int across = 6)
    {
        shape.Sheet(along, across, (u, v) =>
        {
            float x = v * 2 - 1, w = width * MathF.Pow(MathF.Sin(MathF.PI * MathF.Pow(u * .94f + .03f, .75f)), .8f);
            float y = length * (.12f * u - droop * u * u) + cup * w * x * x + waves * MathF.Abs(x) * MathF.Sin(u * 17 + x * 2.5f);
            return Vector3.Transform(new Vector3(x * w, y, u * length * (1 - .25f * droop * u)), frame);
        }, (u, v) => MathF.Abs(v - .5f) < .5f / across + .01f ? Vector4.Lerp(rib, color, .35f + .4f * u) with { W = .45f + .55f * u } : color with { W = .45f + .55f * u });
    }

    private void Beds()
    {
        List<Instance> cabbages = [], carrots = [], tomatoes = [], pumpkins = [];
        for (float z = -110; z < 92; z += 7)
            for (float x = -100; x < 92; x += 7.6f)
            {
                var p = new Vector2(x + _dice.Range(-.8f, .8f), z + _dice.Range(-.5f, .5f));
                if (!Inside(p) || Away(p) < Track.Edge + 4.2f || _dice.Range(0, 1) < .07f) continue;
                float turn = _dice.Range(0, 6.28f), size = _dice.Range(.82f, 1.2f), tint = _dice.Range(.85f, 1.15f);
                if (Signs(p)) continue;
                var at = CreateRotationY(turn) * CreateTranslation(p.X, 0, p.Y);
                if (z > 0 && z < 32 && x > 0) { if ((int)MathF.Round((z + 110) / 7) % 2 == 0) tomatoes.Add(new(CreateScale(size) * at, new(tint, tint, tint, 1))); }
                else if (x > 0) cabbages.Add(new(CreateScale(size) * at, _dice.Range(0, 1) < .25f ? new(1.5f * tint, .55f, 1.7f, 1) : new(tint, tint, tint, 1)));
                else if (z > -52 && x > -40 || Away(p) > 19) { if (_dice.Range(0, 1) < .5f) pumpkins.Add(new(CreateScale(size * 1.05f) * at, new(tint, tint, tint, 1))); }
                else for (int k = 0; k < 2; k++) carrots.Add(new(CreateScale(size) * CreateRotationY(k * 2) * at * CreateTranslation(k * 3.8f - 1.9f, 0, 0), new(tint, tint, tint, 1)));
            }

        Mesh Cabbage(float detail)
        {
            var cabbage = new Shape(detail);
            for (int i = 0; i < 26; i++)
            {
                float t = i / 25f, open = float.Lerp(1.35f, .12f, MathF.Pow(t, .8f)), length = float.Lerp(3.1f, 1.7f, t);
                var color = Vector4.Lerp(Rgb(.075f, .2f, .09f), Rgb(.42f, .58f, .22f), t * t);
                Blade(cabbage, CreateRotationX(open - MathF.PI / 2) * CreateRotationY(i * 2.4f) * CreateTranslation(0, .25f + .3f * t, 0), length, length * .55f, .22f - .75f * t, .3f + .25f * t, .16f * (1 - .6f * t), color, Rgb(.6f, .68f, .45f), 9, 8);
            }
            return cabbage.Mesh(Plant(new(.02f, .03f, .02f, 0), 2.4f, 3));
        }
        Grow(Cabbage, cabbages, 22, .45f);

        Mesh Carrot(float detail)
        {
            var carrot = new Shape(detail);
            for (int i = 0; i < 9; i++)
            {
                float lean = .16f + .07f * (i % 4), high = 3.6f + .5f * (i % 3);
                var frame = CreateRotationX(lean) * CreateRotationY(i * 2.4f) * CreateTranslation(0, .75f, 0);
                Vector3 P(float t) => Vector3.Transform(new Vector3(0, high * t, high * .32f * t * t), frame);
                carrot.Rod([P(0), P(.3f), P(.6f), P(1)], .075f, .02f, Rgb(.22f, .38f, .1f), 5);
                for (int k = 0; k < 11; k++)
                {
                    float t = .3f + k * .066f;
                    foreach (int side in (ReadOnlySpan<int>)[-1, 1])
                        Blade(carrot, CreateRotationX(-.35f) * CreateRotationY(side * 1.05f) * (frame with { M41 = 0, M42 = 0, M43 = 0 }) * CreateTranslation(P(t)), 1.25f * (1.15f - t * .8f), .17f, .25f, 0, .06f, Rgb(.12f, .3f, .05f), Rgb(.16f, .34f, .07f), 3, 2);
                }
            }
            return carrot.Mesh(Plant(new(.16f, .05f, .02f, 0), 4.4f, 2.4f, 0, .3f));
        }
        Grow(Carrot, carrots, 26, .5f);
        var root = new Shape();
        root.Lathe(default, Vector3.UnitY, 24, (p, s) => p == 5 ? Rgb(.2f, .3f, .06f) : Tone(Rgb(.9f, .27f, .02f), p == 2 ? .8f : 1), (.86f, -.3f), (.98f, .18f), (1, .4f), (.97f, .46f), (.86f, .7f), (.5f, .88f), (0, .8f));
        Still(root.Painted(0, .45f), carrots);

        Mesh Pumpkin(float detail) => Pumpkins(detail).Body.Painted(0, .42f);
        Mesh Vine(float detail) => Pumpkins(detail).Vine.Mesh(Plant(new(.06f, .04f, .03f, 0), 3, 2.6f));
        (Shape Body, Shape Vine) Pumpkins(float detail)
        {
            Shape body = new(detail), vine = new(detail);
            body.Ball(new(0, 2.15f, 0), new(3.1f, 2.35f, 3.1f), default, 72,
                d => (1 - .085f * MathF.Pow(MathF.Abs(MathF.Cos(MathF.Atan2(d.X, d.Z) * 5.5f)), 5)) * (1 - .2f * MathF.Pow(MathF.Max(0, d.Y), 9)),
                d => Tone(Rgb(.88f, .27f, .025f), .62f + .42f * (1 - MathF.Pow(MathF.Abs(MathF.Cos(MathF.Atan2(d.X, d.Z) * 5.5f)), 4)) * (.6f + .4f * d.Y)));
            body.Rod([new(0, 3.7f, 0), new(.1f, 4.4f, .05f), new(.4f, 5, .25f), new(.9f, 5.3f, .4f)], .42f, .3f, Rgb(.25f, .28f, .1f), 7);
            for (int i = 0; i < 6; i++)
            {
                float turn = i * 2.4f;
                var foot = new Vector3(MathF.Sin(turn), 0, MathF.Cos(turn)) * 3;
                float high = 1.4f + 1.1f * (i % 3);
                vine.Rod([foot, foot * 1.2f + new Vector3(0, high * .6f, 0), foot * 1.35f + new Vector3(0, high, 0)], .1f, .07f, Stem, 6);
                Blade(vine, CreateRotationY(turn + .4f) * CreateTranslation(foot * 1.3f + new Vector3(0, high, 0)), 3, 1.7f, .3f, .15f, .14f, Rgb(.09f, .25f, .05f), Rgb(.3f, .45f, .16f), 8, 8);
            }
            return (body, vine);
        }
        Grow(Pumpkin, pumpkins, 26, .4f);
        Grow(Vine, pumpkins, 22, .5f);

        (Shape Stake, Shape Leaves, Shape Fruit) Tomatoes(float detail)
        {
            Shape stake = new(detail), leaves = new(detail), fruit = new(detail);
            stake.Rod([new(0, -.5f, 0), new(.1f, 12, 0)], .2f, .18f, Pale, 8);
            for (int i = 0; i < 26; i++)
            {
                float high = 1.6f + i * .36f, turn = i * 2.4f, size = 2.6f - .055f * i;
                var frame = CreateRotationX(.15f + .25f * SeededNoise.At(i, 3)) * CreateRotationY(turn) * CreateTranslation(0, high, 0);
                Vector3 P(float t) => Vector3.Transform(new Vector3(0, .35f * MathF.Sin(t * 2.4f), size * t), frame);
                leaves.Rod([P(0), P(.5f), P(1)], .06f, .03f, Stem, 5);
                for (int k = 0; k < 5; k++)
                {
                    float t = .45f + .18f * (k / 2), way = k == 4 ? 0 : (k % 2 * 2 - 1) * 1.1f;
                    Blade(leaves, CreateRotationY(way) * (frame with { M41 = 0, M42 = 0, M43 = 0 }) * CreateTranslation(P(k == 4 ? 1 : t)), size * .5f, size * .16f, .5f, .2f, .05f, Rgb(.08f, .23f, .05f), Rgb(.2f, .34f, .1f), 5, 4);
                }
                if (i % 5 == 2)
                    for (int k = 0; k < 3; k++)
                    {
                        var hang = P(.42f) + new Vector3(MathF.Sin(k * 2.2f) * .55f, -.6f - .55f * k, MathF.Cos(k * 2.2f) * .55f);
                        leaves.Rod([P(.42f), hang + new Vector3(0, .5f, 0)], .04f, .03f, Stem, 5);
                        fruit.Ball(hang, new(.62f, .55f, .62f), (i + k) % 6 == 0 ? Rgb(.75f, .42f, .05f) : Rgb(.8f, .05f, .02f), 20, d => 1 - .12f * MathF.Pow(MathF.Max(0, d.Y), 8));
                    }
            }
            return (stake, leaves, fruit);
        }
        Still(Tomatoes(1).Stake.Painted(0, .8f), tomatoes);
        Grow(d => Tomatoes(d).Leaves.Mesh(Plant(new(.05f, .03f, .03f, 0), 11, 2)), tomatoes, 24, .5f);
        Grow(d => Tomatoes(d).Fruit.Painted(0, .22f), tomatoes, 24, .5f);

        static bool Signs(Vector2 p) => Vector2.Distance(p, new(45, 40)) < 4 || Vector2.Distance(p, new(30, 15)) < 4 || Vector2.Distance(p, new(-60, -52)) < 4 || Vector2.Distance(p, new(-16, -40)) < 4;
    }

    // Grass as tall as a house around the track, with daisies, mushrooms and sunflowers in it.
    private void Meadow()
    {
        var tufts = new List<(int Cell, Instance Item)>();
        List<Instance> daisies = [], mushrooms = [], suns = [];
        for (int tries = 0; tries < 30_000; tries++)
        {
            var p = new Vector2(_dice.Range(-146, 146), _dice.Range(-156, 136));
            float away = Away(p);
            if (away < Track.Edge + 3.4f || Inside(p) || away > 60) continue;
            // Dense beside the track and thin behind it, where the first rows hide the rest.
            if (_dice.Range(0, 1) > .85f * MathF.Exp(-(away - 9) * .06f) + .06f || Vector2.Distance(p, new(-11.5f, 6)) < 5.5f || Vector2.Distance(p, new(17, -38)) < 9) continue;
            float size = _dice.Range(.55f, 1.15f) * (.65f + .5f * SeededNoise.Value(p * .07f, 8)) * (.55f + .45f * Easing.Smooth((away - 8.5f) / 9)), warm = _dice.Range(0, 1);
            var at = CreateScale(size) * CreateRotationY(_dice.Range(0, 6.28f)) * CreateTranslation(p.X, 0, p.Y);
            var tint = Vector4.Lerp(new(.75f, .9f, .7f, 1), new(1.3f, 1.12f, .75f, 1), warm);
            tufts.Add(((int)((p.X + 150) / 24) * 100 + (int)((p.Y + 160) / 24), new(at, tint)));
            float luck = _dice.Range(0, 1);
            if (luck < .045f) daisies.Add(new(CreateScale(_dice.Range(.8f, 1.15f)) * CreateRotationY(luck * 700) * CreateTranslation(p.X, 0, p.Y), Vector4.One));
            else if (luck > .992f) mushrooms.Add(new(CreateScale(_dice.Range(.7f, 1.4f)) * CreateRotationY(luck * 900) * CreateTranslation(p.X, 0, p.Y), Vector4.One));
        }
        for (int i = 0; i < 44; i++)
        {
            float way = Track.Lap * (.1f + .2f * (i / 44f)) + (i > 22 ? Track.Lap * .42f : 0);
            var place = Track.At(way).At((i > 22 ? 1 : -1) * _dice.Range(13, 22));
            var p = new Vector2(place.X, place.Z);
            if (Away(p) < 11 || Inside(p)) continue;
            // They all look at the morning sun.
            suns.Add(new(CreateScale(_dice.Range(.8f, 1.2f)) * CreateRotationY(View.SunTurn + _dice.Range(-.35f, .35f)) * CreateTranslation(p.X, 0, p.Y), Vector4.One));
        }

        Mesh Grass(float detail)
        {
            var grass = new Shape(detail);
            for (int i = 0; i < 9; i++)
            {
                float turn = i * 2.4f, root = .15f + .22f * MathF.Sqrt(i), high = 3.1f + 1.5f * SeededNoise.At(i, 1), lean = .25f + .5f * SeededNoise.At(i, 2);
                var (sin, cos) = MathF.SinCos(turn);
                Vector3 way = new(sin, 0, cos), side = new(cos, 0, -sin);
                grass.Sheet(4, 1, (u, v) => way * (root + lean * high * u * u) + side * ((v - .5f) * .34f * MathF.Pow(1 - u, .6f)) + new Vector3(0, high * (u - .16f * u * u * lean) + .05f * MathF.Abs(v - .5f), 0),
                    (u, _) => Vector4.Lerp(new(.045f, .1f, .02f, .25f), new(.2f, .34f, .07f, 1), u));
            }
            return grass.Mesh(Plant(new(.5f, 0, .03f, 0), 4, 2.6f, .55f, .3f));
        }
        Grow(Grass, [.. tufts.OrderBy(t => t.Cell).Select(t => t.Item)], 24, .5f, coarseShadow: true);

        Mesh Daisy(float detail)
        {
            var daisy = new Shape(detail);
            daisy.Rod([new(0, 0, 0), new(.15f, 1.9f, .1f), new(.1f, 3.9f, .35f)], .07f, .055f, Stem, 6);
            for (int k = 0; k < 18; k++)
                Blade(daisy, CreateRotationY(MathF.Tau * k / 18) * CreateRotationX(.45f) * CreateTranslation(.1f, 3.95f, .4f), .95f, .16f, .12f, .1f, 0, Rgb(.88f, .87f, .83f), Rgb(.8f, .78f, .72f), 4, 2);
            daisy.Ball(new(.1f, 4, .45f), new(.3f, .16f, .3f), Rgb(.9f, .55f, .03f), 14, turn: null);
            return daisy.Mesh(Plant(new(.4f, .02f, .01f, 0), 4, 2.4f, 0, .2f));
        }
        Grow(Daisy, daisies, 24, .5f);

        Mesh Mushroom(float detail)
        {
            var mushroom = new Shape(detail);
            mushroom.Lathe(default, Vector3.UnitY, 20, (p, _) => p > 3 ? Rgb(.6f, .5f, .4f) : Cream, (.42f, -.2f), (.36f, .5f), (.3f, 1.2f), (.34f, 1.75f), (1.35f, 1.7f), (1.4f, 1.78f));
            Vector3 cap = new(0, 1.75f, 0), round = new(1.42f, 1.1f, 1.42f);
            mushroom.Ball(cap, round, Rgb(.7f, .045f, .025f), 32, d => d.Y < 0 ? new Vector2(d.X, d.Z).Length() : 1);
            for (int k = 0; k < 17; k++)
            {
                // Warts lie flat on the cap.
                float high = 1 - (k + .5f) / 19, flat = MathF.Sqrt(1 - high * high);
                var way = new Vector3(MathF.Sin(k * 2.4f) * flat, high, MathF.Cos(k * 2.4f) * flat);
                var up = Vector3.Normalize(way / round);
                float size = .13f + .09f * SeededNoise.At(k, 6);
                mushroom.Ball(cap + way * round, new(size, .05f, size), Cream, 10, turn: CreateFromQuaternion(Facing(up)));
            }
            return mushroom.Painted(0, .35f);
        }
        Grow(Mushroom, mushrooms, 30, .5f);

        (Shape Stalk, Shape Petals, Shape Face) Sunflower(float detail)
        {
            Shape stalk = new(detail), petals = new(detail), face = new(detail);
            Vector3 head = new(0, 14.2f, 1.1f);
            stalk.Rod([new(0, -.3f, 0), new(.15f, 5, -.2f), new(-.1f, 10, 0), new(0, 13.6f, .1f), head], .3f, .2f, Stem, 9);
            for (int i = 0; i < 8; i++)
                Blade(stalk, CreateRotationX(-.25f) * CreateRotationY(i * 2.4f) * CreateTranslation(0, 2.2f + i * 1.25f, 0), 3.6f - .16f * i, 1.25f, .5f, .15f, .08f, Leaf, Rgb(.35f, .48f, .2f), 8, 6);
            var tip = CreateRotationX(.18f) * CreateTranslation(head);
            for (int ring = 0; ring < 2; ring++)
                for (int k = 0; k < 20; k++)
                    Blade(petals, CreateRotationY(0) * CreateRotationX(-MathF.PI / 2 + .1f + ring * .18f) * CreateTranslation(0, 1.05f, .02f * ring) * CreateRotationZ(MathF.Tau * (k + ring * .5f) / 20) * tip, 2, .42f, .1f, .15f, 0, Rgb(.93f, .5f, .015f), Rgb(.85f, .38f, .01f), 5, 2);
            face.Ball(head, new(1.45f, 1.45f, .42f), default, 40, null, d =>
            {
                float r = new Vector2(d.X, d.Y).Length();
                return Tone(Vector4.Lerp(Rgb(.16f, .1f, .02f), Rgb(.09f, .035f, .01f), r), .7f + .6f * (MathF.Sin(MathF.Atan2(d.X, d.Y) * 21 + r * 30) > 0 ? 1 : 0));
            }, turn: CreateRotationX(.18f));
            return (stalk, petals, face);
        }
        var tall = Plant(new(.7f, .02f, .02f, 0), 14, 1.4f);
        Grow(d => Sunflower(d).Stalk.Mesh(tall), suns, 26, .5f);
        Grow(d => Sunflower(d).Petals.Mesh(tall), suns, 26, .5f);
        Grow(d => Sunflower(d).Face.Mesh(Plant(new(.7f, .02f, 0, 0), 14, 1.4f, 0, 0)), suns, 26, .5f);
    }

    // A turn that takes Y to a direction.
    private static Quaternion Facing(Vector3 up)
    {
        var x = Vector3.Normalize(Vector3.Cross(up, MathF.Abs(up.Z) > .9f ? Vector3.UnitX : Vector3.UnitZ));
        return Track.Facing(x, up, Vector3.Cross(x, up));
    }

    private void Fence()
    {
        var shape = new Shape();
        const float Wide = 5, High = 25;
        // A picket with a round top.
        for (int i = 0; i < 12; i++)
        {
            float a = MathF.PI * i / 12, b = MathF.PI * (i + 1) / 12;
            Vector3 P(float angle, float z) => new(-MathF.Cos(angle) * Wide / 2, High + MathF.Sin(angle) * Wide / 2, z);
            shape.Quad(new(0, High, .4f), P(b, .4f), P(a, .4f), new(0, High, .4f), Vector4.One);
            shape.Quad(P(a, .4f), P(b, .4f), P(b, -.4f), P(a, -.4f), Vector4.One);
        }
        shape.Box(new(0, High / 2, 0), new(Wide, High, .8f), Vector4.One);
        var picket = shape.Painted(0, .7f);
        var places = new List<Instance>();
        var rails = new Shape();
        foreach (var (from, to) in ((Vector2, Vector2)[])[(new(-150, 142), new(150, 142)), (new(150, 142), new(150, -162)), (new(150, -162), new(-150, -162)), (new(-150, -162), new(-150, 142))])
        {
            var way = Vector2.Normalize(to - from);
            float length = Vector2.Distance(from, to), turn = MathF.Atan2(-way.Y, way.X);
            // The front looks into the garden.
            for (float d = 2.9f; d < length; d += 5.9f)
            {
                var p = from + way * d;
                float tone = .82f + .22f * SeededNoise.At((int)d, (int)from.X);
                places.Add(new(CreateScale(1, .94f + .08f * SeededNoise.At((int)d, 3), 1) * CreateRotationY(turn) * CreateTranslation(p.X, 0, p.Y), new(.72f * tone, .78f * tone, .74f * tone, 1)));
            }
            var middle = (from + to) / 2;
            foreach (float high in (ReadOnlySpan<float>)[6.5f, 19]) rails.Box(new(middle.X + way.Y * 1.0f, high, middle.Y - way.X * 1.0f), new(length, 2.6f, 1), Rgb(.5f, .55f, .52f), CreateRotationY(turn));
        }
        Still(picket, places);
        Still(rails.Painted(0, .7f));
    }

    // Shrubs and trees behind the fence: clumps of leaves on a ball.
    private void Trees()
    {
        var shape = new Shape();
        for (int i = 0; i < 22; i++)
        {
            var way = Vector3.Normalize(new(_dice.Range(-1, 1), _dice.Range(-.6f, 1), _dice.Range(-1, 1)));
            Blade(shape, CreateRotationX(_dice.Range(-1.2f, 1.2f)) * CreateRotationY(_dice.Range(0, 6.28f)) * CreateTranslation(way * .75f), 1.2f, .42f, .4f, .1f, 0, Rgb(.09f, .21f, .045f), Rgb(.13f, .26f, .06f), 2, 1);
        }
        var clump = shape.Mesh(Plant(new(0, .02f, .05f, 0), 3, 2, 0, .3f));
        var clumps = new List<Instance>();
        List<Instance> cores = [], trunks = [];
        for (int i = 0; i < 30; i++)
        {
            float turn = MathF.Tau * (i + _dice.Range(-.3f, .3f)) / 30, far = _dice.Range(215, 285), size = _dice.Range(26, 42);
            var middle = new Vector3(MathF.Sin(turn) * far, size * _dice.Range(.75f, 1.5f), MathF.Cos(turn) * far - 10);
            float warm = _dice.Range(0, 1);
            cores.Add(new(CreateScale(size * .86f) * CreateTranslation(middle), Vector4.One));
            trunks.Add(new(CreateScale(size * .1f, middle.Y, size * .1f) * CreateTranslation(middle.X, middle.Y / 2, middle.Z), Vector4.One));
            for (int k = 0; k < 110; k++)
            {
                // Evenly around the ball. Only the side toward the garden counts.
                float y = 1 - 2 * (k + .5f) / 110, r = MathF.Sqrt(1 - y * y), a = k * 2.39996f;
                var way = new Vector3(r * MathF.Cos(a), y, r * MathF.Sin(a));
                if (Vector3.Dot(way, Vector3.Normalize(middle with { Y = 0 })) > .35f) continue;
                float lump = .82f + .3f * SeededNoise.Value(way * 2.2f + new Vector3(i * 7), 4), light = .75f + .35f * lump + .12f * way.Y;
                clumps.Add(new(CreateScale(size * .2f) * CreateRotationY(a) * CreateTranslation(middle + way * size * lump), new Vector4(Vector3.Lerp(new(.8f, 1, .85f), new(1.5f, 1.25f, .7f), warm) * light, 1)));
            }
        }
        var core = new Shape();
        core.Ball(default, Vector3.One, Rgb(.025f, .06f, .015f), 24);
        Still(core.Painted(0, 1), cores);
        var trunk = new Shape();
        trunk.Lathe(new(0, -.5f, 0), Vector3.UnitY, 10, (_, _) => Rgb(.12f, .08f, .05f), (1.2f, 0), (1, 1));
        Still(trunk.Painted(0, .95f), trunks);
        Still(clump, clumps);
    }

    // Fair weather, as puffs of white far behind the trees.
    private void Clouds()
    {
        var puff = new Shape();
        puff.Ball(default, Vector3.One, Vector4.One, 28);
        var mesh = puff.Painted(0, 1, new(.3f, .34f, .4f));
        var places = new List<Instance>();
        for (int i = 0; i < 13; i++)
        {
            float turn = MathF.Tau * (i + _dice.Range(-.3f, .3f)) / 13, far = 700, wide = _dice.Range(60, 120), high = _dice.Range(170, 330);
            var middle = new Vector3(MathF.Sin(turn) * far, high, MathF.Cos(turn) * far);
            Vector3 side = new(MathF.Cos(turn), 0, -MathF.Sin(turn));
            for (int k = 0; k < 11; k++)
            {
                float x = _dice.Range(-1, 1), size = wide * (.2f + .24f * (1 - x * x)) * _dice.Range(.8f, 1.2f);
                places.Add(new(CreateScale(size * 1.25f, size * .85f, size) * CreateTranslation(middle + side * (x * wide) + new Vector3(0, size * .5f + _dice.Range(0, 8), 0)), Vector4.One));
            }
        }
        if (places.Count > 0) _batches.Add(new(mesh, [.. places]) { StaticTransforms = true, Passes = RenderPass.Color });
    }

    /// <summary>Petals of a foxglove that lie on the track and point the way.</summary>
    public static Mesh Petals()
    {
        var shape = new Shape();
        for (int i = 0; i < Track.Petals.Length; i++)
            for (int k = 0; k < 4; k++)
                foreach (int side in (ReadOnlySpan<int>)[-1, 1])
                {
                    var s = Track.At(Track.Petals[i] + k * 1.5f + 1);
                    var frame = CreateRotationY(side * -2.45f) * CreateFromQuaternion(s.Rotation) * CreateTranslation(s.At(Track.PetalLanes[i], .05f));
                    shape.Sheet(6, 4, (u, v) =>
                    {
                        float x = v * 2 - 1, w = .5f * MathF.Pow(MathF.Sin(MathF.PI * MathF.Pow(u * .92f + .04f, .7f)), .7f);
                        return Vector3.Transform(new Vector3(x * w, .02f + .12f * x * x + .06f * u, u * 1.9f), frame);
                    }, (u, v) => Vector4.Lerp(Rgb(.95f, .5f, .75f), Rgb(.8f, .06f, .42f), u));
                }
        return shape.Painted(0, .4f, new(.35f, .03f, .16f));
    }

    /// <summary>An open pod with its peas, to pick up.</summary>
    public static (Mesh Shell, Mesh Peas) Pod()
    {
        Shape shell = new(), peas = new();
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
            shell.Sheet(10, 5, (u, v) =>
            {
                float t = u * 2 - 1, w = .34f * MathF.Sqrt(MathF.Max(0, 1 - t * t * t * t)), a = v * 1.75f;
                return new(side * w * MathF.Sin(a), -w * MathF.Cos(a) + .16f * t * t, t * .95f);
            }, (_, v) => Vector4.Lerp(Rgb(.1f, .36f, .04f), Rgb(.3f, .6f, .1f), v));
        shell.Rod([new(0, .16f, .93f), new(0, .3f, 1.15f), new(.04f, .5f, 1.2f)], .05f, .03f, Stem, 6);
        for (int i = 0; i < 3; i++) peas.Ball(new(0, -.02f, (i - 1) * .5f), new(.25f, .25f, .25f), Rgb(.3f, .68f, .06f), 16);
        return (shell.Painted(0, .4f), peas.Painted(0, .25f, new(.03f, .1f, .005f)));
    }
}
