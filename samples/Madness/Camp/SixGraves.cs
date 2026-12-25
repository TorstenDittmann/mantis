using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Six graves behind the camp: stars of snow, pressed smooth, with dots in groups. The numbers are always the same and stand in another order on each, because
/// they are names. One of them is on the green stone that lay beside Lake's knives.
/// </summary>
internal sealed class SixGraves : Place
{
    /// <summary>The dots on the five points of each, going around the way that the stone in the hand goes. The one that lay on the table has the order of <see cref="Treasure.Star"/>.</summary>
    private static readonly int[][] Names = [[1, 3, 2, 8, 5], [1, 2, 8, 3, 5], [1, 5, 2, 8, 3], [1, 8, 3, 5, 2], [1, 2, 3, 5, 8], [1, 3, 8, 2, 5]];
    /// <summary>Whom Lake had on his table.</summary>
    public const int His = 4;
    private const float Tip = 1.5f, Notch = .72f, High = .76f;
    private Level _level = null!; private readonly float[] _dug = new float[6]; private readonly bool[] _bare = new bool[6]; private readonly int[] _solid = new int[6]; private Mesh[]? _stars; private Mesh? _cap, _lumps, _bands;
    public static SixGraves Of(World world) => world.Level.Places.OfType<SixGraves>().First();
    public Vector3 At(int i) { var at = Plan.Grave(i); return _level.On(at.X, at.Z); }
    private static float Turned(int i) => i * 1.9f + .4f;

    public override void Lay(World world, Level level) { _level = level; for (int i = 0; i < 6; i++) level.Made(_solid[i] = level.Rigid.Add(RigidMotion.Kinematic, [RigidShape.Cylinder(High * .40f, .95f)], At(i) + new Vector3(0, High * .36f, 0), null, friction: .8f), Stuff.Snow); }
    public bool Bare(int i) => _bare[i];
    public void Wipe(World world, int i) { _bare[i] = true; world.Say("snow", At(i) + new Vector3(0, High, 0), Vector3.UnitY, .3f, "hero", "snow"); }
    /// <summary>From 0 to 1, how far a grave is open.</summary>
    public void Dig(World world, int i, float share) { _dug[i] = share; if (share >= 1 && _solid[i] >= 0) { world.Level.Rigid.Remove(_solid[i]); _solid[i] = -1; } }

