using System.Numerics;
using Mantis.Rendering;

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
        Fight("axe", w => { w.Blow(Gale.Nightfall(w.Air, .9f) with { Cold = -34 }, 0); w.Fray.Glows.Add(w.Level.On(-2.2f, -3.4f)); w.Arms.Give(Weapon.Axe, 0); Elder(w, "a", 0, -16, 4); }), Fight("rifle", w => { w.Arms.Give(Weapon.Rifle, 30); Elder(w, "a", 0, -22, 5); }),
        // One man, one rifle, one lamp and one of them, in the storm of the last night.
        Fight("duel", w => { w.Blow(Gale.Nightfall(w.Air, .9f) with { Cold = -34 }, 0); w.Arms.Give(Weapon.Rifle, 15); w.Fray.Breathe(1); Elder(w, "a", 3, -20, 6); w.Beings[^1].Fight.Duel = true; w.Fray.Glows.Add(w.Level.On(-2.2f, -3.4f)); }), Fight("revolver", w => { w.Arms.Give(Weapon.Revolver, 60); Elder(w, "a", 0, -22, 5); }),
        Fight("friends", w => { Guns(w, 24, 15, 4); w.Arms.Give(Weapon.Axe, 0); Friend(w, "carroll", 3, 1); Friend(w, "moulton", -3, 1.5f); Elder(w, "a", -9, -20, 4); Elder(w, "b", 14, -14, 4); Elder(w, "c", 2, 22, 4); }),
        Fight("tent", w => { w.Arms.Give(Weapon.Rifle, 15); w.Arms.Give(Weapon.Flare, 3); w.Arms.Give(Weapon.Axe, 0); Tent(w); Friend(w, "carroll", 1.2f, .8f); Friend(w, "moulton", -1.4f, .6f); Elder(w, "a", -9, -20, 6); Elder(w, "b", 14, -14, 6); Elder(w, "c", 3, 19, 5); }),
        // One star over the storm: who is out there, and how near.
        Fight("star", w => { w.Blow(Gale.Nightfall(w.Air, .9f) with { Cold = -34 }, 0); w.Arms.Give(Weapon.Flare, 6); w.Fray.Breathe(6); (float X, float Z)[] where = [(-3, -9), (4, -11), (9, -15), (-9, -14), (1, -18), (-14, -8), (13, -7)]; for (int i = 0; i < where.Length; i++) { Elder(w, $"elder-{i}", where[i].X, where[i].Z, 4); w.Beings[^1].Fight.Wait(true); w.Beings[^1].Fight.Wait(false); } w.Fray.Shoot(w.Hero.Eye, Exact.Direction(w.Hero.Yaw, 1.15), "hero"); }),
        // A flare as fire: one lies in the snow already, the rest are for him.
        Fight("flare", w => { w.Blow(Gale.Nightfall(w.Air, .5f) with { Cold = -34 }, 0); w.Arms.Give(Weapon.Flare, 6); w.Fray.Breathe(4); Elder(w, "a", 2.5f, -12, 4); w.Fray.Send("flare", w.Level.On(-1.2f, -4.2f) + new Vector3(0, .3f, 0), new(0, -1, 0), "hero", 0); }),
        // The lamp as the last weapon: fire between him and them.
        Fight("lamp", w => { w.Blow(Gale.Nightfall(w.Air, .9f) with { Cold = -34 }, 0); w.Arms.Give(Weapon.Rifle, 0); w.Arms.Give(Weapon.Lamp, 6); w.Arms.Take(Weapon.Lamp); w.Fray.Breathe(1); Elder(w, "a", 0, -14, 4); Elder(w, "b", 7, -13, 4); }),
        // The first one comes to look at what hisses there, the others throw it back.
        Fight("dynamite", w => { w.Arms.Give(Weapon.Dynamite, 9); w.Arms.Give(Weapon.Revolver, 12); w.Arms.Give(Weapon.Axe, 0); w.Fray.Breathe(2); Elder(w, "a", 0, -13, 4); Elder(w, "b", 9, -22, 4); }),
        Fight("risen", w => { Guns(w, 12, 0, 6); w.Arms.Give(Weapon.Dynamite, 4); var it = w.Bring(new Risen("risen", w.Level.On(0, -20), 3.14f)); (it.Life, it.Foe, it.Fierce) = (5, true, (1.6f, .27f)); }),
        Fight("bottle", w => { w.Blow(Gale.Nightfall(w.Air, .5f) with { Cold = -34 }, 0); w.Arms.Give(Weapon.Bottle, 6); w.Arms.Give(Weapon.Axe, 0); w.Arms.Take(Weapon.Bottle); for (int i = 0; i < 4; i++) w.Bring(new Shed($"shed-{i}", w.Level.On(-5 + i * 3, -15 - i % 2 * 3)) { Foe = true, Life = 1 }); }),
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
    public override Place[] Places() => [new Lamp(), new Rough((world, level) =>
    {
        level.Land((x, z) => .5f * MathF.Sin(x * .11f) * MathF.Sin(z * .09f), default, 90, 1); (float X, float Z, float Half, float High, Stuff Stuff)[] things = [(-7, -6, 1.4f, 2.2f, Stuff.Cloth), (8, -4, .8f, 1.1f, Stuff.Wood), (4, -13, 1.6f, 2.6f, Stuff.Rock), (-12, 5, 1.8f, 1.9f, Stuff.Ice), (6, 9, 1.2f, 1.2f, Stuff.Metal), (-3, 12, 1.5f, 1.6f, Stuff.Snow)];
        foreach (var (x, z, half, high, stuff) in things) { var at = level.On(x, z); level.Stub(at - new Vector3(half, .4f, half), at + new Vector3(half, high, half), stuff, x); }
    })];

    /// <summary>A storm lantern on a ski that somebody has driven into the snow. It swings in the wind.</summary>
    private sealed class Lamp : Place
    {
        private static readonly Vector2 Spot = new(-2.2f, -3.4f);
        public override void Lay(World world, Level level) { }
        public override void Draw(Scene scene, World world, in Sight sight)
        {
            if (world.Beat.Name != "duel") return; var foot = world.Level.On(Spot.X, Spot.Y); float s = sight.Seconds, gust = Gale.Gust(world, foot), swing = .22f * gust + .16f * MathF.Sin(s * 5.1f) + .07f * MathF.Sin(s * 8.7f); var hook = foot + new Vector3(.12f, 1.62f, 0); var at = hook + new Vector3(MathF.Sin(swing) * .22f, -MathF.Cos(swing) * .22f, MathF.Sin(swing * .6f) * .10f);
            void Put(Mesh mesh, Vector3 middle, Vector3 half, Vector4 color, float turn = 0) => scene.Batches.Add(new(mesh, [new(Matrix4x4.CreateScale(half * 2) * Matrix4x4.CreateRotationZ(turn) * Matrix4x4.CreateTranslation(middle), color)]) { Id = "yard-lamp", Passes = RenderPass.Color });
            Put(Wood, foot + new Vector3(0, .8f, 0), new(.045f, .95f, .012f), new(.30f, .20f, .12f, 1), .03f); Put(Wood, hook - new Vector3(.05f, 0, 0), new(.08f, .008f, .008f), new(.1f, .1f, .1f, 1)); Put(Wood, at + new Vector3(0, .085f, 0), new(.045f, .012f, .045f), new(.12f, .12f, .12f, 1), swing); Put(Wood, at - new Vector3(0, .085f, 0), new(.055f, .022f, .055f), new(.12f, .12f, .12f, 1), swing);
            float beat = 1 + .10f * MathF.Sin(s * 17) * MathF.Sin(s * 6.3f) - .14f * MathF.Max(0, gust - .9f); Put(Glow, at, new(.022f, .045f, .022f), new(1, .8f, .5f, 1), swing); sight.Lights.Add(LocalLight.Point(at, new Vector3(8.5f, 4.6f, 1.9f) * beat, 15) with { Shadows = true });
        }
        private static readonly Mesh Wood = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, 0, .7f) }, Glow = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, 0, .7f, Emissive: new(9, 4.4f, 1.5f)) };
    }
}
