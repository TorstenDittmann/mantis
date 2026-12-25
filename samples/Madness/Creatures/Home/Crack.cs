using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Two slabs that have come down across the second passage and lean on each other. What is left between them is as wide as a hand is long, enough for
/// somebody without bones. Two nights later, when men come this way, the slabs lie in pieces, and all of them on the upper side: something has come up here that had no patience.
/// </summary>
/// <param name="broken">How the men find it.</param>
internal sealed class Crack(bool broken = false) : Place
{
    /// <summary>The middle of the crack on the floor, and how thick the stone is.</summary>
    public static readonly Vector3 Middle = new(0, -5.25f, -34); public const float Thick = 1.0f, Gap = .30f;
    private static readonly Vector3 Slope = new(0, -4.5f / 13.4f, -1);
    /// <summary>A place on the floor of the passage, so many metres behind the crack or, below zero, before it.</summary>
    public static Vector3 Way(float far, float side = 0) => Middle + Scale(Slope, far) + new Vector3(side, 0, 0);
    /// <summary>How close somebody at a place is to being in it, from 0 to 1.</summary>
    public static float Within(Vector3 at) { float t = Math.Clamp((1.9f - MathF.Abs(at.Z - Middle.Z)) / 1.25f, 0, 1); return t * t * (3 - 2 * t); }
    private static ShaderMaterial Look => DeepFinish.Stone(new(.1f, .5f, .5f, 0), .05f, 0, "slate");
    private readonly Rubble _rubble = new(); private Batch? _slabs; private readonly List<Vertex> _points = []; private readonly List<uint> _order = [];

    public override void Lay(World world, Level level)
    {
        if (_rubble.Count == 0)
        {
            // It pushed from below. So everything lies above, the big ones near and the small ones far, and behind it the steps are clean.
            if (broken) for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 9; i++) { float size = 1.2f - .085f * i + .12f * (i * .618f % 1); _rubble.Block(Way(-.5f - i * .62f, s * (1.42f - .16f * (i % 3))) + new Vector3(0, size * .24f, 0), size); }
            float up = broken ? -9f : -2.2f, down = broken ? -.2f : 2.4f; int many = broken ? 90 : 26; _rubble.Scatter(Way(up, -.8f), Way(down, -.8f), -.8f, many, .24f, 611).Scatter(Way(up, .8f), Way(down, .8f), .8f, many, .24f, 612);
        }
        _rubble.Lay(level); if (!broken) for (int s = -1; s <= 1; s += 2) level.Solid([RigidShape.Box(new(.95f, 2.6f, Thick / 2))], Middle + new Vector3(s * (.95f + Gap / 2), 2.2f, 0), null, Stuff.Rock);
    }
    public override IEnumerable<float> Load(World world) { if (broken) yield break; _points.Clear(); _order.Clear(); for (int s = -1; s <= 1; s += 2) for (int part = 0; part < 4; part++) { Slab(s, part); yield return .5f; } }

    private static float Noise(Vector3 p) => Grain.At(p) * 2 - 1;
    /// <summary>Where the edge of the crack runs: it leans, has steps, and both sides once belonged together.</summary>
    private static float Edge(float y) => .10f * (y - 1.6f) / 2.6f + .045f * MathF.Sin(y * 2.7f + .6f) + .030f * MathF.Round(Grain.At(new(3.1f, y * 2.2f, 8)) * 3 - 1.5f);
    // A slab seen from above is a line that comes along its front, bends into the crack, and goes back along its other face.
    private static Vector3 Skin(int side, float u, float y)
    {
        const float Wide = 1.95f, Round = .10f; float half = Thick / 2, x, z; float flat = Wide - Round, bend = Round * MathF.PI / 2, deep = Thick - 2 * Round, all = flat * 2 + bend * 2 + deep, d = u * all; bool back = d > all / 2; if (back) d = all - d;
        if (d < flat) (x, z) = (Wide - d, half); else if (d < flat + bend) { var (s, c) = MathF.SinCos((d - flat) / Round); (x, z) = (Round - Round * s, half - Round + Round * c); } else (x, z) = (0, half - Round - (d - flat - bend)); if (back) z = -z;
        var at = new Vector3(side * (Gap / 2 + x) + Edge(y) * MathF.Max(0, 1 - x / 1.6f), y, z); var way = Vector3.Normalize(new Vector3(-side * MathF.Max(0, 1 - x * 4), 0, x > .12f ? MathF.Sign(z) : z * 1.6f));
        // It broke in shells, with steps between them.
        var own = at + new Vector3(side * 5.3f, 0, 2.2f); float shell = Grain.At(own * 1.5f) * 4, step = MathF.Floor(shell) + Math.Clamp((shell - MathF.Floor(shell)) * 6, 0, 1); float much = x < .3f ? .45f : 1; at += way * (much * (.045f * (step - 2) + .05f * Noise(own * .9f) + .018f * Noise(own * 6) + .007f * Noise(own * 19))); return at + Middle - new Vector3(0, .35f, 0) + new Vector3(0, 0, .16f * (y - 2) / 2 * side * MathF.Min(1, x));
    }
    private void Slab(int side, int part)
    {
        const int Around = 150, Rows = 44; const float High = 5; uint first = (uint)_points.Count; float from = High * part / 4, tall = High / 4;
        for (int j = 0; j <= Rows; j++) for (int i = 0; i <= Around; i++)
        {
            // More points in the crack, where one has it before the eyes.
            float t = i / (float)Around * 2 - 1, u = .5f + .5f * (.45f * t + .55f * t * t * t), y = from + tall * j / Rows; const float E = .004f; var at = Skin(side, u, y); var n = Vector3.Normalize(Vector3.Cross(Skin(side, MathF.Min(1, u + E * .3f), y) - Skin(side, MathF.Max(0, u - E * .3f), y), Skin(side, u, y + E) - Skin(side, u, y - E))) * side; _points.Add(new(at, n, Vector4.One, new(u * 4.9f, y)));
        }
        for (int j = 0; j < Rows; j++) for (int i = 0; i < Around; i++) { uint a = first + (uint)(j * (Around + 1) + i), b = a + 1, c = a + Around + 1, d = c + 1; _order.AddRange(side > 0 ? [a, b, c, b, d, c] : [a, c, b, b, c, d]); }
    }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (Vector3.Distance(sight.Eye, Middle) > 45) return; _rubble.Draw(scene, () => Look); if (broken) return;
        _slabs ??= new(new Mesh([.. _points], [.. _order]) { Shading = Look }, [new(Matrix4x4.Identity, new(.34f, .37f, .37f, 1))]) { Id = "crack", StaticTransforms = true }; scene.Batches.Add(_slabs.Value);
        // What they see by lies along the edges, a line of green on both faces of the stone.
        if (Vector3.Distance(sight.Eye, Middle) < 14) foreach (float z in (ReadOnlySpan<float>)[.40f, -.56f]) foreach (float y in (ReadOnlySpan<float>)[.9f, 2.3f]) sight.Lights.Add(LocalLight.Point(Middle + new Vector3(Edge(y), y, z), new Vector3(.22f, .85f, .55f) * .55f, 1.7f) with { Scatter = 0, Specular = .2f });
    }
}

