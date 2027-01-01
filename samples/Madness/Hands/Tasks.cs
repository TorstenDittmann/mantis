using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Work for two hands at one place. It has a rhythm, a sound and a way to go wrong, and never stops the story: a clumsy player only counts more
/// <see cref="Flaws"/>, which a chapter may read. It gives way to <see cref="Walk"/> when it is done.
/// </summary>
/// <param name="at">What the eyes and hands are on.</param>
internal abstract class Handwork(Vector3 at, string text) : Role
{
    public override bool Stands => true;
    public Vector3 At { get; protected set; } = at;
    public string Text { get; } = text;
    /// <summary>From 0 to 1, how much of it is done.</summary>
    public float Share { get; protected set; }
    /// <summary>How often it went wrong.</summary>
    public int Flaws { get; private set; }
    /// <summary>What happens at the end, besides walking on.</summary>
    public Action<World>? Then { get; init; }
    protected int Age { get; private set; }
    private double _face, _level; private Vector3 _from;
    protected virtual float Reach => 1.1f;

    public override void Begin(World world)
    {
        var hero = world.Hero; var way = At - (Over ?? hero.Eye); _face = Math.Atan2(way.X, -way.Z); _level = Math.Atan2(way.Y, Math.Sqrt(way.X * way.X + way.Z * way.Z)); _from = hero.Eye; (hero.Pace, hero.Speed) = (default, 0); world.Say("begin", At, default, 1, "hero", Name);
    }
    public string Name => GetType().Name.ToLowerInvariant();
    public override void Tick(World world, in PlayerCommand command)
    {
        // The head turns to the work by itself at first, so that nobody has to search for it.
        Turn(world, command, middle: (float)_face, reach: Reach + (Age < 30 ? 2.1f : 0)); if (Age++ < 30) { var hero = world.Hero; double off = _face - hero.Yaw; off -= Math.Round(off / Math.Tau) * Math.Tau; hero.Yaw += off * .16; hero.Pitch += (_level - hero.Pitch) * .16; if (Age == 30) _face = hero.Yaw + off * .84; }
        if (_left == 0) Work(world, command); Arms(world, world.Hero.Limbs); Lean(world); if (Share >= 1 && _left++ == 0) { world.Say("done", At, default, 1, "hero", Name); Then?.Invoke(world); }
        if (_left > 14 && world.Role == this) world.Be(new Walk());
    }
    // The head comes close enough for the arms, and goes back at the end.
    private int _left; private float _near;
    private void Lean(World world)
    {
        if (_left == 0) _near += (1 - _near) * .10f;
        else if (FollowThrough == 0) _near += (0 - _near) * .24f;
        else if (_left > FollowThrough)
        {
            // Finish the blow before standing up. Ease back in the remaining
            // ticks so walking resumes at the same time and eye height.
            float t = (14 - _left) / (float)(14 - FollowThrough);
            _near = t * t * (3 - 2 * t);
        }
        if (Over is { } over) { world.Hero.Eye = Exact.Lerp(_from, over, _near); return; } var way = At - _from; float far = Length(way), go = Math.Clamp(far - Near, 0, Bows); if (go > 0) world.Hero.Eye = _from + Scale(way, go * _near / far);
    }
    protected virtual int FollowThrough => 0;
    /// <summary>Where the eyes are at this work, for one that is looked at from above, or null to go straight toward it.</summary>
    protected virtual Vector3? Over => null;
    /// <summary>How close the eyes come to the work, in metres.</summary>
    protected virtual float Near => 9;
    /// <summary>How far the head goes for that at most.</summary>
    protected virtual float Bows => .75f;
    protected abstract void Work(World world, in PlayerCommand command);
    /// <summary>Where the arms are at this work, after every tick of it.</summary>
    protected virtual void Arms(World world, Limbs limbs) { }
    /// <summary>The arms. Every task adds what they hold.</summary>
    public override void Draw(Scene scene, World world, in Sight sight) => world.Hero.Limbs.Draw(scene, world, sight);
    /// <summary>A place in the space of the eyes, in the world.</summary>
    protected static Vector3 From(Vector3 eye, Vector3 ahead, Vector3 at) { var right = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY)); return eye + right * at.X + Vector3.Cross(right, ahead) * at.Y - ahead * at.Z; }
    protected static void Bar(Scene scene, Mesh mesh, Vector3 a, Vector3 b, float radius) => scene.Batches.Add(new(mesh, [Toys.Piece(a, b, radius)]) { FirstPerson = true, Id = "work" });
    protected static readonly Mesh Wood = Solid.Cylinder(1, 1, 12).With(new PbrMaterial(new(.34f, .22f, .12f, 1), 0, .7f)), Iron = Solid.Cylinder(1, 1, 12).With(new PbrMaterial(new(.4f, .41f, .42f, 1), 1, .4f));
    protected void Flaw(World world, string cue, Vector3 at) { Flaws++; world.Say(cue, at, Vector3.UnitY, 1, "hero", Name); world.Hero.Feel.Push(new(0, -.03f, .03f), new(-.05f, .05f, .05f)); }
    /// <summary>How far the eyes are off a point, in radians.</summary>
    protected static float Off(World world, Vector3 at) { var way = at - world.Hero.Eye; float far = MathF.Max(.05f, Length(way)); return Length(Scale(way, 1 / far) - world.Hero.Forward); }
    /// <summary>The ways to the right and up over something that faces the eyes.</summary>
    protected static (Vector3 Right, Vector3 Up) Frame(Vector3 out_) { var right = new Vector3(out_.Z, 0, -out_.X); right = Scale(right, 1 / MathF.Max(.01f, Length(right))); return (Scale(right, 1), Vector3.Cross(out_, right)); }
    protected static bool Held(in PlayerCommand c, PlayerButtons b) => (c.Held & b) != 0;
    protected static bool Pressed(in PlayerCommand c, PlayerButtons b) => (c.Pressed & b) != 0;
    protected static void Box(Scene scene, Vector3 at, Vector3 size, Vector3 colour, Vector3 out_, bool near = false) => scene.Batches.Add(new(Cube, [new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateWorld(at, -out_, Vector3.UnitY), new(colour, 1))]) { Id = "work", FirstPerson = near });
    protected static readonly Mesh Cube = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, 0, .8f) };
}

