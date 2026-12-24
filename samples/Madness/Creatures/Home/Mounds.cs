using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Six graves of snow behind the camp. Who did not wake stands upright in them, under a mound with five points and dots in groups of five.</summary>
internal sealed class Mounds : Place
{
    /// <summary>How far each is heaped up, from 0 to 1, and whether the star is drawn on it.</summary>
    public float[] High { get; } = new float[6]; public float[] Star { get; } = new float[6];
    public static Mounds Of(World world) => (Mounds)world.Level.Places.First(p => p is Mounds);
    private Mesh? _bare, _drawn; private Vector3[] _at = [];
    public override void Lay(World world, Level level) => _at = [.. Enumerable.Range(0, 6).Select(i => level.On(Plan.Grave(i).X, Plan.Grave(i).Z))];
    public Vector3 At(int i) => _at[i];
    private static Mesh Heap(bool star)
    {
        const int Round = 120, Rows = 44; const float Wide = 1.55f; var points = new List<Vertex>(); var faces = new List<uint>();
        float Tall(float r, float a)
        {
            float t = r / Wide, dome = 1.02f * Pow(MathF.Max(0, 1 - t * t), 1.35f) + .05f * (Grain.Cloud(new(r * Sin(a) * 2.2f, 3, r * Cos(a) * 2.2f), 4) - .5f) * MathF.Min(1, (1 - t) * 5); if (!star) return dome - .02f; float off = Abs(IEEERemainder(a, Tau / 5)), side = r * Sin(off), arm = Grain.Smooth(.17f * (1 - t * .92f) + .02f, .0f, side) * Grain.Smooth(1.0f, .86f, t); dome += .085f * arm;
            // Between the points lie the dots, five and five.
            for (int k = 0; k < 5; k++) { float b = k * Tau / 5, u = r * Cos(IEEERemainder(a - Tau / 10, Tau / 5)) - .86f - .085f * Cos(b), v = r * Sin(IEEERemainder(a - Tau / 10, Tau / 5)) - .085f * Sin(b); dome -= .045f * Exp(-(u * u + v * v) / .0009f); } return dome - .02f;
        }
        Vector3 At(int j, int i) { float r = Wide * j / Rows, a = i * Tau / Round; return new(r * Sin(a), Tall(r, a), -r * Cos(a)); }
        for (int j = 0; j <= Rows; j++) for (int i = 0; i <= Round; i++) { float r = Wide * j / Rows, a = i * Tau / Round; const float E = .012f; float x = r * Sin(a), z = -r * Cos(a), H(float X, float Z) { return Tall(Sqrt(X * X + Z * Z), Atan2(X, -Z)); } var n = Vector3.Normalize(new Vector3(H(x - E, z) - H(x + E, z), 2 * E, H(x, z - E) - H(x, z + E))); points.Add(new(At(j, i), n, Vector4.One, new(x, z))); }
        for (int j = 0; j < Rows; j++) for (int i = 0; i < Round; i++) { uint a = (uint)(j * (Round + 1) + i), b = a + Round + 1; faces.AddRange([a, a + 1, b, b, a + 1, b + 1]); } return Matter.Dress(new Mesh([.. points], [.. faces]), Matter.Of("glacier", new Wear(Frost: 1) { Relief = .5f, Tint = new(1.12f, 1.14f, 1.16f, 1) }, .8f), 3);
    }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        _bare ??= Heap(false); _drawn ??= Heap(true); for (int i = 0; i < 6; i++) if (High[i] > .01f) scene.Batches.Add(new(Star[i] > .5f ? _drawn : _bare, [new(Matrix4x4.CreateScale(.75f + .25f * High[i], High[i], .75f + .25f * High[i]) * Matrix4x4.CreateRotationY(i * 1.7f) * Matrix4x4.CreateTranslation(_at[i]), Vector4.One)]) { Id = $"mound-{i}" });
    }
}
