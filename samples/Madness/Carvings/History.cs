using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// One of the four histories that the player lives through as an Old One. Each is a small game of its own in stages, and whoever fails begins the
/// stage again within a second, not the chapter. It plays far below the halls, in rooms that <see cref="Memory"/> lays.
/// </summary>
internal abstract class History(Vector3 origin) : Role
{
    protected Vector3 O { get; } = origin;
    /// <summary>The body of the player here: what is left of it, and the five points of the weapon that fill again when it rests.</summary>
    public float Life { get; private set; } = 1;
    public float Charge { get; protected set; } = 5;
    public int Stage { get; private set; }
    public int Falls { get; private set; }
    public bool Over { get; private set; }
    /// <summary>Ticks in this stage, and since the player was struck down, or -1.</summary>
    protected int Since { get; private set; }
    public int Down { get; private set; } = -1;
    protected bool Calls { get; private set; }
    /// <summary>How far the voice has risen, from 0 to 1, for what the picture lifts or lowers with it.</summary>
    protected float Voice(float blend) { float at = _voiceBefore + (_voice - _voiceBefore) * blend; return at * at * (3 - 2 * at); } private float _voice, _voiceBefore;
    /// <summary>Whether this history gives the player the disturbance.</summary>
    protected virtual bool Armed => true;
    /// <summary>Whether the weapon fills again now.</summary>
    protected virtual bool Fills => true;
    protected const float Tall = 2.25f;
    private int _wait, _rest, _swoop, _cool, _hurt, _stride; private Vector3 _dash, _knock, _drift; private float _eye = Tall, _lean;
    /// <summary>Where the last shots went, for the picture.</summary>
    protected readonly List<(Vector3 From, Vector3 To, int At)> Rays = [];
    protected int Clock { get; private set; }

    /// <summary>Who is where, for Art/carvings/bout.cs.</summary>
    public virtual string Where(World world) => $"hero {world.Hero.Feet - O:0.0} life {Life:0.00} charge {Charge:0.0}";
    protected abstract int Stages { get; }
    /// <summary>Put everything where a stage begins. It must not depend on how the stage before it went, except for what <see cref="Role.Begin"/> keeps.</summary>
    protected abstract void Set(World world, int stage);
    protected abstract void Play(World world);
    /// <summary>A shot of the disturbance goes this way. Returns where it ends.</summary>
    protected virtual Vector3 Disturb(World world, Vector3 from, Vector3 way) => from + Scale(way, 30);
    protected abstract PlayerCommand Think(World world);

    public override void Begin(World world) { world.Hero.Lit = false; Enter(world, Studio.History?.Split(':') is [_, var at] && int.TryParse(at, out int stage) ? stage : 0); }
    protected void Enter(World world, int stage) { if (stage >= Stages) { Over = true; return; } (Stage, Since, Life, Charge, Down, _knock, _drift, _swoop, _hurt) = (stage, 0, 1, 5, -1, default, default, 0, 0); Set(world, stage); }
    /// <summary>The next part. What it moves the player away from is dark before.</summary>
    protected void Next(World world)
    {
        if (_going) return; world.Say("history", world.Hero.Eye, strength: (Stage + 1f) / Stages, what: GetType().Name.ToLowerInvariant()); if (Stage + 1 >= Stages || !Leaps(Stage + 1)) { Enter(world, Stage + 1); return; }
        _going = true; world.Veil(() => { _going = false; Enter(world, Stage + 1); });
    }
    private bool _going;
    /// <summary>Whether a stage begins somewhere else than the one before it ends.</summary>
    protected virtual bool Leaps(int stage) => true;
    protected void Stand(World world, Vector3 at, double yaw) { world.Hero.Place(world, O + at, yaw); _eye = Tall; world.Hero.Eye = world.Hero.Feet + new Vector3(0, Tall, 0); }

