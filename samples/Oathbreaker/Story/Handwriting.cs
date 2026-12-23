using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Layout;

namespace MantisProject;

/// <summary>
/// What the knight can read, as it stands in the world: two papers that somebody nailed up, and what hands have
/// scratched, chalked, cut and inked. <see cref="Script.Writings"/> holds the words.
/// </summary>
internal static class Handwriting
{
    // The letter hangs on the side of the coach, which leans over the drop. The roll hangs on a column of the chapel.
    private static readonly Matrix4x4 Coach = Matrix4x4.CreateTranslation(-.905f, 1.52f, .32f) * Matrix4x4.CreateRotationZ(-.135f) * Matrix4x4.CreateRotationX(.10f) * Matrix4x4.CreateRotationY(-.13f) * Matrix4x4.CreateTranslation(PassThings.Coach + new Vector3(.18f, -.02f, 0));
    private static readonly Matrix4x4 Column = Matrix4x4.CreateRotationY(PI) * Matrix4x4.CreateTranslation(-6.60f, 1.62f, -36.5f);

    /// <summary>Marks of a hand: 6 scratches that count days, 7 chalk, 8 a letter in ink, 9 twelve names and a line through the last, 10 a knife on stone.</summary>
    public static readonly Effects.Mark[] Hands =
    [
        On(8, Coach, new(0, -.15f, 0), .215f, .27f), On(9, Column, new(0, -.425f, 0), .36f, .77f),
        new(6, new(-24.5f, Walk + .56f, 3), Vector3.UnitX, -Vector3.UnitY, 1.75f, .68f, .3f, .31f, .95f, 0),
        new(7, new(-6.4f, CryptFloor + 1.38f, CryptNorth - .6f), Vector3.UnitZ, -Vector3.UnitY, 1.75f, .62f, .6f, .47f, .85f, 0),
        new(10, new(-3.1f, Pass.Road(108) + .52f, 108.12f), Vector3.UnitZ, -Vector3.UnitY, .8f, .42f, .16f, .63f, .9f, 0),
    ];

    // A hand on a paper, whose side is -X of its own axes and whose lines run down.
    private static Effects.Mark On(int kind, Matrix4x4 place, Vector3 at, float wide, float tall) =>
        new(kind, Vector3.Transform(at, place), Vector3.Normalize(Vector3.TransformNormal(-Vector3.UnitX, place)), Vector3.Normalize(Vector3.TransformNormal(-Vector3.UnitY, place)), wide / tall, tall, .05f, .27f, .95f, 0);

    // The coach stands in the shade of the gorge, so its letter keeps a trace of light of its own.
    private static readonly PbrMaterial Skin = new(Vector4.One, 0, .82f), Pale = Skin with { Emissive = new(.012f, .011f, .009f) };
    private static readonly (Mesh Mesh, Matrix4x4 Place)[] Papers = [(Paper(.25f, .33f, 3, true), Coach), (Paper(.42f, 1.02f, 8, false), Column)];

    public static void Draw(Scene scene, Vector3 eye)
    {
        foreach (var (mesh, place) in Papers) if (Vector3.DistanceSquared(place.Translation, eye) < 30 * 30) scene.Batches.Add(new(mesh, [new(place, Vector4.One)]));
    }

