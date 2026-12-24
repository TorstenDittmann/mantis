using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>A lamp that a house brings along: a shop window or a sign that lights the street.</summary>
internal readonly record struct Shine(Vector3 At, Vector3 Color, float Reach);

/// <summary>
/// Builds houses out of walls, frames, panes and signs. Everything of one material becomes one mesh. A second, plainer copy
/// of the same houses leaves out what nobody sees from afar.
/// </summary>
internal sealed class Kit(bool fine)
{
    private sealed class Part
    {
        public readonly List<Vertex> Vertices = [];
        public readonly List<uint> Indices = [];
    }
    private readonly SortedDictionary<string, Part> _parts = new(StringComparer.Ordinal);
    private Matrix4x4 _at = Matrix4x4.Identity;
    public readonly bool Fine = fine;
    /// <summary>Scanned pieces that stand on or hang from the houses.</summary>
    public List<(string Name, Matrix4x4 At)> Pieces { get; } = [];
    public List<Shine> Lamps { get; } = [];

    public Matrix4x4 At { get => _at; set => _at = value; }

    public IEnumerable<(string Material, Vertex[] Vertices, uint[] Indices)> Meshes() => _parts.Select(p => (p.Key, p.Value.Vertices.ToArray(), p.Value.Indices.ToArray()));

    private Part Of(string material)
    {
        if (!_parts.TryGetValue(material, out var part)) _parts[material] = part = new();
        return part;
    }

