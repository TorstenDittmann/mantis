using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Coast;
using MantisProject.Homes;

namespace MantisProject.Blade;

/// <summary>What both hands do in the boat: they pull a rope in, one over the other, or throw out water with a wooden scoop. The sword waits meanwhile. Only the picture knows them.</summary>
internal static class Haul
{
    private const float Reach = .34f, Thick = .0135f; private const int Drops = 620;
    private static readonly Lazy<Mesh[]> Box = new(() => { var m = new Maker(); Boat.Scoop(m); return m.Done(casts: false); });
    private static readonly Mesh Water = Solid.Sphere(1, 14, 8).With(new PbrMaterial(new(.105f, .135f, .140f, 1), 0, .06f)), Drop = Solid.Sphere(1, 8, 6).With(new PbrMaterial(new(.30f, .345f, .365f, 1), 0, .10f));
    /// <summary>Made behind the loading bar, see <see cref="Ready"/>.</summary>
    public static void Make() { _ = Box.Value; Limbs.Around(default, -Vector3.UnitZ, Vector3.UnitY, Thick); Limbs.Around(default, -Vector3.UnitZ, Vector3.UnitY, .0125f); Limbs.Around(default, -Vector3.UnitZ, Vector3.UnitY, .006f); }
    public static IEnumerable<Mesh> Meshes => [.. Box.Value, Water, Drop, Skiff.Twine];

    private static float Ease(float a, float b, float t) => Easing.Smooth(Math.Clamp((t - a) / (b - a), 0, 1));
    private static Vector3 Flip(Vector3 v) => new(-v.X, v.Y, v.Z);

    /// <summary>True when both hands are busy, and then they are drawn.</summary>
    private static bool _cradled;
    public static bool Draw(Canvas canvas, ProjectGame w, Limbs limbs, Vector3 eye, in Matrix4x4 eyes)
    {
        var h = w.Hunter; float free = float.Lerp(h.HaulsBefore, h.Hauls, canvas.Blend); if (free <= 0) return false; free = Easing.Smooth(free);
        var n = Skiff.Of(w); if (!Matrix4x4.Invert(eyes, out var back)) return false; var low = new Vector3(0, -.42f * (1 - free), .06f * (1 - free));
        if (h.Cradles) _cradled = true; else if (n.Pulling > 0 || n.Bailing > 0) _cradled = false;
        if (_cradled) { if (!Yokai.WetWomanPicture.Cradle(canvas, w, limbs, eyes, low)) { limbs.Right = (new Vector3(.21f, -.36f, -.30f) + low, Limbs.Facing(new(-.6f, -.1f, -.8f), new(.3f, .9f, .1f)), Curls.Of("loose"), 1); limbs.Hand = limbs.Right; } }
        else if (Mine.Of(w).Aboard) Sculls(canvas, w, Mine.Of(w), limbs, back, low);
        else if (h.Scoops) Scoops(canvas, w, n, limbs, eyes, back, low); else Pulls(canvas, w, n, limbs, eyes, back, low);
        limbs.Bare = true; limbs.Twist = 0; limbs.Shoulders = h.Scoops ? new(0, -.27f, .08f) : new(0, -.36f, -.06f); limbs.Wide = h.Scoops ? 0 : .20f; limbs.Wring = 0; limbs.Off = 0; limbs.Over = limbs.Falls = 0; limbs.Inside = limbs.Sticks = false; limbs.Lies = Cave.Of(w).Lies; limbs.Draw(canvas.Scene, Strokes.Low, eyes); (limbs.Right, limbs.Hand, limbs.Bare, limbs.Wide, limbs.Lies) = (null, null, false, 0, false); return true;
    }

    /// <summary>The scoop where it lies when nobody holds it.</summary>
    internal static void Lies(Canvas canvas, Matrix4x4 at) { foreach (var part in Box.Value) canvas.Scene.Batches.Add(new(part, [new(at, Vector4.One)]) { Id = "scoop-lies" }); }

    private static void Add(Canvas canvas, Mesh mesh, Matrix4x4 at, string id) => canvas.Scene.Batches.Add(new(mesh, [new(at, Vector4.One)]) { FirstPerson = true, Layers = 1 | Limbs.Layer, Id = id });

    // ---------------------------------------------------------------- the oar

