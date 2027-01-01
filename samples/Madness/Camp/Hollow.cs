using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The hollow below the drill: eight feet high and without an end, in limestone that the sea made. Dripstones have grown together into a white forest, and the
/// bones of everything that ever lived were washed in between them. All places are metres from <see cref="Foot"/>, the floor below the hole.
/// </summary>
internal sealed class Hollow : Place
{
    /// <summary>The floor below the hole. For the rules it lies high above the camp, because the land is solid all the way down.</summary>
    public static readonly Vector3 Foot = new(-160, 1500, -240);
    public static Vector3 At(float x, float y, float z) => Foot + new Vector3(x, y, z);
    /// <summary>Somebody whose eye is here has rock around him, and sees nothing of the camp and of the mountains.</summary>
    public static bool Within(World world, Vector3 eye) => eye.Y > Foot.Y - 1 && eye.Y < Foot.Y + 8.4f && MathF.Abs(eye.X - Foot.X) < 30 && MathF.Abs(eye.Z - Foot.Z) < 60 && world.Level.Places.Any(p => p is Hollow);
    public static Hollow Of(World world) { foreach (var place in world.Level.Places) if (place is Hollow hollow) return hollow; throw new InvalidOperationException("This chapter has no hollow."); }

    // ---- The plan. A room is a line with a width and a height.

    /// <summary>Part of the hollow: everything within a distance of a line, with its own roof.</summary>
    private readonly record struct Part(string Name, Vector2 From, Vector2 To, float Wide, float High);
    private static readonly Part[] Parts =
    [
        new("landing", new(-.6f, -1.6f), new(.4f, -3), 4.4f, 2.45f), new("gate", new(-1.6f, -6), new(-3.4f, -11), 1.7f, 2.0f), new("forest", new(-9, -18), new(1, -20), 7.6f, 2.5f), new("crawl", new(-11.5f, -25), new(-13, -35), .95f, .98f),
        new("chamber", new(-13, -40), new(-12.2f, -41.4f), 4.3f, 3.3f), new("narrow", new(-8, -42.4f), new(3, -44), 1.55f, 2.1f), new("ice", new(8, -44), new(11, -43), 4.6f, 2.8f), new("back", new(8.4f, -38), new(4.4f, -25), 1.5f, 2.0f), new("cleft", new(16.9f, -44.6f), new(21.0f, -46.2f), 3.7f, 3.1f),
    ];
    /// <summary>The way that somebody takes who knows it, from the hole to the thing in the ice.</summary>
    public static readonly Vector3[] In = [At(-1.4f, 0, -5.4f), At(-3.2f, 0, -10.6f), At(-5.4f, 0, -14.5f), At(-9.6f, 0, -20.4f), At(-11.5f, 0, -24.6f), At(-12.9f, 0, -34.6f), At(-12.8f, 0, -38.4f)], Across = [At(-8.4f, 0, -42.3f), At(-2.4f, 0, -43.2f), At(3, 0, -44), At(6.4f, 0, -43.6f)], Out = [At(8.4f, 0, -38.4f), At(6.6f, 0, -31.6f), At(4.6f, 0, -25.6f), At(1.4f, 0, -20.4f), At(-3.1f, 0, -14.4f), At(-3, 0, -10.2f), At(-1.4f, 0, -5.4f), At(0, 0, -.6f)];

    /// <summary>A pillar of dripstone: where it stands, how thick its waist is, and which of the shapes it has.</summary>
    internal readonly record struct Pillar(Vector2 At, float Waist, int Seed);
    private static readonly Pillar[] Pillars = Plant();
    private static float Hash(int a, int b = 0) => Maker.Hash(a, b);
    private static Pillar[] Plant()
    {
        // As dense as a wood, but nothing stands where somebody has to pass.
        var list = new List<Pillar>(); int n = 0; for (float z = -28; z < -10; z += 2.1f) for (float x = -18; x < 10; x += 2.1f)
        {
            n++; var at = new Vector2(x + (Hash(n, 1) - .5f) * 1.5f, z + (Hash(n, 2) - .5f) * 1.5f); if (Edge(at) > .4f || Hash(n, 3) < .16f) continue; float waist = .10f + .26f * Hash(n, 4) * Hash(n, 5) + (Hash(n, 6) > .88f ? .28f : 0); if (Off(at, In) < waist + .75f || Off(at, Out) < waist + .8f) continue; list.Add(new(at, waist, n));
        }
        foreach (var (x, z, waist) in (ReadOnlySpan<(float, float, float)>)[(-4.2f, -2.4f, .30f), (3.6f, -4.4f, .22f), (2.9f, -.4f, .13f), (-3.1f, .9f, .16f), (-15.9f, -39.6f, .24f), (-9.2f, -38.2f, .2f), (-15, -44, .3f), (12.8f, -40.6f, .26f), (6.2f, -47, .22f), (13.6f, -46.2f, .18f)]) list.Add(new(new(x, z), waist, ++n));
        return [.. list];
    }
    private static float Off(Vector2 p, Vector3[] way) { float best = 99; for (int i = 0; i + 1 < way.Length; i++) best = MathF.Min(best, Line(p, new(way[i].X - Foot.X, way[i].Z - Foot.Z), new(way[i + 1].X - Foot.X, way[i + 1].Z - Foot.Z))); return best; }
    private static float Line(Vector2 p, Vector2 a, Vector2 b) { float x = b.X - a.X, y = b.Y - a.Y, t = Math.Clamp(((p.X - a.X) * x + (p.Y - a.Y) * y) / (x * x + y * y), 0, 1); x = p.X - a.X - x * t; y = p.Y - a.Y - y * t; return MathF.Sqrt(x * x + y * y); }
    private static float Soft(float a, float b, float blend) { float h = MathF.Max(blend - MathF.Abs(a - b), 0) / blend; return MathF.Min(a, b) - h * h * blend * .25f; }
    private static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    // ---- The shape of the rock

