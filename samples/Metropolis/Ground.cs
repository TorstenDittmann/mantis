using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Builds roads, pavements, kerbs, markings and the bridge as one mesh. The vertex color's red names the kind of ground.</summary>
internal sealed class Ground
{
    public const int Asphalt = 0, Paving = 1, Kerb = 2, Paint = 3, Tactile = 4, Concrete = 5;
    private readonly List<Vertex> _vertices = [];
    private readonly List<uint> _indices = [];

    public Mesh Mesh(ShaderMaterial shading) => new([.. _vertices], [.. _indices]) { Shading = shading };

    /// <summary>A flat or upright face. The corners run counterclockwise as seen from outside.</summary>
    public void Face(int kind, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float wetA = 0, float wetB = 0, float wetC = 0, float wetD = 0)
    {
        uint k = (uint)_vertices.Count;
        var normal = Vector3.Normalize(Vector3.Cross(b - a, c - a));
        void Add(Vector3 p, float wet) => _vertices.Add(new(p, normal, new(kind, wet, 0, 1), new(p.X, p.Z)));
        Add(a, wetA);
        Add(b, wetB);
        Add(c, wetC);
        Add(d, wetD);
        _indices.AddRange([k, k + 1, k + 2, k, k + 2, k + 3]);
    }

    public void Flat(int kind, float x0, float z0, float x1, float z1, float y) => Face(kind, new(x0, y, z1), new(x1, y, z1), new(x1, y, z0), new(x0, y, z0));

    /// <summary>A band from one point to another.</summary>
    public void Strip(int kind, Vector3 from, Vector3 to, float width)
    {
        var way = Vector3.Normalize(to - from);
        var side = new Vector3(-way.Z, 0, way.X) * (width / 2);
        Face(kind, from - side, from + side, to + side, to - side);
    }

    public void Box(int kind, Vector3 min, Vector3 max)
    {
        Vector3 a = min, b = max;
        Face(kind, new(a.X, b.Y, b.Z), new(b.X, b.Y, b.Z), new(b.X, b.Y, a.Z), new(a.X, b.Y, a.Z));
        Face(kind, new(a.X, a.Y, a.Z), new(b.X, a.Y, a.Z), new(b.X, a.Y, b.Z), new(a.X, a.Y, b.Z));
        Face(kind, new(a.X, a.Y, b.Z), new(b.X, a.Y, b.Z), new(b.X, b.Y, b.Z), new(a.X, b.Y, b.Z));
        Face(kind, new(b.X, a.Y, a.Z), new(a.X, a.Y, a.Z), new(a.X, b.Y, a.Z), new(b.X, b.Y, a.Z));
        Face(kind, new(b.X, a.Y, b.Z), new(b.X, a.Y, a.Z), new(b.X, b.Y, a.Z), new(b.X, b.Y, b.Z));
        Face(kind, new(a.X, a.Y, a.Z), new(a.X, a.Y, b.Z), new(a.X, b.Y, b.Z), new(a.X, b.Y, a.Z));
    }

