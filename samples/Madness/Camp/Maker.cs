using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>What the things of the camp are made of.</summary>
internal enum Finish { Canvas, Tarp, Fur, Timber, Planks, Steel, Rope, Snow, Iron, Brass, Enamel, Leather, Paper, Ink, Flesh, Wet, Dark, Spirit, Glass, Flame }

/// <summary>The surface functions of Art/camp with their photographed pictures. How rough the weather was is part of it.</summary>
internal static class CampLook
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(Finish, bool, bool), ShaderMaterial> Made = Stock.Passing(new System.Collections.Concurrent.ConcurrentDictionary<(Finish, bool, bool), ShaderMaterial>());

    /// <summary>What a chapter names in its <see cref="Chapter.Packs"/> when it shows the camp.</summary>
    /// <summary>What the mountains above the camp need as well.</summary>
    public static string[] Wide => [.. Packs, "land", Matter.Pack("slate"), Matter.Pack("glacier")];
    public static readonly string[] Packs = ["c03", Matter.Pack("canvas"), Matter.Pack("blanket"), Matter.Pack("rope"), Matter.Pack("pine"), Matter.Pack("tin"), Matter.Pack("gunsteel"), Matter.Pack("brass"), Matter.Pack("paint"), Matter.Pack("leather"), Matter.Pack("paper"), Matter.Pack("glacier"), Knitted.Pack];
    /// <summary>One over the mean colour of a shared surface, so that the tint of a thing decides its colour, and how much its contrast grows.</summary>
    private static Vector4 Even(string name) => name switch { "canvas" => new(1 / .532f, 1 / .462f, 1 / .321f, 2), "blanket" => new(1 / .136f, 1 / .117f, 1 / .087f, 1.6f), "rope" => new(1 / .283f, 1 / .197f, 1 / .087f, 1.3f), "pine" => new(.70f / .301f, .74f / .229f, .84f / .151f, 1.35f), "tin" => new(1 / .381f, 1 / .395f, 1 / .399f, 2.5f), "gunsteel" => new(1 / .068f, 1 / .073f, 1 / .084f, 1.6f), "brass" => new(1 / .405f, 1 / .25f, 1 / .065f, 1.5f), "paint" => new(1 / .659f, 1 / .632f, 1 / .569f, 1.8f), "leather" => new(1 / .053f, 1 / .021f, 1 / .008f, 1.4f), _ => new(1 / .655f, 1 / .569f, 1 / .413f, 2) };

    // Where a chapter does not name the shared surface, the few things that lie there take its small picture, see Art/camp/small.cs.
    private static (TextureMap Color, TextureMap Facts, Vector2 Tile) Pictures(string name)
    {
        if (Stock.Named(Matter.Pack(name)) || !Stock.Named("bag")) return Matter.Pictures(name); var maps = Stock.Of("bag").Scene("camp_small_" + name).Primitives[0].Mesh.Maps!; return (maps.BaseColor! with { Anisotropy = 8 }, maps.MetallicRoughness! with { Anisotropy = 8 }, Matter.Tile(name));
    }

    /// <summary>Forget the pictures when a chapter without them begins, so that their memory is free.</summary>
    public static void Forget() { Made.Clear(); }

    /// <param name="after">After the great wind: paint is gone, metal shines, and snow lies in every fold.</param>
    /// <param name="inside">In a warm tent: no snow, and no frost.</param>
    public static ShaderMaterial Of(Finish finish, bool after, bool inside = false)
    {
        if (Made.TryGetValue((finish, after, inside), out var ready)) return ready; var gale = new Vector4(.3f, .954f, after ? 1 : 0, 0);
        var cull = new MaterialState { Blend = MaterialBlend.Opaque };
        ShaderMaterial Cloth(string name, Vector3 thin, float light, float snow, float dirt) { var (color, facts, tile) = Pictures(name); return Stock.Of("c03").Surface("camp_cloth").CreateMaterial(new PbrMaterial(Vector4.One, 0, .93f) { Translucency = thin, TranslucencyDepth = .5f }, cull).With("weave", color).With("weavedata", facts).With("even", Even(name)).With("look", new Vector4(light, inside ? 0 : snow, dirt, 1 / tile.X)); }
        ShaderMaterial Snow() { return Stock.Of("c03").Surface("camp_block").CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f) { Scatter = new(.35f, .55f, .8f), ScatterDepth = .03f }, cull); }
        // The grain of our beams runs along V, and that of the picture along U.
        ShaderMaterial Hard(string name, float metal, float rough, float shows, float snow, bool turned = false, float scale = 1) { var (color, facts, tile) = Pictures(name); return Stock.Of("c03").Surface("camp_solid").CreateMaterial(new PbrMaterial(Vector4.One, metal, rough), cull).With("skin", color).With("skindata", facts).With("even", Even(name)).With("span", new Vector4(tile * scale, turned ? 1 : 0, 0)).With("coat", new Vector4(1, shows, inside ? 0 : after ? 1 : snow, inside ? .05f : after ? .8f : .45f)).With("gale", gale); }
        return Made[(finish, after, inside)] = finish switch
        {
            Finish.Canvas => Cloth("canvas", new(.5f), .55f, after ? 1.25f : .8f, after ? 1.2f : .8f), Finish.Tarp => Cloth("canvas", new(.05f), .04f, after ? 1.25f : .8f, 1.2f), Finish.Fur => Cloth("blanket", Vector3.Zero, 0, .5f, 1),
            Finish.Timber or Finish.Planks => Hard("pine", 0, .8f, 1, .8f, true), Finish.Steel => Hard("tin", .85f, .45f, .8f, .7f), Finish.Rope => Hard("rope", 0, .95f, 1, .3f, false, .5f),
            Finish.Iron => Hard("gunsteel", .7f, .55f, .9f, 0), Finish.Brass => Hard("brass", 1, .3f, .9f, 0), Finish.Enamel => Hard("paint", 0, .22f, .7f, 0), Finish.Leather => Hard("leather", 0, .55f, 1, 0), Finish.Paper => Hard("paper", 0, .9f, .8f, 0),
            _ => Snow(),
        };
    }
}

