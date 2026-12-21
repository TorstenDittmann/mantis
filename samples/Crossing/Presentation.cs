using System.Numerics;
using Mantis.Rendering;
using Mantis.Game;
using static System.Numerics.Matrix4x4;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame
{
    // Allocated only by graphical hosts. Static village instance arrays survive replay and camera cuts.
    private sealed class Presentation
    {
        private readonly Assets _models = Assets.Load(typeof(ProjectGame).Assembly);
        private readonly Village _village;
        private readonly Landscape _landscape;
        private readonly Scout _scout;
        private readonly Shapes _moving = new();
        private readonly StaticGeometry _world;
        // Survives seeks and resets with the presentation. The simulation records the shell again after every reset.
        private readonly ImpactEffects _impacts = new(decals: 4);
        private static readonly Vector3 Sun = Vector3.Normalize(new(.32f, .61f, -.91f));
        private static readonly AnimationCurve Crane = new(new(23, 0), new(28, .46f, .18f), new(32, 1, .035f));

        public Presentation()
        {
            _scout = new Scout(_models);
            _village = new Village(_models);
            _landscape = new Landscape(_models);
            var s = new Shapes();
            _landscape.Build(s);
            _village.Build(s);
            Sandbags(s);
            Supplies(s);
            var world = new Scene();
            s.Submit(world);
            _world = new StaticGeometry(world.Batches);
        }

        private void Supplies(Shapes s)
        {
            // The Sculta fittings share the corresponding imported mesh's origin and scale.
            // All placements of a given fitting use one mesh in the static world.
            void Put(string id, string fitting, float x, float y, float z, float yaw = 0)
            {
                var placement = CreateRotationY(yaw) * CreateTranslation(x, y, z);
                s.Add(_models.Mesh(id), placement);
                s.Add(_models.Mesh(fitting), placement);
            }

            // A field post at the head of the bridge. The camera tracks past the operator's side.
            Put("crate", "corner-irons", -2.06f, 0, 34.41f, .25f);
            Put("crate", "corner-irons", -2.06f, .465f, 34.41f, .19f);
            Put("radio", "tuning", -1.86f, .93f, 34.36f, .24f);
            Put("ammo", "case-straps", -2.35f, .93f, 34.47f, .13f);
            Put("ammo", "case-straps", -2.46f, .93f, 34.49f, .19f);
            Put("barrel", "cooperage", -2.92f, 0, 34, -.15f);
            Put("crate", "corner-irons", -2.41f, 0, 5.1f, .12f);
            Put("ammo", "case-straps", -2.12f, .465f, 5.02f, 1.67f);
            Put("barrel", "cooperage", -3.47f, 0, 4.78f, -.26f);
            Put("barrel", "cooperage", -3.29f, 0, 3.95f, .31f);
            Put("crate", "corner-irons", 3.09f, 0, -10.87f, -.38f);
            Put("crate", "corner-irons", 3.27f, 0, -11.57f, -1.23f);
            Put("barrel", "cooperage", 3.47f, 0, -12.68f);
            Put("truck", "transport", 2.84f, 0, -16.65f, -.031f);
            Put("cart", "awning", 4.77f, 0, -32.86f, -.21f);
        }

        private const float Heading = 1.14f;
        private static float Pass(int i) => 30.3f + i * .61f;

        /// <summary>Where an aircraft is, or null before it appears.</summary>
        internal static Vector3? Aircraft(int i, float time)
        {
            float elapsed = time - Pass(i);
            return time < 29.65f || elapsed < -.65f ? null : new Vector3(10 + i * 5, 23.1f + i * 3, -22 - i * 7)
                - new Vector3(Sin(Heading), -.065f, Cos(Heading)) * (42 * elapsed);
        }

        private void Flyover(Shapes s, float time)
        {
            if (time < 29.65f) return;
            for (int i = 0; i < 2; i++)
            {
                if (Aircraft(i, time) is not { } position) continue;
                float elapsed = time - Pass(i);
                s.Transform = CreateFromYawPitchRoll(Heading, .067f, .27f * Sin(1.8f * elapsed) - .26f)
                    * CreateTranslation(position);
                s.Add(_models.Mesh("kestrel"), Identity);
                s.Add(_models.Mesh("airscrew"), CreateRotationZ(-time * 97) * CreateTranslation(0, 0, -4.25f));
                s.Transform = Identity;
            }
        }

        private static readonly Mesh Contact = ContactPatch();

        private static Mesh ContactPatch()
        {
            const int sides = 18;
            var vertices = new Vertex[sides + 1];
            var indices = new uint[sides * 3];
            vertices[0] = new(Vector3.Zero, Vector3.UnitY, Vector4.One, default);
            for (uint i = 0; i < sides; i++)
            {
                float a = i * Tau / sides;
                vertices[i + 1] = new(new(Cos(a), 0, Sin(a)), Vector3.UnitY, new(1, 1, 1, 0), default);
                indices[i * 3 + 1] = (i + 1) % sides + 1;
                indices[i * 3 + 2] = i + 1;
            }
            return new Mesh(vertices, indices) { Surface = Surface.Smoke };
        }

        private void Sandbags(Shapes s)
        {
            // Two interlocking courses match the motor's 0.8 m obstacle.
            for (int layer = 0; layer < 2; layer++)
            for (int i = 0; i < 4; i++)
            {
                var model = CreateScale(.96f, 1.22f, 1) * CreateRotationY((i + layer) % 2 * PI)
                    * CreateTranslation((i - 1.5f) * 1.78f + .07f * layer, .38f * layer, 6);
                s.Add(_models.Mesh("sandbags"), model, i % 2 == 0 ? 0xf3eccd : 0xd4d8b8);
            }
            // The warning boards brace both courses at the ends, clear of the courier's lane.
            for (int side = -1; side <= 1; side += 2)
                s.Add(_models.Mesh("barricade"), CreateTranslation(side * 2.67f, 0, 6));
        }

        public Scene Draw(ProjectGame g, float aspect)
        {
            var t = g.Seconds;
            var p = g._courier.Feet;
            var camera = Shot(t, p, aspect);
            var light = Lighting.DirectionalShadow(new(p.X, 2, p.Z - 6), Sun, 46 + 18 * Crane.Sample(t));
            var scene = new Scene
            {
                Texture = _models.Atlas,
                ViewProjection = camera.ViewProjection(aspect),
                Lighting = new Lighting(light, new(camera.Eye, t), new(Sun, 1),
                    new(0, 1.25f, -9, g._breach.Flash * 2.6f), new(1, .823f, .624f, .010f))
            };
            _world.AppendVisible(scene);
            Shapes s = _moving;
            s.Clear();
            var v = g._courier.Velocity;
            _scout.Draw(s, p, g._yaw, new Vector2(v.X, v.Z).Length(), g._distance, t,
                Math.Clamp(p.Y * 1.5f, 0, 1), g._duck.Sample(t));
            _village.Animate(s, t);
            _landscape.Animate(s, t);
            Flyover(s, t);
            var eye = camera.Eye;
            s.Box(eye.X, eye.Y, eye.Z, 360, 360, 360, 0xffffff, material: (int)Surface.Sky);
            g._breach.Draw(s, t);
            if (g._breach.Shell is { } shell) _impacts.Record(shell, Impact.Shell);
            _impacts.Advance(t);
            s.Add(Contact, CreateScale(1.31f, 1, 2.97f) * CreateRotationY(-.031f)
                * CreateTranslation(2.84f, .014f, -16.65f), 0x121220, (int)Surface.Smoke, .84f);
            s.Add(Contact, CreateScale(1.12f, 1, 1.6f) * CreateTranslation(4.92f, .014f, -33.48f),
                0x151426, (int)Surface.Smoke, .66f);
            // Only the near, soft occlusion under the boots. The sun shadow comes from the animated rig.
            s.Add(Contact, Matrix4x4.CreateScale(.63f + p.Y * .2f, 1, .8f + p.Y * .2f)
                * Matrix4x4.CreateTranslation(p.X, .014f, p.Z), 0x131024,
                (int)Surface.Smoke, .59f / (1 + 4 * p.Y));
            foreach (var origin in _village.Chimneys)
            {
                for (int k = 0; k < 9; k++)
                {
                    float age = (t * .16f + k / 9f + Abs(origin.X) * .21f) % 1;
                    float size = .26f + .94f * age;
                    s.Box(origin.X - age * age * 3 + age * Sin(6 * age + t), origin.Y + age * 4,
                        origin.Z + .25f * Sin(4 * age + t), size, size, size, 0xdcd1be,
                        3 * age, .4f, t * .2f, (int)Surface.Smoke, .29f * (1 - age));
                }
            }
            s.Submit(scene);
            scene.Batches.Add(g._breach.Sides);
            _impacts.Draw(scene);
            return scene;
        }

        internal static CameraPose Shot(float t, Vector3 p, float aspect)
        {
            static CameraPose Frame(Vector3 eye, Vector3 aim, float fov) => new(eye, aim, fov * PI / 180);
            static CameraPose Move(CameraPose a, CameraPose b, float u) => CameraPose.Lerp(a, b, Math.Clamp(u, 0, 1));
            Vector3 at = new(p.X, 0, p.Z);
            CameraPose Follow(Vector3 offset, Vector3 look, float fov) => Frame(at + offset, at + look, fov);

            CameraPose shot;
            if (t < 3.5f)
                shot = Move(Follow(new(-1.17f, 1.42f, 4.2f), new(.13f, 1.56f, -2.2f), 48),
                    Follow(new(-.64f, 1.04f, 3.23f), new(.24f, 1.54f, -2), 52), t / 3.5f);
            else if (t < 6.55f)
                shot = Move(Frame(new(-15, .71f, 24.4f), new(0, .65f, p.Z), 42),
                    Frame(new(-11, 3.55f, 21.4f), new(0, 1, p.Z), 37), (t - 3.5f) / 3.05f);
            else if (t < 9.8f)
                shot = Move(Follow(new(2.76f, 1.38f, -2.2f), new(0, 1.12f + p.Y * .5f, 0), 49),
                    Follow(new(2.82f, .94f, -.85f), new(0, .97f + p.Y * .5f, .3f), 53), (t - 6.55f) / 3.25f);
            else if (t < 16.86f)
            {
                shot = Move(Follow(new(-1.04f, 1.33f, 3.7f), new(.2f, 1.32f, -2.6f), 47),
                    Follow(new(-.65f, 1.23f, 3.05f), new(.55f, 1.46f, -3.2f), 54), (t - 9.8f) / 7.06f);
                float kick = t < 13 ? 0 : Exp(-5 * (t - 13));
                shot = shot with
                {
                    Eye = shot.Eye + new Vector3(Sin(t * 65), Cos(t * 58), .65f) * (.16f * kick),
                    Roll = kick * .029f * Cos(t * 43)
                };
            }
            else if (t < 20)
                shot = Move(Follow(new(-1.65f, 1.22f, -2.9f), new(0, 1.09f, .88f), 46),
                    Follow(new(-2.7f, 1.58f, -2.4f), new(0, 1.05f, .36f), 44), (t - 16.86f) / 3.14f);
            else
            {
                float rise = Crane.Sample(t);
                shot = Move(Follow(new(1.28f, 1.6f, 3.88f), new(-.84f, 1.85f, -2), 51),
                    Frame(new(19, 40, -6), new(-5, 11, -40), 53), rise);
            }
            float portrait = Math.Clamp((1.4f - aspect) * .85f, 0, .82f);
            return shot with { FieldOfView = shot.FieldOfView + portrait * .65f };
        }
    }
}
