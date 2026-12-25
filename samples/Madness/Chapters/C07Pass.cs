using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 7, by City, with Flight. Dyer and Danforth take the lightened plane through the pass, and see what lies behind it. The pass is the origin.</summary>
internal sealed class Pass() : Chapter(7, "pass", "Over the Pass", "The mountains of madness. 26 January 1931")
{
    public override Air Air => new() { SunHeight = 5, SunWay = 80, Wind = new(14, 5), Gusts = .7f, Cloud = .03f, Cold = -34 };

    private static readonly Vector3 Middle = Flights.Middle;
    public override Beat[] Beats { get; } = [new("climb", new Vector3(20, 0, 30) - Middle, 0, Climb, "pass.climbed"), new("gap", new(120, 260, 3000), 0, Through, "pass.over"), new("city", new(-100, 60, -700), 0, Seen, "pass.city"), new("shelf", Range.Landing - Middle + new Vector3(1300, -40, -3750), 0, Down, "pass.down")];
    public override string[] Packs => ["c07", "land", Matter.Pack("slate"), Matter.Pack("sandstone"), Matter.Pack("glacier"), Matter.Pack("clearice"), .. Cockpit.Packs];
    private readonly Cyclopean _star = new(); private readonly Shelf _shelf = new(Middle);
    public override Place[] Places() => [_star, new Mountains(Middle, wide: true), _shelf, new Megalopolis(Middle), new Crags(Middle), new Cliffs(), new Mouths(Middle), new Rough((world, level) => { level.Land((x, z) => Range.Height(x + Middle.X, z + Middle.Z) - Middle.Y, new(-Middle.X, -16000 - Middle.Z), 30000, 64); DeadCity.Star(level, _star, _shelf.At(0, 0) + new Vector3(30, 0, -95), (x, z) => new(x, _shelf.Height(x, z), z)); })];
    public override void Set(World world) { }
    // Everything about flying is in Flight/Flights.cs.
    private static IEnumerable<Func<bool>> Climb(World w) => Flights.Climb(w);
    private static IEnumerable<Func<bool>> Through(World w) => Flights.Gap(w);
    private static IEnumerable<Func<bool>> Seen(World w) => Flights.City(w);
    private static IEnumerable<Func<bool>> Down(World w) => Flights.Down(w);
}
