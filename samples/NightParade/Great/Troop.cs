using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Great;

/// <summary>
/// Thirty monkeys that come down the posts and dance in a ring. All of them do the same step in the same moment, as one: that is what is wrong with it, and it also means that one body is enough for all.
/// Only the smallest is half a step late, and the others do not look at it.
/// </summary>
internal sealed class Troop
{
    public const int Many = 30, Beat = 26;
    private readonly SatoriMotion _dances = new(TroopBody.Body), _late = new(TroopBody.Body), _climbs = new(TroopBody.Body); private readonly SkinPose?[,] _poses = new SkinPose?[3, 2]; private bool _begun;
    /// <summary>When it stops, in ticks since the first of them came over the eaves. From then on nobody moves a finger.</summary>
    public int Stops = int.MaxValue;
    private static float Dice(int i, int k) => Maker.Dice(i * 7 + k * 131, 877);

    private static readonly Vector3[] Posts = [new(-1.55f, 0, -4.0f), new(1.55f, 0, -4.0f), new(4.5f, 0, -4.0f), new(4.5f, 0, -1.35f), new(4.5f, 0, 1.35f), new(-4.5f, 0, 1.35f), new(-4.5f, 0, -1.35f), new(-4.5f, 0, -4.0f)];
    /// <summary>When the i-th begins to climb down, how long that takes, and how long it walks to its place in the ring.</summary>
    private static (float From, float Climb, float Walk) When(int i) => (i / Posts.Length * 34 + 21 * Dice(i, 1), 52 + 12 * Dice(i, 2), 40 + 10 * Dice(i, 3));
    /// <summary>Its place in the ring at a moment. The ring moves on by one step with every beat, and stands still between.</summary>
    private static (Vector3 At, float Yaw) Ring(int i, float t) { float step = t / Beat, whole = Floor(step), part = Math.Clamp((step - whole) * 1.9f, 0, 1), a = i * Tau / Many + (whole + part * part * (3 - 2 * part)) * .085f, r = Shrine.Ring + .18f * (i % 2) + .05f * (Dice(i, 4) - .5f); return (new(Sin(a) * r, .10f * Sin(part * PI), -Cos(a) * r), -a); }

    public void Tick(int t)
    {
        if (!_begun) _begun = true; else if (t > Stops) { Hold(_dances); Hold(_late); Hold(_climbs); return; }
        _dances.Tick(Step(t), t <= 1); _late.Tick(Step(t - Beat / 2), t <= 1); _climbs.Tick(Climb(t), t <= 1);
    }
    private static void Hold(SatoriMotion m) { m.Now.CopyTo(m.Was, 0); m.Face.CopyTo(m.FaceWas, 0); }

    /// <summary>The dance: down in the knees, both hands up on one side with the palms out, a hop, and the same on the other side.</summary>
    private static SatoriPose Step(int t)
    {
        float beat = t / (float)Beat, part = beat - Floor(beat); int side = (int)Floor(beat) % 2 == 0 ? 1 : -1; float hop = Sin(Math.Clamp(part * 1.9f, 0, 1) * PI), sway = side * Sin(part * PI); var p = SatoriPose.Stand;
        p.Hips = new(.05f * sway, .60f + .10f * hop, .10f); p.Waist = new(.14f * sway, 1, -.30f); p.Spine = new(.20f * sway, 1, -.42f); p.Twist = .30f * sway; p.Front = new(.35f * sway, .10f, -1); p.Tilt = .30f * sway; p.Mouth = 0; p.Lids = 1;
        p.WristL = new(-.30f + .16f * sway, 1.24f + .20f * Max(0, -sway) + .05f * hop, -.30f); p.WristR = new(.30f + .16f * sway, 1.24f + .20f * Max(0, sway) + .05f * hop, -.30f); p.AlongL = new(-.35f, 1, -.1f); p.AlongR = new(.35f, 1, -.1f); p.PalmL = p.PalmR = new(0, .1f, -1); p.CurlL = p.CurlR = .12f; p.ElbowL = new(-1, -.6f, 0); p.ElbowR = new(1, -.6f, 0);
        p.KneeL = new(-.75f, .1f, -1); p.KneeR = new(.75f, .1f, -1); p.FootL = new(-.16f, .16f * hop * (side < 0 ? 1 : 0), .04f); p.FootR = new(.16f, .16f * hop * (side > 0 ? 1 : 0), .04f); p.TurnL = p.TurnR = .5f; return p;
    }
    /// <summary>Down a post, hand under hand, with the belly to the wood. The post stands .16 m ahead of it.</summary>
    private static SatoriPose Climb(int t)
    {
        float a = t * .42f; var p = SatoriPose.Squat; float l = Sin(a), r = -l; p.Hips = new(.02f * l, .52f, .10f); p.Waist = new(0, 1, -.10f); p.Spine = new(.10f * l, 1, -.10f); p.Front = new(.55f * Sin(a * .23f), -.35f, -1); p.Tilt = 0; p.Lids = 1; p.CurlL = p.CurlR = .55f;
        p.WristL = new(-.10f, 1.18f + .16f * l, -.38f); p.WristR = new(.10f, 1.18f + .16f * r, -.38f); p.AlongL = new(.35f, .5f, -.8f); p.AlongR = new(-.35f, .5f, -.8f); p.PalmL = new(.9f, 0, -.1f); p.PalmR = new(-.9f, 0, -.1f); p.ElbowL = new(-1, -.5f, 0); p.ElbowR = new(1, -.5f, 0);
        p.FootL = new(-.13f, .16f + .14f * r, -.24f); p.FootR = new(.13f, .16f + .14f * l, -.24f); p.KneeL = new(-1, .4f, -.4f); p.KneeR = new(1, .4f, -.4f); return p;
    }

