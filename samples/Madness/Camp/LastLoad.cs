using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Stand at the back of a loaded sledge that men pull, because the dogs refuse to. It has weight: it swings out in turns, throws its load when it goes
/// over ice too fast, and the dogs that got loose want to tear at what lies on it.
/// </summary>
/// <param name="way">Points to pass. The last one is the end.</param>
internal sealed class LastLoad(Vector3[] way) : Role
{
    public const float Shout = 9;
    /// <summary>One loose dog, and how often it has been frightened.</summary>
    internal sealed class Stray(Dog dog) { public Dog Dog { get; } = dog; public int Flees, Bold; public bool Hangs, Gone; public float Side; }

    /// <summary>How well the load is lashed down, from 1 to 0. At 0 it lies in the snow.</summary>
    public float Lash { get; private set; } = 1;
    /// <summary>How far the sledge leans, in radians to the right, and how far the load has moved to one side.</summary>
    public float Lean { get; private set; }
    public float Shift { get; private set; }
    public float Speed { get; private set; }
    public int Flares { get; private set; } = 3;
    public IReadOnlyList<Stray> Strays => _strays;
    /// <summary>The share of the way that lies behind, from 0 to 1.</summary>
    public float Share => _whole <= 0 ? 0 : Math.Clamp(1 - Left() / _whole, 0, 1);
    /// <summary>The load moved by itself.</summary>
    public bool Moved { get; private set; }

    private readonly List<Stray> _strays = []; private readonly List<Vector3> _ice = []; private Vector3 _at, _before; private float _wasLean, _wasHeading, _heading, _was, _swing, _whole, _ride; private Vector3 _left; private int _next, _wave, _voice, _tie, _down, _sat, _stuck, _pace; private Vector3 _flare; private int _burns; private Being[] _men = [];
    private static readonly float[] Waves = [.16f, .36f, .60f, .80f];

    private float Left() { float sum = 0; var from = _at; for (int i = _next; i < way.Length; i++) { sum += Flat(way[i] - from); from = way[i]; } return sum; }
    private static float Flat(Vector3 v) => MathF.Sqrt(v.X * v.X + v.Z * v.Z);
    private Vector3 Ahead => Direction(_heading, 0);

    /// <summary>Before anyone pushes it stands on the way with the men and the dogs around it.</summary>
    internal sealed class Waiting : Place
    {
        public LastLoad? Haul { get; set; }
        public override void Lay(World world, Level level) { }
        public override void Tick(World world) { if (Haul != null && world.Role != Haul) Haul.Strain(world); }
        public override void Draw(Scene scene, World world, in Sight sight) { if (Haul != null && world.Role != Haul) Haul.Stand(scene, world, sight); }
    }

    public override void Begin(World world)
    {
        if (_whole == 0) Ready(world, world.Hero.Feet); world.Hero.Yaw = _heading; world.Hero.Eye = _at - Scale(Ahead, 1.9f) + new Vector3(0, 1.72f, 0); foreach (var man in _men) man.Act("haul");
    }
    /// <summary>Put the sledge, the load, the men and the dogs on their places.</summary>
    /// <param name="start">Where the one stands who will push it.</param>
    public void Ready(World world, Vector3 start)
    {
        _at = _before = world.Level.Floor(start); _heading = MathF.Atan2(way[0].X - _at.X, -(way[0].Z - _at.Z)); _was = 0; _wasHeading = _heading; _whole = Left(); _at = _before = _left = world.Level.Floor(_at + Scale(Ahead, 1.9f), 3, 8); _ride = _at.Y; world.Find<OldOne>("load")?.Put(Load - new Vector3(0, .06f, 0), _heading);
        // Hard ridges of ice lie across the straight way, a little to one side each time.
        var from = _at; int n = 0; foreach (var to in way) { var step = to - from; float far = Flat(step); var side = new Vector3(-step.Z / far, 0, step.X / far); if (n > 0 && n < way.Length - 1) foreach (float t in (ReadOnlySpan<float>)[.3f, .8f]) { float off = ((n * 7 + (t > .5f ? 3 : 0)) % 5 - 2) * .75f; var at = world.Level.Floor(from + Scale(step, t) + Scale(side, off), 4, 8); _ice.Add(at); } from = to; n++; }
        foreach (var at in _ice) world.Level.Solid([RigidShape.Sphere(1.0f)], at - new Vector3(0, .55f, 0), null, Stuff.Ice);
        _men = [.. new[] { "lake", "atwood", "moulton", "carroll" }.Select(world.Find<Person>).OfType<Person>()]; Team(world); Tie(world);
    }

