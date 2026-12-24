using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 7, by City, with Flight. Dyer and Danforth take the lightened plane through the pass, and see what lies behind it. The pass is the origin.</summary>
internal sealed class Pass() : Chapter(7, "pass", "Over the Pass", "The mountains of madness. 26 January 1931")
{
    public override Air Air => new() { SunHeight = 16, SunWay = 45, Wind = new(14, 5), Gusts = .7f, Cloud = .15f, Cold = -34 };

    private static readonly Vector3 Middle = Flights.Middle;
    public override Beat[] Beats { get; } = [new("climb", new Vector3(20, 0, 30) - Middle, 0, Climb, "pass.climbed"), new("gap", new(120, 260, 3000), 0, Through, "pass.over"), new("city", new(0, 200, -1200), 0, Seen, "pass.city")];
    public override string[] Packs => ["c07", "land"];
    public override Place[] Places() => [new Mountains(Middle, wide: true), new Rough((world, level) => { level.Land((x, z) => Range.Height(x + Middle.X, z + Middle.Z) - Middle.Y, new(-Middle.X, -16000 - Middle.Z), 30000, 64); var city = level.Later; city.Enqueue(() => { for (int i = 0; i < 700; i++) { float x = (i * 7919 % 1000 - 500) * 16 - Middle.X, z = -30500 - i * 104729 % 1000 * 14 - Middle.Z, tall = 25 + i * 31 % 90; var at = level.On(x, z); level.Stub(at - new Vector3(22 + i % 30, 10, 22 + i % 20), at + new Vector3(22 + i % 30, tall, 22 + i % 20), Stuff.Stone, i); } }); })];
    public override void Set(World world) { }
    // Everything about flying is in Flight/Flights.cs.
    private static IEnumerable<Func<bool>> Climb(World w) => Flights.Climb(w);
    private static IEnumerable<Func<bool>> Through(World w) => Flights.Gap(w);
    private static IEnumerable<Func<bool>> Seen(World w) => Flights.City(w);
}