    /// <summary>A pavement with a kerb stone around it. Corners are bent unless they are marked square: north-west, north-east, south-east, south-west.</summary>
    public void Pavement(float x0, float z0, float x1, float z1, float y, float radius, params ReadOnlySpan<bool> square)
    {
        const int steps = 7;
        var outline = new List<Vector2>();
        Vector2[] corners = [new(x0, z0), new(x1, z0), new(x1, z1), new(x0, z1)], inward = [new(1, 1), new(-1, 1), new(-1, -1), new(1, -1)];
        for (int c = 0; c < 4; c++)
        {
            if (c < square.Length && square[c])
            {
                outline.Add(corners[c]);
                continue;
            }
            var center = corners[c] + inward[c] * radius;
            for (int i = 0; i <= steps; i++)
            {
                float a = MathF.PI + c * MathF.PI / 2 + i * MathF.PI / 2 / steps;
                outline.Add(center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * radius);
            }
        }
        var middle = new Vector2((x0 + x1) / 2, (z0 + z1) / 2);
        const float stone = .22f;
        int n = outline.Count;
        var inner = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            Vector2 before = Vector2.Normalize(outline[i] - outline[(i + n - 1) % n]), after = Vector2.Normalize(outline[(i + 1) % n] - outline[i]);
            var bisector = Vector2.Normalize(new Vector2(-before.Y, before.X) + new Vector2(-after.Y, after.X));
            inner[i] = outline[i] + bisector * (stone / MathF.Max(.5f, Vector2.Dot(bisector, new(-after.Y, after.X))));
        }
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            Vector3 a = new(outline[i].X, y, outline[i].Y), b = new(outline[j].X, y, outline[j].Y), p = new(inner[i].X, y, inner[i].Y), q = new(inner[j].X, y, inner[j].Y);
            Face(Kerb, a, p, q, b);
            Face(Kerb, b, b with { Y = -.1f }, a with { Y = -.1f }, a);
            uint k = (uint)_vertices.Count;
            foreach (var v in (Vector3[])[new(middle.X, y, middle.Y), q, p]) _vertices.Add(new(v, Vector3.UnitY, new(Paving, 0, 0, 1), default));
            _indices.AddRange([k, k + 1, k + 2]);
        }
    }

    /// <summary>All of the town at street level.</summary>
    public static Ground Streets()
    {
        var g = new Ground();
        // The roadway as a net whose lines follow the kerbs, where the water stands.
        var xs = Lines(Town.West, Town.East);
        var zs = Lines(Town.North, Town.South);
        for (int i = 1; i < xs.Count; i++)
            for (int j = 1; j < zs.Count; j++)
            {
                var (x0, wx0) = xs[i - 1];
                var (x1, wx1) = xs[i];
                var (z0, wz0) = zs[j - 1];
                var (z1, wz1) = zs[j];
                g.Face(Asphalt, new(x0, 0, z1), new(x1, 0, z1), new(x1, 0, z0), new(x0, 0, z0), MathF.Max(wx0, wz1), MathF.Max(wx1, wz1), MathF.Max(wx1, wz0), MathF.Max(wx0, wz0));
            }
        for (int x = Town.West; x < Town.East; x++)
            for (int z = Town.North; z < Town.South; z++)
            {
                var (x0, z0, x1, z1) = Town.Land(x, z);
                bool west = x == -1 && z == 0, east = x == 0 && z == 0;
                g.Pavement(west || !east ? x0 : -.01f, z0, west ? .01f : x1, z1, Town.KerbHeight, Town.Notch, east, west, west, east);
                // Raised yellow paving leads people without sight along the way.
                const float line = 2.6f;
                foreach (float at in (float[])[z0 + line, z1 - line]) g.Strip(Tactile, new(west || !east ? x0 + 3 : 0, Town.KerbHeight + .006f, at), new(west ? 0 : x1 - 3, Town.KerbHeight + .006f, at), .3f);
                if (!east) g.Strip(Tactile, new(x0 + line, Town.KerbHeight + .006f, z0 + 3), new(x0 + line, Town.KerbHeight + .006f, z1 - 3), .3f);
                if (!west) g.Strip(Tactile, new(x1 - line, Town.KerbHeight + .006f, z0 + 3), new(x1 - line, Town.KerbHeight + .006f, z1 - 3), .3f);
            }
        float left = Town.West * Town.Pitch - Town.Street / 2, right = Town.East * Town.Pitch + Town.Street / 2;
        g.Pavement(left - 200, Town.Quay, Town.RampX - 4.6f, Town.Quay + Town.Pavement, Town.KerbHeight, Town.Notch, true, true, false, true);
        g.Pavement(Town.RampX + 4.6f, Town.Quay, right + 200, Town.Quay + Town.Pavement, Town.KerbHeight, Town.Notch, true, true, true, false);
        // The quay wall, down to the water.
        g.Face(Concrete, new(left - 200, Town.KerbHeight, Town.Quay), new(right + 200, Town.KerbHeight, Town.Quay), new(right + 200, -3, Town.Quay), new(left - 200, -3, Town.Quay));

        const float y = .012f;
        foreach (int id in Town.Roads)
        {
            var lane = Town.Map.Lanes[id];
            Vector3 way = lane.Direction(0), side = new Vector3(way.Z, 0, -way.X) * (Town.LaneWidth / 2);
            var up = new Vector3(0, y, 0);
            g.Strip(Paint, lane.At(lane.StopLine + .1f) + up - side, lane.At(lane.StopLine + .1f) + up + side, .4f);
            bool inner = MathF.Abs(MathF.Abs(way.X != 0 ? Rest(lane.At(0).Z) : Rest(lane.At(0).X)) - Town.LaneWidth / 2) < .1f;
            // Dashes between lanes of one direction, and a double line in the middle of the road.
            if (inner)
            {
                for (float at = 3; at < lane.StopLine - 3; at += 6) g.Strip(Paint, lane.At(at) - side + up, lane.At(at + 3) - side + up, .14f);
                g.Strip(Paint, lane.At(0) + side * .92f + up, lane.At(lane.StopLine) + side * .92f + up, .13f);
            }
        }
        foreach (var crossing in Town.Map.Crossings)
        {
            Vector3 axis = new(crossing.Axis.X, 0, crossing.Axis.Y), right2 = new(-axis.Z, 0, axis.X);
            bool diagonal = axis.X * axis.Z != 0;
            for (float at = diagonal ? 2.6f : .5f; at < crossing.Length - (diagonal ? 2.2f : .2f); at += .9f)
            {
                // The second diagonal gives way where both cross.
                if (diagonal && axis.X < 0 && MathF.Abs(at + .2f - crossing.Length / 2) < crossing.Width / 2 + .3f) continue;
                var c = crossing.From + axis * (at + .22f);
                c.Y = y;
                g.Strip(Paint, c - right2 * (crossing.Width / 2), c + right2 * (crossing.Width / 2), .45f);
            }
        }
        return g;

        static float Rest(float v) => v - MathF.Round(v / Town.Pitch) * Town.Pitch;
        static List<(float At, float Wet)> Lines(int from, int to)
        {
            var lines = new List<(float, float)> { (from * Town.Pitch - 200, 0) };
            for (int i = from; i <= to; i++)
                foreach (var (d, wet) in ((float, float)[])[(-Town.Street / 2, 1), (-Town.Street / 2 + 1.1f, 0), (0, .15f), (Town.Street / 2 - 1.1f, 0), (Town.Street / 2, 1)]) lines.Add((i * Town.Pitch + d, wet));
            lines.Add((to * Town.Pitch + 200, 0));
            if (from == Town.North) lines.Insert(1, (Town.Quay, 0));
            return [.. lines.Where(l => l.Item1 >= Town.Quay)];
        }
    }

    /// <summary>The road over the bay, and the ramp up to it.</summary>
    public static Ground Bridge()
    {
        var g = new Ground();
        const float y = Town.Deck, paint = y + .012f;
        foreach (var (from, to, left) in Spans()) g.Flat(Asphalt, left + .3f, to, Town.Highway + 8.7f, from, y);
        for (float z = Town.Quay - 14; z > Town.DeckNorth; z -= 12)
            foreach (float x in (float[])[-4.5f, 4.5f]) g.Strip(Paint, new(Town.Highway + x, paint, z), new(Town.Highway + x, paint, z - 5), .16f);
        g.Strip(Paint, new(Town.Highway + 8.3f, paint, Town.Quay - 12), new(Town.Highway + 8.3f, paint, Town.DeckNorth), .18f);
        foreach (float x in (float[])[-.16f, .16f]) g.Strip(Paint, new(Town.Highway + x, paint, Town.Quay - 12), new(Town.Highway + x, paint, Town.DeckNorth), .13f);
        // The edge line opens where the ramp joins and becomes a row of short blocks at the lay-by.
        const float edge = Town.Highway - 8.3f;
        g.Strip(Paint, new(edge, paint, Town.Quay - 12), new(edge, paint, Town.RampTop), .18f);
        g.Strip(Paint, new(edge, paint, Town.Merge - 4), new(edge, paint, Bay0 + 2), .18f);
        g.Strip(Paint, new(edge, paint, Bay1 - 2), new(edge, paint, Town.DeckNorth), .18f);
        foreach (var (from, to) in ((float, float)[])[(Town.RampTop - 2, Town.Merge), (Bay0, Bay1)])
            for (float z = from; z > to; z -= 3) g.Strip(Paint, new(edge, paint, z), new(edge, paint, z - 1.4f), .3f);
        g.Strip(Paint, new(Wide + .75f, paint, Town.RampTop), new(Wide + .75f, paint, Town.Merge + 4), .18f);
        g.Strip(Paint, new(Wide + .75f, paint, Bay0 - 2), new(Wide + .75f, paint, Bay1 + 2), .18f);
        // The ramp follows its curve in short pieces.
        const float step = 2.5f;
        for (float z = Town.Quay; z > Town.RampTop; z -= step)
        {
            float end = MathF.Max(z - step, Town.RampTop), a = Town.RampHeight(z), b = Town.RampHeight(end);
            Slope(Asphalt, Town.RampX - Town.RampHalf - .4f, Town.RampX + Town.RampHalf + .4f, 0);
            foreach (float x in (float[])[-3, 3]) Slope(Paint, Town.RampX + x - .08f, Town.RampX + x + .08f, .012f);
            void Slope(int kind, float x0, float x1, float up) => g.Face(kind, new(x0, a + up, z), new(x1, a + up, z), new(x1, b + up, end), new(x0, b + up, end));
        }
        // Arrows on the ramp.
        for (float z = Town.RampFoot - 14; z > Town.RampTop + 20; z -= 34)
        {
            float h0 = Town.RampHeight(z) + .014f, h1 = Town.RampHeight(z - 2.6f) + .014f, h2 = Town.RampHeight(z - 4.6f) + .014f, x = Town.RampX;
            g.Face(Paint, new(x - .09f, h0, z), new(x + .09f, h0, z), new(x + .09f, h1, z - 2.6f), new(x - .09f, h1, z - 2.6f));
            g.Face(Paint, new(x - .42f, h1, z - 2.6f), new(x + .42f, h1, z - 2.6f), new(x + .01f, h2, z - 4.6f), new(x - .01f, h2, z - 4.6f));
        }
        return g;
    }

    /// <summary>The bay beside the lanes, from which one looks at the city.</summary>
    public const float Bay0 = -585 + 42, Bay1 = -585 - 42, Wide = Town.RampX - 4.25f;
    /// <summary>The pieces of the bridge from south to north, and how far each reaches to the left.</summary>
    public static (float From, float To, float Left)[] Spans() => [(Town.Quay - 12, Town.RampTop, Town.Highway - 9), (Town.RampTop, Town.Merge, Wide), (Town.Merge, Bay0, Town.Highway - 9), (Bay0, Bay1, Wide), (Bay1, Town.DeckNorth, Town.Highway - 9)];
}
