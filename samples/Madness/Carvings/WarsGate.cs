using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The end of the wars. The city on land is lost and nobody can fly from it any more. You carry the last light, and two groups wait in the dark, too far
/// apart for one light: those who closed the star with you, and the young ones. Whom you fetch walks behind you, and only the light keeps the arms off
/// them. It does not fill again, and every shot is taken out of it. When you are halfway home the others run after the light, and what drove them comes
/// behind. The gate sinks only while you sing, so it is you who shuts it, and somebody is always still outside.
/// </summary>
internal sealed partial class Wars
{
    private sealed class Soul { public Vector3 At, Before; public int Side, Number; public bool Dead, In, Follows, Runs, Stands; public bool Out => !Dead && !In; }
    private sealed class Grasp { public Vector3 Root, Way; public Vector3? Before; public int Age; public Reach Now = Reach.Curl; public Soul? Prey; }

    private const float Tallness = 8, Wide = 4.2f, Edge = 2.6f; private const int Warns = 74, Beat = 14;
    private readonly List<Soul> _souls = []; private readonly List<Grasp> _grasps = []; private int _side, _turned, _shut, _soon, _toll; private float _mass, _massBefore, _gate, _gateBefore, _shove; private (Vector3 At, double Yaw, float Light, int Side, (Vector3 At, bool Dead)[] Souls)? _halfway; private bool _asked, _stood;
    private static Vector3 Camp(int side) => new(side * 40, 0, -66);
    // What still stands of the city. The roads to the two camps stay open.
    private static readonly (Vector3 At, float Size)[] Ruins = [.. Enumerable.Range(4, 92).Select(i => (At: new Vector3(MathF.Cos(i * 2.399963f) * MathF.Sqrt(i) * 7.6f, 0, -46 + MathF.Sin(i * 2.399963f) * MathF.Sqrt(i) * 6.2f), Size: 2.1f + i % 4 * .55f)).Where(r => r.At.Z < -9 && Roads(r.At) > 5.5f + r.Size)];
    private static float Roads(Vector3 at) { float near = 99; foreach (int side in (int[])[-1, 1]) { near = MathF.Min(near, Vector3.Distance(at, Camp(side)) - 5); for (int i = 0; i <= 20; i++) near = MathF.Min(near, Vector3.Distance(at, Vector3.Lerp(new(0, 0, -3), Camp(side), i / 20f))); } return near; }

    protected override bool Fills => Stage != 4;
    /// <summary>How far the light keeps them off. Held up it reaches further, but then it burns.</summary>
    private float Shine => 3.5f + Charge * 1.5f + (Calls ? 5 : 0);
    private float Under => Tallness * (1 - _gate);
    private string Dusky => $"turned {_turned} mass {_mass:0} gate {_gate:0.00} light {Shine:0.0} {string.Join(" ", _souls.Select(s => $"{(s.Side < 0 ? "k" : "y")}{(s.Dead ? "dead" : s.In ? "in" : $"{s.At.X:0},{s.At.Z:0}")}"))}";
    private (string, string)[] Asks => _shut > 0 ? [] : _asked ? [("aim", "Sing: the gate sinks"), ("fire", "Throw some of the light at it")] : [("aim", "Hold the light up"), ("fire", "Throw some of the light")];

    private void Dusk(World world)
    {
        _souls.Clear(); _grasps.Clear(); (_side, _turned, _shut, _soon, _toll, _mass, _gate, _shove, _asked, _stood) = (0, -1, 0, 260, 1500, -92, 0, 3.4f, false, false); Stand(world, new(0, 0, -4), 0);
        foreach (int side in (int[])[-1, 1]) for (int i = 0; i < (side < 0 ? Math.Max(2, _left) : 4); i++) { var (s, c) = SinCos(i * 1.7 + side); var at = Camp(side) + new Vector3(s * 1.7f + side * 2.4f, 0, c * 1.7f); _souls.Add(new() { Side = side, Number = i, At = at, Before = at }); }
        if (_halfway is not { } half) { world.Aim("The city is lost, and one light is left. It reaches only one side"); return; }
        // Whoever fell at the gate goes on from where the others began to run, with the same ones behind him.
        Stand(world, half.At, half.Yaw); _side = half.Side; Charge = half.Light; for (int i = 0; i < _souls.Count; i++) { var s = _souls[i]; (s.At, s.Dead) = half.Souls[i]; s.Before = s.At; s.Follows = s.Side == _side; } Turn(world);
    }