    /// <summary>Metres to the wall on the plan, negative inside.</summary>
    private static float Edge(Vector2 p) { float edge = 99; foreach (var part in Parts) edge = Soft(edge, Line(p, part.From, part.To) - part.Wide, 1.2f); return edge; }
    private static float Roof(Vector2 p) { float all = 0, sum = 0; foreach (var part in Parts) { float off = .12f + MathF.Max(0, Line(p, part.From, part.To) - part.Wide * .8f), w = 1 / (off * off * off); all += w; sum += w * part.High; } return sum / all; }
    /// <summary>How deep the bones lie at a place, in metres. They are heaped along the walls and between the pillars.</summary>
    private static float Bed(Vector2 p, float edge)
    {
        ref readonly var here = ref Over(p); float wall = Ease((edge + 2.2f) / 2.4f); return here.Clean * (.05f + here.Heap * (.20f + .30f * wall) * (.5f + .9f * here.Wide) + .08f * here.Small);
    }
    // What is the same for all heights above a place on the plan. A sculpture asks for thirty heights one after the other, and working this out is most of the work.
    private struct Column { public Vector2 At; public bool Known; public float Edge, Roof, Clean, Heap, Wide, Small, Out, Drip; public Pillar[] Near; }
    [ThreadStatic] private static Column[]? _columns;
    private static ref readonly Column Over(Vector2 p)
    {
        _columns ??= new Column[1 << 13]; ref var c = ref _columns[(int)((uint)BitConverter.SingleToInt32Bits(p.X * 1.37f + 611) * 2654435761u + (uint)BitConverter.SingleToInt32Bits(p.Y + 823) * 2246822519u >> 19)]; if (c.Known && c.At == p) return ref c;
        c.Known = true; c.At = p; c.Edge = Edge(p); c.Roof = Roof(p); c.Out = Off(p, Out); float far = MathF.Min(Off(p, In), MathF.Min(Off(p, Across), c.Out)); c.Clean = Ease((Line(p, Parts[4].From, Parts[4].To) - 1.7f) / 1.4f) * Ease((Line(p, Parts[6].From, Parts[6].To) - 3) / 1.5f); c.Heap = Ease((far - .7f) / 2.2f); c.Wide = Wave(p, .55f, 5); c.Small = Wave(p, 1.7f, 9);
        int near = 0; c.Drip = 99; foreach (var pillar in Pillars) { float x = p.X - pillar.At.X, z = p.Y - pillar.At.Y, flat = x * x + z * z; c.Drip = MathF.Min(c.Drip, MathF.Sqrt(flat) - pillar.Waist - .42f); if (flat <= 4) near++; }
        c.Near = near == 0 ? [] : new Pillar[near]; if (near > 0) { near = 0; foreach (var pillar in Pillars) { float x = p.X - pillar.At.X, z = p.Y - pillar.At.Y; if (x * x + z * z <= 4) c.Near[near++] = pillar; } } return ref c;
    }
    private static float Wave(Vector2 p, float size, int seed) => .5f + .5f * SeededNoise.Fractal(new Vector3(p.X * size, 0, p.Y * size), 2, (uint)seed);
    /// <summary>The height of the floor at a place, without its small stones.</summary>
    public static float Floor(float x, float z) { var p = new Vector2(x, z); return Bed(p, Edge(p)); }

