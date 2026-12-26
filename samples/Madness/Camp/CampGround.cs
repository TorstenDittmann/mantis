using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Lake's camp below the mountains: tents, stores, planes, the dogs' corral and the walls of snow. Chapters 3, 4, 6, 11 and 14 share it, and it changes by the facts.</summary>
internal sealed class CampGround : Place
{
    public static readonly Vector3 Table = Plan.Lab, Corral = Plan.Corral, Tents = new(-8, 0, -14), Planes = new(10, 0, 44), Wireless = Plan.Wireless;

    /// <summary>It is the night of chapter 4 again, whatever has happened since, and the camp still stands.</summary>
    public bool Tonight { get; init; }

    /// <summary>What one wall of a tent is: whole, torn open from top to bottom, or gone with the wind.</summary>
    internal enum Cloth { Whole, Torn, Gone }
    private sealed class Sheet { public int Body; public Cloth State; public Vector3 From, To; public Mesh[]? Looks; }
    private readonly Dictionary<string, Sheet> _sheets = []; private readonly Dictionary<string, (int Count, List<int>[] Bodies)> _walls = [];
    private readonly Standing _standing = new(), _clean = new(), _marked = new(); private readonly Dictionary<string, (Mesh Mesh, Instance[][] Courses)[]> _blocks = []; private Level _level = null!; private bool _after, _night; private readonly HashSet<string> _down = [];

    /// <summary>The camp of a chapter, which knows its tents and walls.</summary>
    public static CampGround Of(World world) => (CampGround)world.Level.Places.First(p => p is CampGround);

    // ---- Solids

    public override void Lay(World world, Level level)
    {
        if (_burst) { _burst = false; if (_ring != null) _blocks["dogs"] = _ring; } Glow = 1; _banks.Clear(); _level = level; _after = !Tonight && world.Facts.Contains("night.over"); _night = world.Facts.Contains("cave.found"); level.Land((x, z) => High(x, z) + Drifted(x, z), new(-80, -70), 620, 2, (_, _) => Stuff.Packed);
        if (_after) (level.Storm, level.Swept) = ((new(.3f, .954f), 2.1f), Swept);
        foreach (var tent in TentPlan.All) LayTent(level, tent);
        if (_after) { foreach (string gone in (string[])["mess-a0", "mess-a1", "mess-b2", "mess-e", "wireless-e", "wireless-b0", "lab-b0"]) Set(gone, Cloth.Torn); foreach (string gone in (string[])["mess-a2", "mess-b1", "mess-w"]) Set(gone, Cloth.Gone); }
        for (int i = 0; i < 4; i++) { var at = On(Plan.Bunks[i]); if (!Flat(i)) level.Solid(Solid.Cone(1.72f, .16f, 2.7f, 4).Collider(), at + new Vector3(0, 1.35f, 0), Exact.Turn(Vector3.UnitY, Math.PI / 4), Stuff.Cloth); }
        foreach (var wall in WallPlan.All) LayWall(level, wall, wall.Courses(world.Facts));
        for (int i = 0; i < 4; i++) MantisProject.Planes.Lay(level, Stands(i), 0, Looks(i));
        foreach (var (_, at, half, turn) in Stacks()) level.Solid([RigidShape.Box(half)], On(at) + new Vector3(0, half.Y, 0), Exact.Turn(Vector3.UnitY, turn), Stuff.Wood);
        if (!_after) { var lab = On(Plan.Lab); level.Box(lab + new Vector3(-1.5f, 0, -3), lab + new Vector3(1.02f, .87f, -2.22f), Stuff.Wood); level.Box(lab + new Vector3(-1.95f, 0, 1.95f), lab + new Vector3(-1.3f, .84f, 2.6f), Stuff.Metal); level.Box(lab + new Vector3(1.38f, 0, 1.88f), lab + new Vector3(2.12f, .73f, 2.52f), Stuff.Wood); level.Box(lab + new Vector3(-1.32f, 0, -.5f), lab + new Vector3(-.76f, .3f, .32f), Stuff.Wood); level.Box(lab + new Vector3(.76f, 0, -1.76f), lab + new Vector3(1.28f, .84f, -1.08f), Stuff.Wood); }
        // The table in the middle of Lake's tent, and the stove and the table of the mess.
        level.Box(On(Plan.Lab) + new Vector3(-.55f, 0, -1.3f), On(Plan.Lab) + new Vector3(.55f, _after ? .92f : .64f, 1.3f), Stuff.Wood); level.Box(On(Plan.Mess) + new Vector3(-3.6f, 0, -.45f), On(Plan.Mess) + new Vector3(-1.9f, .8f, .45f), Stuff.Wood);
    }
    // Between the drifts the storm has polished the old snow in long lanes, along the way that it blew.
    private static float Swept(float x, float z)
    {
        float along = x * .3f + z * .954f, across = x * .954f - z * .3f, lane = .62f * SeededNoise.Gradient(across / 5.5f + 1.2f * SeededNoise.Gradient(along / 31, 9), 4) + .38f * SeededNoise.Gradient(across / 2.1f + SeededNoise.Gradient(along / 13, 5), 6) + .5f * SeededNoise.Gradient(along / 24 + across / 60, 8); return MantisProject.Range.Smooth(.02f, .30f, lane);
    }
    // The planes stand where they stood before the storm, and the snow has drifted against them.
    private float Drifted(float x, float z) { float high = 0; if (_after) for (int i = 0; i < 4; i++) { var at = Plan.Plane(i); high = MathF.Max(high, MantisProject.Planes.Drift(Looks(i), x - at.X, z - at.Z)); } return high; }
    private Vector3 Stands(int plane) { var at = On(Plan.Plane(plane)); return at - new Vector3(0, Drifted(at.X, at.Z), 0); }
    private Vector3 On(Vector3 at) => _level.On(at.X, at.Z) + new Vector3(0, at.Y, 0);
    /// <summary>The mountains above the camp, for the places of a chapter that is played here. Its packs are <see cref="CampLook.Wide"/>.</summary>
    public static Mountains Range => new(Mountains.Camp, new(-340, -330, 180, 190), camp: true);
    // Near its edge the ground of the camp becomes flat and then goes under the snow of the mountains, so that they meet in one line and do not flicker through each other.
    private static float High(float x, float z)
    {
        float inside = MathF.Min(MathF.Min(x + 390, 230 - x), MathF.Min(z + 380, 240 - z)), flat = MantisProject.Range.Smooth(85, 54, inside); return MantisProject.Range.Height(x, z) * (1 - flat) + .08f * flat - 5 * MantisProject.Range.Smooth(44, 14, inside);
    }
    private PlaneLook Looks(int plane) => !_after ? PlaneLook.Whole : plane switch { 0 => PlaneLook.Buried, 1 => PlaneLook.WreckLeft, 2 => PlaneLook.WreckNose, _ => PlaneLook.Whole };
    private bool Flat(int bunk) => _after && bunk is 1 or 2 && _after;