/// <summary>A drill that kicks. Fire presses it down. It wanders and must be held on the hole, and it runs hot: ease off before it jams.</summary>
internal sealed class Drill(Vector3 at, float seconds = 12, string text = "Drill") : Handwork(at, text)
{
    /// <summary>From 0 to 1. At 1 it jams.</summary>
    public float Heat { get; private set; }
    public bool Runs { get; private set; }
    public int Jammed { get; private set; }
    /// <summary>Draws the drill: the middle of its bar, the end of its bit, the way of the bar, and how hot it is. Without it, it is plain bars.</summary>
    public Action<Scene, Vector3, Vector3, Vector3, float>? Shape { get; init; }
    private bool _rests;
    protected override void Work(World world, in PlayerCommand command)
    {
        var hero = world.Hero; if (Jammed > 0) { Jammed--; Runs = false; Heat = MathF.Max(0, Heat - World.Dt * .3f); return; }
        Runs = Held(command, PlayerButtons.Fire); if (!Runs) { Heat = MathF.Max(0, Heat - World.Dt * .42f); return; }
        float off = Off(world, At); Heat += World.Dt * (.15f + MathF.Min(.3f, off * 1.2f)); float t = world.Tick / 60f, kick = .010f + .012f * Heat; hero.Yaw += SeededNoise.Gradient(t * 2.1f, 21) * kick + SeededNoise.Gradient(t * 19, 22) * .006f; hero.Pitch += SeededNoise.Gradient(t * 1.7f, 23) * kick * .7f + SeededNoise.Gradient(t * 21, 24) * .005f + .0012f;
        if (off < .20f) Share += World.Dt / seconds * (1.15f - off * 2); if (world.Tick % 4 == 0) world.Say("drill", At, Vector3.UnitY, .5f + .5f * Heat, "hero", off < .2f ? "bites" : "slips"); hero.Noise = MathF.Max(hero.Noise, 40); if (world.Tick % 6 == 0) hero.Feel.Push(new(0, .003f, .003f), new(.004f, 0, .004f));
        if (Heat >= 1 || off > .42f) { Jammed = 80; Flaw(world, "jam", At); }
    }
    // The bit stands on the hole, and both hands lie on the bar at its other end.
    private float Shudder(float tick) => Runs ? MathF.Sin(tick * 2.4f) * .006f : 0;
    private static readonly Vector3 Top = new(0, -.26f, -.50f);
    protected override void Arms(World world, Limbs limbs) { float down = Runs ? .035f : 0; foreach (bool left in (bool[])[true, false]) { float m = left ? -1 : 1; limbs.Grip(left, Top + new Vector3(.125f * m, Shudder(world.Tick) - down, 0), new(-m, 0, 0), new(0, .75f, .65f), quick: 3); } }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        base.Draw(scene, world, sight); var hero = world.Hero; float far = Vector3.Distance(hero.Eye, At); var tip = sight.Eye + sight.Forward * far; var sway = hero.Sway(sight); var top = Vector3.Transform(Top + new Vector3(0, Shudder(sight.Tick) - (Runs ? .035f : 0), 0), sway); var side = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitX, sway)); var way = Vector3.Normalize(tip - top);
        if (Shape != null) { Shape(scene, top, tip, side, Heat); if (Heat > .1f) Bar(scene, Glow, tip - way * .16f, tip, .0130f * Heat); return; }
        Bar(scene, Wood, top - side * .20f, top + side * .20f, .016f); Bar(scene, Hot, top + way * .02f, top + way * .24f, .055f); Bar(scene, Iron, top + way * .24f, top + way * .30f, .030f); Bar(scene, Iron, top + way * .30f, tip, .012f); if (Heat > .1f) Bar(scene, Glow, tip - way * .16f, tip, .0125f * Heat);
    }
    private static readonly Mesh Hot = Solid.Cylinder(1, 1, 16).With(new PbrMaterial(new(.20f, .22f, .21f, 1), .6f, .5f)), Glow = Solid.Cylinder(1, 1, 12).With(new PbrMaterial(new(.6f, .1f, .02f, 1), 0, .6f, new Vector3(4, .7f, .1f)));
    public override IEnumerable<(string, string)> Prompts(World world) => [("fire", Jammed > 0 ? "It jams. Let go" : Heat > .75f ? "Too hot, ease off" : "Press the drill down")];
    public override PlayerCommand Guide(World world) { if (Heat > .8f) _rests = true; else if (Heat < .1f) _rests = false; return Walk.Toward(world, At) with { Held = _rests ? 0 : PlayerButtons.Fire }; }
}

