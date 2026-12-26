using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// What the last night leaves on the ground: where flares and lamps have burnt down into the snow, and where Gedney fell. Chapter 4 writes it into the facts
/// while it is played, and chapter 6 shows it. Whoever starts with chapter 6 finds a night that somebody else has played.
/// </summary>
internal sealed class LastTraces : Place
{
    private const string Fires = "night.burnt.", Falls = "night.fell."; private const int Most = 9;
    private static readonly Vector3[] Others = [new(-3.4f, 0, -7.5f), new(4.6f, 0, 6.8f), new(-13.5f, 0, .6f)]; private static readonly Vector3 Elsewhere = new(3.2f, 0, -9.4f);
    private readonly List<Vector3> _burnt = []; private Vector3 _fell; private Standing? _standing; private bool _pressed, _melted; private Level _level = null!;

    // ---- Chapter 4 writes

    /// <summary>Call this at each tick of the fight. It keeps every place where something burns on the ground.</summary>
    public static void Watch(World world)
    {
        if (world.Tick % 15 != 0) return; foreach (var flame in world.Fray.Flames) Keep(flame.At); foreach (var it in world.Fray.Missiles) if (it.Kind == "flare" && it is { Lies: true, In: null }) Keep(it.At);
        void Keep(Vector3 at) { var had = Read(world.Facts, Fires); if (had.Count >= Most || had.Exists(p => Exact.Length(p - at with { Y = 0 }) < 1.6f)) return; world.Know(Fires + Name(at)); }
    }
    /// <summary>Forget an earlier try of the same night.</summary>
    public static void Forget(World world) => world.Facts.RemoveWhere(f => f.StartsWith(Fires, StringComparison.Ordinal) || f.StartsWith(Falls, StringComparison.Ordinal));
    public static void Fell(World world) => world.Know(Falls + Name(world.Hero.Feet));
    private static string Name(Vector3 at) => $"{(int)Round(at.X * 10)}.{(int)Round(at.Z * 10)}";
    private static List<Vector3> Read(IEnumerable<string> facts, string kind) => [.. facts.Where(f => f.StartsWith(kind, StringComparison.Ordinal)).Order(StringComparer.Ordinal).Select(f => f[kind.Length..].Split('.')).Where(p => p.Length == 2).Select(p => new Vector3(int.Parse(p[0]) / 10f, 0, int.Parse(p[1]) / 10f))];

    // ---- Chapter 6 shows

