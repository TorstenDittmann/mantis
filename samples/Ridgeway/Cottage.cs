using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// A timbered cottage in one mesh for each scanned material. Nothing on it is quite straight: walls bulge, beams differ,
/// the ridge sags and every tile lies a little differently. Vertex colors hold the dirt below eaves and near the ground.
/// </summary>
internal static class Cottage
{
    private const float Wide = 2.3f, Deep = 1.8f, Floor = -.7f, Sill = .55f, Eave = 2.65f, Ridge = 4.55f;

    /// <summary>The house around its middle on the ground, with its door towards +Z. The glass is the last mesh.</summary>
    public static (Mesh[] Solid, Mesh Glass) Build(bool slate, int seed)
    {
        var random = new Random(seed);
        Part plaster = new(), rubble = new(), timber = new(), planks = new(), roof = new(), clay = new(), glass = new();
        Walls(plaster, random);
        Foundation(rubble, random);
        Frame(timber, random);
        Roof(roof, clay, timber, slate ? 11 : 8, slate ? 2.5f : 2.7f, random);
        Chimney(rubble, clay, random);
        Door(planks, timber, rubble, random);
        foreach (var (at, turn) in (ReadOnlySpan<(Vector3, float)>)[(new(-.95f, 1.5f, Deep), 0), (new(-Wide, 1.5f, -.1f), -PI / 2), (new(Wide, 1.5f, .15f), PI / 2)])
            Window(planks, timber, glass, Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at), random);
        Woodpile(timber, random);
        Fence(timber, random);

