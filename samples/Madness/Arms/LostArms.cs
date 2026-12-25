using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// Arms that an axe took off an Old One. They fly, fall and go on feeling around in the snow for a while, because each of them has a mind of its own.
/// Everything follows from the moment of the cut, so a picture of any tick shows the same.
/// </summary>
internal sealed class LostArms
{
    private sealed record Limb(float Time, Vector3 From, Vector3 Speed, float Floor, float Lands, float Way, float Seed) { public SkinPose? Pose { get; set; } }
    private static SkinnedModel? _model;
    private readonly List<Limb> _all = []; private readonly Bone[] _bones = [.. ElderSkin.Rest];

    public void Clear() => _all.Clear();
    public void Cut(World world, Vector3 at, Vector3 way, float time)
    {
        float seed = (at.X * 13.7f + at.Z * 7.3f) % 6.28f; var side = new Vector3(-way.Z, 0, way.X) * (Sin(seed * 9) > 0 ? 1 : -1); var speed = side * 1.9f + way * 1.9f + new Vector3(0, 2.7f, 0); var end = at + speed * .7f;
        float floor = world.Level.Floor(end with { Y = at.Y }, .3f, 6).Y, fall = Max(.05f, at.Y - floor); _all.Add(new(time, at, speed, floor, (speed.Y + Sqrt(speed.Y * speed.Y + 19.62f * fall)) / 9.81f, seed * 5, seed)); if (_all.Count > 6) _all.RemoveAt(0);
    }
    public void Draw(Scene scene, float now, float cold)
    {
        foreach (var it in _all)
        {
            float t = now - it.Time; if (t < 0) continue; float flown = Min(t, it.Lands), rest = Max(0, t - it.Lands); var at = it.From + it.Speed * flown - new Vector3(0, 4.905f * flown * flown, 0); if (rest > 0) at.Y = it.Floor;
            float spin = (1 - flown / it.Lands) * Tau * 1.5f; Draw(scene, it.Pose ??= Model.CreatePose(SkinningMode.Gpu), Matrix4x4.CreateFromYawPitchRoll(0, spin * .3f, spin) * Matrix4x4.CreateRotationY(it.Way) * Matrix4x4.CreateTranslation(at), t, rest, it.Seed, cold);
        }
    }

    private static SkinnedModel Model { get { if (_model == null) { _model = new([ElderLook.Near.Parts.First(p => p.Name == "arm0")], ElderSkin.Rest, []); Stock.Passing(() => _model = null); } return _model; } }
    private void Draw(Scene scene, SkinPose pose, Matrix4x4 place, float t, float rest, float seed, float cold)
    {
        // It writhes, then only the tips feel around, then nothing.
        float life = Exp(-rest / 2.6f) + .22f * Exp(-Pow((rest - 7.5f) / .8f, 2)), tips = Exp(-rest / 6); int arm = Elderly.Arm, n = 0;
        void Put(int bone, Vector3 at, Vector3 way) { var axis = Vector3.Cross(Vector3.UnitY, way); float length = axis.Length(); _bones[bone] = _bones[bone] with { Translation = at, Rotation = length < 1e-5f ? Quaternion.Identity : Quaternion.CreateFromAxisAngle(axis / length, Atan2(length, way.Y)), Scale = Vector3.One }; }
        static Vector3 To(float turn, float up) => Vector3.Normalize(new(Cos(turn), up, Sin(turn)));
        float turn = 0; var at = new Vector3(-.32f, .055f, 0);
        for (int i = 0; i < Elderly.StalkCount; i++) { turn += .16f * Sin(seed + i * 1.3f) + .30f * life * Sin(t * 5.2f + i * .9f + seed); var way = To(turn, .25f * life * Max(0, Sin(t * 4.1f + seed)) * (i - 1)); Put(arm + i, at, way); if (i == 0) _bones[arm] = _bones[arm] with { Scale = new(.34f, 1, .34f) }; at += way * Elderly.StalkPiece; at.Y = Max(at.Y, .045f); }
        for (int b = 0; b < 5; b++)
        {
            float bend = turn + (b - 2) * .30f; var p = at; for (int k = 0; k < Elderly.BranchCount; k++) { bend += (b - 2) * .10f + .22f * life * Sin(t * 6.3f + b * 2.1f + k); var way = To(bend, (.18f * Sin(b * 2.4f + seed) + .5f * life * Sin(t * 5 + b * 1.9f)) * (1 - k * .8f)); Put(arm + Elderly.StalkCount + b * Elderly.BranchCount + k, p, way); p += way * Elderly.BranchPiece; p.Y = Max(p.Y, .022f); }
            for (int f = 0; f < 5; f++, n++)
            {
                float on = bend + (f - 2) * .24f, curl = .13f * Sin(n * 2.9f + seed); var q = p;
                for (int j = 0; j < Elderly.TendrilCount; j++) { on += curl + (.30f * life + .16f * tips * j / 3f) * Sin(t * (4 + n % 5 * .7f) + n * 1.7f - j * .8f); var way = To(on, (.8f * life + .35f * tips) * Sin(t * 3.7f + n * 2.3f - j) * (j > 0 ? 1 : .4f) - (q.Y > .1f ? .3f : 0)); Put(arm + Elderly.StalkCount + 5 * Elderly.BranchCount + n * Elderly.TendrilCount + j, q, way); q += way * Elderly.TendrilPiece; q.Y = Max(q.Y, .008f); }
            }
        }
        pose.Blend(_bones, _bones, 0); int first = scene.Batches.Count; pose.AddTo(scene, place, new(cold * .5f, .9f, 0, 1)); for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Id = "limb", Data = [Vector4.Zero] };
    }

    [ModuleInitializer]
    internal static void Turntable() { LostArms? it = null; SkinPose? pose = null; Show.Add("limb", (scene, tick) => (it ??= new()).Draw(scene, pose ??= Model.CreatePose(SkinningMode.Gpu), Matrix4x4.Identity, tick / 60f, tick / 60f, 1.2f, 0), .5f); }
}
