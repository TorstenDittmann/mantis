using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>The recipes of the effects: how many sparks, how heavy the blood, how cold the breath.</summary>
internal static class Palette
{
    private static readonly Mesh Chip = Flake();
    private static readonly Mesh Sliver = new([.. Geometry.Cube.Vertices.Select(v => v with { Position = v.Position * new Vector3(.12f - .08f * (v.Position.Z + .5f), .10f, 1) })], Geometry.Cube.Indices) { Material = Chip.Material };
    /// <summary>A splinter of stone as large as a cube of one metre: a ball of twenty faces, pressed flat and pulled out of shape, with hard edges.</summary>
    private static Mesh Flake()
    {
        const float g = 1.618034f; Vector3[] at = [new(-1, g, 0), new(1, g, 0), new(-1, -g, 0), new(1, -g, 0), new(0, -1, g), new(0, 1, g), new(0, -1, -g), new(0, 1, -g), new(g, 0, -1), new(g, 0, 1), new(-g, 0, -1), new(-g, 0, 1)];
        int[] faces = [0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1];
        for (int i = 0; i < at.Length; i++) { float luck = MathF.Sin(i * 12.9898f + 4) * 43758.5453f; luck -= MathF.Floor(luck); at[i] = Vector3.Normalize(at[i]) * new Vector3(.62f, .30f, .46f) * (.62f + .62f * luck); }
        var corners = new Vertex[faces.Length]; for (int f = 0; f < faces.Length; f += 3) { Vector3 a = at[faces[f]], b = at[faces[f + 1]], c = at[faces[f + 2]], n = Vector3.Normalize(Vector3.Cross(b - a, c - a)); if (Vector3.Dot(n, a + b + c) < 0) { (b, c, n) = (c, b, -n); } (corners[f], corners[f + 1], corners[f + 2]) = (new(a, n, Vector4.One, default), new(b, n, Vector4.One, default), new(c, n, Vector4.One, default)); }
        return new(corners, [.. Enumerable.Range(0, faces.Length).Select(i => (uint)i)]) { Material = new PbrMaterial(Vector4.One, 0, .92f) };
    }
    private static readonly Vector3 Stone = new(.27f, .26f, .26f), Lime = new(.41f, .45f, .49f), Grit = new(.31f, .28f, .25f), Oak = new(.17f, .12f, .08f);
    public static readonly Vector3 White = new(.70f, .75f, .84f);
    private static ParticleCollision? On(float? floor, float bounce = .45f, float grip = .3f) => floor is { } y ? ParticleCollision.Floor(y + .008f, bounce, grip) : null;

    /// <summary>Steel on steel: streaks that burn out in the air, a few drops that bounce, a wisp of smoke.</summary>
    public static ImpactEffect Clash(float? floor, float force) => new()
    {
        Ribbons = new() { Count = (int)(16 + 10 * force), Spread = .95f, Speed = new(2.5f, 7 + 3 * force), Lifetime = new(.10f, .42f), Drag = 2.2f, Length = .042f, Width = .011f, HeadColor = new(15, 9.5f, 4.2f), TailColor = new(5, 1.3f, .2f) },
        Particles =
        [
            new(new() { Capacity = 26, Bursts = [new(0, 26)], Lifetime = new(.35f, 1.1f), Spread = 1.25f, Speed = new(1, 4.6f), Drag = .5f, Size = new(.010f, .020f), Opacity = new(1, 1, .8f, 0), StartColor = new(13, 6.5f, 2), EndColor = new(3, .5f, .05f), Stretch = .035f, Collision = On(floor) }),
            new(new() { Capacity = 5, Bursts = [new(.02f, 5)], Lifetime = new(.4f, .8f), Spread = 1, Speed = new(.2f, .7f), Gravity = new(0, .3f, 0), Drag = 2, Size = new(.12f, .22f), SizeCurve = new(.5f, 1.2f, 1.7f, 2), Opacity = new(0, .22f, .1f, 0), StartColor = new(.4f), EndColor = new(.4f), Look = ParticleLook.Puff, Erosion = .8f, Translucency = .7f }),
        ],
        Light = new(new Vector3(2.4f, 1.4f, .62f) * force, 4.5f, .16f, .15f),
    };

