using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>What the captain carries: the case in the left hand, and a torch or the extinguisher in the right one.</summary>
internal sealed class Hands
{
    private readonly Mesh[] _case = Models.Part("way", "case"), _torch = Models.Part("way", "torch"), _bottle = Models.Part("way", "bottle");
    private readonly Mesh[] _glove, _sleeve;
    private readonly Mesh[] _lamp = [.. Models.Part("way", "case-lamp").Select(m => Models.With(m, Models.Shader("glow")))];
    private static readonly Matrix4x4 Right = CreateScale(-1, 1, 1);

    public Hands()
    {
        var hand = Models.Split("way", "hand");
        Mesh Fabric(string name) => hand.First(p => p.Material == name).Mesh;
        _glove = [Oilskins.Glove(Fabric("glove"))];
        _sleeve = Oilskins.Sleeve(Fabric("coat"), Fabric("band"));
    }

    /// <summary>The way from the camera into the world: X to the right, Y up and Z toward the viewer.</summary>
    public static Matrix4x4 Frame(in CameraPose camera)
    {
        var back = Vector3.Normalize(camera.Eye - camera.Target);
        var right = Vector3.Normalize(Vector3.Cross(Abs(back.Y) > .9999f ? Vector3.UnitZ : Vector3.UnitY, back));
        var up = Vector3.Cross(back, right);
        return CreateRotationZ(-camera.Roll) * new Matrix4x4(right.X, right.Y, right.Z, 0, up.X, up.Y, up.Z, 0, back.X, back.Y, back.Z, 0, camera.Eye.X, camera.Eye.Y, camera.Eye.Z, 1);
    }

    /// <summary>Draw the carried gear and return the extinguisher outlet while spraying.</summary>
    public Vector3? Append(Scene scene, ProjectGame game, in CameraPose camera, Matrix4x4 ship, float blend, bool lit)
    {
        ref readonly var now = ref game.Now;
        ref readonly var before = ref game.Before;
        var frame = Frame(camera);
        bool jumped = before.Walker.Area != now.Walker.Area;
        float stride = (jumped ? now.Walker.Stride : float.Lerp(before.Walker.Stride, now.Walker.Stride, blend)) * 4.1f, down = float.Lerp(before.Walker.Down, now.Walker.Down, blend);
        var sway = Vector3.Lerp(before.Unrest.Sway, now.Unrest.Sway, blend);
        float speed = Clamp01(float.Lerp(before.Walker.Speed.Length(), now.Walker.Speed.Length(), blend) / 5), t = (now.Clock - 1 + blend) / 60;
        // It swings with the steps and with the ship.
        Vector3 bob = new(.020f * Sin(stride) * speed + sway.Z * .12f,
            .016f * Cos(stride * 2) * speed - down * .05f + .004f * Sin(t * 2.6f), .012f * Cos(stride) * speed);
        void Put(Mesh[] meshes, Matrix4x4 m, bool first = true, Vector4? tint = null)
        {
            foreach (var mesh in meshes) scene.Batches.Add(new(mesh, [new(m, tint ?? Vector4.One)]) { Passes = RenderPass.Color, FirstPerson = first, Layers = first ? 2 : 1 });
        }
        void Glove(Matrix4x4 pose, int side)
        {
            // The fingers follow the handle. Bend at the wrist so the coat always leads back to the elbow.
            Put(_glove, pose * frame);
            var pivot = Vector3.Transform(Oilskins.Cuff, pose);
            var axis = Vector3.Normalize(Vector3.TransformNormal(Oilskins.Arm, pose));
            var elbow = Vector3.Normalize(new Vector3(side * .53f, -.62f, .03f) - pivot);
            var cross = Vector3.Cross(axis, elbow);
            float angle = Atan2(cross.Length(), Vector3.Dot(axis, elbow));
            var bend = cross.LengthSquared() < .000001f ? Identity : CreateFromAxisAngle(Vector3.Normalize(cross), angle);
            Put(_sleeve, pose * CreateTranslation(-pivot) * bend * CreateTranslation(pivot) * frame);
        }
        if (now.Carrying)
        {
            float taken = now.Stage == Stage.Bridge ? Sea.Smooth(0, 26, now.Clock - 1 + blend - _taken(game)) : 1;
            var hold = CreateRotationY(.72f + .05f * Sin(stride) * speed) * CreateRotationX(.30f + .05f * Sin(stride + 1) * speed)
                * CreateRotationZ(.10f + sway.Z * .4f) * CreateTranslation(new Vector3(-.40f, -.28f - .5f * (1 - taken), -.78f) + bob);
            Put(_case, hold * frame);
            Glove(hold, -1);
            Put(_lamp, hold * frame, true, new(.2f, 3.2f, .8f, 1));
        }
        if (now.Walker.Holding)
        {
            if (Reach(now.Walker, ship, frame) is { } grip) Glove(Right * grip, 1);
        }
        else if (now.Stage == Stage.Fire && now.Armed)
        {
            float kick = now.Spraying ? .006f * Sin(t * 61) : 0;
            var bottle = CreateRotationX(-.60f) * CreateRotationY(-.52f)
                * CreateTranslation(new Vector3(.24f, -.84f + kick, -.63f) + bob);
            Put(_bottle, bottle * frame);
            Glove(Right * CreateTranslation(.072f, .61f, .03f) * bottle, 1);
            if (now.Spraying) return Vector3.Transform(new Vector3(-.116f, .577f, .03f), bottle * frame);
        }
        else if (lit)
        {
            // The scanned torch has a handle above the battery, parallel to the beam.
            var torch = CreateRotationY(PI + .04f) * CreateRotationX(.05f + .03f * Sin(stride) * speed)
                * CreateTranslation(new Vector3(.33f, -.30f, -.56f) - bob);
            Put(_torch, torch * frame);
            Glove(Right * CreateRotationY(PI / 2) * CreateTranslation(0, .064f, -.014f) * torch, 1);
        }
        return null;
    }

