using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The bridge is gone, five dogs hang in their traces over the crack, and their weight draws the sledge after them. Drive the axe into blue ice to stop it,
/// then pull them up one after the other. When they struggle the trace jerks: lean on the axe, or it tears loose. Each harness holds only so long.
/// </summary>
/// <param name="team">The team as it was when the bridge broke.</param>
internal sealed class Belay(Team team, Dog[] dogs) : Role
{
    internal enum State { Hangs, Up, Gone }
    /// <summary>One dog: the piece of trace it hangs on, its side, how long its harness will hold, from 1 to 0, and how far it is up, from 0 to 1.</summary>
    internal sealed class Hung { public Dog Dog = null!; public int Knot, Side; public float Strap = 1, Frays, Pull; public State Now; public Vector3 At, Was; public int Fell, Cried; public float Falls; }
    private const float Start = 3.4f, Edge = .45f, Lie = .75f, Apart = 2.35f; private const int Blow = 15, Warn = 38, Jolt = 20;
    public Hung[] Dogs { get; } = new Hung[5]; private readonly (Dog Dog, Vector3 From, Vector3 To)[] _fallen = new (Dog, Vector3, Vector3)[2];
    /// <summary>Metres from the sledge to the edge, metres of trace that are in, and how well the axe holds, from 0 to 1.</summary>
    public float Left { get; private set; } = Start; public float In { get; private set; } public float Good { get; private set; }
    public bool Bites { get; private set; } private float _brace, _slide, _pull; private int _tick, _swing, _next = 230, _jolt = 999, _done, _hurried; private Vector3 _aim, _axe, _from, _spot; private double _yaw;
    private readonly Vector3[] _knot = new Vector3[3], _wasKnot = new Vector3[3], _old = new Vector3[3]; private Vector3 _lip; private float _lane; private Hung? _held; private readonly float _yawed = team.Yaw; private Vector3 _sledge, _wasSledge; private readonly string[] _loads = [.. team.Loads];
    /// <summary>The trace is about to jerk.</summary>
    public bool Coming => _tick > _next - Warn && _tick < _next + Jolt;
    public int Saved => Dogs.Count(d => d.Now == State.Up); private int Hanging { get { int n = 0; foreach (var d in Dogs) if (d.Now == State.Hangs) n++; return n; } }
    /// <summary>The dog that the hands hold now.</summary>
    public Hung? Held => _held;

    public override void Begin(World world)
    {
        var hero = world.Hero; _lane = Math.Clamp(team.At.X, 28.6f, 31.2f); _lip = Chasm.Lip(_lane) + new Vector3(0, 0, .04f); _from = hero.Eye; _yaw = hero.Yaw; _spot = Ground(_lane + .85f, _lip.Z + Lie); Left = Math.Clamp(team.Front.Z - _lip.Z, Start - .4f, 5); _sledge = _wasSledge = At();
        // Who hangs where: the last pair just under the edge, then a pair, then one alone. The leader and the dog beside the lone one have nothing left that holds them.
        (int Dog, int Knot, int Side, float Frays)[] plan = [(5, 0, -1, 80), (6, 0, 1, 64), (3, 1, -1, 88), (4, 1, 1, 34), (1, 2, 0, 70)];
        for (int i = 0; i < 5; i++) { var (n, knot, side, frays) = plan[i]; var dog = dogs[n]; var at = dog.Feet + new Vector3(0, .8f, 0); Dogs[i] = new() { Dog = dog, Knot = knot, Side = side, Frays = 1 / (frays * (1 + .25f * world.Again)), At = at, Was = at }; }
        for (int k = 0; k < 3; k++) _knot[k] = _old[k] = _wasKnot[k] = team.Along((3 - k) * Apart) + new Vector3(0, .42f, 0);
        _fallen[0] = (dogs[2], dogs[2].Feet, Chasm.OnShelf(36.8f, -1.2f)); _fallen[1] = (dogs[0], dogs[0].Feet, Chasm.OnShelf(44.6f, 0)); foreach (var dog in dogs) dog.Stop(); foreach (var d in Dogs) d.Dog.Act("hang"); (hero.Grounded, hero.Speed, hero.Pace, hero.Crouched) = (true, 0, default, false); world.Cut = false;
    }
    private static Vector3 Ground(float x, float z) => new(x, Upland.Snow(x, z) + .03f, z);
    private Vector3 At() => Ground(_lane, _lip.Z + Left + 1.5f);
    // Metres of trace between the edge and a knot. Below zero it still lies on the snow.
    private float Under(int knot) => Team.Slack + .35f + knot * Apart - Left - In;
    private bool Reachable(Hung dog) => dog.Now == State.Hangs && (dog.Pull > 0 || Under(dog.Knot) < .75f);

