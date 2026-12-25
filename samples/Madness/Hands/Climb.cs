using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>Up a wall of ice with two axes. Look where the ice is blue, strike with one hand, and then with the other. White ice breaks out.</summary>
internal sealed class Climb(IceWall wall) : Role
{
    /// <summary>One axe: where it bites, in metres to the right of the middle and above the foot, how well, and where its swing is.</summary>
    internal struct Axe { public Vector2 At, To; public float Good; public bool Bites; public int Swing; }
    private const int Blow = 16; private const float Arm = 1.05f;
    /// <summary>The left one and the right one.</summary>
    public readonly Axe[] Axes = new Axe[2];
    public IceWall Wall { get; } = wall;
    private readonly int[] _struck = new int[2]; private int _loose = -1, _plate; private Vector2 _body, _was; private float _sink; private int _age, _top, _last, _next = 1; private double _face; private Vector3 _start;

    public override void Begin(World world)
    {
        var hero = world.Hero; if (world.Level.Handle(Wall.Id) is { } handle) handle.Used = false; var off = hero.Feet - Wall.Foot; float u = Math.Clamp(Dot(off, Wall.Side), -Wall.Wide / 2 + .3f, Wall.Wide / 2 - .3f), v = MathF.Max(0, Dot(off, Wall.Up)); _body = _was = new(u, v + 1.35f); _start = hero.Eye; _face = Math.Atan2(-Wall.Out.X, Wall.Out.Z);
        for (int i = 0; i < 2; i++) Axes[i] = new() { At = new(u + (i * 2 - 1) * .24f, v + 1.75f), Good = 1, Bites = true, Swing = 0 }; foreach (var axe in Axes) Wall.Bites.Add(new(axe.At, .055f, world.Tick)); (hero.Pace, hero.Speed, hero.Crouched, hero.Slides, hero.Grounded) = (default, 0, false, false, false); world.Say("bite", Wall.Point(u, v + 1.75f), Wall.Out, 1, "hero", "ice");
    }

    /// <summary>Where the eyes meet the ice, as metres on the wall, and whether an arm reaches it.</summary>
    public (Vector2 At, bool Near) Aim(World world)
    {
        var hero = world.Hero; var ahead = hero.Forward; float into = -Dot(ahead, Wall.Out); var on = hero.Eye - Wall.Foot; float gap = Dot(on, Wall.Out) - Dot(on, Wall.Up) * Dot(Wall.Up, Wall.Out); var to = into < .05f ? hero.Eye + Scale(ahead, 2) : hero.Eye + Scale(ahead, MathF.Max(.1f, gap) / into);
        var p = to - Wall.Foot; var at = new Vector2(Dot(p, Wall.Side), Dot(p, Wall.Up)); var arm = at - _body; float far = MathF.Sqrt(arm.X * arm.X + arm.Y * arm.Y); bool near = far <= Arm; if (!near) at = _body + arm * (Arm / far); at.X = Math.Clamp(at.X, -Wall.Wide / 2 + .1f, Wall.Wide / 2 - .1f); at.Y = MathF.Min(at.Y, Wall.Tall - .05f); return (at, near);
    }

