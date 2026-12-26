using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// What shots leave in the air and on things: fire at the muzzle, smoke, powder snow, chips, splinters, the blood of men and of Old Ones, holes, and the
/// cases in the snow. It follows <see cref="Fray.Log"/> and never changes the rules, so a picture of any tick shows the same.
/// </summary>
internal sealed class Aftermath
{
    private readonly record struct Hole(Matrix4x4 At, Vector4 Kind);
    private readonly record struct Shell(string Weapon, float Time, Vector3 From, Vector3 Speed, float Lands, Vector3 Spin);
    private ImpactEffects _burst = new(1), _fires = new(1); private readonly List<Hole> _holes = []; private readonly List<Shell> _shells = [];
    private readonly LostArms _limbs = new(); private Level? _level; private int _seen; private ulong _next;

    public void Draw(Scene scene, World world, in Sight sight)
    {
        // Another chapter, or the beat again from its start: the air is clean.
        if (_level != world.Level || world.Time < _seen) { (_level, _seen, _next) = (world.Level, -1, 0); _burst = new(1); _holes.Clear(); _shells.Clear(); _limbs.Clear(); _burns.Clear(); }
        float now = sight.Seconds, start = (sight.Tick - sight.Blend) / 60; _burst.Wind = Gale.Wind(world, sight.Eye) * .5f;
        foreach (var (tick, cue) in world.Fray.Log) if (tick > _seen) Note(world, cue, start - (world.Time - tick) / 60f);
        _fires.RemoveWhere(_ => true); Feed(world, start, _seen); Blaze(world, sight); Spits(world, start, _seen); Sheds(world, start, _seen); Fizz(world, start, _seen, sight); _seen = world.Time; _burst.RemoveWhere(e => e.Time < now - 12); _burst.Advance(now); _burst.Draw(scene); _fires.Advance(now); _fires.Draw(scene); sight.Lights.AddRange(_burst.Lights()); Lie(scene, now); _limbs.Draw(scene, now, Math.Clamp((-world.Air.Cold - 8) / 40, 0, 1));
    }

    /// <summary>All that a shot can leave, at one place, so that its shaders are there before the first shot. See Game.Looks.</summary>
    public static void Every(Scene scene, Vector3 at, float now)
    {
        var all = new ImpactEffects(1); ulong id = 0; foreach (var effect in (ImpactEffect[])[Fire(1), Powder(1), Chips(at.Y), Bleed(true, 1, at.Y), Boom(at.Y, true), Fizzle(1, true)]) all.Record(new(++id, now - .02f, at, Vector3.UnitY, Seed: (uint)id), effect);
        all.Advance(now); all.Draw(scene); var here = Matrix4x4.CreateTranslation(at); scene.Batches.Add(new(Mark, [new(here, Vector4.One)]) { Id = "arms-holes", Passes = RenderPass.Transparent }); foreach (var stuff in Armory.Everything()) scene.Batches.Add(new(new Mesh(Chip.Vertices, Chip.Indices) { Shading = stuff }, [new(here, new(0, 0, 0, 1))]) { Id = "arms-stuff" }); Charge.Every(scene, here); Flask.Every(scene, here); if (Stock.Named("arms")) Armory.Every(scene, here); if (Stock.Named("tools")) IceAxe.Draw(scene, here);
    }

    private void Set(float time, Vector3 at, Vector3 way, ImpactEffect effect) { if (way.LengthSquared() < 1e-6f) way = Vector3.UnitY; _next++; _burst.Record(new(_next, time, at, Vector3.Normalize(way), Seed: (uint)(_next * 7919)), effect); }

    private void Note(World world, in Cue cue, float time)
    {
        switch (cue.Name)
        {
            case "shot" when cue.What is "rifle" or "revolver" or "flare":
                // The cue comes from a hand's length before the eyes. The muzzle is as far ahead as the barrel is long.
                bool big = cue.What == "rifle"; Set(time, cue.At + cue.Direction * (big ? .62f : .26f), cue.Direction, Fire(big ? 1 : cue.What == "flare" ? .8f : .7f)); break;
            case "sever": var low = world.Level.Floor(cue.At, .2f, 8).Y; _limbs.Cut(world, cue.At, cue.Direction, time); Set(time, cue.At, cue.Direction + new Vector3(0, .5f, 0), Bleed(true, 1.3f, low)); for (int i = 1; i < 5; i++) Set(time + i * .16f, cue.At - cue.Direction * .25f, new Vector3(0, .4f, 0) - cue.Direction, Bleed(true, .8f - i * .13f, low)); break;
            case "impact": if (cue.Who?.StartsWith("bridge") == true) { float down = world.Level.Floor(cue.At, .5f, 6).Y; for (int i = 0; i < 5; i++) Set(time + .02f * i, new(cue.At.X + (i - 2) * 1.5f, down + .1f, cue.At.Z + Hash(_next) * 2 - 1), Vector3.UnitY, Crumble(down, 1.7f)); } Hit(world, cue, time); break;
            // What lay on the edge of the roof comes down in front of it, a moment before it does.
            case "sift": var out_ = (cue.Direction with { Y = 0 }).LengthSquared() > .01f ? Vector3.Normalize(cue.Direction with { Y = 0 }) : Vector3.UnitX; var along = new Vector3(-out_.Z, 0, out_.X); float deep = world.Level.Floor(cue.At + out_ * 1.2f, 0, 14).Y; for (int i = 0; i < 26; i++) Set(time + i * .026f, cue.At + out_ * (.75f + .5f * Hash(_next * 7 + (ulong)i)) + along * ((Hash(_next * 3 + (ulong)i) - .5f) * 2.4f), -Vector3.UnitY, Sift(deep)); break;
            // Stones as long as a tram come down: dust from the joints first, then snow and dust thrown up all along where they land.
            case "blast" when cue.Who == "bridge": for (int i = -7; i <= 7; i++) Set(time + .05f * Math.Abs(i), cue.At + new Vector3(i * 2.2f, 3.1f, 1.5f), -Vector3.UnitY, Crumble(cue.At.Y - 3, .8f)); break;
            case "blast" when cue.Who != "bridge" && cue.Strength > 1: Burst(world, cue, time); break;
            case "hurt" or "dies" when cue.Who != "hero" && cue.What?.StartsWith("burn") != true:
                bool elder = world.Find<Being>(cue.Who ?? "") is OldOne or Shed or Risen; float floor = world.Level.Floor(cue.At, .2f, 8).Y; float strong = Math.Clamp(cue.Strength, .4f, 1.4f);
                Set(time, cue.At, -cue.Direction, Bleed(elder, .55f * strong, floor)); Set(time, cue.At + cue.Direction * .25f, cue.Direction + new Vector3(0, .25f, 0), Bleed(elder, strong, floor)); break;
            case "case" or "eject":
                for (int i = 0; i < (cue.Name == "case" ? 1 : (int)cue.Strength); i++)
                {
                    float a = Hash(_next * 17 + (ulong)i), b = Hash(_next * 31 + (ulong)i + 5); var speed = cue.Name == "case" ? cue.Direction * (.85f + .3f * a) : new Vector3((a - .5f) * 1.2f, .3f + b * .4f, (b - .5f) * 1.2f); var from = cue.At - (cue.Name == "case" ? default : new Vector3(0, .25f, 0));
                    float ground = world.Level.Floor(from + speed * .55f, .5f, 6).Y, fall = from.Y - ground; float lands = (speed.Y + MathF.Sqrt(MathF.Max(0, speed.Y * speed.Y + 2 * 9.81f * fall))) / 9.81f;
                    _shells.Add(new(cue.What == "rifle" ? "rifle" : "revolver", time, from, speed, lands, new(9 + 12 * a, 5 * b, 14 - 20 * b)));
                }
                _next++; if (_shells.Count > 14) _shells.RemoveRange(0, _shells.Count - 14); break;
        }
    }
    private static float Hash(ulong n) { n = (n ^ n >> 13) * 0x9E3779B97F4A7C15; n ^= n >> 29; return (n & 0xFFFF) / 65535f; }