    private static float Rock(Vector3 world)
    {
        var p = world - Foot; var on = new Vector2(p.X, p.Z); float shaft = MathF.Sqrt(p.X * p.X + p.Z * p.Z) - .78f; if (p.Y > 4.5f) return -MathF.Max(shaft - (p.Y > 5 ? .10f * SeededNoise.Fractal(Scale(p, 1.6f), 2, 3) : 0), p.Y - 8.2f);
        ref readonly var here = ref Over(on); float edge = here.Edge; 
        // Deep in the rock nobody needs to know how rough its surface is.
        if (edge > 1.7f || p.Y < -.75f || p.Y > here.Roof + 1.1f && shaft > 1.6f) return -MathF.Max(MathF.Min(edge, 9) - 1, MathF.Max(-p.Y - .35f, p.Y - here.Roof - .6f));
        float roof = here.Roof, rough = SeededNoise.Fractal(Scale(p, .55f), 3, 91), fine = SeededNoise.Fractal(Scale(p, 2.3f), 2, 17); float low = roof < 1.3f ? .3f : 1; edge -= rough * .85f * low;
        float floor = p.Y - Bed(on, edge) - fine * .05f * low, over = roof + rough * .35f * low + fine * .07f;
        // Nobody may knock his head on the way out, where he runs.
        if (roof > 1.6f && over < 2.2f) over += (2.2f - over) * Ease((1.5f - here.Out) / .7f); float top = over - p.Y; float open = -Soft(-edge, Soft(floor, top, .5f), .9f * low);
        open = Soft(open, MathF.Max(shaft, 1 - p.Y), .5f);
        // Pillars are thin in the middle, and spread where they meet the floor and the roof.
        foreach (var pillar in here.Near) { float x = on.X - pillar.At.X, z = on.Y - pillar.At.Y, flat = x * x + z * z; float t = (p.Y - roof * .45f) / roof * 2, wide = pillar.Waist * .8f * (1 + .25f * SeededNoise.Fractal(new Vector3(pillar.Seed, p.Y * 2.2f, 0), 2, 7)) + .10f * t * t * t * t; open = -Soft(-open, MathF.Sqrt(flat) - wide - fine * .03f, .38f); }
        return -open;
    }
    // What a point of the surface is: 0 rock, 1 dripstone, 2 bones, 3 a clean floor.
    private static float Dripped(Vector3 world)
    {
        var p = world - Foot; var on = new Vector2(p.X, p.Z); 
        return MathF.Min(Over(on).Drip, .75f - (SeededNoise.Fractal(Scale(p, .37f), 2, 41) + .5f) - (p.Y > 1.3f ? .12f : 0));
    }

    // ---- What lies in it

    public OldBones Bones { get; } = new(); public Drips Drips { get; } = new();
    /// <summary>Where the real roof is above a place, or null where there is none.</summary>
    private static float? Ceiling(float x, float z) { float was = -1; for (float y = .7f; y < 4.2f; y += .07f) { float now = Rock(At(x, y, z)); if (now < 0 && was > 0) return y - .07f * now / (now - was); was = now; } return null; }
    private void Grow()
    {
        foreach (var pillar in Pillars)
        {
            var kind = pillar.Waist > .26f ? Drips.Kind.Pillar : pillar.Seed % 3 == 0 ? Drips.Kind.Twins : pillar.Seed % 3 == 1 ? Drips.Kind.Slim : Drips.Kind.Pillar; float roof = Roof(pillar.At), wide = Math.Clamp(pillar.Waist * 10.5f, 1.5f, 5), foot = Floor(pillar.At.X, pillar.At.Y);
            Drips.Put(kind, At(pillar.At.X, foot - .10f, pillar.At.Y), pillar.Seed * 1.7f, roof - foot + .32f, wide, .8f + .3f * Hash(pillar.Seed, 61));
        }
        int n = 5000; for (float z = -50; z < 4; z += .62f) for (float x = -20; x < 17; x += .62f)
        {
            n++; var p = new Vector2(x + Hash(n, 1) * .62f, z + Hash(n, 2) * .62f); float edge = Edge(p); if (edge > -.25f || Hash(n, 3) > .22f + .9f * Ease((Wave(p, .33f, 77) - .42f) / .3f) || p.X * p.X + p.Y * p.Y < 1.6f) continue; float way = MathF.Min(Off(p, In), MathF.Min(Off(p, Across), Off(p, Out))); if (Ceiling(p.X, p.Y) is not { } roof) continue;
            bool low = roof < 1.4f; float pick = Hash(n, 4), most = MathF.Min(low ? .12f : way < .7f ? roof - 1.95f : roof * .42f, 1.1f); if (most < .05f) continue; float long_ = most * (.3f + .7f * Hash(n, 5));
            var kind = pick < .30f ? Drips.Kind.Straw : pick < .62f ? Drips.Kind.Cluster : pick < .90f ? Drips.Kind.Icicle : Drips.Kind.Curtain; if (kind == Drips.Kind.Curtain) long_ = MathF.Max(long_, most * .8f); float wide = kind switch { Drips.Kind.Straw => .8f, Drips.Kind.Curtain => long_ * 1.25f, _ => MathF.Max(long_ * .95f, .16f) };
            Drips.Put(kind, At(p.X, roof + .03f, p.Y), Hash(n, 6) * 6.28f, long_, wide, .75f + .35f * Hash(n, 7));
            // Where a drop has fallen on the same place for long enough, a candle stands.
            if (kind == Drips.Kind.Icicle && !low && way > .6f) Drips.Put(Drips.Kind.Candle, At(p.X, Floor(p.X, p.Y) - .05f, p.Y), Hash(n, 8) * 6.28f, .14f + .6f * Hash(n, 9) * Hash(n, 10), .32f + .35f * Hash(n, 11), .8f + .3f * Hash(n, 12));
        }
    }
    private static Quaternion Any(int n) => Mul(Turn(Vector3.UnitY, Hash(n, 21) * 6.28f), Mul(Turn(Vector3.UnitX, (Hash(n, 22) - .5f) * 1.1f), Turn(Vector3.UnitZ, (Hash(n, 23) - .5f) * .6f)));
    // ---- What waits in it

