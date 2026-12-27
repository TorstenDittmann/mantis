using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The cold. The last of the city walk to the sea below, from fire to fire, and the wind blows the fires out. You carry a flame between them and fold your
/// wings around it when a gust comes, which makes you slow. At the ramp the fires also keep something out that the carvings never show. When all are
/// down, you go last. Nobody finished this carving, and nobody says what to do in it: one of them goes ahead, and shows it until the wind takes him.
/// </summary>
internal sealed class Cold(Vector3 origin) : History(origin)
{
    protected override int Stages => 3;

    private sealed class Fire(Vector3 at, float burns) { public Vector3 At = at; public float Burns = burns; }
    private sealed class Walker { public Vector3 At, Before; public float Warm = 1, Side; public int Wait, Fallen; public bool Lost, Safe, Teaches; }
    private sealed class Dark { public double Way; public float Far = 30, Before = 30; public int Back; public Walker? Prey; }

    private const float Ramp = -72, Depth = 15, Shore = -128, Ring = 11.5f; private static readonly Vector3 Mouth = new(0, 0, -62);
    private readonly List<Fire> _fires = []; private readonly List<Walker> _walkers = []; private readonly List<Dark> _dark = [];
    private float _flame, _warm = 1, _wind; private int _gust, _seed, _saved, _left = 14; private float _chase, _chaseBefore; private bool _down, _held; private int _lost, _taken, _taught; private Walker? _first;

    /// <summary>The wings are folded around the flame.</summary>
    private bool Folds => Calls;
    // The weapon is as cold as you are. It fills again beside a fire.
    protected override bool Fills => Beside(2.8f) != null;
    private static float Floor(Vector3 at) => at.Z > Ramp ? 0 : -Depth * Math.Clamp((Ramp - at.Z) / (Ramp - Shore), 0, 1);
    private float Chance() { _seed = (_seed * 1103 + 12345) & 0x7fff; return _seed / 32768f; }
    private static float Flat(Vector3 a, Vector3 b) { float x = a.X - b.X, z = a.Z - b.Z; return MathF.Sqrt(x * x + z * z); }
    private Vector3 _feet; private Fire? Beside(float near = 6) { foreach (var f in _fires) if (f.Burns > .02f && Flat(f.At, _feet) < near) return f; return null; }

    protected override void Set(World world, int stage)
    {
        _fires.Clear(); _walkers.Clear(); _dark.Clear(); (_flame, _warm, _wind, _gust, _seed, _saved, _chase, _down) = (1, 1, 0, 0, 91 + stage, 0, -58, false); _feet = stage switch { 0 => new(0, 0, 6), 1 => Mouth + new Vector3(0, 0, 3), _ => Mouth };
        Put(world, stage == 2 ? 0 : 0);
        switch (stage)
        {
            case 0: _feet = new(1.5f, 0, 18); Put(world, -.12); _gust = 60; _flame = Falls == 0 ? 0 : 1; _held = false; for (int i = 0; i < 6; i++) _fires.Add(new(new(i % 2 == 0 ? -4.5f : 4.5f, 0, 12 - i * 14), i == 0 ? 1 : i is 1 or 3 ? 0 : .7f)); _first = Falls == 0 ? new() { At = new(-2.6f, 0, 11), Before = new(-2.6f, 0, 11), Wait = 1 << 20, Teaches = true } : null; if (Falls > 0) _fires[1].Burns = .7f; for (int i = 0; i < 18; i++) _walkers.Add(new() { Side = (i % 3 - 1) * 1.5f, Wait = 120 + i * 170, At = new((i % 3 - 1) * 1.5f, 0, 26), Before = new((i % 3 - 1) * 1.5f, 0, 26) }); world.Rest(); world.Play("dread", .4f); break;
            case 1: for (int i = 0; i < 5; i++) { var (s, c) = SinCos(i * Math.Tau / 5); _fires.Add(new(Mouth + new Vector3(s * Ring, 0, MathF.Max(c * Ring, -5.6f)), .8f)); } for (int i = 0; i < Math.Max(10, _left); i++) { var (s, c) = SinCos(i * 2.4); var at = Mouth + new Vector3(s * (1.5f + i * .3f), 0, c * (1.5f + i * .3f)); _walkers.Add(new() { At = at, Before = at, Wait = 260 + i * 300 }); } _dark.Add(new() { Way = 2.2, Back = 300 }); world.Rest(); world.Play("dread", .7f); break;
            case 2: world.Rest(); world.Play("", 0); break;
        }
    }
    private void Put(World world, double yaw) { var hero = world.Hero; hero.Place(world, O + _feet, yaw); hero.Feet = O + _feet with { Y = Floor(_feet) }; hero.Eye = hero.Feet + new Vector3(0, Tall, 0); }