    /// <summary>Something strikes the player and throws it back.</summary>
    protected void Harm(World world, float harm, Vector3 from, float push = 7)
    {
        if (Down >= 0 || _hurt > 0 || _going) return; Life -= harm; _hurt = 80; var way = world.Hero.Feet - from; way.Y = 0; _knock = Scale(way, push / MathF.Max(.1f, Length(way))); world.Say("wound", world.Hero.Eye, way, harm, "hero");
        if (Life <= 0) { Down = 0; Falls++; world.Say("fallen", world.Hero.Eye, who: "hero"); }
    }

    public override void Tick(World world, in PlayerCommand command)
    {
        Clock++; Since++; Rays.RemoveAll(r => Clock - r.At > 24); var hero = world.Hero;
        if (Down >= 0) { hero.Eye -= new Vector3(0, .012f, 0); if (++Down == 24) world.Veil(() => Enter(world, Stage)); return; }
        _voiceBefore = _voice; _voice += Math.Clamp((Calls ? 1 : 0) - _voice, -.09f, .09f); Turn(world, command); if (_hurt > 0) _hurt--; else if (Clock - _rest > 240) Life = MathF.Min(1, Life + World.Dt / 10); if (_hurt == 79) _rest = Clock;
        Move(world, command); Weapon(world, command); Play(world);
    }

