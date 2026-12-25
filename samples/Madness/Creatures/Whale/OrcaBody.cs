using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The body of the orca that <see cref="Orca"/> moves: 7.5 metres, nose toward -Z, an old bull with a fin as high as a man and the marks of other
/// teeth on him. The vertex color says where a point lies on the resting body, so that the black and white are drawn sharp however near one is.
/// </summary>
internal static class OrcaBody
{
    private const int Chest = 0, Head = 1, Jaw = 2, Waist = 3, Stalk = 4, Fluke = 5, Flipper = 6, Fin = 8, Bones = 9;
    private static readonly Vector3[] Joint = [new(0, .05f, -.7f), new(0, .06f, -2.2f), new(0, -.10f, -2.36f), new(0, .05f, .8f), new(0, .06f, 2.0f), new(0, .05f, 3.12f), new(-.58f, -.42f, -1.72f), new(.58f, -.42f, -1.72f), new(0, .85f, .25f)];
    private static readonly int[] Parent = [-1, Chest, Head, Chest, Waist, Stalk, Chest, Chest, Chest];
    private static readonly Bone[] Rest = [.. Joint.Select((j, i) => new Bone($"o{i}", -1, j, Quaternion.Identity, Vector3.One))];
    private const bool Flip = true;
    private static Vector3 Side(Vector3 v, int side) => side == 0 ? v with { X = -v.X } : v;

    // The outline from the nose to the root of the tail, in metres: where it is, its top, its underside, half its width. In front the underside is the roof of the mouth.
    private static readonly Vector4[] Shape =
    [
        new(-3.72f, .075f, .075f, 0), new(-3.70f, .165f, .000f, .110f), new(-3.62f, .270f, -.040f, .210f), new(-3.42f, .395f, -.070f, .325f), new(-3.15f, .475f, -.095f, .415f), new(-2.85f, .535f, -.125f, .490f), new(-2.62f, .575f, -.165f, .550f), new(-2.48f, .60f, -.26f, .585f), new(-2.32f, .63f, -.47f, .625f),
        new(-2.0f, .715f, -.60f, .715f), new(-1.6f, .805f, -.705f, .805f), new(-.8f, .920f, -.82f, .880f), new(.1f, .925f, -.80f, .815f), new(1f, .780f, -.625f, .620f), new(1.8f, .560f, -.410f, .390f), new(2.5f, .375f, -.235f, .205f), new(3.1f, .225f, -.115f, .110f), new(3.6f, .105f, -.005f, .045f),
    ];
    private static readonly Vector4[] Chin =
    [
        new(-3.64f, -.055f, -.055f, 0), new(-3.61f, -.020f, -.120f, .13f), new(-3.44f, -.045f, -.205f, .265f), new(-3.1f, -.080f, -.310f, .400f), new(-2.8f, -.115f, -.395f, .485f), new(-2.45f, -.18f, -.475f, .560f), new(-2.2f, -.25f, -.510f, .540f),
    ];
    /// <summary>A smooth line through points whose X grows.</summary>
    public static Vector4 Along(Vector4[] shape, float z)
    {
        int i = 0; while (i < shape.Length - 2 && z > shape[i + 1].X) i++; float t = Math.Clamp((z - shape[i].X) / (shape[i + 1].X - shape[i].X), 0, 1); Vector4 Slope(int k) => k == 0 || k == shape.Length - 1 ? (k == 0 ? (shape[1] - shape[0]) / (shape[1].X - shape[0].X) : (shape[^1] - shape[^2]) / (shape[^1].X - shape[^2].X)) : (shape[k + 1] - shape[k - 1]) / (shape[k + 1].X - shape[k - 1].X);
        float h = shape[i + 1].X - shape[i].X, q = t * t, c = q * t; return (2 * c - 3 * q + 1) * shape[i] + (c - 2 * q + t) * h * Slope(i) + (3 * q - 2 * c) * shape[i + 1] + (c - q) * h * Slope(i + 1);
    }
    /// <summary>A point of the skin: <paramref name="turn"/> 0 is the back, a quarter the right flank, a half the underside.</summary>
    private static Vector3 Flesh(float turn, float z)
    {
        var o = Along(Shape, z); float front = 1 - Grain.Smooth(-2.75f, -2.15f, z), mid = float.Lerp(o.Z, o.Y, float.Lerp(.49f, .17f, front)); var (s, c) = SinCos(turn * Tau); float flat = c < 0 ? -Pow(-c, float.Lerp(1, .30f, front)) : c; if (c < 0 && front > 0) s = Sign(s) * Pow(Abs(s), float.Lerp(1, .75f, front));
        return new(s * o.W, mid + flat * (c < 0 ? mid - o.Z : o.Y - mid), z);
    }
    private static Vector3 Jowl(float turn, float z)
    {
        var o = Along(Chin, z); float mid = float.Lerp(o.Z, o.Y, .72f); var (s, c) = SinCos(turn * Tau); float up = c > 0 ? Pow(c, .35f) : c; if (c > 0) s = Sign(s) * Pow(Abs(s), .75f); return new(s * o.W, mid + up * (c > 0 ? o.Y - mid : mid - o.Z), z);
    }
    private static readonly float[] Knots = [-3.05f, -2.0f, -.7f, .75f, 1.95f, 3.1f]; private static readonly int[] Follow = [Head, Head, Chest, Waist, Stalk, Fluke];
    private static ElderFlesh.Hold Held(float z) { int i = 0; while (i < 4 && z > Knots[i + 1]) i++; float t = Grain.Smooth(.12f, .88f, (z - Knots[i]) / (Knots[i + 1] - Knots[i])); return new(Follow[i], 1 - t, Follow[i + 1], t); }