    // Pressed snow without the blue of a cut: a low sun behind it would turn that pink.
    private static ShaderMaterial Look() => CampLook.Of(Finish.Snow, true).With("cut", new Vector4(0, .5f, .22f, .15f));
    // A star of snow. Its points fall to the ground, and each is rounded like something that was stroked and not cut.
    private static Mesh Star(int[] dots)
    {
        const int rings = 64, sides = 260; float part = MathF.Tau / 5; float Rim(float a) { a -= MathF.Round(a / part) * part; float t = MathF.Abs(a) / (part / 2), soft = MathF.Sqrt(t * t + .012f) - .05f; return Notch / MathF.Max(.0001f, Notch / Tip + (1 - Notch / Tip) * MathF.Pow(Math.Clamp(soft, 0, 1), .72f)); }
        var pits = new List<Vector2>(); for (int k = 0; k < 5; k++) for (int i = 0; i < dots[k]; i++) { var (s, c) = SinCos(k * Math.Tau / 5); int row = i / 2; float along = .40f + row * .155f, across = dots[k] % 2 == 1 && i == dots[k] - 1 ? 0 : (i % 2 - .5f) * (.165f - row * .012f); pits.Add(new(s * along + c * across, c * along - s * across)); }
        float Height(float x, float z)
        {
            float r = MathF.Sqrt(x * x + z * z), rim = Rim(MathF.Atan2(x, z)), t = Math.Clamp(r / rim, 0, 1), high = High * MathF.Pow(1 - t * t * t, .62f) * (1 - .30f * r / Tip) + .010f * SeededNoise.Fractal(new Vector3(x * 3, 0, z * 3), 3, 21) - .05f;
            foreach (var pit in pits) { float far = Vector2.Distance(new(x, z), pit) / .050f; if (far < 1.7f) high -= .062f * MathF.Exp(-far * far * far * far * 1.3f) - .009f * MathF.Exp(-(far - 1.35f) * (far - 1.35f) * 22); } return high;
        }
        // Rows of points lie closer together where the dots are.
        var v = new Vertex[(rings + 1) * (sides + 1)]; var ids = new List<uint>(); for (int j = 0; j <= rings; j++) for (int i = 0; i <= sides; i++)
        {
            float a = i * MathF.Tau / sides, r = Rim(a) * 1.02f * j / rings; var (s, c) = SinCos(a); float x = s * r, z = c * r; const float e = .006f; var normal = Vector3.Normalize(new Vector3(Height(x - e, z) - Height(x + e, z), 2 * e, Height(x, z - e) - Height(x, z + e))); float deep = 0; foreach (var pit in pits) deep = MathF.Max(deep, 1 - Vector2.Distance(new(x, z), pit) / .055f);
            v[j * (sides + 1) + i] = new(new(x, Height(x, z), z), normal, new(new Vector3(1 - .35f * Math.Clamp(deep, 0, 1)), 0), new(x, z)); if (j < rings && i < sides) { uint q = (uint)(j * (sides + 1) + i); ids.AddRange([q, q + sides + 1, q + 1, q + 1, q + sides + 1, q + sides + 2]); }
        }
        return new(v, [.. ids]) { Shading = Look() };
    }
    // What blew over them since: soft, without an edge, and with the five points still showing through.
    private static Mesh Cap() => new Maker().Sheet(Finish.Snow, (u, v) => { float a = u * MathF.Tau, r = v * 1.80f, five = .5f + .5f * MathF.Cos(a * 5); var (s, c) = SinCos(a); float t = v * v; return new(s * r, High * 1.13f * MathF.Exp(-t * (3.6f - 1.3f * five)) + .035f * SeededNoise.Fractal(new Vector3(s * r * 2, 0, c * r * 2), 3, 8) * (1 - t) - .06f * t, c * r); }, new(4, 1.8f), 96, 30, Vector3.One).Done(true, looks: false)[0].Mesh is var plain ? new(plain.Vertices, plain.Indices) { Shading = Look() } : throw new InvalidOperationException();
    // What the spade has thrown out, all around the hole.
    private static Mesh Lump(int k) { var mesh = Casts.Of($"snow-{k}", () => Solid.Sculpted(Sculpture.Box(new(1.3f, .8f, 1), .16f).Rough(.42f, .75f, 3, (uint)k + 2).Rough(.07f, .16f, 2, (uint)k), 26, parts: 1).Mesh); return new Mesh([.. mesh.Vertices.Select(v => v with { UV = new(v.Position.X * .2f + v.Position.Y * .1f, v.Position.Z * .2f + v.Position.Y * .1f) })], mesh.Indices); }
    private static Mesh Lumps(Mesh[] kinds) { var m = new Maker(); for (int i = 0; i < 120; i++) { float a = i * 2.4f, r = .74f + .62f * Maker.Hash(i, 3), size = .05f + .24f * Maker.Hash(i, 4) * Maker.Hash(i, 5) * Maker.Hash(i, 6) + .03f; var (s, c) = SinCos(a); m.Add(Finish.Snow, kinds[i % 5], Matrix4x4.CreateScale(size) * Matrix4x4.CreateFromYawPitchRoll(i * 1.7f, i * .9f, i * 2.3f) * Matrix4x4.CreateTranslation(s * r, size * .25f + .20f * MathF.Max(0, 1 - MathF.Abs(r - 1.02f) * 3), c * r), Vector3.One); } m.Sheet(Finish.Snow, (u, v) => { float a = u * MathF.Tau, r = .46f + v * 1.05f; var (s, c) = SinCos(a); float t = (v - .42f) / .5f; return new(s * r, .30f * MathF.Exp(-t * t * 3) * (.8f + .4f * SeededNoise.Fractal(new Vector3(s * 2, v * 3, c * 2), 2, 4)) - .10f + (v < .1f ? -.5f * (.1f - v) * 10 : 0), c * r); }, new(5, 1), 80, 18, Vector3.One); var all = m.Done(true, looks: false)[0].Mesh; return new(all.Vertices, all.Indices) { Shading = Look() }; }
    /// <summary>What Lake had taken out is back in its place, and strips of a tent hold it there.</summary>
    private static Mesh Bands() { var m = new Maker(); for (int i = 0; i < 4; i++) { float y = i * .105f; m.Sheet(Finish.Canvas, (u, v) => { float a = u * MathF.Tau; var (s, c) = SinCos(a); float r = .305f + .012f * MathF.Sin(a * 5 + i) + .010f * MathF.Sin(v * MathF.PI) + .02f * i; return new(s * r, y + (v - .5f) * .062f + .022f * MathF.Sin(a + i * 1.3f), c * r); }, new(1.9f, .062f), 60, 4, Maker.Tone(0xa89c7c)); } return m.Done(false, inside: true)[0].Mesh; }