    /// <summary>Both hands on the handle of the long oar, the left one at its end. Whoever looks far away from the bow lets the farther one go.</summary>
    private static void Sculls(Canvas canvas, ProjectGame w, Mine boat, Limbs limbs, in Matrix4x4 back, Vector3 low)
    {
        Vector3 end = Vector3.Transform(boat.Grip(1.69f, canvas.Blend), back), mid = Vector3.Transform(boat.Grip(1.50f, canvas.Blend), back), line = Vector3.Normalize(end - mid); bool Near(Vector3 p) => p.Z < -.06f && p.Length() < .95f;
        if (boat.Net(w, canvas) is { } net)
        {
            // The net goes from the hands over the rail into the sea, and they take turns.
            Vector3 left = Vector3.Transform(net.Left, back), right = Vector3.Transform(net.Right, back), goes = Vector3.Normalize(Vector3.TransformNormal(net.Way, back));
            if (Near(left)) { var (at, turn, curl) = Limbs.Around(Flip(left + low), Flip(goes), Flip(Vector3.Normalize(new(-.45f, .85f, .25f))), .022f); limbs.Hand = (at, turn, curl, 1); } if (Near(right)) { var (at, turn, curl) = Limbs.Around(right + low, goes, Vector3.Normalize(new(.45f, .85f, .25f)), .022f); limbs.Right = (at, turn, curl, 1); }
            if (!Near(left)) limbs.Hand = Down(-1); if (!Near(right)) limbs.Right = Down(1); return;
        }
        if (boat.Fishes(w, canvas) is { } line_)
        {
            // The left hand has the handle of the spool, and the line runs over the fingers of the right one.
            Vector3 has = Vector3.Transform(line_.Line, back), axis = Vector3.Normalize(Vector3.TransformNormal(line_.Axis, back)), holds = Vector3.Transform(line_.Spool, back) - axis * .066f, goes = Vector3.Normalize(Vector3.TransformNormal(line_.Way, back));
            if (Near(has)) { var (at, turn, curl) = Limbs.Around(has + low, goes, Vector3.Normalize(new(.45f, .85f, .25f)), .006f); limbs.Right = (at, turn, curl, 1); } else limbs.Right = Down(1);
            if (Near(holds)) { var (at, turn, curl) = Limbs.Around(Flip(holds + low), Flip(axis), Flip(Vector3.Normalize(new(-.10f, .55f, .80f))), .0125f); limbs.Hand = (at, turn, curl, 1); } else limbs.Hand = Down(-1); return;
        }
        if (Near(end)) { var (at, turn, curl) = Limbs.Around(Flip(end + low), Flip(line), Flip(Vector3.Normalize(new(-.35f, .9f, .25f))), .024f); limbs.Hand = (at, turn, curl, 1); }
        if (Near(mid)) { var (at, turn, curl) = Limbs.Around(mid + low, line, Vector3.Normalize(new(.45f, .85f, .25f)), .025f); limbs.Right = (at, turn, curl, 1); }
        if (!Near(end)) limbs.Hand = Down(-1); if (!Near(mid)) limbs.Right = Down(1);
        static (Vector3, Quaternion, float[], float) Down(int side) => (new Vector3(.30f * side, -.75f, -.10f), Limbs.Facing(new(-.6f, -.1f, -.8f), new(.3f, .9f, .1f)), Curls.Of("loose"), 1);
    }

    // ---------------------------------------------------------------- the rope

