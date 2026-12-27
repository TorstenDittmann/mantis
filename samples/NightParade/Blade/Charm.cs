using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Tale;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>
/// A paper with a name on it that you throw at somebody. The left hand draws it from the sleeve and lifts it, and only then it flies, so you have to see
/// the moment before it comes. Set <see cref="ProjectGame.Paper"/> to throw one. The sword stays in the right hand.
/// </summary>
/// <param name="foe">Whom it is for.</param>
/// <param name="name">The name that stands on it, as in the scroll.</param>
/// <param name="lands">What happens when it has reached the foe.</param>
internal sealed class Charm(Foe foe, string name, Action lands)
{
    /// <summary>When it leaves the hand, how long it flies, and how long it is seen where it stuck.</summary>
    public const int Leaves = 26, Flies = 13, Stays = 96;
    public int Ticks;
    public Vector3 From, To, Before, At;
    /// <summary>It was thrown at the foe and not past it.</summary>
    public bool Sure;
    /// <summary>The name was right, which one only knows once it is there.</summary>
    public bool Right;
    public string Name => name;
    public bool Flying => Ticks >= Leaves && Ticks < Leaves + Flies;
    public bool Stuck => Sure && Ticks >= Leaves + Flies;
    /// <summary>The next one can be drawn.</summary>
    public bool Gone => Ticks >= Leaves + Flies + 8;

    /// <summary>One tick. False when nothing is left of it.</summary>
    public bool Tick(ProjectGame game)
    {
        var h = game.Hunter; Ticks++; Before = At;
        if (Ticks == 4) game.Cue("paper", h.Eyes, .7f);
        if (Ticks == Leaves)
        {
            var to = foe.Heart - h.Eyes; Sure = foe.Here && Length(to) < 15 && Dot(Unit(to), h.Sight) > .86f;
            var right = Exact.Right(h.Ahead); From = At = Before = h.Eyes + Scale(h.Sight, .72f) - Scale(right, .06f) - new Vector3(0, .05f, 0); To = Sure ? foe.Heart : h.Eyes + Scale(h.Sight, 12);
            game.Cue("paper", h.Eyes, 1);
        }
        if (Ticks < Leaves) return true;
        if (Sure) To = foe.Heart + Scale(Unit(h.Eyes - foe.Heart), .34f);
        float t = MathF.Min(1, (Ticks - Leaves) / (float)Flies); At = Mix(From, To, t);
        if (Ticks == Leaves + Flies && Sure && foe.Here) lands();
        return Ticks < Leaves + Flies + (Sure ? Stays : 0);
    }
}

