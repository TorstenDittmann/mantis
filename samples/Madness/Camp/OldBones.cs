using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>Bones and shells as things, not as a pattern: thigh bones, ribs, joints of a back, coiled and folded shells, plates, jaws and the skull of a swimming lizard. Every one is modelled here and lies about in hundreds.</summary>
internal sealed class OldBones
{
    internal enum Kind { Thigh, Rib, Joint, Coil, Shell, Plate, Jaw, Skull, Hoop, Cut }
    private readonly record struct Piece(Kind Kind, Matrix4x4 At, Vector3 Place, float Size, Vector4 Tone);
    private readonly List<Piece> _pieces = []; private Vector3 _from = new(9999), _looks; private readonly Dictionary<(Kind, int), Instance[]> _shown = [];
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Kind, Mesh[]> Meshes = Stock.Passing(new System.Collections.Concurrent.ConcurrentDictionary<Kind, Mesh[]>());
    public int Count => _pieces.Count;
    public void Clear() { _pieces.Clear(); _shown.Clear(); _from = new(9999); }

    /// <summary>Lay one down. The size is its longest side in metres.</summary>
    public OldBones Lay(Kind kind, Vector3 at, Quaternion turn, float size, float pale = .7f, float dust = .3f)
    {
        _pieces.Add(new(kind, Matrix4x4.CreateScale(size) * Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(at), at, size, new(pale, dust, Maker.Hash(_pieces.Count, 7), 1))); _from = new(9999); return this;
    }

