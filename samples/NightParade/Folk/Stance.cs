using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Folk;
using Bone = Mantis.Rendering.Bone;

/// <summary>
/// A body whose limbs somebody else sets, for whoever fights, staggers or falls. All places are those of somebody who stands at zero, looks along +Z and is a metre and a half tall: +X is their left. First the back and the hips, then the arms and legs, since a hand goes to where it is asked to from wherever the shoulder is by then.
/// </summary>
internal readonly struct Stance(SkinnedModel model, Bone[] bones, Stance.Fists fists)
{
    public sealed class Fists { public float Left, Right; }
    private int B(string name) => model.FindBone(name);
    private static Quaternion Angle(float turn, float bow, float roll) => Quaternion.CreateFromYawPitchRoll(turn, bow, roll);

    /// <summary>Turns "spine", "chest", "neck" or "head" on top of what they do already: to the left, forward, and over to the right side.</summary>
    public Stance Bend(string bone, float turn, float bow = 0, float roll = 0) { int b = B(bone); bones[b] = bones[b] with { Rotation = bones[b].Rotation * Angle(turn, bow, roll) }; return this; }
    /// <summary>The middle of the body, and all of it with it: how far it moves, and how it turns. Somebody who lies on the back has a bow of -PI / 2 and hips .11 above the ground, which is .72 or so below where they were.</summary>
    public Stance Hips(Vector3 by, float turn = 0, float bow = 0, float roll = 0) { int b = B("hips"); bones[b] = bones[b] with { Translation = bones[b].Translation + by, Rotation = bones[b].Rotation * Angle(turn, bow, roll) }; return this; }
    /// <summary>Only a share of what is done, from 0 for none of it to 1.</summary>
    public Stance Part(float much, Action<Stance> does)
    {
        Bone[] was = [.. bones]; float left = fists.Left, right = fists.Right; does(this); if (much >= 1) return this;
        for (int i = 0; i < was.Length; i++) bones[i] = bones[i] with { Rotation = Quaternion.Slerp(was[i].Rotation, bones[i].Rotation, much), Translation = Vector3.Lerp(was[i].Translation, bones[i].Translation, much) };
        (fists.Left, fists.Right) = (float.Lerp(left, fists.Left, much), float.Lerp(right, fists.Right, much)); return this;
    }
    /// <summary>Where a bone is now.</summary>
    public Vector3 At(string bone) => Likeness.Worlds(bones)[B(bone)].Translation;

    /// <summary>A closed hand round something.</summary>
    /// <param name="at">The middle of what it holds.</param>
    /// <param name="tip">Where that points on the side of the thumb.</param>
    /// <param name="fingers">About where the knuckles go.</param>
    /// <param name="elbow">Where the elbow goes. Nothing for down and a little out.</param>
    public Stance Hold(bool left, Vector3 at, Vector3 tip, Vector3 fingers, float closed = 1, Vector3? elbow = null)
    {
        tip = Vector3.Normalize(tip); fingers = Vector3.Normalize(fingers - tip * Vector3.Dot(fingers, tip)); var palm = left ? Vector3.Cross(fingers, tip) : Vector3.Cross(tip, fingers); return Arm(left, at - palm * .0195f - fingers * .0675f, fingers, palm, closed, elbow);
    }
    /// <summary>A hand at a place: where the wrist is, where the fingers point, where the palm looks, and how far it is closed.</summary>
    public Stance Arm(bool left, Vector3 wrist, Vector3 fingers, Vector3 palm, float closed = 0, Vector3? elbow = null)
    {
        string side = left ? ".L" : ".R"; if (left) fists.Left = closed; else fists.Right = closed; var (lay, look, _) = Likeness.Lay(false, left);
        return Limb("arm" + side, "elbow" + side, "hand" + side, wrist, elbow ?? new Vector3(left ? .5f : -.5f, -1, -.35f), Likeness.Turned(Vector3.Normalize(fingers), palm) * Quaternion.Inverse(Likeness.Turned(Vector3.Normalize(lay), look)));
    }
    /// <summary>A foot at a place: where the ankle is (about .06 above a foot that stands), where the knee goes, where the toes point, and where the sole looks.</summary>
    public Stance Leg(bool left, Vector3 ankle, Vector3 knee, Vector3 toes, Vector3? sole = null)
    {
        string side = left ? ".L" : ".R"; return Limb("thigh" + side, "knee" + side, "foot" + side, ankle, knee, Likeness.Turned(Vector3.Normalize(toes), sole ?? -Vector3.UnitY) * Quaternion.Inverse(Likeness.Turned(Vector3.UnitZ, -Vector3.UnitY)) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -Sandals.Flat));
    }
    /// <summary>Somebody who sits on the heels and comes up from them: the shins stay on the ground, and the hips go up over the knees. From 0 for sitting to 1.</summary>
    public Stance Rise(float much)
    {
        var now = Likeness.Worlds(bones); Matrix4x4 left = now[B("foot.L")], right = now[B("foot.R")]; Hips(new(0, .225f * much, .12f * much)); static Quaternion Lies(Matrix4x4 m) => Quaternion.CreateFromRotationMatrix(m);
        Limb("thigh.L", "knee.L", "foot.L", left.Translation, new(.12f, -.75f, 1), Lies(left)); return Limb("thigh.R", "knee.R", "foot.R", right.Translation, new(-.12f, -.75f, 1), Lies(right));
    }
    private Stance Limb(string upper, string middle, string end, Vector3 to, Vector3 pole, Quaternion lies)
    {
        int u = B(upper), m = B(middle), e = B(end); var now = Likeness.Worlds(bones); var a = now[u].Translation; Vector3 first = bones[m].Translation, second = bones[e].Translation; float l1 = first.Length(), l2 = second.Length();
        var way = to - a; float far = Math.Clamp(way.Length(), .05f, (l1 + l2) * .995f); way = Vector3.Normalize(way); float cos = Math.Clamp((l1 * l1 + far * far - l2 * l2) / (2 * l1 * far), -1, 1); pole -= way * Vector3.Dot(pole, way); pole = pole.LengthSquared() < 1e-6f ? Vector3.UnitZ : Vector3.Normalize(pole);
        var bend = a + (way * cos + pole * Sqrt(Max(0, 1 - cos * cos))) * l1; var root = Quaternion.CreateFromRotationMatrix(now[bones[u].Parent]); var one = Likeness.Between(first, bend - a); var two = Likeness.Between(second, a + way * far - bend);
        bones[u] = bones[u] with { Rotation = Quaternion.Inverse(root) * one }; bones[m] = bones[m] with { Rotation = Quaternion.Inverse(one) * two }; bones[e] = bones[e] with { Rotation = Quaternion.Inverse(two) * lies }; return this;
    }
}