    public override IEnumerable<float> Load(World world) { _stars = new Mesh[6]; for (int i = 0; i < 6; i++) { _stars[i] = Star(Names[i]).Drawn(); yield return i / 8f; } _cap = Cap().Drawn(); yield return .8f; var kinds = new Mesh[5]; for (int k = 0; k < 5; k++) { kinds[k] = Lump(k); yield return .8f + k * .02f; } _lumps = Lumps(kinds).Drawn(); yield return .92f; _bands = Bands().Drawn(); yield return 1; }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (Vector3.DistanceSquared(sight.Eye, At(1)) > 160 * 160) return; if (_bands == null) foreach (float _ in Load(world)) { }
        for (int i = 0; i < 6; i++)
        {
            var at = Matrix4x4.CreateRotationY(Turned(i)) * Matrix4x4.CreateTranslation(At(i)); float gone = _dug[i];
            // Snow hides the star until somebody wipes it away.
            if (gone < 1 && (_bare[i] || Vector3.DistanceSquared(sight.Eye, At(i)) < 20 * 20)) scene.Batches.Add(new(_stars![i], [new(Matrix4x4.CreateScale(1, 1 - gone, 1) * at, Vector4.One)]) { Id = "mound" }); if (!_bare[i]) scene.Batches.Add(new(_cap!, [new(at, Vector4.One)]) { Id = "mound-cap" });
            if (gone > 0) scene.Batches.Add(new(_lumps!, [new(Matrix4x4.CreateScale(1, .2f + .8f * gone, 1) * at, Vector4.One)]) { Id = "mound-lumps" }); if (i == His && gone > .6f) scene.Batches.Add(new(_bands!, [new(Matrix4x4.CreateTranslation(At(i) + new Vector3(0, -.22f, 0)), Vector4.One)]) { Id = "mound-bands" });
        }
    }
    /// <summary>How far the stone must be turned to lie as the mound does.</summary>
    public static float Lies(int i) => Turned(i);
}

/// <summary>Hold the green stone over a mound, turn it, and compare. Both have dots on five points. Fire says that they are the same.</summary>
internal sealed class Compare(int mound, Vector3 at, Action<World, bool> says) : Handwork(at + new Vector3(0, .35f, 0), "Compare the dots")
{
    private float _turn, _was; private double _spin; protected override float Near => 1.25f;
    protected override void Work(World world, in PlayerCommand command)
    {
        var hero = world.Hero; if (Age > 30) { hero.Yaw -= command.AbsoluteLook ? 0 : command.LookX; hero.Pitch -= command.AbsoluteLook ? 0 : command.LookY; } _was = _turn; _spin = _spin * .8 + command.LookX * .5 + command.MoveX * .010; _turn += (float)_spin; if (Age < 40) return;
        if (Pressed(command, PlayerButtons.Fire)) { says(world, true); if (world.Role == this) world.Be(new Walk()); } else if (Pressed(command, PlayerButtons.Interact)) { says(world, false); if (world.Role == this) world.Be(new Walk()); }
    }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        base.Draw(scene, world, sight); var view = world.Hero.Sway(sight); float t = MathF.Min(1, (Age + sight.Blend) / 26); t = t * t * (3 - 2 * t); Treasure.Draw(scene, Treasure.Star, Matrix4x4.CreateRotationY(float.Lerp(_was, _turn, sight.Blend)) * Matrix4x4.CreateRotationX(1.12f) * Matrix4x4.CreateScale(1.25f) * Matrix4x4.CreateTranslation(.205f, -.035f - .30f * (1 - t), -.36f) * view, true);
    }
    protected override void Arms(World world, Limbs limbs) { float roll = Math.Clamp((float)_spin * 6, -.3f, .3f); limbs.Reach(false, new(.285f, -.115f + roll * .02f, -.33f), new(-.55f, .55f, -.65f), new(.75f, -.45f, .35f), "pinch", 1.8f); }
    public override IEnumerable<(string, string)> Prompts(World world) => [("look", "Turn the stone"), ("fire", "The same. Dig here"), ("interact", "Not the same")];
    public override PlayerCommand Guide(World world) => Age < 70 ? new(LookX: Age > 40 ? .02 : 0) : new(Pressed: Age % 10 == 0 ? mound == SixGraves.His ? PlayerButtons.Fire : PlayerButtons.Interact : 0);
}