    // The team that should have pulled it stands on a line beside the way, as far from the load as the line lets it.
    private Vector3 _stake; private readonly List<Dog> _tied = []; private int _chewed, _loose = -1;
    private void Tie(World world)
    {
        world.Beings.RemoveAll(b => b.Id.StartsWith("team-", StringComparison.Ordinal)); var side = new Vector3(-Ahead.Z, 0, Ahead.X); _stake = world.Level.Floor(_at + Scale(Ahead, 18) + Scale(side, 3.5f), 4, 8);
        for (int i = 0; i < 4; i++) _tied.Add((Dog)world.Bring(new Dog($"team-{i}", world.Level.Floor(Lead(i), 4, 8), _heading) { Coat = 1 + i }));
    }
    /// <summary>Where the line of a dog ends: straight away from the load, and it throws itself into it again and again.</summary>
    private Vector3 Lead(int i) { var off = _stake - _at; off.Y = 0; off = Scale(off, 1 / MathF.Max(.5f, Length(off))); var side = new Vector3(-off.Z, 0, off.X); float spread = (i - 1.5f) * .95f; return _stake + Scale(off, 2.1f + .3f * (i % 2)) + Scale(side, spread); }
    private void Strain(World world)
    {
        if (_tied.Count == 0) return; float near = Flat(_stake - _at); for (int i = 0; i < 4; i++)
        {
            var dog = _tied[i]; if (i == 1 && _loose >= 0) { if (world.Tick - _loose == 40) world.Say("bark", dog.Head, who: dog.Id); continue; }
            // The second one has found out that a line can be bitten through.
            bool bites = i == 1 && near < 17; float tug = .10f * MathF.Max(0, SinCos(world.Tick * .13 + i * 1.9).Sin) * MathF.Min(1, 8 / MathF.Max(1, near)); var away = Lead(i); var to = away - _stake; to.Y = 0; float far = Length(to); var at = _stake + Scale(to, (far - (bites ? .8f : .12f) + tug) / far); double yaw = Math.Atan2(to.X, -to.Z) + (bites ? Math.PI : 0) + (i - 1.5f) * .08; dog.Put(world.Level.Floor(at, 2, 4), (float)yaw); dog.Act(bites ? "bite" : near < 14 ? "pull" : "growl");
            if ((world.Tick + i * 53) % 170 == 0) world.Say(i % 2 == 0 ? "growl" : "bark", dog.Head, who: dog.Id); if (bites && ++_chewed % 30 == 0) world.Say("tug", dog.Head, default, .7f, dog.Id); if (bites && (_chewed > 210 || near < 5.5f)) { _loose = world.Tick; world.Say("tug", dog.Head, default, 1, dog.Id); dog.Act(null); dog.Go(7, world.Level.Floor(_stake + Scale(to, 26 / far) + Scale(Ahead, 8), 6, 12), world.Level.Floor(_stake + Scale(to, 70 / far), 9, 20)); }
        }
    }
    private void Lines(Scene scene, in Sight sight)
    {
        if (_tied.Count == 0 || Vector3.Distance(sight.Eye, _stake) > 90) return; Toys.Rope(scene, _stake - new Vector3(0, .2f, 0), _stake + new Vector3(0, .5f, 0));
        for (int i = 0; i < 4; i++)
        {
            var from = _stake + new Vector3(0, .34f, 0); if (i == 1 && _loose >= 0) { var way = Lead(1) - _stake; Toys.Rope(scene, from, _stake + way * .25f + new Vector3(0, .02f, .05f), _stake + way * .5f + new Vector3(.06f, .02f, 0), _stake + way * .62f + new Vector3(-.05f, .02f, .08f)); continue; }
            var dog = _tied[i]; var ahead = Direction(dog.Yaw, 0); var neck = dog.Feet + new Vector3(0, .50f, 0) + ahead * .26f; bool bites = dog.Doing == "bite"; if (bites) neck = dog.Feet + new Vector3(0, .30f, 0) + ahead * .55f; Toys.Rope(scene, from, Vector3.Lerp(from, neck, .5f) - new Vector3(0, bites ? .14f : .03f, 0), neck);
        }
    }

