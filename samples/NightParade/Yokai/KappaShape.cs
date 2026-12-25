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
    private readonly Joint[] _bones = (Joint[])Rest.Clone();
    private SkinPose? _near, _middle, _far;
    private readonly HairMesh?[] _mesh = new HairMesh?[3];
    private readonly Hair _hair = new(KappaLook.Style, new() { Stiffness = .09f, Hold = .10f, Settling = 9, Gravity = 15, Room = .003f, Drag = .4f });
    private bool _combed; private Vector3 _was;

    /// <summary>Once in each tick: the hair. It changes nothing but the picture.</summary>
    public void Tick(in KappaJoints now, WindField? wind = null)
    {
        var head = HeadAt(now); if (!_combed || Vector3.Distance(_was, now.Skull) > .7f) _hair.Reset(head); _combed = true; _was = now.Skull; Vector3 On(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z) - Head, head); var back = now.Heart + (now.Nape - now.Heart) * .6f; var ahead = Vector3.Cross(now.ChestUp, now.ChestRight);
        _hair.Step(head, wind, [ClothCollider.Capsule(On(-.018f, .905f, -.082f), On(.018f, .905f, -.082f), .087f), ClothCollider.Sphere(On(0, .868f, -.095f), .078f), ClothCollider.Capsule(now.LeftArm.A, now.RightArm.A, .052f), ClothCollider.Sphere(back - ahead * .10f, .085f)]);
    }
    private static Matrix4x4 HeadAt(in KappaJoints j) { var z = Vector3.Normalize(Vector3.Cross(j.HeadRight, j.HeadUp)); var x = Vector3.Normalize(Vector3.Cross(j.HeadUp, z)); var y = Vector3.Cross(z, x); return new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, j.Skull.X, j.Skull.Y, j.Skull.Z, 1); }

    /// <param name="wet">How wet it is, from 0 to 1.</param>
    public void Draw(Scene scene, Vector3 eye, in KappaJoints before, in KappaJoints now, float blend, float wet = .7f, float own = 0)
    {
        if (!Later.Here("yokai_kappa_")) return; var j = KappaJoints.Between(before, now, blend); Set(j); float far = Vector3.Distance(eye, j.Heart);
        var pose = far < 3.2f ? _near ??= KappaLook.Near.CreatePose(SkinningMode.Gpu) : far < 14 ? _middle ??= KappaLook.Middle.CreatePose(SkinningMode.Gpu) : _far ??= KappaLook.Far.CreatePose(SkinningMode.Gpu);
        pose.SetLocal(_bones); pose.AddTo(scene, Matrix4x4.Identity, new(wet, Math.Clamp(j.Full * 1.4f, 0, 1), .8f, own));
        var head = HeadAt(j); Falling(scene, blend); if (far < 26) { int level = far < 3.2f ? 0 : far < 14 ? 1 : 2; scene.Batches.Add((_mesh[level] ??= KappaLook.Hair(level)).Draw(_hair, blend)); }
        if (j.Full < .03f || far > 40) return;
        Water(scene, j, head, own);
    }

    /// <summary>The water lies level, whatever the dish does: the plane cuts the hollow of the bone in an ellipse, which is a circle in a space where the hollow is a ball.</summary>
    private static void Water(Scene scene, in KappaJoints j, Matrix4x4 head, float own)
    {
        const float wide = DishWide, deep = .036f; Matrix4x4.Invert(head, out var inward); var level = Vector3.Normalize(Vector3.TransformNormal(Vector3.Normalize(Vector3.Lerp(Vector3.TransformNormal(Vector3.UnitY, head), j.Level, .9f)), inward)); if (level.Y < .05f) return;
        var hollow = new Vector3(wide, deep, wide); var m = level * hollow; m = Vector3.Normalize(m); float over = -Sqrt(Math.Max(0, 1 - m.Y * m.Y)), d = Math.Min(-1 + .88f * j.Full, over); if (d < -.985f) return;
        float r = Sqrt(1 - d * d) * 1.015f; var e1 = Vector3.Normalize(Vector3.Cross(m, Vector3.UnitZ)); var e2 = Vector3.Cross(e1, m); Vector3 On(Vector3 v) => Vector3.TransformNormal(v * hollow, head); Vector3 x = On(e1 * r), z = On(e2 * r), up = Vector3.TransformNormal(level, head), at = Vector3.Transform(Dish + new Vector3(0, .006f, 0) - Head, head) + On(m * d);
        scene.Batches.Add(new(KappaLook.Water, [new(new Matrix4x4(x.X, x.Y, x.Z, 0, up.X, up.Y, up.Z, 0, z.X, z.Y, z.Z, 0, at.X, at.Y, at.Z, 1), new(j.Full, Math.Min(1, j.Tremble), own * 7, 0))]));
    }

    // What runs over the rim: drops that fall one behind the other, drawn as one string while they are close.
    private readonly List<Drop> _drops = []; private uint _dice = 1;
    private sealed class Drop { public Vector3 At, Was, Go, Side; public float Size; public int String, Age, Bead; public bool Lies, Heavy; }
    private int _string, _bead; private readonly List<(Vector3 At, float Wet)> _patches = [];
    private float Any() { _dice = _dice * 1664525 + 1013904223; return (_dice >> 8) / 16777216f; }
    /// <param name="floor">How high the ground is.</param>
    public void Pour(in KappaJoints before, in KappaJoints now, Func<Vector3, float> floor)
    {
        foreach (var d in _drops) { d.Was = d.At; d.Age++; if (d.Lies) continue; d.Go -= new Vector3(0, 9.81f / 60, 0); d.At += d.Go / 60; float h = floor(d.At); if (d.At.Y < h + .004f) { d.At = d.At with { Y = h + .003f }; d.Lies = true; d.Age = 0; if (d.String >= 0 || d.Heavy) { if (_patches.Count == 0 || Vector3.Distance(_patches[^1].At, d.At) > .16f) { if (_patches.Count > 11) _patches.RemoveAt(0); _patches.Add((d.At, 0)); } _patches[^1] = (_patches[^1].At, Math.Min(1, _patches[^1].Wet + d.Size * 1.1f)); } if (d.Size > .004f) for (int i = 0; i < 5; i++) { float turn = Any() * Tau, fast = .35f + .75f * Any(); _splash.Add(new() { At = d.At, Was = d.At, Go = new(Sin(turn) * fast, .6f + Any() * 1.5f, Cos(turn) * fast), Size = .0014f + Any() * Any() * .0045f, String = -1 }); } } }
        // Below the knee the string has torn: what was next to each other gathers in single drops that wobble down on their own.
        foreach (var d in _drops) if (d.String >= 0 && !d.Lies && d.Age > 13 + 7 * Noise.Dice(d.Bead / 5, 3, 9)) { d.String = -1; if (d.Bead % 5 == 3) { d.Heavy = true; d.Size *= .42f + .34f * Any(); d.Go += new Vector3(Any() - .5f, (Any() - .5f) * .5f, Any() - .5f) * .22f; } else if (Any() < .14f) { d.Size *= .16f; d.Go += new Vector3(Any() - .5f, Any() * .4f, Any() - .5f) * .5f; } else { d.Lies = true; d.Age = 99; } }
        _drops.AddRange(_splash); _splash.Clear(); _drops.RemoveAll(d => d.Lies && d.Age > (d.String < 0 ? 1 : 3)); if (now.Spill <= .0004f) { _string++; return; }
        var pace = now.Lip - before.Lip; var out_ = now.Lip - now.Skull; out_.Y = 0; if (out_.LengthSquared() > 1e-6f) out_ = Vector3.Normalize(out_); float size = .003f + .0165f * Sqrt(Math.Min(1, now.Spill / .02f));
        for (int i = 1; i >= 0; i--) { var go = pace * 24 + out_ * (.10f + .30f * size / .0165f) + new Vector3(Any() - .5f, 0, Any() - .5f) * .004f; _drops.Add(new() { At = now.Lip + go * (i * .5f / 60), Was = now.Lip - pace * (1 - i * .5f), Go = go - new Vector3(0, i * .5f * 9.81f / 60, 0), Side = new(-out_.Z, 0, out_.X), Size = size, String = _string, Bead = _bead++ }); }
        if (Any() < .5f) _drops.Add(new() { At = now.Lip, Was = now.Lip, Go = pace * 20 + out_ * .3f + new Vector3(Any() - .5f, Any() * .5f, Any() - .5f) * .7f, Size = .002f + .003f * Any(), String = -1 });
    }
    private readonly List<Drop> _splash = [];
    private static float Wobble(Drop d) => Sin(d.Age * .9f + d.Bead);
    private void Falling(Scene scene, float blend)
    {
        if (_patches.Count > 0) scene.Batches.Add(new(KappaLook.Patch, [.. _patches.Select(p => new Instance(Matrix4x4.CreateScale(.34f, 1, .34f) * Matrix4x4.CreateTranslation(p.At + new Vector3(0, .002f, 0)), new(0, 1, .25f + .6f * p.Wet, 0)))]));
        if (_drops.Count == 0) return; Vector3 At(Drop d) => Vector3.Lerp(d.Was, d.At, blend); var balls = _drops.Where(d => d.String < 0 && !d.Lies).Select(d => new Instance(Matrix4x4.CreateScale(d.Size * (1 - .16f * Wobble(d)), d.Size * (1.10f + .30f * Wobble(d)), d.Size * (1 - .16f * Wobble(d))) * Matrix4x4.CreateTranslation(At(d)), Vector4.Zero)).ToArray(); if (balls.Length > 0) scene.Batches.Add(new(KappaLook.Bead, balls));
        // Each string is one long skin over its drops. It gets thinner the faster it falls, and it leaves the rim as a sheet.
        int used = 0; foreach (var string_ in _drops.Where(d => d.String >= 0).GroupBy(d => d.String))
        {
            var line = string_.ToArray(); if (line.Length < 3) continue; if (_streams.Count == used) _streams.Add(KappaLook.Stream.CreatePose(SkinningMode.Gpu)); int n = KappaLook.Rings; var at = new Vector3[n]; var turn = new Quaternion[n]; var wide = new Vector2[n];
            for (int i = 0; i < n; i++) { float t = i / (n - 1f) * (line.Length - 1), age = blend; int k = Math.Min((int)t, line.Length - 2); var (p, q) = (line[k], line[k + 1]); t -= k; at[i] = Vector3.Lerp(At(p), At(q), t); float fast = Vector3.Lerp(p.Go, q.Go, t).Length(), g = float.Lerp(p.Size, q.Size, t) / Sqrt(1 + .55f * fast) * Math.Min(1, Math.Min(i, n - 1 - i) / 2f + .05f); age += float.Lerp(p.Age, q.Age, t); // Falling water cannot stay a rod. It swells and narrows, and in the end it is a row of drops.
                float beat = Sin((p.Bead + t) * .52f) * .75f + .25f * Sin((p.Bead + t) * .23f + 2), torn = Math.Clamp(age * .062f - .25f, 0, 1.35f); g *= Math.Max(.03f, 1 + torn * (beat > 0 ? .75f * beat : 1.0f * beat)); float broad = 1 + 2.2f * Exp(-age * .20f); wide[i] = new(g * broad, g / broad); }
            for (int i = 0; i < n; i++) { var y = at[Math.Min(n - 1, i + 1)] - at[Math.Max(0, i - 1)]; y = y.LengthSquared() < 1e-10f ? -Vector3.UnitY : Vector3.Normalize(y); turn[i] = Frame(default, y, line[Math.Min(line.Length - 1, i * line.Length / n)].Side).Turn; _rings[i] = new($"w{i}", -1, at[i], turn[i], new(wide[i].X, Math.Max(.05f, Vector3.Distance(at[i], at[Math.Min(n - 1, i + 1)]) / KappaLook.Gap), wide[i].Y)); }
            _streams[used].SetLocal(_rings); _streams[used].AddTo(scene, Matrix4x4.Identity, new(.34f, 0, 0, 0)); if (++used == 4) break;
        }
    }
    private readonly List<SkinPose> _streams = []; private readonly Joint[] _rings = new Joint[KappaLook.Rings];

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
        var face = Basis(j.HeadRight, j.HeadUp); var skull = j.Skull; Vector3 At(Vector3 p) => skull + Vector3.Transform(p - Head, face); Put(Skull, skull, face, Vector3.One); Put(Jaw, At(Hinge), face * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -j.Jaw * 1.35f), Vector3.One); float puff = 1 + .10f * j.Puff; Put(Throat, At(Bind[Throat].At), face * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -j.Jaw * .5f), new(puff, 1 + .22f * j.Puff, puff));
        var gaze = Vector3.Transform(Vector3.Normalize(j.Watch - At(new(0, .92f, -.15f))), Quaternion.Conjugate(face));
        for (int s = 0; s < 2; s++)
        {
            var home = Side(EyeWay, s); var to = Vector3.Normalize(Vector3.Lerp(home, gaze, .42f)); var axis = Vector3.Cross(home, to); float sin = axis.Length(), angle = Math.Min(.55f, Asin(Math.Clamp(sin, 0, 1))); var roll = sin < 1e-4f ? Quaternion.Identity : Quaternion.CreateFromAxisAngle(axis / sin, angle); Put(Eye + s, At(Side(EyeAt, s)), face * roll, Vector3.One);
            var hinge = Vector3.Normalize(Vector3.Cross(home, Vector3.UnitY)); Put(Lid + s, At(Side(EyeAt, s)), face * Quaternion.CreateFromAxisAngle(hinge, float.Lerp(.24f, -.72f, Math.Clamp(j.Shut, -.4f, 1)) + .25f * Math.Clamp(gaze.Y, -.6f, .6f)), Vector3.One);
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