/// <summary>Dig with a spade. Hold fire to drive it in with the boot, let go to throw. Snow that was stroked smooth is hard, so half a drive brings little.</summary>
internal sealed class Dig(Vector3 at, Action<float> done, float throws = 7, string text = "Dig") : Handwork(at + new Vector3(0, .25f, 0), text)
{
    private float _in, _load, _swing, _drive, _wasDrive, _wasSwing; private bool _down; private static (Finish Finish, Mesh Mesh)[]? _spade; protected override float Near => 1.5f;
    protected override void Work(World world, in PlayerCommand command)
    {
        (_wasDrive, _wasSwing) = (_drive, _swing); _drive += (_in - _drive) * .3f; if (_swing > 0) { _swing = MathF.Max(0, _swing - World.Dt / .62f); if (_swing == 0) _load = 0; return; }
        if (Held(command, PlayerButtons.Fire)) { if (!_down) { _down = true; world.Say("chip", At, Vector3.UnitY, .35f, "hero", "snow"); } _in = MathF.Min(1, _in + World.Dt / .7f); return; } if (!_down) return; _down = false; if (_in < .2f) { _in = 0; return; }
        _load = _in; _swing = _wasSwing = 1; Share = MathF.Min(1, Share + _in * _in / throws + .001f); done(Share); _in = 0; world.Say("shovel", At, Vector3.UnitY, _load, "hero", "snow"); world.Hero.Feel.Push(new(0, -.03f, .02f), new(-.05f * _load, .05f, .03f)); world.Hero.Noise = MathF.Max(world.Hero.Noise, 7);
    }
    // The spade in the space of the eyes: its blade points down and away, and swings over the left shoulder when it throws.
    private static Matrix4x4 Pose(float drive, float swing) { float go = swing > 0 ? MathF.Sin((1 - swing) * MathF.PI) : 0, dip = drive * .16f; return Matrix4x4.CreateRotationY(MathF.PI / 2) * Matrix4x4.CreateRotationX(-1.02f + .62f * go - .10f * drive) * Matrix4x4.CreateRotationY(.16f + .75f * go) * Matrix4x4.CreateTranslation(.10f - .28f * go, -.42f + .24f * go - dip, -.62f - .06f * drive); }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        base.Draw(scene, world, sight); _spade ??= Wares.Spade().Done(false); var at = Pose(float.Lerp(_wasDrive, _drive, sight.Blend), float.Lerp(_wasSwing, _swing, sight.Blend)) * world.Hero.Sway(sight); foreach (var (finish, mesh) in _spade) scene.Batches.Add(new(mesh, [new(at, Vector4.One)]) { Id = "spade", FirstPerson = true });
    }
    protected override void Arms(World world, Limbs limbs)
    {
        var at = Pose(_drive, _swing); var way = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitX, at)); limbs.Grip(true, Vector3.Transform(new(.02f, .04f, 0), at), way, new(-.5f, .75f, .2f), quick: 5); limbs.Grip(false, Vector3.Transform(new(-.42f, .037f, 0), at), way, new(.75f, .55f, .1f), quick: 5);
    }
    public override IEnumerable<(string, string)> Prompts(World world) => [("fire", _in > .85f ? "Let go to throw" : "Hold to drive the spade in")];
    public override PlayerCommand Guide(World world) => Walk.Toward(world, At) with { Held = Age > 34 && _swing == 0 && _in < .97f ? PlayerButtons.Fire : 0 };
}