    private void Quad(Part part, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Vector4 color, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
    {
        uint k = (uint)part.Vertices.Count;
        normal = Vector3.TransformNormal(normal, _at);
        part.Vertices.Add(new(Vector3.Transform(a, _at), normal, color, ua));
        part.Vertices.Add(new(Vector3.Transform(b, _at), normal, color, ub));
        part.Vertices.Add(new(Vector3.Transform(c, _at), normal, color, uc));
        part.Vertices.Add(new(Vector3.Transform(d, _at), normal, color, ud));
        part.Indices.AddRange([k, k + 1, k + 2, k, k + 2, k + 3]);
    }

    /// <summary>A block of a material. Faces that nobody sees are left out: b(ack), u(nder), t(op), l(eft), r(ight), f(ront).</summary>
    public void Box(string material, float x0, float y0, float z0, float x1, float y1, float z1, Vector4 color, string without = "b")
    {
        var part = Of(material);
        Vector3 a = new(Min(x0, x1), Min(y0, y1), Min(z0, z1)), b = new(Max(x0, x1), Max(y0, y1), Max(z0, z1));
        // Coordinates in metres that run to the right and up as seen from outside.
        if (!without.Contains('f')) Quad(part, new(a.X, a.Y, b.Z), new(b.X, a.Y, b.Z), b, new(a.X, b.Y, b.Z), Vector3.UnitZ, color, new(a.X, a.Y), new(b.X, a.Y), new(b.X, b.Y), new(a.X, b.Y));
        if (!without.Contains('b')) Quad(part, new(b.X, a.Y, a.Z), a, new(a.X, b.Y, a.Z), new(b.X, b.Y, a.Z), -Vector3.UnitZ, color, new(-b.X, a.Y), new(-a.X, a.Y), new(-a.X, b.Y), new(-b.X, b.Y));
        if (!without.Contains('r')) Quad(part, new(b.X, a.Y, b.Z), new(b.X, a.Y, a.Z), new(b.X, b.Y, a.Z), b, Vector3.UnitX, color, new(-b.Z, a.Y), new(-a.Z, a.Y), new(-a.Z, b.Y), new(-b.Z, b.Y));
        if (!without.Contains('l')) Quad(part, a, new(a.X, a.Y, b.Z), new(a.X, b.Y, b.Z), new(a.X, b.Y, a.Z), -Vector3.UnitX, color, new(a.Z, a.Y), new(b.Z, a.Y), new(b.Z, b.Y), new(a.Z, b.Y));
        if (!without.Contains('t')) Quad(part, new(a.X, b.Y, b.Z), b, new(b.X, b.Y, a.Z), new(a.X, b.Y, a.Z), Vector3.UnitY, color, new(a.X, -b.Z), new(b.X, -b.Z), new(b.X, -a.Z), new(a.X, -a.Z));
        if (!without.Contains('u')) Quad(part, a, new(b.X, a.Y, a.Z), new(b.X, a.Y, b.Z), new(a.X, a.Y, b.Z), -Vector3.UnitY, color, new(a.X, a.Z), new(b.X, a.Z), new(b.X, b.Z), new(a.X, b.Z));
    }

    /// <summary>A round pipe or post between two points along one axis.</summary>
    public void Pipe(string material, Vector3 from, Vector3 to, float radius, Vector4 color, int sides = 6)
    {
        if (!Fine && radius < .06f) return;
        var part = Of(material);
        var way = Vector3.Normalize(to - from);
        var u = Vector3.Normalize(Vector3.Cross(way, Abs(way.Y) > .9f ? Vector3.UnitX : Vector3.UnitY));
        var v = Vector3.Cross(way, u);
        float length = Vector3.Distance(from, to);
        for (int i = 0; i < sides; i++)
        {
            float a = Tau * i / sides, b = Tau * (i + 1) / sides;
            Vector3 p = u * Cos(a) + v * Sin(a), q = u * Cos(b) + v * Sin(b);
            Quad(part, from + p * radius, from + q * radius, to + q * radius, to + p * radius, Vector3.Normalize(p + q), color, new(a * radius, 0), new(b * radius, 0), new(b * radius, length), new(a * radius, length));
        }
    }

    /// <summary>A wall between two uprights whose heights differ: the lower and the upper end of each are given.</summary>
    public void Beam(string material, float x0, float x1, Vector3 lowA, Vector3 highA, Vector3 lowB, Vector3 highB, Vector4 color)
    {
        var part = Of(material);
        Vector3 At(Vector3 p, float x) => p with { X = x };
        Vector2 Side(Vector3 p) => new(-p.Z, p.Y);
        Quad(part, At(lowA, x1), At(lowB, x1), At(highB, x1), At(highA, x1), Vector3.UnitX, color, Side(lowA), Side(lowB), Side(highB), Side(highA));
        Quad(part, At(lowB, x0), At(lowA, x0), At(highA, x0), At(highB, x0), -Vector3.UnitX, color, Side(lowB), Side(lowA), Side(highA), Side(highB));
        var up = Vector3.Normalize(Vector3.Cross(new Vector3(1, 0, 0), highB - highA));
        Quad(part, At(highA, x0), At(highA, x1), At(highB, x1), At(highB, x0), up, color, new(x0, -highA.Z), new(x1, -highA.Z), new(x1, -highB.Z), new(x0, -highB.Z));
        Quad(part, At(lowB, x0), At(lowB, x1), At(lowA, x1), At(lowA, x0), -up, color, new(x0, lowB.Z), new(x1, lowB.Z), new(x1, lowA.Z), new(x0, lowA.Z));
        Quad(part, At(lowA, x0), At(lowA, x1), At(highA, x1), At(highA, x0), Vector3.UnitZ, color, new(x0, lowA.Y), new(x1, lowA.Y), new(x1, highA.Y), new(x0, highA.Y));
    }

    /// <summary>A window pane in front of a room. The room's left lower corner is given, and how wide and high it is.</summary>
    public void Pane(float x0, float y0, float x1, float y1, float z, int room, float seed, float roomX, float roomY, float roomWide, float roomHigh) =>
        Quad(Of("glass"), new(x0, y0, z), new(x1, y0, z), new(x1, y1, z), new(x0, y1, z), Vector3.UnitZ, new((room + .5f) / 32, seed, Floor(roomWide * 20) + roomHigh / 10, 1),
            new(x0 - roomX, y0 - roomY), new(x1 - roomX, y0 - roomY), new(x1 - roomX, y1 - roomY), new(x0 - roomX, y1 - roomY));

    /// <summary>A picture from the sheet of signs, in pixels. Power 1 is as bright as paper in a lit room. Mode 1 is a screen, 2 is printed.</summary>
    public void Picture(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, (float X, float Y, float W, float H) cell, float power, float seed, int mode = 0)
    {
        const float s = 4096, e = 2;
        float u0 = (cell.X + e) / s, u1 = (cell.X + cell.W - e) / s, v0 = (cell.Y + e) / s, v1 = (cell.Y + cell.H - e) / s;
        Quad(Of("signs"), a, b, c, d, normal, new(power / 8, (mode + .5f) / 4, seed, 1), new(u0, v1), new(u1, v1), new(u1, v0), new(u0, v0));
    }

    public static (float, float, float, float) Board(int k) => (k % 40 % 4 * 1024, k % 40 / 4 * 160, 1024, 160);
    public static (float, float, float, float) Upright(int k) => (k % 50 % 25 * 160, 1600 + k % 50 / 25 * 640, 160, 640);
    public static (float, float, float, float) Poster(int k) => (k % 14 * 288, 2880, 288, 384);
    public static (float, float, float, float) Billboard(int k) => (k % 8 % 4 * 1024, 3264 + k % 8 / 4 * 416, 1024, 416);
    /// <summary>The color a sign throws on the street, by its board.</summary>
    public static Vector3 Tone(int k) => (k % 7) switch { 0 => new(1, .62f, .4f), 1 => new(.55f, .7f, 1), 2 => new(1, .5f, .3f), 3 => new(.5f, .95f, .85f), 4 => new(1, .42f, .5f), 5 => new(1, .8f, .5f), _ => new(.95f, .9f, 1) };

    public void Piece(string name, Matrix4x4 local)
    {
        if (Fine) Pieces.Add((name, local * _at));
    }
    public void Lamp(Vector3 at, Vector3 color, float reach)
    {
        if (Fine) Lamps.Add(new(Vector3.Transform(at, _at), color, reach));
    }
}

/// <summary>What a house looks like. The same house is built twice, so everything random is drawn beforehand from its seed.</summary>
internal sealed record House(int Seed, int Style, float Width, float Depth, int Floors, bool Left, bool Right);

/// <summary>Seven kinds of houses. A house stands with its front on z = 0, looks to +Z and runs from x = 0 to its width.</summary>
internal static class Houses
{
    public const int Tenants = 0, Office = 1, Flats = 2, Glass = 3, Store = 4, Old = 5, Brick = 6;
    private const float Ground = 3.9f;
    private static readonly Vector4 Steel = new(.2f, .2f, .21f, 1), Light = new(.62f, .62f, .6f, 1), Dark = new(.07f, .07f, .075f, 1), White = new(1, 1, 1, 1);
    private static readonly Vector4[] Pales = [new(1, 1, 1, 1), new(.9f, .84f, .74f, 1), new(.72f, .76f, .8f, 1), new(.95f, .9f, .82f, 1), new(.66f, .62f, .57f, 1), new(.85f, .74f, .66f, 1)];

    private static float Storey(int style) => style switch { Office => 3.5f, Glass => 3.7f, Store => 3.8f, Old => 2.9f, _ => 3.15f };
    public static float Height(House h) => Ground + (h.Floors - 1) * Storey(h.Style);

