using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>A place on a wall of ice that an axe has struck. It stays.</summary>
/// <param name="At">Metres to the right of the middle, and above the foot.</param>
/// <param name="Size">Half the width of what broke.</param>
internal readonly record struct Bite(Vector2 At, float Size, int Tick);

/// <summary>
/// How a wall looks that is climbed with axes. Clear blue ice holds: one sees sheets of cracks and air deep in it. White ice is rotten and crumbles. Bands of
/// years run through both. The picture of a wall is made off to the side when it is first seen.
/// </summary>
internal sealed class IceFace
{
    private const float Hem = .5f; private static readonly ConditionalWeakTable<IceWall, Task<IceFace>> Made = new();
    private static int _made = -1; private Mesh _wall = null!; private static Mesh? _bite, _pit; private static Mesh[] _chip = [];

    /// <summary>Draw a wall with its holes and chips. False until its picture is ready.</summary>
    public static bool Draw(Scene scene, World world, IceWall wall, float blend)
    {
        var (atlas, look) = (Looks.Inside, Looks.Climb); if (!Made.TryGetValue(wall, out var task)) { if (OperatingSystem.IsBrowser() && _made == world.Tick) return false; _made = world.Tick; Made.Add(wall, task = Work.Run(() => Make(wall, look))); } if (!task.IsCompleted && Studio.Stage != null) task.Wait(); if (!task.IsCompletedSuccessfully) { if (task.Exception is { } e) throw e; return false; } _ = atlas;
        var side = wall.Side; var still = new Instance(new(side.X, side.Y, side.Z, 0, wall.Up.X, wall.Up.Y, wall.Up.Z, 0, wall.Out.X, wall.Out.Y, wall.Out.Z, 0, wall.Foot.X, wall.Foot.Y, wall.Foot.Z, 1), Vector4.One); scene.Batches.Add(new(task.Result._wall, [still]) { StaticTransforms = true, Id = "climb" });
        if (wall.Bites.Count == 0) return true; _bite ??= Hole(look); if (_chip.Length == 0) _chip = [.. Enumerable.Range(0, 3).Select(k => { var shape = new Shape(); FloeShape.Chunk(shape, new(.5f, .15f, .30f), (uint)k * 29 + 5, 0, new(.42f, .56f, .63f, 1), .05f); return shape.Build(look).Drawn(); })];
        var holes = new List<Instance>(); var pits = new List<Instance>(); var chips = new List<Instance>[] { [], [], [] }; float now = world.Tick + blend;
        for (int i = 0; i < wall.Bites.Count; i++)
        {
            var bite = wall.Bites[i]; float R(int k, int n) => SeededNoise.At(i, k, n, 661); float out_ = Relief(bite.At.X, bite.At.Y, Math.Clamp(wall.Rot(bite.At.X, bite.At.Y), 0, 1)); var at = wall.Point(bite.At.X, bite.At.Y) + wall.Out * (out_ + .004f);
            (bite.Size > .25f ? pits : holes).Add(new(Matrix4x4.CreateScale(bite.Size, bite.Size * 1.15f, bite.Size) * Matrix4x4.CreateRotationZ(R(1, 0) * MathF.Tau) * (still.Model with { M41 = at.X, M42 = at.Y, M43 = at.Z }), new(0, 0, 0, 1)));
            float age = (now - bite.Tick) / 60; if (age is < 0 or > 2.6f) continue; bool plate = bite.Size > .25f; int many = plate ? 90 : bite.Size > .1f ? 46 : 16;
            for (int k = 0; k < many; k++)
            {
                float size = (.004f + .022f * MathF.Pow(R(2, k), 5)) * (plate ? 3.6f : bite.Size > .1f ? 1.9f : 1), turn = R(3, k) * MathF.Tau; var v = wall.Side * ((R(4, k) - .5f) * 1.9f) + wall.Up * (R(5, k) * 1.7f - .3f) + wall.Out * (.25f + 1.1f * R(6, k)); var p = at + (plate ? wall.Side * ((R(9, k) - .5f) * .6f) + wall.Up * ((R(10, k) - .5f) * .6f) : default) + v * age * (1 - .12f * age) - new Vector3(0, 4.9f * age * age, 0);
                chips[k % 3].Add(new(Matrix4x4.CreateScale(size * 2) * Matrix4x4.CreateRotationX(turn + age * (9 * R(7, k) - 4)) * Matrix4x4.CreateRotationY(turn * 3 + age * 5 * R(8, k)) * Matrix4x4.CreateTranslation(p), new(0, 0, 0, 1)));
            }
        }
        scene.Batches.Add(new(_bite, [.. holes]) { Passes = RenderPass.Color, Id = "climb_hole" }); if (pits.Count > 0) scene.Batches.Add(new(_pit ??= Pit(look), [.. pits]) { Passes = RenderPass.Color, Id = "climb_pit" }); for (int k = 0; k < 3; k++) if (chips[k].Count > 0) scene.Batches.Add(new(_chip[k], [.. chips[k]]) { Id = "climb_chip" });
        return true;
    }

