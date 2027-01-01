using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;

// Whoever changes the shape here has it made ahead again by prepare.sh, which looks for the words "float Stands(". See Pass/RootsAhead.cs.
namespace MantisProject.Pass;

/// <summary>What the hall of roots is made of, and how it is drawn.</summary>
internal static partial class Roots
{
    internal static readonly Look Wood = new("cedarbark", default) { Own = Alive },
        Dug = new("loam", new Wear(.2f, 0, 0, .15f) { Uneven = .8f, Tint = new(.80f, .54f, .38f, .8f) }, .8f), Callus = new("hinoki", new Wear(.45f, .35f) { Uneven = .8f, Relief = .6f, Tint = new(.46f, .25f, .17f, .55f) }, .5f), Pale = new("hinoki", new Wear(.15f, 0) { Uneven = .5f, Relief = .5f, Tint = new(1.15f, .86f, .70f, .4f), Thin = new(.42f, .20f, .11f) }, .4f), Sap = new("ash", new Wear(0, 0) { Glow = 1, Tint = new(1.75f, .66f, .20f, 0) }, .3f), Board = new("hinoki", new Wear(.25f, .15f) { Uneven = .5f, Relief = .4f, Tint = new(.62f, .58f, .54f, .8f) }), Ink = new("lacquer", default) { Plain = new(new(.012f, .011f, .010f, 1), 0, .85f) };

