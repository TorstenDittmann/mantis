using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class CameraRigTests
{
    private const float Aspect = 16f / 9;

    // A 0.9 m wide, 2.1 m high doorway through a 0.3 m wall along X, with a floor.
    private static readonly PhysicsBox[] Doorway =
    [
        PhysicsBox.FromBounds(new(-6, 0, -.15f), new(-.45f, 3, .15f)),
        PhysicsBox.FromBounds(new(.45f, 0, -.15f), new(6, 3, .15f)),
        PhysicsBox.FromBounds(new(-.45f, 2.1f, -.15f), new(.45f, 3, .15f)),
        PhysicsBox.FromBounds(new(-6, -.2f, -6), new(6, 0, 6)),
    ];

    private static CameraFocus InDoorway => new(Vector3.Zero);

    private static float DistanceToBox(PhysicsBox box, Vector3 point) =>
        Vector3.Distance(point, Vector3.Clamp(point, box.Min, box.Max));

    private static IEnumerable<Vector3> NearCorners(CameraPose pose, CameraRig rig)
    {
        Assert.True(Matrix4x4.Invert(pose.ViewProjection(Aspect, rig.Near, rig.Far), out var inverse));
        foreach (var (x, y) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
        {
            var p = Vector4.Transform(new Vector4(x, y, 0, 1), inverse);
            yield return new Vector3(p.X, p.Y, p.Z) / p.W;
        }
    }

    private static Mesh DoorwayMesh()
    {
        List<Vertex> vertices = [];
        List<uint> indices = [];
        foreach (var box in Doorway)
        {
            var model = Matrix4x4.CreateScale(box.HalfSize * 2) * Matrix4x4.CreateTranslation(box.Center);
            uint first = (uint)vertices.Count;
            foreach (var v in Geometry.Cube.Vertices)
                vertices.Add(v with { Position = Vector3.Transform(v.Position, model) });
            foreach (var i in Geometry.Cube.Indices) indices.Add(first + i);
        }
        return new Mesh([.. vertices], [.. indices]);
    }

    private static (int Reversals, int Jitter) OrbitDoorway(CameraProbe probe, CameraRig rig)
    {
        var camera = new CameraDirector(rig, InDoorway, obstacles: probe);
        float nearRadius = CameraRig.NearPlaneRadius(rig.FieldOfView, rig.Near, Aspect);
        int reversals = 0, jitter = 0, lastSign = 0, lastReversal = -10;
        float lastReach = camera.Reach, lastDelta = 0;
        const int Ticks = 720;
        for (int tick = 0; tick < Ticks; tick++)
        {
            // Three turns while the pitch swings from below the lintel to high above it.
            float pitch = .3f + .7f * MathF.Sin(tick * MathF.Tau / 240);
            camera.Look(tick * 3 * MathF.Tau / Ticks, pitch);
            camera.Tick(InDoorway);
            var pose = camera.Pose;
            foreach (var box in Doorway)
            {
                Assert.True(DistanceToBox(box, pose.Eye) >= nearRadius - 1e-4f,
                    $"Tick {tick}: the eye {pose.Eye} is {DistanceToBox(box, pose.Eye)} from a wall.");
                foreach (var corner in NearCorners(pose, rig))
                    Assert.True(DistanceToBox(box, corner) > 0, $"Tick {tick}: the near plane clips a wall at {corner}.");
            }
            float delta = camera.Reach - lastReach;
            int sign = MathF.Abs(delta) < 1e-4f ? 0 : MathF.Sign(delta);
            if (sign != 0 && lastSign != 0 && sign != lastSign)
            {
                reversals++;
                // Jitter: the distance swings back and forth by more than 5 mm within two ticks.
                if (tick - lastReversal <= 2 && MathF.Abs(delta) > 5e-3f && MathF.Abs(lastDelta) > 5e-3f) jitter++;
                lastReversal = tick;
            }
            if (sign != 0) (lastSign, lastDelta) = (sign, delta);
            lastReach = camera.Reach;
        }
        return (reversals, jitter);
    }

    [Fact]
    public void OrbitInATightDoorwayKeepsTheNearPlaneOutOfTheWallsWithoutPumping()
    {
        var probe = CameraProbes.Boxes(Doorway);
        foreach (var rig in new[] { CameraRig.Orbit(4), CameraRig.OverShoulder() })
        {
            var (reversals, jitter) = OrbitDoorway(probe, rig);
            Assert.Equal(0, jitter);
            // Each turn opens through the door twice and closes on the jambs twice.
            Assert.InRange(reversals, 6, 3 * 4 + 2);
        }
    }

    [Fact]
    public void AMeshColliderStopsTheSameDoorwayOrbit()
    {
        var probe = CameraProbes.Mesh(MeshCollider.Build(DoorwayMesh()));
        // Ring rays catch the jamb edges a little differently from an exact sphere, but never flicker.
        foreach (var rig in new[] { CameraRig.Orbit(4), CameraRig.OverShoulder() })
        {
            var (reversals, jitter) = OrbitDoorway(probe, rig);
            Assert.Equal(0, jitter);
            Assert.InRange(reversals, 6, 3 * 8);
        }
    }

    [Fact]
    public void AStillCameraAgainstAJambEdgeSettlesWithoutJitter()
    {
        // The back direction grazes the corner of the right jamb.
        var camera = new CameraDirector(CameraRig.Orbit(4), InDoorway, yaw: .64f, pitch: .05f,
            obstacles: CameraProbes.Boxes(Doorway));
        for (int i = 0; i < 240; i++) camera.Tick(InDoorway);
        Assert.True(camera.Obstructed);
        for (int i = 0; i < 60; i++)
        {
            camera.Tick(InDoorway);
            Assert.Equal(camera.PreviousPose, camera.Pose);
        }
    }

    [Fact]
    public void ObstaclesPullTheEyeInAtOnceAndReleaseItGradually()
    {
        var wall = new List<PhysicsBox>();
        var camera = new CameraDirector(CameraRig.Orbit(4), InDoorway, yaw: 0, pitch: 0, obstacles: CameraProbes.Boxes(wall));
        camera.Tick(InDoorway);
        Assert.Equal(4, camera.Reach, 4);
        wall.Add(PhysicsBox.FromBounds(new(-2, 0, 2), new(2, 3, 2.5f)));
        camera.Tick(InDoorway);
        Assert.Equal(2 - camera.Rig.NearClearance, camera.Reach, 4);
        wall.Clear();
        camera.Tick(InDoorway);
        Assert.InRange(camera.Reach, 1.81f, 2.2f);
        for (int i = 0; i < 120; i++) camera.Tick(InDoorway);
        Assert.Equal(4, camera.Reach, 2);
    }

    [Fact]
    public void ACutStartsANewShotAndResetsTemporalHistoryButABlendDoesNot()
    {
        var subject = new Vector3(0, 0, 3);
        var camera = new CameraDirector(CameraRig.Orbit(4), new(subject));
        var history = new TemporalHistory();
        var scene = new Scene { Lighting = new Lighting(), Temporal = new TemporalAntialiasing() };

        void Frame()
        {
            camera.Apply(scene, Aspect);
            history.Begin(scene, 64, 36, 0);
            history.End(true);
        }

        Frame();
        Assert.Equal("start", history.LastReason);
        for (int i = 0; i < 10; i++)
        {
            subject += new Vector3(.05f, 0, 0);
            camera.Tick(new(subject));
            Frame();
            Assert.False(history.Reset);
        }

        // A blend moves the same shot: history keeps blending.
        camera.Blend(CameraRig.Fixed(new(5, 3, 8)), .5f);
        for (int i = 0; i < 40; i++)
        {
            camera.Tick(new(subject));
            Frame();
            Assert.False(history.Reset);
            Assert.Equal(0, camera.Shot);
        }
        Assert.False(camera.Blending);

        // A cut snaps all smoothing to the new shot and the next frame starts a new history.
        subject = new Vector3(-20, 0, -20);
        camera.Cut(CameraRig.Orbit(3), new(subject));
        Assert.Equal(1, camera.Shot);
        Assert.Equal(camera.PreviousPose, camera.Pose);
        Assert.Equal(camera.Pose, camera.PoseAt(.5f));
        var settled = new CameraDirector(CameraRig.Orbit(3), new(subject), camera.Yaw, camera.Pitch);
        Assert.Equal(settled.Pose, camera.Pose);
        Frame();
        Assert.True(history.Reset);
        Assert.Equal("cut", history.LastReason);
        Assert.Equal(1, scene.CameraShot);
        Assert.Equal(new Vector3(camera.Pose.Eye.X, camera.Pose.Eye.Y, camera.Pose.Eye.Z),
            new Vector3(scene.Lighting!.Value.EyeTime.X, scene.Lighting.Value.EyeTime.Y, scene.Lighting.Value.EyeTime.Z));

        camera.Tick(new(subject));
        Frame();
        Assert.False(history.Reset);
        // A respawn keeps the rig and still cuts.
        camera.Cut(null, new(Vector3.Zero));
        Assert.Equal(2, camera.Shot);
        Frame();
        Assert.Equal("cut", history.LastReason);
    }

    [Fact]
    public void ABlendEasesBetweenLiveRigsAndKeepsFollowing()
    {
        var subject = Vector3.Zero;
        var camera = new CameraDirector(CameraRig.Orbit(4) with { FollowHalfLife = 0 }, new(subject), 0, 0);
        var start = camera.Pose.Eye;
        var fixedEye = new Vector3(6, 2, 0);
        camera.Blend(CameraRig.Fixed(fixedEye) with { AimHalfLife = 0, FollowHalfLife = 0 }, 1, CameraEase.Linear);
        Assert.Equal(start, camera.Pose.Eye);
        for (int i = 0; i < 30; i++) camera.Tick(new(subject));
        Assert.True(camera.Blending);
        Assert.Equal(.5f, camera.BlendProgress, 3);
        Assert.True(Vector3.Distance(Vector3.Lerp(start, fixedEye, .5f), camera.Pose.Eye) < 1e-3f);
        for (int i = 0; i < 30; i++) camera.Tick(new(subject));
        Assert.False(camera.Blending);
        Assert.Equal(fixedEye, camera.Pose.Eye);

        // The fixed camera keeps its subject centered as it walks.
        subject = new Vector3(0, 0, -3);
        camera.Tick(new(subject));
        var forward = Vector3.Normalize(camera.Pose.Target - camera.Pose.Eye);
        Assert.Equal(1, Vector3.Dot(forward, Vector3.Normalize(subject + new Vector3(0, 1.5f, 0) - fixedEye)), 4);

        Assert.Equal(0, CameraDirector.Ease(CameraEase.Smooth, 0));
        Assert.Equal(.5f, CameraDirector.Ease(CameraEase.Smooth, .5f));
        Assert.Equal(.25f, CameraDirector.Ease(CameraEase.In, .5f));
        Assert.Equal(.75f, CameraDirector.Ease(CameraEase.Out, .5f));
    }

    [Fact]
    public void FollowDampsTheSubjectAndAimTurnsTowardALockedTarget()
    {
        var rig = CameraRig.Orbit(4) with { FollowHalfLife = .1f, AimHalfLife = .1f };
        var camera = new CameraDirector(rig, new(Vector3.Zero), 0, .3f);
        camera.Tick(new(new Vector3(1, 0, 0)));
        float lag = camera.Pose.Eye.X;
        Assert.InRange(lag, .05f, .2f);
        for (int i = 0; i < 5; i++) camera.Tick(new(new Vector3(1, 0, 0)));
        // Six ticks are one half-life.
        Assert.InRange(camera.Pose.Eye.X, .45f, .55f);

        // Lock on to a target on the right: the orbit swings around until the view runs from the pivot to it.
        var enemy = new Vector3(10, 1.5f, 0);
        for (int i = 0; i < 180; i++) camera.Tick(new(new Vector3(1, 0, 0), enemy));
        var pivot = new Vector3(1, 1.5f, 0);
        var forward = Vector3.Normalize(camera.Pose.Target - camera.Pose.Eye);
        Assert.Equal(1, Vector3.Dot(forward, Vector3.Normalize(enemy - pivot)), 3);
        Assert.True(camera.Pose.Eye.X < pivot.X);
        // Input does not fight the lock.
        camera.Turn(1, 0);
        for (int i = 0; i < 120; i++) camera.Tick(new(new Vector3(1, 0, 0), enemy));
        Assert.Equal(1, Vector3.Dot(Vector3.Normalize(camera.Pose.Target - camera.Pose.Eye), Vector3.Normalize(enemy - pivot)), 3);
    }

    [Fact]
    public void InterpolatedDrawsBlendTicksAndPitchStaysInRange()
    {
        var camera = new CameraDirector(CameraRig.FirstPerson(), new(Vector3.Zero), 0, 0);
        Assert.Equal(new Vector3(0, 1.6f, 0), camera.Pose.Eye);
        camera.Tick(new(new Vector3(0, 0, -1)));
        Assert.Equal(new Vector3(0, 1.6f, -.5f), camera.PoseAt(.5f).Eye);
        Assert.Equal(camera.PreviousPose, camera.PoseAt(0));
        camera.Turn(0, 10);
        Assert.Equal(camera.Rig.MaxPitch, camera.Pitch);
        camera.Turn(MathF.Tau * 3 + .5f, 0);
        Assert.Equal(.5f, camera.Yaw, 4);
    }

    [Fact]
    public void RigidProbesFollowMovingObstaclesAndRespectTheFilter()
    {
        var world = new RigidWorld();
        var wall = RigidShape.Box(new(1, 1, .5f));
        world.Add(RigidMotion.Dynamic, [wall], new(0, 0, 2));
        int door = world.Add(RigidMotion.Kinematic, [wall], new(0, 0, 5));
        var all = CameraProbes.Rigid(world);
        var solid = CameraProbes.Rigid(world, new() { Dynamic = false });
        Assert.Equal(1, all(default, Vector3.UnitZ, 10, .5f), 3);
        Assert.Equal(4, solid(default, Vector3.UnitZ, 10, .5f), 3);
        Assert.Equal(0, solid(new(0, 0, 5), Vector3.UnitZ, 10, .5f));
        world.SetPose(door, new(4, 0, 5), Quaternion.Identity);
        Assert.Equal(10, solid(default, Vector3.UnitZ, 10, .5f));
        Assert.Throws<ArgumentNullException>(() => CameraProbes.Rigid(null!));
    }

    [Fact]
    public void ProbesSweepSpheresAgainstBoxesVoxelsAndRays()
    {
        var box = PhysicsBox.FromBounds(new(-1, -1, 4), new(1, 1, 6));
        var probe = CameraProbes.Boxes([box]);
        Assert.Equal(3.5f, probe(Vector3.Zero, Vector3.UnitZ, 10, .5f), 5);
        Assert.Equal(2, probe(Vector3.Zero, Vector3.UnitZ, 2, .5f));
        Assert.Equal(10, probe(new(3, 0, 0), Vector3.UnitZ, 10, .5f));
        Assert.Equal(0, probe(new(0, 0, 5), Vector3.UnitZ, 10, .5f));

        // A plane hit by an off-center ray still stops the center one radius in front of it.
        CameraRay floor = (Vector3 origin, Vector3 direction, float distance, out float hit, out Vector3 normal) =>
        {
            normal = Vector3.UnitY;
            hit = direction.Y < 0 ? origin.Y / -direction.Y : float.PositiveInfinity;
            return hit <= distance;
        };
        var down = Vector3.Normalize(new Vector3(1, -1, 0));
        float free = CameraProbes.Rays(floor)(new(0, 2, 0), down, 10, .5f);
        Assert.Equal(.5f, (new Vector3(0, 2, 0) + down * free).Y, 4);

        var world = new VoxelWorld(1);
        world.Set(0, 0, 5, 1);
        float voxel = CameraProbes.Voxels(world)(new(.5f, .5f, .5f), Vector3.UnitZ, 10, .25f);
        Assert.Equal(4.25f, voxel, 4);
        Assert.Equal(3.5f, CameraProbes.Combine(probe, CameraProbes.Voxels(world))(Vector3.Zero, Vector3.UnitZ, 10, .5f), 4);
    }

    [Fact]
    public void RigsRejectBrokenSettings()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CameraDirector(CameraRig.Orbit(-1), InDoorway));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CameraDirector(new CameraRig { FieldOfView = 0 }, InDoorway));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CameraDirector(new CameraRig { MinPitch = 1, MaxPitch = 0 }, InDoorway));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CameraDirector(new CameraRig { Near = 1, Far = 1 }, InDoorway));
        var camera = new CameraDirector(new CameraRig(), InDoorway);
        Assert.Throws<ArgumentOutOfRangeException>(() => camera.Tick(new(new Vector3(float.NaN, 0, 0))));
        Assert.Throws<ArgumentOutOfRangeException>(() => camera.Blend(new CameraRig(), -1));
        Assert.True(new CameraRig { Radius = 0 }.NearClearance > CameraRig.NearPlaneRadius(1, .05f, 16f / 9));
    }
}