    // How far the ice stands before the plane that is climbed. Clear ice is a set of shallow cups, rotten ice stands out in lumps.
    private static float Relief(float u, float v, float rot)
    {
        var p = new Vector2(u, v); float cup = 1 - MathF.Min(1, SeededNoise.Cells(new Vector2(u / .42f, v / .30f) + new Vector2(SeededNoise.Gradient(p * 1.7f, 671), SeededNoise.Gradient(p * 1.9f, 672)) * .5f, 673).Nearest), lump = FloeShape.Murk(p * 7, 4, 674), bad = South.Smooth(.38f, .60f, rot + .10f * (lump - .5f));
        return .030f - .030f * cup + .030f * SeededNoise.Gradient(p * 1.1f, 675) + bad * (.018f + .045f * (lump - .3f));
    }

    private static IceFace Make(IceWall wall, ShaderMaterial look)
    {
        float wide = wall.Wide + 2 * Hem, tall = wall.Tall + .3f; const float cell = .035f; int nx = (int)(wide / cell) + 1, ny = (int)(tall / cell) + 1; var points = new Vertex[(nx + 1) * (ny + 1)]; var at = new Vector3[points.Length];
        Parallel.For(0, ny + 1, j => { for (int i = 0; i <= nx; i++) { float u = -wide / 2 + wide * i / nx, v = -.15f + tall * j / ny, over = MathF.Max(0, v - wall.Tall); float r = Relief(u, v, Math.Clamp(wall.Rot(u, v), 0, 1)); at[j * (nx + 1) + i] = new(u, MathF.Min(v, wall.Tall + .02f), r - over * 2.6f - .4f * South.Smooth(wall.Wide / 2 + .25f, wide / 2, MathF.Abs(u))); } });
        Parallel.For(0, ny + 1, j => { for (int i = 0; i <= nx; i++) { int k = j * (nx + 1) + i; var du = at[j * (nx + 1) + Math.Min(nx, i + 1)] - at[j * (nx + 1) + Math.Max(0, i - 1)]; var dv = at[Math.Min(ny, j + 1) * (nx + 1) + i] - at[Math.Max(0, j - 1) * (nx + 1) + i]; points[k] = new(at[k], Vector3.Normalize(Vector3.Cross(du, dv)), Vector4.One, new((at[k].X + wide / 2) / wide, (-.15f + tall * j / ny + .15f) / tall)); } });
        var corners = new List<uint>(); for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++) { uint a = (uint)(j * (nx + 1) + i), b = a + 1, d = a + (uint)nx + 1, c = d + 1; corners.AddRange([a, b, c, a, c, d]); }
        return new() { _wall = new(points, [.. corners]) { Shading = look.With("marks", new TextureMap(Paint(wall, wide, tall), WrapS: 33071, WrapT: 33071, Anisotropy: 8)).With("span", new Vector4(wide, tall, wall.Dark, 0)) } };
    }

    // R how rotten, G cracks that run through the clear ice, B a second set of them that lies the other way, A bands of white ice full of air.
    private static Atlas Paint(IceWall wall, float wide, float tall)
    {
        const int size = 1024; int high = Math.Clamp((int)(size * tall / wide), 256, 2048); var pixels = new byte[size * high * 4]; var cracks = new[] { new float[size * high], new float[size * high] }; float metre = size / wide; uint seed = (uint)(wall.Foot.X * 13 + wall.Foot.Z * 7 + 4000);
        for (int k = 0; k < 26; k++)
        {
            float R(int n) => SeededNoise.At(k, n, 0, seed); var stack = new Stack<(Vector2 At, float Way, float Left, float Wide, int Id)>(); bool first = k % 3 != 0; stack.Push((new(R(1) * wide, R(2) * tall), (first ? 1.15f : -.5f) + .7f * (R(3) - .5f) + (R(4) > .5f ? MathF.PI : 0), 1.2f + 4.5f * R(5), 1, k * 100));
            while (stack.TryPop(out var line))
            {
                var (p, way, left, thick, id) = line; int step = 0; for (; left > 0; left -= .02f, step++)
                {
                    way += .10f * SeededNoise.Gradient(step * .11f, (uint)id + 700) + (SeededNoise.At(id, step, 1, 676) > .965f ? (SeededNoise.At(id, step, 2, 676) - .5f) * 1.3f : 0); var go = new Vector2(MathF.Cos(way), MathF.Sin(way)); for (int f = 0; f < 5; f++) { p += go * .004f; Stamp(cracks[first ? 0 : 1], p, thick * MathF.Min(1, left * 1.5f) * (.55f + .45f * SeededNoise.Value(step * .23f + f * .046f, (uint)id + 701))); }
                    if (thick > .4f && SeededNoise.At(id, step, 3, 676) > .982f) stack.Push((p, way + (SeededNoise.At(id, step, 4, 676) > .5f ? .55f : -.55f), left * .45f, thick * .6f, id + step + 1));
                }
            }
        }
        void Stamp(float[] on, Vector2 p, float strength) { float x = p.X * metre, y = p.Y * metre; for (int b = (int)y - 4; b <= (int)y + 5; b++) for (int a = (int)x - 4; a <= (int)x + 5; a++) { if (a < 0 || b < 0 || a >= size || b >= high) continue; float d = (a - x) * (a - x) + (b - y) * (b - y); int i = b * size + a; on[i] = MathF.Max(on[i], strength * (MathF.Exp(-d / .55f) + .16f * MathF.Exp(-d / 7))); } }
        Parallel.For(0, high, y => { for (int x = 0; x < size; x++) { float u = x / metre - wide / 2, v = y / metre - .15f; var p = new Vector2(u, v); float bend = v + .16f * u + .22f * SeededNoise.Fractal(p * .7f, 3, 677) + .04f * SeededNoise.Fractal(p * 4, 3, 678), band = FloeShape.Murk(new Vector2(bend * 2.3f, u * .05f), 4, 679), fine = FloeShape.Murk(new Vector2(bend * 9, u * .12f), 3, 680); int i = (y * size + x) * 4; pixels[i] = B(Math.Clamp(wall.Rot(u, v), 0, 1)); pixels[i + 1] = B(cracks[0][y * size + x]); pixels[i + 2] = B(cracks[1][y * size + x]); pixels[i + 3] = B(South.Smooth(.50f, .72f, band * .75f + fine * .25f)); } });
        return new(size, high, pixels); static byte B(float x) => (byte)Math.Clamp(x * 255 + .5f, 0, 255);
    }

    // Where a whole plate came out: an edge like broken glass, white where it splintered, and fresh dark ice below.
    private static Mesh Pit(ShaderMaterial look)
    {
        const int around = 72; var points = new List<Vertex>(); var corners = new List<uint>(); ReadOnlySpan<(float R, float Z, Vector3 Colour, float Lean)> rings = [(0, .012f, new(.030f, .12f, .19f), 0), (.35f, .012f, new(.035f, .14f, .21f), .1f), (.70f, .014f, new(.05f, .19f, .27f), .2f), (.88f, .02f, new(.14f, .33f, .42f), .9f), (.93f, .09f, new(.62f, .71f, .76f), 1.2f), (1.02f, .08f, new(.42f, .56f, .63f), -.6f), (1.16f, .0f, new(.12f, .28f, .37f), -.3f)];
        // Straight breaks between a few corners.
        float Far(int n) { const int sides = 9; float t = n % around / (float)around * sides; int i = (int)t; float a = .78f + .42f * SeededNoise.At(i, 1, 0, 683), b = .78f + .42f * SeededNoise.At((i + 1) % sides, 1, 0, 683); return a + (b - a) * (t - i) + .05f * (SeededNoise.At(n % around, 2, 0, 683) - .5f); }
        foreach (var (r, z, colour, lean) in rings) for (int k = 0; k <= around; k++) { int n = k % around; float a = n * MathF.Tau / around, out_ = r * Far(n) * 1.35f; var p = new Vector3(MathF.Cos(a) * out_, MathF.Sin(a) * out_, z); int plane = (int)(r * 3) * 20 + n / 9; var normal = Vector3.Normalize(new Vector3(-MathF.Cos(a), -MathF.Sin(a), 0) * lean + Vector3.UnitZ + new Vector3(SeededNoise.At(plane, 3, 0, 683) - .5f, SeededNoise.At(plane, 4, 0, 683) - .5f, 0) * .6f); points.Add(new(p, normal, new(colour * (.8f + .4f * SeededNoise.At(plane, 5, 0, 683)), 1), new(p.X, p.Y))); }
        for (int r = 0; r + 1 < rings.Length; r++) for (int k = 0; k < around; k++) { uint a = (uint)(r * (around + 1) + k), b = a + 1, d = a + around + 1, c = d + 1; corners.AddRange([a, d, c, a, c, b]); } return new([.. points], [.. corners]) { Shading = look };
    }

    // A dent with a hole in it, crushed white around it, and cracks that shoot out like a star.
    private static Mesh Hole(ShaderMaterial look)
    {
        const int around = 40; var points = new List<Vertex>(); var corners = new List<uint>(); ReadOnlySpan<(float R, float Z, Vector3 Colour)> rings = [(0, -.02f, new(.006f, .03f, .05f)), (.10f, -.01f, new(.012f, .06f, .09f)), (.17f, .02f, new(.16f, .30f, .37f)), (.24f, .10f, new(.52f, .62f, .67f)), (.42f, .09f, new(.60f, .68f, .72f)), (.62f, .05f, new(.34f, .46f, .52f)), (1, .0f, new(.10f, .20f, .26f))];
        foreach (var (r, z, colour) in rings) for (int k = 0; k <= around; k++) { int n = k % around; float a = n * MathF.Tau / around, spike = r < .2f ? .85f + .3f * SeededNoise.At(n, 1, 0, 681) : .42f + .35f * SeededNoise.At(n / 2, 2, 0, 681) + (SeededNoise.At(n, 3, 0, 681) > .86f ? .30f : 0); if (r >= .62f) spike *= SeededNoise.At(n, 3, 0, 681) > .86f ? 1.1f : .72f; var p = new Vector3(MathF.Cos(a) * r * spike * 1.5f, MathF.Sin(a) * r * spike * 1.5f, z); var normal = Vector3.Normalize(new Vector3(-MathF.Cos(a), -MathF.Sin(a), 0) * (r < .24f ? 1.4f : r < .5f ? -.2f : -.5f) + Vector3.UnitZ + new Vector3(SeededNoise.At(n, (int)(r * 50), 4, 681) - .5f, SeededNoise.At(n, (int)(r * 50), 5, 681) - .5f, 0) * .7f); points.Add(new(p, normal, new(colour, 1), new(p.X, p.Y))); }
        for (int r = 0; r + 1 < rings.Length; r++) for (int k = 0; k < around; k++) { uint a = (uint)(r * (around + 1) + k), b = a + 1, d = a + around + 1, c = d + 1; corners.AddRange([a, d, c, a, c, b]); } return new([.. points], [.. corners]) { Shading = look };
    }
}
