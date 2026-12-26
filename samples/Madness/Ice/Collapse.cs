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
        public int Age = -1, Began = -1, Fell = -1; /// <summary>The crack around it in the wall: from where to where, the way out of the ice, how wide, and when it opens, from 0 to 1.</summary>
        public (Vector3 From, Vector3 To, Vector3 Out, float Wide, float When)[]? Crack; /// <summary>The hollow that stays in the wall.</summary>
        public Mesh? Scar; public (Vector3 Of, float High) Rest; public bool Lies; public bool Aimed; public float Turn; }
    public List<Tower> Towers { get; } = [];
    /// <summary>The middle of the mouth of the round hole.</summary>
    public Vector3 Mouth => barrier.Hole;
    /// <summary>Everything south of this has gone, or not a number before it begins.</summary>
    public float Front { get; private set; } = float.NaN;
    public const int Warning = 70, Falling = 66;
    private Level _level = null!; private Mesh[] _ice = []; private Mesh? _island; private static readonly Vector4 Piece = new(0, 0, 0, 1); private readonly List<ParticleEmitter> _dust = []; private int _drawn;
    /// <summary>The block that splits the gully in two: a short narrow way on its left, and a wide one with deep snow on its right.</summary>
    public static readonly Vector3 Island = new(South.Gully(-292).Middle - 2.5f, 0, -292);

    public override void Lay(World world, Level level)
    {
        _level = level; Stars.Clear(); _breath = null; Tower[] torn = [.. Towers]; Towers.Clear(); Front = float.NaN; _closed = false; _powder = null; float z = -152; for (int i = 0; z > -400; i++) { var (middle, half) = South.Gully(z); float side = SeededNoise.At(i, 1, 0, 401) < .5f ? -1 : 1, across = side * half * (.1f + .62f * SeededNoise.At(i, 2, 0, 401)); if (MathF.Abs(z - Island.Z) > 17 && MathF.Abs(z - South.HoleZ) > 13) Towers.Add(new() { At = new(middle + across, 0, z), From = new(middle + side * (half + 2), South.Slope(z) + MathF.Min(8, (South.Top - South.Slope(z)) * .5f) + 3, z - 2), Size = 1.5f + 1.5f * SeededNoise.At(i, 3, 0, 401), Seed = (uint)i, Aimed = i % 3 == 1, Turn = i * 1.7f }); z -= 9 + 9 * SeededNoise.At(i, 4, 0, 401); }
        foreach (var tower in Towers)
        {
            // It stands half out of the wall, where one can see it, before it breaks.
            tower.At.Y = South.Height(tower.At.X, tower.At.Z); var (on, way) = barrier.Skin(tower.From.Z, tower.From.X < South.Gully(tower.From.Z).Middle, tower.From.Y); tower.From = on - way * (tower.Size * .42f);
        }
        for (int i = 0; i < torn.Length; i++) (Towers[i].Crack, Towers[i].Scar) = (torn[i].Crack, torn[i].Scar);
        float floor = South.Height(Island.X, Island.Z); level.Solid([RigidShape.Box(new(3.0f, 7, 8.6f))], new(Island.X, floor + 4, Island.Z), null, Stuff.Ice);
    }
    // A block as it lies or falls, the same for the eye and for whoever runs into it.
    private static Matrix4x4 Pose(Tower tower, Vector3 at, float lean) => Matrix4x4.CreateScale(tower.Size, tower.Size * (1 + .3f * SeededNoise.At((int)tower.Seed, 8)), tower.Size) * Matrix4x4.CreateFromQuaternion(Turn(Vector3.UnitZ, (tower.From.X > tower.At.X ? 1 : -1) * lean)) * Matrix4x4.CreateFromQuaternion(Turn(Vector3.UnitY, -tower.Turn)) * Matrix4x4.CreateTranslation(at);
    // Where its middle comes to rest: its lowest corners are pressed into the snow.
    private static Vector3 Bed(Tower tower) { if (tower.Rest.Of == tower.At) return tower.At + new Vector3(0, tower.Rest.High, 0); var pose = Pose(tower, default, 1.2f); float low = 0; foreach (var p in Hull(tower.Seed % 4)) low = MathF.Min(low, Vector3.Transform(p, pose).Y); tower.Rest = (tower.At, -low - .58f * tower.Size); return tower.At + new Vector3(0, tower.Rest.High, 0); }
    // A line runs from above the block down both of its sides, in short crooked pieces, and a few run away from it into the wall.
    private void Tear(Tower tower)
    {
        var list = new List<(Vector3, Vector3, Vector3, float, float)>(); bool west = tower.From.X < South.Gully(tower.From.Z).Middle; float R(int i, int k) => SeededNoise.At(i, (int)tower.Seed, k, 433);
        Vector2 Edge(float a, float far, int i) { float reach = tower.Size * far * (.92f + .34f * R(i, 1)); return new(tower.From.Z + reach * MathF.Sin(a) + (R(i, 2) - .5f) * .25f * tower.Size, MathF.Max(tower.At.Y + .3f, tower.From.Y + reach * 1.15f * MathF.Cos(a))); }
        (Vector3 At, Vector3 Out) On(float a, float far, int i) { var e = Edge(a, far, i); return barrier.Skin(e.X, west, e.Y); }
        // The wall keeps its shape, so the hollow is a thin skin on it that is shaded like a bowl: old ice that has not seen the sun yet.
        var rim = new Vector2[31]; for (int k = -15; k <= 15; k++) rim[k + 15] = Edge(k * .2f, 1.03f, k); var middle = new Vector2(tower.From.Z, tower.From.Y); var scar = new Shape(); const int rings = 7;
        for (int j = 0; j <= rings; j++) for (int k = 0; k <= rim.Length; k++)
        {
            float f = j / (float)rings; var to = rim[k % rim.Length] - middle; var here = middle + to * f; var (at, way) = barrier.Skin(here.X, west, here.Y); float rough = FloeShape.Murk(here * (1.7f / tower.Size), 3, 435) - .5f, deep = f * f * 1.15f; var along = new Vector3(0, to.Y, to.X); along /= MathF.Max(.01f, along.Length());
            var slant = Vector3.Normalize(way - along * deep + new Vector3(0, rough * 1.3f, rough * .9f)); scar.Point(at + way * (.05f + .16f * (1 - f * f) + .12f * rough), slant, new(here.X, here.Y), new(0, MathF.Min(1, .86f + .3f * rough), 0, Math.Clamp(.62f + .30f * (1 - f) - .28f * f * MathF.Max(0, along.Y), .3f, 1)));
        }
        uint row = (uint)rim.Length + 1; for (uint j = 0; j < rings; j++) for (uint k = 0; k + 1 < row; k++) { uint a = j * row + k, b = a + row; if (west) { scar.Face(a, b, b + 1); scar.Face(a, b + 1, a + 1); } else { scar.Face(a, b + 1, b); scar.Face(a, a + 1, b + 1); } }
        tower.Scar = scar.Build(Looks.Cliff).Drawn();
        for (int side = -1; side <= 1; side += 2)
        {
            var was = On(0, 1.05f, 0); for (int k = 1; k <= 13; k++)
            {
                var now = On(side * k * .2f, 1.05f, side * k); list.Add((was.At, now.At, was.Out, tower.Size * (.045f + .05f * R(side * k, 3)) * (1.15f - k * .06f), k * .05f));
                if (k % 4 == 1) { var from = now; for (int b = 1; b < 5; b++) { var to = On(side * (k * .2f + b * .05f), 1.05f + b * .30f, side * k * 17 + b); list.Add((from.At, to.At, from.Out, tower.Size * .035f * (1 - b * .19f), k * .05f + b * .07f)); from = to; } }
                was = now;
            }
        }
        tower.Crack = [.. list];
    }
    private Mesh? _gap; private bool _closed;
    private static readonly Vector3[]?[] _hulls = new Vector3[4][];
    private static Vector3[] Hull(uint kind) => _hulls[kind] ??= FloeShape.Corners(new(.86f, 1, .86f), kind * 41 + 40);
    public void Begin(float z) => Front = _wasFront = z;
    private float _wasFront;
    /// <summary>It is over. What has not fallen lies too, and the powder still stands over the gully for a while.</summary>
    public void Close(World world) { if (_closed) return; (_closed, Front) = (true, float.NaN); foreach (var t in Towers) if (!t.Lies) (t.Lies, t.Age, t.Fell) = (true, Warning + Falling + 1, world.Tick - 9000); }
    private static readonly ParticleEffect Powder = new() { Capacity = 260, Rate = 9, Duration = 70, Lifetime = new(14, 26), Shape = ParticleShape.Box, ShapeSize = new(16, 6, 110), Direction = Vector3.UnitY, Spread = .5f, Speed = new(1.2f, 3.4f), Drag = .1f, Size = new(12, 22), SizeCurve = new(.5f, 1, 1.6f, 2.2f), Opacity = new(0, .5f, .3f, 0), StartColor = new(.86f, .90f, .95f), EndColor = new(.88f, .91f, .95f), Look = ParticleLook.Puff };
    private ParticleEmitter? _powder;
    /// <summary>Begin again after a fall of the player. What lay across the way is there from the start then.</summary>
    public override void Tick(World world)
    {
        _wasFront = Front; if (float.IsNaN(Front)) return; var team = (world.Role as Sledge)?.Team; float at = team?.At.Z ?? world.Hero.Feet.Z, gap = Front - at;
        // It gains on a slow driver and lets a fast one feel it.
        if (at > -418 && Front > -402) Front -= (gap > 46 ? 11 : gap > 22 ? 7.2f : gap > 12 ? 5.4f : 3.6f) * World.Dt; if (gap < 0 && Front > -400) world.Lose("fell"); if (world.Tick % 24 == 0 && gap < 70) world.Say("rumble", new(at > -300 ? 0 : 4, South.Slope(Front), Front), Vector3.UnitY, Math.Clamp(1.4f - gap / 50, .2f, 1.4f), "ice");
        // Bare ice takes the weight badly. It cracks under the runners, and the cracks run on beside them.
        if (team is { Glides: > .6f, Speed: > 2 } && (Stars.Count == 0 || Length(Stars[^1].At - team.At) > 3.4f)) { Stars.Add((team.At, world.Tick)); world.Say("crack", team.At, Vector3.UnitY, .5f, "runner"); }
        foreach (var tower in Towers)
        {
            if (tower.Age < 0) { if (tower.At.Z > at - 31 && tower.At.Z < at - 8 && !tower.Lies) { (tower.Age, tower.Began) = (0, world.Tick); if (tower.Aimed && team != null) { var way = team.Lead; var (middle, half) = South.Gully(tower.At.Z); tower.At.X = Math.Clamp(way.X, middle - half * .7f, middle + half * .7f); tower.At.Y = South.Height(tower.At.X, tower.At.Z); } world.Say("crack", tower.From, Vector3.UnitY, 1.4f, "tower"); } continue; }
            if (tower.Lies) continue; tower.Age++; if (tower.Age == 48) world.Say("crack", tower.From, Vector3.UnitY, .8f, "tower"); if (tower.Age < Warning + Falling) continue;
            tower.Lies = true; tower.Fell = world.Tick; var pose = Pose(tower, Bed(tower), 1.2f); var hull = Hull(tower.Seed % 4); var points = new Vector3[hull.Length]; for (int i = 0; i < points.Length; i++) points[i] = Vector3.Transform(hull[i], pose) - tower.At; _level.Solid([RigidShape.Convex(ConvexHull.FromPoints(points))], tower.At, null, Stuff.Ice); world.Say("impact", tower.At, Vector3.UnitY, 3, "tower", "ice");
            if (team == null) continue; team.Dodge(_level, tower.At, tower.Size + .8f); float x = team.At.X - tower.At.X, z = team.At.Z - tower.At.Z, far = MathF.Sqrt(x * x + z * z); if (far < tower.Size + .9f) { world.Wound(.35f, tower.At); team.Tip(world, x); } 
        }
    }
    /// <summary>Where the ice cracked under the sledge, and when.</summary>
    public List<(Vector3 At, int Tick)> Stars { get; } = [];
    private void Splits(List<Instance> gaps, World world, in Sight sight)
    {
        for (int n = 0; n < Stars.Count; n++)
        {
            var (at, tick) = Stars[n]; if (Vector3.DistanceSquared(at, sight.Eye) > 60 * 60 || !float.IsNaN(Front) && at.Z > Front) continue; float t = (world.Tick - 1 - tick + sight.Blend) / 60, grown = 1 - MathF.Exp(-MathF.Max(0, t) * 9); float R(int i, int k) => SeededNoise.At(i, n, k, 437);
            for (int arm = 0; arm < 7; arm++)
            {
                float turn = (arm + .8f * R(arm, 1)) * MathF.Tau / 7, reach = (1.3f + 4.2f * R(arm, 2) * R(arm, 3)) * grown; var from = at; for (int k = 0; k < 5; k++)
                {
                    turn += (R(arm * 9 + k, 4) - .5f) * 1.1f; var (s, c) = MathF.SinCos(turn); var to = from + new Vector3(c, 0, s) * (reach / 5); if (South.Slick(to.X, to.Z) < .45f) break; to.Y = South.Height(to.X, to.Z); var along = (to - from) * .56f; var side = Vector3.Normalize(new(-along.Z, 0, along.X)) * (.006f + .020f * (1 - k / 5f) * R(arm, 5)); var middle = (from + to) / 2;
                    gaps.Add(new(new(side.X, side.Y, side.Z, 0, 0, .006f, 0, 0, along.X, along.Y, along.Z, 0, middle.X, middle.Y + .012f, middle.Z, 1), new(.72f, .84f, .90f, 1))); from = to;
                }
            }
        }
    }
    // The hole breathes out: a slow push of cold air with grains of ice in it, and then nothing for a while.
    private static readonly ParticleEffect Breath = new() { Capacity = 160, Rate = 46, Duration = 1.9f, Lifetime = new(1.6f, 3.2f), Shape = ParticleShape.Sphere, ShapeSize = new(1.5f, 1.3f, 1.5f), Direction = -South.HoleWay, Spread = .28f, Speed = new(3, 6.5f), Gravity = new(0, -.12f, 0), Drag = .9f, Size = new(1.2f, 2.6f), SizeCurve = new(.4f, 1, 1.7f, 2.4f), Opacity = new(0, .30f, .16f, 0), StartColor = new(.80f, .87f, .94f), EndColor = new(.86f, .90f, .95f), Look = ParticleLook.Puff };
    private ParticleEmitter? _breath; private int _breaths;
    /// <summary>The way that somebody takes who sees the towers lean, for the one who plays by itself.</summary>
    public Vector3 Course(Vector3 at)
    {
        float z = at.Z - 13; if (z < -424) return new(0, 0, -440); z = MathF.Min(z, South.Front - 9); var (left, right) = barrier.Free(z); float middle = (left + right) / 2, half = (right - left) / 2, best = 0, most = float.MinValue; for (float a = -.72f; a <= .73f; a += .12f) { float x = middle + a * half, room = -MathF.Abs(x - at.X) * .12f - MathF.Abs(a) * .8f; foreach (var t in Towers) if ((t.Lies || t.Age >= 0) && t.At.Z < at.Z + 1 && t.At.Z > z - 8) { float along = (at.Z - t.At.Z) / 13, on = at.X + (x - at.X) * Math.Clamp(along, 0, 1.4f); room -= MathF.Max(0, t.Size + 2.4f - MathF.Abs(on - t.At.X)) * 3; } if (at.Z > Island.Z - 9 && z < Island.Z + 14) room -= MathF.Max(0, 5.2f - MathF.Abs(x - Island.X)) * 3 + (x > Island.X ? 3 : 0); if (room > most) (most, best) = (room, x); } return new(best, 0, z);
    }

    public override IEnumerable<float> Load(World world)
    {
        _ice = new Mesh[4]; _dust.Clear(); _wall = null; _drawn = 0; for (int k = 0; k < 4; k++) { var s = new Shape(); FloeShape.Block(s, new(.86f, 1, .86f), (uint)k * 41 + 40, 16, 2.2f); _ice[k] = s.Build(Looks.Cliff).Drawn(); yield return .2f * k; }
        var island = new Shape(); FloeShape.Block(island, new(3.15f, 9.2f, 8.8f), 77, 18); _island = island.Build(Looks.Cliff).Drawn(); foreach (var tower in Towers) { Tear(tower); yield return .8f; } _gap = Geometry.Hull(ConvexHull.Ellipsoid(Vector3.One), new PbrMaterial(Vector4.One, 0, .9f));
    }
    private static readonly ParticleEffect Cloud = new() { Capacity = 90, Rate = 0, Bursts = [new(0, 26)], Lifetime = new(1.6f, 4.2f), Shape = ParticleShape.Sphere, ShapeSize = new(1.6f, .6f, 1.6f), Direction = Vector3.UnitY, Spread = 1.4f, Speed = new(1.5f, 7), Gravity = new(0, -.9f, 0), Drag = 1.6f, Size = new(1.6f, 3.8f), SizeCurve = new(.4f, 1, 1.7f, 2.4f), Opacity = new(.65f, .5f, .22f, 0), StartColor = new(.86f, .90f, .95f), EndColor = new(.86f, .90f, .95f), Look = ParticleLook.Puff };
    private static readonly ParticleEffect Wall = new() { Capacity = 420, Rate = 95, Lifetime = new(2.6f, 5.5f), Shape = ParticleShape.Box, ShapeSize = new(34, 3, 7), Direction = Vector3.Normalize(new(0, 1, -.35f)), Spread = .7f, Speed = new(2.5f, 9), Gravity = new(0, -.7f, 0), Drag = .9f, Size = new(4, 9), SizeCurve = new(.4f, 1, 1.6f, 2.2f), Opacity = new(.0f, .62f, .34f, 0), StartColor = new(.84f, .885f, .94f), EndColor = new(.86f, .90f, .95f), Look = ParticleLook.Puff };
    private static readonly ParticleEffect Crumbs = new() { Capacity = 120, Rate = 60, Lifetime = new(.7f, 1.5f), Shape = ParticleShape.Box, ShapeSize = new(2, .6f, 2), Direction = -Vector3.UnitY, Spread = .4f, Speed = new(.2f, 2), Size = new(.08f, .34f), Opacity = new(.8f, .8f, .6f, 0), StartColor = new(.86f, .90f, .95f), EndColor = new(.86f, .90f, .95f), Look = ParticleLook.Lit };
    private ParticleEmitter? _wall; private readonly List<Instance>[] _list = [[], [], [], []]; private readonly List<Instance> _gaps = [];

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_closed) { _powder ??= new(Powder, 5, new(-3, South.Top - 4, -255), sight.Seconds - 20); _powder.Wind = new(world.Air.Wind.X, 0, world.Air.Wind.Y); _powder.Advance(sight.Seconds); _powder.Draw(scene); }
        if (_ice.Length == 0 || sight.Eye.Z > -20 && float.IsNaN(Front)) return; var list = _list; foreach (var some in list) some.Clear(); float floor = South.Height(Island.X, Island.Z);
        if (_island != null) scene.Batches.Add(new(_island, [new(Matrix4x4.CreateTranslation(Island.X, floor + 3.6f, Island.Z), Piece)]) { StaticTransforms = true, Id = "ice_tower" });
        foreach (var tower in Towers)
        {
            if (!float.IsNaN(Front) && tower.At.Z > Front + 4) continue; var at = tower.From; float lean = 0; if (tower.Lies) (at, lean) = (Bed(tower), 1.2f); else if (tower.Age >= 0) { float t = tower.Age - 1 + sight.Blend; if (t < Warning) { lean = .22f * MathF.Pow(t / Warning, 3); at.X += .03f * MathF.Sin(t * 1.9f); } else { float f = (t - Warning) / Falling; var end = Bed(tower); at = Vector3.Lerp(at, end, f) with { Y = at.Y + (end.Y - at.Y) * f * f }; lean = .22f + f; } }
            list[tower.Seed % 4].Add(new(Pose(tower, at, lean), Piece));
        }
        // The crack opens first, then small pieces fall out of it, then the block.
        var gaps = _gaps; gaps.Clear(); Splits(gaps, world, sight); foreach (var tower in Towers)
        {
            if (tower.Began < 0 || tower.Crack == null || !float.IsNaN(Front) && tower.At.Z > Front + 4 || Vector3.DistanceSquared(tower.From, sight.Eye) > 140 * 140) continue; float t = world.Tick - 1 - tower.Began + sight.Blend, done = t / (Warning * .8f);
            foreach (var (from, to, way, wide, when) in tower.Crack!)
            {
                float open = Math.Clamp((done - when) * 2.2f, 0, 1); if (open <= 0) continue; var along = to - from; float far = along.Length(); if (far < .01f) continue; along /= far; var across = Vector3.Normalize(Vector3.Cross(way, along)); var up = Vector3.Cross(along, across); var middle = Vector3.Lerp(from, to, .5f * MathF.Min(1, open * 3)); float half = far * .62f * MathF.Min(1, open * 3); across *= wide * open * .8f; up *= .08f; along *= half;
                gaps.Add(new(new(across.X, across.Y, across.Z, 0, up.X, up.Y, up.Z, 0, along.X, along.Y, along.Z, 0, middle.X, middle.Y, middle.Z, 1), new(.018f, .085f, .135f, 1)));
                // Along its edges the ice is crushed to white grains, here more, there less, and in places not at all.
                float much = SeededNoise.At(gaps.Count, (int)tower.Seed, 3, 436), side = SeededNoise.At(gaps.Count, (int)tower.Seed, 4, 436) - .5f; if (much < .14f) continue; middle += across * side * 1.3f; across *= 1.05f + 3.1f * much * much; along *= .55f + .5f * SeededNoise.At(gaps.Count, (int)tower.Seed, 5, 436); up *= .45f; gaps.Add(new(new(across.X, across.Y, across.Z, 0, up.X, up.Y, up.Z, 0, along.X * .96f, along.Y * .96f, along.Z * .96f, 0, middle.X, middle.Y, middle.Z, 1), new(.46f, .60f, .70f, 1)));
            }
            if (t >= Warning) scene.Batches.Add(new(tower.Scar!, [new(Matrix4x4.Identity, Piece)]) { StaticTransforms = true, Passes = RenderPass.Color, Id = "ice_scar" });
            for (int i = 0; i < 12; i++)
            {
                float R(int k) => SeededNoise.At(i, (int)tower.Seed, k, 434); float fall = (t - 22 - 58 * R(1)) / 60; if (fall < 0) continue; var (at, _, way, _, _) = tower.Crack[i * 5 % tower.Crack.Length]; float size = tower.Size * (.05f + .13f * R(2) * R(2)), x = at.X + way.X * (.3f + 1.3f * MathF.Min(fall, 1.6f) * R(3)), z = at.Z + way.Z * (.3f + 1.3f * MathF.Min(fall, 1.6f) * R(3)), ground = South.Height(x, z) + size * .3f, y = MathF.Max(ground, at.Y - 4.9f * fall * fall), turn = MathF.Min(fall, 1.6f) * (4 + 5 * R(4));
                list[i % 4].Add(new(Matrix4x4.CreateScale(size, size * .7f, size * (.7f + .6f * R(5))) * Matrix4x4.CreateRotationX(turn) * Matrix4x4.CreateRotationY(R(6) * 6) * Matrix4x4.CreateTranslation(x, y, z), Piece));
            }
        }
        if (gaps.Count > 0) scene.Batches.Add(new(_gap!, [.. gaps]) { StaticTransforms = true, Passes = RenderPass.Color, Id = "ice_crack" });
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
        if (!float.IsNaN(Front)) for (int i = 0; i < 46; i++) { float t = (sight.Seconds * .55f + SeededNoise.At(i, 1, 0, 7)) % 1, z = _wasFront + (Front - _wasFront) * sight.Blend + 2 + 9 * SeededNoise.At(i, 2, 0, 7) + 5 * t; var (middle, half) = South.Gully(z); float x = middle + (SeededNoise.At(i, 3, 0, 7) * 2 - 1) * half, s = .5f + 1.5f * SeededNoise.At(i, 4, 0, 7); list[i % 4].Add(new(Matrix4x4.CreateScale(s * 1.4f, s * .7f, s) * Matrix4x4.CreateRotationZ(t * 2.6f * (i % 2 == 0 ? 1 : -1)) * Matrix4x4.CreateRotationX(t * 1.7f) * Matrix4x4.CreateTranslation(x, South.Slope(z) + 1.2f * MathF.Sin(t * 2.5f) - 14 * t * t, z), Piece)); }
        for (int k = 0; k < 4; k++) if (list[k].Count > 0) scene.Batches.Add(new(_ice[k], [.. list[k]]) { Id = "ice_tower" });
        foreach (var tower in Towers) { if (tower.Age == 1 || tower.Age > 1 && tower.Age < 12 && _drawn != (int)tower.Seed + 1000) { _drawn = (int)tower.Seed + 1000; var crumbs = new ParticleEmitter(Crumbs with { Duration = 2 }, tower.Seed + 1, tower.From - new Vector3(0, tower.Size, 0), sight.Seconds); _dust.Add(crumbs); } if (tower.Lies && tower.Age == Warning + Falling) { tower.Age++; _dust.Add(new(Cloud, tower.Seed + 90, tower.At + Vector3.UnitY, sight.Seconds)); } }
        if (!float.IsNaN(Front)) { _wall ??= new(Wall, 3, new(0, South.Slope(Front), Front), sight.Seconds); _wall.Position = new(South.Gully(Front).Middle, South.Slope(Front) + .5f, Front + 5); _wall.Advance(sight.Seconds); _wall.Draw(scene); }
        if (sight.Eye.Z < -140 && (float.IsNaN(Front) || South.HoleZ < Front) && MathF.Abs(sight.Eye.Z - South.HoleZ) < 70) { int now_ = (int)(sight.Seconds / 4.6f); if (_breath == null || now_ != _breaths) { _breaths = now_; _breath = new(Breath, (uint)now_ + 200, barrier.Hole + South.HoleWay * 2, sight.Seconds); } _breath.Advance(sight.Seconds); _breath.Draw(scene); }
        foreach (var dust in _dust) { dust.Advance(sight.Seconds); dust.Draw(scene); } float now = sight.Seconds; _dust.RemoveAll(d => d.Finished(now));
    }
}
