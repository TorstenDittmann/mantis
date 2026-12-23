using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static System.MathF;
using static MantisProject.Layout;

namespace MantisProject;

/// <summary>
/// How the great hall comes down. A pillar cracks at the first heavy blow and breaks at the second, or at once when the blow is terrible. Its drums topple, the vault above it
/// follows stone by stone, and what lands stays: it is ground to climb, cover to hide behind, and never a wall around anybody. The rules
/// run this and the picture only reads it.
/// </summary>
internal sealed class Ruin
{
    /// <summary>So many pillars carry the roof. When they are gone the morning can come in.</summary>
    public const int Enough = 6;
    /// <summary>From this force on one blow is enough.</summary>
    public const float Terrible = 31;

    /// <summary>A stone that has left its place.</summary>
    public sealed class Loose
    {
        public required string Name; public required Matrix4x4 Shape; public required Vector4 Tint; public required int Body; public required Vector3[] Points; public Vector3 Was, At; public Quaternion Turned, Turn;
        public bool Rests, Landed; public int Born, Slow; public bool Fixed; public float Bulk, Last;
        private Vector3 _middle, _half;
        /// <summary>How far it is from a line, by the box around it. Below zero the line goes through it.</summary>
        public float From(Vector3 a, Vector3 b, float blend)
        {
            if (_half == default) { Vector3 low = new(1e9f), high = new(-1e9f); foreach (var p in Points) { low = Vector3.Min(low, p); high = Vector3.Max(high, p); } (_middle, _half) = ((low + high) / 2, (high - low) * .45f); }
            var back = Quaternion.Conjugate(Quaternion.Slerp(Turned, Turn, blend)); var at = Vector3.Lerp(Was, At, blend); a = Vector3.Transform(a - at, back) - _middle; b = Vector3.Transform(b - at, back) - _middle; float least = 1e9f; const int Parts = 12;
            for (int i = 0; i <= Parts; i++) { var out_ = Vector3.Abs(Vector3.Lerp(a, b, (float)i / Parts)) - _half; least = Min(least, Vector3.Max(out_, default).Length() + Min(0, Max(out_.X, Max(out_.Y, out_.Z)))); }
            return least;
        }
        public Matrix4x4 Place(float blend) => Shape * Matrix4x4.CreateFromQuaternion(Quaternion.Slerp(Turned, Turn, blend)) * Matrix4x4.CreateTranslation(Vector3.Lerp(Was, At, blend));
    }

    /// <summary>A hall that has come down and lies still: the pillars that fell, the stones that are gone and where the rubble rests.</summary>
    private sealed record Peace(int[] Hurt, int[] Gone, (string Name, Matrix4x4 Shape, Vector4 Tint, Vector3[] Points, Vector3 At, Quaternion Turn, float Bulk)[] Pieces, PhysicsBox[] Patches);
    /// <summary>What the player has made of the hall. After the dawn it stays that way, also when the last fight starts over.</summary>
    private Peace? _peace;

    private readonly int[] _hurt = new int[10], _fell = new int[10], _posts = new int[10], _struck = new int[10];
    private readonly List<(int Due, Stone Stone)> _waiting = [];
    private readonly Dictionary<Fighter, int> _hit = [];
    private RigidWorld? _physics; private readonly List<(int Due, Vector3 At)> _dishes = []; private int _time, _calm, _firstPatch, _loud; private Level _level = null!; private uint _dice;

    /// <summary>Counts up whenever everything is whole again.</summary>
    public int Age { get; private set; }
    /// <summary>Stones that are no longer where the masons put them, in the order in which they went.</summary>
    public List<Stone> Gone { get; } = [];
    public List<Loose> Pieces { get; } = [];
    /// <summary>0 for a whole pillar, 1 for a cracked one and 2 for a fallen one.</summary>
    public int State(int pillar) => _hurt[pillar];
    /// <summary>Whether the roof over a pillar has opened.</summary>
    public bool Open(int pillar) => _hurt[pillar] == 2 && _time - _fell[pillar] > 75;
    public int Fallen => _hurt.Count(h => h == 2);

    public void Reset() { if (Fallen >= Enough && _calm > 0) _peace = Keep(); if (Gone.Count > 0 || _hurt.Any(h => h > 0)) Age++; Array.Clear(_hurt); Array.Clear(_struck); _waiting.Clear(); _dishes.Clear(); Gone.Clear(); Pieces.Clear(); _hit.Clear(); _physics = null; _time = 0; _calm = 0; _dice = 77; }
    private float Dice() { _dice = _dice * 1664525 + 1013904223; return (_dice >> 8) / 16777216f; }
    private Vector3 Dice3() => new(Dice() * 2 - 1, Dice() * 2 - 1, Dice() * 2 - 1);

    /// <summary>What one bumps into: pillars with their feet, and room for the rubble.</summary>
    public void Lay(Level level)
    {
        _level = level; if (!_rehearses) _rehearsed ??= Task.Run(Rehearse);
        for (int p = 0; p < 10; p++)
        {
            var foot = HallStones.Foot(p); void Post(float x, float deep, float bottom, float top) => level.Box(foot.X - x, foot.X + x, HallFloor + bottom, HallFloor + top, foot.Z - deep, foot.Z + deep);
            Post(.99f, .42f, 0, .42f); Post(.42f, .99f, 0, .42f); Post(.72f, .72f, 0, .42f); Post(.90f, .30f, .42f, 1.06f); Post(.30f, .90f, .42f, 1.06f); _posts[p] = level.Solids.Count; Post(.66f, .66f, .42f, HallPlan.Spring);
        }
        for (int i = 0; i < _wood.Length; i++) { _wood[i] = level.Solids.Count; var (_, low, high) = HallStones.Wood[i]; level.Solids.Add(PhysicsBox.FromBounds(low, high)); }
        _stays.Clear(); _firstPatch = level.Solids.Count; for (int i = 0; i < Patches; i++) level.Solids.Add(Level.Nowhere);
        if (level.Facts.Contains("roof-open")) Lie(_peace ??= Baked()); else _peace = null;
    }

