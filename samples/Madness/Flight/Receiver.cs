using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The wireless of the southern base, which one looks at for a whole scene: a wooden case with a black panel, a paper drum behind a window that turns with the
/// great knob, four meters, valves and coils on its roof, a battery, a morse key and headphones, all joined by wires. Its origin is on the table below its middle,
/// and it looks toward +Z.
/// </summary>
internal sealed class Receiver
{
    private const float Face = .088f, Half = .43f, High = .38f, DrumY = .268f, DrumZ = .036f, DrumR = .074f;
    /// <summary>The middle of the great knob.</summary>
    public static readonly Vector3 Knob = new(0, .12f, Face + .012f);
    private static readonly Vector3 Case = Maker.Tone(0x6a4226), Ebonite = Maker.Tone(0x24211f), Brass = Maker.Tone(0xb08c4a), Bone = Maker.Tone(0xd9cfae), Ink = Maker.Tone(0x1a1820), Red = Maker.Tone(0x9a2c1e), Steel = Maker.Tone(0x9a9a94), Copper = Maker.Tone(0x7d5238), Black = Maker.Tone(0x18181a), Cloth = Maker.Tone(0x6b5a2e);
    private static readonly (float X, float Y, string Name)[] Meters = [(-.315f, .275f, "FILAMENT"), (-.185f, .275f, "PLATE"), (.185f, .275f, "AERIAL"), (.315f, .275f, "SIGNAL")];
    private (Finish Finish, Mesh Mesh)[] _drum = [], _knob = [], _needle = [];

    private static Matrix4x4 At(float x, float y, float z) => Matrix4x4.CreateTranslation(x, y, z);
    private static readonly Matrix4x4 Out = Matrix4x4.CreateRotationX(MathF.PI / 2);
    private static void Letters(Maker m, string text, float size, Vector3 tone, Matrix4x4 at) => m.Add(Finish.Ink, Solid.Text(text, Stock.Core.Font("story_text"), size, .0006f, centered: true, curveSteps: 2), at, tone);
    private static void Wire(Maker m, Vector3 tone, float thick, params Vector3[] way) => m.Add(Finish.Rope, Solid.Tube(Curve.Through(way), thick, sides: 7), Matrix4x4.Identity, tone);

