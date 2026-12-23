using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>What a corner of stone tells the surface functions, see Art/outside/stone.glsl.</summary>
/// <param name="Open">How much light reaches it, 0 to 1.</param>
/// <param name="Edge">Sharpness: .5 is flat, 1 a worn arris, 0 a crevice.</param>
/// <param name="Stone">Any number that differs from stone to stone. -1 is mortar.</param>
/// <param name="Sky">How open it lies to falling snow.</param>
internal readonly record struct Skin(float Open = 1, float Edge = .5f, float Stone = 0, float Sky = 1)
{
    public Vector4 Color => new(Open, Edge, Stone, Sky);
}

/// <summary>Triangles that grow into one mesh.</summary>
internal sealed class Shape
{
    public readonly List<Vertex> Vertices = [];
    public readonly List<uint> Indices = [];
    public int Triangles => Indices.Count / 3;

    public uint Add(Vector3 at, Vector3 normal, Vector4 color, Vector2 uv = default) { Vertices.Add(new(at, normal, color, uv)); return (uint)Vertices.Count - 1; }
    /// <summary>Corners run against the clock when seen from outside.</summary>
    public void Triangle(uint a, uint b, uint c) { Indices.Add(a); Indices.Add(b); Indices.Add(c); }
    public void Quad(uint a, uint b, uint c, uint d) { Triangle(a, b, c); Triangle(a, c, d); }

