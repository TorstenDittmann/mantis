using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// The small lights on the mountain over Momiji. By night they go along its side in one line, more of them after each hunt that has ended.
/// When it gets light they go out one after the other, from the back to the front. Nobody ever says what they are.
/// </summary>
internal static class Lights
{
    private const float Apart = 8.5f;
    // The line lies where one sees it from the pillow of the room above the teahouse. The ridge looks at the same slope.
    private static readonly Lazy<Vector3[]> Way = new(() =>
    {
        var eye = Homes.Loft.Pillow + new Vector3(0, .25f, 0); var front = Unit(Flat(Homes.Loft.Window - eye)); var side = Right(front); var all = new List<Vector3>();
        for (int i = 0; i <= 44; i++)
        {
            float a = -.46f + i * .0209f, rise = .268f + .026f * MathF.Sin(a * 6 + .6f) - .04f * a; var on = Unit(front + Scale(side, a)); float t = 60; Vector3 p = default;
            for (; t < 700; t += 3) { p = eye + Scale(on, t); if (Ground.Height(p.X, p.Z) > eye.Y + rise * t) break; }
            if (t < 700 && (all.Count == 0 || Far(all[^1], p) < 60)) all.Add(Ground.On(p, 1.6f));
        }
        return [.. all];
    });

    internal static Vector3[] Points() => Way.Value;
    public static Vector3 Middle => Way.Value[Way.Value.Length / 2];
    public static int Many(ProjectGame w) { int n = 0; foreach (string id in (string[])["ape", "mill", "lantern", "otama"]) if (w.Fact("hunt." + id) is "killed" or "bound" or "settled") n++; return 7 + 5 * n; }

    public static void Draw(ProjectGame w, Canvas canvas)
    {
        float hour = w.Hour > 12 ? w.Hour - 24 : w.Hour; if (Eve.Out(w) || hour is < -5.1f or > 6.5f || Far(canvas.Eye, Isle.Of("momiji").At) > 900) return;
        var way = Way.Value; if (way.Length < 3) return; int many = Many(w); float length = 0; for (int i = 1; i < way.Length; i++) length += Vector3.Distance(way[i - 1], way[i]);
        // They have the whole night for the way.
        float head = length * (.38f + .80f * (hour + 5.1f) / 11.6f); if (After.Due(w)) head = length * .86f;
        var all = new List<Instance>();
        for (int i = 0; i < many; i++)
        {
            float late = many - 1 - i, on = Math.Clamp((hour + 5.0f - i * .05f) * 6, 0, 1) * Math.Clamp((5.72f + .62f * (1 - i / (float)many) - hour) * 26, 0, 1); if (on <= 0) continue;
            float s = head - i * Apart - 3.6f * MathF.Sin(i * 2.4f); if (s < 0 || s > length) continue; int k = 1; while (k < way.Length - 1 && s > Vector3.Distance(way[k - 1], way[k])) { s -= Vector3.Distance(way[k - 1], way[k]); k++; }
            var at = Vector3.Lerp(way[k - 1], way[k], Math.Clamp(s / Vector3.Distance(way[k - 1], way[k]), 0, 1)); float t = canvas.Time, step = MathF.Abs(MathF.Sin(t * 1.7f + i * 1.9f)); at.Y += .35f * step + 2.6f * (i * 7 % 4);
            // Far away a flame is smaller than a point of the picture. It is drawn as large as one still sees it, and the damp air takes only a part of it.
            var to = canvas.Eye - at; float far = to.Length(), wide = MathF.Max(.7f, far * (.0090f + .0048f * (i * 5 % 3))); var out_ = to / far; var side = Unit(Vector3.Cross(Vector3.UnitY, out_)); var up = Vector3.Cross(out_, side);
            all.Add(new(new Matrix4x4(side.X * wide, side.Y * wide, side.Z * wide, 0, up.X * wide, up.Y * wide, up.Z * wide, 0, out_.X, out_.Y, out_.Z, 0, at.X, at.Y, at.Z, 1), new(on * Math.Clamp(1.25f - far / 900, .3f, 1), i * .37f, 0, 1)));
        }
        if (all.Count > 0) canvas.Scene.Batches.Add(new(Flame, [.. all]));
    }
    /// <summary>The one that has left the line. It is seen from much further, and it does not go anywhere.</summary>
    public static void Stray(ProjectGame w, Canvas canvas)
    {
        if (!Parting.Strays(w)) return; float dark = Math.Clamp(MathF.Max((w.Hour - 14.6f) * .7f, (6 - w.Hour) * 2), 0, 1); if (dark <= 0) return;
        var at = Parting.Sign; float t = canvas.Time; at.Y += .5f * MathF.Sin(t * .9f); var to = canvas.Eye - at; float far = to.Length(), wide = MathF.Max(.7f, far * .026f); var out_ = to / far; var side = Unit(Vector3.Cross(Vector3.UnitY, out_)); var up = Vector3.Cross(out_, side);
        canvas.Scene.Batches.Add(new(Flame, [new(new Matrix4x4(side.X * wide, side.Y * wide, side.Z * wide, 0, up.X * wide, up.Y * wide, up.Z * wide, 0, out_.X, out_.Y, out_.Z, 0, at.X, at.Y, at.Z, 1), new(dark * Strength(canvas), .37f, 0, 1))]));
    }
    /// <summary>Those that have arrived, seen from the hall on the mountain: they stand on the rocks of the crater in a ring, a place for each of thirty, and those that are still on their way are missing.</summary>
    public static void Ring(ProjectGame w, Canvas canvas, Vector3 middle, float wide)
    {
        float hour = w.Hour > 12 ? w.Hour - 24 : w.Hour, on = Math.Clamp((hour + 4.2f) * 1.6f, 0, 1) * Math.Clamp((5.6f - hour) * 3, 0, 1); if (Eve.Out(w) || on <= 0 || Far(canvas.Eye, middle) > 170) return; int many = Many(w); var all = new List<Instance>(); float t = canvas.Time;
        for (int i = 0; i < many; i++)
        {
            var (s, c) = SinCos(i * 7 % 30 / 30.0 * Math.Tau); var at = Ground.On(middle + new Vector3(s * wide, 0, c * wide), 7.5f + .10f * MathF.Sin(t * .8f + i * 1.9f)); var to = canvas.Eye - at; float far = to.Length(), size = MathF.Max(.7f, far * .017f); var out_ = to / far; var side = Unit(Vector3.Cross(Vector3.UnitY, out_)); var up = Vector3.Cross(out_, side);
            all.Add(new(new Matrix4x4(side.X * size, side.Y * size, side.Z * size, 0, up.X * size, up.Y * size, up.Z * size, 0, out_.X, out_.Y, out_.Z, 0, at.X, at.Y, at.Z, 1), new(on * 1.6f, i * .37f, 0, 1)));
        }
        canvas.Scene.Batches.Add(new(Flame, [.. all]));
    }
    /// <summary>Eyes that are used to the dusk see a flame weaker than at night, so it burns brighter then.</summary>
    private static float Strength(Canvas canvas) { return Math.Clamp(26 * MathF.Pow(2, -(canvas.Scene.HdrExposure ?? 0)), .8f, 40); }
    private static Mesh Flame => field ??= new([.. ((Vector2[])[new(0, 0), new(1, 0), new(1, 1), new(0, 1)]).Select(q => new Vertex(new(q.X - .5f, q.Y - .5f, 0), Vector3.UnitZ, Vector4.One, q))], [0, 1, 2, 0, 2, 3])
        { Shading = Assets.Load(typeof(ProjectGame).Assembly).Surface("tale_ember").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Add, Fog = false }) };
}
