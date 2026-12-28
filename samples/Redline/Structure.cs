using System.Numerics;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame
{
    // A floating-frame mass-spring lattice. The chassis carries the bulk
    // momentum. Node motion is relative to it, in metres and seconds.
    sealed partial class Structure
    {
        public const int Count = 45;
        public readonly Vector3[] Rest, Offset = new Vector3[Count];
        readonly Vector3[] velocity = new Vector3[Count], forces = new Vector3[Count], mounts = new Vector3[Count];
        struct Beam(int a, int b, float length, float stiffness)
        {
            public int A = a, B = b;
            public float Original = length, Length = length, K = stiffness;
            public bool Plastic;
        }
        readonly Beam[] beams;
        public int Revision, Yielded;
        public float Peak;
        int awake;
        readonly float half;
        // Share the neutral cage across runs. Elastic and plastic state belongs
        // exclusively to the struck vehicle and is allocated on first contact.
        static readonly Vector3[] Hatch = Layout(false), Coupe = Layout(true);
        public static float Half(bool coupe) => coupe ? 1.975f : 1.84f;
        public static ReadOnlySpan<Vector3> Shape(bool coupe) => coupe ? Coupe : Hatch;
        static Vector3[] Layout(bool coupe)
        {
            Vector3[] nodes = new Vector3[Count];
            // Rows from nose to tail, three across, three layers. The top
            // follows the hood, pillars and crown. Brace faces diagonally.
            for (int i = 0; i < Count; i++)
            {
                int x = i % 3 - 1, z = i / 3 % 5 - 2, layer = i / 15;
                float y = layer switch { 0 => .311f, 1 => .722f, _ => Abs(z) == 2 ? .824f : z == -1 ? 1.00f : coupe ? 1.304f : 1.416f };
                nodes[i] = new(x * (layer == 2 ? .636f : Abs(z) == 2 ? .688f : .786f), y, z * Half(coupe) * .5f);
            }
            return nodes;
        }

        public Structure(bool coupe)
        {
            half = Half(coupe);
            Rest = coupe ? Coupe : Hatch;
            List<Beam> links = new(232);
            for (int i = 0; i < Count; i++)
            {
                int z = i / 3 % 5 - 2, layer = i / 15;
                for (int j = 0; j < i; j++)
                {
                    int dx = Math.Abs(j % 3 - i % 3), dz = Math.Abs(j / 3 % 5 - i / 3 % 5), dy = Math.Abs(j / 15 - layer);
                    if (Max(dx, Max(dy, dz)) > 1 || dx + dy + dz > 2) continue;
                    float k = Abs(z) == 2 || Abs(j / 3 % 5 - 2) == 2 ? 9400 : 18600;
                    links.Add(new(j, i, Vector3.Distance(Rest[j], Rest[i]), k));
                }
            }
            beams = [.. links];
        }
        public Vector3 At(int i) => Rest[i] + Offset[i];
        public static float Radius(int i) => i >= 30 ? .124f : i % 3 == 1 ? .205f : .178f;
        public void Strike(int node, Vector3 delta)
        {
            awake = 104;
            var hit = Rest[node];
            for (int i = 0; i < Count; i++)
            {
                float r = Vector3.DistanceSquared(Rest[i], hit);
                velocity[i] += delta * Exp(-1.82f * r);
            }
        }
        public void Advance(float dt)
        {
            if (awake <= 0) return;
            awake--;
            // Three internal steps per contact solve. Beam strain in excess
            // of yield changes unloaded length. Interior mounts are stronger.
            float h = dt / 3;
            for (int step = 0; step < 3; step++)
            {
                Array.Clear(forces);
                foreach (ref var b in beams.AsSpan())
                {
                    var d = At(b.B) - At(b.A);
                    float l = Max(.0001f, d.Length());
                    var axis = d / l;
                    float e = l - b.Length;
                    float yield = b.Original * (b.K < 10000 ? .042f : .072f);
                    if (Abs(e) > yield)
                    {
                        if (!b.Plastic) { b.Plastic = true; Yielded++; }
                        b.Length = Math.Clamp(b.Length + .24f * (e - CopySign(yield, e)), b.Original * .46f, b.Original * 1.23f);
                    }
                    var f = axis * (b.K * (l - b.Length) + 84 * Vector3.Dot(axis, velocity[b.B] - velocity[b.A]));
                    forces[b.A] += f;
                    forces[b.B] -= f;
                }
                for (int i = 0; i < Count; i++)
                {
                    bool shell = i % 3 != 1 || i >= 30 || i / 3 % 5 is 0 or 4;
                    float mass = shell ? 7 : 19;
                    var d = Offset[i] - mounts[i];
                    float length = d.Length();
                    float limit = shell ? .043f : .125f;
                    if (length > limit) mounts[i] += d * (.29f * (1 - limit / length));
                    velocity[i] += h * ((forces[i] - d * (shell ? 10800 : 61000)) / mass - velocity[i] * 21);
                    Offset[i] += velocity[i] * h;
                    if (Offset[i].LengthSquared() > .49f * .49f)
                    {
                        Offset[i] = Vector3.Normalize(Offset[i]) * .49f;
                        velocity[i] *= .17f;
                    }
                    Peak = Max(Peak, Offset[i].Length());
                }
            }
            if (awake > 89 || awake % 6 == 0) Revision++;
        }
        // The lower suspension pickup relative to the centre of its crossmember.
        // Use plastic mount displacement, never the peak transient skin deflection.
        public Vector4 Alignment()
        {
            Vector4 toe = default;
            for (int i = 0; i < 4; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                int middle = i < 2 ? 4 : 10;
                var shift = mounts[middle + side] - mounts[middle];
                float deflection = side * shift.Z + .35f * shift.X;
                // 2 mm of bushing compliance before the tie rod pulls the wheel.
                toe[i] = CopySign(Min(.14f, Max(0, Abs(deflection) - .002f) / .49f), deflection);
            }
            return toe;
        }
        public Vector4 Crush()
        {
            Vector4 result = default;
            for (int i = 0; i < Count; i++)
            {
                int index = (i % 3 == 2 ? 1 : 0) + (i / 3 % 5 > 2 ? 2 : 0);
                float d = Offset[i].Length();
                result[index] = Max(result[index], d);
                if (i % 3 == 1) result[index ^ 1] = Max(result[index ^ 1], d);
            }
            return result;
        }
        public Vector3 Skin(Vector3 p)
        {
            float u = Math.Clamp(1 + p.X / .76f, 0, 2);
            float v = Math.Clamp(2 + 2 * p.Z / half, 0, 4);
            float w = Math.Clamp((p.Y - .31f) / .48f, 0, 2);
            int x = Math.Min(1, (int)u), z = Math.Min(3, (int)v), y = Math.Min(1, (int)w);
            int i = x + 3 * z + y * 15;
            Vector3 Row(int k) => Vector3.Lerp(Offset[k], Offset[k + 1], u - x);
            Vector3 Sheet(int k) => Vector3.Lerp(Row(k), Row(k + 3), v - z);
            var displacement = Vector3.Lerp(Sheet(i), Sheet(i + 15), w - y);
            float crease = displacement.LengthSquared() * Sin(20 * p.Z + 12 * p.X) * Cos(17 * p.Y);
            return p + displacement + new Vector3(.13f * p.X, .32f, -.09f * p.Z) * crease;
        }
    }
}
