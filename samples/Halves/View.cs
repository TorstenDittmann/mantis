using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Draws the garden, the solids with their cut faces, the sword and its trail.</summary>
internal sealed class View
{
    private static readonly DaySky Sky = new(new() { Latitude = 40, DayOfYear = 140, North = 2.5f });
    private static readonly DaySky.Frame Evening = Sky.At(15.4, new SkyWeather(Clouds: .08f, Haze: .25f));
    private static readonly ImpactEffect StoneDust = EffectLibrary.Dust(.55f, new(.66f, .63f, .58f), floor: 0), StoneCrash = EffectLibrary.Dust(1.1f, new(.62f, .59f, .54f), floor: 0);

    private readonly Looks _looks = new();
    private readonly Mesh _stone = Looks.Paving();
    private readonly Mesh _land = Land(), _cypress = Cypress(56, 54), _farCypress = Cypress(20, 20),
        _bush = Shells.Crown(y => .95f * Sqrt(Max(0, 1 - y * y)), .95f, 9, 36, 18).As(new(Vector4.One, 0, .9f));
    private const float BladeLength = 1.04f;
    private readonly Mesh _steel = Blade(),
        _grip = Solid.Cylinder(.018f, .24f, 16).With(new(new(.05f, .03f, .03f, 1), 0, .7f)), _guard = Solid.Cylinder(.05f, .012f, 24).With(new(new(.6f, .38f, .12f, 1), .9f, .3f));
    private readonly Instance[] _paving = Paving(), _trees = Trees(), _wood = Wood(), _bushes = Bushes();
    private readonly ImpactEffects _impacts = new();
    private readonly Dictionary<string, ImpactEffect> _juice = [];
    private readonly Interface _interface = new();
    private BreakableMeshes _meshes = new();
    private int _run = -1, _known, _seen;

    public View()
    {
        foreach (var (name, color) in new (string, Vector3)[]
        {
            ("melon", new(.75f, .06f, .04f)), ("orange", new(1, .42f, .03f)), ("lemon", new(1, .85f, .25f)), ("apple", new(.9f, .82f, .5f)), ("kiwi", new(.35f, .6f, .08f)), ("dragonfruit", new(.95f, .7f, .78f))
        }) _juice[name] = Juice(color);
    }

    private static ImpactEffect Juice(Vector3 color) => new()
    {
        Particles =
        [
            new(new ParticleEffect
            {
                Capacity = 60, Bursts = [new(0, 60)], Lifetime = new(.35f, .95f), Shape = ParticleShape.Sphere, ShapeSize = new(.16f), Spread = PI, Speed = new(.8f, 4.6f),
                Gravity = new(0, -8, 0), Drag = 1.2f, Size = new(.014f, .05f), Opacity = new(1, 1, .9f, 0), StartColor = color, EndColor = color * .8f, Look = ParticleLook.Lit, Stretch = .02f
            }, Align: false),
            new(new ParticleEffect
            {
                Capacity = 12, Bursts = [new(0, 12)], Lifetime = new(.25f, .55f), Shape = ParticleShape.Sphere, ShapeSize = new(.14f), Spread = PI, Speed = new(.3f, 1.4f),
                Gravity = new(0, -1.5f, 0), Drag = 3, Size = new(.18f, .42f), Opacity = new(.2f, .16f, .07f, 0), StartColor = Vector3.Lerp(color, Vector3.One, .25f), EndColor = color, Look = ParticleLook.Lit, SoftDistance = .2f
            }, Align: false)
        ]
    };

