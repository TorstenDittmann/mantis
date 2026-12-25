using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// A practice ground outside the story, with one beat for every toy: MAD_STAGE=gym:rope. Its code shows how a chapter calls each one, and
/// <c>play.cs -- gym</c> tests them all.
/// </summary>
internal sealed class Gym() : Chapter(Book.Gym, "gym", "The practice ground", "Nowhere")
{
    public override string[] Packs => [];
    public override Air Air => new() { Cold = -12, Wind = new(1, 0) };
    public override Place[] Places() => [new Rough(Lay)];
    public override Beat[] Beats => _beats ??=
    [
        At("throw", 0, Throw), At("carry", 0, Carry), At("push", 20, Push), At("crawl", 40, Crawl), At("dash", 60, Dash), new("slide", new(80, 15, 0), 0, w => Begin(w, "slide", Slide)), At("climb", 100, Climb), new("rope", new(120, 8, 1), 0, w => Begin(w, "rope", Swing)), new("down", new(140, 8, 0), 0, w => Begin(w, "down", Down)),
        At("storm", 160, Storm), At("wade", 180, Wade), At("drill", 200, Boring), At("chip", 200, Chipping), At("lamp", 200, Lamp), At("stack", 200, Stacking), At("haul", 200, Hauling), At("bandage", 200, Binding), At("tune", 200, Tuning), At("examine", 200, Looking),
    ];
    private Beat[]? _beats;
    private Beat At(string name, float x, Func<World, IEnumerable<Func<bool>>> play) => new(name, new(x, 0, 0), 0, w => Begin(w, name, play));
    // Every beat has its own place, also for somebody who comes from the one before.
    private IEnumerable<Func<bool>> Begin(World w, string name, Func<World, IEnumerable<Func<bool>>> play) { var beat = Find(name); w.Hero.Empty(); w.Hero.Place(w, beat.Feet, beat.Yaw); w.Be(new Walk(), true); w.Blow(Air, 0); return play(w); }

    private static void Lay(World world, Level level)
    {
        for (int i = 0; i < 11; i++) if (i is not (4 or 6 or 7 or 9)) level.Stub(new(i * 20 - 9, -1, -24), new(i * 20 + 9, 0, 4), Stuff.Packed);
        // Throwing.
        level.Stub(new(-1.5f, 0, -3.4f), new(1.5f, .8f, -2.8f), Stuff.Wood); level.Stub(new(-.5f, 0, -13.4f), new(.5f, 3, -13), Stuff.Wood); level.Stub(new(4, 0, -12), new(6, 1, -10), Stuff.Stone);
        // Crawling, crouching and a crack.
        level.Stub(new(36, .75f, -8), new(44, 3, -4)); level.Stub(new(36, 0, -8), new(39.4f, .75f, -4)); level.Stub(new(40.6f, 0, -8), new(44, .75f, -4)); level.Stub(new(36, 1.3f, -12), new(44, 3, -10)); level.Stub(new(36, 0, -20), new(39.75f, 3, -16)); level.Stub(new(40.25f, 0, -20), new(44, 3, -16)); level.Toys.Crack(new(39.7f, 0, -20.5f), new(40.3f, 3, -15.5f));
        // Running and throwing oneself under a beam, and a leap.
        level.Stub(new(52, 1.15f, -10.6f), new(68, 3, -10), Stuff.Wood); level.Stub(new(52, 0, -18.4f), new(68, .5f, -18), Stuff.Wood);
        // A long slope of ice with a gap.
        level.Stub(new(76, 14, -3), new(84, 15, 4), Stuff.Packed); level.Ramp(new(80, 15, -3), new(80, 5, -23), 8, Stuff.Ice); level.Ramp(new(80, 4, -25), new(80, 0, -37), 8, Stuff.Ice); level.Stub(new(74, -1, -70), new(86, 0, -36.8f), Stuff.Packed);
        // The ice wall.
        level.Stub(new(96, 0, -8), new(104, 9, -3), Stuff.Ice);
        // Two ledges with a rope between them, and a shaft.
        level.Stub(new(114, 0, 0), new(126, 8, 4)); level.Stub(new(114, 0, -13), new(126, 7, -8)); level.Stub(new(114, -1, -8), new(126, 0, 0), Stuff.Snow); level.Stub(new(132, 0, -1), new(148, 8, 4)); level.Stub(new(132, -12, -8), new(148, -11, 4)); level.Stub(new(132, -11, -1), new(148, 0, -.4f)); level.Stub(new(132, -11, -8), new(148, 8, -7));
        // Water.
        level.Stub(new(171, -2.2f, -24), new(189, -1, 4), Stuff.Gravel); level.Ramp(new(180, -1, -3), new(180, 0, 0), 18, Stuff.Gravel); level.Stub(new(171, -1, 0), new(189, 0, 4), Stuff.Gravel); level.Ramp(new(180, -1, -13), new(180, 0, -16), 18, Stuff.Gravel); level.Stub(new(171, -1, -24), new(189, 0, -16), Stuff.Snow); level.Toys.Pool(new(171, -1.4f, -16), new(189, -.1f, 0));
        level.Toys.Snow = at => at.X > 160 && at.Z < -17 ? .5f : .1f;
    }

