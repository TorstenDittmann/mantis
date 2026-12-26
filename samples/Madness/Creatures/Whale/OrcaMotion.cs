using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>What the body of an orca does now, for the picture only.</summary>
/// <param name="Beat">Turns of the tail.</param><param name="Power">How far the tail swings, from 0 in a glide to 1.</param>
/// <param name="Bend">Radians that it curves to the right.</param><param name="Heave">Radians that its back arches, nose and tail down.</param>
internal readonly record struct OrcaShape(float Beat, float Power, float Jaw = 0, float Bend = 0, float Heave = 0, float Roll = 0, float Time = 0, bool Cow = false, Vector3 Look = default);

/// <summary>
/// How the body bends. A whale swims with its back: a wave runs from the chest to the flukes, up and down only, and grows on its way. The flukes come
/// after it and stand aslant against the water, the tips give way. In a turn the whole body is a bow, and the flippers steer.
/// </summary>
internal static class OrcaMotion
{
    private static Quaternion X(float r) => Quaternion.CreateFromAxisAngle(Vector3.UnitX, r);
    private static Quaternion Y(float r) => Quaternion.CreateFromAxisAngle(Vector3.UnitY, r);
    private static Quaternion Z(float r) => Quaternion.CreateFromAxisAngle(Vector3.UnitZ, r);
    // How far a place on the spine goes up and down, and the wave that is there at a moment.
    private static float Swing(float z) { float t = Max(0, z + 1.6f) / 5; return .012f + .035f * Max(0, -1.2f - z) / 1.4f + .52f * t * t; }
    private static float Wave(float z, float beat) => Swing(z) * Sin(beat * Tau - z * .80f);

    public static void Pose(Bone[] bones, in OrcaShape it)
    {
        var joint = OrcaBody.Joint; const int spine = OrcaBody.Spine, chest = OrcaBody.Chest; float power = it.Power, beat = it.Beat; Span<Quaternion> turn = stackalloc Quaternion[spine]; var bow = it.Bend; var arch = it.Heave;
        for (int i = 0; i < spine; i++)
        {
            float z = OrcaBody.Along_[i], slope = (Wave(z + .05f, beat) - Wave(z - .05f, beat)) * 10 * power, bent = Math.Clamp((z + .7f) / 2.6f, -1, 1.35f), turned = bent < 0 ? bent * .75f : bent;
            // The head stays calmer than the rest: it looks where it swims.
            if (i == 0) slope *= .6f; if (i == spine - 1) slope -= .42f * power * Cos(beat * Tau - z * .80f - .35f); turn[i] = Quaternion.Normalize(Y(bow * turned) * X(-Atan(slope) + arch * bent));
        }
        var at = new Vector3(0, Wave(joint[chest].Z, beat) * power, 0) + joint[chest]; Set(chest, at, turn[chest]);
        for (int i = chest + 1; i < spine; i++) { at += Vector3.Transform(joint[i] - joint[i - 1], Quaternion.Slerp(turn[i - 1], turn[i], .5f)); Set(i, at, turn[i]); }
        at = bones[chest].Translation; for (int i = chest - 1; i >= 0; i--) { at += Vector3.Transform(joint[i] - joint[i + 1], Quaternion.Slerp(turn[i + 1], turn[i], .5f)); Set(i, at, turn[i]); }
        // With an open mouth the skull goes back as much as a neck so short allows.
        if (it.Jaw > .01f) { var lifted = Quaternion.Normalize(bones[0].Rotation * X(.13f * it.Jaw)); Set(0, bones[0].Translation, lifted); }
        On(OrcaBody.Jaw, 0, X(-.60f * it.Jaw)); for (int s = 0; s < 2; s++)
        {
            float side = s == 0 ? -1 : 1; float calm = Sin(beat * PI + s * .4f) * .05f + .03f * Sin(it.Time * .7f + s * 2);
            // The flipper on the inside of a bow is stretched out, the other one lies against the body, and both brake when it rises.
            float outward = side * it.Bend; On(OrcaBody.Flipper + s, 1, Z(side * (.10f + calm + .22f * outward)) * X(.10f * Sin(beat * PI + .8f) + it.Roll * side * .35f - it.Heave * .5f) * Y(side * (.10f * power - .25f * outward)));
            On(OrcaBody.FlipperTip + s, OrcaBody.Flipper + s, Z(side * .10f * Sin(beat * PI - .9f + s * .4f))); On(OrcaBody.Fluke + s, OrcaBody.Tail, Z(-side * .20f * power * Cos(beat * Tau - 3.3f * .80f)));
        }
        // The fin of a bull is only skin and fat: it trembles, and in a turn its tip stays behind. A cow has a short one, bent back like a sickle.
        float sway = -.30f * it.Bend + .16f * it.Roll + .012f * Sin(it.Time * 7.3f) * (.4f + power) + .018f * Sin(it.Time * 1.9f); var small = it.Cow ? new Vector3(.8f, .50f, .78f) : Vector3.One;
        On(OrcaBody.Fin, 3, Z(sway * .3f), small); On(OrcaBody.FinTip, OrcaBody.Fin, Z(sway) * X(it.Cow ? .42f : 0), small, small);
        // Eyes follow whatever they look at, as far as they can.
        for (int s = 0; s < 2; s++) { var skull = bones[0].Rotation; var gaze = Quaternion.Identity; if (it.Look != default) { float side = s == 0 ? -1 : 1; var to = Vector3.Transform(it.Look, Quaternion.Conjugate(skull)); if (to.X * side > .05f) gaze = Y(Math.Clamp(Atan2(-to.Z * side, Abs(to.X)), -.42f, .42f) * 1) * Z(side * Math.Clamp(Atan2(to.Y, Abs(to.X)), -.32f, .32f)); } On(OrcaBody.Eye + s, 0, gaze); }

        void Set(int i, Vector3 place, Quaternion turned) => bones[i] = bones[i] with { Translation = place, Rotation = turned };
        void On(int i, int from, Quaternion more, Vector3? size = null, Vector3? along = null) { var f = bones[from]; bones[i] = bones[i] with { Translation = f.Translation + Vector3.Transform((OrcaBody.Joint[i] - OrcaBody.Joint[from]) * (along ?? Vector3.One), f.Rotation), Rotation = Quaternion.Normalize(f.Rotation * more), Scale = size ?? Vector3.One }; }
    }

