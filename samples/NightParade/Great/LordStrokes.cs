using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Pass;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>The three strokes of the lord: from above, from side to side, and from low up over the shoulder.</summary>
internal enum Cuts { Cleave, Sweep, Rise }

/// <summary>
/// A stroke that has been struck and has not happened yet. It hangs in the air as a sheet of thin ice where the blade went, a fan round the shoulder that struck it. When the castle breathes it lands, on whoever stands in it.
/// </summary>
internal sealed class IceStroke
{
    public const float Near = .95f, Reach = 2.9f, Heat = 3.8f; public const int Cut = 9, Lost = 110;
    public Cuts Kind; public Vector3 Pivot, X, Y; public int Age, Number, Melts; public bool Turned;
    /// <summary>In how many ticks it lands, once the castle has breathed. Below zero nobody has said so yet. And how long ago it has landed.</summary>
    public int Lands = -1, Gone = -1;
    public Vector3 N => Cross(X, Y);
    public Vector3 Middle => Pivot + Scale(X, 1.9f);
    /// <summary>From where to where the blade goes, in radians from straight ahead.</summary>
    public static (float From, float To) Arc(Cuts kind) => kind switch { Cuts.Cleave => (1.70f, -.70f), Cuts.Sweep => (1.20f, -1.20f), _ => (-1.00f, 1.15f) };
    /// <summary>How high the shoulder of the stroke is over his feet.</summary>
    public static float High(Cuts kind) => kind switch { Cuts.Cleave => 2.0f, Cuts.Sweep => 1.45f, _ => 1.65f };
    public static Vector3 Over(Cuts kind, Vector3 ahead) => kind switch { Cuts.Cleave => Vector3.UnitY, Cuts.Sweep => Unit(Right(ahead) + new Vector3(0, .10f, 0)), _ => Unit(Scale(Right(ahead), -.62f) + new Vector3(0, .78f, 0)) };
    public Vector3 On(float a, float r) { var (sin, cos) = SinCos(a); return Pivot + Scale(X, cos * r) + Scale(Y, sin * r); }

    /// <summary>Whether a point is in it, or as near as <paramref name="round"/>.</summary>
    public bool Holds(Vector3 p, float round)
    {
        var q = p - Pivot; if (MathF.Abs(Dot(q, N)) > round) return false; float u = Dot(q, X), v = Dot(q, Y), r = MathF.Sqrt(u * u + v * v); if (r < Near - round || r > Reach + round * .7f) return false;
        var (from, to) = Arc(Kind); float low = MathF.Min(from, to), high = MathF.Max(from, to), more = round * .5f / MathF.Max(.5f, r); var (sl, cl) = SinCos(low - more); var (sh, ch) = SinCos(high + more); return cl * v - sl * u >= 0 && u * sh - v * ch >= 0;
    }
    /// <summary>Whether somebody who stands there would be cut: at the knee, the belt or the neck.</summary>
    public bool Holds(Vector3 feet, float tall, float round) => Holds(feet + new Vector3(0, tall * .25f, 0), round) || Holds(feet + new Vector3(0, tall * .58f, 0), round) || Holds(feet + new Vector3(0, tall * .92f, 0), round);
    /// <summary>Its shadow on the ground, for whoever stands in it. It is measured with the same question that decides whether somebody is cut: a lane for what goes up and down, a part of a circle for what goes round.</summary>
    public Blade.Lands Marks(Vector3 feet, int comes)
    {
        var ahead = Unit(Flat(X)); if (Kind == Cuts.Sweep) return Blade.Lands.Fan(Pivot with { Y = feet.Y }, ahead, Reach + .24f, MathF.Cos(1.2f), comes, 96, Blade.Tone.Frost);
        if (_shadow is not { } wide || _shadowed != Pivot)
        {
            var side = Right(ahead); float left = 9, right = -9, near = 9, far = 0; for (float z = 0; z < 3.4f; z += .1f) for (float x = -2.6f; x < 2.65f; x += .1f) if (Holds(new Vector3(Pivot.X, feet.Y, Pivot.Z) + Scale(ahead, z) + Scale(side, x), 1.62f, .34f)) (left, right, near, far) = (MathF.Min(left, x), MathF.Max(right, x), MathF.Min(near, z), MathF.Max(far, z));
            if (right < left) (left, right, near, far) = (-.3f, .3f, 1, 2); _shadow = wide = new(left, right, near, far); _shadowed = Pivot;
        }
        var from = Pivot with { Y = feet.Y } + Scale(ahead, wide.Z) + Scale(Right(ahead), (wide.X + wide.Y) / 2); return Blade.Lands.Lane(from, from + Scale(ahead, wide.W - wide.Z), (wide.Y - wide.X) / 2 + .05f, comes, 96, Blade.Tone.Frost);
    }
    private Vector4? _shadow; private Vector3 _shadowed;
    /// <summary>A parry turns it round, so that it hangs over him who has struck it.</summary>
    public void Turns() { Turned = true; Pivot += Scale(X, 1.9f); X = Scale(X, -1); if (Kind != Cuts.Cleave) Y = new(-Y.X, Y.Y, -Y.Z); }

    // ---------------------------------------------------------------- the picture