    protected override void Move(World world, in PlayerCommand command)
    {
        float pace = (Folds ? 2.7f : 5.2f) * (.55f + .45f * _warm); Glide(world, command, pace, at =>
        {
            at.X = Math.Clamp(at.X, at.Z < Ramp ? -3.4f : -17, at.Z < Ramp ? 3.4f : 17); at.Z = Math.Clamp(at.Z, Stage == 2 ? Shore : MathF.Abs(at.X) < 2.8f ? Ramp + 1 : Ramp + 3, Stage == 0 ? 24 : -44); foreach (var f in _fires) { var off = at - f.At; off.Y = 0; float far = Length(off); if (far < 1.1f && far > .01f) at += Scale(off, (1.1f - far) / far); } foreach (var w in _walkers) { if (w.Safe || w.Lost || Stage == 0 && w.Wait > 0) continue; var off = at - w.At; off.Y = 0; float far = Length(off); if (far < 1.15f && far > .01f) at += Scale(off, (1.15f - far) / far); } return at with { Y = Floor(at) };
        });
        _feet = world.Hero.Feet - O;
    }

    protected override void Play(World world)
    {
        foreach (var w in _walkers) w.Before = w.At; Blow(world); Carry(world);
        switch (Stage) { case 0: Lead(world); Road(world); break; case 1: Hold(world); break; case 2: Last(world); break; }
    }

    // ---- Wind and flame

    private const int Roar = 95, Lasts = 190;
    private void Blow(World world)
    {
        int every = Stage switch { 0 => 620 - Math.Min(200, Since / 14), 1 => 560, _ => 330 }; if (++_gust == every) world.Say("roar", O + _feet + new Vector3(-20, 3, 0), new(1, 0, 0), 1, "wind"); if (_gust > every + Lasts + Roar) _gust = 0; bool blows = _gust > every + Roar; _wind += ((blows ? 1 : .12f) - _wind) * .06f;
        foreach (var f in _fires) { if (f.Burns <= 0) continue; bool kept = Folds && Flat(f.At, _feet) < 2.8f; f.Burns -= World.Dt * (kept ? 0 : .009f + .17f * MathF.Max(0, _wind - .2f) * (.6f + .4f * SinCos(f.At.Z * 3 + Clock * .01).Sin)); if (f.Burns <= 0) { f.Burns = 0; world.Say("snuff", O + f.At, default, 1, "fire"); } }
        if (_flame > 0) { _flame -= World.Dt * (.012f + (Folds ? .03f : .62f) * MathF.Max(0, _wind - .2f)); if (_flame <= 0) { _flame = 0; _lost++; world.Say("snuff", O + _feet, default, .6f, "hero"); } }
    }
    private void Carry(World world)
    {
        foreach (var f in _fires)
        {
            if (Flat(f.At, _feet) > 2.3f) continue; if (_flame > .05f && f.Burns < .97f) { bool was = f.Burns <= 0; f.Burns = MathF.Min(1, f.Burns + World.Dt * 1.6f); if (was) world.Say("kindle", O + f.At, default, 1, "fire"); }
            if (f.Burns > .05f && _flame < .97f) { if (_flame <= 0) { world.Say("kindle", O + _feet, default, .5f, "hero"); _held = true; } _flame = MathF.Min(1, _flame + World.Dt * 2); }
        }
        _warm = Math.Clamp(_warm + World.Dt * (Beside(9) != null ? .25f : _flame > 0 ? .02f : Stage == 2 ? -.05f : -.045f), 0, 1); if (_warm <= 0) { world.Say("freeze", O + _feet, default, 1, "hero"); Harm(world, 2, O + _feet, 0); }
    }

    // ---- The road

    // Before anybody says a word, one of them takes the flame from the first fire, lights the second with it, folds the wings when the wind roars, and goes on.
    // The next gust takes him all the same. Whoever brings him the flame has understood everything that there is to know here.
    private bool _firstFolds; private float _firstFlame;
    private void Lead(World world)
    {
        if (Since == 2400 && !_held && Falls == 0) world.Aim("The fire goes where somebody carries it"); if (_first is not { } one) return; one.Before = one.At; var to = Since < 290 ? one.At : _taught == 0 ? _fires[1].At + new Vector3(-1.7f, 0, .4f) : _taught == 1 ? _fires[2].At + new Vector3(2.4f, 0, 4.5f) : one.At; _firstFlame = Since < 230 ? 0 : MathF.Min(1, _firstFlame + World.Dt * 2); if (Since == 230) world.Say("kindle", O + one.At, default, .5f, "kin");
        _firstFolds = _gust > 620 + 40 && _taught < 2; var way = to - one.At; way.Y = 0; float far = Length(way); if (far > .3f) one.At += Scale(way, (_firstFolds ? 2.0f : 3.4f) * World.Dt / far); if (Since % 40 == 0 && far > .3f) world.Say("glide", O + one.At, Vector3.UnitY, .4f, "kin");
        if (_taught == 0 && Since > 290 && far < 1.2f) { var f = _fires[1]; if (f.Burns <= 0) world.Say("kindle", O + f.At, default, 1, "fire"); f.Burns = MathF.Min(1, f.Burns + World.Dt * 1.6f); if (f.Burns >= 1 && !_firstFolds) _taught = 1; }
        // The cold has him, a few steps before the third fire.
        if (_taught == 1 && far < .6f) { _taught = 2; _firstFlame = 0; _firstFolds = false; world.Say("snuff", O + one.At, default, .6f, "kin"); world.Say("collapse", O + one.At, default, 1, "kin"); one.Fallen = 1; one.Wait = 0; one.Warm = 0; _fires[2].Burns = 0; world.Say("snuff", O + _fires[2].At, default, 1, "fire"); _walkers.Add(one); _first = null; }
    }