    private void Team(World world)
    {
        for (int i = 0; i < _men.Length; i++) { var at = _at + Scale(Ahead, 5.2f + i / 2 * 1.9f) + Scale(new Vector3(-Ahead.Z, 0, Ahead.X), i % 2 == 0 ? -.6f : .6f); _men[i].Put(world.Level.Floor(at, 3, 8), _heading); }
        if (world.Role == this && world.Find<Dog>("juno") is { } juno) { var at = _at + Scale(new Vector3(-Ahead.Z, 0, Ahead.X), -3.4f) + Scale(Ahead, 1.5f); juno.Follow(() => at, .5f, 6.5f); }
    }

    public override void Tick(World world, in PlayerCommand command)
    {
        (_wasLean, _wasHeading) = (Lean, _heading); var hero = world.Hero; Turn(world, command); if (_voice > 0) _voice--; if (_burns > 0) _burns--; float dt = World.Dt; bool holds = (command.Held & PlayerButtons.Interact) != 0, pressed = (command.Pressed & PlayerButtons.Interact) != 0;
        if (!Moved && Share > .5f) { Moved = true; Shift = -1; _swing -= .9f; Lash -= .12f; world.Say("creak", Load, default, 1, "load"); world.Speak(Lines04.Moved); }

        // It lies on its side: lift it, while the dogs come closer.
        if (_down > 0)
        {
            Speed = 0; Lean += (MathF.Sign(Lean) * 1.25f - Lean) * .12f; if (holds) { _down--; if (_down % 30 == 0) world.Say("heave", _at, Vector3.UnitY, 1, "hero", "wood"); } if (_down == 0) { (Lean, _swing) = (0, 0); world.Say("land", _at, Vector3.UnitY, 1, "sledge", "snow"); }
        }
        else
        {
            // The men pull as long as somebody pushes. Heels in the snow brake it, and a heavy load answers late.
            float push = (float)command.MoveY, want = push > .1f ? 2.6f + 3.0f * push : push < -.1f ? 0 : 2.3f, hold = push < -.1f ? 3.4f : want > Speed ? .75f : .5f; int hangs = _strays.Count(s => s.Hangs); want *= 1 - .16f * hangs; Speed += Math.Clamp(want - Speed, -hold * dt, hold * dt);
            float turn = ((float)command.MoveX * .72f + Shift * .16f) * MathF.Min(1, Speed / 1.6f) + (hangs > 0 ? .1f * MathF.Sign(_strays.First(s => s.Hangs).Side) : 0); _was += (turn - _was) * .06f; if (_was is > 2 or < -2) _was = 0; _heading += _was * dt; hero.Yaw += _was * dt;
            // Out of a turn it leans, and beyond half a radian it goes over.
            float lean = -_was * Speed * .13f + Shift * .13f; _swing += ((lean - Lean) * 22 - _swing * 4.2f) * dt; Lean += _swing * dt; if (MathF.Abs(Lean) > .52f) { _down = 150; Lash -= .3f; world.Say("slam", _at, Vector3.UnitY, 1, "sledge", "snow"); world.Say("tumble", _at, Vector3.UnitY, 1, "sledge", "wood"); }
            // Tie it down again: that needs both hands and a sledge that stands.
            bool can = Speed < .35f && (Shift != 0 || Lash < .95f) && Near(world, 4) == null; if (can && holds) { double off = _heading - hero.Yaw; off -= Math.Round(off / Math.Tau) * Math.Tau; hero.Yaw += off * .06; hero.Pitch += (-.40 - hero.Pitch) * .06; if (++_tie % 24 == 0) world.Say("rope", Load, Vector3.UnitY, 1, "hero", "rope"); if (_tie > 130) { (_tie, Shift) = (0, 0); Lash = MathF.Min(1, Lash + .45f); world.Say("knot", Load, Vector3.UnitY, 1, "hero", "rope"); } } else _tie = Math.Max(0, _tie - 2);
            if (!can && pressed && _voice == 0) { _voice = 80; Frighten(world, hero.Eye, Shout, false); world.Say("shout", hero.Eye, hero.Forward, 1, "hero"); hero.Noise = 20; }
        }
        if ((command.Pressed & PlayerButtons.Fire) != 0 && Flares > 0 && _burns < 60 * 10) { Flares--; _threw = 0; _burns = 60 * 14; var to = _at + Scale(hero.Forward with { Y = 0 }, 11); _flare = world.Level.Floor(to, 4, 10); world.Say("shot", hero.Eye, hero.Forward, 1, "hero", "flare"); world.Say("land-flare", _flare); }
        if (_burns > 0 && _burns % 20 == 0) Frighten(world, _flare, 12, true);

        _before = _at; var step = Scale(Ahead, Speed * dt); var next = world.Level.Floor(_at + step, 3, 8);
        foreach (var ice in _ice) { var off = next + Scale(Ahead, 1.4f) - ice; if (Flat(off) < 1.05f && Speed > 1.6f && _stuck == 0) { float side = off.X * -Ahead.Z + off.Z * Ahead.X; _stuck = 50; _swing += (side > 0 ? 1 : -1) * (.5f + Speed * .32f); Lash -= .025f * Speed; Speed *= .45f; world.Say("slam", ice, Vector3.UnitY, .6f, "sledge", "ice"); } }
        // Both runners cut the snow behind the men.
        if (_stuck > 0) _stuck--; _at = next; if (_down == 0 && Flat(_at - _left) > .45f) { var side = new Vector3(-Ahead.Z, 0, Ahead.X); foreach (float x in (ReadOnlySpan<float>)[-.55f, .55f]) { var from = _left + Scale(side, x); world.Say("print", from, _at + Scale(side, x) - from, 1, "sledge", "runner"); } _left = _at; } if (Speed > .4f && ++_pace % 22 == 0) world.Say("slide", _at, Ahead, Speed / 5, "sledge", "snow");
        while (_next < way.Length && (Flat(way[_next] - _at) < (_next + 1 < way.Length ? 5 : 4) || _next + 1 < way.Length && Flat(way[_next + 1] - _at) < Flat(way[_next + 1] - way[_next]))) _next++;
        Pack(world); Team(world); Strain(world); if (world.Find<OldOne>("load") is { } old) old.Put(Load + Scale(Ahead, -.2f) - new Vector3(0, .06f, 0), _heading);

        // Whoever rides behind it sways with it.
        _ride += (_at.Y - _ride) * .2f; hero.Feet = _at with { Y = _ride } - Scale(Ahead, 2.42f); hero.Eye = hero.Feet + new Vector3(0, 1.62f, 0) + Scale(new Vector3(-Ahead.Z, 0, Ahead.X), Lean * .3f); hero.Roll = Lean * .22f; hero.Speed = Speed;
        Hands(world, holds);
        if (Lash <= 0) { world.Lose("the load"); return; }
        if (_next >= way.Length) { if (Lash > .7f) world.Know("night.whole"); if (Flares > 0) world.Know($"night.flares.{Flares}"); foreach (var s in _strays) if (!s.Gone) s.Dog.Go(6, world.Level.On(_at.X + 60, _at.Z - 40)); foreach (var man in _men) man.Act(null); world.Beings.RemoveAll(b => b.Id.StartsWith("team-", StringComparison.Ordinal)); _tied.Clear(); hero.Roll = 0; world.Be(new Walk()); }
    }
    // Two hands on the bar: arms that push, brake, give way in a turn, lift the sledge and lash the load.
    private int _threw = 99; private float _strain;
    private void Hands(World world, bool holds)
    {
        var limbs = world.Hero.Limbs; var pose = Matrix4x4.CreateRotationZ(-Lean) * Matrix4x4.CreateRotationY(-_heading) * Matrix4x4.CreateTranslation(_at with { Y = _ride }); var side = Vector3.TransformNormal(Vector3.UnitX, pose); var up = Vector3.TransformNormal(Vector3.UnitY, pose); _strain += ((holds ? 1 : 0) - _strain) * .1f; if (_threw < 99) _threw++;
        if (_down > 0) { float pull = _strain * (.05f + .02f * SinCos(world.Tick * .5).Sin); foreach (int s in (ReadOnlySpan<int>)[-1, 1]) limbs.GripWorld(world, s < 0, world.Hero.Eye + Scale(Ahead, .46f - .12f * _strain) + new Vector3(0, -.44f + pull * 2, 0) + Scale(side with { Y = 0 }, s * .17f), side * -s, Vector3.UnitY * .5f - Ahead, "stick", 1.4f); return; }
        if (_tie > 6) { float turn = _tie * .16f; foreach (int s in (ReadOnlySpan<int>)[-1, 1]) limbs.Reach(s < 0, new(s * (.10f + .05f * SinCos(turn + s).Cos), -.20f + .05f * SinCos(turn + s).Sin, -.44f - .04f * SinCos(turn * .5f).Sin), new(-s * .6f, .15f, -1), new(s * .5f, .9f, 0), "pinch", 1.6f); return; }
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
        {
            if (s > 0 && _threw < 34) { float t = _threw / 34f; limbs.Reach(false, new(.24f, t < .4f ? .06f : -.10f, t < .4f ? -.16f : -.60f), new(-.05f, t < .4f ? 1 : -.1f, t < .4f ? .1f : -1), new(.3f, .5f, 1), t < .4f ? "stick" : "open", 2.6f); continue; }
            limbs.GripWorld(world, s < 0, Vector3.Transform(new(s * .30f, 1.22f, 1.80f), pose), side * -s, up * .8f - Ahead * .45f, "bar", 2);
        }
    }
    /// <summary>Where it lies.</summary>
    public Vector3 Load => _at + Scale(new Vector3(-Ahead.Z, 0, Ahead.X), Shift * .16f) + new Vector3(0, .5f, 0);