    public void Draw(Canvas canvas, float t)
    {
        if (!_begun) return; if (t > Stops) t = Stops; var near = new List<Instance>[3, 2]; for (int k = 0; k < 6; k++) near[k / 2, k % 2] = [];
        for (int i = 0; i < Many; i++)
        {
            var (from, climb, walk) = When(i); float own = t - from; if (own < 0) continue; bool small = i == 17; float size = TroopBody.Size * (small ? .66f : .90f + .20f * Dice(i, 5)); Vector3 at; float yaw; int kind; var post = Posts[i % Posts.Length]; float wall = Atan2(post.X, -post.Z);
            if (own < climb) { float down = own / climb; at = post + Vector3.Normalize(post) * -.32f + new Vector3(0, 3.1f * (1 - down), 0); yaw = -wall; kind = 2; }
            else if (own < climb + walk) { float go = (own - climb) / walk; var (to, turn) = Ring(i, from + climb + walk); var start = post + Vector3.Normalize(post) * -.32f; at = Vector3.Lerp(start, to, go) + new Vector3(0, .09f * Abs(Sin(go * PI * 3)), 0); float d = turn + wall; d -= Round(d / Tau) * Tau; yaw = -wall + d * go; kind = 0; }
            else { (at, yaw) = Ring(i, small ? t - Beat / 2 : t); kind = small ? 1 : 0; if (small) yaw += .10f; yaw += PI; }
            var place = Shrine.Middle + at; if (!canvas.Sees(place + new Vector3(0, .4f, 0), .7f, 60)) continue; int level = Vector3.Distance(place, canvas.Eye) < 1.5f ? 0 : 1; near[kind, level].Add(new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(place), new Vector4(0, .012f, 0, 0)));
        }
        Put(canvas, near, _poses, [_dances, _late, _climbs]);
    }

    /// <summary>Draw many bodies that share a few movements: which movement comes first, then how near.</summary>
    internal static void Put(Canvas canvas, List<Instance>[,] near, SkinPose?[,] poses, SatoriMotion[] moves, float shines = .5f)
    {
        var eyes = new List<Instance>();
        Span<float> face = stackalloc float[SaruLook.Small(0).Morphs.Count];
        for (int kind = 0; kind < near.GetLength(0); kind++) for (int level = 0; level < near.GetLength(1); level++)
        {
            var all = near[kind, level]; if (all.Count == 0) continue; var motion = moves[kind]; var model = SaruLook.Small(level); var pose = poses[kind, level] ??= model.CreatePose(SkinningMode.Gpu);
            var bones = new Mantis.Rendering.Bone[motion.Now.Length]; for (int i = 0; i < bones.Length; i++) bones[i] = Mantis.Rendering.Bone.Lerp(motion.Was[i], motion.Now[i], canvas.Blend);
            Shine.Add(canvas, eyes, all, bones, shines); pose.SetLocal(bones, face); int first = canvas.Scene.Batches.Count; pose.AddTo(canvas.Scene, Matrix4x4.Identity, Vector4.One); Instance[] many = [.. all]; for (int i = first; i < canvas.Scene.Batches.Count; i++) canvas.Scene.Batches[i] = canvas.Scene.Batches[i] with { Instances = many, Passes = i == canvas.Scene.Batches.Count - 1 ? RenderPass.Color : RenderPass.Both, ShadowCascades = 1 };
        }
        Shine.Draw(canvas, eyes);
    }
}
