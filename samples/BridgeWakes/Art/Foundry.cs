// Model source compiled with the sample. Build indexed surfaces once and move their pivots at draw time.
global using static MantisProject.Foundry;
namespace MantisProject;

internal static class Foundry
{
    public enum Finish { Chitin, Compound, Alloy, Steel, Rubber, Enamel, Lacquer, Plate, Hide, Road, Amber, Ice, Red, Teal, Asphalt, Rooms, Cladding, Brushed, Furnace, Gas, Sign, Paint, Tread, Plasma, Pink, Facade, Stone, Jade, Lantern, Lilac }
    public static readonly Vector3 Gun = new(.053f, .074f, .093f), Dark = new(.012f, .016f, .023f),
        Edge = new(.49f, .61f, .68f), Brass = new(.94f, .405f, .062f), Fire = new(.91f, .067f, .011f),
        Ivory = new(.83f, .826f, .72f), Blue = new(.061f, .274f, .341f);
    public static Vector3 Unit(Vector3 a) => Vector3.Normalize(a);
    public static Matrix4x4 Span(Vector3 a, Vector3 b, float width, float depth)
    {
        var d = b - a;
        var u = Unit(Vector3.Cross(Abs(d.Z) < d.Length() * .96f ? Z : X, d));
        var v = Unit(Vector3.Cross(d, u)) * depth;
        return new(d.X, d.Y, d.Z, 0, u.X * width, u.Y * width, u.Z * width, 0,
            v.X, v.Y, v.Z, 0,
            a.X, a.Y, a.Z, 1);
    }
    public static Vector3 Mirror(Vector3 p, int side) => p with { Z = side * p.Z };
    public static readonly int[] Sides = [-1, 1];

    public static Mesh Coat(Vertex[] v, uint[] ids, Finish f, Dictionary<string, SurfaceMaps> maps)
    {
        PbrMaterial P(float metal, float roughness, Vector3 glow = default, float normal = 1) =>
            new(Vector4.One, metal, roughness, glow, normal);
        var look = f switch
        {
            Finish.Steel => P(.91f, .287f),
            Finish.Paint => P(.31f,.35f),
            Finish.Tread => P(.03f,.52f),
            Finish.Rubber => P(.04f, .59f),
            Finish.Enamel => P(.27f, .26f),
            Finish.Lacquer => P(.7f, .243f),
            Finish.Brushed => P(1, .93f, normal: .4f),
            Finish.Plate => P(.83f, .85f, normal: .51f),
            Finish.Hide => P(.05f, .79f, normal: .6f),
            Finish.Road => P(0, .89f, normal: .22f),
            Finish.Amber => P(.04f, .29f, V(7.5f, 1.41f, .062f)),
            Finish.Ice => P(.04f, .24f, V(4.1f, 8.6f, 11.2f)),
            Finish.Red => P(.04f, .24f, V(9, .038f, .009f)),
            Finish.Plasma => P(.05f, .18f, V(.046f, 4.42f, 6.45f)),
            Finish.Pink => P(.06f, .21f, V(6.18f, .014f, .72f)),
            Finish.Teal => P(.07f, .32f, V(.035f, 1.22f, 1.65f)),
            Finish.Jade => P(.09f,.28f,V(.014f, 2.06f,1.01f)),
            Finish.Lantern => P(.07f,.34f,V(3.92f,.765f,.12f)),
            Finish.Lilac => P(.12f,.29f,V(1.023f,.405f,3.93f)),
            Finish.Asphalt => P(.13f, .36f),
            _ => P(.73f, .36f)
        };
        var map = f switch { Finish.Brushed => "brushed", Finish.Plate => "plate", Finish.Hide => "leather", Finish.Road => "cliff", _ => null };
        return new(v, ids)
        {
            Material = look,
            Maps = map == null ? null : maps[map] with { DoubleSided = true },
            Uv1 = map == null ? null : Array.ConvertAll(v, static a => a.UV)
        };
    }
}

