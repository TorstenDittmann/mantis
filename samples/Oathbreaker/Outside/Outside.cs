using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Layout;
using static System.MathF;

namespace MantisProject;

/// <summary>The pass, the bridge, the gatehouse, the ward, the walls and the bell tower.</summary>
internal sealed partial class Outside : Place
{
    private Masonry? _stone;
    private Keep? _keep;
    private ResidentScene? _land;

    public override void Lay(Level level) => LaySolids(level);

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (scene.LodPixelError == 0) scene.LodPixelError = 1;
        var stone = _stone ??= Build(world);
        stone.AppendTo(scene);
        (_keep ??= new()).AppendTo(scene);
        if (_land == null) { _land = new(); Pass.Rocks(_land); Pass.Ground(_land); }
        _land.AppendTo(scene);
    }

    private static Masonry Build(World world)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var stone = new Masonry(StoneLook.Weathered) { Light = new(world.Level.Solids) };
        var way = new Masonry.Way(3, p => p.Y < 1.6f ? .8f : .06f, p => p.Y > 7 ? .06f : .004f, p => Relief.Smooth(1.2f, 0, p.Y) * .6f);
        stone.Wall(new(WardHalf, WardSouth), new(GateHalf, WardSouth), 0, Walk, way);
        stone.Wall(new(-WardHalf, WardSouth), new(-WardHalf, TowerSouth), 0, Walk, way);
        stone.Wall(new(-WardHalf, -12), new(-ChapelHalf, -12), 0, 12, way);
        stone.Core(new(-WardHalf - WallThick, -2, TowerSouth), new(-WardHalf - .12f, Walk - .1f, WardSouth));
        stone.Core(new(-WardHalf, -2, -14), new(-ChapelHalf, 12, -12.12f));
        var dice = new Dice(5);
        for (int i = 0; i < 9; i++) stone.Block(new Vector3(-8 + i * 1.3f, .3f + .1f * (i % 3), 6), new(.5f + .1f * (i % 4), .5f, .6f), Quaternion.CreateFromYawPitchRoll(dice.Range(0, 6), dice.Swing(.3f), dice.Swing(.3f)), (uint)(i + 60));
        stone.Finish();
        Console.Error.WriteLine($"outside: {stone.StoneCount} stones, {stone.Triangles:N0} triangles, {clock.ElapsedMilliseconds} ms");
        return stone;
    }
}
