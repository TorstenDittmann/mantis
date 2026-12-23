using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Layout;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>The burnt chapel: what stands in the way, its two doors, and the picture.</summary>
internal sealed class Chapel
{
    // ---- solids
    private int _southDoor, _northDoor;
    private bool _open, _free;

    public void Lay(Level level)
    {
        (_open, _free) = (level.Facts.Contains("chapel-open"), level.Facts.Contains("hall-open")); (_south, _north, _wasSouth, _wasNorth) = (_open ? 1 : 0, _free ? 1 : 0, _open ? 1 : 0, _free ? 1 : 0);
        const float half = ChapelHalf, wall = half + 1, n = ChapelNorth, s = ChapelSouth, door = ChapelPlan.DoorHalf, north = ChapelPlan.NorthHalf;
        // The floor leaves a hole for the crypt's stairs.
        level.Box(-half, CryptStones.ShaftWest, CryptCeiling, 0, n, s); level.Box(CryptStones.ShaftEast, half, CryptCeiling, 0, n, s); level.Box(CryptStones.ShaftWest, CryptStones.ShaftEast, CryptCeiling, 0, CryptStones.ShaftSouth, s); level.Box(CryptStones.ShaftWest, CryptStones.ShaftEast, CryptCeiling, 0, n, CryptNorth);
        level.Box(-wall, -half, 0, Gallery, n, s); level.Box(-wall, -half, Gallery + 3, ChapelTall, n, s); level.Box(-wall, -half, Gallery, Gallery + 3, n, RoofBridgeZ - RoofBridgeHalf); level.Box(-wall, -half, Gallery, Gallery + 3, RoofBridgeZ + RoofBridgeHalf, s); level.Box(half, wall, 0, ChapelTall, n, s);
        // Benches run along the side walls.
        level.Box(-half, -half + .40f, 0, .5f, n, s); level.Box(half - .40f, half, 0, .5f, n, s);
        // The ends, with their doors. A door is a solid until it opens.
        foreach (var (z0, z1, wide, tall) in ((float, float, float, float)[])[(s, s + 1, door, 5), (n - 1, n, north, 4)]) { level.Box(-half, -wide, 0, ChapelTall, z0, z1); level.Box(wide, half, 0, ChapelTall, z0, z1); level.Box(-wide, wide, tall, ChapelTall, z0, z1); }
        _southDoor = level.Box(-door, door, 0, 5, s + .35f, s + .62f); if (_open) Unlock(level, _southDoor); _northDoor = level.Box(-north, north, 0, 4, n - .62f, n - .40f); if (_free) Unlock(level, _northDoor);
        // The galleries with their rails, and the way down over the fallen roof.
        level.Box(-half, -half + GalleryDeep + .2f, Gallery - .45f, Gallery, n, s); level.Box(half - GalleryDeep - .2f, half, Gallery - .45f, Gallery, ChapelPlan.FallenSouth, s); level.Box(half - GalleryDeep - .2f, half, Gallery - .45f, Gallery, n, n + 2.9f);
        void Rail(int side, float from, float to) => level.Box(side * ChapelPlan.ArcadeX - .11f, side * ChapelPlan.ArcadeX + .11f, Gallery, Gallery + 1.0f, to, from); Rail(-1, s, -17.35f); Rail(-1, -20.6f, n); Rail(1, s, ChapelPlan.FallenSouth + .6f);
        level.Slope(ChapelPlan.SlideWest - .15f, ChapelPlan.SlideEast + .05f, ChapelPlan.SlideFoot, ChapelPlan.SlideTop, 0, Gallery);
        for (float z = ChapelPlan.SlideFoot + .9f; z < ChapelPlan.SlideTop - 7; z += .5f) { float up = (z - ChapelPlan.SlideFoot) / (ChapelPlan.SlideTop - ChapelPlan.SlideFoot) * Gallery - .36f; level.Box(ChapelPlan.SlideWest + .1f, ChapelPlan.SlideEast - .1f, Max(0, up - .5f), up, z, z + .5f); }
        // Columns, the saint on the ground, the wall around the stairs, the loft and the brazier.
        foreach (var (side, z) in ChapelStones.Columns) { float x = side * ChapelPlan.ArcadeX; level.Box(x - .45f, x + .45f, 0, .21f, z - .45f, z + .45f); level.Box(x - .38f, x + .38f, 0, .5f, z - .38f, z + .38f); level.Box(x - .29f, x + .29f, .5f, Gallery - .5f, z - .29f, z + .29f); }
        var saint = ChapelStones.Fallen; level.Box(saint.X - .50f, saint.X + .50f, 0, .69f, saint.Z - .50f, saint.Z + .50f); level.Box(saint.X - .32f, saint.X + .32f, .69f, 2.9f, saint.Z - .32f, saint.Z + .32f);
        foreach (float x in (float[])[5.87f, 8.13f]) level.Box(x - .12f, x + .12f, 0, .92f, CryptNorth, CryptStones.ShaftSouth); level.Box(5.75f, 8.25f, 0, .92f, -27.98f, -27.76f);
        level.Box(-ChapelPlan.LoftHalf, ChapelPlan.LoftHalf, ChapelPlan.Loft - .4f, ChapelPlan.Loft + .95f, n, n + ChapelPlan.LoftDeep);
        foreach (var (name, at, _) in Braziers) if (name == "chapel") level.Box(at.X - .36f, at.X + .36f, 0, 1.05f, at.Z - .36f, at.Z + .36f); foreach (int side in (int[])[-1, 1]) level.Box(side * 2.75f - .10f, side * 2.75f + .10f, 0, 1.6f, -39.05f, -38.85f);
    }
    private static void Unlock(Level level, int door) => level.Solids[door] = Level.Nowhere;

