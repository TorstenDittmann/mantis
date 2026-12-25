using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The gully through the barrier comes down behind whoever drives up through it. Its floor breaks away from the sea inland, and towers of ice lean out
/// of the walls, crack, and fall across the way. Each can be seen before it falls. What has fallen stays.
/// </summary>
internal sealed class Collapse(Barrier barrier) : Place
{
    internal sealed class Tower { public Vector3 At, From; public float Size; public uint Seed; /// <summary>Ticks since it cracked, or -1 while it stands.</summary>
        public int Age = -1, Fell = -1; public (Vector3 Of, float High) Rest; public bool Lies; public bool Aimed; public float Turn; }
    public List<Tower> Towers { get; } = [];
    /// <summary>Everything south of this has gone, or not a number before it begins.</summary>
    public float Front { get; private set; } = float.NaN;
    public const int Warning = 84, Falling = 50;
    private Level _level = null!; private Mesh[] _ice = []; private Mesh? _island; private static readonly Vector4 Piece = new(0, 0, 0, 1); private readonly List<ParticleEmitter> _dust = []; private int _drawn;
    /// <summary>The block that splits the gully in two: a short narrow way on its left, and a wide one with deep snow on its right.</summary>
    public static readonly Vector3 Island = new(South.Gully(-292).Middle - 2.5f, 0, -292);