    // Around what stands, and through the gate but not through its wall.
    private Vector3 Keep(Vector3 was, Vector3 at)
    {
        foreach (var r in Ruins) { float x = at.X - r.At.X, z = at.Z - r.At.Z, far = MathF.Sqrt(x * x + z * z), near = r.Size + .8f; if (far < near && far > .01f) at = new(r.At.X + x / far * near, 0, r.At.Z + z / far * near); }
        foreach (var g in _grasps) { float x = at.X - g.Root.X, z = at.Z - g.Root.Z, far = MathF.Sqrt(x * x + z * z); if (far is < 2.8f and > .01f) at = new(g.Root.X + x / far * 2.8f, 0, g.Root.Z + z / far * 2.8f); }
        bool open = Under > 2.1f; if (MathF.Abs(at.Z) < Edge && (MathF.Abs(at.X) > Wide || !open)) { if (MathF.Abs(was.X) <= Wide && open) at.X = Math.Clamp(at.X, -Wide, Wide); else at.Z = was.Z > 0 ? Edge : -Edge; }
        return at.Z > 0 ? new(Math.Clamp(at.X, -7, 7), 0, MathF.Min(at.Z, 17)) : new(Math.Clamp(at.X, -56, 56), 0, MathF.Max(at.Z, -86));
    }
    private void Tread(World world, in PlayerCommand command)
    {
        var was = world.Hero.Feet - O; bool leads = _souls.Any(s => s.Follows && s.Out); Glide(world, command, Calls ? 2.6f : leads ? 3.8f : 5.4f, at => Keep(was, at)); if (Calls && _turned < 0) Charge = MathF.Max(0, Charge - .20f * World.Dt);
    }
    private void Turn(World world)
    {
        _turned = 0; foreach (var s in _souls) if (!s.Follows) s.Runs = true; world.Say("spawn", O + new Vector3(0, 6, _mass), Vector3.UnitZ, 1.5f, "spawn"); world.Play("danger", 1); world.Aim("The others run after your light, and it comes behind them", O);
    }
    private void Step(Soul s, Vector3 to, float pace)
    {
        if (s.At.Z < -Edge && to.Z > -Edge && MathF.Abs(s.At.X) > 3) to = new(0, 0, -4); var way = to - s.At; way.Y = 0; float far = Length(way); if (far < .1f) return; s.At = Keep(s.At, s.At + Scale(way, MathF.Min(1, pace * World.Dt / far)));
    }
    private void Lost(World world, Soul s) { s.Dead = true; world.Say("headless", O + s.At + new Vector3(0, 1.6f, 0), default, 1, "kin"); }

