using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Puts a mesh together out of boards, spars, ropes and bent sheets. Texture coordinates are metres, the grain of wood runs along V.</summary>
internal sealed class Shape
{
    private readonly List<Vertex> _points = []; private readonly List<uint> _corners = [];
    /// <summary>Colour and shade (in W) of what is added next.</summary>
    public Vector4 Tone { get; set; } = Vector4.One;
    /// <summary>Everything that is added next is moved by this first.</summary>
    public Matrix4x4 Frame { get; set; } = Matrix4x4.Identity;
    /// <summary>Texture coordinates from above, moved by this, for whatever is added next.</summary>
    public Vector2? Above { get; set; }
    public int Triangles => _corners.Count / 3;

    public uint Point(Vector3 at, Vector3 normal, Vector2 uv, Vector4? tone = null) { at = Vector3.Transform(at, Frame); if (Above is { } above) uv = new Vector2(at.X, at.Z) + above; _points.Add(new(at, Vector3.Normalize(Vector3.TransformNormal(normal, Frame)), tone ?? Tone, uv)); return (uint)_points.Count - 1; }
    /// <summary>Counter-clockwise seen from outside.</summary>
    public void Face(uint a, uint b, uint c) { _corners.Add(a); _corners.Add(b); _corners.Add(c); }

