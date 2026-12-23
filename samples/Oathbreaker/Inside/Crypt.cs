using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Layout;
using static System.MathF;

namespace MantisProject;

/// <summary>The crypt: what stands in the way, the bones that give a careless foot away, and the picture.</summary>
internal sealed class Crypt
{
    // ---- solids
    public static void Lay(Level level)
    {
        const float floor = CryptFloor, top = CryptCeiling; float[] x = CryptStones.X, z = CryptStones.Z, wx = CryptStones.WestX, wz = CryptStones.WestZ;
        level.Slope(StairWest, StairEast, StairNorth, StairSouth, floor, 0); level.Slope(CryptStones.ShaftWest, CryptStones.ShaftEast, CryptNorth, CryptStones.StairFoot, 0, floor);
        level.Box(StairWest - .5f, StairWest, floor, 0, StairNorth + 1, StairSouth); level.Box(StairEast, StairEast + .5f, floor, 0, StairNorth + 1, StairSouth); level.Box(VaultWest - 1, CryptEast + 1, floor - 1, floor, CryptNorth - 6, StairSouth);
        // The walls, and the doorway in the first of them.
        const float door = CryptStones.DoorX, half = CryptPlan.DoorHalf; level.Box(CryptWest, door - half, floor, 0, StairNorth, StairNorth + 1); level.Box(door + half, CryptEast, floor, 0, StairNorth, StairNorth + 1); level.Box(door - half, door + half, floor + CryptPlan.DoorSpring + half, 0, StairNorth, StairNorth + 1);
        level.Box(CryptEast, CryptEast + 1, floor, top, CryptNorth, StairNorth); level.Box(VaultWest, CryptEast, floor, top, CryptNorth - 1, CryptNorth); level.Box(CryptWest - 1, CryptWest, floor, top, VaultSouth, StairNorth); level.Box(VaultWest, CryptWest, floor, top, VaultSouth, VaultSouth + 1); level.Box(VaultWest - 1, VaultWest, floor, top, CryptNorth, VaultSouth);
        level.Box(CryptStones.ShaftWall, CryptStones.ShaftWest, floor, 0, CryptNorth, CryptStones.ShaftSouth); level.Box(CryptStones.ShaftEast, x[1] + .02f, floor, 0, CryptNorth, CryptStones.ShaftSouth);
        // The ossuary's bones stand in front of the walls.
        level.Box(CryptWest, CryptStones.ShaftWall, floor, top, CryptNorth, CryptNorth + .24f); level.Box(CryptStones.ShaftWall - .24f, CryptStones.ShaftWall, floor, top, CryptNorth, CryptStones.ShaftSouth);
        // Low walls beside the free steps rise with them.
        foreach (float side in (float[])[CryptStones.ShaftWest - .30f, CryptStones.ShaftEast])
        {
            for (int k = 0; k < 8; k++) { float north = CryptStones.StairFoot - (k + 1) * .5f; level.Box(side, side + .30f, floor, floor + CryptPlan.CheekLow + .25f * (k + 1) - .06f, north, north + .5f); }
            level.Box(side + .15f - .21f, side + .15f + .21f, floor, floor + .80f, CryptStones.StairFoot - .32f, CryptStones.StairFoot + .10f);
        }
        void Pier(float px, float pz) { level.Box(px - .50f, px + .50f, floor, floor + .17f, pz - .50f, pz + .50f); level.Box(px - .40f, px + .40f, floor, floor + .40f, pz - .40f, pz + .40f); level.Box(px - .30f, px + .30f, floor + .40f, floor + CryptPlan.Spring, pz - .30f, pz + .30f); level.Box(px - .52f, px + .52f, floor + 1.74f, top, pz - .52f, pz + .52f); }
        foreach (float px in x) foreach (float pz in z) { Pier(px, pz); Vault(x, z, px, pz); } for (int i = 0; i < 2; i++) foreach (float pz in wz) { Pier(wx[i], pz); Vault(wx, wz, wx[i], pz); }
        // Nobody's head goes through the wall over the stairs, and the camera stays out of it too.
        level.Veil(CryptStones.ShaftWest, CryptStones.ShaftEast, -CryptPlan.Storey * CryptStones.Lintel, 0, CryptStones.ShaftSouth - .32f, CryptStones.ShaftSouth);
        // The vault opens above a pillar like a cup, in steps. That keeps the camera below its shell.
        void Vault(float[] xs, float[] zs, float px, float pz)
        {
            float Half(float[] at, float here, int way) { int k = Array.IndexOf(at, here) + way; return k < 0 || k >= at.Length ? 0 : Abs(at[k] - here) / 2; }
            ReadOnlySpan<float> steps = [.7f, 1.3f, 1.8f, 2.2f, 2.5f, top - floor - CryptPlan.Spring];
            for (int i = 0; i + 1 < steps.Length; i++)
            {
                float up = (steps[i] + Min(steps[i + 1], CryptPlan.Rise)) / 2 / CryptPlan.Rise, share = Sqrt(1 - up * up); float Out(float half) => half > 0 ? half - (half - CryptPlan.Corner) * share : 0;
                float west = Out(Half(xs, px, -1)), east = Out(Half(xs, px, 1)), north = Out(Half(zs, pz, 1)), south = Out(Half(zs, pz, -1)), low = floor + CryptPlan.Spring + steps[i], high = floor + CryptPlan.Spring + steps[i + 1];
                // The shaft of the stairs has no vault.
                bool shaft = px == x[1] && pz <= CryptStones.ShaftSouth; if (shaft) level.Veil(px, px + east, low, high, pz - north, pz + south); if (shaft && pz == CryptNorth) continue;
                level.Veil(px - west, px + east, low, high, shaft ? pz : pz - north, pz + south);
            }
        }
        foreach (var (at, turn, lid) in CryptStones.Chests) Turned(level, at, turn, 1.06f, .43f, lid switch { "knight" => 1.08f, "open" => .74f, _ => .96f });
        foreach (var piece in CryptStones.All) if (piece.Name is "heap" && piece.Place.M42 < floor && piece.Place.M11 * piece.Place.M11 + piece.Place.M13 * piece.Place.M13 > .3f) { float size = Sqrt(piece.Place.M11 * piece.Place.M11 + piece.Place.M13 * piece.Place.M13); level.Box(piece.Place.M41 - .42f * size, piece.Place.M41 + .42f * size, floor, floor + .30f * size, piece.Place.M43 - .34f * size, piece.Place.M43 + .34f * size); }
        foreach (var (name, at, _) in Braziers) if (name == "crypt") level.Box(at.X - .36f, at.X + .36f, floor, floor + 1.05f, at.Z - .36f, at.Z + .36f);
    }
    /// <summary>A long box at any turn: a row of short ones follows it.</summary>
    public static void Turned(Level level, Vector3 at, float turn, float half, float wide, float tall)
    {
        var along = new Vector3(Cos(turn), 0, -Sin(turn)); float square = Min(Abs(along.X), Abs(along.Z)); if (square < .13f) { bool overX = Abs(along.X) > .5f; float slack = square * half * .5f; level.Box(at.X - (overX ? half : wide + slack), at.X + (overX ? half : wide + slack), at.Y, at.Y + tall, at.Z - (overX ? wide + slack : half), at.Z + (overX ? wide + slack : half)); return; }
        const int parts = 5; for (int i = 0; i < parts; i++) { var c = at + along * (half - wide * .8f) * (2f * i / (parts - 1) - 1); level.Box(c.X - wide * .82f, c.X + wide * .82f, at.Y, at.Y + tall, c.Z - wide * .82f, c.Z + wide * .82f); }
    }

