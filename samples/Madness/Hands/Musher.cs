using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>The hands of whoever drives the dogs: both on the bar with the weight of the body behind them, or one on the whip or on the knife, or under the sledge that lies on its side.</summary>
internal sealed class Musher
{
    /// <summary>Ticks from the start of a blow with the whip until it cracks, and until the knife is through the rope.</summary>
    public const int Crack = 15, Through = 23;
    private const int Blow = 44, Slice = 48;
    private static Mesh? _stock, _lash, _blade, _heft; private Tool _was, _now; private int _whip = 999, _cut = 999; private Vector3 _tip, _curl, _wasTip, _wasCurl;
    // A tool in the space of the eyes: where the hand is on it, where it points, and where its edge is.
    private record struct Tool(Vector3 At, Vector3 Along, Vector3 Edge);

    /// <summary>The middle of the bar in the frame of the sledge.</summary>
    public static readonly Vector3 Bar = new(0, 1.17f, 1.48f);

    /// <param name="pose">Where the sledge is.</param>
    /// <param name="whip">Ticks since a blow with the whip began.</param>
    /// <param name="cut">Ticks since the knife was drawn.</param>
    /// <param name="lift">How far the fallen sledge is up, from 0 to 1, or less than zero while it stands.</param>
    /// <param name="brakes">How hard the driver stands on the brake.</param>
    public void Tick(World world, Matrix4x4 pose, int whip, int cut, float lift, float brakes)
    {
        var limbs = world.Hero.Limbs; (_was, _wasTip, _wasCurl, _whip, _cut) = (_now, _tip, _curl, whip, cut); var ahead = Vector3.TransformNormal(-Vector3.UnitZ, pose); var side = Vector3.TransformNormal(Vector3.UnitX, pose); var up = Vector3.TransformNormal(Vector3.UnitY, pose);
        if (lift >= 0)
        {
            // Fingers under the wood, close together, and up with the knees. It trembles at the hardest part.
            float hard = MathF.Sin(MathF.PI * MathF.Min(1, lift)), shake = .006f * hard * SinCos(world.Tick * 1.7).Sin; foreach (int s in (ReadOnlySpan<int>)[-1, 1]) limbs.Grip(s < 0, new(s * .19f, -.46f + .16f * lift + shake, -.50f + .06f * lift), new(-s, 0, 0), new(0, -.35f, -1), "stick", 1.6f); return;
        }
        // The bar comes toward the chest when the runners bite, and goes away when they push off.
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
        {
            if (s > 0 && (whip < Blow || cut < Slice)) continue;
            limbs.GripWorld(world, s < 0, Vector3.Transform(Bar + new Vector3(s * .175f, 0, 0), pose), side * -s, up * (.85f - .25f * brakes) - ahead * (.35f + .35f * brakes), "bar", 2.2f);
        }
        if (whip < Blow)
        {
            // Back over the shoulder, a throw from the elbow, and a stop that sends the lash on.
            float back = Ease(whip / 8f), out_ = Ease((whip - 8) / 6f), home = Ease((whip - 26) / 16f); var at = Vector3.Lerp(Vector3.Lerp(new(.30f, -.62f, -.20f), new(.30f, -.04f, -.30f), back), new(.20f, -.10f, -.55f), out_); at = Vector3.Lerp(at, new(.24f, -.42f, -.34f), home);
            var along = Vector3.Normalize(Vector3.Lerp(Vector3.Lerp(new(.1f, .8f, -.5f), new(.35f, .75f, .75f), back), Vector3.Lerp(new(-.06f, .22f, -1), new(.05f, -.15f, -1), home), out_)); _now = new(at, along, Vector3.UnitY); limbs.Grip(false, at, along, new(.85f, .30f - .2f * out_, .25f), "stick", 4);
            // The lash comes after the hand: its middle a little, its end a lot.
            var tip = at + along * .52f; float late = Ease((whip - 10) / 6f), last = Ease((whip - 11) / 4f), falls = Ease((whip - 17) / 14f); _curl = tip + Vector3.Lerp(new(.35f, .25f, 1.0f), new(-.05f, .42f * (1 - falls) - .35f * falls, -1.25f + .4f * falls), late); _tip = tip + Vector3.Lerp(new(.2f, -.55f, 1.9f), new(-.15f, .10f - 1.1f * falls, -2.75f + 1.3f * falls), last);
            if (whip == 0) (_was, _wasTip, _wasCurl) = (_now, _tip, _curl);
        }
        else if (cut < Slice)
        {
            // Out of the belt, under the rope, and up through it with the arm.
            float reach = Ease(cut / 8f), saw = cut is > 8 and < Through ? SinCos((cut - 8) * 1.1).Sin : 0, rip = Ease((cut - Through + 2) / 5f), home = Ease((cut - 33) / 14f); var at = Vector3.Lerp(new(.28f, -.70f, -.18f), new(.10f, -.31f, -.62f), reach) + new Vector3(0, .02f * saw, .05f * saw); at = Vector3.Lerp(at, new(.20f, -.12f, -.46f), rip); at = Vector3.Lerp(at, new(.28f, -.62f, -.24f), home);
            var along = Vector3.Normalize(Vector3.Lerp(new(-.55f, -.12f, -.85f), new(-.75f, .45f, -.55f), rip)); _now = new(at, along, Vector3.Normalize(new Vector3(.1f, 1, .2f))); limbs.Grip(false, at, along, new(.80f, .45f, .2f), "stick", 3.4f); if (cut == 0) _was = _now;
        }
    }
    private static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    public void Draw(Scene scene, World world, in Sight sight)
    {
        world.Hero.Limbs.Draw(scene, world, sight); if (_whip >= Blow && _cut >= Slice) return;
        if (_stock == null)
        {
            // An ash stick bound with cord, a plaited lash, and a hunter's knife.
            var wood = new Shape(); wood.Tube([new(-.10f, 0, 0), new(.20f, 0, 0), new(.52f, .006f, 0)], t => .0145f - .006f * t, 12); for (int k = 0; k < 14; k++) { float x = -.07f + k * .012f; wood.Tone = new(.45f, .4f, .35f, 1); wood.Tube(new(x, 0, 0), new(x + .011f, 0, 0), .0165f, 12); } _stock = wood.Build(Looks.Spar);
            var one = new Shape(); one.Tube([Vector3.Zero, new(0, 0, -.5f), new(0, 0, -1)], _ => 1, 6, false); _lash = one.Build(Looks.Tar);
            var heft = new Shape(); heft.Tube([new(-.062f, 0, 0), new(-.05f, 0, 0), new(0, 0, 0), new(.048f, 0, 0), new(.055f, 0, 0)], t => .0135f + .0025f * MathF.Cos(t * 9), 12); _heft = heft.Build(Looks.Spar);
            var steel = new Shape { Tone = new(2.2f, 2.2f, 2.25f, 1) }; steel.Box(new(.058f, .002f, 0), new(.007f, .042f, .017f)); Blade(steel); _blade = steel.Build(Looks.Iron);
        }
        var tool = new Tool(Vector3.Lerp(_was.At, _now.At, sight.Blend), Vector3.Normalize(Vector3.Lerp(_was.Along, _now.Along, sight.Blend)), _now.Edge); var side = Vector3.Normalize(Vector3.Cross(tool.Along, tool.Edge)); var up = Vector3.Cross(side, tool.Along); var view = world.Hero.Feel.At(sight.Blend) * Matrix4x4.CreateWorld(sight.Eye, sight.Forward, Vector3.UnitY);
        var m = new Matrix4x4(tool.Along.X, tool.Along.Y, tool.Along.Z, 0, up.X, up.Y, up.Z, 0, side.X, side.Y, side.Z, 0, tool.At.X, tool.At.Y, tool.At.Z, 1) * view; void Put(Mesh mesh) => scene.Batches.Add(new(mesh, [new(m, Vector4.One)]) { FirstPerson = true, Id = "driver" });
        if (_whip >= Blow) { Put(_heft!); Put(_blade!); return; }
        Put(_stock); var from = tool.At + tool.Along * .52f; var mid = Vector3.Lerp(_wasCurl, _curl, sight.Blend); var end = Vector3.Lerp(_wasTip, _tip, sight.Blend); var parts = new List<Instance>(); var last = from; for (int k = 1; k <= 22; k++) { float t = k / 22f; var p = from * (1 - t) * (1 - t) + mid * (2 * t * (1 - t)) + end * (t * t); parts.Add(new(Between(last, p, .0085f * (1 - .7f * t)) * view, Vector4.One)); last = p; }
        scene.Batches.Add(new(_lash!, [.. parts]) { FirstPerson = true, Id = "driver" });
    }

