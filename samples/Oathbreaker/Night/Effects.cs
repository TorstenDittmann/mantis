using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// What a blow, a step or a death leaves in the air and on the ground. It follows <see cref="World.Cues"/>, so nobody has to call it:
/// <c>World.Say("clash", at, direction)</c> is enough. Directions point the way the blow travels.
/// </summary>
/// <remarks>
/// clash: steel on steel. parry: a clash that leaves a crescent of light. hit: blood; Who is the one it runs out of. break and rubble: dust and chips.
/// land and fall: a body meets the ground. step: a boot print in snow. ash: a vampire burns up, Who. burn: daylight on skin. drink: blood drawn from At
/// along Direction. gleam: something can be read there. bat: a swarm bursts out of At. roar and bell: the air shakes. gate and door: dust from the frame.
/// </remarks>
internal sealed class Effects
{
    private const int MostMarks = 360;
    // Boxes in metres: kind of mark, middle, up, ahead, width over length, length, depth, seed, opacity, start.
    // Added to the opacity of blood that fell on snow.
    private const float Soaked = 1;
    internal readonly record struct Mark(int Kind, Vector3 At, Vector3 Up, Vector3 Ahead, float Wide, float Long, float Depth, float Seed, float Opacity, float Start);
    private readonly record struct Glint(int Kind, Matrix4x4 Place, float Start, float Span, float Seed, float Strength);
    private readonly record struct Swarm(Vector3 At, float Start, int Count, uint Seed);

    private readonly Mesh _glint, _mark, _bat;
    private readonly Queue<Mark> _marks = [];
    private readonly List<Glint> _glints = [];
    private readonly List<Swarm> _swarms = [];
    private readonly List<(ulong Id, float End)> _running = [];
    private readonly Dictionary<string, int> _bloody = [];
    private readonly ParticleSet _air = new(32_768);
    private ImpactEffects _blasts = new(1);
    private ulong _ids; private float _breath, _toil, _dust; private int _last;

    /// <summary>How hard the player was just hit, from 0 to 1, and how bright the last parry still is. The film over the picture shows both.</summary>
    public float Hurt { get; private set; }
    public float Shine { get; private set; }
    /// <summary>How much a heavy blow still shakes the picture, from 0 to 1. It is smeared for that long.</summary>
    public float Jolt { get; private set; }