        var paint = slate ? new Vector4(.36f, .62f, .8f, 1) : new Vector4(.5f, .85f, .55f, 1);
        return ([
            plaster.Mesh("plaster", slate ? new(1, .97f, .88f, 1) : new(1, .9f, .74f, 1), .9f),
            rubble.Mesh("rubble", Vector4.One, .95f),
            timber.Mesh("timber", new(.62f, .47f, .36f, 1), .9f),
            planks.Mesh("planks", paint, .8f),
            roof.Mesh(slate ? "slates" : "tiles", Vector4.One, .85f),
            clay.Mesh("tiles", slate ? new(.55f, .58f, .65f, 1) : new(.9f, .85f, .8f, 1), .85f),
        ], glass.Glass());
    }

    // Four walls and two gables, as grids that bulge between the beams.
    private static void Walls(Part part, Random random)
    {
        const int Columns = 14, Rows = 9;
        for (int side = 0; side < 4; side++)
        {
            bool gable = side % 2 == 1;
            var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, side * PI / 2);
            float half = gable ? Deep : Wide, away = gable ? Wide : Deep, phase = random.NextSingle() * 9;
            Vector3 At(float u, float v)
            {
                float x = (u * 2 - 1) * half, top = gable ? float.Lerp(Ridge - .12f, Eave, Abs(u * 2 - 1)) : Eave;
                float y = float.Lerp(Sill - .1f, top, v);
                float bulge = .022f * Sin(x * 2.6f + phase) * Sin(y * 2.1f + phase * 1.7f) + .01f * Sin(x * 7.1f + y * 5.3f);
                return Vector3.Transform(new(x, y, away + bulge * Sin(u * PI)), turn);
            }
            part.Grid(Columns, gable ? Rows * 2 : Rows, At, p =>
            {
                // Splashes near the ground, and shade and streaks below the eaves.
                float low = Math.Clamp((p.Y - Sill) / .9f, 0, 1), high = Math.Clamp((Eave + .1f - p.Y) / .5f, 0, 1);
                float streak = .9f + .1f * Sin(p.X * 11 + p.Z * 13 + phase);
                var dirt = Vector3.Lerp(new(.62f, .57f, .46f), Vector3.One, .25f + .75f * low * streak);
                return new(gable && p.Y > Eave ? dirt : dirt * (.72f + .28f * high), 1);
            }, 2.6f, gable, phase);
        }
    }

    private static void Foundation(Part part, Random random)
    {
        part.Box(new(0, (Floor + Sill) / 2, 0), new(Wide + .11f, (Sill - Floor) / 2, Deep + .11f), Quaternion.Identity, 2.2f, .06f, random, p => .75f + .25f * Math.Clamp(p.Y / .3f, 0, 1), jitter: .02f, cuts: 6);
        // Dressed stones at the corners.
        foreach (int x in (ReadOnlySpan<int>)[-1, 1])
            foreach (int z in (ReadOnlySpan<int>)[-1, 1])
                part.Box(new(x * (Wide + .06f), .25f, z * (Deep + .06f)), new(.17f, .36f, .17f), Wobble(random, .03f), 1.7f, .045f, random, _ => 1);
    }

    private static void Frame(Part part, Random random)
    {
        void Beam(Vector3 a, Vector3 b, float thick, float deep = 0) => part.Beam(a, b, thick, deep == 0 ? thick : deep, random);
        foreach (int x in (ReadOnlySpan<int>)[-1, 1])
            foreach (int z in (ReadOnlySpan<int>)[-1, 1]) Beam(new(x * Wide, Sill - .02f, z * Deep), new(x * (Wide - .01f), Eave + .06f, z * Deep), .115f);
        foreach (int z in (ReadOnlySpan<int>)[-1, 1])
        {
            float at = z * (Deep + .01f);
            Beam(new(-Wide - .16f, Sill + .06f, at), new(Wide + .16f, Sill + .04f, at), .085f);
            Beam(new(-Wide - .2f, Eave, at), new(Wide + .2f, Eave - .02f, at), .1f);
            // The rail is open where the door is.
            Beam(new(-Wide, 1.04f, at), new(z > 0 ? .34f : Wide, 1.02f, at), .06f);
            Beam(new(-1.65f, Sill, at), new(-1.63f, Eave, at), .07f);
            Beam(new(-.27f, Sill, at), new(-.25f, Eave, at), .07f);
            Beam(new(1.62f, Sill, at), new(1.6f, Eave, at), .07f);
            Beam(new(Wide - .1f, Sill + .1f, at), new(1.68f, 1.95f, at), .055f);
            if (z < 0) Beam(new(.1f, 1.1f, at), new(1.5f, Eave - .1f, at), .055f);
        }
        foreach (int x in (ReadOnlySpan<int>)[-1, 1])
        {
            float at = x * (Wide + .01f);
            Beam(new(at, Sill + .05f, -Deep - .14f), new(at, Sill + .05f, Deep + .14f), .085f);
            Beam(new(at, Eave + .02f, -Deep - .12f), new(at, Eave, Deep + .12f), .095f);
            Beam(new(at, 1.03f, -Deep), new(at, 1.02f, Deep), .06f);
            foreach (float z in (ReadOnlySpan<float>)[-.72f, .74f]) Beam(new(at, Sill, z), new(at, Eave, z + .02f), .065f);
            Beam(new(at, Eave, 0), new(at, Ridge - .15f, 0), .075f);
            foreach (int z in (ReadOnlySpan<int>)[-1, 1])
            {
                Beam(new(at, Sill + .1f, z * (Deep - .08f)), new(at, 1.9f, z * .82f), .055f);
                Beam(new(at, Eave + .08f, z * .95f), new(at, 3.55f, z * .06f), .06f);
            }
            Beam(new(at, 3.4f, -.85f), new(at, 3.39f, .85f), .06f);
        }
        // Rafter ends below the eaves.
        for (int i = 0; i < 9; i++)
            foreach (int z in (ReadOnlySpan<int>)[-1, 1])
            {
                float x = -Wide + .12f + i * (2 * Wide - .24f) / 8;
                Beam(new(x, Eave + .1f, z * (Deep - .1f)), new(x + .01f, Eave - .19f, z * (Deep + .34f)), .045f, .06f);
            }
    }

    // Rows of tiles whose lower edges lie on the row below.
    private static void Roof(Part tiles, Part clay, Part timber, int rows, float size, Random random)
    {
        const float Out = Wide + .38f;
        const int Columns = 34;
        float run = Deep + .42f, drop = Ridge - (Eave - .24f), length = Sqrt(run * run + drop * drop), row = size / rows;
        int count = (int)Ceiling(length / row);
        // The ridge sags between the gables, and the rafters below the tiles are not level either.
        float Sag(float x, float down) => -.09f * (1 - x * x / (Out * Out)) - .025f * Sin(x * 1.9f + down * 1.3f) - .012f * Sin(x * 6.1f + down * 2.9f);
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            var slope = new Vector3(0, -drop, side * run) / length;
            var up = Vector3.Normalize(new Vector3(0, run, side * drop));
            for (int r = 0; r < count; r++)
            {
                float from = r * row, to = Min(length, (r + 1) * row + .03f);
                var offsets = new float[Columns + 1];
                for (int c = 0; c <= Columns; c++) offsets[c] = .018f * (random.NextSingle() - .5f) + (random.NextSingle() > .97f ? .03f : 0);
                float shade = .88f + .16f * random.NextSingle();
                Vector3 At(int c, float along, float lift)
                {
                    float x = ((float)c / Columns * 2 - 1) * Out;
                    return new Vector3(x, Ridge + .1f + Sag(x, along), 0) + slope * along + up * (lift + offsets[c]);
                }
                Vector2 Uv(Vector3 p, float along) => new((p.X * side + Out) / size, along / size);
                for (int c = 0; c < Columns; c++)
                {
                    // Moss and dirt gather at the eaves, and lighter tiles were replaced.
                    float tone = shade * (.8f + .2f * Math.Clamp((length - from) / .8f, 0, 1)) * (.93f + .14f * random.NextSingle());
                    Vector4 color = new(tone, tone, tone * .98f, 1);
                    Vector3 a = At(c, from, 0), b = At(c + 1, from, 0), d = At(c, to, .042f), e = At(c + 1, to, .042f), f = At(c, to, -.02f), g = At(c + 1, to, -.02f);
                    tiles.Quad(a, b, e, d, up, color, Uv(a, from), Uv(b, from), Uv(e, to - .032f), Uv(d, to - .032f), side < 0);
                    tiles.Quad(d, e, g, f, slope, color * new Vector4(.55f, .55f, .55f, 1), Uv(d, to - .06f), Uv(e, to - .06f), Uv(g, to - .03f), Uv(f, to - .03f), side < 0);
                }
            }
            // The underside and the boards along the gables.
            Vector3 High(float x) => new(x, Ridge + .06f + Sag(x, 0), 0);
            Vector3 Low(float x) => High(x) + slope * (length - .02f) - up * .02f;
            Vector4 dark = new(.4f, .4f, .4f, 1);
            timber.Quad(High(-Out + .02f), High(Out - .02f), Low(Out - .02f), Low(-Out + .02f), -up, dark, new(0, 0), new(0, 4), new(2, 4), new(2, 0), side > 0);
            foreach (int x in (ReadOnlySpan<int>)[-1, 1])
                timber.Beam(High(x * (Out + .01f)) - up * .03f, Low(x * (Out + .01f)) - up * .03f, .03f, .1f, random, up);
        }
        // Half-round tiles along the ridge.
        for (int i = 0; i < 13; i++)
        {
            float x = -Out + (i + .5f) * 2 * Out / 13, tone = .8f + .3f * random.NextSingle();
            clay.Tube(new(x - .24f, Ridge + .06f + Sag(x - .2f, 0) + .012f * (i % 2), 0), new(x + .24f, Ridge + .075f + Sag(x + .2f, 0) + .012f * (i % 2), .01f * (random.NextSingle() - .5f)), .125f, .135f, 10, new(tone, tone, tone, 1), .9f, half: true);
        }
    }

    private static void Chimney(Part rubble, Part clay, Random random)
    {
        var at = new Vector3(-1.35f, 0, -.55f);
        rubble.Box(at + new Vector3(0, 4.25f, 0), new(.32f, .95f, .32f), Wobble(random, .015f), 1.6f, .04f, random, p => .6f + .4f * Math.Clamp((5.3f - p.Y) / .7f, 0, 1), .015f, 3);
        rubble.Box(at + new Vector3(0, 5.2f, 0), new(.4f, .06f, .4f), Wobble(random, .02f), 1.6f, .03f, random, _ => .7f);
        clay.Tube(at + new Vector3(.01f, 5.2f, 0), at + new Vector3(0, 5.62f, .01f), .16f, .13f, 12, new(.75f, .7f, .68f, 1), .6f);
        clay.Tube(at + new Vector3(0, 5.6f, .01f), at + new Vector3(0, 5.3f, .01f), .105f, .105f, 12, new(.05f, .05f, .05f, 1), .6f);
    }

    private static void Door(Part planks, Part timber, Part rubble, Random random)
    {
        const float X = .72f, Z = Deep;
        planks.Panel(new(X, 1.28f, Z + .01f), new(.45f, .97f), .05f, random, .9f);
        foreach (int side in (ReadOnlySpan<int>)[-1, 1]) timber.Beam(new(X + side * .52f, .3f, Z + .03f), new(X + side * .51f, 2.36f, Z + .03f), .07f, .1f, random);
        timber.Beam(new(X - .66f, 2.35f, Z + .04f), new(X + .66f, 2.36f, Z + .04f), .085f, .12f, random);
        // Battens, a latch and a worn doorstep.
        foreach (float y in (ReadOnlySpan<float>)[.62f, 1.9f]) timber.Beam(new(X - .42f, y, Z + .045f), new(X + .42f, y + .01f, Z + .045f), .055f, .025f, random);
        timber.Box(new(X + .33f, 1.22f, Z + .07f), new(.025f, .09f, .03f), Quaternion.Identity, .5f, .01f, random, _ => .25f);
        rubble.Box(new(X, .14f, Z + .3f), new(.72f, .16f, .3f), Wobble(random, .02f), 2.1f, .05f, random, _ => 1.1f, .02f, 3);
    }

    private static void Window(Part planks, Part timber, Part glass, Matrix4x4 place, Random random)
    {
        timber.Place = planks.Place = glass.Place = place;
        const float W = .46f, H = .43f;
        glass.Quad(new(-W, H, .04f), new(W, H, .04f), new(W, -H, .04f), new(-W, -H, .04f), Vector3.UnitZ, Vector4.One, new(0, 0), new(1, 0), new(1, 1), new(0, 1), true);
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
        {
            timber.Beam(new(s * W, -H - .05f, .05f), new(s * W, H + .05f, .05f), .05f, .06f, random);
            timber.Beam(new(-W - .06f, s * H, .055f), new(W + .06f, s * H, .055f), .05f, .065f, random);
            // Shutters that stand open at different angles.
            float open = .15f + .3f * random.NextSingle();
            planks.Place = Matrix4x4.CreateRotationY(-s * open) * Matrix4x4.CreateTranslation(s * (W + .36f), 0, .06f + .13f * open) * place;
            planks.Panel(Vector3.Zero, new(.25f, H + .03f), .022f, random, .5f);
        }
        timber.Beam(new(0, -H, .055f), new(0, H, .055f), .018f, .02f, random);
        foreach (float y in (ReadOnlySpan<float>)[-.14f, .15f]) timber.Beam(new(-W, y, .055f), new(W, y, .055f), .015f, .018f, random);
        timber.Beam(new(-W - .12f, -H - .07f, .09f), new(W + .12f, -H - .075f, .09f), .03f, .1f, random);
        timber.Place = planks.Place = glass.Place = Matrix4x4.Identity;
    }

    // Split logs against the back half of the gable that faces the depot.
    private static void Woodpile(Part part, Random random)
    {
        for (int row = 0; row < 6; row++)
            for (int i = 0; i < 9 - row / 2; i++)
            {
                float radius = .075f + .03f * random.NextSingle(), z = -1.6f + i * .19f + .09f * (row % 2) + .03f * random.NextSingle();
                Vector3 from = new(Wide + .16f + .04f * random.NextSingle(), .06f + row * .155f, z), to = from + new Vector3(.52f + .08f * random.NextSingle(), 0, .02f);
                float tone = 1.1f + .7f * random.NextSingle();
                part.Tube(from, to, radius, radius * .95f, 7, new(tone, tone * .92f, tone * .78f, 1), .8f, caps: true);
            }
    }

    private static void Fence(Part part, Random random)
    {
        // Along the back, where nobody walks. One post leans and one rail has dropped at its end.
        Vector3? last = null;
        for (int i = 0; i < 8; i++)
        {
            var foot = new Vector3(-4.6f + i * 1.45f, 0, -3.5f + .25f * Sin(i * .9f));
            float lean = i == 5 ? .22f : .05f * (random.NextSingle() - .5f);
            part.Beam(foot - new Vector3(0, .9f, 0), foot + new Vector3(lean, 1.02f + .1f * random.NextSingle(), .04f * random.NextSingle()), .06f, .06f, random);
            if (last is { } from)
                foreach (float y in (ReadOnlySpan<float>)[.42f, .82f])
                    part.Beam(from + new Vector3(-.12f, y, .07f), foot + new Vector3(.12f, i == 6 && y > .5f ? .3f : y + .06f * (random.NextSingle() - .5f), .07f), .045f, .022f, random);
            last = foot;
        }
    }

    private static Quaternion Wobble(Random random, float most) =>
        Quaternion.CreateFromYawPitchRoll((random.NextSingle() - .5f) * 2 * most, (random.NextSingle() - .5f) * most, (random.NextSingle() - .5f) * most);

    /// <summary>Collects the surfaces of one material. Texture coordinates are in pictures.</summary>
    internal sealed class Part
    {
        private readonly List<Vertex> _vertices = [];
        private readonly List<uint> _indices = [];
        public Matrix4x4 Place { get; set; } = Matrix4x4.Identity;

        private void Add(Vector3 at, Vector3 normal, Vector4 color, Vector2 uv) =>
            _vertices.Add(new(Vector3.Transform(at, Place), Vector3.Normalize(Vector3.TransformNormal(normal, Place)), color with { W = 1 }, uv));

        /// <summary>Corners around the face. Turned says that they run against its normal.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Vector4 color, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, bool turned)
        {
            uint n = (uint)_vertices.Count;
            Add(a, normal, color, ua);
            Add(b, normal, color, ub);
            Add(c, normal, color, uc);
            Add(d, normal, color, ud);
            bool flip = Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0;
            _indices.AddRange(flip ? [n, n + 2, n + 1, n, n + 3, n + 2] : [n, n + 1, n + 2, n, n + 2, n + 3]);
        }

        public void Grid(int columns, int rows, Func<float, float, Vector3> at, Func<Vector3, Vector4> color, float size, bool sideways, float shift)
        {
            uint first = (uint)_vertices.Count;
            for (int r = 0; r <= rows; r++)
                for (int c = 0; c <= columns; c++)
                {
                    float u = (float)c / columns, v = (float)r / rows;
                    Vector3 p = at(u, v), a = at(Min(1, u + .01f), v) - at(Max(0, u - .01f), v), b = at(u, Min(1, v + .01f)) - at(u, Max(0, v - .01f));
                    // At the peak of a gable the rows have no width.
                    var normal = Vector3.Cross(a, b);
                    Add(p, normal, color(p), new(((sideways ? p.Z : p.X) + shift) / size, -(p.Y + shift) / size));
                }
            uint n = (uint)columns + 1;
            for (uint r = 0; r < rows; r++)
                for (uint c = 0; c < columns; c++)
                {
                    uint i = first + r * n + c;
                    _indices.AddRange([i, i + 1, i + n + 1, i, i + n + 1, i + n]);
                }
        }

        /// <summary>A block with chamfered edges, so that they catch the light.</summary>
        public void Box(Vector3 middle, Vector3 half, Quaternion turn, float size, float chamfer, Random random, Func<Vector3, float> shade, float jitter = 0, int cuts = 1)
        {
            float phase = random.NextSingle() * 7;
            for (int axis = 0; axis < 3; axis++)
                foreach (int side in (ReadOnlySpan<int>)[-1, 1])
                {
                    Vector3 n = Axis(axis) * side, u = Axis((axis + 1) % 3), v = Axis((axis + 2) % 3);
                    // The upright direction runs along the picture's height.
                    if (axis == 0) (u, v) = (v, u);
                    float hu = Vector3.Dot(half, u), hv = Vector3.Dot(half, v), hn = Vector3.Dot(half, Axis(axis));
                    uint first = (uint)_vertices.Count;
                    int w = cuts + 3;
                    for (int j = 0; j < w; j++)
                        for (int i = 0; i < w; i++)
                        {
                            float a = Along(i, w, hu, chamfer), b = Along(j, w, hv, chamfer);
                            bool rimA = i == 0 || i == w - 1, rimB = j == 0 || j == w - 1;
                            float into = rimA || rimB ? chamfer * .6f : 0;
                            if (rimA && rimB) (a, b) = (a * (1 - .3f * chamfer / hu), b * (1 - .3f * chamfer / hv));
                            var p = u * a + v * b + n * (hn - into);
                            p += n * jitter * (Sin(a * 5.1f + phase) * Cos(b * 6.3f + phase * 2) + .6f * Sin(a * 13 + b * 11 + phase)) * (rimA || rimB ? 0 : 1);
                            var normal = n + (rimA ? u * Sign(a) * .75f : default) + (rimB ? v * Sign(b) * .75f : default);
                            var at = middle + Vector3.Transform(p, turn);
                            Add(at, Vector3.Transform(normal, turn), new(new(shade(at)), 1), new((a + middle.X + middle.Z + phase * .3f) / size, -(b + middle.Y) / size));
                        }
                    bool flip = Vector3.Dot(Vector3.Cross(u, v), n) < 0;
                    for (uint j = 0; j < w - 1; j++)
                        for (uint i = 0; i < w - 1; i++)
                        {
                            uint k = first + j * (uint)w + i, m = k + (uint)w;
                            _indices.AddRange(flip ? [k, m + 1, k + 1, k, m, m + 1] : [k, k + 1, m + 1, k, m + 1, m]);
                        }
                }

            static Vector3 Axis(int i) => i == 0 ? Vector3.UnitX : i == 1 ? Vector3.UnitY : Vector3.UnitZ;
            static float Along(int i, int w, float half, float chamfer) => i == 0 ? -half : i == w - 1 ? half : float.Lerp(-half + chamfer, half - chamfer, (i - 1f) / (w - 3));
        }

        /// <summary>A hewn beam from one point to another. Its width changes a little and its grain runs along it.</summary>
        public void Beam(Vector3 from, Vector3 to, float thick, float deep, Random random, Vector3? up = null)
        {
            var along = Vector3.Normalize(to - from);
            var guide = up ?? (Abs(along.Y) > .7f ? Vector3.UnitZ : Vector3.UnitY);
            var side = Vector3.Normalize(Vector3.Cross(guide, along));
            var top = Vector3.Cross(along, side);
            float length = Vector3.Distance(from, to), phase = random.NextSingle() * 7, shift = random.NextSingle(), tone = .8f + .35f * random.NextSingle();
            int joints = Math.Max(2, (int)(length / .5f));
            // Eight corners: an oblong with its edges cut off. Every face keeps its own vertices.
            ReadOnlySpan<Vector2> corner = [new(1, .72f), new(.72f, 1), new(-.72f, 1), new(-1, .72f), new(-1, -.72f), new(-.72f, -1), new(.72f, -1), new(1, -.72f)];
            for (int f = 0; f < 8; f++)
            {
                var (a, b) = (corner[f], corner[(f + 1) % 8]);
                var normal = Vector3.Normalize(side * (a.X + b.X) / thick + top * (a.Y + b.Y) / deep);
                uint start = (uint)_vertices.Count;
                for (int j = 0; j <= joints; j++)
                {
                    float t = (float)j / joints, s = t * length, wide = 1 + .07f * Sin(s * 3.1f + phase) + .04f * Sin(s * 8.3f + phase * 2);
                    var center = Vector3.Lerp(from, to, t) + (side * Sin(s * 1.7f + phase) + top * Cos(s * 1.3f + phase)) * .006f;
                    float end = j == 0 || j == joints ? .8f : 1;
                    foreach (var (c, u) in (ReadOnlySpan<(Vector2, float)>)[(a, f * .13f), (b, f * .13f + (f % 2 == 0 ? .05f : .3f * Max(.4f, thick * 6)))])
                        Add(center + (side * c.X * thick + top * c.Y * deep) * wide, normal, new(new(tone * end * (f % 2 == 0 ? 1.18f : 1)), 1), new(u + shift, s * .7f + phase));
                }
                for (uint j = 0; j < joints; j++)
                {
                    uint i = start + 2 * j;
                    _indices.AddRange([i, i + 1, i + 3, i, i + 3, i + 2]);
                }
            }
            foreach (var (at, way) in (ReadOnlySpan<(Vector3, int)>)[(from, -1), (to, 1)])
            {
                uint start = (uint)_vertices.Count;
                foreach (var c in corner) Add(at + side * c.X * thick + top * c.Y * deep, along * way, new(new(tone * .75f), 1), new(shift + c.X * thick, phase + c.Y * deep));
                for (uint i = 1; i < 7; i++) _indices.AddRange(way > 0 ? [start, start + i, start + i + 1] : [start, start + i + 1, start + i]);
            }
        }

        /// <summary>Boards side by side, each at its own depth. The picture holds seven of them.</summary>
        public void Panel(Vector3 middle, Vector2 half, float thick, Random random, float size)
        {
            const float Board = 1f / 7;
            int boards = Math.Max(3, (int)Round(2 * half.X / (Board * size * 1.4f)));
            float wide = 2 * half.X / boards;
            int pick = random.Next(7);
            for (int i = 0; i < boards; i++)
            {
                float x = middle.X - half.X + (i + .5f) * wide, out_ = .008f * (random.NextSingle() - .5f), tone = .85f + .3f * random.NextSingle(), low = .012f * random.NextSingle();
                float u = ((pick + i) % 7 + .06f) * Board, v = random.NextSingle();
                Vector3 a = new(x - wide * .48f, middle.Y + half.Y, middle.Z + thick + out_), b = a with { X = x + wide * .48f }, c = b with { Y = middle.Y - half.Y + low }, d = a with { Y = c.Y };
                Vector4 color = new(tone, tone, tone, 1);
                float tall = 2 * half.Y / size * .5f;
                Quad(a, b, c, d, Vector3.UnitZ, color, new(u, v), new(u + .88f * Board, v), new(u + .88f * Board, v + tall), new(u, v + tall), false);
                var back = new Vector3(0, 0, -2 * thick);
                Vector4 dark = color * .45f;
                Quad(b, b + back, c + back, c, Vector3.UnitX, dark, new(u, v), new(u + .02f, v), new(u + .02f, v + tall), new(u, v + tall), false);
                Quad(a + back, a, d, d + back, -Vector3.UnitX, dark, new(u, v), new(u + .02f, v), new(u + .02f, v + tall), new(u, v + tall), false);
                Quad(a + back, b + back, b, a, Vector3.UnitY, color, new(u, v), new(u + .1f, v), new(u + .1f, v + .03f), new(u, v + .03f), false);
                Quad(b + back, a + back, d + back, c + back, -Vector3.UnitZ, dark, new(u, v), new(u + .1f, v), new(u + .1f, v + tall), new(u, v + tall), false);
            }
        }

        public void Tube(Vector3 from, Vector3 to, float a, float b, int sides, Vector4 color, float size, bool half = false, bool caps = false)
        {
            var along = Vector3.Normalize(to - from);
            var side = Vector3.Normalize(Vector3.Cross(Abs(along.Y) > .7f ? Vector3.UnitZ : Vector3.UnitY, along));
            var top = Vector3.Cross(along, side);
            float arc = half ? PI * 1.1f : Tau, start = half ? -.05f * PI : 0, length = Vector3.Distance(from, to);
            uint first = (uint)_vertices.Count;
            for (int s = 0; s <= sides; s++)
            {
                var (sin, cos) = SinCos(start + arc * s / sides);
                var normal = side * cos + top * sin;
                float u = arc * a * s / sides / size;
                Add(from + normal * a, normal, color, new(u, from.X));
                Add(to + normal * b, normal, color, new(u, from.X + length / size));
            }
            for (uint s = 0; s < sides; s++)
            {
                uint i = first + 2 * s;
                _indices.AddRange([i, i + 2, i + 3, i, i + 3, i + 1]);
            }
            if (!caps) return;
            foreach (var (at, way, radius) in (ReadOnlySpan<(Vector3, int, float)>)[(from, -1, a), (to, 1, b)])
            {
                uint n = (uint)_vertices.Count;
                for (int s = 0; s < sides; s++)
                {
                    var (sin, cos) = SinCos(Tau * s / sides);
                    Add(at + (side * cos + top * sin) * radius, along * way, color * 1.25f, new(cos * radius * 2 + at.Z, sin * radius * .6f + at.Y));
                }
                for (uint i = 1; i < sides - 1; i++) _indices.AddRange(way > 0 ? [n, n + i, n + i + 1] : [n, n + i + 1, n + i]);
            }
        }

        public Mesh Mesh(string material, Vector4 color, float roughness) => new([.. _vertices], [.. _indices])
        {
            Material = new PbrMaterial(color, 0, roughness), Maps = Scans.Solid(material), Uv1 = new Vector2[_vertices.Count],
        };

        public Mesh Glass() => new([.. _vertices], [.. _indices]);
    }
}