    // ---- play
    private Vector3 _was; private float _since; private int _time; private readonly Vector4[] _rings = new Vector4[8]; private int _ring; private float _waded;
    public void Reset() { _was = default; _since = _waded = _time = _ring = 0; Array.Fill(_rings, new(0, 0, -99, 0)); }
    /// <summary>Bones crack under a quick foot, and the sleepers hear it. Whoever creeps gets past them.</summary>
    public void Tick(World world)
    {
        _time++; var feet = world.Hero.Feet; float moved = Vector3.Distance(feet, _was); var from = _was; _was = feet; if (from == default || moved > 1 || feet.Y > CryptFloor + .4f || feet.Z > StairNorth) return;
        float speed = moved * 60; _since += moved;
        foreach (var (at, reach, _) in CryptStones.Loose)
        {
            float dx = feet.X - at.X, dz = feet.Z - at.Z; if (dx * dx + dz * dz > reach * reach || _since < .55f) continue; _since = 0; world.Say("bones", feet, -Vector3.UnitY, Math.Clamp(.12f + (speed - 1.7f) * .4f, .12f, 1), world.Hero.Id); break;
        }
        // Every tread sends a ring over the water.
        _waded += moved; if (_waded > .62f) { _waded = 0; _rings[_ring++ & 7] = new(feet.X, feet.Z, _time / 60f, Math.Clamp(.10f + speed * .07f, .1f, .5f)); }
    }

