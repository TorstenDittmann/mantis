using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Yokai.KappaBody;
using Joint = Mantis.Rendering.Bone;

namespace MantisProject.Yokai;

/// <summary>Draws one kappa: hangs the skin on the joints, lets the hair fall and lays the water into the dish.</summary>
internal sealed class KappaShape
{
    /// <summary>How much larger the head is than the clay it was built from.</summary>
    public const float HeadLarge = 1.30f;
    private readonly Joint[] _bones = (Joint[])Rest.Clone();
    private SkinPose? _near, _middle, _far;
    private readonly HairMesh?[] _mesh = new HairMesh?[3];
    private readonly Hair _hair = new(KappaLook.Style, new() { Stiffness = .09f, Hold = .10f, Settling = 9, Gravity = 15, Room = .003f, Drag = .4f });
    private bool _combed; private Vector3 _was;

    /// <summary>Once in each tick: the hair. It changes nothing but the picture.</summary>
    public void Tick(in KappaJoints now, WindField? wind = null)
    {
        var head = HeadAt(now); if (!_combed || Vector3.Distance(_was, now.Skull) > .7f) _hair.Reset(head); _combed = true; _was = now.Skull; Vector3 On(float x, float y, float z) => Vector3.Transform((new Vector3(x, y, z) - Head) * HeadLarge, head); var back = now.Heart + (now.Nape - now.Heart) * .6f; var ahead = Vector3.Cross(now.ChestUp, now.ChestRight);
        _hair.Step(head, wind, [ClothCollider.Capsule(On(-.018f, .905f, -.082f), On(.018f, .905f, -.082f), .087f * HeadLarge), ClothCollider.Sphere(On(0, .868f, -.095f), .078f * HeadLarge), ClothCollider.Capsule(now.LeftArm.A, now.RightArm.A, .052f), ClothCollider.Sphere(back - ahead * .15f, .14f)]);
    }
    private static Matrix4x4 HeadAt(in KappaJoints j) { var z = Vector3.Normalize(Vector3.Cross(j.HeadRight, j.HeadUp)); var x = Vector3.Normalize(Vector3.Cross(j.HeadUp, z)); var y = Vector3.Cross(z, x); return new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, j.Skull.X, j.Skull.Y, j.Skull.Z, 1); }

    /// <summary>Where its two eyes are, and which way each of them stands.</summary>
    public static (Vector3 At, Vector3 Way)[] Eyes(in KappaJoints before, in KappaJoints now, float blend) { var head = HeadAt(KappaJoints.Between(before, now, blend)); return [.. new[] { 0, 1 }.Select(s => (Vector3.Transform((Side(EyeAt, s) - Head + Side(EyeWay, s) * EyeWide) * HeadLarge, head), Vector3.TransformNormal(Side(EyeWay, s), head)))]; }
    /// <param name="wet">How wet it is, from 0 to 1.</param>
    public void Draw(Scene scene, Vector3 eye, in KappaJoints before, in KappaJoints now, float blend, float wet = .7f, float own = 0)
    {
        var j = KappaJoints.Between(before, now, blend); Set(j); float far = Vector3.Distance(eye, j.Heart);
        var pose = far < 3.2f ? _near ??= KappaLook.Near.CreatePose(SkinningMode.Gpu) : far < 14 ? _middle ??= KappaLook.Middle.CreatePose(SkinningMode.Gpu) : _far ??= KappaLook.Far.CreatePose(SkinningMode.Gpu);
        // Its shadow is always that of the coarse one: nobody counts fingers on the ground.
        var shade = _far ??= KappaLook.Far.CreatePose(SkinningMode.Gpu); var state = new Vector4(wet, Math.Clamp(j.Full * 1.4f, 0, 1), .8f, own); pose.SetLocal(_bones); if (pose != shade) { shade.SetLocal(_bones); shade.AddTo(scene, Matrix4x4.Identity, state, RenderPass.Shadow); }
        pose.AddTo(scene, Matrix4x4.Identity, state, pose != shade ? RenderPass.Color : RenderPass.Both);
        var head = HeadAt(j); Falling(scene, blend); if (far < 26) { int level = far < 3.2f ? 0 : far < 14 ? 1 : 2; scene.Batches.Add((_mesh[level] ??= KappaLook.Hair(level)).Draw(_hair, blend) with { Passes = RenderPass.Color }); /* Hair that throws a shadow and moves lets the map of the rain be made anew in every picture. The head throws one. */ }
        if (j.Full < .03f || far > 40) return;
        Water(scene, j, Matrix4x4.CreateScale(HeadLarge) * head, own);
    }

    /// <summary>The water lies level, whatever the dish does: the plane cuts the hollow of the bone in an ellipse, which is a circle in a space where the hollow is a ball.</summary>
    private static void Water(Scene scene, in KappaJoints j, Matrix4x4 head, float own)
    {
        const float wide = DishWide, deep = .036f; Matrix4x4.Invert(head, out var inward); var level = Vector3.Normalize(Vector3.TransformNormal(Vector3.Normalize(Vector3.Lerp(Vector3.TransformNormal(Vector3.UnitY, head), j.Level, .9f)), inward)); if (level.Y < .05f) return;
        var hollow = new Vector3(wide, deep, wide); var m = level * hollow; m = Vector3.Normalize(m); float over = -Sqrt(Math.Max(0, 1 - m.Y * m.Y)), d = Math.Min(-1 + .88f * j.Full, over); if (d < -.985f) return;
        float r = Sqrt(1 - d * d) * 1.015f; var e1 = Vector3.Normalize(Vector3.Cross(m, Vector3.UnitZ)); var e2 = Vector3.Cross(e1, m); Vector3 On(Vector3 v) => Vector3.TransformNormal(v * hollow, head); Vector3 x = On(e1 * r), z = On(e2 * r), up = Vector3.TransformNormal(level, head), at = Vector3.Transform(Dish + new Vector3(0, .006f, 0) - Head, head) + On(m * d);
        scene.Batches.Add(new(KappaLook.Water, [new(new Matrix4x4(x.X, x.Y, x.Z, 0, up.X, up.Y, up.Z, 0, z.X, z.Y, z.Z, 0, at.X, at.Y, at.Z, 1), new(j.Full, Math.Min(1, j.Tremble), own * 7, 0))]) { Passes = RenderPass.Color });
    }

    // What runs over the rim: beads that fall one behind the other, drawn as one string while they are close, and single drops.
    private readonly List<Drop> _drops = []; private readonly List<Thread_> _threads = []; private uint _dice = 1;
    private sealed class Drop { public Vector3 At, Was, Go, Side; public float Size; public int Age, Bead, Lay = -1; public bool Lies, Heavy, Torn; }
    /// <summary>One string from its first bead to its last. A bead that has torn off or lies on the ground stays in it, without any width, until nothing of its piece is left.
    /// So each ring of the skin belongs to the same bead as long as it lives, and nothing slides when a bead comes or goes.</summary>
    private sealed class Thread_ { public readonly List<Drop> Line = []; public int From, Piece; public bool Runs = true; public readonly Dictionary<int, SkinPose> Pieces = []; }
    private int _bead; private readonly List<(Vector3 At, float Wet)> _patches = [];
    // How many beads lie between two rings, and how many of them one piece of the skin covers. Two pieces share the ring between them.
    private const float Step = .6f; private const int Piece = KappaLook.Rings - 1;
    private float Any() { _dice = _dice * 1664525 + 1013904223; return (_dice >> 8) / 16777216f; }
    private static float Tears(Drop d) => 13 + 7 * Noise.Dice(d.Bead / 5, 3, 9);
    /// <param name="floor">How high the ground is.</param>
    public void Pour(in KappaJoints before, in KappaJoints now, Func<Vector3, float> floor)
    {
        void Fall(Drop d, bool wets)
        {
            d.Was = d.At; d.Age++; if (d.Lies) { d.Lay++; return; } d.Go -= new Vector3(0, 9.81f / 60, 0); d.At += d.Go / 60; float h = floor(d.At); if (d.At.Y >= h + .004f) return; d.At = d.At with { Y = h + .003f }; d.Lies = true; d.Lay = 0; if (d.Torn) return;
            if (wets) { if (_patches.Count == 0 || Vector3.Distance(_patches[^1].At, d.At) > .16f) { if (_patches.Count > 11) _patches.RemoveAt(0); _patches.Add((d.At, 0)); } _patches[^1] = (_patches[^1].At, Math.Min(1, _patches[^1].Wet + d.Size * 1.1f)); }
            if (d.Size > .004f) for (int i = 0; i < 5; i++) { float turn = Any() * Tau, fast = .35f + .75f * Any(); _splash.Add(new() { At = d.At, Was = d.At, Go = new(Sin(turn) * fast, .6f + Any() * 1.5f, Cos(turn) * fast), Size = .0014f + Any() * Any() * .0045f }); }
        }
        foreach (var d in _drops) Fall(d, d.Heavy);
        foreach (var thread in _threads) foreach (var d in thread.Line)
        {
            Fall(d, true); if (d.Torn || d.Lies || d.Age <= Tears(d)) continue; d.Torn = true;
            // Below the knee the string has torn: what was next to each other gathers in single drops that wobble down on their own.
            if (d.Bead % 5 == 3) _splash.Add(new() { At = d.At, Was = d.Was, Bead = d.Bead, Heavy = true, Size = d.Size * (.42f + .34f * Any()), Go = d.Go + new Vector3(Any() - .5f, (Any() - .5f) * .5f, Any() - .5f) * .22f });
            else if (Any() < .14f) _splash.Add(new() { At = d.At, Was = d.Was, Bead = d.Bead, Size = d.Size * .16f, Go = d.Go + new Vector3(Any() - .5f, Any() * .4f, Any() - .5f) * .5f });
        }
        foreach (var d in _splash) Let(d); _splash.Clear(); if (_drops.TrueForAll(d => d.Lies)) _drops.Clear();
        foreach (var thread in _threads)
        {
            // A piece goes when none of its beads shows any more. The two beads before the next piece stay, since its first ring asks where they are.
            while ((int)MathF.Ceiling((thread.Piece + 1) * Piece * Step) - thread.From is var many && thread.Line.Count > many + 1 && thread.Line.Take(many + 1).All(Gone)) { thread.Piece++; thread.Line.RemoveRange(0, many - 2); thread.From += many - 2; }
        }
        _threads.RemoveAll(t => !t.Runs && t.Line.All(Gone)); if (now.Spill <= .0004f) { if (_threads.Count > 0) _threads[^1].Runs = false; return; }
        if (_threads.Count == 0 || !_threads[^1].Runs) _threads.Add(new());
        var pace = now.Lip - before.Lip; var out_ = now.Lip - now.Skull; out_.Y = 0; if (out_.LengthSquared() > 1e-6f) out_ = Vector3.Normalize(out_); float size = .003f + .0165f * Sqrt(Math.Min(1, now.Spill / .02f));
        for (int i = 1; i >= 0; i--) { var go = pace * 24 + out_ * (.10f + .30f * size / .0165f) + new Vector3(Any() - .5f, 0, Any() - .5f) * .004f; _threads[^1].Line.Add(new() { At = now.Lip + go * (i * .5f / 60), Was = now.Lip - pace, Go = go - new Vector3(0, i * .5f * 9.81f / 60, 0), Side = new(-out_.Z, 0, out_.X), Size = size, Bead = _bead++ }); }
        if (Any() < .5f) Let(new() { At = now.Lip, Was = now.Lip, Go = pace * 20 + out_ * .3f + new Vector3(Any() - .5f, Any() * .5f, Any() - .5f) * .7f, Size = .002f + .003f * Any() });
    }
    // A new drop takes the place of one that has reached the ground, so that all others keep theirs.
    private void Let(Drop d) { int free = _drops.FindIndex(o => o.Lies && o.Lay > 0); if (free < 0) _drops.Add(d); else _drops[free] = d; }
    private static bool Gone(Drop d) => d.Torn || d.Lay > 3;
    private readonly List<Drop> _splash = [];
    private static float Wobble(Drop d, float blend) => Sin((d.Age + blend) * .9f + d.Bead);
    private void Falling(Scene scene, float blend)
    {
        if (_patches.Count > 0) scene.Batches.Add(new(KappaLook.Patch, [.. _patches.Select(p => new Instance(Matrix4x4.CreateScale(.34f, 1, .34f) * Matrix4x4.CreateTranslation(p.At + new Vector3(0, .002f, 0)), new(0, 1, .25f + .6f * p.Wet, 0)))]) { Passes = RenderPass.Transparent });
        Vector3 At(Drop d) => Vector3.Lerp(d.Was, d.At, blend); var balls = _drops.Select(d => new Instance(Matrix4x4.CreateScale((d.Lies ? 1e-5f : d.Size) * new Vector3(1 - .16f * Wobble(d, blend), 1.10f + .30f * Wobble(d, blend), 1 - .16f * Wobble(d, blend))) * Matrix4x4.CreateTranslation(At(d)), Vector4.Zero)).ToArray(); if (balls.Length > 0) scene.Batches.Add(new(KappaLook.Bead, balls) { Passes = RenderPass.Transparent });
        // Each string is one long skin over its beads. It gets thinner the faster it falls, and it leaves the rim as a sheet.
        foreach (var thread in _threads)
        {
            var line = thread.Line; if (line.Count < 2) continue; float first = thread.From, end = thread.From + line.Count - 1, head = end - (line[^1].Age == 0 ? 2 * (1 - blend) : 0);
            (Drop P, Drop Q, float T) Bead(float u) { u = Math.Clamp(u, first, end) - first; int k = Math.Min((int)u, line.Count - 2); return (line[k], line[k + 1], u - k); }
            Vector3 On(int ring) { var (p, q, t) = Bead(ring * Step); return Vector3.Lerp(At(p), At(q), t); }
            // How much of a bead still belongs to the string: it thins out before it tears off, and after it has reached the ground.
            float Left(Drop d) => Math.Clamp((Tears(d) - d.Age - blend + 1) / 3, 0, 1) * (d.Lies ? Math.Clamp(1 - (d.Lay + blend) / 3, 0, 1) : 1);
            int from = thread.Piece, to = (int)(end / (Piece * Step));
            foreach (int old in thread.Pieces.Keys.Where(k => k < from).ToArray()) { _spare.Push(thread.Pieces[old]); thread.Pieces.Remove(old); }
            for (int piece = from; piece <= to; piece++)
            {
                if (!thread.Pieces.TryGetValue(piece, out var pose)) thread.Pieces[piece] = pose = _spare.Count > 0 ? _spare.Pop() : KappaLook.Stream.CreatePose(SkinningMode.Gpu); bool seen = false;
                for (int i = 0; i < KappaLook.Rings; i++)
                {
                    int ring = piece * Piece + i; float u = ring * Step; var (p, q, t) = Bead(u); var at = On(ring); var next = On(ring + 1); float age = float.Lerp(p.Age, q.Age, t) + blend, fast = (Vector3.Lerp(p.Go, q.Go, t) + new Vector3(0, 9.81f / 60 * (1 - blend), 0)).Length();
                    float g = float.Lerp(p.Size, q.Size, t) / Sqrt(1 + .55f * fast) * Math.Clamp(head - u, 0, 1) * Math.Clamp(u + .2f, 0, 1) * float.Lerp(Left(p), Left(q), t);
                    // Falling water cannot stay a rod. It swells and narrows, and in the end it is a row of drops.
                    float bead = float.Lerp(p.Bead, q.Bead, t), beat = Sin(bead * .52f) * .75f + .25f * Sin(bead * .23f + 2), torn = Math.Clamp(age * .062f - .25f, 0, 1.35f); g *= Math.Max(.03f, 1 + torn * (beat > 0 ? .75f * beat : 1.0f * beat)); float broad = 1 + 2.2f * Exp(-age * .20f); seen |= g > 1e-4f;
                    var up = next - On(ring - 1) + new Vector3(0, .002f, 0); up = up.LengthSquared() < 1e-10f ? Vector3.UnitY : Vector3.Normalize(up);
                    _rings[i] = new($"w{i}", -1, at, Frame(default, up, Vector3.Lerp(p.Side, q.Side, t)).Turn, new(Math.Max(1e-5f, g * broad), Math.Max(.05f, Vector3.Distance(at, next) / KappaLook.Gap), Math.Max(1e-5f, g / broad)));
                }
                if (seen) { pose.SetLocal(_rings); pose.AddTo(scene, Matrix4x4.Identity, new(.34f, 0, 0, 0), RenderPass.Transparent); }
            }
        }
    }
    private readonly Stack<SkinPose> _spare = []; private readonly Joint[] _rings = new Joint[KappaLook.Rings];

    private static Quaternion Basis(Vector3 right, Vector3 up) { var z = Vector3.Normalize(Vector3.Cross(right, up)); var x = Vector3.Normalize(Vector3.Cross(up, z)); var y = Vector3.Cross(z, x); return Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1)); }

    private void Set(in KappaJoints j)
    {
        void Put(int i, Vector3 at, Quaternion turn, Vector3 size) => _bones[i] = _bones[i] with { Translation = at, Rotation = Quaternion.Normalize(turn), Scale = size };
        void Along(int i, Vector3 a, Vector3 b, Vector3 right, float wide = 1, float length = 0) { var f = Frame(a, b, right); Put(i, f.At, f.Turn, new(wide, length > 0 ? Vector3.Distance(a, b) / length : 1, wide)); }
        var chestAhead = Vector3.Cross(j.ChestUp, j.ChestRight); float full = 1 + .016f * j.Breath; Along(Pelvis, j.Root, j.Waist, j.HipRight); Along(Belly, j.Waist, j.Heart, Vector3.Normalize(j.HipRight + j.ChestRight), full); Along(Chest, j.Heart, j.Nape, j.ChestRight, full); Along(Neck, j.Nape, j.Skull, Vector3.Normalize(j.ChestRight + j.HeadRight), 1, Vector3.Distance(Nape, Head));
        // The shell sits on the back between waist and nape and does not bend.
        var trunk = Basis(j.ChestRight, Vector3.Normalize(j.Nape - j.Waist)); var straight = Basis(Vector3.UnitX, Vector3.Normalize(Nape - Waist)); var turn = trunk * Quaternion.Conjugate(straight); Put(Shell, Vector3.Lerp(j.Waist, j.Nape, .5f) + Vector3.Transform(ShellAt - Vector3.Lerp(Waist, Nape, .5f), turn), turn, Vector3.One);
        var hips = Basis(j.HipRight, j.HipUp); Put(Tail, j.Root + Vector3.Transform(Bind[Tail].At - Root, hips), hips * Bind[Tail].Turn, Vector3.One);
        // ---- The head
        var face = Basis(j.HeadRight, j.HeadUp); var skull = j.Skull; var large = new Vector3(HeadLarge); Vector3 At(Vector3 p) => skull + Vector3.Transform(p - Head, face) * HeadLarge; Put(Skull, skull, face, large); Put(Jaw, At(Hinge), face * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -j.Jaw * 1.35f), large); float puff = 1 + .10f * j.Puff; Put(Throat, At(Bind[Throat].At), face * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -j.Jaw * .5f), new Vector3(puff, 1 + .22f * j.Puff, puff) * HeadLarge);
        var gaze = Vector3.Transform(Vector3.Normalize(j.Watch - At(new(0, .92f, -.15f))), Quaternion.Conjugate(face));
        for (int s = 0; s < 2; s++)
        {
            var home = Side(EyeWay, s); var to = Vector3.Normalize(Vector3.Lerp(home, gaze, .42f)); var axis = Vector3.Cross(home, to); float sin = axis.Length(), angle = Math.Min(.55f, Asin(Math.Clamp(sin, 0, 1))); var roll = sin < 1e-4f ? Quaternion.Identity : Quaternion.CreateFromAxisAngle(axis / sin, angle); Put(Eye + s, At(Side(EyeAt, s)), face * roll, large);
            var hinge = Vector3.Normalize(Vector3.Cross(home, Vector3.UnitY)); Put(Lid + s, At(Side(EyeAt, s)), face * Quaternion.CreateFromAxisAngle(hinge, float.Lerp(.24f, -.72f, Math.Clamp(j.Shut, -.4f, 1)) + .25f * Math.Clamp(gaze.Y, -.6f, .6f)), large);
            Arm(s, s == 0 ? j.LeftArm : j.RightArm, j); Foot(s, s == 0 ? j.LeftLeg : j.RightLeg, j);
        }
        void Arm(int s, in KappaJoints.Limb a, in KappaJoints j)
        {
            int b = KappaBody.Arm + s * ArmBones; float thin = 1 / Sqrt(a.Long); Along(b, a.A, a.B, j.ChestRight, thin, Vector3.Distance(ArmAt[0], ArmAt[1])); Along(b + 1, a.B, a.C, j.ChestRight, thin, Vector3.Distance(ArmAt[1], ArmAt[2])); var hand = Frame(a.C, a.D, Vector3.Cross(chestAhead, Vector3.UnitY) is var r && r.LengthSquared() > .01f ? r : j.ChestRight); Put(b + 2, hand.At, hand.Turn, Vector3.One);
            var home = Bind[b + 2]; var turn = hand.Turn * Quaternion.Conjugate(home.Turn); var across = Vector3.Transform(Side(Across, s) * (s == 0 ? -1 : 1), hand.Turn * Quaternion.Conjugate(home.Turn));
            for (int f = 0; f < 4; f++)
            {
                Vector3 g0 = Side(Fingers[f][0], s), g1 = Side(Fingers[f][1], s), g2 = Side(Fingers[f][2], s); float curl = j.Curl * (f == 0 ? .7f : 1) - .10f * j.Spread, wide = j.Spread * (f - 1.5f) * .10f * (s == 0 ? 1 : -1); var palm = Vector3.Transform(Vector3.Normalize(ArmAt[3] - ArmAt[2]) is var w ? Side(w, s) : default, turn); var normal = Vector3.Normalize(Vector3.Cross(across, palm));
                var bend = Quaternion.CreateFromAxisAngle(across, -1.15f * curl) ; var more = Quaternion.CreateFromAxisAngle(across, -1.45f * curl); var fan = Quaternion.CreateFromAxisAngle(normal, wide); var at = a.C + Vector3.Transform(g0 - home.At, turn); var one = Vector3.Transform(Vector3.Transform(Vector3.Transform(g1 - g0, turn), fan), bend); var two = Vector3.Transform(Vector3.Transform(Vector3.Transform(Vector3.Transform(g2 - g1, turn), fan), bend), more);
                int k = b + 3 + f * 2; Along(k, at, at + one, across); Along(k + 1, at + one, at + one + two, across);
            }
        }
        void Foot(int s, in KappaJoints.Limb l, in KappaJoints j)
        {
            int b = Leg + s * LegBones; var out_ = Vector3.Normalize(Vector3.Cross(Vector3.Normalize(l.D - l.C with { Y = l.D.Y }) , Vector3.UnitY)); if (out_.LengthSquared() < .5f) out_ = j.HipRight; Along(b, l.A, l.B, j.HipRight, 1, Vector3.Distance(LegAt[0], LegAt[1])); Along(b + 1, l.B, l.C, j.HipRight, 1, Vector3.Distance(LegAt[1], LegAt[2])); Along(b + 2, l.C, l.D, out_);
            var way = l.D - l.C; var toes = Vector3.Normalize(Vector3.Lerp(way, way with { Y = 0 }, l.Long)); Along(b + 3, l.D, l.D + Vector3.Normalize(toes - new Vector3(0, .14f * l.Long, 0)), out_);
        }
    }
}