    private void Hit(World world, in Cue cue, float time)
    {
        string stuff = cue.What ?? "stone"; bool axe = stuff.StartsWith("axe "); if (axe) stuff = stuff[4..]; var n = cue.Direction.LengthSquared() > .1f ? Vector3.Normalize(cue.Direction) : Vector3.UnitY; float floor = world.Level.Floor(cue.At + n * .1f, .1f, 6).Y;
        Set(time, cue.At + n * .02f, n, stuff switch { "snow" or "packed" => Powder(stuff == "snow" ? 1 : .7f), "ice" => Splitter(floor), "wood" => Splinters(floor), "metal" => Spark(floor), "cloth" => Frost, "fire" => Spark(floor), "water" or "slime" => Splash(floor), _ => Chips(floor) });
        if (axe || stuff is "snow" or "packed" or "cloth" or "water" or "slime" or "fire") return;
        float turn = Hash(_next) * MathF.Tau, size = stuff switch { "wood" => .09f, "metal" => .07f, "ice" => .30f, _ => .20f }; var side = Vector3.Normalize(Vector3.Cross(MathF.Abs(n.Y) > .9f ? Vector3.UnitX : Vector3.UnitY, n)); var up = Vector3.Cross(n, side); if (stuff != "wood") (side, up) = (side * MathF.Cos(turn) + up * MathF.Sin(turn), up * MathF.Cos(turn) - side * MathF.Sin(turn));
        var at = cue.At + n * .003f; _holes.Add(new(new(side.X * size, side.Y * size, side.Z * size, 0, up.X * size, up.Y * size, up.Z * size, 0, n.X, n.Y, n.Z, 0, at.X, at.Y, at.Z, 1), new(stuff switch { "wood" => 1, "metal" => 2, "ice" => 3, _ => 0 }, Hash(_next + 3), 0, 1))); if (_holes.Count > 48) _holes.RemoveAt(0);
    }

