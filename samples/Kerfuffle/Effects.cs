using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Dust, petals, splashes of pea and confetti. They start in ticks, so a replay shows the same ones.</summary>
internal sealed class Effects
{
    private static readonly ParticleEffect Dust = new()
    {
        Bursts = [new(0, 2)],
        Duration = .1f,
        Capacity = 2,
        Lifetime = new(.35f, .8f),
        Speed = new(.4f, 1.6f),
        Spread = 1.2f,
        Direction = Vector3.UnitY,
        Gravity = new(0, -.4f, 0),
        Drag = 1.5f,
        Size = new(.22f, .42f),
        SizeCurve = ParticleCurve.Line(.5f, 2.2f),
        Opacity = new(.42f, .3f, .12f, 0),
        StartColor = new(.55f, .38f, .22f),
        EndColor = new(.5f, .36f, .22f),
        Look = ParticleLook.Lit,
        SoftDistance = .4f
    };
    private static readonly ParticleEffect Cloud = Dust with { Bursts = [new(0, 14)], Capacity = 14, Speed = new(1, 4), Spread = 1.6f, Lifetime = new(.5f, 1.1f) };
    private static readonly ParticleEffect Petals = new()
    {
        Bursts = [new(0, 14)],
        Duration = .1f,
        Capacity = 14,
        Lifetime = new(.5f, 1.1f),
        Speed = new(2, 6),
        Spread = .9f,
        Direction = Vector3.UnitY,
        Drag = 1.4f,
        Gravity = new(0, -5, 0),
        Size = new(.07f, .15f),
        StartColor = new(.95f, .3f, .62f),
        EndColor = new(.8f, .12f, .42f),
        Opacity = new(1, 1, .8f, 0),
        Look = ParticleLook.Lit
    };
    private static readonly ParticleEffect Splash = Petals with { Bursts = [new(0, 26)], Capacity = 26, Speed = new(3, 8), Spread = 1.4f, Gravity = new(0, -14, 0), StartColor = new(.35f, .75f, .08f), EndColor = new(.25f, .55f, .05f) };
    private static readonly ParticleEffect Glow = new()
    {
        Bursts = [new(0, 2)],
        Duration = .1f,
        Capacity = 2,
        Lifetime = new(.12f, .3f),
        Speed = new(1, 4),
        Spread = .9f,
        Direction = Vector3.UnitY,
        Drag = .8f,
        Size = new(.02f, .045f),
        Stretch = .05f,
        StartColor = new(7, 1.6f, 3.6f),
        EndColor = new(4, .4f, 1.4f),
        Look = ParticleLook.Glow
    };
    private static readonly ParticleEffect Paper = Petals with { Bursts = [new(0, 70)], Capacity = 70, Speed = new(5, 13), Spread = .7f, Lifetime = new(1.6f, 3.2f), Drag = 1.6f, Size = new(.09f, .17f) };

    private readonly ParticleSet _set = new(40_000) { Memory = 4 };

    public void Reset() => _set.Clear();
    public void Return(int tick) => _set.Return(tick / 60f);
    public void Draw(Scene scene) => _set.Draw(scene);

    /// <summary>Show one of each, for <see cref="ProjectGame.Looks"/>.</summary>
    public void Rehearse(int tick, Vector3 at)
    {
        int salt = 0;
        foreach (var effect in (ReadOnlySpan<ParticleEffect>)[Dust, Cloud, Petals, Splash, Glow, Paper]) _set.Start(effect, SeededNoise.Hash(tick, salt++), at, tick / 60f);
        _set.Advance((tick + 3) / 60f);
    }

    public void Advance(ProjectGame game)
    {
        float now = game.Tick / 60f;
        foreach (var item in game.Events)
        {
            if (ProjectGame.KartOf(item) is not { } i) continue;
            var body = game.Vehicle(i).Body;
            switch (item.Kind)
            {
                case "hit": Start(Splash, i, body.Position); break;
                case "pushed": Start(Petals, 10 + i, body.Position - Track.Rotate(body.Orientation, Vector3.UnitZ)); break;
                case "landed" or "returned" or "bumped": Start(Cloud, 20 + i, body.Position - new Vector3(0, .3f, 0)); break;
                case "finished":
                    for (int k = 0; k < 4; k++)
                        Start(Paper with { StartColor = Color((i + k) % 4), EndColor = Color((i + k) % 4) }, 30 + i * 4 + k, Track.At(1.2f).At((k % 2 * 2 - 1) * 6, 1 + k));
                    break;
            }
        }
        // One rear wheel at a time.
        for (int i = 0; i < ProjectGame.Field; i++)
        {
            ref readonly var kart = ref game.Karts[i];
            int rear = 2 + game.Tick / 2 % 2;
            if (game.Tick % 2 == 0 && (kart.Slide != 0 || kart.Spin > 30 || kart.Push > 40) && game.Vehicle(i).Wheel(rear) is { Grounded: true } wheel)
            {
                Start(Dust, 50 + i * 2 + rear, wheel.Point);
                if (kart.Slide != 0 && kart.Charge > .4f) Start(Glow, 70 + i * 2 + rear, wheel.Point);
            }
        }
        _set.Advance(now);

        void Start(ParticleEffect effect, int salt, Vector3 at) => _set.Start(effect, SeededNoise.Hash(game.Tick, salt), at, now);
        static Vector3 Color(int kart) => new(Racers.Ink[kart].X * .9f, Racers.Ink[kart].Y * .9f, Racers.Ink[kart].Z * .9f);
    }
}