/// <summary>Something lies in the ice. Hold fire to draw back, let go to strike. Hard blows for thick ice, light ones where it is thin, or the blade goes into what lies below.</summary>
/// <param name="facing">The way the ice looks, toward the player.</param>
internal sealed class Chip(Vector3 at, Vector3 facing, float wide = 1.2f, float tall = .8f, string text = "Free it from the ice", int columns = 4, int rows = 3) : Handwork(at, text)
{
    /// <summary>How thick the ice still is, from 3 to 0, by row and column.</summary>
    public int[,] Ice { get; } = new int[rows, columns];
    /// <summary>From 0 to 1, how far the axe is drawn back.</summary>
    public float Drawn { get; private set; }
    /// <summary>Draws one piece of ice that is left: its place, the way it looks, its size, how thick it still is, and a number. Without it they are plain blocks.</summary>
    public Action<Scene, Vector3, Vector3, Vector2, int, int>? Shape { get; init; }
    // Bend the knees in front of the work, so even the lower corners are
    // reachable without straightening the arm beyond its limit.
    protected override Vector3? Over => At + _out * .70f;
    protected override int FollowThrough => 6;
    private int _wait, _all; private float _back; private readonly Vector3 _out = Scale(facing, 1 / Length(facing));
    private (int Row, int Column, int Depth, int Release)? _blow;
    public override void Begin(World world) { base.Begin(world); for (int r = 0; r < rows; r++) for (int c = 0; c < columns; c++) _all += Ice[r, c] = 1 + (r * 7 + c * 5 + (r == rows / 2 ? 1 : 0)) % 3; }
    public Vector3 Cell(int row, int column) { var (right, up) = Frame(_out); return At + Scale(right, ((column + .5f) / columns - .5f) * wide) + Scale(up, ((row + .5f) / rows - .5f) * tall); }
    public (int Row, int Column) Aim(World world) { (int, int) best = (-1, -1); float near = .30f; for (int r = 0; r < rows; r++) for (int c = 0; c < columns; c++) { float off = Off(world, Cell(r, c)); if (off < near) (near, best) = (off, (r, c)); } return best; }
    protected override void Work(World world, in PlayerCommand command)
    {
        if (_wait > 0) { _wait--; return; } if (Held(command, PlayerButtons.Fire)) { Drawn = MathF.Min(1, Drawn + World.Dt / .55f); return; } if (Drawn <= 0) return; float force = Drawn; Drawn = 0; _wait = 12; var (row, column) = Aim(world); world.Hero.Feel.Push(new(0, -.02f, -.05f * force), new(-.10f * force, 0, 0)); world.Hero.Noise = MathF.Max(world.Hero.Noise, 8 + 14 * force);
        // Score on release, but let the steel reach the old surface before it breaks.
        _blow = row < 0 ? null : (row, column, Ice[row, column], Age);
        if (row < 0) { world.Say("chip", At, _out, force, "hero", "miss"); return; } var at = Cell(row, column); int ice = Ice[row, column]; if (ice == 0) { Flaw(world, "gouge", at); return; }
        int takes = force > .7f ? 2 : ice == 3 ? 0 : 1; if (takes > ice) Flaw(world, "gouge", at); Ice[row, column] = Math.Max(0, ice - takes); world.Say("chip", at, _out, force, "hero", takes == 0 ? "rings" : Ice[row, column] == 0 ? "clear" : "ice"); int left = 0; foreach (int n in Ice) left += n; Share = 1 - left / (float)_all;
    }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        for (int r = 0; r < rows; r++) for (int c = 0; c < columns; c++)
        {
            int depth = _blow is { } hit && r == hit.Row && c == hit.Column && Age - hit.Release <= FollowThrough
                ? hit.Depth : Ice[r, c];
            if (depth == 0) continue;
            if (Shape != null) { Shape(scene, Cell(r, c), _out, new(wide / columns, tall / rows), depth, r * columns + c); continue; }
            float thick = depth * .07f;
            Box(scene, Cell(r, c) + _out * (thick / 2), new(wide / columns * .97f, tall / rows * .97f, thick),
                Vector3.Lerp(new(.75f, .86f, .92f), new(.28f, .52f, .68f), (depth - 1) / 2f), _out);
        }
        base.Draw(scene, world, sight);
        // In the right palm, -X runs up the handle and -Z points through the fingers.
        // GripWorld places the centre of the palm 20 mm behind the shaft.
        var hand = world.Hero.Limbs.Hand(world, false, sight);
        IceAxe.Draw(scene, IceAxe.Pose(new(0, -.020f, 0), -Vector3.UnitX, -Vector3.UnitZ) * hand);
    }

    protected override void Arms(World world, Limbs limbs)
    {
        _back += (Drawn - _back) * (Drawn > _back ? .5f : .42f);
        var hero = world.Hero;
        var (row, column) = Aim(world);
        var target = row < 0
            ? hero.Eye + hero.Forward * Vector3.Distance(hero.Eye, At)
            : Cell(row, column) + _out * (Ice[row, column] * .07f);
        if (_blow is { } hit && Age - hit.Release < 12)
        {
            var struck = Cell(hit.Row, hit.Column) + _out * (hit.Depth * .07f);
            float t = MathF.Max(0, (Age - hit.Release - FollowThrough) / (12f - FollowThrough));
            target = Vector3.Lerp(struck, target, t * t * (3 - 2 * t));
        }

        // Swing in a plane just inside the right shoulder. Solve from the steel point
        // back to the fist, so it is the pick that meets the ice, clear of the adze.
        var forward = Vector3.Normalize(target - hero.Eye);
        var (right, up) = Frame(-forward);
        var rise = Vector3.Normalize(up - .58f * right);
        var back = Vector3.Cross(forward, rise);
        float reach = Math.Clamp((Vector3.Distance(target, hero.Eye) - .84f) * 6, 0, 1);
        var shaft = Vector3.Normalize((.55f + .2f * reach) * forward + (.84f - .18f * reach) * rise);
        var contact = target - Vector3.TransformNormal(IceAxe.Point, IceAxe.Pose(default, shaft, forward));
        var lift = From(hero.Eye, hero.Forward, new(.25f, -.13f, -.42f));
        var swing = Vector3.Lerp(shaft, rise - forward * .14f, _back);
        limbs.GripWorld(world, false, Vector3.Lerp(contact, lift, _back), swing, back, quick: 5);
        limbs.Reach(true, new(-.22f, -.24f, -.52f), new(.1f, .75f, -.65f), new(-.15f, .5f, .85f), "flat");
    }
    public override IEnumerable<(string, string)> Prompts(World world) { var (r, c) = Aim(world); yield return ("fire", r >= 0 && Ice[r, c] == 1 ? "Thin here, tap it" : "Hold and let go to strike"); }
    public override PlayerCommand Guide(World world)
    {
        // The nearest ice that is left.
        (int R, int C) to = (0, 0); float near = 9; for (int r = 0; r < rows; r++) for (int c = 0; c < columns; c++) if (Ice[r, c] > 0) { float off = Off(world, Cell(r, c)); if (off < near) (near, to) = (off, (r, c)); }
        return Walk.Toward(world, Cell(to.R, to.C)) with { Held = near < .05f && Drawn < (Ice[to.R, to.C] > 1 ? .8f : .3f) ? PlayerButtons.Fire : 0 };
    }
}

