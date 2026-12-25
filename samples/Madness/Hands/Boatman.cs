using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>The hands of whoever steers a whaleboat: on the loom of the long oar with the weight of the body behind them, or on the boat hook that thrusts and hauls.</summary>
internal sealed class Boatman
{
    private static Mesh? _pole, _hook; private float _out, _was, _thrust, _wasThrust; private Vector3 _at, _wasAt; private int _both;

    /// <param name="hooked">Ticks since a thrust with the hook began.</param>
    /// <param name="hauls">What the hook holds, in the world, or null.</param>
    public void Tick(World world, Whaleboat boat, int hooked, Vector3? hauls)
    {
        var limbs = world.Hero.Limbs; (_was, _wasThrust, _wasAt) = (_out, _thrust, _at); bool hook = hooked < 54 || hauls != null; _out += Math.Clamp((hook ? 1 : 0) - _out, -.07f, .12f);
        // Back, out with the whole body, and home again.
        _thrust = hauls != null ? .35f + .12f * MathF.Sin(world.Tick * .26f) : hooked < 54 ? hooked < 9 ? -.16f * hooked / 9 : hooked < 18 ? -.16f + .66f * (hooked - 9) / 9 : .50f * (1 - (hooked - 18) / 36f) : 0;
        var way = hauls is { } there ? Limbs.Local(world, there - world.Hero.Eye) : new Vector3(0, -.05f, -3); _at += (way - _at) * (hauls != null ? .2f : 1);
        if (_out > .35f) { var (near, far, along) = Pole(1); var back = Vector3.Normalize(new Vector3(.4f, 1, .1f)); limbs.Grip(false, near + along * .16f, along, back, "stick", 3); limbs.Grip(true, near + along * .50f, along, new(-.55f, .8f, .2f), "stick", 3); return; }
        // Arms alone do not move four metres of ash. The hands stay on it and the shoulders follow.
        var oar = BoatLook.Sweep(boat.Swung, boat.Pose(1)); var inward = Vector3.Normalize(Vector3.TransformNormal(-Vector3.UnitX, oar)); var up = Vector3.UnitY;
        // One hand steers and leaves the eyes free. It comes across the body, so that one sees it on the wood. The other one helps when the oar has to go over hard.
        _both = Math.Clamp(_both + (MathF.Abs(boat.Steer) > .55f ? 1 : -1), 0, 40); limbs.GripWorld(world, true, Vector3.Transform(new(-1.86f, 0, 0), oar), inward, up * .9f - Side(world) * .4f - world.Hero.Forward * .1f, "stick", 2);
        if (_both > 14) limbs.GripWorld(world, false, Vector3.Transform(new(-1.56f, 0, 0), oar), inward, up * .8f + Side(world) * .6f, "stick", 1.2f);
    }
    private static Vector3 Side(World world) => Vector3.Normalize(Vector3.Cross(world.Hero.Forward, Vector3.UnitY));

    // The pole in the space of the eyes: where its end is, where its iron is, and the way between them.
    private (Vector3 Near, Vector3 Far, Vector3 Along) Pole(float blend)
    {
        float thrust = _wasThrust + (_thrust - _wasThrust) * blend, up = _was + (_out - _was) * blend; var to = Vector3.Lerp(_wasAt, _at, blend); var near = new Vector3(.20f, -.36f - .5f * (1 - up), -.02f); var along = Vector3.Normalize(to + new Vector3(0, -.12f, 0) - near); near += along * thrust; return (near, near + along * 2.7f, along);
    }

    public void Draw(Scene scene, World world, in Sight sight)
    {
        world.Hero.Limbs.Draw(scene, world, sight); if (_out <= .02f) return;
        if (_pole == null)
        {
            var pole = new Shape(); pole.Tube([new(0, 0, 0), new(1.3f, 0, 0), new(2.55f, 0, 0)], t => .0175f - .003f * t, 14); _pole = pole.Build(Looks.Spar);
            var iron = new Shape(); iron.Tube([new(2.42f, 0, 0), new(2.60f, 0, 0), new(2.74f, 0, 0)], t => t < .5f ? .0195f : .0195f - .034f * (t - .5f), 12); iron.Tube([.. Enumerable.Range(0, 11).Select(i => { var (s, c) = MathF.SinCos(i / 10f * 3.4f); return new Vector3(2.60f - .005f + .045f * s, -.045f + .045f * c, 0); })], t => .0085f * (1 - .75f * t), 9); _hook = iron.Build(Looks.Iron);
        }
        var (near, _, along) = Pole(sight.Blend); var view = Matrix4x4.CreateWorld(sight.Eye, sight.Forward, Vector3.UnitY); var side = Vector3.Normalize(Vector3.Cross(along, Vector3.UnitY)); var up = Vector3.Cross(side, along);
        var m = new Matrix4x4(along.X, along.Y, along.Z, 0, up.X, up.Y, up.Z, 0, side.X, side.Y, side.Z, 0, near.X, near.Y, near.Z, 1) * world.Hero.Feel.At(sight.Blend) * view; scene.Batches.Add(new(_pole, [new(m, Vector4.One)]) { FirstPerson = true, Id = "boat-hook" }); scene.Batches.Add(new(_hook!, [new(m, Vector4.One)]) { FirstPerson = true, Id = "boat-hook" });
    }
}