    private void Flee(World world)
    {
        var hero = world.Hero.Feet - O; foreach (var s in _souls) s.Before = s.At;
        if (_shut > 0) { After(world); return; }
        // They call from the dark, one side after the other.
        if (_turned < 0 && Since % 190 == 60) { int side = Since / 190 % 2 == 0 ? -1 : 1; if (side != _side && _souls.Any(s => s.Side == side && s.Out)) world.Say("afraid", O + Camp(side) + new Vector3(0, 2, 0), default, 1, "kin", side < 0 ? "star" : "young"); }
        if (_side == 0) foreach (var s in _souls) if (s.Out && Length(s.At - hero) < 8)
                { _side = s.Side; foreach (var k in _souls) k.Follows = k.Side == _side; _soon = Math.Min(_soon, 90); world.Say("join", O + s.At, default, 1, "kin"); world.Aim("Lead them to the gate. They are safe only in the light", O); break; }
        if (_turned < 0 && (_side != 0 && (hero.Z > -30 || hero.X * _side < -2) || Since > 5400)) { _halfway = (hero, world.Hero.Yaw, MathF.Max(2, Charge), _side, [.. _souls.Select(s => (s.At, s.Dead))]); Turn(world); }
        Vector3 before = hero; foreach (var s in _souls)
        {
            if (s.Dead) continue; if (s.In) { Step(s, new(s.Side * (3.6f + s.Number % 2 * 1.9f), 0, 9 + s.Number * 1.7f), 3); continue; }
            // One behind the other, as they are carved.
            if (s.Follows) { if (Length(before - s.At) > 1.9f) Step(s, before, 4.5f); before = s.At; if (hero.Z > 4 && s.At.Z > -8) Step(s, new(0, 0, 6), 1.5f); }
            else if (s.Runs)
            {
                // The last of them does not come in. It turns round, so that the others can.
                if (s.Stands || !_stood && s.Number == Last && (s.At.Z - _mass < 11 || s.At.Z > -9)) { if (!s.Stands) { s.Stands = _stood = true; world.Say("stand", O + s.At, -Vector3.UnitZ, 1, "kin"); } } else Step(s, new(0, 0, 6), 5.2f - s.Number * .45f);
            }
            if (s.At.Z > Edge) { s.In = true; world.Say("safe", O + s.At, default, 1, "kin"); }
        }
        Arms(world, hero); if (_turned >= 0) Close(world, hero);
    }
    private int Last { get { int last = -1; foreach (var s in _souls) if (s.Runs && !s.Dead) last = Math.Max(last, s.Number); return last; } }

    private Vector3 Tip(Grasp g)
    {
        var up = g.Root + new Vector3(0, 7.4f, 0) - Scale(g.Way, 3); var low = g.Root + new Vector3(0, -3, 0);
        return g.Now switch { Reach.Curl => Exact.Lerp(low, up, MathF.Min(1, g.Age / 40f)), Reach.Strike => g.Age < Beat ? Exact.Lerp(up, g.Root + Scale(g.Way, 11) + new Vector3(0, 1.2f, 0), g.Age / (float)Beat) : Exact.Lerp(g.Root + Scale(g.Way, 11) + new Vector3(0, 1.2f, 0), low, (g.Age - Beat) / 50f), _ => Exact.Lerp(up, low, g.Age / 34f) };
    }
    private void Arms(World world, Vector3 hero)
    {
        if (--_soon <= 0 && hero.Z < -7 && _grasps.Count < 4)
        {
            // Mostly it wants those who walk outside the light, and sometimes the one who carries it.
            Soul? prey = null; float far = 0; foreach (var s in _souls) if (s.Follows && s.Out && s.At.Z < -6 && Length(s.At - hero) + s.Number * .1f > far) (prey, far) = (s, Length(s.At - hero)); if (prey != null && _grasps.Count(g => g.Prey != null) > _grasps.Count(g => g.Prey == null)) prey = null;
            var at = prey?.At ?? hero; var (sin, cos) = SinCos(world.Hero.Yaw); float aside = Clock % 2 == 0 ? 9 : -9; Rise(world, at + new Vector3(cos * aside + sin * 2, 0, sin * aside - cos * 2), prey); _soon = _side == 0 ? 230 : _turned >= 0 ? 90 : 120;
        }
        // Those who wait have no light at all.
        if (_turned < 0 && --_toll <= 0) { _toll = 1100; foreach (var s in _souls) if (s.Out && !s.Follows && s.Side != (hero.X < 0 ? -1 : 1) && s.Number > 0) { Rise(world, s.At + new Vector3(-s.Side * 4, 0, -8), s); break; } }
        foreach (var g in _grasps)
        {
            g.Age++; var at = g.Prey?.At ?? hero; var way = at - g.Root; way.Y = 0; if (g.Now == Reach.Curl && g.Age < Warns - 12) g.Way = Scale(way, 1 / MathF.Max(.1f, Length(way)));
            if (g.Now == Reach.Curl && g.Age >= Warns)
            {
                bool shy = g.Prey != null ? Length(g.Prey.At - hero) < Shine : Calls && Charge > .3f; g.Age = 0; g.Now = shy ? Reach.Cut : Reach.Strike; world.Say(shy ? "shy" : "lash", O + g.Root + new Vector3(0, 4, 0), g.Way, 1, "spawn");
            }
            else if (g.Now == Reach.Strike && g.Age is > 4 and <= Beat + 2)
            {
                var tip = Tip(g) with { Y = 0 }; bool met = false; foreach (var s in _souls) if (s.Out && Length(s.At - tip) < 1.7f && Length(s.At - hero) >= Shine) { Lost(world, s); met = true; break; }
                if (!met && Length(hero - tip) < 1.6f) { Harm(world, .30f, O + g.Root, 8); met = true; } if (met) g.Age = Beat + 3;
            }
        }
        _grasps.RemoveAll(g => g.Now == Reach.Strike && g.Age > Beat + 50 || g.Now == Reach.Cut && g.Age > 34);
    }
    private void Rise(World world, Vector3 root, Soul? prey) { root.Y = 0; root.Z = MathF.Min(root.Z, -5); _grasps.Add(new() { Root = root, Prey = prey }); world.Say("curl", O + root, Vector3.UnitY, 1, "spawn"); }