    // ---- play
    private float _south, _north, _wasSouth, _wasNorth; private int _lifted;
    public void Reset() { _south = _north = _wasSouth = _wasNorth = 0; _lifted = 0; }
    public void Tick(World world)
    {
        (_wasSouth, _wasNorth) = (_south, _north);
        // The bar goes first, then somebody has to pull.
        if (_open && _lifted > 0) { _lifted++; if (_lifted == 34) world.Say("door", new(0, 1.4f, ChapelSouth + .5f), -Vector3.UnitZ, .8f); if (_lifted > 34) _south = Min(1, _south + 1 / 150f); }
        if (!_free && world.Facts.Contains("hall-open")) { _free = true; Unlock(world.Level, _northDoor); world.Say("door", new(0, 2, ChapelNorth - .5f), -Vector3.UnitZ, 1); }
        if (_free) _north = Min(1, _north + 1 / 190f);
    }
    private bool Near(Vector3 feet) => !_open && Abs(feet.X) < 1.6f && feet.Z < ChapelSouth + .1f && feet.Z > ChapelSouth - 1.9f && Abs(feet.Y) < .5f;
    public string? Offer(Vector3 feet) => Near(feet) ? "Lift the bar" : null;
    public void Use(World world, Vector3 feet)
    {
        if (!Near(feet)) return; _open = true; _lifted = 1; world.Facts.Add("chapel-open"); world.Level.Facts.Add("chapel-open"); Unlock(world.Level, _southDoor); world.Say("break", new(0, 1.3f, ChapelSouth + .4f), -Vector3.UnitZ, .35f);
    }

    // ---- picture
    private readonly Stonework _stones = new(), _stairs = new(); private readonly Dictionary<string, Carving> _kit = []; private readonly List<Batch> _glass = [];
    private void Build()
    {
        foreach (string name in (string[])["hall", "rubble", "chapel", "ante", "crypt"]) foreach (var (part, piece) in Fittings.Load(name)) _kit[part] = piece.With(Finish.Chapel); foreach (string name in (string[])["fittings", "woodwork", "wreck"]) foreach (var (part, piece) in Fittings.Load(name)) _kit[part] = piece.With(Finish.Fitting); foreach (var (part, piece) in Fittings.Load("mural")) _kit[part] = piece.With(Finish.Murals[part[^1] - '0']);
        foreach (var piece in ChapelStones.All) _stones.Set(piece.Cell, new(_kit[piece.Name], piece.Place, piece.Tint)); foreach (var piece in ChapelStones.Stairs) _stairs.Set(0, new(_kit[piece.Name], piece.Place, piece.Tint));
        _glass.Add(ChapelSnow.Build());
        // Splinters of painted glass still hang in the windows.
        const float k = Small; var windows = new List<Instance>[] { [], [] }; foreach (int side in (int[])[-1, 1]) foreach (float z in ChapelPlan.Windows) if (side > 0 || z < -16) windows[ChapelStones.Broken(side, z)].Add(new(CreateScale(k) * CreateTranslation(0, ChapelPlan.WindowSpring - 12.06f * k, -.56f) * CreateRotationY(side < 0 ? PI / 2 : -PI / 2) * CreateTranslation(side * ChapelHalf, 0, z), Vector4.One));
        for (int i = 0; i < 2; i++) _glass.Add(new(Finish.Glass($"lancet{i + 2}", new(-1.5f, 4.9f), new(1.5f, 15.119f)), [.. windows[i]]) { Passes = RenderPass.Color });
        const float g = ChapelPlan.GreatHalf / 1.45f; _glass.Add(new(Finish.Glass("lancet4", new(-1.5f, 4.9f), new(1.5f, 15.119f)), [new(CreateScale(g) * CreateTranslation(0, ChapelPlan.GreatSpring - 12.06f * g, -.56f) * CreateRotationY(PI) * CreateTranslation(0, 0, ChapelSouth), Vector4.One)]) { Passes = RenderPass.Color });
    }
    /// <summary>The size of the chapel's windows next to those of the hall, for which the glass was painted.</summary>
    private const float Small = ChapelPlan.WindowHalf / 1.45f;