    public Effects(Assets assets)
    {
        Vertex[] sheet = [Corner(-1, -1), Corner(1, -1), Corner(1, 1), Corner(-1, 1)]; static Vertex Corner(int x, int y) => new(new(x, y, 0), Vector3.UnitZ, Vector4.One, new(x * .5f + .5f, y * .5f + .5f));
        _glint = new(sheet, [0, 1, 2, 0, 2, 3]) { Shading = assets.Surface("night_glint").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Premultiplied, Fog = false, Order = 2 }) };
        _mark = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Shading = assets.Surface("night_mark").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Mix, DepthTest = false, Cull = MaterialCull.Front, Order = -10 }) };
        _bat = Bat(assets.Surface("night_bat").CreateMaterial(new PbrMaterial(Vector4.One, 0, .7f), new MaterialState { Blend = MaterialBlend.Opaque }));
    }

    public void Reset()
    {
        _marks.Clear(); _glints.Clear(); _swarms.Clear(); _running.Clear(); _bloody.Clear(); _air.Clear(); _blasts = new(1);
        (_ids, _breath, _toil, _dust, Hurt, Shine, Jolt) = (0, .8f, 0, 0, 0, 0, 0);
    }

    /// <summary>Called after every tick. All that follows depends on the cues and the tick alone.</summary>
    public void Tick(World world)
    {
        // The snow and the stones are clean again when the world is laid out anew.
        if (world.Tick <= _last) Reset(); _last = world.Tick;
        float now = world.Time / 60f; _air.Advance(now); Hurt *= .915f; Shine *= .86f; Jolt = Jolt < .04f ? 0 : Jolt * .85f; _dust *= .975f;
        for (int i = _running.Count - 1; i >= 0; i--) if (_running[i].End < now) { _blasts.Remove(_running[i].Id); _running.RemoveAt(i); }
        _glints.RemoveAll(g => now > g.Start + g.Span); _swarms.RemoveAll(s => now > s.Start + 5);
        foreach (var cue in CollectionsMarshal.AsSpan(world.Cues)) Follow(world, cue, now);
        Breathe(world, now);
    }

    private void Follow(World world, in Cue cue, float now)
    {
        uint seed = Hash((uint)world.Tick * 31 + (uint)++_ids * 977); var way = cue.Direction.LengthSquared() > 1e-6f ? Vector3.Normalize(cue.Direction) : Vector3.UnitY;
        var at = cue.At; float force = cue.Strength <= 0 ? 1 : Math.Clamp(cue.Strength, .2f, 4);
        float? floor = Floor(world, at); bool snow = floor is { } level && InSnow(at with { Y = level });
        if (cue.Name is "hit" && force >= 1.3f || cue.Name is "break" && cue.Who != null || cue.Name is "death") Jolt = 1; else if (cue.Name is "swing" && force >= 1.3f) Jolt = MathF.Max(Jolt, .7f);
        switch (cue.Name)
        {
            case "clash":
                Flash(0, at, .62f + .22f * force, .13f, seed, 5.5f * force, now); Flash(1, at, .9f * force, .16f, seed, .3f * force, now);
                Blast(Palette.Clash(floor, force), at, Vector3.Normalize(Vector3.UnitY * .55f - way), seed, now); break;
            case "parry":
                Flash(0, at, 1.4f, .20f, seed, 8, now); Flash(1, at, 2, .26f, seed, .3f, now); Crescent(at, way, seed, now); Shine = 1;
                Blast(Palette.Parry(floor), at, Vector3.Normalize(Vector3.UnitY * .8f - way), seed, now); break;
            case "clang" or "scrape":
                // A blade on a wall. The direction is the way the wall faces.
                bool rubs = cue.Name == "scrape"; if (!rubs) Flash(0, at, .5f, .10f, seed, 3.5f, now);
                Blast(rubs ? Palette.Scrape(floor) : Palette.Clash(floor, .8f), at, Vector3.Normalize(way + Vector3.UnitY * .4f), seed, now); break;
            case "hit":
                // What the knight strikes is torn open: more blood, and the air jumps back from the blow.
                if (cue.By == world.Hero.Id && cue.By != null) { force = Min(4, force * 1.35f); Flash(1, at, .75f * force, .18f, seed, .32f, now); }
                if (Find(world, cue.Who)?.Kind.Skin == Stuff.Steel) { Flash(0, at, .5f + .15f * force, .10f, seed, 4, now); Blast(Palette.Clash(floor, .7f * force), at, Vector3.Normalize(Vector3.UnitY * .6f - way), seed + 9, now); }
                Bleed(world, at, way, force, seed, floor, now); if (cue.Who == world.Hero.Id) Hurt = Min(1, Hurt + .45f + .25f * force); break;
            // A guard or a balance that gives way, and masonry that does.
            case "break" when cue.Who != null: Flash(1, at, 1.6f, .20f, seed, .35f, now); Blast(Palette.Shake(1.7f), at, way, seed, now); break;
            case "rubble":
                // Thirty stones land when a pillar comes down. Each finds the air full of the dust of those before it and adds less.
                // Where somebody fights, the dust stays at the floor, so that the next blow can be seen coming. Elsewhere, and over their heads, it may rise.
                float thick = 1 / (1 + .05f * _dust), room = 99; _dust += MathF.Min(force, 1.5f); bool low = floor is { } r && at.Y - r < 1.7f;
                foreach (var who in world.Fighters) if (who.Alive) room = MathF.Min(room, Vector2.Distance(new(who.Feet.X, who.Feet.Z), new(at.X, at.Z)));
                float over = MathF.Max(room - 3.5f, at.Y - world.Hero.Feet.Y - 2.4f); if (over > 1) Blast(Palette.Break(floor, MathF.Min(force, 1.8f), 1.3f * thick * MathF.Min(over / 2, 1)), at, Vector3.UnitY, seed, now);
                else Blast(Palette.Rubble(floor, MathF.Min(force, 1.8f), thick), low ? at with { Y = floor!.Value + .05f } : at, Vector3.UnitY, seed, now);
                if (floor is { } bed && at.Y - bed < 1.2f) Lay(new(5, at with { Y = bed }, Vector3.UnitY, Turned(seed), 1, .9f * force, .3f, Unit(seed), .8f, now)); break;
            case "break":
                Blast(Palette.Break(floor, force), at, cue.Direction.LengthSquared() > 1e-6f ? Vector3.Normalize(way + Vector3.UnitY * .5f) : Vector3.UnitY, seed, now);
                if (floor is { } b && at.Y - b < 1.2f) Lay(new(5, at with { Y = b }, Vector3.UnitY, Turned(seed), 1, .9f * force, .3f, Unit(seed), .8f, now)); break;
            case "timber": Blast(Palette.Splinter(floor, force), at, Vector3.Normalize(way + Vector3.UnitY * .6f), seed, now); break;
            // The blade in the ground: the floor jumps, and stone gives sparks.
            case "thud":
                if (snow) { Blast(Palette.Snow(at.Y, 1.3f * force), at, way, seed, now); break; }
                Blast(Palette.Dust(at.Y, 1.1f * force), at, way, seed, now); Blast(Palette.Clash(at.Y, .7f), at, way, seed + 3, now); Flash(0, at, .4f, .08f, seed, 2.5f, now);
                Lay(new(5, at, Vector3.UnitY, Turned(seed), 1, .35f * force, .15f, Unit(seed), .7f, now)); break;
            // Whoever is thrown back drags the dust along.
            case "reel" when force >= .7f && floor is { } under: Blast(snow ? Palette.Snow(under, .8f * force) : Palette.Dust(under, .9f * force), at with { Y = under + .05f }, Vector3.Normalize(way + Vector3.UnitY), seed, now); break;
            case "land" or "fall":
                bool body = cue.Name == "fall"; if (floor is not { } g) break;
                Blast(snow ? Palette.Snow(g, body ? 1.5f * force : force) : Palette.Dust(g, body ? 1.2f * force : .8f * force), at with { Y = g + .05f }, Vector3.UnitY, seed, now);
                if (snow) Lay(new(3, at with { Y = g }, Vector3.UnitY, body && way.Y < .9f ? Flat(way) : Turned(seed), body ? .55f : .8f, body ? 2.1f : 1.1f, .3f, Unit(seed), .9f, now)); break;
            case "step": Step(world, cue, way, force, seed, floor, snow, now); break;
            case "ash":
                Blast(Palette.Ash, at + new Vector3(0, .9f, 0), Vector3.UnitY, seed, now); Flash(1, at + Vector3.UnitY, 2.6f, .9f, seed, .55f, now);
                if (floor is { } f) Lay(new(4, at with { Y = f }, Vector3.UnitY, Turned(seed), .8f, 2.3f, .35f, Unit(seed), 1, now + .5f)); break;
            // Something here can be read.
            case "gleam": Flash(3, at, .33f, 1.5f, seed, 1.2f, now); break;
            case "burn": Blast(Palette.Burn(force), at, Vector3.UnitY, seed, now); break;
            case "drink": Blast(Palette.Drink, at, way, seed, now); break;
            case "bat": _swarms.Add(new(at, now, (int)(34 * force), seed)); Blast(Palette.Smoke, at, Vector3.UnitY, seed, now); break;
            case "roar" or "bell": Blast(Palette.Shake(cue.Name == "bell" ? 9 : 5 * force), at, way, seed, now); break;
            case "gate" or "door": if (floor is { } s) Blast(snow ? Palette.Snow(s, 1.6f * force) : Palette.Dust(s, 1.4f * force), at with { Y = s + .1f }, Vector3.UnitY, seed, now); break;
        }
    }

    private void Bleed(World world, Vector3 at, Vector3 way, float force, uint seed, float? floor, float now)
    {
        var spray = Vector3.Normalize(way + new Vector3(0, .35f, 0)); Blast(Palette.Blood(floor, force), at, spray, seed, now); Blast(Palette.Drops(force), at, spray, seed + 1, now); Flash(0, at, .34f, .08f, seed, 1.1f, now);
        // Drops that fly on land where the ground or a wall stops them.
        int count = 2 + (int)(2.5f * force);
        for (int i = 0; i < count; i++)
        {
            uint k = Hash(seed + (uint)i * 7919); float reach = .25f + 1.9f * Unit(k) * force * .7f, swing = (Unit(k * 3 + 1) - .5f) * 1.1f, size = (.30f + .55f * Unit(k * 5 + 2)) * (i == 0 ? 1.25f : 1) * Sqrt(force);
            var go = Vector3.Transform(Flat(way), Quaternion.CreateFromAxisAngle(Vector3.UnitY, swing));
            if (Hit(world.Level, at, go, reach + .3f) is { } wall) { Lay(new(0, wall.At - new Vector3(0, .1f * reach, 0), wall.Normal, -Vector3.UnitY, .8f, size, .25f, Unit(k), .95f, now + .06f)); continue; }
            var to = at + go * reach; if (!world.Level.Ground(to, .3f, 3, out var ground)) continue;
            Lay(new(0, to with { Y = ground.Height }, ground.Normal, go, .6f + .4f / (1 + reach), size, .18f, Unit(k), InSnow(to) ? Soaked + .95f : .95f, now + Sqrt(2 * Max(at.Y - ground.Height, .05f) / 9.81f) * .8f));
        }
    }

    // Direction is the way the foot points. Strength is the weight on it.
    private void Step(World world, in Cue cue, Vector3 way, float force, uint seed, float? floor, bool snow, float now)
    {
        if (floor is not { } g) return; string who = cue.Who ?? "";
        var ahead = way.Y > .9f ? Turned(seed) : Flat(way); var at = cue.At with { Y = g };
        var side = Vector3.Cross(Vector3.UnitY, ahead); int left = Math.Max(0, _bloody.GetValueOrDefault(who) - 1); var body = Find(world, cue.Who);
        int foot = body != null && Vector3.Dot(cue.At - body.Feet, side) < 0 ? 2 : 1;
        foreach (var m in _marks) if (m.Kind == 0 && m.Up.Y > .8f && Vector3.DistanceSquared(m.At, at) < m.Long * m.Long * .12f) { left = 7; break; }
        _bloody[who] = left;
        if (snow)
        {
            Lay(new(foot, at, Vector3.UnitY, ahead, .42f, .36f, .12f, Unit(seed), .95f, now));
            if (force > .7f) Blast(Palette.Kick(g, force), at + new Vector3(0, .05f, 0), Vector3.Normalize(Vector3.UnitY - ahead * .6f), seed, now);
        }
        else if (left > 0) Lay(new(0, at, Vector3.UnitY, ahead, .42f, .30f, .10f, Unit(seed), .14f * left, now));
        if (!snow && force > 1.2f) Blast(Palette.Dust(g, .55f), at + new Vector3(0, .04f, 0), Vector3.UnitY, seed, now);
    }

    // The living breathe white clouds in the cold. The dead do not.
    private void Breathe(World world, float now)
    {
        var hero = world.Hero; float pace = Vector3.Distance(hero.Feet, hero.Before) * 60; _toil += (Math.Clamp(pace / 6, 0, 1) - _toil) * .008f;
        if (now < _breath || !hero.Alive) return;
        _breath = now + 3.6f - 2.3f * _toil; if (!Cold(hero.Feet)) return;
        var head = hero.Joint(Rig.Head); var look = Vector3.Normalize(Vector3.Transform(Vector3.UnitZ, head.Rotation)); uint seed = Hash((uint)world.Tick);
        _air.Start(Palette.Breath with { Direction = Vector3.Normalize(look + new Vector3(0, .12f, 0)), Speed = new(.5f + .5f * _toil, 1 + _toil) }, seed, head.Position + Vector3.Transform(new(0, .05f, .16f), head.Rotation) + (hero.Feet - hero.Before) * 5, now);
    }

    /// <summary>Gusts lift loose snow and drive it over the ground in low veils.</summary>
    public void Drift(World world, WindField wind, float snow)
    {
        if (world.Tick % 7 != 0 || snow < .05f) return;
        uint seed = Hash((uint)world.Tick * 53 + 11); float far = 3 + 12 * Unit(seed), turn = Unit(seed + 1) * Tau; var at = world.Hero.Feet + new Vector3(Sin(turn) * far, 0, Cos(turn) * far);
        var blow = wind.At(at + Vector3.UnitY); float speed = blow.Length(); if (speed < 1.2f || Unit(seed + 2) > speed / 7 || !world.Level.Ground(at, 1.5f, 4, out var ground)) return;
        at.Y = ground.Height; if (!InSnow(at)) return;
        if (_air.Start(Palette.Veil with { Direction = Vector3.Normalize(blow + new Vector3(0, .06f * speed, 0)), Speed = new(speed * .7f, speed), StartColor = Palette.White, EndColor = Palette.White }, seed, at + new Vector3(0, .16f, 0), world.Time / 60f) is { } veil) veil.Wind = blow;
    }

    private void Blast(ImpactEffect effect, Vector3 at, Vector3 normal, uint seed, float now)
    {
        if (normal.LengthSquared() < 1e-6f) normal = Vector3.UnitY; ulong id = ++_ids << 8;
        _blasts.Record(new(id, now, at, normal, default, seed), effect); _running.Add((id, now + effect.Span + .1f));
    }

    private void Flash(int kind, Vector3 at, float size, float span, uint seed, float strength, float now) =>
        _glints.Add(new(kind, Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(at), now, span, Unit(seed), strength));

    // The blade that turned the blow aside swept across its way, so the crescent stands across it and leans.
    private void Crescent(Vector3 at, Vector3 way, uint seed, float now)
    {
        var front = way.Y > .9f ? Vector3.UnitZ : Flat(way); float lean = .55f + .5f * Unit(seed); var side = Vector3.Cross(Vector3.UnitY, front);
        var up = Vector3.Normalize(Vector3.UnitY * Cos(lean) + side * Sin(lean)); side = Vector3.Cross(up, front); const float size = 1.15f;
        var middle = at + front * .10f - up * (size * .52f);
        _glints.Add(new(2, new Matrix4x4(side.X * size, side.Y * size, side.Z * size, 0, up.X * size, up.Y * size, up.Z * size, 0, front.X, front.Y, front.Z, 0, middle.X, middle.Y, middle.Z, 1), now, .38f, Unit(seed), 5));
    }

    private void Lay(in Mark mark) { if (_marks.Count >= MostMarks) _marks.Dequeue(); _marks.Enqueue(mark); }

    /// <summary>Marks go down before what one can see through is put in order, and <see cref="Air"/> comes after.</summary>
    public void Ground(Scene scene, in Sight sight)
    {
        var eye = sight.Eye; float time = sight.Seconds; var places = new List<Instance>(); var data = new List<Vector4>(); Vector3 low = new(1e9f), high = new(-1e9f);
        foreach (var m in _marks.Concat(Handwriting.Hands))
        {
            float far = m.Kind > 5 ? 20 : 55; if (time < m.Start || Vector3.DistanceSquared(m.At, eye) > far * far) continue;
            // Near the eye the snow itself is pressed in, see Prints.
            float shown = m.Opacity; if (m.Kind is > 0 and < 4 && (shown *= Skies.Smooth(Prints.From, Prints.To, Vector3.Distance(m.At, eye))) < .01f) continue;
            var side = Vector3.Normalize(Vector3.Cross(m.Up, m.Ahead)); var ahead = Vector3.Cross(side, m.Up); float wide = m.Long * m.Wide, deep = m.Depth * 2;
            places.Add(new(new(side.X * wide, side.Y * wide, side.Z * wide, 0, m.Up.X * deep, m.Up.Y * deep, m.Up.Z * deep, 0, ahead.X * m.Long, ahead.Y * m.Long, ahead.Z * m.Long, 0, m.At.X, m.At.Y, m.At.Z, 1),
                new(m.Kind + Math.Clamp(m.Seed, .001f, .998f), shown, m.Start, m.Wide)));
            data.Add(new(m.At, m.Depth)); low = Vector3.Min(low, m.At - new Vector3(m.Long + .5f)); high = Vector3.Max(high, m.At + new Vector3(m.Long + .5f));
        }
        // Boot prints read the picture behind them, and every lit shader has another version for frames that can be read. One mark that nobody sees keeps it to that one.
        if (places.Count == 0) { var under = eye - new Vector3(0, 400, 0); places.Add(new(Matrix4x4.CreateScale(.01f) * Matrix4x4.CreateTranslation(under), default)); data.Add(new(under, .01f)); (low, high) = (under - Vector3.One, under + Vector3.One); }
        scene.Batches.Add(new(_mark, [.. places]) { Passes = RenderPass.Transparent, Data = [.. data], Bounds = new(low, high), Id = "marks" });
    }

    /// <summary>Bats, and the bats that circle the towers.</summary>
    public void Bats(Scene scene, in Sight sight)
    {
        float time = sight.Seconds; var bats = new List<Instance>();
        void Add(Vector3 roost, int count, int kind, float start, uint seed, float size)
        { for (int i = 0; i < count; i++) { uint k = Hash(seed + (uint)i * 101); bats.Add(new(Matrix4x4.CreateTranslation(roost), new(Unit(k), kind, start, size * (.8f + .5f * Unit(k * 7 + 3))))); } }
        // They keep to the open air, so nobody meets one in a room.
        if (Cold(sight.Eye)) { Add(new(-25, Layout.TowerTop + 4, -16), 22, 0, 0, 5, .55f); if (sight.Eye.Z > 20) Add(new(0, Layout.GateTowerTop + 7, 34), 16, 0, 0, 77, .55f); }
        foreach (var s in _swarms) Add(s.At, s.Count, 1, s.Start, s.Seed, .42f);
        if (bats.Count == 0) return;
        Vector3 low = new(1e9f), high = new(-1e9f); foreach (var b in bats) { var p = b.Model.Translation; low = Vector3.Min(low, p - new Vector3(45, 12, 45)); high = Vector3.Max(high, p + new Vector3(45, 40, 45)); }
        scene.Batches.Add(new(_bat, [.. bats]) { Passes = RenderPass.Color, Bounds = new(low, high), Id = "bats" });
    }

    public void Air(Scene scene, in Sight sight, WindField wind)
    {
        float time = sight.Seconds; _air.Draw(scene);
        // Indoors the eye is used to the dark and sees everything up to twice as bright, but a flash must not blind it there.
        float dim = MathF.Min(1, MathF.Pow(2.4f, .45f - (scene.HdrExposure ?? .45f)));
        _blasts.Wind = wind.At(sight.Eye) * .5f; _blasts.Advance(time); _blasts.Draw(scene); foreach (var light in _blasts.Lights()) sight.Lights.Add(light with { Intensity = light.Intensity * dim, Scatter = .12f * dim });
        var glints = new List<Instance>();
        foreach (var g in _glints) { float age = (time - g.Start) / g.Span; if (age is >= -.2f and < 1) glints.Add(new(g.Place, new(g.Kind, Max(age, 0), g.Seed, g.Strength * dim))); }
        if (glints.Count > 0) scene.Batches.Add(new(_glint, [.. glints]) { Passes = RenderPass.Transparent });
    }

    // What the ground is ------------------------------------------------------------------------------------------------

    /// <summary>Whether snow lies here: under the open sky and not on the tower's or the chapel's roof beams, or below the hole in the chapel's roof.</summary>
    public static bool InSnow(Vector3 at) => Cold(at) && !Night.Sheltered(at) || ChapelSnow.Lies(at);
    /// <summary>Whether breath shows here. The crypt is cold too.</summary>
    public static bool Cold(Vector3 at) => at.Z > Layout.ChapelSouth || at.Y < -2 || Abs(at.X) > Layout.HallHalf + 2;

    private static Fighter? Find(World world, string? who) { if (who == null) return null; if (world.Hero.Id == who) return world.Hero; foreach (var foe in world.Foes) if (foe.Id == who) return foe; return null; }
    private static float? Floor(World world, Vector3 at) => world.Level.Ground(at, .3f, 4, out var hit) ? hit.Height : null;

    /// <summary>The nearest solid along a ray.</summary>
    public static (Vector3 At, Vector3 Normal)? Hit(Level level, Vector3 from, Vector3 way, float reach)
    {
        float best = reach; Vector3 normal = default; var over = new Vector3(1 / (Abs(way.X) < 1e-6f ? 1e-6f : way.X), 1 / (Abs(way.Y) < 1e-6f ? 1e-6f : way.Y), 1 / (Abs(way.Z) < 1e-6f ? 1e-6f : way.Z));
        foreach (var box in CollectionsMarshal.AsSpan(level.Solids))
        {
            Vector3 a = (box.Center - box.HalfSize - from) * over, b = (box.Center + box.HalfSize - from) * over, near = Vector3.Min(a, b), far = Vector3.Max(a, b);
            float enter = Max(near.X, Max(near.Y, near.Z)), leave = Min(far.X, Min(far.Y, far.Z));
            if (enter < 0 || enter > leave || enter >= best) continue;
            best = enter; normal = enter == near.X ? new(-Sign(way.X), 0, 0) : enter == near.Y ? new(0, -Sign(way.Y), 0) : new(0, 0, -Sign(way.Z));
        }
        return best < reach ? (from + way * best, normal) : null;
    }

    private static Vector3 Flat(Vector3 v) { v.Y = 0; return v.LengthSquared() > 1e-6f ? Vector3.Normalize(v) : Vector3.UnitZ; }
    private static Vector3 Turned(uint seed) { float a = Unit(seed * 13 + 5) * Tau; return new(Sin(a), 0, Cos(a)); }
    private static uint Hash(uint x) { unchecked { x ^= x >> 16; x *= 0x7feb352d; x ^= x >> 15; x *= 0x846ca68b; return x ^ x >> 16; } }
    private static float Unit(uint x) => (Hash(x) & 0xffffff) / 16777216f;

    // A bat half a metre from tip to tip at size one half: a body and two wings with a scalloped edge.
    private static Mesh Bat(ShaderMaterial skin)
    {
        var v = new List<Vertex>(); var n = new List<uint>();
        void Put(float x, float y, float z) => v.Add(new(new(x, y, z), Vector3.UnitY, Vector4.One, new(x, z)));
        void Tri(int a, int b, int c) => n.AddRange([(uint)a, (uint)b, (uint)c]);
        Put(0, .02f, .20f); Put(-.05f, .035f, .02f); Put(.05f, .035f, .02f); Put(0, 0, -.18f); Put(0, -.045f, .02f); Put(-.035f, .075f, .16f); Put(.035f, .075f, .16f);
        Tri(0, 1, 2); Tri(1, 3, 2); Tri(0, 4, 1); Tri(0, 2, 4); Tri(4, 3, 1); Tri(4, 2, 3); Tri(0, 1, 5); Tri(0, 6, 2);
        foreach (int s in (int[])[-1, 1])
        {
            int o = v.Count; Put(s * .04f, 0, .07f); Put(s * .04f, 0, -.10f); Put(s * .24f, 0, .15f); Put(s * .24f, 0, -.06f); Put(s * .46f, 0, .17f); Put(s * .46f, 0, -.12f); Put(s * .70f, 0, .10f); Put(s * .68f, 0, -.05f); Put(s, 0, -.12f);
            Tri(o, o + 1, o + 2); Tri(o + 1, o + 3, o + 2); Tri(o + 2, o + 3, o + 4); Tri(o + 3, o + 5, o + 4); Tri(o + 4, o + 5, o + 6); Tri(o + 5, o + 7, o + 6); Tri(o + 6, o + 7, o + 8);
        }
        return new([.. v], [.. n]) { Shading = skin };
    }
}
