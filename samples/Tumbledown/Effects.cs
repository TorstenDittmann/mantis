using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Smoke, sparks, chips and scorch marks, rebuilt from the recorded blows.</summary>
internal sealed class Effects
{
    private const int Clamp = 33071;
    private readonly ImpactEffects _impacts = new(decals: 24);
    private readonly ImpactEffect _muzzle, _ball, _shell, _air, _heavy, _light;
    private int _run = -1, _seen, _lastDust;

    public Effects(Mesh chip)
    {
        var stone = new Vector3(.5f, .44f, .36f);
        Vector4[] rubble = [new(1, .95f, .85f, 1), new(.8f, .76f, .7f, 1), new(1.15f, 1.02f, .85f, 1)];
        ParticleEffect Dust(int count, float size, float life, float speed, float opacity) => new()
        {
            Capacity = count, Bursts = [new(0, count)], Lifetime = new(life * .55f, life), Shape = ParticleShape.Sphere,
            ShapeSize = new(size * .3f), Spread = 1.5f, Speed = new(speed * .2f, speed), Gravity = new(0, -.35f, 0), Drag = 2.2f,
            Size = new(size * .6f, size), SizeCurve = new(.45f, 1, 1.35f, 1.6f), Opacity = new(opacity, opacity * .8f, opacity * .35f, 0),
            StartColor = stone, EndColor = stone * .9f, Look = ParticleLook.Lit, SoftDistance = .8f
        };
        ParticleEffect sparks = new()
        {
            Capacity = 40, Bursts = [new(0, 40)], Lifetime = new(.2f, .7f), Spread = 1.2f, Speed = new(4, 15), Drag = 1.4f,
            Size = new(.03f, .07f), Opacity = new(1, 1, .7f, 0), StartColor = new(14, 7, 2.4f), EndColor = new(5, 1.2f, .15f), Stretch = .035f
        };
        ParticleEffect fire = new()
        {
            Capacity = 46, Bursts = [new(0, 46)], Lifetime = new(.16f, .5f), Shape = ParticleShape.Sphere, ShapeSize = new(.7f),
            Spread = PI, Speed = new(3, 13), Gravity = new(0, 2, 0), Drag = 5, Size = new(1, 2.3f), SizeCurve = new(.5f, 1, 1, .7f),
            Opacity = new(.9f, .7f, .3f, 0), StartColor = new(16, 7.5f, 2.2f), EndColor = new(3.2f, .55f, .07f), SoftDistance = .6f
        };
        ParticleEffect smoke = new()
        {
            Capacity = 44, Bursts = [new(0, 44)], Lifetime = new(1.8f, 4.6f), Shape = ParticleShape.Sphere, ShapeSize = new(1.1f),
            Spread = 1.4f, Speed = new(1, 7), Gravity = new(0, .5f, 0), Drag = 2, Size = new(1.5f, 3.2f), SizeCurve = new(.5f, 1, 1.4f, 1.7f),
            Opacity = new(.6f, .5f, .22f, 0), StartColor = new(.1f, .09f, .085f), EndColor = new(.34f, .31f, .29f), Look = ParticleLook.Lit, SoftDistance = 1
        };
        _muzzle = new()
        {
            Particles =
            [
                new(fire with { Capacity = 22, Bursts = [new(0, 22)], ShapeSize = new(.15f), Spread = .25f, Speed = new(5, 26), Size = new(.35f, .9f), Lifetime = new(.05f, .16f) }),
                new(smoke with
                {
                    Capacity = 30, Bursts = [new(0, 30)], ShapeSize = new(.25f), Spread = .4f, Speed = new(2, 15), Drag = 3.4f, Lifetime = new(.8f, 2.4f),
                    Size = new(.6f, 1.5f), StartColor = new(.55f, .53f, .5f), EndColor = new(.7f, .68f, .66f), Opacity = new(.42f, .3f, .12f, 0)
                })
            ],
            Flash = new(Intensity: 5, Duration: .16f, Lift: .6f)
        };
        _ball = new()
        {
            Ribbons = new() { Count = 14, Speed = new(5, 16), Length = .035f, Width = .035f },
            Particles = [new(sparks), new(Dust(18, 1.5f, 2.2f, 7, .5f))],
            Debris = new(chip) { Count = 26, Size = new(.07f, .24f), Speed = new(3, 11), Spread = 1.1f, Floor = 0, Colors = rubble },
            Flash = new(Intensity: 1.2f, Duration: .12f)
        };
        _air = new()
        {
            Ribbons = new() { Count = 34, Lifetime = new(.4f, 1.1f), Speed = new(9, 24), Spread = PI, Length = .06f, Width = .07f },
            Particles = [new(fire), new(sparks with { Capacity = 90, Bursts = [new(0, 90)], Spread = PI, Speed = new(5, 22) }), new(smoke, Delay: .06f)],
            Debris = new(chip) { Count = 60, Size = new(.08f, .32f), Speed = new(5, 17), Spread = 1.4f, Floor = 0, Colors = rubble },
            Distortion = new() { Radius = 7, Duration = .4f, Strength = .07f },
            Flash = new(Intensity: 16, Duration: .4f, Lift: .4f)
        };
        var soot = new DecalMaterial(new(new(1, 1, 1, .92f), 0, .97f), new(new TextureMap(Soot(), WrapS: Clamp, WrapT: Clamp), Alpha: AlphaMode.Blend));
        _shell = _air with { Decal = new(soot, "turf", new(8.5f, 8.5f), Depth: 3) };
        _heavy = new()
        {
            Particles = [new(Dust(13, 2.6f, 3, 4.5f, .42f), Align: false)],
            Debris = new(chip) { Count = 9, Size = new(.06f, .2f), Speed = new(1.5f, 5), Spread = 1.4f, Floor = 0, Colors = rubble }
        };
        _light = new() { Particles = [new(Dust(6, 1.5f, 1.8f, 2.4f, .3f), Align: false)] };
    }