    private Peace Keep() => new([.. _hurt.Select(h => h == 2 ? 2 : 0)], [.. Gone.Select(g => g.Index)], [.. Pieces.Select(p => (p.Name, p.Shape, p.Tint, p.Points, p.At, p.Turn, p.Bulk))], [.. _laid]);
    /// <summary>Everything is as it was left, without a sound.</summary>
    private void Lie(Peace peace)
    {
        for (int i = 0; i < Patches; i++) _level.Solids[_firstPatch + i] = _laid[i] = peace.Patches[i];
        Base.CopyTo(_height, 0); foreach (var box in peace.Patches) { if (box.Center.Y < 0) continue; Vector3 low = box.Center - box.HalfSize, high = box.Center + box.HalfSize; for (int z = (int)Round((HallSouth - high.Z) / Cell); z < (int)Round((HallSouth - low.Z) / Cell); z++) for (int x = (int)Round((low.X + HallHalf) / Cell); x < (int)Round((high.X + HallHalf) / Cell); x++) _height[At(x, z)] = high.Y - HallFloor; } Exits();
        foreach (int g in peace.Gone) { Gone.Add(HallStones.All[g]); Leave(HallStones.All[g]); }
        for (int p = 0; p < 10; p++) if ((_hurt[p] = peace.Hurt[p]) == 2) { _fell[p] = -999; Stump(p); Uncover(p); }
        foreach (var (name, shape, tint, points, at, turn, bulk) in peace.Pieces) Pieces.Add(new Loose { Name = name, Shape = shape, Tint = tint, Body = -1, Points = points, Was = at, At = at, Turned = turn, Turn = turn, Bulk = bulk, Rests = true, Landed = true, Fixed = true });
    }
    private void Stump(int p) => _level.Solids[_posts[p]] = Box(HallStones.Foot(p), .50f, .42f, HallPlan.Base);
    private void Uncover(int p) { var foot = HallStones.Foot(p); bool west = foot.X < 0; _level.Holes.Add((new(west ? -13.5f : 1.2f, 21.5f, foot.Z - 3.6f), new(west ? -1.2f : 13.5f, 22.5f, foot.Z + 3.6f))); }

