using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>What a part of the plane is made of. Art/flight/skin.glsl knows them by their number.</summary>
internal enum Metal { Ribbed, Smooth, Iron, Brass, Leather, Wood, Enamel, Felt, Dial, Chalk, Burnt, Wool, Photo, Web, Snow, Rubber }

/// <summary>
/// Beats sheets, tubes and turned parts into one mesh. Each point knows its material, how worn it is and its place in metres, so one surface function draws a
/// whole plane in one go.
/// </summary>
internal sealed class Smith
{
    private readonly List<Vertex> _points = []; private readonly List<uint> _corners = [];
    /// <summary>Applied to everything that is added from now on.</summary>
    public Matrix4x4 At { get; set; } = Matrix4x4.Identity;
    public int Triangles => _corners.Count / 3;
    public Mesh Done(ShaderMaterial look) => new([.. _points], [.. _corners]) { Shading = look };

    /// <summary>The same, but what <paramref name="cloth"/> gives a name goes into a mesh of its own, with white vertex colors that only get darker with the tone, for a surface of the foundry.</summary>
    public (Mesh Bare, List<(string Name, Mesh Shape)> Dressed) Split(ShaderMaterial look, Func<Metal, float, string?> cloth, bool along)
    {
        var rest = new List<uint>(); var parts = new Dictionary<string, List<uint>>();
        for (int t = 0; t < _corners.Count; t += 3) { var paint = _points[(int)_corners[t]].Color; var into = cloth((Metal)(int)(paint.X * 16), paint.Z) is not { } name ? rest : parts.TryGetValue(name, out var had) ? had : parts[name] = []; into.AddRange(_corners[t..(t + 3)]); }
        Mesh Part(List<uint> corners, bool white) { var places = new Dictionary<uint, uint>(); var points = new List<Vertex>(); var order = new uint[corners.Count]; for (int i = 0; i < order.Length; i++) { if (!places.TryGetValue(corners[i], out uint to)) { places[corners[i]] = to = (uint)points.Count; var v = _points[(int)corners[i]]; float light = 1 - .6f * MathF.Min(1, v.Color.Z); points.Add(white ? v with { Color = new(light, light, light, 1) } : v); } order[i] = to; } return new([.. points], order) { Shading = look }; }
        // Boards of the floor and the roof run from the nose to the tail.
        Mesh Grain(Mesh from) => new([.. from.Vertices.Select(v => v with { UV = new(v.Position.Z, MathF.Abs(v.Normal.X) > .7f ? v.Position.Y : v.Position.X) })], from.Indices) { Shading = look };
        return (Part(rest, false), [.. parts.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => (x.Key, along && x.Key == "pine" ? Grain(Part(x.Value, true)) : Matter.Dress(Part(x.Value, true), look)))]);
    }

    /// <param name="tone">What the surface function makes of it: which paint, which dial, how dark.</param>
    private static Vector4 Paint(Metal metal, float worn, float tone) => new(((int)metal + .5f) / 16, worn, tone, 1);
    private uint Point(Vector3 at, Vector3 normal, Vector4 paint, Vector2 uv) { _points.Add(new(Vector3.Transform(at, At), Vector3.Normalize(Vector3.TransformNormal(normal, At)), paint, uv)); return (uint)_points.Count - 1; }
    private void Face(uint a, uint b, uint c)
    {
        // Wound so that it faces where its normals point.
        var (p, q, r) = (_points[(int)a], _points[(int)b], _points[(int)c]); var n = Vector3.Cross(q.Position - p.Position, r.Position - p.Position); if (n.LengthSquared() < 1e-14f) return;
        if (Vector3.Dot(n, p.Normal + q.Normal + r.Normal) >= 0) _corners.AddRange([a, b, c]); else _corners.AddRange([a, c, b]);
    }

    /// <summary>A sheet between stops along U and V. The normals follow the form and are turned toward <paramref name="outside"/>.</summary>
    /// <param name="open">Cells that are cut out, by their column and row.</param>
    public Smith Sheet(Metal metal, ReadOnlySpan<float> us, ReadOnlySpan<float> vs, Func<float, float, Vector3> form, Func<float, float, Vector2> uv, Func<Vector3, Vector3> outside, float worn = 0, float tone = 0, Func<int, int, bool>? open = null)
    {
        var at = new uint[us.Length, vs.Length]; const float e = .0015f; float u0 = us[0], u1 = us[^1], v0 = vs[0], v1 = vs[^1];
        for (int i = 0; i < us.Length; i++) for (int j = 0; j < vs.Length; j++)
        {
            float u = us[i], v = vs[j], du = (u1 - u0) * e, dv = (v1 - v0) * e; float ua, ub;
            float va = Math.Clamp(v - dv, MathF.Min(v0, v1), MathF.Max(v0, v1)), vb = Math.Clamp(v + dv, MathF.Min(v0, v1), MathF.Max(v0, v1)); ua = Math.Clamp(u - du, MathF.Min(u0, u1), MathF.Max(u0, u1)); ub = Math.Clamp(u + du, MathF.Min(u0, u1), MathF.Max(u0, u1));
            var p = form(u, v); var n = Vector3.Cross(form(ub, v) - form(ua, v), form(u, vb) - form(u, va)); if (n.LengthSquared() < 1e-16f) { float mv = v + (((v0 + v1) / 2 > v) ? 6 : -6) * dv, mu = u + (((u0 + u1) / 2 > u) ? 6 : -6) * du; n = Vector3.Cross(form(MathF.Max(ub, mu), mv) - form(MathF.Min(ua, mu), mv), form(mu, MathF.Max(vb, mv)) - form(mu, MathF.Min(va, mv))); }
            var way = outside(p); if (n.LengthSquared() < 1e-18f) n = way; if (Vector3.Dot(n, way) < 0) n = -n; at[i, j] = Point(p, n, Paint(metal, worn, tone), uv(u, v));
        }
        for (int i = 0; i + 1 < us.Length; i++) for (int j = 0; j + 1 < vs.Length; j++) { if (open?.Invoke(i, j) == true) continue; Face(at[i, j], at[i + 1, j], at[i + 1, j + 1]); Face(at[i, j], at[i + 1, j + 1], at[i, j + 1]); }
        return this;
    }
    public static float[] Steps(float from, float to, int count) => [.. Enumerable.Range(0, count + 1).Select(i => from + (to - from) * i / count)];

    /// <summary>A flat piece with four corners.</summary>
    public Smith Quad(Metal metal, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 toward, float worn = 0, float tone = 0, bool unit = false)
    {
        var n = Vector3.Normalize(Vector3.Cross(b - a, d - a)); if (Vector3.Dot(n, toward) < 0) n = -n; float w = unit ? 1 : Vector3.Distance(a, b), h = unit ? 1 : Vector3.Distance(a, d); var paint = Paint(metal, worn, tone);
        uint p = Point(a, n, paint, new(0, 0)), q = Point(b, n, paint, new(w, 0)), r = Point(c, n, paint, new(w, h)), s = Point(d, n, paint, new(0, h)); Face(p, q, r); Face(p, r, s); return this;
    }

    /// <summary>A box from corner to corner with a bevel that catches the light and wears.</summary>
    public Smith Box(Metal metal, Vector3 low, Vector3 high, float bevel = .008f, float worn = .15f, float tone = 0) => Slab(metal, (low + high) / 2, high - low, Quaternion.Identity, bevel, worn, tone);
    public Smith Slab(Metal metal, Vector3 middle, Vector3 size, Quaternion turn, float bevel = .008f, float worn = .15f, float tone = 0)
    {
        bevel = MathF.Min(bevel, MathF.Min(size.X, MathF.Min(size.Y, size.Z)) * .49f); var half = size / 2; float[] sides = [-1, 1];
        float Of(Vector3 v, int k) => k == 0 ? v.X : k == 1 ? v.Y : v.Z; Vector3 Axis(int k, float s) => k == 0 ? new(s, 0, 0) : k == 1 ? new(0, s, 0) : new(0, 0, s); Vector3 T(Vector3 p) => middle + Vector3.Transform(p, turn); Vector3 N(Vector3 n) => Vector3.Transform(n, turn);
        for (int k = 0; k < 3; k++) foreach (float s in sides)
        {
            int a = (k + 1) % 3, b = (k + 2) % 3; float ha = Of(half, a) - bevel, hb = Of(half, b) - bevel; var c = Axis(k, s * Of(half, k)); var n = N(Axis(k, s));
            uint P(float x, float y) => Point(T(c + Axis(a, x) + Axis(b, y)), n, Paint(metal, worn, tone), new(x + middle.X, y + middle.Y + middle.Z)); uint p = P(-ha, -hb), q = P(ha, -hb), r = P(ha, hb), t = P(-ha, hb); Face(p, q, r); Face(p, r, t);
        }
        for (int k = 0; k < 3; k++) foreach (float sa in sides) foreach (float sb in sides)
        {
            int a = (k + 1) % 3, b = (k + 2) % 3; float long1 = Of(half, k) - bevel; var na = Axis(a, sa); var nb = Axis(b, sb); var pa = na * Of(half, a) + nb * (Of(half, b) - bevel); var pb = na * (Of(half, a) - bevel) + nb * Of(half, b); var paint = Paint(metal, MathF.Min(1, worn + .55f), tone);
            uint p = Point(T(pa + Axis(k, -long1)), N(na), paint, new(-long1, 0)), q = Point(T(pa + Axis(k, long1)), N(na), paint, new(long1, 0)), r = Point(T(pb + Axis(k, long1)), N(nb), paint, new(long1, bevel)), t = Point(T(pb + Axis(k, -long1)), N(nb), paint, new(-long1, bevel)); Face(p, q, r); Face(p, r, t);
        }
        foreach (float x in sides) foreach (float y in sides) foreach (float z in sides) { var paint = Paint(metal, MathF.Min(1, worn + .7f), tone); var h = half - new Vector3(bevel); uint p = Point(T(new(x * half.X, y * h.Y, z * h.Z)), N(new(x, 0, 0)), paint, default), q = Point(T(new(x * h.X, y * half.Y, z * h.Z)), N(new(0, y, 0)), paint, new(bevel, 0)), r = Point(T(new(x * h.X, y * h.Y, z * half.Z)), N(new(0, 0, z)), paint, new(0, bevel)); Face(p, q, r); }
        return this;
    }

    /// <summary>A side view of radius and height, turned around a line from a point along a way. Corners sharper than 35 degrees stay sharp.</summary>
    public Smith Lathe(Metal metal, Vector3 from, Vector3 way, ReadOnlySpan<Vector2> profile, int sides = 20, float worn = .1f, float tone = 0)
    {
        way = Vector3.Normalize(way); var side = Vector3.Normalize(Vector3.Cross(way, MathF.Abs(way.Y) < .9f ? Vector3.UnitY : Vector3.UnitX)); var up = Vector3.Cross(way, side); float along = 0; var paint = Paint(metal, worn, tone);
        for (int k = 0; k + 1 < profile.Length; k++)
        {
            var (p, q) = (profile[k], profile[k + 1]); float length = Vector2.Distance(p, q); if (length < 1e-6f) continue; Vector2 Flat(Vector2 a, Vector2 b) { var d = Vector2.Normalize(b - a); return new(d.Y, -d.X); }
            var flat = Flat(p, q); var np = flat; var nq = flat; if (k > 0 && profile[k - 1] != p && Flat(profile[k - 1], p) is var before && Vector2.Dot(before, flat) > .82f) np = Vector2.Normalize(before + flat); if (k + 2 < profile.Length && profile[k + 2] != q && Flat(q, profile[k + 2]) is var after && Vector2.Dot(after, flat) > .82f) nq = Vector2.Normalize(after + flat);
            uint first = (uint)_points.Count; float wide = MathF.Max(p.X, q.X) * MathF.Tau;
            for (int i = 0; i <= sides; i++) { float a = i * MathF.Tau / sides; var round = side * MathF.Cos(a) + up * MathF.Sin(a); foreach (var (c, n, v) in (ReadOnlySpan<(Vector2, Vector2, float)>)[(p, np, along), (q, nq, along + length)]) Point(from + round * c.X + way * c.Y, round * n.X + way * n.Y, paint, new(a / MathF.Tau * wide, v)); }
            for (uint i = 0; i < sides; i++) { uint f = first + i * 2; Face(f, f + 2, f + 3); Face(f, f + 3, f + 1); } along += length;
        }
        return this;
    }
    public Smith Rod(Metal metal, Vector3 from, Vector3 to, float radius, int sides = 10, float worn = .1f, float tone = 0) { float l = Vector3.Distance(from, to), b = MathF.Min(radius * .3f, l * .2f); return Lathe(metal, from, to - from, [new(0, 0), new(radius - b, 0), new(radius, b), new(radius, l - b), new(radius - b, l), new(0, l)], sides, worn, tone); }
    /// <summary>A bent tube through points.</summary>
    public Smith Pipe(Metal metal, ReadOnlySpan<Vector3> way, float radius, int sides = 8, float worn = .1f, float tone = 0, bool closed = false) => Add(metal, Solid.Tube(Curve.Through(way, closed), radius, sides: sides), Matrix4x4.Identity, worn, tone);
    // The same name stands on both sides of four planes, and to cut one takes a twentieth of a second.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(string, float, float), Mesh> Cut = Stock.Passing(new System.Collections.Concurrent.ConcurrentDictionary<(string, float, float), Mesh>());
    /// <summary>Everything that has letters is made. To keep them costs a page more than to cut them again.</summary>
    public static void Forget() => Cut.Clear();
    /// <summary>Letters of paint: only their front, because an old typeface has a rough edge with hundreds of corners.</summary>
    public Smith Letters(Metal metal, string text, Font font, float size, float depth, Matrix4x4 at, float worn = .1f, float tone = 0)
    {
        // The name of a plane takes a third of a second to cut out, so it is kept as a cast.
        Mesh Shape() => Solid.Text(text, font, size, depth, centered: true, curveSteps: 1).Mesh; if (!Cut.TryGetValue((text, size, depth), out var mesh)) Cut[(text, size, depth)] = mesh = size > .1f ? Casts.Of("letters-" + text.Replace(' ', '-').ToLowerInvariant(), Shape) : Shape(); uint first = (uint)_points.Count; var paint = Paint(metal, worn, tone); foreach (var v in mesh.Vertices) Point(Vector3.Transform(v.Position, at), Vector3.TransformNormal(v.Normal, at), paint, v.UV);
        for (int t = 0; t < mesh.Indices.Length; t += 3) if (mesh.Vertices[mesh.Indices[t]].Normal.Z > .5f) for (int k = 0; k < 3; k++) _corners.Add(first + mesh.Indices[t + k]); return this;
    }
    /// <summary>A shape of the engine. Its UV should be in metres.</summary>
    public Smith Add(Metal metal, Solid solid, Matrix4x4 at, float worn = .1f, float tone = 0, float scale = 1)
    {
        uint first = (uint)_points.Count; foreach (var v in solid.Mesh.Vertices) Point(Vector3.Transform(v.Position, at), Vector3.TransformNormal(v.Normal, at), Paint(metal, worn, tone), v.UV * scale); foreach (uint i in solid.Mesh.Indices) _corners.Add(first + i); return this;
    }
}