/// <summary>Hold a lamp still on something that somebody else works at. The arm tires and the light wanders. Hold aim to brace it, for as long as the breath lasts.</summary>
/// <param name="on">What needs the light. It may move.</param>
internal sealed class Steady(Func<Vector3> on, float seconds = 14, string text = "Hold the lamp still") : Handwork(on(), text)
{
    public Steady(Vector3 at, float seconds = 14, string text = "Hold the lamp still") : this(() => at, seconds, text) { }
    /// <summary>How tired the arm is, from 0 to 1.</summary>
    public float Tired { get; private set; }
    /// <summary>The light is where it should be.</summary>
    public bool Good { get; private set; }
    private int _lost; private bool _braces;
    protected override void Work(World world, in PlayerCommand command)
    {
        _last = command; At = on(); var hero = world.Hero; bool braces = Held(command, PlayerButtons.Aim) && world.Needs.Breath > .02f; if (braces) world.Needs.Breath = MathF.Max(0, world.Needs.Breath - World.Dt * .30f); Tired = Math.Clamp(Tired + World.Dt * (braces ? -.22f : .075f), 0, 1);
        float t = world.Tick / 60f, drift = (braces ? .0012f : .003f + .011f * Tired) + .01f * hero.Shake; hero.Yaw += SeededNoise.Gradient(t * .9f, 31) * drift; hero.Pitch += SeededNoise.Gradient(t * .8f, 32) * drift - .0016f * Tired * (braces ? 0 : 1);
        Good = Off(world, At) < .13f; if (Good) { Share += World.Dt / seconds; _lost = 0; } else if (++_lost == 75) { _lost = -120; Flaw(world, "dark", At); } if (world.Tick % 30 == 0) world.Say("lamp", hero.Eye, default, Tired, "hero", Good ? "still" : "sways");
    }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        base.Draw(scene, world, sight); var hand = Vector3.Transform(new(-.02f, -.02f, 0), world.Hero.Limbs.Hand(world, false, sight)); var lamp = hand - new Vector3(0, .17f, 0); Bar(scene, Iron, hand - new Vector3(0, .005f, 0), hand - new Vector3(0, .09f, 0), .003f); Bar(scene, Iron, hand - new Vector3(0, .085f, 0), hand - new Vector3(0, .115f, 0), .036f); Bar(scene, Iron, hand - new Vector3(0, .225f, 0), hand - new Vector3(0, .255f, 0), .045f); Bar(scene, Flame, lamp - new Vector3(0, .055f, 0), lamp + new Vector3(0, .055f, 0), .032f);
        sight.Lights.Add(LocalLight.Spot(lamp + sight.Forward * .06f, new Vector3(1, .72f, .4f) * 26, 9, sight.Forward, .16f, .42f)); sight.Lights.Add(LocalLight.Point(lamp + sight.Forward * .16f - new Vector3(0, .10f, 0), new Vector3(1, .72f, .4f) * .5f, 5));
    }
    private static readonly Mesh Flame = Solid.Cylinder(1, 1, 16).With(new PbrMaterial(new(.9f, .62f, .25f, 1), 0, .5f, new Vector3(5, 2.6f, .8f)));
    protected override void Arms(World world, Limbs limbs) { limbs.Grip(false, new(.21f, -.075f - .05f * Tired, -.50f), new(-1, 0, -.15f), new(.1f, .85f, .5f)); if (_braces || Held(_last, PlayerButtons.Aim)) limbs.Reach(true, new(.10f, -.20f - .05f * Tired, -.38f), new(.9f, .35f, -.3f), new(0, .1f, 1), "wrap"); }
    private PlayerCommand _last;
    public override IEnumerable<(string, string)> Prompts(World world) => [("aim", Tired > .5f ? "Brace your arm" : "Brace")];
    public override PlayerCommand Guide(World world) { if (Tired > .7f && world.Needs.Breath > .5f) _braces = true; else if (Tired < .1f || world.Needs.Breath < .1f) _braces = false; return Walk.Toward(world, on()) with { Held = _braces ? PlayerButtons.Aim : 0 }; }
}