/// <summary>Builds things out of cloth, wood, steel and snow, and joins all that share a finish into one mesh. UV is in metres.</summary>
internal sealed class Maker
{
    private readonly Dictionary<Finish, (List<Vertex> Points, List<uint> Corners)> _parts = [];
    private (List<Vertex> Points, List<uint> Corners) Part(Finish finish) { if (!_parts.TryGetValue(finish, out var part)) _parts[finish] = part = ([], []); return part; }

    public static Vector3 Tone(int rgb) { static float L(int c) => MathF.Pow(c / 255f, 2.2f); return new(L(rgb >> 16 & 255), L(rgb >> 8 & 255), L(rgb & 255)); }
    public static float Hash(int a, int b = 0) { uint h = (uint)(a * 374761393 + b * 668265263 + 1274126177); h = (h ^ h >> 13) * 1274126177; return (h ^ h >> 16) / 4294967295f; }

    public Maker Add(Finish finish, Solid solid, Matrix4x4 at, Vector3 tone) => Add(finish, solid.Mesh, at, tone);
    public Maker Add(Finish finish, Mesh mesh, Matrix4x4 at, Vector3 tone)
    {
        var (points, corners) = Part(finish); uint first = (uint)points.Count;
        foreach (var v in mesh.Vertices) points.Add(new(Vector3.Transform(v.Position, at), Vector3.Normalize(Vector3.TransformNormal(v.Normal, at)), new(tone, 0), v.UV)); foreach (uint i in mesh.Indices) corners.Add(first + i); return this;
    }

    /// <summary>Everything that another one has made, moved.</summary>
    public Maker Join(Maker other, Matrix4x4 at)
    {
        foreach (var (finish, (from, corners)) in other._parts) { var (points, all) = Part(finish); uint first = (uint)points.Count; foreach (var v in from) points.Add(v with { Position = Vector3.Transform(v.Position, at), Normal = Vector3.TransformNormal(v.Normal, at) }); foreach (uint i in corners) all.Add(first + i); } return this;
    }

    /// <summary>A shape that brings its own colours.</summary>
    public Maker Join(Mesh mesh, Finish finish) { var (points, corners) = Part(finish); uint first = (uint)points.Count; points.AddRange(mesh.Vertices); foreach (uint i in mesh.Indices) corners.Add(first + i); return this; }