    public override void Lay(World world, Level level)
    {
        _level = level; Towers.Clear(); Front = float.NaN; float z = -152; for (int i = 0; z > -400; i++) { var (middle, half) = South.Gully(z); float side = SeededNoise.At(i, 1, 0, 401) < .5f ? -1 : 1, across = side * half * (.1f + .62f * SeededNoise.At(i, 2, 0, 401)); if (MathF.Abs(z - Island.Z) > 17) Towers.Add(new() { At = new(middle + across, 0, z), From = new(middle + side * (half + 2), South.Slope(z) + MathF.Min(24, (South.Top - South.Slope(z)) * .7f) + 4, z - 2), Size = 1.5f + 1.5f * SeededNoise.At(i, 3, 0, 401), Seed = (uint)i, Aimed = i % 3 == 1, Turn = i * 1.7f }); z -= 9 + 9 * SeededNoise.At(i, 4, 0, 401); }
        foreach (var tower in Towers) tower.At.Y = South.Height(tower.At.X, tower.At.Z); float floor = South.Height(Island.X, Island.Z); level.Solid([RigidShape.Box(new(3.0f, 7, 8.6f))], new(Island.X, floor + 4, Island.Z), null, Stuff.Ice);
    }
    // A block as it lies or falls, the same for the eye and for whoever runs into it.
    private static Matrix4x4 Pose(Tower tower, Vector3 at, float lean) => Matrix4x4.CreateScale(tower.Size, tower.Size * (1 + .3f * SeededNoise.At((int)tower.Seed, 8)), tower.Size) * Matrix4x4.CreateFromQuaternion(Turn(Vector3.UnitZ, (tower.From.X > tower.At.X ? 1 : -1) * lean)) * Matrix4x4.CreateFromQuaternion(Turn(Vector3.UnitY, -tower.Turn)) * Matrix4x4.CreateTranslation(at);
    // Where its middle comes to rest: its lowest corners are pressed into the snow.
    private static Vector3 Bed(Tower tower) { if (tower.Rest.Of == tower.At) return tower.At + new Vector3(0, tower.Rest.High, 0); var pose = Pose(tower, default, 1.2f); float low = 0; foreach (var p in Hull(tower.Seed % 4)) low = MathF.Min(low, Vector3.Transform(p, pose).Y); tower.Rest = (tower.At, -low - .58f * tower.Size); return tower.At + new Vector3(0, tower.Rest.High, 0); }
    private static readonly Vector3[]?[] _hulls = new Vector3[4][];
    private static Vector3[] Hull(uint kind) => _hulls[kind] ??= FloeShape.Corners(new(.86f, 1, .86f), kind * 41 + 40);
    public void Begin(float z) => Front = z;
    /// <summary>Begin again after a fall of the player. What lay across the way is there from the start then.</summary>
    public override void Tick(World world)
    {
        if (float.IsNaN(Front)) return; var team = (world.Role as Sledge)?.Team; float at = team?.At.Z ?? world.Hero.Feet.Z, gap = Front - at;
        // It gains on a slow driver and lets a fast one feel it.
        if (at > -418 && Front > -402) Front -= (gap > 46 ? 9.5f : gap > 22 ? 5.4f : gap > 12 ? 4.1f : 2.9f) * World.Dt; if (gap < 0 && Front > -400) world.Lose("fell"); if (world.Tick % 24 == 0 && gap < 70) world.Say("rumble", new(at > -300 ? 0 : 4, South.Slope(Front), Front), Vector3.UnitY, Math.Clamp(1.4f - gap / 50, .2f, 1.4f), "ice");
        foreach (var tower in Towers)
        {
            if (tower.Age < 0) { if (tower.At.Z > at - 31 && tower.At.Z < at - 8 && !tower.Lies) { tower.Age = 0; if (tower.Aimed && team != null) { var way = team.Lead; var (middle, half) = South.Gully(tower.At.Z); tower.At.X = Math.Clamp(way.X, middle - half * .7f, middle + half * .7f); tower.At.Y = South.Height(tower.At.X, tower.At.Z); } world.Say("crack", tower.From, Vector3.UnitY, 1.4f, "tower"); } continue; }
            if (tower.Lies) continue; tower.Age++; if (tower.Age < Warning + Falling) continue;
            tower.Lies = true; tower.Fell = world.Tick; var pose = Pose(tower, Bed(tower), 1.2f); var hull = Hull(tower.Seed % 4); var points = new Vector3[hull.Length]; for (int i = 0; i < points.Length; i++) points[i] = Vector3.Transform(hull[i], pose) - tower.At; _level.Solid([RigidShape.Convex(ConvexHull.FromPoints(points))], tower.At, null, Stuff.Ice); world.Say("impact", tower.At, Vector3.UnitY, 3, "tower", "ice");
            if (team == null) continue; team.Dodge(_level, tower.At, tower.Size + .8f); float x = team.At.X - tower.At.X, z = team.At.Z - tower.At.Z, far = MathF.Sqrt(x * x + z * z); if (far < tower.Size + .9f) { world.Wound(.35f, tower.At); team.Tip(world, x); } 
        }
    }
    /// <summary>The way that somebody takes who sees the towers lean, for the one who plays by itself.</summary>
    public Vector3 Course(Vector3 at)
    {
        float z = at.Z - 13; if (z < -424) return new(0, 0, -440); z = MathF.Min(z, South.Front - 9); var (left, right) = barrier.Free(z); float middle = (left + right) / 2, half = (right - left) / 2, best = 0, most = float.MinValue; for (float a = -.72f; a <= .73f; a += .12f) { float x = middle + a * half, room = -MathF.Abs(x - at.X) * .12f - MathF.Abs(a) * .8f; foreach (var t in Towers) if ((t.Lies || t.Age >= 0) && t.At.Z < at.Z + 1 && t.At.Z > z - 8) { float along = (at.Z - t.At.Z) / 13, on = at.X + (x - at.X) * Math.Clamp(along, 0, 1.4f); room -= MathF.Max(0, t.Size + 2.4f - MathF.Abs(on - t.At.X)) * 3; } if (at.Z > Island.Z - 9 && z < Island.Z + 14) room -= MathF.Max(0, 5.2f - MathF.Abs(x - Island.X)) * 3 + (x > Island.X ? 3 : 0); if (room > most) (most, best) = (room, x); } return new(best, 0, z);
    }