/// <summary>What the paper looks like, and how the left hand holds it.</summary>
internal static class CharmShape
{
    public const float Wide = .075f, High = .23f;
    private static readonly Assets Stuff = Assets.Load(typeof(ProjectGame).Assembly);
    // Without depth, because the depth of a sheet knows nothing of the holes that fire makes in it.
    private static readonly ShaderMaterial Look = Stuff.Surface("blade_paper").CreateMaterial(new PbrMaterial(Vector4.One, 0, .85f), new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.Back }), Burns = Stuff.Surface("blade_paper").CreateMaterial(new PbrMaterial(Vector4.One, 0, .85f), new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.Back, DepthWrite = false });
    // The loading bar makes them beside each other.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Lazy<Mesh>> Fires = [], Made = [];
    private static float Bulge(float y) => .010f * MathF.Sin((y / High + .5f) * MathF.PI) + .10f * MathF.Max(0, y - .06f) * MathF.Max(0, y - .06f) * 6;

    /// <summary>The paper around the origin: +Y is its upper end, +Z the side with the name.</summary>
    public static Mesh Paper(string name) => Made.GetOrAdd(name, static n => new(() => Cut(n))).Value;
    private static Mesh Cut(string name)
    {
        var points = new List<Vertex>(); var faces = new List<uint>(); const int Nx = 3, Ny = 14;
        Vector3 Bent(float x, float y, float z) => new(x, y, Bulge(y) + z);
        Vector3 Out(float y) => Vector3.Normalize(new(0, -(Bulge(y + .002f) - Bulge(y - .002f)) / .004f, 1));
        for (int j = 0; j <= Ny; j++) for (int i = 0; i <= Nx; i++) { float u = i / (float)Nx, v = j / (float)Ny, y = (v - .5f) * High; points.Add(new(Bent((u - .5f) * Wide, y, 0), Out(y), new(0, 0, 0, 1), new(u, v))); }
        for (int j = 0; j < Ny; j++) for (int i = 0; i < Nx; i++) { uint a = (uint)(j * (Nx + 1) + i), b = a + 1, c = a + Nx + 1, d = c + 1; faces.AddRange([a, b, d, a, d, c]); }
        // The other side is blank.
        uint sheet = (uint)points.Count; for (int k = 0; k < sheet; k++) points.Add(points[k] with { Normal = -points[k].Normal, Position = points[k].Position - points[k].Normal * .0004f });
        for (int k = 0, n = faces.Count; k < n; k += 3) faces.AddRange([sheet + faces[k], sheet + faces[k + 2], sheet + faces[k + 1]]);
        void Write(Solid solid, float x, float y, Vector4 color)
        {
            var m = solid.Mesh; uint from = (uint)points.Count;
            foreach (var p in m.Vertices) { float px = p.Position.X + x, py = p.Position.Y + y; points.Add(new(Bent(px, py, .0006f), Out(py), color, new(px / Wide + .5f, py / High + .5f))); }
            for (int k = 0; k < m.Indices.Length; k += 3) if (Vector3.Cross(m.Vertices[(int)m.Indices[k + 1]].Position - m.Vertices[(int)m.Indices[k]].Position, m.Vertices[(int)m.Indices[k + 2]].Position - m.Vertices[(int)m.Indices[k]].Position).Z > 1e-9f) faces.AddRange([from + m.Indices[k], from + m.Indices[k + 1], from + m.Indices[k + 2]]);
        }
        var font = Stuff.Font("brush"); string signs = Written.Beast(name); if (signs.Length == 0) signs = "名"; float size = signs.Length > 2 ? .046f : .058f;
        // Above the name stands what the paper does: seal. Below it the stamp of the monastery.
        Write(Solid.Text("封", font, .034f, .0002f, centered: true), 0, .070f, new(1, 0, 0, 1));
        // One sign of the brush, the monkey of the monkey god, has strokes that cross each other, and no solid comes of it. Then the whole name is printed.
        Solid[] Signs(Font from) { var all = signs.Select(c => Solid.Text(c.ToString(), from, size, .0002f, centered: true)).ToArray(); foreach (var s in all) _ = s.Mesh; return all; }
        Solid[] written; try { written = Signs(font); } catch (ArgumentException) { written = Signs(Stuff.Font("mincho")); }
        for (int i = 0; i < signs.Length; i++) Write(written[i], .002f * (i % 2 * 2 - 1), .013f - i * size * .98f, new(1, 0, 0, 1));
        Write(Solid.Box(new(.017f, .017f, .0002f)), .018f, -.094f, new(0, 1, 0, 1));
        return new Mesh([.. points], [.. faces]) { Shading = Look };
    }

    private static Mesh Fire(string name) => Fires.GetOrAdd(name, static n => new(() => { var p = Paper(n); return new(p.Vertices, p.Indices) { Shading = Burns }; })).Value;
    /// <summary>The paper of a name, whole and burning.</summary>
    public static (Mesh Whole, Mesh Burning) Both(string name) => (Paper(name), Fire(name));
    public static void Draw(Scene scene, string name, in Matrix4x4 at, float burned, float glow, bool near = false) =>
        scene.Batches.Add(new(burned > 0 ? Fire(name) : Paper(name), [new(at, new(burned, glow, 0, 0))]) { FirstPerson = near, Passes = burned > 0 ? RenderPass.Transparent : RenderPass.Both, Layers = near ? 1 | Limbs.Layer : 1, Id = near ? "charm-hand" : "charm" });

    /// <summary>In the air and where it sticks.</summary>
    public static void Fly(Canvas canvas, ProjectGame game)
    {
        if (game.Paper is not { } p || p.Ticks < Charm.Leaves) return; float t = p.Ticks - Charm.Leaves + canvas.Blend; var at = Vector3.Lerp(p.Before, p.At, canvas.Blend); var way = Vector3.Normalize(p.To - p.From + new Vector3(0, .001f, 0)); var eye = game.Hunter.Eyes;
        if (p.Flying)
        {
            // It flies stiff, leaning into the wind, and the name begins to glow.
            var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); var along = Vector3.Normalize(Vector3.Cross(side, way) + way * .55f); var face = Vector3.Cross(side, along);
            var flies = Quaternion.CreateFromRotationMatrix(Matrix4x4.CreateRotationZ(-.5f + t * .06f) * Matrix4x4.CreateRotationY(.35f * MathF.Sin(t * 1.1f)) * new Matrix4x4(side.X, side.Y, side.Z, 0, along.X, along.Y, along.Z, 0, face.X, face.Y, face.Z, 0, 0, 0, 0, 1));
            // In the last moment it turns to how it will lie.
            float lands = p.Sure ? Math.Clamp((t - Charm.Flies + 4) / 4, 0, 1) : 0; if (lands > 0) { var flat = Vector3.Normalize(new Vector3(eye.X - at.X, 0, eye.Z - at.Z) + new Vector3(0, 0, .0001f)); flies = Quaternion.Slerp(flies, Quaternion.CreateFromRotationMatrix(Matrix4x4.CreateWorld(default, -flat, Vector3.UnitY)), lands); }
            Draw(canvas.Scene, p.Name, Matrix4x4.CreateScale(1 + .25f * lands) * Matrix4x4.CreateFromQuaternion(flies) * Matrix4x4.CreateTranslation(at), 0, p.Sure ? t / Charm.Flies * 1.2f : 0); return;
        }
        float since = t - Charm.Flies; var to = Vector3.Normalize(new Vector3(eye.X - at.X, 0, eye.Z - at.Z) + new Vector3(0, 0, .0001f)); var right = Vector3.Cross(Vector3.UnitY, to);
        // The right name burns bright and long. A wrong one goes up at once.
        float burned = Math.Clamp((since - (p.Right ? 34 : 3)) / (p.Right ? 58 : 26), 0, 1), glow = p.Right ? .5f + 1.6f * MathF.Exp(-since / 9) : 0;
        if (burned >= 1) return; Draw(canvas.Scene, p.Name, Matrix4x4.CreateScale(1.25f) * new Matrix4x4(right.X, right.Y, right.Z, 0, 0, 1, 0, 0, to.X, to.Y, to.Z, 0, at.X, at.Y, at.Z, 1), burned, glow);
        float light = (p.Right ? .5f * glow : .30f) * (1 - burned); canvas.Lights.Add(LocalLight.Point(at + to * .25f, new Vector3(1, .52f, .16f) * light * .03f, 4) with { Scatter = .3f });
    }

    // Where the left hand is, seen in a mirror like the whole arm: X to the left. The way of the fingers, the back of the hand, how much of it is not at the grip.
    private readonly record struct Key(float Tick, Vector3 At, Vector3 Fingers, Vector3 Back, float Free);
    private static readonly Key[] Keys =
    [
        new(0, new(-.10f, -.34f, -.36f), new(-.6f, .4f, -.6f), new(.3f, .5f, -.6f), 0), new(6, new(-.07f, -.25f, -.32f), new(-.95f, .05f, -.15f), new(.1f, .35f, -.95f), 1), new(9, new(-.05f, -.24f, -.32f), new(-.95f, .10f, -.15f), new(.1f, .35f, -.95f), 1),
        new(14, new(.13f, -.155f, -.34f), new(-.10f, .95f, .10f), new(.35f, .1f, -.95f), 1), new(21, new(.135f, -.150f, -.33f), new(-.08f, .95f, .16f), new(.35f, .2f, -.95f), 1), new(Charm.Leaves, new(.07f, -.12f, -.56f), new(-.12f, .45f, -.90f), new(.25f, .85f, .35f), 1),
        new(30, new(.02f, -.18f, -.58f), new(-.25f, -.05f, -.95f), new(.2f, .95f, 0), 1), new(35, new(.05f, -.30f, -.46f), new(-.3f, -.1f, -.9f), new(.3f, .9f, 0), .8f), new(43, new(-.05f, -.36f, -.40f), new(-.6f, .3f, -.6f), new(.3f, .6f, -.5f), 0)
    ];
    private static readonly float[] Pinch = [.70f, .30f, .32f, .30f, .22f, .16f, .10f, .24f, .20f, .10f, 1.05f, 1.25f, .72f, 1.12f, 1.28f, .74f, .02f];

    /// <summary>The left hand while it throws, or null.</summary>
    public static (Vector3 At, Quaternion Turn, float[] Curl, float Free)? Hand(float ticks)
    {
        if (ticks >= Keys[^1].Tick) return null; int i = 0; while (ticks >= Keys[i + 1].Tick) i++; var (a, b) = (Keys[i], Keys[i + 1]); float t = (ticks - a.Tick) / (b.Tick - a.Tick);
        t = b.Tick == Charm.Leaves ? t * t : t * t * (3 - 2 * t); return (Vector3.Lerp(a.At, b.At, t), Quaternion.Slerp(Limbs.Facing(a.Fingers, a.Back), Limbs.Facing(b.Fingers, b.Back), t), Pinch, float.Lerp(a.Free, b.Free, t));
    }
    /// <summary>The paper between two fingers of that hand.</summary>
    public static void Hold(Scene scene, string name, float ticks, in Matrix4x4 eyes)
    {
        if (ticks < 8 || ticks >= Charm.Leaves || Hand(ticks) is not { } hand) return;
        Vector3 Flip(Vector3 v) => new(-v.X, v.Y, v.Z); var f = Flip(Vector3.Transform(-Vector3.UnitZ, hand.Turn)); var back = Flip(Vector3.Transform(Vector3.UnitY, hand.Turn)); var z = -back; var x = Vector3.Cross(f, z); var at = Flip(hand.At) + f * (.095f + High * .5f) - z * .009f;
        Draw(scene, name, new Matrix4x4(x.X, x.Y, x.Z, 0, f.X, f.Y, f.Z, 0, z.X, z.Y, z.Z, 0, at.X, at.Y, at.Z, 1) * eyes, 0, 0, true);
    }
}