    /// <summary>The green stone in the middle of the clean floor, the slab with prints, and the bone that was cut.</summary>
    public static readonly Vector3 Star = At(-12.4f, .03f, -40.9f), Slab = At(3.6f, .30f, -16.4f), Cut = At(-10.4f, .24f, -19.3f);
    /// <summary>The thing in the ice, and the ice before it.</summary>
    public static readonly Vector3 Barrel = At(15.35f, 0, -43.8f), Ice = At(14.55f, 1.15f, -43.8f);
    /// <summary>Which of them still lie where they were.</summary>
    public bool StarLies { get; set; } = true; public bool CutLies { get; set; } = true;
    /// <summary>A lantern that the men have brought, or null.</summary>
    public Vector3? Lamp { get; set; }
    /// <summary>How far his eyes have got used to the dark, from 0 to 1. Then he sees the little daylight that comes from the hole through the low passage.</summary>
    public float Used { get; set; }
    /// <summary>What a later part of the chapter finds already done.</summary>
    public void Ready(World world, string beat)
    {
        if (beat is "star" or "ice" or "roof") Take(world, Gates[0]); if (beat is "ice" or "roof") StarLies = false; if (beat == "roof") { Take(world, Gates[1]); Thaw(world); }
        static void Take(World world, Gate gate) { foreach (int i in Enumerable.Range(0, gate.Count)) if (i == gate.Free) { Hollow.Of(world).Break(world, gate, i); } }
    }
    private int _plug = -1; private bool _opened;
    /// <summary>The ice before the cleft is gone.</summary>
    public void Thaw(World world) { if (_plug >= 0) world.Level.Rigid.Remove(_plug); _plug = -1; }

    // ---- What a hammer can change

