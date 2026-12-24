using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Where the buildings of the great city stand, in coordinates of <see cref="Range"/>: along warped streets, thick at the heart, with squares and the empty bed of the river.</summary>
internal static class CityPlan
{
    /// <summary>One building: which kind, its foot, how it is turned and its size.</summary>
    public readonly record struct House(int Kind, Vector3 At, float Turn, Vector3 Size, int Seed);
    /// <summary>In front of the landing place the city begins here (Z). To both sides it climbs the feet of the mountains.</summary>
    public const float Edge = -26450;
    private const float Cell = 36, Big = 430, Huge = 1350;

    // How deep a place lies in the city, in metres from its edge.
    private static float Deep(float x, float z) => Edge + 2750 * Range.Smooth(430, 1500, MathF.Abs(x - 2950)) + 420 * (Range.Noise(x / 340, z / 340) - .5f) - z;
    private static float Steep(float x, float z) { float h = Range.Height(x, z); return MathF.Max(MathF.Abs(Range.Height(x + 20, z) - h), MathF.Abs(Range.Height(x, z + 20) - h)) / 20; }

    /// <summary>All buildings with a foot in a rectangle of the range, always the same ones.</summary>
    public static List<House> Houses(float x0, float z0, float x1, float z1)
    {
        var all = new List<House>[(int)MathF.Ceiling((z1 - z0) / Cell) + 1]; int first = (int)MathF.Floor(z0 / Cell);
        Parallel.For(0, all.Length, row =>
        {
            var list = all[row] = []; int j = first + row; for (int i = (int)MathF.Floor(x0 / Cell); i * Cell < x1; i++)
            {
                float H(int n) => Masonry.Hash(i, j, 400 + n); float px = (i + .5f) * Cell, pz = (j + .5f) * Cell, bend = Range.Noise(px / 1700, pz / 1700) - .5f;
                // Streets bend, and every now and then one is wide.
                float x = px + (H(0) - .5f) * 13 + 90 * bend, z = pz + (H(1) - .5f) * 13 + 90 * (Range.Noise(px / 1500 + 9, pz / 1500) - .5f), deep = Deep(x, z); if (deep < 0 || ((i % 13 + 13) % 13 == 0 || (j % 17 + 17) % 17 == 0) && H(2) < .85f) continue; float river = Range.River(x, z); if (river < 105 + 50 * Range.Noise(x / 150, z / 150)) continue;
                // Far away one large building stands for several.
                float away = Vector2.Distance(new(x, z), new(2500, -21600)), keep = away < 8500 ? 1 : away < 14000 ? .42f : away < 23000 ? .18f : .07f, stand = away < 8500 ? 1 : away < 14000 ? 1.4f : away < 23000 ? 2 : 3.1f, thin = Range.Noise(px / 420 + 40, pz / 420) < .2f ? .35f : .95f; if (H(3) > thin * keep * Range.Smooth(-200, 500, deep)) continue;
                // Around a great building nothing else has room.
                bool room = true; for (int b = -1; b <= 1 && room; b++) for (int a = -1; a <= 1; a++) if (Landmark((int)MathF.Floor(x / Big) + a, (int)MathF.Floor(z / Big) + b, Big) is { } mark && Vector2.Distance(new(mark.At.X, mark.At.Z), new(x, z)) < 25 * mark.Size.X + 12 || Landmark((int)MathF.Floor(x / Huge) + a, (int)MathF.Floor(z / Huge) + b, Huge) is { } great && Vector2.Distance(new(great.At.X, great.At.Z), new(x, z)) < 25 * great.Size.X + 12) { room = false; break; }
                if (!room || away < 9000 && Steep(x, z) > .62f) continue;
                float heart = Range.Noise(x / 900 + 3, z / 900 + 8), size = (.6f + .5f * H(4) * H(4) + .25f * heart) * stand, tall = size / MathF.Sqrt(stand) * (.6f + .5f * H(5) + .5f * H(10) * H(10) * H(10)) * (.38f + 1.5f * heart * heart * heart + .35f * heart); int kind = (int)(H(6) * Masonry.Kinds); if (kind % 9 == 8 && H(11) < .75f) kind -= 7; if (kind % 9 is 5 or 2 or 7) size *= .8f;
                list.Add(new(kind, new(x, Range.Height(x, z) - .5f, z), bend * 3 + MathF.Floor(H(7) * 4) * MathF.PI / 2 + (H(8) - .5f) * .15f, new(size, tall, size), (int)(H(9) * 1000)));
            }
        });
        var marks = new List<House>(); foreach (float grid in (float[])[Big, Huge]) for (int b = (int)MathF.Floor(z0 / grid); b * grid < z1; b++) for (int a = (int)MathF.Floor(x0 / grid); a * grid < x1; a++) if (Landmark(a, b, grid) is { } mark) marks.Add(mark); return [.. all.SelectMany(l => l), .. marks, .. Clinging(x0, x1)];
    }
    /// <summary>Cubes, ramparts and stumps of towers that cling to the slopes on both sides of the pass, far above any place where one could live.</summary>
    private static List<House> Clinging(float x0, float x1)
    {
        const float Step = 58; var list = new List<House>(); for (int j = (int)(-24500 / Step); j < -11000 / Step; j++) for (int i = (int)(MathF.Max(x0, -4500) / Step); i * Step < MathF.Min(x1, 9500); i++)
        {
            float H(int n) => Masonry.Hash(i, j, 700 + n); float x = (i + H(0)) * Step, z = (j + H(1)) * Step, crowd = Range.Noise(x / 620 + 17, z / 620); if (H(2) > Range.Smooth(.62f, .85f, crowd) * .8f) continue; float y = Range.Height(x, z); if (y < 1650 || y > 5200) continue;
            float gx = (Range.Height(x + 15, z) - Range.Height(x - 15, z)) / 30, gz = (Range.Height(x, z + 15) - Range.Height(x, z - 15)) / 30, steep = MathF.Sqrt(gx * gx + gz * gz); if (steep is < .35f or > 2.6f) continue;
            if (MathF.Abs(x - Range.Gap.X) < 520) continue; float size = .55f + .7f * H(3) * H(3), r = 13 * size; int kind = (int)(H(4) * 6) * 9 + (H(5) < .68f ? 1 : H(5) < .85f ? 7 : 3); list.Add(new(kind, new(x, y - MathF.Min(steep, 1.4f) * r * .55f, z), MathF.Atan2(gx, gz), new(size, size * (.7f + .8f * H(6)), size), (int)(H(7) * 1000)));
        }
        return list;
    }
    private static readonly int[] Great = [2, 11, 20, 29, 3, 12, 30, 5, 14, 23, 8, 17, 26, 35, 0, 9, 6, 24], Greatest = [2, 11, 20, 38, 0, 9, 18, 4, 13, 22, 5, 14];
    /// <summary>A building that one sees over all the others. The greatest are like hills, and some of them were hills.</summary>
    private static House? Landmark(int a, int b, float grid)
    {
        float H(int n) => Masonry.Hash(a, b, 500 + n + (int)grid); bool huge = grid == Huge; if (H(0) > (huge ? .85f : .8f)) return null; float x = (a + .2f + .6f * H(1)) * grid, z = (b + .2f + .6f * H(2)) * grid, size = huge ? 4.2f + 5 * H(3) * H(3) : 1.3f + 2.1f * H(3) * H(3) * H(3); if (Deep(x, z) < (huge ? 350 : 60) || Range.River(x, z) < 130 + size * 30 || Steep(x, z) > .5f) return null;
        if (!huge) for (int v = -1; v <= 1; v++) for (int u = -1; u <= 1; u++) if (Landmark((int)MathF.Floor(x / Huge) + u, (int)MathF.Floor(z / Huge) + v, Huge) is { } great && Vector2.Distance(new(great.At.X, great.At.Z), new(x, z)) < 25 * great.Size.X + 30 * size) return null;
        var kinds = huge ? Greatest : Great; return new(kinds[(int)(H(4) * kinds.Length)], new(x, Range.Height(x, z) - size, z), H(5) * 6.28f, new(size, size * (huge ? 1.05f + .8f * H(6) : .75f + .5f * H(6)), size), (int)(H(7) * 1000));
    }
}