    /// <summary>One orca as the picture knows it: what changes slowly in it, and the beat of the tick before.</summary>
    private sealed class Body
    {
        public readonly Bone[] Bones = [.. OrcaBody.Rest]; public readonly SkinPose?[] Poses = new SkinPose?[2]; public float Seconds = -9, Power, Bend, Heave, Beat, Yaw, Pitch, Jaw;
    }
    private static readonly ConditionalWeakTable<Orca, Body> _bodies = [];
    public static bool Cow(Orca orca) => (orca.Id[^1] & 1) == 0;
    private static void Draw(Scene scene, Orca orca, Matrix4x4 at)
    {
        var b = _bodies.GetOrCreateValue(orca); var water = OrcaWater.Of(orca); float now = water.Seconds, step = now - b.Seconds; bool fresh = step is < 0 or > .5f; b.Seconds = now; if (fresh) step = 1; float soft = 1 - Exp(-step * 4);
        // Between two ticks the beat goes on evenly.
        float beat = orca.Beat; beat -= Round(beat - b.Beat); b.Beat = fresh ? orca.Beat : b.Beat + (beat - b.Beat) * (1 - Exp(-step * 30)); if (b.Beat > 1000) b.Beat -= 1000;
        float turning = 0, tilting = 0; if (!fresh && step > 1e-4f) { turning = (orca.Yaw - b.Yaw) / step; tilting = (orca.Pitch - b.Pitch) / step; } (b.Yaw, b.Pitch) = (orca.Yaw, orca.Pitch);
        b.Power += (Math.Clamp(.12f + orca.Speed / 6.5f, .12f, 1) - b.Power) * soft; b.Bend += (Math.Clamp(turning * .75f, -.55f, .55f) - b.Bend) * soft * .6f; b.Heave += (Math.Clamp(-tilting * .55f, -.4f, .4f) - b.Heave) * soft * .6f; b.Jaw = orca.Jaw;
        Matrix4x4.Invert(at, out var back); float near = Vector3.Distance(water.Eye, at.Translation); bool cow = Cow(orca); var look = Vector3.TransformNormal(water.Eye - at.Translation, back); look -= new Vector3(0, 0, -2.5f);
        Pose(b.Bones, new(b.Beat, b.Power, b.Jaw, b.Bend, b.Heave, orca.Roll, now, cow, near < 14 ? look : default)); int kind = near < 13 ? 0 : 1; var pose = b.Poses[kind] ??= OrcaBody.Model(kind == 0).CreatePose(SkinningMode.Gpu); pose.SetLocal(b.Bones);
        int first = scene.Batches.Count; pose.AddTo(scene, (cow ? Matrix4x4.CreateScale(.86f) : Matrix4x4.Identity) * at, new(1, water.Wet, now % 1000, orca.Id[^1] * .37f % 1)); for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Id = orca.Id };
    }

    [ModuleInitializer]
    internal static void Set()
    {
        Orca.Figure = Draw;
        foreach (var (name, jaw, cow, bend, heave, near) in ((string, float, bool, float, float, bool)[])[("orca", 0, false, 0, 0, true), ("orca-bite", 1, false, 0, .1f, true), ("orca-cow", 0, true, .3f, 0, true), ("orca-turn", .15f, false, .5f, .3f, true), ("orca-far", 0, false, 0, 0, false)])
        {
            SkinPose? pose = null; var bones = OrcaBody.Rest.ToArray(); Show.Add(name, (scene, tick) => { Pose(bones, new(tick / 60f * .6f, .8f, jaw, bend, heave, bend * .4f, tick / 60f, cow)); pose ??= OrcaBody.Model(near).CreatePose(SkinningMode.Gpu); pose.SetLocal(bones); pose.AddTo(scene, (cow ? Matrix4x4.CreateScale(.86f) : Matrix4x4.Identity) * Matrix4x4.CreateTranslation(0, 1.5f, 0), new(1, .5f, tick / 60f, .3f)); }, 7);
        }
    }
}