    public static void Build(Kit k, House h, Matrix4x4 at)
    {
        var r = new Random(h.Seed);
        float top = Height(h);
        string wall = h.Style switch
        {
            Tenants => r.Next(4) switch { 0 => "tile-white", 1 => "tile-dark", 2 => "granite", _ => "plaster" }, Office => r.Next(3) switch { 0 => "granite", 1 => "tile-white", _ => "panel" },
            Flats => r.Next(3) switch { 0 => "tile-white", 1 => "tile-red", _ => "plaster" }, Glass => "panel", Store => r.Next(2) == 0 ? "panel" : "granite", Old => "plaster", _ => "tile-red"
        };
        var tint = wall is "tile-red" ? new Vector4(new Vector3(.8f + .35f * r.NextSingle()), 1) : wall is "panel" ? new Vector4(new Vector3(1 + 2.4f * r.NextSingle()), 1) : Pales[r.Next(Pales.Length)] with { W = 1 };
        string side = r.Next(3) == 0 ? "corrugated" : "concrete";
        var sideTint = new Vector4(new Vector3(.95f, 1.07f, 1.22f) * (.85f + .6f * r.NextSingle()), 1);
        int look = r.Next(1 << 28);

        k.At = at;
        // The house itself behind its fronts, a little smaller where a front stands before it.
        float x0 = h.Left ? .5f : 0, x1 = h.Right ? h.Width - .5f : h.Width;
        k.Box(side, x0, 0, -h.Depth, x1, top, -.5f, sideTint, "bfu");
        k.Box(side, x0, 0, -h.Depth, x1, top, -h.Depth + .1f, sideTint, "ftlru");
        Front(k, h, new(look), wall, tint, h.Width, true);
        // Corner houses have a second and third front around the corner.
        if (h.Right)
        {
            k.At = Matrix4x4.CreateRotationY(PI / 2) * Matrix4x4.CreateTranslation(h.Width, 0, 0) * at;
            Front(k, h, new(look + 1), wall, tint, h.Depth, false);
        }
        if (h.Left)
        {
            k.At = Matrix4x4.CreateRotationY(-PI / 2) * Matrix4x4.CreateTranslation(0, 0, -h.Depth) * at;
            Front(k, h, new(look + 2), wall, tint, h.Depth, false);
        }
        k.At = at;
        if (!h.Right) Flank(k, h, new(look + 3), h.Width, 1, top, sideTint);
        if (!h.Left) Flank(k, h, new(look + 4), 0, -1, top, sideTint);
        Roof(k, h, new(look + 5), top, wall, tint);
        k.At = Matrix4x4.Identity;
    }

    // A bare side wall that shows above a lower neighbor: joints, small windows, pipes, ducts and condensers.
    private static void Flank(Kit k, House h, Random r, float x, int way, float top, Vector4 tint)
    {
        float Out(float d) => x + way * d;
        for (float y = Ground + 1.5f; y < top - 1; y += 3.15f)
        {
            if (k.Fine) k.Box("steel", Out(0), y - 1.52f, -h.Depth, Out(.012f), y - 1.49f, -.5f, Dark, "bfl");
            for (float z = -2.4f; z > -h.Depth + 1.4f; z -= 3.1f)
            {
                bool window = r.Next(3) == 0, unit = r.Next(4) == 0;
                float seed = r.NextSingle();
                if (window)
                {
                    k.Box("steel", Out(-.02f), y - .05f, z - .62f, Out(.07f), y + 1.05f, z + .62f, Light, "b");
                    var keep = k.At;
                    k.At = Matrix4x4.CreateRotationY(way * PI / 2) * Matrix4x4.CreateTranslation(Out(.075f), 0, z) * keep;
                    k.Pane(-.55f, y, .55f, y + 1, 0, 9 + r.Next(6), seed, -1.4f, y - 1, 2.8f, 2.6f);
                    k.At = keep;
                }
                else if (unit) k.Piece("exterior_aircon_unit", Matrix4x4.CreateRotationY(way * PI / 2) * Matrix4x4.CreateTranslation(Out(.36f), y + .32f, z));
            }
        }
        for (int i = 0; i < 2; i++)
        {
            float z = -1.2f - r.NextSingle() * (h.Depth - 3), run = .05f + .05f * r.NextSingle();
            k.Pipe("steel", new(Out(.12f), .2f, z), new(Out(.12f), top - .4f, z), run, r.Next(2) == 0 ? Light : Steel);
        }
        if (r.Next(2) == 0 && top > 9)
        {
            // A kitchen's exhaust climbs to the roof.
            float z = -3 - r.NextSingle() * (h.Depth - 6);
            k.Box("duct", Out(.08f), 3.6f, z - .28f, Out(.62f), top + 1.1f, z + .28f, Light, "");
            if (k.Fine) for (float y = 4.4f; y < top; y += 1.3f) k.Box("duct", Out(.05f), y, z - .32f, Out(.66f), y + .07f, z + .32f, Light, "");
        }
    }

