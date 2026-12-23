using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The air behind a blade that cuts: a thin sheet between the places the edge had in the last ticks, brightest at the tip and
/// gone a moment later. It shows where a blow goes when a picture alone could not. The knight's is pale, that of his foes red.
/// </summary>
internal sealed class Smear
{
    // How long the air shines, in ticks, and in how many pieces the arc of one tick is drawn.
    private const float Span = 4.2f; private const int Parts = 3, Keep = 6;
    private sealed class Past { public readonly (JointPose At, float Shine)[] Ticks = new (JointPose, float)[Keep]; public Edge Edge = null!; public int Seen; }
    private readonly Dictionary<Fighter, Past> _past = []; private readonly List<Instance> _sheets = []; private Mesh? _sheet;

    public void Reset() => _past.Clear();

    /// <summary>Remember where every blade is. Called after everybody moved.</summary>
    public void Tick(World world)
    {
        foreach (var fighter in world.Fighters)
        {
            var cut = fighter.Doing == Doing.Moving && fighter.Motion is { } move ? move.Cuts.FirstOrDefault(c => fighter.At >= c.From - 3 && fighter.At > move.Falls && fighter.At <= c.To + 2) : null; var edge = cut?.With ?? fighter.Kind.Weapon;
            float harm = cut?.Damage ?? (fighter is { Doing: Doing.Moving, Motion: { Trail.To: > 0 } last } && fighter.At >= last.Trail.From && fighter.At <= last.Trail.To ? 70 : 0); if (edge.Bone == Rig.Shield) (harm, edge) = (0, fighter.Kind.Weapon);
            if (!_past.TryGetValue(fighter, out var past)) { if (harm == 0) continue; _past[fighter] = past = new(); }
            if (past.Edge != edge) { past.Edge = edge; Array.Fill(past.Ticks, (fighter.JointBefore(edge.Bone), 0)); }
            for (int i = Keep - 1; i > 0; i--) past.Ticks[i] = past.Ticks[i - 1];
            // Only what is fast enough to blur.
            var now = fighter.Joint(edge.Bone); var tip = edge.To * fighter.Kind.Scale; float speed = Vector3.Distance(now.Position + Vector3.Transform(tip, now.Rotation), past.Ticks[1].At.Position + Vector3.Transform(tip, past.Ticks[1].At.Rotation)) * 60;
            past.Ticks[0] = (now, harm == 0 || speed > 90 ? 0 : Min(past.Ticks[1].Shine + .5f, Turn.Smooth(6, 20, speed) * Math.Clamp(.6f + harm / 90, .6f, 1.4f))); past.Seen = world.Tick;
        }
        if (_past.Count > 12) foreach (var gone in _past.Where(p => p.Value.Seen < world.Tick - 30).Select(p => p.Key).ToArray()) _past.Remove(gone);
    }

    public void Draw(Scene scene, World world, float blend)
    {
        _sheets.Clear();
        foreach (var fighter in world.Fighters)
        {
            if (!_past.TryGetValue(fighter, out var past) || !past.Ticks.Any(t => t.Shine > .01f)) continue;
            float scale = fighter.Kind.Scale, start = 1 - blend, hue = fighter == world.Hero ? 0 : 1; Vector3 root = Vector3.Lerp(past.Edge.From, past.Edge.To, .18f) * scale, tip = past.Edge.To * scale; var (at, shine) = Then(past, start); Vector3 a = At(root), b = At(tip);
            for (int i = 1; i <= Span * Parts; i++)
            {
                // Four corners make a sheet that may be twisted: at the vertex (u, w, uw) lies a + u (c - a) + w (b - a) + uw (a - b - c + d).
                (at, float then) = Then(past, start + (float)i / Parts); Vector3 c = At(root), d = At(tip), x = c - a, y = b - a, z = a - b - c + d;
                if (shine + then > .02f && (x.LengthSquared() > 1e-5f || (d - b).LengthSquared() > 1e-5f)) _sheets.Add(new(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, a.X, a.Y, a.Z, 1), new((i - 1) / (Span * Parts), shine, hue, then)));
                (a, b, shine) = (c, d, then);
            }
            Vector3 At(Vector3 local) => at.Position + Vector3.Transform(local, at.Rotation);
        }
        // One that nobody sees, so the loading screen finds the shader before the first blow.
        if (_sheets.Count == 0) _sheets.Add(new(Matrix4x4.CreateScale(.001f) * Matrix4x4.CreateTranslation(0, -400, 0), default));
        scene.Batches.Add(new(_sheet ??= Sheet(), [.. _sheets]) { Passes = RenderPass.Transparent, Id = "smears" });
    }

    private static (JointPose, float) Then(Past past, float ago) { int i = Math.Min((int)ago, Keep - 2); float share = Math.Clamp(ago - i, 0, 1); return (JointPose.Lerp(past.Ticks[i].At, past.Ticks[i + 1].At, share), float.Lerp(past.Ticks[i].Shine, past.Ticks[i + 1].Shine, share)); }

    private static Mesh Sheet()
    {
        const int Rows = 6; var corners = new List<Vertex>(); var faces = new List<uint>();
        for (int i = 0; i <= Rows; i++) for (int u = 0; u <= 1; u++) { float w = (float)i / Rows; corners.Add(new(new(u, w, u * w), Vector3.UnitY, Vector4.One, new(u, w))); if (i < Rows && u == 0) { uint k = (uint)i * 2; faces.AddRange([k, k + 1, k + 3, k, k + 3, k + 2]); } }
        return new([.. corners], [.. faces]) { Shading = Assets.Load(typeof(ProjectGame).Assembly).Surface("fight_smear").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Premultiplied, Cull = MaterialCull.None, Fog = false, Order = 1 }) };
    }
}
