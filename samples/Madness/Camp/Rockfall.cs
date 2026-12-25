using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>What comes down from the roof of the hollow. Dust trickles first where a stone will fall, for as long as a quick man needs to step aside.</summary>
internal sealed class Rockfall(Hollow hollow)
{
    private sealed class Stone { public required Vector3 At, Down; public required float Size, Turn; public required int Wait, Kind; public float Y, Was, Speed; public bool Lies; public int Id; }
    private readonly List<Stone> _stones = []; private readonly List<(Vector3 At, float Much, int Id)> _dust = []; private int _made, _puffs, _hit = -999;
    /// <summary>How often the player was hit.</summary>
    public int Hits { get; private set; }

    /// <summary>Let a stone come down on a place, after the time that its dust warns.</summary>
    public void Drop(World world, Vector3 floor, float size, int wait = 48)
    {
        float high = hollow.High(floor.X, floor.Z); var from = new Vector3(floor.X, high, floor.Z); _stones.Add(new() { At = from, Down = floor, Y = high, Was = high, Size = size, Turn = Maker.Hash(_made, 3) * 6.28f, Wait = wait, Kind = _made++, Id = _made }); if (wait > 0) { Puff(from, .35f); world.Say("trickle", from, -Vector3.UnitY, size, "roof", "stone"); }
    }
    /// <summary>Dust that bursts out of a place.</summary>
    public void Puff(Vector3 at, float much) => _dust.Add((at, much, ++_puffs));
    public void Clear() { _hit = -999; _stones.Clear(); _dust.Clear(); _drawn.Clear(); }

    public void Tick(World world)
    {
        foreach (var s in _stones)
        {
            s.Was = s.Y; if (s.Lies || s.Wait-- > 0) continue; s.Speed += 9.81f * World.Dt; s.Y -= s.Speed * World.Dt; float rest = s.Down.Y + s.Size * .28f; var hero = world.Hero;
            if (s.Y < hero.Eye.Y && s.Y > hero.Feet.Y && hero.Flat(s.At) < s.Size * .45f + .26f && s.Speed > 1.5f && world.Tick - _hit > 90) { Hits++; _hit = world.Tick; world.Wound(.16f + s.Size * .16f, s.At with { Y = s.Y + 1 }); hero.Stumble(.5f, .9f); s.Speed = 0; s.Y = rest; }
            if (s.Y > rest) continue; s.Y = rest; s.Lies = true; world.Say("impact", s.Down, Vector3.UnitY, MathF.Min(2, .6f + s.Size), "roof", "rock"); Puff(s.Down + new Vector3(0, .15f, 0), .3f + s.Size * .5f); hero.Shake = MathF.Max(hero.Shake, .10f * s.Size / (1 + hero.Flat(s.At) * .4f));
        }
    }

    private static readonly ParticleEffect Dust = new() { Capacity = 40, Bursts = [new(0, 20)], Lifetime = new(1.2f, 4.5f), Shape = ParticleShape.Sphere, ShapeSize = new(.25f), Direction = Vector3.UnitY, Spread = 2.6f, Speed = new(.3f, 2.6f), Gravity = new(0, -.35f, 0), Drag = 2.6f, Size = new(.35f, 1.1f), SizeCurve = new(.4f, 1, 1.6f, 2.2f), Opacity = new(.30f, .24f, .10f, 0), StartColor = new(.15f, .135f, .11f), EndColor = new(.12f, .11f, .09f), Look = ParticleLook.Puff, SoftDistance = .3f };
    private static readonly ParticleEffect Grit = new() { Capacity = 60, Bursts = [new(0, 30)], Lifetime = new(.4f, 1.1f), Shape = ParticleShape.Sphere, ShapeSize = new(.12f), Direction = -Vector3.UnitY, Spread = 1.1f, Speed = new(.2f, 2.2f), Size = new(.008f, .03f), Opacity = new(1, 1, 1, 0), StartColor = new(.40f, .36f, .29f), EndColor = new(.40f, .36f, .29f), Look = ParticleLook.Lit, Stretch = .02f };
    private readonly HashSet<int> _drawn = []; private readonly List<ParticleEmitter> _clouds = [];
    public void Draw(Scene scene, in Sight sight, Drips drips)
    {
        foreach (var (at, much, id) in _dust) if (_drawn.Add(id)) { _clouds.Add(new(Dust with { Bursts = [new(0, (int)(8 + 26 * much))], ShapeSize = new(.15f + .7f * much), Size = new(.3f + .3f * much, .8f + 1.2f * much) }, (uint)id, at, sight.Seconds)); _clouds.Add(new(Grit, (uint)id + 5000, at, sight.Seconds)); }
        _dust.RemoveAll(d => _drawn.Contains(d.Id)); foreach (var cloud in _clouds) { cloud.Advance(sight.Seconds); cloud.Draw(scene); } float now = sight.Seconds; _clouds.RemoveAll(c => c.Finished(now));
        var blocks = new List<Instance>(); float blend = sight.Blend; foreach (var s in _stones) if (s.Wait <= 0) { float y = float.Lerp(s.Was, s.Y, blend); blocks.Add(new(Matrix4x4.CreateScale(s.Size * (.8f + .4f * Maker.Hash(s.Id, 1)), s.Size * (.6f + .4f * Maker.Hash(s.Id, 2)), s.Size) * Matrix4x4.CreateRotationX(s.Turn + (s.At.Y - y) * 1.1f) * Matrix4x4.CreateRotationY(s.Turn * 2) * Matrix4x4.CreateTranslation(s.At with { Y = y }), new(new Vector3(.8f + .4f * Maker.Hash(s.Id, 5)), 1))); }
        if (blocks.Count > 0) drips.Loose(scene, blocks);
    }
}