    private static void Roof(Kit k, House h, Random r, float top, string wall, Vector4 tint)
    {
        if (h.Style == Old)
        {
            // A tiled skirt of roof over the street hides a flat one.
            k.Box("bitumen", 0, top, -h.Depth, h.Width, top + .1f, -.5f, White, "bu");
            for (int i = 0; i < (k.Fine ? 5 : 2); i++)
            {
                float n = k.Fine ? 5 : 2, t = i / n;
                k.Box("corrugated", -.1f, top + .55f * (1 - t) - .55f, -.5f, h.Width + .1f, top + .55f * (1 - t) - .55f + .16f, .62f * (t + 1 / n) - .1f, new(.42f, .4f, .4f, 1));
            }
            return;
        }
        const float rim = .95f;
        k.Box("bitumen", .2f, top - .02f, -h.Depth + .2f, h.Width - .2f, top + .04f, -.2f, White, "bufrl");
        k.Box(wall, 0, top, -.28f, h.Width, top + rim, 0, tint, "u");
        k.Box("concrete", 0, top, -h.Depth, h.Width, top + rim, -h.Depth + .25f, White, "u");
        k.Box(h.Left ? wall : "concrete", 0, top, -h.Depth + .25f, .25f, top + rim, -.28f, h.Left ? tint : White, "ubf");
        k.Box(h.Right ? wall : "concrete", h.Width - .25f, top, -h.Depth + .25f, h.Width, top + rim, -.28f, h.Right ? tint : White, "ubf");
        // The house over the stairs, tanks, condensers and a rail.
        float hut = 1.2f + r.NextSingle() * (h.Width - 4.4f);
        k.Box("concrete", hut, top, -h.Depth + 1.5f, hut + 3, top + 2.8f, -h.Depth + 5, White, "u");
        if (r.Next(2) == 0) k.Pipe("duct", new(hut + 1.5f, top + 3.2f, -h.Depth + 3.2f), new(hut + 1.5f, top + 5, -h.Depth + 3.2f), 1.05f, Light, 12);
        for (int i = 0; i < 4; i++)
        {
            float x = 1.4f + r.NextSingle() * (h.Width - 2.8f), z = -2.4f - r.NextSingle() * (h.Depth - 9);
            k.Box("duct", x - .5f, top + .1f, z - .5f, x + .5f, top + 1.25f, z + .5f, Light, "u");
        }
        if (h.Floors > 4 && r.Next(5) < 2 && h.Width > 7)
        {
            // An advertisement on a steel frame, lit by itself.
            float w = Min(h.Width - .6f, 10.5f), tall = w * 416 / 1024, x0 = (h.Width - w) / 2, y = top + 1.7f;
            int picture = r.Next(8);
            for (float x = x0 + .4f; x < x0 + w; x += (w - .8f) / 3)
            {
                k.Box("steel", x - .07f, top, -1.1f, x + .07f, y + tall, -.96f, Steel, "u");
                k.Box("steel", x - .05f, top, -2.6f, x + .05f, top + 2.2f, -2.5f, Steel, "u");
            }
            for (int i = 0; i < 3; i++) k.Box("steel", x0, y + tall * i / 2 - .05f, -.96f, x0 + w, y + tall * i / 2 + .05f, -.84f, Steel, "");
            k.Box("steel", x0 - .12f, y - .12f, -.86f, x0 + w + .12f, y + tall + .12f, -.7f, Steel, "");
            k.Picture(new(x0, y, -.69f), new(x0 + w, y, -.69f), new(x0 + w, y + tall, -.69f), new(x0, y + tall, -.69f), Vector3.UnitZ, Kit.Billboard(picture), 1.1f, r.NextSingle());
            k.Lamp(new(h.Width / 2, y + tall / 2, 3), Kit.Tone(picture + 1) * 34, 17);
        }
        else if (k.Fine)
        {
            for (float x = .15f; x < h.Width; x += (h.Width - .3f) / 6) k.Box("steel", x - .02f, top + rim, -.16f, x + .02f, top + rim + .55f, -.12f, Light, "u");
            k.Box("steel", .13f, top + rim + .52f, -.16f, h.Width - .13f, top + rim + .56f, -.12f, Light, "");
        }
        if (r.Next(3) == 0) k.Pipe("steel", new(h.Width * .7f, top, -h.Depth + 6.2f), new(h.Width * .7f, top + 6 + 3 * r.NextSingle(), -h.Depth + 6.2f), .07f, Light);
    }

    private static void Front(Kit k, House h, Random r, string wall, Vector4 tint, float w, bool main)
    {
        float storey = Storey(h.Style), top = Height(h);
        int upper = 1;
        if (h.Style == Store)
        {
            Shop(k, r, 0, w, Ground + storey, wall, tint, true);
            upper = 2;
        }
        else
        {
            // One shop, or several and the way in to the floors above.
            float entry = h.Style is Old or Brick ? 0 : 2.1f, from = main ? entry : 0;
            if (from > 0) Entrance(k, r, 0, entry, wall, tint, h.Floors);
            int shops = Math.Max(1, (int)((w - from) / 7.5f));
            for (int i = 0; i < shops; i++) Shop(k, r, from + (w - from) * i / shops, from + (w - from) * (i + 1) / shops, Ground, wall, tint, h.Style is not Old);
        }

        for (int f = upper; f < h.Floors; f++)
        {
            float y0 = Ground + (f - 1) * storey, y1 = y0 + storey;
            switch (h.Style)
            {
                case Tenants: Tenant(k, r, w, y0, y1, wall, tint, main); break;
                case Office: Bays(k, r, w, y0, y1, wall, tint, 2.7f, .5f, .95f, .35f, 2, false); break;
                case Flats: Balcony(k, r, w, y0, y1, wall, tint, f); break;
                case Glass: Curtain(k, r, w, y0, y1); break;
                case Store: if (f == 2) Screen(k, r, w, y0, top, wall, tint); break;
                case Old: Bays(k, r, w, y0, y1, wall, tint, 2.5f, .9f, .85f, .5f, 1, true); break;
                default: Bays(k, r, w, y0, y1, wall, tint, 2.6f, 1.15f, .8f, .55f, 1, true); break;
            }
        }
        if (h.Style == Brick) FireEscape(k, r, w, h.Floors, storey);
        // Signs that stand out from the wall, one above the other.
        if (h.Style is Tenants or Old or Office && main)
        {
            float x = w - .35f;
            int first = r.Next(50);
            for (float y = Ground + .4f; y + 2.6f < top; y += 3.15f)
            {
                int pick = first++;
                if (r.Next(5) > 0) Blade(k, x, y, h.Style == Old ? .55f : .72f, pick, r.NextSingle());
            }
        }
        // Rain pipes at the edges.
        k.Pipe("steel", new(.09f, .15f, .07f), new(.09f, top, .07f), .055f, r.Next(2) == 0 ? Light : Steel);
    }

    private static void Blade(Kit k, float x, float y, float wide, int pick, float seed)
    {
        float tall = wide * 4, z = .22f;
        for (int i = 0; i < 2; i++) k.Box("steel", x - .025f, y + tall * (.15f + .7f * i) - .03f, 0, x + .025f, y + tall * (.15f + .7f * i) + .03f, z + .05f, Steel, "b");
        k.Box("steel", x - .1f, y - .03f, z, x + .1f, y + tall + .03f, z + wide, Steel, "lr");
        k.Box("steel", x - .1f, y - .03f, z, x + .1f, y + tall + .03f, z + .03f, Steel, "ftu");
        var cell = Kit.Upright(pick);
        float power = 1.1f + .8f * seed;
        k.Picture(new(x + .1f, y, z + wide), new(x + .1f, y, z), new(x + .1f, y + tall, z), new(x + .1f, y + tall, z + wide), Vector3.UnitX, cell, power, seed);
        k.Picture(new(x - .1f, y, z), new(x - .1f, y, z + wide), new(x - .1f, y + tall, z + wide), new(x - .1f, y + tall, z), -Vector3.UnitX, cell, power, seed);
        if (pick % 3 == 0) k.Lamp(new(x, y + tall * .4f, 1.5f), Kit.Tone(pick) * 20, 8);
    }