internal sealed partial class Likeness
{
    /// <summary>What somebody else does with this body, after the walk and before the head turns.</summary>
    public Action<Stance>? Stands { get; set; }
    /// <summary>How far somebody who sits has come up from the heels.</summary>
    public float Rises { get; set; }
    /// <summary>Where the hips are, as Back is for the shoulders: something that was made for a body standing at zero lies there right.</summary>
    public Matrix4x4 Waist { get; private set; }
    /// <summary>Where a scabbard goes through the belt, on the left side in front.</summary>
    public static readonly Vector3 Sash = new(.112f, .925f, .062f);
    private readonly Stance.Fists _fists = new();
    private void Stood(SkinnedModel model, Bone[] bones) { (_fists.Left, _fists.Right) = (_left, _right); Stands!(new(model, bones, _fists)); (_left, _right) = (_fists.Left, _fists.Right); }

    private static void Stances(Action<Canvas, float, float> under)
    {
        // Three ways to stand, for whoever makes more of them: the middle guard, on one knee, and on the back.
        foreach (var (name, pose) in new (string, Action<Stance>)[]
        {
            ("guard", s => s.Hips(new(0, -.06f, 0), -.35f).Bend("chest", .25f, .04f).Leg(true, new(.10f, .06f, -.20f), new(.3f, 0, 1), new(.5f, 0, .85f)).Leg(false, new(-.09f, .06f, .22f), Vector3.UnitZ, Vector3.UnitZ).Hold(false, new(-.01f, .86f, .30f), new(0, .42f, .90f), new(.55f, -.45f, .5f)).Hold(true, new(.01f, .80f, .20f), new(0, .42f, .90f), new(-.55f, -.45f, .5f))),
            ("knee", s => s.Hips(new(0, -.36f, 0), 0, .10f).Leg(true, new(.09f, .06f, .24f), new(.2f, .2f, 1), Vector3.UnitZ).Leg(false, new(-.10f, .07f, -.36f), new(-.1f, -.6f, 1), new(0, -.9f, .3f), new(0, -.3f, -.9f)).Hold(false, new(-.20f, .62f, .28f), new(0, 1, .1f), new(.4f, 0, .9f))),
            ("back", s => s.Hips(new(0, -.66f, 0), 0, -PI / 2).Bend("chest", 0, .10f).Bend("neck", .3f, .2f).Arm(true, new(.42f, .05f, -.30f), new(.8f, 0, -.5f), Vector3.UnitY, .3f).Arm(false, new(-.34f, .05f, .02f), new(-.5f, 0, .8f), Vector3.UnitY, .4f).Leg(true, new(.14f, .08f, .60f), Vector3.UnitY, new(.4f, .9f, .1f), Vector3.UnitZ).Leg(false, new(-.10f, .08f, .52f), new(-.3f, 1, 0), new(-.4f, .9f, .1f), Vector3.UnitZ))
        }) foreach (string who in (string[])["sakon", "yahei", "rintaro"]) Show.Add($"{who}-{name}", c => { under(c, 1.3f, name == "back" ? -.9f : -.2f); People.Draw(c, new(who + "/stance", default, Vector3.UnitZ, Holds: true, Stance: pose)); });
    }
}