    /// <summary>A flat four-sided face with its own corners. <paramref name="uv"/> gives the first corner and the third.</summary>
    public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector4 color, Vector2 low = default, Vector2 high = default)
    {
        var n = Vector3.Normalize(Vector3.Cross(b - a, d - a) + Vector3.Cross(d - c, b - c));
        Quad(Add(a, n, color, low), Add(b, n, color, new(high.X, low.Y)), Add(c, n, color, high), Add(d, n, color, new(low.X, high.Y)));
    }

    public void Append(Shape other, in Matrix4x4 place)
    {
        uint first = (uint)Vertices.Count;
        foreach (var v in other.Vertices) Vertices.Add(v with { Position = Vector3.Transform(v.Position, place), Normal = Vector3.Normalize(Vector3.TransformNormal(v.Normal, place)) });
        foreach (uint i in other.Indices) Indices.Add(first + i);
    }

    /// <summary>
    /// Smooth normals for the vertices from <paramref name="first"/> on, weighted by area, so that broad faces stay flat and only
    /// their narrow edges turn.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] public void Soften(int first, int firstIndex)
    {
        var sum = new Vector3[Vertices.Count - first];
        for (int i = firstIndex; i < Indices.Count; i += 3)
        {
            int a = (int)Indices[i] - first, b = (int)Indices[i + 1] - first, c = (int)Indices[i + 2] - first;
            var n = Vector3.Cross(Vertices[b + first].Position - Vertices[a + first].Position, Vertices[c + first].Position - Vertices[a + first].Position);
            sum[a] += n; sum[b] += n; sum[c] += n;
        }
        var all = CollectionsMarshal.AsSpan(Vertices)[first..];
        for (int i = 0; i < all.Length; i++) all[i] = all[i] with { Normal = sum[i].LengthSquared() > 1e-16f ? Vector3.Normalize(sum[i]) : Vector3.UnitY };
    }

    /// <summary>The finished mesh. The renderer lets go of its corners once they are on the GPU, because nothing reads them again, and so does this shape.</summary>
    public Mesh Finish(ShaderMaterial shading)
    {
        var mesh = new Mesh([.. Vertices], [.. Indices]) { Shading = shading }; mesh.DropCpuCopy(); return mesh;
    }

    // ---------------------------------------------------------------- hewn blocks

    /// <summary>
    /// A block cut by hand: rounded and chipped edges, faces that are never quite flat, knocked-off corners. The function
    /// <paramref name="place"/> carries a point of the block, measured in metres from its middle, to where it stands, and may bend it.
    /// </summary>
    /// <param name="level">0 for a block at arm's length, 1 across a yard, 2 far away.</param>
    /// <param name="rough">Depth of the hollows and bumps in metres.</param>
    /// <param name="chips">Chance that a corner is gone.</param>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] public void Hew(Vector3 size, Func<Vector3, Vector3> place, Skin skin, uint seed, int level, float bevel = .018f, float rough = .006f, float chips = .3f, float cell = .15f)
    {
        var dice = new Dice(seed); var half = size * .5f; float r = Min(bevel, .3f * Min(size.X, Min(size.Y, size.Z))); int noise = (int)(seed & 0xffff);
        float[] Lines(float h) { if (level >= 2) return [-h, h]; if (level == 1) return [-h, -h + r * 1.3f, h - r * 1.3f, h];
            int n = Math.Clamp((int)Round((2 * h - 2.6f * r) / cell), 1, 14); var a = new List<float> { -h, -h + .35f * r, -h + 1.3f * r }; for (int i = 1; i < n; i++) a.Add(-h + 1.3f * r + (2 * h - 2.6f * r) * i / n); a.Add(h - 1.3f * r); a.Add(h - .35f * r); a.Add(h); return [.. a]; }
        float[] lx = Lines(half.X), ly = Lines(half.Y), lz = Lines(half.Z); int nx = lx.Length, ny = ly.Length, nz = lz.Length;
        // Knock off some corners and edges with a flat blow each.
        Span<Vector4> blows = stackalloc Vector4[6]; int count = 0; float least = Min(half.X, Min(half.Y, half.Z));
        if (level < 2)
            for (int c = 0; c < 8 && count < 6; c++)
            {
                if (!dice.Chance(chips)) { dice.Next(); continue; }
                var toward = Vector3.Normalize(new((c & 1) * 2 - 1 + dice.Swing(.6f), (c & 2) - 1 + dice.Swing(.6f), (c >> 1 & 2) - 1 + dice.Swing(.6f)));
                var corner = new Vector3(((c & 1) * 2 - 1) * half.X, ((c & 2) - 1) * half.Y, ((c >> 1 & 2) - 1) * half.Z);
                blows[count++] = new(toward, Vector3.Dot(toward, corner) - least * dice.Range(.10f, .42f));
            }
        int first = Vertices.Count, firstIndex = Indices.Count; var map = System.Buffers.ArrayPool<uint>.Shared.Rent(nx * ny * nz); Array.Clear(map, 0, nx * ny * nz);
        var knocks = blows[..count].ToArray();
        [MethodImpl(MethodImplOptions.AggressiveOptimization)] uint At(int i, int j, int k)
        {
            int key = (k * ny + j) * nx + i; if (map[key] > 0) return map[key] - 1;
            var p = new Vector3(lx[i], ly[j], lz[k]); var inner = Vector3.Clamp(p, -half + new Vector3(r), half - new Vector3(r)); var away = p - inner; float edge = .5f;
            if (away != default)
            {
                var out3 = Vector3.Normalize(away); int sides = (Abs(away.X) > 1e-6f ? 1 : 0) + (Abs(away.Y) > 1e-6f ? 1 : 0) + (Abs(away.Z) > 1e-6f ? 1 : 0);
                if (sides > 1) { p = inner + out3 * r; edge = .84f; }
            }
            if (level < 2)
            {
                var q = p * 5.3f + new Vector3(noise * .37f, noise * .11f, 3); var push = p / half; push = push * push * push; push = Vector3.Normalize(push + new Vector3(1e-5f));
                float bump = Relief.Cloud(q, level == 0 ? 3 : 2, 3); p += push * rough * (bump - .35f + (edge > .6f ? -.7f * Max(0, Relief.Noise(q * 2.7f, 9)) : 0));
                foreach (var blow in knocks)
                {
                    var n = new Vector3(blow.X, blow.Y, blow.Z); float over = Vector3.Dot(n, p) - blow.W; if (over <= -.012f) continue; over -= .012f * Relief.Noise(p * 23, noise);
                    if (over > 0) { p -= n * over; edge = over < .006f ? .8f : .47f; }
                }
            }
            Vector3 stands = place(p); uint v = Add(stands, Vector3.UnitY, (skin with { Edge = edge }).Color); map[key] = v + 1; return v;
        }
        [MethodImpl(MethodImplOptions.AggressiveOptimization)] void Side(int na, int nb, Func<int, int, uint> at, bool flip)
        {
            for (int b = 0; b + 1 < nb; b++) for (int a = 0; a + 1 < na; a++)
                if (flip) Quad(at(a, b), at(a, b + 1), at(a + 1, b + 1), at(a + 1, b)); else Quad(at(a, b), at(a + 1, b), at(a + 1, b + 1), at(a, b + 1));
        }
        Side(nx, ny, (a, b) => At(a, b, nz - 1), false); Side(nx, ny, (a, b) => At(a, b, 0), true);
        Side(nz, ny, (a, b) => At(nx - 1, b, a), true); Side(nz, ny, (a, b) => At(0, b, a), false);
        Side(nx, nz, (a, b) => At(a, ny - 1, b), true); Side(nx, nz, (a, b) => At(a, 0, b), false);
        System.Buffers.ArrayPool<uint>.Shared.Return(map); if (level >= 2) Flatten(first, firstIndex); else Soften(first, firstIndex);
    }

    // Give every triangle since a point its own corners and one normal.
    private void Flatten(int first, int firstIndex)
    {
        var old = Vertices.GetRange(first, Vertices.Count - first); var order = Indices.GetRange(firstIndex, Indices.Count - firstIndex);
        Vertices.RemoveRange(first, old.Count); Indices.RemoveRange(firstIndex, order.Count);
        for (int i = 0; i < order.Count; i += 6)
        {
            // Both triangles of a side share its corners.
            var (a, b, c, d) = (old[(int)order[i] - first], old[(int)order[i + 1] - first], old[(int)order[i + 2] - first], old[(int)order[i + 5] - first]);
            var n = Vector3.Cross(b.Position - a.Position, c.Position - a.Position) + Vector3.Cross(c.Position - a.Position, d.Position - a.Position); n = n.LengthSquared() > 1e-16f ? Vector3.Normalize(n) : Vector3.UnitY;
            uint k = (uint)Vertices.Count; Vertices.Add(a with { Normal = n }); Vertices.Add(b with { Normal = n }); Vertices.Add(c with { Normal = n }); Vertices.Add(d with { Normal = n });
            Quad(k, k + 1, k + 2, k + 3);
        }
    }

    // ---------------------------------------------------------------- the face of a stone in a wall

    /// <summary>
    /// The face of one stone in a wall, looking along +Z, with its bed of mortar around it. The middle of the face is the origin.
    /// Bosses are left rough and swell out of the wall.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] public void WallStone(float length, float height, uint seed, int level, float boss = 0)
    {
        var dice = new Dice(seed); float hx = length / 2 - .006f, hy = height / 2 - .006f; var shift = new Vector3(dice.Range(0, 90), dice.Range(0, 90), dice.Range(0, 90));
        const float mortar = -.030f, back = -.13f; float lean = dice.Swing(.005f), tip = dice.Swing(.004f);
        Span<Vector3> chips = stackalloc Vector3[5]; int count = 0;
        for (int c = 0; c < 4; c++) if (dice.Chance(.42f)) chips[count++] = new(((c & 1) * 2 - 1) * hx, ((c & 2) - 1) * hy, dice.Range(.025f, .085f));
        if (dice.Chance(.5f)) { float u = dice.Swing(hx * .8f); chips[count++] = new(u, dice.Chance(.5f) ? hy : -hy, dice.Range(.02f, .06f)); }
        var broken = chips[..count].ToArray();
        // Distance from the edge inwards; negative values lie in the mortar bed.
        float[] ring = level switch { 0 => [-.022f, -.021f, -.004f, 0, .006f, .016f, .034f], 1 => [-.012f, 0, .014f, .034f], _ => [-.006f, .022f] };
        float[] Lines(float h, float cell) { int n = level == 0 ? Math.Max(2, (int)Round((2 * h - .068f) / cell)) : level == 1 && boss > 0 ? 3 : 1; float inner = ring[^1]; var a = new List<float>(); foreach (float d in ring) a.Add(-h + d); for (int i = 1; i < n; i++) a.Add(-h + inner + (2 * h - 2 * inner) * i / n); for (int i = ring.Length - 1; i >= 0; i--) a.Add(h - ring[i]); return [.. a]; }
        float[] xs = Lines(hx, .075f), ys = Lines(hy, .07f); int first = Vertices.Count, firstIndex = Indices.Count;
        for (int j = 0; j < ys.Length; j++) for (int i = 0; i < xs.Length; i++)
        {
            float x = xs[i], y = ys[j]; float dx = hx - Abs(x), dy = hy - Abs(y), d = Min(dx, dy); if (dx < .03f && dy < .03f && d >= 0) d = .03f - Sqrt((.03f - dx) * (.03f - dx) + (.03f - dy) * (.03f - dy)) * .92f;
            var q = new Vector3(x, y, 0) * 9 + shift; float open = 1, edge = .5f, stone = 0, z;
            if (level == 0 && d is > -.0045f and < .03f) { x += .0045f * Relief.Noise(q * 1.7f, 5) * (x < 0 ? -1 : 1); y += .0045f * Relief.Noise(q * 1.7f, 6) * (y < 0 ? -1 : 1); }
            if (level == 0 && (i == 0 || j == 0 || i == xs.Length - 1 || j == ys.Length - 1)) { z = back; open = .05f; edge = .3f; stone = -1; }
            else if (d < (level == 2 ? -.004f : -.0005f)) { z = mortar + (level == 0 ? .007f * Relief.Noise(q * .8f, 8) : 0); open = .50f; edge = .35f; stone = -1; }
            else
            {
                float round = Math.Clamp(1 - d / .026f, 0, 1); z = -.017f * round * round + lean * x / hx + tip * y / hy; edge = .5f + .42f * Relief.Smooth(0, .5f, round) * Relief.Smooth(1.05f, .75f, round); open = 1 - .28f * round;
                if (level < 2) z += .0045f * Relief.Cloud(q * .42f, 2, 1);
                if (boss > 0) { float swell = Relief.Smooth(0, .11f, d); z += swell * boss * (.45f + .9f * Relief.Facets(new Vector3(x, y, 0) * 7.5f + shift, 2, 1.5f)); }
                foreach (var chip in broken)
                {
                    float far = Sqrt((x - chip.X) * (x - chip.X) + (y - chip.Y) * (y - chip.Y)) + .012f * Relief.Noise(q * 2.1f, 11), cut = chip.Z - far;
                    if (cut > 0 && level < 2) { float deep = -.010f - .30f * cut; if (deep < z) { edge = cut < .008f ? .86f : .42f; z = deep; } }
                }
            }
            Add(new(x, y, z), Vector3.UnitZ, new(open, edge, stone, 1));
        }
        int w = xs.Length; for (int j = 0; j + 1 < ys.Length; j++) for (int i = 0; i + 1 < w; i++)
        {
            uint a = (uint)(first + j * w + i), b = a + 1, c = b + (uint)w, e = a + (uint)w; if ((i + j & 1) == 0) Quad(a, b, c, e); else Quad(b, c, e, a);
        }
        Soften(first, firstIndex);
    }
}