    /// <summary>The far end of the rope that one pulls, and the end that is slack behind the hands.</summary>
    private static (Vector3 Far, Vector3 Slack) Ends(Skiff n, float blend) => n.Aboard ? (Skiff.Post, n.Bow(blend)) : (n.Bow(blend), Skiff.Post);
    private static void Pulls(Canvas canvas, ProjectGame w, Skiff n, Limbs limbs, in Matrix4x4 eyes, in Matrix4x4 back, Vector3 low)
    {
        var (end, slack) = Ends(n, canvas.Blend); float u = Math.Clamp(1 - (n.Pulling * Skiff.Pulls - canvas.Blend) / Skiff.Pulls, 0, 1); if (n.Pulling == 0) u = 1;
        // Before the breast the rope comes in, and it runs to where it is tied. Whoever looks elsewhere still pulls ahead.
        var chest = new Vector3(.02f, -.235f, -.345f) + low; var way = Vector3.Normalize(Vector3.Transform(end, back) - chest); if (way.Z > -.70f) way = Vector3.Normalize(way with { Z = 0, Y = Math.Clamp(way.Y, -.3f, .3f) } * .5f + new Vector3(0, 0, -.86f));
        // One hand draws while the other one lets go, reaches out over it, and takes hold.
        (float Along, float Off) Hand(float t)
        {
            t -= MathF.Floor(t); if (t < .5f) { float s = t * 2; return (Reach * (1 - (.55f * s + .45f * Easing.Smooth(s))), 0); }
            float r = (t - .5f) * 2; return (Reach * Easing.Smooth(r), MathF.Sin(MathF.PI * r));
        }
        void Take(bool left, (float Along, float Off) k)
        {
            var on = chest + way * k.Along; var outward = left ? new Vector3(-.50f, .85f, .10f) : new Vector3(.50f, .85f, .10f); outward = Vector3.Normalize(outward - way * Vector3.Dot(outward, way));
            on += outward * (.055f * k.Off) + new Vector3(0, .035f * k.Off, 0); var line = Vector3.Normalize(way + outward * (.35f * k.Off));
            var (at, turn, curl) = left ? Limbs.Around(Flip(on), Flip(line), Flip(outward), Thick) : Limbs.Around(on, line, outward, Thick);
            if (k.Off > 0) { var open = Curls.Of("loose"); var c = (float[])curl.Clone(); for (int i = 0; i < c.Length; i++) c[i] = float.Lerp(c[i], open[i], .75f * MathF.Min(1, k.Off * 1.6f)); curl = c; }
            if (left) limbs.Hand = (at, turn, curl, 1); else limbs.Right = (at, turn, curl, 1);
        }
        var right = Hand(u); var other = Hand(u + .5f); Take(false, right); Take(true, other);
        // How much has come in with this pull, so that the strands of the rope go with the hands.
        float gone = Reach - (right.Off == 0 ? right.Along : other.Along); var line = new List<Vector3>(); var start = Vector3.Transform(chest, eyes); var ahead = Vector3.Transform(chest + way * (Reach + .10f), eyes);
        // Behind the hands it falls in a bend to the boards and runs back to its other end.
        var down = Vector3.Transform(chest + new Vector3(.03f, -.16f, .10f), eyes); var foot = w.Hunter.Feet + (start - w.Hunter.Eyes) with { Y = 0 } * .8f + new Vector3(0, .02f, 0);
        for (int i = 0; i <= 6; i++) line.Add(Vector3.Lerp(foot, down, i / 6f) + new Vector3(0, 0, 0)); line.Add(Vector3.Lerp(down, start, .6f) - new Vector3(0, .02f, 0)); for (float s = 0; s <= Reach + .10f; s += .055f) line.Add(Vector3.Lerp(start, ahead, s / (Reach + .10f)));
        Twine(canvas, line, gone, true); float far = Vector3.Distance(ahead, end), sag = MathF.Min(.5f, far * .02f); var rest = new List<Vector3>(); int parts = Math.Clamp((int)(far * 3), 4, 40); for (int i = 0; i <= parts; i++) { float t = i / (float)parts; var p = Vector3.Lerp(ahead, end, t) - new Vector3(0, 4 * sag * t * (1 - t), 0); rest.Add(p with { Y = MathF.Max(p.Y, Isle.Sea - .05f) }); } Twine(canvas, rest, gone, false);
        rest.Clear(); for (int i = 0; i <= 10; i++) rest.Add(Vector3.Lerp(foot, slack, i / 10f) - new Vector3(0, .3f * MathF.Sin(MathF.PI * i / 10), 0) * (n.Aboard ? 0 : 1)); Twine(canvas, rest, 0, false);
    }
    private static void Twine(Canvas canvas, List<Vector3> line, float gone, bool near)
    {
        var all = new List<Instance>(); float turn = -gone / .055f * MathF.Tau / 3;
        for (int i = 0; i + 1 < line.Count; i++)
        {
            Vector3 p = line[i], z = line[i + 1] - p; if (z.LengthSquared() < 1e-8f) continue; var x = Vector3.Normalize(Vector3.Cross(MathF.Abs(z.Y) > .95f * z.Length() ? Vector3.UnitX : Vector3.UnitY, z)); var y = Vector3.Normalize(Vector3.Cross(z, x)); z *= 1.02f;
            all.Add(new(Matrix4x4.CreateRotationZ(turn) * new Matrix4x4(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, p.X, p.Y, p.Z, 1), Vector4.One));
        }
        if (all.Count > 0) canvas.Scene.Batches.Add(new(Skiff.Twine, [.. all]) { FirstPerson = near, Layers = near ? 1 | Limbs.Layer : 1, Id = near ? "haul-near" : "haul-rope" });
    }

    // ---------------------------------------------------------------- the scoop