    private void Close(World world, Vector3 hero)
    {
        _turned++; bool held = _souls.Any(s => s.Stands && !s.Dead); float pace = held ? 2.6f : 6.2f; _mass += pace * World.Dt; if (hero.Z < 1 && _turned < 1500) _mass = MathF.Min(_mass, MathF.Max(-92, hero.Z - 9));
        if (_turned % 24 == 0) world.Say("crawl", O + new Vector3(0, 3, _mass), Vector3.UnitZ, Math.Clamp(1 + _mass / 80, 0, 1), "spawn"); foreach (var s in _souls) if (s.Out && s.At.Z < _mass + 1) Lost(world, s);
        if (hero.Z > 1.5f && !_asked) { _asked = true; world.Aim("Sing, and the gate sinks. They are still coming", O); }
        if (Calls && hero.Z > Edge) { _gate = MathF.Min(1, _gate + World.Dt / 3.2f); if (Clock % 5 == 0) world.Say("gate", O + new Vector3(0, Under, 0), -Vector3.UnitY, _gate, "stone"); }
        if (_gate >= 1) { world.Play("", 0); _shut = 1; _mass = -3; world.Say("shut", O + new Vector3(0, 1, 0), -Vector3.UnitY, 1, "stone"); world.Aim("The gate is shut"); return; }
        if (_mass > -1.5f) { world.Aim("It is through the gate"); Harm(world, 2, O + new Vector3(hero.X, 0, hero.Z - 3), 3); }
    }
    // Nothing is to do here but to stand before it.
    private void After(World world)
    {
        _shut++; foreach (var s in _souls) if (s.In) Step(s, new(s.Side * (3.6f + s.Number % 2 * 1.9f), 0, 9 + s.Number * 1.7f), 3); if (_shut is 100 or 134 or 168 or 292 or 326) world.Say("knock", O + new Vector3(1.4f, 1.8f, 0), Vector3.UnitZ, _shut < 200 ? 1 : .55f, "kin");
        if (_shut == 350) world.Play("grief", .5f); if (_shut == 190) world.Aim("Someone is still out there"); if (_shut > 520) Next(world);
    }

    // The shot is a piece of the light.
    private Vector3 Spend(World world, Vector3 from, Vector3 way)
    {
        var eye = from - O; float far = 60; Grasp? arm = null; foreach (var g in _grasps) if (g.Now != Reach.Cut && Meets(eye, way, Tip(g), 1.7f) is >= 0 and var t && t < far) (far, arm) = (t, g); var at = from + Scale(way, far);
        if (arm != null) { arm.Now = Reach.Cut; arm.Age = 0; world.Say("cut", at, way, 1, "spawn"); return at; }
        if (_turned >= 0 && way.Z < -.5f && _gate < 1) { float to = (eye.Z - _mass) / -way.Z; if (to is > 0 and < 60) { at = from + Scale(way, to); _mass -= _shove; _shove *= .7f; world.Say("star", at, way, .8f, "spawn", "1"); } }
        return at;
    }