    private static readonly Look[] Slices = [.. Enumerable.Range(0, 4).Select(_ => new Look("cedarbark", default) { Own = Alive })];
    private static ShaderMaterial? _alive;
    private static ShaderMaterial Alive() { if (_alive != null) return _alive; return _alive = Of(1); }
    /// <summary>The same bark, dry: for a cedar that has fallen.</summary>
    internal static readonly Look Dry = new("cedarbark", default) { Own = () => Of(0) };
    private static ShaderMaterial Of(float flesh) { var files = Mantis.Game.Assets.Load(typeof(ProjectGame).Assembly); return files.Surface("pass_root").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1) { ScatterDepth = .004f }).With("picture", Woods.Picture(files, "cedarbark")).With("loamcolor", Matter.Pictures("loam").Color).With("flesh", flesh); }

    /// <summary>The skin of all of it as a mesh, sorted by what it is made of. <paramref name="outside"/> takes what the weather reaches.</summary>
    private static void Skin_(Maker m, bool outside)
    {
        int k = 0; foreach (var (points, corners) in RootsAhead.Of(outside, m.Coarse) ?? Skins(outside, m.Coarse)) { if (corners.Length > 0) m.Add(m.Coarse ? Slices[k] : Wood, new Mesh(points, corners), Matrix4x4.Identity, null, 0, false, false, true); k++; }
    }
    /// <summary>Takes many seconds, so <see cref="RootsAhead"/> keeps what comes out of it.</summary>
    internal static (Vertex[] Points, uint[] Corners)[] Skins(bool outside, bool rough)
    {
        var (points, normals, bare, faces) = (rough ? Rough : Skin).Value; var table = Table.Value; var all = All_.Value; var light = new float[points.Length]; Array.Fill(light, -1);
        // How open a point is: how far it is to the next skin along the way it looks.
        float Open(int i) { if (light[i] >= 0) return light[i]; if (rough) return light[i] = 1; float sum = 1; if (Around(table, all, points[i] + normals[i] * .25f, .5f) is { } near) { sum = 0; foreach (float d in (float[])[.12f, .30f, .55f]) sum += Math.Clamp(near.Far(points[i] + normals[i] * d) / d, 0, 1) / 3; } return light[i] = Math.Clamp(.25f + .95f * sum, 0, 1); }
        if (!rough && !OperatingSystem.IsBrowser()) Backstage.For(0, points.Length, i => Open(i));
        // A large mesh throws its shadow only close by, so the plain copy comes in slices.
        var slices = Enumerable.Range(0, rough ? Slices.Length : 1).Select(_ => (Points: new List<Vertex>(), Corners: new List<uint>(), Known: new Dictionary<(int, int, int), uint>())).ToArray();
        foreach (var (a, b, c, part) in faces)
        {
            var mid = (points[a] + points[b] + points[c]) / 3; var s = Look_(table, mid.X, mid.Z); bool wild = part >= 0 && all[part].Wild || part == Trunk && mid.Y > Land + .3f || mid.Y > s.Hill - .30f && s.Hill > s.Floor + 1 || s.Down < .3f && s.Path > 4.0f; if (wild != outside) continue; var to = slices[rough ? Math.Clamp((int)((mid.X + 19) / 38 * Slices.Length), 0, Slices.Length - 1) : 0]; float turns = part >= 0 ? all[part].Turns : 12; Vector2 first = default;
            for (int k = 0; k < 3; k++)
            {
                int i = k == 0 ? a : k == 1 ? b : c; var p = points[i]; Vector2 uv = part >= 0 ? all[part].On(p) : part == Trunk ? new(Atan2(p.Z - StumpZ, p.X - StumpX) / Tau * turns, p.Y / 1.9f) : default; if (k == 0) first = uv; int round = part is >= 0 or Trunk ? (int)Round((first.X - uv.X) / turns) : 0; uv.X += round * turns;
                if (!to.Known.TryGetValue((i, part, round), out uint at))
                {
                    // Outside it goes over into the weather where the way comes up, and grass grows on what is not trodden and not broken.
                    float open = Open(i), own = part == Ground_ ? 0 : bare[i]; var q = Look_(table, p.X, p.Z); float dry = Math.Clamp(S(Land - 1.6f, Land - .3f, p.Y), 0, 1), green = own > .5f ? wild ? Math.Clamp(.74f - .13f * (p.Y - Land), .15f, .8f) : .16f * S(1.0f, 0, p.Y - q.Floor) : Math.Clamp(1.05f * S(.10f, .8f, q.Path > 3.6f ? q.Down : 9) + .15f, 0, 1);
                    at = to.Known[(i, part, round)] = (uint)to.Points.Count; to.Points.Add(new(rough ? p - normals[i] * .09f : p, normals[i], new(open, green, dry, own), uv)); // The plain copy lies a little deeper, so that it never throws a shadow on the fine one.
                }
                to.Corners.Add(at);
            }
        }
        return [.. slices.Select(s => rough ? ([.. s.Points], [.. s.Corners]) : Lean.Fewer([.. s.Points], [.. s.Corners], outside ? .30f : .36f))];
    }

    // ---------------------------------------------------------------- the room

    private static Homestead? _room; public static Homestead Room => _room ??= new() { House = new("pass-roots-hall", Hall_, 24) { Plain = 30 }, At = new(X0, Level, Z0), Turn = 0, Aloft = true, Near = 24, Room = new(RoomX + 3.8f, 1.6f, RoomZ + 3.4f), Walls = Boxes, Step = 2.4f, Shut = true };
    private static IEnumerable<(Vector3 At, Vector3 Size, float Pitch, Vector3 Color)> Boxes()
    {
        Vector3 wood = new(.115f, .070f, .048f), soil = new(.085f, .060f, .045f); foreach (int k in (int[])[-1, 1]) { yield return (new(k * 8.9f, -.1f, 0), new(16, .4f, 30), 0, soil); yield return (new(0, -.1f, k * 8.3f), new(1.8f, .4f, 13.4f), 0, soil); } yield return (new(0, -Deep - .2f, 0), new(3, .4f, 4), 0, soil); foreach (var (e, y) in ((float, float)[])[(.36f, 6.2f), (.72f, 5.2f), (1.48f, 3.6f)]) yield return (new(0, y + .5f, 0), new(2 * RoomX * e, 1, 2 * RoomZ * e), 0, wood); foreach (int s in (int[])[-1, 1]) yield return (new(s * 16.4f, 2, 0), new(1.6f, 5, 16), 0, soil);
        for (int i = 0; i < 28; i++) { float a = i * Tau / 28, c = Cos(a), s = Sin(a); if (s > .96f || s < -.93f) continue; yield return (new(c * (RoomX + .6f), 2, s * (RoomZ + .6f)), new(Abs(s) > .7f ? 2.7f : 1.4f, 4.6f, Abs(s) > .7f ? 1.2f : 2.1f), 0, wood); } yield return (new(0, 2.2f, -12.2f), new(7, 5, 1), 0, wood); foreach (int s in (int[])[-1, 1]) yield return (new(s * 3.6f, 2.2f, -10), new(1, 5, 4), 0, wood); foreach (var p in Pillars) yield return (new(p.X, 2.4f, p.Z), new(p.Y * 1.7f, 5.4f, p.Y * 1.7f), 0, wood);
    }
    private static void Hall_(Maker m, Maker fine, Maker inside)
    {
        Skin_(m, false); Grave_(m); Things_(inside); if (m.Coarse) return;
        // Where they bit. It has healed, and one bites again beside it. The small marks are lower down.
        var marks = new[] { Scar(1, .15f), Scar(2, .17f), Scar(3, .14f), Scar(4, .095f), Scar(5, .085f) }; int n = 0;
        foreach (var (at, out_, small) in Bitten.Value) { var up = Vector3.Normalize(Vector3.UnitY - out_ * out_.Y + new Vector3(.001f, 0, 0)); var x = Vector3.Cross(up, out_); var turn = new Matrix4x4(x.X, x.Y, x.Z, 0, up.X, up.Y, up.Z, 0, out_.X, out_.Y, out_.Z, 0, 0, 0, 0, 1); fine.Join(marks[small ? 3 + n % 2 : n % 3], Matrix4x4.CreateRotationZ(1.2f * (Dice(n, 20) - .5f)) * turn * Matrix4x4.CreateTranslation(at - out_ * .012f)); n++; }
        // Hair roots hang from the ceiling, too thin for the skin.
        for (int i = 0; i < 150; i++) { float a = Dice(i, 21) * Tau, e = Sqrt(Dice(i, 22)) * .97f; Vector3 low = new(RoomX * e * Cos(a), 0, RoomZ * e * Sin(a)); if (Touch(low with { Y = Min(3.4f, Roof(low.X, low.Z) - .7f) }, Vector3.UnitY, 4) is not { } hit) continue; float l = .15f + .55f * Dice(i, 23) * Dice(i, 24); var p = hit.At; fine.Tube(Wood, [.. Enumerable.Range(0, 7).Select(k => { float t = k / 6f; return p + new Vector3(.10f * l * Sin(t * 5 + i), .02f - l * t, .10f * l * Cos(t * 4 + i * 2)); })], t => .009f * (1.1f - t), new(.8f, .1f, 0), 5); }
    }
    /// <summary>Where the marks are: beside the ways and on the pillars, at the height of a mouth. True for those of children.</summary>
    private static readonly Lazy<(Vector3 At, Vector3 Out, bool Small)[]> Bitten = new(() =>
    {
        var all = new List<(Vector3, Vector3, bool)>(); void Try(Vector3 from, Vector3 way, bool small) { if (Touch(from, Vector3.Normalize(way), 6) is { } hit && Abs(hit.Out.Y) < .6f && all.All(o => Vector3.Distance(o.Item1, hit.At) > .24f)) all.Add((hit.At, hit.Out, small)); }
        for (int i = 0; i < Pillars!.Length; i++) for (int k = 0; k < 5; k++) { var p = Pillars[i]; bool small = k > 2; float a = Dice(i * 5 + k, 25) * Tau, y = small ? .52f + .38f * Dice(i * 5 + k, 26) : 1.12f + .50f * Dice(i * 5 + k, 26); var o = new Vector3(Cos(a), 0, Sin(a)); Try(new Vector3(p.X, y, p.Z) + o * 2.0f, -o, small); }
        for (int i = 0; i < 26; i++) { bool small = i % 3 == 2; float a = (i + .5f) * Tau / 26; var way = new Vector3(Cos(a), 0, Sin(a)); Try(new Vector3(way.X * RoomX * .80f, small ? .85f : 1.35f + .3f * Dice(i, 27), way.Z * RoomZ * .80f), way, small); } return [.. all];
    });
    /// <summary>One place where many have bitten: hollows one over the other with the marks of teeth round them, and a lip that has closed over their edge.</summary>
    private static Maker Scar(int seed, float r)
    {
        var bites = Enumerable.Range(0, 6).Select(i => { float a = Dice(seed * 9 + i, 28) * Tau, d = r * .48f * Sqrt(Dice(seed * 9 + i, 29)); return (X: d * Cos(a), Y: d * Sin(a), R: .028f + r * (.10f + .06f * Dice(seed * 9 + i, 30)), Turn: Dice(seed * 9 + i, 31) * 6); }).ToArray(); float High(float x, float y)
        {
            float l = Sqrt(x * x + y * y), round = r * (.72f + .10f * Maker.Wave(x / r * 1.7f + seed * 5, y / r * 1.7f, 3310)), h = .020f * Exp(-Pow((l - round) / (r * .14f), 2)); foreach (var b in bites) { float dx = x - b.X, dy = y - b.Y, d = Sqrt(dx * dx + dy * dy), a = Atan2(dy, dx) + b.Turn, edge = b.R * (1 + .10f * Abs(Sin(a * 4.5f))); if (d < edge) h = Min(h, -.021f * Sqrt(1 - d * d / (edge * edge)) + .003f * Abs(Sin(a * 4.5f)) * d / edge); } return h - .045f * S(r * .82f, r, l);
        }
        var m = new Maker(); int n = r > .12f ? 34 : 26; m.Sheet(Callus, (u, v) => { float x = (u * 2 - 1), y = (v * 2 - 1); (x, y) = (x * Sqrt(1 - y * y / 2) * r, y * Sqrt(1 - x * x / 2) * r); return new(x, y, High(x, y)); }, n, n, Vector3.UnitZ, (u, v) => new(v * r * 2, u * r * 2), (u, v) => { float x = (u * 2 - 1) * r, y = (v * 2 - 1) * r; return new(new Vector3(1.15f + 9 * High(x, y)), Math.Clamp(1 + 26 * High(x, y), .35f, 1)); }); return m.Less(.32f);
    }

    /// <summary>The grave. The walls still have the marks of the spade, and nobody has lain in it.</summary>
    private static void Grave_(Maker m)
    {
        const float x = GraveX, z = GraveZ, top = .085f; float Cut(float a, float b, uint seed) => .035f * Maker.Wave(a * 3.2f, b * 1.1f, seed) + .018f * Maker.Wave(a * 9, b * 2.5f, seed); int c = m.Coarse ? 1 : 2;
        foreach (int s in (int[])[-1, 1])
        {
            m.Sheet(Dug, (u, v) => { float q = (u * 2 - 1) * (z + .02f), y = float.Lerp(-Deep - .05f, top, v); return new(s * (x - .02f + .05f * v + Cut(q, y, 3311) * (1 - v * .6f)), y, q); }, 34 * c, 12 * c, new(-s, .2f, 0), (u, v) => new(u * 3.2f, v * 1.3f), (_, v) => new(new Vector3(.62f + .38f * v), .5f + .5f * v));
            m.Sheet(Dug, (u, v) => { float q = (u * 2 - 1) * (x + .02f), y = float.Lerp(-Deep - .05f, top, v); return new(q, y, s * (z - .02f + .05f * v + Cut(q + 9, y, 3312) * (1 - v * .6f))); }, 18 * c, 12 * c, new(0, .2f, -s), (u, v) => new(u * 1.7f, v * 1.3f), (_, v) => new(new Vector3(.62f + .38f * v), .5f + .5f * v));
        }
        // The floor of it, and the earth that has slid down at the south end.
        m.Sheet(Dug, (u, v) => { float q = (v * 2 - 1) * z, o = (u * 2 - 1) * x, h = -Deep; foreach (var (z0, _, t) in Slid) h = Max(h, float.Lerp(-Deep, t, S(z0 - .10f, z0 + .12f, q + .05f * Maker.Wave(o * 2, 1, 3313)))); return new(o, h + .02f + .025f * Maker.Wave(o * 4, q * 4, 3314) + .010f * Maker.Wave(o * 13, q * 13, 3314), q); }, 16 * c, 30 * c, Vector3.UnitY, (u, v) => new(u * 1.7f, v * 3.2f), (_, _) => new(new Vector3(.72f), .75f));
        // Round it lies what was thrown up, a hand high, trodden flat after forty years.
        m.Sheet(Dug, (u, v) => { float a = u * Tau, s = Sin(a), k = Cos(a), box = 1 / Max(Abs(k), Abs(s)), rx = (x - .03f) * k * box, rz = (z - .03f) * s * box, out_ = v * (.42f + .16f * Maker.Wave(k * 2, s * 2, 3315)); var n = Vector2.Normalize(new(k * box * .8f, s * box)); float px = rx + n.X * out_, pz = rz + n.Y * out_; return new(px, Bowl(px, pz) + .03f + (.075f + .03f * Maker.Wave(k * 5, s * 5, 3316)) * Sin(PI * Min(1, v * 1.15f + .10f)) - .06f * S(.75f, 1, v), pz); }, 80 * c, 6 * c, Vector3.UnitY, (u, v) => new(u * 9, v * .5f), (_, v) => new(new Vector3(.95f), 1));
    }
    /// <summary>The rest of it is a heap in the west. When the grave is full, a little of it is left there.</summary>
    private static House Mound(string id, float high) => new(id, (m, _, _) => { int c = m.Coarse ? 1 : 3; m.Sheet(Dug, (u, v) => { float a = u * Tau, r = v; float px = Heap.X + r * 1.05f * Cos(a) * (1 + .12f * Maker.Wave(Cos(a) * 2, Sin(a) * 2, 3317)), pz = Heap.Z + r * 1.55f * Sin(a); return new(px, Bowl(px, pz) - .03f + high * (.52f * Pow(Max(0, 1 - r * r), 1.4f) + .05f * Maker.Wave(px * 3, pz * 3, 3318) * (1 - r)) + .018f * Maker.Wave(px * 11, pz * 11, 3318), pz); }, 34 * c, 9 * c, Vector3.UnitY, (u, v) => new(Cos(u * Tau) * v * 1.1f, Sin(u * Tau) * v * 1.6f), (_, _) => new(new Vector3(1), 1)); }, 4);
    private static readonly House Heaped = Mound("pass-roots-heap", 1), Rest = Mound("pass-roots-rest", .22f);
    /// <summary>The grave when it is full: a long mound, patted with the back of the spade, and in it a twig that has begun to blossom.</summary>
    private static readonly House Full = new("pass-roots-full", (m, _, _) =>
    {
        int c = m.Coarse ? 1 : 3; float High(float x, float z, float r) => Bowl(x, z) - .05f + .50f * Pow(Max(0, 1 - r * r), .62f) + .022f * Maker.Wave(x * 4, z * 4, 3340) * (1 - r) + .014f * Maker.Wave(x * 12, z * 12, 3341) - .03f * Pow(Max(0, Maker.Wave(x * 2.6f, z * 2.2f, 3342)), 2);
        m.Sheet(Dug, (u, v) => { float a = u * Tau, k = Cos(a), l = Sin(a), box = 1 / Pow(Pow(Abs(k), 3) + Pow(Abs(l), 3), 1 / 3f), x = 1.34f * v * k * box * (1 + .05f * Maker.Wave(k * 2, l * 2, 3343)), z = 2.12f * v * l * box * (1 + .04f * Maker.Wave(l * 3, k * 3, 3344)); return new(x, High(x, z, v), z); }, 44 * c, 14 * c, Vector3.UnitY, (u, v) => new(Cos(u * Tau) * v * 1.4f, Sin(u * Tau) * v * 2.2f), (_, _) => new(new Vector3(1.05f), 1));
        if (m.Coarse) return; var foot = new Vector3(.12f, High(.12f, -.9f, .45f) - .04f, -.9f); int n = 0; foreach (var (way, l) in (( Vector3, float)[])[(new(.05f, .40f, .03f), 1), (new(-.10f, .28f, .09f), .7f), (new(.13f, .24f, -.06f), .6f)]) { Vector3[] line = [.. Enumerable.Range(0, 8).Select(i => { float t = i / 7f; return foot + way * t + new Vector3(.02f * Sin(t * 5 + l * 9), 0, .02f * Cos(t * 4 + l * 5)); })]; m.Tube(Wood, line, t => .007f * l * (1.15f - .8f * t), new(.9f, .1f, 1), 7); for (int i = 0; i < 9 * l; i++) { float t = (.35f + .65f * Dice(n, 71)) * 6.99f; var o = Vector3.Normalize(new Vector3(Dice(n, 72) - .5f, Dice(n, 73) - .2f, Dice(n, 74) - .5f)); Flower(m, Vector3.Lerp(line[(int)t], line[(int)t + 1], t - (int)t) + o * .012f, o, .017f, n++); } }
    }, 3);
    private static readonly Vector3 Heap = new(-2.35f, 0, .5f), Head = new(0, 0, -2.25f), Bowls = new(-2.05f, 0, -3.0f), Spade = new(-2.15f, .42f, .9f);
    /// <summary>The spade stands in the heap until somebody takes it. The same root has grown round its handle twice.</summary>
    private static (Vector3 Foot, Vector3 End) Shaft { get { var foot = Spade with { Y = .30f }; return (foot, foot + new Vector3(-.16f, 1.12f, .10f)); } }
    private static readonly House Stuck = new("pass-roots-spade", (m, _, _) => { var (foot, end) = Shaft; m.Log(Looks.Hinoki, foot, end, .019f, .017f, new(.01f, 0, 0), new(.62f, .50f, .40f), .03f, 9); m.Timber(Looks.Hinoki, end - new Vector3(.02f, 0, .07f), end + new Vector3(.02f, .01f, .07f), .034f, .03f, Vector3.UnitX, new(.6f, .48f, .38f)); m.Slab(Looks.Hinoki, foot - new Vector3(-.018f, .10f, .01f), new(.19f, .36f, .035f), 0, new(.55f, .44f, .35f), 6); m.Box(Looks.Iron, new(.19f, .10f, .010f), foot - new Vector3(-.035f, .30f, .02f)); }, 1), Winds = new("pass-roots-spade-root", (m, _, _) => { var (foot, end) = Shaft; m.Tube(Wood, [.. Enumerable.Range(0, 40).Select(i => { float t = i / 39f, a = t * Tau * 2.2f; var p = Vector3.Lerp(foot, end, .05f + .78f * t); float r = .03f + .5f * Exp(-t * 14); return p + new Vector3(Cos(a) * r, -.2f * Exp(-t * 14), Sin(a) * r); })], t => .017f * (1.2f - t), new(.8f, .15f, 0), 8); }, 1);
    private static void Things_(Maker m)
    {
        // The board with the names. A root has lifted it and holds it.
        float y = Bowl(Head.X, Head.Z); m.Timber(Board, Head + new Vector3(0, y - .1f, 0), Head + new Vector3(.05f, y + 1.42f, -.08f), .34f, .045f, Vector3.UnitX, new(1.2f, 1.12f, 1.0f), .003f, default, .008f); if (!m.Coarse)
        {
            Vector3 P(float x, float h) => Head + new Vector3(x + .035f * h, y + h, -.056f * h + .026f); Brushed.Write(m, "約", P(-.055f, 1.36f), new(.11f, 0, 0), new(0, -.11f, .006f), .12f, Ink); Brushed.Write(m, "束", P(-.055f, 1.23f), new(.11f, 0, 0), new(0, -.11f, .006f), .12f, Ink);
            for (int i = 0; i < 19; i++) Brushed.Scrawl(m, P(-.14f + i % 5 * .058f, 1.05f - i / 5 * .20f), new(.040f, 0, 0), new(0, -.040f, .002f), 500 + i * 13, 3, .13f);
            foreach (int s in (int[])[-1, 1]) m.Tube(Wood, [.. Enumerable.Range(0, 14).Select(i => { float t = i / 13f; return Head + new Vector3(s * (.55f - .36f * S(0, .5f, t) - .16f * S(.5f, 1, t)), y - .06f + .75f * t, .10f * Cos(t * 5) * s + .03f); })], t => .034f * (1.15f - t), new(.8f, .2f, 0), 9);
        }
        // A cloth with a knife, and nineteen bowls, clean, in one row from the grave to where she is, as people wait in a row.
        float g = Bowl(Bowls.X, Bowls.Z); m.Sheet(Looks.Hemp, (u, v) => Bowls + new Vector3((u - .5f) * .95f + .03f * Sin(v * 5), g + .030f + .008f * Maker.Wave(u * 5, v * 5, 3319), (v - .5f) * .62f + .02f * Sin(u * 7)), 14, 10, Vector3.UnitY, (u, v) => new(u * .95f, v * .62f), (_, _) => new(.75f, .68f, .58f, 1));
        for (int i = 0; i < 19; i++) { float x = .06f * Dice(i, 35) + .10f * Sin(i * .4f), z = -.62f - .29f * i - .05f * Dice(i, 32); Things.Put(m, Bowls + new Vector3(x, Bowl(Bowls.X + x, Bowls.Z + z) + .004f, z), Dice(i, 33) * 6, b => Things.Bowl(b, Looks.Bowl, .072f, .058f, new Vector3(.85f, .80f, .72f) * (.85f + .25f * Dice(i, 34)))); }
        m.Timber(Looks.Steel, Bowls + new Vector3(.18f, g + .046f, .16f), Bowls + new Vector3(.36f, g + .046f, .10f), .030f, .003f, Vector3.UnitZ, null, 0); m.Timber(Looks.Hinoki, Bowls + new Vector3(.36f, g + .048f, .10f), Bowls + new Vector3(.47f, g + .048f, .065f), .024f, .018f, Vector3.UnitZ, new(.7f, .55f, .42f), .001f);
    }

    /// <summary>Light in the wood. It runs down in the furrows of the roots, and it is all the light there is.</summary>
    private static readonly House Veins = new("pass-roots-sap", (m, _, _) =>
    {
        var all = All_!.Value;
        // Where it has nowhere to run it hangs in drops.
        for (int i = 0; i < 46; i++) { var root = all[24 + i % 26]; float t = .06f + .55f * Dice(i, 38); if (Touch(root.At(t) - new Vector3(0, root.Wide(t) + .5f, 0), Vector3.UnitY, 1.4f) is not { } hit) continue; float r = .010f + .022f * Dice(i, 39) * Dice(i, 40); m.Turned(Sap, hit.At - new Vector3(0, r * 3.0f, 0), [new(0, 0), new(r * .75f, r * .35f), new(r, r), new(r * .7f, r * 2), new(r * .22f, r * 3.4f)], new(1.25f), 9); }
    }, 24) { Throws = false };

    // ---------------------------------------------------------------- what grows

    /// <summary>A young root, one metre long, that comes out of the ground and bends over at its end like a finger. It is drawn as long as it has grown.</summary>
    private static House Young(int k) => new("pass-roots-young" + k, (m, _, _) =>
    {
        Vector3 At(float t) => new(.10f * Sin(t * 4 + k * 2) * t, t - .22f * S(.6f, 1.1f, t) * t, .26f * t * t + .05f * Sin(t * 6 + k)); m.Tube(Pale, [.. Enumerable.Range(0, 19).Select(i => At(i / 18f))], t => .020f * (1.12f - t) + .004f, null, 8, (t, a) => 1 + .10f * Sin(t * 40), k, true);
        for (int i = 0; i < 7; i++) { float t = .30f + .095f * i, a = i * 2.4f + k, l = .16f * (1.1f - t * .7f); var p = At(t); m.Tube(Pale, [p, p + new Vector3(Cos(a) * l * .5f, l * .25f, Sin(a) * l * .5f), p + new Vector3(Cos(a + .3f) * l * .9f, l * .2f, Sin(a + .3f) * l * .9f)], q => .0065f * (1.15f - q), null, 5); }
    }, 1.2f) { Throws = false };
    private static readonly House[] Shoots = [Young(0), Young(1)];
    /// <summary>One of the roots that can close a gap: a metre long, a hand thick at its foot.</summary>
    private static House Rail(int k) => new("pass-roots-bar" + k, (m, _, _) => m.Tube(Wood, [.. Enumerable.Range(0, 21).Select(i => { float t = i / 20f; return new Vector3((.17f * Sin(t * 5 + k * 1.7f) + .06f * Sin(t * 11 + k * 2.9f)) * Sin(PI * Min(1, t * 1.15f)), t, .15f * Sin(t * 6 + k * 2.1f) * Sin(PI * Min(1, t * 1.15f))); })], t => .115f * (1.12f - .72f * t) * (1 + .7f * Exp(-t * 14)) * (.05f + .95f * S(1.0f, .80f, t)), new(.9f, .15f, 0), 11, (t, a) => 1 + .12f * Sin(a * 3 + t * 9), k), 1.2f);
    private static readonly House[] Rails = [Rail(0), Rail(1), Rail(2)];
    /// <summary>A thin root that hangs down, one metre long. It can be cut.</summary>
    private static readonly House Thread = new("pass-roots-thread", (m, _, _) => { m.Tube(Wood, [.. Enumerable.Range(0, 17).Select(i => { float t = i / 16f; return new Vector3(.030f * Sin(t * 7) * t, -t, .026f * Cos(t * 6) * t); })], t => .016f * (1.15f - .75f * t), new(.85f, .3f, 0), 7); for (int i = 0; i < 12; i++) { float t = .15f + .07f * i, a = i * 2.4f, l = .10f; var p = new Vector3(.030f * Sin(t * 7) * t, -t, .026f * Cos(t * 6) * t); m.Tube(Wood, [p, p + new Vector3(Cos(a) * l * .6f, -l * .35f, Sin(a) * l * .6f), p + new Vector3(Cos(a) * l * .8f, -l, Sin(a) * l * .8f)], q => .0045f * (1.1f - q), new(.85f, .1f, 0), 4); } }, 1.2f);

    /// <summary>The hill with the broken trunk, and beside the trunk the one branch that still blossoms.</summary>
    /// <summary>Where the hill has broken off beside the way: clods that still hang together, and thin roots that hang out of the earth.</summary>
    private static void Brim(Maker m)
    {
        for (int i = 0; i < 260; i++)
        {
            float s = float.Lerp(1.6f, 12.5f, Dice(i, 80)); int side = i % 2 * 2 - 1; var on = On(s); var n = On(s + .1f) - on; n = Vector2.Normalize(new(-n.Y, n.X)) * side; Vector2 P(float off) => on + n * (Way_ + off); var top = P(.10f); var q = Seen(top.X, top.Y); if (q.Path < 2.6f && q.Hill - q.Path > 3) continue; float high = q.Hill - .02f, deep = high - q.Path; if (deep < .5f) continue;
            float l = Min(deep * .8f, .25f + .85f * Dice(i, 81) * Dice(i, 82)), sway = Dice(i, 83) * 6; m.Tube(Pale, [.. Enumerable.Range(0, 9).Select(k => { float t = k / 8f; var p = P(.16f - .30f * S(0, .35f, t) + .10f * t * Sin(t * 5 + sway)); var w = On(s + .1f) - on; return new Vector3(p.X + w.X * .9f * Sin(t * 4 + sway) * t, high - .06f - l * t * t - .05f * t, p.Y + w.Y * .9f * Sin(t * 4 + sway) * t); })], t => (.004f + .013f * Dice(i, 84) * Dice(i, 85)) * (1.15f - t), new Vector3(.34f, .26f, .20f) * (.7f + .6f * Dice(i, 86)), 5);
            if (i % 4 == 0) { var c = P(-.10f - .25f * Dice(i, 89)); float r = .06f + .12f * Dice(i, 90); m.Stone(Dug, new(c.X, Seen(c.X, c.Y).Path + r * .25f, c.Y), new(r * 1.4f, r, r * 1.2f), sway, .7f, new(.68f), 10); }
        }
    }
    /// <summary>The grass on the hill, tall on its brim where nobody treads. The woods draw it.</summary>
    public static PlacedPlant[] Grass()
    {
        var all = new List<PlacedPlant>(); int n = 0; for (float x = -25; x < 24; x += .36f) for (float z = -21; z < 23; z += .36f)
        {
            n++; float px = x + .36f * Dice(n, 91), pz = z + .36f * Dice(n, 92); var q = Seen(px, pz); float up = q.Hill - Land; bool open = q.Down < .10f && q.Path > 2.6f; if (open || up < -.13f || Isle.RoadOff(X0 + px, Z0 + pz) < 1.5f || new Vector2(px - StumpX, pz - StumpZ).Length() < 3.9f) continue; bool cut = q.Down < .85f && q.Path > 2.6f; float foot = S(.75f, .05f, up) * S(-.13f, -.05f, up), brim = cut ? 1 : foot, patch = SeededNoise.Value(new Vector2(px / 2.7f, pz / 2.7f), 93);
            if (Dice(n, 94) > .34f + .62f * brim + .55f * S(.48f, .70f, patch) * (1 - brim)) continue; all.Add(new(X0 + px, Z0 + pz) { Height = Level + q.Hill - .03f, Turn = Dice(n, 95), Scale = .60f + .40f * Dice(n, 96) + (cut ? .75f : .55f * brim) * (.5f + .5f * Dice(n, 97)) });
        }
        return [.. all];
    }
    private static readonly House Hill = new("pass-roots-hill", (m, _, _) => { Skin_(m, true); if (m.Coarse) return; Brim(m); }, 21) { Plain = 46 };

    /// <summary>One branch has come out of the broken trunk, on the side of the road, and it blossoms in every season. When she is dead the blossom lies on the hill.</summary>
    private static readonly Lazy<(Vector3 Foot, Vector3[][] Limbs)> Branch = new(() =>
    {
        var foot = (Touch(new(StumpX - 2.2f, Land + 14, StumpZ + 1.0f), -Vector3.UnitY, 15)?.At ?? new(StumpX - 2.2f, Land + 5, StumpZ + 1.0f)) - new Vector3(0, .15f, 0); var all = new List<Vector3[]>(); void Limb(Vector3 from, Vector3 way, float l, int deep, int seed)
        {
            var line = new Vector3[9]; var at = from; for (int i = 0; i < 9; i++) { line[i] = at; way = Vector3.Normalize(way + new Vector3(.34f * Maker.Wave(i * .7f, seed, 3330), .10f + .22f * Maker.Wave(i * .7f, seed, 3331), .34f * Maker.Wave(i * .7f, seed, 3332))); at += way * (l / 8); } all.Add(line); if (deep == 0) return;
            for (int k = 0; k < 3 + deep; k++) { int j = 2 + k * 6 / (3 + deep); float a = seed * 1.7f + k * 2.4f; var side = Vector3.Normalize(Vector3.Cross(way, new(Cos(a), .3f, Sin(a)))); Limb(line[j], Vector3.Normalize(way * .7f + side + new Vector3(0, .25f, 0)), l * (.62f - .04f * k), deep - 1, seed * 7 + k + 1); }
        }
        Limb(foot, Vector3.Normalize(new Vector3(-.55f, .85f, .35f)), 1.9f, 2, 3); return (foot, [.. all]);
    });
    private static readonly Look Petal = new("washi", new Wear(.04f, 0) { Uneven = .3f, Both = true, Tint = new(.95f, .76f, .80f, .3f), Thin = new(.36f, .24f, .26f) });
    private static void Flower(Maker m, Vector3 at, Vector3 up, float size, int k) { var x = Vector3.Normalize(Vector3.Cross(up, new(.3f, .1f, .9f))); var z = Vector3.Cross(x, up); for (int p = 0; p < 5; p++) { float a = p * Tau / 5 + k; Vector3 way = x * Cos(a) + z * Sin(a) + up * .40f, side = z * Cos(a) - x * Sin(a); m.Quad(Petal, at, at + (way * .6f + side * .5f) * size, at + way * size, at + (way * .6f - side * .5f) * size, up, new(1, .92f + .08f * Dice(k, 51), .94f + .06f * Dice(k, 52), 1), default, new(.01f, 0), new(.01f, .01f), new(0, .01f)); } }
    private static House Sprig(bool blossoms) => new(blossoms ? "pass-roots-branch" : "pass-roots-branch-bare", (m, _, _) =>
    {
        var (foot, limbs) = Branch.Value; int n = 0; foreach (var line in limbs) { float l = Vector3.Distance(line[0], line[^1]), r = .010f + .034f * l * l / 3.2f; var here = line.Select(p => p - foot).ToArray(); m.Tube(Wood, here, t => r * (1.1f - .75f * t), new(.9f, .1f, 1), 7); if (!blossoms || l > 1.5f) continue; int many = (int)(l * 46); for (int i = 0; i < many; i++) { float t = (.12f + .88f * Dice(n, 53)) * 7.99f; var p = Vector3.Lerp(here[(int)t], here[(int)t + 1], t - (int)t); var o = Vector3.Normalize(new Vector3(Dice(n, 54) - .5f, Dice(n, 55) - .35f, Dice(n, 56) - .5f)); Flower(m, p + o * .030f, o, .021f + .008f * Dice(n, 57), n++); } }
    }, 2.2f);
    // One root has grown free from pillar to pillar, below the roof. A rope goes over it, and only from a rope one reaches the nineteen threads.
    private static readonly Lazy<Vector3[]> Across = new(() => [.. Enumerable.Range(0, 13).Select(i => { float t = -.14f + 1.28f * i / 12f; var p = Vector3.Lerp(Pillars![2], Pillars[1], t); p.Z -= .55f * Sin(PI * t); return p with { Y = Min(Roof(p.X, p.Z) - .50f, 4.05f) - .85f * Pow(Abs(2 * t - 1), 3) + .06f * Sin(t * 9) }; })]);
    internal static Blade.Beam Bough => new("bough", Middle + Across.Value[6] + new Vector3(0, .15f, 0), Vector3.Normalize(Across.Value[7] - Across.Value[5]), .15f, "the root under the roof");
    internal static Vector3 Tied => Middle + Across.Value[8] - new Vector3(0, .2f, 0);
    private static readonly House Crosses = new("pass-roots-across", (m, _, _) =>
    {
        var line = Across.Value; m.Tube(Wood, line, t => .15f + .10f * Pow(Abs(2 * t - 1), 2), new(.9f, .15f, 0), 12, (t, a) => 1 + .10f * Sin(a * 3 + t * 11), 5);
        for (int i = 0; i < 19; i++)
        {
            float t = 7.0f + i * .115f; var p = Vector3.Lerp(line[(int)t], line[(int)t + 1], t - (int)t); var on = Vector3.Normalize(line[(int)t + 1] - line[(int)t]); var x = Vector3.Normalize(Vector3.Cross(on, Vector3.UnitY)); var y = Vector3.Cross(x, on); float a = i * 2.1f, r = .185f, l = .10f + .12f * Dice(i, 62);
            m.Tube(Petal, [.. Enumerable.Range(0, 11).Select(k => p + (x * Cos(k * Tau / 10) + y * Sin(k * Tau / 10)) * r)], _ => .007f, new(1, .95f, .82f), 4); m.Tube(Petal, [p - y * r, p - y * (r + l * .5f) + on * (.02f * Sin(a)), p - y * (r + l) + on * (.035f * Sin(a)) + x * (.03f * Cos(a))], _ => .006f, new(1, .95f, .82f), 4);
        }
    }, 2);
    private static readonly House Blossom = Sprig(true), Bare_ = Sprig(false), Fallen = new("pass-roots-fallen", (m, _, _) => { var (foot, _) = Branch.Value; for (int i = 0; i < 900; i++) { float a = Dice(i, 58) * Tau, r = 2.8f * Pow(Dice(i, 59), .7f); var p = foot + new Vector3(-.9f + r * Cos(a), 0, .6f + r * Sin(a)); if (Touch(p with { Y = Land + 7 }, -Vector3.UnitY, 9) is not { } hit) continue; float b = Dice(i, 60) * 6, z = .011f + .005f * Dice(i, 61); Vector3 x = Vector3.Normalize(Vector3.Cross(hit.Out, new(Cos(b), .1f, Sin(b)))) * z, y = Vector3.Cross(hit.Out, x) * 1.3f; m.Quad(Petal, hit.At - x + hit.Out * .006f - foot, hit.At - y + hit.Out * .004f - foot, hit.At + x + hit.Out * .007f - foot, hit.At + y + hit.Out * .004f - foot, hit.Out, new(1, .95f, .96f, 1), default, new(.01f, 0), new(.01f, .01f), new(0, .01f)); } }, 4) { Throws = false };

    // ---------------------------------------------------------------- the picture

    private static bool Deep_(Vector3 eye) { var p = eye - new Vector3(X0, Level, Z0); if (p.Y > Land + .4f || p.Y < -2 || Abs(p.X) > 18 || p.Z is < -13 or > 16) return false; var s = Seen(p.X, p.Z); return s.Edge < .5f && (Min(s.Room, Min(s.Hollow, s.Sides)) < .3f || s.Along > 11); }
    /// <summary>So far down that nothing of the day can be seen any more, and nothing up there throws a shadow into it.</summary>
    public static bool Under(Vector3 eye) => Deep_(eye) && Seen(eye.X - X0, eye.Z - Z0).Along > 21;
    /// <summary>The room is seen from within, and from the mouth of the way down.</summary>
    public static bool Shows(Canvas canvas) => Vector3.Distance(canvas.Eye, new(X0, Level + 3, Z0)) < 44;
    /// <summary>Rain does not know the hill, because its shadow has a hole where the way goes down.</summary>
    public static WeatherShelter? Roof(Canvas canvas) => !Deep_(canvas.Eye) ? null : new(new(X0 - 17, Level + 5.6f, Z0 - 13), new(X0 + 17, Level + 6.4f, Z0 + 16));

    /// <summary>The earth that lies in the grave while somebody fills it.</summary>
    internal static readonly House Fills = new("pass-roots-fills", (m, _, _) => { int c = m.Coarse ? 1 : 3; m.Sheet(Dug, (u, v) => { float a = u * Tau, k = Cos(a), l = Sin(a), box = 1 / Pow(Pow(Abs(k), 6) + Pow(Abs(l), 6), 1 / 6f), x = 1.02f * v * k * box, z = 1.78f * v * l * box; return new(x, .10f * Maker.Wave(x * 2.2f, z * 1.9f, 3351) + .025f * Maker.Wave(x * 10, z * 10, 3352), z); }, 40 * c, 14 * c, Vector3.UnitY, (u, v) => new(Cos(u * Tau) * v * 1.1f, Sin(u * Tau) * v * 1.9f), (_, _) => new(new Vector3(1.05f), 1)); }, 3);
    public static IEnumerable<Action> Parts() { yield return () => _ = All_.Value; if (!RootsAhead.Ready) { yield return () => _ = Skin.Value; yield return () => _ = Rough.Value; } foreach (var one in (House[])[Hill, Blossom, Crosses, Heaped, Stuck, Winds, Full, Room.House, Veins, .. Shoots, .. Rails, Thread, Fills]) { yield return () => one.Ahead(); yield return () => one.Ahead(); yield return () => one.Ahead(); } }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        var middle = new Vector3(X0, Level, Z0); float away = Vector3.Distance(canvas.Eye, middle + new Vector3(0, 3, 0)); var here = Matrix4x4.CreateTranslation(middle); bool deep = Deep_(canvas.Eye); Hill.Draw(canvas, here, Under(canvas.Eye) ? RenderPass.Shadow : RenderPass.Both); if (away < 160 && !deep) { var twig = Matrix4x4.CreateTranslation(Branch.Value.Foot) * here; if (Over(w)) { Bare_.Draw(canvas, twig); if (away < 40) Fallen.Draw(canvas, twig, RenderPass.Color); } else Blossom.Draw(canvas, twig); } if (!Shows(canvas)) return;
        var n = Of(w); float beat = Beat(n, canvas.Blend), glow = Homestead.Glow(canvas); var buries = Great.Promise.Buries(w, canvas.Blend); if (Buried(w)) { Full.Draw(canvas, here); Rest.Draw(canvas, here); }
        else if (buries is { } much)
        {
            // What lies in the grave is missing in the heap, and at last the mound comes up over the edge.
            Heaped.Draw(canvas, Matrix4x4.CreateScale(1, 1 - .78f * much, 1) * here, moves: true); if (much > .74f) Full.Draw(canvas, Matrix4x4.CreateScale(1, (much - .74f) / .26f, 1) * here, moves: true);
        }
        else Heaped.Draw(canvas, here);
        Crosses.Draw(canvas, here);
        if (buries == null) { Stuck.Draw(canvas, Buried(w) ? Matrix4x4.CreateTranslation(0, -.20f, 0) * here : here); if (w.Fact("promise.spade") == "" && !Buried(w)) Winds.Draw(canvas, here); } var (told, since) = Great.Promise.Told(w, canvas.Blend); Great.RootsPicture.Blooms(canvas, told, since, since > 999 ? told : Great.Promise.Many[Math.Max(0, Array.IndexOf(Great.Promise.Many, told) - 1)], Buried(w) ? glow * .6f : glow); if (canvas.Scene.Globals is { } shared) shared["sap"] = new(glow * (.04f + .9f * beat), 0, 0, 0); Great.RootsPicture.Ground(canvas, here); Veins.Draw(canvas, here, RenderPass.Color, light: glow * (.05f + .85f * beat));
        // The morning mist lies in every hollow of the land, but not under a roof of roots.
        var p = canvas.Eye - middle; float under = Abs(p.X) < 18 && p.Z is > -13 and < 16 && p.Y < Land + 1.6f && Seen(p.X, p.Z) is var q && q.Edge < .6f ? S(8, 13, Min(q.Room, Min(q.Hollow, q.Sides)) < q.Down ? 20 : q.Along) : 0; if (under > 0 && canvas.Scene.Atmosphere is { } air) canvas.Scene.Atmosphere = air with { Density = air.Density * (1 - .75f * under), SunIntensity = air.SunIntensity * (1 - under), Mist = under > .98f || air.Mist is not { } mist ? null : mist with { Density = mist.Density * (1 - under) } };
        // The light of the sap itself: one place over the hollow, and four among the pillars.
        float night = 1 + .9f * S(0, 1.4f, Abs(w.Hour - 12) - 6); void Shine(Vector3 at, float strong, float range, bool casts) => canvas.Lights.Add(LocalLight.Point(middle + at, new Vector3(1, .47f, .17f) * strong * 1.6f * night * (.06f + beat), range, casts) with { Scatter = .25f }); if (away < 24 || deep) { canvas.Lights.Add(LocalLight.Point(middle + Head + new Vector3(.35f, 1.55f, .85f), new Vector3(1, .74f, .42f) * .16f * night, 2.6f, false)); Shine(new(0, 2.6f, -6.8f), 2.6f, 14, true); Shine(new(8.4f, 2.6f, 1.2f), 1.3f, 9, false); Shine(new(-8.4f, 2.6f, -.8f), 1.3f, 9, false); Shine(new(1.2f, 4.4f, 2.2f), 1.2f, 10, false); Shine(new(-1.8f, 2.2f, 10.8f), .5f, 6, false); }
        // Between two beats the room keeps its shape: along the walls lies a cold violet light, and every pillar stands dark before it.
        if (deep) foreach (var (x, y, z, much) in ((float, float, float, float)[])[(8.2f, 1.9f, 5.2f, 1), (-8.2f, 1.9f, 4.8f, 1), (8.6f, 2.4f, -3.4f, .8f), (-8.6f, 2.4f, -3.8f, .8f), (.4f, 4.2f, 6.2f, .5f)]) canvas.Lights.Add(LocalLight.Point(middle + new Vector3(x, y, z), new Vector3(.72f, .54f, .84f) * much * 2.0f * night * (1 - .45f * Min(1, beat)), 8.5f, false) with { Scatter = .12f, Falloff = 1.3f, Specular = .2f });
        // Whatever grows is as long as it is now.
        List<Instance>[] young = [[], []]; foreach (var s in n.Shoots) if (s.Long > .015f) young[s.Seed & 1].Add(new(Matrix4x4.CreateScale(.45f + .55f * s.Long, s.Long, .45f + .55f * s.Long) * Matrix4x4.CreateScale(s.High) * Matrix4x4.CreateRotationY(s.Turn) * Matrix4x4.CreateTranslation(s.At), Vector4.One)); for (int k = 0; k < 2; k++) Shoots[k].Many(canvas, [.. young[k]], "all");
        List<Instance>[] bars = [[], [], []]; foreach (var (gap, k, at, way, l) in Bars.Value) { float g = Math.Clamp(n.Shut[gap] * 1.25f - .25f * Dice(gap * 20 + k, 41), 0, 1); if (g < .02f) continue; var x = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitX)); var z = Vector3.Cross(x, way); float wide = .35f + .65f * g; var m = new Matrix4x4(x.X * wide, x.Y * wide, x.Z * wide, 0, way.X * l * g, way.Y * l * g, way.Z * l * g, 0, z.X * wide, z.Y * wide, z.Z * wide, 0, at.X, at.Y, at.Z, 1); bars[k % 3].Add(new(m * here, Vector4.One)); } for (int k = 0; k < 3; k++) Rails[k].Many(canvas, [.. bars[k]], "all");
        var threads = new List<Instance>(); for (int i = 0; i < Hung.Value.Length; i++) { var (at, l) = Hung.Value[i]; float left = n.Cut[i] ? .24f : 1, sway = .035f * Sin(canvas.Time * .7f + i * 1.7f); threads.Add(new(Matrix4x4.CreateScale(1, l * left, 1) * Matrix4x4.CreateRotationZ(sway) * Matrix4x4.CreateRotationY(i * 1.3f) * Matrix4x4.CreateTranslation(at) * here, Vector4.One)); if (n.Fell[i] is > 0 and < 1 and var f) threads.Add(new(Matrix4x4.CreateScale(1, l * .74f, 1) * Matrix4x4.CreateRotationZ(1.45f * f * f) * Matrix4x4.CreateTranslation(at with { Y = float.Lerp(at.Y - l * .24f, Bowl(at.X, at.Z) + .06f, f * f) }) * here, Vector4.One)); } Thread.Many(canvas, [.. threads], "all");
    }
}