    private void LayTent(Level level, TentPlan tent)
    {
        var at = On(tent.At); float x = tent.Long / 2, z = tent.Wide / 2; var a = tent.Out(new(-x, 0, -z)); var b = tent.Out(new(x, 0, z));
        level.Zones.Add(new(tent.Name, Vector3.Min(a, b) + new Vector3(0, at.Y - 1, 0), Vector3.Max(a, b) + new Vector3(0, at.Y + TentPlan.Ridge, 0), "tent") { Shelter = _after && tent.Name == "mess" ? .3f : .92f, Warmer = _after ? 2 : 22 });
        foreach (var (name, from, to) in tent.Walls())
        {
            var way = to - from; float length = Exact.Length(way); var middle = On((from + to) / 2) + new Vector3(0, 1.3f, 0); var turn = Exact.Turn(Vector3.UnitY, Math.Atan2(-way.Z, way.X)); bool door = name == tent.Door;
            // The solid is higher than the canvas, so that nobody pulls himself up on it. A door is open in the middle, as wide as a man with a load.
            RigidShape[] shapes = door ? [RigidShape.Box(new((length - 1.1f) / 4, 1.3f, .04f), new(-(length + 1.1f) / 4, 0, 0)), RigidShape.Box(new((length - 1.1f) / 4, 1.3f, .04f), new((length + 1.1f) / 4, 0, 0))] : [RigidShape.Box(new(length / 2, 1.3f, .04f))];
            _sheets[$"{tent.Name}-{name}"] = new() { Body = level.Solid(shapes, middle, turn, Stuff.Cloth), From = On(from), To = On(to) };
        }
        foreach (float end in (ReadOnlySpan<float>)[-x + .12f, x - .12f]) { var post = On(tent.Out(new(end, 0, 0))); if (!(tent.Door is "e" or "w")) level.Box(post - new Vector3(.05f, 0, .05f), post + new Vector3(.05f, TentPlan.Ridge, .05f), Stuff.Wood); }
    }

    /// <summary>Tear a wall of a tent open, or let the wind have it. The names are those of <see cref="TentPlan.Walls"/> behind the tent's, such as "mess-a1".</summary>
    public void Set(string sheet, Cloth state)
    {
        var it = _sheets[sheet]; if (state <= it.State) return; it.State = state; _level.Rigid.SetEnabled(it.Body, false);
    }
    public Cloth State(string sheet) => _sheets[sheet].State;
    /// <summary>The foot of a wall on both sides, seen from outside left to right.</summary>
    public (Vector3 From, Vector3 To) Foot(string sheet) => (_sheets[sheet].From, _sheets[sheet].To);
    /// <summary>A tent whose roof is down.</summary>
    public void Fall(string tent) { _down.Add(tent); foreach (string name in _sheets.Keys) if (name.StartsWith(tent, StringComparison.Ordinal)) Set(name, Cloth.Gone); }