    /// <summary>An edge dragged over stone. It is said every few ticks.</summary>
    public static ImpactEffect Scrape(float? floor) => new()
    {
        Particles = [new(new() { Capacity = 9, Bursts = [new(0, 9)], Lifetime = new(.2f, .7f), Spread = .8f, Speed = new(1, 3.6f), Drag = .6f, Size = new(.008f, .016f), Opacity = new(1, 1, .8f, 0), StartColor = new(12, 5.5f, 1.6f), EndColor = new(3, .5f, .05f), Stretch = .035f, Collision = On(floor) })],
        Light = new(new Vector3(.8f, .42f, .16f), 2.5f, .10f, .1f),
    };

    /// <summary>The perfect answer: twice the sparks, a slow rain of gold, and a ring through the air.</summary>
    public static ImpactEffect Parry(float? floor) => new()
    {
        Ribbons = new() { Count = 46, Spread = 1.25f, Speed = new(4, 14), Lifetime = new(.16f, .62f), Drag = 2.4f, Length = .05f, Width = .014f, HeadColor = new(20, 13.5f, 6.5f), TailColor = new(7, 2.1f, .35f) },
        Particles =
        [
            new(new() { Capacity = 46, Bursts = [new(0, 46)], Lifetime = new(.5f, 1.7f), Spread = 1.5f, Speed = new(1.5f, 6), Gravity = new(0, -6, 0), Drag = 1.3f, Size = new(.010f, .024f), Opacity = new(1, 1, .9f, 0), StartColor = new(16, 9, 3), EndColor = new(4, .8f, .1f), Stretch = .03f, Collision = On(floor, .5f, .25f) }),
            new(new() { Capacity = 26, Bursts = [new(.05f, 26)], Lifetime = new(.8f, 2.1f), Shape = ParticleShape.Sphere, ShapeSize = new(.55f), Spread = MathF.PI, Speed = new(.1f, .5f), Gravity = new(0, .25f, 0), Drag = 1.5f, Size = new(.008f, .018f), Opacity = new(0, 1, .7f, 0), StartColor = new(8, 5, 2), EndColor = new(4, 1.4f, .3f) }),
        ],
        Distortion = new() { Radius = 1.9f, Duration = .30f, Width = .26f, Strength = .045f, Lift = 0 },
        Light = new(new Vector3(5, 3.3f, 1.6f), 8, .34f, .3f),
    };

    /// <summary>Dark, heavy and quickly gone: strands, drops and a breath of mist. The marks on the ground stay.</summary>
    public static ImpactEffect Blood(float? floor, float force) => new()
    {
        Ribbons = new() { Count = (int)(6 + 8 * force), Spread = .62f, Speed = new(1.6f, 4 + 1.6f * force), Lifetime = new(.22f, .55f), Drag = .8f, Length = .06f, Width = .022f + .008f * MathF.Min(force, 2.5f), HeadColor = new(.13f, .006f, .005f), TailColor = new(.07f, .003f, .003f), Look = ImpactLook.Smoke, Opacity = .95f },
        Particles =
        [
            new(new() { Capacity = 40, Bursts = [new(0, (int)(14 + 10 * MathF.Min(force, 2)))], Lifetime = new(.4f, .95f), Spread = .75f, Speed = new(1.2f, 5), Drag = .4f, Size = new(.010f, .034f), SizeCurve = new(1, .9f, .8f, .6f), Opacity = new(1, 1, 1, .6f), StartColor = new(.34f, .012f, .010f), EndColor = new(.16f, .006f, .005f), Look = ParticleLook.Lit, Stretch = .03f, Collision = floor is { } y ? new ParticleCollision(Vector3.UnitY, y, 0, 1, true) : null }),
            new(new() { Capacity = 9, Bursts = [new(0, 9)], Lifetime = new(.22f, .5f), Shape = ParticleShape.Sphere, ShapeSize = new(.06f), Spread = .8f, Speed = new(.6f, 2.2f), Gravity = new(0, -1.5f, 0), Drag = 3.5f, Size = new(.075f + .035f * MathF.Min(force, 2.5f), .165f + .077f * MathF.Min(force, 2.5f)), SizeCurve = new(.5f, 1.3f, 1.8f, 2.1f), Opacity = new(.7f, .5f, .22f, 0), StartColor = new(.48f, .018f, .014f), EndColor = new(.30f, .012f, .010f), Look = ParticleLook.Puff, Erosion = .85f, Billows = 2.4f, Translucency = .5f }),
        ],
    };

