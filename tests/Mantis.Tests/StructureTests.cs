using System.Numerics;
using Mantis.Core;
using Xunit;

namespace Mantis.Tests;

public sealed class StructureTests
{
    private static readonly PhysicsBox Floor = PhysicsBox.FromBounds(new(-30, -1, -30), new(30, 0, 30));

    private static RigidWorld World()
    {
        var world = new RigidWorld();
        world.Add(RigidMotion.Static, [RigidShape.Box(Floor.HalfSize)], Floor.Center);
        return world;
    }

    private static void Run(RigidWorld world, Structure structure, int ticks)
    {
        for (int i = 0; i < ticks; i++)
        {
            world.Step();
            structure.Step();
        }
    }

    [Fact]
    public void ShardsFillTheBox()
    {
        foreach (int pieces in new[] { 1, 2, 7, 24, 60 })
            for (uint seed = 0; seed < 200; seed++)
            {
                var half = new Vector3(1.5f, .5f, .25f + seed * .005f);
                var shards = Fracture.Shatter(half, pieces, seed);
                Assert.Equal(pieces, shards.Count);
                Assert.Equal(8 * half.X * half.Y * half.Z, shards.Sum(s => s.Hull.Volume), .002f);
                var design = new StructureDesign();
                foreach (var s in shards) design.Add(s.Hull, s.Position, StructureMaterial.Masonry);
                if (pieces > 1) Assert.All(Enumerable.Range(0, pieces), p => Assert.Contains(design.Bonds, b => b.A == p || b.B == p));
            }
    }

    [Theory]
    [InlineData(1), InlineData(3), InlineData(5)]
    public void ColumnCarriesItsWeight(int blocks)
    {
        // The seam at the foot carries density · height · gravity.
        var design = new StructureDesign().Ground(Floor);
        design.AddBlocks(PhysicsBox.FromBounds(new(0, 0, 0), new(1, 10, 1)), 1, blocks, 1, StructureMaterial.Masonry);
        var structure = new Structure(design, World());
        Assert.Equal(1.9f * 10 * 9.81f / 8000, structure.PeakStress, 1e-5f);
    }

    [Fact]
    public void CantileverMatchesBeamTheory()
    {
        // A beam fixed at one end: bending stress 3·ρ·g·L²/d at the wall.
        var wall = PhysicsBox.FromBounds(new(-1, 0, 0), new(0, 5, 1));
        var design = new StructureDesign().Ground(wall);
        design.AddBlocks(PhysicsBox.FromBounds(new(0, 3, 0), new(4, 3.5f, 1)), 8, 1, 1, StructureMaterial.Concrete);
        var structure = new Structure(design, World());
        Assert.Equal(3 * 2.4f * 9.81f * 16 / .5f / 3000, structure.PeakStress, .01f);
    }

    // Two concrete pillars and a deck of six blocks, 0.4 thick, that spans four units between them.
    private static StructureDesign Bridge(StructureMaterial deck, int pillars = 2)
    {
        var design = new StructureDesign().Ground(Floor);
        for (int i = 0; i < pillars; i++)
        {
            float x = -2.5f + 5f * i / (pillars - 1);
            design.Add(PhysicsBox.FromBounds(new(x - .5f, 0, -1), new(x + .5f, 2, 1)), StructureMaterial.Concrete);
        }
        design.AddBlocks(PhysicsBox.FromBounds(new(-3, 2, -1), new(3, 2.4f, 1)), 6, 1, 1, deck);
        return design;
    }

    private static readonly StructureMaterial Weak = StructureMaterial.Concrete with { Tension = 250 };

    [Fact]
    public void RemovingASupportShiftsTheLoadAndDropsWhatItHeld()
    {
        // The middle pillar is redundant for strong concrete and essential for a weak deck.
        foreach (var (material, holds) in new[] { (StructureMaterial.Concrete, true), (Weak, false) })
        {
            var world = World();
            var structure = new Structure(Bridge(material, 3), world);
            float before = structure.PeakStress;
            Assert.InRange(before, 1e-4f, .99f);
            structure.Remove(1);
            Assert.Equal(StructurePieceState.Removed, structure.State(1));
            Run(world, structure, 400);
            Assert.False(structure.Moving);
            int loose = Enumerable.Range(0, 9).Count(p => structure.State(p) == StructurePieceState.Loose);
            if (holds)
            {
                Assert.Equal(0, loose);
                Assert.InRange(structure.PeakStress, 2 * before, .99f);
                continue;
            }
            Assert.True(loose >= 2, $"{loose}");
            for (int p = 3; p < 9; p++)
            {
                if (structure.State(p) != StructurePieceState.Loose) continue;
                Assert.InRange(structure.Pose(p).Position.Y, .15f, 1.5f);
                Assert.Equal(RigidMotion.Dynamic, world[structure.Body(p)].Motion);
                Assert.NotEmpty(structure.Boxes(p));
            }
        }
    }