    /// <summary>A pane with its frame, deep in the wall.</summary>
    private static void Window(Kit k, float x0, float y0, float x1, float y1, float z, int leaves, int room, float seed, float roomX, float roomY, float roomWide, float roomHigh, Vector4 frame, bool sill)
    {
        k.Pane(x0, y0, x1, y1, z, room, seed, roomX, roomY, roomWide, roomHigh);
        if (!k.Fine) return;
        const float f = .055f, d = .07f;
        k.Box("steel", x0, y0, z, x1, y0 + f, z + d, frame, "bulr");
        k.Box("steel", x0, y1 - f, z, x1, y1, z + d, frame, "btlr");
        k.Box("steel", x0, y0 + f, z, x0 + f, y1 - f, z + d, frame, "btul");
        k.Box("steel", x1 - f, y0 + f, z, x1, y1 - f, z + d, frame, "btur");
        for (int i = 1; i < leaves; i++)
        {
            float x = x0 + (x1 - x0) * i / leaves;
            k.Box("steel", x - f / 2, y0 + f, z, x + f / 2, y1 - f, z + d * .8f, frame, "btu");
        }
        if (sill) k.Box("steel", x0 - .05f, y0 - .06f, z, x1 + .05f, y0, .06f, Light, "bu");
    }

    // Piers and parapets around windows in rows.
    private static void Bays(Kit k, Random r, float w, float y0, float y1, string wall, Vector4 tint, float bay, float pier, float low, float high, int leaves, bool homes)
    {
        int n = Math.Max(1, (int)Round(w / bay));
        float step = w / n;
        var frame = tint.X < .8f || homes ? Light : Steel;
        k.Box(wall, 0, y0, -.5f, w, y0 + low, 0, tint, "bu");
        k.Box(wall, 0, y1 - high, -.5f, w, y1, 0, tint, "bt");
        for (int i = 0; i <= n; i++)
        {
            float a = Max(0, i * step - pier / 2), b = Min(w, i * step + pier / 2);
            k.Box(wall, a, y0 + low, -.5f, b, y1 - high, 0, tint, "btu");
        }
        int group = homes ? 1 : 3;
        for (int i = 0; i < n; i++)
        {
            int start = i / group * group;
            float seed = new Random((int)(y0 * 131) + start * 977 + (int)(w * 57)).NextSingle();
            int room = homes ? 9 + (int)(seed * 977) % 7 : 8 + (int)(seed * 977) % 2 * 5;
            Window(k, i * step + pier / 2, y0 + low, (i + 1) * step - pier / 2, y1 - high, -.24f, leaves, room, seed, start * step, y0, Min(w - start * step, group * step), y1 - y0 - .3f, frame, homes);
            int extra = r.Next(12);
            if (homes && extra < 3) k.Piece("exterior_aircon_unit", Matrix4x4.CreateTranslation((i + .5f) * step + .5f, y0 + .26f, .24f));
        }
    }

    // Bars, clinics and schools, one on each floor, with a lit board under a band of windows.
    private static void Tenant(Kit k, Random r, float w, float y0, float y1, string wall, Vector4 tint, bool main)
    {
        const float stairs = 2.1f;
        float from = main ? stairs : 0;
        int pick = r.Next(40), room = r.Next(3) == 0 ? 8 + r.Next(7) : r.Next(8);
        float seed = r.NextSingle();
        bool band = r.Next(3) > 0;
        if (main)
        {
            // Open stairs: landings behind a rail, with a lamp on each.
            k.Box(wall, 0, y0, -.5f, .22f, y1, 0, tint, "bu");
            k.Box(wall, stairs - .2f, y0, -.5f, stairs, y1, 0, tint, "bu");
            k.Box("concrete", .22f, y0 - .1f, -.5f, stairs - .2f, y0 + .12f, .02f, White, "b");
            k.Box("steel", .22f, y0 + 1.05f, -.08f, stairs - .2f, y0 + 1.1f, -.03f, Light, "blr");
            if (k.Fine) for (float x = .32f; x < stairs - .2f; x += .13f) k.Box("steel", x - .012f, y0 + .12f, -.07f, x + .012f, y0 + 1.05f, -.045f, Light, "bu");
            k.Box("lamp", .85f, y1 - .32f, -.49f, 1.15f, y1 - .24f, -.38f, new(1, .93f, .8f, 1), "b");
        }
        float low = band ? .95f : .5f, sign = band ? .62f : 0;
        k.Box(wall, from, y0, -.5f, w, y0 + low, 0, tint, "bu");
        k.Box(wall, from, y1 - .4f, -.5f, w, y1, 0, tint, "bt");
        k.Box(wall, from, y0 + low, -.5f, from + .3f, y1 - .4f, 0, tint, "btu");
        k.Box(wall, w - .3f, y0 + low, -.5f, w, y1 - .4f, 0, tint, "btu");
        int panes = Math.Max(2, (int)Round((w - from) / 1.4f));
        float step = (w - from - .6f) / panes;
        for (int i = 0; i < panes; i++) Window(k, from + .3f + i * step, y0 + low, from + .3f + (i + 1) * step, y1 - .4f, -.2f, 1, room, seed, from, y0, w - from, y1 - y0 - .2f, Steel, false);
        if (!band) return;
        // The boards have their own size and keep the shape of the picture.
        float wide = Min(w - from - .5f, sign * 6.4f), at = from + (w - from - wide) * (r.Next(2) == 0 ? .5f : .08f);
        k.Box("steel", at - .04f, y0 + .15f, 0, at + wide + .04f, y0 + .23f + sign, .2f, Steel, "b");
        k.Picture(new(at, y0 + .19f, .205f), new(at + wide, y0 + .19f, .205f), new(at + wide, y0 + .19f + sign, .205f), new(at, y0 + .19f + sign, .205f), Vector3.UnitZ, Kit.Board(pick), 1.05f, seed);
        // A few put their name on the panes.
        if (r.Next(3) == 0) k.Picture(new(from + .5f, y0 + low + .1f, -.18f), new(from + 1.45f, y0 + low + .1f, -.18f), new(from + 1.45f, y0 + low + 1.36f, -.18f), new(from + .5f, y0 + low + 1.36f, -.18f), Vector3.UnitZ, Kit.Poster(pick), .5f, seed, 2);
    }