    /// <summary>Three rows of pillars bar the way: before the forest, behind the chamber of the star, and on the way back.</summary>
    public Gate[] Gates { get; } = [new("first", At(-2.5f, 0, -8.5f), new(-1.8f, 0, -5), 4, 2), new("narrow", At(-2.6f, 0, -43.2f), new(11, 0, -1.6f), 4, 1), new("back", At(6.4f, 0, -31.6f), new(-4, 0, 13), 4, 2)];
    public Rockfall Fall { get; private set; } = null!;
    /// <summary>The height of the roof above a place in the world.</summary>
    public float High(float x, float z) => Foot.Y + (Ceiling(x - Foot.X, z - Foot.Z) ?? 2.2f);
    /// <summary>Somewhere in the dark where nobody is.</summary>
    public Vector3 Far => At(20, 1, -47);
    /// <summary>What hangs near a pillar trembles after a knock: until which tick, where, and how much.</summary>
    public (int Until, Vector3 At, float Much) Trembles { get; private set; }
    public void Quiver(World world, Vector3 at, bool free) => Trembles = (world.Tick + 90, at, free ? 1 : .15f);
    /// <summary>It holds, but not for another blow.</summary>
    public void Warn(World world, Vector3 at) { Fall.Puff(at with { Y = High(at.X, at.Z) - .1f }, .5f); for (int i = 0; i < 3; i++) Fall.Drop(world, at + new Vector3((Hash(world.Tick, i) - .5f) * 1.2f, 0, (Hash(world.Tick, i + 9) - .5f) * 1.2f), .10f + .08f * Hash(world.Tick, i + 3), 6 + i * 9); world.Hero.Shake = MathF.Max(world.Hero.Shake, .12f); }
    /// <summary>How many pillars that carried the roof are gone.</summary>
    public int Cracked { get { int n = 0; foreach (var gate in Gates) for (int i = 0; i < gate.Count; i++) if (gate.Struck[i] > 1 && i != gate.Free) n++; return n; } }
    public void Break(World world, Gate gate, int i)
    {
        int id = 100 * (Array.IndexOf(Gates, gate) + 1) + i; Drips.Break(id); world.Level.Rigid.Remove(gate.Bodies[i]); gate.Struck[i] = 2; var foot = gate.Foot(i); bool free = i == gate.Free; Fall.Puff(foot + new Vector3(0, 1, 0), free ? .5f : 1.2f); world.Say("rubble", foot, Vector3.UnitY, 1, "roof", "stone"); world.Know(free ? $"cave.through.{gate.Name}" : $"cave.cracked.{gate.Name}");
        // Its drums roll over the floor to both sides.
        for (int k = 0; k < 7; k++) { float y = .2f + k * .28f; Fall.Drop(world, foot + Scale(gate.Way, .5f + .35f * Hash(k, 5)) + Scale(new Vector3(-gate.Way.Z, 0, gate.Way.X), (Hash(k, 6) - .5f) * 1.5f), .16f + .14f * Hash(k, 7), 0); } if (free) return;
        for (int k = 0; k < 9; k++) Fall.Drop(world, foot + new Vector3((Hash(k, 15) - .5f) * 2.6f, 0, (Hash(k, 16) - .5f) * 2.6f), .25f + .45f * Hash(k, 17), 8 + k * 7); world.Hero.Shake = MathF.Max(world.Hero.Shake, .4f); world.Know($"cave.hurt.{Cracked}");
    }
    public override void Tick(World world) { Fall.Tick(world); foreach (var gate in Gates) if (!gate.Open && world.Role is Walk && world.Level.Handle("gate-" + gate.Name) is { } handle) handle.At = gate.Foot(gate.Count / 2) + new Vector3(0, 1.3f, 0) - Scale(gate.Way, Gate.Thick + .04f); }
    private void Bar(Level level)
    {
        for (int g = 0; g < Gates.Length; g++)
        {
            var gate = Gates[g]; level.Add(new("gate-" + gate.Name, gate.Foot(gate.Count / 2) + new Vector3(0, 1.3f, 0) - Scale(gate.Way, Gate.Thick + .04f), "Knock on the pillars", w => w.Be(new Sounding(this, gate))) { Again = true, Stays = true, Reach = 2.2f, Grip = "strike", When = w => !gate.Open && (gate.Name != "back" || w.Beat.Name == "roof") });
            for (int i = 0; i < gate.Count; i++)
            {
                var foot = gate.Foot(i); float x = foot.X - Foot.X, z = foot.Z - Foot.Z, roof = Ceiling(x, z) ?? 2.2f, floor = Floor(x, z); bool free = i == gate.Free;
                // The one that carries nothing has never quite reached the roof.
                Drips.Put(free ? Drips.Kind.Slim : i % 2 == 0 ? Drips.Kind.Twins : Drips.Kind.Slim, At(x, floor - .06f, z), i * 2.1f + g, free ? roof - floor - .02f : roof - floor + .16f, 2.05f, .95f, 100 * (g + 1) + i); int body = gate.Bodies[i] = level.Solid([RigidShape.Cylinder(1.3f, Gate.Thick)], At(x, 1.2f, z), null, Stuff.Rock);
            }
        }
    }

    // ---- Bones