    private static void Scoops(Canvas canvas, ProjectGame w, Skiff n, Limbs limbs, in Matrix4x4 eyes, in Matrix4x4 back, Vector3 low)
    {
        float u = Math.Clamp(1 - (n.Bailing * Skiff.Bails - canvas.Blend) / Skiff.Bails, 0, 1); if (n.Bailing == 0) u = 1;
        // Down into the water, up with a swing, over the rail in the middle, and back.
        float dips = Ease(.02f, .17f, u) * (1 - Ease(.24f, .42f, u)), swings = Ease(.30f, .50f, u), rests = Ease(.60f, .94f, u); swings *= 1 - rests; float full = Ease(.14f, .22f, u) * (1 - Ease(.49f, .56f, u));
        var side = Vector3.TransformNormal(n.Side, back); side = Vector3.Normalize(side with { Y = 0 } + new Vector3(0, 0, -.001f)); if (side.Z > .1f) side = Vector3.Normalize(side with { Z = -.1f });
        // Whoever stands along the boat throws to the side, and whoever looks over the rail throws ahead.
        var at = new Vector3(.05f, -.31f, -.43f) + low; at += dips * new Vector3(.02f, -.25f, -.10f) + swings * (side * new Vector3(.17f, 0, .16f) + new Vector3(0, .075f, 0));
        var mouth = Vector3.Normalize(Vector3.Lerp(new Vector3(-.35f, -.10f, -.95f), new(-.10f, -.80f, -.65f), dips)); mouth = Vector3.Normalize(Vector3.Lerp(mouth, side + new Vector3(0, -.12f, 0), swings)); var up = Vector3.Normalize(new Vector3(0, 1, 0) + mouth * (.55f * swings));
        up = Vector3.Normalize(up - mouth * Vector3.Dot(up, mouth)); var across = Vector3.Cross(mouth, up); var box = new Matrix4x4(mouth.X, mouth.Y, mouth.Z, 0, up.X, up.Y, up.Z, 0, across.X, across.Y, across.Z, 0, at.X, at.Y, at.Z, 1); var world = box * eyes;
        foreach (var part in Box.Value) Add(canvas, part, world, "scoop"); if (full > .02f) Add(canvas, Water, Matrix4x4.CreateScale(.135f, .012f + .014f * full, .086f) * Matrix4x4.CreateTranslation(-.02f, .012f + .040f * full, 0) * world, "scoop-water");
        // The right hand has the grip across the mouth, and the left one lies under the box and lifts.
        var grip = Vector3.Transform(new(-.02f, .105f, .012f), box); var along = -across; if (along.X > 0) along = -along; var (hand, turn, curl) = Limbs.Around(grip, along, Vector3.Normalize(up + mouth * .25f + new Vector3(.25f, 0, 0)), .0125f); limbs.Right = (hand, turn, curl, 1);
        var under = Vector3.Transform(new(-.10f, -.022f, across.X > 0 ? -.045f : .045f), box); limbs.Hand = (Flip(under), Limbs.Facing(Flip(Vector3.Normalize(new Vector3(.55f, -.05f, -.75f))), Flip(-up)), Curls.Of("flat"), 1);
        // The water keeps its form for a moment, then it tears.
        float since = (u - .5f) * Skiff.Bails / 60f; if (since is <= 0 or > .75f) return; var all = new List<Instance>(); var from = w.Hunter.Eyes + Vector3.TransformNormal(new Vector3(.05f, -.22f, -.43f) + side * new Vector3(.24f, 0, .28f), eyes); var out_ = Vector3.TransformNormal(side, eyes); var cross = Vector3.Cross(out_, Vector3.UnitY);
        for (int i = 0; i < Drops; i++)
        {
            float R(int k) => (SeededNoise.Hash(i, 811, k) & 0xffff) / 65535f; float t = since - .07f * R(1); if (t <= 0) continue; float large = R(2) * R(3);
            var go = out_ * (1.9f + 1.9f * R(4)) + new Vector3(0, .5f + 1.1f * R(5), 0) + cross * ((R(6) + R(9) - 1) * .8f); var p = from + cross * ((R(7) - .5f) * .15f) + go * t - new Vector3(0, 4.9f * t * t, 0); if (p.Y < Isle.Sea) continue; var now = go - new Vector3(0, 9.8f * t, 0); float fast = now.Length(), thin = (.0013f + .0042f * large * large) * (1 - .5f * t);
            all.Add(new(Matrix4x4.CreateScale(thin, thin * (1.6f + fast * 1.3f), thin) * Canvas.Upright(now / MathF.Max(fast, .01f)) * Matrix4x4.CreateTranslation(p), Vector4.One));
        }
        if (all.Count > 0) canvas.Scene.Batches.Add(new(Drop, [.. all]) { Id = "bailed", Passes = RenderPass.Color });
    }
}
