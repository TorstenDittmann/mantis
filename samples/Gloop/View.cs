using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Draws the plumbing cut open, the jelly with its face, and the kitchen wall behind.</summary>
internal sealed class View
{
    private static readonly DaySky.Frame Morning = new DaySky(new() { Latitude = 40, DayOfYear = 120, North = 3.5f }).At(10.2, new SkyWeather(Clouds: .1f, Haze: .2f));
    private static readonly Vector3 Sun = Vector3.Normalize(new(-.45f, .8f, .75f));

    private static readonly Vector4[] Sweets = [new(.95f, .55f, .03f, 1), new(.2f, .62f, .1f, 1), new(.98f, .8f, .12f, 1), new(.45f, .12f, .6f, 1), new(.05f, .45f, .75f, 1)];
    private static readonly PbrMaterial Brass = new(new(.83f, .55f, .2f, 1), 1, .28f), Copper = new(Vector4.One, .3f, .55f), Cream = new(new(.86f, .82f, .72f, 1), 0, .35f),
        Steel = new(new(.62f, .64f, .66f, 1), 1, .3f), Wood = new(new(.36f, .19f, .09f, 1), 0, .5f), White = new(new(.95f, .94f, .9f, 1), 0, .12f), Black = new(new(.012f, .008f, .012f, 1), 0, .08f);

    private readonly Mesh _back = Tube(true), _glass = Tube(false), _rim = Rim(), _tile = Solid.RoundedBox(new(.97f, .97f, .2f), .05f, 2).With(new(Vector4.One, 0, .16f));
    private readonly Mesh _ring = Solid.Torus(1, .09f, 48, 10).With(Brass), _ball = Solid.Sphere(1, 28, 16).With(White), _pupil = Solid.Sphere(1, 24, 14).With(Black),
        _pearl = Solid.Sphere(.09f, 20, 12).With(new(new(1, .8f, .35f, 1), .2f, .18f, Emissive: new(.5f, .3f, .05f)));
    private readonly Mesh _plate = Solid.Turned([new(0, 0), new(.75f, 0), new(1.35f, .1f), new(1.36f, .13f), new(.78f, .05f), new(0, .05f)], 64).With(White),
        _shelf = Solid.RoundedBox(new(2 * Jelly.Shelf, .24f, 2.9f), .05f, 3).With(Wood), _press = Solid.RoundedBox(new(1.1f, 2 * Jelly.PressHalf, 2.3f), .08f, 3).With(Steel), _rod = Solid.Cylinder(.13f, 3, 20).With(Brass),
        _blade = Solid.RoundedBox(new(1.9f, .14f, 1.4f), .06f, 3).With(Cream), _hub = Solid.Cylinder(.2f, 1.5f, 28).With(Brass), _spout = Solid.Turned([new(.3f, .55f), new(.4f, .55f), new(.4f, .12f), new(.47f, .1f), new(.47f, 0), new(.3f, 0)], 40, ring: true).With(Brass);
    private readonly Instance[] _wall = Tiles(), _collars = Collars();
    private readonly SoftMesh[] _bodies;
    private readonly Mesh[] _shades;
    private readonly SoftMesh _bubbles;
    private readonly Interface _interface = new();

    public View()
    {
        var me = Round(Jelly.Radius, 40);
        var marble = Round(.24f, 18);
        var friend = Round(.34f, 28);
        SoftMesh Make(Mesh shape, SoftDesign design, Vector4 color, float clear, float depth)
        {
            // Clear jelly bends the view of what is behind it.
            var maps = new SurfaceMaps(DoubleSided: false) { Transmission = clear, Ior = 1.33f, Thickness = depth };
            return new(new(shape.Vertices, shape.Indices) { Material = new(color, 0, .07f), Maps = maps, Uv1 = new Vector2[shape.Vertices.Length] }, design);
        }
        _bodies =
        [
            Make(me, Jelly.Body, new(.98f, .12f, .22f, 1), .8f, .4f),
            .. Enumerable.Range(0, 9).Select(i => Make(marble, Jelly.Marble, Sweets[i % Sweets.Length], .45f, .2f)),
            Make(friend, Jelly.Friend, new(.98f, .62f, .06f, 1), .65f, .3f), Make(friend, Jelly.Friend, new(.35f, .78f, .12f, 1), .65f, .3f)
        ];
        // Jelly casts a shadow too.
        _shades = [.. _bodies.Select(b => new Mesh(b.Mesh.Vertices, b.Mesh.Indices) { Material = White })];
        _bubbles = new(Bubbles(), Jelly.Body);
    }