    // It glides rather than walks, and its wings carry it aside when something comes.
    protected virtual void Move(World world, in PlayerCommand command)
    {
        var hero = world.Hero; var body = hero.Capsule!; var (s, c) = SinCos(hero.Yaw); float x = (float)command.MoveX, y = (float)command.MoveY, long_ = MathF.Max(1, MathF.Sqrt(x * x + y * y)); x /= long_; y /= long_;
        var way = new Vector3(s * y + c * x, 0, -c * y + s * x); if (_cool > 0) _cool--; if (_swoop > 0) _swoop--;
        if ((command.Pressed & (PlayerButtons.Jump | PlayerButtons.Sprint)) != 0 && _cool == 0) { _dash = Length(way) > .2f ? Scale(way, 1 / Length(way)) : new(-s, 0, c); (_swoop, _cool) = (20, 66); world.Say("swoop", hero.Feet, _dash, 1, "hero"); }
        var go = Scale(way, Calls ? 2.4f : 4.4f) + Scale(_dash, _swoop > 0 ? 11 * (_swoop / 20f) : 0) + _knock; _knock = Scale(_knock, .9f); var before = body.Feet; body.Move(new(new(go.X, go.Z), false, false)); hero.Feet = body.Feet; hero.Speed = Length(body.Feet - before) / World.Dt; hero.Grounded = body.Grounded;
        _lean += ((_swoop > 0 ? (float)(_dash.X * c + _dash.Z * s) * .13f : x * .025f) - _lean) * .12f; hero.Roll = _lean; _eye += (Tall - (_swoop > 0 ? .5f : 0) - _eye) * .15f; hero.Eye = hero.Feet + new Vector3(0, _eye + SinCos(Clock * .045).Sin * .035f, 0);
        if (hero.Speed > 1 && ++_stride % 34 == 0) world.Say("glide", hero.Feet, Vector3.UnitY, .5f, "hero");
    }
    /// <summary>Go where the eyes look, in water or in air, with some drift. <paramref name="keep"/> holds the body inside the place, measured from the origin.</summary>
    protected void Swim(World world, in PlayerCommand command, float pace, float hold, Func<Vector3, Vector3> keep)
    {
        var hero = world.Hero; var (s, c) = SinCos(hero.Yaw); float x = (float)command.MoveX, y = (float)command.MoveY, long_ = MathF.Max(1, MathF.Sqrt(x * x + y * y)); x /= long_; y /= long_; var way = Scale(hero.Forward, y) + Scale(new Vector3(c, 0, s), x); if (_cool > 0) _cool--; if (_swoop > 0) _swoop--;
        if ((command.Pressed & (PlayerButtons.Jump | PlayerButtons.Sprint)) != 0 && _cool == 0) { _dash = Length(way) > .2f ? Scale(way, 1 / Length(way)) : hero.Forward; (_swoop, _cool) = (24, 70); world.Say("swoop", hero.Eye, _dash, 1, "hero"); }
        _drift = Exact.Lerp(_drift, Scale(way, pace), hold); var go = _drift + Scale(_dash, _swoop > 0 ? pace * 2 * (_swoop / 24f) : 0) + _knock; _knock = Scale(_knock, .93f); var at = keep(hero.Eye - O + Scale(go, World.Dt)) + O; hero.Speed = Length(at - hero.Eye) / World.Dt; hero.Grounded = false; hero.Eye = at; hero.Feet = at - new Vector3(0, Tall, 0);
        _lean += (x * .10f - _lean) * .07f; hero.Roll = _lean; if (hero.Speed > 1 && ++_stride % 50 == 0) world.Say("glide", hero.Feet, Vector3.UnitY, .5f, "hero");
    }
    /// <summary>Glide over ground that has no solids. <paramref name="keep"/> holds the feet on it, measured from the origin.</summary>
    protected void Glide(World world, in PlayerCommand command, float pace, Func<Vector3, Vector3> keep)
    {
        var hero = world.Hero; var (s, c) = SinCos(hero.Yaw); float x = (float)command.MoveX, y = (float)command.MoveY, long_ = MathF.Max(1, MathF.Sqrt(x * x + y * y)); x /= long_; y /= long_; var way = new Vector3(s * y + c * x, 0, -c * y + s * x); if (_cool > 0) _cool--; if (_swoop > 0) _swoop--;
        if ((command.Pressed & (PlayerButtons.Jump | PlayerButtons.Sprint)) != 0 && _cool == 0 && !Calls) { _dash = Length(way) > .2f ? Scale(way, 1 / Length(way)) : new(s, 0, -c); (_swoop, _cool) = (20, 80); world.Say("swoop", hero.Feet, _dash, 1, "hero"); }
        _drift = Exact.Lerp(_drift, Scale(way, pace), .16f); var go = _drift + Scale(_dash, _swoop > 0 ? pace * 1.8f * (_swoop / 20f) : 0) + _knock; _knock = Scale(_knock, .9f); var was = hero.Feet; hero.Feet = keep(hero.Feet - O + Scale(go, World.Dt)) + O; hero.Speed = Length(hero.Feet - was) / World.Dt; hero.Grounded = true;
        _lean += (x * .025f - _lean) * .12f; hero.Roll = _lean; _eye += (Tall - (_swoop > 0 ? .4f : 0) - _eye) * .15f; hero.Eye = hero.Feet + new Vector3(0, _eye + SinCos(Clock * .045).Sin * .035f, 0); if (hero.Speed > 1 && ++_stride % 34 == 0) world.Say("glide", hero.Feet, Vector3.UnitY, .5f, "hero");
    }
    /// <summary>Put the player into open water or air, where there is no floor.</summary>
    protected void Hang(World world, Vector3 eye, double yaw, double pitch = 0) { var hero = world.Hero; hero.Place(world, O + eye, yaw); hero.Pitch = pitch; hero.Eye = O + eye; hero.Feet = hero.Eye - new Vector3(0, Tall, 0); }
    private void Weapon(World world, in PlayerCommand command)
    {
        Calls = (command.Held & PlayerButtons.Aim) != 0; if (Calls && Clock % 45 == 0) world.Say("call", world.Hero.Eye, world.Hero.Forward, 1, "hero"); if (!Armed) return;
        if (_wait > 0) _wait--; else if (Fills) Charge = MathF.Min(5, Charge + World.Dt * 1.5f); if ((command.Pressed & PlayerButtons.Fire) == 0 || _wait > 12) return;
        if (Charge < 1) { world.Say("empty", world.Hero.Eye, who: "hero", what: "disturber"); return; }
        Charge -= 1; _wait = 28; var from = world.Hero.Eye; world.Say("disturb", from, world.Hero.Forward, 1, "hero"); Rays.Add((from + Scale(world.Hero.Forward, .8f) - new Vector3(0, .3f, 0), Disturb(world, from, world.Hero.Forward), Clock));
    }
    protected bool Ready => _wait <= 12 && Charge >= 1;
    protected bool Swoops => _cool == 0;