    private static SkinnedModel? _model;
    private static ShaderMaterial Skin => field ??= Stock.Core.Surface("creatures_orca").CreateMaterial(new PbrMaterial(Vector4.One, 0, .2f), new MaterialState { Blend = MaterialBlend.Opaque });

    public static void Forget() => _model = null;
    public static IEnumerable<bool> Load() { _model ??= Build().Drawn(); yield return true; }

    private static SkinnedModel Build()
    {
        var body = new ElderFlesh();
        body.Sheet(96, 150, true, (u, v) => Flesh(u, float.Lerp(-3.72f, 3.6f, v < .3f ? v * v / .6f + v * .1f : float.Lerp(.18f, 1, (v - .3f) / .7f))), (_, v) => Held(float.Lerp(-3.72f, 3.6f, v < .3f ? v * v / .6f + v * .1f : float.Lerp(.18f, 1, (v - .3f) / .7f))),
            (u, _, p) => new(p, Grain.Smooth(-.42f, -.55f, Cos(u * Tau)) * Grain.Smooth(-2.30f, -2.36f, p.Z) * Grain.Smooth(-3.66f, -3.60f, p.Z)), new(5, 7.3f), Flip);
        body.Sheet(64, 40, true, (u, v) => Jowl(u, float.Lerp(-3.6f, -2.2f, v * v * .4f + v * .6f)), (_, _) => new(Jaw, 1), (u, _, p) => new(p.X, p.Y - .07f, p.Z, Grain.Smooth(.45f, .60f, Cos(u * Tau)) * Grain.Smooth(-3.60f, -3.55f, p.Z)), new(2, 1.4f), Flip);
        // The fin of an old bull: as high as a man, a little crooked, with a piece torn out of its back edge.
        body.Sheet(20, 40, true, (u, v) =>
        {
            var (a, b) = SinCos(-u * Tau); float y = .74f + 1.72f * v, front = -.42f + 1.12f * v + .12f * v * v, back = .78f - .30f * Sin(v * PI * .8f) + .28f * v; float notch = .075f * Exp(-Pow((v - .47f) / .03f, 2)) + .04f * Exp(-Pow((v - .55f) / .02f, 2)); float close = Sqrt(Max(0, 1 - Pow(v, 7)));
            float half = (back - front) * .5f * close, z = (front + back) * .5f + b * half - notch * Grain.Smooth(.3f, 1, b); return new(a * (.085f * (1 - .8f * v) * (1 - .25f * b)) * close + .10f * v * v * v, y, z);
        }, (_, v) => new(Fin, Grain.Smooth(0, .25f, v) * .98f + .02f, Chest, 1 - Grain.Smooth(0, .25f, v)), (_, _, p) => new(p, 0), new(1.6f, 1.8f), Flip);
        for (int e = 0; e < 2; e++)
        {
            int side = e; Vector3 S(float x, float y, float z) => Side(new(x, y, z), side);
            // A flipper like a paddle, wide and round at its end.
            body.Sheet(18, 16, true, (u, v) =>
            {
                var (a, b) = SinCos(-u * Tau); float half = .30f * (.62f + .75f * Sin(Min(1, v * 1.05f) * PI * .72f)) * Sqrt(Max(0, 1 - Pow(v, 5))), thick = .085f * (1 - .75f * v) * Sqrt(Max(0, 1 - Pow(v, 6))) + .002f;
                return S(.50f, -.36f, -1.74f) + S(.72f, -.62f, .36f) * (1.42f * v) + new Vector3(0, .16f, 1) * (b * half + .05f * v) + S(.62f, .75f, 0) * (a * thick);
            }, (_, v) => new(Flipper + side, Grain.Smooth(0, .25f, v) * .98f + .02f, Chest, 1 - Grain.Smooth(0, .25f, v)), (_, _, p) => new(p, 4), new(.6f, 1.4f), side == 0);
            // Half of the flukes: swept back, thin, with a notch in the middle.
            body.Sheet(16, 16, true, (u, v) =>
            {
                var (a, b) = SinCos(-u * Tau); float half = .36f * Pow(1 - v, .62f) * (1 - .25f * v) + .010f, thick = (.075f * (1 - v) * (1 - v) + .012f) * Sqrt(Max(.02f, 1 - Pow(v, 8))); float x = 1.18f * v;
                return S(x, .05f + .04f * v * v, 3.36f + .52f * Pow(v, 1.25f) + b * half - .06f * Exp(-x * 14) * Max(0, b)) + new Vector3(0, a * thick, 0);
            }, (_, _) => new(Fluke, 1), (_, _, p) => new(p, 5), new(.7f, 1.2f), side == 1);
            // A small eye, below and before the white patch that everybody takes for it.
            float at = side == 0 ? 1 - .232f : .232f; var eye = Flesh(at, -2.80f); var out_ = Vector3.Normalize(eye * new Vector3(1, .6f, 0)); eye -= out_ * .014f; body.Sheet(12, 8, true, (u, v) => { var (a, b) = SinCos(-u * Tau); var (c, d) = SinCos(v * PI); return eye + new Vector3(d, a * c, b * c) * .036f; }, (_, _) => new(Head, 1), (u, v, p) => new((p - eye) / .036f, 3), new(.05f, .05f), true);
            for (int t = 0; t < 11; t++) { float f = t / 10f, z = float.Lerp(-3.50f, -2.72f, f), x = Along(Shape, z).W * .80f - .02f, big = .070f + .034f * Sin(f * PI); Tooth(S(x, Along(Shape, z).Z + .012f, z), -big, Head); Tooth(S(x * .93f, Along(Chin, z).Y - .012f, z + .035f), big * .9f, Jaw); }
        }
        // The tongue.
        body.Sheet(12, 12, true, (u, v) => { var (a, b) = SinCos(u * Tau); float w = Sin(Min(1, v * .9f + .1f) * PI * .9f); return new(b * .19f * w, -.115f - .03f * (1 - v) + a * .035f * w, -2.45f - v * .85f); }, (_, _) => new(Jaw, 1), (_, _, p) => new(p, 1), new(.3f, .8f), true);
        return new([body.Part("orca", Skin, i => Matrix4x4.CreateTranslation(Joint[i]))], Rest, []);
        void Tooth(Vector3 at, float high, int bone) => body.Sheet(7, 4, true, (u, v) => { var (a, b) = SinCos(-u * Tau); float r = .026f * Sqrt(1 - v); return at + new Vector3(b * r, v * high, a * r + .010f * v * v); }, (_, _) => new(bone, 1), (_, v, p) => new(p.X, v, p.Z, 2), new(.03f, .06f), high < 0);
    }

