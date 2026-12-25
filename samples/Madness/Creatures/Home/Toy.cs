using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The one thing in the dead city that is as it was: a spinning top of green stone with five wings, on a stool as low as a child of theirs is tall. It has
/// holes in its wings and hums the four notes when it turns. One picks it up, looks at it from all sides, sets it spinning and leaves it there.
/// </summary>
/// <param name="foot">Where the stool stands.</param>
internal sealed class Toy(Vector3 foot) : Place
{
    public static Toy Of(World world) => (Toy)world.Level.Places.First(p => p is Toy);
    private const float High = .92f, Big = 1.7f; private const int Turns = 60 * 9; private Vector3 _foot = foot; private Batch? _stool; private Mesh? _top;
    /// <summary>The middle of the seat.</summary>
    public Vector3 Seat => _foot + new Vector3(0, High, 0);
    private bool _held; private int _spun = -1; private Vector3 _at, _was; private float _turn, _turned, _lean = 1, _leaned = 1, _glow, _glowed;
    /// <summary>It has come to rest again.</summary>
    public bool Rests => _spun >= Turns;

    public override void Lay(World world, Level level) { _foot = level.Floor(_foot, 1.5f, 4); level.Solid([RigidShape.Box(new(.27f, High / 2, .27f))], _foot + new Vector3(0, High / 2, 0), null, Stuff.Stone); Back(); }
    private void Back() { (_held, _spun, _turn, _turned, _lean, _leaned) = (false, -1, 0, 0, 1, 1); _at = _was = Seat; }

    /// <summary>What happens with it, from the first look to the last turn.</summary>
    public IEnumerable<Func<bool>> Play(World world)
    {
        Back(); world.Level.Handles.RemoveAll(h => h.Id is "toy" or "toy-back"); world.Level.Add(new("toy", Seat + new Vector3(0, .12f, 0), "Pick it up", _ => _held = true) { Hold = .6f, Reach = 3.2f, Grip = "take" }); world.Aim("Something small is still here", handle: "toy"); yield return world.Done("toy");
        world.Say("take", Seat, Vector3.UnitY, .5f, "toy", "stone"); if (world.Role is Elder one) one.Cradles = true; world.Rest(); yield return world.After(1.5f); world.Speak(Lines11.Toy with { Then = [] }); yield return world.Hush();
        world.Level.Add(new("toy-back", Seat + new Vector3(0, .15f, 0), "Set it spinning", _ => (_held, _spun) = (false, 0)) { Hold = .8f, Reach = 3.4f, Grip = "take" }); world.Aim("Put it back", handle: "toy-back"); yield return world.Done("toy-back");
        if (world.Role is Elder two) (two.Cradles, two.Sinks) = (false, 1); world.Rest();
        // While it hums, there is only the wind. It says a word, and he knows it when it has been said.
        var music = world.Score; world.Play("", 0); world.Say("top-spins", Seat, Vector3.UnitY, 1, "toy", "stone"); yield return () => Rests; world.Say("knock", Seat, Vector3.UnitY, .25f, "toy", "stone"); if (world.Role is Elder three) three.Sinks = 0;
        yield return world.After(2); world.Speak(Lines11.Toy.Then[0]); yield return world.Hush(); world.Play(music.Theme, music.Press);
    }
    public override void Tick(World world)
    {
        (_was, _turned, _leaned, _glowed) = (_at, _turn, _lean, _glow); _glow += ((_held ? .35f : _spun < 0 || _spun >= Turns ? .14f : 1.1f * (1 - _spun / (float)Turns)) - _glow) * .05f; var hero = world.Hero;
        if (_held) { var before = hero.Eye + Scale(hero.Forward, .98f) - new Vector3(0, .24f, 0); _at = Exact.Lerp(_at, before, .10f); _turn += .012f; _lean += (.45f - _lean) * .05f; return; }
        _at = Exact.Lerp(_at, Seat, .16f); if (_spun < 0 || _spun >= Turns) return; _spun++;
        // It sleeps upright, then it begins to swing, and at last it lies down on one wing.
        float left = 1 - _spun / (float)Turns; _turn += .012f + .46f * MathF.Min(1, left * 1.6f); _lean = left > .38f ? _lean * .93f : MathF.Min(1, _lean + .003f + .007f * (1 - left / .38f));
    }

