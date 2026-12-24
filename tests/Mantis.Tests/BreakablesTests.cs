using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class BreakablesTests
{
    private static readonly CutSurface Flesh = new(new PbrMaterial(new(.8f, .1f, .1f, 1), 0, .6f));
    private static readonly PbrMaterial Skin = new(new(.1f, .5f, .1f, 1), 0, .4f);

    private static RigidWorld World()
    {
        var world = new RigidWorld();
        world.Add(RigidMotion.Static, [RigidShape.Box(new(30, .5f, 30))], new(0, -.5f, 0));
        return world;
    }

    private static void Run(Breakables solids, int ticks)
    {
        for (int i = 0; i < ticks; i++)
        {
            solids.World.Step();
            solids.Step();
        }
    }

    private static Vector3 Direction(Random random) =>
        Vector3.Normalize(new Vector3(random.NextSingle() - .5f, random.NextSingle() - .5f, random.NextSingle() - .5f) + new Vector3(1e-3f));

    private static ConvexHull[] Solids() =>
    [
        ConvexHull.Box(new(.5f, 1, .3f)), ConvexHull.Cylinder(1.5f, .4f), ConvexHull.Ellipsoid(new(.6f, .4f, .5f)), ConvexHull.Ellipsoid(new(3)),
        ConvexHull.FromPoints([new(0, 0, 0), new(2, 0, 0), new(0, 2, 0), new(0, 0, 2)])
    ];

    // The signed volume of a closed surface.
    private static float Volume(params Mesh?[] meshes)
    {
        double sum = 0;
        foreach (var mesh in meshes)
            for (int i = 0; mesh is not null && i < mesh.Indices.Length; i += 3)
                sum += Vector3.Dot(mesh.Vertices[mesh.Indices[i]].Position,
                    Vector3.Cross(mesh.Vertices[mesh.Indices[i + 1]].Position, mesh.Vertices[mesh.Indices[i + 2]].Position)) / 6d;
        return (float)sum;
    }

    // A smooth ball of radius one with texture coordinates.
    private static Mesh Ball(int sides = 32, int rings = 16)
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int r = 0; r <= rings; r++)
            for (int s = 0; s <= sides; s++)
            {
                float a = MathF.PI * r / rings, b = 2 * MathF.PI * (s % sides) / sides;
                var n = r == 0 ? Vector3.UnitY : r == rings ? -Vector3.UnitY : new Vector3(MathF.Sin(a) * MathF.Cos(b), MathF.Cos(a), MathF.Sin(a) * MathF.Sin(b));
                vertices.Add(new(n, n, Vector4.One, new((float)s / sides, (float)r / rings)));
            }
        for (int r = 0; r < rings; r++)
            for (int s = 0; s < sides; s++)
            {
                uint i = (uint)(r * (sides + 1) + s), below = i + (uint)sides + 1;
                if (r > 0) indices.AddRange([i, i + 1, below]);
                if (r + 1 < rings) indices.AddRange([i + 1, below + 1, below]);
            }
        return new([.. vertices], [.. indices]) { Material = Skin };
    }

    [Fact]
    public void AnEllipsoidHasTheVolumeOfTheSmoothOne()
    {
        var hull = ConvexHull.Ellipsoid(new(.6f, .4f, .5f));
        Assert.Equal(4f / 3 * MathF.PI * .12f, hull.Volume, 1e-5f);
        Assert.True(hull.Points.Length <= ConvexHull.MaxVertices);
        Assert.Equal(72, hull.FaceCount);
        // The corners lie about as far outside the smooth surface as the guide says.
        Assert.InRange(hull.Points.ToArray().Max(p => p.Y) / .4f, 1.03f, 1.05f);
    }

    [Fact]
    public void BothSidesOfACutAddUpToTheSolid()
    {
        var random = new Random(3);
        foreach (var solid in Solids())
        {
            int cuts = 0;
            for (int i = 0; i < 400; i++)
            {
                var point = Direction(random) * random.NextSingle() * .6f;
                var normal = Direction(random);
                if (Fracture.Cut(solid, point, normal) is not var (behind, front)) continue;
                cuts++;
                Assert.Equal(1, (behind.Hull.Volume + front.Hull.Volume) / solid.Volume, 2e-4f);
                Assert.Equal(1, Enumerable.Range(0, behind.Hull.FaceCount).Count(behind.Hull.IsInside));
                foreach (var p in behind.Hull.Points) Assert.True(Vector3.Dot(p + behind.Position - point, normal) < 1e-3f);
                foreach (var p in front.Hull.Points) Assert.True(Vector3.Dot(p + front.Position - point, normal) > -1e-3f);
                Assert.True((behind.Hull.Offset - behind.Position).Length() < 1e-6f);
            }
            Assert.True(cuts > 200, $"{cuts}");
        }
        Assert.Null(Fracture.Cut(ConvexHull.Box(new(1)), new(3, 0, 0), Vector3.UnitX));
        Assert.Throws<ArgumentOutOfRangeException>(() => Fracture.Cut(ConvexHull.Box(new(1)), default, default));
    }

    [Fact]
    public void ShardsFillAnySolidAndCanBreakAgain()
    {
        foreach (var solid in Solids())
            for (uint seed = 0; seed < 60; seed++)
            {
                var shards = Fracture.Shatter(solid, 9, seed, seed % 2 == 0 ? null : new Vector3(.2f, .3f, .1f));
                Assert.Equal(9, shards.Count);
                Assert.Equal(1, shards.Sum(s => s.Hull.Volume) / solid.Volume, 1e-3f);
                foreach (var shard in shards)
                {
                    var crumbs = Fracture.Shatter(shard.Hull, 5, seed);
                    Assert.Equal(1, crumbs.Sum(s => s.Hull.Volume) / shard.Hull.Volume, 5e-3f);
                    Assert.All(crumbs, c => Assert.True(c.Hull.Cuts.Length >= shard.Hull.Cuts.Length));
                }
            }
    }

    [Fact]
    public void ShardsGetSmallerTowardTheBlow()
    {
        var solid = ConvexHull.Box(new(1));
        var corner = new Vector3(1, 1, 1);
        float near = 0, far = 0;
        for (uint seed = 0; seed < 40; seed++)
        {
            var sorted = Fracture.Shatter(solid, 12, seed, corner).OrderBy(s => (s.Position - corner).Length()).ToArray();
            near += sorted[..4].Sum(s => s.Hull.Volume);
            far += sorted[^4..].Sum(s => s.Hull.Volume);
        }
        Assert.True(near < .5f * far, $"{near} {far}");
    }

    [Fact]
    public void TheInsideHasItsOwnMaterialAndMatchingTexture()
    {
        var solid = ConvexHull.Box(new(.5f, 1, .3f));
        var normal = Vector3.Normalize(new(.2f, 1, .3f));
        var (behind, front) = Fracture.Cut(solid, new(0, .2f, 0), normal)!.Value;
        CutMesh a = CutGeometry.Hull(behind.Hull, Skin, Flesh), b = CutGeometry.Hull(front.Hull, Skin, Flesh);
        Assert.Equal(Skin, a.Outside!.Material);
        Assert.Equal(Flesh.Material, a.Inside!.Material);
        Assert.All(a.Inside.Vertices, v => Assert.True((v.Normal - normal).Length() < 1e-3f));
        Assert.All(b.Inside!.Vertices, v => Assert.True((v.Normal + normal).Length() < 1e-3f));
        Assert.Equal(behind.Hull.Volume, Volume(a.Outside, a.Inside), 1e-4f);
        // The same point of the cut has the same coordinates on both sides.
        foreach (var v in a.Inside.Vertices)
        {
            var other = b.Inside.Vertices.MinBy(w => (w.Position + front.Position - v.Position - behind.Position).Length());
            Assert.True((other.Position + front.Position - v.Position - behind.Position).Length() < 1e-3f);
            Assert.True((other.UV - v.UV).Length() < 1e-3f);
        }
        // One world unit is one unit of texture.
        var corners = a.Inside.Vertices;
        Assert.Equal((corners[1].Position - corners[2].Position).Length(), (corners[1].UV - corners[2].UV).Length(), 1e-3f);
        Assert.Null(CutGeometry.Hull(solid, Skin, Flesh).Inside);
    }

    [Fact]
    public void ASmoothMeshIsCutWithItsHullAndStaysClosed()
    {
        var ball = Ball();
        float whole = Volume(ball);
        var hull = ConvexHull.Ellipsoid(Vector3.One);
        for (uint seed = 0; seed < 25; seed++)
        {
            var meshes = Fracture.Shatter(hull, 7, seed).SelectMany(s => Fracture.Shatter(s.Hull, 3, seed)
                .Select(c => c.Hull)).Select(h => CutGeometry.Mesh(ball, h, Flesh)).ToArray();
            Assert.Equal(whole, meshes.Sum(m => Volume(m.Outside, m.Inside)), .01f * whole);
            foreach (var mesh in meshes)
                foreach (var v in mesh.Outside?.Vertices ?? []) Assert.InRange(v.UV.X, 0, 1);
        }
        // A cut through the middle opens a disk.
        var (behind, _) = Fracture.Cut(hull, default, Vector3.UnitZ)!.Value;
        var half = CutGeometry.Mesh(ball, behind.Hull, Flesh with { Color = p => new(p, 1) });
        Assert.Equal(whole / 2, Volume(half.Outside, half.Inside), .001f * whole);
        Assert.Equal(Skin, half.Outside!.Material);
        Assert.All(half.Inside!.Vertices, v => Assert.True((new Vector3(v.Color.X, v.Color.Y, v.Color.Z) - v.Position - behind.Position).Length() < 1e-5f));
        Assert.Same(ball, CutGeometry.Mesh(ball, hull, Flesh).Outside);
    }

    [Fact]
    public void RingsShowMoreOfTheColorAndMapsNeedNoSecondCoordinates()
    {
        var (behind, _) = Fracture.Cut(ConvexHull.Ellipsoid(Vector3.One), default, Vector3.UnitZ)!.Value;
        var maps = new SurfaceMaps(new TextureMap(Atlas.White));
        // Only the rind is green, which one ring would blend over the whole face.
        var look = Flesh with { Color = p => p.Length() > .95f ? new(0, 1, 0, 1) : new(1, 0, 0, 1), Maps = maps };
        Mesh plain = CutGeometry.Mesh(Ball(), behind.Hull, look).Inside!, ringed = CutGeometry.Mesh(Ball(), behind.Hull, look with { Rings = 10 }).Inside!;
        Assert.Single(plain.Vertices, v => v.Color.X > 0);
        Assert.Equal(9 * (plain.Vertices.Length - 1) + 1, ringed.Vertices.Count(v => v.Color.X > 0));
        Assert.Equal(19 * plain.Indices.Length, ringed.Indices.Length);
        Assert.All(ringed.Vertices, v => Assert.Equal(Vector3.UnitZ, v.Normal));
        Assert.Same(maps, ringed.Maps);
        Assert.Equal(ringed.Vertices.Length, ringed.Uv1!.Length);
        Assert.Null(CutGeometry.Mesh(Ball(), behind.Hull, Flesh).Inside!.Uv1);
        Assert.Throws<ArgumentOutOfRangeException>(() => Flesh with { Rings = 0 });
        // Without a color there is nothing more to show.
        Assert.Equal(plain.Indices.Length, CutGeometry.Mesh(Ball(), behind.Hull, Flesh with { Rings = 10 }).Inside!.Indices.Length);
    }

    [Fact]
    public void AStaticPillarKeepsItsFootAndDropsTheRest()
    {
        var solids = new Breakables(World());
        int pillar = solids.Add(RigidMotion.Static, [RigidShape.Cylinder(1.5f, .3f, density: 2)], new(0, 1.5f, 0), settings: new() { Anchors = [new(0, -1.5f, 0)] });
        float volume = solids[pillar].Volume;
        var halves = solids.Cut(pillar, new(0, 1.2f, 0), new(1, 1, 0));
        Assert.Equal(2, halves.Count);
        Assert.False(solids.Contains(pillar));
        Assert.Equal(volume, halves.Sum(h => solids[h].Volume), 1e-3f);
        Assert.All(halves, h => Assert.Equal((pillar, pillar), (solids[h].Parent, solids[h].Source)));
        Assert.Equal(RigidMotion.Static, solids.World[solids[halves[0]].Body].Motion);
        Assert.Equal(RigidMotion.Dynamic, solids.World[solids[halves[1]].Body].Motion);
        Run(solids, 1);
        Assert.Equal(new BreakableEvent(BreakableEventKind.Cut, pillar, pillar, new(0, 1.2f, 0), Vector3.Normalize(new(1, 1, 0))), Assert.Single(solids.Events));
        Run(solids, 900);
        Assert.Empty(solids.Events);
        // The upper part slides down the slope.
        Assert.False(solids.Moving);
        Assert.InRange(solids.World[solids[halves[1]].Body].CenterOfMass.Y, .1f, 1);
        Assert.NotEmpty(solids.Boxes(halves[0]));
        Assert.NotEmpty(solids.Boxes(halves[1]));
    }

    [Fact]
    public void PartsThatLoseTouchSeparate()
    {
        // A figure: a body, a head and two arms that hang beside it from the shoulders.
        RigidShape[] figure =
        [
            RigidShape.Box(new(.25f, .6f, .15f), new(0, .6f, 0)), RigidShape.Sphere(.2f, new(0, 1.38f, 0)),
            RigidShape.Box(new(.5f, .06f, .1f), new(0, 1.1f, 0)), RigidShape.Capsule(.3f, .07f, new(-.43f, .75f, 0)), RigidShape.Capsule(.3f, .07f, new(.43f, .75f, 0))
        ];
        var solids = new Breakables(World());
        int statue = solids.Add(RigidMotion.Dynamic, figure, default);
        float volume = solids[statue].Volume;
        // Below the shoulders the arms no longer hold on to anything but their own hands.
        var pieces = solids.Cut(statue, new(0, .8f, 0), Vector3.UnitY);
        Assert.Equal(4, pieces.Count);
        Assert.Equal([1, 1, 1, 5], pieces.Select(p => solids[p].Parts.Count));
        Assert.Equal([0, 3, 4], pieces.Take(3).Select(p => solids[p].Parts[0].Index));
        Assert.Equal(1, pieces.Sum(p => solids[p].Volume) / volume, .01f);
    }

    [Fact]
    public void PiecesKeepTheMotionOfTheWhole()
    {
        var solids = new Breakables(new RigidWorld(Vector3.Zero));
        int ball = solids.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f))], new(1, 2, 3), new Quaternion(.1f, .3f, .2f, .9f));
        solids.World.SetVelocity(solids[ball].Body, new(3, -1, 2), new(1, 4, -2));
        var before = solids.World[solids[ball].Body];
        solids.Cut(ball, before.CenterOfMass + new Vector3(.1f, 0, 0), new(1, 2, 0), push: 2);
        Vector3 momentum = default, spin = default;
        float mass = 0;
        foreach (var piece in solids.Pieces)
        {
            var body = solids.World[piece.Body];
            mass += body.Mass;
            momentum += body.Mass * body.Velocity;
            spin += body.AngularVelocity - before.AngularVelocity;
        }
        Assert.Equal(before.Mass, mass, 1e-3f);
        Assert.True((momentum - before.Mass * before.Velocity).Length() < 1e-2f);
        Assert.Equal(Vector3.Zero, spin);
        var halves = solids.Pieces.Select(p => solids.World[p.Body]).ToArray();
        var drift = halves[1].Velocity - halves[0].Velocity - Vector3.Cross(before.AngularVelocity, halves[1].CenterOfMass - halves[0].CenterOfMass);
        Assert.True((drift - 2 * Vector3.Normalize(new(1, 2, 0))).Length() < 1e-3f);
    }

    [Fact]
    public void TheLimitHolds()
    {
        var solids = new Breakables(World(), limit: 20) { Defaults = new() { Smallest = 1e-6f, Toughness = .05f, Shards = 12 } };
        var random = new Random(5);
        for (int i = 0; i < 3; i++) solids.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.4f))], new(i, 3, 0));
        float volume = solids.Pieces.Sum(p => p.Volume);
        for (int i = 0; i < 300; i++)
        {
            var piece = solids.Pieces[random.Next(solids.Pieces.Count)];
            solids.Cut(piece.Id, solids.World[piece.Body].CenterOfMass, Direction(random));
            solids.Break(solids.Pieces[0].Id, 8, (uint)i);
            Run(solids, 1);
            Assert.InRange(solids.Pieces.Count, 3, 20);
        }
        Assert.Equal(20, solids.Pieces.Count);
        Assert.Equal(volume, solids.Pieces.Sum(p => p.Volume), .01f * volume);
        Assert.Throws<InvalidOperationException>(() => solids.Add(RigidMotion.Dynamic, [RigidShape.Sphere(1)], default));
        solids.Remove(solids.Pieces[4].Id);
        Assert.Equal(19, solids.Pieces.Count);
    }

    [Fact]
    public void SmallPiecesStayWhole()
    {
        var solids = new Breakables(World()) { Defaults = new() { Smallest = .1f } };
        int cube = solids.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f))], new(0, .5f, 0));
        Assert.Empty(solids.Cut(cube, new(0, .95f, 0), Vector3.UnitY));
        Assert.Empty(solids.Cut(cube, new(0, 5, 0), Vector3.UnitY));
        Assert.True(solids.Contains(cube));
        Assert.Equal(2, solids.Cut(cube, new(0, .85f, 0), Vector3.UnitY).Count);
        Assert.Empty(solids.Break(solids.Pieces[1].Id, 8, 1));
    }

    [Fact]
    public void AHardLandingBreaksAPieceAndAHarderOneItsShards()
    {
        int Drop(float height, float toughness)
        {
            var solids = new Breakables(World()) { Defaults = new() { Toughness = toughness, Smallest = 1e-4f } };
            solids.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.3f), density: 2)], new(0, height, 0), new Quaternion(.2f, .1f, .3f, .9f));
            Run(solids, 500);
            Assert.Equal(.216f, solids.Pieces.Sum(p => p.Volume), 1e-3f);
            return solids.Pieces.Count;
        }
        Assert.Equal(1, Drop(.6f, 8));
        int once = Drop(6, 8);
        Assert.InRange(once, 2, 12);
        Assert.True(Drop(20, 2) > 2 * once);
        // Without a toughness nothing breaks by itself.
        Assert.Equal(1, Drop(20, float.PositiveInfinity));
    }

    [Fact]
    public void OneSwingCutsEachPieceOnce()
    {
        var solids = new Breakables(World());
        for (int i = 0; i < 3; i++) solids.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.3f)], new(i, .3f, 0));
        int behind = solids.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.3f)], new(1, .3f, 5));
        var blade = new Blade(solids);
        void Swing(float tilt)
        {
            for (float x = -1; x < 3.5f; x += .13f)
            {
                blade.Sweep(new(x, .3f + tilt * x, -1), new(x + .1f, .3f + tilt * x, 1));
                Run(solids, 1);
            }
            blade.Lift();
        }
        Swing(0);
        Assert.Equal(7, solids.Pieces.Count);
        Assert.True(solids.Contains(behind));
        Swing(0);
        Assert.InRange(solids.Pieces.Count, 8, 13);
    }

    [Fact]
    public void ASaveBringsEveryPieceBack()
    {
        var solids = new Breakables(World()) { Defaults = new() { Toughness = 3 } };
        solids.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.3f), new(0, .3f, 0), new Quaternion(.1f, .2f, .3f, .4f)), RigidShape.Capsule(.3f, .1f), RigidShape.Sphere(.2f, new(0, -.4f, 0))], new(0, 4, 0));
        solids.Add(RigidMotion.Static, [RigidShape.Cylinder(1, .2f)], new(3, 1, 0), settings: new() { Anchors = [new(0, -1, 0)] });
        solids.Cut(1, new(3, 1, 0), new(1, 1, 0));
        Run(solids, 50);
        solids.Cut(solids.Pieces[^1].Id, solids.World[solids.Pieces[^1].Body].CenterOfMass, new(1, .3f, 0));
        Run(solids, 5);
        Assert.True(solids.Moving);
        var save = solids.Save();
        var world = World();
        var back = Breakables.Load(world, save);
        Assert.Equal(save, back.Save());
        Assert.Equal(solids.Digest(), back.Digest());
        Assert.Equal(solids.Pieces.Select(p => p.Id), back.Pieces.Select(p => p.Id));
        // New cuts give the same pieces with the same ids.
        foreach (var s in new[] { solids, back }) s.Break(s.Pieces[0].Id, 5, 7);
        Assert.Equal(solids.Digest(), back.Digest());

        save[40] ^= 1;
        int bodies = world.Count;
        Assert.Throws<InvalidDataException>(() => Breakables.Load(world, save));
        Assert.Throws<InvalidDataException>(() => Breakables.Load(world, solids.Save(), limit: 2));
        Assert.Equal(bodies, world.Count);
    }

    [Fact]
    public void RubbleGetsInTheWayOfAgentsOnceItRests()
    {
        var solids = new Breakables(World());
        int wall = solids.Add(RigidMotion.Static, [RigidShape.Box(new(2, .5f, .2f))], new(0, .5f, 0));
        var mesh = new NavMesh(new(new(.2f, .9f, .2f), .1f), [PhysicsBox.FromBounds(new(-5, -1, -5), new(5, 0, 5))]);
        float Way() => mesh.FindPath(new(0, 0, -3), new(0, 0, 3))!.Length;
        var obstacles = new BreakableObstacles(mesh);
        solids.Step();
        int version = solids.Version;
        obstacles.Sync(solids);
        float around = Way();
        Assert.True(around > 6.5f, $"{around}");
        solids.Cut(wall, new(0, .5f, 0), new(1, 0, .3f), push: .1f);
        obstacles.Sync(solids);
        Assert.Equal(6, Way(), .001f);
        Run(solids, 300);
        Assert.NotEqual(version, solids.Version);
        obstacles.Sync(solids);
        Assert.InRange(Way(), 6.001f, 20);
        obstacles.Sync(null);
        Assert.Equal(6, Way(), .001f);
    }

    [Fact]
    public void StructurePiecesBreakIntoSmallerOnes()
    {
        var floor = PhysicsBox.FromBounds(new(-30, -1, -30), new(30, 0, 30));
        (Structure, Breakables?) Hit(bool rubble)
        {
            var design = new StructureDesign().Ground(floor);
            design.AddBlocks(PhysicsBox.FromBounds(new(-2, 0, -.2f), new(2, 2, .2f)), 4, 2, 1, StructureMaterial.Masonry);
            var world = World();
            var wall = new Structure(design, world);
            if (rubble) wall.Rubble = new(world) { Defaults = new() { Shards = 8 } };
            int ball = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.3f, density: 8)], new(-.5f, 1.5f, -4));
            world.SetVelocity(ball, new(0, 1, 40));
            for (int i = 0; i < 300; i++)
            {
                world.Step();
                wall.Step();
                wall.Rubble?.Step();
            }
            return (wall, wall.Rubble);
        }
        var (plain, _) = Hit(false);
        Assert.DoesNotContain(StructurePieceState.Shattered, Enumerable.Range(0, 8).Select(plain.State));
        var (broken, shards) = Hit(true);
        var gone = Enumerable.Range(0, 8).Where(p => broken.State(p) == StructurePieceState.Shattered).ToArray();
        Assert.NotEmpty(gone);
        Assert.Contains(StructurePieceState.Standing, Enumerable.Range(0, 8).Select(broken.State));
        foreach (int p in gone)
        {
            Assert.Equal(-1, broken.Body(p));
            var made = shards!.Pieces.Where(s => s.Source == broken.RubbleOf(p)).ToArray();
            Assert.True(made.Length >= 2);
            Assert.Equal(broken.Design.Pieces[p].Hull.Volume, made.Sum(s => s.Volume), 1e-3f);
            // The ball drives them away from where it came.
            Assert.True(made.Average(s => shards.World[s.Body].CenterOfMass.Z) > .2f);
        }
        var loaded = Structure.Load(broken.Design, World(), broken.Save());
        Assert.Equal(Enumerable.Range(0, 8).Select(broken.State), Enumerable.Range(0, 8).Select(loaded.State));
        Assert.Equal(broken.RubbleOf(gone[0]), loaded.RubbleOf(gone[0]));
        Assert.Throws<ArgumentException>(() => loaded.Rubble = shards);
    }

    [Fact]
    public void MeshesFollowThePieces()
    {
        var solids = new Breakables(World());
        int melon = solids.Add(RigidMotion.Dynamic, [RigidShape.Sphere(1)], new(0, 1, 0));
        int crate = solids.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f))], new(4, .5f, 0));
        var meshes = new BreakableMeshes();
        meshes.Set(melon, Flesh, whole: Ball());
        meshes.Set(crate, Flesh, Skin);
        int Batches()
        {
            var scene = new Scene();
            meshes.Draw(scene, solids);
            return scene.Batches.Count;
        }
        Assert.Equal(2, Batches());
        solids.Cut(melon, new(0, 1, 0), new(1, 1, 0));
        Assert.Equal(5, Batches());
        var piece = solids.Pieces[^1];
        Assert.Same(meshes.Of(piece), meshes.Of(piece));
        solids.Cut(crate, new(4, .5f, 0), new(1, 1, 0));
        Assert.Equal(8, Batches());
    }
}