    [Fact]
    public void AStructureTooWeakForItsWeightFallsOnTheFirstStep()
    {
        var world = World();
        var structure = new Structure(Bridge(StructureMaterial.Concrete with { Tension = 20 }), world);
        Assert.True(structure.PeakStress > 1);
        world.Step();
        structure.Step();
        Assert.Contains(structure.Events, e => e.Kind == StructureEventKind.BondBroke);
        Assert.True(structure.Moving);
    }

    [Fact]
    public void ImpactsDamageAndRestingWeightDoesNot()
    {
        (Structure, float) Drop(float height, float density)
        {
            var world = World();
            var structure = new Structure(Bridge(StructureMaterial.Concrete), world);
            world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.4f, density: density)], new(0, 2.81f + height, 0));
            Run(world, structure, 180);
            return (structure, Enumerable.Range(0, structure.Design.Bonds.Count).Min(structure.Health));
        }
        var (_, sound) = Drop(0, 8);
        Assert.Equal(1, sound);
        var (hit, health) = Drop(1.5f, 8);
        Assert.InRange(health, .01f, .99f);
        Assert.Equal(StructurePieceState.Standing, hit.State(4));
        var (wrecked, _) = Drop(30, 60);
        Assert.Contains(Enumerable.Range(2, 6), p => wrecked.State(p) == StructurePieceState.Loose);
    }

    [Fact]
    public void AFallenClusterStaysWeldedUntilItLandsHard()
    {
        int Broken(float height, bool edge)
        {
            // Without its post, a plank falls flat on the floor or with one end on a block.
            var world = World();
            if (edge) world.Add(RigidMotion.Static, [RigidShape.Box(new(.2f, .5f, .5f))], new(.8f, .5f, 0));
            var design = new StructureDesign().Ground(Floor);
            int post = design.Add(PhysicsBox.FromBounds(new(-.2f, 0, -.2f), new(.2f, height, .2f)), StructureMaterial.Concrete);
            design.AddBlocks(PhysicsBox.FromBounds(new(-1, height, -.3f), new(1, height + .3f, .3f)), 5, 1, 1, Weak);
            var structure = new Structure(design, world);
            Assert.True(structure.PeakStress < 1);
            structure.Remove(post);
            Run(world, structure, 5);
            Assert.Equal(5, Enumerable.Range(1, 5).Count(p => structure.State(p) == StructurePieceState.Loose));
            Assert.True((structure.Pose(1).Position - structure.Pose(5).Position).Length() is > 1.59f and < 1.61f);
            Run(world, structure, 300);
            return Enumerable.Range(0, design.Bonds.Count).Count(b => design.Bonds[b].A > 0 && structure.Health(b) == 0);
        }
        Assert.Equal(0, Broken(.1f, false));
        Assert.True(Broken(12, true) > 0);
    }

    [Fact]
    public void TheBridgeInTheGuideStandsAndFalls()
    {
        var design = new StructureDesign().Ground(Floor);
        design.AddShattered(PhysicsBox.FromBounds(new(-3, 0, -.3f), new(-2.4f, 3, .3f)), 6, seed: 1, StructureMaterial.Masonry);
        design.AddShattered(PhysicsBox.FromBounds(new(2.4f, 0, -.3f), new(3, 3, .3f)), 6, seed: 2, StructureMaterial.Masonry);
        design.AddBlocks(PhysicsBox.FromBounds(new(-3, 3, -.3f), new(3, 3.4f, .3f)), 8, 1, 1, StructureMaterial.Concrete);
        var world = World();
        var bridge = new Structure(design, world);
        Run(world, bridge, 60);
        Assert.True(bridge.PeakStress is > 0 and < 1, $"{bridge.PeakStress}");
        bridge.Damage(new(-2.7f, 1, 0), radius: 1.5f, amount: 3, speed: 5);
        Run(world, bridge, 600);
        Assert.Contains(Enumerable.Range(12, 8), p => bridge.State(p) == StructurePieceState.Loose);
    }

    // Everything a player could notice, bit for bit.
    private static string Describe(Structure s) => string.Join('\n', Enumerable.Range(0, s.Design.Pieces.Count).Select(p =>
        $"{s.State(p)} {(s.Body(p) < 0 ? default : s.Pose(p))} {s.Stress(p):R} {string.Join(',', s.Boxes(p))}"
        .Replace('\n', ' '))) + string.Join(' ', Enumerable.Range(0, s.Design.Bonds.Count).Select(b => s.Health(b).ToString("R")));

    [Fact]
    public void DamageSurvivesStreamingOutAndBack()
    {
        var design = Hall();
        var world = World();
        var structure = new Structure(design, world);
        structure.Damage(new(-4, 1, -2), 1.5f, 3, 4);
        structure.Damage(new(4, 1, 2), 1.2f, .4f);
        Run(world, structure, 900);
        Assert.False(structure.Moving);
        Assert.Contains(StructurePieceState.Loose, Enumerable.Range(0, design.Pieces.Count).Select(structure.State));
        int slots = world.Count;
        string before = Describe(structure);
        for (int trip = 0; trip < 3; trip++)
        {
            var save = structure.Save();
            structure.Unload();
            Assert.Throws<InvalidOperationException>(structure.Step);
            // Nothing is left in the world, and a ball rolls where the hall stood.
            for (int id = 1; id < world.Count; id++) Assert.False(world.Contains(id));
            world.Step();
            structure = Structure.Load(design, world, save);
            Assert.Equal(before, Describe(structure));
            Assert.Equal(save, structure.Save());
            // The same slots serve every visit.
            Assert.Equal(slots, world.Count);
            Run(world, structure, 60);
            Assert.Equal(before, Describe(structure));
        }
        // The ruin is still breakable.
        for (int p = 0; p < design.Pieces.Count; p++)
            if (structure.State(p) == StructurePieceState.Standing) structure.Break(p);
        Run(world, structure, 900);
        Assert.False(structure.Moving);
        Assert.DoesNotContain(StructurePieceState.Standing, Enumerable.Range(0, design.Pieces.Count).Select(structure.State));
    }

    [Fact]
    public void ACollapseContinuesAfterALoadTheSameWayTwice()
    {
        var design = Hall();
        var world = World();
        var structure = new Structure(design, world);
        structure.Damage(new(0, 1, -2), 2, 5, 4);
        structure.Damage(new(0, 1, 2), 2, 5, 4);
        Run(world, structure, 20);
        Assert.True(structure.Moving);
        var save = structure.Save();
        string Continue()
        {
            var fresh = World();
            var copy = Structure.Load(design, fresh, save);
            Assert.True(copy.Moving);
            Run(fresh, copy, 900);
            Assert.False(copy.Moving);
            return Describe(copy);
        }
        Assert.Equal(Continue(), Continue());
    }

    [Fact]
    public void ACollapseIsIdenticalOnEveryPlatform()
    {
        var world = World();
        var structure = new Structure(Hall(), world);
        structure.Damage(new(0, 1, -2), 2, 5, 4);
        structure.Damage(new(0, 1, 2), 2, 5, 4);
        Run(world, structure, 600);
        Assert.False(structure.Moving);
        Assert.Equal(14566707471270315067UL, world.Digest());
    }

    [Fact]
    public void BadSavesLeaveTheWorldAlone()
    {
        var world = World();
        var structure = new Structure(Bridge(StructureMaterial.Concrete), world);
        var save = structure.Save();
        structure.Unload();
        ulong digest = world.Digest();
        Assert.Throws<InvalidDataException>(() => Structure.Load(Bridge(StructureMaterial.Concrete, 3), world, save));
        Assert.Throws<InvalidDataException>(() => Structure.Load(Bridge(StructureMaterial.Concrete), world, save[..^1]));
        save[30] ^= 1;
        Assert.Throws<InvalidDataException>(() => Structure.Load(Bridge(StructureMaterial.Concrete), world, save));
        Assert.Throws<InvalidDataException>(() => Structure.Load(Bridge(StructureMaterial.Concrete), world, []));
        Assert.Equal(digest, world.Digest());
    }

    [Fact]
    public void RoutesFollowTheCollapse()
    {
        // The hall spans a passage. The mesh sees walkers below the roof, then rubble, then the same rubble after a return.
        var design = Hall();
        var world = World();
        var structure = new Structure(design, world);
        var mesh = new NavMesh(new(new(.3f, .9f, .3f), .25f), [Floor]);
        var obstacles = new StructureObstacles(mesh);
        obstacles.Sync(structure);
        Vector3 from = new(-8, 0, 0), to = new(8, 0, 0);
        Assert.Equal(16, mesh.FindPath(from, to)!.Length, .001f);
        structure.Damage(new(0, 1, -2), 2, 5, 4);
        structure.Damage(new(0, 1, 2), 2, 5, 4);
        for (int i = 0; i < 900; i++)
        {
            Run(world, structure, 1);
            obstacles.Sync(structure);
        }
        var around = mesh.FindPath(from, to)!;
        Assert.True(around.Complete);
        Assert.True(around.Length > 16.2f, $"{around.Length}");
        // No box of the ruin reaches into the walker anywhere along the way.
        for (int i = 1; i < around.Points.Count; i++)
            for (float t = 0; t <= 1; t += .01f)
            {
                var feet = Vector3.Lerp(around.Points[i - 1], around.Points[i], t);
                foreach (var box in Enumerable.Range(0, design.Pieces.Count).SelectMany(structure.Boxes))
                    Assert.False(MathF.Abs(box.Center.X - feet.X) < box.HalfSize.X + .299f && MathF.Abs(box.Center.Z - feet.Z) < box.HalfSize.Z + .299f &&
                        box.Max.Y > feet.Y + .26f && box.Min.Y < feet.Y + 1.79f, $"{feet} in {box}");
            }

        var ruin = mesh.Surfaces;
        var save = structure.Save();
        structure.Unload();
        obstacles.Sync(null);
        Assert.Equal(16, mesh.FindPath(from, to)!.Length, .001f);
        obstacles.Sync(Structure.Load(design, world, save));
        Assert.Equal(ruin, mesh.Surfaces);
        Assert.Equal(around.Points, mesh.FindPath(from, to)!.Points);
    }

    [Fact]
    public void CoversEncloseEveryPose()
    {
        var random = new Random(3);
        for (int i = 0; i < 300; i++)
        {
            var shard = Fracture.Shatter(new(1.5f, .3f, .4f), 1 + i % 4, (uint)i)[0];
            var turn = Quaternion.Normalize(new(random.NextSingle() - .5f, random.NextSingle() - .5f, random.NextSingle() - .5f, random.NextSingle() - .5f));
            var at = new Vector3(random.NextSingle() * 50, 1, random.NextSingle() * 50);
            var boxes = Fracture.Cover(shard.Hull, at, turn, .5f);
            // Random points of the hull lie in one of its boxes.
            for (int n = 0; n < 200; n++)
            {
                Vector3 sum = default;
                float weight = 0;
                foreach (var v in shard.Hull.Points)
                {
                    float w = MathF.Pow(random.NextSingle(), 4);
                    sum += v * w;
                    weight += w;
                }
                var p = at + Vector3.Transform(sum / weight, turn);
                Assert.Contains(boxes, b => Vector3.Abs(p - b.Center) is var d && d.X <= b.HalfSize.X + 1e-4f && d.Y <= b.HalfSize.Y + 1e-4f && d.Z <= b.HalfSize.Z + 1e-4f);
            }
        }
    }

    // A slab on six cracked pillars.
    private static StructureDesign Hall()
    {
        var design = new StructureDesign().Ground(Floor);
        for (int x = -4; x <= 4; x += 4)
            for (int z = -2; z <= 2; z += 4)
                design.AddShattered(PhysicsBox.FromBounds(new(x - .3f, 0, z - .3f), new(x + .3f, 3, z + .3f)), 6, (uint)(x * 10 + z + 50), StructureMaterial.Concrete);
        design.AddBlocks(PhysicsBox.FromBounds(new(-5, 3, -3), new(5, 3.4f, 3)), 10, 1, 6, StructureMaterial.Concrete);
        return design;
    }
}