/// <summary>Lift a block from the heap, set it where it belongs and pat it tight. A crooked block leaves a gap, and wind comes through gaps.</summary>
/// <param name="at">The middle of the foot of the wall.</param>
/// <param name="facing">The side of the player.</param>
internal sealed class Stack(Vector3 at, Vector3 facing, int blocks = 6, int columns = 3, string text = "Stack blocks of snow") : Handwork(at + new Vector3(0, .35f, 0), text)
{
    private readonly Vector3 _out = Scale(facing, 1 / Length(facing)), _foot = at; private readonly List<(Vector3 At, float Turn)> _set = []; private int _pats; private bool _has; private int _wait;
    public static readonly Vector3 Size = new(.56f, .34f, .30f);
    public int Set => _set.Count;
    protected override float Reach => 1.9f;
    protected override float Near => .95f;
    protected override float Bows => 1.05f;
    public Vector3 Slot(int i) { var (right, _) = Frame(_out); int row = i / columns; return _foot + Scale(right, (i % columns - (columns - 1) / 2f + (row % 2) * .5f) * Size.X) + new Vector3(0, (row + .5f) * Size.Y, 0); }
    public Vector3 Heap { get { var (right, _) = Frame(_out); return _foot + Scale(right, columns / 2f * Size.X + .75f) + Scale(_out, .55f) + new Vector3(0, .2f, 0); } }
    protected override void Work(World world, in PlayerCommand command)
    {
        if (_wait > 0) { _wait--; return; } bool use = Pressed(command, PlayerButtons.Interact) || Pressed(command, PlayerButtons.Fire); if (!use) return; var hero = world.Hero; int i = _set.Count;
        if (_pats > 0) { _pats--; _wait = 9; world.Say("pat", _set[^1].At, Vector3.UnitY, 1, "hero", "snow"); hero.Feel.Push(new(0, -.02f, -.03f), new(-.04f, 0, 0)); Share = (_set.Count - _pats / 3f) / blocks; return; }
        if (!_has) { if (Off(world, Heap) < .45f) { _has = true; _wait = 16; world.Needs.Breath = MathF.Max(0, world.Needs.Breath - .08f); world.Say("lift", Heap, Vector3.UnitY, 1, "hero", "snow"); hero.Feel.Push(new(0, -.05f, 0), new(-.06f, 0, 0)); } return; }
        float off = Off(world, Slot(i)); if (off > .45f) return; _has = false; _wait = 14; _pats = 2; float turn = off > .14f ? .20f : 0; _set.Add((Slot(i) + (off > .14f ? _out * .05f : default), turn)); world.Say("set", Slot(i), Vector3.UnitY, 1, "hero", "snow"); if (turn > 0) Flaw(world, "crooked", Slot(i));
    }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        foreach (var (at, turn) in _set) Box(scene, at, Size * .985f, new(.86f, .89f, .93f), Vector3.Transform(_out, Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn))); Box(scene, Heap, Size, new(.84f, .87f, .91f), _out); Box(scene, Heap + new Vector3(.08f, -Size.Y * .8f, .1f), Size, new(.8f, .84f, .89f), _out);
        base.Draw(scene, world, sight); if (_has) scene.Batches.Add(new(Cube, [new(Matrix4x4.CreateScale(Size * .9f) * Matrix4x4.CreateTranslation(Load) * world.Hero.Sway(sight), new(.86f, .89f, .93f, 1))]) { Id = "work", FirstPerson = true });
    }
    private static readonly Vector3 Load = new(0, -.36f, -.66f);
    protected override void Arms(World world, Limbs limbs)
    {
        if (_has) foreach (bool left in (bool[])[true, false]) { float m = left ? -1 : 1; limbs.Reach(left, Load + new Vector3(m * (Size.X * .45f + .006f), .05f, .09f), new(-.05f * m, -.2f, -1), new(m, .15f, .05f), "flat", 2); }
        else if (_pats > 0 || _wait > 0 && _set.Count > 0) { var on = _set[^1].At + new Vector3(0, Size.Y / 2 + .02f, 0); float up = _wait > 5 ? 0 : .10f; foreach (bool left in (bool[])[true, false]) { float m = left ? -1 : 1; limbs.Hold(world, left, on + Frame(_out).Right * (.13f * m) + _out * .05f + new Vector3(0, up, 0), -_out + Frame(_out).Right * (-.2f * m), new(0, 1, 0), "flat", 3); } }
    }
    public override IEnumerable<(string, string)> Prompts(World world) => [("interact", _pats > 0 ? "Pat it tight" : _has ? "Set it down" : "Lift a block")];
    public override PlayerCommand Guide(World world) { var to = _pats > 0 ? _set[^1].At : _has ? Slot(_set.Count) : Heap; return Walk.Toward(world, to) with { Pressed = Off(world, to) < .06f && Age % 6 == 0 ? PlayerButtons.Interact : 0 }; }
}