    private void Road(World world)
    {
        foreach (var w in _walkers)
        {
            if (w.Lost || w.Safe || w.Wait-- > 0) continue; bool warm = false; foreach (var f in _fires) if (f.Burns > .02f && Flat(f.At, w.At) < 9.4f) { warm = true; break; }
            // Whoever falls can still be woken, by a flame that is close.
            if (w.Fallen > 0) { if (w.Teaches && w.Fallen > 700 && _saved < 4) w.Fallen = 700; if (_flame > 0 && Flat(w.At, _feet) < 2.4f) { w.Fallen = 0; w.Warm = .6f; world.Say("wake", O + w.At, default, 1, "kin"); } else if (++w.Fallen > 780) { w.Lost = true; world.Say("headless", O + w.At, default, 1, "kin"); } continue; }
            w.Warm = Math.Clamp(w.Warm + World.Dt * (warm ? .3f : -.105f * (1 + _wind)), 0, 1); if (w.Warm <= 0) { w.Fallen = 1; world.Say("collapse", O + w.At, default, 1, "kin"); continue; }
            w.At.Z -= (1.1f + .9f * w.Warm) * World.Dt; if (w.At.Z < Mouth.Z) { w.Safe = true; _saved++; world.Say("safe", O + w.At, default, _saved / 18f, "kin"); }
        }
        int gone = _walkers.Count(w => w.Lost); if (gone > 8) { Harm(world, 2, O + _feet, 0); return; } if (_saved + gone == _walkers.Count) { _left = _saved; Next(world); }
    }

    // ---- The ramp

    private Fire Nearest(double way) { Fire best = _fires[0]; double near = 9; foreach (var f in _fires) { double off = Math.Abs(Math.IEEERemainder(Math.Atan2(f.At.X, f.At.Z - Mouth.Z) - way, Math.Tau)); if (off < near) (best, near) = (f, off); } return best; }
    private Vector3 At(Dark dark) { var (s, c) = SinCos(dark.Way); return Mouth + new Vector3(s * dark.Far, 0, c * dark.Far); }
    private void Hold(World world)
    {
        int waiting = 0, gone = 0; foreach (var w in _walkers)
        {
            if (w.Lost) { gone++; continue; } if (w.Safe) continue; waiting++; if (w.Wait-- > 0 || _dark.Any(d => d.Prey == w)) continue; var to = new Vector3(0, 0, Ramp - 6) - w.At; w.At += Scale(to, 2.4f * World.Dt / MathF.Max(.1f, Length(to))); if (w.At.Z < Ramp - 5) { w.Safe = true; _saved++; world.Say("safe", O + w.At, default, _saved / (float)_walkers.Count, "kin"); }
        }
        // Halfway there are two of them, or it is in two places.
        if (_dark.Count == 1 && _saved + gone >= _walkers.Count / 2) { _dark.Add(new() { Way = _dark[0].Way + 2.6, Back = 200 }); world.Say("dread", O + Mouth, default, 1, "dark"); }
        foreach (var d in _dark)
        {
            d.Before = d.Far; if (d.Back > 0) { d.Back--; d.Far = MathF.Min(30, d.Far + 9 * World.Dt); if (d.Prey is { } lost) { lost.At = At(d); if (d.Far > 24) { lost.Lost = true; d.Prey = null; world.Say("headless", O + lost.At, default, 1, "kin"); } } if (d.Back == 0) world.Say("dread", O + At(d), default, .6f, "dark"); continue; }
            // It feels its way around the fires to the weakest one. No fire lets it through, and its breath puts them out.
            var weak = _fires.OrderBy(f => f.Burns + .25f * Math.Abs(Math.IEEERemainder(Math.Atan2(f.At.X, f.At.Z - Mouth.Z) - d.Way, Math.Tau)) + (_dark.Any(o => o != d && Nearest(o.Way) == f) ? 1 : 0)).First(); double turn = Math.IEEERemainder(Math.Atan2(weak.At.X, weak.At.Z - Mouth.Z) - d.Way, Math.Tau); d.Way += Math.Clamp(turn, -.32 * World.Dt, .32 * World.Dt); var guard = Nearest(d.Way); bool shut = guard.Burns > 0;
            float stop = shut ? Ring + 3.6f : 2; if (d.Far > stop) d.Far -= (shut ? 3 : 5.5f) * World.Dt; if (shut && d.Far < Ring + 4) { guard.Burns = MathF.Max(0, guard.Burns - (Folds && Flat(guard.At, _feet) < 2.8f ? .01f : .085f) * World.Dt); if (guard.Burns == 0) world.Say("snuff", O + guard.At, default, 1, "fire"); if (Clock % 90 == 0) world.Say("breath", O + At(d), default, 1, "dark"); }
            if (shut && d.Far < Ring) { d.Back = 260; world.Say("shriek", O + At(d), default, 1, "dark"); continue; }
            if (d.Far < Ring) { var prey = _walkers.Where(w => !w.Lost && !w.Safe).OrderBy(w => Flat(w.At, At(d))).FirstOrDefault(); if (Flat(At(d), _feet) < 3) { Harm(world, .45f, O + At(d), 12); _flame = 0; d.Back = 300; } else if (prey != null && Flat(prey.At, At(d)) < 3) { d.Prey = prey; d.Back = 420; _taken++; world.Say("taken", O + prey.At, default, 1, "kin"); } }
        }
        if (gone > _walkers.Count / 2) { Harm(world, 2, O + _feet, 0); return; } if (waiting == 0) Next(world);
    }

