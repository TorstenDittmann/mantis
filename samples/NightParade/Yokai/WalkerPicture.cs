using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Hounds;
using static System.MathF;

namespace MantisProject.Yokai;

/// <summary>All that one ever sees of the walker: the prints of its teeth of wood, and the sandals that stay.</summary>
internal sealed class WalkerPicture
{
    private static readonly ConditionalWeakTable<ProjectGame, WalkerPicture> All = [];
    private Marks _marks = new(); private int _count; private Walker.Print _first;

    public static void Draw(ProjectGame w, Canvas canvas) => All.GetValue(w, _ => new()).Show(w, canvas);
    private void Show(ProjectGame w, Canvas canvas)
    {
        var prints = w.Walker.Prints;
        // The prints of the last one stay until a new one walks.
        if (prints.Count > 0 && (prints.Count < _count || prints[0] != _first)) (_marks, _count, _first) = (new(), 0, prints[0]);
        for (; _count < prints.Count; _count++) { var p = prints[_count]; _marks.Add(Mark.Geta, p.At, p.Ahead, p.Left, .92f); }
        _marks.Draw(canvas);
        if (Walker.Left(w) is not { } left || !canvas.Sees(left.At, 1, 60)) return;
        var road = Walker.At(Walker.On(left.At).S + 1) - left.At; float turn = Atan2(-road.X, -road.Z);
        if (left.Pair) for (int s = -1; s <= 1; s += 2) Put(canvas, left.At + Vector3.Transform(new(2.0f + .085f * s, 0, .012f * s), Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn)), Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn + PI / 2 + .05f * s), s);
        // The lost one lies on its side.
        else Put(canvas, left.At + new Vector3(.1f, .046f, 0), Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn + .7f) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1.52f), 1);
    }

    private static void Put(Canvas canvas, Vector3 at, Quaternion turn, int side)
    {
        float up = at.Y - Ground.Height(at.X, at.Z); if (Abs(up) > .2f) up = 0; at = Ground.On(at, Max(0, up) - .004f);
        canvas.Scene.Batches.Add(new(Geta.Mesh, [new(Matrix4x4.CreateScale(side, 1, 1) * Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(at), new(0, .4f, 0, 0))]) { Passes = RenderPass.Both });
    }
}

/// <summary>A sandal of paulownia wood on two teeth, with a strap of twisted cloth. 23 centimetres long, for a small foot.</summary>
internal static class Geta
{
    public static void Add() => Show.Add("geta", canvas => canvas.Scene.Batches.Add(new(Mesh, [new(Matrix4x4.CreateRotationY(.4f), new(0, .4f, 0, 0)), new(Matrix4x4.CreateScale(-1, 1, 1) * Matrix4x4.CreateRotationZ(1.5f) * Matrix4x4.CreateTranslation(.22f, .046f, 0), new(0, .4f, 0, 0))])));
    public static Mesh Mesh => field ??= Make();
    private static Mesh Make()
    {
        var flesh = new Flesh(); static Hold One(float u, float v) => new(0, 1);
        // Everything of wood is a rounded block: a ring of a soft square, drawn from below to above.
        void Block(Vector3 at, Vector3 half, float round, float bow)
        {
            float[] rows = [0, 0, .12f, .5f, .88f, 1, 1]; float[] wide = [0, .985f, 1, 1, 1, .985f, 0];
            flesh.Sheet(64, rows.Length - 1, (u, v) =>
            {
                int k = (int)Round(v * (rows.Length - 1)); var (s, c) = SinCos(u * Tau); float e = 2 / round, x = Sign(c) * Pow(Abs(c), e), z = Sign(s) * Pow(Abs(s), e), y = rows[k] * 2 - 1;
                return at + new Vector3(x * half.X * wide[k] * (1 - .10f * bow * z), y * half.Y - (y > 0 ? .0035f * bow * Exp(-(z - .5f) * (z - .5f) * 9 - x * x * 2) * wide[k] : 0), z * half.Z * wide[k]);
            }, One, (u, v, p) => new(p.X * 4 + .5f, .25f + .25f * Noise.At(new Vector3(p.X * 160, p.Y * 90, p.Z * 7)), p.Y, 5), (_, _) => new(1, 0), true);
        }
        Block(new(0, .053f, 0), new(.044f, .0085f, .115f), 5, 1); Block(new(0, .022f, -.052f), new(.042f, .0225f, .0095f), 9, 0); Block(new(0, .022f, .052f), new(.041f, .0225f, .0085f), 9, 0);
        // The strap comes out of one hole between the toes and goes back on both sides.
        for (int side = -1; side <= 1; side += 2)
        {
            int s0 = side; Vector3 Line(float t) { float a = 1 - t; return a * a * new Vector3(0, .062f, -.066f) + 2 * a * t * new Vector3(.030f * s0, .122f, -.030f) + t * t * new Vector3(.034f * s0, .060f, .048f); }
            flesh.Sheet(10, 26, (u, v) => { float t = v; var y = Vector3.Normalize(Line(Min(1, t + .01f)) - Line(Max(0, t - .01f))); var x = Vector3.Normalize(Vector3.Cross(y, Vector3.UnitZ)); var z = Vector3.Cross(x, y); var (s, c) = SinCos(u * Tau); float r = .0052f + .0022f * Sin(t * PI) + .0006f * Sin(u * Tau * 2 + t * 60); return Line(t) + (x * c + z * s) * r; }, One, (u, v, _) => new(u, v, .1f, 2), (_, _) => new(1, 0));
        }
        return flesh.Net(LanternLook.Wood);
    }
}
