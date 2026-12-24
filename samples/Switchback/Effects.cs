using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// Smoke, sparks and confetti. They start in ticks and remember a little more than the player can go back, so they return
/// to the same places after a rewind.
/// </summary>
internal sealed class Effects
{
    private static readonly ParticleEffect Smoke = new()
    {
        Bursts = [new(0, 3)], Duration = .1f, Capacity = 3, Lifetime = new(.5f, 1.1f), Speed = new(.3f, 1.4f), Spread = 1.4f, Direction = Vector3.UnitY,
        Gravity = new(0, .5f, 0), Drag = 1.2f, Size = new(.5f, .9f), SizeCurve = ParticleCurve.Line(.5f, 2.4f), Opacity = new(.3f, .22f, .1f, 0),
        StartColor = new(.75f, .68f, .6f), EndColor = new(.7f, .6f, .5f), Look = ParticleLook.Lit, SoftDistance = .5f
    };
    private static readonly ParticleEffect Dust = Smoke with { Bursts = [new(0, 16)], Capacity = 16, Speed = new(1.5f, 5), Spread = 1.7f, Drag = 2.5f, Lifetime = new(.6f, 1.4f), Opacity = new(.35f, .25f, .1f, 0) };
    private static readonly ParticleEffect Sparks = new()
    {
        Bursts = [new(0, 26)], Duration = .1f, Capacity = 26, Lifetime = new(.25f, .8f), Speed = new(3, 11), Spread = 1.1f, Direction = Vector3.UnitY, Drag = .6f,
        Size = new(.025f, .06f), Stretch = .04f, StartColor = new(9, 4.5f, 1.4f), EndColor = new(5, .9f, .1f), Look = ParticleLook.Glow
    };
    private static readonly ParticleEffect Paper = new()
    {
        Bursts = [new(0, 110)], Duration = .1f, Capacity = 110, Lifetime = new(1.6f, 3.4f), Speed = new(5, 15), Spread = .7f, Direction = Vector3.UnitY, Drag = 1.6f,
        Gravity = new(0, -5, 0), Size = new(.09f, .17f), Opacity = new(1, 1, 1, 0), Look = ParticleLook.Lit
    };
    private static readonly Vector3[] Colors = [new(.85f, .14f, .03f), new(.85f, .76f, .6f), new(.03f, .45f, .47f)];

    private readonly ParticleSet _set = new(60_000) { Memory = 9 };

    public void Reset() => _set.Clear();

    public void Return(int tick) => _set.Return(tick / 60f);

    public void Draw(Scene scene) => _set.Draw(scene);

    public void Advance(ProjectGame game)
    {
        float now = game.Tick / 60f;
        var car = game.Vehicle;
        foreach (var item in game.Events)
            switch (item.Kind)
            {
                case "landed":
                    for (int i = 0; i < car.WheelCount; i++) Start(Dust, i, Below(i));
                    Start(Sparks, 4, car.Body.Position - car.Up * .3f - car.Forward * 1.6f);
                    break;
                case "crashed": Start(Dust, 5, car.Body.Position); break;
                case "smashed": Start(Sparks, 6, car.Body.Position + car.Forward * 2); break;
                case "finished":
                    var line = Track.At(Track.Finish + 3);
                    for (int i = 0; i < 6; i++)
                        Start(Paper with { StartColor = Colors[i % 3], EndColor = Colors[i % 3] }, 10 + i, line.At((i % 2 * 2 - 1) * (line.Half - .5f), .5f + i));
                    break;
            }
        // One of the rear wheels smokes at a time.
        int rear = 2 + game.Tick / 3 % 2;
        if (game.Tick % 3 == 0 && car.Wheel(rear) is { Grounded: true } wheel && (MathF.Abs(wheel.Slip) > 3.5f || Sideways(car) > 3.2f)) Start(Smoke, rear, wheel.Point);
        _set.Advance(now);

        Vector3 Below(int i) => car.Wheel(i) is { Grounded: true } w ? w.Point : car.Body.Position;
        void Start(ParticleEffect effect, int salt, Vector3 at) => _set.Start(effect, SeededNoise.Hash(game.Tick, salt), at, now);
    }

    private static float Sideways(Vehicle car)
    {
        var speed = car.Body.Velocity;
        return MathF.Abs(Vector3.Dot(speed, Vector3.Cross(car.Up, car.Forward)));
    }
}