    /// <summary>Where one mitten lies.</summary>
    public Vector3 Mitten => _fell + new Vector3(0, .07f, 0);
    public override void Lay(World world, Level level)
    {
        (_level, _melted, _pressed) = (level, false, false); _burnt.Clear(); var burnt = Read(world.Facts, Fires); _burnt.AddRange((burnt.Count > 0 ? burnt : [.. Others]).Select(p => level.On(p.X, p.Z))); var fell = Read(world.Facts, Falls); var at = fell.Count > 0 ? fell[^1] : Elsewhere;
        // Inside a tent nothing lies in the snow, so it is moved out through the door.
        foreach (var tent in new[] { Plan.Lab, Plan.Mess, Plan.Wireless }) if (Abs(at.X - tent.X) < 3.6f && Abs(at.Z - tent.Z) < 4.4f) at = tent + new Vector3(1.2f, 0, 5.4f); _fell = level.On(at.X, at.Z);
        foreach (var p in _burnt) Bare(p, .34f); Bare(_fell, .22f); level.Add(new("mitten", _fell + new Vector3(0, .12f, 0), "Pick up the mitten", w => { w.Know("graves.mitten"); w.Say("cloth", _fell, default, .4f, "hero", "cloth"); }) { Hold = .5f, Reach = 2.4f, Grip = "take" });
        void Bare(Vector3 p, float wide) => level.Made(level.Rigid.Add(RigidMotion.Kinematic, [RigidShape.Box(new(wide, .02f, wide))], p + new Vector3(0, .01f, 0), null, friction: .8f), Stuff.Snow);
    }
    public override void Tick(World world)
    {
        // A sledge stood beside him, and it was pulled away to the mountains by nobody who wears boots.
        if (!_melted) { _melted = true; foreach (var p in _burnt) world.Say("print", p, Vector3.UnitX, 1, "flare", "pit"); }
        if (_pressed || world.Hero.Flat(_fell) > 44) return; _pressed = true; var way = Vector3.Normalize(new Vector3(-.55f, 0, -1)); var side = new Vector3(-way.Z, 0, way.X); var from = _fell + side * .55f;
        for (int i = 0; i < 16; i++) for (int s = -1; s <= 1; s += 2) world.Say("print", _level.On(from.X + way.X * i + side.X * .27f * s, from.Z + way.Z * i + side.Z * .27f * s), way, 1, "sledge", "runner");
        for (int i = 0; i < 9; i++) { var at = from + way * (1.6f + i * 1.55f) + side * (i % 2 == 0 ? .62f : -.55f); world.Say("print", _level.On(at.X, at.Z), way, 1, "sledge", "star"); }
    }
    public override IEnumerable<float> Load(World world)
    {
        var m = new Maker(); var speck = Solid.Sphere(1, 6, 4); var soot = Maker.Tone(0x24211f); var red = Maker.Tone(0x7c2418);
        foreach (var (at, n) in _burnt.Select((p, i) => (p, i)))
        {
            // A pan that has melted down to the hard ground: soot, thinner toward its rim, and what is left of the flare.
            float wide = .26f + .08f * Maker.Hash(n, 1);
            for (int k = 0; k < 420; k++) { float a = Maker.Hash(k, n) * Tau, r = wide * 1.15f * Pow(Maker.Hash(k, n + 40), .8f), size = .0025f + .006f * Pow(Maker.Hash(k, n + 80), 3) * (1.3f - r / wide); m.Add(Finish.Timber, speck, Matrix4x4.CreateScale(size * 1.5f, size * .5f, size) * Matrix4x4.CreateRotationY(a * 5) * Matrix4x4.CreateTranslation(at + new Vector3(Sin(a) * r, .012f, Cos(a) * r)), soot * .5f); }
            m.Add(Finish.Paper, Solid.Cylinder(.019f, .085f, 18), Matrix4x4.CreateRotationZ(1.5f) * Matrix4x4.CreateRotationY(Maker.Hash(n, 3) * 6) * Matrix4x4.CreateTranslation(at + new Vector3(.05f, .054f, .02f)), red * .5f); m.Add(Finish.Brass, Solid.Cylinder(.0205f, .022f, 18), Matrix4x4.CreateTranslation(0, .052f, 0) * Matrix4x4.CreateRotationZ(1.5f) * Matrix4x4.CreateRotationY(Maker.Hash(n, 3) * 6) * Matrix4x4.CreateTranslation(at + new Vector3(.05f, .054f, .02f)), Maker.Tone(0x7a6334));
        }
        _standing = new(); _standing.Add("burnt", m, false, shadows: false, inside: true); yield return .5f;
        var one = new Maker(); one.Add(Finish.Fur, LabTent.Mitten, Matrix4x4.CreateRotationX(-1.45f) * Matrix4x4.CreateRotationY(2.4f) * Matrix4x4.CreateTranslation(_fell + new Vector3(0, .062f, 0)), Maker.Tone(0x4e3824)); var lie = Matrix4x4.CreateRotationX(-1.45f) * Matrix4x4.CreateRotationY(2.4f) * Matrix4x4.CreateTranslation(_fell + new Vector3(0, .062f, 0)); one.Add(Finish.Fur, Casts.Of("mitten-cuff", () => Solid.Sculpted(Sculpture.Sphere(1).Stretch(new(.050f, .030f, .034f)).Move(new(0, .012f, 0)).Rough(.008f, .02f, 3, 5), 36, parts: 1).Mesh), lie, Maker.Tone(0xa08a66)); _mitten = new(); _mitten.Add("mitten", one, false, inside: true);
        yield return 1;
    }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_mitten == null) foreach (float _ in Load(world)) { }
        var eye = sight.Eye; if (_burnt.Exists(p => Vector3.DistanceSquared(p, eye) < 24 * 24)) _standing!.AppendTo(scene); if (!world.Facts.Contains("graves.mitten")) _mitten!.AppendTo(scene);
    }
    private Standing? _mitten;
}