    // ---- picture
    private readonly Stonework[] _parts = [new(), new(), new()]; private Fire[][] _fires = [];
    private readonly Dictionary<string, Carving> _kit = []; private readonly bool[] _broken = new bool[CryptStones.Coffins.Length];
    public Crypt() => Reset();
    private void Build()
    {
        foreach (var (part, piece) in Fittings.Load("crypt")) _kit[part] = piece.With(Finish.Cellar); foreach (string name in (string[])["fittings", "leavings", "wreck"]) foreach (var (part, piece) in Fittings.Load(name)) _kit[part] = piece.With(Finish.Fitting);
        foreach (var piece in CryptStones.All) _parts[(int)piece.Part].Set(piece.Cell, new(_kit[piece.Name], piece.Place, piece.Tint)); _fires = [.. Enumerable.Range(0, 3).Select(p => CryptStones.Flames.Where(f => (int)f.Part == p).Select(f => f.Fire).ToArray())];
    }
    private static readonly Mesh Lid = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(.02f, .017f, .015f, 1), 0, .95f) };
    private static Instance Board(float west, float east, float bottom, float top, float north, float south) => new(Matrix4x4.CreateScale(east - west, top - bottom, south - north) * Matrix4x4.CreateTranslation((west + east) / 2, (bottom + top) / 2, (north + south) / 2), Vector4.One);
    // Earth around the walls and above the vaults keeps the moon and the sky out of every joint.
    private const float Under = CryptFloor - .30f, Over = -1.02f, Deep = .82f;
    private static readonly Instance[] Earth =
    [
        Board(CryptWest - .3f, CryptStones.ShaftWest - .02f, Over - .1f, Over, CryptNorth - 1, StairNorth + .5f), Board(CryptStones.ShaftEast + .02f, CryptEast + 1, Over - .1f, Over, CryptNorth - 1, StairNorth + .5f), Board(CryptStones.ShaftWest - .02f, CryptStones.ShaftEast + .02f, Over - .1f, Over, CryptStones.ShaftSouth - .25f, StairNorth + .5f), Board(VaultWest - 1, CryptWest - .3f, Over - .1f, Over, CryptNorth - 1, VaultSouth + 1),
        Board(VaultWest - 1, CryptEast + 1, Under - .1f, Under, CryptNorth - 1, StairNorth + .5f), Board(CryptEast + Deep, CryptEast + 1, Under, Over, CryptNorth - 1, StairNorth + 1), Board(VaultWest - 1, CryptEast + 1, Under, Over, CryptNorth - 1.2f, CryptNorth - 1.12f), Board(VaultWest - 1, VaultWest - Deep, Under, Over, CryptNorth - 1, VaultSouth + 1), Board(VaultWest - 1, CryptWest - Deep, Under, Over, VaultSouth + Deep, VaultSouth + 1), Board(CryptWest - 1, CryptWest - Deep, Under, Over, VaultSouth + Deep, StairNorth + 1),
        Board(CryptWest - 1, CryptStones.DoorX - 1.9f, Under, Over, StairNorth + Deep, StairNorth + .95f), Board(StairEast + .55f, CryptEast + 1, Under, Over, StairNorth + Deep, StairNorth + .95f), Board(CryptStones.ShaftWall + .25f, CryptStones.ShaftWest - .35f, Under, Over, CryptNorth, CryptStones.ShaftSouth - .1f), Board(CryptStones.ShaftEast + .25f, CryptStones.X[1] - .25f, Under, Over, CryptNorth, CryptStones.ShaftSouth - .1f),
        Board(StairEast + .12f, StairEast + .5f, Under, Over, StairNorth + .7f, StairNorth + 1.6f), Board(StairWest - .5f, StairWest - .12f, Under, Over, StairNorth + .7f, StairNorth + 1.6f),
    ];

    // From most of the crypt the stairs to the chapel end in the dark. The chapel is drawn only for an eye that can look up through them.
    private static readonly Instance[] Hatch = [Board(CryptStones.ShaftWest - .5f, CryptStones.ShaftEast + .5f, .02f, .10f, CryptNorth - .5f, CryptStones.ShaftSouth + .5f)];

    /// <summary>Whether the eye can look into the crypt: from inside, down the stairs from the ward, or down the shaft from the chapel.</summary>
    public static bool Sees(Vector3 eye) => Rooms(eye) || Stairs(eye) || Shaft(eye);
    private static bool Rooms(Vector3 eye) => eye.Z < StairSouth + 1 && eye.Z > CryptNorth - 1 && eye.Y < -.5f || Stairs(eye) && eye.X is > StairWest - 1.5f and < StairEast + 1.5f && eye.Z < StairSouth + 6 || Shaft(eye) && eye.X is > 4 and < 9 && eye.Z < CryptStones.ShaftSouth + 3;
    private static bool Stairs(Vector3 eye) => eye.Z > StairNorth - .5f ? Vector2.Distance(new(eye.X, eye.Z), new(15.5f, 0)) < 26 : eye.Y < -.5f && eye.Z > CryptNorth - 1 && eye.X > CryptWest - 1;
    private static bool Shaft(Vector3 eye) => eye.Z < CryptStones.ShaftSouth + 14 && eye.Z > ChapelNorth - 1 && Abs(eye.X) < ChapelHalf + 1 || eye.Y < -.5f && eye.Z < -3;

    public void Draw(Scene scene, World world, Wreck wreck, in Sight sight)
    {
        if (_fires.Length == 0) Build(); var eye = sight.Eye; bool rooms = Rooms(eye); if (Stairs(eye)) Add(0, scene, sight); if (Shaft(eye)) Add(2, scene, sight); if (!rooms) return;
        for (int i = 0; i < _broken.Length; i++) if (_broken[i] != wreck.Gone[i]) { _broken[i] = !_broken[i]; foreach (var piece in (CryptStones.Piece[])[CryptStones.Boxes[i].Box, CryptStones.Boxes[i].Lid]) { var block = new Block(_kit[piece.Name], piece.Place, piece.Tint); if (_broken[i]) _parts[1].Take(piece.Cell, block); else _parts[1].Set(piece.Cell, block); } }
        wreck.Draw(scene, _kit, sight, CryptStones.Sunk); Add(1, scene, sight); scene.Batches.Add(new(Lid, Earth)); if (!Chapel.Sees(eye)) scene.Batches.Add(new(Lid, Hatch));
        // The surface function counts seconds as the picture does.
        float late = sight.Seconds - (_time - 1 + sight.Blend) / 60f; var globals = scene.Globals ??= Finish.Shared(); for (int i = 0; i < _rings.Length; i++) globals[$"tread{i}"] = _rings[i] with { Z = _rings[i].Z + late };
        scene.Batches.Add(Water);
    }
    private static readonly Batch Water = new(new Mesh([new(new(VaultWest, 0, CryptNorth), Vector3.UnitY, Vector4.One, default), new(new(CryptEast, 0, CryptNorth), Vector3.UnitY, Vector4.One, default), new(new(CryptEast, 0, StairNorth), Vector3.UnitY, Vector4.One, default), new(new(VaultWest, 0, StairNorth), Vector3.UnitY, Vector4.One, default)], [0, 2, 1, 0, 3, 2]) { Shading = Finish.Water }, [new(Matrix4x4.CreateTranslation(0, CryptFloor - .020f, 0), Vector4.One)]) { Passes = RenderPass.Color };
    private void Add(int part, Scene scene, in Sight sight) { _parts[part].AppendTo(scene); sight.Fires.AddRange(_fires[part]); }
}
