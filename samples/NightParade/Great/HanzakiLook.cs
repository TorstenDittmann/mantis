using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Coast;
using B = MantisProject.Great.HanzakiBones;

namespace MantisProject.Great;

using Bone = Mantis.Rendering.Bone;

/// <summary>
/// How the giant salamander holds itself. It gets a line of thirteen points on the ground, the neck first, and hangs itself on them. Its feet stay where they stand until the body has gone too far, and then they step, two that lie across at a time.
/// </summary>
internal sealed class HanzakiMotion
{
    public readonly Bone[] Now = new Bone[B.Count], Was = new Bone[B.Count]; public SkinPose?[] Bodies = new SkinPose?[3];
    private readonly Vector3[] _foot = new Vector3[4], _from = new Vector3[4], _to = new Vector3[4]; private readonly float[] _step = [1, 1, 1, 1]; private int _age;
    // The same on every machine: what one hits hangs on this.
    private static float Sin(float a) => Exact.SinCos(a).Sin; private static Quaternion Around(Vector3 axis, float angle) { var (sin, cos) = Exact.SinCos(angle * .5f); return new(axis * sin, cos); }
    private static float Lifts(int i) { float x = MathF.Max(0, 1 - i / 5f); return x * MathF.Sqrt(MathF.Sqrt(x)) * (.96f + .04f * x); } private static float Rises(int i) => 1 / (1 + (i - 5) * (i - 5) / 9f);
    /// <summary>How far the mouth is open (0 to 1), where the head looks beside the neck (to the right, up), how much it swims, and how high it carries its breast.</summary>
    public float Open, Side, Up, Swims, Rears, Rolls, Carries;
    private static Quaternion Facing(Vector3 way, Vector3 up) { var back = -Vector3.Normalize(way); var over = Vector3.Cross(up, back); if (over.LengthSquared() < 1e-5f) over = Vector3.Cross(MathF.Abs(back.Y) < .9f ? Vector3.UnitY : Vector3.UnitX, back); var x = Vector3.Normalize(over); var y = Vector3.Cross(back, x); return Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, back.X, back.Y, back.Z, 0, 0, 0, 0, 1)); }

    /// <param name="line">Where its belly lies, the neck first, in the measures of its place.</param>
    /// <param name="ups">Which way is away from its belly there. Not needed on level ground.</param>
    /// <param name="ground">How high the ground is under a foot.</param>
    public void Tick(ReadOnlySpan<Vector3> line, ReadOnlySpan<Vector3> ups, Func<Vector3, float> ground, bool cut)
    {
        Now.CopyTo(Was, 0); _age++; float breath = .034f * Sin(_age * .035f);
        for (int i = 0; i < B.Pieces; i++)
        {
            var way = line[Math.Max(0, i - 1)] - line[Math.Min(B.Pieces - 1, i + 1)]; if (way.LengthSquared() < 1e-6f) way = -Vector3.UnitZ; way = Vector3.Normalize(way); float z = B.First + i * B.Each, rears = Rears * Lifts(i), wide = 1 + breath * Exp(i); var up = ups.Length > 0 ? ups[i] : Vector3.UnitY; var turn = Facing(way + new Vector3(0, .55f * Rears * (i < 5 ? 1 - i / 5f : 0), 0), up); if (Rolls != 0) turn = turn * Around(Vector3.UnitZ, Rolls * Math.Clamp(1.3f - MathF.Abs(i - 5) * .16f, 0, 1)); Now[i] = new($"z{i}", -1, line[i] + up * B.High(z) + new Vector3(0, .95f * rears + .25f * MathF.Abs(Rolls) * Rises(i), 0), turn, new(wide, wide, 1));
        }
        static float Exp(int i) => 1 / (1 + (i - 4) * (i - 4) / 7f);
        if (Carries > 0) for (int i = 0; i < 3; i++) Now[i] = Now[i] with { Translation = Now[i].Translation + new Vector3(0, Carries * (i == 0 ? .62f : i == 1 ? .36f : .12f), 0), Rotation = Quaternion.Normalize(Now[i].Rotation * Around(Vector3.UnitX, .38f * Carries * (1 - i * .3f))) }; var neck = Now[0]; var head = Around(Vector3.UnitY, -Side) * Around(Vector3.UnitX, Up + .34f * Open) * Around(Vector3.UnitZ, .12f * Side); var skull = neck.Rotation * Around(Vector3.UnitX, -.38f * Carries) * head; var at = neck.Translation + new Vector3(0, .24f * Carries, 0) + new Vector3(0, .34f * Open * (1 - Rears), 0) + Vector3.Transform(B.Nape - B.Bind[0].At, neck.Rotation); var press = new Vector3(1 - .17f * Carries, 1, 1); Now[B.Skull] = new("z13", -1, at, skull, press);
        Now[B.Jaw] = new("z14", -1, at + Vector3.Transform(B.Hinge - B.Nape, skull), skull * Around(Vector3.UnitX, -.80f * Open), press);
        float full = Carries * (1 + 1.6f * breath); Now[B.Collar] = new("z27", -1, at, skull, Carries < .02f ? new(.001f) : new(Carries * (1 + .3f * breath), full, .5f + .5f * full));
        // The gills fan out when it opens its mouth, breathe a little, lie back when it swims, and are not there while the bell sits on them.
        for (int k = 0; k < 2; k++) { float s = k * 2 - 1, fan = .30f * Open + .07f * Sin(_age * .045f + k * .7f); Now[B.Gill + k] = new($"z{B.Gill + k}", -1, at + Vector3.Transform(B.Bind[B.Gill + k].At - B.Nape, skull), skull * Around(Vector3.UnitY, s * (fan * .8f - .75f * Swims)) * Around(Vector3.UnitZ, s * fan * .5f), new(MathF.Max(.001f, 1 - 1.6f * Carries))); }
        for (int k = 0; k < 4; k++)
        {
            var (a, b, c) = B.Limb(k); int bone = (int)MathF.Round((a.Z - B.First) / B.Each); var on = Now[bone]; Vector3 Of(Vector3 p) => on.Translation + Vector3.Transform(p - B.Bind[bone].At, on.Rotation); var hip = Of(a); var rest = Of(c); float steep = MathF.Abs(Vector3.Transform(Vector3.UnitZ, on.Rotation).Y), swim = MathF.Max(Swims, Math.Clamp(steep * 2.4f - .7f, 0, 1)); if (swim < .5f) rest.Y = ground(rest) + .07f;
            if (cut) { _foot[k] = _to[k] = rest; _step[k] = 1; } int other = 3 - k; float off = Vector3.Distance(_foot[k] with { Y = 0 }, rest with { Y = 0 });
            if (_step[k] >= 1 && (off > .34f && _step[other ^ 1] >= .6f && _step[k ^ 1] >= .6f || off > .85f)) { _from[k] = _foot[k]; _step[k] = 0; }
            if (_step[k] < 1) { _step[k] = MathF.Min(1, _step[k] + 1 / 17f); var ahead = rest + (rest - _from[k]) with { Y = 0 } * .45f; ahead.Y = rest.Y; _to[k] = ahead; float t = Easing.Smooth(_step[k]); _foot[k] = Vector3.Lerp(_from[k], _to[k], t) + new Vector3(0, .17f * Sin(t * MathF.PI), 0); }
            // While it swims the legs lie along the body.
            var laid = Of(new(a.X * 1.30f, a.Y - .10f, a.Z + .72f)); var foot = Vector3.Lerp(_foot[k], laid, swim); if (swim > .8f) _foot[k] = foot with { Y = rest.Y };
            float u = B.Upper(k), l = B.Lower(k); var to = foot - hip; float d = Math.Clamp(to.Length(), .1f, (u + l) * .995f); to = Vector3.Normalize(to); foot = hip + to * d; float along = (u * u - l * l + d * d) / (2 * d), high = MathF.Sqrt(MathF.Max(0, u * u - along * along)); var bend = Vector3.Transform(new Vector3(MathF.Sign(a.X) * .35f, 1, k < 2 ? .25f : -.35f), on.Rotation); bend -= to * Vector3.Dot(bend, to); if (bend.LengthSquared() < 1e-5f) bend = Vector3.Cross(to, Vector3.Transform(Vector3.UnitX, on.Rotation)) + new Vector3(0, 1e-3f, 0); bend = Vector3.Normalize(bend); var knee = hip + to * along + bend * high;
            var right = Vector3.Transform(new Vector3(0, -.8f * swim, 1 - .5f * swim), on.Rotation); var (p0, q0) = ApeBones.Frame(hip, knee, right); var (p1, q1) = ApeBones.Frame(knee, foot, right); Now[B.Leg + k * 3] = new($"z{B.Leg + k * 3}", -1, p0, q0, Vector3.One); Now[B.Leg + k * 3 + 1] = new($"z{B.Leg + k * 3 + 1}", -1, p1, q1, Vector3.One); var flat = Vector3.Transform(-Vector3.UnitZ, on.Rotation) with { Y = -.05f - .5f * swim - .5f * (_step[k] < 1 ? Sin(_step[k] * MathF.PI) : 0) }; Now[B.Leg + k * 3 + 2] = new($"z{B.Leg + k * 3 + 2}", -1, foot, Facing(flat, Vector3.UnitY), Vector3.One);
        }
        if (cut) Now.CopyTo(Was, 0);
    }
}

