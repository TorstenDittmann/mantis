using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Blade;
using MantisProject.Homes;
using MantisProject.Pass;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>
/// The spade of the nineteen in your own hands. It goes down into the heap, comes up heavy, and throws the earth into the grave. At the end it pats the mound with its back.
/// One stroke is as long as <see cref="Promise.Now.Wait"/> counts, and the earth leaves the blade at <see cref="Throws"/>.
/// </summary>
internal static class Spade
{
    public const int Stroke = 44, Bites = 9, Throws = 23, Pats = 130; private const float Fore = .86f, Aft = .36f, Thick = .018f;

    private static float Ease(float a, float b, float t) => Easing.Smooth(Math.Clamp((t - a) / (b - a), 0, 1));
    /// <summary>The upper hand, which way the shaft goes from it, how far down it the other hand is, and how far the blade is turned over. In the space of the eyes, with Z ahead.</summary>
    internal static (Vector3 Hand, Vector3 Way, float Left, float Over) Pose(float t, float pats)
    {
        static (Vector3 Hand, Vector3 To, float Left, float Over) Between((Vector3 Hand, Vector3 To, float Left, float Over) a, (Vector3 Hand, Vector3 To, float Left, float Over) b, float k) => (Mix(a.Hand, b.Hand, k), Mix(a.To, b.To, k), Mix(a.Left, b.Left, k), Mix(a.Over, b.Over, k));
        (Vector3 Hand, Vector3 To, float Left, float Over) rest = (new(.27f, -.30f, .24f), new(-.13f, -.33f, 1.12f), .44f, 0), bites = (new(.25f, -.24f, .46f), new(-.14f, -.62f, 1.22f), .42f, 0), lifts = (new(.27f, -.36f, .22f), new(-.10f, -.17f, 1.06f), .54f, 0), throws = (new(.17f, -.25f, .42f), new(.06f, .00f, 1.36f), .50f, .9f);
        var p = rest;
        if (t >= 0) { p = Between(p, bites, Ease(0, Bites, t)); p = Between(p, lifts, Ease(Bites + 1, Throws - 5, t)); p = Between(p, throws, Ease(Throws - 5, Throws + 3, t)); p = Between(p, rest, Ease(Throws + 5, Stroke, t)); }
        if (pats >= 0) { float k = pats % 42, down = Ease(14, 20, k) * (1 - Ease(24, 40, k)), up = Ease(0, 13, k) * (1 - Ease(14, 20, k)); if (pats > 84) (down, up) = (0, 0); p = p with { Hand = p.Hand + new Vector3(-.02f, .06f * up - .10f * down, .06f * down), To = p.To + new Vector3(0, .18f * up - .16f * down, .10f * down), Over = Ease(0, 12, pats) * 3.1f * (1 - Ease(96, 120, pats)) }; }
        return (p.Hand, Unit(p.To - p.Hand), p.Left, p.Over);
    }
    /// <summary>Where the earth leaves the blade, in the world.</summary>
    internal static Vector3 Blade_(ProjectGame w) { var (hand, way, _, _) = Pose(Throws, -1); return w.Hunter.World(hand + way * Fore); }

