using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Blade;

using Bone = Mantis.Rendering.Bone;

/// <summary>
/// The wide sleeve of the hunter's coat, which hangs from the shoulder to the middle of the forearm over the quilted one. It is a hose of cloth: held at the shoulder, laid over the arm by its own weight,
/// late when the arm is quick, and back at the elbow when the hands go up. Only the picture knows it, and it lives in the space of the eyes, where walking does not shake it.
/// </summary>
internal sealed class Sleeve
{
    private const int Rows = 14, Round = 24, Count = Rows * Round; private const float Long = .385f, Wide = .41f, Shoulder = .070f, Elbow = .28f, Wrist = .26f, Step = 1 / 120f;
    private readonly Vector3[] _at = new Vector3[Count], _was = new Vector3[Count], _normal = new Vector3[Count]; private readonly Vector3[] _arm = new Vector3[3], _armWas = new Vector3[3], _from = new Vector3[3];
    private float _time = float.NaN; private Vector3 _down;
    private static readonly (int A, int B, float Size, float Stiff, bool Push)[] Threads = Weave();

    private static float Around(int row) => Wide * (1 - .05f * row / (Rows - 1f));
    private static int P(int row, int k) => row * Round + (k + Round) % Round;
    private static (int, int, float, float, bool)[] Weave()
    {
        var all = new List<(int, int, float, float, bool)>(); float down = Long / (Rows - 1);
        for (int r = 0; r < Rows; r++) for (int k = 0; k < Round; k++)
            {
                float side = Around(r) / Round; all.Add((P(r, k), P(r, k + 1), side, 1, false)); if (r + 1 < Rows) all.Add((P(r, k), P(r + 1, k), down, 1, false));
                if (r + 1 < Rows) { float across = Sqrt(side * side + down * down); all.Add((P(r, k), P(r + 1, k + 1), across, .35f, false)); all.Add((P(r, k + 1), P(r + 1, k), across, .35f, false)); }
                // Hemp does not fold sharply: what lies two threads apart keeps some room.
                all.Add((P(r, k), P(r, k + 2), side * 1.80f, .30f, true)); if (r + 2 < Rows) all.Add((P(r, k), P(r + 2, k), down * 1.72f, .30f, true));
            }
        return [.. all];
    }

    /// <summary>Follow the arm to this moment. After a cut in time it hangs as if it had always been there.</summary>
    /// <param name="down">Where the ground is, in the space of the arm.</param>
    public void Follow(Bone[] bones, Vector3 down, float time)
    {
        var upper = bones[0].Rotation; var fore = upper * bones[1].Rotation; _arm[0] = bones[0].Translation; _arm[1] = _arm[0] + Vector3.Transform(new(0, 0, -Elbow), upper); _arm[2] = _arm[1] + Vector3.Transform(new(0, 0, -Wrist), fore);
        float went = time - _time; _time = time; if (went == 0) return;
        if (!(went is > 0 and < .25f) || Vector3.Distance(_arm[1], _armWas[1]) > .5f) 
        {
            // To hang anew takes as long as two whole pictures, so that happens once. Later the folds that it has turn with the arm.
            bool hung = _hung; if (hung) Turned(down); else Lay(down); _hung = true; _down = down; _arm.CopyTo(_armWas, 0); _arm.CopyTo(_from, 0); for (int i = 0; i < (hung ? 10 : 150); i++) Tick(Step, down); Shade(); return;
        }
        // No step may carry the arm further than its own half thickness, or it would leave the hose.
        float far = 0; for (int i = 0; i < 3; i++) { _from[i] = _armWas[i]; far = Max(far, Vector3.Distance(_arm[i], _armWas[i])); }
        // A slow computer has long pictures. It takes longer steps, or the cloth would make them longer still.
        int n = Math.Clamp(Math.Max((int)Ceiling(went / (went > 1 / 40f ? Step * 2 : Step)), (int)Ceiling(far / .016f)), 1, 14); Span<Vector3> to = [_arm[0], _arm[1], _arm[2]]; var turned = _down;
        for (int i = 1; i <= n; i++) { float t = i / (float)n; for (int k = 0; k < 3; k++) _arm[k] = Vector3.Lerp(_from[k], to[k], t); Tick(went / n, Vector3.Normalize(Vector3.Lerp(turned, down, t))); _arm.CopyTo(_armWas, 0); }
        // It happens once in a thousand wild moves that the arm gets out of the hose. Then the cloth is laid over it again.
        _lost = Health().Lost > 2 ? _lost + 1 : 0; if (_lost > 4) { _lost = 0; Lay(down); for (int i = 0; i < 40; i++) Tick(Step, down); }
        _down = down; Shade();
    }
    private int _lost; private bool _hung;

