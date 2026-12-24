using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The lord's shadow, which moves before he does. His body casts none. A second body that nobody sees casts it in every light, posed as he will
/// be <see cref="Lead"/> ticks from now: in the move he is in, or in the one that <see cref="Fighter.Omen"/> says comes next.
/// </summary>
internal sealed class Shade
{
    /// <summary>How far ahead of him it is, in ticks.</summary>
    public const int Lead = 26;
    /// <summary>Whose shadow goes ahead.</summary>
    public static bool Leads(Fighter fighter) => fighter.Kind.Name == "radu";

    private sealed class Ghost(Fighter owner)
    {
        public readonly Fighter Owner = owner;
        public readonly Bone[] Now = owner.Bones.ToArray(), Before = owner.Bones.ToArray(), Next = new Bone[Rig.Count];
        public Vector3 At = owner.Feet, AtBefore = owner.Feet; public float Yaw = owner.Yaw, YawBefore = owner.Yaw, Reach;
        public SkinPose? Pose; public float Stands;
    }
    private readonly List<Ghost> _ghosts = [];

    public void Reset() => _ghosts.Clear();

    public void Tick(World world)
    {
        _ghosts.RemoveAll(g => !world.Foes.Contains(g.Owner));
        foreach (var foe in world.Foes)
        {
            if (!Leads(foe)) continue;
            var ghost = _ghosts.Find(g => g.Owner == foe); if (ghost == null) _ghosts.Add(ghost = new(foe));
            if (world.Facts.Contains("shadow-stands") && !world.Facts.Contains("radu-stands")) Rise(ghost, foe); else { ghost.Stands = 0; Foresee(ghost, foe, world.Tick); }
        }
    }

    // Before the fight he sits and his shadow gets up. It stands on the wall behind the throne, thrown there by a low light in front of the steps,
    // and later it lifts an arm and calls him.
    private static readonly Vector3 Lamp = new(7.4f, Layout.HallFloor + .30f, -86.0f), Wall = new(-4.8f, Layout.HallFloor + 1.0f, Layout.HallNorth);
    private static readonly Pose Calls = new Key(0) { Fist = new(.70f, 1.50f, .16f), ElbowL = 0, Head = new(-38, 4, 0) }.On(Stances.Calm);

    private static void Rise(Ghost ghost, Fighter lord)
    {
        ghost.Now.CopyTo(ghost.Before, 0); ghost.Stands++; var kind = lord.Kind; float up = Skies.Smooth(0, 95, ghost.Stands), calls = Skies.Smooth(190, 265, ghost.Stands);
        var pose = Pose.Lerp(kind.Calm, Calls, calls); var (left, right) = kind.CalmFeet; Span<Bone> stands = new Bone[Rig.Count];
        Skeleton.Solve(pose, new(new(left.X, Rig.Ankle, left.Y), left.Z * PI / 180, 0), new(new(right.X, Rig.Ankle, right.Y), right.Z * PI / 180, 0), kind.Paired, stands, kind.Arms, kind.Legs, broad: kind.Broad, plated: kind.Plated);
        for (int i = 0; i < Rig.Count; i++) ghost.Now[i] = Bone.Lerp(lord.Bones[i], stands[i], up);
        // A third of the way from the light, so its shadow is three times his height and fits on the bare wall beside the throne.
        var at = Vector3.Lerp(Lamp, Wall, .33f) - new Vector3(0, .9f * (1 - up), 0);
        (ghost.AtBefore, ghost.YawBefore) = ghost.Stands <= 1 ? (at, 0) : (ghost.At, ghost.Yaw); (ghost.At, ghost.Yaw) = (at, .25f);
    }