    private void Strew()
    {
        Beasts(); int n = 1000; for (float z = -50; z < 4; z += .42f) for (float x = -20; x < 17; x += .42f)
        {
            n++; var p = new Vector2(x + Hash(n, 1) * .42f, z + Hash(n, 2) * .42f); float edge = Edge(p); if (edge > -.1f) continue; float bed = Bed(p, edge), pick = Hash(n, 3); if (Hash(n, 4) > .06f + bed * 1.1f) continue;
            var (kind, size) = pick < .30f ? (OldBones.Kind.Thigh, .26f + .75f * Hash(n, 5) * Hash(n, 6)) : pick < .50f ? (OldBones.Kind.Rib, .34f + .80f * Hash(n, 5) * Hash(n, 6)) : pick < .63f ? (OldBones.Kind.Joint, .09f + .16f * Hash(n, 5)) : pick < .74f ? (OldBones.Kind.Coil, .10f + .30f * Hash(n, 5) * Hash(n, 6)) : pick < .86f ? (OldBones.Kind.Shell, .07f + .14f * Hash(n, 5)) : pick < .95f ? (OldBones.Kind.Plate, .14f + .22f * Hash(n, 5)) : pick < .98f ? (OldBones.Kind.Jaw, .34f + .5f * Hash(n, 5)) : (OldBones.Kind.Skull, .40f + .5f * Hash(n, 5));
            if (edge > -size * .5f) continue; Bones.Lay(kind, At(p.X, bed + size * (kind is OldBones.Kind.Skull ? .10f : .04f), p.Y), Any(n), size, .35f + .6f * Hash(n, 8), .2f + .6f * Hash(n, 9));
        }
        // One beast lies in the low passage, and the only way on leads through its ribs.
        var (from, to) = (new Vector3(-11.55f, 0, -25.6f), new Vector3(-12.95f, 0, -34.4f)); var way = to - from; float yaw = MathF.Atan2(-way.X, -way.Z);
        for (int i = 0; i < 15; i++)
        {
            float t = i / 14f, size = 1.02f + .34f * MathF.Sin(MathF.PI * MathF.Min(1, t * 1.1f + .1f)); var at = from + way * t; Bones.Lay(OldBones.Kind.Hoop, At(at.X, Floor(at.X, at.Z) - .12f, at.Z), Mul(Turn(Vector3.UnitY, yaw + (Hash(i, 31) - .5f) * .16f), Turn(Vector3.UnitX, .16f + (Hash(i, 32) - .5f) * .14f)), size, .34f, .55f);
            Bones.Lay(OldBones.Kind.Joint, At(at.X, Floor(at.X, at.Z) - .12f + size * .97f, at.Z), Mul(Turn(Vector3.UnitY, yaw + MathF.PI / 2), Turn(Vector3.UnitX, (Hash(i, 33) - .5f) * .2f)), .40f, .32f, .5f);
        }
        // Its head lies where the passage ends, and looks at whoever comes out.
        Bones.Lay(OldBones.Kind.Skull, At(-10.4f, .27f, -39.8f), Mul(Turn(Vector3.UnitY, 3.9f), Turn(Vector3.UnitZ, .10f)), 1.9f, .85f, .5f);
    }

    /// <summary>Beasts that died here whole: a back that winds over the floor, ribs that still stand on it, and a head at its end.</summary>
    private void Beasts()
    {
        int b = 0; foreach (var (x, z, yaw, size) in (ReadOnlySpan<(float, float, float, float)>)[(-2.9f, -.9f, 2.2f, .75f), (3.4f, -3.2f, .5f, .6f), (-10.6f, -16.6f, .4f, 1.15f), (-3.4f, -18.0f, 2.6f, .9f), (-13.4f, -20.4f, 1.3f, .8f), (4.9f, -19.4f, 2.0f, 1.1f), (-15.6f, -42.6f, 1.2f, .9f), (10.6f, -46.4f, .15f, .8f), (17.4f, -47.2f, .5f, .7f)])
        {
            b++; var at = new Vector2(x, z); float turn = yaw; int many = 11 + (int)(5 * Hash(b, 91)); for (int i = 0; i < many; i++)
            {
                turn += .16f * (Hash(b, 92) - .5f) + .20f * (Hash(b * 40 + i, 93) - .5f); float t = i / (many - 1f), big = size * (.13f + .15f * MathF.Sin(MathF.PI * MathF.Min(1, .25f + t * .75f))); var (s, c) = SinCos(turn); var ahead = new Vector2((float)c, -(float)s); at += ahead * (big * .56f); if (Edge(at) > -.25f) break;
                float floor = Floor(at.X, at.Y); var lies = Mul(Turn(Vector3.UnitY, turn), Turn(Vector3.UnitX, .5f + .3f * (Hash(b * 40 + i, 94) - .5f))); Bones.Lay(OldBones.Kind.Joint, At(at.X, floor + big * .16f, at.Y), lies, big, .75f + .2f * Hash(i, 95), .3f);
                // Ribs in the middle of the back. Some have fallen.
                if (t is > .25f and < .85f) foreach (int side in (ReadOnlySpan<int>)[-1, 1]) { float r = Hash(b * 40 + i, 96 + side); if (r < .2f) continue; float reach = size * (.42f + .30f * MathF.Sin(MathF.PI * t)); var out_ = new Vector2(-ahead.Y, ahead.X) * (side * reach * .50f); if (Edge(at + out_ * 2) > -.1f) continue; bool down = r < .4f; Bones.Lay(OldBones.Kind.Rib, At(at.X + out_.X, floor + (down ? .03f : reach * .16f), at.Y + out_.Y), Mul(Turn(Vector3.UnitY, turn - side * MathF.PI / 2 + .3f * (r - .5f)), Turn(Vector3.UnitX, down ? 1.4f : -side * .25f)), reach, .7f + .25f * r, .35f); }
                if (i == many - 1 || b % 3 == 0 && i == many - 2) { var head = at + ahead * (size * .34f); if (Edge(head) < -.3f) Bones.Lay(OldBones.Kind.Skull, At(head.X, Floor(head.X, head.Y) + size * .07f, head.Y), Mul(Turn(Vector3.UnitY, turn + .5f * (Hash(b, 97) - .5f)), Turn(Vector3.UnitX, .4f * (Hash(b, 98) - .5f))), size * .72f, .9f, .3f); break; }
            }
        }
    }

