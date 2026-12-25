using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// A bottle filled with petrol: thin glass that one can see through, the petrol up to its shoulder, half of an old label, and a strip of cloth that sits in the neck
/// and hangs over the lip. The hand holds it at the origin, and its neck is above along Y.
/// </summary>
internal static class Flask
{
    private const float Low = -.105f, Wide = .0365f, Mouth = .168f, Full = .072f;
    private static Mesh? _glass, _empty, _rag, _label;
    private static ShaderMaterial Of(string name) => Stock.Core.Surface(name).CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f), new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.None });

    /// <summary>The fist takes it around the belly, so that the neck and the cloth stand free.</summary>
    public static readonly Vector3 InHand = new(0, .012f, 0);
    /// <summary>The middle of the strip, from inside the neck at 0 to its end at 1.</summary>
    private static Vector3 Cloth(float t)
    {
        if (t < .4f) return new(.002f * MathF.Sin(t * 20), float.Lerp(.085f, Mouth + .004f, t / .4f), .002f * MathF.Sin(t * 13)); float s = (t - .4f) / .6f;
        return new(-.062f * s * (.55f + .45f * s), Mouth + .004f + .052f * s - .070f * s * s, .012f * MathF.Sin(s * 3.4f));
    }
    /// <summary>Where the cloth burns.</summary>
    public static Vector3 Tip => Cloth(.90f);
    /// <summary>Where the fire has eaten its way to.</summary>
    public static Vector3 Root => Cloth(.68f);

    public static void Draw(Scene scene, Matrix4x4 at, float lit, float frost = 0, bool near = false)
    {
        _glass ??= Glass(Full); _rag ??= Rag(); _label ??= Label(); var passes = near ? RenderPass.Color : RenderPass.Color | RenderPass.Shadow; Instance[] one = [new(at, new(frost, lit, 0, 1))];
        foreach (var mesh in (ReadOnlySpan<Mesh>)[_rag, _label]) scene.Batches.Add(new(mesh, one) { Id = "arms-flask", FirstPerson = near, Passes = passes });
        scene.Batches.Add(new(_glass, [new(at, Vector4.One)]) { Id = "arms-flask-glass", FirstPerson = near, Passes = RenderPass.Transparent });
    }

    /// <summary>An empty one that stands on its bottom at a place.</summary>
    public static void Empty(Scene scene, Vector3 at, float turn, float frost)
    {
        _empty ??= Glass(Low + .010f); _label ??= Label(); var stands = Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at - new Vector3(0, Low, 0)); scene.Batches.Add(new(_label, [new(stands, new(frost, 0, 0, 1))]) { Id = "arms-flask" }); scene.Batches.Add(new(_empty, [new(stands, Vector4.One)]) { Id = "arms-flask-glass", Passes = RenderPass.Transparent });
    }

    /// <summary>The light of the burning cloth: soft and yellow, and it flutters.</summary>
    public static void Glow(in Sight sight, Vector3 at, float strong, float far = 9)
    {
        float s = sight.Seconds, beat = .84f + .09f * MathF.Sin(s * 14) + .08f * MathF.Sin(s * 23.7f) * MathF.Sin(s * 5.1f) + .05f * MathF.Sin(s * 41); sight.Lights.Add(LocalLight.Point(at, new Vector3(1, .50f, .17f) * (strong * beat), far));
    }
    /// <summary>Where a bottle is that flies: it turns over, neck behind.</summary>
    public static Matrix4x4 Thrown(Missile it, float blend)
    {
        float age = it.Age - 1 + blend, way = MathF.Atan2(it.Speed.X, -it.Speed.Z); return Matrix4x4.CreateRotationX(.6f - age * .15f) * Matrix4x4.CreateRotationZ(.25f) * Matrix4x4.CreateRotationY(-way) * Matrix4x4.CreateTranslation(Vector3.Lerp(it.Before, it.At, blend));
    }

    private static float Belly(float y)
    {
        // Straight sides, a round shoulder, and a neck that gets a little narrower toward the lip.
        if (y < .050f) return Wide; if (y < .100f) { float t = (y - .050f) / .050f; return float.Lerp(Wide, .0150f, t * t * (3 - 2 * t)); } return float.Lerp(.0150f, .0128f, (y - .100f) / (Mouth - .100f));
    }
    private static Mesh Glass(float full)
    {
        const int Around = 56; var rows = new List<(float R, float Y)> { (.0004f, Low + .012f), (.012f, Low + .010f), (.024f, Low + .003f), (.031f, Low), (.0350f, Low + .0018f), (Wide, Low + .006f) };
        for (int i = 1; i <= 40; i++) { float y = float.Lerp(Low + .006f, Mouth - .014f, i / 40f); rows.Add((Belly(y), y)); } rows.AddRange([(.0158f, Mouth - .013f), (.0166f, Mouth - .010f), (.0166f, Mouth - .003f), (.0155f, Mouth), (.0120f, Mouth), (.0108f, Mouth - .003f), (.0104f, Mouth - .020f)]);
        var v = new List<Vertex>(); var o = new List<uint>();
        for (int r = 0; r < rows.Count; r++) for (int k = 0; k <= Around; k++)
        {
            var (radius, y) = rows[r]; var (below, above) = (rows[Math.Max(0, r - 1)], rows[Math.Min(rows.Count - 1, r + 1)]); float a = k * MathF.Tau / Around; var side = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); var n = Vector3.Normalize(side * (above.Y - below.Y) + Vector3.UnitY * -(above.R - below.R));
            // Old glass is not quite round, and the seam of the mould runs up two sides.
            float seam = MathF.Exp(-MathF.Pow(MathF.Sin(a) * 26, 2)) * .0004f, wave = .0004f * MathF.Sin(a * 3 + y * 55) * MathF.Sin(y * 80); n = Vector3.Normalize(n + side * 0 + new Vector3(-side.Z, 0, side.X) * .05f * MathF.Sin(a * 4 + y * 60) + Vector3.UnitY * .05f * MathF.Sin(y * 90 + a * 2));
            // Petrol up to the shoulder, dark where it meets the glass, and the thick bottom takes the most light away.
            float edge = MathF.Exp(-MathF.Pow((y - full) / .0022f, 2)), thick = Hold.Smooth(Low + .016f, Low, y); var tint = y < full ? new Vector3(.88f, .50f, .15f) : new Vector3(.74f, .86f, .77f); tint = tint * (1 - .55f * edge) * (1 - .55f * thick);
            v.Add(new(side * (radius + (radius > .013f ? seam + wave : 0)) + Vector3.UnitY * y, n, new(tint, 1), new(k / (float)Around, y)));
        }
        for (int r = 0; r + 1 < rows.Count; r++) for (int k = 0; k < Around; k++) { uint a = (uint)(r * (Around + 1) + k), b = a + Around + 1; o.AddRange([a, b, b + 1, a, b + 1, a + 1]); }
        return new([.. v], [.. o]) { Material = new PbrMaterial(Vector4.One, 0, .06f), Maps = new SurfaceMaps { Transmission = .93f, Ior = 1.45f, Thickness = .03f }, Uv1 = [.. v.Select(p => p.UV)] };
    }
    private static Mesh Rag()
    {
        // Folded together in the neck, and spread behind the lip. The end is torn.
        const int Rows = 64, Over = 24; var v = new List<Vertex>(); var o = new List<uint>();
        Vector3 At(int r, int k)
        {
            float t = r / (float)Rows, u = k / (float)Over * 2 - 1, open = Hold.Smooth(.38f, .72f, t), half = float.Lerp(.0085f, .027f, open); var along = Vector3.Normalize(Cloth(t + .01f) - Cloth(t - .01f)); var side = Vector3.UnitZ; var face = Vector3.Cross(side, along); float torn = t > .8f ? (t - .8f) * (.045f * MathF.Sin(k * .9f + 1.3f * MathF.Sin(k * .37f)) + .012f * MathF.Sin(k * 2.7f)) : 0;
            float fold = MathF.Sin(u * float.Lerp(7.5f, 4.2f, open) + t * 3) * float.Lerp(.0052f, .0058f, open) + MathF.Sin(u * 3.1f - t * 9) * .0040f * open - open * u * u * .012f; return Cloth(t) + side * (u * half * (1 - .10f * open * MathF.Sin(t * 31))) + face * fold + along * torn;
        }
        for (int r = 0; r <= Rows; r++) for (int k = 0; k <= Over; k++)
        {
            var n = Vector3.Normalize(Vector3.Cross(At(Math.Min(Rows, r + 1), k) - At(Math.Max(0, r - 1), k), At(r, Math.Min(Over, k + 1)) - At(r, Math.Max(0, k - 1)))); float t = r / (float)Rows; v.Add(new(At(r, k), n, new(t, .55f + .45f * Hold.Smooth(.36f, .5f, t), 0, 1), new(k / (float)Over * .054f, t * .155f)));
        }
        for (uint r = 0; r < Rows; r++) for (uint k = 0; k < Over; k++) { uint a = r * (Over + 1) + k, b = a + Over + 1; o.AddRange([a, b, b + 1, a, b + 1, a + 1]); } return new([.. v], [.. o]) { Shading = Of("arms_rag") };
    }
    private static Mesh Label()
    {
        const int Up = 24, Around = 40; var v = new List<Vertex>(); var o = new List<uint>();
        for (int r = 0; r <= Up; r++) for (int k = 0; k <= Around; k++)
        {
            float u = k / (float)Around, w = r / (float)Up, a = 1.2f + u * 2.5f, rough = .006f * MathF.Sin(u * 37) + .010f * MathF.Sin(u * 11 + 1) + .004f * MathF.Sin(u * 83), top = MathF.Min(.034f, .012f + .05f * u + rough), y = float.Lerp(-.078f, top, w); var side = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); v.Add(new(side * (Wide + .0009f) + Vector3.UnitY * y, side, new(1 - (top - y) * 40, 1, 1, 1), new(a * Wide, y)));
        }
        for (uint r = 0; r < Up; r++) for (uint k = 0; k < Around; k++) { uint a = r * (Around + 1) + k, b = a + Around + 1; o.AddRange([a, b, b + 1, a, b + 1, a + 1]); } return new([.. v], [.. o]) { Shading = Of("arms_label") };
    }

    /// <summary>All of it once, for the shaders.</summary>
    public static void Every(Scene scene, Matrix4x4 at) => Draw(scene, at, 0);

    [ModuleInitializer]
    internal static void Turntable() => Show.Add("flask", (scene, tick) => { Draw(scene, Matrix4x4.CreateRotationY(.4f) * Matrix4x4.CreateTranslation(-.07f, -Low, 0), 0); Draw(scene, Matrix4x4.CreateRotationY(-1.4f) * Matrix4x4.CreateTranslation(.07f, -Low, -.03f), 1); Empty(scene, new(.19f, 0, -.06f), 1.1f, .4f); }, .42f);
}

/// <summary>Empty bottles that stand somewhere until a hand takes them, each with the name of the handle that fills it.</summary>
internal sealed class Bottles(params (string Name, Vector3 At)[] all) : Place
{
    public override void Lay(World world, Level level) { }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        for (int i = 0; i < all.Length; i++) if (world.Level.Handle(all[i].Name) is not { Used: true } && Vector3.DistanceSquared(sight.Eye, all[i].At) < 400) Flask.Empty(scene, all[i].At, i * 2.1f, .15f);
    }
}