    private static Mesh? _mark;
    private static Mesh Mark => _mark ??= new([new(new(-.5f, -.5f, 0), Vector3.UnitZ, Vector4.One, new(0, 0)), new(new(.5f, -.5f, 0), Vector3.UnitZ, Vector4.One, new(1, 0)), new(new(.5f, .5f, 0), Vector3.UnitZ, Vector4.One, new(1, 1)), new(new(-.5f, .5f, 0), Vector3.UnitZ, Vector4.One, new(0, 1))], [0, 1, 2, 0, 2, 3])
    { Shading = Stock.Core.Surface("arms_mark").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f), new MaterialState { Blend = MaterialBlend.Mix, DepthWrite = false }) };

    // What an explosion does to the ground: soot in rays, and a hollow in the middle. The mark lies on the floor however uneven it is.
    private readonly List<(Mesh Mesh, Vector4 Kind)> _burns = [];
    private void Burst(World world, in Cue cue, float time)
    {
        var floor = world.Level.Floor(cue.At + new Vector3(0, .3f, 0), .1f, 6); bool ground = cue.At.Y - floor.Y < 1.6f, pale = world.Level.Rigid.CastRay(cue.At + new Vector3(0, .3f, 0), cue.At - new Vector3(0, 2, 0), out var hit, Still) && world.Level.Of(hit.Body, hit.Point) is Stuff.Snow or Stuff.Packed or Stuff.Ice;
        // The ball of fire is metres wide and lights around whoever stands close to it, so a part of the light has no shadow.
        Set(time, cue.At, Vector3.UnitY, Around);
        Set(time, cue.At + new Vector3(0, .12f, 0), Vector3.UnitY, Boom(floor.Y, pale)); if (!ground) return;
        // A wave of dust runs out over the ground on all sides.
        for (int i = 0; i < 14; i++) { float a = (i + .7f * Hash(_next * 5 + (ulong)i)) * MathF.Tau / 14; Set(time + .012f, floor + new Vector3(MathF.Cos(a) * .5f, .15f, MathF.Sin(a) * .5f), new(MathF.Cos(a), .10f, MathF.Sin(a)), Wave(pale)); }
        const int N = 18; const float Wide = 2.9f; var v = new List<Vertex>(); var o = new List<uint>();
        for (int z = 0; z <= N; z++) for (int x = 0; x <= N; x++) { float dx = (x / (float)N * 2 - 1) * Wide, dz = (z / (float)N * 2 - 1) * Wide; var p = world.Level.Floor(new(floor.X + dx, floor.Y, floor.Z + dz), .7f, 1.2f); if (MathF.Abs(p.Y - floor.Y) > .75f) p.Y = floor.Y - 1; v.Add(new(p + new Vector3(0, .018f, 0), Vector3.UnitY, Vector4.One, new(x / (float)N, z / (float)N))); }
        for (uint z = 0; z < N; z++) for (uint x = 0; x < N; x++) { uint a = z * (N + 1) + x, b = a + N + 1; if (v[(int)a].Position.Y < floor.Y - .9f || v[(int)b + 1].Position.Y < floor.Y - .9f || v[(int)a + 1].Position.Y < floor.Y - .9f || v[(int)b].Position.Y < floor.Y - .9f) continue; o.AddRange([a, b, b + 1, a, b + 1, a + 1]); }
        if (o.Count > 0) _burns.Add((new([.. v], [.. o]) { Shading = Mark.Shading }, new(pale ? 5 : 4, Hash(_next), 0, 1))); if (_burns.Count > 8) _burns.RemoveAt(0);
    }
    private static readonly RigidFilter Still = new() { Dynamic = false };

    private void Lie(Scene scene, float now)
    {
        foreach (var (mesh, kind) in _burns) scene.Batches.Add(new(mesh, [new(Matrix4x4.Identity, kind)]) { Id = "arms-burnt", Passes = RenderPass.Transparent });
        if (_holes.Count > 0) scene.Batches.Add(new(Mark, [.. _holes.Select(h => new Instance(h.At, h.Kind))]) { Id = "arms-holes", Passes = RenderPass.Transparent });
        foreach (var shell in _shells)
        {
            float t = now - shell.Time; if (t < 0) continue; bool down = t >= shell.Lands; t = MathF.Min(t, shell.Lands); var at = shell.From + shell.Speed * t + new Vector3(0, -4.905f * t * t, 0); var turn = Quaternion.CreateFromYawPitchRoll(shell.Spin.Y * t, shell.Spin.X * t, shell.Spin.Z * t);
            // It is hot, so it sinks a little into the snow.
            if (down) { at.Y -= .001f; turn = Quaternion.CreateFromYawPitchRoll(shell.Spin.X, -.35f, 0); } Armory.Round(scene, shell.Weapon, Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(at), true);
        }
    }

    // ---- What it looks like

    private static readonly Vector3 White = new(.86f, .90f, .96f);
    private static ParticleEffect Gas(int count, float size, float grow, Vector3 color, float life, float speed, float spread, float opacity) => new()
    {
        Capacity = count * 2, Bursts = [new(0, count * 2)], Lifetime = new(life * .35f, life), Spread = spread, Speed = new(speed * .05f, speed), Drag = 4.5f, Gravity = new(0, -.25f, 0), Size = new(size * .5f, size * 1.6f), SizeCurve = new(.5f, 1 + grow * .5f, 1 + grow * .8f, 1 + grow),
        Opacity = new(opacity * .8f, opacity * .5f, opacity * .2f, 0), StartColor = color, EndColor = color, Look = ParticleLook.Puff, Erosion = 1, Billows = 1.5f, Translucency = .8f, SoftDistance = .25f
    };
    // Dust that is thrown: thin, drawn out along its way, so that many puffs become one cloud and none of them is a ball.
    private static ParticleEffect Jet(ParticleEffect gas) => gas with { Billows = 1.1f, Stretch = .05f, SoftDistance = .12f };
    private static ParticleEffect Grains(int count, float size, Vector3 color, float speed, float spread, float floor, float life = .9f) => new()
    {
        Capacity = count, Bursts = [new(0, count)], Lifetime = new(life * .5f, life), Spread = spread, Speed = new(speed * .2f, speed), Drag = .8f, Size = new(size * .5f, size), Opacity = new(1, 1, 1, 0), StartColor = color, EndColor = color, Look = ParticleLook.Lit, Stretch = .018f,
        Collision = float.IsFinite(floor) ? new(Vector3.UnitY, floor, .1f, .8f) : null
    };

    /// <summary>A shot in the cold: a white core, a ball of burning gas that is gone in a blink, sparks, and smoke that hangs and drifts off with the wind.</summary>
    private static ImpactEffect Fire(float size) => new()
    {
        Particles =
        [
            new(new() { Capacity = 9, Bursts = [new(0, 9)], Lifetime = new(.03f, .055f), Spread = .22f, Speed = new(2 * size, 17 * size), Drag = 9, Gravity = default, Size = new(.09f * size, .20f * size), SizeCurve = new(.6f, 1.4f, 1.7f, 1.2f), Opacity = new(1, .9f, .45f, 0), StartColor = new(16, 10.5f, 5.2f), EndColor = new(9, 3.2f, .8f) }),
            new(new() { Capacity = 8, Bursts = [new(0, 8)], Lifetime = new(.03f, .07f), Spread = .35f, Speed = new(1.5f * size, 13 * size), Drag = 9, Gravity = default, Size = new(.08f * size, .19f * size), SizeCurve = new(.6f, 1.3f, 1.7f, 2), Opacity = new(.9f, .7f, .3f, 0), StartColor = new(.5f), EndColor = new(.4f), Look = ParticleLook.Puff, Heat = new(1, .92f, .6f, 0), HeatColor = new(26, 17, 9), Erosion = .9f, Billows = 2.6f }),
            new(new() { Capacity = 16, Bursts = [new(0, 16)], Lifetime = new(.08f, .28f), Spread = .32f, Speed = new(5 * size, 24 * size), Drag = 3, Size = new(.006f, .013f), Opacity = new(1, 1, .7f, 0), StartColor = new(16, 9, 3.5f), EndColor = new(6, 1.4f, .2f), Stretch = .02f }),
            // No ball: a narrow jet that shoots ahead and tears, and thin shreds around it that stay longer.
            new(Gas((int)(17 * size), .075f * size, 3.6f, new(.58f, .59f, .62f), .80f, 13 * size, .085f, .15f) with { Drag = 6.5f, Gravity = new(0, .5f, 0), Billows = 1.1f, Stretch = .035f }),
            new(Gas((int)(7 * size), .12f * size, 5.5f, new(.60f, .61f, .64f), 2.1f, 5 * size, .38f, .06f) with { Drag = 3.4f, Gravity = new(0, .45f, 0), Billows = 1.2f, Stretch = .06f }),
        ],
        Light = new(new Vector3(46, 28, 13) * size, 18 * size, .085f, .55f, true)
    };

    /// <summary>A tenth of a second of burning paraffin: tongues that lean with the wind, now and then black smoke and sparks. Many of them side by side are a fire.</summary>
    private static ImpactEffect Tongue(float size, bool smokes) => new()
    {
        Particles =
        [
            new(new() { Capacity = 8, Bursts = [new(0, 8)], Lifetime = new(.30f, .78f), Spread = .35f, Speed = new(.5f, 2.3f), Drag = 1.6f, Gravity = new(0, 1.2f, 0), Size = new(.14f * size, .34f * size), SizeCurve = new(1.1f, 1.25f, .8f, .25f), Opacity = new(.9f, .85f, .5f, 0), StartColor = new(.12f), EndColor = new(.05f), Look = ParticleLook.Puff, Heat = new(1, .85f, .5f, .1f), HeatColor = new(15, 6.2f, 1.2f), Erosion = .8f, Billows = 1.9f, SoftDistance = .15f }),
            new(new() { Capacity = 4, Bursts = [new(0, 4)], Lifetime = new(.12f, .34f), Spread = 1.2f, Speed = new(.1f, .6f), Drag = 2, Gravity = default, Size = new(.16f * size, .30f * size), Opacity = new(.6f, .5f, .2f, 0), StartColor = new(5, 2.4f, .8f), EndColor = new(3, .7f, .1f), SoftDistance = .2f }),
            .. smokes ? (ImpactParticles[])[new(new() { Capacity = 2, Bursts = [new(0, 2)], Lifetime = new(1.4f, 2.8f), Spread = .3f, Speed = new(1.6f, 2.8f), Drag = .7f, Gravity = new(0, .8f, 0), Size = new(.22f * size, .42f * size), SizeCurve = new(.5f, 1.6f, 2.6f, 3.6f), Opacity = new(0, .30f, .16f, 0), StartColor = new(.035f, .033f, .032f), EndColor = new(.06f), Look = ParticleLook.Puff, Erosion = 1, Billows = 1.6f, Translucency = .3f, SoftDistance = .3f }), new(new() { Capacity = 5, Bursts = [new(0, 5)], Lifetime = new(.5f, 1.5f), Spread = .6f, Speed = new(1.5f, 4.5f), Drag = .9f, Gravity = new(0, 1.2f, 0), Size = new(.006f, .013f), Opacity = new(1, 1, .6f, 0), StartColor = new(18, 8, 2.4f), EndColor = new(6, 1.2f, .2f), Stretch = .02f })] : [],
        ]
    };
    // Every fire gives off a few tongues ten times a second, at places that depend on nothing but the fire and the time.
    private void Feed(World world, float start, int seen)
    {
        foreach (var fire in world.Fray.Flames)
        {
            int from = Math.Max(fire.Since, Math.Max(seen + 1 - (world.Time - world.Tick), world.Tick - 170)), end = Math.Min(world.Tick, fire.Until - 20);
            for (int t = from + (5 - from % 5) % 5; t <= end; t += 5)
            {
                ulong n = (ulong)(fire.Id * 9973 + t); float a = Hash(n) * MathF.Tau, r = MathF.Sqrt(Hash(n * 3 + 1)) * fire.Wide * .9f * MathF.Min(1, .3f + (t - fire.Since) / 25f); var at = world.Level.Floor(fire.At + new Vector3(MathF.Cos(a) * r, 0, MathF.Sin(a) * r), .6f, 2);
                Set(start - (world.Tick - t) / 60f, at + new Vector3(0, .06f, 0), Vector3.UnitY, Tongue(1.35f - .6f * r / fire.Wide, t % 15 == 0));
            }
        }
    }

    /// <summary>A few hundredths of a second of a burning signal star: it spits white drops that bounce on the snow, and its smoke is lit red from inside.</summary>
    private static ImpactEffect Spit(float size, bool smokes, float floor) => new()
    {
        Particles =
        [
            new(new() { Capacity = 5, Bursts = [new(0, 5)], Lifetime = new(.05f, .13f), Spread = .8f, Speed = new(.2f, 1.7f * size), Drag = 5, Gravity = default, Size = new(.03f * size, .08f * size), Opacity = new(1, .8f, .3f, 0), StartColor = new(24, 7, 5), EndColor = new(12, 1.1f, .6f), SoftDistance = .05f }),
            new(new() { Capacity = 4, Bursts = [new(0, 4)], Lifetime = new(.25f, .8f), Spread = .9f, Speed = new(1.2f * size, 4.6f * size), Drag = .7f, Size = new(.005f, .012f), Opacity = new(1, 1, .8f, 0), StartColor = new(30, 13, 9), EndColor = new(9, .9f, .3f), Stretch = .022f, Collision = float.IsFinite(floor) ? new(Vector3.UnitY, floor, .35f, .6f) : null }),
            .. smokes ? (ImpactParticles[])[new(new() { Capacity = 2, Bursts = [new(0, 2)], Lifetime = new(.9f, 2.4f), Spread = .35f, Speed = new(.7f, 1.7f), Drag = .9f, Gravity = new(0, .7f, 0), Size = new(.12f * size, .26f * size), SizeCurve = new(.5f, 1.8f, 3.2f, 4.6f), Opacity = new(.25f, .62f, .30f, 0), StartColor = new(.75f, .62f, .62f), EndColor = new(.7f, .66f, .68f), Look = ParticleLook.Puff, Heat = new(.5f, .16f, .03f, 0), HeatColor = new(9, .6f, .35f), Erosion = 1, Billows = 1.6f, Translucency = .9f, SoftDistance = .2f })] : [],
        ]
    };
    // A lump of ice loses snow and crumbs while it flies, so that one sees from where it came.
    private static readonly ImpactEffect Crumbs = new() { Particles = [new(Jet(Gas(1, .07f, 3.5f, White, .8f, 1.6f, .5f, .16f))), new(Grains(3, .009f, new(.7f, .8f, .88f), 1.8f, .8f, float.NaN, .7f))] };
    private void Sheds(World world, float start, int seen)
    {
        foreach (var it in world.Fray.Missiles)
        {
            if (it.Kind != "block") continue; int back = Math.Min(world.Time - seen - 1, Math.Min(24, it.Age));
            for (int t = world.Tick - back; t <= world.Tick; t++) { if (t % 2 != 0) continue; float ago = (world.Tick - t) / 60f; Set(start - ago, it.At - it.Speed * ago - new Vector3(0, 4.9f * ago * ago, 0), it.Speed, Crumbs); }
        }
    }
    // Flares spit where they lie or stick, and leave a trail where they fly.
    private void Spits(World world, float start, int seen)
    {
        for (int k = 0; k < world.Fray.Missiles.Count; k++)
        {
            var it = world.Fray.Missiles[k]; bool rests = it.Lies || it.In != null; if (it.Kind != "flare" && (it.Kind != "star" || it.Lies)) continue;
            int back = Math.Min(world.Time - seen - 1, rests ? Math.Min(140, 60 * (it.In != null ? 9 : 25) - it.Left) : Math.Min(24, it.Age)); float floor = rests ? it.At.Y - .02f : float.NaN;
            for (int t = world.Tick - back; t <= world.Tick; t++)
            {
                if (t % (rests ? 3 : 2) != 0) continue; float ago = (world.Tick - t) / 60f; var at = rests ? it.At + new Vector3(0, .03f, 0) : it.At - it.Speed * ago - new Vector3(0, 4.9f * ago * ago * .35f, 0);
                Set(start - ago, at, rests ? Vector3.UnitY : -it.Speed, Spit(rests ? 1 : .7f, t % 6 == 0, floor));
            }
        }
    }

    /// <summary>A few hundredths of a second of a burning fuse: white needles in all directions, and a thread of grey smoke.</summary>
    private static ImpactEffect Fizzle(float size, bool smokes) => new()
    {
        Particles =
        [
            new(new() { Capacity = 7, Bursts = [new(0, 7)], Lifetime = new(.05f, .17f), Spread = 1.5f, Speed = new(.5f * size, 2.6f * size), Drag = 6, Gravity = new(0, -3, 0), Size = new(.0011f * size, .0026f * size), Opacity = new(1, 1, .8f, 0), StartColor = new(34, 22, 11), EndColor = new(14, 4.5f, .9f), Stretch = .020f }),
            new(new() { Capacity = 2, Bursts = [new(0, 2)], Lifetime = new(.03f, .06f), Spread = 1, Speed = new(.02f, .25f), Drag = 4, Gravity = default, Size = new(.010f * size, .022f * size), Opacity = new(.9f, .7f, .3f, 0), StartColor = new(26, 15, 6), EndColor = new(12, 4, 1) }),
            .. smokes ? (ImpactParticles[])[new(new() { Capacity = 1, Bursts = [new(0, 1)], Lifetime = new(.7f, 1.5f), Spread = .5f, Speed = new(.12f, .38f), Drag = 1, Gravity = new(0, .45f, 0), Size = new(.016f * size, .030f * size), SizeCurve = new(.5f, 1.8f, 3.4f, 5.2f), Opacity = new(0, .20f, .11f, 0), StartColor = new(.26f), EndColor = new(.50f), Look = ParticleLook.Puff, Erosion = 1, Billows = 1.5f, Translucency = .8f, SoftDistance = .02f })] : [],
        ]
    };
    // Burning cloth has one tongue, and not a cloud of sparks: a row of soft lights that stand close together, white below and red at the tip, and waves run up in it.
    private const int Lights = 18; private static readonly System.Collections.Concurrent.ConcurrentDictionary<(int, int), ImpactEffect> Licks = new();
    private static ImpactEffect Lick(int k, int big) => Licks.GetOrAdd((k, big), static key =>
    {
        float s = key.Item1 / (Lights - 1f), size = key.Item2 * .001f * (.35f + .65f * MathF.Pow(1 - s, .8f)) * (.72f + .28f * Hold.Smooth(0, .2f, s)), hot = 1 - s; var color = new Vector3(8.5f, .9f + 4.0f * hot, .06f + 1.5f * hot * hot) * (.35f + .65f * hot) * (key.Item2 > 300 ? .42f : 1);
        return new() { Particles = [new(new() { Capacity = 1, Bursts = [new(0, 1)], Lifetime = new(.05f, .06f), Spread = 0, Speed = new(0, 0), Gravity = default, Size = new(size, size * 1.1f), Opacity = new(.48f, .48f, .48f, .48f), StartColor = color, EndColor = color, SoftDistance = .004f })] };
    });
    private static readonly ImpactEffect Soot = new() { Particles = [new(new() { Capacity = 1, Bursts = [new(0, 1)], Lifetime = new(.6f, 1.2f), Spread = .3f, Speed = new(.3f, .6f), Drag = 1, Gravity = new(0, .9f, 0), Size = new(.012f, .022f), SizeCurve = new(.4f, 1.6f, 3, 4.4f), Opacity = new(0, .20f, .11f, 0), StartColor = new(.03f), EndColor = new(.06f), Look = ParticleLook.Puff, Erosion = 1, Billows = 1.6f, Translucency = .3f, SoftDistance = .02f })] };
    /// <summary>A flame as it stands just now, from where it burns along a way that it is blown. It is drawn anew each time.</summary>
    private void Tongue(Vector3 from, Vector3 way, float now, float own, float length, int big, int step = 1)
    {
        float t = now + own; length *= .84f + .11f * MathF.Sin(t * 19) + .09f * MathF.Sin(t * 31.7f) * MathF.Sin(t * 7.3f); way = Vector3.Normalize(way); var side = Vector3.Normalize(Vector3.Cross(way, MathF.Abs(way.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var over = Vector3.Cross(way, side); float slow = MathF.Sqrt(.125f / MathF.Max(.125f, length));
        for (int k = 0; k < Lights; k += step)
        {
            float s = k / (Lights - 1f), wave = s * length * .20f; var at = from + way * (s * length) + side * (wave * (MathF.Sin(t * 27 * slow - s * 6) + .5f * MathF.Sin(t * 43 * slow - s * 11))) + over * (wave * .7f * MathF.Sin(t * 33 * slow - s * 7 + 1)) + Vector3.UnitY * (s * (1 - s) * length * .25f);
            _next++; _fires.Record(new(_next, now - .01f, at, Vector3.UnitY, Seed: (uint)(_next * 7919)), Lick(k, big));
        }
    }
    // The nearest fires on the ground have long tongues that lean with the wind and wander over the petrol.
    private void Blaze(World world, in Sight sight)
    {
        var eye = sight.Eye; int left = 3; foreach (var fire in world.Fray.Flames.Where(f => f.Wide >= 1.2f).OrderBy(f => Vector3.DistanceSquared(f.At, eye)))
        {
            if (left-- == 0 || Vector3.DistanceSquared(fire.At, eye) > 50 * 50) break; float age = (world.Tick - fire.Since) / 60f, ends = (fire.Until - world.Tick) / 60f, how = MathF.Min(1, age * 3) * Math.Clamp(ends / 3, 0, 1); if (how <= .02f) continue;
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2.4f + fire.Id, r = MathF.Sqrt((i + .5f) / 9) * fire.Wide * .72f * MathF.Min(1, .3f + age * 1.5f), beat = .72f + .28f * MathF.Sin(sight.Seconds * (2.1f + .37f * i) + i * 1.9f); var at = world.Level.Floor(fire.At + new Vector3(MathF.Cos(a) * r, 0, MathF.Sin(a) * r), .6f, 2) + new Vector3(0, .15f, 0);
                Tongue(at, new(world.Air.Wind.X * .035f, 1, world.Air.Wind.Y * .035f), sight.Seconds, i * 3.1f, (1.55f - .75f * r / fire.Wide) * beat * how, i % 2 == 0 ? 460 : 340, 2);
            }
        }
    }
    // The fuse in the hand and those that fly or lie. A picture of any tick shows the sparks that the ticks before it have thrown.
    private void Fizz(World world, float start, int seen, in Sight sight)
    {
        var arms = world.Arms; int back = Math.Min(world.Time - seen - 1, 70);
        if (arms.Now?.Id == "dynamite" && arms.Act == Act.Lit && arms.Hold is { } hold && world.Hero.Carries == null)
        {
            var at = Vector3.Transform(Charge.Tip(1 - arms.Burnt / (float)Arms.Fuse), Matrix4x4.CreateTranslation(Charge.InHand) * hold.Weapon(sight.Blend) * world.Hero.Sway(sight)); for (int t = Math.Max(world.Tick - back, world.Tick - arms.Burnt); t <= world.Tick; t++) Set(start - (world.Tick - t) / 60f, at, Vector3.UnitY, Fizzle(1, t % 4 == 0));
        }
        if (arms.Now?.Id == "bottle" && arms.Act == Act.Lit && arms.Hold is { } cloth && world.Hero.Carries == null)
        {
            var at = Vector3.Transform(Flask.Tip, Matrix4x4.CreateTranslation(Flask.InHand) * cloth.Weapon(sight.Blend) * world.Hero.Sway(sight)); var second = Vector3.Transform(Flask.Root, Matrix4x4.CreateTranslation(Flask.InHand) * cloth.Weapon(sight.Blend) * world.Hero.Sway(sight)); var blown = new Vector3(world.Air.Wind.X * .05f, 1, world.Air.Wind.Y * .05f); float age = arms.Burnt - 1 + sight.Blend;
            Tongue(at, blown, sight.Seconds, 0, .125f * (.35f + .65f * Hold.Smooth(0, 40, age)), 52); if (age > 16) Tongue(second, blown, sight.Seconds, 7, .085f * Hold.Smooth(16, 50, age), 40);
            for (int t = Math.Max(world.Tick - back, world.Tick - arms.Burnt); t <= world.Tick; t++) if (t % 9 == 0) Set(start - (world.Tick - t) / 60f, at + new Vector3(0, .1f, 0), Vector3.UnitY, Soot);
        }
        foreach (var it in world.Fray.Missiles)
        {
            if (it.Kind == "bottle") { var burns = Vector3.Transform(Flask.Tip, Flask.Thrown(it, sight.Blend)); Tongue(burns, new Vector3(0, 6, 0) - it.Speed, sight.Seconds, 3, .48f, 170); }
            if (it.Kind != "dynamite") continue; var tip = Vector3.Transform(Charge.Tip(it.Left / (float)Arms.Fuse), Charge.Thrown(it, sight.Blend));
            for (int t = world.Tick - Math.Min(back, it.Age); t <= world.Tick; t++) { float ago = (world.Tick - t) / 60f; Set(start - ago, it.Lies ? tip : tip - it.Speed * ago, Vector3.UnitY, Fizzle(1.9f, t % 3 == 0)); }
        }
    }

    /// <summary>
    /// Dynamite in the cold. It is no ball of fire: a white blink, a crack that bends the air, and then everything that lay there goes up and comes down again.
    /// The smoke is grey and stays.
    /// </summary>
    private static readonly ImpactEffect Around = new() { Light = new(new Vector3(230, 138, 66), 15, .24f, 2.6f) };
    private static ImpactEffect Boom(float floor, bool pale)
    {
        var dust = pale ? new Vector3(.74f, .78f, .84f) : new Vector3(.36f, .35f, .33f); var chips = pale ? (Vector4[])[new(.62f, .76f, .84f, 1), new(.80f, .88f, .93f, 1), new(.45f, .58f, .66f, 1), new(.12f, .12f, .12f, 1)] : [new(.17f, .165f, .16f, 1), new(.27f, .26f, .25f, 1), new(.09f, .09f, .095f, 1)];
        return new()
        {
            Particles =
            [
                new(new() { Capacity = 16, Bursts = [new(0, 16)], Lifetime = new(.035f, .075f), Shape = ParticleShape.Sphere, ShapeSize = new(.25f), Spread = 3.1f, Speed = new(2, 22), Drag = 9, Gravity = default, Size = new(.5f, 1.3f), SizeCurve = new(.5f, 1.4f, 1.7f, 1.2f), Opacity = new(1, .8f, .3f, 0), StartColor = new(48, 34, 20), EndColor = new(15, 7, 2.4f), SoftDistance = .4f }),
                new(new() { Capacity = 34, Bursts = [new(0, 34)], Lifetime = new(.28f, .80f), Shape = ParticleShape.Sphere, ShapeSize = new(.2f), Spread = 1.7f, Speed = new(2, 17), Drag = 7, Gravity = new(0, 2, 0), Size = new(.35f, .95f), SizeCurve = new(.5f, 1.4f, 1.9f, 2.4f), Opacity = new(1, .9f, .5f, 0), StartColor = new(.07f, .066f, .062f), EndColor = new(.17f, .165f, .16f), Look = ParticleLook.Puff, Heat = new(1, 0, 0, 0), HeatColor = new(40, 31, 22), Erosion = .85f, Billows = 2.6f, Translucency = .25f, SoftDistance = .4f }),
                // What stood on the ground is thrown up in a column, and the smoke hangs there.
                new(new() { Capacity = 110, Bursts = [new(0, 110)], Lifetime = new(1.2f, 4.2f), Shape = ParticleShape.Disc, ShapeSize = new(.5f), Spread = .50f, Speed = new(1, 19), Drag = 3.0f, Gravity = new(0, -1.5f, 0), Size = new(.40f, 1.25f), SizeCurve = new(.35f, 1.5f, 2.3f, 3.0f), Opacity = new(.85f, .55f, .24f, 0), StartColor = dust * .55f, EndColor = dust * .9f, Look = ParticleLook.Puff, Erosion = .95f, Billows = 2.3f, Translucency = .55f, SoftDistance = .5f }),
                new(new() { Capacity = 26, Bursts = [new(0, 26)], Lifetime = new(4, 9), Shape = ParticleShape.Sphere, ShapeSize = new(.7f), Spread = 1.2f, Speed = new(.5f, 5), Drag = 1.8f, Gravity = new(0, .16f, 0), Size = new(.7f, 1.5f), SizeCurve = new(.4f, 1.5f, 2.2f, 2.9f), Opacity = new(.62f, .42f, .20f, 0), StartColor = new(.17f, .165f, .16f), EndColor = new(.42f, .42f, .43f), Look = ParticleLook.Puff, Erosion = 1, Billows = 1.8f, Translucency = .5f, SoftDistance = .8f }, .05f),
                new(Grains(420, .030f, dust, 23, .85f, floor, 2.4f) with { Gravity = new(0, -9.81f, 0), Stretch = .012f }),
                new(new() { Capacity = 60, Bursts = [new(0, 60)], Lifetime = new(.15f, .7f), Spread = 1.35f, Speed = new(8, 36), Drag = 2.4f, Size = new(.008f, .020f), Opacity = new(1, 1, .6f, 0), StartColor = new(30, 15, 5), EndColor = new(7, 1.3f, .2f), Stretch = .016f }),
            ],
            Ribbons = new() { Count = 26, Lifetime = new(.5f, 1.5f), Speed = new(7, 21), Spread = 1.15f, Drag = .7f, Length = .13f, Width = .11f, HeadColor = dust * .45f, TailColor = dust * .8f, Opacity = .75f, Look = ImpactLook.Smoke },
            Debris = Bits(Chip, 54, .17f, 15, floor, chips), Distortion = new() { Duration = .30f, Radius = 9, Width = .16f, Strength = .03f }, Light = new(new Vector3(680, 423, 212), 60, .16f, 1.5f, true)
        };
    }
    /// <summary>A piece of the wave that runs out over the ground.</summary>
    private static ImpactEffect Wave(bool pale) => new() { Particles = [new(Gas(4, .42f, 5, pale ? White * .92f : new(.40f, .39f, .37f), 2.6f, 19, .16f, .60f) with { SoftDistance = .5f, Gravity = new(0, .05f, 0), Drag = 3.4f })] };

    /// <summary>A jet of snow, a cloud that the wind takes and lumps that fall back.</summary>
    private static ImpactEffect Powder(float size) => new()
    {
        Ribbons = new() { Count = 12, Lifetime = new(.25f, .6f), Speed = new(3 * size, 9 * size), Spread = .4f, Drag = 2, Length = .07f, Width = .045f, HeadColor = White, TailColor = White * .9f, Opacity = .7f, Look = ImpactLook.Smoke },
        Particles = [new(Jet(Gas(20, .10f * size, 4, White, 1.1f, 8 * size, .36f, .26f)) with { Gravity = new(0, -2.2f, 0) }), new(Jet(Gas(8, .14f * size, 4, White, 1.3f, 2.6f, 1.3f, .10f))), new(Grains(90, .022f, White, 6.5f * size, .7f, float.NaN))],
    };
    private static readonly ImpactEffect Frost = new() { Particles = [new(Jet(Gas(9, .07f, 4, White, 1.0f, 3.4f, .8f, .16f))), new(Grains(40, .010f, White, 2.6f, 1.1f, float.NaN))] };

    private static readonly Mesh Chip = Shard(1, .7f, .45f), Sliver = Shard(3.2f, .28f, .18f);
    /// <summary>A crooked stone with eight corners.</summary>
    private static Mesh Shard(float x, float y, float z)
    {
        Vector3[] p = [new(-.5f, -.32f, -.41f), new(.44f, -.5f, -.28f), new(.5f, .30f, -.5f), new(-.30f, .5f, -.36f), new(-.42f, -.46f, .5f), new(.36f, -.38f, .42f), new(.28f, .5f, .33f), new(-.5f, .36f, .46f)]; int[] q = [0, 3, 2, 1, 4, 5, 6, 7, 0, 1, 5, 4, 3, 7, 6, 2, 0, 4, 7, 3, 1, 2, 6, 5]; var v = new List<Vertex>(); var i = new List<uint>();
        for (int f = 0; f < 24; f += 4) foreach (var (a, b, c) in ((int, int, int)[])[(0, 1, 2), (0, 2, 3)]) { Vector3 A = p[q[f + a]] * new Vector3(x, y, z), B = p[q[f + b]] * new Vector3(x, y, z), C = p[q[f + c]] * new Vector3(x, y, z), n = Vector3.Normalize(Vector3.Cross(B - A, C - A)); foreach (var at in new[] { A, B, C }) { i.Add((uint)v.Count); v.Add(new(at, n, Vector4.One, default)); } }
        return new([.. v], [.. i]) { Material = new PbrMaterial(Vector4.One, 0, .85f) };
    }
    private static ImpactDebris Bits(Mesh mesh, int count, float size, float speed, float floor, params Vector4[] colors) => new(mesh) { Count = count, Size = new(size * .35f, size), Speed = new(speed * .3f, speed), Spread = .9f, Lifetime = new(3, 6), Fade = .5f, Floor = floor, Restitution = .25f, Friction = .5f, Spin = new(6, 26), Colors = colors };
    private static ImpactEffect Crumble(float floor, float size) => new() { Particles = [new(Gas(13, 1.05f * size, 3.0f, new(.62f, .64f, .68f), 4.2f, 9 * size, 1.4f, .85f)), new(Grains(90, .05f, new(.72f, .76f, .84f), 6 * size, .9f, floor, 1.8f))], Debris = Bits(Chip, 9, .10f * size, 4.5f * size, floor, new(.16f, .155f, .15f, 1), new(.22f, .21f, .20f, 1), new(.10f, .10f, .105f, 1)) };
    private static ImpactEffect Sift(float floor) => new() { Particles = [new(Grains(60, .017f, new(.80f, .84f, .92f), .55f, 1.5f, floor, 1.9f)), new(Gas(4, .26f, 1.6f, new(.80f, .84f, .92f), 1.3f, 1.2f, 1.5f, .4f) with { Gravity = new(0, -2.6f, 0) })] };
    private static ImpactEffect Chips(float floor) => EffectLibrary.Sparks(.45f, floor) with
    {
        Particles = [new(Jet(Gas(14, .07f, 5, new(.40f, .39f, .38f), 1.5f, 6, .5f, .22f))), new(Grains(46, .012f, new(.20f, .19f, .19f), 6, .9f, floor)), .. EffectLibrary.Sparks(.4f, floor).Particles], Debris = Bits(Chip, 14, .030f, 6, floor, new(.16f, .155f, .15f, 1), new(.26f, .25f, .24f, 1), new(.10f, .10f, .105f, 1))
    };
    private static ImpactEffect Splitter(float floor) => new() { Particles = [new(Jet(Gas(13, .08f, 4, White, 1.0f, 6, .6f, .18f))), new(Grains(80, .012f, new(.8f, .9f, 1), 7, 1, floor))], Debris = Bits(Chip, 16, .040f, 6, floor, new(.62f, .78f, .86f, 1), new(.78f, .88f, .93f, 1)) };
    private static ImpactEffect Splinters(float floor) => new() { Particles = [new(Jet(Gas(9, .055f, 4, new(.36f, .27f, .18f), 1.0f, 4, .5f, .22f))), new(Grains(34, .010f, new(.42f, .29f, .16f), 5, .8f, floor))], Debris = Bits(Sliver, 18, .020f, 5.5f, floor, new(.48f, .33f, .18f, 1), new(.36f, .23f, .12f, 1), new(.58f, .43f, .26f, 1)) };
    private static ImpactEffect Spark(float floor) => EffectLibrary.Sparks(1, floor);
    private static ImpactEffect Splash(float floor) => new() { Particles = [new(Grains(60, .02f, new(.05f, .07f, .06f), 5, .7f, floor)), new(Gas(6, .1f, 3, new(.3f, .34f, .33f), .8f, 2, .7f, .4f))] };

    /// <summary>Blood of a man or a dog, or the thick dark green fluid of an Old One. It is warm, so it steams in the cold.</summary>
    private static ImpactEffect Bleed(bool elder, float size, float floor)
    {
        var dark = elder ? new Vector3(.005f, .017f, .008f) : new Vector3(.10f, .006f, .005f); var thin = elder ? new Vector3(.012f, .034f, .015f) : new Vector3(.22f, .012f, .010f);
        return new()
        {
            Ribbons = new() { Count = (int)((elder ? 24 : 15) * size) + 4, Lifetime = new(.3f, .8f), Speed = new(1.4f * size, 7 * size), Spread = .42f, Drag = .7f, Length = elder ? .09f : .06f, Width = elder ? .010f : .007f, HeadColor = dark, TailColor = thin, Opacity = .96f, Look = ImpactLook.Smoke },
            // Thick blood tears into strings while it flies, a man's falls in drops.
            Particles = [new(Grains((int)((elder ? 230 : 170) * size), elder ? .0085f : .011f, dark, 7.5f * size, .5f, floor, 1.3f) with { Stretch = elder ? .055f : .018f }), new(Gas((int)(11 * size) + 2, .075f, 3, thin, .45f, 5.5f * size, .45f, .22f) with { Stretch = .05f }), new(Gas(4, .07f, 6, new(.42f, .44f, .46f), 1.9f, 1.4f, .8f, .018f) with { Gravity = new(0, 1.1f, 0), Drag = 2, Billows = 1.1f, Stretch = .12f }, .06f)],
            Debris = elder && size > .6f ? Bits(Chip, 5, .035f, 4, floor, new(.10f, .11f, .10f, 1), new(.05f, .07f, .05f, 1)) : null
        };
    }

    /// <summary>One shot, and what it does to six things side by side, at 60 ticks a second.</summary>
    [ModuleInitializer]
    internal static void Turntable()
    {
        void Play(string name, float size, params (Vector3 At, Vector3 Way, Func<ImpactEffect> Effect)[] all)
        {
            ImpactEffects? burst = null; Show.Add(name, (scene, tick) =>
            {
                if (burst == null) { burst = new(1); ulong id = 1; foreach (var (at, way, effect) in all) burst.Record(new(id++, 0, at, way, Seed: (uint)id * 77), effect()); }
                burst.Advance(tick / 60f); burst.Draw(scene); scene.LocalLights = [.. burst.Lights()]; scene.SortTransparent(new(0, 1, 5));
            }, size);
        }
        Play("arms-blast", 7, (new(0, .1f, 0), Vector3.UnitY, () => Boom(0, true))); Play("arms-shot", .9f, (new(-.5f, .5f, 0), Vector3.UnitX, () => Fire(1)));
        Play("arms-bleeds", .8f, (new(0, .7f, 0), new(1, .3f, 0), () => Bleed(true, 1, 0)), (new(0, .7f, 0), -Vector3.UnitX, () => Bleed(true, .55f, 0)), (new(0, .7f, .8f), new(1, .3f, 0), () => Bleed(false, 1, 0)));
        Play("arms-hits", 1.6f, (new(-1.5f, .02f, 0), Vector3.UnitY, () => Powder(1)), (new(-.9f, .02f, 0), Vector3.UnitY, () => Chips(0)), (new(-.3f, .02f, 0), Vector3.UnitY, () => Splinters(0)), (new(.3f, .02f, 0), Vector3.UnitY, () => Splitter(0)), (new(.9f, .02f, 0), Vector3.UnitY, () => Spark(0)));
    }
}