    private PlayerCommand Shepherd(World world)
    {
        var hero = world.Hero.Feet - O; var up = new Vector3(0, Tall, 0); if (_shut > 0) return Walk.Toward(world, O + new Vector3(0, 2, 0));
        if (_turned >= 0 && hero.Z > 4.5f) { bool done = !_souls.Any(s => s.Out && !s.Stands); var look = Walk.Toward(world, O + new Vector3(0, 2.4f, -20)); return _mass > -30 && _shove > 1.5f && Ready && _gate < .1f && world.Hero.Forward.Z < -.9f ? look with { Pressed = PlayerButtons.Fire } : _gate > 0 || done || _mass > -24 ? look with { Held = PlayerButtons.Aim } : look; }
        foreach (var g in _grasps) if (g.Now == Reach.Curl && g.Age > 22 && (g.Prey == null || g.Prey.Follows && Length(g.Prey.At - hero) >= Shine)) { if (Charge < 2.5f) return Walk.Toward(world, O + new Vector3(0, 2, 6)) with { Held = PlayerButtons.Aim, MoveY = 1 }; var tip = O + Tip(g); var aim = Walk.Toward(world, tip); return Meets(world.Hero.Eye - O, world.Hero.Forward, Tip(g), 1.1f) >= 0 && Ready ? aim with { Pressed = PlayerButtons.Fire } : aim; }
        var to = _side == 0 ? Camp(-1) : MathF.Abs(hero.X) > 3 && hero.Z < -Edge ? new Vector3(0, 0, -4) : new(0, 0, 7); return Walk.Toward(world, O + to + up) with { MoveY = 1 };
    }

    // ---- The picture. Night: what burns, one light, and black behind it.

    private static readonly EnvironmentMap Dark = EnvironmentMap.Bake(16, 8, [.. Enumerable.Range(0, 128).Select(i => Vector3.Lerp(new(.030f, .036f, .050f), new(.050f, .026f, .012f), i / 16 / 7f))]);
    private static readonly (Vertex[], uint[]) Wall = Gatehouse(), Leaf = new Living.Shape().Turned(Matrix4x4.Identity, s => { s.Plate(Living.Shape.Box(new(-5, 0), new(5, Tallness)), new(0, 4), -.5f, .5f, .12f, Living.Bare); foreach (int k in (int[])[0, 1]) s.Turned(Matrix4x4.CreateTranslation(0, -4, 0) * Matrix4x4.CreateRotationY(k * MathF.PI) * Matrix4x4.CreateTranslation(0, 4, 0), t => { t.Plate(Living.Shape.Box(new(-4.6f, .4f), new(4.6f, 7.6f)), new(0, 4), .4f, .62f, .10f, Living.Ochre * new Vector4(.6f, .6f, .6f, 1)); t.Plate(Living.Shape.Star(new(0, 4), 3.3f, 1.42f), new(0, 4), .55f, 1.0f, .28f, Living.Ochre); }); }).Done();
    private static (Vertex[], uint[]) Gatehouse()
    {
        var all = new List<(Vector3, Vector3)>(); foreach (int k in (int[])[-1, 1])
        {
            void Block(float x0, float x1, float y0, float y1, float z0, float z1) => all.Add((new(MathF.Min(k * x0, k * x1), y0, z0), new(MathF.Max(k * x0, k * x1), y1, z1)));
            for (int i = 0; i < 7; i++) Block(5 + i * .5f * (i % 2), 13 + i * 9, 0, 30 - i * 3.4f, -2 + i * .5f, 3); for (int i = 0; i < 4; i++) Block(5.0f + i * .9f, 6.2f + i * .9f, 0, 11 + i * 3.2f, -3.4f + i * .35f, -1.5f); for (int i = 0; i < 6; i++) Block(9 - .4f * (i % 2), 11, 0, 12, 2.5f + i * 3, 5.5f + i * 3);
        }
        for (int i = 0; i < 5; i++) all.Add((new(-7 - i * 1.6f, 8 + i * 3.4f, -3.2f + i * .3f), new(7 + i * 1.6f, 11.6f + i * 3.4f, 2))); all.Add((new(-11, 11, 1), new(11, 13, 21))); all.Add((new(-11, 0, 19.5f), new(-2.4f, 12, 22))); all.Add((new(2.4f, 0, 19.5f), new(11, 12, 22))); all.Add((new(-3, 5, 19.5f), new(3, 12, 22))); all.Add((new(-3, 0, 27), new(3, 6, 28))); all.Add((new(-4, 0, 21.9f), new(-2.4f, 6, 28))); all.Add((new(2.4f, 0, 21.9f), new(4, 6, 28))); all.Add((new(-4, 5, 21.9f), new(4, 6, 28))); for (int i = 0; i < 4; i++) all.Add((new(-11, 9.6f, 4 + i * 4.4f), new(11, 11.2f, 5.2f + i * 4.4f))); return Living.Blocks(all);
    }
    // Made with the history while the chapter loads: at the gate itself it would stop the picture.
    private readonly (Vertex[], uint[]) _rubble = Living.Kept("wars-rubble", Broken);
    // Houses that have been torn, and behind them what still stands.
    private static (Vertex[], uint[]) Broken()
    {
        var town = new Houses(); int n = 0; foreach (var (at, size) in Ruins) { n++; town.House(at, size * 1.5f, 9 + n * 7 % 11, n, .10f + n * 5 % 7 * .11f); }
        for (int i = 0; i < 40; i++) { var (s, c) = MathF.SinCos((i - 20) * .075f); town.House(new(s * (76 + i * 13 % 30), 0, -28 - c * (72 + i * 17 % 34)), 9 + i % 4 * 1.5f, 14 + i * 5 % 13, i + 300, i % 3 == 0 ? 1 : .35f + i % 5 * .12f); } return town.Done();
    }