    public override void Tick(World world, in PlayerCommand command)
    {
        const float dt = World.Dt; var hero = world.Hero; var needs = world.Needs; _tick++; _wasSledge = _sledge; float come = Math.Clamp(_tick / 62f, 0, 1); come = come * come * (3 - 2 * come); Turn(world, command, -1.45f, .9f, 0, 1.75f); if (_tick < 40 && !command.AbsoluteLook) hero.Pitch += (-.62 - hero.Pitch) * .07;
        if (_done > 0) { Look(world, 1); if (++_done > 50) { hero.Feet = _spot + new Vector3(0, 0, .5f); world.Be(new Walk()); } Hang(world); return; }

        // ---- The weight on the trace
        int hanging = Hanging; float weight = hanging / 5f; bool jolts = _tick >= _next && _tick < _next + Jolt, brace = (command.Held & PlayerButtons.Aim) != 0 && _swing == 0 && Bites; _brace += ((brace ? 1 : 0) - _brace) * .2f;
        if (_tick == _next - Warn) { var who = Loudest(); world.Say("yelp", who.At, Vector3.UnitY, .8f, who.Dog.Id); world.Say("rope", _lip, -Vector3.UnitY, .8f, "trace", "creak"); }
        if (_tick == _next && hanging > 0)
        {
            _jolt = 0; world.Say("rope", _lip, -Vector3.UnitY, 1.5f, "trace", "jerk"); hero.Feel.Push(new(0, -.01f, -.05f), new(-.05f, 0, 0)); foreach (var d in Dogs) if (d.Now == State.Hangs) { d.Was += new Vector3(.02f * d.Side, .035f, .015f * (d.Knot - 1)); d.Strap -= .03f; }
            if (Bites) { Good -= _brace > .5f ? .035f : .10f + .24f * weight; if (_brace <= .5f) world.Say("slip", _axe, new(0, 0, -1), 1, "hero", "ice"); }
            // Whoever holds a dog and not the axe loses his grip.
            if (_held is { } lost && _brace <= .5f) { lost.Pull = MathF.Max(0, lost.Pull - .7f); lost.Strap -= .12f; lost.Was = lost.At; world.Say("yelp", lost.At, Vector3.UnitY, 1, lost.Dog.Id); _held = null; _hurried = 24; }
        }
        if (_tick == _next + Jolt) _next = _tick + 125 + (int)(95 * SeededNoise.At(_tick, 5, 0, 871)); _jolt++; if (_hurried > 0) _hurried--;
        if (Bites) { Good -= .006f * dt * 5 * weight; if (Good < .3f && _tick % 50 == 0) world.Say("creak", _axe, Vector3.UnitY, 1 - Good, "hero", "ice"); if (Good <= 0) { Bites = false; world.Say("smash", _axe, Vector3.UnitY, 1, "hero", "ice"); hero.Stumble(.3f, .6f); } }
        float slides = Bites ? jolts && _brace < .5f ? .35f * weight : 0 : (.34f + .32f * weight + (jolts ? .5f : 0)) * (Hanging > 0 ? 1 : 0) / (1 + .2f * world.Again); _slide += (slides - _slide) * (Bites ? .35f : .08f); if (_tick < 30) _slide = 0; Left -= _slide * dt; if (_slide > .1f && _tick % 14 == 0) world.Say("runners", _sledge, new(0, 0, -1), _slide * 1.4f, "sledge", "drift"); _sledge = At(); if (Left < .28f) { world.Say("collapse", _lip, -Vector3.UnitY, 1, "sledge"); world.Lose("fell"); return; }

        // ---- The axe
        _aim = Spot(world); if (_swing > 0) { if (--_swing == 0) Strike(world); } else if ((command.Pressed & PlayerButtons.Fire) != 0 && _tick > 34 && _held == null) { _swing = Blow; Bites = false; _axe = _aim; world.Say("swing", hero.Eye, -Vector3.UnitY, .8f, "hero", "axe"); }

        // ---- The hands
        bool haul = (command.Held & PlayerButtons.Interact) != 0 && _swing == 0 && _hurried == 0 && _tick > 62; var dog = _held ?? Aim(world); if (!haul || !Bites && Left < 1) _held = null; float strong = (.45f + .55f * needs.Breath) * (_brace > .4f ? .35f : 1);
        if (haul && Bites && dog != null) { if (_held == null) { _held = dog; world.Say("grab", dog.At, Vector3.UnitY, 1, "hero", "harness"); } dog.Pull += dt / 2.9f * strong; needs.Breath = MathF.Max(0, needs.Breath - dt * .13f); if (_tick % 34 == 0) world.Say("haul", hero.Eye, Vector3.UnitY, dog.Pull, "hero"); if (dog.Pull >= 1) Up(world, dog); }
        else if (haul && Bites && Hanging > 0 && !Any()) { float pull = jolts ? 0 : (.22f + .06f * Saved) * strong; In += pull * dt; needs.Breath = MathF.Max(0, needs.Breath - dt * .07f); if (_tick % 30 == 0) { world.Say("haul", hero.Eye, Vector3.UnitZ, .7f, "hero"); world.Say("rope", _lip, Vector3.UnitZ, .5f, "trace", "climb"); } _pull += pull * dt; }
        foreach (var d in Dogs) { if (d.Now == State.Hangs && d != _held && d.Pull > 0) d.Pull = MathF.Max(0, d.Pull - dt * .9f); if (d.Now != State.Hangs || _tick < 120) continue; d.Strap -= d.Frays * dt; if (d.Strap < .35f && ++d.Cried % 95 == 1) world.Say("whine", d.At, Vector3.UnitY, 1 - d.Strap, d.Dog.Id); if (d.Strap <= 0) Drop(world, d); }
        if (Hanging == 0 && _done == 0) { _done = 1; world.Say("release", _lip, Vector3.UnitZ, 1, "hero", "rope"); }
        Look(world, come); Hang(world); Hands(world, haul && _held == null && Bites && !Any());
    }
    private bool Any() { foreach (var d in Dogs) if (Reachable(d)) return true; return false; }
    private Hung Loudest() { Hung worst = Dogs[0]; float least = 9; foreach (var d in Dogs) if (d.Now == State.Hangs && d.Strap < least) (least, worst) = (d.Strap, d); return worst; }
    /// <summary>The dog that the eyes are on, if an arm reaches it.</summary>
    public Hung? Aim(World world)
    {
        Hung? best = null; float near = .80f; foreach (var d in Dogs) { if (!Reachable(d)) continue; var way = d.At - world.Hero.Eye; float on = Dot(way, world.Hero.Forward) / MathF.Max(.1f, Length(way)); if (on > near) (near, best) = (on, d); } return best;
    }
    // Where the axe would come down: on the snow or the ice between the knees and the edge.
    private Vector3 Spot(World world)
    {
        var hero = world.Hero; var ahead = hero.Forward; float down = MathF.Max(.15f, -ahead.Y), far = (hero.Eye.Y - _spot.Y) / down; var at = hero.Eye + Scale(ahead, far); var to = at - _spot; to.Y = 0; float l = Length(to); if (l > 1.0f) to = Scale(to, 1.0f / l); at = _spot + to; return Ground(at.X, Math.Clamp(at.Z, _lip.Z + .12f, _spot.Z + .55f));
    }
    private void Strike(World world)
    {
        float loose = Chasm.Loose(_axe.X, _axe.Z); world.Hero.Feel.Push(new(0, -.02f, -.03f), new(-.08f, 0, 0)); Good = loose > .5f ? .10f + .12f * (1 - loose) : 1 - .5f * loose; Bites = true; world.Say(loose > .5f ? "smash" : "bite", _axe, Vector3.UnitY, Good, "hero", loose > .5f ? "snow" : "ice"); if (loose <= .5f && _slide > .1f) { world.Say("rope", _lip, Vector3.UnitZ, 1.2f, "trace", "jerk"); world.Hero.Feel.Push(new(0, 0, -.06f), new(-.04f, 0, .02f)); }
        if (loose > .5f) world.Say("snowfall", _axe, Vector3.UnitY, .5f, "hero");
    }
    private void Up(World world, Hung dog)
    {
        dog.Now = State.Up; _held = null; int n = Saved; var by = Ground(_lane + (dog.Side == 0 ? -1.1f : dog.Side * 1.1f) - .2f, _lip.Z + .9f); dog.Dog.Put(by, MathF.PI); dog.Dog.Act(null); dog.Dog.Go(4.2f, Ground(_lane - 2.2f + n * .9f, _lip.Z + 5.5f + n % 2 * 1.2f)); world.Say("scramble", by, Vector3.UnitZ, 1, dog.Dog.Id, "snow"); world.Say("bark", by, Vector3.UnitY, .8f, dog.Dog.Id);
    }
    private void Drop(World world, Hung dog) { dog.Now = State.Gone; dog.Fell = _tick; if (_held == dog) _held = null; world.Say("rope", dog.At, -Vector3.UnitY, 1.4f, "trace", "snap"); world.Say("yelp", dog.At, -Vector3.UnitY, 1.4f, dog.Dog.Id); world.Know($"print.lost.{dog.Dog.Id}"); }