    private static Mesh Round((float R, float Y, float Edge)[] line, float twist, ShaderMaterial look, int seed)
    {
        const int Around = 90; var points = new List<Vertex>(); var faces = new List<uint>();
        Vector3 At(int j, int i) { var (r, y, edge) = line[Math.Clamp(j, 0, line.Length - 1)]; float a = i * MathF.Tau / Around, off = MathF.Abs(MathF.IEEERemainder(a - y * twist, MathF.Tau / 5)) / (MathF.PI / 5); r *= 1 + edge * (.5f - MathF.Pow(off, .8f)); return new(r * MathF.Sin(a), y, -r * MathF.Cos(a)); }
        for (int j = 0; j < line.Length; j++) for (int i = 0; i <= Around; i++) { var u = At(j, i + 1) - At(j, i - 1); var v = At(j + 1, i) - At(j - 1, i); var n = Vector3.Cross(v, u); n = n.LengthSquared() < 1e-14f ? Vector3.UnitY : Vector3.Normalize(n); points.Add(new(At(j, i), n, Vector4.One, new(i * line.Max(l => l.R) * 6.3f / Around, line[j].Y))); }
        for (int j = 0; j + 1 < line.Length; j++) for (int i = 0; i < Around; i++) { uint a = (uint)(j * (Around + 1) + i), b = a + Around + 1; faces.AddRange([a, b, a + 1, b, b + 1, a + 1]); } return Matter.Dress(new Mesh([.. points], [.. faces]), look, seed);
    }
    // Between two rings of the outline lie three more, so that nothing small has corners.
    private static (float, float, float)[] Fine((float R, float Y, float Edge)[] l) => [.. Enumerable.Range(0, (l.Length - 1) * 4 + 1).Select(k => { int i = Math.Min(k / 4, l.Length - 2); float t = k / 4f - i, u = t * t, w = u * t; (float R, float Y, float Edge) a = l[Math.Max(0, i - 1)], b = l[i], c = l[i + 1], d = l[Math.Min(l.Length - 1, i + 2)]; float S(float a, float b, float c, float d) => .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * u + (3 * b - a - 3 * c + d) * w); return (MathF.Max(.0005f, S(a.R, b.R, c.R, d.R)), S(a.Y, b.Y, c.Y, d.Y), S(a.Edge, b.Edge, c.Edge, d.Edge)); })];
    private static Mesh Top() => Round(Fine([(.001f, 0, 0), (.011f, .012f, 0), (.030f, .045f, .2f), (.075f, .085f, .7f), (.108f, .112f, 1.0f), (.112f, .124f, 1.0f), (.095f, .138f, .9f), (.040f, .150f, .4f), (.017f, .170f, .1f), (.013f, .205f, 0), (.020f, .228f, .3f), (.019f, .240f, .3f), (.001f, .246f, 0)]), 3.2f, Matter.Of("sandstone", new Wear(Dirt: .25f, Edges: .5f, Frost: 0) { Uneven = .3f, Tint = new(.85f, 1.50f, 1.08f, .30f) }, .12f), 9);
    private static Mesh Stool() => Round(Fine([(.27f, -.1f, .10f), (.26f, .03f, .10f), (.20f, .10f, .22f), (.155f, .40f, .28f), (.18f, .74f, .22f), (.29f, .85f, .12f), (.31f, .90f, .12f), (.295f, High, .12f), (.20f, High + .002f, .06f), (.001f, High + .001f, 0)]), .5f, Matter.Of("sandstone", new Wear(Dirt: .6f, Edges: .8f, Frost: .35f) { Uneven = .9f }, .45f), 14);
    public override IEnumerable<float> Load(World world) { _top ??= Top(); yield return .5f; _stool ??= new(Stool(), [new(Matrix4x4.CreateTranslation(_foot), Vector4.One)]) { Id = "toy-stool", StaticTransforms = true }; }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (Vector3.DistanceSquared(sight.Eye, _foot) > 60 * 60) return; foreach (float _ in Load(world)) ; scene.Batches.Add(_stool!.Value);
        // It leans on the edge of a wing, and the point stays where it is.
        float lean = float.Lerp(_leaned, _lean, sight.Blend), turn = float.Lerp(_turned, _turn, sight.Blend); var way = Matrix4x4.CreateScale(Big) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateRotationZ(.80f * lean) * Matrix4x4.CreateRotationY(turn * .13f);
        var all = way * Matrix4x4.CreateTranslation(Vector3.Lerp(_was, _at, sight.Blend)); scene.Batches.Add(new(_top!, [new(all, Vector4.One)]) { Id = "toy" });
        // Five dots in its wings remember the light, and at speed they are a ring.
        float glow = float.Lerp(_glowed, _glow, sight.Blend); if (glow < .02f) return; for (int k = 0; k < 5; k++) { var (s, c) = MathF.SinCos(k * MathF.Tau / 5 + .4f); OwnBody.Stars(scene, Vector3.Transform(new Vector3(.088f * s, .140f, -.088f * c), all), sight, glow * .7f, sight.Seconds + k * 3, .035f); }
        sight.Lights.Add(LocalLight.Point(Vector3.Transform(new Vector3(0, .42f, 0), all), new Vector3(.55f, 1, .70f) * (1.5f * glow), 5) with { Scatter = .3f });
    }
}
