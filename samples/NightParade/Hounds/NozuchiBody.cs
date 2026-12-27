using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Hounds.Grain;

namespace MantisProject.Hounds;

using Bone = Mantis.Rendering.Bone;

/// <summary>
/// The body of the Nozuchi, four and a half metres of it, as thick as a barrel. It lies along Z with its mouth to the north. Thirteen bones run along it, and ten more stand round its mouth and open it like a flower.
/// It is built with the mouth open, and closed is what the bones make of it. It is painted: a violet root of a skin with pale rings below, and over it rows of broad pointed locks like wet thatch, highest behind the mouth.
/// </summary>
internal static class NozuchiBody
{
    private const int Joints = Nozuchi.Joints, Petals = 10, Bones = Joints + Petals; private const float Long = Nozuchi.Long, Front = -Long / 2, Hinge = .22f, Leaf = .30f;
    private static Vector3 V(float x, float y, float z) => new(x, y, z);
    private static float Dice(int i, int k) => SeededNoise.At(i, k + 8100);

    /// <summary>How thick it is at a part of its length: a neck, a heavy middle, and an end like the handle of a mallet.</summary>
    private static float Wide(float t) => Nozuchi.Thick * (.52f + .56f * Smooth(.0f, .34f, t) - .38f * Smooth(.45f, .78f, t) - .56f * Smooth(.74f, .97f, t) + .05f * Sin(t * 39)) * Sqrt(Max(0, 1 - Pow(Smooth(.965f, 1, t), 2)));
    /// <summary>The skin with its folds. A runs round it, 0 is above.</summary>
    private static Vector3 Hide(float a, float t)
    {
        float r = Wide(t), z = Front + t * Long; var (s, c) = SinCos(a); float fold = Pow(.5f + .5f * Sin(t * 105 + 1.6f * Sin(a * 2 + t * 9)), 3); r *= 1 - .055f * fold * Smooth(.95f, .8f, t); r += .020f * (Cloud(V(s * 2, c * 2, z * 2.4f), 3) - .5f) * 2 * r / Nozuchi.Thick;
        // It lies heavy: broad below, and a ridge above.
        return V(s * r * (1.24f + .10f * Max(0, -c)), c * r * (c < 0 ? .84f : 1.0f) + .02f * Pow(Max(0, c), 8) * r / Nozuchi.Thick, z);
    }
    /// <summary>The mouth when it is wide open. V goes from the skin over the edge of the lip and down into the throat.</summary>
    private static Vector3 Mouth(float a, float v)
    {
        var (s, c) = SinCos(a); float petal = .5f + .5f * Cos(a * Petals); float r, z; float rim = .50f + .035f * petal;
        if (v < .30f) { float q = v / .30f; r = float.Lerp(Wide(0) * 1.0f, rim, Pow(q, .8f)); z = Front - .02f - .24f * Pow(q, 1.7f); }
        else if (v < .38f) { float q = (v - .30f) / .08f; r = rim + .018f * Sin(q * PI); z = Front - .26f - .030f * Sin(q * PI) + .02f * q; }
        else { float q = (v - .38f) / .62f; r = float.Lerp(rim, .045f, 1 - Pow(1 - q, 1.7f)); z = Front - .24f + .85f * Pow(q, 1.6f); float ridge = Sin(a * 14 + 5 * q); r *= 1 - .075f * Smooth(0, .15f, q) * (.5f + .5f * ridge); }
        r *= 1 + .02f * Sin(a * 23 + v * 9); return V(s * r, c * r, z);
    }
    private static Vector3 Knee(int k) { var (s, c) = SinCos(k * Tau / Petals); return V(s * Wide(0) * .96f, c * Wide(0) * .96f, Front); }

    private static readonly (Vector3 At, Quaternion Turn)[] Bind = Build();
    private static (Vector3, Quaternion)[] Build() { var b = new (Vector3, Quaternion)[Bones]; for (int i = 0; i < Joints; i++) b[i] = (V(0, 0, Front + i * Nozuchi.Each), Quaternion.Identity); for (int k = 0; k < Petals; k++) b[Joints + k] = (Knee(k), Quaternion.Identity); return b; }
    private static Matrix4x4 At(int bone) => Matrix4x4.CreateTranslation(Bind[bone].At);
    private static readonly Frame Frame = new([.. Bind.Select((b, i) => new Bone($"nozuchi{i}", -1, b.At, b.Turn, Vector3.One))], At, _ => .20f, p => p);