    public override CameraPose Eyes(World world) { var hero = world.Hero; return new(hero.Eye, hero.Eye + hero.Forward, 1.42f, hero.Roll + (Down >= 0 ? Down * .012f : 0)); }
    public override PlayerCommand Guide(World world) => Down >= 0 ? default : Think(world);

    /// <summary>The buttons that walk toward a point while the eyes look somewhere else.</summary>
    protected static PlayerCommand Steer(World world, Vector3 look, Vector3 way, float pace = 1)
    {
        var command = Walk.Toward(world, look); way.Y = 0; float far = Length(way); if (far < .15f) return command; way = Scale(way, pace / far); var (s, c) = SinCos(world.Hero.Yaw); return command with { MoveY = Math.Round(way.X * s - way.Z * c, 3), MoveX = Math.Round(way.X * c + way.Z * s, 3) };
    }
    /// <summary>The same in water and air. One goes where the eyes look there, so what is above or below costs a stroke with the eyes elsewhere.</summary>
    protected PlayerCommand Fly(World world, Vector3 look, Vector3 way)
    {
        float far = Length(way); if (far < .4f) return Walk.Toward(world, O + look); var ahead = world.Hero.Forward; var (s, c) = SinCos(world.Hero.Yaw); var right = new Vector3(c, 0, s); way = Scale(way, 1 / far); if (MathF.Abs(way.Y) > .45f) return Walk.Toward(world, world.Hero.Eye + Scale(way, 10)) with { MoveY = Dot(way, ahead) > .9f ? 1 : .2 };
        return Walk.Toward(world, O + look) with { MoveY = Math.Round(Dot(way, ahead with { Y = 0 }), 3), MoveX = Math.Round(Dot(way, right), 3) };
    }
    /// <summary>How far along a ray a ball is hit, or a negative number.</summary>
    protected static float Meets(Vector3 from, Vector3 way, Vector3 at, float radius) { var to = at - from; float along = Dot(to, way), miss = Dot(to, to) - along * along; return along < 0 || miss > radius * radius ? -1 : MathF.Max(0, along - MathF.Sqrt(radius * radius - miss)); }

    // ---- Plain shapes, until the histories have their look

