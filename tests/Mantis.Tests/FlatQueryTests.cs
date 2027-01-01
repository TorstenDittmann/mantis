using System.Numerics;
using Mantis.Core;
using Xunit;

namespace Mantis.Tests;

public sealed class FlatQueryTests
{
    [Fact]
    public void OnlySuccessfulPartsSuppressLaterPartsAndTileIdsMergeInOrder()
    {
        var world = new World2D(Vector2.Zero);
        var at = new Vector2(16, 16);
        var circle = Shape2D.Circle(2);
        int first = world.Add(RigidMotion.Static, [Shape2D.Circle(1, new(2.8f, 2.8f)), circle, circle], at);
        int ground = world.AddTiles(World2DTests.Level("##", "##"));
        int last = world.Add(RigidMotion.Kinematic, [circle, circle], at);
        int zone = world.AddTrigger([circle], at, layer: 3);
        world.Add(RigidMotion.Static, Shape2D.Ledge(new(-4, 0), new(4, 0)), at);
        List<int> found = [999];
        Assert.Equal(3, world.Overlap(circle, at, found));
        Assert.Equal([first, ground, last], found);
        world.SetEnabled(last, false);
        var filter = new RigidFilter { Except = ground, Triggers = true };
        Assert.Equal(2, world.Overlap(circle, at, found, filter: filter));
        Assert.Equal([first, zone], found);
        world.SetLayer(first, 2);
        filter = filter with { Layers = RigidFilter.Only(3) };
        Assert.True(world.Overlaps(circle, at, filter: filter));
        world.Remove(zone);
        Assert.False(world.Overlaps(circle, at, filter: filter));
        Assert.Equal(0, world.Overlap(circle, at, found, filter: filter));
        Assert.Empty(found);
    }

    [Fact]
    public void CastKeepsTilePriorityAndFitsTheLargestQueryShape()
    {
        var world = new World2D(Vector2.Zero);
        int box = world.Add(RigidMotion.Static, Shape2D.Box(8, 8), new(8, 8));
        int ground = world.AddTiles(World2DTests.Level("#"));
        var circle = Shape2D.Circle(2);
        Assert.False(world.Overlaps(circle, new(8, -2)));
        Assert.True(world.CastShape(circle, new(8, -8), new(8, 8), out var hit));
        Assert.Equal(ground, hit.Body);
        Assert.True(world.CastShape(circle, new(8, 8), new(8, 8), out hit));
        Assert.Equal(box, hit.Body);
        Assert.Equal(0f, hit.Fraction);
        var octagon = Shape2D.Convex([new(1, 2), new(-1, 2), new(-2, 1), new(-2, -1),
            new(-1, -2), new(1, -2), new(2, -1), new(2, 1)]);
        var turn = Rotation2D.FromDegrees(20);
        Assert.True(world.Overlaps(octagon, new(8, 8), turn));
        Assert.True(world.CastShape(octagon, new(8, -8), new(8, 8), out hit, turn));
        Assert.InRange(hit.Fraction, .3f, .4f);
        Assert.Throws<ArgumentException>(() => world.Overlaps(default, default));
        Assert.Throws<ArgumentException>(() => world.Overlaps(Shape2D.Ledge(default, Vector2.UnitX), default));
        Assert.Throws<ArgumentException>(() => world.Overlaps(circle, new(float.NaN, 0)));
        Assert.Throws<ArgumentNullException>(() => world.Overlap(circle, default, null!));
    }

    [Fact]
    public void InactiveWorldForgetsContactsAndRestoresAfterIslandGrowth()
    {
        var world = new World2D(Vector2.Zero);
        int floor = world.Add(RigidMotion.Static, Shape2D.Box(8, 1), new(0, 2));
        int ball = world.Add(RigidMotion.Dynamic, Shape2D.Circle(1), new(0, .1f));
        List<Touch2D> touches = [];
        world.Step();
        Assert.Equal(1, world.Touching(floor, touches));
        var saved = world.Save();
        world.Step();
        var expected = world.Save();
        world.SetEnabled(ball, false);
        world.Step();
        Assert.Equal(0, world.Touching(floor, touches));
        for (int i = 0; i < 128; i++) world.Add(RigidMotion.Dynamic, Shape2D.Circle(1), new(100 + i * 4, 0));
        world.AddTiles(World2DTests.Level("#"));
        world.Step();
        world.Restore(saved);
        world.Step();
        Assert.Equal(expected, world.Save());
    }

    [Fact]
    public void FastKinematicReportsOneCrossingPerPairWithoutDynamics()
    {
        var world = new World2D(Vector2.Zero);
        var part = Shape2D.Circle(1);
        int trigger = world.AddTrigger([Shape2D.Box(1, 4)], default, layer: 1);
        int body = world.Add(RigidMotion.Kinematic, [part, part], new(-12, 0));
        world.MoveTo(body, new(12, 0));
        world.Step();
        Assert.Equal([new RigidTriggerEvent(trigger, body, true), new RigidTriggerEvent(trigger, body, false)],
            world.TriggerEvents.ToArray());
        world.SetLayersMeet(0, 1, false);
        world.MoveTo(body, new(-12, 0));
        world.Step();
        Assert.True(world.TriggerEvents.IsEmpty);
        world.SetLayersMeet(1, 0, true);
        Assert.True(world.LayersMeet(0, 1));
    }

