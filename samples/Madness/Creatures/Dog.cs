using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// A sledge dog. Acts: "sit", "lie", "sleep", "bark", "growl", "howl", "fear", "eat", "sniff", "pull", "listen" (with its head on one side), "greet", "play",
/// "hang" (in the air, its legs hang and kick; put its feet about .56 below its chest), "bite", "snap" and "dead". It walks, trots and gallops by itself, as fast as it is moved. The dog named "juno" is Juno: white with rust patches,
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
        // Nobody told it anything: it sits, lies down, sniffs, listens, and turns a little to where it likes to look. Only the picture knows, the rules see it stand.
        bool free = Doing == null && !Foe && !Dead && Speed < .05f && Arrived && Whom == null; _still = free ? _still + 1 : 0; if (_still > 50 && far > 3.4f) { int turn = (world.Tick + _seed * 97) / (430 + _seed % 5 * 60); if (turn != _turned) (_turned, _mood, _began) = (turn, Moods[(turn * 7 + _seed) % Moods.Length], 0); _began++; } else (_mood, _turned) = (null, -1);
        float lean = _still > 50 ? ((_seed * 13 + Math.Max(0, _turned) * 5) % 11 - 5) * .11f : 0; _lean += (lean - _lean) * .03f;
        _motion.Tick(new(Feet, Yaw + _lean, _mood ?? Doing, _mood != null ? _began : Since, watch, Dead, far < 4 ? Fond : 0), at => world.Level.Floor(at, .5f, 1));
    }
    public override float Hurt(World world, in Hit hit) { float felt = base.Hurt(world, hit); _motion.Jolt(hit.Way); _blood = Math.Min(1, _blood + .5f); return felt; }

    private static readonly string?[] Moods = [null, "sit", "lie", null, "sniff", "sit", "listen", "lie", null, "sit"]; private string? _mood; private int _still, _turned = -1, _began; private float _lean;

    // ---- How it looks

    private readonly HoundMotion _motion = new(Seed(id), id == "juno" ? 0 : 1 + Seed(id) / 5 % 3); private readonly SkinPose?[] _poses = new SkinPose?[4]; private float _blood;

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        var (from, to) = (_motion.PlaceBefore, _motion.Place); var at = Vector3.Lerp(from.At, to.At, sight.Blend); float far = Vector3.Distance(at, sight.Eye), turn = to.Turn - from.Turn; if (far > 700) return; turn -= MathF.Round(turn / MathF.Tau) * MathF.Tau;
        // A dog that runs is seen from behind and in motion, so its longest fur is only for the one at the knee.
        int kind = far < (Vector3.Distance(from.At, to.At) > .03f ? 1.7f : 3.4f) ? 0 : far < 11 ? 1 : far < 34 ? 2 : 3; var pose = _poses[kind] ??= (kind == 0 ? HoundLook.Near : kind == 1 ? HoundLook.Middle : kind == 2 ? HoundLook.Far : HoundLook.Speck).CreatePose(SkinningMode.Gpu); pose.Blend(_motion.Before, _motion.Bones, sight.Blend); int first = scene.Batches.Count;
        pose.AddTo(scene, Matrix4x4.CreateRotationY(-(from.Turn + turn * sight.Blend)) * Matrix4x4.CreateTranslation(at), new(Coat, _blood * .98f + MathF.Floor(Math.Clamp(_motion.Dread, 0, 1) * 8), Snow, _seed * .37f % 1)); for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Id = Id };
        // Gedney's mother has knitted it for him.
        if (Id == "juno" && far < 60) Knitted.On(scene, _motion, sight.Blend, Matrix4x4.CreateRotationY(-(from.Turn + turn * sight.Blend)) * Matrix4x4.CreateTranslation(at));
    }
}