    private static IEnumerable<Func<bool>> Throw(World w)
    {
        var toys = w.Level.Toys; toys.Put("tin", Sort.Tin, new(-.9f, .9f, -3)); toys.Put("stone", Sort.Stone, new(-.3f, .88f, -3)); toys.Put("bottle", Sort.Bottle, new(.4f, .95f, -3)); toys.Put("snowball", Sort.Snowball, new(1, .88f, -3));
        toys.Mark("gong", new(0, 2, -12.9f), .6f, (world, thing) => world.Say("gong", thing.At)); w.Aim("Throw something at the board", handle: "gong"); yield return w.Done("gong");
    }
    private static IEnumerable<Func<bool>> Carry(World w)
    {
        w.Level.Toys.Put("crate", Sort.Crate, new(2, .25f, -5)); w.Aim("Pick up the crate", handle: "crate", at: new(2, .3f, -5)); yield return () => w.Hero.Carries?.Id == "crate"; w.Aim("Bring it to the stone", new(5, 0, -9.3f)); yield return w.Near(new(5, 0, -9.3f), 1);
    }
    private static IEnumerable<Func<bool>> Push(World w) { w.Level.Toys.Slab("block", new(20, 1, -5), new(20, 1, -9), new(.8f, 1, .6f)); w.Aim("Push the block away", handle: "block"); yield return w.Done("block"); }
    private static IEnumerable<Func<bool>> Crawl(World w) { w.Aim("Get through", new(40, 0, -22), null, new(40, 0, -3), new(40, 0, -9), new(40, 0, -13), new(40, 0, -15)); yield return w.Near(new(40, 0, -22), 1.2f); }
    private static IEnumerable<Func<bool>> Dash(World w) { w.Aim("Run", new(60, 0, -22)); yield return w.Near(new(60, 0, -22), 1.5f); }
    private static IEnumerable<Func<bool>> Slide(World w) { w.Aim("Down", new(80, 0, -50)); yield return w.Near(new(80, 0, -50), 3); }
    private static IEnumerable<Func<bool>> Climb(World w)
    {
        w.Level.Toys.Wall("ice", new(100, 0, -2.98f), new(100, 9, -2.98f), new(0, 0, 1), 5, new(100, 9, -4), (u, v) => .15f + 1.1f * SeededNoise.Gradient(new Vector2(u * .8f, v * .7f), 5)); w.Aim("Climb the ice", handle: "ice"); yield return w.Done("ice");
    }
    private static IEnumerable<Func<bool>> Swing(World w)
    {
        w.Level.Toys.Rope("rope", new(120, 18, -4), 11, new(120, 9.5f, -1), goal: new(120, 7, -9.5f)); w.Aim("Swing across", new(120, 7, -10), "rope"); yield return w.Done("rope"); w.Aim("Swing across", new(120, 7, -10)); yield return w.Near(new(120, 7, -10), 2.4f);
    }
    private static IEnumerable<Func<bool>> Down(World w) { w.Level.Toys.Rope("line", new(140, 10, -2), 20.5f, new(140, 9.3f, -1.6f)); w.Aim("Climb down", handle: "line"); yield return w.Done("line"); w.Aim("Look around", new(140, -11, -5)); yield return w.Near(new(140, -11, -5), 1.5f); }
    private static IEnumerable<Func<bool>> Storm(World w)
    {
        w.Level.Toys.Line("line", new(160, 1.1f, -1), new(162, 1, -8), new(158, 1.1f, -15), new(160, 1, -21)); w.Blow(new() { Wind = new(24, 4), Gusts = .5f, Snow = 1, Drift = 1, Mist = .9f, Cold = -34 }, 1); w.Aim("Follow the rope", new(160, 0, -21), null, new(160.4f, 0, -1), new(162.4f, 0, -8), new(158.4f, 0, -15)); yield return w.Near(new(160, 0, -21), 1.5f);
    }
    private static IEnumerable<Func<bool>> Wade(World w) { w.Aim("Wade across", new(180, 0, -21)); yield return w.Near(new(180, 0, -21), 1.5f); }

    private static readonly Vector3 Bench = new(200, 1.1f, -1.4f);
    private static IEnumerable<Func<bool>> Boring(World w) { w.Be(new Drill(new(200, .1f, -1.2f), 8)); yield return w.Walking(); }
    private static IEnumerable<Func<bool>> Chipping(World w) { w.Be(new Chip(Bench, new(0, 0, 1))); yield return w.Walking(); }
    private static IEnumerable<Func<bool>> Lamp(World w) { w.Be(new Steady(Bench, 10)); yield return w.Walking(); }
    private static IEnumerable<Func<bool>> Stacking(World w) { w.Be(new Stack(new(200, 0, -1.8f), new(0, 0, 1))); yield return w.Walking(); }
    private static IEnumerable<Func<bool>> Hauling(World w) { w.Be(new Hoist(new(200, 6, -7))); yield return w.Walking(); }
    private static IEnumerable<Func<bool>> Binding(World w) { w.Be(new Bandage(new(200, 1.2f, -.6f))); yield return w.Walking(); }
    private static IEnumerable<Func<bool>> Tuning(World w) { w.Be(new Tune(new(200, 1.3f, -.7f), .81f)); yield return w.Walking(); }
    private static IEnumerable<Func<bool>> Looking(World w) { w.Be(new Examine(new(200, 1, -.9f), (scene, at) => scene.Batches.Add(new(Cube, [new(Matrix4x4.CreateScale(.16f, .22f, .06f) * at, new(.2f, .4f, .34f, 1)), new(Matrix4x4.CreateScale(.05f, .05f, .01f) * Matrix4x4.CreateTranslation(0, 0, -.033f) * at, new(.9f, .8f, .3f, 1))]) { Id = "stone", FirstPerson = true }), new(0, 0, -1), size: .1f)); yield return w.Walking(); }
    private static readonly Mesh Cube = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, 0, .8f) };
}