    public Scene Draw(ProjectGame game, float blend, float aspect)
    {
        var camera = game.Camera(blend, aspect);
        var scene = new Scene
        {
            ViewProjection = camera.ViewProjection(aspect, .1f, 80),
            Lighting = new(Lighting.DirectionalShadow(camera.Target, Sun, 26), new(camera.Eye, 0), new(Sun, 1), default, default),
            SunShadows = new SunShadows { Distance = 26, Softness = .025f },
            AmbientOcclusion = new AmbientOcclusion(.35f, 1.1f),
            Bloom = new Bloom(Threshold: 1.6f, Intensity: .18f),
            Grading = new ColorGrading(Temperature: .08f, Contrast: 1.05f, Saturation: 1.1f)
        };
        Morning.Apply(scene, stops: .1f);
        scene.Lighting = scene.Lighting!.Value with { SunExposure = new(Sun, scene.Lighting.Value.SunExposure.W) };
        void Add(Mesh mesh, Matrix4x4 place) => scene.Batches.Add(new(mesh, [new(place, Vector4.One)]));
        void Still(Mesh mesh, Instance[] items) => scene.Batches.Add(new(mesh, items) { StaticTransforms = true });

        Instance[] one = [new(Identity, Vector4.One)];
        Still(_tile, _wall);
        Still(_back, one);
        Still(_rim, one);
        Still(_ring, _collars);
        Add(_hub, CreateScale(1.6f, .28f, 1.6f) * CreateRotationZ(PI / 2) * CreateTranslation(Pipes.Places[0].At + new Vector3(.02f, 0, 0)));
        Add(_shelf, CreateTranslation(Pipes.Plate - new Vector3(0, .17f, .2f)));
        Add(_plate, CreateTranslation(Pipes.Plate - new Vector3(0, .05f, 0)));
        Add(_spout, CreateTranslation(Pipes.Tap - new Vector3(0, .12f, 0)));

        var jelly = game.Jelly;
        var press = jelly.World[jelly.Press];
        var down = press.Position + press.Velocity * ((blend - 1) / 60);
        Add(_press, CreateTranslation(down));
        Add(_rod, CreateTranslation(down + new Vector3(0, 1.75f, 0)));
        var wheel = Quaternion.Slerp(Quaternion.CreateFromAxisAngle(Vector3.UnitZ, .9f / 60) * jelly.World[jelly.Wheel].Orientation, jelly.World[jelly.Wheel].Orientation, blend);
        Add(_blade, CreateFromQuaternion(wheel) * CreateTranslation(Jelly.WheelAt));
        Add(_blade, CreateRotationZ(PI / 2) * CreateFromQuaternion(wheel) * CreateTranslation(Jelly.WheelAt));
        Add(_hub, CreateRotationX(PI / 2) * CreateTranslation(Jelly.WheelAt));

        float glow = .5f + .5f * Sin((game.Tick + blend) * .06f);
        for (int i = 0; i < ProjectGame.Pearls.Length; i++)
            if (!game.Eaten(i)) Add(_pearl, CreateScale(1 + .08f * glow) * CreateTranslation(ProjectGame.Pearls[i]));

        // Everything opaque comes first, so it shows through the jelly.
        scene.Batches.Add(_bubbles.Draw(jelly.Bodies, jelly.Me, blend));
        for (int i = 0; i < _bodies.Length; i++)
        {
            int id = i == 0 ? jelly.Me : i <= jelly.Marbles.Length ? jelly.Marbles[i - 1] : jelly.Friends[i - 1 - jelly.Marbles.Length];
            scene.Batches.Add(_bodies[i].Draw(jelly.Bodies, id, blend) with { Passes = RenderPass.Transparent });
            scene.Batches.Add(new(_shades[i], one) { Passes = RenderPass.Shadow });
        }
        for (int i = 0; i < 3; i++) Face(scene, game.FaceAt(i, blend), i == 0 ? 1 : .72f);
        scene.Batches.Add(new(_glass, one) { Passes = RenderPass.Transparent });
        scene.SortTransparent(camera.Eye);
        _interface.Draw(scene, game, aspect);
        return scene;
    }