    /// <summary>Every shape about one metre long, lying on X.</summary>
    private static Sculpture Shape(Kind kind)
    {
        static Sculpture Bar(Vector3 a, Vector3 b, float r, float? s = null) => Sculpture.Capsule(a, b, r, s); static Sculpture Ball(Vector3 at, float r) => Sculpture.Sphere(r).Move(at);
        switch (kind)
        {
            case Kind.Thigh or Kind.Cut:
                // A shaft with a slight bend, a head on a neck, and two rolls at the knee.
                var bone = Sculpture.Union(.07f, Sculpture.Path([new(-.36f, 0, 0), new(-.05f, .025f, .01f), new(.36f, 0, 0)], [.062f, .044f, .064f], .02f), Ball(new(-.42f, .045f, .075f), .072f), Ball(new(-.40f, -.02f, -.045f), .062f), Ball(new(.42f, -.01f, .055f), .072f), Ball(new(.42f, -.01f, -.055f), .068f)).Rough(.006f, .05f, 2, 5);
                // One was cut through, as clean as a cheese by a wire.
                return kind == Kind.Cut ? bone.Carve(Sculpture.Box(new(1, 1, 1)).Turn(Turn(Vector3.UnitZ, .34f)).Move(new(.60f, 0, 0))).Carve(Bar(new(-.15f, .020f, .005f), new(.30f, .003f, .004f), .020f)) : bone;
            case Kind.Rib: return Sculpture.Path([new(-.48f, -.10f, 0), new(-.36f, .06f, .01f), new(-.10f, .17f, .02f), new(.20f, .14f, .01f), new(.48f, -.08f, 0)], [.040f, .026f, .024f, .022f, .014f], .03f).Stretch(new(1, 1, 1.5f)).Rough(.004f, .05f, 2, 6);
            case Kind.Joint:
                var joint = Sculpture.Cylinder(.24f, .30f, .05f).Turn(Turn(Vector3.UnitZ, MathF.PI / 2)).Carve(Sculpture.Torus(.30f, .075f).Turn(Turn(Vector3.UnitZ, MathF.PI / 2)), .06f);
                return Sculpture.Union(.05f, joint, Bar(new(0, .20f, .13f), new(0, .34f, .07f), .05f), Bar(new(0, .20f, -.13f), new(0, .34f, -.07f), .05f), Bar(new(-.02f, .34f, 0), new(-.16f, .62f, 0), .055f, .03f), Bar(new(0, .22f, .15f), new(-.08f, .28f, .46f), .045f, .026f), Bar(new(0, .22f, -.15f), new(-.08f, .28f, -.46f), .045f, .026f)).Rough(.012f, .08f, 2, 7);
            case Kind.Coil:
                // Each turn is thicker than the last, and every hand's width a rib runs over it.
                var points = new List<Vector3>(); var radii = new List<float>(); for (int i = 0; i <= 64; i++) { float t = i / 64f, a = t * 2.9f * MathF.Tau, r = .045f * MathF.Exp(t * 2.1f); points.Add(new(MathF.Cos(a) * r, 0, MathF.Sin(a) * r)); radii.Add(r * .33f * (1 + .10f * MathF.Sin(a * 13))); }
                return Sculpture.Path(points.ToArray(), radii.ToArray(), .008f).Stretch(new(1, .8f, 1));
            case Kind.Shell:
                var bowl = Sculpture.Sphere(.5f).Stretch(new(1, .42f, .82f)); return bowl.Within(Sculpture.Below(0).Turn(Turn(Vector3.UnitX, MathF.PI)), .02f).Shift(p => { float a = MathF.Atan2(p.Z, p.X + .42f); return .014f * MathF.Sin(a * 34) * Math.Clamp((p.X + .45f) * 3, 0, 1); }, .015f).Carve(Sculpture.Sphere(.45f).Stretch(new(1, .40f, .82f)));
            case Kind.Plate: return Sculpture.Box(new(1, .10f, .78f), .05f).Within(Sculpture.Cylinder(.52f, 1).Stretch(new(1, 1, .84f)), .06f).Shift(p => .03f * MathF.Abs(MathF.Sin(MathF.Sqrt(p.X * p.X + p.Z * p.Z) * 30)) + .05f * p.X * p.X, .06f).Rough(.02f, .12f, 3, 11);
            case Kind.Jaw or Kind.Skull:
                bool skull = kind == Kind.Skull; var head = skull
                    // A long snout, cheek bones that stand off it, great round eyes that look half ahead, and a lower jaw that hangs a little open.
                    ? Sculpture.Union(.035f, Bar(new(-.38f, .075f, 0), new(-.17f, .10f, 0), .088f, .082f), Bar(new(-.17f, .085f, .028f), new(.47f, .0f, .008f), .062f, .020f), Bar(new(-.17f, .085f, -.028f), new(.47f, 0, -.008f), .062f, .020f), Bar(new(-.20f, .150f, 0), new(.10f, .085f, 0), .026f, .014f),
                            Bar(new(-.43f, .02f, .175f), new(-.20f, .0f, .165f), .030f, .024f), Bar(new(-.20f, 0, .165f), new(.02f, .01f, .080f), .024f, .026f), Bar(new(-.43f, .02f, -.175f), new(-.20f, 0, -.165f), .030f, .024f), Bar(new(-.20f, 0, -.165f), new(.02f, .01f, -.080f), .024f, .026f), Bar(new(-.40f, .10f, .05f), new(-.43f, .02f, .175f), .034f, .028f), Bar(new(-.40f, .10f, -.05f), new(-.43f, .02f, -.175f), .034f, .028f), Bar(new(-.21f, .155f, .055f), new(-.02f, .10f, .070f), .020f, .018f), Bar(new(-.21f, .155f, -.055f), new(-.02f, .10f, -.070f), .020f, .018f))
                        .Carve(Ball(new(-.115f, .075f, .118f), .066f), .012f).Carve(Ball(new(-.115f, .075f, -.118f), .066f), .012f).Carve(Bar(new(-.33f, .12f, .092f), new(-.26f, .13f, .088f), .036f), .012f).Carve(Bar(new(-.33f, .12f, -.092f), new(-.26f, .13f, -.088f), .036f), .012f).Carve(Bar(new(.12f, .075f, .034f), new(.19f, .060f, .030f), .015f), .006f).Carve(Bar(new(.12f, .075f, -.034f), new(.19f, .060f, -.030f), .015f), .006f).Carve(Ball(new(-.49f, .06f, 0), .05f), .02f)
                        .Join(Sculpture.Union(.02f, Bar(new(-.43f, -.055f, .165f), new(.44f, -.085f, .012f), .030f, .017f), Bar(new(-.43f, -.055f, -.165f), new(.44f, -.085f, -.012f), .030f, .017f), Bar(new(-.43f, -.05f, .165f), new(-.40f, .02f, .165f), .026f, .016f), Bar(new(-.43f, -.05f, -.165f), new(-.40f, .02f, -.165f), .026f, .016f)), .004f)
                    : Sculpture.Union(.03f, Bar(new(-.42f, .05f, .20f), new(.44f, 0, .02f), .038f, .026f), Bar(new(-.42f, .05f, -.20f), new(.44f, 0, -.02f), .038f, .026f), Bar(new(-.42f, .05f, .20f), new(-.40f, .17f, .21f), .035f, .02f), Bar(new(-.42f, .05f, -.20f), new(-.40f, .17f, -.21f), .035f, .02f));
                // Teeth, long and short by turns. Some are gone.
                for (int i = 0; i < 13; i++) foreach (float s in (ReadOnlySpan<float>)[1, -1]) { if (Maker.Hash(i, (int)s + (skull ? 3 : 9)) < .2f) continue; float t = i / 12f, x = skull ? -.02f + .46f * t : -.12f + .54f * t, z = s * (skull ? .080f - .062f * t : .145f - .125f * t), y = skull ? .015f - .022f * t : .03f, long_ = (i % 2 == 0 ? .062f : .038f) * (skull ? -1 : 1); head = head.Join(Bar(new(x, y, z), new(x - .012f, y + long_, z * 1.06f), .011f, .003f), .008f); }
                return head.Rough(.006f, .05f, 2, 13);
            default:
                // A pair of ribs that meet at the back: 1 wide and 1 high, on its two feet.
                var rim = new List<Vector3>(); var thick = new List<float>(); for (int i = 0; i <= 28; i++) { var (y, x) = SinCos(MathF.PI * (-.16f + 1.32f * i / 28)); float up = MathF.Max(0, y); rim.Add(new(-x * .49f, .47f + y * .47f, .03f * (1 - up))); thick.Add(.020f + .022f * up); }
                return Sculpture.Path(rim.ToArray(), thick.ToArray(), .02f).Stretch(new(1, 1, 1.5f)).Rough(.008f, .09f, 3, 21);
        }
    }
    private static int Cells(Kind kind) => kind switch { Kind.Skull => 150, Kind.Jaw => 120, Kind.Coil or Kind.Joint => 60, Kind.Hoop => 96, Kind.Shell or Kind.Plate => 44, _ => 64 };