    /// <summary>The drops that fly off with it. They are strips as short as a drop, since those keep their color against the moon.</summary>
    public static ImpactEffect Drops(float force) => new()
    {
        Ribbons = new() { Count = (int)(26 + 20 * MathF.Min(force, 3)), Spread = .85f, Speed = new(.8f, 4.6f + 1.4f * force), Lifetime = new(.25f, .85f), Drag = .5f, Length = .011f, Width = .019f, HeadColor = new(.15f, .007f, .006f), TailColor = new(.09f, .004f, .004f), Look = ImpactLook.Smoke, Opacity = .97f },
    };

    /// <summary>Masonry that gives way. The lime between the stones goes up as a pale cloud, <paramref name="thick"/> or thinner.</summary>
    public static ImpactEffect Break(float? floor, float force, float thick = 1) => new()
    {
        Particles =
        [
            new(new() { Capacity = 26, Bursts = [new(0, 18), new(.10f, 8)], Lifetime = new(1.1f, 2.6f), Shape = ParticleShape.Sphere, ShapeSize = new(.28f * force), Spread = 1.3f, Speed = new(.5f * force, 2.6f * force), Gravity = new(0, -.1f, 0), Drag = 1.8f, Size = new(.4f * force, .85f * force), SizeCurve = new(.45f, 1.3f, 1.9f, 2.4f), Opacity = new(.18f * thick, .42f * thick, .18f * thick, 0), StartColor = Lime, EndColor = Lime * 1.1f, Look = ParticleLook.Puff, Erosion = .8f, Billows = 2.2f, Translucency = .45f, Collision = floor is { } y ? new ParticleCollision(Vector3.UnitY, y, 0, .2f) : null }, Lift: .15f),
            new(new() { Capacity = 70, Bursts = [new(0, 70)], Lifetime = new(.5f, 1.5f), Spread = 1.2f, Speed = new(1.5f, 5.5f), Drag = .5f, Size = new(.008f, .03f), Opacity = new(1, 1, 1, 0), StartColor = Stone, EndColor = Stone, Look = ParticleLook.Lit, Collision = On(floor, .25f, .5f) }),
        ],
        Debris = new(Chip) { Count = (int)(14 + 14 * force), Size = new(.02f, .09f * MathF.Sqrt(force)), Speed = new(1.6f, 4.5f + force), Spread = 1, Floor = floor, Lifetime = new(3.5f, 6), Colors = [new(.20f, .195f, .19f, 1), new(.32f, .31f, .30f, 1)] },
    };

    /// <summary>
    /// A blow or a stone that lands on masonry. The dust runs along the floor, no higher than a knee, so that the next blow can be seen coming.
    /// <paramref name="thick"/> thins it out where a lot comes down at once.
    /// </summary>
    public static ImpactEffect Rubble(float? floor, float force, float thick)
    {
        float wide = MathF.Sqrt(force);
        return new()
        {
            Particles =
            [
                new(new() { Capacity = 18, Bursts = [new(0, 18)], Lifetime = new(.6f, 1.35f), Shape = ParticleShape.Disc, ShapeSize = new(.5f * wide), Spread = 1.52f, Speed = new(1.4f * wide, 4.2f * wide), Gravity = new(0, -.5f, 0), Drag = 3.4f, Size = new(.34f * wide, .62f * wide), SizeCurve = new(.5f, 1.2f, 1.6f, 1.8f), Opacity = new(.20f * thick, .46f * thick, .20f * thick, 0), StartColor = Grit, EndColor = Grit * 1.1f, Look = ParticleLook.Puff, Erosion = .85f, Billows = 2.2f, Translucency = .35f, Collision = floor is { } y ? new ParticleCollision(Vector3.UnitY, y, 0, .1f) : null }, Lift: .06f),
                new(new() { Capacity = 46, Bursts = [new(0, (int)(14 + 32 * thick))], Lifetime = new(.5f, 1.3f), Spread = 1.2f, Speed = new(1.5f, 5), Drag = .5f, Size = new(.008f, .03f), Opacity = new(1, 1, 1, 0), StartColor = Stone, EndColor = Stone, Look = ParticleLook.Lit, Collision = On(floor, .25f, .5f) }),
            ],
            Debris = new(Chip) { Count = (int)((8 + 14 * force) * thick) + 3, Size = new(.02f, .09f * wide), Speed = new(1.6f, 4.5f + force), Spread = 1, Floor = floor, Lifetime = new(3.5f, 6), Colors = [new(.20f, .195f, .19f, 1), new(.32f, .31f, .30f, 1)] },
        };
    }

