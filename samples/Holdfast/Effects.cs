using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Dust where stones land, dust that trickles from the walls in a tremor, and motes in the light.</summary>
internal sealed class Effects(Mesh chip)
{
    private static readonly Vector3 Stone = new(.56f, .49f, .39f);
    private static readonly ParticleEffect Puff = new()
    {
        Capacity = 14, Bursts = [new(0, 14)], Lifetime = new(.7f, 2.2f), Shape = ParticleShape.Sphere, ShapeSize = new(.18f), Spread = 1.5f, Speed = new(.3f, 2),
        Gravity = new(0, -.12f, 0), Drag = 2.4f, Size = new(.3f, .7f), SizeCurve = new(.5f, 1.1f, 1.6f, 2.1f), Opacity = new(.34f, .24f, .1f, 0),
        StartColor = Stone, EndColor = Stone, Look = ParticleLook.Lit, SoftDistance = .4f
    };
    private static readonly ParticleEffect Trickle = Puff with
    {
        Capacity = 26, Bursts = [new(0, 26)], Duration = .5f, Shape = ParticleShape.Box, ShapeSize = new(1.1f, .1f, .3f), Speed = new(0, .3f), Gravity = new(0, -2.4f, 0), Drag = .9f,
        Lifetime = new(1, 2.6f), Size = new(.16f, .5f), Opacity = new(0, .24f, .12f, 0)
    };
    private readonly ImpactEffect _small = new() { Particles = [new(Puff with { Capacity = 7, Bursts = [new(0, 7)] }, Align: false)] };
    private readonly ImpactEffect _large = new()
    {
        Particles = [new(Puff with { Capacity = 26, Bursts = [new(0, 26)], ShapeSize = new(.5f), Speed = new(.6f, 4), Size = new(.6f, 1.6f), Lifetime = new(1.2f, 3.6f) }, Align: false)],
        Debris = new(chip) { Count = 10, Size = new(.1f, .35f), Speed = new(1.5f, 5), Spread = 1.4f, Floor = 0 }
    };
    private readonly ImpactEffects _impacts = new();
    private readonly ParticleSet _air = new(8_000);
    private int _seen, _last = -1;

    public void Draw(Scene scene, ProjectGame game, float seconds)
    {
        if (game.Tick < _last)
        {
            _impacts.Clear();
            _air.Clear();
            _seen = 0;
        }
        if (_last <= 0 && game.Tick >= 0 && _seen == 0) _air.Start(EffectLibrary.Motes(new(4.5f, 7, 4.5f), 420), 5, new(0, 7.5f, 0), 0);
        foreach (var blow in game.Blows)
        {
            if (blow.Tick <= _seen) continue;
            _impacts.Record(new((ulong)(blow.Tick * 512 + blow.Body), blow.Tick / 60f, blow.Point, blow.Normal, default, (uint)(blow.Tick * 31 + blow.Body)), blow.Force > 6 ? _large : _small);
        }
        if (game.Blows.Count > 0) _seen = Math.Max(_seen, game.Blows[^1].Tick);
        for (int tick = Math.Max(_last + 1, game.Tick - 5); tick <= game.Tick; tick++)
            if (game.Tower.Tremor > .15f && tick % 7 == 0)
            {
                uint seed = SeededNoise.Hash(tick, 3);
                float a = SeededNoise.At(tick, 1), b = SeededNoise.At(tick, 2);
                bool west = seed % 2 == 0;
                _air.Start(Trickle with { ShapeSize = west ? new(.3f, .1f, 1.1f) : new(1.1f, .1f, .3f) }, seed, west ? new(-4.3f, 5 + 8 * b, -4 + 7 * a) : new(-4 + 8 * a, 5 + 6 * b, -4.2f), tick / 60f);
            }
        _last = game.Tick;
        _impacts.Advance(seconds);
        _air.Advance(seconds);
        _impacts.Draw(scene);
        _air.Draw(scene);
    }
}
