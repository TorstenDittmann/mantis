using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>What Gedney finds in the hollow: the star of green stone, and a slab over which something walked on five-pointed feet.</summary>
internal static class Treasure
{
    private static Mesh? _star, _slab;
    /// <summary>Six inches of greenish stone, with rounded points and dots in rows. Its dotted side looks along +Y.</summary>
    public static Mesh Star => _star ??= Make("star", () =>
    {
        var body = Sculpture.Of(p =>
        {
            // The outline of a star, by the distance to the nearest of its ten edges.
            float a = MathF.Atan2(p.X, p.Z), part = MathF.Tau / 5; a -= MathF.Round(a / part) * part; float r = MathF.Sqrt(p.X * p.X + p.Z * p.Z), x = r * MathF.Abs(MathF.Sin(a)), z = r * MathF.Cos(a); const float Tip = .080f, Notch = .040f; float nx = Notch * MathF.Sin(part / 2), nz = Notch * MathF.Cos(part / 2), ex = nx, ez = nz - Tip, len = MathF.Sqrt(ex * ex + ez * ez), side = (x * -ez + (z - Tip) * ex) / len;
            float rise = .011f - .05f * r; return MathF.Max(side + .004f * MathF.Max(0, (r - .066f) / .014f), MathF.Abs(p.Y) - rise) * .7f;
        }, new(-.09f, -.016f, -.09f), new(.09f, .016f, .09f), 1.4f);
        // Dots in groups: one, two, three, five and eight, a group to each point.
        int[] counts = [1, 2, 3, 5, 8]; var pits = new List<Sculpture>(); for (int k = 0; k < 5; k++) for (int i = 0; i < counts[k]; i++) { var (s, c) = SinCos(k * Math.Tau / 5); int row = i / 2; float along = .026f + row * .0085f, across = counts[k] == 1 ? 0 : (i % 2 - .5f) * .0085f; if (counts[k] % 2 == 1 && i == counts[k] - 1) across = 0; pits.Add(Sculpture.Sphere(.0026f).Move(new(s * along + c * across, .0112f - .05f * along + .0006f, c * along - s * across))); }
        return Solid.Sculpted(body.Carve(Sculpture.Union(0, pits.ToArray()), .0012f).Rough(.0006f, .012f, 2, 4), 170, parts: 1).Mesh;
    }, new PbrMaterial(Vector4.One, 0, .36f));