    /// <summary>Old oak that splinters: a breath of dust, crumbs, and slivers that spin away.</summary>
    public static ImpactEffect Splinter(float? floor, float force) => new()
    {
        Particles =
        [
            new(new() { Capacity = 16, Bursts = [new(0, 16)], Lifetime = new(.9f, 2.4f), Shape = ParticleShape.Sphere, ShapeSize = new(.35f * force), Spread = 1.3f, Speed = new(.4f, 1.9f), Gravity = new(0, -.08f, 0), Drag = 2, Size = new(.25f, .5f), SizeCurve = new(.45f, 1.3f, 1.9f, 2.3f), Opacity = new(.12f, .26f, .12f, 0), StartColor = Oak * 1.4f, EndColor = Oak * 1.6f, Look = ParticleLook.Lit }),
            new(new() { Capacity = 60, Bursts = [new(0, 60)], Lifetime = new(.5f, 1.4f), Spread = 1.2f, Speed = new(1.2f, 4.5f), Drag = .8f, Size = new(.006f, .018f), Opacity = new(1, 1, 1, 0), StartColor = Oak, EndColor = Oak, Look = ParticleLook.Lit, Collision = On(floor, .2f, .5f) }),
        ],
        Debris = new(Sliver) { Count = (int)(12 + 16 * force), Size = new(.05f, .24f), Speed = new(1.2f, 4.2f), Spread = 1, Floor = floor, Lifetime = new(4, 7), Colors = [new(.10f, .062f, .036f, 1), new(.26f, .17f, .10f, 1)] },
    };

    /// <summary>What a boot or a body raises from old stone.</summary>
    public static ImpactEffect Dust(float floor, float force) => new()
    {
        Particles =
        [
            new(new() { Capacity = 14, Bursts = [new(0, 14)], Lifetime = new(.8f, 1.9f), Shape = ParticleShape.Disc, ShapeSize = new(.3f * force), Spread = 1.5f, Speed = new(.5f * force, 1.7f * force), Gravity = new(0, .05f, 0), Drag = 2.6f, Size = new(.22f * force, .42f * force), SizeCurve = new(.5f, 1.3f, 1.8f, 2.2f), Opacity = new(.1f, .30f, .13f, 0), StartColor = Stone * 1.1f, EndColor = Stone * 1.2f, Look = ParticleLook.Puff, Erosion = .85f, Translucency = .6f, Collision = new ParticleCollision(Vector3.UnitY, floor, 0, .1f) }),
        ],
    };

    /// <summary>A body that drops into snow: powder that hangs and grains that fall back.</summary>
    public static ImpactEffect Snow(float floor, float force) => new()
    {
        Particles =
        [
            new(new() { Capacity = 16, Bursts = [new(0, 16)], Lifetime = new(.7f, 1.8f), Shape = ParticleShape.Disc, ShapeSize = new(.28f * force), Spread = 1.35f, Speed = new(.7f * force, 2.1f * force), Gravity = new(0, -.7f, 0), Drag = 2.4f, Size = new(.22f * force, .46f * force), SizeCurve = new(.5f, 1.25f, 1.7f, 2), Opacity = new(.35f, .5f, .2f, 0), StartColor = White, EndColor = White, Look = ParticleLook.Puff, Erosion = .8f, Translucency = .8f, Collision = new ParticleCollision(Vector3.UnitY, floor, 0, .1f) }),
            Grains(floor, (int)(46 * MathF.Min(force, 2)), 3 * MathF.Sqrt(force), 1.1f),
        ],
    };

    /// <summary>What a running boot throws up behind it.</summary>
    public static ImpactEffect Kick(float floor, float force) => new()
    {
        Particles =
        [
            Grains(floor, 14, 1.5f + .6f * force, .7f),
            new(new() { Capacity = 3, Bursts = [new(0, 3)], Lifetime = new(.4f, .9f), Spread = .7f, Speed = new(.4f, 1), Gravity = new(0, -.4f, 0), Drag = 2.5f, Size = new(.12f, .22f), SizeCurve = new(.5f, 1.2f, 1.6f, 1.9f), Opacity = new(.2f, .3f, .12f, 0), StartColor = White, EndColor = White, Look = ParticleLook.Puff, Erosion = .8f, Translucency = .8f }),
        ],
    };
    private static ImpactParticles Grains(float floor, int count, float speed, float spread) => new(new() { Capacity = count, Bursts = [new(0, count)], Lifetime = new(.5f, 1.1f), Shape = ParticleShape.Disc, ShapeSize = new(.10f), Spread = spread, Speed = new(speed * .3f, speed), Drag = .9f, Size = new(.008f, .026f), Opacity = new(1, 1, .9f, 0), StartColor = White, EndColor = White, Look = ParticleLook.Lit, Collision = new ParticleCollision(Vector3.UnitY, floor, 0, 1, true) });

