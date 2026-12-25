using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>What the Old Ones laid down on their way home through the city, on the five-sided stones where their dead were remembered.</summary>
internal enum Laid
{
    /// <summary>A stone alone, for something that lies on it, such as a <see cref="Paper"/>.</summary>
    Stone,
    /// <summary>A tin from the camp, in one of five dishes.</summary>
    Tin,
    /// <summary>What Gedney had in his pockets, the longest first.</summary>
    Pockets,
}

/// <summary>Stones with things on them. They stand among the places of a chapter: <c>new Finds(new(Laid.Tin, where, turn))</c>, with the foot of the stone at that spot.</summary>
internal sealed class Finds(params Finds.Left[] lies) : Place
{
    internal readonly record struct Left(Laid What, Vector3 Foot, float Turn);
    /// <summary>What a chapter needs in memory for them.</summary>
    public static readonly string[] Packs = [Matter.Pack("sandstone"), Matter.Pack("tin"), Matter.Pack("pine"), Matter.Pack("gunsteel")];
    /// <summary>How high a stone is. Whoever made them was eight feet tall.</summary>
    public const float High = 1.04f; private const float Top = .37f;
    private Batch[]? _things;

    public override void Lay(World world, Level level)
    {
        foreach (var (find, foot, turn) in lies)
        {
            level.Solid([RigidShape.Box(new(.33f, High / 2, .33f))], foot + new Vector3(0, High / 2, 0), Exact.Turn(Vector3.UnitY, turn), Stuff.Stone); if (find == Laid.Stone) continue;
            var (id, text, line) = find == Laid.Tin ? ("tin", "Look at it", Lines09.Shelf) : ("pockets", "Look at them", Lines10.Pockets);
            level.Add(new("find-" + id, foot + new Vector3(0, High + .05f, 0), text, w => { w.Know("found." + id); w.Speak(line); }) { Hold = .5f, Reach = 2, Stays = true });
        }
    }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_things == null) { var all = new List<Batch>(); foreach (var (find, foot, turn) in lies) all.AddRange(Build(find, Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(foot))); _things = [.. all]; }
        foreach (var thing in _things) if (Vector3.DistanceSquared(sight.Eye, thing.Instances[0].Model.Translation) < 1600) scene.Batches.Add(thing);
    }

    private static Batch Set(Mesh mesh, Matrix4x4 at) => new(mesh, [new Instance(at, Vector4.One)]);
    private static IEnumerable<Batch> Build(Laid find, Matrix4x4 at)
    {
        var stone = Matter.Of("sandstone", new Wear(Dirt: .7f, Edges: .8f, Frost: .15f) { Uneven = .9f }, .55f); yield return Set(Matter.Dress(Pedestal(), stone, 3), at); var top = Matrix4x4.CreateTranslation(0, High, 0) * at;
        if (find == Laid.Pockets) { foreach (var thing in Pockets(top)) yield return thing; yield break; }
        // Five shallow dishes, one toward each corner.
        var dish = Matter.Dress(Keepsakes.Turned(null, [new(.096f, 0), new(.093f, .0050f), new(.087f, .0105f), new(.080f, .0135f), new(.073f, .0130f), new(.067f, .0090f), new(.060f, .0048f), new(.048f, .0026f), new(.0001f, .0020f)], 64), Matter.Of("sandstone", new Wear(Dirt: .9f, Edges: .7f) { Uneven = .8f, Tint = new(.78f, .82f, .80f, 1) }, .3f), 9);
        Matrix4x4 In(int k) => Matrix4x4.CreateTranslation(0, 0, .225f) * Matrix4x4.CreateRotationY(k * Tau / 5) * top; for (int k = 0; k < 5; k++) yield return Set(dish, In(k));
        // Small green stars of soapstone in one of them, as they gave them to the dead.
        var green = Matter.Of("sandstone", new Wear(Dirt: .3f, Edges: .5f) { Uneven = .4f, Relief = .3f, Tint = new(.42f, .62f, .50f, 1) }, .1f); var star = Matter.Dress(Star(.017f, .0055f), green, 5); foreach (var (x, z, turn) in ((float, float, float)[])[(-.022f, -.014f, .3f), (.018f, -.020f, 1.1f), (.004f, .021f, 2f)]) yield return Set(star, Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(x, .0026f, z) * In(3));
        if (find != Laid.Tin) yield break; foreach (var part in Opened()) yield return Set(part, Matrix4x4.CreateRotationY(.55f) * Matrix4x4.CreateTranslation(0, .0022f, 0) * In(0));
    }

    /// <summary>A tin as they open it, standing on its foot, for whoever lays down more of them.</summary>
    public static IEnumerable<Mesh> Opened() { var metal = Matter.Of("tin", new Wear(Dirt: .75f, Edges: .8f) { Uneven = .7f, Relief = .4f, Tint = new(1.7f, 1.45f, 1.2f, 1) }, .42f); foreach (var part in Tin()) yield return Matter.Dress(part, metal, 11); }

    // ---- Shapes

    /// <summary>A stone with five sides, a foot and a cornice. Every edge is broken by half a centimetre.</summary>
    private static Mesh Pedestal()
    {
        (float R, float Y)[] line = [(.46f, 0), (.46f, .10f), (.45f, .11f), (.40f, .15f), (.335f, .19f), (.33f, .21f), (.315f, High - .19f), (.32f, High - .17f), (Top - .01f, High - .12f), (Top, High - .11f), (Top, High - .012f), (Top - .010f, High), (.0001f, High)]; var v = new List<Vertex>(); var ids = new List<uint>();
        // The corners are rounded: each side has a long flat part and a short bevel to the next one.
        (float Turn, float Far)[] rim = [.. Enumerable.Range(0, 5).SelectMany(k => ((float, float)[])[((k - .44f) * Tau / 5, Cos(PI / 5) / Cos(.44f * Tau / 5)), ((k + .44f) * Tau / 5, Cos(PI / 5) / Cos(.44f * Tau / 5))])]; Vector3 At(int i, int j) { var (r, y) = line[j]; var (turn, far) = rim[i % rim.Length]; var (s, c) = SinCos(turn + PI / 5); return new(s * r * far, y, c * r * far); }
        for (int j = 0; j + 1 < line.Length; j++) for (int i = 0; i < rim.Length; i++) { Vector3 a = At(i, j), b = At(i + 1, j), c = At(i, j + 1), d = At(i + 1, j + 1); var n = Vector3.Normalize(Vector3.Cross(b - a, c - a)); if (!float.IsFinite(n.X)) continue; uint o = (uint)v.Count; foreach (var p in (Vector3[])[a, b, c, d]) v.Add(new(p, n, Vector4.One, default)); ids.AddRange([o, o + 1, o + 2, o + 1, o + 3, o + 2]); }
        return new([.. v], [.. ids]);
    }

    private static Mesh Star(float r, float thick)
    {
        var v = new List<Vertex>(); var ids = new List<uint>(); void Face(Vector3 a, Vector3 b, Vector3 c) { var n = Vector3.Normalize(Vector3.Cross(b - a, c - a)); uint o = (uint)v.Count; foreach (var p in (Vector3[])[a, b, c]) v.Add(new(p, n, Vector4.One, default)); ids.AddRange([o, o + 1, o + 2]); }
        Vector3 P(int k, float y) { var (s, c) = SinCos(k * PI / 5); float far = k % 2 == 0 ? r : r * .46f; return new(s * far, y, c * far); } for (int k = 0; k < 10; k++) { Face(new(0, thick * 1.6f, 0), P(k, thick * .7f), P(k + 1, thick * .7f)); Face(P(k, thick * .7f), P(k, 0), P(k + 1, 0)); Face(P(k, thick * .7f), P(k + 1, 0), P(k + 1, thick * .7f)); } return new([.. v], [.. ids]);
    }

    /// <summary>A tin of pemmican. Somebody who had never seen one has opened it from the side, with one clean cut, and has bent the piece away like a door.</summary>
    /// <summary>A tin that was opened through its side. Its door looks along +Z.</summary>
    internal static IEnumerable<Mesh> Tin()
    {
        const float r = .041f, high = .098f; yield return Keepsakes.Turned(null, [new(.0001f, .0030f), new(.034f, .0030f), new(.0375f, .0012f), new(.0415f, 0), new(.0428f, .0010f), new(.0428f, .0030f), new(r, .0044f)], 72); yield return Keepsakes.Turned(null, [new(r, high - .0044f), new(.0428f, high - .0030f), new(.0428f, high - .0010f), new(.0415f, high), new(.0375f, high - .0012f), new(.034f, high - .0030f), new(.0001f, high - .0030f)], 72);
        yield return Keepsakes.Turned(null, [new(r - .0008f, .0046f), new(.0001f, .0040f)], 72);
        const int n = 96, m = 28; const float cut = 1.05f; float Y(int j) => .0044f + (high - .0088f) * j / m; bool Open(int i, int j) { float a = (i + .5f) / n * Tau - PI, y = (j + .5f) / m * 2 - 1; return Pow(Abs(a) / (cut / 1.0f), 6) + Pow(Abs(y) / .74f, 6) < 1; }
        // Three rings are pressed into the side.
        Vector3 Side(float a, float y, float off) { float ring = 0; foreach (float at in (float[])[.30f, .50f, .70f]) ring += Exp(-Pow((y / high - at) * 60, 2)); var (s, c) = SinCos(a); float far = r + off - .0009f * ring; return new(s * far, y, c * far); }
        // The door turns around its left edge, and it has kept some of its bend.
        Vector3 Door(float a, float y, float off) { var (s0, c0) = SinCos(-cut); var hinge = new Vector3(s0 * r, y, c0 * r); var p = Side(a, y, off) - hinge; var (s, c) = SinCos(-1.55f - .30f * (a + cut)); return hinge + new Vector3(p.X * c + p.Z * s, 0, -p.X * s + p.Z * c); }
        yield return Sheet(false, false); yield return Sheet(false, true); yield return Sheet(true, false); yield return Sheet(true, true);
        Mesh Sheet(bool door, bool inside)
        {
            var v = new List<Vertex>(); var ids = new List<uint>(); float off = inside ? -.0006f : 0; for (int j = 0; j <= m; j++) for (int i = 0; i <= n; i++) { float a = i / (float)n * Tau - PI; var p = door ? Door(a, Y(j), off) : Side(a, Y(j), off); const float e = .01f; var q = door ? Door(a + e, Y(j), off) - Door(a - e, Y(j), off) : Side(a + e, Y(j), off) - Side(a - e, Y(j), off); var up = (door ? Door(a, Y(j) + .0005f, off) - Door(a, Y(j) - .0005f, off) : Side(a, Y(j) + .0005f, off) - Side(a, Y(j) - .0005f, off)); var normal = Vector3.Normalize(Vector3.Cross(q, up)); v.Add(new(p, inside ? -normal : normal, Vector4.One, default)); }
            for (int j = 0; j < m; j++) for (int i = 0; i < n; i++) { if (Open(i, j) != door) continue; uint a = (uint)(j * (n + 1) + i), b = a + 1, c = a + n + 1, d = c + 1; ids.AddRange(inside ? [a, c, b, b, c, d] : [a, b, c, b, d, c]); } return new([.. v], [.. ids]);
        }
    }

    /// <summary>A knife, a pencil, a key, a burnt match, a penny and a button, in a row, by their length. No hand of ours lays things so straight.</summary>
    private static IEnumerable<Batch> Pockets(Matrix4x4 top)
    {
        var steel = Matter.Of("gunsteel", new Wear(Dirt: .4f, Edges: .9f) { Uneven = .7f, Tint = new(1.5f, 1.5f, 1.5f, 1) }, .3f); var brass = Matter.Of("brass", new Wear(Dirt: .7f, Edges: .8f) { Uneven = .9f, Tint = new(.8f, .72f, .66f, 1) }, .4f); var wood = Matter.Of("pine", new Wear(Dirt: .5f, Edges: .6f) { Uneven = .6f, Tint = new(.42f, .22f, .13f, 1) }, .12f); var white = Matter.Of("pine", new Wear(Dirt: .3f, Edges: 0) { Tint = new(1.2f, 1.1f, .9f, 1) }, .08f);
        Matrix4x4 At(int k) => Matrix4x4.CreateTranslation(-.115f + k * .046f, 0, .10f) * top; Mesh Bar(float x, float y, float z, float round) => Solid.RoundedBox(new(x, y, z), round).Mesh;
        yield return Set(Matter.Dress(Bar(.0125f, .017f, .066f, .005f), wood, 1), Matrix4x4.CreateTranslation(0, .0085f, 0) * At(0)); foreach (float z in (float[])[-.040f, .040f]) yield return Set(Matter.Dress(Bar(.0128f, .0165f, .016f, .005f), brass, 2), Matrix4x4.CreateTranslation(0, .0085f, z) * At(0)); yield return Set(Matter.Dress(Bar(.0022f, .006f, .074f, .001f), steel, 3), Matrix4x4.CreateTranslation(0, .0172f, 0) * At(0));
        yield return Set(Desk.Pencil(bitten: true), Matrix4x4.CreateTranslation(0, 0, -.036f) * At(1));
        Vector3[] bow = [.. Enumerable.Range(0, 32).Select(i => { var (s, c) = SinCos(i / 32f * Tau); return new Vector3(c * .0085f, 0, s * .0075f); })]; yield return Set(Keepsakes.Wire(null, steel, bow, _ => .0017f, true, 10), Matrix4x4.CreateTranslation(0, .0019f, .020f) * At(2)); yield return Set(Keepsakes.Wire(null, steel, [new(0, 0, .013f), new(0, 0, 0), new(0, 0, -.020f), new(0, 0, -.0285f)], _ => .0019f, false, 10), Matrix4x4.CreateTranslation(0, .0019f, 0) * At(2)); yield return Set(Matter.Dress(Bar(.0095f, .0022f, .0085f, .0004f), steel, 4), Matrix4x4.CreateTranslation(.0052f, .0019f, -.0215f) * At(2));
        yield return Set(Matter.Dress(Bar(.0022f, .0022f, .030f, .0004f), white, 5), Matrix4x4.CreateTranslation(0, .0011f, .006f) * At(3)); yield return Set(new(Bar(.0024f, .0024f, .014f, .001f).Vertices, Bar(.0024f, .0024f, .014f, .001f).Indices) { Material = new PbrMaterial(new(.012f, .011f, .010f, 1), 0, .95f) }, Matrix4x4.CreateRotationY(.12f) * Matrix4x4.CreateTranslation(-.0008f, .0012f, -.0158f) * At(3));
        yield return Set(Keepsakes.Turned(brass, [new(.0001f, 0), new(.0096f, 0), new(.0096f, .0016f), new(.0091f, .0018f), new(.0088f, .0014f), new(.0001f, .0014f)], 48), At(4));
        yield return Set(Keepsakes.Turned(steel, [new(.0078f, 0), new(.0080f, .0014f), new(.0070f, .0024f), new(.0055f, .0017f), new(.0001f, .0015f)], 40), At(5));
    }
}