    /// <summary>A slab of old mud, 80 cm long, that keeps three prints. Its marked side looks along +Y.</summary>
    public static Mesh Slab => _slab ??= Make("slab", () =>
    {
        var slab = Sculpture.Box(new(.84f, .10f, .50f), .03f).Rough(.05f, .22f, 3, 8); foreach (var (x, z, turn) in (ReadOnlySpan<(float, float, float)>)[(-.25f, .06f, .1f), (.02f, -.07f, .35f), (.28f, .05f, .2f)]) for (int k = 0; k < 5; k++) { var (s, c) = SinCos(turn + k * Math.Tau / 5); slab = slab.Carve(Sculpture.Capsule(new(x + s * .02f, .062f, z + c * .02f), new(x + s * .11f, .058f, z + c * .11f), .026f, .012f), .012f); for (int j = 1; j < 5; j++) slab = slab.Join(Sculpture.Capsule(new(x + s * .022f * j - c * .02f, .026f, z + c * .022f * j + s * .02f), new(x + s * .022f * j + c * .02f, .026f, z + c * .022f * j - s * .02f), .0045f), .004f); }
        return Solid.Sculpted(slab, 180, parts: 1).Mesh;
    }, null);
    // Grey-green stone, clouded and veined, darker where dirt has stayed in the dots and paler where hands or water have worn its edges.
    private static Vector4 Soapstone(Vector3 p, Vector3 n)
    {
        float cloud = Math.Clamp(.5f + SeededNoise.Fractal(p * 34, 4, 71), 0, 1), vein = MathF.Exp(-MathF.Abs(SeededNoise.Fractal(p * 21 + new Vector3(3, 1, 7), 3, 72)) * 26), spot = Math.Clamp((SeededNoise.Fractal(p * 150, 2, 73) - .16f) * 6, 0, 1), r = MathF.Sqrt(p.X * p.X + p.Z * p.Z);
        float dirt = Math.Clamp((.0108f - .05f * r - MathF.Abs(p.Y)) / .0012f, 0, 1) * MathF.Abs(n.Y), worn = Math.Clamp(1.1f - MathF.Abs(n.Y), 0, 1) * Math.Clamp((r - .05f) / .03f, 0, 1);
        var tone = Vector3.Lerp(new(.050f, .088f, .062f), new(.165f, .215f, .160f), cloud); tone = Vector3.Lerp(tone, new(.30f, .34f, .25f), vein * .55f); tone = Vector3.Lerp(tone, new(.030f, .040f, .032f), spot * .6f); tone = Vector3.Lerp(tone, new(.24f, .29f, .22f), worn * .45f); return new(Vector3.Lerp(tone * 1.5f, new(.030f, .024f, .016f), dirt * .85f), 1);
    }
    private static Mesh Make(string name, Func<Mesh> shape, PbrMaterial? plain) { var mesh = Casts.Of("treasure-" + name, shape); return (plain is { } p ? new Mesh([.. mesh.Vertices.Select(v => v with { Color = Soapstone(v.Position, v.Normal) })], mesh.Indices) { Material = p } : new Mesh([.. mesh.Vertices.Select(v => v with { Color = new(0, 0, .25f, 1) })], mesh.Indices) { Shading = Hollow.Lime() }).Drawn(); }
    public static void Draw(Scene scene, Mesh mesh, Matrix4x4 at, bool near = false) { if (near || scene.Lighting is not { } light || Vector3.Distance(at.Translation, new(light.EyeTime.X, light.EyeTime.Y, light.EyeTime.Z)) < 200) scene.Batches.Add(new(mesh, [new(at, Vector4.One)]) { Id = "treasure", FirstPerson = near }); }
}

/// <summary>The roof comes down from behind. It waits at the last row of pillars for as long as the roof is sound, and a player who has broken the wrong ones has less time.</summary>
internal sealed class Cavein(Hollow hollow, World world)
{
    private readonly Vector3[] _way = [At(0), .. Hollow.Out]; private static Vector3 At(float _) => Hollow.At(9.5f, 0, -43.4f);
    /// <summary>Metres of the way out that are gone.</summary>
    public float Front { get; private set; } = -8 - 2 * Math.Min(world.Again, 4); public float Whole { get; private set; } private int _tick; public bool Over { get; set; }
    /// <summary>Seconds for the last row of pillars.</summary>
    public float Patience => MathF.Max(15, 34 - 7 * hollow.Cracked) + (world.Again > 1 ? 8 : 0);
    public (Vector3 At, Vector3 Ahead) On(float along) { for (int i = 0; ; i++) { var step = _way[i + 1] - _way[i]; float far = Length(step); if (along <= far || i + 2 >= _way.Length) { var ahead = Scale(step, 1 / far); return (_way[i] + Scale(ahead, along), ahead); } along -= far; } }
    public float Along(Vector3 at) { float best = 1e9f, sum = 0, found = 0; for (int i = 0; i + 1 < _way.Length; i++) { var step = _way[i + 1] - _way[i]; float far = Length(step), t = Math.Clamp(Dot(at - _way[i], step) / (far * far), 0, 1), off = Length(_way[i] + Scale(step, t) - at); if (off < best) (best, found) = (off, sum + t * far); sum += far; } Whole = sum; return found; }
    public bool Tick()
    {
        _tick++; float hero = Along(world.Hero.Feet); bool open = hollow.Gates[2].Open; float gate = Along(hollow.Gates[2].Middle), t = _tick / 60f;
        float pace = !open && Front > gate - 7.5f ? t > Patience ? 1.3f : 0 : open ? Math.Clamp(1.2f + .55f * (hero - Front - 2), 1.1f, 4.4f) : .55f; Front += pace * World.Dt; if (hero < Front - .3f && !Over) { world.Wound(2, world.Hero.Eye + Vector3.UnitY); world.Lose("the roof"); return false; }
        int n = _tick; float H(int k) => Maker.Hash(n, k); if (Front > .5f && _tick % (open ? 9 : 26) == 0) { var (at, ahead) = On(MathF.Max(0, Front - .5f + 1.5f * H(1))); hollow.Fall.Drop(world, Floor(at, ahead, (H(2) - .5f) * 3), .5f + .8f * H(3), 0); hollow.Fall.Puff(at + new Vector3(0, 1.2f, 0), 1.4f); }
        // Ahead of him it falls as well, first a trickle, then a stone. Whoever watches the roof goes round.
        if (world.Role is Walk && _tick % (open ? 40 : 110) == 39) { var (at, ahead) = On(hero + (open ? 4.4f : 1.4f) + 1.6f * H(4)); hollow.Fall.Drop(world, Floor(at, ahead, (H(5) - .5f) * 1.5f), .28f + .35f * H(6), open ? 44 : 60); }
        if (_tick % 150 == 1) world.Say("quake", world.Hero.Feet, Vector3.UnitY, open ? 1 : .6f, "roof", "stone"); world.Hero.Shake = MathF.Max(world.Hero.Shake, .035f + .10f * MathF.Exp(-MathF.Max(0, hero - Front) * .35f)); return true;
    }
    private static Vector3 Floor(Vector3 at, Vector3 ahead, float side) { var p = at + new Vector3(-ahead.Z * side, 0, ahead.X * side); return p with { Y = Hollow.Foot.Y + Hollow.Floor(p.X - Hollow.Foot.X, p.Z - Hollow.Foot.Z) }; }
}