    private void Night(Scene scene, World world, in Sight sight)
    {
        var gold = new List<Instance>(); var fires = new List<(Vector3 At, float Size, float Hot, float Bend)>(); float blend = sight.Blend, time = Clock - 1 + blend, slow = time / 60; var hero = sight.Eye - O; var whole = Matrix4x4.CreateTranslation(O); var eye = sight.Eye;
        scene.Environment = new EnvironmentLighting(Dark) { Intensity = .5f }; scene.ClearColor = new(.010f, .008f, .008f, 1); scene.Batches.Add(Living.Vault(eye, .16f, false));
        scene.Batches.Add(Living.Thing(Wall, [new(whole, Vector4.One)], 1, "wars-gatehouse")); scene.Batches.Add(Living.Thing(_rubble, [new(whole, Vector4.One)], 1, "wars-rubble")); scene.Batches.Add(Living.Bed(Floor, [new(whole, Vector4.One)], "wars-bed"));
        float shake = _shut is > 0 and < 30 ? MathF.Sin(_shut * 2.1f) * .03f * (1 - _shut / 30f) : 0; scene.Batches.Add(Living.Thing(Leaf, [new(Matrix4x4.CreateTranslation(O + new Vector3(shake, Tallness * (1 - float.Lerp(_gateBefore, _gate, blend)), 0)), Vector4.One)], 1, "wars-leaf"));
        foreach (var s in _souls)
        {
            if (s.Dead || _shut > 0 && !s.In) continue; var figure = Figure(s); var way = s.At - s.Before; bool moves = way.LengthSquared() > 1e-6f; var look = s.Stands ? O + new Vector3(0, 3, _mass) : s.In ? O + new Vector3(0, 2, 0) : eye; var to = moves ? way : look - O - s.At; figure.Move(Clock, O + s.At, MathF.Atan2(to.X, -to.Z), s.Stands ? "fly" : null, look, look); figure.Draw(scene, eye, blend, 1, "wars-souls", 0, 7, s.Side < 0 ? 1 : .62f);
            if (s.Stands) { var top = O + s.At + new Vector3(0, 3.1f, 0); sight.Lights.Add(LocalLight.Point(top, new Vector3(1, .66f, .24f) * 60, 13)); for (int k = 0; k < 10; k++) { var (sin, cos) = SinCos(k * Math.Tau / 10 + time * .01f); gold.Add(Living.Line(top + new Vector3(sin, cos, 0), new Vector3(sin, cos, 0) * .5f, 1.6f)); } }
        }
        // What burns: a fire where each of the two sides waits, and the city behind them.
        foreach (int side in (int[])[-1, 1]) { var at = O + Camp(side); fires.Add((at, 1.3f, 1, 0)); sight.Lights.Add(LocalLight.Point(at + new Vector3(0, 1.8f, 0), new Vector3(1, .46f, .15f) * (90 + 14 * MathF.Sin(slow * 9 + side)), 17)); }
        for (int i = 0; i < Ruins.Length; i += 5) { var at = O + Ruins[i].At + new Vector3(0, .3f, 0); fires.Add((at, 2.4f + i % 3, .9f, .3f)); sight.Lights.Add(LocalLight.Point(at + new Vector3(0, 4.5f, 0), new Vector3(1, .36f, .10f) * (110 + 20 * MathF.Sin(slow * 7 + i)), 20)); }
        for (int i = 0; i < 9; i++) { var (s, c) = SinCos((i - 4) * .30); fires.Add((O + new Vector3(s * 84, 1, -28 - c * 78), 9 + i % 3 * 3, .8f, .4f)); }
        foreach (var g in _grasps)
        {
            var tip = O + Vector3.Lerp(g.Before ?? Tip(g), Tip(g), blend); var root = O + g.Root - new Vector3(0, 2, 0); var lift = new Vector3(MathF.Sin(slow * 2 + g.Root.X), 0, MathF.Cos(slow * 1.7f + g.Root.Z)); float high = MathF.Max(0, tip.Y - O.Y); _flesh.Reach(root, root + new Vector3(0, 2 + high * .5f, 0) - g.Way * 2 + lift, Vector3.Lerp(root, tip, .7f) + new Vector3(0, 2.2f, 0) + lift * .5f, tip, 1.15f, .26f, slow, g.Root.X); if (high > 3) _flesh.Eye(Vector3.Lerp(root, tip, .55f) + new Vector3(0, 1.4f, 0), Vector3.Normalize(eye - tip), .5f, 1, 1.2f, g.Root.Z);
            if (g.Now == Reach.Curl) { float open = Math.Clamp(g.Age / 50f, 0, 1); var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, eye - tip)); for (int j = 0; j < 14; j++) { float a = j * MathF.Tau / 14 + time * .05f; var out_ = side * MathF.Cos(a) + Vector3.UnitY * MathF.Sin(a); gold.Add(Living.Line(tip + out_ * (1.3f - .5f * open), out_ * (.3f + .5f * open), 2.6f)); } sight.Lights.Add(LocalLight.Point(tip, new Vector3(1, .5f, .15f) * 34 * open, 8)); }
        }
        if (_turned >= 0 && _shut == 0)
        {
            // It fills the whole field from side to side.
            float front = float.Lerp(_massBefore, _mass, blend); for (int i = 0; i < 26; i++) { float x = (i - 12.5f) * 3.1f, a = slow * 1.6f + i * 1.9f, back = MathF.Abs(x) * .22f + i % 3 * 3; var root = O + new Vector3(x, -2, front - 7 - back); _flesh.Reach(root, root + new Vector3(MathF.Sin(a) * 2, 6 + i % 4 * 1.7f, 0), root + new Vector3(MathF.Sin(a + 1) * 3, 9 + i % 4 * 2.4f, 4), root + new Vector3(MathF.Sin(a + 2) * 3, 3 + 3 * MathF.Sin(a * .8f), 8.5f), 2.9f, .5f, slow, i); }
            for (int i = 0; i < 9; i++) { float x = (i - 4) * 8.2f; _flesh.Mound(O + new Vector3(x, -1, front - 13 - MathF.Abs(x) * .22f), new(15, 9 + i * 5 % 7, 14), slow, i + 40); } for (int i = 0; i < 13; i++) { var at = O + new Vector3((i - 6) * 4.6f, 3.4f + i * 7 % 5 * 1.3f, front - 4.6f - MathF.Abs(i - 6) * 1.1f); _flesh.Eye(at, Vector3.Normalize(eye - at), .55f + i % 3 * .3f, 1, 1.4f, i + 70); }
            sight.Lights.Add(LocalLight.Point(O + new Vector3(-9, 13, front + 5), new Vector3(1, .42f, .14f) * 420, 34)); sight.Lights.Add(LocalLight.Point(O + new Vector3(10, 9, front + 4), new Vector3(.75f, .9f, .6f) * 160, 28));
        }
        _flesh.Foreign(scene, 0, "wars-night");
        // The light itself. It goes before the one who carries it, and it is as large as what is left of it.
        float left = Charge / 5, ends = _shut > 0 ? MathF.Max(.10f, 1 - _shut / 300f) : 1, near = hero.Z > -5 ? .34f : 1, flicker = 1 + .05f * MathF.Sin(slow * 13) * MathF.Sin(slow * 7.3f); var flat = Vector3.Normalize(sight.Forward with { Y = 0 }); var (sy, cy) = (flat.X, -flat.Z); var lamp = eye + new Vector3(sy, 0, -cy) * 2.2f + new Vector3(-cy, 0, -sy) * 1.15f + new Vector3(0, .55f + .55f * Voice(blend), 0);
        scene.Batches.Add(Living.Thing(Star, [new(Matrix4x4.CreateScale((.16f + .22f * left) * (.4f + .6f * ends)) * Matrix4x4.CreateRotationY(time * .02f) * Matrix4x4.CreateTranslation(lamp), Vector4.One)], 1, "wars-light") with { Passes = RenderPass.Color }); for (int k = 0; k < 14; k++) { var (s, c) = SinCos(k * Math.Tau / 14 + time * .006f); var out_ = new Vector3(cy * s, c, sy * s); gold.Add(Living.Line(lamp + out_ * (.45f + .2f * left), out_ * ((.10f + .35f * left * (k % 2 == 0 ? 1 : .6f)) * ends), .9f)); }
        sight.Lights.Add(LocalLight.Point(lamp + new Vector3(0, .3f, 0), new Vector3(1, .68f, .32f) * ((60 + 150 * left) * (Calls ? 1.8f : 1) * flicker * ends * near), Shine * 2.2f, true)); sight.Lights.Add(LocalLight.Spot(O + new Vector3(-90, 90, -140), new Vector3(.42f, .52f, .70f) * .5f, 320, Vector3.Normalize(new(90, -90, 110)), .6f, .9f, shadows: true) with { Falloff = 0, Scatter = 0, Near = 40 });
        sight.Lights.Add(LocalLight.Point(O + new Vector3(0, 9, 13), new Vector3(1, .60f, .28f) * (80 * ends), 22)); if (_shut is >= 100 and < 340) { int last = _shut >= 326 ? 326 : _shut >= 292 ? 292 : _shut >= 168 ? 168 : _shut >= 134 ? 134 : 100; float gone = (_shut - last + blend) / 34; for (int k = 0; k < 16 && gone < 1; k++) { var (s, c) = SinCos(k * Math.Tau / 16); gold.Add(Living.Line(O + new Vector3(1.4f + s * (1 + gone * 2.4f), 2.4f + c * (1 + gone * 2.4f), 1.15f), new Vector3(s, c, 0) * .35f * (1 - gone), 1.6f)); } }
        scene.Batches.Add(Living.Fire(fires, "wars-fires")); Living.Cuts(scene, Rays, time, _ => -9999); foreach (var (from, to, at) in Rays) { float gone = (time - at) / 24; if (gone is >= 0 and <= 1) sight.Lights.Add(LocalLight.Point(Vector3.Lerp(from, to, Math.Clamp(gone * 5, .3f, .96f)), new Vector3(1, .66f, .24f) * 60 * (1 - gone), 11)); }
        Living.Hold(scene, sight, Rays.Count > 0 ? MathF.Max(0, 1 - (time - Rays[^1].At) / 10) : 0, time, Voice(blend), Charge, 1); if (gold.Count > 0) scene.Batches.Add(Living.Strokes([.. gold], "wars-gold"));
    }
}