    // Fourteen centimetres of steel: a flat back, a belly that rises to the point, and two bevels that meet in the edge.
    private static void Blade(Shape steel)
    {
        const int Parts = 12; for (int i = 0; i < Parts; i++) foreach (int s in (ReadOnlySpan<int>)[-1, 1])
        {
            var (a, b) = (Cut(i / (float)Parts, s), Cut((i + 1) / (float)Parts, s)); for (int k = 0; k < 2; k++) if (s > 0) steel.Quad(a[k], b[k], b[k + 1], a[k + 1]); else steel.Quad(a[k + 1], b[k + 1], b[k], a[k]); if (s > 0) steel.Quad(a[2] with { Z = -a[2].Z }, b[2] with { Z = -b[2].Z }, b[2], a[2]);
        }
        static Vector3[] Cut(float t, int s) { float x = .062f + .142f * t, belly = -.0125f + .021f * MathF.Pow(t, 4.5f), back = .0115f - .003f * MathF.Pow(t, 3), thick = .0019f * (1 - .8f * t); return [new(x, belly, 0), new(x, belly + (back - belly) * .45f, s * thick), new(x, back, s * thick)]; }
    }
    /// <summary>A pose for a piece of rope that is one metre long and one metre thick, between two places.</summary>
    public static Matrix4x4 Between(Vector3 a, Vector3 b, float r) { var d = a - b; float l = MathF.Max(.0001f, d.Length()); var z = d / l; var x = Vector3.Normalize(Vector3.Cross(MathF.Abs(z.Y) > .98f ? Vector3.UnitX : Vector3.UnitY, z)); var y = Vector3.Cross(z, x); return new(x.X * r, x.Y * r, x.Z * r, 0, y.X * r, y.Y * r, y.Z * r, 0, z.X * l, z.Y * l, z.Z * l, 0, a.X, a.Y, a.Z, 1); }
}