    // A fall that Art/inside/fall.cs has let happen ahead of time, for whoever starts after the dawn.
    private static Peace Baked()
    {
        using var file = Assets.Open(typeof(ProjectGame).Assembly, "Kits/fallen.kit") ?? throw new InvalidDataException("Assets/Kits/fallen.kit is missing. Run Art/recipes.cs."); using var from = new BinaryReader(file); float F() => from.ReadSingle(); Vector3 V() => new(F(), F(), F());
        int[] Ints() { var a = new int[from.ReadInt32()]; for (int i = 0; i < a.Length; i++) a[i] = from.ReadInt32(); return a; }
        int[] hurt = Ints(), gone = Ints(); var pieces = new (string, Matrix4x4, Vector4, Vector3[], Vector3, Quaternion, float)[from.ReadInt32()]; for (int i = 0; i < pieces.Length; i++) { string name = from.ReadString(); Vector3 x = V(), y = V(), z = V(), o = V(); var tint = new Vector4(V(), F()); var points = new Vector3[from.ReadByte()]; for (int k = 0; k < points.Length; k++) points[k] = V(); pieces[i] = (name, new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, o.X, o.Y, o.Z, 1), tint, points, V(), new(V(), F()), F()); }
        var patches = new PhysicsBox[from.ReadInt32()]; for (int i = 0; i < patches.Length; i++) patches[i] = new(V(), V()); return new(hurt, gone, pieces, patches);
    }
    /// <summary>Let a hall fall with nobody in it, and write down how it comes to rest.</summary>
    public static void Bake(string path)
    {
        var level = new Level([]); var world = new World(level); var ruin = new Ruin(); ruin.Reset(); ruin.Lay(level); world.Hero = new Fighter("nobody", new(0, 0, -20), 0); world.Foes.Clear(); int[] order = [3, 2, 5, 4, 7, 6];
        for (int t = 0; t < 4000; t++)
        {
            if (t % 260 is 5 or 40 && t / 260 < order.Length) ruin.Blow(world, order[t / 260]);
            ruin.Tick(world); if (t > 260 * order.Length && ruin._calm > 60) break;
        }
        // Both endings are played on the steps and just south of them.
        world.Hero = new Fighter("nobody", new(0, HallFloor, -86), 0); ruin.Settle(world); world.Hero = new Fighter("nobody", new(0, HallFloor, -88), 0); ruin.Settle(world); var peace = ruin.Keep();
        using var to = new BinaryWriter(File.Create(path)); void V(Vector3 v) { to.Write(v.X); to.Write(v.Y); to.Write(v.Z); } void Ints(int[] a) { to.Write(a.Length); foreach (int i in a) to.Write(i); } Ints(peace.Hurt); Ints(peace.Gone); to.Write(peace.Pieces.Length);
        foreach (var (name, m, tint, points, at, turn, bulk) in peace.Pieces) { to.Write(name); V(new(m.M11, m.M12, m.M13)); V(new(m.M21, m.M22, m.M23)); V(new(m.M31, m.M32, m.M33)); V(m.Translation); V(new(tint.X, tint.Y, tint.Z)); to.Write(tint.W); to.Write((byte)points.Length); foreach (var p in points) V(p); V(at); V(new(turn.X, turn.Y, turn.Z)); to.Write(turn.W); to.Write(bulk); }
        to.Write(peace.Patches.Length); foreach (var b in peace.Patches) { V(b.Center); V(b.HalfSize); } Console.WriteLine($"{peace.Pieces.Length} pieces, {peace.Patches.Count(b => b.Center.Y > -500)} boxes of rubble, {peace.Gone.Length} stones gone, highest {peace.Pieces.Max(p => p.At.Y) - HallFloor:0.0} m");
    }

    // ------------------------------------------------------------------ breaking

    public bool Strike(World world, Vector3 at, Vector3 direction, float force)
    {
        if (at.Y < HallFloor || at.Y > HallFloor + 5) return false;
        for (int p = 0; p < 10; p++)
        {
            var foot = HallStones.Foot(p); if (_hurt[p] == 2 || Vector2.Distance(new(at.X, at.Z), new(foot.X, foot.Z)) > 1.35f) continue;
            // One swing is one blow, however many ticks it takes to pass through.
            if (_time - _struck[p] < 24 && _struck[p] > 0) return true; _struck[p] = Math.Max(1, _time); var way = direction with { Y = 0 }; way = way.LengthSquared() > 1e-4f ? Vector3.Normalize(way) : Vector3.UnitZ;
            if (_hurt[p]++ == 0 && force < Terrible) { world.Say("rubble", at, -way, 1); for (int i = 0; i < 5; i++) Chip(at - way * .15f + Dice3() * .25f, -way * (1.2f + 2 * Dice()) + Dice3() * 1.4f, .42f + .3f * Dice()); }
            else { _hurt[p] = 2; Topple(world, p, at, way); }
            return true;
        }
        return false;
    }

    /// <summary>A heavy blow lands. True if there was a table to break, or a chair or a candle stand to knock over.</summary>
    public bool Smash(World world, Vector3 at, Vector3 way)
    {
        if (at.Y < HallFloor || at.Y > HallFloor + 1.4f || at.Z > HallSouth || Abs(at.X) < 5) return false; way.Y = 0; way = way.LengthSquared() > 1e-4f ? Vector3.Normalize(way) : Vector3.UnitZ;
        if (TableAt(at, .15f) is >= 0 and int table) { Break(world, table, at, way * 2.2f, 1); return true; }
        return Kick(world, at, way, .15f, 1);
    }
    /// <summary>A chair, a bench or a candle stand goes over, away from a point. True if there was one.</summary>
    private bool Kick(World world, Vector3 at, Vector3 way, float near, float force)
    {
        foreach (var (of, low, high) in HallStones.Wood)
        {
            if (of.Name == "table" || Vector3.Distance(at, Vector3.Clamp(at, low, high)) >= near || Gone.Contains(of)) continue; Gone.Add(of); Leave(of); Physics(); _calm = 0;
            // A chair flies. A candle stand is heavy and tall, so it tips over and its flames go out.
            if (of.Name == "tree") { Free(of, (way * 1.7f + new Vector3(0, .3f, 0)) * force, (Vector3.Cross(Vector3.UnitY, way) * 2.2f + Dice3() * .3f) * force); world.Say("clang", at, -way, .7f * force); }
            else { Free(of, (way * 3.4f + new Vector3(0, 1.6f, 0)) * force, (Vector3.Cross(Vector3.UnitY, way) * 3 + Dice3()) * force); world.Say("timber", at, -way, .5f * force); }
            return true;
        }
        return false;
    }
    /// <summary>The table that stands at a point, or -1.</summary>
    private int TableAt(Vector3 at, float near)
    {
        if (at.Y > HallFloor + 1.4f) return -1; foreach (var (of, low, high) in HallStones.Wood) if (of.Name == "table" && Vector3.Distance(at, Vector3.Clamp(at, low, high)) < near && !Gone.Contains(of)) return of.Table; return -1;
    }
    /// <summary>A table goes to pieces, and everything on it flies.</summary>
    private void Break(World world, int table, Vector3 at, Vector3 way, float force)
    {
        Physics(); _calm = 0; world.Say("timber", at, Vector3.UnitY, 1.4f * force); _dishes.Add((_time + 7, at));
        foreach (var stone in HallStones.All)
        {
            if (stone.Table != table || Gone.Contains(stone)) continue; Gone.Add(stone); var from = stone.Place.Translation;
            if (stone.Name == "table")
            {
                Leave(stone); float far = at.Z - from.Z; for (int i = 0; i < 6; i++)
                {
                    // Every board breaks where the blow has met it, and both halves fold down toward that place.
                    int end = i % 2 * 2 - 1; float board = (i / 2 - 1) * .30f; var place = from + new Vector3(board, .775f, end * .84f); var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, end > 0 ? PI / 2 : -PI / 2); float near = Math.Clamp(1 - Abs(far - end * .84f) * .5f, .2f, 1);
                    Add($"plank{(i * 5 + table) % 3 & 1}", Matrix4x4.Identity, place, stone.Tint, turn, way * (.5f + .7f * Dice()) + new Vector3(0, (.5f + 1.6f * Dice()) * near * force, 0) + Dice3() * .5f, new Vector3(end * (1.4f + Dice()), Dice() - .5f, Dice() * 2 - 1) * force, .92f);
                }
                foreach (int end in (int[])[-1, 1]) Add("trestle", Matrix4x4.CreateRotationY(PI / 2), from + new Vector3(0, .01f, end * 1.18f), stone.Tint, Quaternion.Identity, way * (.5f + .4f * Dice()) + Dice3() * .3f, new Vector3(end * (1 + Dice()), 0, (Dice() - .5f) * 2), .92f); continue;
            }
            if (stone.Name == "cover") { Add($"heap{table & 1}", Matrix4x4.CreateScale(.62f, 1, .62f) * Matrix4x4.CreateRotationY(Dice() * 6), from + new Vector3(0, .82f, 0), stone.Tint, Quaternion.Identity, way * .8f + new Vector3(0, .6f, 0), Dice3() * .5f, .9f); continue; }
            float reach = Math.Clamp(1.25f - .5f * Vector3.Distance(at, from), .25f, 1) * force; Free(stone, way * (.5f + .8f * Dice()) * reach + new Vector3(0, 1.1f + 2.4f * Dice(), 0) * reach + Dice3() * 1.1f * reach, Dice3() * 7 * reach);
        }
    }
    /// <summary>What stood here is no longer in the way.</summary>
    private void Leave(Stone stone)
    {
        for (int i = 0; i < _wood.Length; i++) if (HallStones.Wood[i].Of == stone) { _level.Solids[_wood[i]] = Level.Nowhere; if (_physics != null) _physics.SetEnabled(_props[i], false); }
    }
    /// <summary>Whoever is thrown onto a table goes through it.</summary>
    private void Topple(World world)
    {
        foreach (var f in world.Fighters)
        {
            if (f.Feet.Z > HallSouth || Abs(f.Feet.X) < 5 || f.Feet.Y > HallFloor + 1) continue;
            // A roll kicks chairs and benches away, a body that is thrown takes the tables too.
            var rolls = f.Rolls; if (rolls != default) { Kick(world, f.Feet + new Vector3(0, .45f, 0) + rolls * .25f, rolls, .32f, .8f); continue; }
            if (!(f.Doing is Doing.Down or Doing.Dead && f.Since < 60)) continue; var body = f.Joint(Rig.Chest).Position; var way = (body - f.Feet) with { Y = 0 };
            if (TableAt(body, .45f) is >= 0 and int table) Break(world, table, body, way * .8f, 1); else Kick(world, body, way, .35f, .8f);
        }
    }

    private void Topple(World world, int pillar, Vector3 at, Vector3 way)
    {
        var physics = Physics(); _fell[pillar] = _time; _level.Solids[_posts[pillar]] = Box(HallStones.Foot(pillar), .50f, .42f, HallPlan.Base); physics.SetEnabled(_pillars[pillar], false); world.Say("break", at, way, 2);
        foreach (var stone in HallStones.All) if ((stone.Hangs & 1 << pillar) != 0 && !Gone.Contains(stone) && !_waiting.Any(w => w.Stone == stone))
        {
            float y = stone.Place.M42 - HallFloor;
            if (!stone.Name.StartsWith("course") && stone.Name != "capital") { _waiting.Add((_time + Math.Max(1, (int)(stone.Late * 60)), stone)); continue; }
            // The drums that the blow meets burst. Those above lose their footing and lean the way the blow went.
            float reach = Abs(y + .3f - (at.Y - HallFloor)); Gone.Add(stone); var push = way * (.5f + .16f * y) + Dice3() * .25f;
            if (reach < 1.0f) { for (int i = 0; i < 2; i++) Quarter(stone, i * 2 + (Dice() > .5f ? 1 : 0), way * (3.2f + 2 * Dice()) + Dice3() * .8f, Dice3() * 2); for (int i = 0; i < 4; i++) Chip(stone.Place.Translation + new Vector3(0, .3f, 0) + Dice3() * .4f, way * (3 + 4 * Dice()) + Dice3() * 2.2f, .7f + .5f * Dice()); }
            else Free(stone, push, Vector3.Cross(Vector3.UnitY, way) * (.10f + .05f * y) + Dice3() * .05f);
        }
        _waiting.Sort((a, b) => a.Due != b.Due ? a.Due.CompareTo(b.Due) : a.Stone.Index.CompareTo(b.Stone.Index)); _calm = 0;
        if (Fallen >= Enough) world.Facts.Add("roof-open");
    }
    private static PhysicsBox Box(Vector3 foot, float half, float bottom, float top) => PhysicsBox.FromBounds(new(foot.X - half, HallFloor + bottom, foot.Z - half), new(foot.X + half, HallFloor + top, foot.Z + half));

    // ------------------------------------------------------------------ bodies

    private readonly int[] _pillars = new int[10], _wood = new int[HallStones.Wood.Count], _props = new int[HallStones.Wood.Count];
    private RigidWorld Physics()
    {
        if (_physics != null) return _physics; var w = _physics = new RigidWorld { SleepVelocity = .16f, SleepSeconds = .25f, Substeps = 2, LinearDamping = .15f, AngularDamping = .9f, RollingResistance = .12f };
        int Still(float west, float east, float bottom, float top, float north, float south) => w.Add(RigidMotion.Static, [RigidShape.Box(new((east - west) / 2, (top - bottom) / 2, (south - north) / 2))], new((west + east) / 2, (bottom + top) / 2, (north + south) / 2), friction: .8f);
        Still(-17, 17, HallFloor - 2, HallFloor, HallNorth - 2, HallSouth + 2); Still(-6, 6, HallFloor, HallFloor + .4f, HallNorth, DaisSouth); Still(-5, 5, HallFloor + .4f, HallFloor + .8f, HallNorth, DaisSouth - 1); Still(-4, 4, HallFloor + .8f, DaisHeight, HallNorth, DaisSouth - 2);
        foreach (int s in (int[])[-1, 1]) { Still(s < 0 ? -17 : 15, s < 0 ? -15 : 17, 0, 30, HallNorth - 2, HallSouth + 2); Still(s < 0 ? -15 : 14.58f, s < 0 ? -14.58f : 15, HallFloor, HallFloor + .5f, HallNorth, HallSouth); } Still(-17, 17, 0, 30, HallNorth - 2, HallNorth); Still(-17, 17, 0, 30, HallSouth, HallSouth + 2);
        for (int p = 0; p < 10; p++) { var f = HallStones.Foot(p); Still(f.X - .92f, f.X + .92f, HallFloor, HallFloor + .4f, f.Z - .92f, f.Z + .92f); Still(f.X - .74f, f.X + .74f, HallFloor + .4f, HallFloor + HallPlan.Base, f.Z - .74f, f.Z + .74f); _pillars[p] = Still(f.X - .66f, f.X + .66f, HallFloor + HallPlan.Base, HallFloor + HallPlan.Spring, f.Z - .66f, f.Z + .66f); }
        for (int i = 0; i < _wood.Length; i++) { var (of, low, high) = HallStones.Wood[i]; _props[i] = Still(low.X, high.X, low.Y, high.Y, low.Z, high.Z); if (Gone.Contains(of)) w.SetEnabled(_props[i], false); }
        // Rubble from before lies in the way of what still falls.
        for (int p = 0; p < 10; p++) if (_hurt[p] == 2) w.SetEnabled(_pillars[p], false); foreach (var loose in Pieces) if (loose.Body < 0) loose.Body = w.Add(RigidMotion.Static, Shapes(loose.Name, loose.Points, 1), loose.At, loose.Turn, .75f, .04f);
        return w;
    }

    // The first fall must not wait for anything. Somewhere else two pillars have already fallen while the knight still walks, so that every
    // outline is known and all of this code has run often enough to be fast. What loading has left behind is swept up as well.
    private static Task? _rehearsed; private bool _rehearses;
    private static void Rehearse()
    {
        var level = new Level([]); var world = new World(level) { Hero = new Fighter("nobody", new(0, 0, -20), 0) }; var ruin = new Ruin { _rehearses = true }; ruin.Reset(); ruin.Lay(level);
        foreach (string name in HallStones.All.Select(s => s.Name).Concat(["quarter0", "quarter1", "shard0", "shard1", "shard2", "shard3", "shard4", "shard5", "bit_heavy", "bit_broad", "bit_slim", "heap0", "heap1", "plank0", "plank1", "trestle", "buckled", "links"]).Distinct()) Points(name);
        for (int t = 0; t < 700; t++) { if (t is 5 or 40 or 305 or 340) ruin.Blow(world, t < 300 ? 3 : 2); ruin.Tick(world); }
        GC.Collect(2, GCCollectionMode.Forced, blocking: false);
    }
    private void Blow(World world, int pillar) { var foot = HallStones.Foot(pillar); Strike(world, foot + new Vector3(-Sign(foot.X) * .7f, 1.4f, .1f), new(Sign(foot.X), 0, .35f), 30); }

    // A few points on the outside of a carving stand for it when it falls.
    private static readonly Dictionary<string, Vector3[]> Hulls = [];
    private static Vector3[] Points(string name) { lock (Hulls) return Hull(name); }
    private static Vector3[] Hull(string name)
    {
        lock (Hulls) if (Hulls.TryGetValue(name, out var known)) return known; var kit = Fittings.Load("hall").TryGetValue(name, out var c) || Fittings.Load("rubble").TryGetValue(name, out c) || Fittings.Load("cloth").TryGetValue(name, out c) || Fittings.Load("feast").TryGetValue(name, out c) ? c : Fittings.Load("fittings")[name]; var from = kit!.Levels[^1].Vertices; var picks = new HashSet<int>();
        for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++) { if (Abs(x) + Abs(y) + Abs(z) is 0 or 2) continue; var way = new Vector3(x, y, z); int best = 0; float far = float.MinValue; for (int i = 0; i < from.Length; i++) { float d = Vector3.Dot(from[i].Position, way); if (d > far) (far, best) = (d, i); } picks.Add(best); }
        Vector3[] made = [.. picks.Order().Select(i => from[i].Position)];
        // A cup or a jug rolls on eight sides.
        if (name is "goblet" or "jug") { Vector3 low = made.Aggregate(Vector3.Min), high = made.Aggregate(Vector3.Max); float r = high.Z; made = [.. Enumerable.Range(0, 16).Select(k => new Vector3(r * Cos((k / 2 + .5f) * PI / 4), (k & 1) == 0 ? low.Y : high.Y, r * Sin((k / 2 + .5f) * PI / 4)))]; }
        // Cloth and poles are too thin for that. The box around them is enough, and a heap of cloth sinks a little into what it lies on.
        if (name.StartsWith("banner") || name.StartsWith("heap") || name.StartsWith("plank") || name is "pole" or "plate" or "bench" or "platter" or "holder") { Vector3 low = made.Aggregate(Vector3.Min), high = made.Aggregate(Vector3.Max); if (name.StartsWith("heap")) (low, high) = (Vector3.Lerp(low, high, .16f), Vector3.Lerp(high, low, .16f)); made = [.. Enumerable.Range(0, 8).Select(k => new Vector3((k & 1) == 0 ? low.X : high.X, (k & 2) == 0 ? low.Y : high.Y, (k & 4) == 0 ? low.Z : high.Z))]; } lock (Hulls) return Hulls[name] = made;
    }

    private Loose Add(string name, Matrix4x4 shape, Vector3 origin, Vector4 tint, Quaternion turn, Vector3 velocity, Vector3 spin, float shrink = .94f)
    {
        var points = Points(name).Select(p => Vector3.Transform(p, shape)).ToArray(); var middle = points.Aggregate(Vector3.Add) / points.Length; Vector3 low = points.Aggregate(Vector3.Min), high = points.Aggregate(Vector3.Max);
        // The origin moves to the middle of the stone, so that it turns about itself.
        shape.Translation -= middle; for (int i = 0; i < points.Length; i++) points[i] -= middle; origin += Vector3.Transform(middle, turn); var size = high - low;
        int body = Physics().Add(RigidMotion.Dynamic, Shapes(name, points, shrink), origin, turn, .75f, .04f); _physics!.SetVelocity(body, velocity, spin);
        var made = new Loose { Name = name, Shape = shape, Tint = tint, Body = body, Points = points, Was = origin, At = origin, Turned = turn, Turn = turn, Born = _time, Bulk = size.X * size.Y * size.Z }; Pieces.Add(made); return made;
    }
    // The ring of a fallen crown is open in the middle, so that stones lie in it and not on it.
    private static RigidShape[] Shapes(string name, Vector3[] points, float shrink)
    {
        if (name != "buckled") return [RigidShape.Convex(ConvexHull.FromPoints([.. points.Select(p => p * shrink)]), density: 2.2f)];
        float low = points.Min(p => p.Y); return [.. Enumerable.Range(0, 10).Select(i => { float a = i * PI / 5; return RigidShape.Box(new(.03f, .06f, .38f), new(1.2f * Cos(a), low + .07f, 1.2f * Sin(a)), Quaternion.CreateFromAxisAngle(Vector3.UnitY, -a), 6); })];
    }
    private static Matrix4x4 Linear(Matrix4x4 m) { m.Translation = default; return m; }
    // Whatever burns goes out as it falls.
    private void Free(Stone stone, Vector3 velocity, Vector3 spin) => Add(stone.Name, Linear(stone.Place), stone.Place.Translation, stone.Tint with { Z = Max(stone.Tint.Z, .75f), W = 0 }, Quaternion.Identity, velocity, spin, stone.Name.StartsWith("course") ? .985f : .90f);
    private void Quarter(Stone stone, int which, Vector3 velocity, Vector3 spin) => Add($"quarter{which & 1}", Matrix4x4.CreateRotationY(which * PI / 2) * Linear(stone.Place), stone.Place.Translation, stone.Tint with { Z = .75f }, Quaternion.Identity, velocity, spin, .93f);
    private void Chip(Vector3 at, Vector3 velocity, float size)
    {
        var axis = Vector3.Normalize(Dice3() + new Vector3(0, .01f, 0)); Add($"shard{(int)(Dice() * 5.99f)}", Matrix4x4.CreateScale(size) * Matrix4x4.CreateFromAxisAngle(axis, Dice() * 6), at, new(Dice(), .05f, .75f, 0), Quaternion.Identity, velocity, Dice3() * 5, .9f);
    }

    /// <summary>A stone hits the ground harder than mortar can bear.</summary>
    private void Shatter(World world, Loose loose, Vector3 velocity, Vector3 spin)
    {
        if (loose.Name.StartsWith("banner")) { _physics!.Remove(loose.Body); Pieces.Remove(loose); Add($"heap{(int)(Dice() * 1.99f)}", Matrix4x4.CreateRotationY(Dice() * 6), loose.At with { Y = Max(loose.At.Y, HallFloor + .2f) }, loose.Tint, Quaternion.Identity, velocity * .1f, default, .9f); return; }
        // A crown of candles buckles, and its chain falls in a heap.
        if (loose.Name is "crown" or "chain")
        {
            _physics!.Remove(loose.Body); Pieces.Remove(loose); bool ring = loose.Name == "crown"; var foot = loose.At + Vector3.Transform(loose.Shape.Translation, loose.Turn); if (ring) world.Say("clang", foot, Vector3.UnitY, 1.4f);
            var bent = Add(ring ? "buckled" : "links", Matrix4x4.CreateRotationY(Dice() * 6), foot with { Y = Max(foot.Y, HallFloor + .16f) }, loose.Tint, ring ? loose.Turn : Quaternion.Identity, velocity with { Y = 0 } * .3f, ring ? spin * .3f : default, .95f); bent.Landed = true; return;
        }
        int parts = loose.Name.StartsWith("course") ? 4 : loose.Name.Contains("shell") ? 3 : loose.Name.Contains("rib") || loose.Name.Contains("arch") || loose.Name.Contains("arcade") || loose.Name.StartsWith("stilt_slim") ? 2 : 0; if (parts == 0) return;
        _physics!.Remove(loose.Body); Pieces.Remove(loose); var spread = velocity with { Y = Abs(velocity.Y) * .12f } * .8f;
        if (loose.Name.StartsWith("course"))
        {
            // The quarters lie where the drum was. Its shape has been moved to its middle, which for a drum is half its height up.
            for (int i = 0; i < 4; i++) { float a = i * PI / 2; var part = Matrix4x4.CreateRotationY(a) * loose.Shape; var made = Add($"quarter{i & 1}", part, loose.At, loose.Tint, loose.Turn, spread, spin * .5f, .9f); _physics.SetVelocity(made.Body, spread + Vector3.Normalize(made.At - loose.At + new Vector3(0, .01f, 0)) * (.7f + .8f * Dice()), spin * .5f + Dice3() * .8f); }
            return;
        }
        if (loose.Name.Contains("shell"))
        {
            for (int i = 0; i < parts; i++) { var at = loose.At + Vector3.Transform(loose.Points[(i * 5 + 2) % loose.Points.Length] * .55f, loose.Turn); Chip(at with { Y = Max(at.Y, HallFloor + .3f) }, spread + Dice3() * 1.1f, 1.15f + .6f * Dice()); } return;
        }
        // Ribs come apart at their joints.
        string bit = loose.Name.Contains("arcade") ? "bit_heavy" : loose.Name.Contains("nave_arch") ? "bit_broad" : "bit_slim"; Vector3 a0 = default, b0 = default; float far = 0; foreach (var p in loose.Points) foreach (var q in loose.Points) if (Vector3.DistanceSquared(p, q) > far) (far, a0, b0) = (Vector3.DistanceSquared(p, q), p, q);
        var along = Vector3.Normalize(b0 - a0); var side = Vector3.Normalize(Vector3.Cross(along, Abs(along.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var third = Vector3.Cross(side, along); var turn = new Matrix4x4(side.X, side.Y, side.Z, 0, along.X, along.Y, along.Z, 0, third.X, third.Y, third.Z, 0, 0, 0, 0, 1);
        for (int i = 0; i < parts; i++) { var made = Add(bit, turn, loose.At, loose.Tint, loose.Turn, default, default, .92f); var at = loose.At + Vector3.Transform(Vector3.Lerp(a0, b0, .27f + .46f * i), loose.Turn); at.Y = Max(at.Y, HallFloor + .25f); _physics.SetPose(made.Body, at, loose.Turn); (made.Was, made.At) = (at, at); _physics.SetVelocity(made.Body, spread + Dice3() * .9f, spin * .4f + Dice3() * 1.5f); }
    }

    // ------------------------------------------------------------------ every tick

    public void Tick(World world)
    {
        _time++; Topple(world); Release(world); if (_physics == null) return;
        for (int i = _dishes.Count - 1; i >= 0; i--) if (_dishes[i].Due <= _time) { world.Say("dishes", _dishes[i].At, Vector3.UnitY, 1.2f); _dishes.RemoveAt(i); }
        int next = 0; while (next < _waiting.Count && _waiting[next].Due <= _time) { var stone = _waiting[next++].Stone; if (Gone.Contains(stone)) continue; if (stone.Name == "table") { Break(world, stone.Table, stone.Place.Translation + new Vector3(0, .9f, 0), Dice3() * .4f, 1); continue; } Gone.Add(stone); Leave(stone); if (stone.Name.StartsWith("banner")) world.Say("tear", stone.Place.Translation - new Vector3(0, 1.5f, 0), -Vector3.UnitY, .9f); Free(stone, Dice3() * new Vector3(.35f, .1f, .35f), Dice3() * .35f); } if (next > 0) { _waiting.RemoveRange(0, next); _calm = 0; if (_time % 7 == 0) world.Say("rubble", Pieces[^1].At, -Vector3.UnitY, .8f); }
        for (int p = 0; p < 10; p++) if (_hurt[p] == 2 && _time - _fell[p] == 76) Uncover(p);
        if (_calm > 240 && _waiting.Count == 0) return;
        _physics.Step(); bool stirs = false; _loud = Math.Max(0, _loud - 1);
        for (int i = 0; i < Pieces.Count; i++)
        {
            var loose = Pieces[i]; if (loose.Fixed) { (loose.Was, loose.Turned) = (loose.At, loose.Turn); continue; } var body = _physics[loose.Body]; (loose.Was, loose.Turned) = (loose.At, loose.Turn); (loose.At, loose.Turn) = (body.Position, body.Orientation); loose.Rests = body.Sleeping; if (body.Sleeping) continue; stirs = true;
            float speed = body.Velocity.Length(); if (speed > 3.2f && body.Velocity.Y < -1 && loose.Bulk > .015f) Crush(world, loose, body.Velocity);
            if (speed > 3 && loose.Bulk > .015f && Abs(loose.At.X) > 12 && TableAt(loose.At, .30f) is >= 0 and int table) Break(world, table, loose.At, body.Velocity * .1f, .9f);
            // Contacts tell how hard it landed: the speed it had a moment ago is gone.
            if (!loose.Landed && loose.Last - speed > 2.6f && _time - loose.Born > 4)
            {
                loose.Landed = true; float weight = Math.Clamp(loose.Bulk * loose.Last * .16f, .2f, 2); if (_loud == 0 && weight > .35f) { world.Say("rubble", loose.At with { Y = Max(HallFloor, loose.At.Y - .3f) }, Vector3.UnitY, weight); _loud = 3; }
                if (loose.Last > 5.5f && (!loose.Name.StartsWith("course") || Dice() < .62f)) { Shatter(world, loose, body.Velocity, body.AngularVelocity); if (!Pieces.Contains(loose)) { i--; continue; } }
            }
            // Whatever only trembles any more comes to rest, and what has lain long enough becomes part of the ground.
            loose.Slow = speed < .55f && loose.Landed ? loose.Slow + 1 : 0; if (loose.Slow > 40) { _physics.SetMotion(loose.Body, RigidMotion.Static); loose.Rests = loose.Fixed = true; }
            loose.Last = speed;
        }
        _calm = stirs || _waiting.Count > 0 ? 0 : _calm + 1; if (_calm == 2 || stirs && _time % 24 == 0) Settle(world);
    }

    private void Crush(World world, Loose loose, Vector3 velocity)
    {
        foreach (var fighter in world.Fighters)
        {
            if (!fighter.Alive || _hit.TryGetValue(fighter, out int last) && _time - last < (fighter == world.Hero ? 80 : 45)) continue; var to = loose.At - fighter.Feet; float reach = .32f + .5f * Cbrt(loose.Bulk) * .6f; if (to.Y < 0 || to.Y > 2.1f || to.X * to.X + to.Z * to.Z > reach * reach) continue;
            _hit[fighter] = _time; var way = (fighter.Feet - loose.At) with { Y = 0 } + velocity with { Y = 0 } * .3f; fighter.Crush(world, Vector3.Normalize(way + new Vector3(1e-4f, 0, 0)), fighter == world.Hero ? Math.Clamp(5 + 8 * loose.Bulk * velocity.Length() / 8, 6, 28) : Math.Clamp(9 + 11 * loose.Bulk * velocity.Length() / 8, 10, 38));
        }
    }

    // ------------------------------------------------------------------ the ground that is left

    // The level forgets its solids before the hall is asked how it lay.
    private readonly PhysicsBox[] _laid = new PhysicsBox[Patches];
    private const int Patches = 1300, Wide = 60, Deep = 104; private const float Cell = .5f, Rise = .20f;
    private static int At(int x, int z) => z * Wide + x;
    private static Vector2 Middle(int c) => new(-HallHalf + (c % Wide + .5f) * Cell, HallSouth - (c / Wide + .5f) * Cell);
    private static readonly float[] Base = new float[Wide * Deep];
    private readonly float[] _height = new float[Wide * Deep]; private readonly bool[] _kept = new bool[Wide * Deep];
    private static readonly (int X, int Z)[] Ways = [(1, 0), (-1, 0), (0, 1), (0, -1)];

    static Ruin()
    {
        for (int c = 0; c < Base.Length; c++) { var m = Middle(c); float h = 0; if (m.Y < DaisSouth && Abs(m.X) < 6) h = .4f; if (m.Y < DaisSouth - 1 && Abs(m.X) < 5) h = .8f; if (m.Y < DaisSouth - 2 && Abs(m.X) < 4) h = 1.2f; if (Abs(m.X) > 14.5f) h = Max(h, .5f); Base[c] = h; }
    }

    /// <summary>
    /// Turn what lies still into ground: a map of half metres that rises in steps low enough to walk, merged into boxes. Then make sure that
    /// everyone alive, and the lord on his knees, can be reached from the open floor. Where stones close somebody in, the smallest way through them crumbles.
    /// </summary>
    private void Settle(World world)
    {
        Array.Clear(_height); foreach (var loose in Pieces) if (loose.Fixed || _physics![loose.Body].Velocity.LengthSquared() < .12f) Spread(loose, (c, top) => _height[c] = Max(_height[c], top));
        for (int c = 0; c < _height.Length; c++) { float over = _height[c] - Base[c]; _height[c] = over < .13f ? 0 : Rise * Round(over / Rise); }
        // Nobody stands inside a stone.
        Array.Clear(_kept); foreach (var f in world.Fighters) if (Counts(f)) Clear(f.Feet, .62f, f.Feet.Y - HallFloor);
        OpenWays(world);
        for (int i = Pieces.Count - 1; i >= 0; i--) { var loose = Pieces[i]; bool crumble = false; if (loose.Fixed || _physics![loose.Body].Velocity.LengthSquared() < .12f) Spread(loose, (c, top) => crumble |= _kept[c] && top > Base[c] + _height[c] + .30f); if (crumble) { Drop(i); if (_loud == 0) { world.Say("rubble", loose.At, Vector3.UnitY, .3f); _loud = 2; } } }
        // Neighbours of one height become one box.
        int patch = _firstPatch, last = _firstPatch + Patches; var done = new bool[_height.Length];
        for (int z = 0; z < Deep; z++) for (int x = 0; x < Wide; x++)
        {
            int c = At(x, z); if (done[c] || _height[c] <= 0) continue; float h = _height[c], floor = Base[c]; bool Same(int k) => !done[k] && _height[k] == h && Base[k] == floor; int wide = 1; while (x + wide < Wide && Same(At(x + wide, z))) wide++; int deep = 1;
            while (z + deep < Deep) { bool all = true; for (int k = 0; k < wide && all; k++) all = Same(At(x + k, z + deep)); if (!all) break; deep++; }
            for (int b = 0; b < deep; b++) for (int a = 0; a < wide; a++) done[At(x + a, z + b)] = true; if (patch >= last) continue;
            float west = -HallHalf + x * Cell, south = HallSouth - z * Cell; _level.Solids[patch++] = PhysicsBox.FromBounds(new(west, HallFloor + floor, south - deep * Cell), new(west + wide * Cell, HallFloor + floor + h, south));
        }
        while (patch < last) _level.Solids[patch++] = Level.Nowhere; for (int i = 0; i < Patches; i++) _laid[i] = _level.Solids[_firstPatch + i];
        for (int c = 0; c < _height.Length; c++) _height[c] += Base[c]; Exits();
    }
    private void Drop(int piece) { if (Pieces[piece].Body >= 0) _physics!.Remove(Pieces[piece].Body); Pieces.RemoveAt(piece); }

    // ---- nobody stays locked in

    /// <summary>The corners between the cells from which one can walk to the door, stepping up no more than a body can and dropping as far as one likes. A body is a little wider than a cell, so on a corner it needs all four cells around it.</summary>
    private readonly bool[] _free = new bool[(Wide + 1) * (Deep + 1)]; private readonly Dictionary<Fighter, (Vector3 At, int Since)> _stays = [];
    /// <summary>The corners one can walk to from the door.</summary>
    private readonly bool[] _open = new bool[(Wide + 1) * (Deep + 1)];
    private const float Steps = .405f;
    private void Exits()
    {
        _posted ??= Posts(); Flood(_free, false); Flood(_open, true);
    }
    private void Flood(bool[] seen, bool there)
    {
        Array.Clear(seen); var queue = new Queue<int>(); int door = Wide / 2 + (Wide + 1) * 4; seen[door] = true; queue.Enqueue(door);
        while (queue.TryDequeue(out int c)) { int x = c % (Wide + 1), z = c / (Wide + 1); foreach (var (dx, dz) in Ways) { int u = x + dx, v = z + dz, k = u + (Wide + 1) * v; if (u < 1 || v < 1 || u >= Wide || v >= Deep || seen[k] || Stand(u, v) is var next && (next > 90 || (there ? next - Stand(x, z) : Stand(x, z) - next) >= Steps)) continue; seen[k] = true; queue.Enqueue(k); } }
    }
    // How high a body stands that is centred on a corner.
    private float Stand(int x, int z) { float top = 0; for (int b = -1; b <= 0; b++) for (int a = -1; a <= 0; a++) { int c = At(x + a, z + b); top = Max(top, _posted![c] ? 99 : _height[c]); } return top; }
    private bool Shut(Vector3 feet)
    {
        float along = (feet.X + HallHalf) / Cell, down = (HallSouth - feet.Z) / Cell; bool any = false;
        for (int z = (int)down; z <= (int)down + 1; z++) for (int x = (int)along; x <= (int)along + 1; x++) { if (x < 1 || z < 1 || x >= Wide || z >= Deep || Stand(x, z) - (feet.Y - HallFloor) >= Steps) continue; if (_free[x + (Wide + 1) * z]) return false; any = true; }
        // Between a pillar's foot and the wall there is no corner to stand on, and nothing to take away either.
        return any || !_posted![At(Math.Clamp((int)along, 0, Wide - 1), Math.Clamp((int)down, 0, Deep - 1))];
    }
    // Whoever kneels waits for the one who beat him, and that one has to come close enough to speak or to strike.
    private static bool Counts(Fighter f) => f.Doing != Doing.Dead;
    private bool Far(Vector3 feet)
    {
        int along = (int)Round((feet.X + HallHalf) / Cell), down = (int)Round((HallSouth - feet.Z) / Cell);
        for (int z = Math.Max(1, down - 5); z <= Math.Min(Deep - 1, down + 5); z++) for (int x = Math.Max(1, along - 5); x <= Math.Min(Wide - 1, along + 5); x++) if (_open[x + (Wide + 1) * z]) return false;
        return true;
    }
    /// <summary>Stones that close somebody in give way after a moment.</summary>
    private void Release(World world)
    {
        if (Pieces.Count == 0 || _time % 15 != 0) return;
        foreach (var f in world.Fighters)
        {
            if (!Counts(f) || f.Feet.Z > HallSouth - .5f || f.Feet.Z < HallNorth || Abs(f.Feet.X) > 14.4f) { _stays.Remove(f); continue; }
            if (!_stays.TryGetValue(f, out var stay) || Vector3.DistanceSquared(stay.At, f.Feet) > 1.2f) { _stays[f] = (f.Feet, _time); continue; }
            if (_time - stay.Since < 90 || !(f.Alive ? Shut(f.Feet) : Far(f.Feet))) continue; _stays[f] = (f.Feet, _time); Settle(world);
        }
    }

    /// <summary>The cells under a stone and how high it reaches there above the floor.</summary>
    private static void Spread(Loose loose, Action<int, float> each)
    {
        // One steps over a band of iron and a heap of chain.
        if (loose.Name is "buckled" or "links") return;
        Vector3 low = new(1e9f), high = new(-1e9f); foreach (var p in loose.Points) { var q = Vector3.Transform(p, loose.Turn); low = Vector3.Min(low, q); high = Vector3.Max(high, q); }
        // A tilted stone is thinner at its ends, so the box around it is drawn in a little.
        low = low * .80f + loose.At; high = high * .86f + loose.At; float top = high.Y - HallFloor; if (top > 3.4f) return; int x0 = Math.Max(0, (int)Round((low.X + HallHalf) / Cell)), x1 = Math.Min(Wide, (int)Round((high.X + HallHalf) / Cell)), z0 = Math.Max(0, (int)Round((HallSouth - high.Z) / Cell)), z1 = Math.Min(Deep, (int)Round((HallSouth - low.Z) / Cell));
        for (int z = z0; z < z1; z++) for (int x = x0; x < x1; x++) each(At(x, z), top);
    }
    /// <summary>Take away what lies between two points of the floor, so that a scene has room there. Do it on a cut, because nothing falls or sounds.</summary>
    public void Room(World world, Vector3 from, Vector3 to, float reach)
    {
        var (a, b) = (new Vector2(from.X, from.Z), new Vector2(to.X, to.Z)); var way = b - a; bool any = false;
        for (int i = Pieces.Count - 1; i >= 0; i--)
        {
            var loose = Pieces[i]; var at = new Vector2(loose.At.X, loose.At.Z); float along = Math.Clamp(Vector2.Dot(at - a, way) / Max(1e-4f, way.LengthSquared()), 0, 1);
            if (Vector2.Distance(at, a + way * along) > reach + .4f * Cbrt(loose.Bulk) || loose.At.Y > HallFloor + 4) continue; Drop(i); any = true;
        }
        if (any) Settle(world);
    }

    private void Clear(Vector3 at, float reach, float top)
    {
        for (int c = 0; c < _height.Length; c++) if (Vector2.DistanceSquared(Middle(c), new(at.X, at.Z)) < reach * reach) { _height[c] = Min(_height[c], Max(0, Rise * Floor((top - Base[c] + .05f) / Rise))); _kept[c] = true; }
    }

    private void OpenWays(World world)
    {
        // A cell can be walked when a body fits there: none of its neighbours stands more than one step above it.
        var flat = new bool[_height.Length]; float Level(int c) => Base[c] + _height[c]; 
        var post = _posted ??= Posts(); void Flatten() { for (int z = 0; z < Deep; z++) for (int x = 0; x < Wide; x++) { int c = At(x, z); bool ok = !post[c]; foreach (var (dx, dz) in Ways) { int u = x + dx, v = z + dz; if (u < 0 || v < 0 || u >= Wide || v >= Deep) { ok &= u < 0 || u >= Wide ? false : true; continue; } ok &= Level(At(u, v)) - Level(c) < Steps; } flat[c] = ok; } }
        for (int round = 0; round < 6; round++)
        {
            Flatten(); var from = new int[_height.Length]; var cost = new float[_height.Length]; Array.Fill(cost, float.MaxValue); Array.Fill(from, -1); var queue = new PriorityQueue<int, float>(); int door = At(Wide / 2, 3); cost[door] = 0; queue.Enqueue(door, 0);
            while (queue.TryDequeue(out int c, out float price)) { if (price > cost[c]) continue; int x = c % Wide, z = c / Wide; foreach (var (dx, dz) in Ways) { int u = x + dx, v = z + dz; if (u < 0 || v < 0 || u >= Wide || v >= Deep) continue; int k = At(u, v); if (post[k]) continue; float step = Abs(Level(k) - Level(c)), pay = price + 1 + (flat[k] && step < Steps ? 0 : 6 + 12 * _height[k]); if (pay < cost[k]) { cost[k] = pay; from[k] = c; queue.Enqueue(k, pay); } } }
            // Everyone alive, the throne and both long sides of the hall have to be within reach.
            bool closed = false; void Reach(Vector3 point)
            {
                int c = At(Math.Clamp((int)((point.X + HallHalf) / Cell), 1, Wide - 2), Math.Clamp((int)((HallSouth - point.Z) / Cell), 0, Deep - 1)); if (cost[c] == float.MaxValue) return; bool blocked = false; for (int k = c; from[k] >= 0; k = from[k]) blocked |= !flat[k] || Abs(Level(k) - Level(from[k])) >= Steps; if (!blocked) return; closed = true;
                for (int k = c; from[k] >= 0; k = from[k]) if (!flat[k] || Abs(Level(k) - Level(from[k])) >= Steps) { int x = k % Wide, z = k / Wide; for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) { int u = x + a, v = z + b; if (u < 0 || v < 0 || u >= Wide || v >= Deep) continue; int n = At(u, v); if (_height[n] > Rise) _height[n] = Rise; _kept[n] = true; } }
            }
            foreach (var f in world.Fighters) if (Counts(f) && f.Feet.Z < HallSouth && f.Feet.Z > HallNorth) Reach(f.Feet); Reach(new(0, 0, -93)); foreach (float z in (float[])[-60, -76, -92]) foreach (int side in (int[])[-1, 1]) Reach(new(side * 11.5f, 0, z)); if (!closed) return;
        }
    }
    private static bool[]? _posted;
    private static bool[] Posts() => [.. Enumerable.Range(0, Base.Length).Select(c => { var m = Middle(c); for (int p = 0; p < 10; p++) { var f = HallStones.Foot(p); if (Abs(m.X - f.X) < 1.2f && Abs(m.Y - f.Z) < 1.2f) return true; } return Abs(m.X) > 14.5f; })];
}