    public Scene Draw(ProjectGame game, float blend, float aspect)
    {
        float seconds = (float)(game.Clock.TimeAt(blend) / 60);
        var camera = game.Camera(blend, aspect);
        var scene = new Scene
        {
            ViewProjection = camera.ViewProjection(aspect, .1f, 260),
            Lighting = new(Lighting.DirectionalShadow(camera.Target, Evening.LightDirection, 30), new(camera.Eye, seconds), new(Evening.LightDirection, 1), default, default),
            SunShadows = new SunShadows { Distance = 46, Softness = .03f },
            Atmosphere = new Atmosphere { Density = .009f },
            AmbientOcclusion = new AmbientOcclusion(.45f, 1.1f),
            Bloom = new Bloom(Threshold: 1.4f, Intensity: .22f),
            Grading = new ColorGrading(Temperature: .1f, Contrast: 1.06f, Saturation: 1.08f)
        };
        Evening.Apply(scene, stops: .1f);
        scene.Batches.Add(new(_land, [new(Identity, Vector4.One)]) { StaticTransforms = true });
        scene.Batches.Add(new(_stone, _paving) { StaticTransforms = true });
        scene.Batches.Add(new(_cypress, _trees) { StaticTransforms = true });
        scene.Batches.Add(new(_farCypress, _wood) { StaticTransforms = true });
        scene.Batches.Add(new(_bush, _bushes) { StaticTransforms = true });

        if (_run != game.Run)
        {
            (_run, _known, _seen, _meshes) = (game.Run, Yard.StatueX.Length + Yard.PillarX.Length, 0, new());
            _impacts.Clear();
            _looks.Stones(_meshes);
        }
        for (; _known < game.Targets.Count; _known++) _looks.Fruit(_meshes, game.Targets[_known].Source, game.Targets[_known].Name);
        _meshes.Draw(scene, game.Solids, piece => game.PoseOf(piece, blend));

        for (; _seen < game.Slashes.Count; _seen++)
        {
            var slash = game.Slashes[_seen];
            var effect = slash.Fruit ? _juice[game.Targets.First(t => t.Source == slash.Source).Name] : slash.Broke ? StoneCrash : StoneDust;
            var up = slash.Normal.Y < 0 ? -slash.Normal : slash.Normal;
            _impacts.Record(new((ulong)_seen + 1, (float)(slash.Time / 60), slash.Point, up, default, (uint)(slash.Tick * 31 + _seen)), effect);
        }
        _impacts.Advance(seconds);
        _impacts.Draw(scene);
        if (game.Now == Phase.Play) Sword(scene, game, camera, blend);
        scene.SortTransparent(camera.Eye);
        _interface.Draw(scene, game, camera, aspect, blend);
        return scene;
    }

    // A central ridge and two differently ground bevels catch separate bands of light.
    private static Mesh Blade()
    {
        List<Vertex> vertices = [];
        List<uint> indices = [];
        ReadOnlySpan<Vector2> section = [new(-.012f, 0), new(-.009f, .0015f), new(0, .003f), new(.009f, .0015f), new(.012f, 0)];
        ReadOnlySpan<Vector2> taper = [new(0, 1), new(.73f, .84f), new(.91f, .68f), new(1, .01f)];
        static Vector3 Point(Vector2 edge, Vector2 cut) => new(edge.X * cut.Y, BladeLength * cut.X, edge.Y * cut.Y);
        for (int s = 0; s + 1 < section.Length; s++)
            for (int r = 0; r + 1 < taper.Length; r++)
            {
                var a = Point(section[s], taper[r]);
                var b = Point(section[s + 1], taper[r]);
                var c = Point(section[s], taper[r + 1]);
                var d = Point(section[s + 1], taper[r + 1]);
                var normal = Vector3.Normalize(Vector3.Cross(b - a, c - a));
                var tone = s is 0 or 3 ? Vector4.One : new Vector4(.48f, .59f, .73f, 1);
                uint i = (uint)vertices.Count;
                vertices.AddRange([new(a, normal, tone, default), new(b, normal, tone, default), new(c, normal, tone, default), new(d, normal, tone, default)]);
                indices.AddRange([i, i + 1, i + 2, i + 1, i + 3, i + 2]);
            }
        return new([.. vertices], [.. indices]) { Material = new(Vector4.One, .82f, .28f) };
    }