    /// <summary>The place of the right hand before the camera, or nothing when it is out of the picture.</summary>
    private static Matrix4x4? Reach(in Walker walker, Matrix4x4 ship, Matrix4x4 frame)
    {
        if (Route.Grip(walker) is not { } grip) return null;
        var feet = walker.Feet;
        Vector3 at;
        var tangent = Vector3.UnitX;
        if (walker.OnDeck && feet.Y < Plan.Deck + .2f)
        {
            // Plant the fist on the ship. Turning the head must not slide it along the rail.
            at = new(feet.X + .52f, Plan.Deck + 1.15f, 15.86f * Sign(feet.Z));
            tangent = -Vector3.UnitX;
        }
        else if (walker.Area == Area.Hold && feet.Y > .5f) return null;
        else
        {
            var (ring, high) = walker.Area == Area.Hold ? (.34f, 1.25f) : feet.X > 80 ? (.62f, 1.35f) : (.27f, 1.22f);
            var delta = new Vector2(feet.X - grip.X, feet.Z - grip.Z);
            if (delta.LengthSquared() < .0001f) return null;
            var to = Vector2.Normalize(delta);
            tangent = new(to.Y, 0, -to.X);
            at = new(grip.X + to.X * ring, grip.Y + high, grip.Z + to.Y * ring);
        }
        Invert(frame, out var back);
        var local = ship * back;
        at = Vector3.Transform(at, local);
        if (at.Z >= -.3f || Abs(at.X) > -at.Z * 1.4f) return null;
        // Close the palm over the actual bar rather than pointing it at the shoulder.
        var x = Vector3.TransformNormal(tangent, local);
        var y = Vector3.TransformNormal(Vector3.UnitY, local);
        var z = Vector3.Cross(x, y);
        return new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, at.X, at.Y, at.Z, 1);
    }

    private int _clock;
    /// <summary>The clock when the captain took the case.</summary>
    private int _taken(ProjectGame game)
    {
        if (!game.Before.Carrying || game.Now.Clock < _clock) _clock = game.Now.Clock;
        return _clock;
    }

    private static float Clamp01(float v) => Math.Clamp(v, 0, 1);
}