    [Fact]
    public void ZeroWeightsOnlyShareTheDrawWhenAllChoicesHaveZeroWeight()
    {
        var zero = new AutoTile([new(0, 1, 0), new(0, 2, 0)], TileSides.Edges);
        var equal = new AutoTile([new(0, 1), new(0, 2)], TileSides.Edges);
        var weighted = new AutoTile([new(0, 1, 0), new(0, 2, 3)], TileSides.Edges);
        HashSet<int> drawn = [];
        for (int i = 0; i < 256; i++)
        {
            var sides = (TileSides)i;
            int choice = zero.Pick(sides, i, -i, 23);
            drawn.Add(choice);
            Assert.Equal(equal.Pick(sides, i, -i, 23), choice);
            Assert.Equal(2, weighted.Pick(sides, i, -i, 23));
        }
        Assert.Equal(2, drawn.Count);
    }

    [Fact]
    public void MapColliderRefreshesAfterShapeAndLayerChanges()
    {
        var set = new TileSet("stone", 3, 16, 16, first: 5);
        set.SetShape(TileShape.Solid, 0, 1);
        set.SetAnimation(0, new TileFrame(1, 100), new TileFrame(2, 100));
        Assert.Equal(new TileFrame(2, 100), set.Animation(0)[1]);
        var layer = new TileLayer("floor", 2, 1, 16, 16, left: -1) { Offset = new(3, -4) };
        layer[-1, 0] = new(5);
        layer[0, 0] = new(6);
        Assert.Equal(new Vector2(-13, -4), layer.PositionOf(-1, 0));
        var map = new TileMap("cave", 2, 1, 16, 16, [set], [layer]);
        Assert.Null(map.ShapeOf(new(4)));
        var collider = map.Collider(layer);
        Assert.Equal(4, collider.Edges.Length);
        Assert.Same(TileShape.Solid, collider[-1, 0]);
        set[0] = null;
        collider.Refresh();
        Assert.Null(collider[-1, 0]);
        Assert.Equal(4, collider.Edges.Length);
        layer[0, 0] = Tile.Empty;
        Assert.True(collider.Edges.IsEmpty);
        Assert.Throws<ArgumentException>(() => map.Collider(layer, new TileLayer("other", 2, 1, 16, 16)));
        Assert.Throws<ArgumentOutOfRangeException>(() => TileShape.Box(0, 0, 2, 1));
        Assert.Throws<ArgumentException>(() => Shape2D.Convex([new(0, 0), new(1, 0), new(2, 0), new(0, 1)]));
    }

    [Fact]
    public void ObjectLookupRequiresOneMatchAndUsesRotatedCenters()
    {
        var door = new MapObject("a", "exit", "door", MapObjectKind.Rectangle, new(4, 6), new(8, 4))
        {
            Degrees = 90, Properties = new([new("key", "1"), new("color", "red")])
        };
        var other = door with { Name = "entry", Id = "b" };
        var layer = new ObjectLayer("markers", [door, other, other with { Id = "c" }]);
        var map = new TileMap("room", 2, 2, 16, 16, [], [layer]);
        Assert.Equal(new Vector2(2, 10), map.Object("exit").Center);
        Assert.Equal(["color", "key"], door.Properties.Names);
        Assert.Equal(3, map.ObjectsOf("door").Count());
        Assert.Throws<KeyNotFoundException>(() => map.Object("entry"));
        Assert.Throws<KeyNotFoundException>(() => map.Object("missing"));
        Assert.Throws<KeyNotFoundException>(() => map.Layer("missing"));
        Assert.Throws<KeyNotFoundException>(() => map.Tiles("markers"));
        var turn = Rotation2D.FromDegrees(90);
        Assert.Equal(-Vector2.UnitX, turn.After(turn).Apply(Vector2.UnitX));
    }

    [Fact]
    public void LaunchStopsAtWideCeilingAndLandsOnRoundBody()
    {
        var world = new World2D();
        world.Add(RigidMotion.Static, Shape2D.Box(20, 1), new(0, -8));
        int floor = world.Add(RigidMotion.Static, Shape2D.Circle(6), new(0, 6));
        var hero = new CharacterMotor2D(default, 4, 4);
        hero.Step(world, default);
        Assert.Equal(floor, hero.Ground);
        hero.Launch(new(0, -300));
        Assert.False(hero.Grounded);
        hero.Step(world, default);
        Assert.Equal(Vector2.Zero, hero.Velocity);
        Assert.Equal(new Vector2(0, -3), hero.Feet);
        hero.Launch(new(0, 300));
        hero.Step(world, default);
        Assert.Equal(floor, hero.Ground);
        Assert.Throws<ArgumentOutOfRangeException>(() => hero.Launch(new(float.NaN, 0)));
    }

    [Fact]
    public void RestoreRejectsDifferentGeometryBeforeChangingTheWorld()
    {
        var source = new World2D();
        source.Add(RigidMotion.Dynamic, Shape2D.Circle(1), default);
        var other = new World2D();
        other.Add(RigidMotion.Dynamic, Shape2D.Circle(2), default);
        var initial = other.Save();
        Assert.Throws<InvalidDataException>(() => other.Restore(source.Save()));
        Assert.Equal(initial, other.Save());
    }
}