/// <summary>Three men pull at the other end of the rope. Below, the hollow closes in a cloud, and the hole above grows from a coin to the sky.</summary>
internal sealed class Hauled(float seconds = 7) : Role
{
    private int _age; private float _y, _was; private double _from; private bool _free; public float Share => MathF.Min(1, _age / (seconds * 60)); private const float High = 8.3f;
    private static float Rise(float t) => t < .12f ? t * t / .12f * .5f : t - .06f;
    public override void Tick(World world, in PlayerCommand command)
    {
        Turn(world, command); if (_age == 0) _from = world.Hero.Pitch; if (command.LookY != 0) _free = true; _was = _y; _age++; if (!_free) { float k = MathF.Min(1, _age / 90f); world.Hero.Pitch = _from + (1.15f - _from) * k * k * (3 - 2 * k); } float pull = MathF.Max(0, MathF.Sin(_age * .105f)); _y = High * Rise(Share) / .94f + .10f * pull; var hero = world.Hero; float t = _age / 60f; hero.Eye = Hollow.At(.14f * MathF.Sin(t * 1.3f), 1.5f + _y, .14f * MathF.Cos(t * 1.1f) + .10f); hero.Feet = hero.Eye - new Vector3(0, 1.6f, 0); hero.Roll = .05f * MathF.Sin(t * 1.3f); hero.Grounded = false;
        foreach (bool left in (bool[])[true, false]) { var spot = Hollow.At(0, 1.5f + _y + (left ? .40f : .27f), 0); hero.Limbs.GripWorld(world, left, spot, Vector3.UnitY, Scale(hero.Forward with { Y = 0 }, -1) + new Vector3(0, .2f, 0), quick: 4); }
        if (_age % 60 == 1) world.Say("rope", hero.Eye, Vector3.UnitY, 1, "hero", "climb"); if (_age % 95 == 30) world.Say("land", hero.Eye, default, .5f, "hero", "rock"); if (Share >= 1) world.Be(new Look(), true);
    }
    public override void End(World world) => world.Hero.Roll = 0;
    public override void Draw(Scene scene, World world, in Sight sight) { Toys.Rope(scene, Hollow.At(0, 8.4f, 0), Hollow.At(0, 1.2f + float.Lerp(_was, _y, sight.Blend), 0)); world.Hero.Limbs.Draw(scene, world, sight); }
    public override IEnumerable<(string, string)> Prompts(World world) => [];
}