    /// <summary>A flat piece with four corners, counter-clockwise seen from outside. V runs from the first corner to the last.</summary>
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 shift = default)
    {
        var n = Vector3.Normalize(Vector3.Cross(c - a, d - b)); float wide = Vector3.Distance(a, b), high = Vector3.Distance(a, d); uint i = Point(a, n, shift), j = Point(b, n, shift + new Vector2(wide, 0)), k = Point(c, n, shift + new Vector2(wide, high)), l = Point(d, n, shift + new Vector2(0, high)); Face(i, j, k); Face(i, k, l);
    }

    /// <summary>A board or a block. Its longest side takes the grain.</summary>
    public void Box(Vector3 middle, Vector3 size, Quaternion? turn = null, uint seed = 0)
    {
        var q = turn ?? Quaternion.Identity; var h = size / 2; var shift = new Vector2(SeededRandom(seed, 0), SeededRandom(seed, 1)) * 7;
        Vector3 At(float x, float y, float z) => middle + Vector3.Transform(new(x * h.X, y * h.Y, z * h.Z), q); bool x = size.X >= size.Y && size.X >= size.Z, y = !x && size.Y >= size.Z;
        // For each face: the corner to begin at, so that V follows the grain.
        Side(At(1, -1, 1), At(1, -1, -1), At(1, 1, -1), At(1, 1, 1), y); Side(At(-1, -1, -1), At(-1, -1, 1), At(-1, 1, 1), At(-1, 1, -1), y); Side(At(-1, -1, 1), At(1, -1, 1), At(1, 1, 1), At(-1, 1, 1), !x); Side(At(1, -1, -1), At(-1, -1, -1), At(-1, 1, -1), At(1, 1, -1), !x); Side(At(-1, 1, 1), At(1, 1, 1), At(1, 1, -1), At(-1, 1, -1), !x); Side(At(-1, -1, -1), At(1, -1, -1), At(1, -1, 1), At(-1, -1, 1), !x);
        void Side(Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool along) { if (along) Quad(a, b, c, d, shift); else Quad(b, c, d, a, shift); }
    }
    private static float SeededRandom(uint seed, int i) => Mantis.Core.SeededNoise.At((int)seed, i, 3, 71);

    /// <summary>A spar, a pipe or a rope along points. The radius may change from one end (0) to the other (1).</summary>
    public void Tube(ReadOnlySpan<Vector3> path, Func<float, float> radius, int sides = 8, bool caps = true, float lay = 0)
    {
        // A ring ends where it begins, so its first piece gives the direction.
        var span = path[^1] - path[0]; if (span.LengthSquared() < 1e-8f) span = path[1] - path[0];
        var way = Vector3.Normalize(span); var side = Vector3.Normalize(Vector3.Cross(way, MathF.Abs(way.Y) > .8f ? Vector3.UnitX : Vector3.UnitY)); float along = 0; uint first = (uint)_points.Count;
        for (int i = 0; i < path.Length; i++)
        {
            var ahead = Vector3.Normalize(path[Math.Min(path.Length - 1, i + 1)] - path[Math.Max(0, i - 1)]); side = Vector3.Normalize(side - ahead * Vector3.Dot(side, ahead)); var up = Vector3.Cross(ahead, side); if (i > 0) along += Vector3.Distance(path[i], path[i - 1]); float r = radius(i / (float)(path.Length - 1));
            for (int k = 0; k <= sides; k++) { float a = k * MathF.Tau / sides; var out_ = side * MathF.Cos(a) + up * MathF.Sin(a); Point(path[i] + out_ * r, out_, new(k * MathF.Tau / sides * MathF.Max(r, .02f) + along * lay, along)); }
        }
        uint row = (uint)sides + 1; for (uint i = 0; i < path.Length - 1; i++) for (uint k = 0; k < sides; k++) { uint a = first + i * row + k; Face(a, a + 1, a + row + 1); Face(a, a + row + 1, a + row); }
        if (!caps) return; Cap(path[0], Vector3.Normalize(path[0] - path[1]), first, false); Cap(path[^1], Vector3.Normalize(path[^1] - path[^2]), first + (uint)(path.Length - 1) * row, true);
        void Cap(Vector3 at, Vector3 n, uint ring, bool last) { uint m = Point(at, n, default); for (uint k = 0; k < sides; k++) { var a = _points[(int)(ring + k)]; var b = _points[(int)(ring + k + 1)]; uint p = (uint)_points.Count, q = p + 1; _points.Add(a with { Normal = _points[(int)m].Normal }); _points.Add(b with { Normal = _points[(int)m].Normal }); if (last) Face(m, p, q); else Face(m, q, p); } }
    }
    public void Tube(Vector3 from, Vector3 to, float radius, int sides = 8, bool caps = true, float lay = 0) => Tube([from, to], _ => radius, sides, caps, lay);
    /// <summary>A rope that hangs between two points.</summary>
    public void Rope(Vector3 from, Vector3 to, float radius, float sag = 0, int parts = 8, int sides = 5) { var path = new Vector3[parts + 1]; for (int i = 0; i <= parts; i++) { float t = i / (float)parts; path[i] = Vector3.Lerp(from, to, t) - new Vector3(0, sag * 4 * t * (1 - t), 0); } Tube(path, _ => radius, sides, false); }

    /// <summary>A bent sheet: points from two numbers between 0 and 1. The outside is where U to the right and V upwards turn counter-clockwise.</summary>
    public void Sheet(Func<float, float, Vector3> at, int across, int up, Func<float, float, Vector2>? uv = null, Func<float, float, Vector4>? tone = null)
    {
        uint first = (uint)_points.Count; const float e = .002f; var lengths = new float[across + 1, up + 1, 2];
        for (int j = 0; j <= up; j++) for (int i = 0; i <= across; i++)
        {
            float u = i / (float)across, v = j / (float)up; var p = at(u, v); var du = at(MathF.Min(1, u + e), v) - at(MathF.Max(0, u - e), v); var dv = at(u, MathF.Min(1, v + e)) - at(u, MathF.Max(0, v - e)); var n = Vector3.Cross(du, dv); if (n.LengthSquared() < 1e-14f) n = Vector3.Cross(at(MathF.Min(1, u + .05f), Math.Clamp(v, .05f, .95f)) - at(MathF.Max(0, u - .05f), Math.Clamp(v, .05f, .95f)), at(Math.Clamp(u, .05f, .95f), MathF.Min(1, v + .05f)) - at(Math.Clamp(u, .05f, .95f), MathF.Max(0, v - .05f))); if (n.LengthSquared() < 1e-14f) n = Vector3.UnitY;
            if (uv == null) { lengths[i, j, 0] = i == 0 ? 0 : lengths[i - 1, j, 0] + Vector3.Distance(p, at((i - 1) / (float)across, v)); lengths[i, j, 1] = j == 0 ? 0 : lengths[i, j - 1, 1] + Vector3.Distance(p, at(u, (j - 1) / (float)up)); }
            Point(p, n, uv?.Invoke(u, v) ?? new(lengths[i, j, 0], lengths[i, j, 1]), tone?.Invoke(u, v));
        }
        Net(first, across, up);
    }

    /// <summary>
    /// The faces between rows of points that were added one row after the other. They run in bands of seven, because a graphics card remembers sixteen points or more:
    /// so it works out hardly any of them twice, and nobody has to sort the faces when they are sent.
    /// </summary>
    /// <param name="turned">Clockwise instead.</param>
    public void Net(uint first, int across, int up, bool turned = false)
    {
        const int band = 7; uint row = (uint)across + 1; _corners.EnsureCapacity(_corners.Count + across * up * 6);
        for (int from = 0; from < across; from += band) for (int j = 0; j < up; j++) for (int i = from; i < Math.Min(across, from + band); i++)
        {
            uint a = first + (uint)j * row + (uint)i, b = a + 1, c = b + row, d = a + row; if (turned) { Face(a, c, b); Face(a, d, c); } else { Face(a, b, c); Face(a, c, d); }
        }
    }

    /// <summary>A round lump, such as a sack or a stone.</summary>
    public void Lump(Vector3 middle, Vector3 half, uint seed, float rough = .15f, int around = 12, int up = 8, float square = 0)
        => Sheet((u, v) => { float a = u * MathF.Tau, b = (v - .5f) * MathF.PI; var d = new Vector3(-MathF.Cos(a) * MathF.Cos(b), MathF.Sin(b), MathF.Sin(a) * MathF.Cos(b)); if (square > 0) { float m = MathF.Max(MathF.Abs(d.X), MathF.Max(MathF.Abs(d.Y), MathF.Abs(d.Z))); d = Vector3.Lerp(d, d / m, square); } return middle + d * half * (1 + rough * 2 * (Mantis.Core.SeededNoise.Fractal(d * 1.6f + new Vector3(seed * 3.1f), 3, seed) - .5f)); }, around, up);

    /// <param name="last">Changes every vertex at the end.</param>
    public Mesh Build(ShaderMaterial look, Func<Vertex, Vertex>? last = null) => new(last == null ? [.. _points] : [.. _points.Select(last)], [.. _corners]) { Shading = look };
    public void Clear() { _points.Clear(); _corners.Clear(); }
}