    private static readonly Lazy<ShaderMaterial> Glass = new(() => Assets.Load(typeof(ProjectGame).Assembly).Surface("great_stroke").CreateMaterial(new PbrMaterial(Vector4.One, 0, .08f), new MaterialState { Blend = MaterialBlend.Pass, Cull = MaterialCull.None }));
    private static readonly Mesh?[] Fans = new Mesh?[3];
    /// <summary>A fan that lies in its own plane: x ahead and y over. It is a little bowed, as the blade is.</summary>
    private static Mesh Fan(Cuts kind)
    {
        if (Fans[(int)kind] is { } made) return made; const int wide = 72, deep = 10; var (from, to) = Arc(kind); var flesh = new Flesh();
        flesh.Sheet(wide, deep, false, (u, v) => { float a = float.Lerp(from, to, u), r = float.Lerp(Near, Reach, v); return new(MathF.Cos(a) * r, MathF.Sin(a) * r, .05f * MathF.Sin(v * MathF.PI) * MathF.Sin(u * 5)); }, (_, _) => new(0, 1), (u, v) => new(u, v, 1, 1), new(MathF.Abs(to - from) * 2.2f, Reach - Near));
        return Fans[(int)kind] = new Mesh([.. flesh.Vertices], [.. flesh.Indices]) { Shading = Glass.Value };
    }
    public static IEnumerable<Action> Parts() { foreach (var kind in Enum.GetValues<Cuts>()) yield return () => Fan(kind); }
    private static readonly House Shard = new("great-shard", (m, _, _) => m.Sheet(Snow.Ice, (u, v) => { float w = (u * 2 - 1) * (1 - .82f * v); return new(w * .5f, v - .4f, .06f * (1 - MathF.Abs(u * 2 - 1))); }, 2, 3, Vector3.UnitZ, (u, v) => new(u, v), (_, _) => new(.35f, .3f, 0, .75f)), .5f);
    private static float D(int i, int k) => Maker.Dice(i + k * 977, 4177);

    /// <param name="near">How soon the castle breathes, from 0 to 1.</param>
    /// <summary>Whoever strikes now has to see him, so what flies right past the eyes is small.</summary>
    private static float Clear(Canvas canvas, Vector3 at) => Math.Clamp((Vector3.Distance(at, canvas.Eye) - .7f) / 2.6f, .02f, 1);
    public void Draw(Canvas canvas, float near)
    {
        var place = new Matrix4x4(X.X, X.Y, X.Z, 0, Y.X, Y.Y, Y.Z, 0, N.X, N.Y, N.Z, 0, Pivot.X, Pivot.Y, Pivot.Z, 1); float t = canvas.Blend - 1;
        if (Gone < 0) canvas.Scene.Batches.Add(new(Fan(Kind), [new(place, new(Math.Clamp((Age + t) / Cut, 0, 1), Lands >= 0 ? 1 + 1f / (1 + Lands) : near, Math.Clamp((Melts + t) / Lost, 0, 1), Number * .37f % 1))]) { Passes = RenderPass.Transparent });
        else
        {
            // It breaks from where the stroke began to where it ended, and every piece goes the way the blade went.
            const int many = 260; var all = new Instance[many]; var (from, to) = Arc(Kind); float turn = MathF.Sign(to - from); for (int i = 0; i < many; i++)
            {
                float u = D(i + Number * 7, 1), k = Gone + t - u * 7, r = float.Lerp(Near, Reach, MathF.Sqrt(D(i, 2))), a = float.Lerp(from, to, u); var way = Vector3.Normalize((Scale(X, -MathF.Sin(a)) + Scale(Y, MathF.Cos(a))) * turn); var at = On(a, r); float s = MathF.Max(0, k) / 60;
                at += way * (3.4f * (.4f + D(i, 3)) * (1 - MathF.Exp(-s * 3)) / 1.6f) + N * ((D(i, 4) - .5f) * 2.2f * s) + new Vector3(0, .9f * D(i, 5) * s - 4.2f * s * s, 0); float floor = Castle.Hall.Y + .02f, spin = i + s * 9 * (D(i, 6) - .2f); if (at.Y < floor) (at.Y, spin) = (floor, i);
                float size = (.025f + .24f * MathF.Pow(D(i, 7), 5)) * Math.Clamp((80 - Gone) / 25f, 0, 1) * Clear(canvas, at); all[i] = new(Matrix4x4.CreateScale(size * (.6f + D(i, 9)), size * 1.7f, size) * Matrix4x4.CreateRotationX(spin) * Matrix4x4.CreateRotationZ(spin * .7f + i) * Matrix4x4.CreateTranslation(at), Vector4.One);
            }
            Shard.Many(canvas, all, "stroke" + Number);
        }
    }
    /// <summary>A piece of the winter bursts from him.</summary>
    public static void Burst(Canvas canvas, Vector3 at, Vector3 way, float t, int seed)
    {
        const int many = 300; var all = new Instance[many]; float s = t / 60, floor = Castle.Hall.Y + .02f; for (int i = 0; i < many; i++)
        {
            float a = D(i + seed, 11) * MathF.Tau, up = D(i + seed, 12) * 2 - 1, pace = 1.4f + 3.2f * D(i, 13); var out_ = Vector3.Normalize(new Vector3(MathF.Cos(a), up, MathF.Sin(a)) + way * .8f); var p = at + out_ * (.30f + pace * (1 - MathF.Exp(-s * 2.4f)) / 2.4f) + new Vector3(0, 1.3f * s - 4.6f * s * s, 0); float spin = i + s * 11 * (D(i, 14) - .3f); if (p.Y < floor) (p.Y, spin) = (floor, i);
            float size = (.03f + .34f * MathF.Pow(D(i, 15), 5)) * Math.Clamp((220 - t) / 60f, 0, 1) * Clear(canvas, p); all[i] = new(Matrix4x4.CreateScale(size * (.6f + D(i, 9)), size * 1.5f, size) * Matrix4x4.CreateRotationX(spin) * Matrix4x4.CreateRotationZ(spin * .7f + i) * Matrix4x4.CreateTranslation(p), Vector4.One);
        }
        Shard.Many(canvas, all, "burst" + seed);
    }
}
