using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// A stick of dynamite: a roll of waxed paper with folded ends, a stamp, twine around its neck and a fuse that gets shorter. The hand holds it at the origin,
/// and the fuse is above along Y. How much of the fuse is left is all that tells the player how long he has.
/// </summary>
internal static class Charge
{
    private const float Low = -.078f, High = .122f, Round = .0165f, Cord = .0027f; private const int Steps = 48;
    private static Mesh? _paper, _twine; private static readonly Mesh?[] _fuse = new Mesh?[Steps + 1];
    private static ShaderMaterial Of(string name) => Stock.Core.Surface(name).CreateMaterial(new PbrMaterial(Vector4.One, 0, .7f), new MaterialState { Blend = MaterialBlend.Opaque });

    /// <summary>The fist takes it by its lower end, so that the stamp and the fuse can be seen.</summary>
    public static readonly Vector3 InHand = new(0, .046f, 0);
    /// <summary>A burning match between two fingers of a hand, and its flame.</summary>
    public static void Match(Scene scene, in Sight sight, Matrix4x4 hand, float lit, float strong = 1)
    {
        var stick = Matrix4x4.CreateScale(.0018f, .0018f, .050f) * Matrix4x4.CreateTranslation(0, -.018f, -.128f) * hand; scene.Batches.Add(new(Wood, [new(stick, Vector4.One)]) { Id = "arms-match", FirstPerson = true, Passes = RenderPass.Color }); if (lit <= 0) return;
        float s = sight.Seconds, high = lit * (.013f + .003f * MathF.Sin(s * 29) + .002f * MathF.Sin(s * 47)); var end = Vector3.Transform(new(0, -.018f, -.152f), hand); scene.Batches.Add(new(Flame, [new(Matrix4x4.CreateScale(.0042f * lit, high, .0042f * lit) * Matrix4x4.CreateTranslation(end + new Vector3(.002f * MathF.Sin(s * 17), high * .75f, 0)), Vector4.One)]) { Id = "arms-match", FirstPerson = true, Passes = RenderPass.Color });
        sight.Lights.Add(LocalLight.Point(end + new Vector3(0, .02f, .03f), new Vector3(1, .56f, .20f) * (.55f * strong * lit * (1 + .12f * MathF.Sin(s * 23) + .08f * MathF.Sin(s * 41))), 5));
    }
    private static readonly Mesh Wood = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(.50f, .36f, .20f, 1), 0, .8f) }, Flame = Drop();
    private static Mesh Drop()
    {
        var v = new List<Vertex>(); var o = new List<uint>(); const int Up = 12, Around = 10; for (int r = 0; r <= Up; r++) for (int k = 0; k <= Around; k++) { float t = r / (float)Up, a = k * MathF.Tau / Around, wide = MathF.Sin(MathF.PI * MathF.Pow(t, .62f)); var n = new Vector3(MathF.Cos(a), .2f, MathF.Sin(a)); v.Add(new(new(n.X * wide, t * 2 - .6f, n.Z * wide), Vector3.Normalize(n), Vector4.One, default)); }
        for (uint r = 0; r < Up; r++) for (uint k = 0; k < Around; k++) { uint a = r * (Around + 1) + k, b = a + Around + 1; o.AddRange([a, b, b + 1, a, b + 1, a + 1]); } return new([.. v], [.. o]) { Material = new PbrMaterial(Vector4.One, 0, 1, Emissive: new(20, 9.5f, 2.6f)) };
    }

    /// <summary>The fuse from the stick at 0 to its end at 1. It is stiff with cold and has kept the curl of the drum.</summary>
    private static Vector3 Path(float t) => new(-.034f * t * t - .004f * MathF.Sin(t * 7), High - .006f + .105f * t - .020f * t * t, .012f * MathF.Sin(t * 4.2f));
    /// <summary>Where it burns when a part of the fuse is left, from 0 to 1.</summary>
    public static Vector3 Tip(float left) => Path(MathF.Round(Math.Clamp(left, 0, 1) * Steps) / Steps);

    public static void Draw(Scene scene, Matrix4x4 at, float left, bool lit, float frost = 0, bool near = false)
    {
        _paper ??= Paper(); _twine ??= Twine(); int step = (int)MathF.Round(Math.Clamp(left, 0, 1) * Steps); var fuse = _fuse[step] ??= Tube(Path, step / (float)Steps * 1f, Cord, Of("arms_cord"));
        var passes = near ? RenderPass.Color : RenderPass.Color | RenderPass.Shadow; Instance[] one = [new(at, new(frost, lit ? 1 : 0, 0, 1))];
        foreach (var mesh in (ReadOnlySpan<Mesh>)[_paper, _twine, fuse]) scene.Batches.Add(new(mesh, one) { Id = "arms-charge", FirstPerson = near, Passes = passes });
    }

    /// <summary>The light of a burning fuse. It crackles, and it is small.</summary>
    public static void Glow(in Sight sight, Vector3 at, float strong)
    {
        float s = sight.Seconds, beat = .62f + .24f * MathF.Sin(s * 71) * MathF.Sin(s * 23.7f) + .20f * MathF.Sin(s * 113 + 1) + .14f * MathF.Sin(s * 37.9f); sight.Lights.Add(LocalLight.Point(at, new Vector3(1, .60f, .27f) * (strong * MathF.Max(.15f, beat)), 7));
    }
    /// <summary>Where a stick is that flies or lies: it turns over in the air and rolls to a stop on its side.</summary>
    public static Matrix4x4 Thrown(Missile it, float blend)
    {
        float flat = it.WasFlat + (it.Flat - it.WasFlat) * blend; var at = Vector3.Lerp(it.Before, it.At, it.Lies ? 1 : blend);
        return Matrix4x4.CreateFromQuaternion(Quaternion.Slerp(it.WasTurned, it.Turned, blend)) * Matrix4x4.CreateTranslation(at + new Vector3(0, (Round * .6f - .02f) * flat, 0));
    }
    /// <summary>One tick of turning. It is only for the picture: end over end in the air, and on the ground it topples on its side.</summary>
    public static void Tumble(Missile it)
    {
        if (it.Age == 1) it.Turned = Quaternion.Concatenate(Quaternion.CreateFromAxisAngle(Vector3.UnitZ, .4f), Quaternion.CreateFromAxisAngle(Vector3.UnitY, -MathF.Atan2(it.Speed.X, -it.Speed.Z)));
        (it.WasTurned, it.WasFlat) = (it.Turned, it.Flat);
        if (!it.Lies && (MathF.Abs(it.Speed.Y) >= .9f || it.Age <= 20)) { it.Flat = MathF.Max(0, it.Flat - .2f); it.Turned = Quaternion.Normalize(Quaternion.Concatenate(Quaternion.CreateFromAxisAngle(Vector3.UnitX, -.24f), it.Turned)); return; }
        it.Flat = MathF.Min(1, it.Flat + .2f); var up = Vector3.Transform(Vector3.UnitY, it.Turned); var level = up with { Y = 0 }; level = level.LengthSquared() < .001f ? Vector3.UnitX : Vector3.Normalize(level);
        var axis = Vector3.Cross(up, level); float sine = axis.Length(); if (sine < .001f) return; it.Turned = Quaternion.Normalize(Quaternion.Concatenate(it.Turned, Quaternion.CreateFromAxisAngle(axis / sine, MathF.Min(.24f, MathF.Atan2(sine, Vector3.Dot(up, level)) * .35f))));
    }

    /// <summary>All of it once, for the shaders.</summary>
    public static void Every(Scene scene, Matrix4x4 at) => Draw(scene, at, 1, false);

    // Around in millimetres and up, both in the UV, so that the stamp and the lap of the paper know where they are.
    private static Mesh Paper()
    {
        const int Around = 72; var rows = new List<(float R, float Y, float Fold)>();
        void End(float y, float s) { rows.Add((.0012f, y - s * .0010f, 1)); rows.Add((.0050f, y - s * .0002f, 1)); rows.Add((.0100f, y + s * .0006f, .8f)); rows.Add((.0140f, y + s * .0002f, .45f)); rows.Add((.0159f, y - s * .0016f, .15f)); }
        End(Low, -1); for (int i = 0; i <= 26; i++) rows.Add((Round, float.Lerp(Low + .004f, High - .004f, i / 26f), 0)); var top = rows.Count; End(High, 1); rows.Reverse(top, rows.Count - top);
        Vector3 At(int r, int k)
        {
            var (radius, y, fold) = rows[r]; float a = k * MathF.Tau / Around, dent = 1 - .030f * MathF.Max(0, MathF.Sin(a * 2 + y * 41) * MathF.Sin(y * 63 + 1)) - .016f * MathF.Sin(a * 3 + y * 90) * MathF.Sin(y * 37);
            // The ends are folded in like a parcel, one pleat over the next.
            float pleat = a / MathF.Tau * 9 % 1; y += fold * (y > 0 ? 1 : -1) * .0016f * (pleat - .5f); radius *= dent * (1 + fold * .05f * (pleat - .5f)); return new(MathF.Cos(a) * radius, y, MathF.Sin(a) * radius);
        }
        var v = new List<Vertex>(); var o = new List<uint>();
        for (int r = 0; r < rows.Count; r++) for (int k = 0; k <= Around; k++)
        {
            var side = At(r, (k + 1) % Around) - At(r, (k + Around - 1) % Around); var up = At(Math.Min(rows.Count - 1, r + 1), k % Around) - At(Math.Max(0, r - 1), k % Around); var n = Vector3.Normalize(Vector3.Cross(up, side)); var at = At(r, k % Around);
            float edge = rows[r].R is > .0135f and < .0162f ? .8f : 0; v.Add(new(at, n, new(edge, rows[r].Fold > .5f ? .6f : 1, rows[r].Fold, 1), new(k / (float)Around * MathF.Tau * Round, at.Y)));
        }
        for (int r = 0; r + 1 < rows.Count; r++) for (int k = 0; k < Around; k++) { uint a = (uint)(r * (Around + 1) + k), b = a + Around + 1; o.AddRange([a, b, b + 1, a, b + 1, a + 1]); }
        return new([.. v], [.. o]) { Shading = Of("arms_charge") };
    }
    private static Mesh Twine()
    {
        // Three turns around the neck, and a knot.
        var a = Tube(t => { float w = t * MathF.Tau * 3.1f; return new(MathF.Cos(w) * (Round + .0008f), High - .021f + t * .0056f, MathF.Sin(w) * (Round + .0008f)); }, 1, .00105f, null, 150);
        var b = Tube(t => { float w = t * MathF.Tau * 1.6f; return new(-.0010f + .0030f * MathF.Cos(w) - .010f * MathF.Max(0, t - .6f), High - .0185f + .0030f * MathF.Sin(w) - .030f * MathF.Max(0, t - .6f), Round + .0022f + .0020f * MathF.Sin(w * 1.7f)); }, 1, .00100f, null, 60);
        uint n = (uint)a.Vertices.Length; return new([.. a.Vertices, .. b.Vertices], [.. a.Indices, .. b.Indices.Select(i => i + n)]) { Shading = Of("arms_cord") };
    }
    private static Mesh Tube(Func<float, Vector3> path, float to, float radius, ShaderMaterial? stuff, int rows = 0)
    {
        const int Around = 10; rows = rows > 0 ? rows : Math.Max(2, (int)(to * Steps)); var v = new List<Vertex>(); var o = new List<uint>(); float run = 0; var before = path(0);
        for (int r = 0; r <= rows; r++)
        {
            float t = to * r / rows; var at = path(t); run += Vector3.Distance(at, before); before = at; var along = Vector3.Normalize(path(t + .004f) - path(t - .004f)); var side = Vector3.Normalize(Vector3.Cross(MathF.Abs(along.Y) > .9f ? Vector3.UnitZ : Vector3.UnitY, along)); var up = Vector3.Cross(along, side);
            float wide = r == rows ? .55f : 1; for (int k = 0; k <= Around; k++) { float a = k * MathF.Tau / Around; var n = MathF.Cos(a) * side + MathF.Sin(a) * up; v.Add(new(at + n * radius * wide, n, new(0, 1, Math.Clamp(1 - (rows - r) * to / rows * 9, 0, 1), 1), new(k / (float)Around, run / radius))); }
        }
        for (int r = 0; r < rows; r++) for (int k = 0; k < Around; k++) { uint a = (uint)(r * (Around + 1) + k), b = a + Around + 1; o.AddRange([a, a + 1, b + 1, a, b + 1, b]); }
        return new([.. v], [.. o]) { Shading = stuff };
    }

    [ModuleInitializer]
    internal static void Turntable() => Show.Add("dynamite", (scene, tick) => { Draw(scene, Matrix4x4.CreateRotationZ(-.35f) * Matrix4x4.CreateTranslation(-.02f, .10f, 0), 1, false); Draw(scene, Matrix4x4.CreateRotationZ(1.52f) * Matrix4x4.CreateRotationY(.5f) * Matrix4x4.CreateTranslation(.05f, .017f, -.10f), .5f, true); }, .28f);
}

/// <summary>Two sticks that lie where a handle is, for as long as nobody has taken them.</summary>
internal sealed class Sticks(string handle) : Place
{
    public override void Lay(World world, Level level) { }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (world.Level.Handle(handle) is not { Used: false } there) return; for (int i = 0; i < 2; i++) Charge.Draw(scene, Matrix4x4.CreateRotationZ(1.55f) * Matrix4x4.CreateRotationY(.4f + i * .5f) * Matrix4x4.CreateTranslation(there.At + new Vector3(.03f * i, 0, .07f * i)), 1, false, .15f);
    }
}