    /// <summary>What stands still, a part at a time.</summary>
    public IEnumerable<Maker> Parts()
    {
        var m = new Maker();
        // The case, and the panel around the window of the drum.
        m.Add(Finish.Timber, Solid.RoundedBox(new(Half * 2 + .05f, .028f, .34f), .006f, 3), At(0, .014f, -.07f), Case).Add(Finish.Timber, Solid.RoundedBox(new(Half * 2 + .04f, .022f, .32f), .006f, 3), At(0, High + .011f, -.07f), Case); foreach (float s in (ReadOnlySpan<float>)[-1, 1]) m.Add(Finish.Timber, Solid.RoundedBox(new(.022f, High - .02f, .30f), .004f, 2), At(s * (Half + .008f), High / 2 + .01f, -.07f), Case * .9f);
        const float W = .112f, Lo = DrumY - .046f, Hi = DrumY + .046f; void Panel(float x0, float x1, float y0, float y1) => m.Add(Finish.Enamel, Solid.Box(new(x1 - x0, y1 - y0, .008f)), At((x0 + x1) / 2, (y0 + y1) / 2, Face - .004f), Ebonite);
        Panel(-Half, -W, .028f, High); Panel(W, Half, .028f, High); Panel(-W, W, .028f, Lo); Panel(-W, W, Hi, High); foreach (float s in (ReadOnlySpan<float>)[-1, 1]) { m.Add(Finish.Brass, Solid.RoundedBox(new(W * 2 + .022f, .010f, .010f), .003f, 2), At(0, DrumY + s * .050f, Face + .003f), Brass); m.Add(Finish.Brass, Solid.RoundedBox(new(.010f, .108f, .010f), .003f, 2), At(s * (W + .006f), DrumY, Face + .003f), Brass); }
        foreach (float x in (ReadOnlySpan<float>)[-Half + .016f, -.12f, .12f, Half - .016f]) foreach (float y in (ReadOnlySpan<float>)[.046f, High - .018f]) m.Add(Finish.Brass, Solid.Sphere(.0055f, 14, 8), Matrix4x4.CreateScale(1, 1, .5f) * At(x, y, Face), Brass * .8f).Add(Finish.Ink, Solid.Box(new(.009f, .0012f, .0012f)), Matrix4x4.CreateRotationZ(x * 31 + y * 17) * At(x, y, Face + .0028f), Ink);
        yield return m; m = new();
        foreach (var (x, y, name) in Meters)
        {
            m.Add(Finish.Paper, Solid.Cylinder(.047f, .002f, 40), Out * At(x, y, Face + .003f), Bone).Add(Finish.Brass, Solid.Torus(.050f, .0055f, 48, 10), Out * At(x, y, Face + .005f), Brass); for (int i = 0; i <= 20; i++) { float a = 1.1f - i * .11f; bool tall = i % 5 == 0; m.Add(Finish.Ink, Solid.Box(new(.0011f, tall ? .010f : .006f, .0006f)), At(0, .038f - (tall ? .001f : 0), 0) * Matrix4x4.CreateRotationZ(a) * At(x, y - .006f, Face + .0043f), i > 15 ? Red : Ink); if (tall) Letters(m, (i * 5).ToString(), .0085f, Ink, At(0, .025f, 0) * Matrix4x4.CreateRotationZ(a) * At(x, y - .009f, Face + .0043f)); }
            Letters(m, name, .0078f, Ink, At(x, y - .030f, Face + .0043f)); m.Add(Finish.Glass, Solid.Sphere(.047f, 32, 10), Matrix4x4.CreateScale(1, 1, .16f) * At(x, y, Face + .006f), Vector3.One);
        }
        yield return m; m = new();
        // Small knobs with a white line, switches, and what somebody has scratched beside them.
        foreach (var (x, y, turn, name) in (ReadOnlySpan<(float, float, float, string)>)[(-.345f, .135f, .7f, "HEAT"), (-.250f, .135f, -.4f, "REACT"), (-.155f, .135f, 1.6f, "COIL"), (.155f, .135f, -1.1f, "AERIAL"), (.250f, .135f, .2f, "FINE"), (.345f, .135f, 2.1f, "GAIN")])
        {
            m.Add(Finish.Enamel, Solid.Turned([new(.001f, .027f), new(.012f, .026f), new(.0155f, .022f), new(.0165f, .006f), new(.025f, .004f), new(.026f, 0), new(.001f, 0)], 28), Out * At(x, y, Face), Black).Add(Finish.Paper, Solid.Box(new(.0018f, .020f, .001f)), At(0, .013f, 0) * Matrix4x4.CreateRotationZ(turn) * At(x, y, Face + .0062f), Bone); for (int i = 0; i < 9; i++) m.Add(Finish.Paper, Solid.Box(new(.0012f, .004f, .0006f)), At(0, .033f, 0) * Matrix4x4.CreateRotationZ(2.2f - i * .55f) * At(x, y, Face + .0004f), Bone * .8f); Letters(m, name, .009f, Bone * .85f, At(x, y - .046f, Face + .0004f));
        }
        for (int i = 0; i < 4; i++) { float x = (i < 2 ? -.30f : .24f) + i % 2 * .06f; bool on = i != 2; m.Add(Finish.Brass, Solid.Cylinder(.009f, .006f, 20), Out * At(x, .055f, Face + .002f), Brass).Add(Finish.Steel, Solid.Capsule(.0032f, .016f, 12, 5), At(0, .010f, 0) * Matrix4x4.CreateRotationX(on ? .9f : 2.2f) * At(x, .055f, Face + .003f), Steel); }
        m.Add(Finish.Brass, Solid.RoundedBox(new(.19f, .030f, .003f), .0014f, 2), At(0, .349f, Face + .001f), Brass); Letters(m, "MISKATONIC UNIVERSITY", .0105f, Ink, At(0, .354f, Face + .0027f)); Letters(m, "ANTARCTIC EXPEDITION  SET 2", .0068f, Ink, At(0, .341f, Face + .0027f));
        yield return m; m = new();
        // On its roof: four valves in their sockets, two coils on frames of wood, and a condenser.
        foreach (var (x, z, size) in (ReadOnlySpan<(float, float, float)>)[(-.31f, -.03f, 1.1f), (-.20f, -.06f, 1), (-.09f, -.03f, 1), (.02f, -.06f, .85f)])
        {
            var on = Matrix4x4.CreateScale(size) * At(x, High + .022f, z); m.Add(Finish.Enamel, Solid.Turned([new(.001f, .016f), new(.024f, .016f), new(.027f, .012f), new(.029f, 0), new(.001f, 0)], 28), on, Black).Add(Finish.Brass, Solid.Cylinder(.0185f, .03f, 28), At(0, .028f, 0) * on, Brass).Add(Finish.Glass, Solid.Turned([new(.001f, .142f), new(.004f, .140f), new(.007f, .130f), new(.020f, .120f), new(.029f, .098f), new(.029f, .070f), new(.020f, .046f), new(.018f, .040f), new(.001f, .040f)], 28), on, Vector3.One);
            m.Add(Finish.Steel, Solid.Cylinder(.0125f, .032f, 20), At(0, .088f, 0) * on, Steel * .55f).Add(Finish.Flame, Solid.Tube(Curve.Through([new(-.005f, .066f, .014f), new(-.004f, .108f, .014f), new(0, .114f, .013f), new(.004f, .108f, .014f), new(.005f, .066f, .014f)]), .0011f, sides: 5), on, Vector3.One * .3f); foreach (float s in (ReadOnlySpan<float>)[-1, 1]) m.Add(Finish.Steel, Solid.Cylinder(.0008f, .05f, 5), At(s * .010f, .062f, 0) * on, Steel);
        }
        yield return m; m = new();
        foreach (var (x, tilt) in (ReadOnlySpan<(float, float)>)[(.165f, .0f), (.245f, .42f)])
        {
            var on = Matrix4x4.CreateRotationY(MathF.PI / 2 + tilt) * At(x, High + .102f, -.06f); for (int i = 0; i < 7; i++) m.Add(Finish.Rope, Solid.Torus(.034f + i * .0056f, .0030f, 40, 6), Out * At(0, 0, (i % 2 - .5f) * .004f) * on, i % 2 == 0 ? Copper : Cloth); for (int i = 0; i < 3; i++) m.Add(Finish.Timber, Solid.RoundedBox(new(.010f, .155f, .008f), .002f, 1), Matrix4x4.CreateRotationZ(i * MathF.PI / 3) * on, Case * 1.2f); m.Add(Finish.Enamel, Solid.RoundedBox(new(.05f, .02f, .035f), .003f, 2), At(x, High + .031f, -.06f), Black);
        }
        for (int i = 0; i < 9; i++) m.Add(Finish.Steel, Solid.Cylinder(.034f, .0012f, 30), Matrix4x4.CreateRotationZ(MathF.PI / 2) * At(.325f + i * .008f, High + .058f + (i % 2) * .016f, -.05f), Steel); m.Add(Finish.Brass, Solid.Cylinder(.003f, .09f, 10), Matrix4x4.CreateRotationZ(MathF.PI / 2) * At(.357f, High + .062f, -.05f), Brass); foreach (float x in (ReadOnlySpan<float>)[.312f, .402f]) m.Add(Finish.Enamel, Solid.RoundedBox(new(.006f, .085f, .06f), .002f, 1), At(x, High + .064f, -.05f), Black);
        // Bare copper from one to the next, bent square by somebody with time, and the lead that comes in through the wall.
        const float R = High + .026f; Wire(m, Copper, .0014f, new(-.31f, R, -.08f), new(-.30f, R, -.12f), new(-.20f, R, -.125f), new(-.19f, R, -.10f)); Wire(m, Copper, .0014f, new(-.09f, R, -.07f), new(-.09f, R + .002f, -.13f), new(.10f, R + .002f, -.135f), new(.155f, R + .01f, -.09f)); Wire(m, Copper, .0014f, new(.02f, R, -.10f), new(.05f, R + .03f, -.11f), new(.13f, R + .035f, -.09f), new(.16f, High + .08f, -.075f)); Wire(m, Red * .8f, .0022f, new(.25f, High + .045f, -.06f), new(.28f, High + .035f, -.02f), new(.31f, High + .05f, -.03f));
        Wire(m, Black * 1.4f, .0034f, new(.36f, High + .07f, -.09f), new(.39f, High + .12f, -.20f), new(.42f, High + .30f, -.36f), new(.36f, High + .62f, -.415f), new(.34f, High + .66f, -.43f)); m.Add(Finish.Enamel, Solid.Turned([new(.001f, .05f), new(.010f, .048f), new(.014f, .040f), new(.010f, .034f), new(.020f, .026f), new(.012f, .018f), new(.024f, .008f), new(.024f, 0), new(.001f, 0)], 24), Out * At(.34f, High + .66f, -.445f), Bone);
        yield return m; m = new();
        // The battery in its box, two leads to it, and the morse key with its knob worn bright.
        m.Add(Finish.Timber, Solid.RoundedBox(new(.17f, .15f, .15f), .005f, 2), At(.62f, .075f, -.16f), Case * .8f).Add(Finish.Enamel, Solid.RoundedBox(new(.15f, .008f, .13f), .003f, 2), At(.62f, .152f, -.16f), Black); foreach (var (x, tone) in (ReadOnlySpan<(float, Vector3)>)[(.575f, Red), (.665f, Black * 1.5f)]) { m.Add(Finish.Brass, Solid.Cylinder(.006f, .026f, 14), At(x, .168f, -.13f), Brass).Add(Finish.Brass, Solid.Cylinder(.010f, .006f, 6), At(x, .166f, -.13f), Brass); Wire(m, tone, .0027f, new(x, .172f, -.13f), new(x - .03f, .20f, -.10f), new(.50f, .13f, -.10f + (x - .6f) * .4f), new(.46f, .06f, -.09f), new(.44f, .05f, -.10f)); }
        m.Add(Finish.Timber, Solid.RoundedBox(new(.085f, .018f, .155f), .005f, 3), At(.56f, .009f, .16f), Case * .75f).Add(Finish.Brass, Solid.RoundedBox(new(.012f, .008f, .125f), .003f, 2), Matrix4x4.CreateRotationX(.05f) * At(.56f, .042f, .15f), Brass).Add(Finish.Brass, Solid.RoundedBox(new(.05f, .030f, .012f), .002f, 2), At(.56f, .032f, .125f), Brass * .9f).Add(Finish.Steel, Solid.Cylinder(.0022f, .062f, 10), Matrix4x4.CreateRotationZ(MathF.PI / 2) * At(.56f, .042f, .125f), Steel);
        m.Add(Finish.Enamel, Solid.Turned([new(.001f, .020f), new(.013f, .019f), new(.0165f, .014f), new(.013f, .008f), new(.0055f, .006f), new(.005f, 0), new(.001f, 0)], 28), At(.56f, .043f, .205f), Black); foreach (var (x, z) in (ReadOnlySpan<(float, float)>)[(.56f, .19f), (.56f, .095f), (.532f, .215f), (.588f, .215f)]) m.Add(Finish.Brass, Solid.Cylinder(.0045f, .018f, 12), At(x, .026f, z), Brass); Wire(m, Cloth, .0022f, new(.532f, .034f, .215f), new(.50f, .02f, .235f), new(.47f, .004f, .19f), new(.455f, .004f, .10f), new(.44f, .03f, .05f)); Wire(m, Cloth * .8f, .0022f, new(.588f, .034f, .215f), new(.55f, .005f, .26f), new(.48f, .003f, .22f), new(.45f, .003f, .08f), new(.44f, .04f, .02f));
        yield return m; m = new();
        // The headphones where he has put them down, and their cord in loops.
        foreach (float s in (ReadOnlySpan<float>)[-1, 1]) { var on = Matrix4x4.CreateRotationZ(s * .10f) * At(-.60f + s * .055f, .002f, .13f); m.Add(Finish.Enamel, Solid.Turned([new(.001f, .024f), new(.026f, .024f), new(.034f, .016f), new(.036f, .004f), new(.033f, 0), new(.001f, 0)], 32), on, Black).Add(Finish.Steel, Solid.Cylinder(.024f, .003f, 28), At(0, .025f, 0) * on, Steel).Add(Finish.Brass, Solid.Sphere(.004f, 10, 6), At(0, .028f, 0) * on, Brass); }
        foreach (float d in (ReadOnlySpan<float>)[0, .012f]) { var band = new Vector3[15]; for (int i = 0; i < 15; i++) { float a = i / 14f * MathF.PI; band[i] = new(-.60f - MathF.Cos(a) * .066f, .018f + d + .016f * MathF.Sin(a), .13f - MathF.Sin(a) * .135f); } m.Add(d == 0 ? Finish.Leather : Finish.Steel, Solid.Tube(Curve.Through(band), d == 0 ? .0055f : .0022f, sides: 8), Matrix4x4.Identity, d == 0 ? Case * .7f : Steel); }
        var cord = new List<Vector3>(); for (int i = 0; i < 26; i++) { float t = i / 25f, a = t * 15; cord.Add(new(-.655f + .22f * t + .030f * MathF.Sin(a) * (1 - t), .0035f + .002f * MathF.Sin(a * .5f), .165f + .035f * MathF.Cos(a) * (1 - t) - .13f * t * t)); } cord.Add(new(-.40f, .02f, .10f)); cord.Add(new(-.385f, .055f, Face + .018f)); Wire(m, Cloth * .7f, .0021f, [.. cord]); m.Add(Finish.Brass, Solid.Cylinder(.005f, .022f, 14), Out * At(-.385f, .055f, Face + .010f), Brass);
        yield return m;
    }