    private static void Balcony(Kit k, Random r, float w, float y0, float y1, string wall, Vector4 tint, int floor)
    {
        const float deep = 1.15f;
        int n = Math.Max(1, (int)Round(w / 4.6f));
        float step = w / n;
        k.Box(wall, 0, y0, -.5f, w, y0 + .1f, 0, tint, "bu");
        k.Box(wall, 0, y1 - .55f, -.5f, w, y1, 0, tint, "bt");
        // Slab, parapet and the walls between neighbors.
        k.Box("concrete", 0, y0 - .16f, 0, w, y0 + .02f, deep, White, "b");
        int rail = (int)(tint.Y * 100) % 3;
        if (rail == 0) k.Box(wall, 0, y0 + .02f, deep - .13f, w, y0 + 1.12f, deep, tint, "u");
        else
        {
            k.Box("steel", 0, y0 + 1.06f, deep - .07f, w, y0 + 1.12f, deep, Light, "");
            if (rail == 1) k.Box("steel", 0, y0 + .14f, deep - .05f, w, y0 + 1.0f, deep - .03f, new(.34f, .4f, .42f, 1), "u");
            else for (float x = .06f; x < w; x += k.Fine ? .115f : .46f) k.Box("steel", x - .011f, y0 + .02f, deep - .05f, x + .011f, y0 + 1.06f, deep - .028f, Light, "tu");
        }
        for (int i = 0; i <= n; i++) k.Box(wall, Max(0, i * step - .08f), y0, 0, Min(w, i * step + .08f), y1 - .16f, deep - .16f, tint, "btu");
        for (int i = 0; i < n; i++)
        {
            float a = i * step + .08f, b = (i + 1) * step - .08f, seed = r.NextSingle(), glass = a + .5f + r.NextSingle() * .8f, end = glass + 2.1f;
            k.Box(wall, a, y0 + .1f, -.5f, glass, y1 - .55f, 0, tint, "btu");
            k.Box(wall, end, y0 + .1f, -.5f, b, y1 - .55f, 0, tint, "btu");
            Window(k, glass, y0 + .1f, end, y1 - .55f, -.15f, 2, 9 + r.Next(6), seed, a, y0, step, y1 - y0 - .3f, Light, false);
            int extra = r.Next(6);
            if (extra < 4) k.Piece("exterior_aircon_unit", Matrix4x4.CreateTranslation(b - .1f, y0 + .36f, .26f));
            if (extra is 1 or 4 && k.Fine)
            {
                // Washing on a pole.
                k.Pipe("steel", new(a + .3f, y0 + 1.95f, .7f), new(b - .3f, y0 + 1.95f, .7f), .014f, Light, 4);
                for (float x = a + .5f; x < b - .8f; x += .34f + .3f * r.NextSingle())
                {
                    float width = .3f + .25f * r.NextSingle(), drop = .45f + .5f * r.NextSingle();
                    var cloth = Pales[r.Next(Pales.Length)] * (r.Next(3) == 0 ? .45f : 1);
                    k.Box("cloth", x, y0 + 1.96f - drop, .69f, x + width, y0 + 1.96f, .71f, cloth with { W = 1 }, "");
                    x += width;
                }
            }
            if (extra is 2) k.Piece("potted_plant_02", Matrix4x4.CreateTranslation(a + .5f, y0 + .03f, .55f));
        }
    }

    private static void Curtain(Kit k, Random r, float w, float y0, float y1)
    {
        int n = (int)Round(w / 1.5f);
        float step = w / n;
        // Coated glass hides the edge of the floor.
        k.Box("coated", 0, y0, -.5f, w, y0 + .85f, -.06f, new(.1f, .13f, .16f, 1), "btu");
        int pick = r.Next(4096);
        for (int i = 0; i < n; i += 4)
        {
            float a = i * step, b = Min(w, (i + 4) * step);
            var seed = new Random(pick + i).NextSingle();
            k.Pane(a, y0 + .85f, b, y1, -.08f, 8 + (int)(seed * 97) % 2 * 5, seed, a, y0, b - a, y1 - y0 - .4f);
        }
        k.Box("steel", 0, y0 + .8f, -.08f, w, y0 + .87f, .02f, Steel, "b");
        k.Box("steel", 0, y1 - .04f, -.08f, w, y1 + .03f, .02f, Steel, "b");
        for (int i = 0; i <= n; i++)
        {
            bool fin = i % 4 == 0;
            if (fin || k.Fine) k.Box("steel", i * step - .035f, y0, -.08f, i * step + .035f, y1, fin ? .24f : .05f, fin ? Light : Steel, "btu");
        }
    }

    // The upper part of a big store: ribs of metal around one enormous picture.
    private static void Screen(Kit k, Random r, float w, float y0, float top, string wall, Vector4 tint)
    {
        k.Box(wall, 0, y0, -.5f, w, top, -.12f, tint, "bu");
        float wide = Min(w - 1.2f, (top - y0 - 1.6f) * 1024 / 416), tall = wide * 416 / 1024, x0 = (w - wide) / 2, y = (y0 + top - tall) / 2;
        for (float x = .1f; x < w; x += k.Fine ? .32f : .96f) if (x < x0 - .2f || x > x0 + wide + .2f) k.Box("steel", x - .045f, y0, -.12f, x + .045f, top, .1f, Light, "btu");
            else
            {
                k.Box("steel", x - .045f, y0, -.12f, x + .045f, y - .25f, .1f, Light, "bu");
                k.Box("steel", x - .045f, y + tall + .25f, -.12f, x + .045f, top, .1f, Light, "bt");
            }
        k.Box("steel", x0 - .16f, y - .16f, -.12f, x0 + wide + .16f, y + tall + .16f, .16f, Dark, "b");
        int picture = r.Next(8);
        k.Picture(new(x0, y, .165f), new(x0 + wide, y, .165f), new(x0 + wide, y + tall, .165f), new(x0, y + tall, .165f), Vector3.UnitZ, Kit.Billboard(picture), 1.25f, r.NextSingle(), 1);
        for (int i = -1; i <= 1; i++) k.Lamp(new(w / 2 + i * wide * .33f, y + tall * .35f, 3.5f), Kit.Tone(picture + 1) * 150, 26);
    }