    /// <summary>A bank of hard snow beside a wall, from which its blocks are cut one after the other.</summary>
    internal sealed class SnowBank(Matrix4x4[] blocks, int[] bodies, Vector3 ahead)
    {
        public Matrix4x4[] Blocks { get; } = blocks; public int[] Bodies { get; } = bodies; public int Gone { get; set; }
        /// <summary>The face of the next block, toward the wall.</summary>
        public Vector3 Next => Blocks[Math.Min(Gone, Blocks.Length - 1)].Translation + Exact.Scale(ahead, .25f);
    }
    private readonly Dictionary<string, SnowBank> _banks = [];
    /// <summary>The bank beside a wall. It is laid when somebody first asks for it.</summary>
    public SnowBank Bank(string wall)
    {
        if (_banks.TryGetValue(wall, out var bank)) return bank; var plan = WallPlan.All.First(w => w.Name == wall); var middle = WallPlan.Quarry(wall); var nearest = plan.Path.MinBy(p => (p - middle).LengthSquared()); var (sin, cos) = Exact.SinCos(Math.Atan2(-(nearest.X - middle.X), -(nearest.Z - middle.Z))); var ahead = new Vector3(-sin, 0, -cos); var side = new Vector3(cos, 0, -sin); var blocks = new List<Matrix4x4>(); var bodies = new List<int>();
        // From the top and from the side of the wall.
        for (int row = 0; row < 2; row++) for (int high = 1; high >= 0; high--) for (int k = 0; k < 4; k++)
        {
            var at = On(middle + Exact.Scale(side, (k - 1.5f) * .745f) + Exact.Scale(ahead, .25f - row * .475f)) + new Vector3(0, .17f + high * .375f, 0); float turn = MathF.Atan2(-side.Z, side.X); blocks.Add(Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at)); bodies.Add(_level.Solid([RigidShape.Box(new(.37f, .19f, .235f))], at, Exact.Turn(Vector3.UnitY, Math.Atan2(-side.Z, side.X)), Stuff.Snow));
        }
        return _banks[wall] = new([.. blocks], [.. bodies], ahead);
    }
    /// <summary>One block less. When the bank is used up the wind has filled it again.</summary>
    public void Cut(string wall)
    {
        var bank = Bank(wall); _level.Rigid.SetEnabled(bank.Bodies[bank.Gone], false); if (++bank.Gone < bank.Blocks.Length) return; bank.Gone = 0; foreach (int id in bank.Bodies) _level.Rigid.SetEnabled(id, true);
    }
    /// <summary>Draws a block in somebody's arms.</summary>
    public void Carried(Scene scene, Matrix4x4 at) { if (_loads.Length > 0) scene.Batches.Add(new(_loads[0], [new(Matrix4x4.CreateScale(.82f, .90f, .86f) * at, Vector4.One)]) { Id = "camp-block" }); }
    private Mesh[] _loads = [];

    // The course that grows: where a block was set, and when. The men set theirs beside it, so it spreads from there.
    private readonly Dictionary<string, (int Course, List<(Vector3 At, int Tick)> Set)> _fresh = [];
    public void Lay(string wall, Vector3 at, int tick) { int course = Courses(wall); if (!_fresh.TryGetValue(wall, out var it) || it.Course != course) _fresh[wall] = it = (course, []); it.Set.Add((at, tick)); }
    /// <summary>The wind took what was not finished.</summary>
    public void Blown(string wall) => _fresh.Remove(wall);

    private void LayWall(Level level, WallPlan wall, int courses)
    {
        var bodies = new List<int>[WallPlan.Most]; for (int c = 0; c < WallPlan.Most; c++)
        {
            bodies[c] = []; for (int i = 0; i + 1 < wall.Path.Length; i++)
            {
                if (Broken(wall, i, c)) continue; var (a, b) = (On(wall.Path[i]), On(wall.Path[i + 1])); var way = b - a; float length = MathF.Sqrt(way.X * way.X + way.Z * way.Z);
                int id = level.Solid([RigidShape.Box(new(length / 2 + .1f, WallPlan.Course / 2, WallPlan.Thick / 2))], (a + b) / 2 + new Vector3(0, WallPlan.Course * (c + .5f) - .06f, 0), Exact.Turn(Vector3.UnitY, Math.Atan2(-way.Z, way.X)), Stuff.Snow); level.Rigid.SetEnabled(id, c < courses); bodies[c].Add(id);
            }
        }
        _walls[wall.Name] = (courses, bodies);
    }
    /// <summary>The dogs broke out toward the camp, which was not the side of the wind, and the planes' wall lost what stood highest.</summary>
    private bool Broken(WallPlan wall, int part, int course) => (_after || _burst && wall.Name == "dogs") && (wall.Name == "dogs" ? part is 3 or 4 || part is 2 or 5 && course > 0 || course > 1 && Maker.Hash(part, course) > .4f : course > 0 && Maker.Hash(part * 7 + 3, course) > .8f - course * .13f);
    public bool Burst => _after || _burst; private bool _burst; private (Mesh Mesh, Instance[][] Courses)[]? _ring;
    /// <summary>The dogs break out of their ring.</summary>
    public void Break()
    {
        if (Burst) return; _burst = true; Build("dogs", Math.Max(2, Courses("dogs"))); var (courses, bodies) = _walls["dogs"]; for (int c = 0; c < bodies.Length; c++) { for (int i = 0; i < bodies[c].Count; i++) if (Broken(WallPlan.Dogs, i, c)) { _level.Rigid.SetEnabled(bodies[c][i], false); bodies[c][i] = -1; } bodies[c].RemoveAll(id => id < 0); }
        Blown("dogs"); if (_blocks.Remove("dogs", out _ring)) _blocks["dogs"] = Blocks(WallPlan.Dogs);
    }
    public int Courses(string wall) => _walls[wall].Count;
    /// <summary>Let a wall stand this many courses high.</summary>
    public void Build(string wall, int courses) { var (_, bodies) = _walls[wall]; courses = Math.Clamp(courses, 0, WallPlan.Most); for (int c = 0; c < bodies.Length; c++) foreach (int id in bodies[c]) _level.Rigid.SetEnabled(id, c < courses); _walls[wall] = (courses, bodies); }

    /// <summary>Boxes, tins and barrels: what it is, where its foot is, half its size and its turn.</summary>
    private static IEnumerable<(string Thing, Vector3 At, Vector3 Half, float Turn)> Stacks()
    {
        var s = Plan.Stores; for (int i = 0; i < 5; i++) for (int k = 0; k < (i % 3 == 1 ? 1 : 2); k++) yield return (i % 2 == 0 ? "crate" : "chest", s + new Vector3(i * 1.12f - 2.2f, k * .71f, .1f * (i % 2)), new(.48f, .355f, .36f), .06f * (i - 2) + .1f * k);
        for (int i = 0; i < 4; i++) yield return ("case", s + new Vector3(i * 1.25f - 1.6f, 0, 1.7f + .1f * (i % 2)), new(.5f, .2f, .3f), 1.5f + i * .1f);
        for (int i = 0; i < 9; i++) yield return ("drum", Plan.Fuel + new Vector3(i % 5 * .68f, 0, i / 5 * .72f), new(.29f, .44f, .29f), i);
        foreach (var (at, turn) in ((Vector3, float)[])[(Plan.Mess + new Vector3(3.2f, 0, -1.7f), .1f), (Plan.Mess + new Vector3(3.3f, 0, -.7f), -.05f)]) yield return ("crate", at, new(.48f, .355f, .36f), turn);
    }

    // ---- Looks

    private static readonly Vector3 Sailcloth = Maker.Tone(0x9f9686), Dark = Maker.Tone(0x5f564b), // One bolt of undyed canvas for the whole camp, and some of it is tarred.
         Pole = Maker.Tone(0xa58058), Iron = Maker.Tone(0x6c7074);

    public override IEnumerable<float> Load(World world)
    {
        CampLook.Of(Finish.Canvas, _after); yield return .1f; float done = .1f;
        foreach (var tent in TentPlan.All)
        {
            foreach (var (name, _, _) in tent.Walls()) { var sheet = _sheets[$"{tent.Name}-{name}"]; sheet.Looks = [Wall(tent, name, false).Drawn(), Wall(tent, name, true).Drawn()]; yield return done += .01f; }
            var frame = Frame(tent, _after && tent.Name == "mess").Done(_after); if (tent.Name == "lab" && !_after) { _clean.Add("lab", frame, [new(Matrix4x4.Identity, Vector4.One)]); _marked.Add("lab", frame, [new(Matrix4x4.Identity, new(1, 1, 1, .5f))]); } else _standing.Add(tent.Name, frame, [new(Matrix4x4.Identity, Vector4.One)]); yield return done += .02f;
        }
        var bunks = new Maker(); for (int i = 0; i < 4; i++) { if (Flat(i)) Heap(bunks, On(Plan.Bunks[i]), i); else Bunk(bunks, On(Plan.Bunks[i]), i); yield return done += .02f; } _standing.Add("bunks", bunks, _after); yield return .6f;
        foreach (var wall in WallPlan.All) { _blocks[wall.Name] = Blocks(wall); yield return done += .02f; } _loads = [.. _blocks[WallPlan.All[0].Name].Select(b => b.Mesh)];
        var drums = Drum().Done(_after); _standing.Add("drums", drums, [.. Stacks().Where(s => s.Thing == "drum").Select(s => new Instance(Matrix4x4.CreateRotationY(s.Turn) * Matrix4x4.CreateTranslation(On(s.At)), Vector4.One))]); yield return done += .01f;
        var stores = new Maker(); int number = 0; foreach (var (thing, at, half, turn) in Stacks()) if (thing != "drum") { stores.Join(Wares.Of(thing, half, ++number * 13), Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(On(at))); yield return done += .003f; } _standing.Add("stores", stores, _after); yield return done += .01f;
        // What only shows in the middle of the night must not be made then.
        if (!_after) { _boot ??= Relics.Boot().Done(false, inside: true); yield return done += .01f; _flap ??= Flap(); yield return done += .01f; _saw ??= Relics.SnowSaw().Done(false); yield return done += .01f; }
        foreach (float part in Furnish()) yield return .82f + part * .1f; _standing.Add("poles", Signs(), _after); yield return .93f; for (int i = 0; i < 4; i++) foreach (float part in MantisProject.Planes.Ready(Looks(i))) yield return .93f + (i + part) * .017f;
    }
    private Mesh Wall(TentPlan tent, string name, bool torn)
    {
        var (from, to) = tent.Walls().Where(w => w.Name == name).Select(w => (On(w.From), On(w.To))).First(); var way = to - from; float length = way.Length(); var outward = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, way)); bool gable = name is "w" or "e", door = name == tent.Door; int seed = name[0] * 7 + name[^1];
        float Top(float u) => gable ? TentPlan.Wall + (TentPlan.Ridge - TentPlan.Wall) * (1 - MathF.Abs(u * 2 - 1)) : TentPlan.Wall;
        var maker = new Maker(); var tone = Sailcloth * (.9f + .2f * Maker.Hash(seed));
        // After the storm the wall that it blew on is pressed in, the one behind hangs out like a sail, and folds run down from where the cloth is tied.
        float push = !_after ? .055f : outward.Z < -.4f ? -.11f : outward.Z > .4f ? .19f : .10f, fold = _after ? .020f : .006f;
        Vector3 At(float u, float v) => from + way * u + new Vector3(0, v * Top(u) - .05f, 0) + outward * (.02f + (push * MathF.Sin(MathF.Min(1, v * 1.1f) * MathF.PI) + fold * MathF.Sin(u * length * 8.5f + seed + 1.6f * MathF.Sin(v * 2.4f + seed)) * (.35f + .65f * v)) * MathF.Sin(u * MathF.PI));
        // A piece of the wall between two edges, which may be crooked, and two heights. The weave runs on across all pieces.
        void Piece(Func<float, float> left, Func<float, float> right, Func<float, float> low, int columns, int rows, Func<float, float, float> loose, Func<float, float, Vector3>? shift = null)
        {
            float V(float s, float t) => float.Lerp(low((left(0) + (right(0) - left(0)) * s)), 1, t); float U(float s, float t) { float v = V(s, t); return float.Lerp(left(v), right(v), s); }
            maker.Sheet(Finish.Canvas, (s, t) => At(U(s, t), V(s, t)) + (shift?.Invoke(U(s, t), V(s, t)) ?? default), new(length, TentPlan.Wall), columns, rows, tone, (s, t) => loose(U(s, t), V(s, t)), null, (s, t) => new(U(s, t) * length, V(s, t) * TentPlan.Wall));
        }
        float Calm(float u, float v) => .28f * MathF.Sin(u * MathF.PI) * MathF.Sin(v * MathF.PI);
        if (door)
        {
            float half = .5f / length, l = .5f - half, r = .5f + half; Piece(_ => 0, _ => l, _ => 0, (int)(l * length / .11f), 20, Calm); Piece(_ => r, _ => 1, _ => 0, (int)(l * length / .11f), 20, Calm); Piece(_ => l, _ => r, u => 1.95f / Top(u), 10, 6, Calm);
        }
        else if (torn)
        {
            // One long rip from the shoulder to the ground. The threads hold here and there, so its edges are never straight, and the wind has pulled both sides out.
            const float high = .90f; float Jag(float v, int side) { float x = v * 34, k = MathF.Floor(x); float a = Maker.Hash((int)k + side, seed), b = Maker.Hash((int)k + 1 + side, seed); return (a + (b - a) * (x - k) - .5f) * .11f + .05f * MathF.Sin(v * 19 + side); }
            float Middle(float v) => .5f + (.10f * MathF.Sin(v * 6 + seed) + .16f * (v - .4f)) / length; float Wide(float v) => v >= high ? 0 : .82f * MathF.Pow(1 - v / high, .58f) * MathF.Min(1, (high - v) * 9); float Left(float v) => Middle(v) - (Wide(v) + (v < high ? Jag(v, 100) * MathF.Min(1, (high - v) * 6) : 0)) / length; float Right(float v) => Middle(v) + (Wide(v) + (v < high ? Jag(v, 300) * MathF.Min(1, (high - v) * 6) : 0)) / length;
            float Edge(float u, float v) => MathF.Max(0, MathF.Abs(u - Middle(v)) * length - Wide(v)); float Loose(float u, float v) => MathF.Min(2.6f, .25f + 2.4f * MathF.Exp(-Edge(u, v) / .30f) * Math.Clamp((high + .05f - v) * 2, 0, 1)); Vector3 Curl(float u, float v) { float c = MathF.Exp(-Edge(u, v) / .13f) * Wide(v); return outward * (.32f * c) - new Vector3(0, .10f * c, 0); }
            Piece(_ => 0, Left, _ => 0, 26, 64, Loose, Curl); Piece(Right, _ => 1, _ => 0, 26, 64, Loose, Curl);
            // Rags that still hang from the top, and threads from every edge.
            for (int i = 0; i < 5; i++)
            {
                float v = high - .05f - .11f * i * Maker.Hash(i, seed), u = Middle(v) + (Maker.Hash(i, seed + 1) - .5f) * 1.5f * Wide(v) / length, wide = .05f + .08f * Maker.Hash(i, seed + 2), far = .22f + .55f * Maker.Hash(i, seed + 3); var top = At(u, v) + outward * .05f; float lean = (Maker.Hash(i, seed + 4) - .5f) * .3f; var along = Vector3.Normalize(way);
                maker.Sheet(Finish.Canvas, (s, t) => top + along * ((s - .5f) * wide * (1 - .7f * t * t) + lean * t * t * far + .012f * MathF.Sin(t * 23 + s * 5 + i)) - new Vector3(0, t * far, 0) + outward * (.16f * t * t * far * 3), new(wide, far), 4, 14, tone * .95f, (_, t) => .5f + 2.1f * t);
            }
            for (int i = 0; i < 70; i++)
            {
                float v = .04f + .85f * Maker.Hash(i, seed + 7), u = i % 2 == 0 ? Left(v) : Right(v), far = .03f + .17f * MathF.Pow(Maker.Hash(i, seed + 8), 3); var top = At(u, v) + Curl(u, v); var along = Vector3.Normalize(way) * (i % 2 == 0 ? 1 : -1); maker.Sheet(Finish.Canvas, (s, t) => top + along * (t * .4f * far + (s - .5f) * .0035f) - new Vector3(0, t * t * far, 0) + outward * (s * .001f), new(.0035f, far), 1, 5, tone, (_, t) => 1.6f + t);
            }
        }
        else Piece(_ => 0, _ => 1, _ => 0, (int)(length / .11f), 20, Calm);
        // The flap of the door is rolled to one side and tied.
        if (door) maker.Add(Finish.Canvas, Solid.Tube(Curve.Line(new(0, .1f, 0), new(0, 1.85f, 0)), .07f, sides: 10), Matrix4x4.CreateTranslation(from + way * (.5f - .56f / length) + outward * .09f), tone * .85f);
        return maker.Done(_after)[0].Mesh;
    }

    /// <summary>What does not change while the tent stands: the roof, poles, ropes and the snow against its foot.</summary>
    private Maker Frame(TentPlan tent, bool wrecked)
    {
        var m = new Maker(); float x = tent.Long / 2, z = tent.Wide / 2, up = TentPlan.Wall, top = TentPlan.Ridge; Vector3 P(float a, float h, float b) => On(tent.Out(new(a, 0, b))) + new Vector3(0, h, 0); int bays = tent.Bays;
        foreach (float end in (ReadOnlySpan<float>)[-x + .12f, x - .12f])
        {
            // The pole at the door stands on a crossbar between two legs, so that a man with a load comes through.
            bool door = tent.Door == (end > 0 ? "e" : "w"); m.Beam(Finish.Timber, P(end, door ? 2.08f : -.2f, 0), P(end, top - .05f, 0), .085f, .085f, Pole);
            if (door) { m.Beam(Finish.Timber, P(end, 2.10f, -.80f), P(end, 2.10f, .80f), .075f, .075f, Pole); foreach (float leg in (ReadOnlySpan<float>)[-.74f, .74f]) m.Beam(Finish.Timber, P(end, -.2f, leg), P(end, 2.10f, leg), .065f, .065f, Pole); }
        }
        if (!wrecked) m.Beam(Finish.Timber, P(-x - .15f, top - .06f, 0), P(x + .15f, top - .06f, 0), .09f, .07f, Pole); else m.Beam(Finish.Timber, P(-x, top - .1f, 0), P(-.4f, .35f, .7f), .09f, .07f, Pole).Beam(Finish.Timber, P(.2f, .1f, -.4f), P(x - .3f, .5f, .9f), .09f, .07f, Pole);
        for (int i = 0; i <= bays; i++) foreach (float side in (ReadOnlySpan<float>)[-1, 1])
        {
            float at = -x + i * tent.Long / bays; if (wrecked && Maker.Hash(i, (int)side) > .6f) continue; m.Beam(Finish.Timber, P(at, -.2f, side * (z - .05f)), P(at, up, side * (z - .05f)), .06f, .06f, Pole);
            var peg = P(at + (i == 0 ? -.5f : i == bays ? .5f : 0), 0, side * (z + 1.5f)); m.Rope(P(at, up - .02f, side * (z + .16f)), peg + new Vector3(0, .12f, 0), .04f).Beam(Finish.Timber, peg - new Vector3(0, .25f, 0), peg + new Vector3(0, .2f, 0), .045f, .045f, Pole * .8f, .4f);
        }
        var tone = Sailcloth * 1.05f; foreach (float side in (ReadOnlySpan<float>)[-1, 1])
        {
            // The roof hangs between its poles, more under the snow of a storm, and its edge stands out over the walls.
            Vector3 Roof(float u, float v) { float a = (u - .5f) * (tent.Long + .36f) * side, bay = MathF.Pow(MathF.Sin(Math.Clamp(u, 0, 1) * MathF.PI * bays), 2), sag = (_after ? .17f : .085f) * bay * MathF.Sin(MathF.Pow(v, 1.3f) * MathF.PI) + .05f * MathF.Sin(v * MathF.PI) + (_after ? .075f : .04f) * bay * v * v * v * v; return P(a, float.Lerp(top, up - .07f, v) - sag + .01f, side * (z + .2f) * v); }
            // A strip hangs from the edge, frayed and never straight.
            if (!wrecked) m.Sheet(Finish.Canvas, (u, v) => { float far = .10f + .035f * MathF.Sin(u * tent.Long * 5 + side) + .05f * Maker.Hash((int)(u * tent.Long * 9), 7); return Roof(u, 1) + new Vector3(0, -far * v, 0) + (P(0, 0, side) - P(0, 0, 0)) * (.03f * MathF.Sin(u * tent.Long * 7) * v); }, new(tent.Long, .14f), (int)(tent.Long / .07f), 3, tone * .9f, (_, v) => .3f + 1.2f * v);
            // What the storm has left on it lies in the hollows between the poles, and most of it on the side behind the wind.
            if (_after && !wrecked)
            {
                float lee = (P(0, 0, side) - P(0, 0, 0)).Z * .5f + .62f; int seed = tent.Name[0] + (int)side; m.Sheet(Finish.Snow, (u, v) => { float w = .22f + .80f * v, bay = MathF.Pow(MathF.Sin(u * MathF.PI * bays), 2), cloud = Grain.Cloud(new(u * tent.Long * 1.1f, v * 2.2f, seed), 3), edge = MathF.Min(1, MathF.Min(u, 1 - u) * tent.Long * 2.2f) * MathF.Min(1, v * 3.2f), high = edge * lee * (.055f + .15f * bay * MathF.Sin(MathF.Min(1, v * .85f) * MathF.PI)) + .34f * (cloud - .56f) - .02f; if (v > .93f) high *= (1 - v) / .07f; return Roof(1 - u, MathF.Min(w, 1.004f)) + new Vector3(0, MathF.Max(-.03f, high), 0); }, new(tent.Long, 2.4f), (int)(tent.Long / .09f), 26, Vector3.One);
            }
            m.Sheet(Finish.Canvas, Roof, new(tent.Long, 3), (int)(tent.Long / .13f), 22, tone,
                (u, v) => wrecked ? 1.6f : (.35f * MathF.Sin(v * MathF.PI) * MathF.Pow(MathF.Sin(u * MathF.PI * bays), 2) + (v > .97f ? .5f : 0)), wrecked ? (u, v) => side < 0 ? u > .3f || v > .8f * Maker.Hash((int)(u * 40)) : Maker.Hash((int)(u * 30), 5) < v * 1.5f - .3f : null);
        }
        // Snow is heaped against the windward side, and a little lies everywhere at the foot.
        foreach (var (name, from, to) in tent.Walls()) { if (name == tent.Door) continue; var a = On(from); var b = On(to); var outward = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, b - a)); float north = MathF.Max(0, -outward.Z); m.Bank(a + outward * (.18f + .15f * north), b + outward * (.18f + .15f * north), (_after ? .5f : .2f) + north * (_after ? .8f : .3f), .35f + .4f * north, name[0] * 5 + name[^1]); }
        return m;
    }

    private void Bunk(Maker m, Vector3 at, int seed)
    {
        const float half = 1.25f, high = 2.7f; float turn = .2f * (seed - 1.5f); var q = Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn); Vector3 P(float x, float y, float z) => at + Vector3.Transform(new(x, y, z), q); var tone = seed % 2 == 0 ? Sailcloth : Dark * 1.6f;
        for (int k = 0; k < 4; k++)
        {
            float a = k * MathF.PI / 2; Vector3 Turned(float x, float y, float z) { var (s, c) = MathF.SinCos(a); return P(x * c - z * s, y, x * s + z * c); } bool front = k == 0;
            m.Beam(Finish.Timber, Turned(half + .02f, -.1f, half + .02f), Turned(-.13f, high + .32f, -.13f), .05f, .05f, Pole);
            m.Sheet(Finish.Canvas, (u, v) => { float w = float.Lerp(half, .1f, v), x = (u - .5f) * 2 * w, sag = .10f * MathF.Sin(u * MathF.PI) * MathF.Sin(v * MathF.PI); return Turned(x, v * high - .03f, w - sag); }, new(half * 2, high), 24, 26, tone, (u, v) => .5f * MathF.Sin(u * MathF.PI) * MathF.Sin(v * MathF.PI), front ? (u, v) => { float x = (u - .5f) * 2 * float.Lerp(half, .1f, v), y = v * high - .62f; return x * x + y * y < .16f; } : null);
            // Its hem lies on the ground under snow.
            m.Bank(Turned(-half - .1f, 0, half + .12f), Turned(front ? -.45f : half + .1f, 0, half + .12f), k == 2 ? .5f : .22f, k == 2 ? .5f : .28f, seed * 9 + k); if (front) m.Bank(Turned(.45f, 0, half + .12f), Turned(half + .1f, 0, half + .12f), .2f, .28f, seed * 9 + 5);
            var peg = Turned(half + 1.1f, 0, half + 1.1f); m.Rope(Turned(.62f, high * .55f, .62f), peg + new Vector3(0, .1f, 0), .05f).Beam(Finish.Timber, peg - new Vector3(0, .2f, 0), peg + new Vector3(0, .2f, 0), .045f, .045f, Pole * .8f);
        }
        // A sleeve of cloth to crawl in through.
        m.Sheet(Finish.Canvas, (u, v) => { var (s, c) = MathF.SinCos(u * MathF.Tau); float r = .41f - .1f * v + .03f * MathF.Sin(u * 21 + v * 5), z = float.Lerp(half - .3f, half + .55f, v); return P(-s * r, .62f - c * r - .28f * v * v, z); }, new(2.5f, .9f), 28, 8, tone * .9f, (u, v) => v * .6f);
    }

    /// <summary>A small tent that the wind has laid flat.</summary>
    private void Heap(Maker m, Vector3 at, int seed)
    {
        m.Beam(Finish.Timber, at + new Vector3(-1.4f, .1f, .3f), at + new Vector3(1.5f, .5f, -.6f), .05f, .05f, Pole).Beam(Finish.Timber, at + new Vector3(-.6f, .05f, 1.5f), at + new Vector3(.4f, .75f, -1.1f), .05f, .05f, Pole);
        m.Sheet(Finish.Canvas, (u, v) => { float x = (u - .5f) * 3.8f, z = (v - .5f) * 3.4f, r = MathF.Sqrt(x * x + z * z); float h = .55f * MathF.Exp(-MathF.Pow(z + .4f * x - .2f, 2) * 5) + .4f * MathF.Exp(-MathF.Pow(z - .3f * x + .1f, 2) * 9) + .3f * MathF.Exp(-((x - .7f) * (x - .7f) + (z - .4f) * (z - .4f)) * 4) + .05f * MathF.Sin(x * 6 + z * 3 + seed) + .03f * MathF.Sin(z * 11 - x * 4); return at + new Vector3(x + .1f * MathF.Sin(z * 4), h * MathF.Max(0, 1 - r * r * .22f) + .03f, z + .12f * MathF.Sin(x * 3)); }, new(3.8f, 3.4f), 44, 40, seed % 2 == 0 ? Sailcloth : Dark * 1.6f, (u, v) => MathF.Max(0, (u - .8f) * 6));
        m.Bank(at + new Vector3(-2, 0, -1.4f), at + new Vector3(2, 0, -1.3f), .7f, .9f, seed);
    }

    // Three kinds of block, all cut by hand. Each stands a little askew.
    private (Mesh, Instance[][])[] Blocks(WallPlan wall)
    {
        var makers = Enumerable.Range(0, 3).Select(k => Block(k)).ToArray(); var rows = Enumerable.Range(0, 3).Select(_ => Enumerable.Range(0, WallPlan.Most).Select(_ => new List<Instance>()).ToArray()).ToArray(); const float along = .72f;
        for (int i = 0; i + 1 < wall.Path.Length; i++) for (int c = 0; c < WallPlan.Most; c++)
        {
            var (a, b) = (On(wall.Path[i]), On(wall.Path[i + 1])); var way = b - a; float length = MathF.Sqrt(way.X * way.X + way.Z * way.Z), turn = MathF.Atan2(-way.Z, way.X); int n = Math.Max(1, (int)MathF.Round(length / along)); bool broken = Broken(wall, i, c);
            for (int k = 0; k < n; k++)
            {
                int seed = i * 97 + k * 13 + c * 7; float j = Maker.Hash(seed, 1), h = Maker.Hash(seed, 2), shift = c % 2 == 0 ? .25f : .75f; var at = a + way * ((k + shift) / n) + new Vector3(0, WallPlan.Course * (c + .5f) - .06f, 0); var pose = Matrix4x4.CreateFromYawPitchRoll(turn + (j - .5f) * .09f, (h - .5f) * .05f, (j - h) * .04f);
                if (broken) { if (c > 1 || h < .35f) continue; var outward = Vector3.Normalize(at with { Y = 0 } - Plan.Corral with { Y = 0 }); if (wall.Name != "dogs") outward = new(0, 0, 1); at = On(at with { Y = 0 } + outward * (.8f + 2.6f * j)) + new Vector3(0, .1f, 0); pose = Matrix4x4.CreateFromYawPitchRoll(j * 6, h * 2, j * 3) ; }
                rows[seed % 3][c].Add(new(Matrix4x4.CreateScale(length / n / along * (.97f + .04f * h), 1, .92f + .16f * j) * pose * Matrix4x4.CreateTranslation(at), Vector4.One));
            }
        }
        return [.. makers.Select((mesh, k) => (mesh, rows[k].Select(r => r.ToArray()).ToArray()))];
    }
    private Mesh Block(int seed)
    {
        // The saw leaves flat faces. Only the edges have crumbled, and the picture lies elsewhere on every kind.
        var (corners, order) = Rounded(new(.365f, WallPlan.Course / 2, WallPlan.Thick / 2), .035f); var points = corners.Select(v => { var p = v.Position; float dent = .004f * MathF.Sin(p.X * 9 + seed * 2 + p.Y * 4) + .003f * MathF.Sin(p.Z * 17 + p.X * 13 + seed), corner = MathF.Max(0, MathF.Abs(p.X) / .365f + MathF.Abs(p.Y) / .19f + MathF.Abs(p.Z) / .23f - 2.35f) * .06f * (.5f + Maker.Hash((int)(p.X * 9) + seed, (int)(p.Z * 9))); return new Vertex(p + v.Normal * dent - Vector3.Normalize(p) * corner, v.Normal, new(1, 1, 1, MathF.Max(MathF.Abs(v.Normal.X), MathF.Max(MathF.Abs(v.Normal.Y), MathF.Abs(v.Normal.Z))) < .97f || corner > .02f ? 1 : 0), v.UV + new Vector2(seed * 1.37f + v.Normal.X * .61f, seed * .83f + v.Normal.Z * .47f)); }).ToArray();
        return new Mesh(points, order) { Shading = CampLook.Of(Finish.Snow, _after) }.Drawn();
    }
    // A box with round edges from 288 triangles, because a camp has hundreds of them. Its points lie close together only where it bends.
    private static (Vertex[] Points, uint[] Order) Rounded(Vector3 half, float round)
    {
        var points = new List<Vertex>(); var order = new List<uint>(); float[] Steps(float h, int inner) => [-h, .. Enumerable.Range(0, inner).Select(i => float.Lerp(-h + round, h - round, i / (inner - 1f))), h]; float[][] steps = [Steps(half.X, 6), Steps(half.Y, 3), Steps(half.Z, 3)];
        for (int face = 0; face < 6; face++)
        {
            int n = face / 2, a = (n + 1) % 3, b = (n + 2) % 3; float side = face % 2 == 0 ? 1 : -1; uint first = (uint)points.Count; var (us, vs) = (steps[a], steps[b]);
            foreach (float u in us) foreach (float v in vs) { var p = Vector3.Zero; p[n] = side * half[n]; p[a] = u; p[b] = v; var core = Vector3.Clamp(p, -half + new Vector3(round), half - new Vector3(round)); var normal = Vector3.Normalize(p - core); points.Add(new(core + normal * round, normal, Vector4.One, new Vector2(u, v))); }
            for (uint i = 0; i + 1 < us.Length; i++) for (uint j = 0; j + 1 < vs.Length; j++) { uint p = first + i * (uint)vs.Length + j, q = p + (uint)vs.Length; order.AddRange(side > 0 ? [p, q, q + 1, p, q + 1, p + 1] : [p, q + 1, q, p, p + 1, q + 1]); }
        }
        return ([.. points], [.. order]);
    }

    private Maker Drum()
    {
        var profile = new List<Vector2> { new(.02f, 0), new(.27f, 0), new(.29f, .015f), new(.29f, .28f), new(.303f, .295f), new(.29f, .31f), new(.29f, .57f), new(.303f, .585f), new(.29f, .6f), new(.29f, .865f), new(.285f, .88f), new(.27f, .88f), new(.265f, .855f), new(.02f, .855f) };
        return new Maker().Add(Finish.Steel, Solid.Turned([.. profile], 40), Matrix4x4.Identity, Maker.Tone(0x7c3a2c)).Add(Finish.Steel, Solid.Cylinder(.035f, .03f, 12), Matrix4x4.CreateTranslation(.17f, .87f, 0), Iron);
    }

    private IEnumerable<float> Furnish()
    {
        var lab = On(Plan.Lab); var mess = On(Plan.Mess); var radio = On(Plan.Wireless); var up = new Vector3(0, .92f, 0); var made = new Maker();
        // Lake's table is boards on trestles. The things that he used are gone afterwards.
        if (_after) for (int i = 0; i < 5; i++) made.Beam(Finish.Planks, lab + new Vector3(-.44f + i * .22f, .89f, -1.3f), lab + new Vector3(-.44f + i * .22f, .89f, 1.3f), .212f, .045f, Pole * 1.1f, 0); if (_after) foreach (float z in (ReadOnlySpan<float>)[-.95f, .95f]) foreach (float x in (ReadOnlySpan<float>)[-1, 1]) made.Beam(Finish.Timber, lab + new Vector3(x * .5f, 0, z - .2f), lab + new Vector3(x * .38f, .87f, z), .06f, .06f, Pole).Beam(Finish.Timber, lab + new Vector3(x * .5f, 0, z + .2f), lab + new Vector3(x * .38f, .87f, z), .06f, .06f, Pole);
        if (!_after) { _lantern = LabTent.Hanging().Done(false, inside: true); yield return .1f; _lamps = LabTent.Standing().Done(false, inside: true); Put(Wares.Of("crate", new(.36f, .355f, .30f), 77), lab + new Vector3(1.75f, .02f, 2.2f), .12f); yield return .2f; var inside = new Maker(); foreach (float part in LabTent.Build(inside)) yield return .2f + part * .15f; _standing.Add("lab-inside", new Maker().Join(inside, Matrix4x4.CreateTranslation(lab)), false, inside: true); } else { Put(Wares.Stool(), lab + new Vector3(-1.5f, 0, -.6f), .4f); LabTent.Microscope(made, Matrix4x4.CreateFromYawPitchRoll(2.2f, 1.5f, 0) * Matrix4x4.CreateTranslation(lab + new Vector3(-1.75f, .1f, 1.95f))); yield return .3f; for (int i = 0; i < 4; i++) LabTent.Book(made, Matrix4x4.CreateFromYawPitchRoll(i * 1.9f, 1.57f, 0) * Matrix4x4.CreateTranslation(lab + new Vector3(-1.6f + .2f * (i % 2), .06f, 2.0f + .13f * i)), .035f, .22f, .15f, Maker.Tone(i % 2 == 0 ? 0x5a3a24 : 0x20304e)); }
        yield return .4f; Put(Wares.Table(.85f, .45f, .8f), mess + new Vector3(-2.75f, 0, 0), 0); Put(Wares.Table(.6f, .35f, .76f), radio + new Vector3(-1.1f, 0, 0), MathF.PI / 2); Put(Wares.Wireless(), radio + new Vector3(-1.12f, .765f, 0), MathF.PI / 2); yield return .5f; var stove = new Maker(); LabTent.Stove(stove); made.Join(stove, Matrix4x4.CreateTranslation(-1.62f, 0, 2.25f) * Matrix4x4.CreateRotationY(-.6f) * Matrix4x4.CreateTranslation(mess + new Vector3(1.2f, 0, -1.5f))); yield return .6f;
        Put(Wares.Mug(), mess + new Vector3(-3.4f, .8f, .25f), 1); Put(Wares.Mug(), mess + new Vector3(-3.1f, .8f, -.2f), 2.4f); Put(Wares.Tin(1), mess + new Vector3(1.9f, 0, -1.9f), 1); _standing.Add("furniture", made, _after, inside: !_after); yield return .7f; made = new(); Put(Wares.Tin(2), On(Plan.Fuel + new Vector3(-.8f, 0, .3f)), .3f); Put(Wares.Tin(3), On(Plan.Fuel + new Vector3(-.9f, 0, .75f)), .5f); Put(Wares.Spade(), On(Plan.Stores + new Vector3(3.6f, .02f, .4f)), .6f);
        _standing.Add("tools", made, _after); yield return .85f; var hung = new Maker(); foreach (var at in Lamps().Skip(1)) LabTent.Hurricane(hung, Matrix4x4.CreateTranslation(at - new Vector3(0, .2f, 0)), 1); _standing.Add("lamps", hung, _after, false, true); yield return 1;
        void Put(Maker what, Vector3 at, float turn) => made.Join(what, Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at));
    }
    private IEnumerable<Vector3> Lamps() { if (_after) yield break; yield return On(Plan.Lab) + LabTent.Lantern + new Vector3(0, .2f, 0); yield return On(Plan.Mess) + new Vector3(-.8f, 2.35f, 0); yield return On(Plan.Wireless) + new Vector3(0, 2.4f, 0); }

    private Maker Signs()
    {
        var m = new Maker(); foreach (var pole in _night && !_after ? Plan.Poles.Concat(Plan.Flags) : Plan.Poles) { var at = On(pole); if (_after && Maker.Hash((int)pole.X, 3) < .3f) { m.Beam(Finish.Timber, at + new Vector3(0, .05f, 0), at + new Vector3(.8f, .12f, 1.7f), .035f, .035f, Pole); continue; } m.Beam(Finish.Timber, at - new Vector3(0, .3f, 0), at + new Vector3(.05f, 2.1f, .03f), .035f, .035f, Pole).Sheet(Finish.Tarp, (u, v) => at + new Vector3(.05f + u * .1f, 2.05f - v * .24f * (1 - u * .3f), .03f + u * .42f), new(.45f, .25f), 8, 5, Maker.Tone(0x9c2a20), (u, v) => u * 2.2f); }
        // The mast of the wireless, with its wire to the mess tent.
        var foot = On(Plan.Wireless) + new Vector3(-2.4f, 0, .4f); var head = foot + new Vector3(0, 8.5f, 0); m.Beam(Finish.Timber, foot - new Vector3(0, .4f, 0), head, .1f, .1f, Pole).Rope(head - new Vector3(0, .3f, 0), On(Plan.Mess) + new Vector3(4.6f, TentPlan.Ridge + .4f, 0), .9f, .006f, 0x302820); foreach (var way in (ReadOnlySpan<Vector3>)[new(-3, 0, 2), new(3, 0, 3), new(0, 0, -4)]) m.Rope(head - new Vector3(0, 1, 0), foot + way, .1f, .008f);
        return m;
    }

    private static readonly Instance[] Still = [new(Matrix4x4.Identity, Vector4.One)];
    /// <summary>The door of Lake's tent is laced up, so that no daylight comes in.</summary>
    public bool Shut { get; set; }
    /// <summary>Something has leaned on the roof of Lake's tent from outside, and left a mark with five arms.</summary>
    public bool Marked { get; set; }
    /// <summary>Lake was dragged out through the wall, and what he lost lies in the hole.</summary>
    public bool Taken { get; set; }
    private (Finish Finish, Mesh Mesh)[]? _boot, _saw; private Batch[]? _glasses;
    /// <summary>How brightly the lamps in Lake's tent burn.</summary>
    public float Glow { get; set; } = 1;
    /// <summary>The lamps that are out, by the names of their tents.</summary>
    public HashSet<string> Out { get; } = [];
    private Mesh? _flap; private (Finish Finish, Mesh Mesh)[] _lantern = [], _lamps = [];
    private Mesh Flap() { var foot = On(Plan.Lab) + new Vector3(0, 0, 2.84f); return new Maker().Sheet(Finish.Canvas, (u, v) => foot + new Vector3((u - .5f) * 1.36f, .02f + v * 2.12f, -.03f * MathF.Pow(MathF.Sin(u * 10 + v * 1.5f), 2) * (1 - v * .6f) - .02f * MathF.Pow(MathF.Sin(v * 4 + u * 3), 2)), new(1.36f, 2.1f), 60, 50, Sailcloth * .95f, (u, v) => .3f * (1 - v)).Done(false)[0].Mesh; }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (Hollow.Within(world, sight.Eye)) return;
        if (_lantern.Length > 0 && Vector3.Distance(sight.Eye, On(Plan.Lab)) < 60) { Instance[] at = [new(LabTent.Swing(sight.Seconds) * Matrix4x4.CreateTranslation(On(Plan.Lab)), Vector4.One)]; Instance[] still = [new(Matrix4x4.CreateTranslation(On(Plan.Lab)), Vector4.One)]; foreach (var (finish, mesh) in _lamps) if (finish != Finish.Flame || Glow > .3f) scene.Batches.Add(new(mesh, still) { Id = $"camp-lamps-{finish}", Passes = Maker.Clear(finish) ? RenderPass.Transparent : RenderPass.Color }); foreach (var (finish, mesh) in _lantern) if (finish != Finish.Flame || Glow > .3f) scene.Batches.Add(new(mesh, at) { Id = $"camp-lantern-{finish}", Passes = Maker.Clear(finish) ? RenderPass.Transparent : RenderPass.Color }); }
        for (int i = 0; i < 4; i++) MantisProject.Planes.Draw(scene, MantisProject.Planes.Standing(Stands(i), 0), Looks(i), eye: sight.Eye);
        if (Shut) LabTent.Steam(scene, On(Plan.Lab), sight);
        if (Taken)
        {
            _boot ??= Relics.Boot().Done(false, inside: true); var there = On(Plan.Lab); foreach (var (finish, mesh) in _boot) scene.Batches.Add(new(mesh, [new(Relics.BootAt * Matrix4x4.CreateTranslation(there), Vector4.One)]) { Id = $"camp-boot-{finish}" }); scene.Batches.AddRange(_glasses ??= [.. Keepsakes.Glasses(Relics.GlassesAt * Matrix4x4.CreateTranslation(there), plain: true)]);
        }
        if (Shut) scene.Batches.Add(new(_flap ??= Flap(), Still) { Id = "camp-flap" });
        _standing.AppendTo(scene); (Marked ? _marked : _clean).AppendTo(scene); foreach (var (name, sheet) in _sheets) if (sheet.Looks != null && sheet.State != Cloth.Gone) scene.Batches.Add(new(sheet.Looks[(int)sheet.State], Still) { Id = "camp-" + name });
        foreach (var (name, kinds) in _blocks) foreach (var (mesh, courses) in kinds) for (int c = 0; c < WallPlan.Most; c++)
        {
            bool stands = c < _walls[name].Count; if (courses[c].Length == 0) continue; if (!_fresh.TryGetValue(name, out var fresh) || fresh.Course != c) { if (stands) scene.Batches.Add(new(mesh, courses[c]) { Id = "camp-wall", StaticTransforms = true }); continue; }
            // Each block spreads to both sides, a metre in a second and quicker when the course is full.
            Instance[] there = [.. courses[c].Where(b => fresh.Set.Any(s => { var off = b.Model.Translation - s.At; float age = (world.Tick - s.Tick) / 60f; return MathF.Sqrt(off.X * off.X + off.Z * off.Z) < (stands ? .5f + age * 4 : MathF.Min(4, .5f + age)); }))]; if (there.Length > 0) scene.Batches.Add(new(mesh, there) { Id = "camp-wall-new" });
        }
        if (_loads.Length > 0) foreach (var (name, bank) in _banks) for (int k = 0; k < _loads.Length; k++) { int kind = k; Instance[] left = [.. bank.Blocks.Select((m, i) => (m, i)).Where(b => b.i >= bank.Gone && b.i % _loads.Length == kind).Select(b => new Instance(b.m, Vector4.One))]; if (left.Length > 0) scene.Batches.Add(new(_loads[k], left) { Id = "camp-bank" }); }
        // One saw at each bank. It stands in the snow until somebody cuts, and then it is in the hand.
        if (_banks.Count > 0)
        {
            _saw ??= Relics.SnowSaw().Done(false); foreach (var (name, bank) in _banks)
            {
                var at = world.Role is Walk { Share: > 0, Aimed: { } aimed } && aimed.Id == "cut-" + name ? Matrix4x4.CreateRotationY(-.42f) * Matrix4x4.CreateTranslation(-.004f, -.030f, .004f) * world.Hero.Limbs.Hand(world, false, sight) : Matrix4x4.CreateRotationZ(-MathF.PI / 2 + .22f) * Matrix4x4.CreateTranslation(0, .30f, 0) * bank.Blocks[^1];
                foreach (var (finish, mesh) in _saw) scene.Batches.Add(new(mesh, [new(at, Vector4.One)]) { Id = $"camp-saw-{finish}" });
            }
        }
        if (!_after && Vector3.Distance(sight.Eye, On(Plan.Lab)) < 40) LabTent.Light(sight.Lights, On(Plan.Lab), sight.Seconds, Glow);
        foreach (var (at, i) in Lamps().Skip(1).Select((at, i) => (at, i))) { if (Out.Contains(i == 0 ? "mess" : "wireless")) continue; float beat = 1 + .05f * MathF.Sin(sight.Seconds * 9 + at.X) + .04f * MathF.Sin(sight.Seconds * 23 + at.Z); sight.Lights.Add(LocalLight.Point(at - new Vector3(0, .2f, 0), new Vector3(1, .62f, .28f) * (9 * beat), 9, shadows: true)); Halo.Draw(scene, world, sight, at, new(1, .62f, .28f), (i == 0 ? 5 : 3) * beat); }
    }
}