    /// <summary>A beam with worn edges between two points.</summary>
    public Maker Beam(Finish finish, Vector3 from, Vector3 to, float wide, float thick, Vector3 tone, float turn = 0)
    {
        var way = to - from; float length = way.Length(); way /= length; var side = MathF.Abs(way.Y) > .95f ? Vector3.UnitX : Vector3.Normalize(Vector3.Cross(Vector3.UnitY, way)); var up = Vector3.Cross(way, side);
        if (turn != 0) { var q = Quaternion.CreateFromAxisAngle(way, turn); (side, up) = (Vector3.Transform(side, q), Vector3.Transform(up, q)); }
        // Its own box: UV runs along the grain, and the narrow bevels carry the wear.
        var (points, corners) = Part(finish); float b = MathF.Min(wide, thick) * .1f, x = wide / 2, y = thick / 2, shift = Hash((int)(from.X * 97), (int)(from.Z * 131)) * 7; var middle = (from + to) / 2;
        Vector2[] ring = [new(x - b, -y), new(x, -y + b), new(x, y - b), new(x - b, y), new(-x + b, y), new(-x, y - b), new(-x, -y + b), new(-x + b, -y)]; float around = 0;
        for (int i = 0; i < 8; i++)
        {
            var (p, q) = (ring[i], ring[(i + 1) % 8]); float w = Vector2.Distance(p, q); var flat = Vector2.Normalize(new(q.Y - p.Y, p.X - q.X)); var normal = side * flat.X + up * flat.Y; uint f = (uint)points.Count; bool bevel = i % 2 == 0;
            foreach (var (c, u) in (ReadOnlySpan<(Vector2, float)>)[(p, around), (q, around + w)]) foreach (float end in (ReadOnlySpan<float>)[-1, 1]) points.Add(new(middle + side * c.X + up * c.Y + way * (end * length / 2), normal, new(tone, bevel ? 1 : .1f), new(u + shift, end * length / 2 + shift)));
            corners.AddRange([f, f + 2, f + 1, f + 1, f + 2, f + 3]); around += w;
        }
        foreach (float end in (ReadOnlySpan<float>)[-1, 1])
        {
            uint f = (uint)points.Count; foreach (var c in ring) points.Add(new(middle + side * c.X + up * c.Y + way * (end * length / 2), way * end, new(tone * .8f, .4f), c + new Vector2(shift)));
            for (uint i = 1; i < 7; i++) corners.AddRange(end > 0 ? [f, f + i, f + i + 1] : [f, f + i + 1, f + i]);
        }
        return this;
    }

    public Maker Rope(Vector3 from, Vector3 to, float sag = .05f, float thick = .012f, int tone = 0xb8a888)
    {
        var middle = (from + to) / 2 - new Vector3(0, sag, 0); return Add(Finish.Rope, Solid.Tube(Curve.Through([from, middle, to]), thick, sides: 6), Matrix4x4.Identity, Tone(tone));
    }

    /// <summary>A sheet of cloth. <paramref name="at"/> gives the place for U and V from 0 to 1, and the cloth says how loose it is and where it is gone.</summary>
    /// <param name="size">Metres along U and V, for the weave.</param>
    public Maker Sheet(Finish finish, Func<float, float, Vector3> at, Vector2 size, int columns, int rows, Vector3 tone, Func<float, float, float>? loose = null, Func<float, float, bool>? gone = null, Func<float, float, Vector2>? weave = null)
    {
        var (points, corners) = Part(finish); uint first = (uint)points.Count; const float e = .004f; float shift = Hash((int)(at(0, 0).X * 31), (int)(at(1, 1).Z * 57)) * 9;
        for (int y = 0; y <= rows; y++) for (int x = 0; x <= columns; x++)
        {
            float u = x / (float)columns, v = y / (float)rows; var normal = Vector3.Cross(at(u + e, v) - at(u - e, v), at(u, v + e) - at(u, v - e)); float n = normal.Length();
            points.Add(new(at(u, v), n > 1e-9f ? normal / n : Vector3.UnitY, new(tone, loose?.Invoke(u, v) ?? 0), (weave?.Invoke(u, v) ?? new Vector2(u * size.X, v * size.Y)) + new Vector2(shift)));
        }
        for (int y = 0; y < rows; y++) for (int x = 0; x < columns; x++)
        {
            if (gone?.Invoke((x + .5f) / columns, (y + .5f) / rows) ?? false) continue; uint a = first + (uint)(y * (columns + 1) + x), b = a + 1, c = a + (uint)columns + 1; corners.AddRange([a, b, c, b, c + 1, c]);
        }
        return this;
    }

