using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Draws the yard at sunset. Every flame, puff and spark comes from <see cref="EffectLibrary"/>.</summary>
internal sealed class View
{
    private const float Burn = .25f;
    // The eye opens up at sunset, so flames need less light than at noon.
    private const float Glow = .14f;
    private static readonly Vector3 Wind = new(.55f, 0, -.15f);
    private static readonly VisualEffect Campfire = EffectLibrary.Fire(.8f, shadows: true).Brighten(Glow), KilnSmoke = EffectLibrary.Smoke(.55f, .6f);
    // The wreck burns with thick black smoke above its flames.
    private static readonly VisualEffect Wreck = EffectLibrary.Fire(1.7f, shadows: true).Brighten(Glow), Oil = EffectLibrary.Smoke(1.3f, .07f);
    private static readonly VisualEffect SmallFire = EffectLibrary.Fire(.6f).Brighten(Glow);
    private static readonly ImpactEffect Sparks = EffectLibrary.Sparks(.35f, floor: 0).Brighten(Glow);
    private static readonly ImpactEffect Blast = EffectLibrary.Explosion(2.6f, floor: 0).Brighten(Glow);
    private static readonly ImpactEffect Dust = EffectLibrary.Dust(.7f, new(.46f, .4f, .33f), floor: 0);
    private static readonly ParticleEffect Ash = EffectLibrary.Ash(new(6, 2.5f, 5), 260);

