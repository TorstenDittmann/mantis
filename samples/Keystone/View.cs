using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Draws the yard, every stone of the hall at its body's pose, the walkable surfaces and each porter's route.</summary>
internal sealed class View
{
    private static readonly Vector3 Sun = Vector3.Normalize(new(-.45f, 1, .5f));
    private static readonly CameraPose Camera = new(new(-5.5f, 12.5f, 13.5f), new(0, .2f, -1), 42 * PI / 180);
    private static readonly ImpactEffect Blast = new()
    {
        Ribbons = new ImpactRibbons { Count = 28 },
        Debris = new ImpactDebris(Geometry.Cube) { Count = 50, Floor = 0 },
        Flash = new ImpactFlash(Intensity: 4),
    };

    private readonly Mesh _ground = Cube(new(.36f, .4f, .3f, 1), 1);
    private readonly Mesh _stone = Cube(new(.62f, .58f, .52f, 1), .85f);
    private readonly Mesh _timber = Cube(new(.42f, .28f, .17f, 1), .7f);
    private readonly Mesh _paint = Cube(Vector4.One, .8f);
    private readonly Mesh[] _pieces = [.. Hall.Design.Pieces.Select(p => Geometry.Hull(p.Hull, new PbrMaterial(new(.7f, .6f, .46f, 1), 0, .9f)))];
    private readonly ImpactEffects _effects = new();

    private static Mesh Cube(Vector4 color, float roughness) =>
        new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(color, 0, roughness) };

    public Scene Draw(ProjectGame game, float blend, float aspect)
    {
        float seconds = game.Seconds(blend);
        foreach (var blast in game.Blasts) _effects.Record(blast, Blast);
        _effects.Advance(seconds);
        var scene = new Scene
        {
            ViewProjection = Camera.ViewProjection(aspect, .1f, 80),
            ClearColor = new(.5f, .66f, .82f, 1),
            Lighting = new(Lighting.DirectionalShadow(Vector3.Zero, Sun, 26), new(Camera.Eye, seconds), new(Sun, 1), default, new(0, 0, 0, 0)),
            SunShadows = new SunShadows { Distance = 40, Softness = .03f },
        };
        Box(scene, _ground, new(0, -.05f, 0), new(26, .1f, 20), Vector4.One);
        for (int i = 1; i < ProjectGame.Yard.Length; i++)
        {
            var solid = ProjectGame.Yard[i];
            Box(scene, i >= 8 ? _timber : _stone, solid.Center, solid.HalfSize * 2, Vector4.One);
        }
        if (game.Structure is { } hall)
            for (int p = 0; p < _pieces.Length; p++)
            {
                if (hall.State(p) == StructurePieceState.Removed) continue;
                var stone = game.Stone(p, blend);
                float tone = .86f + .14f * (p * 7 % 11) / 10;
                Add(scene, _pieces[p], CreateFromQuaternion(stone.Rotation) * CreateTranslation(stone.Position), new(tone, tone, tone, 1));
            }
        // A red charge on every pillar that is still to go, blinking while its fuse burns.
        for (int i = game.Fired; i < ProjectGame.Charges.Length && !game.Away; i++)
        {
            bool lit = game.Fuse && i == game.Fired && game.Tick / 6 % 2 == 0;
            var pillar = Hall.Pillar(ProjectGame.Charges[i]);
            Box(scene, _paint, pillar with { Y = 1 }, new(.64f, .22f, .64f), lit ? new(1, .85f, .3f, 1) : new(.8f, .1f, .07f, 1));
        }

        foreach (var s in game.Mesh.Surfaces)
        {
            if (s.Height > .5f) continue;
            var size = s.Max - s.Min;
            var center = (s.Min + s.Max) / 2;
            Box(scene, _paint, new(center.X, s.Height + .012f, center.Y), new(Max(size.X - .05f, .02f), .01f, Max(size.Y - .05f, .02f)),
                new(.38f, .56f, .52f, 1));
        }

        if (!game.Away)
            foreach (var porter in game.Crew)
            {
                var agent = porter.Agent;
                var at = Vector3.Lerp(porter.Before, agent.Position, blend);
                var color = Hue(porter.Id);
                Box(scene, _paint, at + new Vector3(0, .65f, 0), new(.5f, 1.3f, .4f), color);
                Box(scene, _paint, at + new Vector3(0, 1.5f, 0), new(.34f), new(.85f, .66f, .5f, 1));
                if (porter.Carrying) Box(scene, _paint, at + new Vector3(0, 1.85f, 0), new(.7f, .34f, .5f), new(.86f, .78f, .58f, 1));
                if (agent.Path is not { } path) continue;
                var from = at;
                foreach (var to in path.Points.Skip(Ahead(path, at)))
                {
                    Line(scene, from + new Vector3(0, .05f, 0), to + new Vector3(0, .05f, 0), color);
                    from = to;
                }
            }
        _effects.Draw(scene);
        scene.Lighting = scene.Lighting!.Value with { Flash = _effects.Flash() };
        return scene;
    }

    // The first point after the segment closest to the agent.
    private static int Ahead(NavPath path, Vector3 at)
    {
        int best = 1;
        float closest = float.PositiveInfinity;
        for (int i = 1; i < path.Points.Count; i++)
        {
            Vector3 a = path.Points[i - 1], span = path.Points[i] - a;
            float t = span == Vector3.Zero ? 0 : Math.Clamp(Vector3.Dot(at - a, span) / span.LengthSquared(), 0, 1);
            float distance = Vector3.DistanceSquared(a + span * t, at);
            if (distance < closest) (closest, best) = (distance, i);
        }
        return best;
    }

    private static Vector4 Hue(int id) => (id % 6) switch
    {
        0 => new(.85f, .3f, .2f, 1), 1 => new(.95f, .7f, .15f, 1), 2 => new(.25f, .45f, .85f, 1),
        3 => new(.6f, .3f, .7f, 1), 4 => new(.2f, .65f, .35f, 1), _ => new(.95f, .95f, .9f, 1),
    };

    private static void Box(Scene scene, Mesh mesh, Vector3 center, Vector3 size, Vector4 color) =>
        Add(scene, mesh, CreateScale(size) * CreateTranslation(center), color);

    private void Line(Scene scene, Vector3 from, Vector3 to, Vector4 color)
    {
        var span = to - from;
        float length = span.Length();
        if (length < 1e-3f) return;
        float yaw = Atan2(span.X, span.Z), pitch = -Asin(Math.Clamp(span.Y / length, -1, 1));
        Add(scene, _paint, CreateScale(.07f, .03f, length) * CreateRotationX(pitch) * CreateRotationY(yaw) * CreateTranslation((from + to) / 2), color);
    }

    private static void Add(Scene scene, Mesh mesh, Matrix4x4 model, Vector4 color) =>
        scene.Batches.Add(new(mesh, [new Instance(model, color)]));
}