    public void Draw(Scene scene, ProjectGame game, float seconds)
    {
        var history = game.History;
        if (_run != game.Run)
        {
            (_run, _seen, _lastDust) = (game.Run, 0, 0);
            _impacts.Clear();
        }
        for (; _seen < history.Count; _seen++)
        {
            var blow = history[_seen];
            var effect = blow.Kind switch
            {
                Struck.Muzzle => _muzzle,
                Struck.Ball => _ball,
                Struck.Powder => blow.Point.Y < 2.4f ? _shell : _air,
                _ => blow.Force > 16 ? _heavy : _light
            };
            // A collapse knocks hundreds of stones together. A few clouds a second read better than all of them.
            if (blow.Kind == Struck.Stone)
            {
                if (blow.Tick - _lastDust < (blow.Force > 16 ? 4 : 9)) continue;
                _lastDust = blow.Tick;
            }
            _impacts.Record(new((ulong)_seen + 1, blow.Tick / 60f, blow.Point, blow.Normal, default, (uint)(blow.Tick * 31 + blow.Body)), effect);
        }
        _impacts.Advance(seconds);
        _impacts.Draw(scene);
    }

    public Vector4 Flash() => _impacts.Flash();

    private static Atlas Soot()
    {
        const int size = 96;
        var pixels = new byte[size * size * 4];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + .5f) / size * 2 - 1, v = (y + .5f) / size * 2 - 1, r = Sqrt(u * u + v * v), a = Atan2(v, u);
                float rays = Noise.At(Cos(a) * 5 + 9, Sin(a) * 5 + 9, 61), patches = Noise.Layers(u * 5 + 9, v * 5 + 9, 63, 3);
                float cover = (1 - Noise.Rise(.25f, .55f + .42f * rays, r)) * (.72f + .4f * patches);
                int at = 4 * (y * size + x);
                byte tone = (byte)(26 + 34 * Noise.Rise(.2f, .8f, r));
                (pixels[at], pixels[at + 1], pixels[at + 2], pixels[at + 3]) = (tone, (byte)(tone * .92f), (byte)(tone * .85f), (byte)(255 * Math.Clamp(cover, 0, 1)));
            }
        return new(size, size, pixels);
    }
}