    /// <summary>The bones of an arm that goes through three points.</summary>
    internal static Bone[] Arm(Vector3 shoulder, Vector3 elbow, Vector3 wrist)
    {
        static Quaternion To(Vector3 way) => Quaternion.CreateFromRotationMatrix(Matrix4x4.CreateWorld(default, way, Abs(Vector3.Normalize(way).Y) > .95f ? Vector3.UnitX : Vector3.UnitY)); var upper = To(elbow - shoulder); return [default(Bone) with { Translation = shoulder, Rotation = upper }, default(Bone) with { Rotation = Quaternion.Conjugate(upper) * To(wrist - elbow) }];
    }

    // The axes of the ring at the shoulder: along the arm, up, and to the side.
    private static (Vector3 Along, Vector3 Up, Vector3 Side) Axes(Vector3 a, Vector3 b, Vector3 down) { var along = Vector3.Normalize(b - a); var up = -down - along * Vector3.Dot(-down, along); up = up.LengthSquared() < .02f ? Vector3.Normalize(Vector3.Cross(Vector3.UnitX, along)) : Vector3.Normalize(up); return (along, up, Vector3.Cross(along, up)); }
    private Vector3 Spine(float s) => s < Elbow ? Vector3.Lerp(_arm[0], _arm[1], s / Elbow) : Vector3.Lerp(_arm[1], _arm[2], (s - Elbow) / Wrist);
    /// <summary>How far the longest thread is stretched, 1 for none, and how many rows have lost the arm.</summary>
    internal (float Stretch, int Lost) Health()
    {
        float most = 0; int lost = 0; foreach (var (a, b, size, stiff, _) in Threads) if (stiff == 1) most = Max(most, Vector3.Distance(_at[a], _at[b]) / size);
        for (int r = 2; r < Rows; r++)
        {
            // The arm is inside if it goes once through the skin that one could stretch over a row.
            Vector3 middle = default; for (int k = 0; k < Round; k++) middle += _at[P(r, k)] / Round; int through = 0; Span<Vector3> way = [_arm[0] - (_arm[1] - _arm[0]) * 2, _arm[1], _arm[2] + (_arm[2] - _arm[1]) * 2];
            for (int b = 0; b < 2; b++) for (int k = 0; k < Round; k++)
                {
                    Vector3 p = way[b], d = way[b + 1] - p, e = _at[P(r, k)] - middle, f = _at[P(r, k + 1)] - middle, n = Vector3.Cross(e, f); float run = Vector3.Dot(d, n); if (Abs(run) < 1e-12f) continue; float t = Vector3.Dot(middle - p, n) / run; if (t is < 0 or >= 1) continue;
                    var q = p + d * t - middle; float nn = n.LengthSquared(), u = Vector3.Dot(Vector3.Cross(q, f), n) / nn, v = Vector3.Dot(Vector3.Cross(e, q), n) / nn; if (u >= 0 && v >= 0 && u + v < 1) through += Sign(run);
                }
            if (Abs(through) != 1) lost++;
        }
        return (most, lost);
    }

    private void Lay(Vector3 down)
    {
        for (int r = 0; r < Rows; r++)
        {
            float s = Long * r / (Rows - 1); var at = Spine(s); var (_, up, side) = s < Elbow ? Axes(_arm[0], _arm[1], down) : Axes(_arm[1], _arm[2], down); float ring = Around(r) / Tau;
            for (int k = 0; k < Round; k++) { var (sin, cos) = SinCos(k * Tau / Round); _was[P(r, k)] = _at[P(r, k)] = at + side * (sin * ring) + up * (cos * ring - (r == 0 ? 0 : ring - .062f)); }
        }
    }

