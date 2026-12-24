using System.Numerics;

namespace MantisProject;

/// <summary>Chapter 7, by City, with Flight. Dyer and Danforth take the lightened plane through the pass, and see what lies behind it.</summary>
internal sealed class Pass() : Chapter(7, "pass", "Over the Pass", "The mountains of madness. 26 January 1931")
{
    public override string Page => "Two of us could go, with the lightest plane and only what we had to carry. Danforth flew. We looked at the great peaks and thought we knew the worst.";
    public override Air Air => new() { SunHeight = 16, SunWay = 45, Wind = new(14, 5), Gusts = .7f, Cloud = .15f, Cold = -34 };

    private static readonly Vector3 Gap = Range.Gap;
    public override Beat[] Beats { get; } = [new("climb", new(20, 0, 30), 0, Climb, "pass.climbed"), new("gap", Gap + new Vector3(-300, 200, 5200), 0, Through, "pass.over"), new("city", Gap + new Vector3(100, 120, -900), 0, Seen, "pass.city")];
    public override Place[] Places() => [new Rough((world, level) => { level.Land(Range.Height, new(0, -16000), 30000, 64); var city = level.Later; city.Enqueue(() => { for (int i = 0; i < 700; i++) { float x = (i * 7919 % 1000 - 500) * 16, z = -30500 - i * 104729 % 1000 * 14, tall = 25 + i * 31 % 90; var at = level.On(x, z); level.Stub(at - new Vector3(22 + i % 30, 10, 22 + i % 20), at + new Vector3(22 + i % 30, tall, 22 + i % 20), Stuff.Stone, i); } }); })];
    public override void Set(World world) { }
    private static IEnumerable<Func<bool>> Climb(World w) { w.Play("awe", .5f); w.Aim("Fly toward the pass", Gap); w.Speak(Lines07.Start, Lines07.Cubes, Lines07.Caves); w.Be(new Fly([w.Level.On(20, 30) + new Vector3(0, 2, 0), new(20, 80, -900), new(600, 1500, -7000), new(1900, 3000, -14500), Gap + new Vector3(-300, 200, 5200)], 260, pilot: false), cut: true); yield return w.Walking(); }
    private static IEnumerable<Func<bool>> Through(World w) { w.Play("danger", .8f); w.Speak(Lines07.Take, Lines07.Piping); w.Blow(w.Air with { Wind = new(30, 0), Gusts = 1 }, 8); w.Aim("Bring the plane through the pass", Gap); w.Be(new Fly([Gap + new Vector3(-300, 200, 5200), Gap + new Vector3(0, 80, 1500), Gap + new Vector3(0, 30, 0), Gap + new Vector3(100, 120, -900)], 130), cut: true); yield return w.Walking(); }
    private static IEnumerable<Func<bool>> Seen(World w) { w.Play("city", 1); w.Blow(w.Air with { Wind = new(4, 0), Gusts = .2f }, 6); w.Speak(Lines07.City, Lines07.City2); w.Be(new Fly([Gap + new Vector3(100, 120, -900), Range.Landing + new Vector3(-600, 700, 2500), Range.Landing + new Vector3(-900, 420, -4500), Range.Landing + new Vector3(300, 400, -7000)], 150), cut: true); w.Rest(); yield return w.Walking(); }
}