/// <summary>The materials of Ice: wood, canvas, metal, rope, snow and old ice. See Art/ice/prop.glsl, ice.glsl and land.glsl.</summary>
internal static class Looks
{
    // Several threads pack a sledge at once, and each of them asks for the same wood. The next chapter clears this without the lock.
    private static Mantis.Game.Assets? _from; private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, ShaderMaterial> Made = Stock.Passing(new System.Collections.Concurrent.ConcurrentDictionary<string, ShaderMaterial>());
    private static ShaderMaterial Of(string name, Func<ShaderMaterial> make) { var assets = Stock.Of("c01"); if (_from == assets && Made.TryGetValue(name, out var old)) return old; lock (Made) { if (_from != assets) { Made.Clear(); _from = assets; } return Made.GetOrAdd(name, _ => make()); } }

    /// <param name="picture">A surface of the foundry.</param>
    /// <param name="bright">How bright its picture is on average, in linear light.</param>
    /// <param name="size">Makes the picture larger or smaller than it is in the world.</param>
    private static ShaderMaterial Prop(string picture, float bright, float size, Vector3 colour, float metal, float smooth, float rough, float relief, float own, float snow = 0, float wet = 0, Vector3 through = default) =>
        Stock.Of("c01").Surface("ice_prop").CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f) { Translucency = through }).With("pic", Matter.Pictures(picture).Color).With("tint", new Vector4(colour, metal)).With("look", new Vector4(smooth, rough, relief, own)).With("coat", new Vector4(snow, wet, bright, 0)).With("metres", new Vector4(Matter.Pictures(picture).Tile * size, 0, 0));

    /// <summary>Deal that has seen years of salt water.</summary>
    public static ShaderMaterial Wood => Of("wood", () => Prop("pine", .238f, 1, new(.19f, .145f, .10f), 0, .5f, .88f, .006f, .7f, .5f));
    /// <summary>Crates that have stood in the rain of three harbours: grey, with the grain washed out.</summary>
    public static ShaderMaterial Crate => Of("crate", () => Prop("pine", .238f, 1, new(.150f, .152f, .150f), 0, .62f, .93f, .0035f, .62f, .32f));
    /// <summary>Coarse brown sacking.</summary>
    public static ShaderMaterial Sack => Of("sack", () => Prop("canvas", .463f, 2.2f, new(.150f, .118f, .084f), 0, .88f, .98f, .0024f, .45f, .16f, 0, new(.05f, .035f, .02f)));
    /// <summary>Pine below oil paint that ice and hands have worn away. See Art/ice/boat.glsl.</summary>
    public static ShaderMaterial Boat => Of("boat", () => Hulls(new(0, 1.04f, 0, .55f)));
    /// <summary>The outside of the hull, with rivets, a red bottom and her name.</summary>
    public static ShaderMaterial Hulk => Of("hulk", () => Hulls(new(1, 1.04f, BoatLook.Strake, .55f)));
    private static ShaderMaterial Hulls(Vector4 mark) => Stock.Of("c01").Surface("ice_boat").CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f)).With("pine", Matter.Pictures("pine").Color).With("film", Matter.Pictures("paint").Color).With("names", _names ??= new(BoatLook.Names(), Anisotropy: 8)).With("mark", mark);
    private static TextureMap? _names;
    public static ShaderMaterial Paint => Of("paint", () => Prop("pine", .238f, 1, new(.62f, .62f, .58f), 0, .35f, .62f, .003f, .15f, .2f, 1));
    /// <summary>The hull of the Arkham: black paint over oak, worn by ice.</summary>
    public static ShaderMaterial Hull => Of("hull", () => Prop("pine", .238f, 1.5f, new(.040f, .036f, .034f), 0, .35f, .75f, .012f, .5f, .2f, 1));
    public static ShaderMaterial Spar => Of("spar", () => Prop("pine", .238f, 1, new(.22f, .145f, .08f), 0, .4f, .75f, .003f, .5f, .35f));
    public static ShaderMaterial Canvas => Of("canvas", () => Prop("canvas", .463f, 1, new(.50f, .455f, .36f), 0, .85f, .97f, .0012f, .3f, .35f, 0, new(.25f, .21f, .15f)));
    public static ShaderMaterial Tarpaulin => Of("tarpaulin", () => Prop("canvas", .463f, 1, new(.16f, .165f, .11f), 0, .6f, .85f, .0012f, .3f, .4f));
    public static ShaderMaterial Rope => Of("rope", () => Prop("rope", .208f, 1, new(.25f, .205f, .15f), 0, .85f, .95f, .002f, .3f, .1f));
    public static ShaderMaterial Tar => Of("tar", () => Prop("rope", .208f, 1, new(.055f, .045f, .035f), 0, .7f, .9f, .002f, .3f, .1f));
    public static ShaderMaterial Iron => Of("iron", () => Prop("rust", .0586f, 1, new(.17f, .165f, .16f), .8f, .35f, .75f, .003f, .5f, .3f));
    public static ShaderMaterial Funnel => Of("funnel", () => Prop("rust", .0586f, 2, new(.11f, .075f, .05f), 0, .5f, .85f, .003f, .5f, .15f));

    public static ShaderMaterial Ice => Of("ice", () => Stock.Of("c01").Surface("ice_ice").CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f)).With("grain", Matter.Pictures("glacier").Color).With("within", Within));
    /// <summary>Floes and what broke off them. The picture of their inside is made while the chapter loads.</summary>
    public static ShaderMaterial Floe => Of("floe", () => Stock.Of("c01").Surface("ice_floe").CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f) { Scatter = new(.10f, .14f, .18f), ScatterDepth = .02f }).With("within", Within));
    /// <summary>A wall that is climbed, see <see cref="IceFace"/>. It belongs to no chapter.</summary>
    public static ShaderMaterial Climb => Of("climb", () => Stock.Of("climb").Surface("ice_climb").CreateMaterial(new PbrMaterial(Vector4.One, 0, .3f)).With("within", Within));
    public static TextureMap Inside => Within;
    private static TextureMap? _inside; private static TextureMap Within { get { foreach (float _ in Prepare()) { } return _inside!; } }
    /// <summary>Makes the picture of the inside of the ice in small steps, so that a chapter can load while something moves on the screen.</summary>
    public static IEnumerable<float> Prepare()
    {
        if (_inside != null) yield break; const int size = 1024; var pixels = new byte[size * size * 4];
        foreach (float done in FloeShape.Inside(pixels, size)) yield return done; _inside ??= new(new Atlas(size, size, pixels), Anisotropy: 8);
    }
    /// <summary>The barrier: larger patterns, and layers that can be counted from the ship.</summary>
    public static ShaderMaterial Cliff => Of("cliff", () => Stock.Of("c01").Surface("ice_wall").CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f) { Scatter = new(.04f, .07f, .10f), ScatterDepth = .05f }).With("grain", Matter.Pictures("glacier").Color).With("within", Within));
    public static ShaderMaterial Land => Of("land", () => Stock.Of("c01").Surface("ice_land").CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f)).With("rock", Matter.Pictures("rubble").Color).With("within", Within).With("span", new Vector4(2, 9, 1.7f, 1)).With("tone", new Vector4(1.25f, 1.27f, 1.32f, 1)));
}
