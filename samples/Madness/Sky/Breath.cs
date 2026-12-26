using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>The breath of everybody that has some, white in the cold: the hero's own before the eyes, faster after a run, and that of men, dogs and birds. What does not breathe shows none.</summary>
internal sealed class Breath
{
    private readonly record struct Puff(Vector3 At, Vector3 Go, float Born, float Life, float Wide, float Much, float Own, bool Mine = false);
    private readonly List<Puff> _puffs = []; private readonly Dictionary<string, float> _lungs = []; private Level? _level; private float _spent, _sunny = 1; private static readonly RigidFilter Still = new() { Dynamic = false };
    private ShaderMaterial Look => field ??= Stock.Core.Surface("sky_breath").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Premultiplied, Cull = MaterialCull.None, DepthWrite = false, Order = 4 });
    private Mesh Quad => field ??= new([new(new(-1, -1, 0), Vector3.UnitZ, Vector4.One, new(-1, -1)), new(new(1, -1, 0), Vector3.UnitZ, Vector4.One, new(1, -1)), new(new(1, 1, 0), Vector3.UnitZ, Vector4.One, new(1, 1)), new(new(-1, 1, 0), Vector3.UnitZ, Vector4.One, new(-1, 1))], [0, 1, 2, 0, 2, 3]);

    /// <summary>Powder that a step throws up. The wind takes it.</summary>
    public void Dust(World world, Vector3 at, Vector3 go, float much) { for (int k = 0; k < 3; k++) { float own = (world.Tick * .618f + k * .37f) % 1; _puffs.Add(new(at + new Vector3(own - .5f, .1f, (own * 7 % 1) - .5f) * .16f, go * (.5f + own * .6f) + new Vector3(0, .35f, 0), world.Tick / 60f, .55f + .5f * own, .13f, much * (.6f + .4f * own), own)); } }

    public void Tick(World world, Vector3 wind)
    {
        if (_level != world.Level) { _level = world.Level; _puffs.Clear(); _lungs.Clear(); _spent = 0; }
        float now = world.Tick / 60f; _puffs.RemoveAll(p => now - p.Born > p.Life || p.Born > now); float cold = Cold(world, world.Hero.Eye); if (cold <= 0) return;
        // Between walls the sun does not reach it, or it would shine there like a lamp.
        if (world.Tick % 6 == 0 || _puffs.Count == 0) { var from = world.Hero.Eye; float open = world.Level.Rigid.CastRay(from, from + Firmament.ToSun(world.Air) * 90, out _, Still) ? 0 : 1; _sunny = _puffs.Count == 0 ? open : _sunny + (open - _sunny) * .25f; }
        // Running takes breath, and it comes back slowly.
        _spent = Math.Clamp(_spent + (world.Hero.Speed > 2.6f ? .16f : -.07f) * World.Dt, 0, 1); var hero = world.Hero;
        if (world.Role is Walk and not Elder) Breathe("hero", hero.Eye + hero.Forward * .20f - new Vector3(0, .12f, 0), Vector3.Normalize(new Vector3(hero.Forward.X, MathF.Min(hero.Forward.Y, 0) - .20f, hero.Forward.Z)) * 1.5f + Go(hero.Forward, hero.Speed), .17f + .30f * _spent, 3.6f - 2.1f * _spent, .85f);
        foreach (var being in world.Beings)
        {
            if (being.Dead || Vector3.DistanceSquared(being.Feet, hero.Eye) > 900) continue; var ahead = new Vector3(MathF.Sin(being.Yaw), 0, -MathF.Cos(being.Yaw));
            switch (being)
            {
                case Person: Breathe(being.Id, being.Head + ahead * .16f - new Vector3(0, .06f, 0), ahead * .8f + Go(ahead, being.Speed), .45f, being.Speed > 2.5f ? 1.7f : 3.4f, 1); break;
                case Dog: Breathe(being.Id, being.Head + ahead * .3f, ahead * .7f + Go(ahead, being.Speed), .6f, being.Speed > 1 ? .5f : 1.1f, .55f); break;
                case Penguin: Breathe(being.Id, being.Head + ahead * .2f, ahead * .4f, .5f, 3.9f, .6f); break;
                case Seal: Breathe(being.Id, being.Head + ahead * .3f, ahead * .9f, 1.2f, 6.2f, 1.6f); break;
            }
        }
        Vector3 Go(Vector3 way, float speed) => new Vector3(way.X, 0, way.Z) * speed * .75f;
        void Breathe(string id, Vector3 mouth, Vector3 go, float much, float every, float wide)
        {
            float own = (id.Aggregate(7, (h, c) => h * 31 + c) & 1023) / 1024f; float had = _lungs.TryGetValue(id, out float was) ? was : own; float next = had + World.Dt / every; _lungs[id] = next % 1;
            // Out goes the breath in the first third of each round, a puff every few ticks.
            if (next % 1 > .30f || world.Tick % 2 != 0) return; float fade = 1 - (next % 1) / .30f; _puffs.Add(new(mouth, go * (.75f + .5f * fade) + wind * .06f, now, 1.1f + 1.3f * cold, .16f * wide, much * cold * (.35f + .65f * fade), (world.Tick * .6180f + own) % 1, id == "hero")); if (_puffs.Count > 700) _puffs.RemoveAt(0);
        }
    }
    private static float Smooth(float x) { x = Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }
    /// <summary>How well breath shows at a point: not at all above four degrees, fully at twenty below.</summary>
    public static float Cold(World world, Vector3 at) => Math.Clamp((4 - world.Air.Cold - (world.Level.Room(at)?.Warmer ?? 0)) / 24, 0, 1);

    private readonly List<(float Far, Instance I)> _all = [];
    public void Draw(Scene scene, World world, in Sight sight, Vector3 wind, Vector3 lamp, Vector3 way)
    {
        // Its shader has to be there before the first breath, so a new place shows one that has no size.
        bool first = world.Tick < 60; if (_puffs.Count == 0 && !first) return; float now = (world.Tick - 1 + sight.Blend) / 60f; var all = _all; all.Clear();
        foreach (var p in _puffs)
        {
            float age = Math.Max(0, now - p.Born), t = age / p.Life; if (t >= 1) continue;
            // The mouth gives it a push that the air soon stops. Then it rises a little and goes with the wind.
            float drag = (1 - MathF.Exp(-age * 3.2f)) / 3.2f, loose = age - drag; var at = p.At + p.Go * drag + (wind * .8f + new Vector3(0, .16f, 0)) * loose; var to = sight.Eye - at; float far = to.Length(); if (far < .12f) continue; to /= far;
            // One's own never lies on what one looks at. It is there at the lower edge of the view, and gone before it gets to the middle.
            float shows = 1; if (p.Mine) { float along = -Vector3.Dot(to, sight.Forward), lift = Vector3.Dot(-to, Vector3.Normalize(Vector3.UnitY - sight.Forward * sight.Forward.Y + new Vector3(0, .001f, 0))); shows = Smooth((MathF.Acos(Math.Clamp(along, -1, 1)) - .12f) / .20f) * Smooth((-lift - .06f) / .22f) * (1 - .5f * t); if (shows <= .01f) continue; }
            float wide = p.Wide * (.45f + 1.4f * MathF.Sqrt(t)), turn = p.Own * 6.28f + age * (p.Own - .5f); var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, to)); var up = Vector3.Cross(to, side); var (s, c) = MathF.SinCos(turn); var a = (side * c + up * s) * wide; var b = (up * c - side * s) * wide;
            all.Add((far, new(new(a.X, a.Y, a.Z, 0, b.X, b.Y, b.Z, 0, to.X, to.Y, to.Z, 0, at.X, at.Y, at.Z, 1), new(t, p.Much * shows * Math.Clamp((far - .12f) / .35f, 0, 1), p.Own, 1))));
        }
        if (all.Count == 0) { if (!first) return; all.Add((0, new(Matrix4x4.CreateScale(0) with { M44 = 1 } * Matrix4x4.CreateTranslation(sight.Eye + sight.Forward), default))); } all.Sort((a, b) => b.Far.CompareTo(a.Far)); var look = Look.With("lampat", new Vector4(lamp, world.Hero.Lit ? 1 : 0)).With("lampway", new Vector4(way, _sunny));
        scene.Batches.Add(new(new Mesh(Quad.Vertices, Quad.Indices) { Shading = look }, Sorted(all)) { Passes = RenderPass.Transparent, Id = "breath" });
    }
    private static Instance[] Sorted(List<(float Far, Instance I)> all) { var them = new Instance[all.Count]; for (int i = 0; i < them.Length; i++) them[i] = all[i].I; return them; }
}