/// <summary>The model of the giant salamander, read when somebody first comes near, and the turntable.</summary>
internal static class HanzakiLook
{
    private static readonly string[] Names = ["near", "middle", "far"]; private static readonly SkinnedModel?[] Models = new SkinnedModel?[3]; private static readonly Lock Making = new();
    /// <summary>How the bell sits: like a hood, its crown behind and above the neck, so that one looks into its mouth, and in there something wet shines.</summary>
    public static readonly Matrix4x4 Worn = Matrix4x4.CreateRotationX(1.20f) * Matrix4x4.CreateTranslation(0, .02f, -1.52f);
    public static IEnumerable<Action> Parts() { for (int l = 0; l < 3; l++) { int level = l; yield return () => Body(level); } }
    public static SkinnedModel Body(int level)
    {
        if (Models[level] is { } made) return made;
        lock (Making)
        {
            if (Models[level] is { } other) return other; var look = Assets.Load(typeof(ProjectGame).Assembly).Surface("great_hanzaki").CreateMaterial(new PbrMaterial(Vector4.One, 0, .4f) { Scatter = new(.16f, .06f, .04f), ScatterDepth = .012f }, new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.None });
            using var file = Assets.Open(typeof(ProjectGame).Assembly, $"Great/hanzaki-{Names[level]}.cast") ?? throw new InvalidDataException("What lies under the bell is missing under Assets/Great. Run Art/recipes.cs.");
            return Models[level] = new([.. Cast.Load(file).Select(p => p.Part(B.At, p.Name == "shade" ? null : look, null))], B.Rest, []);
        }
    }
    /// <summary>Put it into the picture between its last two ticks. <paramref name="place"/> is where the measures of its line begin. With <paramref name="bell"/> its head is in the bell.</summary>
    public static void Draw(Canvas canvas, HanzakiMotion motion, Matrix4x4 place, bool bell, float water = -99, float angry = 0, int? detail = null)
    {
        var middle = Vector3.Transform(motion.Now[4].Translation, place); if (!canvas.Sees(middle, 6, 200)) return; float far = Vector3.Distance(middle, canvas.Eye); int level = detail ?? (far < 9 ? 0 : far < 22 ? 1 : 2); var pose = motion.Bodies[level] ??= Body(level).CreatePose(SkinningMode.Gpu); var bones = new Bone[B.Count]; for (int i = 0; i < bones.Length; i++) bones[i] = Bone.Lerp(motion.Was[i], motion.Now[i], canvas.Blend);
        pose.SetLocal(bones, []); int first = canvas.Scene.Batches.Count; pose.AddTo(canvas.Scene, place, new(water, angry, 0, 0)); int last = canvas.Scene.Batches.Count - 1; for (int i = first; i <= last; i++) canvas.Scene.Batches[i] = canvas.Scene.Batches[i] with { Passes = i == last ? RenderPass.Shadow : RenderPass.Color };
        if (bell) Sunken.Lid.Draw(canvas, HanzakiLook.Worn * Matrix4x4.CreateFromQuaternion(bones[B.Skull].Rotation) * Matrix4x4.CreateTranslation(bones[B.Skull].Translation) * place, moves: true);
    }
    /// <summary>"hanzaki" lies, "hanzaki-gapes" opens its mouth, "hanzaki-bell" wears the bell, "hanzaki-rears" lifts its throat.</summary>
    public static void Show()
    {
        foreach (string name in (string[])["hanzaki", "hanzaki-gapes", "hanzaki-bell", "hanzaki-rears"]) for (int l = 0; l < 3; l++)
        {
            int level = l; HanzakiMotion? shown = null; MantisProject.Show.Add(l == 0 ? name : $"{name}-level{l}", canvas =>
            {
                if (shown == null) { shown = new() { Open = name == "hanzaki-gapes" ? 1 : name == "hanzaki-rears" ? .35f : .03f, Rears = name == "hanzaki-rears" ? 1 : 0, Up = name == "hanzaki-gapes" ? .25f : 0, Carries = name == "hanzaki-bell" ? 1 : 0 }; var line = new Vector3[B.Pieces]; for (int i = 0; i < line.Length; i++) line[i] = new(.34f * MathF.Sin(i * .62f) * MathF.Min(1, i / 4f), 0, B.First + .3f + i * B.Each * .97f); shown.Tick(line, [], _ => 0, true); }
                Draw(canvas, shown, Matrix4x4.CreateRotationY(MathF.PI), name == "hanzaki-bell", detail: level);
            });
        }
    }
}