    private static readonly Lazy<Mesh[]> Made = new(() =>
    {
        // The same as the one in the heap: all of wood, and only its edge is iron. It looks along Z, and its face is up.
        var m = new Maker(); m.Log(Looks.Hinoki, new(0, 0, -Aft), new(0, 0, Fore - .26f), .0185f, Thick, new(.01f, 0, 0), new(.62f, .50f, .40f), .03f, 9); m.Timber(Looks.Hinoki, new(-.075f, 0, -Aft), new(.075f, 0, -Aft), .034f, .03f, Vector3.UnitY, new(.6f, .48f, .38f));
        m.Slab(Looks.Hinoki, new(0, -.004f, Fore - .20f), new(.19f, .030f, .32f), 0, new(.55f, .44f, .35f), 6); m.Box(Looks.Iron, new Vector3(.19f, .010f, .10f), new Vector3(0, -.004f, Fore + .01f)); return m.Done();
    });
    private static readonly Lazy<Mesh[]> Load = new(() => { var m = new Maker(); for (int i = 0; i < 11; i++) { var (s, c) = SinCos(i * 2.4f); float r = .021f * MathF.Sqrt(i) ; m.Stone(Roots.Dug, new Vector3(s * r * 1.05f, .030f - r * .35f, c * r * 1.5f), new(.062f - r * .4f, .040f, .066f - r * .3f), i * 1.3f, .35f, new(1.35f, 1.2f, 1.05f), 6); } return m.Done(); });
    public static IEnumerable<Action> Parts() { yield return () => _ = Made.Value; yield return () => _ = Load.Value; yield return () => Limbs.Around(default, -Vector3.UnitZ, Vector3.UnitY, Thick); }

    /// <summary>Both hands have the spade as long as she lies in the open grave, and no hand is left for a sword.</summary>
    internal static bool Hands(Canvas canvas, ProjectGame w, Limbs limbs, in Matrix4x4 eyes)
    {
        if (w.Running is not Promise || Promise.Of(w) is not { It.Mood: Care.Lies, Laid: > 50 } n) return false;
        float t = n.Wait > 0 ? Stroke - n.Wait + canvas.Blend : -1, comes = Ease(56, 96, n.Laid + canvas.Blend), time = canvas.Time; var (hand, way, left, over) = Pose(t, n.Patted > 0 ? n.Patted + canvas.Blend : -1);
        hand += new Vector3(.002f * MathF.Sin(time * 1.1f), .004f * MathF.Sin(time * 1.7f), 0) + new Vector3(.05f, -.55f, -.05f) * (1 - comes); if (t is > Bites and < Throws) hand += new Vector3(MathF.Sin(time * 53), MathF.Sin(time * 67), 0) * .0012f;
        static Vector3 Eye(Vector3 v) => new(v.X, v.Y, -v.Z); static Vector3 Flip(Vector3 v) => new(-v.X, v.Y, v.Z); var on = Eye(hand); var line = Eye(way); var side = Unit(Vector3.Cross(Vector3.UnitY, -line)); var up = Vector3.Cross(-line, side);
        var tool = Matrix4x4.CreateRotationZ(over) * new Matrix4x4(-side.X, -side.Y, -side.Z, 0, up.X, up.Y, up.Z, 0, line.X, line.Y, line.Z, 0, on.X, on.Y, on.Z, 1); void Put(Mesh part, in Matrix4x4 at, string id) => canvas.Scene.Batches.Add(new(part, [new(at, Vector4.One)]) { FirstPerson = true, Layers = 1 | Limbs.Layer, Id = id });
        foreach (var part in Made.Value) Put(part, tool * eyes, "great-spade"); if (t is > Bites and < Throws) foreach (var part in Load.Value) Put(part, Matrix4x4.CreateTranslation(0, .012f, Fore - .16f) * tool * eyes, "great-spade-load");
        var (at, turn, curl) = Limbs.Around(on, line, Unit(up * .75f + new Vector3(.65f, 0, 0)), Thick); limbs.Right = (at, turn, curl, 1); (at, turn, curl) = Limbs.Around(Flip(on + line * left), Flip(line), Flip(Unit(up * -.55f + new Vector3(-.80f, 0, 0))), Thick); limbs.Hand = (at, turn, curl, 1);
        limbs.Bare = true; limbs.Twist = 0; limbs.Shoulders = new(0, -.29f, .04f); limbs.Wide = .06f; limbs.Wring = limbs.Off = limbs.Over = limbs.Falls = 0; limbs.Inside = limbs.Sticks = false; limbs.Draw(canvas.Scene, Blade.Strokes.Low, eyes); (limbs.Right, limbs.Hand, limbs.Bare, limbs.Wide) = (null, null, false, 0); return true;
    }
}