    private void Face(Scene scene, in ProjectGame.Face face, float size)
    {
        var look = new Vector3(face.Look.X * .045f, face.Look.Y * .04f, 0) * size;
        float open = Max(.12f, 1 - face.Squint);
        foreach (var at in new[] { face.Left, face.Right })
        {
            scene.Batches.Add(new(_ball, [new(CreateScale(.125f * size, .14f * size * open, .07f * size) * CreateTranslation(at), Vector4.One)]) { Passes = RenderPass.Color });
            scene.Batches.Add(new(_pupil, [new(CreateScale(.07f * size, .08f * size * open, .03f * size) * CreateTranslation(at + look + new Vector3(0, 0, .052f * size)), Vector4.One)]) { Passes = RenderPass.Color });
            scene.Batches.Add(new(_ball, [new(CreateScale(.018f * size) * CreateTranslation(at + look + new Vector3(-.022f, .03f * open, .08f) * size), Vector4.One)]) { Passes = RenderPass.Color });
        }
        var mouth = new Vector3(.075f - .02f * face.Open, .016f + .055f * face.Open, .02f) * size;
        scene.Batches.Add(new(_pupil, [new(CreateScale(mouth) * CreateTranslation(face.Mouth), Vector4.One)]) { Passes = RenderPass.Color });
    }