    /// <summary>How the body bends. The tail beats up and down, the head answers it, and the flippers steer.</summary>
    /// <param name="beat">Turns of the tail.</param><param name="power">How hard it swims, from 0 to 1.</param>
    public static void Pose(Bone[] bones, float beat, float power, float jaw, float roll)
    {
        float a = beat * Tau, big = .35f + .65f * power; Quaternion X(float r) => Quaternion.CreateFromAxisAngle(Vector3.UnitX, r); Span<Quaternion> turn = stackalloc Quaternion[Bones];
        turn[Chest] = X(.030f * big * Sin(a + 2.6f)); turn[Head] = X(-.045f * big * Sin(a + 2.6f) + .10f * jaw); turn[Jaw] = X(-.62f * jaw); turn[Waist] = X(.10f * big * Sin(a + 1.0f)); turn[Stalk] = X(.24f * big * Sin(a)); turn[Fluke] = X(.42f * big * Sin(a - 1.15f)); turn[Fin] = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, .05f * Sin(a * .5f) + roll * .10f);
        for (int s = 0; s < 2; s++) { float side = s == 0 ? -1 : 1; turn[Flipper + s] = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, side * (.10f * Sin(a * .5f + s) + .05f) + roll * .5f) * X(.12f * Sin(a * .5f + .8f) + side * roll * .5f); }
        for (int i = 0; i < Bones; i++) { int from = Parent[i]; var world = from < 0 ? turn[i] : bones[from].Rotation * turn[i]; var at = from < 0 ? Joint[i] : bones[from].Translation + Vector3.Transform(Joint[i] - Joint[from], bones[from].Rotation); bones[i] = bones[i] with { Translation = at, Rotation = Quaternion.Normalize(world) }; }
    }

    private sealed class Body { public readonly Bone[] Bones = [.. Rest]; public SkinPose? Pose; public float Power; }
    private static readonly ConditionalWeakTable<Orca, Body> _bodies = [];
    private static void Draw(Scene scene, Orca orca, Matrix4x4 at)
    {
        var body = _bodies.GetOrCreateValue(orca); body.Power += (Math.Clamp(orca.Speed / 6, 0, 1) - body.Power) * .05f; Pose(body.Bones, orca.Beat, body.Power, orca.Jaw, orca.Roll); body.Pose ??= (_model ??= Build().Drawn()).CreatePose(SkinningMode.Gpu); body.Pose.SetLocal(body.Bones);
        int first = scene.Batches.Count; var (wet, seconds) = OrcaWater.Of(orca); body.Pose.AddTo(scene, at, new(1, wet, seconds % 1000, orca.Id.Length * .37f % 1)); for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Id = orca.Id };
    }

    [ModuleInitializer]
    internal static void Set()
    {
        Orca.Figure = Draw; foreach (var (name, jaw) in ((string, float)[])[("orca", 0), ("orca-bite", 1)])
        {
            SkinPose? pose = null; var bones = Rest.ToArray(); Show.Add(name, (scene, tick) => { Pose(bones, tick / 60f * .8f, .7f, jaw, 0); pose ??= (_model ??= Build().Drawn()).CreatePose(SkinningMode.Gpu); pose.SetLocal(bones); pose.AddTo(scene, Matrix4x4.CreateTranslation(0, 1.4f, 0), new(1, 0, 0, .3f)); }, 7);
        }
    }
}