    // ---- The last one

    private void Last(World world)
    {
        // The dark comes down behind you as fast as you are when you do not look after the flame.
        _chaseBefore = _chase; if (Since > 150) _chase -= (_flame > 0 ? 4.3f : 7) * World.Dt; if (Since == 150) world.Say("dread", O + Mouth, default, 1, "dark"); if (_chase < _feet.Z - 2 && !_down) { Harm(world, 2, O + new Vector3(0, 0, _chase), 0); return; }
        if (_feet.Z < Shore + 3 && !_down) { _down = true; world.Play("grief", .6f); world.Say("shore", O + _feet, default, 1, "water"); world.Aim("Nobody came back to finish this"); _saved = Since; } if (_down && Since - _saved > 420) Next(world);
    }

    protected override Vector3 Disturb(World world, Vector3 from, Vector3 way)
    {
        float far = 40; Dark? hit = null; foreach (var d in _dark) if (Meets(from - O, way, At(d) + new Vector3(0, 2, 0), 3.4f) is >= 0 and var t && t < far) (far, hit) = (t, d); if (hit == null) return from + Scale(way, far);
        if (hit.Prey is { } prey) { prey.At = Exact.Lerp(prey.At, Mouth, .4f); hit.Prey = null; world.Say("freed", O + prey.At, default, 1, "kin"); } hit.Back = 230; world.Say("shriek", O + At(hit), way, 1, "dark"); return from + Scale(way, far);
    }

    public override IEnumerable<(string, string)> Prompts(World world) => Stage < 2 && _lost >= 2 && _wind > .2f && !Folds ? [("aim", "Fold your wings around the flame")] : Stage == 1 && _taken > 0 && _dark.Any(d => d.Prey != null) ? [("fire", "Drive it off")] : [];
    public override string Where(World world) => $"{base.Where(world)} flame {_flame:0.0} warm {_warm:0.0} wind {_wind:0.0} saved {_saved} lost {_walkers.Count(w => w.Lost)} fires {string.Join(" ", _fires.Select(f => $"{f.Burns:0.0}"))} dark {string.Join(" ", _dark.Select(d => $"{d.Way:0.0}:{d.Far:0}"))} {_chase:0}";

    // ---- The one who plays by itself