    /// <summary>A vampire that is no more: the shape goes up in embers and comes down as ash.</summary>
    public static readonly ImpactEffect Ash = new()
    {
        Particles =
        [
            new(new() { Capacity = 80, Rate = 85, Duration = .9f, Lifetime = new(.35f, .85f), Shape = ParticleShape.Box, ShapeSize = new(.24f, .75f, .2f), Spread = .5f, Speed = new(.3f, 1), Gravity = new(0, 2, 0), Drag = 1.2f, Size = new(.11f, .27f), SizeCurve = new(.6f, 1, .7f, .25f), Stretch = .12f, Opacity = new(0, .7f, .55f, 0), StartColor = new(.05f), EndColor = new(.05f), Look = ParticleLook.Puff, Heat = new(.95f, .8f, .5f, .1f), HeatColor = new(3.4f), Erosion = .8f, Billows = 2 }, Align: false),
            new(new() { Capacity = 260, Rate = 170, Duration = 1.3f, Lifetime = new(1, 3.4f), Shape = ParticleShape.Box, ShapeSize = new(.24f, .85f, .2f), Spread = 1.2f, Speed = new(.2f, 1.5f), Gravity = new(0, .75f, 0), Drag = 1.1f, Size = new(.010f, .030f), Opacity = new(1, 1, .8f, 0), StartColor = new(9, 2.4f, .30f), EndColor = new(1.6f, .16f, .02f), Stretch = .02f }, Align: false),
            new(new() { Capacity = 220, Rate = 150, Duration = 1.4f, Lifetime = new(2, 5), Shape = ParticleShape.Box, ShapeSize = new(.28f, .85f, .24f), Spread = 1.4f, Speed = new(.2f, .9f), Gravity = new(0, -.42f, 0), Drag = 1.6f, Size = new(.012f, .040f), Opacity = new(0, 1, .9f, 0), StartColor = new(.055f), EndColor = new(.16f), Look = ParticleLook.Lit }, Delay: .25f, Align: false),
            new(new() { Capacity = 26, Rate = 16, Duration = 1.4f, Lifetime = new(1.6f, 3.2f), Shape = ParticleShape.Box, ShapeSize = new(.22f, .6f, .2f), Spread = .6f, Speed = new(.3f, .9f), Gravity = new(0, .5f, 0), Drag = 1.1f, Size = new(.4f, .7f), SizeCurve = new(.5f, 1.3f, 2, 2.6f), Opacity = new(0, .42f, .22f, 0), StartColor = new(.045f), EndColor = new(.10f), Look = ParticleLook.Puff, Erosion = .8f, Translucency = .3f }, Delay: .2f, Align: false),
        ],
        Light = new(new Vector3(5, 1.7f, .4f), 8, 1.5f, .1f),
    };

    /// <summary>Skin in daylight. Say it every few ticks while it burns.</summary>
    public static ImpactEffect Burn(float force) => new()
    {
        Particles =
        [
            new(new() { Capacity = 6, Bursts = [new(0, 6)], Lifetime = new(.35f, .8f), Shape = ParticleShape.Sphere, ShapeSize = new(.14f), Spread = .7f, Speed = new(.3f, 1.1f), Gravity = new(0, 2.2f, 0), Drag = 1.2f, Size = new(.16f * force, .3f * force), SizeCurve = new(.6f, 1, .7f, .3f), Opacity = new(0, .8f, .55f, 0), StartColor = new(.05f), EndColor = new(.06f), Look = ParticleLook.Puff, Heat = new(1, .85f, .5f, .1f), HeatColor = new(4.6f), Erosion = .8f }, Align: false),
            new(new() { Capacity = 16, Bursts = [new(0, 16)], Lifetime = new(.7f, 1.9f), Shape = ParticleShape.Sphere, ShapeSize = new(.16f), Spread = .9f, Speed = new(.5f, 1.9f), Gravity = new(0, 1, 0), Drag = 1, Size = new(.008f, .022f), Opacity = new(1, 1, .8f, 0), StartColor = new(10, 3, .4f), EndColor = new(2, .2f, .02f), Stretch = .02f }, Align: false),
            new(new() { Capacity = 4, Bursts = [new(.08f, 4)], Lifetime = new(1, 2.2f), Shape = ParticleShape.Sphere, ShapeSize = new(.12f), Spread = .5f, Speed = new(.5f, 1.2f), Gravity = new(0, .7f, 0), Drag = 1, Size = new(.24f, .4f), SizeCurve = new(.5f, 1.4f, 2.2f, 3), Opacity = new(0, .34f, .18f, 0), StartColor = new(.06f), EndColor = new(.15f), Look = ParticleLook.Puff, Erosion = .8f }, Align: false),
        ],
        Light = new(new Vector3(6, 2.2f, .5f) * force, 5, .35f, .1f),
    };

