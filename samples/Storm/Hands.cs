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
    private readonly Mesh[] _case = Models.Part("way", "case"), _torch = [Tools.Torch()];
    private readonly Mesh[] _bottle = Tools.Extinguisher(false), _spraying = Tools.Extinguisher(true);
    private readonly Mesh _glove, _overhand, _brace, _sleeve;
    private readonly Mesh _handle = Tools.Grip(), _line = Solid.Cylinder(.006f, 1, 12).Mesh.WithLinearVertexColors(new(Vector4.One, 0, .86f));
    private readonly Mesh _stop = Solid.Cylinder(.0185f, .019f, 24).Mesh.WithLinearVertexColors(new(new(.02f, .024f, .026f, 1), 0, .68f));
    private readonly Mesh[] _lamp = [.. Models.Part("way", "case-lamp").Select(m => Models.With(m, Models.Shader("glow")))];
    private static readonly Matrix4x4 Right = CreateScale(-1, 1, 1);

    public Hands()
    {
        var hand = Models.Split("way", "hand");
        var leather = Oilskins.Grain(hand.First(p => p.Material == "glove").Mesh, 142);
        _glove = Oilskins.Glove(leather, 17);
        _overhand = Oilskins.Glove(leather, 17, true);
        _brace = Oilskins.Glove(leather, 25);
        _sleeve = Oilskins.Sleeve(Oilskins.Grain(hand.First(p => p.Material == "coat").Mesh, 192));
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
    public Vector3? Append(Scene scene, ProjectGame game, in CameraPose camera, Matrix4x4 ship, float blend, bool lit, out Matrix4x4 beam)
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
        void Put(ReadOnlySpan<Mesh> meshes, Matrix4x4 m, Vector4? tint = null, bool carried = true, string? id = null)
        {
            foreach (var mesh in meshes) scene.Batches.Add(new(mesh, [new(m, tint ?? Vector4.One)]) { Passes = RenderPass.Color, FirstPerson = carried, Layers = 2, Id = id });
        }
        void Glove(Mesh mesh, Matrix4x4 pose, int side, bool carried = true)
        {
            var pivot = Vector3.Transform(Oilskins.Wrist(mesh == _overhand), pose);
            var elbow = new Vector3(side * .423f, -.51f, -.125f);
            var z = Vector3.Normalize(elbow - pivot);
            var x = Vector3.Normalize(Vector3.Cross(Vector3.TransformNormal(Vector3.UnitY, pose), z));
            var y = Vector3.Cross(z, x);
            var arm = new Matrix4x4(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, pivot.X, pivot.Y, pivot.Z, 1);
            Put([mesh], pose * frame, carried: carried, id: side < 0 ? "left-glove" : "right-glove");
            Put([_sleeve], arm * frame, carried: carried, id: side < 0 ? "left-sleeve" : "right-sleeve");
        }
        float narrow = Math.Clamp((camera.FieldOfView - 1.2f) / .37f, 0, 1);
        float step = Sin(stride) * speed;
        float clock = now.Clock - 1 + blend;
        float brace = jumped ? now.Walker.Brace : float.Lerp(before.Walker.Brace, now.Walker.Brace, blend);
        float lower = Sea.Smooth(0, .4f, brace);
        var lightGrip = CreateRotationY(PI / 2 + .085f) * CreateRotationX(.085f + .019f * step)
            * CreateTranslation(new Vector3(.24f - narrow * .115f, -.196f - narrow * .105f - .39f * lower, -.515f) - bob * .52f);
        beam = CreateRotationZ(-PI / 2) * lightGrip * frame;
        if (now.Carrying)
        {
            float taken = Sea.Smooth(0, 26, clock - now.CaseAt);
            var grip = CreateRotationY(.22f + .055f * step) * CreateRotationZ(.17f + sway.Z * .4f)
                * CreateTranslation(new Vector3(-.373f + narrow * .20f - .045f * brace, -.236f - narrow * .157f - .5f * (1 - taken) - .065f * brace, -.66f) + bob);
            var hold = CreateRotationX(.215f + .11f * Sin(stride - .7f) * speed) * grip;
            Put(_case, hold * frame);
            for (int i = -1; i <= 1; i += 2)
                Put([_stop], CreateRotationZ(PI / 2) * CreateTranslation(i * .061f, -.003f, 0) * hold * frame);
            Glove(_glove, CreateRotationX(.47f) * grip, -1);
            Put(_lamp, hold * frame, new(.2f, 3.2f, .8f, 1));
        }
        if (brace >= .4f)
        {
            if (Reach(now.Walker, ship, frame, out var anchor) is { } grip)
            {
                float reach = Sea.Smooth(.4f, 1, brace);
                grip.Translation += new Vector3(.12f, -.52f, .20f) * (1 - reach);
                // These share depth with the ship so the steel goes between thumb and fingers.
                if (anchor is { } end)
                {
                    Put([_handle], CreateRotationZ(-PI / 2) * grip * frame, carried: false);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        var start = Vector3.Transform(new Vector3(i * .065f, 0, 0), grip);
                        float spread = now.Walker.OnDeck && now.Walker.Feet.Y < Plan.Deck + .2f ? .46f : 0;
                        var tie = end + Vector3.TransformNormal(Vector3.UnitX, grip) * (i * spread);
                        var line = CreateScale(1, Vector3.Distance(start, tie), 1) * CreateRotationX(-PI / 2)
                            * CreateWorld((start + tie) / 2, tie - start, Vector3.UnitY);
                        Put([_line], line * frame, new(.79f, .37f, .042f, 1), false);
                    }
                }
                Glove(anchor.HasValue ? _glove : _brace, Right * CreateRotationX(.42f * reach) * grip, 1, false);
            }
        }
        else if (now.Stage == Stage.Fire && now.Armed)
        {
            float kick = now.Spraying ? .004f * Sin(t * 61) : 0;
            float lift = Sea.Smooth(0, 15, clock - now.BottleAt);
            var grip = CreateRotationY(.15f) * CreateRotationZ(-.19f - step * .04f)
                * CreateTranslation(new Vector3(.33f - narrow * .146f, -.224f - narrow * .14f + kick - .43f * (1 - lift + lower), -.586f) - bob * .65f);
            var bottle = CreateTranslation(-.073f, now.Spraying ? -.587f : -.592f, -.03f)
                * CreateRotationZ(.14f) * CreateRotationX(-.13f) * grip;
            Put(now.Spraying ? _spraying : _bottle, bottle * frame);
            Glove(_glove, Right * CreateRotationX(.46f) * grip, 1);
            if (now.Spraying) return Vector3.Transform(new Vector3(-.116f, .577f, .03f), bottle * frame);
        }
        else if (lit)
        {
            Put(_torch, beam, id: "torch");
            Glove(_overhand, Right * CreateRotationX(.97f) * lightGrip, 1);
        }
        return null;
    }

    /// <summary>The place of the right hand before the camera, or nothing when it is out of the picture.</summary>
    private static Matrix4x4? Reach(in Walker walker, Matrix4x4 ship, Matrix4x4 frame, out Vector3? anchor)
    {
        anchor = null;
        if (Route.Grip(walker) is not { } grip) return null;
        var feet = walker.Feet;
        Vector3 at;
        var tangent = Vector3.UnitX;
        if (walker.OnDeck && feet.Y < Plan.Deck + .2f)
        {
            // Plant the fist on the ship. Turning the head must not slide it along the rail.
            at = new(feet.X, Plan.Deck + 1.12f, 15.88f * Sign(feet.Z));
            tangent = -Sign(feet.Z) * Vector3.UnitX;
        }
        else if (walker.Area == Area.Hold && feet.Y > .5f) return null;
        else
        {
            var (ring, high) = walker.Area == Area.Hold ? (.34f, 1.25f) : feet.X > 80 ? (.62f, 1.35f) : (.27f, 1.22f);
            var delta = new Vector2(feet.X - grip.X, feet.Z - grip.Z);
            if (delta.LengthSquared() < .0001f) return null;
            // Reach to the right of the nearest point on the ring.
            var to = Vector2.Transform(Vector2.Normalize(delta), Matrix3x2.CreateRotation(-.59f));
            tangent = new(to.Y, 0, -to.X);
            at = new(grip.X + to.X * ring, grip.Y + high, grip.Z + to.Y * ring);
        }
        Invert(frame, out var back);
        var local = ship * back;
        // The playable strip extends over two metres inboard of the rail. Take
        // the short safety line when the bar itself is beyond an arm's reach.
        var across = new Vector3(at.X - feet.X, 0, at.Z - feet.Z);
        if (across.Length() > .95f)
        {
            anchor = Vector3.Transform(at, local);
            at = feet + Vector3.Normalize(across) * .63f - tangent * .04f + Vector3.UnitY * 1.39f;
        }
        at = Vector3.Transform(at, local);
        if (at.Z >= -.3f || at.X < at.Z * .67f || at.X > -at.Z * 1.4f) return null;
        // Close the palm over the actual bar rather than pointing it at the shoulder.
        var x = Vector3.TransformNormal(tangent, local);
        var y = Vector3.TransformNormal(Vector3.UnitY, local);
        var z = Vector3.Cross(x, y);
        return new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, at.X, at.Y, at.Z, 1);
    }

    private static float Clamp01(float v) => Math.Clamp(v, 0, 1);
}