    private static ShaderMaterial Look() => Stock.Of("c03").Surface("camp_bone").CreateMaterial(new PbrMaterial(Vector4.One, 0, .6f) { Scatter = new(.22f, .15f, .08f), ScatterDepth = .006f }, new MaterialState { Blend = MaterialBlend.Opaque });
    /// <summary>Model the kinds that lie here, one at a time.</summary>
    public IEnumerable<int> Model()
    {
        var look = Look(); foreach (var kind in _pieces.Select(p => p.Kind).Append(Kind.Cut).Distinct().ToArray()) if (!Meshes.ContainsKey(kind)) { var shape = Shape(kind); string name = $"bone-{kind}-".ToLowerInvariant(); var near = Casts.Of(name + 0, () => Solid.Sculpted(shape, Cells(kind), parts: 1).Mesh); yield return 0; var plain = Casts.Of(name + 1, () => Solid.Sculpted(shape, Cells(kind) / 3, parts: 1).Mesh); yield return 0; var some = new Mesh(plain.Vertices, plain.Indices) { Shading = look }; Meshes[kind] = [new(near.Vertices, near.Indices) { Shading = look }, some, new(Casts.Of(name + 2, () => Drips.Less(some, 4)) is var far ? far.Vertices : [], far.Indices) { Shading = look }]; foreach (var mesh in Meshes[kind]) mesh.Drawn(); yield return 0; }
    }

    /// <summary>One bone for itself, such as in a hand.</summary>
    public static void One(Scene scene, Kind kind, Matrix4x4 at) { if (Meshes.TryGetValue(kind, out var mesh)) scene.Batches.Add(new(mesh[0], [new(at, new(.40f, .15f, .3f, 1))]) { Id = "bone" }); }
    public void Draw(Scene scene, in Sight sight)
    {
        // What lies close is drawn with all its pores, and what is far away in the dark not at all.
        if (Vector3.DistanceSquared(_from, sight.Eye) > .6f || Vector3.Dot(_looks, sight.Forward) < .97f) { _from = sight.Eye; _looks = sight.Forward; var eye = sight.Eye; var ahead = _looks; _shown.Clear(); foreach (var group in _pieces.Where(p => Meshes.ContainsKey(p.Kind)).Select(p => (p, Far: Vector3.Distance(p.Place, eye) - p.Size)).Where(p => p.Far < 9 + p.p.Size * 45 && Drips.Shows(p.p.Place - eye, ahead, p.p.Size)).GroupBy(p => (p.p.Kind, (p.Far < 1 + p.p.Size * 2.5f ? 0 : p.Far < 2.5f + p.p.Size * 5 ? 1 : 2) + (p.Far < 1.5f + p.p.Size * 7 ? 0 : 3)))) _shown[group.Key] = [.. group.Select(p => new Instance(p.p.At, p.p.Tone))]; }
        foreach (var ((kind, level), list) in _shown) scene.Batches.Add(new(Meshes[kind][level % 3], list) { Id = $"bones-{kind}", Passes = level < 3 ? RenderPass.Color | RenderPass.Shadow : RenderPass.Color });
    }
}
