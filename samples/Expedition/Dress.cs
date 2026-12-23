using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>What moves in the wind: the skirt of her coat, the two ends of the scarf and the flag.</summary>
internal sealed class Dress
{
    /// <summary>Clothes that hang from her. Each follows its part of the rig and strays farther from it towards its end.</summary>
    internal sealed class Piece
    {
        public readonly int Part;
        public readonly ClothMesh Cut;
        public readonly Cloth Cloth;
        public readonly Vector3[] Targets;
        public float Stretch;

        public Piece(string name, float reach, float power, ClothSettings settings, float thickness)
        {
            Part = Climber.Part(name);
            var mesh = Climber.Model.Parts[Part].Mesh;
            Cut = new(mesh, thickness);
            float top = mesh.Vertices.Max(v => v.Position.Y), low = mesh.Vertices.Min(v => v.Position.Y);
            Cloth = new(Cut.Design, p => (top - p.Y) / (top - low) is var t && t < .05f ? 0 : reach * Pow(t, power), settings);
            Targets = new Vector3[Cut.Design.Points.Length];
        }

        /// <summary>The share of edges that are half as long again as they were cut.</summary>
        public void Measure()
        {
            ReadOnlySpan<int> t = Cut.Design.Triangles;
            var p = Cut.Design.Points;
            int torn = 0;
            for (int i = 0; i < t.Length; i += 3)
                if (Vector3.DistanceSquared(Cloth.At(t[i]), Cloth.At(t[i + 1])) > 2.25f * Vector3.DistanceSquared(p[t[i]], p[t[i + 1]])) torn++;
            Stretch = torn * 3f / t.Length;
        }
    }

    public readonly Piece[] Pieces =
    [
        new("skirt", .34f, 1.25f, new() { Weight = .5f, Stiffness = .28f, Drag = .7f, Settling = 3.2f, Sinking = 6, Room = .016f, Friction = .3f, Steps = 6, JumpDistance = .6f }, .004f),
        new("tail0", .9f, 1.1f, new() { Weight = .30f, Stiffness = .14f, Drag = .85f, Settling = 1.1f, Sinking = 2, Room = .014f, Friction = .4f, Steps = 6, JumpDistance = .6f }, .006f),
        new("tail1", .9f, 1.1f, new() { Weight = .30f, Stiffness = .14f, Drag = .85f, Settling = 1.1f, Sinking = 2, Room = .014f, Friction = .4f, Steps = 6, JumpDistance = .6f }, .006f),
    ];

    public readonly ClothMesh FlagCut = ClothMesh.Sheet(ProjectGame.FlagWidth, ProjectGame.FlagHeight, 34, 22, thickness: .003f);
    public readonly Cloth Flag;
    private readonly Vector3[] _flagTargets;
    private readonly SkinPose _pose = Climber.Model.CreatePose(SkinningMode.Gpu);
    private readonly ClothCollider[] _body = new ClothCollider[16];
    private float _stretch;

    private static readonly int ThighL = Bone("thigh_l"), ThighR = Bone("thigh_r"), CalfL = Bone("calf_l"), CalfR = Bone("calf_r"), FootL = Bone("foot_l"), FootR = Bone("foot_r"),
        ArmL = Bone("upperarm_l"), ArmR = Bone("upperarm_r"), FarmL = Bone("lowerarm_l"), FarmR = Bone("lowerarm_r"), HandL = Bone("hand_l"), HandR = Bone("hand_r"), Spine = Bone("spine_01");

    private static int Bone(string name) => Climber.Model.FindBone(name);

    public Dress()
    {
        float left = FlagCut.Design.Points.ToArray().Min(p => p.X);
        Flag = new(FlagCut.Design, p => p.X - left < .01f ? 0 : float.PositiveInfinity, new() { Weight = .13f, Stiffness = .06f, Drag = 1, Damping = .5f, Room = .01f, Steps = 7, JumpDistance = 2 });
        _flagTargets = new Vector3[FlagCut.Design.Points.Length];
    }

    /// <summary>A bone in the space of the rig.</summary>
    public static Matrix4x4 World(ReadOnlySpan<Bone> bones, int bone)
    {
        var m = Matrix4x4.Identity;
        for (; bone >= 0; bone = bones[bone].Parent)
            m *= Matrix4x4.CreateScale(bones[bone].Scale) * Matrix4x4.CreateFromQuaternion(bones[bone].Rotation) * Matrix4x4.CreateTranslation(bones[bone].Translation);
        return m;
    }