    private SculptedGround _rock = null!; private SculptedGeometry? _look; private static Mesh? _sky; private const float Cell = .125f;
    // The rock ends thirty metres above and below the cave. It is solid all through, and the camp stands fifteen hundred metres under it: without an end nobody has room to stand there.
    private static SculptedGround Sculpt() => new(Sculpture.Of(p => MathF.Max(Rock(p), MathF.Abs(p.Y - Foot.Y) - 30), steepness: 1.5f).Paint(Sculpture.Of(Dripped, steepness: 2), 1).Paint(Sculpture.Of(p => { var q = p - Foot; var on = new Vector2(q.X, q.Z); float bed = Bed(on, Over(on).Edge); return MathF.Max(MathF.Abs(q.Y - bed) - .16f, .07f - bed); }, steepness: 2), 2), Cell, 8192);

    public override void Lay(World world, Level level)
    {
        // Whoever comes back finds it as it was before anybody came. The rock itself never changes.
        _rock ??= Sculpt(); Fall = new(this); (StarLies, CutLies, Lamp, Used, _opened, Trembles) = (true, true, null, 0, false, default); foreach (var gate in Gates) Array.Clear(gate.Struck); Bones.Clear(); Drips.Clear(); Strew(); Grow(); Bar(level); _plug = level.Box(Ice + new Vector3(0, -1.2f, -2.2f), Ice + new Vector3(.9f, 1.4f, 2.2f), Stuff.Ice); level.Later.Enqueue(() => { int id = level.Rigid.AddGround(_rock, .8f); level.Made(id, at => at.Y - Foot.Y < .8f && Floor(at.X - Foot.X, at.Z - Foot.Z) > .08f ? Stuff.Gravel : Stuff.Rock); });
        level.Zones.Add(new("hollow", At(-24, -1, -54), At(24, 9, 6), "cave") { Shelter = 1, Warmer = 8 });
    }

    // ---- The picture

