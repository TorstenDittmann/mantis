using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>The captain raises a torch, the extinguisher or a hand to brace. The case hangs below view.</summary>
internal sealed class Hands
{
    private readonly Mesh[] _torch = Tools.Torch();
    private readonly SkinPose _bottle;
    private readonly Mesh _glove, _torchGrip;
    private readonly SkinPose _sleeve, _brace;
    private readonly Mesh _handle = Tools.Grip(), _line = Solid.Cylinder(.006f, 1, 12).Mesh.WithLinearVertexColors(new(Vector4.One, 0, .86f));
    private static readonly Matrix4x4 Right = CreateScale(-1, 1, 1);

    public Hands()
    {
        var hand = Models.Split("way", "hand");
        var leather = Oilskins.Grain(hand.First(p => p.Material == "glove").Mesh, 142);
        _glove = Oilskins.Glove(leather, 17);
        _bottle = Tools.Extinguisher(Oilskins.Glove(leather, 17, lever: true));
        _torchGrip = Oilskins.TorchGrip(leather);
        _brace = Oilskins.RailGrip(leather);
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
        float step = Sin(stride) * speed;
        var lag = jumped ? Vector2.Zero : Vector2.Lerp(before.LookLag, now.LookLag, blend);
        void Glove(Mesh mesh, Matrix4x4 pose, bool carried = true, float press = 0)
        {
            var wrist = mesh == _torchGrip ? Oilskins.TorchWrist : Oilskins.Wrist + new Vector3(0, -.011f, .003f) * press;
            var pivot = Vector3.Transform(wrist, pose);
            // Solve from the wrist so contact survives a reach. The elbow tucks
            // in on a lift and moves out to take the strain when bracing.
            var shoulder = new Vector3(.205f, -.215f, carried ? .035f : -.042f);
            var pole = new Vector3((carried ? .65f : 1.15f) + .19f * step + lag.X, -1, .10f);
            var elbow = TwoBonePose.Solve(pivot, shoulder, pole, Oilskins.Forearm, Oilskins.UpperArm).Joint;
            var z = Vector3.Normalize(elbow - pivot);
            var x = Vector3.Normalize(Vector3.Cross(Vector3.TransformNormal(Vector3.UnitY, pose), z));
            var y = Vector3.Cross(z, x);
            var arm = new Matrix4x4(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, pivot.X, pivot.Y, pivot.Z, 1);
            var upper = shoulder - elbow;
            var local = Vector3.Normalize(Vector3.TransformNormal(upper, Transpose(arm)));
            var bend = Quaternion.Normalize(new(Vector3.Cross(Vector3.UnitZ, local), 1 + local.Z));
            _sleeve.SetLocal([
                new("forearm", -1, Vector3.Zero, Quaternion.Identity, Vector3.One),
                new("elbow", 0, Vector3.UnitZ * Oilskins.Forearm, bend, new(1, 1, upper.Length() / Oilskins.UpperArm))
            ]);
            Put([mesh], pose * frame, carried: carried, id: "right-glove");
            Put([_sleeve.Mesh], arm * frame, carried: carried, id: "right-sleeve");
        }
        float narrow = Math.Clamp((camera.FieldOfView - 1.2f) / .37f, 0, 1);
        float clock = now.Clock - 1 + blend;
        float brace = jumped ? now.Walker.Brace : float.Lerp(before.Walker.Brace, now.Walker.Brace, blend);
        float lower = Sea.Smooth(0, .4f, brace);
        float liftStep = Cos(stride - .7f) * speed;
        float breath = Sin(t * 2.3f);
        var lightGrip = CreateRotationX(-.12f + .09f * step + .04f * breath)
            * CreateRotationY(PI / 2 + .115f - .035f * narrow + .031f * liftStep + lag.X * .31f)
            * CreateRotationX(.081f + .024f * step - .29f * lag.Y + .014f * breath)
            * CreateTranslation(new Vector3(.23f - narrow * .127f - .08f * lag.X,
                -.182f - narrow * .097f - .39f * lower - .07f * lag.Y, -.412f + .026f * liftStep) - bob * .72f);
        beam = CreateRotationZ(-PI / 2) * lightGrip * frame;
        if (brace >= .4f)
        {
            if (Reach(now.Walker, ship, frame, out var anchor) is { } grip)
            {
                float reach = Sea.Smooth(.4f, 1, brace);
                if (anchor.HasValue) grip.Translation += new Vector3(.12f, -.52f, .20f) * (1 - reach);
                else
                {
                    // Approach from above with open fingers, then settle the
                    // palm onto the steel before closing the last two joints.
                    float lift = Sea.Smooth(.38f, .74f, brace);
                    float plant = Sea.Smooth(.66f, .94f, brace);
                    grip.Translation += new Vector3(.14f * (1 - lift), .073f * (1 - plant) - .61f * (1 - lift),
                        .21f * (1 - plant));
                    _brace.SetMorphs([1 - Sea.Smooth(.79f, 1, brace)]);
                }
                // These share depth with the ship so the steel goes between thumb and fingers.
                if (anchor is { } end)
                {
                    Put([_handle], CreateRotationZ(-PI / 2) * grip * frame, carried: false, id: "line-grip");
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
                // The wrist can roll around the bar while the fingers stay planted.
                float strain = Math.Clamp(sway.Z * .73f + .056f * breath, -.18f, .18f);
                Glove(anchor.HasValue ? _glove : _brace.Mesh, Right * CreateRotationX((.51f + strain) * reach) * grip, false);
            }
        }
        else if (now.Stage == Stage.Fire && now.Armed)
        {
            float press = Sea.Smooth(0, 1, float.Lerp(before.Press, now.Press, blend));
            float kick = press * .003f * Sin(t * 32);
            float lift = Sea.Smooth(0, 15, clock - now.BottleAt);
            var grip = CreateRotationY(-.35f + .24f * press + lag.X * .21f)
                * CreateRotationZ(-.26f + .18f * press - step * .067f)
                * CreateTranslation(new Vector3(.327f - narrow * .177f - .064f * press - .08f * lag.X,
                    -.258f - narrow * .116f + .092f * press + kick - .43f * (1 - lift + lower) - .07f * lag.Y,
                    -.493f - .095f * press + .034f * liftStep) - bob * .84f);
            var bottle = CreateTranslation(-.073f, -.592f, -.03f)
                * CreateRotationZ(.14f) * CreateRotationX(-.13f) * grip;
            _bottle.SetMorphs([press]);
            for (int i = 0; i + 1 < _bottle.Meshes.Count; i++) Put([_bottle.Meshes[i]], bottle * frame);
            Glove(_bottle.Meshes[^1], Right * CreateRotationX(.29f) * grip, press: press);
            if (now.Spraying) return Vector3.Transform(new Vector3(-.116f, .577f, .03f), bottle * frame);
        }
        else if (lit)
        {
            Put([_torch[0]], beam, id: "torch");
            Put([_torch[1]], beam, id: "switch");
            Glove(_torchGrip, lightGrip);
        }
        return null;
    }

    /// <summary>The captain leans the torso towards a distant grip as the knees bend.</summary>
    public static Vector3 Lean(in Walker walker)
    {
        if (Bar(walker) is not { } bar) return default;
        var to = (bar.At - walker.Feet) with { Y = 0 };
        float length = to.Length();
        return length > .56f ? to * (Min(.24f, length - .56f) / length) : default;
    }

    private static (Vector3 At, Vector3 Tangent)? Bar(in Walker walker)
    {
        if (Route.Grip(walker) is not { } grip) return null;
        var feet = walker.Stance ?? walker.Feet;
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
        return (at, tangent);
    }

    /// <summary>The place of the right hand before the camera, or nothing when it is out of the picture.</summary>
    private static Matrix4x4? Reach(in Walker walker, Matrix4x4 ship, Matrix4x4 frame, out Vector3? anchor)
    {
        anchor = null;
        if (Bar(walker) is not { } bar) return null;
        var (at, tangent) = bar;
        var feet = walker.Stance ?? walker.Feet;
        Invert(frame, out var back);
        var local = ship * back;
        // The playable strip extends over two metres inboard of the rail. Take
        // the short safety line when the bar itself is beyond an arm's reach.
        var across = new Vector3(at.X - feet.X, 0, at.Z - feet.Z);
        if (across.Length() > .95f)
        {
            anchor = Vector3.Transform(at, local);
            at = feet + Vector3.Normalize(across) * .79f - tangent * .04f + Vector3.UnitY * 1.39f;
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