    // ---- The dogs

    private Stray? Near(World world, float reach) { foreach (var s in _strays) if (!s.Gone && s.Flees == 0 && Flat(s.Dog.Feet - _at) < reach) return s; return null; }

    // A voice works on a dog twice. Fire always works.
    private void Frighten(World world, Vector3 from, float reach, bool fire)
    {
        foreach (var s in _strays)
        {
            var to = s.Dog.Feet - from; to.Y = 0; float far = Length(to); if (s.Gone || s.Flees > 0 || far > reach || !fire && Dot(to, world.Hero.Forward) < .45f * far) continue; if (!fire && s.Bold >= 2) { world.Say("growl", s.Dog.Head, who: s.Dog.Id); continue; }
            s.Hangs = false; s.Bold++; s.Flees = fire ? 60 * 9 : 60 * 5; world.Say("yelp", s.Dog.Head, who: s.Dog.Id);
        }
    }

    private void Pack(World world)
    {
        if (_wave < Waves.Length && Share > Waves[_wave])
        {
            for (int i = 0; i < Math.Min(3, _wave + 1); i++) { float side = (i + _wave) % 2 == 0 ? 1 : -1; var at = _at + Scale(new Vector3(-Ahead.Z, 0, Ahead.X), side * (20 + 3 * i)) + Scale(Ahead, 9 - 7 * i); var dog = new Dog($"stray-{_strays.Count}", world.Level.Floor(at, 4, 10), _heading); world.Bring(dog); _strays.Add(new(dog) { Side = side }); world.Say("bark", dog.Head, who: dog.Id); }
            _wave++;
        }
        foreach (var s in _strays)
        {
            if (s.Gone) continue; var beside = _at + Scale(new Vector3(-Ahead.Z, 0, Ahead.X), s.Side * .95f) + Scale(Ahead, .7f - 1.1f * (s.Dog.Id[^1] % 3));
            if (s.Flees > 0) { s.Flees--; var away = s.Dog.Feet - _at; away.Y = 0; float far = Length(away); if (far < 24) s.Dog.Go(6.5f, world.Level.Floor(s.Dog.Feet + Scale(away, 3 / MathF.Max(.1f, far)), 3, 8)); if (s.Bold >= 4) { s.Gone = true; s.Dog.Act(null); } continue; }
            float left = Flat(beside - s.Dog.Feet); if (s.Hangs) { s.Dog.Put(world.Level.Floor(beside, 2, 4), _heading - s.Side * 1.4f); Lash -= .035f * World.Dt; _swing += s.Side * .28f * World.Dt; if (world.Tick % 40 == 0) world.Say("tug", s.Dog.Head, default, 1, s.Dog.Id); continue; }
            if (left < 1) { s.Hangs = true; s.Dog.Act("bite"); world.Say("growl", s.Dog.Head, who: s.Dog.Id); } else { s.Dog.Go(6.4f, world.Level.Floor(beside, 3, 8)); s.Dog.Act("run"); if ((world.Tick + s.Dog.Id[^1] * 31) % 110 == 0) world.Say("bark", s.Dog.Head, who: s.Dog.Id); }
        }
    }

