using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// Pieces of it that have crept up on the plane while it stood: around the legs of the skis, where they hold it to the snow, on the nose, and on the wings beside the cabin. Three
/// engines cannot tear it loose. The wheel can: with every throw from one side to the other the plane rocks from ski to ski, and one after the other lets go.
/// </summary>
internal sealed class Clings
{
    private sealed class Lump(Vector3 at, Vector3 way, float size, int hold, bool ski)
    {
        public readonly Vector3 At = at, Way = way; public readonly float Size = size; public readonly bool Ski = ski; public int Hold = hold, Gone = -1; public Vector3 Fell, Speed, Was; public float Tug, Tugs, Tugged;
    }
    // Seen from the middle of the plane's weight. The one on the left wing sits where the pilot sees it, and it comes nearer.
    private readonly Lump[] _all =
    [
        new(new(2.1f, -1.75f, -1.5f), new(.25f, 1, -.15f), .34f, 3, true), new(new(-2.1f, -1.70f, -1.7f), new(-.2f, 1, -.25f), .40f, 3, true), new(new(2.15f, -1.95f, -.5f), new(.1f, .3f, 1), .28f, 2, true), new(new(-2.15f, -1.95f, -.6f), new(-.1f, .25f, 1), .30f, 2, true),
        // This one has come over the nose and looks in through the glass. It is the last to let go.
        new(new(-.42f, .30f, -6.35f), new(-.1f, 1, .45f), .30f, 3, true),
        new(new(-2.6f, 1.42f, -2.75f), new(1, .25f, -.35f), .30f, 3, false), new(new(2.9f, 1.44f, -2.7f), new(-1, .25f, -.3f), .32f, 2, false),
    ];
    private int _tick; private readonly ShoggothFlesh _flesh = new() { Shape = new(.4f, .4f, 2, 0), Look = new(.55f, 1.2f) };

    /// <summary>How many still hold the skis to the snow, and how many sit on the wings.</summary>
    public int Skis => _all.Count(l => l.Ski && l.Gone < 0); public int Wings => _all.Count(l => !l.Ski && l.Gone < 0);
    /// <summary>How firmly they hold the plane, from 0 to 1.</summary>
    public float Holds => MathF.Min(1, _all.Where(l => l.Ski && l.Gone < 0).Sum(l => l.Hold) / 4f);

    /// <summary>The plane is thrown over to a side: the ski on the other side comes up, and what hangs on it has to hold the whole plane.</summary>
    /// <param name="side">-1 for a wheel that goes left, 1 right.</param>
    public void Rock(World world, Plane plane, int side)
    {
        // First what holds the ski that comes up, then the other one. In flight the wings are next.
        Lump? most = null; foreach (var l in _all) { if (l.Gone >= 0) continue; l.Tugs += 5; if (l.Ski != (Skis > 0)) continue; if (most == null || Rank(l) < Rank(most)) most = l; }
        int Rank(Lump l) => l.At.Z < -6 ? 2 : MathF.Sign(l.At.X) == side ? 1 : 0;
        if (most == null) return; most.Tugs += 7; if (--most.Hold > 0) { world.Say("tear", On(plane, most.At), Vector3.UnitY, .5f, "ramp"); return; }
        most.Gone = 0; most.Was = most.Fell = On(plane, most.At); most.Speed = plane.Velocity * .5f + Exact.Rotate((most.At.Z < -6 ? new Vector3(-2.2f, 3.6f, 1) : new Vector3(MathF.CopySign(3.2f, most.At.X), 2.4f, 1.5f)), plane.Turn); world.Say("cling", most.Fell, Vector3.UnitY, .8f, "ramp");
    }
    private static Vector3 On(Plane plane, Vector3 at) => plane.At + Exact.Rotate(at, plane.Turn);