    /// <summary>Whether the eye can look into the chapel: from inside, through its windows and doors, or up the crypt's stairs.</summary>
    public static bool Sees(Vector3 eye) => eye.Y < -1.2f ? eye.Z < CryptStones.ShaftSouth + 14 && eye.X is > 3 and < 11 : eye.Z < 30 && (eye.Z > AnteNorth - 1 || eye.Z > HallNorth && Abs(eye.X) < HallHalf && eye.Y < HallTall);
    /// <summary>Whether one can see through the open northern door into the great hall.</summary>
    public bool Through(Vector3 eye) => _free && eye.Z < ChapelSouth && Abs(eye.X) < ChapelHalf && eye.Y > -.5f;
    /// <summary>From the floor of the ward nothing of the chapel shows while its door is shut: the walls hide the side windows, and the front window lets no eye through. The same holds on the western wall and on the climb to it.</summary>
    public bool Hidden(Vector3 eye) => _south == 0 && _wasSouth == 0 && eye.Z > ChapelSouth + 1.5f && eye.Y > -1.2f && eye.Y < (eye.X < -ChapelHalf ? 12.5f : 6);
    private static float Ease(float t) => t * t * (3 - 2 * t);
    private readonly bool[] _broken = new bool[ChapelStones.Pews.Length];
    public void Draw(Scene scene, World world, Wreck wreck, in Sight sight)
    {
        if (_kit.Count == 0) Build();
        for (int i = 0; i < _broken.Length; i++) if (_broken[i] != wreck.Gone[i]) { _broken[i] = !_broken[i]; var pew = ChapelStones.Benches[i]; var block = new Block(_kit[pew.Name], pew.Place, pew.Tint); if (_broken[i]) _stones.Take(pew.Cell, block); else _stones.Set(pew.Cell, block); }
        wreck.Draw(scene, _kit, sight); _stones.AppendTo(scene); scene.Batches.AddRange(_glass); sight.Fires.AddRange(ChapelStones.Flames); if (_north > 0 || sight.Eye.Z < ChapelNorth) { _stairs.AppendTo(scene); sight.Fires.AddRange(ChapelStones.StairFlames); }
        // The south door opens into the chapel, the north door away from it.
        float south = 1.75f * Ease(float.Lerp(_wasSouth, _south, sight.Blend)), north = 1.62f * Ease(float.Lerp(_wasNorth, _north, sight.Blend)); const float hinge = 1.488f; Matrix4x4 mirror = CreateScale(-1, 1, 1);
        Moving(scene, "leaf_south", CreateRotationY(south) * CreateRotationY(PI) * CreateTranslation(hinge, 0, ChapelSouth + .5f), CreateRotationY(south) * CreateRotationY(PI) * mirror * CreateTranslation(-hinge, 0, ChapelSouth + .5f), .18f);
        Moving(scene, "leaf_north", CreateRotationY(north) * CreateTranslation(-hinge, 0, ChapelNorth - .5f), CreateRotationY(north) * mirror * CreateTranslation(hinge, 0, ChapelNorth - .5f), .08f);
        // The bar hangs in its hooks, then lies where it was dropped.
        float fall = _open && _lifted == 0 ? 1 : Math.Clamp((_lifted + sight.Blend) / 30f, 0, 1); if (!_open) fall = 0; var up = new Vector3(0, 1.30f, ChapelSouth + .385f); var down = new Vector3(2.7f, .075f, ChapelSouth - 1.1f); var at = Vector3.Lerp(up, down, fall) + new Vector3(0, 1.1f * fall * (1 - fall), 0);
        Moving(scene, "bar", CreateRotationX(1.3f * fall) * CreateRotationY(.35f * fall) * CreateTranslation(at), null, .1f);
    }
    private void Moving(Scene scene, string name, Matrix4x4 place, Matrix4x4? other, float burnt)
    {
        var levels = _kit[name].Levels; Instance[] all = other is { } second ? [new(place, new(.3f, burnt, .3f, 0)), new(second, new(.7f, burnt, .3f, 0))] : [new(place, new(.5f, burnt, .3f, 0))];
        scene.Batches.Add(new(levels[0], all) { Passes = RenderPass.Color }); scene.Batches.Add(new(levels[Math.Min(1, levels.Length - 1)], all) { Passes = RenderPass.Shadow });
    }
}