internal sealed class Model(bool districts = false)
{
    private sealed class Part(Finish finish)
    {
        public readonly Finish Finish = finish;
        public readonly List<Vertex> Points = [];
        public readonly List<uint> Faces = [];
    }
    // Finish, block and bank in one number. An ahead-of-time web build interprets dictionaries with tuples as keys.
    private readonly Dictionary<long, Part> parts = [];
    private long last = -1;
    private Part? open;
    private Part Group(Finish f, Vector3 position)
    {
        // Group whole primitives, never cut or quantize them. The renderer
        // culls by their actual bounds, even for a span crossing a boundary.
        int block=0, bank=0;
        if (districts)
        {
            bool dense = f is Finish.Alloy or Finish.Steel or Finish.Plate or Finish.Enamel or Finish.Stone or Finish.Lantern;
            block = (int)Floor(position.X / (dense ? 320 : 960));
            bank = dense ? Sign(position.Z) : 0;
        }
        // Most primitives continue the group of the one before.
        long key = (long)f << 40 | (long)(uint)block << 8 | (uint)(bank + 1);
        if (key == last) return open!;
        if (!parts.TryGetValue(key, out open)) parts.Add(key, open = new(f));
        last = key;
        return open;
    }
    public Mesh[] Build(Dictionary<string, SurfaceMaps> maps, Func<Finish, Mesh, Mesh>? dress = null) => [.. Meshes(maps, dress)];
    /// <summary>The meshes one at a time, each built when it is asked for.</summary>
    public IEnumerable<Mesh> Meshes(Dictionary<string, SurfaceMaps> maps, Func<Finish, Mesh, Mesh>? dress = null) =>
        (districts ? parts.Values.OrderBy(part=>part.Finish).AsEnumerable() : parts.Values).Select(part =>
        {
            var mesh = Coat(part.Points.ToArray(), part.Faces.ToArray(), part.Finish, maps);
            return dress?.Invoke(part.Finish, mesh) ?? mesh;
        });

    public void Quad(Finish f, Vector3 color, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float tile = 1)
    {
        var part = Group(f, a);
        uint i = (uint)part.Points.Count;
        Vector3 n = Unit(Vector3.Cross(b - a, d - a));
        float u = (b - a).Length() / tile, v = (d - a).Length() / tile;
        var tint = new Vector4(color, 1);
        part.Points.Add(new(a, n, tint, new(0, 0)));
        part.Points.Add(new(b, n, tint, new(u, 0)));
        part.Points.Add(new(c, n, tint, new(u, v)));
        part.Points.Add(new(d, n, tint, new(0, v)));
        part.Faces.AddRange([i, i + 1, i + 2, i, i + 2, i + 3]);
    }

    public void Triangle(Finish f,Vector3 tint,Vector3 a,Vector3 b,Vector3 c)
    {
        var part=Group(f,a);
        uint k=(uint)part.Points.Count;
        var normal=Unit(Vector3.Cross(b-a,c-a));
        foreach(var point in new[]{a,b,c})
            part.Points.Add(new(point,normal,new(tint,1),new(point.X,point.Z)));
        part.Faces.AddRange([k,k+1,k+2]);
    }

    // Normalized UVs are independent of the physical aspect ratio of a sign.
    public void Panel(Finish f, Vector3 color, Vector3 center, Vector3 across, Vector3 up, float start = 0, float span = 1, float top = 0, float height = 1)
    {
        var p = Group(f, center);
        uint k = (uint)p.Points.Count;
        Vector3 n = Unit(Vector3.Cross(across, -up));
        void Corner(float u, float v) => p.Points.Add(new(center+(u-.5f)*across+(.5f-v)*up,n,new(color,1),new(start+span*u,top+height*v)));
        Corner(0,0); Corner(1,0); Corner(1,1); Corner(0,1);
        p.Faces.AddRange([k,k+1,k+2,k,k+2,k+3]);
    }