    // ---- The trace and those who hang on it

    private void Hang(World world)
    {
        const float dt = World.Dt; for (int k = 0; k < 3; k++)
        {
            _wasKnot[k] = _knot[k]; float under = Under(k); if (under <= 0) { _old[k] = _knot[k]; _knot[k] = Exact.Lerp(_knot[k], Ground(_lip.X, _lip.Z - under) + new Vector3(0, .05f, 0), .3f); continue; }
            var v = _knot[k] - _old[k]; _old[k] = _knot[k]; var at = _knot[k] + Scale(v, .988f) - new Vector3(0, 9.81f * dt * dt, 0); var hook = k > 0 && Under(k - 1) > 0 ? _knot[k - 1] : _lip; float long_ = hook == _lip ? under : Apart; var off = at - hook; float far = Length(off); if (far > long_) at = hook + Scale(off, long_ / far); _knot[k] = Keep(at, .10f);
        }
        foreach (var d in Dogs)
        {
            if (d.Now == State.Gone) { d.Falls += 9.81f * dt; d.At -= new Vector3(0, d.Falls * dt, 0); d.At.Z -= .5f * dt; if (d.At.Y > Upland.High - 58) Place(d); else if (d.Falls < 90) { d.Falls = 99; world.Beings.Remove(d.Dog); } continue; }
            if (d.Now == State.Up) continue; float under = Under(d.Knot); var hook = _knot[d.Knot]; float tug = d.Side == 0 ? .25f : .42f;
            if (d.Pull > 0) { var over = _lip + new Vector3(d.Side * .42f, .10f, -.18f); var to = Exact.Lerp(hook + new Vector3(d.Side * .4f, -.1f, 0), over + new Vector3(0, .5f, .5f) * MathF.Max(0, d.Pull - .7f) * 2, MathF.Min(1, d.Pull * 1.25f)); d.Was = d.At; d.At += (to - d.At) * .16f; Place(d); continue; }
            var v = d.At - d.Was; d.Was = d.At; var at = d.At + Scale(v, .985f) - new Vector3(0, 9.81f * dt * dt, 0); float kick = Coming ? 1 : .35f; at += new Vector3(SeededNoise.Gradient(_tick * .06f + d.Knot * 9 + d.Side * 3, 872), 0, SeededNoise.Gradient(_tick * .06f + d.Knot * 7 + d.Side * 5, 873)) * (kick * 1.7f * dt * dt * 3);
            hook += new Vector3(d.Side * .20f, 0, 0); var off = at - hook; float far = Length(off); if (far > tug) at = hook + Scale(off, tug / far); if (d.Side != 0) { var other = Dogs[Array.IndexOf(Dogs, d) + (d.Side < 0 ? 1 : -1)]; if (other.Now == State.Hangs) { float gap = (at.X - other.At.X) * d.Side; if (gap < .46f) at.X += d.Side * (.46f - gap) * .5f; } } d.At = under > 0 ? Keep(at, .30f) : at with { Y = MathF.Max(at.Y, Upland.Snow(at.X, at.Z) + .75f) }; Place(d);
        }
        // Two fall past the others and land far below.
        for (int i = 0; i < 2; i++) { var (dog, from, to) = _fallen[i]; float t = _tick / 60f - .10f - .12f * i, long_ = 1.75f; if (t < 0 || dog.Doing == "fear") continue; if (t >= long_) { dog.Put(to, i == 0 ? 2.6f : 1.6f); dog.Act("fear"); dog.Watch = to + new Vector3(i == 0 ? 6 : 3, -12, -2); world.Say("land", to, Vector3.UnitY, .8f, dog.Id, "snow"); world.Say("yelp", to, Vector3.UnitY, 1, dog.Id); continue; } if (dog.Doing != "hang") dog.Act("hang"); float u = t / long_; var at = Exact.Lerp(from, to, MathF.Min(1, u * 1.15f)); dog.Put(at with { Y = from.Y + (to.Y - from.Y) * u * u }, (float)Math.Round(dog.Yaw + .03, 4)); }
    }
    // Nobody hangs inside of the ice.
    private Vector3 Keep(Vector3 at, float wide) { float d = _lip.Y - at.Y; if (d < .3f) return at with { Z = MathF.Min(at.Z, _lip.Z - wide * .6f) }; float wall = Upland.Bridge.Y + 3.05f - wide; if (d < 2.2f) wall = MathF.Min(wall, _lip.Z - wide * .5f); return at.Z > wall ? at with { Z = wall } : at; }
    private void Place(Hung d)
    {
        // The strap runs from the back of the chest to the trace. One that tears lets him hang askew.
        float yaw = (float)Math.Round(d.Side * -.5 + (d.Knot - 1) * .5 + .35 * SeededNoise.Gradient(_tick * .012f + d.Knot * 5 + d.Side * 2, 874) + (d.Pull > .3f ? 0 : 0), 4); var ahead = Direction(yaw, 0); d.Dog.Put(d.At - new Vector3(0, .80f + (d.Strap < .35f ? .12f : 0), 0) + Scale(ahead, -.18f), yaw); if (d.Dog.Doing != "hang") d.Dog.Act("hang");
    }

