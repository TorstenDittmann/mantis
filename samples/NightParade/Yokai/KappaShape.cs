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
    private readonly HairMesh _mesh = KappaLook.Hair();
    private readonly Hair _hair = new(KappaLook.Style, new() { Stiffness = .06f, Hold = .06f, Settling = 4, Room = .003f, Drag = .5f });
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
        var j = KappaJoints.Between(before, now, blend); Set(j); float far = Vector3.Distance(eye, j.Heart);
        var pose = far < 3.2f ? _near ??= KappaLook.Near.CreatePose(SkinningMode.Gpu) : far < 14 ? _middle ??= KappaLook.Middle.CreatePose(SkinningMode.Gpu) : _far ??= KappaLook.Far.CreatePose(SkinningMode.Gpu);
        pose.SetLocal(_bones); pose.AddTo(scene, Matrix4x4.Identity, new(wet, Math.Clamp(j.Full * 1.4f, 0, 1), .8f, own));
        var head = HeadAt(j); if (far < 26) scene.Batches.Add(_mesh.Draw(_hair, blend));
        if (j.Full < .03f || far > 40) return;
        // The water lies level, whatever the dish does. When there is less of it, the pool is smaller and deeper down.
        float deep = (1 - j.Full) * .026f, wide = DishWide * Sqrt(Math.Max(.02f, 1 - deep * deep / (.0302f * .0302f))) + .003f; var up = Vector3.Normalize(Vector3.Lerp(Vector3.TransformNormal(Vector3.UnitY, head), j.Level, .8f)); var middle = Vector3.Transform(Dish - Head + new Vector3(0, -.0045f - deep, 0), head); var side = Vector3.Normalize(Vector3.Cross(up, Vector3.TransformNormal(Vector3.UnitZ, head))); var front = Vector3.Cross(side, up);
        scene.Batches.Add(new(KappaLook.Water, [new(new Matrix4x4(side.X * wide, side.Y * wide, side.Z * wide, 0, up.X, up.Y, up.Z, 0, front.X * wide, front.Y * wide, front.Z * wide, 0, middle.X, middle.Y, middle.Z, 1), new(j.Full, Math.Min(1, j.Tremble), own * 7, 0))]));
    }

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
            var hinge = Vector3.Normalize(Vector3.Cross(home, Vector3.UnitY)); Put(Lid + s, At(Side(EyeAt, s)), face * Quaternion.CreateFromAxisAngle(hinge, float.Lerp(.60f, -.72f, Math.Clamp(j.Shut, 0, 1)) + .25f * Math.Clamp(gaze.Y, -.6f, .6f)), Vector3.One);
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