    // Whoever has fallen, and the fires that burn low. Without a flame, the fire where one can take it.
    public override IEnumerable<Vector3> Marks(World world)
    {
        if (Stage == 2) return _down ? [] : [O + new Vector3(0, Floor(new(0, 0, Shore)) + 2, Shore)]; if (_flame < .05f) return _fires.Where(f => f.Burns > .05f).OrderBy(f => Flat(f.At, _feet)).Take(1).Select(f => O + f.At + new Vector3(0, 2, 0));
        return [.. _walkers.Where(w => w.Fallen > 0 && !w.Lost).Select(w => O + w.At + new Vector3(0, 1.4f, 0)), .. _fires.Where(f => f.Burns < .45f).Select(f => O + f.At + new Vector3(0, 2, 0))];
    }
    protected override PlayerCommand Think(World world)
    {
        bool gust = _wind > .22f || _gust > 100000; PlayerCommand Go(Vector3 to, Vector3? look = null, float near = 1.7f) { var way = to - _feet; way.Y = 0; float far = Length(way); var command = Steer(world, look ?? O + _feet + new Vector3(way.X, 1.8f, way.Z), far > near ? way : default); return gust && _flame > 0 ? command with { Held = PlayerButtons.Aim } : command; }
        if (Stage == 2) return Go(new(0, 0, Shore), O + new Vector3(0, Floor(_feet with { Z = _feet.Z - 9 }) + 1.6f, _feet.Z - 9), .5f);
        // Watch the one who knows, from a few steps behind.
        if (Stage == 0 && _first is { } one && _flame > .5f) { var to = one.At + new Vector3(2.6f, 0, 5) - _feet; to.Y = 0; return Steer(world, O + one.At + new Vector3(.4f, 1.3f, 0), Length(to) > 1 ? to : default) with { Held = gust ? PlayerButtons.Aim : 0 }; }
        if (_flame < .05f && _fires.Where(f => f.Burns > .05f).OrderBy(f => Flat(f.At, _feet)).FirstOrDefault() is { } source) return Go(source.At); if (_flame < .05f) return default;
        if (Stage == 0)
        {
            if (_walkers.Where(w => w.Fallen > 0 && !w.Lost).OrderBy(w => Flat(w.At, _feet)).FirstOrDefault() is { } fallen) return Go(fallen.At, near: 1.4f);
            // The fires where somebody is, or will soon be, come first.
            var care = _fires.Where(f => _walkers.Any(w => !w.Lost && !w.Safe && w.Wait < 200 && w.At.Z - f.At.Z is > -8 and < 26)).OrderBy(f => f.Burns * 34 + Flat(f.At, _feet)).FirstOrDefault() ?? _fires[0]; return Go(care.At);
        }
        foreach (var d in _dark) if (d.Prey != null || d.Far < Ring + 4.4f && d.Back == 0) { var at = At(d) + new Vector3(0, 2, 0); if (Charge >= 1) { var command = Walk.Toward(world, O + at); return Meets(world.Hero.Eye - O, world.Hero.Forward, at, 2.6f) >= 0 && Ready ? command with { Pressed = PlayerButtons.Fire } : command; } }
        var poor = _fires.OrderBy(f => f.Burns * 24 + Flat(f.At, _feet) * .7f).First(); return Go(poor.At);
    }

    // ---- The picture. The youngest carving, left when only its lines were drawn and its first blocks were cut.