/// <summary>Hand over hand on a rope with a load: right with fire, left with aim, in turn. The same hand twice slips. Hold use to brace and breathe, or the load runs back.</summary>
/// <param name="at">Where the rope goes to, such as the top of a mast or the edge of a crevasse.</param>
/// <param name="pulls">How many good pulls it takes.</param>
/// <param name="weight">1 runs back slowly, 2 quickly.</param>
internal sealed class Hoist(Vector3 at, int pulls = 12, float weight = 1, string text = "Haul on the rope") : Handwork(at, text)
{
    /// <summary>1 for the right hand, 0 for the left one.</summary>
    public int Hand { get; private set; } = 1;
    /// <summary>How far the pull of this moment has come, from 0 to 1.</summary>
    public float Pull { get; private set; } = 1;
    private int _since; private float _want;
    protected override void Work(World world, in PlayerCommand command)
    {
        var needs = world.Needs; var hero = world.Hero; _since++; Pull = MathF.Min(1, Pull + World.Dt * 3); bool right = Pressed(command, PlayerButtons.Fire), left = Pressed(command, PlayerButtons.Aim), braces = Held(command, PlayerButtons.Interact);
        if (right || left)
        {
            if ((right ? 1 : 0) == Hand && _since > 12) { float good = _since < 24 ? .6f : 1; good *= needs.Breath > .1f ? 1 : .4f; _want = MathF.Min(1, _want + good / pulls); needs.Breath = MathF.Max(0, needs.Breath - .062f); Hand = 1 - Hand; _since = 0; Pull = 0; world.Say("haul", At, default, good, "hero", "rope"); hero.Feel.Push(new(0, -.03f, .05f), new(.03f, right ? -.06f : .06f, 0)); }
            else { _want = MathF.Max(0, _want - .7f / pulls); _since = 0; Flaw(world, "slip", At); }
        }
        else if (braces) needs.Breath = MathF.Min(1, needs.Breath + World.Dt * .08f); else if (_since > 60) { _want = MathF.Max(0, _want - World.Dt * .05f * weight); if (_since % 20 == 0) world.Say("runs", At, default, .5f, "hero", "rope"); }
        Share += (_want - Share) * .16f; if (_want >= 1 && Share > .97f) Share = 1;
    }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        base.Draw(scene, world, sight); var sway = world.Hero.Sway(sight); var (_, way) = Line(world); Toys.Rope(scene, At, Vector3.Transform(Knee, sway) + Vector3.TransformNormal(way, sway) * .42f, Vector3.Transform(Knee, sway), Vector3.Transform(Knee + new Vector3(.10f, -.5f, .12f), sway));
    }
    // The rope comes from the load past the front of the chest and falls to the floor.
    private static readonly Vector3 Knee = new(.01f, -.30f, -.24f);
    private (Vector3 At, Vector3 Way) Line(World world) => (Knee, Vector3.Normalize(Limbs.Local(world, At - world.Hero.Eye) - Knee));
    protected override void Arms(World world, Limbs limbs)
    {
        var (knee, way) = Line(world); float t = Pull * Pull * (3 - 2 * Pull); for (int hand = 0; hand < 2; hand++) { bool pulls = hand != Hand; float m = hand == 0 ? -1 : 1, along = pulls ? .42f - .30f * t : .12f + .30f * t; limbs.Grip(hand == 0, knee + way * along + (pulls ? default : new Vector3(.05f * m, .05f, 0) * MathF.Sin(t * MathF.PI)), way, new(m, .55f, .1f), pulls || t is < .1f or > .9f ? "shaft" : "loose", 4); }
    }
    public override IEnumerable<(string, string)> Prompts(World world) => [Hand == 1 ? ("fire", "Pull with the right") : ("aim", "Pull with the left"), ("interact", "Brace")];
    public override PlayerCommand Guide(World world) => Walk.Toward(world, At) with { Held = world.Needs.Breath < .2f ? PlayerButtons.Interact : 0, Pressed = Age > 30 && _since > 28 && world.Needs.Breath > .2f ? Hand == 1 ? PlayerButtons.Fire : PlayerButtons.Aim : 0 };
}