    private readonly DaySky _sky = new(new DaySkySettings { Latitude = 48, DayOfYear = 172, North = -.9f });
    private readonly Mesh _paint = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, 0, .88f) };
    private readonly Mesh[] _pieces = [.. Store.Design.Pieces.Select((p, i) => Geometry.Hull(p.Hull,
        new PbrMaterial(i >= Store.FirstTimber ? new(.2f, .12f, .07f, 1) : new(.52f, .47f, .4f, 1), 0, .9f)))];
    private readonly ImpactEffects _impacts = new() { Wind = Wind };
    private readonly Instance[] _yard = Yard();

    // Lasting effects. Those of the wreck exist once the store has blown up.
    private readonly VisualEmitter _camp = Start(Campfire, 1, ProjectGame.Camp + new Vector3(0, .1f, 0), -20);
    private readonly VisualEmitter _kiln = Start(KilnSmoke, 2, ProjectGame.Kiln + new Vector3(0, 2.7f, 0), -20);
    private VisualEmitter[] _wreck = [];
    private ParticleEmitter? _ash;
    private ImpactEvent? _burning;

    private static VisualEmitter Start(VisualEffect effect, uint seed, Vector3 at, float seconds) => new(effect, seed, at, seconds) { Wind = Wind };

    public Scene Draw(ProjectGame game, float blend, float aspect)
    {
        float seconds = game.Seconds(blend);
        var sky = _sky.At(19.95 + seconds / 900, new SkyWeather(.1f, .3f));
        float drift = seconds * .02f;
        var camera = new CameraPose(new(-1.2f + 1.6f * Sin(drift), 2.1f, 9.4f), new(.4f, 1.55f, -1.5f), 46 * PI / 180);
        var scene = new Scene
        {
            ViewProjection = camera.ViewProjection(aspect, .1f, 120),
            Lighting = new(Lighting.DirectionalShadow(Vector3.Zero, sky.LightDirection, 30), new(camera.Eye, seconds), new(sky.LightDirection, 1), default, default),
            SunShadows = new SunShadows { Distance = 40, Softness = .04f },
            Bloom = new Bloom(Threshold: 1.2f, Intensity: .35f),
        };
        sky.Apply(scene, stops: -.9f);
        scene.Batches.Add(new(_paint, _yard));
        for (int p = 0; p < _pieces.Length; p++)
        {
            if (game.Structure.State(p) == StructurePieceState.Removed) continue;
            var pose = game.Piece(p, blend);
            float tone = .8f + .2f * (p * 7 % 11) / 10;
            // The blast blackens what it throws.
            if (game.Blast is not null) tone *= .55f;
            scene.Batches.Add(new(_pieces[p], [new(CreateFromQuaternion(pose.Rotation) * CreateTranslation(pose.Position), new(tone, tone, tone, 1))]));
        }
        DrawTrail(scene, game);

        foreach (var spark in game.Sparks) _impacts.Record(spark, Sparks);
        foreach (var landing in game.Landings) _impacts.Record(landing, Dust);
        if (game.Blast is { } blast) _impacts.Record(blast, Blast);
        _impacts.Advance(seconds);
        if (_burning != game.Blast)
        {
            _burning = game.Blast;
            _wreck = _burning is { } fire ? Ignite(fire) : [];
            _ash = _burning is { } start ? new(Ash, 9, Store.Center + new Vector3(0, 3.5f, 0), start.Time + .6f) { Wind = Wind } : null;
        }

        var lights = new List<LocalLight>(_impacts.Lights());
        foreach (var effect in (VisualEmitter[])[_kiln, _camp, .. _wreck])
        {
            effect.Advance(seconds);
            effect.Draw(scene);
            if (effect.Light() is { } light) lights.Add(light);
        }
        _ash?.Advance(Max(seconds, _ash.Start));
        _ash?.Draw(scene);
        // Smoke far away draws before smoke near by, and heat haze before both.
        scene.SortTransparent(camera.Eye);
        _impacts.Draw(scene);
        scene.LocalLights = [.. lights];
        return scene;
    }

    private static VisualEmitter[] Ignite(ImpactEvent blast) =>
    [
        Start(Oil, 3, Store.Center + new Vector3(0, .9f, -.3f), blast.Time + Burn + .5f),
        Start(Wreck, 4, Store.Center + new Vector3(0, .05f, 0), blast.Time + Burn),
        Start(SmallFire, 5, Store.Center + new Vector3(-2.3f, 0, 1.6f), blast.Time + Burn + .4f),
        Start(SmallFire, 6, Store.Center + new Vector3(2.1f, 0, 1.9f), blast.Time + Burn + .7f),
    ];

    // The powder that has not burned yet. A black streak stays where it has.
    private void DrawTrail(Scene scene, ProjectGame game)
    {
        const int Grains = 90;
        float length = ProjectGame.Trail.Zip(ProjectGame.Trail.Skip(1), Vector3.Distance).Sum();
        var grains = new Instance[Grains];
        for (int i = 0; i < Grains; i++)
        {
            float along = length * i / (Grains - 1);
            bool burnt = along < game.Burnt;
            float shade = burnt ? .015f : .07f, size = (burnt ? .2f : .13f) * (.8f + .4f * (i * 13 % 7) / 6);
            grains[i] = new(CreateScale(size, .015f, size) * CreateRotationY(i * 1.7f) * CreateTranslation(ProjectGame.Along(along)), new(shade, shade, shade, 1));
        }
        scene.Batches.Add(new(_paint, grains));
    }

    private static Instance[] Yard()
    {
        var items = new List<Instance>();
        void Box(Vector3 center, Vector3 size, Vector3 color, float turn = 0) =>
            items.Add(new(CreateScale(size) * CreateRotationY(turn) * CreateTranslation(center), new(color, 1)));
        Box(new(0, -.5f, -20), new(120, 1, 80), new(.23f, .2f, .15f));
        // Logs and stones of the campfire.
        for (int i = 0; i < 7; i++)
        {
            float a = i * Tau / 7;
            Box(ProjectGame.Camp + new Vector3(Cos(a) * .62f, .08f, Sin(a) * .62f), new(.26f, .2f, .22f), new(.2f, .19f, .18f), a);
        }
        for (int i = 0; i < 3; i++) Box(ProjectGame.Camp + new Vector3(0, .08f + .05f * i, 0), new(.85f, .11f, .11f), new(.09f, .05f, .03f), i * 1.05f);
        // The kiln and its chimney.
        Box(ProjectGame.Kiln + new Vector3(0, .7f, 0), new(1.9f, 1.4f, 1.6f), new(.36f, .16f, .1f));
        Box(ProjectGame.Kiln + new Vector3(0, 1.6f, 0), new(1.2f, .5f, 1.1f), new(.32f, .14f, .09f));
        Box(ProjectGame.Kiln + new Vector3(0, 2.25f, 0), new(.6f, .9f, .6f), new(.27f, .12f, .08f));
        // A dry-stone wall behind the yard, open toward the sunset.
        for (int i = 0; i < 16; i++)
            Box(new(-9.5f + i * 1.25f, .42f, -8.5f), new(1.2f, .8f + .12f * (i * 5 % 4), .45f), new Vector3(.3f, .28f, .25f) * (.85f + .06f * (i * 3 % 5)), .03f * (i % 3 - 1));
        for (int i = 0; i < 5; i++)
            Box(new(-6.6f + .62f * (i % 3), .22f + (i / 3) * .42f, 3.1f + .3f * (i / 3)), new(.56f, .42f, .5f), new Vector3(.3f, .19f, .1f) * (.9f + .05f * i), .1f * i);
        return [.. items];
    }
}