    private static Hold Back(float z) { float q = Math.Clamp((z - Front) / Nozuchi.Each, 0, Joints - 1.001f); int i = (int)q; float f = Smooth(.08f, .92f, q - i); return f < .001f ? new(i, 1) : f > .999f ? new(i + 1, 1) : new(i, 1 - f, i + 1, f); }
    private static Hold Lips(float a, float v)
    {
        // The lip belongs to the two petals beside it, the throat to the head.
        float much = v < .38f ? Smooth(0, .10f, v) : Smooth(.64f, .42f, v), q = a / Tau * Petals; q -= Floor(q / Petals) * Petals; int k = (int)q % Petals; float f = q - Floor(q); return much < .001f ? new(0, 1) : new(Joints + k, much * (1 - f) + 1e-4f, Joints + (k + 1) % Petals, much * f + 1e-4f, 0, 1 - much + 1e-4f);
    }
    private static Vector3 Out(float a, float t) { const float e = .004f; var n = Vector3.Cross(Hide(a, Min(1, t + e)) - Hide(a, Max(0, t - e)), Hide(a + e * 3, t) - Hide(a - e * 3, t)); return n.LengthSquared() < 1e-14f ? Vector3.UnitZ : Vector3.Normalize(n); }
    /// <summary>Water combs the hair: backwards, and down the sides.</summary>
    private static Vector3 Lie(Vector3 n, float a) { var flow = V(0, -.75f * Abs(Sin(a)) - .1f, 1); var lie = flow - n * Vector3.Dot(flow, n); return lie.LengthSquared() < 1e-6f ? default : Vector3.Normalize(lie) * .92f; }