    /// <summary>What a chapter names in its Packs before it shows the hollow.</summary>
    public static readonly string[] Packs = ["c03", "casts-cave", Matter.Pack("rubble"), Matter.Pack("sandstone")];
    public static ShaderMaterial Lime() { var (color, data, _) = Matter.Pictures("sandstone"); return Stock.Of("c03").Surface("camp_lime").CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f) { Scatter = new(.34f, .24f, .13f), ScatterDepth = .012f }, new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.Back }).With("grit", color).With("gritdata", data); }

    public override IEnumerable<float> Load(World world)
    {
        float size = _rock.ChunkSize; var near = new List<GroundChunk>();
        for (float z = -52; z < 6; z += size) for (float x = -20; x < 26; x += size) { float edge = Edge(new(x + size / 2, z + size / 2)); if (edge > size * .7072f + .6f) continue; for (float y = -1; y < (x * x + z * z < 9 ? 9 : 4); y += size) near.Add(_rock.ChunkAt(At(x, y, z))); }
        yield return .05f; int done = 0; var clock = System.Diagnostics.Stopwatch.StartNew(); foreach (var chunk in near) { done++; _rock.Load(chunk); _rock.Prepare(chunk); if (clock.ElapsedMilliseconds > 14) { yield return .05f + .9f * done / near.Count; clock.Restart(); } }
        var lime = Lime(); foreach (int _ in Bones.Model()) yield return .96f; foreach (int _ in Drips.Model(lime)) yield return .98f; _ = Treasure.Star; yield return .985f; _ = Treasure.Slab; yield return .99f;
        _look = new(_rock, m => m switch { 1 => new(1, 0, 0, 1), 2 => new(0, 1, 0, 1), 3 => new(0, 0, 1, 1), _ => new(0, 0, 0, 1) }) { Shading = lime };
    }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_look == null || sight.Eye.Y > Foot.Y + 8.4f) return; int first = scene.Batches.Count; _look.AppendVisible(scene, 1920, 1080); var eye = sight.Eye;
        // No sun shines down here, so rock throws a shadow only where a lamp can reach it.
        for (int i = scene.Batches.Count - 1; i >= first; i--) if (scene.Batches[i].Passes == RenderPass.Shadow && Vector3.Distance(scene.Batches[i].Instances[0].Model.Translation, eye) > 15) scene.Batches.RemoveAt(i);
        Bones.Draw(scene, sight); Drips.Draw(scene, sight); Fall.Draw(scene, sight, Drips); var lies = Matrix4x4.CreateRotationY(.4f);
        if (StarLies) Treasure.Draw(scene, Treasure.Star, lies * Matrix4x4.CreateTranslation(Star)); Treasure.Draw(scene, Treasure.Slab, Matrix4x4.CreateRotationX(.5f) * Matrix4x4.CreateRotationY(2.6f) * Matrix4x4.CreateTranslation(Slab)); if (CutLies) OldBones.One(scene, OldBones.Kind.Cut, Matrix4x4.CreateScale(.62f) * Matrix4x4.CreateRotationZ(.35f) * Matrix4x4.CreateRotationY(-.6f) * Matrix4x4.CreateTranslation(Cut));
        if (_plug >= 0)
        {
            _opened |= world.Role is Chip; Frozen.Wall(scene, Ice, _opened);
            // His lamp goes into the ice and stays in it, so that whatever stands there is a shape before it is a thing.
            var into = Ice - eye; float far = into.Length(), looks = Math.Clamp((Vector3.Dot(sight.Forward, into) / MathF.Max(.1f, far) - .55f) * 3, 0, 1) * Math.Clamp((13 - far) / 5, 0, 1); if (world.Hero.Lit && looks > .01f) { sight.Lights.Add(LocalLight.Point(Ice + new Vector3(2.4f, .5f, 1.1f), new Vector3(.50f, .82f, .86f) * (16 * looks), 7, shadows: false)); sight.Lights.Add(LocalLight.Point(Ice + new Vector3(-1.3f, .9f, -1.2f), new Vector3(1, .82f, .60f) * (3.2f * looks), 6, shadows: false) with { Specular = 0 }); }
        }
        // The far end of the grotto is ice as well, and gives back the light of the lantern.
        if (eye.X > Foot.X + 4) Frozen.Wall(scene, At(21.6f, 1.2f, -45.6f), false); if (Lamp is { } lamp) { float flame = 1 + .05f * MathF.Sin(sight.Seconds * 9) + .04f * MathF.Sin(sight.Seconds * 23); Lantern.Draw(scene, lamp + new Vector3(0, .34f, 0), flame, 0, default, .1f); sight.Lights.Add(LocalLight.Point(Lantern.Mantle(lamp + new Vector3(0, .34f, 0)), new Vector3(1, .66f, .36f) * (26 * flame), 13, shadows: true)); sight.Lights.Add(LocalLight.Point(At(20.6f, 1.6f, -45.4f), new Vector3(.55f, .80f, .82f) * (5 * flame), 7, shadows: false)); }
        // He has laid the lamp down beside him to have both hands free.
        if (world.Role is Chip)
        {
            // A fixed pool of light on the ice and gloves as he turns to each block.
            var beside = Ice + new Vector3(-.98f, .34f, -.28f);
            sight.Lights.Add(LocalLight.Point(beside, new Vector3(1, .84f, .64f) * 2.4f, 2.6f, shadows: false) with { Specular = .2f });
        }
        if (world.Role is Examine) { var over = Vector3.Normalize(Vector3.Cross(sight.Forward, Vector3.UnitY)); sight.Lights.Add(LocalLight.Point(sight.Eye - over * .35f + new Vector3(0, .22f, 0) + sight.Forward * .05f, new Vector3(1, .84f, .64f) * 2.4f, 2.6f, shadows: false) with { Specular = 0 }); }
        if (Used > 0) { sight.Lights.Add(LocalLight.Point(At(-13.0f, .75f, -35.6f), new Vector3(.42f, .62f, .90f) * (110 * Used), 16, shadows: true) with { Specular = .4f }); sight.Lights.Add(LocalLight.Point(eye + new Vector3(0, .5f, 0), new Vector3(.42f, .62f, .90f) * (.05f * Used), 3, shadows: false) with { Specular = 0 }); }
        Halls.Bounce(world, sight, .7f);
        // Daylight falls through the hole.
        _sky ??= Solid.Cylinder(.80f, .02f, 24).With(new PbrMaterial(new(0, 0, 0, 1), 0, 1, new Vector3(.62f, .80f, 1) * 5)); scene.Batches.Add(new(_sky, [new(Matrix4x4.CreateTranslation(At(0, 7.9f, 0)), Vector4.One)]) { Id = "daylight", Passes = RenderPass.Color });
        var top = At(0, 7.4f, 0); sight.Lights.Add(LocalLight.Spot(top, new Vector3(.62f, .80f, 1) * 130, 16, -Vector3.UnitY, .07f, .20f, true)); sight.Lights.Add(LocalLight.Point(At(0, .5f, 0), new Vector3(.62f, .80f, 1) * 1.6f, 8, shadows: false) with { Specular = 0 }); if (sight.Eye.Y > Foot.Y + 2.2f) sight.Lights.Add(LocalLight.Point(At(0, 7.5f, 0), new Vector3(.62f, .80f, 1) * 5, 7, shadows: false));
    }
}