    public void Box(Finish f, Vector3 color, Vector3 center, Vector3 size) =>
        Beam(f, color, center - X * size.X * .5f, center + X * size.X * .5f, size.Y, size.Z);
    public void Beam(Finish f, Vector3 color, Vector3 a, Vector3 b, float h, float w)
    {
        var m = Span(a, b, h, w);
        Vector3 y = Vector3.TransformNormal(Y, m) * .5f, z = Vector3.TransformNormal(Z, m) * .5f;
        Quad(f, color, a + y - z, b + y - z, b - y - z, a - y - z);
        Quad(f, color, a - y + z, b - y + z, b + y + z, a + y + z);
        Quad(f, color, a + y + z, b + y + z, b + y - z, a + y - z);
        Quad(f, color, a - y - z, b - y - z, b - y + z, a - y + z);
        Quad(f, color, a - y + z, a + y + z, a + y - z, a - y - z);
        Quad(f, color, b - y - z, b + y - z, b + y + z, b - y + z);
    }

    // The profile plane is perpendicular to the spine. Each ring may vary in height,
    // breadth and center so the bike's fairing, limbs and blades share the same tooling.
    public void Loft(Finish f, Vector3 color, Vector3 up, int count,
        params (Vector3 center, float height, float breadth)[] sections)
    {
        var axis = Unit(sections[^1].center - sections[0].center);
        var v = Unit(Vector3.Cross(axis, up));
        var u = Vector3.Cross(v, axis);
        Vector3 Point(int j, float angle)
        {
            var q = sections[j];
            return q.center + q.height * Cos(angle) * u + q.breadth * Sin(angle) * v;
        }
        var part = Group(f, sections[0].center);
        for (int j = 0; j < sections.Length; j++)
            for (int i = 0; i <= count; i++)
            {
                float a = Tau * i / count;
                var across = Point(j, a + .001f) - Point(j, a - .001f);
                var along = Point(Math.Min(j + 1, sections.Length - 1), a) - Point(Math.Max(0, j - 1), a);
                var n = Unit(Vector3.Cross(across, along));
                uint k = (uint)part.Points.Count, next = k + (uint)count + 1;
                part.Points.Add(new(Point(j, a), n, new(color, 1), new(i * 1f / count, (sections[j].center - sections[0].center).Length() * 2)));
                if (j + 1 < sections.Length && i < count) part.Faces.AddRange([k, k + 1, next, k + 1, next + 1, next]);
            }
        foreach (int side in Sides)
        {
            int j = side < 0 ? 0 : sections.Length - 1;
            uint k = (uint)part.Points.Count;
            var n = axis * side;
            for (int i = 0; i < count; i++)
                part.Points.Add(new(Point(j, side * Tau * i / count), n, new(color, 1), new(Cos(Tau * i / count), Sin(Tau * i / count))));
            for (uint i = 1; i < count - 1; i++) part.Faces.AddRange([k, k + i, k + i + 1]);
        }
    }
    public void Tube(Finish f, Vector3 color, Vector3 a, Vector3 b, float radius, int n = 10) =>
        Loft(f, color, Abs(Unit(b - a).Y) > .9f ? X : Y, n, (a, radius, radius), (b, radius, radius));