    protected static readonly Mesh Ball = Sphere(14, 9);
    protected static readonly Mesh Block = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, 0, .75f) };
    protected static readonly Mesh Glow = new(Ball.Vertices, Ball.Indices) { Material = new PbrMaterial(Vector4.One, 0, .4f, new(1.6f, 2.6f, 1.2f)) };
    protected static readonly Mesh Ghost = new(Ball.Vertices, Ball.Indices) { Material = new PbrMaterial(Vector4.One, 0, .3f, new(.10f, .05f, .16f)) };
    protected static readonly Mesh Beam = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, 0, .4f, new(1.2f, 2.2f, 2.6f)) };
    private static Mesh Sphere(int around, int up)
    {
        var points = new List<Vertex>(); var faces = new List<uint>();
        for (int j = 0; j <= up; j++) for (int i = 0; i <= around; i++) { var (s, c) = SinCos(Math.Tau * i / around); var (t, d) = SinCos(Math.PI * j / up); var n = new Vector3(c * t, d, s * t); points.Add(new(n * .5f, n, Vector4.One, new((float)i / around, (float)j / up))); }
        for (int j = 0; j < up; j++) for (int i = 0; i < around; i++) { uint a = (uint)(j * (around + 1) + i), b = a + (uint)around + 1; faces.AddRange([a, a + 1, b, b, a + 1, b + 1]); }
        return new([.. points], [.. faces]) { Material = new PbrMaterial(Vector4.One, 0, .35f) };
    }
    protected static Matrix4x4 Set(Vector3 at, Vector3 size, float yaw = 0) => Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(-yaw) * Matrix4x4.CreateTranslation(at);
    protected static Matrix4x4 Rod(Vector3 a, Vector3 b, float thick)
    {
        var z = Vector3.Normalize(b - a); var x = Vector3.Normalize(Vector3.Cross(MathF.Abs(z.Y) > .95f ? Vector3.UnitX : Vector3.UnitY, z)); var y = Vector3.Cross(z, x); float far = (b - a).Length(); var m = (a + b) / 2;
        return new(x.X * thick, x.Y * thick, x.Z * thick, 0, y.X * thick, y.Y * thick, y.Z * thick, 0, z.X * far, z.Y * far, z.Z * far, 0, m.X, m.Y, m.Z, 1);
    }
    /// <summary>A plain Old One: five ridges, five arms, a star for a head.</summary>
    protected static void Kin(List<Instance> parts, List<Instance> eyes, Vector3 feet, float yaw, float time, bool head = true, int points = 5, bool lies = false)
    {
        var skin = new Vector4(.33f, .37f, .35f, 1); var frame = (lies ? Matrix4x4.CreateRotationX(1.45f) * Matrix4x4.CreateTranslation(0, .4f, 0) : Matrix4x4.Identity) * Matrix4x4.CreateRotationY(-yaw) * Matrix4x4.CreateTranslation(feet);
        for (int i = 0; i < 5; i++) { var (s, c) = SinCos(i * Math.Tau / 5); parts.Add(new(Set(new(s * .16f, 1.05f, c * .16f), new(.34f, 1.5f, .34f)) * frame, skin)); var hand = new Vector3(s * 1.05f, 1.05f + .25f * SinCos(time * .03 + i * 1.7).Sin, c * 1.05f); parts.Add(new(Rod(new(s * .3f, 1.15f, c * .3f), hand, .09f) * frame, skin)); parts.Add(new(Rod(new(s * .1f, .35f, c * .1f), new(s * .55f, .03f, c * .55f), .16f) * frame, skin)); }
        if (head) for (int i = 0; i < points; i++) { var (s, c) = SinCos(i * Math.Tau / points + .3); var tip = new Vector3(s * .42f, 2.12f, c * .42f); parts.Add(new(Rod(new(0, 2, 0), tip, .15f) * frame, skin)); eyes.Add(new(Set(tip, new(.13f)) * frame, new(1, .12f, .08f, 1))); }
    }
}

/// <summary>The places of the four histories. They lie far below the halls, where nobody sees them.</summary>
/// <param name="walls">The large walls in the halls that tell a history: which one, the lower left corner, and the yaw of whoever looks at it.</param>
internal sealed class Memory(params (string History, Vector3 Low, float Yaw)[] walls) : Place
{
    public static readonly Vector3 Rebellion = new(1200, -200, 0), Coming = new(2400, -200, 0), Wars = new(3600, -200, 0), Cold = new(4800, -200, 0);
    private Batch[]? _walls;
    public override void Lay(World world, Level level) => MantisProject.Rebellion.Lay(level, Rebellion);
    public override void Tick(World world)
    {
        // MAD_HISTORY=coming:2 begins at a stage, and MAD_HISTORY=coming:wall stands before the wall and goes in through it.
        if (Studio.History is not { } which || world.Tick != 2 || world.Role is not Walk) return;
        string name = which.Split(':')[0]; if (which.EndsWith(":wall") && walls.FirstOrDefault(w => w.History == name) is { History: not null } wall) { var (s, c) = SinCos(wall.Yaw); var middle = wall.Low + new Vector3(c * 2.74f, 1.4f, s * 2.74f); world.Hero.Place(world, middle + new Vector3(-s * 2.5f, -1.4f, c * 2.5f), wall.Yaw + .12); world.Be(new Remember(name, middle)); return; }
        world.Be(new Remember(name)); }
    public override void Draw(Scene scene, World world, in Sight sight) { _walls ??= [.. walls.SelectMany(w => Relief.Wall(w.History, w.Low, w.Yaw))]; foreach (var wall in _walls) scene.Batches.Add(wall); }
}