    public override IEnumerable<(string, string)> Prompts(World world)
    {
        if (_down > 0) { yield return ("interact", "Lift the sledge"); yield break; } if (_sat++ < 0) yield break;
        if (Speed < .35f && (Shift != 0 || Lash < .95f) && Near(world, 4) == null) yield return ("interact", "Lash the load down"); else if (Near(world, 14) != null) yield return ("interact", "Shout"); if (Near(world, 14) != null && Flares > 0) yield return ("fire", "Flare"); if (world.Tick < 600) yield return ("move", "Push, steer and brake");
    }

    // ---- The one who plays by itself

    public override PlayerCommand Guide(World world)
    {
        if (_down > 0) return new(Held: PlayerButtons.Interact); if (_next >= way.Length) return default; var dog = _strays.Where(s => !s.Gone && s.Flees == 0).OrderBy(s => Flat(s.Dog.Feet - world.Hero.Feet)).FirstOrDefault(); float near = dog == null ? 99 : Flat(dog.Dog.Feet - world.Hero.Feet);
        if (Shift != 0 && near > 14) return new(MoveY: -1, Held: Speed < .35f ? PlayerButtons.Interact : 0);
        // Around the ice, and slower in turns.
        var goal = way[_next]; foreach (var ice in _ice) { var off = ice - _at; float along = Dot(off, Ahead), side = off.X * -Ahead.Z + off.Z * Ahead.X; if (along is > 0 and < 9 && MathF.Abs(side) < 1.9f) goal = ice + Scale(new Vector3(-Ahead.Z, 0, Ahead.X), side > 0 ? -2.6f : 2.6f); }
        double turn = Math.Atan2(goal.X - _at.X, -(goal.Z - _at.Z)) - _heading; turn -= Math.Round(turn / Math.Tau) * Math.Tau; double steer = Math.Round(Math.Clamp(turn * 1.6, -1, 1), 3); var eyes = Walk.Toward(world, near < 14 ? dog!.Dog.Feet : _at + Scale(Ahead, 8));
        bool sees = Math.Abs(eyes.LookX) < .03; return eyes with { MoveX = steer, MoveY = Math.Abs(turn) > .5 ? 0 : .8, Pressed = near < Shout && sees && dog!.Bold < 2 && _voice == 0 ? PlayerButtons.Interact : near < 8 && dog!.Bold >= 2 && Flares > 0 && _burns == 0 ? PlayerButtons.Fire : 0 };
    }