    public override IEnumerable<float> Load(World world)
    {
        _ice = new Mesh[4]; _dust.Clear(); _wall = null; _drawn = 0; for (int k = 0; k < 4; k++) { var s = new Shape(); FloeShape.Block(s, new(.86f, 1, .86f), (uint)k * 41 + 40, 9, 2.2f); _ice[k] = s.Build(Looks.Cliff); yield return .2f * k; }
        var island = new Shape(); FloeShape.Block(island, new(3.15f, 9.2f, 8.8f), 77, 18); _island = island.Build(Looks.Cliff);
    }
    private static readonly ParticleEffect Cloud = new() { Capacity = 90, Rate = 0, Bursts = [new(0, 26)], Lifetime = new(1.6f, 4.2f), Shape = ParticleShape.Sphere, ShapeSize = new(1.6f, .6f, 1.6f), Direction = Vector3.UnitY, Spread = 1.4f, Speed = new(1.5f, 7), Gravity = new(0, -.9f, 0), Drag = 1.6f, Size = new(1.6f, 3.8f), SizeCurve = new(.4f, 1, 1.7f, 2.4f), Opacity = new(.65f, .5f, .22f, 0), StartColor = new(.86f, .90f, .95f), EndColor = new(.86f, .90f, .95f), Look = ParticleLook.Puff };
    private static readonly ParticleEffect Wall = new() { Capacity = 420, Rate = 95, Lifetime = new(2.6f, 5.5f), Shape = ParticleShape.Box, ShapeSize = new(34, 3, 7), Direction = Vector3.Normalize(new(0, 1, -.35f)), Spread = .7f, Speed = new(2.5f, 9), Gravity = new(0, -.7f, 0), Drag = .9f, Size = new(4, 9), SizeCurve = new(.4f, 1, 1.6f, 2.2f), Opacity = new(.0f, .62f, .34f, 0), StartColor = new(.84f, .885f, .94f), EndColor = new(.86f, .90f, .95f), Look = ParticleLook.Puff };
    private static readonly ParticleEffect Crumbs = new() { Capacity = 120, Rate = 60, Lifetime = new(.7f, 1.5f), Shape = ParticleShape.Box, ShapeSize = new(2, .6f, 2), Direction = -Vector3.UnitY, Spread = .4f, Speed = new(.2f, 2), Size = new(.08f, .34f), Opacity = new(.8f, .8f, .6f, 0), StartColor = new(.86f, .90f, .95f), EndColor = new(.86f, .90f, .95f), Look = ParticleLook.Lit };
    private ParticleEmitter? _wall;

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_ice.Length == 0 || sight.Eye.Z > -20 && float.IsNaN(Front)) return; var list = new List<Instance>[] { [], [], [], [] }; float floor = South.Height(Island.X, Island.Z);
        if (_island != null) scene.Batches.Add(new(_island, [new(Matrix4x4.CreateTranslation(Island.X, floor + 3.6f, Island.Z), Piece)]) { StaticTransforms = true, Id = "ice_tower" });
        foreach (var tower in Towers)
        {
            if (!float.IsNaN(Front) && tower.At.Z > Front + 4) continue; var at = tower.From; float lean = 0; if (tower.Lies) (at, lean) = (Bed(tower), 1.2f); else if (tower.Age >= 0) { float t = tower.Age - 1 + sight.Blend; if (t < Warning) { lean = .22f * MathF.Pow(t / Warning, 3); at.X += .03f * MathF.Sin(t * 1.9f); } else { float f = (t - Warning) / Falling; var end = Bed(tower); at = Vector3.Lerp(at, end, f) with { Y = at.Y + (end.Y - at.Y) * f * f }; lean = .22f + f; } }
            list[tower.Seed % 4].Add(new(Pose(tower, at, lean), Piece));
        }
        // What breaks off when a block hits the ground: it jumps away from it, rolls, and stays.
        foreach (var tower in Towers)
        {
            if (tower.Fell < 0 || !float.IsNaN(Front) && tower.At.Z > Front + 4 || Vector3.DistanceSquared(tower.At, sight.Eye) > 120 * 120) continue; float t = (world.Tick - 1 - tower.Fell + sight.Blend) / 60;
            for (int i = 0; i < 26; i++)
            {
                float R(int k) => SeededNoise.At(i, (int)tower.Seed, k, 431); float a = R(1) * MathF.Tau, up = 1.2f + 4.2f * R(2), air = up / 4.9f, slide = MathF.Min(MathF.Max(0, t - air), .8f), far = tower.Size * .85f + (1 + 5.5f * R(3) * R(3)) * (MathF.Min(t, air) + .5f * slide * (1.6f - slide)), size = (.05f + .24f * R(4) * R(4) * R(4)) * tower.Size * .5f; float x = tower.At.X + MathF.Cos(a) * far, z = tower.At.Z + MathF.Sin(a) * far, high = t < air ? up * t - 4.9f * t * t : 0, turn = (MathF.Min(t, air) + slide * .5f) * (3 + 6 * R(5)); if (t < 0) continue;
                list[i % 4].Add(new(Matrix4x4.CreateScale(size, size * .7f, size * (.7f + .5f * R(6))) * Matrix4x4.CreateRotationX(turn) * Matrix4x4.CreateRotationY(R(7) * 6) * Matrix4x4.CreateTranslation(x, South.Height(x, z) + size * .35f + high, z), Piece));
            }
        }
        // The floor goes down in slabs. The powder hides most of it.
        if (!float.IsNaN(Front)) for (int i = 0; i < 46; i++) { float t = (sight.Seconds * .55f + SeededNoise.At(i, 1, 0, 7)) % 1, z = Front + 2 + 9 * SeededNoise.At(i, 2, 0, 7) + 5 * t; var (middle, half) = South.Gully(z); float x = middle + (SeededNoise.At(i, 3, 0, 7) * 2 - 1) * half, s = .5f + 1.5f * SeededNoise.At(i, 4, 0, 7); list[i % 4].Add(new(Matrix4x4.CreateScale(s * 1.4f, s * .7f, s) * Matrix4x4.CreateRotationZ(t * 2.6f * (i % 2 == 0 ? 1 : -1)) * Matrix4x4.CreateRotationX(t * 1.7f) * Matrix4x4.CreateTranslation(x, South.Slope(z) + 1.2f * MathF.Sin(t * 2.5f) - 14 * t * t, z), Piece)); }
        for (int k = 0; k < 4; k++) if (list[k].Count > 0) scene.Batches.Add(new(_ice[k], [.. list[k]]) { Id = "ice_tower" });
        foreach (var tower in Towers) { if (tower.Age == 1 || tower.Age > 1 && tower.Age < 12 && _drawn != (int)tower.Seed + 1000) { _drawn = (int)tower.Seed + 1000; var crumbs = new ParticleEmitter(Crumbs with { Duration = 2 }, tower.Seed + 1, tower.From - new Vector3(0, tower.Size, 0), sight.Seconds); _dust.Add(crumbs); } if (tower.Lies && tower.Age == Warning + Falling) { tower.Age++; _dust.Add(new(Cloud, tower.Seed + 90, tower.At + Vector3.UnitY, sight.Seconds)); } }
        if (!float.IsNaN(Front)) { _wall ??= new(Wall, 3, new(0, South.Slope(Front), Front), sight.Seconds); _wall.Position = new(South.Gully(Front).Middle, South.Slope(Front) + .5f, Front + 5); _wall.Advance(sight.Seconds); _wall.Draw(scene); }
        foreach (var dust in _dust) { dust.Advance(sight.Seconds); dust.Draw(scene); } float now = sight.Seconds; _dust.RemoveAll(d => d.Finished(now));
    }
}