    /// <summary>Build what moves: the drum with its scale, the great knob and a needle.</summary>
    public void Make()
    {
        if (_drum.Length > 0) return; var lies = Matrix4x4.CreateRotationZ(MathF.PI / 2); var d = new Maker(); d.Add(Finish.Paper, Solid.Cylinder(DrumR, .212f, 72), lies, Bone);
        // Three bands, as the sets of that time had them. A place on it stands at the hair when the drum has turned to it.
        for (int i = 0; i <= 100; i++) { var on = At(0, 0, DrumR + .0003f) * Matrix4x4.CreateRotationX(-(i / 100f - .5f) * Turns); bool ten = i % 10 == 0, five = i % 5 == 0; foreach (float x in (ReadOnlySpan<float>)[-.062f, .062f]) d.Add(Finish.Ink, Solid.Box(new(ten ? .034f : five ? .024f : .014f, .0009f, .0005f)), At(x, 0, 0) * on, Ink); if (ten) { Letters(d, (200 + i * 6).ToString(), .013f, Ink, At(0, -.004f, 0) * on); d.Add(Finish.Ink, Solid.Box(new(.012f, .0009f, .0005f)), At(.094f, 0, 0) * on, Red); } }
        var k = new Maker(); k.Add(Finish.Enamel, Solid.Turned([new(.001f, .034f), new(.030f, .033f), new(.036f, .029f), new(.037f, .010f), new(.047f, .007f), new(.049f, 0), new(.001f, 0)], 48), Out, Black).Add(Finish.Brass, Solid.Cylinder(.012f, .004f, 24), Out * At(0, 0, .034f), Brass).Add(Finish.Paper, Solid.Box(new(.0022f, .028f, .0012f)), At(0, .024f, .0345f), Bone); for (int i = 0; i < 30; i++) k.Add(Finish.Enamel, Solid.Capsule(.0022f, .017f, 8, 4), Out * At(0, .0365f, .019f) * Matrix4x4.CreateRotationZ(i * MathF.Tau / 30), Black);
        var n = new Maker(); n.Add(Finish.Ink, Solid.Box(new(.0013f, .042f, .0008f)), At(0, .017f, 0), Ink).Add(Finish.Brass, Solid.Cylinder(.004f, .003f, 14), Out, Brass); (_drum, _knob, _needle) = (d.Done(false, inside: true), k.Done(false, inside: true), n.Done(false, inside: true));
    }
    private const float Turns = 4.4f;