    // The back half as a copper shell with its verdigris, or the front half as glass.
    private static Mesh Tube(bool back)
    {
        const int sides = 24;
        var places = Pipes.Places;
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int i = 0; i < places.Length; i++)
            for (int s = 0; s <= sides; s++)
            {
                float a = PI * s / sides * (back ? -1 : 1);
                var side = new Vector3(-places[i].Along.Y, places[i].Along.X, 0);
                var n = side * Cos(a) + Vector3.UnitZ * Sin(a);
                var p = places[i].At + n * places[i].Radius;
                float stain = SeededNoise.Fractal(p * 1.7f, 4, 5) * .5f + .5f, drip = SeededNoise.Fractal(new Vector2(p.X * 6, p.Y * .8f), 3, 9) * .5f + .5f;
                var color = Vector3.Lerp(new(.5f, .23f, .12f), new(.16f, .42f, .36f), Math.Clamp((stain * .7f + drip * .5f) * 2.6f - 1.05f, 0, 1));
                vertices.Add(new(p, back ? -n : n, new(back ? color : Vector3.One, 1), new(places[i].Far, a)));
                if (i == 0 || s == sides) continue;
                uint d = (uint)(i * (sides + 1) + s), b = d - sides - 1;
                indices.AddRange([b, d, b + 1, b + 1, d, d + 1]);
            }
        // The glass is seen from outside.
        if (back) return new([.. vertices], [.. indices]) { Material = Copper };
        return new([.. vertices], [.. indices]) { Material = new(new(.75f, .92f, .95f, .05f), 0, .06f), Maps = new(Alpha: AlphaMode.Blend, DoubleSided: true), Uv1 = new Vector2[vertices.Count] };
    }

    // The cut face of the wall of the pipe.
    private static Mesh Rim()
    {
        var places = Pipes.Places;
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < places.Length; i++)
            {
                var n = new Vector3(-places[i].Along.Y, places[i].Along.X, 0) * side;
                var (inner, outer) = (places[i].At + n * places[i].Radius, places[i].At + n * (places[i].Radius + .09f));
                uint at = (uint)vertices.Count;
                vertices.AddRange([new(inner, Vector3.UnitZ, Vector4.One, default), new(outer, Vector3.UnitZ, Vector4.One, default), new(outer, n, Vector4.One, default), new(outer with { Z = -.5f }, n, Vector4.One, default)]);
                if (i == 0) continue;
                foreach (uint o in new uint[] { 0, 2 })
                {
                    uint a = at - 4 + o, b = a + 1, c = at + o, d = c + 1;
                    indices.AddRange(side > 0 ? [a, c, b, b, c, d] : [a, b, c, b, d, c]);
                }
            }
        return new([.. vertices], [.. indices]) { Material = Brass };
    }

    private static Instance[] Collars()
    {
        var items = new List<Instance>();
        foreach (int i in new[] { 47, 74, 128, 150, 172, 196, 270, 292, 312, 336, 356, 425, 445, 468, 490 })
        {
            var place = Pipes.Places[i];
            float r = place.Radius + .05f;
            var along = place.Along;
            // The torus lies flat, so its axis turns from Y to the way.
            var turn = new Matrix4x4(along.Y, -along.X, 0, 0, along.X, along.Y, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1);
            items.Add(new(CreateScale(r, .9f, r) * turn * CreateTranslation(place.At), Vector4.One));
        }
        return [.. items];
    }

    private static Instance[] Tiles()
    {
        var items = new List<Instance>();
        for (int y = -8; y < 22; y++)
            for (int x = -14; x < 38; x++)
            {
                float tone = SeededNoise.At(x, y, 0, 3), blue = SeededNoise.At(x, y, 1, 3);
                var color = Vector3.Lerp(new(.03f, .13f, .15f), new(.05f, .2f, .21f), tone) + new Vector3(0, .01f, .04f) * blue;
                items.Add(new(CreateRotationX((SeededNoise.At(x, y, 2, 3) - .5f) * .012f) * CreateRotationY((SeededNoise.At(x, y, 3, 3) - .5f) * .012f) * CreateTranslation(x, y, -1.95f), new(color, 1)));
            }
        return [.. items];
    }

    private static Mesh Round(float radius, int rings)
    {
        int sides = 2 * rings;
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int r = 0; r <= rings; r++)
            for (int s = 0; s <= sides; s++)
            {
                float a = Tau * (s % sides) / sides, b = PI * r / rings;
                var n = r == 0 ? Vector3.UnitY : r == rings ? -Vector3.UnitY : new Vector3(Cos(a) * Sin(b), Cos(b), -Sin(a) * Sin(b));
                vertices.Add(new(n * radius, n, Vector4.One, default));
                if (r == rings || s == sides) continue;
                uint i = (uint)(r * (sides + 1) + s), below = i + (uint)sides + 1;
                if (r > 0) indices.AddRange([i, below, i + 1]);
                if (r + 1 < rings) indices.AddRange([i + 1, below, below + 1]);
            }
        return new([.. vertices], [.. indices]);
    }

    // Small bubbles that show how the inside moves.
    private static Mesh Bubbles()
    {
        var ball = Round(1, 7);
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int i = 0; i < 16; i++)
        {
            Vector3 way = new(SeededNoise.At(i, 0, 0, 6) - .5f, SeededNoise.At(i, 1, 0, 6) - .5f, SeededNoise.At(i, 2, 0, 6) - .5f);
            var at = Vector3.Normalize(way) * (.12f + .26f * SeededNoise.At(i, 3, 0, 6));
            float size = .014f + .024f * SeededNoise.At(i, 4, 0, 6);
            uint start = (uint)vertices.Count;
            foreach (var v in ball.Vertices) vertices.Add(v with { Position = at + v.Position * size });
            foreach (uint index in ball.Indices) indices.Add(start + index);
        }
        return new([.. vertices], [.. indices]) { Material = new(new(1, .6f, .6f, 1), 0, .1f, Emissive: new(.25f, .05f, .06f)) };
    }
}

public sealed partial class ProjectGame
{
    private View? _view;
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_view ??= new()).Draw(this, blend, aspect);
}