    private static void FireEscape(Kit k, Random r, float w, int floors, float storey)
    {
        float x0 = w * .5f - 2.4f + r.NextSingle(), x1 = x0 + 4.6f;
        if (x1 > w - .3f || x0 < .3f) return;
        for (int f = 1; f < floors; f++)
        {
            float y = Ground + (f - 1) * storey + .35f;
            for (float z = .06f; z < 1; z += k.Fine ? .1f : .3f) k.Box("steel", x0, y - .03f, z, x1, y, z + .05f, Dark, "b");
            foreach (float z in (float[])[.03f, 1]) k.Box("steel", x0, y - .1f, z, x1, y + .02f, z + .05f, Dark, "");
            foreach (float at in (float[])[.5f, 1]) k.Box("steel", x0, y + at, 1, x1, y + at + .04f, 1.04f, Dark, "");
            for (float x = x0; x <= x1 + .01f; x += k.Fine ? .23f : (x1 - x0) / 3) k.Box("steel", x - .012f, y, 1, x + .012f, y + 1, 1.03f, Dark, "tu");
            for (int s = 0; s < 2; s++) foreach (float z in (float[])[.05f, 1]) k.Box("steel", s == 0 ? x0 : x1 - .04f, y, z, s == 0 ? x0 + .04f : x1, y + 1, z + .04f, Dark, "tu");
            if (f + 1 >= floors) continue;
            // Steps to the next landing, by turns to the left and to the right.
            int n = k.Fine ? 11 : 4;
            for (int i = 0; i < n; i++)
            {
                float t = (i + .5f) / n, x = f % 2 == 0 ? x0 + .9f + 2.8f * t : x1 - .9f - 2.8f * t;
                k.Box("steel", x - .13f, y + storey * t, .4f, x + .13f, y + storey * t + .03f, .94f, Dark, "b");
            }
        }
    }

    private static void Entrance(Kit k, Random r, float x0, float x1, string wall, Vector4 tint, int floors)
    {
        k.Box(wall, x0, 0, -.5f, x0 + .25f, Ground, 0, tint, "bu");
        k.Box(wall, x1 - .2f, 0, -.5f, x1, Ground, 0, tint, "bu");
        k.Box(wall, x0 + .25f, 2.6f, -.5f, x1 - .2f, Ground, 0, tint, "blr");
        k.Box("granite", x0 + .25f, 0, -.5f, x1 - .2f, .12f, .25f, White, "bu");
        Window(k, x0 + .25f, .12f, x1 - .2f, 2.6f, -.35f, 2, 14, r.NextSingle(), x0 - 1, 0, 4.4f, 2.8f, Light, false);
        // The directory of the house.
        for (int f = 1; f < Math.Min(floors, 6); f++)
        {
            float y = 1.05f + f * .26f;
            k.Picture(new(x1 - .19f, y, .012f), new(x1 + .95f, y, .012f), new(x1 + .95f, y + .19f, .012f), new(x1 - .19f, y + .19f, .012f), Vector3.UnitZ, Kit.Board(r.Next(40)), .9f, r.NextSingle());
        }
        k.Box("lamp", x0 + .5f, 2.5f, -.3f, x1 - .45f, 2.55f, -.1f, new(1, .95f, .86f, 1), "b");
    }