    private void Place(Bone[] bones, in Matrix4x4 place, float flag)
    {
        _pose.SetLocal(bones);
        foreach (var piece in Pieces) piece.Cut.Targets(_pose.Meshes[piece.Part], place, piece.Targets);
        // The flag flies with the wind from its pole.
        var points = FlagCut.Design.Points;
        float left = float.MaxValue, top = float.MinValue;
        foreach (var p in points) (left, top) = (Min(left, p.X), Max(top, p.Y));
        for (int i = 0; i < points.Length; i++)
            _flagTargets[i] = ProjectGame.Pole + new Vector3(-(points[i].X - left) - .035f, flag + points[i].Y - top, -.12f * (points[i].X - left));
    }

    public void Reset(Bone[] bones, in Matrix4x4 place, WindField wind, ProjectGame game)
    {
        Place(bones, place, ProjectGame.FlagLow);
        foreach (var piece in Pieces) piece.Cloth.Reset(piece.Targets);
        Flag.Reset(_flagTargets);
        // Hang for a second before the visit begins.
        for (int i = 0; i < 60; i++) Step(bones, place, wind, null, game);
        _stretch = 0;
    }

    /// <param name="wall">Where the rock begins in front of her while she climbs.</param>
    public void Step(Bone[] bones, in Matrix4x4 place, WindField wind, float? wall, ProjectGame game)
    {
        Place(bones, place, game.FlagTop(1));
        var root = place;
        Vector3 At(int bone, float x = 0, float y = 0, float z = 0) => Vector3.Transform(World(bones, bone).Translation, root) + Vector3.TransformNormal(new(x, y, z), root);
        Vector3 hipL = At(ThighL), hipR = At(ThighR), kneeL = At(CalfL), kneeR = At(CalfR), ankleL = At(FootL), ankleR = At(FootR), belly = At(Spine), chest = At(Climber.Chest), neck = At(Climber.Neck);
        int n = 0;
        _body[n++] = ClothCollider.Capsule(Vector3.Lerp(hipL, kneeL, .16f), kneeL, .084f, .064f);
        _body[n++] = ClothCollider.Capsule(Vector3.Lerp(hipR, kneeR, .16f), kneeR, .084f, .064f);
        _body[n++] = ClothCollider.Capsule(kneeL, ankleL, .070f, .062f);
        _body[n++] = ClothCollider.Capsule(kneeR, ankleR, .070f, .062f);
        _body[n++] = ClothCollider.Capsule((hipL + hipR) / 2 + new Vector3(0, -.02f, 0), belly, .115f, .105f);
        if (wall is { } z) _body[n++] = ClothCollider.Plane(new(0, 0, z), Vector3.UnitZ);
        Pieces[0].Cloth.Step(Pieces[0].Targets, wind, _body.AsSpan(0, n));
        n = 0;
        _body[n++] = ClothCollider.Capsule(belly, chest, .125f, .135f);
        _body[n++] = ClothCollider.Capsule(chest, neck, .135f, .075f);
        _body[n++] = ClothCollider.Capsule((hipL + hipR) / 2, belly, .135f, .125f);
        _body[n++] = ClothCollider.Capsule(At(ArmL), At(FarmL), .062f, .05f);
        _body[n++] = ClothCollider.Capsule(At(ArmR), At(FarmR), .062f, .05f);
        _body[n++] = ClothCollider.Capsule(At(FarmL), At(HandL), .05f, .04f);
        _body[n++] = ClothCollider.Capsule(At(FarmR), At(HandR), .05f, .04f);
        if (wall is { } w) _body[n++] = ClothCollider.Plane(new(0, 0, w), Vector3.UnitZ);
        Pieces[1].Cloth.Step(Pieces[1].Targets, wind, _body.AsSpan(0, n));
        Pieces[2].Cloth.Step(Pieces[2].Targets, wind, _body.AsSpan(0, n));
        // The flag is far away for most of the way. It rests until she is on the summit.
        if (place.Translation.Y > Peak.Crest - 2.5f)
        {
            n = 0;
            _body[n++] = ClothCollider.Capsule(belly, neck, .16f, .12f);
            Flag.Step(_flagTargets, wind, _body.AsSpan(0, n));
        }
        foreach (var piece in Pieces)
        {
            piece.Measure();
            _stretch = Max(_stretch, piece.Stretch);
        }
    }

    public JsonObject State()
    {
        float sway = 0;
        foreach (var piece in Pieces)
            for (int i = 0; i < piece.Targets.Length; i++) sway = Max(sway, Vector3.Distance(piece.Cloth.At(i), piece.Targets[i]));
        return new() { ["stretch"] = Math.Round(_stretch, 4), ["sway"] = Math.Round(sway, 3), ["flag"] = Math.Round(Flag.At(Flag.Design.Points.Length - 1).Y, 3) };
    }
}
