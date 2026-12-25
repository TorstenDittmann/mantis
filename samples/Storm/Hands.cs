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
    private readonly Mesh[] _case = Models.Part("way", "case"), _hand = Models.Part("way", "hand"), _torch = Models.Part("way", "torch"), _bottle = Models.Part("way", "bottle");
    private readonly Mesh[] _lamp = [.. Models.Part("way", "case-lamp").Select(m => Models.With(m, Models.Shader("glow")))];

    /// <summary>The way from the camera into the world: X to the right, Y up and Z toward the viewer.</summary>
    public static Matrix4x4 Frame(in CameraPose camera)
    {
        var back = Vector3.Normalize(camera.Eye - camera.Target);
        var right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, back));
        var up = Vector3.Cross(back, right);
        return CreateRotationZ(-camera.Roll) * new Matrix4x4(right.X, right.Y, right.Z, 0, up.X, up.Y, up.Z, 0, back.X, back.Y, back.Z, 0, camera.Eye.X, camera.Eye.Y, camera.Eye.Z, 1);
    }

    public void Append(Scene scene, ProjectGame game, in CameraPose camera, Matrix4x4 ship, float blend, bool lit)
    {
        ref readonly var now = ref game.Now;
        ref readonly var before = ref game.Before;
        var frame = Frame(camera);
        bool jumped = before.Walker.Area != now.Walker.Area;
        float stride = (jumped ? now.Walker.Stride : float.Lerp(before.Walker.Stride, now.Walker.Stride, blend)) * 4.1f, down = float.Lerp(before.Walker.Down, now.Walker.Down, blend);
        var sway = Vector3.Lerp(before.Unrest.Sway, now.Unrest.Sway, blend);
        float speed = Clamp01(now.Walker.Speed.Length() / 5), t = (now.Clock - 1 + blend) / 60;
        // It swings with the steps and with the ship.
        Vector3 bob = new(.020f * Sin(stride) * speed + sway.Z * .12f, .016f * Cos(stride * 2) * speed - down * .05f, 0);
        void Put(Mesh[] meshes, Matrix4x4 m, bool first = true, Vector4? tint = null)
        {
            foreach (var mesh in meshes) scene.Batches.Add(new(mesh, [new(m, tint ?? Vector4.One)]) { Passes = RenderPass.Color, FirstPerson = first, Layers = first ? 2 : 1 });
        }
        if (now.Carrying)
        {
            float taken = now.Stage == Stage.Bridge ? Sea.Smooth(0, 26, now.Clock - 1 + blend - _taken(game)) : 1;
            var hold = CreateRotationY(.62f + .05f * Sin(stride)) * CreateRotationX(.30f + .05f * Sin(stride + 1) * speed) * CreateRotationZ(.10f + sway.Z * .4f) * CreateTranslation(new Vector3(-.40f, -.30f - .5f * (1 - taken), -.78f) + bob) * frame;
            Put(_case, hold);
            Put(_hand, hold);
            Put(_lamp, hold, true, new(.2f, 3.2f, .8f, 1));
        }
        if (now.Walker.Holding && Reach(now.Walker, camera, ship, frame) is { } fist)
        {
            // The right arm comes from the shoulder, and its hand closes around the rail or the ring of a post.
            Vector3 to = Vector3.Normalize(new Vector3(.42f, -.78f, .12f) - fist), across = Vector3.Normalize(Vector3.Cross(to, Vector3.UnitY)), up = Vector3.Cross(across, to);
            // The sleeve of the model leaves the fist to the left, up and back.
            Vector3 sleeve = Vector3.Normalize(new(-.80f, .30f, -.30f)), beside = Vector3.Normalize(Vector3.Cross(sleeve, Vector3.UnitY)), over = Vector3.Cross(beside, sleeve);
            static Matrix4x4 Axes(Vector3 x, Vector3 y, Vector3 z) => new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1);
            Put(_hand, Transpose(Axes(sleeve, over, beside)) * Axes(to, up, across) * CreateTranslation(fist) * frame);
        }
        else if (now.Stage == Stage.Fire && now.Armed)
        {
            float kick = now.Spraying ? .006f * Sin(t * 61) : 0;
            Put(_bottle, CreateScale(.92f) * CreateRotationX(-.62f) * CreateRotationY(-.35f) * CreateTranslation(new Vector3(.40f, -.78f + kick, -.78f) + bob) * frame);
        }
        else if (lit) Put(_torch, CreateRotationY(PI) * CreateRotationX(.05f) * CreateTranslation(new Vector3(.36f, -.36f, -.56f) - bob) * frame);
    }

    /// <summary>The place of the right hand before the camera, or nothing when it is out of the picture.</summary>
    private static Vector3? Reach(in Walker walker, in CameraPose camera, Matrix4x4 ship, Matrix4x4 frame)
    {
        if (Route.Grip(walker) is not { } grip) return null;
        var feet = walker.Feet;
        Vector3 at;
        if (walker.OnDeck && feet.Y < Plan.Deck + .2f)
        {
            float s = Sign(feet.Z), ahead = Cos(walker.Yaw) * .55f - Sin(walker.Yaw) * .30f;
            at = new(feet.X + ahead, Plan.Deck + 1.15f, 15.86f * s);
        }
        else if (walker.Area == Area.Hold && feet.Y > .5f) return null;
        else
        {
            var (ring, high) = walker.Area == Area.Hold ? (.34f, 1.27f) : feet.X > 80 ? (.62f, 1.37f) : (.27f, 1.24f);
            var to = Vector2.Normalize(new(feet.X - grip.X, feet.Z - grip.Z));
            at = new(grip.X + to.X * ring, grip.Y + high, grip.Z + to.Y * ring);
        }
        Invert(frame, out var back);
        at = Vector3.Transform(Vector3.Transform(at, ship), back);
        return at.Z < -.3f && Abs(at.X) < -at.Z * 1.2f ? at : null;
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