/// <summary>An Old One that goes through a crack. It pulls in its arms, shuts the eyes that would touch the stone, and pushes. In the middle it is stuck for a moment.</summary>
internal sealed class Folded(Vector3 from, Vector3 to) : Elder
{
    private float _gone, _tight; private int _since;
    /// <summary>It is on the other side.</summary>
    public bool Through { get; private set; }
    public override void Begin(World world) { var hero = world.Hero; hero.Lit = false; hero.Eye = hero.Feet + new Vector3(0, Tall, 0); }
    public override void Tick(World world, in PlayerCommand command)
    {
        if (Through) return; _since++; var hero = world.Hero; float dt = World.Dt, push = Math.Clamp((float)command.MoveY, -.6f, 1); var way = to - from; float all = Length(way), stuck = _gone is > .46f and < .56f ? .30f : 1;
        // It goes in waves, as a worm goes, and not as one walks.
        float wave = .55f + .45f * SinCos(_since * .085).Sin; float step = push * wave * stuck * .95f * dt / all; _gone = Math.Clamp(_gone + step, 0, 1); hero.Speed = MathF.Abs(step) * all / dt;
        var at = from + Scale(way, _gone); _tight += (Crack.Within(at) - _tight) * .08f; Turn(world, command, -.35f, .35f); double ahead = Math.Atan2(way.X, -way.Z), off = Math.IEEERemainder(hero.Yaw - ahead, Math.Tau), most = 1.2 - 1.0 * _tight; hero.Yaw = ahead + Math.Clamp(off, -most, most);
        hero.Roll = .42f * _tight + .03f * _tight * SinCos(_since * .06).Sin; hero.Feet = at; hero.Eye = at + new Vector3((.018f * SinCos(_since * .085).Sin + .05f) * _tight, Tall - .55f * _tight, 0); hero.Pace = default; hero.Grounded = true; Eyelids = 2.4f * _tight; Body.Tick(world, this);
        if (_tight > .15f) { if (_since % 4 == 0) world.Say("squeezes", hero.Eye, way, MathF.Max(0, push) * wave * stuck * _tight, "hero"); } else if (_since % 34 == 0 && push > .1f) world.Say("rush", hero.Eye, way, .3f, "hero");
        if (_gone < 1) return; Through = true; world.Say("squeezed", hero.Eye, way, 1, "hero"); hero.Roll = 0; Eyelids = 0; hero.Place(world, world.Level.Floor(to + new Vector3(0, .4f, 0)), hero.Yaw); world.Be(new Elder());
    }
    public override CameraPose Eyes(World world) { var hero = world.Hero; return new(hero.Eye, hero.Eye + hero.Forward, (1.15f + .22f * _tight) * world.Settings.Field / 1.15f, hero.Roll); }
    public override IEnumerable<(string, string)> Prompts(World world) { if (_since < 60 * 6 && _gone < .3f) yield return ("move", "Push yourself through"); }
    public override PlayerCommand Guide(World world) => Toward(world, to + new Vector3(0, 1.6f, 0)) with { MoveY = 1, MoveX = 0, Pressed = 0, Held = 0 };
}