    /// <summary>A shop on the ground floor: glass before a real room, a door, a board above it and what stands on the pavement.</summary>
    private static void Shop(Kit k, Random r, float x0, float x1, float high, string wall, Vector4 tint, bool modern)
    {
        int pick = r.Next(40), kind = r.Next(modern ? 8 : 6), room = r.Next(8);
        float seed = r.NextSingle(), w = x1 - x0, pillar = .32f, board = Min(.86f, (w - .7f) / 6.4f), head = high - .35f - board, z = -.42f;
        bool big = high > Ground + 1;
        k.Box(wall, x0, 0, -.5f, x0 + pillar, high, 0, tint, "bu");
        k.Box(wall, x1 - pillar, 0, -.5f, x1, high, 0, tint, "bu");
        k.Box(wall, x0 + pillar, head, -.5f, x1 - pillar, high, -.02f, tint, "blr");
        // Plinth and threshold.
        k.Box("granite", x0 + pillar, 0, -.5f, x1 - pillar, .16f, -.05f, new(.5f, .5f, .5f, 1), "bu");
        float wide = board * 6.4f, at = (x0 + x1 - wide) / 2;
        k.Box("steel", x0 + .06f, head + .06f, -.02f, x1 - .06f, head + board + .2f, .26f, kind % 2 == 0 ? Dark : Steel, "b");
        k.Picture(new(at, head + .13f, .265f), new(at + wide, head + .13f, .265f), new(at + wide, head + .13f + board, .265f), new(at, head + .13f + board, .265f), Vector3.UnitZ, Kit.Board(pick), 1.25f, seed);
        float a = x0 + pillar, b = x1 - pillar;
        if (kind == 7 && !big)
        {
            // Closed for the evening.
            k.Box("shutter", a, .16f, -.5f, b, head, z + .06f, Pales[r.Next(Pales.Length)] with { W = 1 }, "btulr");
            k.Box("steel", a, head - .3f, -.5f, b, head, z + .22f, Light, "bt");
            k.Picture(new(a + .5f, 1.1f, z + .07f), new(a + 1.1f, 1.1f, z + .07f), new(a + 1.1f, 1.9f, z + .07f), new(a + .5f, 1.9f, z + .07f), Vector3.UnitZ, Kit.Poster(pick), .5f, seed, 2);
        }
        else
        {
            // Rooms of shops are deeper than wide, and the glass shows them in one piece.
            int leaves = Math.Max(2, (int)Round((b - a) / 1.35f));
            float step = (b - a) / leaves;
            int door = r.Next(leaves);
            // A big store is several departments side by side.
            int parts = Math.Max(1, (int)Round(w / 7.5f));
            float part = w / parts;
            bool tall = head > 4.4f;
            int[] stores = [2, 3, 0, 7];
            if (tall)
            {
                k.Box("steel", a, 2.95f, -.5f, b, 3.3f, z + .1f, Dark, "bt");
                k.Box("steel", a, 3.08f, z + .1f, b, 3.17f, z + .13f, Light, "bt");
            }
            for (int i = 0; i < leaves; i++)
            {
                float left = a + i * step;
                int bay = Math.Min(parts - 1, (int)((left + step / 2 - x0) / part));
                float start = x0 + bay * part;
                // Two sales floors with a slab between them where the glass is high enough.
                float lid = tall ? 3.05f : Min(head + .3f, 3.6f);
                Window(k, left, .16f, left + step, Min(head, 2.55f), z, 1, tall ? stores[(room + bay) % 3] : room, seed + 2, start, 0, part, lid, Dark, false);
                if (tall)
                {
                    int above = stores[(room + bay * 2 + 1) % 4];
                    Window(k, left, 2.55f, left + step, 2.95f, z, 1, stores[(room + bay) % 3], seed + 2, start, 0, part, lid, Dark, false);
                    Window(k, left, 3.3f, left + step, head, z, 1, above, seed + 2, start, 3.3f, part, Min(head - 3.3f + .2f, 3.4f), Dark, false);
                }
                else if (head > 2.9f) Window(k, left, 2.55f, left + step, head, z, 1, room, seed + 2, start, 0, part, lid, Dark, false);
                if (i == door)
                {
                    k.Pipe("duct", new(left + step - .16f, .85f, z + .11f), new(left + step - .16f, 1.45f, z + .11f), .018f, Light);
                    k.Box("steel", left, 2.5f, z, left + step, 2.6f, z + .12f, Light, "b");
                }
                else if (r.Next(3) == 0)
                {
                    float p = left + .2f, wideP = Min(step - .4f, .72f), y = .75f + .5f * r.NextSingle();
                    k.Picture(new(p, y, z + .02f), new(p + wideP, y, z + .02f), new(p + wideP, y + wideP * 4 / 3, z + .02f), new(p, y + wideP * 4 / 3, z + .02f), Vector3.UnitZ, Kit.Poster(r.Next(14)), .7f, seed, 2);
                }
            }
            var glow = tall ? new Vector3(1, .9f, .76f) : room switch { 1 or 6 => new Vector3(1, .6f, .27f), 5 => new(1, .55f, .3f), 2 or 7 => new(.85f, .95f, 1), _ => new Vector3(1, .82f, .6f) };
            for (float x = x0 + 2; x < x1 - 1; x += 4.5f) k.Lamp(new(x, 2.3f, 1.7f), glow * (big ? 34 : 30), big ? 13 : 10);
        }
        if (kind is 1 or 4)
        {
            // An awning with a striped edge.
            var cloth = kind == 1 ? new Vector4(.42f, .05f, .05f, 1) : new Vector4(.05f, .16f, .12f, 1);
            int n = k.Fine ? 6 : 2;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                k.Box("cloth", x0 + .15f, head - .04f - .5f * (t + 1f / n), 1.15f * t, x1 - .15f, head + .02f - .5f * t, 1.15f * (t + 1f / n) + .01f, cloth, "b");
            }
            if (k.Fine) for (float x = x0 + .15f; x < x1 - .2f; x += .3f) k.Box("cloth", x, head - .72f, 1.13f, Min(x + .29f, x1 - .15f), head - .42f, 1.15f, (int)(x * 3.334f) % 2 == 0 ? cloth : new(.8f, .76f, .68f, 1), "");
        }
        else if (kind == 2 && k.Fine && !big)
        {
            // Short curtains over the door of a place to eat.
            float from = a + .3f, until = Min(b, from + 2.8f);
            k.Pipe("steel", new(from - .1f, 2.42f, z + .2f), new(until + .1f, 2.42f, z + .2f), .016f, Dark, 4);
            for (float x = from; x < until - .3f; x += .5f) k.Box("cloth", x, 1.72f, z + .19f, x + .47f, 2.42f, z + .21f, new(.02f, .03f, .085f, 1), "");
        }
        // Things on the pavement, close to the wall.
        float Along() => x0 + .7f + r.NextSingle() * Max(.1f, w - 1.4f);
        for (int i = 0; i < 2; i++)
        {
            int thing = r.Next(9);
            float x = Along(), turn = r.NextSingle();
            string? name = thing switch { 0 => "standing_chalkboard_01", 1 => "potted_plant_01", 2 => "potted_plant_02", 3 => "plastic_crate_02", 4 => "cardboard_box_01", 5 => "trashbag", 6 => "bar_chair_round_01", _ => null };
            if (name == null) continue;
            k.Piece(name, Matrix4x4.CreateRotationY((turn - .5f) * (thing == 0 ? 1.1f : 5)) * Matrix4x4.CreateTranslation(x, 0, .42f));
            if (thing is 3) k.Piece(name, Matrix4x4.CreateRotationY(turn * .5f) * Matrix4x4.CreateTranslation(x + .02f, .26f, .42f));
            if (thing is 5) k.Piece(name, Matrix4x4.CreateRotationY(turn * 9) * Matrix4x4.CreateTranslation(x + .5f, 0, .36f));
        }
        if (r.Next(4) == 0) k.Piece("security_camera_01", Matrix4x4.CreateTranslation(x1 - .16f, head - .3f, .3f));
    }
}