    private static void Foresee(Ghost ghost, Fighter lord, int tick)
    {
        Vector3 at = lord.Feet; bool strikes = false; var omen = lord.Omen; int soon = omen is { } o ? tick + Lead - o.Tick : -1; var move = lord.Motion; bool goes = move != null && lord.Doing == Doing.Moving;
        if (soon >= 0 && (!goes || lord.At + Lead > move!.Length)) { at = lord.Foresee(omen!.Value.Move, soon, ghost.Next).Translation; strikes = omen.Value.Move.Cuts.Length > 0; }
        else if (goes)
        {
            // The body has already gone a part of the way that the move travels.
            var gone = lord.Kind.Film(move!).Travel(lord.At) with { Y = 0 }; at = lord.Foresee(move!, Min(lord.At + Lead, move!.Length), ghost.Next).Translation - Vector3.Transform(gone * lord.Kind.Scale, Turn.Yaw(lord.Yaw));
            strikes = move.Cuts.Length > 0;
        }
        else lord.Bones.CopyTo(ghost.Next);
        // It reaches a little farther than any arm of flesh.
        ghost.Reach += ((strikes ? .16f : .03f) - ghost.Reach) * .10f;
        foreach (int bone in (ReadOnlySpan<int>)[Rig.ForeL, Rig.ForeR, Rig.HandL, Rig.HandR]) ghost.Next[bone] = ghost.Next[bone] with { Translation = ghost.Next[bone].Translation * (1 + ghost.Reach) };
        ghost.Now.CopyTo(ghost.Before, 0); (ghost.AtBefore, ghost.YawBefore) = (ghost.At, ghost.Yaw);
        bool jumped = Vector3.DistanceSquared(ghost.At, at) > 9; float ease = jumped ? 1 : .36f;
        for (int i = 0; i < Rig.Count; i++) ghost.Now[i] = Bone.Lerp(ghost.Now[i], ghost.Next[i], ease);
        ghost.At = Vector3.Lerp(ghost.At, at, ease); ghost.Yaw += Turn.Wrap(lord.Yaw - ghost.Yaw) * ease;
        if (jumped) { ghost.Now.CopyTo(ghost.Before, 0); (ghost.AtBefore, ghost.YawBefore) = (ghost.At, ghost.Yaw); }
    }

    /// <summary>Metres from the eye up to which the shadow is cast. The hall is shorter.</summary>
    private const float Seen = 60;

    public void Draw(Scene scene, Vector3 eye, float blend)
    {
        foreach (var g in _ghosts)
        {
            // He keeps it until more than half of him is ash.
            if (Vector3.Distance(g.At, eye) > Seen || g.Owner.Ash > .6f) continue;
            // An outline needs only the lightest body.
            var kind = g.Owner.Kind; if (g.Pose == null) { var body = Bodies.Models.TryGetValue(kind.Name, out var made) ? made() : Dummy.Model(!kind.Paired); g.Pose = (Suit.Lesser.TryGetValue(body, out var less) ? less.Far : body).CreatePose(SkinningMode.Gpu); }
            g.Pose.Blend(g.Before, g.Now, blend);
            g.Pose.AddTo(scene, Rig.Placement(Vector3.Lerp(g.AtBefore, g.At, blend), g.YawBefore + Turn.Wrap(g.Yaw - g.YawBefore) * blend, kind.Scale), Vector4.One, RenderPass.Shadow);
        }
    }

    /// <summary>In the hall the moon finds him wherever he stands: a cold beam from the rose window that lays his shadow down the floor toward the doors.</summary>
    public void Beam(List<LocalLight> lights, float strength)
    {
        foreach (var g in _ghosts)
        {
            if (g.Stands > 0)
            {
                var way = Vector3.Normalize(Wall + new Vector3(0, 3.9f, 0) - Lamp); lights.Add(LocalLight.Spot(Lamp, new Vector3(270, 118, 38) * Skies.Smooth(0, 70, g.Stands), 36, way, .22f, .40f, true) with { Scatter = .12f }); continue;
            }
            var from = Layout.RoseWindow + new Vector3(0, -.5f, 1.4f); var to = g.Owner.Middle - from; float far = to.Length(); if (far < 2 || strength <= 0) continue;
            float wide = Atan(2.6f / far); lights.Add(LocalLight.Spot(from, new Vector3(.62f, .74f, 1) * (strength * far * far), far + 26, to / far, wide * .55f, Min(wide * 1.5f, 1.2f), true) with { Scatter = .09f });
        }
    }
}