    /// <summary>Snow heaped against something, from one point to another on the ground, as high and as wide as given.</summary>
    public Maker Bank(Vector3 from, Vector3 to, float high, float wide, int seed)
    {
        var way = to - from; float length = way.Length(); way /= length; var side = Vector3.Cross(way, Vector3.UnitY); int n = Math.Max(4, (int)(length / .16f));
        float Lump(float a, float b) { int i = (int)MathF.Floor(a), j = (int)MathF.Floor(b); float u = a - i, w = b - j; u = u * u * (3 - 2 * u); w = w * w * (3 - 2 * w); float p = Hash(i + seed * 71, j), q = Hash(i + 1 + seed * 71, j), r = Hash(i + seed * 71, j + 1), s = Hash(i + 1 + seed * 71, j + 1); return p + (q - p) * u + (r - p) * w + (p - q - r + s) * u * w; }
        return Sheet(Finish.Snow, (u, v) =>
        {
            float x = (v - .5f) * 2, end = MathF.Min(1, MathF.Min(u, 1 - u) * length / .7f), lump = .7f + .45f * Lump(u * length * 1.3f, v * 3) + .12f * Lump(u * length * 5, v * 9); end = MathF.Sqrt(MathF.Max(0, end));
            return from + way * ((1 - u) * length) + side * (x * wide * (.75f + .35f * Lump(u * length * .9f, 7))) + new Vector3(0, high * lump * end * MathF.Pow(MathF.Max(0, 1 - x * x), .8f) - .06f, 0);
        }, new(length, wide * 2), n, 12, Vector3.One);
    }

    /// <summary>What needs no picture: ink, flesh, glass, what is wet, and what glows.</summary>
    private static PbrMaterial? Plain(Finish finish) => finish switch
    {
        Finish.Ink => new(Vector4.One, 0, .7f), Finish.Flesh => new(Vector4.One, 0, .38f) { Scatter = new(.30f, .22f, .12f), ScatterDepth = .008f }, Finish.Wet => new(Vector4.One, 0, .07f), Finish.Dark => new(Vector4.One, 0, .12f),
        Finish.Spirit => new(new(1, 1, 1, .38f), 0, .06f), Finish.Glass => new(new(.75f, .8f, .78f, .13f), 0, .04f), Finish.Flame => new(Vector4.One, 0, 1, new Vector3(1, .52f, .16f) * 14), _ => null,
    };
    /// <summary>One sees through it.</summary>
    public static bool Clear(Finish finish) => finish is Finish.Glass or Finish.Spirit;
    private static Mesh Of(Finish finish, Vertex[] points, uint[] corners, bool after, bool inside)
    {
        if (Plain(finish) is not { } plain) return new(points, corners) { Shading = CampLook.Of(finish, after, inside) }; for (int i = 0; i < points.Length; i++) points[i] = points[i] with { Color = points[i].Color with { W = 1 } }; return new(points, corners) { Material = plain };
    }

    public (Finish Finish, Mesh Mesh)[] Done(bool after, bool looks = true, bool inside = false) => [.. _parts.Where(p => p.Value.Corners.Count > 0).Select(p => (p.Key, looks ? Of(p.Key, [.. p.Value.Points], [.. p.Value.Corners], after, inside) : new Mesh([.. p.Value.Points], [.. p.Value.Corners])))];
}

/// <summary>Meshes that stand still, and what they are called when somebody counts them.</summary>
internal sealed class Standing
{
    private readonly List<Batch> _batches = [];
    private static readonly Instance[] Here = [new(Matrix4x4.Identity, Vector4.One)];
    public void Add(string id, Maker maker, bool after, bool shadows = true, bool inside = false) => Add(id, maker.Done(after, inside: inside), Here, shadows);
    public void Add(string id, (Finish, Mesh)[] parts, Instance[] at, bool shadows = true) { foreach (var (finish, mesh) in parts) _batches.Add(new(mesh.Drawn(), at) { Id = $"camp-{id}-{finish}", StaticTransforms = true, Passes = Maker.Clear(finish) ? RenderPass.Transparent : shadows ? RenderPass.Color | RenderPass.Shadow : RenderPass.Color }); }
    public void Add(string id, Mesh mesh, Instance[] at) { if (at.Length > 0) _batches.Add(new(mesh.Drawn(), at) { Id = "camp-" + id, StaticTransforms = true }); }
    public void AppendTo(Scene scene) { foreach (var batch in _batches) scene.Batches.Add(batch); }
}