    private sealed record Fine(int Round, int Down, int Rows, int Mouth, int Teeth);
    private static readonly Fine[] Levels = [new(22, 48, 17, 60, 16), new(14, 24, 9, 30, 10)];
    private static readonly SkinnedModel?[] Models = new SkinnedModel?[2]; private static Task? _coming;
    private static ShaderMaterial Skin => field ??= Assets.Load(typeof(NozuchiBody).Assembly).Surface("hounds_nozuchi").CreateMaterial(new PbrMaterial(Vector4.One, 0, .5f) { Scatter = new(.35f, .10f, .07f), ScatterDepth = .006f }, new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.None });

    /// <summary>Made beside the game. False while it is not ready.</summary>
    public static bool Ready()
    {
        var skin = Skin; void Make() { for (int i = 0; i < 2; i++) Models[i] ??= Grow(Levels[i], skin); }
        _coming ??= OperatingSystem.IsBrowser() ? Task.CompletedTask : Backstage.Run(Make); if (_coming.IsFaulted) _coming.GetAwaiter().GetResult(); if (OperatingSystem.IsBrowser()) Make(); if (Show.Stage != null) _coming.Wait(); return _coming.IsCompleted;
    }

    private static SkinnedModel Grow(Fine d, ShaderMaterial skin)
    {
        var body = new Flesh { At = At };
        body.Sheet(d.Round, d.Down, true, (u, v) => { var p = Hide(u * Tau, v); return p - Out(u * Tau, v) * .004f; }, (_, v) => Back(Front + v * Long), (u, _, _) => new(0, .5f + .5f * Cos(u * Tau), 0, 1), false, (u, v) => new(v * Long, u * 2.4f));
        body.Sheet(d.Mouth, d.Mouth * 3 / 4, true, (u, v) => Mouth(u * Tau, v), (u, v) => Lips(u * Tau, v), (_, v, _) => v < .30f ? new(0, .8f, Smooth(.10f, .30f, v), 1) : new(.5f, Smooth(.38f, .85f, v), 0, 1), true, (u, v) => new(v * 1.3f, u * 2.4f));
        // Three rows of teeth that point down into it. They hold what has gone in.
        for (int row = 0; row < 3; row++) for (int k = 0; k < d.Teeth - row * d.Teeth / 5; k++)
        {
            int many = d.Teeth - row * d.Teeth / 5; float a = (k + .5f * (row & 1) + .5f * (Dice(k + row * 60, 1) - .5f)) / many * Tau, v = .455f + .075f * row + .02f * (Dice(k + row * 60, 2) - .5f), tall = (.105f - .018f * row) * (.6f + .6f * Dice(k + row * 60, 3)); var root = Mouth(a, v); var (s, c) = SinCos(a); var tip = root + V(-s * .75f, -c * .75f, .65f) * tall + V(0, 0, .3f * tall); var side = V(c, -s, 0) * tall * .20f; var up = V(0, 0, 1) * tall * .20f; var hold = Lips(a, v); float at = a, dv = v;
            body.Sheet(5, 3, true, (u, w) => { var (x, y) = SinCos(u * Tau); return Vector3.Lerp(root, tip, w) + (side * x + up * y) * (1 - w) + V(-s, -c, 0) * tall * .18f * Sin(w * PI); }, (_, _) => hold, (_, w, _) => new(1, w, 0, 1));
        }
        Locks(body, d.Rows); return new([body.Part("body", skin)], Frame.Rest, []);
    }

    /// <summary>Rows of broad locks, each over the roots of the row before it, and a wreath of them round the lip that stands off when the mouth opens. The higher they lie, the longer and paler they are.</summary>
    private static void Locks(Flesh body, int rows)
    {
        for (int row = -2; row < rows; row++)
        {
            bool lip = row < 0; int many = lip ? rows > 10 ? 15 : 11 : rows > 10 ? 8 : 6;
            for (int k = 0; k < many; k++)
            {
                int own = (row + 2) * 40 + k; float dice = Dice(own, 10), t = lip ? 0 : .012f + .86f * (row + .5f * (Dice(own, 11) - .5f)) / rows, a = lip ? (k + .5f * (row & 1) + .3f * (Dice(own, 12) - .5f)) * Tau / many : ((k + .5f + .5f * (row & 1) - .25f + .35f * (Dice(own, 12) - .5f)) / many * 2 - 1) * 2.05f, v = lip ? row == -1 ? .05f : .19f : 0, above = .5f + .5f * Cos(a);
                var root = lip ? Mouth(a, v) : Hide(a, t); var n = lip ? Vector3.Normalize(V(Sin(a), Cos(a), .55f)) : Out(a, t); float mane = Smooth(.50f, .05f, t) * Smooth(.55f, 1, above), tall = lip ? .30f + .12f * dice : (.34f + .16f * dice + .16f * mane) * Smooth(1.02f, .75f, t), half = (lip ? .070f : .105f + .03f * Dice(own, 14)) * (rows > 10 ? 1 : 1.5f), stands = lip ? .05f : .035f + .10f * mane + .03f * Dice(own, 13);
                var lie = (lip ? Vector3.Normalize(V(Sin(a) * .62f, Cos(a) * .62f - .10f, -.75f)) : Lie(n, a)) + V((Dice(own, 15) - .5f) * .35f, 0, 0); var side = Vector3.Normalize(Vector3.Cross(lie, n)); var hold = lip ? Lips(a, v) : Back(root.Z);
                // Broad in its first half, then a long point that bends down. A fold runs along its middle.
                body.Sheet(2, 4, false, (u, q) => { float s = u * 2 - 1, wide = half * (.55f + .75f * q - 1.3f * q * q) * 1.25f; return root + lie * (tall * q) + n * (.012f + stands * Sin(Min(1, q * 1.5f) * PI * .62f) - .05f * q * q + (1 - Abs(s)) * wide * .38f) + side * (s * wide + .03f * Sin(q * 4 + dice * 20)) + V(0, -.05f * q * q * Abs(Sin(a)), 0); }, (_, _) => hold, (_, q, _) => new(.25f, q, dice, 1), false, (u, q) => new(tall * q + dice * 9, (u - .5f) * half * 2));
            }
        }
    }

    // ---------------------------------------------------------------- the picture

    /// <summary>One of them, with a pose of its own for each level.</summary>
    internal sealed class Sight
    {
        private readonly SkinPose?[] _poses = new SkinPose?[2]; private readonly Bone[] _bones = new Bone[Bones];
        /// <param name="open">How far the mouth is open, from 0 to 1.</param>
        /// <param name="belly">How far each piece is turned on its back, from 0 to 1.</param>
        public void Draw(Scene scene, Vector3 eye, ReadOnlySpan<Vector3> spine, Vector3 side, ReadOnlySpan<float> belly, float open, float time, float wet, float blood, string id)
        {
            var middle = spine[Joints / 2]; int level = Vector3.Distance(eye, middle) < 13 ? 0 : 1; if (Models[level] is not { } model) return; Matrix4x4 head = default;
            for (int i = 0; i < Joints; i++)
            {
                var along = Vector3.Normalize(spine[Math.Min(Joints - 1, i + 1)] - spine[Math.Max(0, i - 1)]); var x = side - along * Vector3.Dot(side, along); x = x.LengthSquared() < 1e-6f ? Vector3.UnitX : Vector3.Normalize(x); var y = Vector3.Cross(along, x);
                if (belly[i] > 0) { var (s, c) = SinCos(belly[i] * PI); (x, y) = (x * c + y * s, y * c - x * s); } var m = new Matrix4x4(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, along.X, along.Y, along.Z, 0, 0, 0, 0, 1);
                // It breathes, and when it listens it holds its breath.
                float breath = 1 + (.022f - .016f * open) * Sin(time * 1.5f - i * .5f) * Smooth(0, 3, i); var at = spine[i] - middle; // Where it lies on the ground it is broad and flat.
                float press = Smooth(Nozuchi.Thick * .95f, Nozuchi.Thick * .50f, spine[i].Y - Ground.Height(spine[i].X, spine[i].Z)); if (i == 0 || Abs(y.Y) < .5f) press *= Abs(y.Y); _bones[i] = new($"nozuchi{i}", -1, at, Quaternion.CreateFromRotationMatrix(m), V(breath * (1 + .24f * press), breath * (1 - .34f * press), 1)); if (i == 0) { head = m; head.Translation = at; }
            }
            for (int k = 0; k < Petals; k++)
            {
                // Closed, each petal is folded over the hole. Open, their edges tremble.
                var (s, c) = SinCos(k * Tau / Petals); float shut = (open - 1) * 1.42f + .05f * open * Sin(time * 9 + k * 2.3f) + .035f * Sin(time * 1.5f + k); var turn = Quaternion.CreateFromAxisAngle(V(c, -s, 0), shut); var m = Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(Knee(k) - V(0, 0, Front)) * head; Matrix4x4.Decompose(m, out _, out var q, out var at); _bones[Joints + k] = new($"nozuchi{Joints + k}", -1, at, q, V(1, 1, 1 - .12f * (1 - open)));
            }
            var pose = _poses[level] ??= model.CreatePose(SkinningMode.Gpu); pose.Blend(_bones, _bones, 1); int first = scene.Batches.Count; pose.AddTo(scene, Matrix4x4.CreateTranslation(middle), new(8, wet, blood, open)); for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Id = id };
        }
    }

    private static readonly Sight Shown = new();
    public static void Shows()
    {
        void Add(string name, float open, bool ring) => Show.Add(name, canvas =>
        {
            Ready(); var spine = new Vector3[Joints]; for (int i = 0; i < Joints; i++) if (ring) { var (s, c) = SinCos(i * Tau / Joints + canvas.Time * 0); spine[i] = V(0, Nozuchi.Ring * 1.08f + Nozuchi.Thick + c * Nozuchi.Ring * 1.08f, -s * Nozuchi.Ring * 1.08f); } else { float t = i / 12f; spine[i] = V(.30f * Sin(t * 5), Nozuchi.Thick * .86f + open * (i < 4 ? new float[] { .95f, .92f, .62f, .24f }[i] : 0) - Max(0, i - 9) * .055f, Front + i * Nozuchi.Each + open * (i < 4 ? new float[] { .55f, .28f, .12f, .02f }[i] : 0)); }
            Shown.Draw(canvas.Scene, canvas.Eye, spine, Vector3.UnitX, new float[Nozuchi.Joints], open, canvas.Time, .8f, 0, "nozuchi");
        });
        Add("nozuchi", 0, false); Add("nozuchi-open", 1, false); Add("nozuchi-wheel", .25f, true);
    }
}