    // The cloth as it lay on the arm of the last picture, laid the same way on the arm of this one.
    private void Turned(Vector3 down)
    {
        for (int part = 0; part < 2; part++)
        {
            var (along, up, side) = Axes(_armWas[part], _armWas[part + 1], _down); var (toAlong, toUp, toSide) = Axes(_arm[part], _arm[part + 1], down); var from = _armWas[1]; var to = _arm[1];
            for (int r = 0; r < Rows; r++)
            {
                float t = Math.Clamp((Long * r / (Rows - 1) - Elbow) / .14f + .5f, 0, 1), much = part == 0 ? 1 - t : t;
                for (int k = 0; k < Round; k++) { var d = _was[P(r, k)] - from; var at = to + toAlong * Vector3.Dot(d, along) + toUp * Vector3.Dot(d, up) + toSide * Vector3.Dot(d, side); _at[P(r, k)] = (part == 0 ? default : _at[P(r, k)]) + at * much; }
            }
        }
        _at.CopyTo(_was, 0);
    }

    private void Tick(float h, Vector3 down)
    {
        Span<Vector3> move = [_arm[0] - _armWas[0], _arm[1] - _armWas[1], _arm[2] - _armWas[2]]; float keep = Exp(-2.6f * h);
        for (int r = 1; r < Rows; r++)
        {
            // Most of a quick movement carries the cloth with it. The rest is what makes it late.
            float s = Long * r / (Rows - 1); var carry = (s < Elbow ? Vector3.Lerp(move[0], move[1], s / Elbow) : Vector3.Lerp(move[1], move[2], (s - Elbow) / Wrist)) * .62f;
            for (int k = 0; k < Round; k++) { int i = P(r, k); var at = _at[i] + carry; var v = _at[i] - _was[i]; float fast = v.Length(); if (fast > .05f) v *= .05f / fast; _was[i] = at; _at[i] = at + v * keep + down * (9.8f * h * h); }
        }
        var (_, up, side) = Axes(_arm[0], _arm[1], down); for (int k = 0; k < Round; k++) { var (sin, cos) = SinCos(k * Tau / Round); _at[k] = _was[k] = _arm[0] + side * (sin * Shoulder) + up * (cos * Shoulder - .004f); }
        for (int pass = 0; pass < 7; pass++)
        {
            foreach (var (a, b, rest, stiff, push) in Threads)
            {
                var d = _at[b] - _at[a]; float l = d.Length(); if (l < 1e-6f || push && l > rest) continue; float wa = a < Round ? 0 : 1, wb = b < Round ? 0 : 1; if (wa + wb == 0) continue;
                d *= (l - rest) / l * stiff / (wa + wb); _at[a] += d * wa; _at[b] -= d * wb;
            }
            for (int i = Round; i < Count; i++) Rest(i, pass == 6, move);
        }
    }

    // It lies on the arm, and hemp on hemp holds.
    private void Rest(int i, bool last, Span<Vector3> move)
    {
        var p = _at[i]; float best = float.MaxValue, thick = 0, share = 0; Vector3 on = default; int bone = 0;
        for (int b = 0; b < 2; b++)
        {
            var d = _arm[b + 1] - _arm[b]; float t = Math.Clamp(Vector3.Dot(p - _arm[b], d) / d.LengthSquared(), 0, 1); var at = _arm[b] + d * t; float r = b == 0 ? .066f - .004f * t : .067f - .020f * t, far = Vector3.Distance(p, at) - r; if (far < best) (best, thick, on, share, bone) = (far, r, at, t, b);
        }
        if (best >= 0) return; var out_ = p - on; float l = out_.Length(); if (l < 1e-5f) return; out_ /= l; _at[i] = on + out_ * thick; if (!last) return;
        var arm = Vector3.Lerp(move[bone], move[bone + 1], share); var slid = _at[i] - _was[i] - arm; slid -= out_ * Vector3.Dot(slid, out_); _was[i] += slid * .30f;
    }

    // ---- the picture