    private static readonly EnvironmentMap Night = EnvironmentMap.Bake(16, 8, [.. Enumerable.Range(0, 128).Select(i => Vector3.Lerp(new(.030f, .042f, .066f), new(.020f, .024f, .032f), i / 16 / 7f))]);
    private readonly Dictionary<object, Living.Figure> _figures = []; private readonly Living.Flesh _flesh = new();
    private Living.Figure Figure(object of) { if (!_figures.TryGetValue(of, out var figure)) _figures[of] = figure = new(_figures.Count + 5); return figure; }
    private static readonly (Vertex[], uint[]) Bowl = new Living.Shape().Rod([new(0, 0, 0), new(0, .06f, 0), new(0, .16f, 0), new(0, .55f, 0), new(0, .70f, 0), new(0, .95f, 0), new(0, 1.12f, 0), new(0, 1.14f, 0), new(0, .98f, 0)], [.62f, .60f, .34f, .26f, .34f, .66f, .78f, .68f, .02f], 5, Living.Bare).Done();
    // The ground throws no shadow, there is nothing below it.
    private static (Vertex[], uint[]) Ground() { var all = new List<(Vector3, Vector3)> { (new(-75, -1, Ramp), new(75, 0, 60)), (new(-75, -1, Ramp - 60), new(-4, 0, Ramp)), (new(4, -1, Ramp - 60), new(75, 0, Ramp)) }; for (int i = 0; i < 28; i++) { float z = Ramp - 1 - i * 2, y = Floor(new(0, 0, z)); all.Add((new(-4, y - 1, z - 1), new(4, y, z + 1))); } return Living.Blocks(all); }
    private static (Vertex[], uint[]) Town()
    {
        var town = new Houses(); void Box(Vector3 middle, Vector3 size) => town.Block(middle - size / 2, middle + size / 2);
        // Houses in steps. Every third one is still the raw block that a tower was to come out of.
        for (int i = 0; i < 34; i++) { float z = 36 - i / 2 * 9, side = i % 2 == 0 ? -1 : 1, x = side * (22 + i * 5 % 7), high = 10 + i * 7 % 13, wide = 7.5f; if (z < Ramp - 24) break; if (i % 3 == 2) { town.Block(new(x - wide / 2, 0, z - wide / 2), new(x + wide / 2, high, z + wide / 2)); town.Block(new(x - side * 4.2f - .8f, 0, z + .8f), new(x - side * 4.2f + .8f, 1.4f, z + 3.2f)); continue; } town.House(new(x, 0, z), wide, high, i + 40); town.House(new(x + side * 9, 0, z + 3), 9, high * 1.6f, i + 80); if (i % 4 == 0) town.Bridge(new(x, high * .6f, z), new(x + side * 9, high * .6f, z + 3), .7f); }
        // The gate over the way down, and the way down between walls, to the black water.
        foreach (int k in (int[])[-1, 1]) { Box(new(k * 5.0f, 4.5f, Ramp + .4f), new(2.4f, 9, 2.6f)); for (int i = 0; i < 28; i++) { float z = Ramp - 1 - i * 2, y = Floor(new(0, 0, z)); Box(new(k * 4.6f, y + 3, z), new(1.2f, 9, 2.0f)); } } Box(new(0, 9.6f, Ramp + .4f), new(13.4f, 1.8f, 3.0f)); Box(new(0, 10.9f, Ramp + .4f), new(9.4f, .9f, 2.4f));
        for (int i = 0; i < 28; i++) { float z = Ramp - 1 - i * 2, y = Floor(new(0, 0, z)); if (i > 3) Box(new(0, y + 7.4f, z), new(9, 1, 2.0f)); }
        return town.Done();
    }
    private static readonly (Vertex[], uint[]) Sign = new Living.Shape().Plate(Living.Shape.Star(default, 1.25f, .54f), default, 0, .28f, .4f, Living.Bare).Done();
    private static readonly Mesh Sea = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(.006f, .010f, .013f, 1), 0, .05f) };
    // An arm that ends in a cup of fingers, and one half of the wings that close around it. Zero is where the flame stands, and +Z looks back at the eye.
    private static readonly (Vertex[], uint[]) Cradle = new Living.Shape().Turned(Matrix4x4.Identity, s =>
    {
        Vector3 wrist = new(-.05f, -.20f, .06f), elbow = new(-.30f, -.62f, .40f); s.Rod([.. Enumerable.Range(0, 37).Select(i => Living.Bend(elbow, new(-.14f, -.40f, .22f), wrist, i / 36f))], [.. Enumerable.Range(0, 37).Select(i => (.060f - .024f * i / 36f) * (i % 4 == 0 ? .86f : 1))], 7, Living.Bare);
        for (int k = 0; k < 5; k++) { var (sin, cos) = MathF.SinCos(k * MathF.Tau / 5 + .3f); var out_ = new Vector3(sin, 0, cos); s.Rod([.. Enumerable.Range(0, 21).Select(i => Living.Bend(wrist, out_ * .15f + new Vector3(0, -.13f, 0), out_ * .075f + new Vector3(0, .035f, 0), i / 20f))], [.. Enumerable.Range(0, 21).Select(i => (.019f - .014f * i / 20f) * (i % 3 == 0 ? .84f : 1))], 6, Living.Bare); }
    }).Done();
    private static readonly (Vertex[], uint[]) Wing = new Living.Shape().Turned(Matrix4x4.Identity, s =>
    {
        Vector3 Tip(int k) { float a = -.50f + k * .34f; return new(-.62f * MathF.Cos(a) + .10f, .62f * MathF.Sin(a) + .02f, -.10f - .10f * MathF.Cos(a * 1.4f)); } var root = new Vector3(-.95f, -.75f, .28f); Vector3 Along(int k, float t) => Living.Bend(root, Vector3.Lerp(root, Tip(k), .5f) + new Vector3(-.05f, .10f, -.22f), Tip(k) with { X = -Tip(k).X * .12f - .02f }, t);
        for (int k = 0; k < 6; k++) s.Rod([.. Enumerable.Range(0, 21).Select(i => Along(k, i / 20f))], [.. Enumerable.Range(0, 21).Select(i => .021f - .013f * i / 20f)], 6, Living.Bare);
        for (int k = 0; k < 5; k++) for (int j = 0; j < 5; j++) { int from = k; float at = (j + .5f) / 5; s.Rod([.. Enumerable.Range(0, 13).Select(i => i / 12f).Select(t => Vector3.Lerp(Along(from, .15f + .85f * t), Along(from + 1, .15f + .85f * t), at) + new Vector3(0, 0, -.02f * MathF.Sin(at * MathF.PI)))], [.. Enumerable.Range(0, 13).Select(i => .034f - .010f * i / 12f)], 5, Living.Bare * new Vector4(.8f, .8f, .8f, 1)); }
    }).Done();
    private float _fold, _foldBefore; private int _drawn;

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        var beams = new List<Instance>(); var fires = new List<(Vector3, float, float, float)>(); var bowls = new List<Instance>(); float blend = sight.Blend, time = Clock - 1 + blend, below = Math.Clamp((Ramp - _feet.Z) / 30, 0, 1); var hero = sight.Eye - O; scene.Environment = new EnvironmentLighting(Night) { Intensity = Stage == 2 ? 1 - .9f * below : 1 }; scene.ClearColor = new(.010f, .014f, .022f, 1);
        var whole = Matrix4x4.CreateTranslation(O); scene.Batches.Add(Living.Raw(Living.Kept("cold-town", Town), [new(whole, Vector4.One)], "cold-town")); scene.Batches.Add(Living.Raw(Living.Kept("cold-ground", Ground), [new(whole, Vector4.One)], "cold-ground") with { Passes = RenderPass.Color }); scene.Batches.Add(Living.Raw(Sign, [new(Matrix4x4.CreateTranslation(O + new Vector3(0, 9.6f, Ramp + 1.9f)), Vector4.One)], "cold-sign")); scene.Batches.Add(new(Sea, [new(Set(O + new Vector3(0, -Depth - .4f, Shore - 40), new(90, .4f, 80)), Vector4.One)]) { Id = "cold-sea" });
        // Late light of a sky that has no sun any more, low from the side, as everything here is lit.
        if (below < 1) sight.Lights.Add(LocalLight.Spot(O + new Vector3(-46, 30, _feet.Z + 24), new Vector3(.42f, .60f, .95f) * (.75f * (1 - below)), 170, Vector3.Normalize(new(46, -30, -34)), .55f, .75f, shadows: true) with { Falloff = 0, Scatter = 0, Specular = .4f, Near = 14 });
        foreach (var f in _fires) { bowls.Add(new(Matrix4x4.CreateRotationY(f.At.Z) * Matrix4x4.CreateTranslation(O + f.At), Vector4.One)); if (f.Burns <= 0) continue; float beat = .9f + .1f * MathF.Sin(time * .31f + f.At.Z) * MathF.Sin(time * .17f), b = .25f + .75f * f.Burns; fires.Add((O + f.At + new Vector3(0, 1.02f, 0), 1.15f * (.45f + .55f * f.Burns), .5f + .5f * f.Burns, _wind * .5f)); sight.Lights.Add(LocalLight.Point(O + f.At + new Vector3(_wind * .5f, 2.1f, 0), new Vector3(1, .52f, .2f) * 105 * b * beat, 22, Flat(f.At, _feet) < 26) with { Scatter = .6f }); }
        scene.Batches.Add(Living.Raw(Bowl, [.. bowls], "cold-bowls"));
        foreach (var w in _walkers)
        {
            if (w.Safe || Stage == 0 && w.Wait > 0 || w.Lost && Stage == 1) continue; var figure = Figure(w); bool taken = _dark.Any(d => d.Prey == w); figure.Move(Clock, O + w.At, w.Side * 2 + (w.Teaches ? 1 : 0), w.Fallen > 0 ? "lying" : taken ? "recoil" : w.Warm < .35f ? "mourn" : null, w.Fallen > 0 ? null : O + w.At + new Vector3(0, .8f, -.8f), sight.Eye); figure.Draw(scene, sight.Eye, blend, 0, "cold-kin", 1, 5);
        }
        if (_first is { } one) { var figure = Figure(one); var at = Vector3.Lerp(one.Before, one.At, blend); var palm = at + new Vector3(.78f, 1.42f, .30f); figure.Move(Clock, O + one.At, .5f, _firstFolds ? "warm" : "examine", O + palm, O + _fires[1].At); figure.Draw(scene, sight.Eye, blend, 0, "cold-kin", 1, 7); if (_firstFlame > 0) { fires.Add((O + palm, .42f * _firstFlame, _firstFolds ? .7f : 1, _firstFolds ? 0 : _wind)); sight.Lights.Add(LocalLight.Point(O + palm + new Vector3(0, .35f, 0), new Vector3(1, .55f, .22f) * 34 * _firstFlame * (_firstFolds ? .5f : 1), 14, true)); } }
        // Nobody ever carved it. Where it stands, there is only no snow and no light.
        foreach (var d in _dark) { float far = d.Before + (d.Far - d.Before) * blend; var (s, c) = SinCos(d.Way); var at = O + Mouth + new Vector3(s * far, 0, c * far); _flesh.Add(at, 0, 3.0f, 6.8f, .6f, .4f * MathF.Sin(time * .02f), time / 40, 1); for (int k = 0; k < 6; k++) { float a = k * 1.05f + time * .004f; var out_ = new Vector3(MathF.Sin(a), 0, MathF.Cos(a)); _flesh.Reach(at + out_ * 1.6f + new Vector3(0, 3.4f, 0), at + out_ * 3.4f + new Vector3(0, 5 + MathF.Sin(time * .03f + k), 0), at + out_ * 5 + new Vector3(0, 3, 0), at + out_ * (5 + MathF.Sin(time * .04f + k * 2)) + new Vector3(0, .4f + 1.2f * MathF.Sin(time * .025f + k), 0), .6f, .08f, time / 40, k); } }
        float chase = float.Lerp(_chaseBefore, _chase, blend); if (Stage == 2 && Since > 150) for (int i = 0; i < 6; i++) _flesh.Add(O + new Vector3((i % 3 - 1) * 3.0f, Floor(new(0, 0, chase)), chase + 3.5f + i / 3 * 2.5f), i, 3.2f, 8, .5f, .3f, time / 30, i); _flesh.Draw(scene, -1, "cold-dark");
        // Snow, and every flake shows the wind.
        if (Stage < 2 || hero.Z > Ramp - 6) for (int i = 0; i < 520; i++) { float drift = time * .05f + Wound(time) * .35f; float x = ((i * 7.31f + drift) % 40 + 40) % 40 - 20, y = ((i * 3.77f - time * .035f) % 11 + 11) % 11, z = (i * 5.93f) % 40 - 20; if (x * x + z * z > 2.2f) beams.Add(new(Set(O + new Vector3(hero.X + x, y, hero.Z + z), new(.035f + _wind * .45f, .022f, .022f)), new(.55f, .60f, .66f, 1))); }
        // The flame in the hand, and the wings around it.
        if (Clock - _drawn > 60) _drawn = Clock - 60; for (; _drawn < Clock; _drawn++) { _foldBefore = _fold; _fold += ((Folds ? 1 : 0) - _fold) * .13f; } float fold = _foldBefore + (_fold - _foldBefore) * blend; fold *= fold * (3 - 2 * fold);
        var back = -sight.Forward; var right = Vector3.Normalize(Vector3.Cross(sight.Forward, Vector3.UnitY)); var top = Vector3.Cross(right, sight.Forward); var hand = sight.Eye - back * .80f - top * (.31f - .05f * fold + MathF.Sin(time * .03f) * .005f) - right * (.24f - .20f * fold); Matrix4x4 Before(Vector3 at, float mirror = 1) => new(right.X * mirror, right.Y * mirror, right.Z * mirror, 0, top.X, top.Y, top.Z, 0, back.X, back.Y, back.Z, 0, at.X, at.Y, at.Z, 1);
        scene.Batches.Add(Living.Raw(Cradle, [new(Before(hand), Vector4.One)], "cold-cradle") with { Passes = RenderPass.Color });
        if (_flame > 0) { fires.Add((hand - top * .03f, .19f * (.45f + .55f * _flame), .9f, Folds ? 0 : _wind * Vector3.Dot(right, Vector3.UnitX))); sight.Lights.Add(LocalLight.Point(hand + top * .55f - back * .75f, new Vector3(1, .55f, .22f) * 9 * (.3f + .7f * _flame) * (1 - .45f * fold), 13, true) with { ShadowLayers = LocalLight.AllLayers }); }
        if (_fold > .01f) { var at = hand - top * (.55f * (1 - fold)); scene.Batches.Add(Living.Raw(Wing, [new(Matrix4x4.CreateRotationY(.9f * (1 - fold)) * Before(at - right * .02f), Vector4.One)], "cold-wing") with { Passes = RenderPass.Color }); scene.Batches.Add(Living.Raw(OtherWing, [new(Matrix4x4.CreateRotationY(-.9f * (1 - fold)) * Before(at + right * .02f), Vector4.One)], "cold-other") with { Passes = RenderPass.Color }); }
        foreach (var (from, to, at) in Rays) { float gone = (time - at) / 24; if (gone is < 0 or > 1 || Vector3.DistanceSquared(from, to) < .04f) continue; sight.Lights.Add(LocalLight.Point(Vector3.Lerp(from, to, Math.Clamp(gone * 5, .3f, .96f)), new Vector3(1, .66f, .24f) * 50 * (1 - gone), 12)); } Living.Cuts(scene, Rays, time, at => O.Y + Floor(at - O));
        if (Stage == 1) Living.Hold(scene, sight, Rays.Count > 0 ? MathF.Max(0, 1 - (time - Rays[^1].At) / 10) : 0, time, Voice(blend), Charge, 0);
        if (fires.Count > 0) scene.Batches.Add(Living.Fire(fires, "cold-fire")); if (beams.Count > 0) scene.Batches.Add(new(Flake, [.. beams]) { Id = "cold-snow", Passes = RenderPass.Color });
    }
    private static readonly Mesh Flake = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, 0, .8f, new(.010f, .012f, .016f)) };
    private static readonly (Vertex[], uint[]) OtherWing = ([.. Wing.Item1.Select(v => v with { Position = v.Position * new Vector3(-1, 1, 1), Normal = v.Normal * new Vector3(-1, 1, 1) })], [.. Wing.Item2.Chunk(3).SelectMany(t => (uint[])[t[0], t[2], t[1]])]);
    // How far the wind has carried the snow by now, about.
    private float _carried; private float _until; private float Wound(float time) { if (time > _until) { _carried += (time - _until) * _wind; _until = time; } return _carried; }
}