    /// <summary>The sword reaches from the lower right to the place it aims at. Its tip leaves a bright trail.</summary>
    private void Sword(Scene scene, ProjectGame game, CameraPose camera, float blend)
    {
        var ahead = Vector3.Normalize(camera.Target - camera.Eye);
        var right = Vector3.Transform(Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY)), Quaternion.CreateFromAxisAngle(ahead, camera.Roll));
        var up = Vector3.Cross(right, ahead);
        var aim = game.AimAt(blend);
        Vector3 At(Vector2 p, float depth) => camera.Eye + (ahead + right * p.X + up * p.Y) * depth;
        float half = Tan(camera.FieldOfView / 2);
        // The wrist moves within arm's reach. Intersect the aim ray with a sphere
        // about the hilt so the point tracks the cursor without stretching the blade.
        var hilt = At(new(.44f + .3f * aim.X, -half - .12f + .08f * aim.Y), Min(.66f, .48f / half));
        var ray = Vector3.Normalize(At(aim, 1) - camera.Eye);
        var wrist = hilt - camera.Eye;
        var across = wrist - ray * Vector3.Dot(wrist, ray);
        var along = (ray * Sqrt(BladeLength * BladeLength - across.LengthSquared()) - across) / BladeLength;
        var acrossView = Vector3.Cross(along, camera.Eye - hilt);
        var side = acrossView.LengthSquared() > 1e-8f ? Vector3.Normalize(acrossView) : right;
        var flat = Vector3.Cross(side, along);
        var place = new Matrix4x4(side.X, side.Y, side.Z, 0, along.X, along.Y, along.Z, 0, flat.X, flat.Y, flat.Z, 0, hilt.X, hilt.Y, hilt.Z, 1);
        scene.Batches.Add(new(_steel, [new(place, Vector4.One)]) { Passes = RenderPass.Color });
        scene.Batches.Add(new(_guard, [new(place, Vector4.One)]) { Passes = RenderPass.Color });
        scene.Batches.Add(new(_grip, [new(CreateTranslation(0, -.126f, 0) * place, Vector4.One)]) { Passes = RenderPass.Color });

        var trail = game.Trail;
        if (trail.Count < 2) return;
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int i = 0; i < trail.Count; i++)
        {
            var before = trail[Math.Max(0, i - 1)].Aim;
            var after = trail[Math.Min(trail.Count - 1, i + 1)].Aim;
            var way = after - before;
            float length = way.Length(), fresh = Math.Clamp(1 - (game.Tick - trail[i].Tick + blend) * .1f, 0, 1);
            var width = length < 1e-5f ? Vector2.Zero : new Vector2(-way.Y, way.X) / length * (.0065f * fresh);
            var tip = i == trail.Count - 1 && game.Swinging ? aim : trail[i].Aim;
            for (int s = -1; s <= 1; s += 2) vertices.Add(new(At(tip + width * s, 1.9f), -ahead, new(.36f + .64f * fresh, .67f + .33f * fresh, 1, 1), default));
            if (i == 0) continue;
            uint n = (uint)i * 2;
            indices.AddRange([n - 2, n - 1, n, n, n - 1, n + 1, n - 2, n, n - 1, n, n + 1, n - 1]);
        }
        scene.Batches.Add(new(new([.. vertices], [.. indices]) { Material = new(Vector4.One, 0, 1, Emissive: new(2.4f, 2.6f, 3)) }, [new(Identity, Vector4.One)]) { Passes = RenderPass.Color });
    }

    private static Mesh Cypress(int sides, int rows) => Shells.Crown(y => .95f * Pow(Max(0, 1 - y), .55f) * Min(1, .35f + y * 4), 7.5f, 5, sides, rows).As(new(Vector4.One, 0, .9f));

    private static float Height(float x, float z)
    {
        float away = Sqrt(x * x * 1.1f + (z + 12) * (z + 12)), hill = Easing.Smooth(Math.Clamp((away - 34) / 90, 0, 1));
        return -.03f + hill * (13 + 16 * SeededNoise.Fractal(new Vector2(x, z) * .022f, 4, 61));
    }

    // Grass around the garden and hills behind it.
    private static Mesh Land()
    {
        const int cells = 150;
        const float reach = 150;
        var vertices = new Vertex[(cells + 1) * (cells + 1)];
        var indices = new List<uint>();
        for (int j = 0; j <= cells; j++)
            for (int i = 0; i <= cells; i++)
            {
                // Finer in the middle, where the camera stands.
                float u = 2f * i / cells - 1, v = 2f * j / cells - 1, x = reach * u * (.25f + .75f * u * u), z = reach * v * (.25f + .75f * v * v) - 12, y = Height(x, z);
                var normal = Vector3.Normalize(new(Height(x - .5f, z) - Height(x + .5f, z), 1, Height(x, z - .5f) - Height(x, z + .5f)));
                float tone = SeededNoise.Fractal(new Vector2(x, z) * .7f, 4, 62) * .5f + .5f, dry = SeededNoise.Fractal(new Vector2(x, z) * .06f, 3, 63) * .5f + .5f;
                var color = Vector3.Lerp(new(.05f, .085f, .022f), new(.12f, .15f, .045f), tone);
                color = Vector3.Lerp(color, new(.22f, .18f, .08f), Math.Clamp(dry * 1.3f - .4f, 0, .7f));
                vertices[j * (cells + 1) + i] = new(new(x, y, z), normal, new(color, 1), default);
                if (i == cells || j == cells) continue;
                uint a = (uint)(j * (cells + 1) + i), b = a + 1, c = a + cells + 1;
                indices.AddRange([a, c, b, b, c, c + 1]);
            }
        return new(vertices, [.. indices]) { Material = new(Vector4.One, 0, .95f) };
    }

    private static Instance[] Paving()
    {
        var items = new List<Instance>();
        void Box(Vector3 center, Vector3 size, Vector3 color) => items.Add(new(CreateScale(size) * CreateTranslation(center), new(color, 1)));
        static Vector3 Tone(int i, int j, uint seed) => new Vector3(.47f, .43f, .37f) * (.72f + .45f * SeededNoise.At(i, j, 0, seed));
        // Paving with rows of slabs that differ in width, tone and height.
        for (int row = 0; row < 44; row++)
        {
            float x = -4.9f;
            for (int i = 0; x < 4.9f; i++)
            {
                float width = Min(.75f + .7f * SeededNoise.At(i, row, 1, 7), 4.9f - x);
                if (4.9f - x - width < .35f) width = 4.9f - x;
                Box(new(x + width / 2, -.045f + .015f * SeededNoise.At(i, row, 2, 7), 5.2f - row * .9f), new(width - .025f, .1f, .875f), Tone(i, row, 7));
                x += width;
            }
        }
        Box(new(0, -.07f, -14.2f), new(9.8f, .06f, 40), new(.12f, .11f, .085f));
        // A low wall on both sides.
        for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 26; i++)
            {
                float z = 5 - 1.5f * i;
                Box(new(5.3f * side, .24f, z), new(.42f, .5f, 1.48f), Tone(i, side + 5, 8));
                Box(new(5.3f * side, .53f, z), new(.54f, .09f, 1.49f), Tone(i, side + 9, 8) * 1.15f);
            }
        // The trough that the fruit comes out of.
        var at = Yard.Trough;
        var size = Yard.TroughSize;
        for (int i = 0; i < 5; i++) Box(at + new Vector3((i - 2) * size.X / 5, 0, 0), new(size.X / 5 - .01f, size.Y, size.Z), Tone(i, 1, 9));
        Box(at + new Vector3(0, size.Y / 2 - .04f, 0), new(size.X + .14f, .1f, size.Z + .14f), new(.56f, .51f, .43f));
        for (int i = 0; i < Yard.StatueX.Length; i++)
        {
            float x = Yard.StatueX[i];
            Box(new(x, Yard.Plinth / 2, Yard.StatueZ), new(.98f, Yard.Plinth, 1.08f), Tone(i, 2, 10));
            Box(new(x, .08f, Yard.StatueZ), new(1.12f, .16f, 1.22f), Tone(i, 3, 10));
            Box(new(x, Yard.Plinth - .05f, Yard.StatueZ), new(1.1f, .1f, 1.2f), Tone(i, 4, 10) * 1.12f);
        }
        for (int i = 0; i < 8; i++)
        {
            Box(new((i - 3.5f) * 1.15f, Yard.Step / 4, Yard.GateZ), new(1.14f, Yard.Step / 2, 2.6f), Tone(i, 5, 11));
            Box(new((i - 3.5f) * 1.075f, Yard.Step * .75f, Yard.GateZ), new(1.065f, Yard.Step / 2, 1.8f), Tone(i, 6, 11));
        }
        return [.. items];
    }

    private static Instance[] Trees()
    {
        var items = new List<Instance>();
        for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 9; i++)
            {
                float a = SeededNoise.At(i, side, 0, 71), b = SeededNoise.At(i, side, 1, 71);
                items.Add(new(CreateScale(.8f + .35f * a, .8f + .4f * b, .8f + .35f * a) * CreateRotationY(Tau * a) * CreateTranslation((7.1f + .5f * b) * side, -.1f, 1 - 4.4f * i), new(new Vector3(.85f + .3f * a), 1)));
            }
        return [.. items];
    }

    /// <summary>A loose wood on the slopes behind the gate.</summary>
    private static Instance[] Wood()
    {
        var items = new List<Instance>();
        for (int i = 0; i < 90; i++)
        {
            float a = SeededNoise.At(i, 0, 0, 72), b = SeededNoise.At(i, 0, 1, 72), c = SeededNoise.At(i, 0, 2, 72), size = .9f + .6f * c;
            float x = (a - .5f) * 90, z = -40 - 34 * b;
            items.Add(new(CreateScale(size) * CreateRotationY(Tau * c) * CreateTranslation(x, Height(x, z) - .4f, z), new(new Vector3(.8f + .4f * c), 1)));
        }
        return [.. items];
    }

    private static Instance[] Bushes()
    {
        var items = new List<Instance>();
        for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 34; i++)
            {
                float a = SeededNoise.At(i, side, 0, 73), b = SeededNoise.At(i, side, 1, 73);
                items.Add(new(CreateScale(.7f + .5f * a, .8f + .5f * b, .7f + .5f * a) * CreateRotationY(Tau * b) * CreateTranslation((6.1f + .5f * a) * side, -.1f, 4 - 1.15f * i), new(new Vector3(.8f + .5f * b), 1)));
            }
        return [.. items];
    }
}

public sealed partial class ProjectGame
{
    private View? _view;
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_view ??= new()).Draw(this, blend, aspect);
}
