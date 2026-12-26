using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// What is left where the dogs were: the long chain that held them, drawn out through the gap in the ring until it was taut, with a torn collar at the end of
/// each short one. They did not run away from what came. Only shown once the ring has burst.
/// </summary>
internal sealed class Kennel : Place
{
    private readonly Standing _standing = new(); private bool _made, _pressed; private Level _level = null!; private readonly List<(Vector3 At, float Turn)> _collars = [];
    private static readonly Vector3 Gap = Plan.Corral + new Vector3(-6.4f, 0, -2.9f), Out = Vector3.Normalize(new Vector3(-6.4f, 0, -2.9f)), Across = new(-Out.Z, 0, Out.X);

    public override void Lay(World world, Level level)
    {
        _level = level; _pressed = false; _collars.Clear(); (float Out, float Across)[] lie = [(1.5f, -.9f), (2.3f, .35f), (1.9f, 1.3f), (3.3f, -.35f), (2.9f, .95f)];
        foreach (var (o, a) in lie) { var at = Gap + Out * o + Across * a; at = level.On(at.X, at.Z); _collars.Add((at, Maker.Hash(_collars.Count, 8) * 6)); level.Made(level.Rigid.Add(RigidMotion.Kinematic, [RigidShape.Box(new(.20f, .01f, .20f))], at + new Vector3(0, .01f, 0), null, friction: .8f), Stuff.Snow); }
    }
    public override void Tick(World world)
    {
        // A dark trail leads away from the gap, and paws beside it, all one way.
        if (_pressed || !CampGround.Of(world).Burst || world.Hero.Flat(_level.On(Gap.X, Gap.Z)) > 42) return; _pressed = true;
        // One bled where the ring burst. Two were pulled along, and the second was lifted, let go and lifted again.
        float old = world.Chapter.Number == 6 ? .50f : .12f; Vector2 P(float o, float a) { var at = Gap + Out * o + Across * a; return new(at.X, at.Z); } var press = _level.Pressed; void Wet(Vector2 a, Vector2 b, float wide, float deep, int k, Press.Kind kind = Press.Kind.Drag) => press.Add(new(a, b, wide, deep, kind, Maker.Hash(k, 9), -1, old));
        float First(float o) => .22f * Sin(o * .9f) - .05f * o; float Second(float o) => 1.05f - .16f * o + .14f * Sin(o * 1.7f);
        for (int i = 0; i < 24; i++) { float o = .3f + i * .45f, thin = 1 - i / 30f; press.Add(new(P(o, First(o)), P(o + .45f, First(o + .45f)), .15f, .20f, Press.Kind.Body, i * .31f)); }
        Wet(P(.15f, First(.15f)), P(.42f, First(.42f) + .05f), .21f, 1, 1); Wet(P(.3f, .24f), P(.5f, .30f), .10f, .9f, 2);
        for (int i = 0; i < 24; i++) { float o = .3f + i * .45f, much = 1 - i / 27f; Wet(P(o, First(o)), P(o + .47f, First(o + .47f)), .045f + .085f * much * (.6f + .5f * Maker.Hash(i, 4)), .45f + .5f * much * (.6f + .5f * Maker.Hash(i, 6)), 10 + i); }
        foreach (var (from, to) in ((float, float)[])[(1.6f, 2.7f), (3.6f, 4.3f), (5.6f, 6.9f)]) for (float o = from; o < to; o += .4f) Wet(P(o, Second(o)), P(o + .4f, Second(o + .4f)), .055f, .74f - .04f * o, (int)(o * 100));
        // Drops beside both, and one throw of them to the side, wider apart the farther they flew.
        for (int i = 0; i < 90; i++) { float o = 9 * Maker.Hash(i, 1) * Maker.Hash(i, 2), a = (Maker.Hash(i, 3) - .5f) * 1.3f * (.35f + Maker.Hash(i, 4)); var at = P(o, (i % 4 == 0 ? Second(o) : First(o)) + a); Wet(at, at, .004f + .014f * Maker.Hash(i, 5) * Maker.Hash(i, 6), 1, 200 + i, Press.Kind.Drop); }
        for (int i = 0; i < 17; i++) { float far = .25f + .010f * i * i; var at = P(.4f + far * .55f, .2f + far * .83f + .05f * (Maker.Hash(i, 7) - .5f)); Wet(at, at, .016f - .0006f * i, 1, 400 + i, Press.Kind.Drop); }
        for (int i = 0; i < 44; i++) Mark(-.4f + 9 * Maker.Hash(i, 1), 2.6f * (Maker.Hash(i, 2) - .5f) * (1 + Maker.Hash(i, 1)), "print", "paw", Out + Across * (Maker.Hash(i, 3) - .5f) * .7f);
        void Mark(float o, float a, string name, string what, Vector3 way, float much = 1) { var at = Gap + Out * o + Across * a; world.Say(name, _level.On(at.X, at.Z), Vector3.Normalize(way), much, "dogs", what); }
    }
    /// <summary>The lamp of whoever looked after the dogs. It still burns on the snow in chapter 4, and nobody holds it.</summary>
    public bool Lamp { get; set; }
    public Vector3 Lies { get { var at = Gap + Out * 1.35f + Across * -.35f; return _level.On(at.X, at.Z) + new Vector3(0, .42f, 0); } }
    public static Kennel Of(World world) => world.Level.Places.OfType<Kennel>().First();
    private void Make()
    {
        _made = true; var m = new Maker(); var iron = Maker.Tone(0x4a4644); var hide = Maker.Tone(0x4a2f1e); var brass = Maker.Tone(0xa8823c); var link = Solid.Torus(.017f, .0042f, 12, 6); Vector3 On(float o, float a, float y) { var at = Gap + Out * o + Across * a; return _level.On(at.X, at.Z) + new Vector3(0, y, 0); }
        // The stake in the middle of the ring has been pulled over by what hung on it.
        var foot = On(-4.6f, .2f, -.2f); var head = On(-4.15f, .2f, .62f); m.Beam(Finish.Iron, foot, head, .035f, .035f, iron); var end = On(1.6f, .1f, .12f); Chain([head - new Vector3(0, .06f, 0), On(-2.6f, .24f, .42f), On(-.6f, .1f, .47f), On(.35f, .06f, .36f), end], 1);
        foreach (var (k, (at, turn)) in _collars.Index())
        {
            // An open strap that still keeps the round of a neck, with its buckle, a plate for the name, and torn stitches at the end.
            var there = Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at + new Vector3(0, .032f, 0)); float open = 5.1f + .5f * Maker.Hash(k, 1); Vector3 Round(float t) { float a = t * open, r = .078f + .020f * t * t + .008f * Sin(a * 2 + k); return new(Sin(a) * r, .006f * Sin(a * 3 + k), Cos(a) * r); }
            var strap = new Maker(); strap.Sheet(Finish.Leather, (u, v) => { float around = v * 4; var p = Round(u); var way = Vector3.Normalize(p with { Y = 0 }); float thin = u > .94f ? 1 - (u - .94f) * 9 : 1; var (y, r) = around switch { < 1 => (-.5f + around, .5f), < 2 => (.5f, .5f - (around - 1)), < 3 => (.5f - (around - 2), -.5f), _ => (-.5f, -.5f + (around - 3)) }; return p + new Vector3(0, y * .028f * thin + .016f, 0) + way * r * .0048f; }, new(.42f, .07f), 60, 16, hide);
            var buckle = Round(.02f); foreach (float y in (float[])[.001f, .031f]) strap.Beam(Finish.Brass, buckle + new Vector3(-.014f, y, .004f), buckle + new Vector3(.016f, y, .004f), .004f, .004f, brass); foreach (float x in (float[])[-.014f, .016f]) strap.Beam(Finish.Brass, buckle + new Vector3(x, .001f, .004f), buckle + new Vector3(x, .031f, .004f), .004f, .004f, brass);
            var plate = Round(.45f); var face = Vector3.Normalize(plate with { Y = 0 }); strap.Add(Finish.Brass, Solid.RoundedBox(new(.046f, .015f, .0015f), .0006f, 1), Matrix4x4.CreateRotationY(Atan2(face.X, face.Z)) * Matrix4x4.CreateTranslation(plate + face * .0036f + new Vector3(0, .016f, 0)), brass); strap.Add(Finish.Iron, Solid.Torus(.013f, .003f, 16, 8), Matrix4x4.CreateRotationZ(1.2f) * Matrix4x4.CreateTranslation(Round(.75f) * 1.16f + new Vector3(0, .012f, 0)), iron);
            m.Join(strap, there); var ring = Vector3.Transform(Round(.75f) * 1.24f + new Vector3(0, .01f, 0), there); var from = Vector3.Lerp(On(.9f, .08f, .22f), end, k / 4f); Chain([from, Vector3.Lerp(from, ring, .5f) + new Vector3(0, .02f, 0) + Across * (.12f * Sin(k * 2.3f)), ring], .72f);
        }
        _standing.Add("kennel", m, true);
        void Chain(Vector3[] through, float size)
        {
            var curve = Curve.Through(through); Vector3 P(float t) => curve.At(t).Position; float far = 0; for (int i = 1; i < 60; i++) far += Vector3.Distance(P((i - 1) / 59f), P(i / 59f)); int n = (int)(far / (.043f * size));
            for (int i = 0; i < n; i++) { var a = P(i / (float)n); var b = P((i + 1f) / n); var way = Vector3.Normalize(b - a); var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, way)); var up = Vector3.Cross(way, side); if (i % 2 == 1) (side, up) = (up, -side); m.Add(Finish.Iron, link, Matrix4x4.CreateScale(size * 1.75f, size, size) * new Matrix4x4(way.X, way.Y, way.Z, 0, up.X, up.Y, up.Z, 0, side.X, side.Y, side.Z, 0, (a.X + b.X) / 2, (a.Y + b.Y) / 2, (a.Z + b.Z) / 2, 1), iron); }
        }
    }
    public override IEnumerable<float> Load(World world) { Make(); yield return 1; }
    public override void Draw(Scene scene, World world, in Sight sight) { if (!CampGround.Of(world).Burst || Vector3.DistanceSquared(sight.Eye, _level.On(Gap.X, Gap.Z)) > 60 * 60) return; if (!_made) Make(); _standing.AppendTo(scene);
        if (!Lamp) return; float beat = 1 + .10f * Sin(sight.Seconds * 13) + .08f * Sin(sight.Seconds * 29); var lies = Lies; Lantern.Draw(scene, lies, beat, .8f, new(.10f, .05f), 0, false); sight.Lights.Add(LocalLight.Point(Lantern.Mantle(lies), new Vector3(1, .60f, .27f) * (13 * beat), 11, shadows: true)); }
}