/// <summary>
/// The great city as a picture: tens of thousands of buildings, each in five levels of detail that the graphics card chooses. It has no solids.
/// A chapter that is played on foot leaves out the part it builds by itself.
/// </summary>
/// <param name="origin">The point of the range that is the origin of the chapter.</param>
/// <param name="own">What the chapter builds itself, as least X, least Z, most X and most Z in its own coordinates.</param>
internal sealed class Megalopolis(Vector3 origin = default, Vector4? own = null) : Place
{
    private static Mesh[][]? _kinds; private static ShaderMaterial? _look; private static Vector3 _of; private ResidentScene? _town;
    /// <summary>The stone of the city for a chapter with this origin.</summary>
    public static ShaderMaterial Wall(Vector3 origin) => Stock.Of("land").Surface("land_wall").CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f)).With("cdhome", new Vector4(origin, 0)).With("cdslab", Stone.Map("slab")).With("cdgrit", Stone.Map("grit")).With("cdsnow", Stone.Map("snow"));

    public override void Lay(World world, Level level) { }
    public override IEnumerable<float> Load(World world) { foreach (float done in Raise()) yield return done; }
    private IEnumerable<float> Raise()
    {
        if (_look == null || _of != origin || _kinds == null)
        {
            (_look, _of) = (Wall(origin), origin); yield return .05f; const int Levels = 5; var made = Task.Run(() => Enumerable.Range(0, Masonry.Kinds * Levels).AsParallel().AsOrdered().Select(i => Masonry.Build(Masonry.Kind(i / Levels), i % Levels)).ToArray()); while (!made.IsCompleted) { made.Wait(20); yield return .3f; }
            _kinds = [.. Enumerable.Range(0, Masonry.Kinds).Select(k => Enumerable.Range(0, Levels).Select(l => new Mesh(made.Result[k * Levels + l].Vertices, made.Result[k * Levels + l].Order) { Shading = _look }).ToArray())];
        }
        yield return .5f; var plan = Task.Run(() => CityPlan.Houses(-14000, -66000, 20000, CityPlan.Edge + 3000)); while (!plan.IsCompleted) { plan.Wait(20); yield return .6f; }
        var houses = plan.Result; if (own is { } o) houses.RemoveAll(h => h.At.X - origin.X > o.X && h.At.X - origin.X < o.Z && h.At.Z - origin.Z > o.Y && h.At.Z - origin.Z < o.W); yield return .7f; if (Environment.GetEnvironmentVariable("MAD_COUNT") != null) Console.Error.WriteLine($"{houses.Count} houses");
        // Neighbours lie next to each other in the list, so that whole blocks of the city can be skipped at once.
        var town = new ResidentScene(); static uint Weave(float x, float z) { uint a = (uint)((x + 40000) / 90), b = (uint)((z + 60000) / 90), c = 0; for (int i = 0; i < 12; i++) c |= (a >> i & 1) << 2 * i | (b >> i & 1) << 2 * i + 1; return c; }
        foreach (var kind in houses.GroupBy(h => h.Kind).OrderBy(g => g.Key))
        {
            Instance Of(CityPlan.House h) => new(Matrix4x4.CreateScale(h.Size) * Matrix4x4.CreateRotationY(h.Turn) * Matrix4x4.CreateTranslation(h.At - origin), new(h.Seed / 1000f, 0, 0, 1)); var list = kind.OrderBy(h => Weave(h.At.X, h.At.Z)).ToArray(); Instance[] all = [.. list.Select(Of)]; var levels = _kinds[kind.Key]; var box = Box(levels[0]);
            for (int l = 0; l < levels.Length; l++) town.Add(new Batch(levels[l], all) { Passes = RenderPass.Color, Id = "city" }, [ResidentRange.Detail(box, Masonry.Error[l], l + 1 < levels.Length ? Masonry.Error[l + 1] : float.PositiveInfinity, perInstance: true)]);
            foreach (var tile in list.GroupBy(h => ((int)MathF.Floor(h.At.X / 2000), (int)MathF.Floor(h.At.Z / 2000)))) town.Add(new Batch(levels[3], [.. tile.Select(Of)]) { Passes = RenderPass.Shadow, Id = "city shadow" }, until: 5000);
        }
        _town = town; yield return 1;
    }
    private static BatchBounds Box(Mesh mesh) { var (min, max) = (new Vector3(float.MaxValue), new Vector3(float.MinValue)); foreach (var v in mesh.Vertices) { min = Vector3.Min(min, v.Position); max = Vector3.Max(max, v.Position); } return new(min, max); }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_town == null) foreach (float _ in Raise()) ; _town!.AppendTo(scene);
        // Frost smoke lies between the houses, and the great ones stand out of it.
        if (scene.Atmosphere is { } air && world.Air.Deep < .5f && air.Density < .0015f) scene.Atmosphere = air with { Height = Range.Plateau - origin.Y + 40, Falloff = 1 / 260f, Density = .00030f, Distance = 45000 };
    }
}
