using System.Numerics;

namespace MantisProject;

/// <summary>
/// A practice yard for the people who build the fights: every weapon meets every foe. It is no part of the story. MAD_STAGE=yard:two starts one of
/// its fights, and Art/arms/duel.cs plays them many times and counts.
/// </summary>
internal sealed class Yard() : Chapter(Book.Yard, "yard", "The Yard", "Nowhere")
{
    public override Air Air => new() { SunHeight = 9, SunWay = 140, Wind = new(12, 6), Gusts = .6f, Drift = .7f, Snow = .55f, Cloud = .8f, Cold = -28 };
    public override string[] Packs => [];
    public override Beat[] Beats { get; } =
    [
        Fight("one", w => { Guns(w, 24, 10, 3); w.Fray.Breathe(1); Elder(w, "a", 0, -22, 5); }), Fight("two", w => { Guns(w, 24, 15, 4); Elder(w, "a", -9, -20, 4); Elder(w, "b", 14, -14, 4); }),
        Fight("axe", w => { w.Arms.Give(Weapon.Axe, 0); Elder(w, "a", 0, -16, 4); }), Fight("rifle", w => { w.Arms.Give(Weapon.Rifle, 30); Elder(w, "a", 0, -22, 5); }), Fight("revolver", w => { w.Arms.Give(Weapon.Revolver, 60); Elder(w, "a", 0, -22, 5); }),
        Fight("friends", w => { Guns(w, 24, 15, 4); w.Arms.Give(Weapon.Axe, 0); Friend(w, "carroll", 3, 1); Friend(w, "moulton", -3, 1.5f); Elder(w, "a", -9, -20, 4); Elder(w, "b", 14, -14, 4); Elder(w, "c", 2, 22, 4); }),
        Fight("tent", w => { w.Arms.Give(Weapon.Rifle, 15); w.Arms.Give(Weapon.Flare, 3); w.Arms.Give(Weapon.Axe, 0); Tent(w); Friend(w, "carroll", 1.2f, .8f); Friend(w, "moulton", -1.4f, .6f); Elder(w, "a", -9, -20, 6); Elder(w, "b", 14, -14, 6); Elder(w, "c", 3, 19, 5); }),
        Fight("shed", w => { Guns(w, 30, 0, 6); w.Arms.Give(Weapon.Axe, 0); w.Arms.Give(Weapon.Bottle, 3); for (int i = 0; i < 5; i++) w.Bring(new Shed($"shed-{i}", w.Level.On(-6 + i * 3, -12 - i % 2 * 3)) { Foe = true, Life = 1 }); }),
        Fight("dogs", w => { w.Arms.Give(Weapon.Disturber, 24); w.Arms.Give(Weapon.Axe, 0); for (int i = 0; i < 6; i++) w.Bring(new Dog($"dog-{i}", w.Level.On(-6 + i * 3, -14 - i % 2 * 3)) { Foe = true, Life = .5f }); }),
        Fight("men", w => { w.Arms.Give(Weapon.Disturber, 24); for (int i = 0; i < 3; i++) w.Bring(new Person($"man-{i}", w.Level.On(-6 + i * 6, -14)) { Foe = true }); }),
        Fight("all", w => { Guns(w, 60, 30, 12); foreach (var weapon in Weapon.All) w.Arms.Give(weapon, 12); Elder(w, "a", 0, -22, 60); }),
    ];
    private static Beat Fight(string name, Action<World> set)
    {
        IEnumerable<Func<bool>> Play(World w) { set(w); w.Aim("Stay alive"); yield return w.Won(); yield return w.After(3); }
        return new(name, default, 0, Play);
    }
    // Four walls of canvas with a crate outside from which one can jump over them.
    private static void Tent(World w)
    {
        Vector3[] corners = [w.Level.On(-3, -3), w.Level.On(3, -3), w.Level.On(3, 3), w.Level.On(-3, 3)];
        for (int i = 0; i < 4; i++)
        {
            var (a, b) = (corners[i], corners[(i + 1) % 4]); var low = Vector3.Min(a, b) - new Vector3(.04f, .5f, .04f); var high = Vector3.Max(a, b) + new Vector3(.04f, 2.3f, .04f); int body = w.Level.Box(low, high, Stuff.Cloth);
            w.Fray.Sheets.Add(new($"sheet-{i}", a, b, 2.3f, world => world.Level.Rigid.Remove(body)));
        }
        var top = w.Level.On(5.5f, 0); w.Level.Stub(top - new Vector3(.9f, .4f, .9f), top + new Vector3(.9f, 2.6f, .9f), Stuff.Wood); w.Fray.Perches.Add(new(top + new Vector3(0, 2.62f, 0), w.Level.On(7.2f, 0)));
    }
    private static void Guns(World w, int revolver, int rifle, int flares) { if (revolver > 0) w.Arms.Give(Weapon.Revolver, revolver); if (rifle > 0) w.Arms.Give(Weapon.Rifle, rifle); if (flares > 0) w.Arms.Give(Weapon.Flare, flares); }
    private static void Elder(World w, string id, float x, float z, float life) => ((OldOne)w.Bring(new OldOne(id, w.Level.On(x, z)))).Attack(life);
    private static void Friend(World w, string id, float x, float z) => w.Bring(new Person(id, w.Level.On(x, z))).Arm(Weapon.Revolver, 24);
    public override Place[] Places() => [new Rough((world, level) =>
    {
        level.Land((x, z) => .5f * MathF.Sin(x * .11f) * MathF.Sin(z * .09f), default, 90, 1); (float X, float Z, float Half, float High, Stuff Stuff)[] things = [(-7, -6, 1.4f, 2.2f, Stuff.Cloth), (8, -4, .8f, 1.1f, Stuff.Wood), (4, -13, 1.6f, 2.6f, Stuff.Rock), (-12, 5, 1.8f, 1.9f, Stuff.Ice), (6, 9, 1.2f, 1.2f, Stuff.Metal), (-3, 12, 1.5f, 1.6f, Stuff.Snow)];
        foreach (var (x, z, half, high, stuff) in things) { var at = level.On(x, z); level.Stub(at - new Vector3(half, .4f, half), at + new Vector3(half, high, half), stuff, x); }
    })];
}