    // It hangs from two nails, sags between them and rolls up at its foot. A letter also has its folds and a seal.
    private static Mesh Paper(float wide, float tall, int seed, bool letter)
    {
        var corners = new List<Vertex>(); var faces = new List<uint>(); const int across = 16, down = 44; float foot = letter ? .10f : .16f, curl = letter ? .035f : .030f;
        Vector3 At(float u, float v)
        {
            float x = (u - .5f) * wide, y = -v * tall, bow = .010f * Sin(v * 9 + seed) * (.3f + v) + .016f * Pow(Abs(2 * u - 1), 3) * v, sag = -.016f * (1 - Pow(2 * u - 1, 2)) * Exp(-v * 9);
            float start = 1 - foot / tall, over = v - start; if (letter) bow += .005f * Abs(Sin(v * PI * 3)) - .004f;
            // The foot winds up toward whoever stands before it.
            if (over > 0) { float a = over * tall / curl; y = -start * tall - curl * Sin(a); bow += curl * (1 - Cos(a)); }
            return new(-bow - .004f, y + sag, x);
        }
        foreach (int side in (int[])[1, -1])
        {
            uint first = (uint)corners.Count;
            for (int j = 0; j <= down; j++) for (int i = 0; i <= across; i++)
            {
                float u = i / (float)across, v = j / (float)down, e = .004f; var at = At(u, v); var normal = Vector3.Normalize(Vector3.Cross(At(u, v + e) - at, At(u + e, v) - at)) * side; if (side > 0 ? normal.X > 0 && v < .8f : false) normal = -normal;
                float edge = Min(Min(u, 1 - u) * wide, Min(v, 1 - v) * tall), old = Relief.Cloud(new(u * wide * 11, v * tall * 11, seed), 3, 8), brown = Relief.Smooth(.035f, 0, edge - .02f * old) * .75f + .35f * Relief.Smooth(.5f, .85f, old);
                corners.Add(new(at + normal * .0006f, normal, new(Vector3.Lerp(new(.64f, .54f, .39f), new(.20f, .12f, .055f), Math.Clamp(brown, 0, 1)), 1), new(u, v)));
            }
            for (int j = 0; j < down; j++) for (int i = 0; i < across; i++)
            {
                uint a = first + (uint)(j * (across + 1) + i), b = a + 1, c = a + across + 1, d = c + 1; bool front = Vector3.Dot(Vector3.Cross(corners[(int)b].Position - corners[(int)a].Position, corners[(int)c].Position - corners[(int)a].Position), corners[(int)a].Normal) > 0;
                faces.AddRange(front ? [a, b, c, b, d, c] : [a, c, b, b, c, d]);
            }
        }
        // Heads of nails, and red wax that ran out under the ring.
        void Drop(Vector3 at, float size, float thick, Vector3 color, float wave)
        {
            uint middle = (uint)corners.Count; corners.Add(new(at - new Vector3(thick, 0, 0), -Vector3.UnitX, new(color, 1), default)); const int round = 18;
            for (int r = 1; r <= 3; r++) for (int k = 0; k < round; k++)
            {
                float a = k * Tau / round, far = size * r / 3 * (1 + wave * (r == 3 ? Sin(a * 3 + seed) + .5f * Sin(a * 7) : 0)), high = wave > 0 ? r switch { 1 => .55f, 2 => 1.15f, _ => 0 } : r switch { 1 => .9f, 2 => .6f, _ => 0 };
                corners.Add(new(at + new Vector3(-thick * high, Cos(a) * far, Sin(a) * far), Vector3.Normalize(new(-1, (r == 2 ? .4f : r * .4f) * Cos(a), (r == 2 ? .4f : r * .4f) * Sin(a))), new(color, 1), default));
            }
            for (uint k = 0; k < round; k++)
            {
                uint n = (k + 1) % round; faces.AddRange([middle, middle + 1 + n, middle + 1 + k, middle, middle + 1 + k, middle + 1 + n]);
                for (uint r = 0; r < 2; r++) { uint a = middle + 1 + r * round + k, b = middle + 1 + r * round + n, c = a + round, d = b + round; faces.AddRange([a, b, c, b, d, c, a, c, b, b, c, d]); }
            }
        }
        foreach (float u in (float[])[.09f, .91f]) Drop(At(u, .035f) - new Vector3(.001f, 0, 0), .010f, .007f, new(.035f, .03f, .028f), 0);
        if (letter) Drop(At(.70f, .74f) - new Vector3(.001f, 0, 0), .024f, .006f, new(.30f, .012f, .012f), .10f);
        return new([.. corners], [.. faces]) { Material = letter ? Pale : Skin };
    }
}
