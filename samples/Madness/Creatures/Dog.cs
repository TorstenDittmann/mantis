using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// A sledge dog. Acts: "sit", "lie", "sleep", "bark", "growl", "howl", "fear", "eat", "sniff", "pull", "listen" (with its head on one side), "greet", "play",
/// "bite", "snap" and "dead". It walks, trots and gallops by itself, as fast as it is moved. The dog named "juno" is Juno: white with rust patches,
/// one dark ear, a dark ring around her brown left eye, and a blue right eye.
/// </summary>
internal sealed class Dog(string id, Vector3 feet, float yaw = 0) : Being(id, feet, yaw)
{
    public override float Tall => .82f;
    public override float Girth => .28f;
    public override Style Style => Style.Dog;
    protected override (float, Vector3) Grey => (.35f, new(.36f, .33f, .30f));
    private static int Seed(string id) { int h = 11; foreach (char c in id) h = (h * 31 + c) % 9973; return h; }
    private readonly int _seed = Seed(id);

    /// <summary>0 is Juno's. The others: 1 wolf grey, 2 black and white, 3 brown, 4 nearly black, 5 cream.</summary>
    public int Coat { get; init; } = id == "juno" ? 0 : 1 + Seed(id) % 5;
    /// <summary>How glad it is to see the player who comes near, from 0 to 1. The others are polite.</summary>
    public float Fond { get; set; } = id == "juno" ? 1 : .25f;
    /// <summary>What it looks at. Without it, it looks at the player who comes near.</summary>
    public Vector3? Watch { get; set; }
    /// <summary>How much snow lies in its fur, from 0 to 1.</summary>
    public float Snow { get; set; }

    public override void Tick(World world)
    {
        base.Tick(world); var eye = world.Hero.Eye; float far = Length(eye - Head); Vector3? watch = Watch ?? (far < 7 ? eye : null);
        _motion.Tick(new(Feet, Yaw, Doing, Since, watch, Dead, far < 4 ? Fond : 0), at => world.Level.Floor(at, .5f, 1));
    }
    public override float Hurt(World world, in Hit hit) { float felt = base.Hurt(world, hit); _motion.Jolt(hit.Way); _blood = Math.Min(1, _blood + .5f); return felt; }

    // ---- How it looks

    private readonly HoundMotion _motion = new(Seed(id)); private readonly SkinPose?[] _poses = new SkinPose?[3]; private float _blood;

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        var (from, to) = (_motion.PlaceBefore, _motion.Place); var at = Vector3.Lerp(from.At, to.At, sight.Blend); float far = Vector3.Distance(at, sight.Eye), turn = to.Turn - from.Turn; if (far > 700) return; turn -= MathF.Round(turn / MathF.Tau) * MathF.Tau;
        int kind = far < 3.4f ? 0 : far < 18 ? 1 : 2; var pose = _poses[kind] ??= (kind == 0 ? HoundLook.Near : kind == 1 ? HoundLook.Middle : HoundLook.Far).CreatePose(SkinningMode.Gpu); pose.Blend(_motion.Before, _motion.Bones, sight.Blend); int first = scene.Batches.Count;
        pose.AddTo(scene, Matrix4x4.CreateRotationY(-(from.Turn + turn * sight.Blend)) * Matrix4x4.CreateTranslation(at), new(Coat, _blood, Snow, _seed * .37f % 1)); for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Id = Id };
    }
}