    /// <summary>Blood that leaves a body against its will and drifts to whoever calls it.</summary>
    public static readonly ImpactEffect Drink = new()
    {
        Particles =
        [
            new(new() { Capacity = 40, Rate = 60, Duration = .6f, Lifetime = new(.6f, 1.1f), Shape = ParticleShape.Sphere, ShapeSize = new(.10f), Spread = .22f, Speed = new(1.4f, 2.6f), Gravity = new(0, .4f, 0), Drag = .8f, Size = new(.010f, .028f), Opacity = new(0, 1, .9f, 0), StartColor = new(.9f, .03f, .025f), EndColor = new(.3f, .008f, .008f), Stretch = .05f }),
            new(new() { Capacity = 14, Rate = 20, Duration = .6f, Lifetime = new(.5f, 1), Shape = ParticleShape.Sphere, ShapeSize = new(.08f), Spread = .25f, Speed = new(1.2f, 2.2f), Gravity = new(0, .3f, 0), Drag = .9f, Size = new(.12f, .2f), SizeCurve = new(.5f, 1.2f, 1.6f, 1.2f), Opacity = new(0, .45f, .25f, 0), StartColor = new(.16f, .006f, .006f), EndColor = new(.10f, .004f, .004f), Look = ParticleLook.Puff, Erosion = .85f }),
        ],
    };

    /// <summary>The black breath a body leaves when it turns into bats.</summary>
    public static readonly ImpactEffect Smoke = new()
    {
        Particles = [new(new() { Capacity = 26, Bursts = [new(0, 26)], Lifetime = new(.6f, 1.6f), Shape = ParticleShape.Sphere, ShapeSize = new(.35f), Spread = MathF.PI, Speed = new(.4f, 2.4f), Gravity = new(0, .4f, 0), Drag = 2.2f, Size = new(.35f, .75f), SizeCurve = new(.7f, 1.4f, 1.8f, 2.1f), Opacity = new(.85f, .65f, .3f, 0), StartColor = new(.012f), EndColor = new(.03f, .025f, .03f), Look = ParticleLook.Puff, Erosion = .85f, Billows = 2.6f, Translucency = .1f }, Align: false)],
    };

    /// <summary>A sound so loud that one sees it.</summary>
    public static ImpactEffect Shake(float reach) => new() { Distortion = new() { Radius = reach, Duration = .55f, Width = .16f, Strength = .035f, Lift = 0 } };

    /// <summary>Loose snow that a gust drives along the ground.</summary>
    public static readonly ParticleEffect Veil = new()
    {
        Capacity = 7, Rate = 12, Duration = .55f, Lifetime = new(.9f, 2), Shape = ParticleShape.Box, ShapeSize = new(.7f, .06f, .7f), Spread = .10f, Gravity = new(0, -.05f, 0), Drag = 1.2f,
        Size = new(.35f, .8f), SizeCurve = new(.5f, 1.4f, 2.2f, 2.8f), Opacity = new(0, .17f, .10f, 0), Look = ParticleLook.Puff, Erosion = .8f, Billows = 2.2f, Translucency = .9f, Stretch = .12f,
    };

    /// <summary>One breath out.</summary>
    public static readonly ParticleEffect Breath = new()
    {
        Capacity = 14, Rate = 20, Duration = .65f, Lifetime = new(.9f, 1.8f), Shape = ParticleShape.Sphere, ShapeSize = new(.02f), Spread = .22f, Speed = new(.5f, 1), Gravity = new(0, .16f, 0), Drag = 2.1f,
        Size = new(.07f, .12f), SizeCurve = new(.5f, 1.5f, 2.6f, 3.6f), Opacity = new(0, .20f, .09f, 0), StartColor = new(.80f, .86f, .96f), EndColor = new(.80f, .86f, .96f), Look = ParticleLook.Puff, Erosion = .75f, Billows = 1.6f, Translucency = .9f,
    };
}