/// <summary>Wind a bandage around an arm: hold fire and lead the hand in circles around the wound. Too fast and it slips. Needs bare hands.</summary>
internal sealed class Bandage(Vector3 at, float turns = 5, string text = "Bandage the wound") : Handwork(at, text)
{
    public float Angle { get; private set; }
    protected override float Near => .52f;
    /// <summary>Where the hand is on its way around, in radians off the middle.</summary>
    public Vector2 Hand { get; private set; } = new(.10f, 0);
    private float _speed; private double _pilot; private int _slips;
    public override void Begin(World world) { base.Begin(world); if (!world.Hero.Bare) { world.Hero.Bare = true; world.Say("mitts-off", world.Hero.Eye, default, 1, "hero"); } }
    protected override void Work(World world, in PlayerCommand command)
    {
        // The eyes stay on the wound, and the hand moves instead of the head.
        var hero = world.Hero; hero.Yaw -= command.AbsoluteLook ? 0 : command.LookX * .9; hero.Pitch -= command.AbsoluteLook ? 0 : command.LookY * .9; var before = Hand; var hand = Hand + new Vector2((float)command.LookX, (float)command.LookY); float far = MathF.Sqrt(hand.X * hand.X + hand.Y * hand.Y); if (far > .22f) hand *= .22f / far; Hand = hand; if (far < .03f || _slips-- > 0 || !Held(command, PlayerButtons.Fire)) { _speed *= .9f; return; }
        float cross = before.X * hand.Y - before.Y * hand.X, dot = before.X * hand.X + before.Y * hand.Y, step = (float)Math.Atan2(cross, dot); _speed += (MathF.Abs(step) * 60 - _speed) * .1f; float nimble = .4f + .6f * world.Needs.Nimble; if (_speed > 13) { Flaw(world, "slip", At); _slips = 40; _speed = 0; Angle = MathF.Max(0, Angle - 2); }
        else { float was = Angle; Angle += MathF.Abs(step) * nimble; if ((int)(was / 1.57f) != (int)(Angle / 1.57f)) world.Say("wrap", At, default, 1, "hero", "cloth"); } Share = MathF.Min(1, Angle / (turns * MathF.Tau));
    }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        base.Draw(scene, world, sight); var (s, c) = SinCos(world.Hero.Yaw); var right = new Vector3(c, 0, s); var up = Vector3.Cross(right, sight.Forward); float far = Vector3.Distance(sight.Eye, At); var hand = At + (right * Hand.X + up * Hand.Y) * far; scene.Batches.Add(new(Roll, [Toys.Piece(At - right * .05f * (1 + 3 * Share), At + right * .05f * (1 + 3 * Share), .052f), Toys.Piece(hand - right * .035f, hand + right * .035f, .03f)]) { FirstPerson = true, Id = "work" });
    }
    protected override void Arms(World world, Limbs limbs)
    {
        var hero = world.Hero; var ahead = hero.Forward; var (s, c) = SinCos(hero.Yaw); var right = new Vector3(c, 0, s); var up = Vector3.Cross(right, ahead); float far = Vector3.Distance(hero.Eye, At); var hand = At + (right * Hand.X + up * Hand.Y) * far; limbs.Hold(world, false, hand + right * .045f - ahead * .025f, ahead * .7f - right * .75f + up * .1f, right * .55f + up * .3f - ahead * .7f, "pinch", 5);
        limbs.Hold(world, true, At - right * .15f - ahead * .045f, ahead * .35f + right * .45f + up * .6f, -ahead, "wrap", 2);
    }
    private static readonly Mesh Roll = Solid.Cylinder(1, 1, 16).With(new PbrMaterial(new(.72f, .68f, .58f, 1), 0, .9f));
    public override IEnumerable<(string, string)> Prompts(World world) => [("fire", "Hold and wind it round")];
    public override PlayerCommand Guide(World world)
    {
        if (Age < 32) return default; _pilot += .11; var to = new Vector2(MathF.Cos((float)_pilot), MathF.Sin((float)_pilot)) * .14f - Hand; return new(LookX: Math.Clamp(to.X, -.05, .05), LookY: Math.Clamp(to.Y, -.05, .05), Held: PlayerButtons.Fire);
    }
}

/// <summary>Turn a dial through the noise with the mouse or left and right, and hold it where a voice comes through. The place wanders a little.</summary>
/// <param name="station">Where on the dial it is, from 0 to 1, or null when nobody answers. The task then ends when the whole dial has been searched and nobody speaks.</param>
/// <param name="bare">The dial has no scale and no knob of its own, so the task draws them.</param>
internal sealed class Tune(Vector3 at, float? station, float seconds = 3, string text = "Turn the dial", bool bare = true) : Handwork(at, text)
{
    /// <summary>From 0 to 1.</summary>
    public float Dial { get; private set; } = .5f;
    protected override float Near => .58f;
    /// <summary>How clear the voice is, from 0 to 1. Sound plays noise for the rest.</summary>
    public float Signal { get; private set; }
    /// <summary>Dial and signal one tick ago, for a picture between two ticks.</summary>
    public (float Dial, float Signal) Before { get; private set; } = (.5f, 0);
    private readonly bool[] _heard = new bool[24]; private float _held;
    protected override void Work(World world, in PlayerCommand command)
    {
        Before = (Dial, Signal); var hero = world.Hero; double x = command.AbsoluteLook ? 0 : command.LookX; hero.Yaw -= x * .95; if (Age > 20) { float was = Dial; Dial = Math.Clamp(Dial + (float)x * .22f + (float)command.MoveX * World.Dt * .12f, 0, 1); if ((int)(was * 48) != (int)(Dial * 48)) world.Say("tick", At, default, .5f, "hero", "dial"); }
        float t = world.Tick / 60f, ghost = MathF.Max(0, SeededNoise.Gradient(Dial * 9, 41) * .5f); if (station is not { } place) { Signal = ghost; _heard[Math.Min(23, (int)(Dial * 24))] = true; Share = _heard.Count(h => h) / 24f; if (Share >= 1 && !world.Talk.Hushed) Share = .99f; }
        else { float off = MathF.Abs(Dial - place - .02f * SeededNoise.Gradient(t * .35f, 42)); Signal = MathF.Max(ghost * .5f, MathF.Max(0, 1 - off / .06f)); _held = Signal > .55f ? _held + World.Dt : MathF.Max(0, _held - World.Dt * .5f); Share = MathF.Min(1, _held / seconds); }
        if (world.Tick % 10 == 0) world.Say("static", At, default, 1 - Signal, "hero", "radio");
    }
    protected override void Arms(World world, Limbs limbs) { var way = At - world.Hero.Eye; way.Y = 0; way = -Vector3.Normalize(way); var (right, up) = Frame(way); float turn = (Dial - .5f) * 2.4f; var top = up * MathF.Cos(turn) + right * MathF.Sin(turn); limbs.Hold(world, false, At + way * (bare ? .085f : .07f) + right * (bare ? .06f : .05f) - up * (bare ? .09f : .045f), -way * .75f - right * .35f + top * .25f, top + way * .5f, "pinch", 3); }
    public override void Draw(Scene scene, World world, in Sight sight) { base.Draw(scene, world, sight); if (!bare) return; var way = At - sight.Eye; way.Y = 0; way = -Vector3.Normalize(way); var (right, up) = Frame(way); Bar(scene, Wood, At + right * .02f - up * .07f, At + right * .02f - up * .07f + way * .05f, .022f); Box(scene, At + up * .13f + way * .02f, new(.26f, .05f, .01f), new(.85f, .72f, .42f), way); Box(scene, At + up * .13f + way * .03f + right * ((Dial - .5f) * .25f), new(.004f, .05f, .006f), new(.7f, .06f, .03f), way); }
    public override IEnumerable<(string, string)> Prompts(World world) => [("move", "Turn the dial")];
    public override PlayerCommand Guide(World world) => new(MoveX: station is { } place ? Math.Clamp((place - Dial) * 30, -1, 1) : _heard[0] && Share < .98f || Dial < .2f && Share > .98f ? 1 : -1);
}

