using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// Ready-made fire, smoke, explosions, sparks, embers, dust and drifting motes. Each method builds an ordinary immutable
/// effect for a size from 0.01 to 100 world units, taking one unit as a meter: keep the result in a static field, start as
/// many copies as you like, and adjust it with <c>with</c>. Lasting effects run in a <see cref="VisualEmitter"/>. Blasts
/// are <see cref="ImpactEffect"/>s that <see cref="ImpactEffects"/> rebuilds from a recorded event. See
/// docs/fire-and-smoke.md.
/// </summary>
public static class EffectLibrary
{
    /// <summary>Linear light of the hottest flames.</summary>
    private static readonly Vector3 Flame = new(4.2f);
    private static readonly Mesh Chip = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, 0, .9f) };

    /// <summary>
    /// A fire about <paramref name="size"/> units wide and twice as tall: flames, embers, smoke, heat haze and a
    /// flickering light. A torch is around 0.25, a campfire 1 and a burning wreck 3.
    /// </summary>
    public static VisualEffect Fire(float size = 1, bool shadows = false)
    {
        Check(size);
        float pace = MathF.Sqrt(size);
        return new VisualEffect
        {
            Layers =
            [
                new(Haze(size), new(0, 1.4f * size, 0)),
                new(Smoke(size), new(0, 1.2f * size, 0)),
                new(Flames(size), new(0, .12f * size, 0)),
                new(Embers(size), new(0, .5f * size, 0)),
            ],
            Light = new(new Vector3(9, 4, 1.3f) * (size * size), 5 + 5 * size, new(0, .9f * size, 0), .35f, shadows)
        };

        static ParticleEffect Haze(float size) => EffectLibrary.Haze(size);
        ParticleEffect Smoke(float size) => new()
        {
            Capacity = 72, Rate = 15 / pace, Lifetime = new(2.6f * pace, 4 * pace), Shape = ParticleShape.Disc, ShapeSize = new(.2f * size),
            Spread = .3f, Speed = new(.6f * pace, 1.1f * pace), Gravity = new(0, 1.3f, 0), Drag = .9f / pace,
            Size = new(.75f * size, 1.1f * size), SizeCurve = new(.7f, 1.5f, 2.3f, 3), Opacity = new(0, .42f, .26f, 0),
            StartColor = new(.12f, .11f, .1f), EndColor = new(.3f, .29f, .28f), Look = ParticleLook.Puff, Erosion = .75f, Billows = 2
        };
    }

    /// <summary>The flames of <see cref="Fire"/> alone, without smoke, embers, haze or light.</summary>
    public static ParticleEffect Flames(float size = 1)
    {
        Check(size);
        float pace = MathF.Sqrt(size);
        return new()
        {
            Capacity = 80, Rate = 46 / pace, Lifetime = new(.55f * pace, 1.25f * pace), Shape = ParticleShape.Disc, ShapeSize = new(.26f * size),
            Spread = .2f, Speed = new(.8f * pace, 1.9f * pace), Gravity = new(0, 2.4f, 0), Drag = 1.2f / pace, Size = new(.42f * size, .74f * size),
            SizeCurve = new(.8f, 1, .7f, .3f), Opacity = new(0, .7f, .6f, 0), StartColor = new(.1f, .09f, .08f), EndColor = new(.08f, .07f, .07f),
            Look = ParticleLook.Puff, Heat = new(.95f, .84f, .7f, .55f), HeatColor = Flame, Erosion = .75f, Billows = 1.7f, Stretch = .4f * pace
        };
    }

    /// <summary>A lasting column of smoke or steam from an opening <paramref name="size"/> units wide.</summary>
    /// <param name="size">Width of the source in world units.</param>
    /// <param name="shade">Linear grey of the smoke: 0.06 for burning oil, 0.35 for wood smoke, 0.9 for steam.</param>
    public static VisualEffect Smoke(float size = 1, float shade = .35f)
    {
        Check(size);
        if (!(shade is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(shade), "Expected a shade from 0 to 1.");
        float pace = MathF.Sqrt(size);
        return new VisualEffect
        {
            Layers =
            [
                new(new ParticleEffect
                {
                    Capacity = 128, Rate = 17 / pace, Lifetime = new(4.5f * pace, 6.5f * pace), Shape = ParticleShape.Disc, ShapeSize = new(.25f * size),
                    Spread = .22f, Speed = new(1.1f * pace, 1.6f * pace), Gravity = new(0, .75f, 0), Drag = .55f / pace,
                    Size = new(.8f * size, 1.15f * size), SizeCurve = new(.65f, 1.6f, 2.5f, 3.4f), Opacity = new(0, .8f, .45f, 0),
                    StartColor = new(shade), EndColor = new(MathF.Min(shade * 1.25f, 1)), Look = ParticleLook.Puff, Erosion = .7f,
                    Billows = 2, Translucency = .2f + .7f * shade
                })
            ]
        };
    }

    /// <summary>Fine mist that hangs over the foot of a waterfall. <paramref name="size"/> is the height it rises to at first.</summary>
    /// <param name="size">Size in world units.</param>
    /// <param name="spread">Radius of the area it rises from.</param>
    public static ParticleEffect Mist(float size = 1, float spread = .5f)
    {
        Check(size);
        if (!(spread is >= 0 and <= 100)) throw new ArgumentOutOfRangeException(nameof(spread), "Expected a radius from 0 to 100.");
        float pace = MathF.Sqrt(size);
        return new()
        {
            Capacity = 48, Rate = 13 / pace, Lifetime = new(1.6f * pace, 3.2f * pace), Shape = ParticleShape.Disc, ShapeSize = new(spread + .3f * size),
            Spread = .7f, Speed = new(.7f * pace, 1.5f * pace), Gravity = new(0, -.15f, 0), Drag = 1.1f / pace, Size = new(1.3f * size, 2.1f * size),
            SizeCurve = new(.5f, 1.2f, 1.8f, 2.3f), Opacity = new(0, .11f, .06f, 0), StartColor = new(.85f, .88f, .9f), EndColor = new(.85f, .88f, .9f),
            Look = ParticleLook.Puff, Erosion = .7f, Billows = 1.8f, Translucency = 1, SoftDistance = .3f * size
        };
    }

    /// <summary>Drops that a waterfall throws up where it lands, about twice as high as <paramref name="size"/>.</summary>
    /// <param name="size">Size in world units.</param>
    /// <param name="spread">Radius of the area they leave.</param>
    public static ParticleEffect Droplets(float size = 1, float spread = .5f)
    {
        Check(size);
        if (!(spread is >= 0 and <= 100)) throw new ArgumentOutOfRangeException(nameof(spread), "Expected a radius from 0 to 100.");
        float pace = MathF.Sqrt(size);
        return new()
        {
            Capacity = 320, Rate = 330 / pace, Lifetime = new(.35f * pace, .95f * pace), Shape = ParticleShape.Disc, ShapeSize = new(spread + .2f * size),
            Spread = .75f, Speed = new(1.6f * pace, 5.2f * pace), Drag = .5f, Size = new(.012f * pace, .04f * pace), Opacity = new(.75f, .7f, .5f, 0),
            StartColor = new(.8f, .85f, .88f), EndColor = new(.8f, .85f, .88f), Look = ParticleLook.Lit, Stretch = .022f
        };
    }

    /// <summary>Glowing embers that rise and drift out of a fire <paramref name="size"/> units wide.</summary>
    public static ParticleEffect Embers(float size = 1)
    {
        Check(size);
        float pace = MathF.Sqrt(size);
        return new()
        {
            Capacity = 48, Rate = 11, Lifetime = new(1.2f * pace, 3 * pace), Shape = ParticleShape.Disc, ShapeSize = new(.3f * size),
            Spread = .55f, Speed = new(1 * pace, 2.6f * pace), Gravity = new(0, 1.1f, 0), Drag = .8f, Size = new(.018f * pace, .04f * pace),
            Opacity = new(1, 1, .8f, 0), StartColor = new(5, 1.4f, .16f), EndColor = new(2, .28f, .03f), Stretch = .02f
        };
    }

    /// <summary>Heat haze that rises from something hot <paramref name="size"/> units wide and bends the view.</summary>
    public static ParticleEffect Haze(float size = 1)
    {
        Check(size);
        float pace = MathF.Sqrt(size);
        return new()
        {
            Capacity = 24, Rate = 9 / pace, Lifetime = new(1.4f * pace, 2.2f * pace), Shape = ParticleShape.Disc, ShapeSize = new(.25f * size),
            Spread = .15f, Speed = new(.8f * pace, 1.2f * pace), Gravity = new(0, .9f, 0), Drag = .8f / pace, Size = new(1.3f * size, 1.9f * size),
            Opacity = new(0, 1, .8f, 0), Look = ParticleLook.Haze, Billows = 1.5f, Bend = .09f
        };
    }

    /// <summary>
    /// A blast with a fireball about <paramref name="size"/> units in radius that cools into rolling smoke, a ring of dust
    /// along the ground, sparks, embers, chips, a shock ring and light. A grenade is around 2 and a fuel tank 5.
    /// </summary>
    /// <param name="size">Radius of the fireball in world units.</param>
    /// <param name="floor">World height of the ground that embers bounce off and chips come to rest on, or null for a blast in the air.</param>
    /// <param name="decal">Optional scorch on the surface that was hit.</param>
    public static ImpactEffect Explosion(float size = 2, float? floor = null, ImpactDecal? decal = null)
    {
        Check(size);
        float pace = MathF.Sqrt(size);
        ParticleCollision? ground = floor is { } height ? ParticleCollision.Floor(height, .3f, .5f) : null;
        var particles = new List<ImpactParticles>
        {
            new(Haze(size) with
            {
                Rate = 0, Bursts = [new(0, 14)], Capacity = 14, Shape = ParticleShape.Sphere, ShapeSize = new(.6f * size), Lifetime = new(.8f * pace, 1.8f * pace)
            }, Delay: .1f, Lift: .5f * size),
        };
        if (floor != null)
            // Dust thrown out along the ground.
            particles.Add(new(new ParticleEffect
            {
                Capacity = 48, Bursts = [new(0, 48)], Lifetime = new(1.2f * pace, 2.4f * pace), Shape = ParticleShape.Disc, ShapeSize = new(.4f * size),
                Spread = 1.5f, Speed = new(3.4f * size / pace, 6.2f * size / pace), Gravity = new(0, -.3f, 0), Drag = 2.6f / pace, Size = new(.35f * size, .6f * size),
                SizeCurve = new(.5f, 1.4f, 1.9f, 2.3f), Opacity = new(.55f, .45f, .22f, 0), StartColor = new(.36f, .31f, .25f), EndColor = new(.45f, .41f, .36f),
                Look = ParticleLook.Puff, Erosion = .8f, Collision = new ParticleCollision(Vector3.UnitY, floor.Value, 0, .1f)
            }, Lift: .1f * size));
        // The fireball: hot gas thrown out hard, stopped by the air, rolling upward and turning to soot.
        particles.Add(new(new ParticleEffect
        {
            Capacity = 72, Bursts = [new(0, 72)], Lifetime = new(1.6f * pace, 3.4f * pace), Shape = ParticleShape.Sphere, ShapeSize = new(.22f * size),
            Spread = 1.7f, Speed = new(.8f * size / pace, 4.4f * size / pace), Gravity = new(0, 1.5f, 0), Drag = 4 / pace, Size = new(.55f * size, 1 * size),
            SizeCurve = new(.45f, 1.25f, 1.6f, 1.9f), Opacity = new(1, .95f, .6f, 0), StartColor = new(.05f, .045f, .04f), EndColor = new(.17f, .16f, .15f),
            Look = ParticleLook.Puff, Heat = new(1, .38f, 0, 0), HeatColor = Flame * 1.3f, Erosion = .6f, Billows = 2.4f, Translucency = .25f
        }, Lift: .3f * size));
        particles.Add(new(new ParticleEffect
        {
            Capacity = 90, Bursts = [new(0, 90)], Lifetime = new(.8f * pace, 2.4f * pace), Shape = ParticleShape.Sphere, ShapeSize = new(.3f * size),
            Spread = 1.5f, Speed = new(2 * size / pace, 7 * size / pace), Gravity = new(0, -3, 0), Drag = 1.1f, Size = new(.03f * pace, .07f * pace),
            Opacity = new(1, 1, .7f, 0), StartColor = new(6, 1.8f, .25f), EndColor = new(2, .28f, .03f), Stretch = .025f, Collision = ground
        }, Lift: .25f * size));
        return new ImpactEffect
        {
            Particles = particles,
            Ribbons = new ImpactRibbons
            {
                Count = 36, Spread = 1.45f, Speed = new(4 * pace, 13 * pace), Lifetime = new(.25f * pace, .8f * pace), Drag = 1.3f, Length = .06f, Width = .035f * pace,
                HeadColor = new(9, 4.2f, 1.2f), TailColor = new(2.6f, .5f, .06f)
            },
            Debris = new ImpactDebris(Chip)
            {
                Count = 36, Size = new(.03f * pace, .1f * pace), Speed = new(2.5f * pace, 7 * pace), Spread = 1.2f, Floor = floor, Lifetime = new(3, 5),
                Colors = [new(.1f, .09f, .08f, 1), new(.24f, .21f, .18f, 1)]
            },
            Distortion = new ImpactDistortion { Radius = 2.6f * size, Duration = .32f * pace, Strength = .07f, Lift = .3f * size },
            Flash = new ImpactFlash(3, .35f * pace, .5f * size),
            Light = new ImpactLight(new Vector3(60, 32, 13) * (size * size), 7 * size, .75f * pace, .6f * size),
            Decal = decal
        };
    }

    /// <summary>Sparks struck off metal or stone: bright streaks thrown out along the surface normal, with a small light.</summary>
    /// <param name="size">Reach of the sparks in world units.</param>
    /// <param name="floor">World height of the ground they bounce off, or null.</param>
    public static ImpactEffect Sparks(float size = 1, float? floor = null)
    {
        Check(size);
        float pace = MathF.Sqrt(size);
        return new ImpactEffect
        {
            Ribbons = new ImpactRibbons
            {
                Count = 22, Spread = 1, Speed = new(2.5f * pace, 7.5f * pace), Lifetime = new(.15f * pace, .5f * pace), Drag = 1.2f, Length = .045f,
                Width = .016f * pace, HeadColor = new(12, 8.5f, 4), TailColor = new(3.5f, 1.1f, .2f)
            },
            Particles =
            [
                new(new ParticleEffect
                {
                    Capacity = 40, Bursts = [new(0, 40)], Lifetime = new(.3f * pace, 1 * pace), Spread = 1.2f, Speed = new(1.2f * pace, 5 * pace), Drag = .6f,
                    Size = new(.014f * pace, .03f * pace), Opacity = new(1, 1, .8f, 0), StartColor = new(12, 7.5f, 3), EndColor = new(3, .6f, .08f), Stretch = .03f,
                    Collision = floor is { } height ? ParticleCollision.Floor(height, .45f, .25f) : null
                })
            ],
            Light = new ImpactLight(new Vector3(7, 4.4f, 2) * size, 3.5f * size, .22f, .2f)
        };
    }

    /// <summary>
    /// A burst of dust, for masonry that breaks or lands. Record one where a piece of a <c>Structure</c> comes down.
    /// </summary>
    /// <param name="size">Radius of the cloud in world units.</param>
    /// <param name="color">Linear color of the dust. Pale stone when null.</param>
    /// <param name="floor">World height of the ground the dust rolls along, or null.</param>
    public static ImpactEffect Dust(float size = 1, Vector3? color = null, float? floor = null)
    {
        Check(size);
        float pace = MathF.Sqrt(size);
        var tint = color ?? new(.5f, .45f, .38f);
        return new ImpactEffect
        {
            Particles =
            [
                new(new ParticleEffect
                {
                    Capacity = 36, Bursts = [new(0, 24), new(.12f, 12)], Lifetime = new(1.6f * pace, 3.4f * pace), Shape = ParticleShape.Sphere, ShapeSize = new(.35f * size),
                    Spread = 1.45f, Speed = new(.5f * size / pace, 2.6f * size / pace), Gravity = new(0, .12f, 0), Drag = 1.9f / pace, Size = new(.4f * size, .8f * size),
                    SizeCurve = new(.5f, 1.3f, 1.8f, 2.2f), Opacity = new(.1f, .6f, .3f, 0), StartColor = tint, EndColor = Vector3.Min(tint * 1.15f, Vector3.One),
                    Look = ParticleLook.Puff, Erosion = .8f, Translucency = .6f,
                    Collision = floor is { } height ? new ParticleCollision(Vector3.UnitY, height, 0, .2f) : null
                }, Lift: .15f * size)
            ]
        };
    }

    /// <summary>
    /// Fine motes that hang in the air of a box and glint in the light. Move the emitter with the camera to fill a whole
    /// level, or keep it in a room.
    /// </summary>
    /// <param name="halfSize">Half extents of the box in world units.</param>
    /// <param name="count">Motes in the air at once, 1 to 65,536.</param>
    public static ParticleEffect Motes(Vector3 halfSize, int count = 300) => Drift(halfSize, count) with
    {
        Gravity = new(0, -.004f, 0), Drag = .5f, Size = new(.008f, .022f), Speed = new(.01f, .07f), StartColor = new(.8f, .74f, .62f), EndColor = new(.8f, .74f, .62f),
        Look = ParticleLook.Lit
    };

    /// <summary>Ash that sinks through the air of a box. Follows the wind.</summary>
    /// <param name="halfSize">Half extents of the box in world units.</param>
    /// <param name="count">Flakes in the air at once, 1 to 65,536.</param>
    public static ParticleEffect Ash(Vector3 halfSize, int count = 300) => Drift(halfSize, count) with
    {
        Gravity = new(0, -.9f, 0), Drag = 2, Size = new(.015f, .045f), Speed = new(.05f, .35f), StartColor = new(.22f, .21f, .2f), EndColor = new(.3f, .29f, .28f),
        Look = ParticleLook.Lit
    };

    private static ParticleEffect Drift(Vector3 halfSize, int count) => new()
    {
        Capacity = count, Rate = count / 9f, Lifetime = new(6, 9), Shape = ParticleShape.Box, ShapeSize = halfSize, Spread = MathF.PI,
        Opacity = new(0, .9f, .9f, 0)
    };

    private static void Check(float size)
    {
        if (!(size is >= .01f and <= 100)) throw new ArgumentOutOfRangeException(nameof(size), "Expected a size from 0.01 to 100 units.");
    }
}
