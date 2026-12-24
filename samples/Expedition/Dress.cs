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
        new("tail0", .9f, 1.1f, new() { Weight = .36f, Stiffness = .16f, Drag = .85f, Settling = 1.8f, Sinking = 7, Room = .014f, Friction = .4f, Steps = 6, JumpDistance = .6f }, .006f),
        new("tail1", .9f, 1.1f, new() { Weight = .36f, Stiffness = .16f, Drag = .85f, Settling = 1.8f, Sinking = 7, Room = .014f, Friction = .4f, Steps = 6, JumpDistance = .6f }, .006f),
    ];

    public readonly ClothMesh FlagCut = ClothMesh.Sheet(ProjectGame.FlagWidth, ProjectGame.FlagHeight, 34, 22, thickness: .003f);
    public readonly Cloth Flag;
    private readonly Vector3[] _flagTargets;
    private readonly SkinPose _pose = Climber.Model.CreatePose(SkinningMode.Gpu);
    private readonly ClothCollider[] _body = new ClothCollider[20];
    private readonly Matrix4x4[] _rest = [.. Enumerable.Range(0, Climber.Model.Bones.Count).Select(i => Matrix4x4.Invert(World([.. Climber.Model.Bones], i), out var m) ? m : default)];
    private SkinPose? _probe;
    private float _stretch;

    private static readonly int ThighL = Bone("thigh_l"), ThighR = Bone("thigh_r"), CalfL = Bone("calf_l"), CalfR = Bone("calf_r"), MiddleL = Bone("middle_01_l"), MiddleR = Bone("middle_01_r"), Hips = Bone("pelvis"),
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
        // A point of the figure at rest, in the rig's space, as the bone carries it.
        Vector3 On(int bone, float x, float y, float z) => Vector3.Transform(Vector3.Transform(new(x, y, z), _rest[bone] * World(bones, bone)), root);
        int n = 0;
        void Limb(Vector3 from, Vector3 to, float thick, float thin) => _body[n++] = ClothCollider.Capsule(from, to, thick, thin);

        // The sizes are those of her trousers and boots. What comes last wins, so hands and rock push the coat, but never into a leg.
        Limb(On(FarmL, .415f, 1.175f, .11f), On(MiddleL, .523f, 1.04f, .27f), .045f, .045f);
        Limb(On(FarmR, -.415f, 1.175f, .11f), On(MiddleR, -.523f, 1.04f, .27f), .045f, .045f);
        // Away from the cliff the plane waits far off, because the cloth takes its colliders for new ones when their number changes.
        var rock = ClothCollider.Plane(new(0, 0, wall ?? -200), Vector3.UnitZ);
        _body[n++] = rock;
        Limb(On(Spine, -.050f, 1.04f, .035f), On(Spine, .050f, 1.04f, .035f), .116f, .116f);
        Limb(On(Hips, -.068f, .93f, .007f), On(Hips, .068f, .93f, .007f), .125f, .125f);
        foreach (var (side, thigh, calf) in ((float, int, int)[])[(1, ThighL, CalfL), (-1, ThighR, CalfR)])
        {
            var knee = On(thigh, side * .156f, .507f, .055f);
            Limb(On(thigh, side * .113f, .934f, -.012f), knee, .100f, .086f);
            Limb(On(thigh, side * .114f, .940f, .040f), knee, .102f, .086f);
            Limb(knee, On(calf, side * .157f, .184f, .012f), .087f, .083f);
        }
        Pieces[0].Cloth.Step(Pieces[0].Targets, wind, _body.AsSpan(0, n));
        n = 0;
        Vector3 At(int bone) => Vector3.Transform(World(bones, bone).Translation, root);
        Limb(At(ArmL), At(FarmL), .062f, .05f);
        Limb(At(ArmR), At(FarmR), .062f, .05f);
        Limb(At(FarmL), At(HandL), .042f, .032f);
        Limb(At(FarmR), At(HandR), .042f, .032f);
        // The ends of the scarf lie on the coat, and on the skirt over a lifted leg.
        Limb(On(ThighL, .114f, .940f, .040f), On(ThighL, .156f, .507f, .055f), .118f, .100f);
        Limb(On(ThighR, -.114f, .940f, .040f), On(ThighR, -.156f, .507f, .055f), .118f, .100f);
        for (int side = -1; side <= 1; side++)
        {
            var breast = On(Climber.Chest, side * .075f, 1.35f, .060f);
            Limb(On(Hips, side * .070f, .80f, .085f), On(Spine, side * .070f, 1.07f, .058f), .130f, .122f);
            Limb(On(Spine, side * .070f, 1.07f, .058f), breast, .122f, .117f);
            Limb(breast, On(Climber.Chest, side * .040f, 1.47f, .030f), .117f, .102f);
        }
        _body[n++] = rock;
        Pieces[1].Cloth.Step(Pieces[1].Targets, wind, _body.AsSpan(0, n));
        Pieces[2].Cloth.Step(Pieces[2].Targets, wind, _body.AsSpan(0, n));
        // The flag is far away for most of the way. It rests until she is on the summit.
        if (place.Translation.Y > Peak.Crest - 2.5f)
        {
            n = 0;
            _body[n++] = ClothCollider.Capsule(At(Spine), At(Climber.Neck), .16f, .12f);
            Flag.Step(_flagTargets, wind, _body.AsSpan(0, n));
        }
        foreach (var piece in Pieces)
        {
            piece.Measure();
            _stretch = Max(_stretch, piece.Stretch);
        }
    }

    /// <summary>How deep the skirt is in her trousers at its worst place, between its points as well as at them.</summary>
    private float Inside(Bone[] bones, in Matrix4x4 place)
    {
        const float Cell = .05f;
        static (int, int, int) At(Vector3 p) => ((int)Floor(p.X / Cell), (int)Floor(p.Y / Cell), (int)Floor(p.Z / Cell));
        (_probe ??= Climber.Model.CreatePose()).SetLocal(bones);
        var near = new Dictionary<(int, int, int), List<(Vector3 At, Vector3 Out)>>();
        foreach (var v in _probe.Meshes[Climber.Part("trousers")].Vertices)
        {
            var at = Vector3.Transform(v.Position, place);
            if (!near.TryGetValue(At(at), out var list)) near[At(at)] = list = [];
            list.Add((at, Vector3.TransformNormal(v.Normal, place)));
        }
        var cloth = Pieces[0].Cloth;
        var corners = Pieces[0].Cut.Design.Triangles;
        float worst = 0;
        for (int i = 0; i < corners.Length; i += 3)
        {
            Vector3 a = cloth.At(corners[i]), b = cloth.At(corners[i + 1]), c = cloth.At(corners[i + 2]);
            foreach (var p in (ReadOnlySpan<Vector3>)[a, (a + b) / 2, (a + b + c) / 3])
            {
                var (x, y, z) = At(p);
                float close = Cell * Cell, depth = 0;
                for (int k = 0; k < 27; k++)
                    if (near.TryGetValue((x + k % 3 - 1, y + k / 3 % 3 - 1, z + k / 9 - 1), out var list))
                        foreach (var (at, away) in list)
                            if (Vector3.DistanceSquared(at, p) is var d && d < close) (close, depth) = (d, Vector3.Dot(away, at - p));
                worst = Max(worst, depth);
            }
        }
        return worst;
    }

    public JsonObject State(Bone[] bones, in Matrix4x4 place, int tick)
    {
        float sway = 0;
        foreach (var piece in Pieces)
            for (int i = 0; i < piece.Targets.Length; i++) sway = Max(sway, Vector3.Distance(piece.Cloth.At(i), piece.Targets[i]));
        // Looking costs more than simulating, so it is for some ticks only.
        return new() { ["inside"] = tick % 20 == 0 ? Math.Round(Inside(bones, place), 3) : 0, ["stretch"] = Math.Round(_stretch, 4), ["sway"] = Math.Round(sway, 3), ["flag"] = Math.Round(Flag.At(Flag.Design.Points.Length - 1).Y, 3) };
    }
}