    // Turn the section planes with a bending spine. Width follows the projected
    // cross axis (the handlebar for a glove), depth wraps around the grip.
    public void BentLoft(Finish finish, Vector3 color, Vector3 across, int sides,
        params (Vector3 Center, float Width, float Depth, float Shade)[] sections)
    {
        var part = Group(finish, sections[0].Center);
        uint first = (uint)part.Points.Count;
        int lastRow = sections.Length - 1;
        var points = new Vector3[sections.Length, sides];
        for (int j = 0; j <= lastRow; j++)
        {
            var section = sections[j];
            var way = Unit(sections[Math.Min(j + 1, lastRow)].Center - sections[Math.Max(0, j - 1)].Center);
            var depth = Unit(Vector3.Cross(way, across));
            var wide = Vector3.Cross(depth, way);
            for (int i = 0; i < sides; i++)
            {
                var (sin, cos) = SinCos(Tau * i / sides);
                points[j, i] = section.Center + wide * (section.Width * cos) + depth * (section.Depth * sin);
            }
        }
        float length = 0;
        for (int j = 0; j <= lastRow; j++)
        {
            if (j > 0) length += Vector3.Distance(sections[j - 1].Center, sections[j].Center);
            for (int i = 0; i <= sides; i++)
            {
                int col = i % sides;
                var around = points[j, (col + 1) % sides] - points[j, (col + sides - 1) % sides];
                var along = points[Math.Min(j + 1, lastRow), col] - points[Math.Max(0, j - 1), col];
                var normal = Unit(Vector3.Cross(around, along));
                float u = Tau * sections[0].Width * i / sides;
                part.Points.Add(new(points[j, col], normal, new(color * sections[j].Shade, 1), new Vector2(u, length) * 5));
                if (i == sides || j == lastRow) continue;
                uint a = first + (uint)(j * (sides + 1) + i), b = a + (uint)sides + 1;
                part.Faces.AddRange([a, a + 1, b, b, a + 1, b + 1]);
            }
        }
    }
    public void Oval(Finish f, Vector3 color, Vector3 p, Vector3 size, int n = 20)
    {
        int rows = Math.Max(n / 2, 6);
        var curve = new (Vector3, float, float)[rows + 1];
        for (int i = 0; i <= rows; i++)
        {
            float a = (2f * i / rows - 1) * 1.535f;
            curve[i] = (p + X * (size.X * Sin(a)), size.Y * Cos(a), size.Z * Cos(a));
        }
        Loft(f, color, Y, n, curve);
    }
    // An uncapped conical strip. Reversing the sections turns the normal inward for a bore.
    public void Sleeve(Finish f, Vector3 color, Vector3 origin, Vector3 axis, float x0, float r0,
        float x1, float r1, float v0 = 0, float v1 = 1, int sides = 64)
    {
        var part = Group(f, origin);
        var across = Unit(Vector3.Cross(axis, Y));
        var up = Vector3.Cross(across, axis);
        for (int i = 0; i <= sides; i++)
        {
            float u = (float)i / sides;
            var d = Cos(Tau * u) * up + Sin(Tau * u) * across;
            var n = Unit((x1 - x0) * d - (r1 - r0) * axis);
            uint k = (uint)part.Points.Count;
            part.Points.Add(new(origin + axis * x0 + d * r0, n, new(color, 1), new(u, v0)));
            part.Points.Add(new(origin + axis * x1 + d * r1, n, new(color, 1), new(u, v1)));
            if (i < sides) part.Faces.AddRange([k, k + 2, k + 1, k + 2, k + 3, k + 1]);
        }
    }
    // A lathed annulus around the axle, including open arcs for fenders.
    public void Ring(Finish f, Vector3 color, Vector3 p, float r, float radial, float axial,
        int count = 48, int sides = 8, float start = 0, float arc = Tau)
    {
        var part = Group(f, p);
        for (int i = 0; i <= count; i++)
            for (int j = 0; j <= sides; j++)
            {
                float a = start + arc * i / count, b = Tau * j / sides;
                Vector3 d = V(Cos(a), Sin(a), 0);
                var normal = Unit(d * Cos(b) * axial + Z * Sin(b) * radial);
                uint k = (uint)part.Points.Count, next = k + (uint)sides + 1;
                part.Points.Add(new(p + d * (r + radial * Cos(b)) + Z * axial * Sin(b), normal, new(color, 1), new((float)i / count, (float)j / sides)));
                if (i < count && j < sides) part.Faces.AddRange([k, next, k + 1, next, next + 1, k + 1]);
            }
    }
}

// Each pivot owns one changing transform shared by every surface on that part.
internal sealed class Rig(string name, Func<Mesh[]> build, int count = 1)
{
    private readonly DynamicInstances instances = new(count);
    private Mesh[]? meshes;
    public Rig(string name, Mesh[] meshes, int count = 1) : this(name, () => meshes, count) => Build();
    public Mesh[] Meshes => meshes ??= build();
    /// <summary>Build the meshes before they are drawn. False when they were there already.</summary>
    public bool Build()
    {
        if (meshes != null) return false;
        meshes = build();
        return true;
    }
    public void Put(Matrix4x4 pose, int i = 0) => instances[i] = new(pose, Vector4.One);
    public void Put(Matrix4x4 pose, Vector4 color, int i = 0) => instances[i] = new(pose, color);
    public void Draw(Scene scene, RenderPass pass = RenderPass.Both)
    {
        foreach (var mesh in Meshes) scene.Batches.Add(instances.Bind(mesh, pass) with { Id = name });
    }
}