    // ---- The look

    private static (Finish, Mesh Mesh)[]? _sledge;
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        Stand(scene, world, sight); world.Hero.Limbs.Draw(scene, world, sight); if (_burns > 0) sight.Lights.Add(LocalLight.Point(_flare + new Vector3(0, .5f, 0), new Vector3(1, .2f, .08f) * 60, 22, shadows: true));
    }
    private void Stand(Scene scene, World world, in Sight sight)
    {
        if (_sledge == null)
        {
            var m = new Maker(); var wood = Maker.Tone(0x9a7a52); foreach (float x in (ReadOnlySpan<float>)[-.55f, .55f]) { m.Beam(Finish.Timber, new(x, .08f, 1.9f), new(x, .08f, -1.7f), .07f, .05f, wood).Beam(Finish.Timber, new(x, .08f, -1.7f), new(x, .5f, -2.3f), .07f, .05f, wood).Beam(Finish.Timber, new(x, .42f, 1.7f), new(x, .42f, -1.9f), .06f, .06f, wood).Beam(Finish.Timber, new(x * .9f, .1f, 1.7f), new(x * .8f, 1.22f, 1.80f), .05f, .05f, wood); for (int i = 0; i < 5; i++) m.Beam(Finish.Timber, new(x, .08f, 1.5f - i * .75f), new(x, .42f, 1.5f - i * .75f), .05f, .05f, wood); }
            for (int i = 0; i < 12; i++) m.Beam(Finish.Timber, new(-.62f, .46f, 1.65f - i * .3f), new(.62f, .46f, 1.65f - i * .3f), .11f, .03f, wood); m.Beam(Finish.Timber, new(-.50f, 1.22f, 1.80f), new(.50f, 1.22f, 1.80f), .032f, .032f, wood);
            _sledge = m.Done(false); foreach (var (_, mesh) in _sledge) mesh.Drawn();
        }
        Lines(scene, sight); var at = Vector3.Lerp(_before, _at, sight.Blend); var pose = Matrix4x4.CreateRotationZ(-float.Lerp(_wasLean, Lean, sight.Blend)) * Matrix4x4.CreateRotationY(-float.Lerp(_wasHeading, _heading, sight.Blend)) * Matrix4x4.CreateTranslation(at); foreach (var (finish, mesh) in _sledge) scene.Batches.Add(new(mesh, [new(pose, Vector4.One)]) { Id = $"haul-{finish}" });
        foreach (var ice in _ice) scene.Batches.Add(new(Hump, [new(Matrix4x4.CreateRotationY(ice.X * 1.7f + ice.Z) * Matrix4x4.CreateTranslation(ice), Vector4.One)]) { Id = "haul-ice", StaticTransforms = true });
        Ropes(scene, world, pose, sight);
    }
    // Two ropes over the load. One hangs loose when the load has moved, and lies in the hands of whoever ties it.
    private void Ropes(Scene scene, World world, Matrix4x4 pose, in Sight sight)
    {
        bool loose = Shift != 0 || Lash < .95f;
        foreach (float z in (ReadOnlySpan<float>)[-.55f, .62f])
        {
            var points = new Vector3[13]; bool slack = loose && z > 0; for (int i = 0; i < points.Length; i++) { var (s, c) = MathF.SinCos(MathF.PI * i / 12); float sag = slack ? .10f * MathF.Sin(i * 1.3f) : 0; points[i] = Vector3.Transform(new(-.62f * c, .46f + (1 - MathF.Pow(MathF.Abs(c), 1.35f)) * High(z) - (slack ? .25f * s : 0), z + sag), pose); }
            if (slack && _tie > 6) { var limbs = world.Hero.Limbs; points = [points[0], points[1], Vector3.Transform(Vector3.Zero, limbs.Hand(world, true, sight)), Vector3.Transform(Vector3.Zero, limbs.Hand(world, false, sight)), points[^2], points[^1]]; }
            Toys.Rope(scene, points);
        }
        // And one from the bow to the hips of each man.
        for (int i = 0; i < _men.Length; i++) { float x = i % 2 == 0 ? -.6f : .6f, far = -5.1f - i / 2 * 1.9f; Vector3 T(float t) => Vector3.Transform(new(float.Lerp(x * .75f, x, t), float.Lerp(.46f, 1.02f, t) - float.Lerp(.22f, .05f, MathF.Min(1, Speed)) * MathF.Sin(t * MathF.PI), float.Lerp(-2.25f, far, t)), pose); Toys.Rope(scene, T(0), T(.2f), T(.4f), T(.6f), T(.8f), T(1)); }
        static float High(float z) => z < 0 ? .90f : .76f;
    }

    private static Mesh Hump => field ??= Ridge();
    // Plates of hard ice that the pressure has pushed up, with snow in their lee.
    private static Mesh Ridge()
    {
        var points = new List<Vertex>(); var order = new List<uint>(); float H(int a, int b) => Maker.Hash(a * 17 + 5, b * 7 + 3);
        for (int n = 0; n < 9; n++)
        {
            int sides = 5 + n % 3; float wide = .34f + .34f * H(n, 1), thick = .055f + .05f * H(n, 2), round = n / 9f * MathF.Tau; var at = new Vector3(MathF.Cos(round) * .45f * H(n, 3), .02f + .16f * H(n, 4), MathF.Sin(round) * .85f * (.3f + .7f * H(n, 5)));
            var turn = Matrix4x4.CreateFromYawPitchRoll(H(n, 6) * 6, (H(n, 7) - .5f) * .9f, .25f + .6f * H(n, 8)) * Matrix4x4.CreateTranslation(at); var rim = Enumerable.Range(0, sides).Select(i => { float a = (i + .55f * (H(n * 11 + i, 9) - .5f)) / sides * MathF.Tau, r = wide * (.72f + .4f * H(n * 13 + i, 10)); return new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r); }).ToArray();
            Vector3 P(int i, float inner, float y) => Vector3.Transform(new Vector3(rim[i % sides].X * inner, y, rim[i % sides].Y * inner), turn); void Face(params Vector3[] c) { uint f = (uint)points.Count; var normal = Vector3.Normalize(Vector3.Cross(c[1] - c[0], c[2] - c[0])); foreach (var p in c) points.Add(new(p, normal, Vector4.One, default)); for (uint k = 1; k + 1 < c.Length; k++) order.AddRange([f, f + k, f + k + 1]); }
            // Below, side, a broken edge, and the top.
            for (int i = 0; i < sides; i++) { Face(P(i, 1, -thick), P(i, 1.04f, thick * .5f), P(i + 1, 1.04f, thick * .5f), P(i + 1, 1, -thick)); Face(P(i, 1.04f, thick * .5f), P(i, .93f, thick), P(i + 1, .93f, thick), P(i + 1, 1.04f, thick * .5f)); }
            Face([.. Enumerable.Range(0, sides).Reverse().Select(i => P(i, .93f, thick))]);
        }
        return Matter.Dress(new(points.ToArray(), order.ToArray()), Matter.Of("glacier", new(0, .4f, .5f) { Snow = .75f, Hard = .5f, Uneven = 1 }));
    }
}