    public override void Tick(World world, in PlayerCommand command)
    {
        Turn(world, command, middle: (float)_face, reach: 1.5f); _age++; _was = _body; var hero = world.Hero; var needs = world.Needs;
        if (_top > 0) { if (_top < 30) Hands(world); Over(world); return; }
        for (int i = 0; i < 2; i++)
        {
            ref var axe = ref Axes[i]; if (axe.Swing > 0 && --axe.Swing == 0) Land(world, ref axe, i);
            var button = i == 0 ? PlayerButtons.Aim : PlayerButtons.Fire; if ((command.Pressed & button) != 0 && axe.Swing == 0 && Axes[1 - i].Swing == 0 && _age > 12) { axe.To = Aim(world).At; axe.Bites = false; axe.Swing = Blow; needs.Breath = MathF.Max(0, needs.Breath - .055f); world.Say("swing", hero.Eye, Scale(Wall.Out, -1), .8f, "hero", "axe"); }
            // Bad ice gives way slowly, and an axe under full weight sooner.
            if (axe.Bites) { bool lone = !Axes[1 - i].Bites; axe.Good -= (lone ? .16f : .045f) * (1.15f - .6f * axe.Good) * World.Dt * (needs.Breath < .05f ? 3 : 1); if (axe.Good < .25f && _age % 20 == 0) world.Say("creak", Wall.Point(axe.At.X, axe.At.Y), Wall.Out, 1 - axe.Good, "hero", "ice"); if (axe.Good <= 0) { axe.Bites = false; Slip(world, axe.At); } }
        }
        // The plate gives a warning: a crack runs around the axe, and a moment later the whole of it comes out.
        if (_loose >= 0 && --_plate <= 0) { ref var axe = ref Axes[_loose]; var from = axe.At; _loose = -1; Wall.Gone.Add((from, .40f)); Wall.Bites.Add(new(from, .30f, world.Tick)); axe.Bites = false; axe.Good = 0; _sink = .62f; world.Say("crack", Wall.Point(from.X, from.Y), Wall.Out, 1.4f, "hero", "ice"); world.Say("smash", Wall.Point(from.X, from.Y), Wall.Out, 1.6f, "hero", "ice"); hero.Stumble(.8f, 1.2f); hero.Feel.Push(new(0, -.08f, .03f), new(-.12f, 0, _next == 0 ? .10f : -.10f)); needs.Breath = MathF.Max(.1f, needs.Breath - .15f); }
        bool left = Axes[0].Bites, right = Axes[1].Bites; if (!left && !right && Axes[0].Swing == 0 && Axes[1].Swing == 0) { Fall(world); return; }
        if ((command.Pressed & (PlayerButtons.Crouch | PlayerButtons.Jump)) != 0 && _age > 20) { Fall(world); return; }
        // The body hangs under what holds it, and pulls itself up when both hold.
        var hang = left && right ? (Axes[0].At + Axes[1].At) / 2 - new Vector2(0, .22f) : left ? Axes[0].At + new Vector2(.12f, -.42f) : right ? Axes[1].At + new Vector2(-.12f, -.42f) : _body; hang.Y -= _sink; _sink *= .9f; var pull = hang - _body; float speed = left && right ? .05f : .03f; _body += pull * speed;
        if (needs.Breath < .5f && left && right && Axes[0].Swing + Axes[1].Swing == 0) needs.Breath = MathF.Min(.5f, needs.Breath + World.Dt * .02f);
        Stand(world, MathF.Min(1, _age / 24f)); Hands(world);
        if (left && right && MathF.Min(Axes[0].At.Y, Axes[1].At.Y) > Wall.Tall - .42f) { _top = 1; _start = hero.Eye; world.Say("mantle", hero.Eye, default, 1, "hero"); }
    }
    private void Stand(World world, float t)
    {
        var hero = world.Hero; var eye = Wall.Point(_body.X, _body.Y + .28f) + Scale(Wall.Out, .52f); t = t * t * (3 - 2 * t); hero.Eye = Lerp(_start, eye, t); hero.Feet = hero.Eye - new Vector3(0, Hero.EyeHeight, 0); float lean = (Axes[1].Bites ? 0 : 1) - (Axes[0].Bites ? 0 : 1); hero.Roll += (lean * .05f - hero.Roll) * .06f;
    }
    private void Land(World world, ref Axe axe, int hand)
    {
        float rot = Math.Clamp(Wall.Bad(axe.To.X, axe.To.Y), 0, 1); var at = Wall.Point(axe.To.X, axe.To.Y); axe.At = axe.To; world.Hero.Feel.Push(new(0, .01f, -.02f), new(.03f, hand == 0 ? .03f : -.03f, 0)); bool hurried = _age - _last < 34; _last = _age;
        Wall.Bites.Add(new(axe.To, rot > .5f ? .16f : .055f + .03f * rot, world.Tick)); if (rot > .5f) { world.Say("smash", at, Wall.Out, rot, "hero", "ice"); axe.Bites = false; axe.Good = 0; _next = hand; return; }
        _struck[hand]++; if (axe.At.Y > Wall.Plate && Axes[1 - hand].Bites && Axes[1 - hand].Good > .4f) { Wall.Plate = float.PositiveInfinity; (_loose, _plate) = (hand, 34); world.Say("creak", at, Wall.Out, 1, "hero", "ice"); }
        axe.Bites = true; axe.Good = 1 - rot - (hurried ? .25f : 0); _next = 1 - hand; world.Say("bite", at, Wall.Out, axe.Good, "hero", "ice"); world.Hero.Noise = MathF.Max(world.Hero.Noise, 14);
    }
    private void Slip(World world, Vector2 at) { _sink = .25f; Wall.Bites.Add(new(at, .13f, world.Tick)); world.Say("smash", Wall.Point(at.X, at.Y), Wall.Out, 1, "hero", "ice"); world.Hero.Stumble(.4f, .8f); }
    private void Fall(World world)
    {
        var hero = world.Hero; hero.Roll = 0; var feet = hero.Eye - new Vector3(0, Hero.EyeHeight, 0); world.Say("release", hero.Eye, default, 1, "hero", "ice"); hero.Launch(world, feet, Scale(Wall.Out, .7f)); world.Be(new Walk());
    }
    private void Over(World world)
    {
        var hero = world.Hero; float t = ++_top / 54f, up = MathF.Min(1, t * 1.6f), on = Math.Clamp(t * 1.8f - .8f, 0, 1); up = up * up * (3 - 2 * up); on = on * on * (3 - 2 * on); var end = Wall.Over + new Vector3(0, Hero.EyeHeight, 0); hero.Eye = new(_start.X + (end.X - _start.X) * on, _start.Y + (end.Y - _start.Y) * up, _start.Z + (end.Z - _start.Z) * on); hero.Feet = hero.Eye - new Vector3(0, Hero.EyeHeight, 0); hero.Roll *= .9f;
        if (t < 1) return; if (world.Level.Handle(Wall.Id) is { } handle) handle.Used = true; hero.Feet = Wall.Over; hero.Launch(world, Wall.Over + new Vector3(0, .02f, 0), default); world.Be(new Walk());
    }
    public override void End(World world) => world.Hero.Roll = 0;

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        world.Hero.Limbs.Draw(scene, world, sight); if (_top <= 30) for (int i = 0; i < 2; i++) { var (head, grip) = Shaft(i, sight.Blend); var up = Vector3.Normalize(head - grip); IceAxe.Draw(scene, IceAxe.Pose(head + Wall.Out * .13f - up * .40f, up, -Wall.Out), .3f); }
    }
    // Where an axe is: its head and the end of its shaft.
    private (Vector3 Head, Vector3 Grip) Shaft(int i, float blend)
    {
        var axe = Axes[i]; float t = axe.Swing > 0 ? 1 - (axe.Swing - blend) / Blow : 1, back = axe.Swing > 0 ? MathF.Sin(MathF.Min(1, t) * MathF.PI) * .3f : 0; var at = axe.Swing > 0 ? Vector2.Lerp(axe.At, axe.To, Math.Clamp(t, 0, 1)) : axe.Bites ? axe.At : _body + new Vector2(i == 0 ? -.3f : .3f, .1f); if (!axe.Bites && axe.Swing == 0) back = .12f;
        var head = Wall.Point(at.X, at.Y) + Wall.Out * (.03f + back); return (head, head + Wall.Out * .10f - Wall.Up * .42f);
    }
    private void Hands(World world)
    {
        for (int i = 0; i < 2; i++) { var (head, grip) = Shaft(i, 0); var way = Vector3.Normalize(head - grip); world.Hero.Limbs.GripWorld(world, i == 0, head + Wall.Out * .13f - way * .40f, way, Wall.Side * (i == 0 ? -1 : 1) + Wall.Out * .35f, quick: Axes[i].Swing > 0 ? 6 : 3); }
    }
    public override IEnumerable<(string, string)> Prompts(World world) 
    {
        // Whoever has struck three times with a hand knows it. Somebody who hangs there and does nothing may have forgotten.
        bool idle = _age - _last > 480; if (_top > 0) yield break; if (_struck[0] < 3 || idle) yield return ("aim", "Left axe"); if (_struck[1] < 3 || idle) yield return ("fire", "Right axe");
    }

    // Metres to the upper edge from every spot of a grid, over good ice, with gaps that an arm can bridge.
    private float[,]? _way; private const float Cell = .15f; private int Column(float u) => Math.Clamp((int)((u + Wall.Wide / 2) / Cell), 0, _way!.GetLength(0) - 1); private int Row(float v) => Math.Clamp((int)(v / Cell), 0, _way!.GetLength(1) - 1);
    private float[,] Way()
    {
        int wide = (int)(Wall.Wide / Cell) + 1, tall = (int)(Wall.Tall / Cell) + 1; var far = new float[wide, tall]; var open = new PriorityQueue<(int, int), float>(); for (int x = 0; x < wide; x++) for (int y = 0; y < tall; y++) { far[x, y] = 1000; if (y == tall - 1) { far[x, y] = 0; open.Enqueue((x, y), 0); } }
        while (open.TryDequeue(out var spot, out float so)) { var (x, y) = spot; if (so > far[x, y]) continue; for (int i = -3; i <= 3; i++) for (int k = -3; k <= 1; k++) { int a = x + i, b = y + k; if (a < 0 || b < 0 || a >= wide || b >= tall || Wall.Bad((a + .5f) * Cell - Wall.Wide / 2, (b + .5f) * Cell) > .42f) continue; float to = so + Cell * MathF.Sqrt(i * i + k * k); if (to < far[a, b] - 1e-4f) { far[a, b] = to; open.Enqueue((a, b), to); } } }
        return far;
    }
    public override PlayerCommand Guide(World world)
    {
        if (_top > 0) return default; var pull = Axes[0].Bites && Axes[1].Bites; int hand = !Axes[0].Bites && Axes[0].Swing == 0 ? 0 : !Axes[1].Bites && Axes[1].Swing == 0 ? 1 : Axes[0].At.Y < Axes[1].At.Y ? 0 : 1;
        // The nearest way to the top over ice that holds.
        _way ??= Way();
        Vector2 best = default; float worth = float.MinValue; for (int i = -4; i <= 4; i++) for (int k = 0; k < 7; k++) { var at = _body + new Vector2((hand * 2 - 1) * .2f + i * .1f, .15f + k * .12f); if (MathF.Abs(at.X) > Wall.Wide / 2 - .15f || at.Y > Wall.Tall - .05f || (at - _body).Length() > Arm - .04f) continue; if (Wall.Bad(at.X, at.Y) > .42f) continue; float w = -_way[Column(at.X), Row(at.Y)] - .5f * MathF.Max(0, Wall.Bad(at.X, at.Y) - .1f) - .1f * MathF.Abs(i * .1f); if (w > worth) (best, worth) = (at, w); }
        var command = Walk.Toward(world, Wall.Point(best.X, best.Y)); bool on = (Aim(world).At - best).Length() < .08f, ready = Axes[0].Swing + Axes[1].Swing == 0 && _age - _last > 36 && (!pull || world.Needs.Breath > .2f || MathF.Min(Axes[0].Good, Axes[1].Good) < .35f); return command with { Pressed = on && ready ? hand == 0 ? PlayerButtons.Aim : PlayerButtons.Fire : 0 };
    }
}