    private const int Fine = 2, Down = (Rows - 1) * Fine + 1, Turn = Round * Fine; private Mesh? _mesh; private Vertex[]? _v; private readonly Vector3[] _smooth = new Vector3[Down * Turn], _bright = new Vector3[Down * Turn];

    private void Shade()
    {
        static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d) => (b + c) * .5625f - (a + d) * .0625f;
        for (int r = 0; r < Rows; r++) for (int k = 0; k < Round; k++) { _smooth[r * Fine * Turn + k * 2] = _at[P(r, k)]; _smooth[r * Fine * Turn + k * 2 + 1] = Curve(_at[P(r, k - 1)], _at[P(r, k)], _at[P(r, k + 1)], _at[P(r, k + 2)]); }
        for (int r = 0; r + 1 < Rows; r++) for (int k = 0; k < Turn; k++) { Vector3 R(int row) => _smooth[Math.Clamp(row, 0, Rows - 1) * Fine * Turn + k]; _smooth[(r * Fine + 1) * Turn + k] = Curve(R(r - 1), R(r), R(r + 1), R(r + 2)); }
        for (int r = 0; r < Down; r++) for (int k = 0; k < Turn; k++) { var along = _smooth[Math.Min(r + 1, Down - 1) * Turn + k] - _smooth[Math.Max(r - 1, 0) * Turn + k]; var side = _smooth[r * Turn + (k + 1) % Turn] - _smooth[r * Turn + (k + Turn - 1) % Turn]; var n = Vector3.Cross(side, along); _bright[r * Turn + k] = n.LengthSquared() > 1e-12f ? Vector3.Normalize(n) : Vector3.UnitY; }
        _v ??= Cut(); int one = Down * (Turn + 1);
        for (int r = 0; r < Down; r++) for (int k = 0; k <= Turn; k++)
            {
                int i = r * Turn + k % Turn, at = r * (Turn + 1) + k; var n = _bright[i]; var p = _smooth[i];
                // A fold is dark where it goes in.
                var middle = (_smooth[r * Turn + (k + 3) % Turn] + _smooth[r * Turn + (k + Turn - 3) % Turn]) / 2; float bend = Math.Clamp(.5f + 14 * Vector3.Dot(p - middle, n), 0, 1);
                float hem = r == Down - 1 ? .0014f : .0009f; _v[at] = _v[at] with { Position = p + n * hem, Normal = n, Color = _v[at].Color with { Y = bend, X = .45f + .55f * bend } }; _v[one + at] = _v[one + at] with { Position = p - n * hem, Normal = -n, Color = _v[one + at].Color with { Y = 1 - bend } };
            }
        _mesh?.MarkVerticesChanged();
    }
    // Where each thread was in the bolt. The shader sews by that: plain rows close to the hem, and none above.
    private static Vertex[] Cut()
    {
        var v = new Vertex[2 * Down * (Turn + 1)];
        for (int side = 0; side < 2; side++) for (int r = 0; r < Down; r++) for (int k = 0; k <= Turn; k++) { var (sin, cos) = SinCos(k * Tau / Turn); const float R = Wide / Tau; v[side * Down * (Turn + 1) + r * (Turn + 1) + k] = new(default, Vector3.UnitY, new(side == 0 ? 1 : .22f, .5f, 0, .5f + cos * R), new(sin * R, Long * (1 - r / (Down - 1f)))); }
        return v;
    }
    private static uint[] Sewn()
    {
        var f = new List<uint>(); uint one = Down * (Turn + 1); void Quad(uint a, uint b, uint c, uint d) => f.AddRange([a, b, c, c, b, d]);
        for (uint r = 0; r + 1 < Down; r++) for (uint k = 0; k < Turn; k++) { uint a = r * (Turn + 1) + k, b = a + Turn + 1; Quad(a, a + 1, b, b + 1); Quad(one + a, one + b, one + a + 1, one + b + 1); }
        for (uint k = 0; k < Turn; k++) { uint a = (Down - 1) * (Turn + 1) + k; Quad(a, a + 1, one + a, one + a + 1); }
        return [.. f];
    }
    public Mesh Mesh => _mesh ??= new(_v!, Sewn()) { Shading = Kit.Coat };
}