    // ---- Eyes and hands

    private void Look(World world, float come)
    {
        // Thrown over the handlebar, on hands and knees to the edge.
        var hero = world.Hero; float shake = _slide * .012f, low = MathF.Sin(MathF.PI * come) * .35f; var ahead = Direction(hero.Yaw, 0); float down = Math.Clamp((float)-hero.Pitch, 0, 1.3f); var kneel = _spot + new Vector3(0, .98f - .16f * down - .10f * _brace, -.18f * down * (ahead.Z < 0 ? 1 : 0)); _bends += ((_held != null ? 1 : 0) - _bends) * .12f; if (_held != null) _toward += (_held.At.X - _toward) * .12f; kneel += Scale(new Vector3((_toward - kneel.X) * .25f, -.12f, -.14f), _bends); _spot.X += (_lane + (_held != null ? .55f : .80f) - _spot.X) * .04f;
        hero.Eye = Exact.Lerp(_from, kneel, come) - new Vector3(0, low - shake * SeededNoise.Gradient(_tick * .4f, 875), 0); hero.Feet = new(_spot.X, _spot.Y, _spot.Z + .25f); hero.Roll = (1 - come) * .1f; hero.Speed = 0;
    }
    private Matrix4x4 _pose, _wasPose; private float _bends, _toward = team.At.X;
    private Matrix4x4 Axe(float blend, World world)
    {
        // The pick comes down where he looks, and the shaft lies back toward the knees.
        var hero = world.Hero; float t = _swing > 0 ? 1 - (_swing - blend) / Blow : 1; var pick = Vector3.Normalize(new Vector3(.05f, -1, -.12f)); var shaft = Vector3.Normalize(new Vector3(-.10f, -.02f - .25f * (1 - Good) * (Bites ? 1 : 0), -1)); var planted = _axe - shaft * .40f - pick * .165f; if (_swing == 0 && Bites) return IceAxe.Pose(planted, shaft, pick);
        var (s, c) = MathF.SinCos((float)hero.Yaw); Vector3 View(float x, float y, float z) => new Vector3(c * x - s * z, y, s * x + c * z); var high = hero.Eye + View(.30f, -.10f, -.32f); var up = Vector3.Normalize(View(-.1f, 1, .1f)); var out_ = Vector3.Normalize(View(0, -.15f, -1)); if (_swing == 0) return IceAxe.Pose(high - new Vector3(0, .12f, 0), up, out_);
        float back = t < .45f ? t / .45f : 1 - (t - .45f) / .55f; back = back * back * (3 - 2 * back); float to = t < .45f ? 0 : (t - .45f) / .55f; to *= to; return IceAxe.Pose(Vector3.Lerp(high + new Vector3(0, .16f * back, 0), planted, to), Vector3.Normalize(Vector3.Lerp(up + View(0, 0, .5f * back), shaft, to)), Vector3.Normalize(Vector3.Lerp(out_, pick, to)));
    }
    private void Hands(World world, bool hauls)
    {
        var limbs = world.Hero.Limbs; var pose = Axe(0, world); (_wasPose, _pose) = (_pose.M44 == 0 ? pose : _pose, pose); var hand = pose.Translation; var shaft = new Vector3(pose.M21, pose.M22, pose.M23); var right = new Vector3(1, 0, 0);
        if (_held is { } dog) { var on = dog.At + new Vector3(0, .02f, 0); limbs.GripWorld(world, true, on + new Vector3(-.09f, 0, .02f), right, new(0, .6f, .8f), "stick", 4); limbs.GripWorld(world, false, on + new Vector3(.10f, .01f, .02f), right, new(0, .6f, .8f), "stick", 4); return; }
        limbs.GripWorld(world, false, hand, shaft, Vector3.Normalize(new Vector3(.6f, .8f, .1f)), "shaft", _swing > 0 ? 8 : 4);
        if (_brace > .25f && Bites) limbs.GripWorld(world, true, hand + shaft * .20f, shaft, Vector3.Normalize(new Vector3(-.5f, .85f, 0)), "shaft", 5);
        else if (hauls) { float t = _tick % 46 / 46f, along = t < .6f ? .10f + .40f * t / .6f : .50f - .40f * (t - .6f) / .4f; limbs.GripWorld(world, true, _lip + new Vector3(.02f, .06f + .05f * along, along - .02f), new(0, 0, -1), new(-.5f, .85f, 0), "stick", 5); }
        else limbs.GripWorld(world, true, _lip + new Vector3(.02f, .06f, .22f), new(0, 0, -1), new(-.5f, .85f, 0), "loose", 3);
    }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        float b = sight.Blend; world.Hero.Limbs.Draw(scene, world, sight); IceAxe.Draw(scene, Matrix4x4.Lerp(_wasPose, _pose, b), .2f, near: true); var at = Vector3.Lerp(_wasSledge, _sledge, b); SledgeLook.Still(scene, Matrix4x4.CreateRotationX(-.02f) * Matrix4x4.CreateRotationY(-_yawed * MathF.Max(0, 1 - _tick / 50f)) * Matrix4x4.CreateTranslation(at), _loads);
        // From the sledge around the axe, over the edge and down.
        var line = new List<Vector3> { at + new Vector3(0, .40f, -1.8f) }; if (Bites && _swing == 0) line.Add(_axe + new Vector3(-.03f, .10f, .05f)); float quiver = Coming ? .006f * MathF.Sin(sight.Tick * 2.4f) : 0; line.Add(_lip + new Vector3(quiver, .05f, .12f)); line.Add(_lip + new Vector3(quiver, -.02f, -.04f)); int last = 2; foreach (var d in Dogs) if (d.Now == State.Hangs) last = Math.Max(last == 2 ? 0 : last, d.Knot);
        for (int k = 0; k < 3; k++) if (Under(k) > .05f) line.Add(Vector3.Lerp(_wasKnot[k], _knot[k], b)); if (Under(2) > .05f) { var end = line[^1]; line.Add(end + new Vector3(.03f, -.35f, .02f)); line.Add(end + new Vector3(-.02f, -.62f, .05f)); } Cord.Draw(scene, Bent(line), .010f, -_pull);
        foreach (var d in Dogs) if (d.Now == State.Hangs) { var hook = Under(d.Knot) > .05f ? Vector3.Lerp(_wasKnot[d.Knot], _knot[d.Knot], b) : _lip; Cord.Draw(scene, [hook, Vector3.Lerp(d.Was, d.At, d.Pull > 0 ? 1 : b)], .006f); }
    }
    // Hemp does not fold like wire: every corner becomes a bend.
    private static List<Vector3> Bent(List<Vector3> line)
    {
        for (int turn = 0; turn < 2; turn++) { var soft = new List<Vector3> { line[0] }; for (int i = 1; i < line.Count - 1; i++) { Vector3 Near(Vector3 to) { var way = to - line[i]; float far = way.Length(); return line[i] + way * MathF.Min(.25f, (turn == 0 ? .12f : .04f) / MathF.Max(.01f, far)); } soft.Add(Near(line[i - 1])); soft.Add(Near(line[i + 1])); } soft.Add(line[^1]); line = soft; } return line;
    }
    public override IEnumerable<(string, string)> Prompts(World world)
    {
        if (_tick < 34 || _done > 0) yield break; if (!Bites) { yield return ("fire", "Drive the axe into blue ice"); yield break; } if (Coming && _tick < 60 * 25) yield return ("aim", "Lean on the axe!"); else if (Good < .3f) yield return ("fire", "It is coming loose. Strike again");
        if (_held != null || Aim(world) != null) yield return ("interact", "Pull him up"); else if (!Any()) yield return ("interact", "Haul the trace in");
    }

    public override PlayerCommand Guide(World world)
    {
        if (_done > 0) return default; PlayerCommand At(Vector3 to) => Walk.Toward(world, to);
        if (!Bites || Good < .28f && !Coming && _held == null)
        {
            Vector3 best = _spot; float worth = 99; for (int i = -5; i <= 5; i++) for (int k = 0; k <= 8; k++) { var p = Ground(_spot.X + i * .17f, _lip.Z + .14f + k * .1f); if (new Vector2(p.X - _spot.X, p.Z - _spot.Z).Length() > .95f) continue; float w = Chasm.Loose(p.X, p.Z) + .1f * MathF.Abs(i) * .17f; if (w < worth) (best, worth) = (p, w); }
            return At(best) with { Pressed = _swing == 0 && Length(Spot(world) - best) < .12f ? PlayerButtons.Fire : 0 };
        }
        Hung? to = _held; if (to == null) foreach (var d in Dogs) if (Reachable(d) && (to == null || d.Strap / d.Frays < to.Strap / to.Frays)) to = d; var look = At(to?.At ?? _lip + new Vector3(0, -1, -.6f)); if (Coming && _tick < _next + 4 && _tick > _next - Warn + 12) return look with { Held = PlayerButtons.Aim }; return look with { Held = PlayerButtons.Interact };
    }
}
