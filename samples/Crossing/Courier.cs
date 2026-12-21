using System.Numerics;
using Mantis.Rendering;
using Mantis.Game;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>
/// The courier: the Courtyard's traveller with a rucksack and a red scarf. The simulation drives the animator, so a tick
/// always has the same pose. The boots' contacts with the ground are read from that pose and give the footsteps.
/// </summary>
internal sealed class Courier
{
    private static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);
    private static readonly SkinnedModel Model = Files.Rig("traveller");
    private static readonly AnimatorGraph Graph = Behavior();
    private static readonly int Chest = Model.FindBone("spine_03"), Neck = Model.FindBone("neck_01"),
        Left = Model.FindBone("ball_l"), Right = Model.FindBone("ball_r");

    private readonly Animator _animator = Graph.CreateAnimator();
    // The simulation reads the current tick's pose. Drawing blends the last two ticks into a pose of its own.
    private readonly SkinPose _pose = Model.CreatePose(SkinningMode.Gpu), _drawn = Model.CreatePose(SkinningMode.Gpu);
    private Bone[] _before = new Bone[Model.Bones.Count], _bones = new Bone[Model.Bones.Count];
    private readonly Matrix4x4 _chestRest, _neckRest;
    private readonly float _soleRest;
    private bool _leftDown, _rightDown;
    private (Mesh Mesh, RenderPass Passes)[]? _dressed;

    public Courier()
    {
        // How far each bone has moved since the bind pose. Gear is placed on the standing figure and follows that.
        Invert(_pose.BoneWorld(Chest), out _chestRest);
        Invert(_pose.BoneWorld(Neck), out _neckRest);
        _soleRest = _pose.BoneWorld(Left).M42;
    }

    private static AnimatorGraph Behavior()
    {
        var run = new BlendSpace("vx", "vz", [new("idle", default), new("walk", new(0, 1.5f)), new("run", new(0, 3.4f)), new("sprint", new(0, 9.4f))]) { MatchSpeed = true };
        var crouch = new BlendSpace("vx", "vz", [new("crouch_idle", default), new("crouch", new(0, .76f))]) { MatchSpeed = true };
        Condition airborne = Condition.IsFalse("grounded"), grounded = Condition.IsTrue("grounded"), low = Condition.IsTrue("crouch"), up = Condition.IsFalse("crouch");
        return new(Model,
            [new("vx", ParameterKind.Float), new("vz", ParameterKind.Float), new("grounded", ParameterKind.Bool, 1), new("crouch", ParameterKind.Bool)],
            [new AnimatorLayer("body",
                [new("run", run), new("crouch", crouch), new("air", new ClipMotion("air"))],
                [
                    new("run", "air", .14f, airborne), new("air", "run", .16f, grounded), new("crouch", "air", .14f, airborne),
                    new("run", "crouch", .28f, low), new("crouch", "run", .32f, up)
                ])]);
    }

    public void Reset()
    {
        _animator.Reset();
        _animator.Update(0);
        _animator.Evaluate(_bones);
        _bones.CopyTo(_before, 0);
        _pose.Blend(_bones, _bones, 1);
        _leftDown = _rightDown = true;
    }

    /// <summary>Advance one tick. Returns true when a boot comes down.</summary>
    public bool Step(float speed, bool grounded, bool crouch)
    {
        _animator.SetFloat("vz", speed);
        _animator.SetBool("grounded", grounded);
        _animator.SetBool("crouch", crouch);
        _animator.Update(1 / 60f);
        (_before, _bones) = (_bones, _before);
        _animator.Evaluate(_bones);
        _pose.Blend(_bones, _bones, 1);
        bool Down(int foot, ref bool down)
        {
            float height = _pose.BoneWorld(foot).M42 - _soleRest;
            bool was = down;
            down = height < (was ? .06f : .025f);
            return down && !was && grounded && speed > .4f;
        }
        return Down(Left, ref _leftDown) | Down(Right, ref _rightDown);
    }

    /// <summary>Add the figure to the scene and the gear to the shapes. Yaw zero faces negative Z.</summary>
    public void Draw(Scene scene, Shapes s, float blend, Vector3 feet, float yaw, float speed, float seconds, float airborne)
    {
        _dressed ??= Dress();
        _drawn.Blend(_before, _bones, blend);
        // The rig faces positive Z. The gear and the scarf face negative Z, as the game does.
        var root = CreateRotationY(yaw) * CreateTranslation(feet);
        var turned = CreateRotationY(MathF.PI);
        Instance[] here = [new(turned * root, Vector4.One)];
        foreach (var (mesh, passes) in _dressed) scene.Batches.Add(new(mesh, here) { Passes = passes, Id = "courier" });

        var chest = turned * _chestRest * _drawn.BoneWorld(Chest) * turned;
        float run = Math.Clamp(speed / 4.1f, 0, 1);
        s.Transform = CreateTranslation(0, 1.2f, .2f) * chest * root;
        s.Add(Files.Mesh("rucksack"), Identity);
        var neck = CreateTranslation(0, 1.5f, .02f) * turned * _neckRest * _drawn.BoneWorld(Neck) * turned;
        Decompose(neck, out _, out var rotation, out var position);
        Scarf(s, root, new JointPose(position, rotation), run, seconds, .5f * MathF.Sin(seconds * 8) * run, airborne);
        s.Transform = Identity;
    }

    // A rig carries no images, so each part finds its textured material in the wardrobe by name.
    private (Mesh, RenderPass)[] Dress()
    {
        var looks = Files.Scene("wardrobe");
        var parts = new (Mesh, RenderPass)[_drawn.Meshes.Count];
        for (int i = 0; i < parts.Length; i++)
        {
            var name = Model.Parts[i].Name;
            var look = looks.Primitives.Single(p => p.MaterialName == name).Mesh;
            var bare = _drawn.Meshes[i];
            parts[i] = (new Mesh(bare.Vertices, bare.Indices)
            {
                Surface = look.Surface, Material = look.Material, Maps = look.Maps, Skin = bare.Skin,
                Uv1 = Array.ConvertAll(bare.Vertices, v => v.UV)
            }, look.Maps!.Alpha == AlphaMode.Blend ? RenderPass.Transparent : RenderPass.Both);
        }
        return parts;
    }

    private static void Scarf(Shapes s, Matrix4x4 root, JointPose neck, float run, float time, float swing, float jump)
    {
        const int Russet = 0xbc3420, Red = 0xe64a27, Shadow = 0x8f2018;
        s.Transform = neck.Matrix * root;
        s.Add(Files.Mesh("scarf"), Matrix4x4.Identity);

        // Fixed-length ribbons. A traveling wave delays each link behind its neighbor.
        for (int tail = 0; tail < 2; tail++)
        {
            var point = neck.Child(new(-.103f, .046f, .095f)).Position;
            int count = tail == 0 ? 13 : 8;
            for (int i = 0; i < count; i++)
            {
                float u = (float)i / count;
                float gust = time * 9 - 6 * u + 1.4f * tail;
                float sweep = -.67f + .32f * MathF.Sin(gust * .42f) - .31f * tail + .18f * swing;
                float fall = -.30f + u * (1.76f - 1.37f * run) + .28f * MathF.Sin(gust) - jump * .2f;
                var collar = Quaternion.Slerp(neck.Rotation, Quaternion.Identity, MathF.Min(1, u * 2));
                var pose = new JointPose(point, collar * Quaternion.CreateFromYawPitchRoll(sweep, fall, .5f * MathF.Cos(gust) + tail));
                s.Transform = pose.Matrix * root;
                float width = (tail == 0 ? .086f : .065f) - .019f * u;
                s.Box(0, 0, .027f, width, .022f, .064f, i == count - 2 ? Shadow : tail == 0 ? Red : Russet);
                s.Box(-width * .44f, .008f, .027f, .012f, .017f, .064f, tail == 0 ? 0xff7641 : Red);
                point = pose.Child(new(0, 0, .054f)).Position;
            }
        }
    }
}