    public void Tick(World world, Plane plane)
    {
        _tick++; plane.Held = Holds; foreach (var l in _all)
        {
            l.Tugged = l.Tug; l.Tugs += (-l.Tug * 190 - l.Tugs * 9) * World.Dt; l.Tug += l.Tugs * World.Dt; if (l.Gone < 0) continue;
            l.Gone++; l.Was = l.Fell; l.Speed.Y -= 9.8f * World.Dt; l.Fell += l.Speed * World.Dt; float snow = (world.Level.Ground is { } g ? plane.High(g, l.Fell.X, l.Fell.Z) : -9999) + l.Size * .5f; if (l.Fell.Y < snow) { l.Fell.Y = snow; l.Speed = new(l.Speed.X * .93f, 0, l.Speed.Z * .93f); }
        }
    }

    public void Draw(Scene scene, Matrix4x4 plane, Vector3 eye, in Sight sight)
    {
        float t = (_tick - 1 + sight.Blend) / 60; _flesh.Begin(); _flesh.Gaze = new(eye, 1); _flesh.Slip = plane.Translation; bool any = false;
        for (int i = 0; i < _all.Length; i++)
        {
            var l = _all[i]; if (l.Gone > 900) continue; any = true; float s = l.Size * (1 + .06f * MathF.Sin(t * 3.1f + i * 2)); Vector3 To(Vector3 v) => Vector3.Transform(v, plane); Vector3 Way(Vector3 v) => Vector3.TransformNormal(v, plane);
            if (l.Gone >= 0) { var lies = Vector3.Lerp(l.Was, l.Fell, sight.Blend); var over = new Vector3(MathF.Sin(i * 2.3f), .15f, MathF.Cos(i * 2.3f)); foreach (float e in (float[])[-1, 1]) _flesh.Limb(ShoggothFlesh.Arc(lies - over * e * s * .1f, over * e + Vector3.UnitY * .3f, lies + over * e * s * 1.1f, s * .72f, s * .4f, out _), true, .22f, i * 3 + t * .4f); continue; }
            // A thick middle that is pulled long when the plane rocks, and three arms around the leg, or over the front edge of the wing.
            var up = Vector3.Normalize(l.Way); var side = Vector3.Normalize(Vector3.Cross(up, l.Ski ? Vector3.UnitZ : Vector3.UnitY)); var third = Vector3.Cross(side, up); float stretch = 1 + float.Lerp(l.Tugged, l.Tug, sight.Blend) * .55f; float creeps = l.Ski ? 0 : .10f * MathF.Sin(t * .7f + i) + MathF.Min(.35f, t * .02f);
            var at = l.At + up * creeps; _flesh.Limb(ShoggothFlesh.Arc(To(at - up * s * .9f * stretch), Way(up + side * .7f), To(at + up * s * stretch), s * .72f, s * .52f, out _), true, .22f, i * 3 + t * .3f);
            for (int a = 0; a < 3; a++)
            {
                float turn = a * 2.1f + i + .35f * MathF.Sin(t * 1.3f + a * 2 + i); var off = side * MathF.Cos(turn) + third * MathF.Sin(turn); var ends = at + off * s * 1.25f - up * s * (.7f + .5f * a) * (l.Ski ? 1 : .4f); _flesh.Limb(ShoggothFlesh.Arc(To(at + up * s * .2f), Way(off + up * .5f), To(ends), s * .30f, s * .12f, out _), true, .14f, a + i * 5 + t * .5f);
            }
            var front = To(at + up * s * .3f); var look = Vector3.Normalize(eye - front); _flesh.Eye(front + look * s * .48f, look, s * .24f, .55f + .4f * MathF.Sin(t * .9f + i * 1.7f)); if (!l.Ski || l.At.Z < -6) sight.Lights.Add(LocalLight.Point(front + look * s, new Vector3(.27f, .7f, .24f) * .8f, 3) with { Specular = .5f });
        }
        if (any) _flesh.Draw(scene, "clings");
    }

    [ModuleInitializer]
    internal static void Shows() { Clings? all = null; Show.Add("clings", (scene, tick) => { all ??= new(); all._tick = (int)tick; var pose = Planes.Standing(default, 0); Planes.Draw(scene, pose, PlaneLook.Flown); all.Draw(scene, pose, new(-4, 2.5f, -8), new Sight(new(-4, 2.5f, -8), Vector3.UnitZ, tick, 1, [])); }, 6); }
}