/// <summary>Hold something close, turn it around and look at every side. When it has a mark, find that. The use button puts it back.</summary>
/// <param name="draw">Draws it with its middle at the origin of the matrix.</param>
/// <param name="mark">The side to find, as a direction on the thing while it faces the player like -Z, or null.</param>
/// <param name="found">What happens when the player sees it.</param>
internal sealed class Examine(Vector3 at, Action<Scene, Matrix4x4> draw, Vector3? mark = null, Action<World>? found = null, float size = .2f, string text = "Look at it") : Handwork(at, text)
{
    /// <summary>How it is turned in the hands.</summary>
    public Quaternion Way { get; private set; } = Quaternion.Identity;
    public bool Found { get; private set; }
    /// <summary>It is before his eyes and both hands hold it, so the torch hangs from the buttonhole.</summary>
    public bool Close => Age > 10 && _back < 12;
    private Quaternion _was = Quaternion.Identity; private int _seen, _back; private Vector2 _spin;
    protected override void Work(World world, in PlayerCommand command)
    {
        var hero = world.Hero; hero.Yaw -= command.AbsoluteLook ? 0 : command.LookX; hero.Pitch -= command.AbsoluteLook ? 0 : command.LookY; _was = Way; _spin = _spin * .82f + new Vector2((float)command.LookX, (float)command.LookY) * .5f + new Vector2((float)command.MoveX, (float)command.MoveY) * .009f; if (_back == 0) Way = Mul(Exact.Turn(Vector3.UnitX, -_spin.Y), Mul(Exact.Turn(Vector3.UnitY, _spin.X), Way)); float n = MathF.Sqrt(Way.X * Way.X + Way.Y * Way.Y + Way.Z * Way.Z + Way.W * Way.W); Way = new(Way.X / n, Way.Y / n, Way.Z / n, Way.W / n);
        // It faces the eyes when its side points along +Z of the view.
        if (!Found && mark is { } m) { _seen = Rotate(Scale(m, 1 / Length(m)), Way).Z > .86f ? _seen + 1 : 0; if (_seen > 40) { Found = true; world.Say("found", At, default, 1, "hero", Name); found?.Invoke(world); } }
        if (_back > 0 && ++_back > 22) Share = 1; else if (_back == 0 && Age > 30 && Pressed(command, PlayerButtons.Interact)) { _back = 1; world.Say("drop", At, default, .3f, "hero", Name); }
    }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        base.Draw(scene, world, sight); float t = MathF.Min(1, (Age + sight.Blend) / 24), b = _back == 0 ? 0 : MathF.Min(1, (_back + sight.Blend) / 22); t = MathF.Min(t, 1 - b); t = t * t * (3 - 2 * t); var view = world.Hero.Sway(sight); var near = Vector3.Transform(new Vector3(0, -.03f, -.24f - size), view); draw(scene, Matrix4x4.CreateFromQuaternion(Quaternion.Slerp(_was, Way, sight.Blend)) * (view with { M41 = 0, M42 = 0, M43 = 0 }) * Matrix4x4.CreateTranslation(Vector3.Lerp(At, near, t)));
    }
    protected override void Arms(World world, Limbs limbs)
    {
        // The fingers follow a turn a little and take a new hold.
        float roll = Math.Clamp(_spin.X * 6, -.35f, .35f), nod = Math.Clamp(_spin.Y * 6, -.35f, .35f); foreach (bool left in (bool[])[true, false]) { float m = left ? -1 : 1; limbs.Reach(left, new(m * (size * .48f + .015f), -.05f - size * .22f + nod * .06f * m, -.24f - size + .02f + roll * .07f * m), new(-.35f * m, .45f + nod * .4f, -.85f), new(.85f * m, -.40f, .25f), "cup", _back > 0 ? 1 : 1.8f); }
    }
    public override IEnumerable<(string, string)> Prompts(World world) => [("look", "Turn it"), ("interact", "Put it back")];
    public override PlayerCommand Guide(World world)
    {
        if (Age < 32) return default; if (mark is not { } m || Found) return new(LookX: .02, Pressed: Age > 150 && Age % 20 == 0 ? PlayerButtons.Interact : 0); var to = Rotate(Scale(m, 1 / Length(m)), Way);
        // Turn the marked side toward the eyes: first around, then up or down.
        return new(LookX: to.Z > .95f ? 0 : Math.Clamp(-to.X - (to.Z < -.9f ? .3 : 0), -.05, .05), LookY: Math.Abs(to.X) > .2 ? 0 : Math.Clamp(-to.Y, -.05, .05));
    }
}
