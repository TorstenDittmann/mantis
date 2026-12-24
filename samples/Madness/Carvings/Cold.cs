using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The cold. The last of the city walk to the sea below, from fire to fire, and the wind blows the fires out. You carry a flame between them and fold your
/// wings around it when a gust comes, which makes you slow. At the ramp the fires also keep something out that the carvings never show. When all are
/// down, you go last. Nobody finished this carving.
/// </summary>
internal sealed class Cold(Vector3 origin) : History(origin)
{
    protected override int Stages => 3;

    private sealed class Fire(Vector3 at, float burns) { public Vector3 At = at; public float Burns = burns; }
    private sealed class Walker { public Vector3 At, Before; public float Warm = 1, Side; public int Wait, Fallen; public bool Lost, Safe; }
    private sealed class Dark { public double Way; public float Far = 30, Before = 30; public int Back; public Walker? Prey; }

    private const float Ramp = -72, Depth = 15, Shore = -128, Ring = 11.5f; private static readonly Vector3 Mouth = new(0, 0, -62);
    private readonly List<Fire> _fires = []; private readonly List<Walker> _walkers = []; private readonly List<Dark> _dark = [];
    private float _flame, _warm = 1, _wind; private int _gust, _seed, _saved, _left = 14; private float _chase; private bool _down;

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
            case 0: for (int i = 0; i < 6; i++) _fires.Add(new(new(i % 2 == 0 ? -4.5f : 4.5f, 0, 12 - i * 14), i == 0 ? 1 : i == 3 ? 0 : .7f)); for (int i = 0; i < 18; i++) _walkers.Add(new() { Side = (i % 3 - 1) * 1.5f, Wait = 120 + i * 170, At = new((i % 3 - 1) * 1.5f, 0, 26), Before = new((i % 3 - 1) * 1.5f, 0, 26) }); world.Aim("Carry the flame from fire to fire, so that they can pass"); break;
            case 1: for (int i = 0; i < 5; i++) { var (s, c) = SinCos(i * Math.Tau / 5); _fires.Add(new(Mouth + new Vector3(s * Ring, 0, c * Ring), .8f)); } for (int i = 0; i < Math.Max(10, _left); i++) { var (s, c) = SinCos(i * 2.4); var at = Mouth + new Vector3(s * (1.5f + i * .3f), 0, c * (1.5f + i * .3f)); _walkers.Add(new() { At = at, Before = at, Wait = 260 + i * 300 }); } _dark.Add(new() { Way = 2.2, Back = 300 }); world.Aim("Hold the ramp until all are down"); break;
            case 2: world.Aim("All are down. Go", O + new Vector3(0, -Depth, Shore)); break;
        }
    }
    private void Put(World world, double yaw) { var hero = world.Hero; hero.Place(world, O + _feet, yaw); hero.Feet = O + _feet with { Y = Floor(_feet) }; hero.Eye = hero.Feet + new Vector3(0, Tall, 0); }

    protected override void Move(World world, in PlayerCommand command)
    {
        float pace = (Folds ? 2.7f : 5.2f) * (.55f + .45f * _warm); Glide(world, command, pace, at =>
        {
            at.X = Math.Clamp(at.X, at.Z < Ramp ? -3.4f : -17, at.Z < Ramp ? 3.4f : 17); at.Z = Math.Clamp(at.Z, Stage == 2 ? Shore : Ramp + 1, Stage == 0 ? 24 : -44); foreach (var f in _fires) { var off = at - f.At; off.Y = 0; float far = Length(off); if (far < 1.1f && far > .01f) at += Scale(off, (1.1f - far) / far); } return at with { Y = Floor(at) };
        });
        _feet = world.Hero.Feet - O;
    }

    protected override void Play(World world)
    {
        foreach (var w in _walkers) w.Before = w.At; Blow(world); Carry(world);
        switch (Stage) { case 0: Road(world); break; case 1: Hold(world); break; case 2: Last(world); break; }
    }

    // ---- Wind and flame

    private const int Roar = 95, Lasts = 190;
    private void Blow(World world)
    {
        int every = Stage switch { 0 => 620 - Math.Min(200, Since / 14), 1 => 560, _ => 330 }; if (++_gust == every) world.Say("roar", O + _feet + new Vector3(-20, 3, 0), new(1, 0, 0), 1, "wind"); if (_gust > every + Lasts + Roar) _gust = 0; bool blows = _gust > every + Roar; _wind += ((blows ? 1 : .12f) - _wind) * .06f;
        foreach (var f in _fires) { if (f.Burns <= 0) continue; bool kept = Folds && Flat(f.At, _feet) < 2.8f; f.Burns -= World.Dt * (kept ? 0 : .009f + .17f * MathF.Max(0, _wind - .2f) * (.6f + .4f * SinCos(f.At.Z * 3 + Clock * .01).Sin)); if (f.Burns <= 0) { f.Burns = 0; world.Say("snuff", O + f.At, default, 1, "fire"); } }
        if (_flame > 0) { _flame -= World.Dt * (.012f + (Folds ? .03f : .62f) * MathF.Max(0, _wind - .2f)); if (_flame <= 0) { _flame = 0; world.Say("snuff", O + _feet, default, .6f, "hero"); if (Stage < 2) world.Aim("Your flame is out. Fetch another from a fire"); } }
    }
    private void Carry(World world)
    {
        foreach (var f in _fires)
        {
            if (Flat(f.At, _feet) > 2.3f) continue; if (_flame > .05f && f.Burns < .97f) { bool was = f.Burns <= 0; f.Burns = MathF.Min(1, f.Burns + World.Dt * 1.6f); if (was) world.Say("kindle", O + f.At, default, 1, "fire"); }
            if (f.Burns > .05f && _flame < .97f) { if (_flame <= 0) { world.Say("kindle", O + _feet, default, .5f, "hero"); world.Aim(Stage == 0 ? "Carry the flame from fire to fire, so that they can pass" : "Hold the ramp until all are down"); } _flame = MathF.Min(1, _flame + World.Dt * 2); }
        }
        _warm = Math.Clamp(_warm + World.Dt * (Beside(9) != null ? .25f : _flame > 0 ? .02f : Stage == 2 ? -.05f : -.045f), 0, 1); if (_warm <= 0) { world.Say("freeze", O + _feet, default, 1, "hero"); Harm(world, 2, O + _feet, 0); }
    }

    // ---- The road

    private void Road(World world)
    {
        foreach (var w in _walkers)
        {
            if (w.Lost || w.Safe || w.Wait-- > 0) continue; bool warm = false; foreach (var f in _fires) if (f.Burns > .02f && Flat(f.At, w.At) < 9.4f) { warm = true; break; }
            // Whoever falls can still be woken, by a flame that is close.
            if (w.Fallen > 0) { if (_flame > 0 && Flat(w.At, _feet) < 2.4f) { w.Fallen = 0; w.Warm = .6f; world.Say("wake", O + w.At, default, 1, "kin"); } else if (++w.Fallen > 780) { w.Lost = true; world.Say("headless", O + w.At, default, 1, "kin"); } continue; }
            w.Warm = Math.Clamp(w.Warm + World.Dt * (warm ? .3f : -.105f * (1 + _wind)), 0, 1); if (w.Warm <= 0) { w.Fallen = 1; world.Say("collapse", O + w.At, default, 1, "kin"); world.Aim("One has fallen. Bring the flame", O + w.At); continue; }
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
        if (_dark.Count == 1 && _saved + gone >= _walkers.Count / 2) { _dark.Add(new() { Way = _dark[0].Way + 2.6, Back = 200 }); world.Say("dread", O + Mouth, default, 1, "dark"); world.Aim("It is on the other side as well"); }
        foreach (var d in _dark)
        {
            d.Before = d.Far; if (d.Back > 0) { d.Back--; d.Far = MathF.Min(30, d.Far + 9 * World.Dt); if (d.Prey is { } lost) { lost.At = At(d); if (d.Far > 24) { lost.Lost = true; d.Prey = null; world.Say("headless", O + lost.At, default, 1, "kin"); } } if (d.Back == 0) world.Say("dread", O + At(d), default, .6f, "dark"); continue; }
            // It feels its way around the fires to the weakest one. No fire lets it through, and its breath puts them out.
            var weak = _fires.OrderBy(f => f.Burns + .25f * Math.Abs(Math.IEEERemainder(Math.Atan2(f.At.X, f.At.Z - Mouth.Z) - d.Way, Math.Tau)) + (_dark.Any(o => o != d && Nearest(o.Way) == f) ? 1 : 0)).First(); double turn = Math.IEEERemainder(Math.Atan2(weak.At.X, weak.At.Z - Mouth.Z) - d.Way, Math.Tau); d.Way += Math.Clamp(turn, -.32 * World.Dt, .32 * World.Dt); var guard = Nearest(d.Way); bool shut = guard.Burns > 0;
            float stop = shut ? Ring + 3.6f : 2; if (d.Far > stop) d.Far -= (shut ? 3 : 5.5f) * World.Dt; if (shut && d.Far < Ring + 4) { guard.Burns = MathF.Max(0, guard.Burns - (Folds && Flat(guard.At, _feet) < 2.8f ? .01f : .085f) * World.Dt); if (guard.Burns == 0) world.Say("snuff", O + guard.At, default, 1, "fire"); if (Clock % 90 == 0) world.Say("breath", O + At(d), default, 1, "dark"); }
            if (shut && d.Far < Ring) { d.Back = 260; world.Say("shriek", O + At(d), default, 1, "dark"); continue; }
            if (d.Far < Ring) { var prey = _walkers.Where(w => !w.Lost && !w.Safe).OrderBy(w => Flat(w.At, At(d))).FirstOrDefault(); if (Flat(At(d), _feet) < 3) { Harm(world, .45f, O + At(d), 12); _flame = 0; d.Back = 300; } else if (prey != null && Flat(prey.At, At(d)) < 3) { d.Prey = prey; d.Back = 420; world.Say("taken", O + prey.At, default, 1, "kin"); } }
        }
        if (gone > _walkers.Count / 2) { Harm(world, 2, O + _feet, 0); return; } if (waiting == 0) Next(world);
    }

    // ---- The last one

    private void Last(World world)
    {
        // The dark comes down behind you as fast as you are when you do not look after the flame.
        if (Since > 150) _chase -= (_flame > 0 ? 4.3f : 7) * World.Dt; if (Since == 150) world.Say("dread", O + Mouth, default, 1, "dark"); if (_chase < _feet.Z - 2 && !_down) { Harm(world, 2, O + new Vector3(0, 0, _chase), 0); return; }
        if (_feet.Z < Shore + 3 && !_down) { _down = true; world.Say("shore", O + _feet, default, 1, "water"); world.Aim("Nobody came back to finish this"); _saved = Since; } if (_down && Since - _saved > 420) Next(world);
    }

    protected override Vector3 Disturb(World world, Vector3 from, Vector3 way)
    {
        float far = 40; Dark? hit = null; foreach (var d in _dark) if (Meets(from - O, way, At(d) + new Vector3(0, 2, 0), 3.4f) is >= 0 and var t && t < far) (far, hit) = (t, d); if (hit == null) return from + Scale(way, far);
        if (hit.Prey is { } prey) { prey.At = Exact.Lerp(prey.At, Mouth, .4f); hit.Prey = null; world.Say("freed", O + prey.At, default, 1, "kin"); } hit.Back = 230; world.Say("shriek", O + At(hit), way, 1, "dark"); return from + Scale(way, far);
    }

    public override IEnumerable<(string, string)> Prompts(World world) => Stage < 2 && Since < 1500 ? Stage == 0 ? [("aim", "Fold your wings around the flame")] : [("aim", "Fold your wings around the flame"), ("fire", "Drive it off")] : [];
    public override string Where(World world) => $"{base.Where(world)} flame {_flame:0.0} warm {_warm:0.0} wind {_wind:0.0} saved {_saved} lost {_walkers.Count(w => w.Lost)} fires {string.Join(" ", _fires.Select(f => $"{f.Burns:0.0}"))} dark {string.Join(" ", _dark.Select(d => $"{d.Way:0.0}:{d.Far:0}"))} {_chase:0}";

    // ---- The one who plays by itself

    protected override PlayerCommand Think(World world)
    {
        bool gust = _wind > .22f || _gust > 100000; PlayerCommand Go(Vector3 to, Vector3? look = null, float near = 1.7f) { var way = to - _feet; way.Y = 0; float far = Length(way); var command = Steer(world, look ?? O + _feet + new Vector3(way.X, 1.8f, way.Z), far > near ? way : default); return gust && _flame > 0 ? command with { Held = PlayerButtons.Aim } : command; }
        if (Stage == 2) return Go(new(0, 0, Shore), O + new Vector3(0, Floor(_feet with { Z = _feet.Z - 9 }) + 1.6f, _feet.Z - 9), .5f);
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

    // ---- The picture, plain

    private static readonly EnvironmentMap Night = EnvironmentMap.Bake(16, 8, [.. Enumerable.Range(0, 128).Select(i => Vector3.Lerp(new(.055f, .075f, .11f), new(.05f, .06f, .075f), i / 16 / 7f))]);
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        var kin = new List<Instance>(); var red = new List<Instance>(); var stone = new List<Instance>(); var glow = new List<Instance>(); var beams = new List<Instance>(); var dark = new List<Instance>(); float blend = sight.Blend, time = Clock - 1 + blend; var hero = sight.Eye - O; scene.Environment = new EnvironmentLighting(Night) { Intensity = Stage == 2 ? Math.Clamp(1 + (_feet.Z - Ramp) / 30, .1f, 1) : 1 }; scene.ClearColor = new(.014f, .019f, .028f, 1); var snow = new Vector4(.50f, .54f, .60f, 1); var tone = new Vector4(.30f, .30f, .29f, 1);
        stone.Add(new(Set(O + new Vector3(0, -.5f, (60 + Ramp) / 2), new(150, 1, 60 - Ramp)), snow)); foreach (int k in (int[])[-1, 1]) stone.Add(new(Set(O + new Vector3(k * 39.5f, -.5f, Ramp - 30), new(71, 1, 60)), snow));
        for (int i = 0; i < 26; i++) { float z = 26 - i / 2 * 9, x = (i % 2 == 0 ? -1 : 1) * (21 + i * 5 % 7), high = 9 + i * 7 % 12; if (z > Ramp - 20) { stone.Add(new(Set(O + new Vector3(x, high / 2, z), new(7, high, 7.4f)), tone)); stone.Add(new(Set(O + new Vector3(x, high + .2f, z), new(7.3f, .5f, 7.7f)), snow)); } }
        // The way down, between walls, to the black water.
        for (int i = 0; i < 28; i++) { float z = Ramp - 1 - i * 2; stone.Add(new(Set(O + new Vector3(0, Floor(new(0, 0, z)) - .5f, z), new(8, 1, 2.05f)), tone)); foreach (int k in (int[])[-1, 1]) stone.Add(new(Set(O + new Vector3(k * 4.6f, Floor(new(0, 0, z)) + 3, z), new(1.2f, 9, 2.05f)), tone * (i % 5 == 0 ? .8f : 1))); if (i > 3) stone.Add(new(Set(O + new Vector3(0, Floor(new(0, 0, z)) + 7.4f, z), new(9, 1, 2.05f)), tone)); }
        dark.Add(new(Set(O + new Vector3(0, -Depth - .4f, Shore - 40), new(90, .4f, 80)), new(.01f, .015f, .02f, 1)));
        foreach (var f in _fires) { stone.Add(new(Set(O + f.At + new Vector3(0, .55f, 0), new(1.1f, 1.1f, 1.1f), .6f), tone)); if (f.Burns <= 0) continue; float beat = .85f + .15f * MathF.Sin(time * .31f + f.At.Z), b = .25f + .75f * f.Burns; for (int k = 0; k < 4; k++) glow.Add(new(Set(O + f.At + new Vector3(MathF.Sin(time * .2f + k) * .1f + _wind * k * .22f, 1.3f + k * .36f * b, 0), new((.8f - k * .17f) * b * beat)), new(1, .42f - k * .05f, .08f, 1))); sight.Lights.Add(LocalLight.Point(O + f.At + new Vector3(0, 2.2f, 0), new Vector3(1, .52f, .2f) * 130 * b * beat, 22)); }
        foreach (var w in _walkers) { if (w.Safe || Stage == 0 && w.Wait > 0) continue; if (w.Lost && Stage == 1) continue; var at = O + Vector3.Lerp(w.Before, w.At, blend); Kin(kin, red, at, 0, w.Lost ? 0 : time * (.3f + w.Warm) + w.Wait, lies: w.Fallen > 0); if (w.Lost) stone.Add(new(Set(at + new Vector3(0, .3f, 0), new(2.4f, .9f, 2.8f), .3f), snow)); }
        // Nobody ever carved it. Where it stands, there is only no snow and no light.
        foreach (var d in _dark) { float far = d.Before + (d.Far - d.Before) * blend; var (s, c) = SinCos(d.Way); var at = O + Mouth + new Vector3(s * far, 0, c * far); for (int i = 0; i < 26; i++) { float a = i * 2.399963f, up = (i + .5f) / 26; dark.Add(new(Set(at + new Vector3(MathF.Cos(a + time * .01f) * 2.6f * (1 - up * .5f), up * 6.2f, MathF.Sin(a + time * .01f) * 2.6f * (1 - up * .5f)), new(2.6f + .5f * MathF.Sin(time * .05f + i))), new(0, 0, 0, 1))); } }
        if (Stage == 2 && Since > 150) for (int i = 0; i < 30; i++) dark.Add(new(Set(O + new Vector3((i % 6 - 2.5f) * 2.2f, Floor(new(0, 0, _chase)) + i / 6 * 2, _chase + 1.5f + MathF.Sin(time * .05f + i) * .6f), new(3.4f)), new(0, 0, 0, 1)));
        // Snow, and every flake shows the wind.
        for (int i = 0; i < 420; i++) { float drift = time * (.05f + .0f) + Wound(time) * .35f; float x = ((i * 7.31f + drift) % 40 + 40) % 40 - 20, y = ((i * 3.77f - time * .035f) % 11 + 11) % 11, z = (i * 5.93f) % 40 - 20; if (Stage == 2 && hero.Z - 0 < Ramp - 6) break; beams.Add(new(Set(O + new Vector3(hero.X + x, y, hero.Z + z), new(.05f + _wind * .5f, .035f, .035f)), new(.35f, .3f, .3f, 1))); }
        // The flame in the hand, and the wings around it.
        var right = Vector3.Normalize(Vector3.Cross(sight.Forward, Vector3.UnitY)); var top = Vector3.Cross(right, sight.Forward); var hand = sight.Eye + sight.Forward * .95f - top * .42f - right * .26f; stone.Add(new(Rod(sight.Eye - right * .5f - top * .8f, hand, .07f), new(.30f, .36f, .33f, 1))); if (_flame > 0) { for (int k = 0; k < 3; k++) glow.Add(new(Set(hand + top * (.07f + k * .06f) + right * (Folds ? 0 : _wind * k * .05f), new((.13f - k * .03f) * (.4f + .6f * _flame))), new(1, .5f, .1f, 1))); sight.Lights.Add(LocalLight.Point(hand + top * .3f + sight.Forward * .3f, new Vector3(1, .55f, .22f) * 26 * (.3f + .7f * _flame) * (Folds ? .5f : 1), 13)); }
        if (Folds) foreach (int k in (int[])[-1, 1]) for (int j = 0; j < 5; j++) kin.Add(new(Rod(sight.Eye + right * (k * (1.15f - j * .1f)) - top * 1.1f, sight.Eye + sight.Forward * 1.25f + right * (k * (.95f - j * .17f)) + top * (.10f - j * .1f), .16f), new(.34f, .32f, .27f, 1)));
        foreach (var (from, to, at) in Rays) { float age = (time - at) / 24; if (age is < 0 or > 1 || Vector3.DistanceSquared(from, to) < .04f) continue; beams.Add(new(Rod(from, to, .07f * (1 - age)), Vector4.One)); sight.Lights.Add(LocalLight.Point(to, new Vector3(.5f, .9f, 1) * 60 * (1 - age), 12)); }
        for (int i = 0; i < 5; i++) if (Charge > i + .99f && Stage == 1) beams.Add(new(Set(sight.Eye + sight.Forward * 1.1f + right * (.42f + i * .04f) - top * .5f, new(.025f)), Vector4.One));
        void Add(Mesh mesh, List<Instance> parts, string id) { if (parts.Count > 0) scene.Batches.Add(new(mesh, [.. parts]) { Id = id }); }
        Add(Block, kin, "cold-kin"); Add(Ball, red, "cold-red"); Add(Block, stone, "cold-stone"); Add(Glow, glow, "cold-glow"); Add(Beam, beams, "cold-beams"); Add(Ball, dark, "cold-dark");
    }
    // How far the wind has carried the snow by now, about.
    private float _carried; private float _until; private float Wound(float time) { if (time > _until) { _carried += (time - _until) * _wind; _until = time; } return _carried; }
}
