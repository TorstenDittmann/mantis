using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class WaterGeometryTests
{
    // Seen from high above, so nothing is outside the view.
    private static Scene Look(Vector3 eye, Matrix4x4? camera = null) => new()
    {
        ViewProjection = camera ?? Matrix4x4.CreateLookAt(new(eye.X, 5000, eye.Z), eye, Vector3.UnitZ) * Matrix4x4.CreateOrthographic(9000, 9000, 1, 9000),
        Lighting = new(Matrix4x4.Identity, new(eye, 0), new(0, 1, 0, 1), default, default)
    };

    private static IEnumerable<Batch> Tiles(Scene scene) => scene.Batches.Where(b => b.Mesh.Shading!.Shader.Name == "sea");

    [Theory]
    [InlineData(0, 2, 0)]
    [InlineData(13.7f, 40, -91.3f)]
    [InlineData(-300.2f, 1, 77)]
    public void SeaTilesMeetInTheSameVerticesAndCoverTheSea(float x, float y, float z)
    {
        var eye = new Vector3(x, y, z);
        var scene = Look(eye);
        new WaterGeometry(new Water(0, new WaterWaves(Vector2.UnitX, 20, 1))) { Distance = 600 }.Append(scene);
        var tiles = new List<(Vector2 Corner, float Size, HashSet<Vector2> Edge)>();
        double area = 0;
        foreach (var batch in Tiles(scene))
            foreach (var instance in batch.Instances)
            {
                float size = instance.Model.M11;
                if (size == 0) continue;
                var corner = new Vector2(instance.Model.M41, instance.Model.M43);
                var edge = new HashSet<Vector2>();
                foreach (uint index in batch.Mesh.Indices)
                {
                    var p = batch.Mesh.Vertices[index].Position;
                    if (p.X is 0 or 1 || p.Z is 0 or 1) edge.Add(corner + size * new Vector2(p.X, p.Z));
                }
                tiles.Add((corner, size, edge));
                area += size * size;
                float distance = Vector3.Distance(eye, new(Math.Clamp(x, corner.X, corner.X + size), 0, Math.Clamp(z, corner.Y, corner.Y + size)));
                // The vertex program fades waves by this rule.
                Assert.True(size == 8 || size / 32 <= distance / 48 + 1e-4f, $"{size} at {distance}");
            }
        Assert.True(area > Math.PI * 550 * 550, area.ToString());
        foreach (var (corner, size, edge) in tiles)
            foreach (var (other, side, points) in tiles)
            {
                if (corner == other && size == side) continue;
                Assert.False(corner.X < other.X + side && other.X < corner.X + size && corner.Y < other.Y + side && other.Y < corner.Y + size, "tiles overlap");
                foreach (var p in edge)
                    if (p.X >= other.X && p.X <= other.X + side && p.Y >= other.Y && p.Y <= other.Y + side)
                        Assert.True(points.Contains(p), $"{p} of the tile at {corner} is missing in the one at {other}");
            }
    }

    [Fact]
    public void LandAndWhatIsOutsideTheViewHaveNoTiles()
    {
        var bed = new WaterBed(new(-128, -128), 256, (x, _) => x < 0 ? 5 : -5, 129);
        var geometry = new WaterGeometry(new Water(0, bed: bed)) { Distance = 100 };
        var scene = Look(new(0, 2, 0));
        geometry.Append(scene);
        var placed = Tiles(scene).SelectMany(b => b.Instances).Where(i => i.Model.M11 > 0).ToArray();
        Assert.NotEmpty(placed);
        // The bed is tested in blocks of eight samples, which are 16 units here.
        Assert.All(placed, i => Assert.True(i.Model.M41 + i.Model.M11 > -17, $"{i.Model.M41}"));

        var ahead = Look(new(0, 2, 0), new CameraPose(new(0, 2, 0), new(10, 1, 0), 1).ViewProjection(1.6f));
        geometry.Append(ahead);
        Assert.True(Tiles(ahead).SelectMany(b => b.Instances).Count(i => i.Model.M11 > 0) < placed.Length);
    }

    [Theory]
    [InlineData(1.5f, false)]
    [InlineData(.3f, true)]
    [InlineData(-2, true)]
    public void TheViewFromBelowDrawsOnlyNearOrUnderTheSurface(float y, bool expected)
    {
        var eye = new Vector3(30, y, 0);
        var scene = Look(eye, new CameraPose(eye, eye + Vector3.UnitX, 1).ViewProjection(1.6f));
        var water = new Water(0, new WaterWaves(Vector2.UnitX, 12, .5f), new WaterBed(new(-64), 128, (x, _) => x < 0 ? 5 : -5, 129));
        new WaterGeometry(water).Append(scene);
        Assert.Equal(expected, scene.Batches.Any(b => b.Mesh.Shading!.Shader.Name == "below"));
    }

    [Fact]
    public void ACameraInAPitBelowTheSeaStaysDry()
    {
        var eye = new Vector3(-30, -3, 0);
        var scene = Look(eye, new CameraPose(eye, eye + Vector3.UnitX, 1).ViewProjection(1.6f));
        new WaterGeometry(new Water(0, bed: new WaterBed(new(-64), 128, (x, _) => x < 0 ? 5 : -5, 129))).Append(scene);
        Assert.DoesNotContain(scene.Batches, b => b.Mesh.Shading!.Shader.Name == "below");
    }

    [Fact]
    public void TheRiverMeshLiesOnTheSurfaceThatGameplayReads()
    {
        var river = new River(new TerrainPath([new(0, 9, 0), new(30, 7, 10), new(70, 2, 0), new(90, 1, -20)], 6, 3, 1), 2);
        var water = new Water(rivers: river);
        var scene = Look(new(40, 10, 0));
        new WaterGeometry(water).Append(scene);
        var batches = scene.Batches.Where(b => b.Mesh.Shading!.Shader.Name == "river").ToArray();
        Assert.True(batches.Length > 1);
        int wet = 0;
        foreach (var vertex in batches.SelectMany(b => b.Mesh.Vertices))
        {
            if (!water.Sample(vertex.Position.X, vertex.Position.Z, out var sample)) continue;
            wet++;
            // The mesh turns through bends in strips, so it differs a little from the closest point of the path.
            Assert.InRange(vertex.Position.Y, sample.Height - .12f, sample.Height + .12f);
            Assert.InRange(Vector2.Distance(new(vertex.Color.X, vertex.Color.Y), new(sample.Current.X, sample.Current.Z)), 0, 1e-4f);
        }
        Assert.True(wet > 200);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4)]
    public void TheMarginCarriesTheRiverMeshUnderTheBanks(float margin)
    {
        var river = new River(new TerrainPath([new(0, 5, 0), new(0, 4, 80)], 6, 6, 1), 2) { Margin = margin };
        var scene = Look(new(0, 10, 40));
        new WaterGeometry(new Water(rivers: river)).Append(scene);
        var vertices = scene.Batches.Where(b => b.Mesh.Shading!.Shader.Name == "river").SelectMany(b => b.Mesh.Vertices).ToArray();
        Assert.Equal(river.HalfWidth + margin, vertices.Max(v => MathF.Abs(v.Position.X)), 1e-3f);
        // The game's waterline stays where the bed puts it.
        Assert.False(river.Sample(river.HalfWidth + .01f, 40, out _, out _, out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => new River(river.Path, 2) { Margin = -1 });
        Assert.Throws<ArgumentOutOfRangeException>(() => new River(river.Path, 2) { Margin = float.NaN });
        Assert.Equal(1, new River(river.Path, 2).Margin);
    }

    [Fact]
    public void DrawingLeavesTheWaterAloneAndUpdatesOneRippleTexture()
    {
        var world = new RigidWorld();
        var water = new Water(0) { Ripples = new(64) };
        var floats = new Buoyancy(world, water);
        world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.5f, density: 2)], new(0, 1.5f, 0));
        var geometry = new WaterGeometry(water);
        Atlas? image = null;
        ulong revision = 0;
        for (int i = 0; i < 90; i++)
        {
            water.Step();
            floats.Step();
            world.Step();
            ulong before = water.Digest();
            var scene = Look(new(0, 5, 0));
            geometry.Append(scene, .5f);
            Assert.Equal(before, water.Digest());
            var shown = ((TextureMap)Tiles(scene).First().Mesh.Shading!.Texture("ripple")!).Image;
            Assert.Same(image ??= shown, shown);
            if (i == 89) Assert.True(shown.Revision > revision && shown.Pixels.Where((_, k) => k % 4 == 3).Distinct().Count() > 4);
            if (i == 80) revision = shown.Revision;
        }
        Assert.Throws<InvalidOperationException>(() => geometry.Append(new Scene()));
    }

    [Fact]
    public void SettingsRejectNonsense()
    {
        var geometry = new WaterGeometry(new Water(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => geometry.Distance = 1);
        Assert.Throws<ArgumentOutOfRangeException>(() => geometry.Sea = WaterLook.Sea with { Foam = 2 });
        Assert.Throws<ArgumentOutOfRangeException>(() => geometry.Sea = WaterLook.Sea with { Absorption = new(-1, 0, 0) });
        Assert.Throws<ArgumentOutOfRangeException>(() => geometry.Append(Look(Vector3.UnitY), 2));
    }
}