    /// <param name="at">Where its origin is.</param>
    /// <param name="dial">Where the drum stands, from 0 to 1.</param>
    /// <param name="signal">How clear a voice comes through, from 0 to 1.</param>
    public void Draw(Scene scene, Vector3 at, float dial, float signal, float seconds)
    {
        Make(); void Put((Finish, Mesh)[] parts, Matrix4x4[] places) { var many = places.Select(p => new Instance(p * Matrix4x4.CreateTranslation(at), Vector4.One)).ToArray(); foreach (var (_, mesh) in parts) scene.Batches.Add(new(mesh, many) { Id = "receiver" }); }
        Put(_drum, [Matrix4x4.CreateRotationX((dial - .5f) * Turns) * At(0, DrumY, DrumZ)]); Put(_knob, [Matrix4x4.CreateRotationZ((.5f - dial) * 5.4f) * At(0, Knob.Y, Face)]);
        float shiver = .02f * MathF.Sin(seconds * 31) + .03f * MathF.Sin(seconds * 13); Matrix4x4 Needle(int i, float much) => Matrix4x4.CreateRotationZ(1.1f - 2.2f * Math.Clamp(much, 0, 1)) * At(Meters[i].X, Meters[i].Y - .006f, Face + .0062f); Put(_needle, [Needle(0, .62f), Needle(1, .48f + .3f * shiver), Needle(2, .30f + .5f * shiver + .1f * signal), Needle(3, .06f + .8f * signal + shiver * (.4f + signal))]);
    }
}
