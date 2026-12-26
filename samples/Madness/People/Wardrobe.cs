using System.Collections.Concurrent;
using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>What grows on a man's face.</summary>
internal enum Beard { None, Stubble, Moustache, Walrus, Short, Full }

/// <summary>Who wears what. Faces are in Art/people/form.py and faces.py.</summary>
/// <param name="Coat">Colour of the canvas, in linear light.</param>
internal sealed record Outfit(string Face, Vector3 Coat, Vector3 Wool)
{
    public Vector3 Legs { get; init; } = new(.050f, .052f, .060f);
    public Vector3 Pelt { get; init; } = new(.075f, .050f, .032f);
    /// <summary>What he has on his head: "hood", "cap" or "helmet". With the last two the hood hangs behind.</summary>
    public string Head { get; init; } = "hood";
    /// <summary>His goggles: "on", "up", or null.</summary>
    public string? Glass { get; init; } = "up";
    /// <summary>His head is one of our own sculpted ones.</summary>
    public bool Gloves { get; init; }
    public Beard Beard { get; init; } = Beard.Stubble;
    public Vector3 Hair { get; init; } = new(.050f, .030f, .018f);
    /// <summary>How grey his hair is.</summary>
    public float Grey { get; init; }
    public string Eyes { get; init; } = "brown";
    public Vector3 Skin { get; init; } = new(.95f, .95f, .95f);
    /// <summary>His size against the others.</summary>
    public float Tall { get; init; } = 1;
    /// <summary>How worn and greasy his clothes are.</summary>
    public float Worn { get; init; } = .6f;

    /// <summary>How dark the reindeer hide of his boots and the frost on his fur are, from 0 for new and bright to 1.</summary>
    public float Dark { get; init; }
    /// <summary>He carries a rucksack with a blanket, a rope and an axe. Its canvas and its blanket have these colours.</summary>
    public (Vector3 Canvas, Vector3 Blanket)? Pack { get; init; }

    private static readonly Vector3 Sand = new(.225f, .165f, .098f), Olive = new(.098f, .098f, .055f), Rust = new(.128f, .074f, .038f), Slate = new(.075f, .092f, .110f), Bone = new(.330f, .285f, .215f), Brown = new(.115f, .070f, .042f),
        Red = new(.145f, .034f, .024f), Blue = new(.040f, .054f, .084f), Oat = new(.360f, .285f, .190f), Green = new(.050f, .066f, .043f), Coal = new(.040f, .038f, .038f), Mustard = new(.200f, .128f, .046f), Umber = new(.056f, .031f, .020f);

    private static readonly Dictionary<string, Outfit> All = new()
    {
        ["dyer"] = new("dyer", new(.088f, .055f, .034f), Oat) { Head = "cap", Glass = "up", Beard = Beard.Short, Hair = new(.10f, .085f, .07f), Grey = .7f, Eyes = "grey" },
        ["danforth"] = new("danforth", Umber, new(.062f, .036f, .015f)) { Head = "cap", Glass = null, Beard = Beard.Stubble, Hair = new(.030f, .018f, .012f), Eyes = "blue", Tall = .985f, Gloves = true, Worn = .35f, Pelt = new(.070f, .044f, .028f), Dark = .45f },
        // The same man on foot in the city and below it: his hood is up, and he carries what they need. Reddish, because the thing in chapter 13 shines green and makes plain brown yellow.
        ["danforth-pack"] = new("danforth", new(.033f, .0225f, .0155f), new(.062f, .036f, .015f)) { Head = "hood", Glass = null, Beard = Beard.Stubble, Hair = new(.030f, .018f, .012f), Eyes = "blue", Tall = .985f, Worn = .8f, Pelt = new(.055f, .034f, .021f), Dark = .75f, Legs = new(.030f, .029f, .031f), Pack = (new(.034f, .025f, .016f), new(.040f, .024f, .021f)) },
        ["lake"] = new("lake", Rust, Coal) { Head = "hood", Glass = null, Beard = Beard.Full, Hair = new(.085f, .036f, .017f), Grey = .25f, Tall = 1.03f, Pelt = new(.045f, .030f, .022f) },
        // The same man in the tent: hood off, and no snow.
        ["lake-table"] = new("lake", Rust, Oat) { Head = "table", Glass = null, Eyes = "lake", Beard = Beard.Full, Hair = new(.040f, .017f, .009f), Grey = .16f, Tall = 1.03f, Pelt = new(.045f, .030f, .022f) },
        ["gedney"] = new("gedney", Sand, Green) { Head = "cap", Glass = "up", Beard = Beard.Moustache, Hair = new(.22f, .085f, .030f), Eyes = "green", Tall = .97f, Gloves = true },
        ["pabodie"] = new("pabodie", Brown, Slate) { Head = "cap", Glass = "up", Beard = Beard.Walrus, Hair = new(.060f, .036f, .022f), Grey = .2f, Tall = 1.01f, Worn = 1, Gloves = true },
        ["atwood"] = new("lean", Bone, Blue) { Head = "hood", Beard = Beard.Short, Hair = new(.15f, .09f, .045f), Eyes = "grey" },
        ["carroll"] = new("danforth", Olive, Red) { Head = "helmet", Glass = "up", Beard = Beard.Moustache, Hair = new(.028f, .018f, .013f), Skin = new(.88f, .84f, .79f) },
        ["ropes"] = new("gedney", Slate, Oat) { Head = "hood", Beard = Beard.Stubble, Hair = new(.12f, .07f, .035f), Eyes = "blue" },
        ["sherman"] = new("pabodie", Sand, Coal) { Head = "cap", Glass = null, Beard = Beard.Short, Hair = new(.05f, .03f, .02f), Eyes = "blue" },
        ["mctighe"] = new("broad", Brown, Green) { Head = "helmet", Glass = "on", Beard = Beard.Stubble, Hair = new(.20f, .07f, .025f), Eyes = "green" },
        ["larsen"] = new("old", Slate, Blue) { Head = "cap", Glass = null, Beard = Beard.Full, Hair = new(.26f, .20f, .13f), Grey = .8f, Eyes = "blue", Tall = 1.02f, Worn = 1 },
        ["moulton"] = new("lean", Brown, Oat) { Head = "helmet", Glass = "on", Beard = Beard.Moustache, Hair = new(.05f, .03f, .018f), Tall = .98f },
        ["fowler"] = new("dyer", Sand, Mustard) { Head = "hood", Beard = Beard.Short, Hair = new(.13f, .07f, .035f), Glass = null, Eyes = "blue" },
        ["mills"] = new("dark", Rust, Oat) { Head = "cap", Glass = null, Beard = Beard.Short, Hair = new(.018f, .014f, .012f), Skin = new(.95f, .92f, .90f), Tall = 1.01f },
        ["boudreau"] = new("broad", Olive, Red) { Head = "cap", Glass = null, Beard = Beard.Full, Hair = new(.028f, .020f, .016f), Tall = 1.035f, Worn = 1 },
        ["orrendorf"] = new("old", Bone, Coal) { Head = "hood", Glass = "up", Beard = Beard.Walrus, Hair = new(.24f, .20f, .16f), Grey = .8f, Eyes = "blue" },
        ["watkins"] = new("gedney", Olive, Red) { Head = "cap", Glass = null, Beard = Beard.None, Hair = new(.09f, .05f, .028f), Tall = .96f, Skin = new(.95f, .95f, .95f) },
        ["douglas"] = new("pabodie", Coal, Blue) { Head = "cap", Glass = null, Beard = Beard.Full, Hair = new(.10f, .08f, .06f), Grey = .5f, Eyes = "grey", Tall = 1.02f },
        ["thorfinnssen"] = new("old", Slate, Coal) { Head = "cap", Glass = null, Beard = Beard.Short, Hair = new(.30f, .24f, .17f), Grey = .6f, Eyes = "blue", Tall = 1.04f },
    };
    public static IEnumerable<string> Names => All.Keys;

    // Who appears in a chapter. Heads and their skins are in memory only where somebody has them, and Art/play.cs and Art/rehearse.cs say when a name is missing.
    private static readonly string[][] Casts =
    [
        ["dyer", "pabodie", "lake", "gedney", "danforth", "sailor-0", "sailor-1", "sailor-2", "sailor-3", "sailor-4", "sailor-5"], ["dyer", "pabodie", "lake", "atwood", "moulton"], ["gedney", "lake", "moulton", "atwood", "fowler", "carroll", "orrendorf", "mills", "danforth"],
        ["gedney", "lake-table", "lake", "atwood", "moulton", "carroll"], ["dyer", "danforth", "pabodie", "ropes", "mctighe", "sherman"],
        ["dyer", "danforth", "ropes", "mctighe", "atwood", "mills", "boudreau", "orrendorf", "carroll", "fowler", "watkins", "moulton", "mechanic-2", "mechanic-3"],
        ["dyer", "danforth"], ["dyer", "danforth"], ["dyer", "danforth"], ["dyer", "danforth", "gedney"], ["lake", "gedney"], ["dyer", "danforth"], ["dyer", "danforth"], ["dyer", "danforth"],
    ];
    /// <summary>The groups of assets that the men of a chapter need.</summary>
    public static IEnumerable<string> Packs(int chapter) => chapter < 1 || chapter > Casts.Length ? [] : Casts[chapter - 1].SelectMany(Groups).Concat(chapter is 8 or 9 or 10 or 12 or 13 ? ["rucksack"] : []).Distinct();
    /// <summary>The groups that one man needs.</summary>
    public static string[] Groups(string id) { var man = Of(id); return ["man-" + man.Face, .. man.Head == "table" ? (string[])["man-table"] : [], .. man.Pack != null ? (string[])["rucksack"] : []]; }

    /// <summary>What somebody wears. Whoever has no clothes of his own, such as a sailor or a mechanic, gets some that are always the same for his name.</summary>
    public static Outfit Of(string id)
    {
        if (All.TryGetValue(id, out var own)) return own; uint h = 2166136261; foreach (char c in id) h = (h ^ c) * 16777619; int number = id.Length > 0 && char.IsDigit(id[^1]) ? id[^1] - '0' : (int)(h % 7);
        string[] faces = ["broad", "lean", "old", "dark", "pabodie", "gedney"]; Vector3[] coats = [Olive, Brown, Slate, Sand, Coal, Rust], wools = [Blue, Oat, Coal, Red, Green, Mustard];
        // Oilskin that was yellow once: soot, oil and salt.
        if (id.StartsWith("sailor", StringComparison.Ordinal)) { coats = [new(.128f, .092f, .052f), Coal, new(.108f, .074f, .044f), Slate, new(.140f, .104f, .062f), new(.090f, .066f, .042f)]; wools = [Blue, new(.200f, .165f, .118f), Coal, new(.095f, .030f, .024f), Green, Slate]; }
        Vector3[] hairs = [new(.10f, .055f, .03f), new(.20f, .13f, .07f), new(.22f, .20f, .18f), new(.018f, .014f, .012f), new(.045f, .03f, .02f), new(.24f, .09f, .03f)];
        int k = number % 6; return new(faces[k], coats[(k + (int)(h % 5)) % 6], wools[(k * 5 + 1) % 6]) { Head = k is 0 or 3 or 4 ? "cap" : "hood", Glass = k == 1 ? "up" : null, Hair = hairs[k], Beard = (Beard)(1 + (k * 2 + 3) % 5), Grey = k == 2 ? .7f : 0, Tall = .97f + .012f * k, Eyes = k % 2 == 0 ? "blue" : "brown", Worn = .9f, Gloves = k is 1 or 4 };
    }
}

/// <summary>
/// Cuts the men out of the rigs of Art/people. Everybody shares one skeleton and its clips, so a man is a choice of parts, a head and some colours.
/// Clothes are one mesh each, and so is all hair of the furs. What two men have in common exists once.
/// </summary>
internal static class Wardrobe
{
    /// <summary>The skeleton and the clips of everybody. Rig space is Y up and faces +Z, with his left at +X.</summary>
    public static readonly SkinnedModel Man = Stock.Core.Rig("people_man");
    private static readonly SkinnedModel[] Levels = [Man, Stock.Core.Rig("people_mid"), Stock.Core.Rig("people_far")];
    // What Lake wears at the dissecting table, from Art/people/table.py.
    private static SkinnedModel Table(int level) => Stock.Of("man-table").Rig(level switch { 0 => "people_table", 1 => "people_table_mid", _ => "people_table_far" });
    public static readonly Bone[] Rest = [.. Man.Bones];
    private static readonly Matrix4x4[] Bind = Worlds(Rest);
    private static readonly Dictionary<string, SurfaceMaps> Looks = Stock.Core.Scene("people_looks").Primitives.ToDictionary(p => p.MaterialName, p => p.Mesh.Maps!);
    /// <summary>A head from numbers: skin, eyes, teeth and brows on the bones of the neck.</summary>
    public static SkinnedModel Skull(string face) => Stock.Of("man-" + face).Rig("people_own_" + face);
    // The skin of a face, from the group of that face.
    private static SurfaceMaps Portrait(string face) => Stock.Of("man-" + face).Scene("people_look_" + face).Primitives.First().Mesh.Maps!;

    private static readonly ConcurrentDictionary<string, WeakReference<SkinPart>> Cloths = [], Furs = [];
    // A man's models live as long as somebody shows them, and go with him.
    private static readonly ConcurrentDictionary<(string Id, int Hairs), WeakReference<SkinnedModel>> Heads = []; private const int Self = -1;
    private static T? Kept<Key, T>(ConcurrentDictionary<Key, WeakReference<T>> all, Key key) where Key : notnull where T : class => all.TryGetValue(key, out var weak) && weak.TryGetTarget(out var one) ? Stay(one, key is ValueTuple<string, int> { Item2: 0 or 1 }) : null;
    // But what a chapter has shown once stays until the next one, or the look ahead behind its page would sew for nothing. One man with all his hairs is a hundred megabytes, so of those whom nobody saw ahead only the last few stay.
    private static readonly ConcurrentDictionary<object, byte> Stays = []; private static readonly List<object> Closely = []; private const int Few = 4;
    /// <summary>Is somebody looking ahead behind the page?</summary>
    public static bool Early { get; set; }
    private static T Stay<T>(T one, bool close) where T : class
    {
        if (MantisProject.Work.Light) return one; if (!close || Early) { Stays.TryAdd(one, 0); return one; } if (Stays.ContainsKey(one)) return one;
        lock (Closely) if (Closely.Count == 0 || Closely[^1] != (object)one) { Closely.Remove(one); Closely.Add(one); if (Closely.Count > Few) Closely.RemoveAt(0); } return one;
    }

    /// <summary>The bones and every shape of a face or a rucksack, on a single triangle. It is enough to move a man who is not seen from near.</summary>
    public static readonly SkinnedModel Sketch = new([new SkinPart("sketch", new Mesh(new Vertex[3], [0, 1, 2]), [0], [Matrix4x4.Identity], [.. Enumerable.Repeat(new SkinWeights(0, 0, 0, 0, Vector4.UnitX), 3)], [.. Stock.Core.Rig("people_head_shapes").Morphs.Concat(["swing", "heave", "kick"]).Select(n => new MorphTarget(n, new Vector3[3], new Vector3[3]))])], Rest, []);

    /// <summary>Lake at the table: his clips, and the scalpel and the forceps in his hands. From Art/people/lakeacts.py.</summary>
    public static readonly SkinnedModel Work = Stock.Core.Rig("people_lake_acts");

    /// <summary>Is there everything that this man is made of? If not, it begins to load.</summary>
    public static bool Here(string id) { bool all = true; foreach (string group in Outfit.Groups(id)) all &= Stock.Here(group); return all; }
    /// <summary>Where his eyes are in his head, or null while his head is on its way.</summary>
    public static (Vector3 L, Vector3 R)? Eyes(string id) { if (!Here(id)) return null; var head = Skull(Outfit.Of(id).Face); return (head.Bones[head.FindBone("eye_l")].Translation, head.Bones[head.FindBone("eye_r")].Translation); }

    public static int Bone(string name) => Man.FindBone(name);

    /// <summary>Every bone in the space of the rig.</summary>
    public static Matrix4x4[] Worlds(ReadOnlySpan<Bone> bones) { var to = new Matrix4x4[bones.Length]; Worlds(bones, to); return to; }
    public static void Worlds(ReadOnlySpan<Bone> bones, Span<Matrix4x4> to)
    {
        for (int i = 0; i < bones.Length; i++) { var b = bones[i]; var own = Matrix4x4.CreateFromQuaternion(b.Rotation) * Matrix4x4.CreateTranslation(b.Translation); if (b.Scale != Vector3.One) own = Matrix4x4.CreateScale(b.Scale) * own; to[i] = b.Parent < 0 ? own : own * to[b.Parent]; }
    }
    private static Matrix4x4 Undo(in Matrix4x4 m) => Matrix4x4.Invert(m, out var n) ? n : throw new InvalidDataException("A bone of a man has no size.");

    /// <summary>One mesh out of several, whose joints are the bones of <see cref="Man"/>.</summary>
    private static SkinPart Join(string name, params ReadOnlySpan<(SkinnedModel Of, string Part)> parts)
    {
        var vertices = new List<Vertex>(); var indices = new List<uint>(); var weights = new List<SkinWeights>();
        foreach (var (of, called) in parts)
        {
            var part = of.Parts.First(p => p.Name == called); int[] to = [.. part.Palette.Select(b => Bone(of.Bones[b].Name))]; uint first = (uint)vertices.Count; vertices.AddRange(part.Mesh.Vertices.AsSpan());
            var ways = part.Mesh.Indices!; var corners = Room(indices, ways.Length); for (int i = 0; i < corners.Length; i++) corners[i] = first + ways[i];
            SkinWeights[] bones = [.. part.Influences]; var held = Room(weights, bones.Length); for (int i = 0; i < held.Length; i++) { var w = bones[i]; held[i] = new(to[w.A], to[w.B], to[w.C], to[w.D], w.Weights); }
            if (called == "gloves") Cuffs(vertices, indices, weights, (int)first);
        }
        return Tight(name, new Mesh([.. vertices], [.. indices]), System.Runtime.InteropServices.CollectionsMarshal.AsSpan(weights));
    }
    // Room for so many more. Adding a hundred thousand one after the other takes a browser many times as long.
    private static Span<T> Room<T>(List<T> list, int more) { int from = list.Count; System.Runtime.InteropServices.CollectionsMarshal.SetCount(list, from + more); return System.Runtime.InteropServices.CollectionsMarshal.AsSpan(list)[from..]; }
    // The knitted gloves end just behind the wrist, and a bent hand showed a hole before the sleeve. Each gets a cuff that goes on into the sleeve.
    private static void Cuffs(List<Vertex> points, List<uint> order, List<SkinWeights> weights, int first)
    {
        const int Rings = 4; const float Long = .115f; var one = new Dictionary<Vector3, int>(Same.Keys); int At(uint i) { one.TryAdd(points[(int)i].Position, (int)i); return one[points[(int)i].Position]; }
        var edges = new Dictionary<(int, int), int>(Same.Keys); int from = order.FindIndex(i => i >= first);
        for (int i = from; i < order.Count; i += 3) for (int k = 0; k < 3; k++) { var edge = (At(order[i + k]), At(order[i + (k + 1) % 3])); edges[edge] = edges.GetValueOrDefault(edge) + 1; }
        var open = edges.Keys.Where(e => !edges.ContainsKey((e.Item2, e.Item1))).ToArray();
        foreach (string side in (string[])["l", "r"])
        {
            int arm = Bone("lowerarm_" + side); Vector3 hand = Bind[Bone("hand_" + side)].Translation, way = Vector3.Normalize(Bind[arm].Translation - hand); var across = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitZ)); var up = Vector3.Cross(way, across);
            var rim = open.Where(e => Vector3.Distance(points[e.Item1].Position, hand) < .12f && Vector3.Dot(points[e.Item1].Position - hand, way) > .02f).ToArray(); var rows = new Dictionary<int, int>();
            foreach (int i in rim.SelectMany(e => (int[])[e.Item1, e.Item2]).Distinct().ToArray())
            {
                var point = points[i]; float far = Vector3.Dot(point.Position - hand, way); var out_ = point.Position - hand - way * far; float round = out_.Length(), turn = Atan2(Vector3.Dot(out_, up), Vector3.Dot(out_, across)); out_ /= round; rows[i] = points.Count;
                for (int k = 0; k <= Rings; k++)
                {
                    float t = k / (float)Rings; points.Add(point with { Position = hand + way * (far + Long * t) + out_ * (round * (1 + .10f * t)), Normal = k == 0 ? point.Normal : out_, UV = new(turn * round, far + Long * t) });
                    weights.Add(k == 0 ? weights[i] : new(arm, arm, arm, arm, new(1, 0, 0, 0)));
                }
            }
            foreach (var (a, b) in rim) for (int k = 0; k < Rings; k++) { uint p = (uint)(rows[a] + k), q = (uint)(rows[b] + k); order.AddRange([q, p, p + 1, q, p + 1, q + 1]); }
        }
    }
    // Weights name bones. Keep only the joints that are in use.
    private static SkinPart Tight(string name, Mesh mesh, ReadOnlySpan<SkinWeights> weights, params MorphTarget[] shapes)
    {
        var used = new bool[Rest.Length]; foreach (var w in weights) { used[w.A] = true; if (w.Weights.Y > 0) used[w.B] = true; if (w.Weights.Z > 0) used[w.C] = true; if (w.Weights.W > 0) used[w.D] = true; }
        int[] joints = [.. Enumerable.Range(0, used.Length).Where(i => used[i])]; var place = new int[Rest.Length]; for (int i = 0; i < joints.Length; i++) place[joints[i]] = i;
        var own = new SkinWeights[weights.Length]; for (int i = 0; i < own.Length; i++) { var w = weights[i]; own[i] = new(place[w.A], place[w.B], place[w.C], place[w.D], w.Weights); }
        return new(name, mesh, joints, [.. joints.Select(j => Undo(Bind[j]))], own, shapes);
    }
    private const float Chest = 1.43f;
    /// <summary>What a man sees of himself when he looks down: his clothes without the hood, the shoulders and the arms.</summary>
    public static SkinnedModel Below(string id)
    {
        if (Kept(Heads, (id, Self)) is { } known) return known; string[] gone = ["upperarm", "lowerarm", "hand", "thumb", "index", "middle", "ring", "pinky", "neck", "head"]; var parts = new List<SkinPart>();
        // His own torch is an arm's length away and would make brown cloth glow, so he sees himself darker than others see him.
        var own = Outfit.Of(id); own = own with { Coat = own.Coat * .45f, Legs = own.Legs * .45f, Wool = own.Wool * .45f, Dark = MathF.Max(own.Dark, .6f) };
        var man = Outfit.Of(id); var furs = new List<SkinPart>(); if (man.Head != "table") foreach (int _ in Fur(man, 1, furs, read: true)) { } foreach (var part in (SkinPart[])[With(Cloth(man, 0), Dress(own)), .. furs.Select(f => With(f, Pelt(man)))])
        {
            // Cut straight across the chest, so that the edge is one line, and leave out the arms.
            bool[] arm = [.. part.Influences.Select(w => gone.Any(Rest[part.Palette[w.A]].Name.StartsWith))]; var made = new List<Vertex>(part.Mesh.Vertices.Select(Flat)); var weigh = new List<SkinWeights>(part.Influences.Select((w, i) => Calm(part, w, part.Mesh.Vertices[i].Position.Y))); var keep = new List<uint>(); var all = part.Mesh.Indices!;
            uint Edge(uint low, uint high) { var (p, q) = (made[(int)low], made[(int)high]); float t = (Chest - p.Position.Y) / (q.Position.Y - p.Position.Y); made.Add(p with { Position = Vector3.Lerp(p.Position, q.Position, t), Normal = Vector3.Normalize(Vector3.Lerp(p.Normal, q.Normal, t)), Color = Vector4.Lerp(p.Color, q.Color, t), UV = Vector2.Lerp(p.UV, q.UV, t) }); weigh.Add(weigh[(int)low]); return (uint)made.Count - 1; }
            for (int i = 0; i < all.Length; i += 3)
            {
                uint x = all[i], y = all[i + 1], z = all[i + 2]; if (arm[x] || arm[y] || arm[z]) continue; /* The trousers end under the hem, so that no knee comes through the coat. */ if (made[(int)x] is { Color.W: >= .125f and < .25f } && MathF.Max(made[(int)x].Position.Y, MathF.Max(made[(int)y].Position.Y, made[(int)z].Position.Y)) > .73f) continue; if (Lining(made[(int)x], made[(int)y], made[(int)z])) continue; bool X = made[(int)x].Position.Y < Chest, Y = made[(int)y].Position.Y < Chest, Z = made[(int)z].Position.Y < Chest; int below = (X ? 1 : 0) + (Y ? 1 : 0) + (Z ? 1 : 0); if (below == 0) continue; if (below == 3) { keep.AddRange([x, y, z]); continue; }
                // Turn it until the corner that is alone on its side comes first.
                while (X == Y || X == Z) { (x, y, z) = (y, z, x); (X, Y, Z) = (Y, Z, X); } if (X) keep.AddRange([x, Edge(x, y), Edge(x, z)]); else { uint one = Edge(y, x), two = Edge(z, x); keep.AddRange([one, y, z, one, z, two]); }
            }
            if (keep.Count > 0) parts.Add(new(part.Name, new Mesh([.. made], [.. keep]) { Shading = part.Mesh.Shading }, [.. part.Palette], [.. part.Palette.Select(j => Undo(Bind[j]))], [.. weigh]));
        }
        var whole = new SkinnedModel([.. parts], Rest, []).Drawn(); Heads[(id, Self)] = new(whole); return Stay(whole, false);
        // The hem is turned in and up. Nobody sees that from above, but a thigh pushes it through the cloth in front of it as a black hole.
        static bool Lining(in Vertex a, in Vertex b, in Vertex c) { var n = Vector3.Cross(b.Position - a.Position, c.Position - a.Position); return a is { Color.W: < .125f, Position.Y: > .68f and < .76f } && MathF.Max(a.Position.Y, MathF.Max(b.Position.Y, c.Position.Y)) > .70f && n.X * a.Position.X + n.Z * a.Position.Z < 0; }
        // The fold in the middle of his coat stands five centimetres off it. From the side that is cloth, but from above it is a stiff ridge between his knees that his torch burns white.
        static Vertex Flat(Vertex v)
        {
            float x = MathF.Abs(v.Position.X), y = v.Position.Y, over = v.Position.Z - .150f; if (over <= 0 || x > .20f || y is < .60f or > 1.01f) return v;
            float much = Smooth((.20f - x) / .13f) * Smooth((1.01f - y) / .12f) * Smooth((y - .60f) / .05f), left = 1 - .78f * much; return v with { Position = v.Position with { Z = .150f + over * left }, Normal = Vector3.Normalize(v.Normal with { Z = v.Normal.Z / left }) };
            static float Smooth(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
        }
        // Close below the belt a raised thigh folds the coat over itself, and from above one would look into the fold. There it stays with the hips.
        static SkinWeights Calm(SkinPart part, SkinWeights w, float y)
        {
            float stay = Math.Clamp((y - .62f) / .30f, 0, 1); stay = stay * stay * (3 - 2 * stay); int hips = part.Palette.ToList().IndexOf(Bone("pelvis")); if (stay <= 0 || hips < 0) return w; Span<int> of = [w.A, w.B, w.C, w.D]; Span<float> much = [w.Weights.X, w.Weights.Y, w.Weights.Z, w.Weights.W]; float moved = 0; int low = 0;
            for (int k = 0; k < 4; k++) if (Rest[part.Palette[of[k]]].Name.StartsWith("thigh")) { moved += much[k] * stay; much[k] *= 1 - stay; } if (moved <= 0) return w;
            for (int k = 0; k < 4; k++) if (of[k] == hips && much[k] > 0) { low = k; break; } else if (much[k] < much[low]) low = k; if (of[low] != hips) { moved += much[low]; of[low] = hips; much[low] = 0; } much[low] += moved; return new(of[0], of[1], of[2], of[3], new(much[0], much[1], much[2], much[3]));
        }
    }
    // What comes out of the rigs is read again for the next man, so a model that will be let go of takes a copy.
    private static Mesh Own(Mesh mesh) => new([.. mesh.Vertices], [.. mesh.Indices!]);
    private static Mesh With(Mesh mesh, ShaderMaterial look) => new(mesh.Vertices, mesh.Indices) { Shading = look };
    private static SkinPart With(SkinPart part, ShaderMaterial look) => part.With(look);

    // ---- Clothes

    private static string[] Pieces(Outfit man) { if (man.Head == "table") return ["sweater", "collar", "apron", "lower"]; var all = new List<string> { "clothes", "wool", man.Gloves ? "gloves" : "mittens" }; if (man.Head == "hood") all.Add("hood_up"); else { all.Add("hood_down"); all.Add(man.Head); } if (man.Glass != null) all.Add(man.Glass == "up" && man.Head != "hood" ? "goggles_" + man.Head : "goggles_" + man.Glass); return [.. all]; }
    private static SkinPart Cloth(Outfit man, int level) { var made = new List<SkinPart>(); foreach (int _ in Cloth(man, level, made)) { } return made[0]; }
    private static IEnumerable<int> Cloth(Outfit man, int level, List<SkinPart> to)
    {
        string[] pieces = Pieces(man); string key = $"{level}:{string.Join('+', pieces)}"; if (Kept(Cloths, key) is { } known) { to.Add(known); yield break; }
        var whole = Join("cloth", [.. pieces.Select(p => (man.Head == "table" ? Table(level) : Levels[level], p))]); yield return 0; var piece = Loose(whole.Mesh); yield return 0; var made = Pockets(whole, piece); Cloths[key] = new(made); to.Add(Stay(made, false));
    }
    // Which loose piece of a mesh every point belongs to, by one of its points.
    private static int[] Loose(Mesh mesh)
    {
        var points = mesh.Vertices; var order = mesh.Indices!; var piece = new int[points.Length]; for (int i = 0; i < piece.Length; i++) piece[i] = i; int Of(int i) { while (piece[i] != i) i = piece[i] = piece[piece[i]]; return i; }
        var same = Same.First(points); for (int i = 0; i < points.Length; i++) if (same[i] != i) piece[Of(i)] = Of(same[i]);
        for (int i = 0; i < order.Length; i += 3) { int a = Of((int)order[i]); piece[Of((int)order[i + 1])] = a; piece[Of((int)order[i + 2])] = a; }
        for (int i = 0; i < piece.Length; i++) piece[i] = Of(i); return piece;
    }
    // The pockets came out of Blender inside out, so they were black. They are the small loose pieces on the front of the coat that look into it.
    private static SkinPart Pockets(SkinPart part, int[] piece)
    {
        var points = part.Mesh.Vertices; var order = part.Mesh.Indices!; var (low, high, way) = (new Vector3[points.Length], new Vector3[points.Length], new Vector3[points.Length]); for (int i = 0; i < points.Length; i++) if (piece[i] == i) (low[i], high[i]) = (new(9), new(-9));
        for (int i = 0; i < points.Length; i++) { int of = piece[i]; var p = points[i].Position; low[of] = Vector3.Min(low[of], p); high[of] = Vector3.Max(high[of], p); way[of] += points[i].Normal; }
        var turned = new bool[points.Length]; bool any = false; for (int i = 0; i < points.Length; i++) if (piece[i] == i) { var (l, h) = (low[i], high[i]); any |= turned[i] = l.Y > .55f && h.Y < 1.45f && l.Z > 0 && h.X - l.X < .17f && h.Y - l.Y < .20f && Min(Abs(l.X), Abs(h.X)) > .03f && Max(Abs(l.X), Abs(h.X)) < .22f && way[i].Z < 0; }
        if (!any) return part; var made = new Vertex[points.Length]; for (int i = 0; i < made.Length; i++) made[i] = turned[piece[i]] ? points[i] with { Normal = -points[i].Normal } : points[i]; uint[] ways = [.. order]; for (int i = 0; i < ways.Length; i += 3) if (turned[piece[ways[i]]]) (ways[i + 1], ways[i + 2]) = (ways[i + 2], ways[i + 1]);
        return new(part.Name, new Mesh(made, ways), [.. part.Palette], [.. part.Palette.Select(j => Undo(Bind[j]))], [.. part.Influences]);
    }

    /// <summary>The cloth of the men in a colour, for what else is made of canvas.</summary>
    public static ShaderMaterial Canvas(Vector3 colour)
    {
        var weaves = Looks["weaves"]; return Stock.Core.Surface("people_cloth").CreateMaterial(new PbrMaterial(Vector4.One, 0, .85f), new MaterialState { Blend = MaterialBlend.Opaque }).With("coat", new Vector4(colour, 1)).With("weaves", weaves.BaseColor!).With("reliefs", weaves.MetallicRoughness!);
    }

    // The rucksack from Art/people/pack.py. "heave" throws it up a little, "swing" takes the rope to his left and "kick" away from him.
    private static SkinPart Burden(int level, ShaderMaterial look)
    {
        var part = Join("pack", (Stock.Of("rucksack").Rig(level switch { 0 => "people_pack", 1 => "people_pack_mid", _ => "people_pack_far" }), "pack")); if (level > 1) return With(part, look); var points = part.Mesh.Vertices;
        static float Loose(Vertex v) { float a = v.Color.W * 8; return Math.Clamp((a - Floor(a) - .02f) / .9f, 0, 1); }
        MorphTarget Shape(string name, Func<Vertex, Vector3> move) => new(name, Array.ConvertAll(points, v => move(v)));
        return new(part.Name, With(part.Mesh, look), [.. part.Palette], [.. part.Palette.Select(j => Undo(Bind[j]))], [.. part.Influences],
            [Shape("heave", v => new(0, .04f * Smooth((-.13f - v.Position.Z) / .07f), 0)), Shape("swing", v => new(.11f * Loose(v), .02f * Loose(v), 0)), Shape("kick", v => new Vector3(0, .05f, -.12f) * Loose(v) * Loose(v))]);
    }

    /// <summary>Hair of the furs, near or from some metres away. The sway of a vertex that is fur says how long its hair is.</summary>
    private static IEnumerable<int> Fur(Outfit man, int level, List<SkinPart> to, bool read = false)
    {
        string[] pieces = [.. Pieces(man).Where(p => p is "clothes" or "mittens" or "hood_up" or "hood_down" or "helmet")]; string key = $"{level}:{string.Join('+', pieces)}"; bool own = read && MantisProject.Work.Light && !MantisProject.Work.Alone /* another thread may let go of it at any moment */; if (!own && Kept(Furs, key) is { } known && !(read && known.Mesh.CpuCopyDropped)) { to.Add(known); yield break; }
        var source = Join("fur", [.. pieces.Select(p => (Man, p))]); var strands = new List<HairStrand>(); var of = new List<int>(); yield return 0; var near = new Near(source.Mesh.Vertices); yield return 0;
        static float Long(Vertex v) { float a = v.Color.W * 8; return (int)a == 5 ? Math.Clamp((a - 5.02f) / .9f, 0, 1) : 0; }
        foreach (var root in HairStrands.Scatter(source.Mesh, 23000, 7, v => Long(v) is var l && l < .1f ? 0 : l < .35f ? .18f : l < .7f ? .5f : 1))
        {
            int at = near.At(root.Position); var v = source.Mesh.Vertices[at]; float size = Long(v), r = root.Random, q = Part(r * 91.7f), z = Part(r * 37.3f), y = Part(r * 13.9f); bool ruff = size > .7f;
            float length = (ruff ? .050f : size > .35f ? .026f : .0085f) * (.55f + .7f * q); Vector3 n = root.Normal, down = -Vector3.UnitY; var stray = new Vector3(q - .5f, z - .5f, y - .5f);
            // The fur of a ruff lies outward and a little back from the face, and all of it leans one way. On cuffs and mittens it lies towards the hand or the foot.
            var lean = Vector3.Cross(Vector3.UnitZ, n) is var l && l.LengthSquared() > .01f ? Vector3.Normalize(l) : Vector3.UnitX; float wave = Noise(root.Position * 34) - .5f;
            var way = ruff ? Vector3.Normalize(n * .8f + stray * .22f + lean * (.55f + 1.2f * wave) + new Vector3(0, -.12f, v.Position.Z > .05f ? .15f : -.25f)) : Vector3.Normalize(n * (size > .35f ? .55f : .35f) + down * .75f + lean * (.7f * wave) + stray * .25f); int joints = ruff ? 5 : 3; var points = new Vector3[joints + 1];
            // Breath freezes on the hairs around the mouth, and on the others there is hardly any rime.
            float rime = ruff ? .22f * z + 1.1f * Smooth((.165f - Vector3.Distance(root.Position, new(0, 1.60f, .15f))) / .09f) : .35f;
            // It rises from the skin, bends over and curls in at its tip.
            for (int k = 0; k <= joints; k++) { float t = k / (float)joints; points[k] = root.Position - n * .002f + way * (length * t) + (lean * (.30f + .5f * wave) + down * (ruff ? .22f : .30f) - n * .30f + stray * .10f) * (length * t * t); }
            strands.Add(new(points, (ruff ? .00046f : .00046f) * (.7f + .6f * z)) { Root = new(r, 0, ruff ? 1 : .35f), Tip = new(r, rime, ruff ? 1 : .35f) }); of.Add(at); if (strands.Count % 4000 == 0) yield return 0;
        }
        yield return 0; Clump(strands, .0105f, .80f); yield return 0; SkinPart? made = null; foreach (var step in Hair("fur", strands, of, source, level, 0)) { made = step; yield return 0; } if (!own) Furs[key] = new(Stay(made!, false)); to.Add(made!); yield return 0;
    }
    private static float Part(float x) => x - Floor(x);
    private static float Noise(Vector3 p) { float x = Sin(p.X * 1.7f + 1.3f * Sin(p.Y * 1.1f)) + Sin(p.Y * 1.9f + 1.7f * Sin(p.Z * .9f)) + Sin(p.Z * 1.6f + 1.5f * Sin(p.X * 1.2f)); return .5f + x / 6; }

    // Hair follows the skin it grows on: each strand takes the weights of the point below it, and the way that point goes in every shape of the face.
    private static IEnumerable<SkinPart?> Grow(string name, List<HairStrand> strands, List<int> of, SkinPart skin, int segments, (string Name, Vector3[] Moves)[] shapes)
    {
        const int Sides = 3, Some = 1500; SkinWeights[] skins = [.. skin.Influences]; int points = 0, corners = 0; foreach (var hair in strands) { int rings = (segments > 0 ? segments : hair.Points.Length - 1) + 1; points += rings * Sides; corners += (rings - 1) * Sides * 6; }
        var vertices = new Vertex[points]; var ways = new uint[corners]; var weights = new SkinWeights[points]; var root = new int[points]; var look = new PbrMaterial(Vector4.One, 0, .5f); int at = 0, way = 0;
        for (int from = 0; from < strands.Count; from += Some)
        {
            var some = strands.GetRange(from, Math.Min(Some, strands.Count - from)); var part = HairStrands.Build(some, look, 1, segments, Sides); look = part.Material ?? look; part.Vertices.CopyTo(vertices, at); foreach (uint i in part.Indices!) ways[way++] = i + (uint)at; int first = at;
            for (int i = 0; i < some.Count; i++)
            {
                int ends = at + ((segments > 0 ? segments : some[i].Points.Length - 1) + 1) * Sides, below = of[from + i]; var w = skins[below]; var own = new SkinWeights(skin.Palette[w.A], skin.Palette[w.B], skin.Palette[w.C], skin.Palette[w.D], w.Weights); while (at < ends) { root[at] = below; weights[at++] = own; }
            }
            if (at - first != part.VertexCount) throw new InvalidDataException("Strands and their roots do not match."); yield return null;
        }
        var targets = new List<MorphTarget>(); foreach (var (shape, moves) in shapes) { var own = new Vector3[at]; float most = 0; for (int i = 0; i < at; i++) { var m = moves[root[i]]; own[i] = m.LengthSquared() < 2.5e-7f ? default : m; most = Max(most, own[i].LengthSquared()); } if (most > 4e-6f) targets.Add(new(shape, own, new Vector3[at])); yield return null; }
        yield return Tight(name, new Mesh(vertices, ways) { Material = look }, weights, [.. targets]);
    }

    /// <summary>
    /// Hair at a level of detail: fewer and thicker hairs from farther away, so that none of them is thinner than a dot of the picture, over locks as thick as
    /// a finger, so that nobody sees through a beard.
    /// </summary>
    private static readonly float[] Keep = [1, .30f, .07f, .025f], Pelts = [1, .35f, .11f, .025f];
    private static IEnumerable<SkinPart?> Hair(string name, List<HairStrand> strands, List<int> of, SkinPart skin, int level, float lock_, (string, Vector3[])[]? shapes = null)
    {
        var all = new List<HairStrand>(); var roots = new List<int>(); bool fur = name == "fur"; float keep = fur ? Pelts[level] : Keep[level], wider = fur ? Pow(keep, .72f) : keep;
        for (int i = 0; i < strands.Count; i++)
        {
            if (i % 4000 == 3999) yield return null; var hair = strands[i]; float share = (float)(i * .6180339887498949 % 1);
            if (share < keep) { all.Add(hair with { Width = hair.Width / wider, Root = hair.Root with { Z = level > 1 ? 1 : 0 }, Tip = hair.Tip with { Z = level > 1 ? 1 : 0 } }); roots.Add(of[i]); }
            // The locks end before the hairs do.
            if (level > 0 && lock_ > 0 && share > .5f && share < .5f + Math.Clamp(420f / strands.Count, 0, .4f)) { var points = new Vector3[hair.Points.Length]; for (int k = 0; k < points.Length; k++) { float at = k * .78f; int low = Math.Min((int)at, points.Length - 2); points[k] = Vector3.Lerp(hair.Points[low], hair.Points[low + 1], at - low); } all.Add(new(points, lock_ * (.7f + .6f * hair.Root.X)) { Root = new(hair.Root.X * .5f, 0, 1), Tip = new(hair.Root.X * .5f, hair.Tip.Y * .5f, 1) }); roots.Add(of[i]); }
        }
        yield return null; foreach (var step in Grow(name, all, roots, skin, level switch { 0 => 0, 1 => 3, _ => 2 }, shapes ?? [])) yield return step;
    }

    /// <summary>Finds the closest point of a mesh.</summary>
    private sealed class Near
    {
        // The points lie in the order of their cells. A dictionary with a key of three numbers took ten times as long in a browser, where it asks the interpreter whether two keys are the same.
        private const float Cell = .02f; private readonly Vector3[] _at; private readonly int[] _of, _from; private readonly int _x, _y, _z, _w, _h, _d;
        public Near(Vertex[] all)
        {
            _at = new Vector3[all.Length]; _of = new int[all.Length]; var (x, y, z) = (int.MaxValue, int.MaxValue, int.MaxValue); var (r, t, f) = (int.MinValue, int.MinValue, int.MinValue);
            foreach (var v in all) { var (i, j, k) = Of(v.Position); (x, y, z) = (Math.Min(x, i), Math.Min(y, j), Math.Min(z, k)); (r, t, f) = (Math.Max(r, i), Math.Max(t, j), Math.Max(f, k)); }
            if (all.Length > 0) (_x, _y, _z, _w, _h, _d) = (x, y, z, r - x + 1, t - y + 1, f - z + 1); _from = new int[_w * _h * _d + 1]; var cells = new int[all.Length];
            for (int i = 0; i < all.Length; i++) { var (a, b, c) = Of(all[i].Position); _from[(cells[i] = ((a - _x) * _h + b - _y) * _d + c - _z) + 1]++; } for (int i = 1; i < _from.Length; i++) _from[i] += _from[i - 1];
            var next = _from.AsSpan(0, _from.Length - 1).ToArray(); for (int i = 0; i < all.Length; i++) { int at = next[cells[i]]++; _of[at] = i; _at[at] = all[i].Position; }
        }
        private static (int, int, int) Of(Vector3 p) => ((int)Floor(p.X / Cell), (int)Floor(p.Y / Cell), (int)Floor(p.Z / Cell));
        public int At(Vector3 p)
        {
            var (x, y, z) = Of(p); (x, y, z) = (x - _x, y - _y, z - _z); int best = -1; float close = float.MaxValue, most = float.MaxValue;
            // How near is the nearest one in its own cell? A cell that lies farther away than that cannot have a nearer one.
            if (x >= 0 && x < _w && y >= 0 && y < _h && z >= 0 && z < _d) { int own = (x * _h + y) * _d + z; for (int v = _from[own], end = _from[own + 1]; v < end; v++) most = Min(most, Vector3.DistanceSquared(_at[v], p)); }
            float Off(int cell, int first, float at) { float low = (cell + first) * Cell - 1e-4f - at, high = at - (cell + first + 1) * Cell - 1e-4f, off = Max(0, Max(low, high)); return off * off; }
            for (int reach = 1; best < 0 && reach < 4; reach++) for (int i = Math.Max(0, x - reach); i <= Math.Min(_w - 1, x + reach); i++)
            {
                float over = Off(i, _x, p.X); if (over > Min(close, most)) continue; for (int j = Math.Max(0, y - reach); j <= Math.Min(_h - 1, y + reach); j++)
                {
                    float up = over + Off(j, _y, p.Y); if (up > Min(close, most)) continue; int row = (i * _h + j) * _d; for (int k = Math.Max(0, z - reach); k <= Math.Min(_d - 1, z + reach); k++)
                    {
                        int from = _from[row + k], end = _from[row + k + 1]; if (from == end || up + Off(k, _z, p.Z) > Min(close, most)) continue;
                        for (int v = from; v < end; v++) if (Vector3.DistanceSquared(_at[v], p) is var d && d < close) (best, close) = (_of[v], d);
                    }
                }
            }
            return Math.Max(best, 0);
        }
    }

    // ---- Faces

    // How far every point of a head goes in every shape. All heads have the same points in the same order, so one table serves all.
    private static (string Name, Vector3[] Moves)[] Shapes => field ??= Measure();
    private static (string, Vector3[])[] Measure()
    {
        var model = Stock.Core.Rig("people_head_shapes"); var pose = model.CreatePose(); var rest = model.Parts[0].Mesh.Vertices; var weights = new float[model.Morphs.Count]; var all = new (string, Vector3[])[weights.Length];
        for (int k = 0; k < weights.Length; k++) { Array.Clear(weights); weights[k] = 1; pose.SetMorphs(weights); var moved = pose.Meshes[0].Vertices; var by = new Vector3[rest.Length]; for (int i = 0; i < by.Length; i++) { var d = moved[i].Position - rest[i].Position; by[i] = d.LengthSquared() < 1e-10f ? default : d; } all[k] = (model.Morphs[k], by); }
        return all;
    }

    // The heads share the unwrapping of their skin, but a head may split a seam at another vertex. So each vertex finds its shapes by its place in the texture.
    private static Tuple<int[], (string Name, Vector3[] Moves)[]>? _fit;
    private static (string Name, Vector3[] Moves)[] Fit(Mesh skin)
    {
        var from = Stock.Core.Rig("people_head_shapes").Parts[0].Mesh.Vertices; static long Key(Vector2 uv) => (long)(int)Round(uv.X * 32768) << 32 | (uint)(int)Round(uv.Y * 32768); var at = new Dictionary<long, int>();
        for (int i = 0; i < from.Length; i++) at.TryAdd(Key(from[i].UV), i); int[] same = [.. skin.Vertices.Select(v => at.TryGetValue(Key(v.UV), out int i) ? i : Nearest(v.UV))];
        // Heads with the same net share one table.
        if (_fit is { } known && known.Item1.AsSpan().SequenceEqual(same)) return known.Item2; (string, Vector3[])[] all = [.. Shapes.Select(s => (s.Name, Array.ConvertAll(same, i => s.Moves[i])))]; _fit = new(same, all); return all;
        int Nearest(Vector2 uv) { int best = 0; for (int i = 1; i < from.Length; i++) if (Vector2.DistanceSquared(from[i].UV, uv) < Vector2.DistanceSquared(from[best].UV, uv)) best = i; return best; }
    }

    // Hats have one size and skulls do not. The skull under a hat gives way to it, where nobody sees it.
    private static Mesh Under(Mesh skin, string? hat)
    {
        const int Around = 40, Up = 16; if (hat == null || Man.Parts.FirstOrDefault(p => p.Name == hat) is not { } felt) return skin;
        var points = felt.Mesh.Vertices; float top = points.Max(v => v.Position.Y); var middle = new Vector3(0, top - .125f, points.Average(v => v.Position.Z)); var room = new float[Around, Up]; var edge = new float[Around]; Array.Fill(edge, 9f);
        for (int i = 0; i < Around; i++) for (int j = 0; j < Up; j++) room[i, j] = 9;
        (int, int, float) Way(Vector3 p) { var d = p - middle; float r = d.Length(); return ((int)((Atan2(d.X, d.Z) / Tau + 1) * Around) % Around, Math.Clamp((int)((Asin(Math.Clamp(d.Y / Max(r, 1e-5f), -1, 1)) / PI + .5f) * Up), 0, Up - 1), r); }
        foreach (var v in points) { var (a, b, r) = Way(v.Position); room[a, b] = Min(room[a, b], r); edge[a] = Min(edge[a], v.Position.Y); }
        // The edge runs evenly from one direction to the next, on the side of the higher one, so that it draws no step on the temple.
        var high = new float[Around]; for (int i = 0; i < Around; i++) high[i] = Max(edge[i], Max(edge[(i + 1) % Around], edge[(i + Around - 1) % Around]));
        float Edge(Vector3 p) { float t = (Atan2(p.X - middle.X, p.Z - middle.Z) / Tau + 1) * Around - .5f; int k = (int)Floor(t); return float.Lerp(high[k % Around], high[(k + 1) % Around], t - k); }
        var all = (Vertex[])skin.Vertices.Clone();
        for (int i = 0; i < all.Length; i++)
        {
            var p = all[i].Position; var (a, b, r) = Way(p); if (r < .05f || Edge(p) is var from && p.Y < from) continue; float free = 9; for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) free = Min(free, room[(a + x + Around) % Around, Math.Clamp(b + y, 0, Up - 1)]);
            float much = r - (free - .004f); if (much > 0) all[i] = all[i] with { Position = p - (p - middle) / r * (much * Smooth((p.Y - from) / .022f)) };
        }
        return new(all, skin.Indices);
    }

    // The hair that shows under a cap or a helmet, or inside a hood: combed back from the brow, and down around the ears and at the nape.
    private static IEnumerable<int> Cut(List<HairStrand> strands, List<int> of, Mesh skin, bool[] scalp, string[] hats)
    {
        var near = new Near(skin.Vertices); var middle = Vector3.Zero; int count = 0; for (int i = 0; i < scalp.Length; i++) if (scalp[i]) { middle += skin.Vertices[i].Position; count++; } middle /= Max(1, count); bool hood = hats.Length == 0; int tried = 0;
        // The edge of the hat, for each direction around the head.
        var edge = new float[48]; Array.Fill(edge, 9f); int Way(Vector3 p) => (int)((Atan2(p.X - middle.X, p.Z - middle.Z) / Tau + 1) * 48) % 48; foreach (string hat in hats) foreach (var v in Man.Parts.First(p => p.Name == hat).Mesh.Vertices) { int a = Way(v.Position); edge[a] = Min(edge[a], v.Position.Y); } yield return 0;
        foreach (var root in HairStrands.Scatter(skin, 9000, 5, v => v.Color.W < .5f ? 1 : 0))
        {
            if (tried++ % 3000 == 0) yield return 0; var p = root.Position; if (!hood && p.Y > edge[Way(p)] + .006f || hood && p.Z < middle.Z + .01f || !hood && p.Z > middle.Z + .062f) continue; var n = root.Normal; float r = root.Random, q = Part(r * 91.7f), z = Part(r * 37.3f), y = Part(r * 13.9f); var stray = new Vector3(q - .5f, z - .5f, y - .5f);
            float length = (hood ? .034f : .017f) * (.6f + .6f * q); var way = Vector3.Normalize(n * .16f + (hood ? new Vector3(Math.Sign(p.X) * .45f, .15f, -1) : new Vector3(0, -.75f, -.65f)) + stray * .35f); way = Vector3.Normalize(way - n * Min(0, Vector3.Dot(way, n) - .12f)); var points = new Vector3[4];
            for (int k = 0; k < 4; k++)
            {
                float t = k / 3f; var at = p - n * .0006f + way * (length * t) - n * (length * t * t * .10f);
                // It lies on the skin, also where the temple falls away below it.
                if (k > 0 && !hood) { var on = skin.Vertices[near.At(at)]; float off = Vector3.Dot(at - on.Position, on.Normal), lift = .0007f + .0022f * t * (.3f + q); at -= on.Normal * (off - Math.Clamp(off, .0004f, lift)); }
                points[k] = at;
            }
            strands.Add(new(points, .00030f * (.75f + .6f * z)) { Root = new(r, .02f, .12f), Tip = new(r, .15f, .12f) }); of.Add(near.At(p)); if (of.Count % 1500 == 0) yield return 0;
        }
    }
    // A bare head: hair of a hand's breadth, parted on his left and pushed back by his fingers. Each strand runs along the skull and then falls.
    private static IEnumerable<int> Groom(List<HairStrand> strands, List<int> of, Mesh skin, bool[] scalp)
    {
        var near = new Near(skin.Vertices); Vector3 low = new(9), high = new(-9); for (int i = 0; i < scalp.Length; i++) if (scalp[i]) { low = Vector3.Min(low, skin.Vertices[i].Position); high = Vector3.Max(high, skin.Vertices[i].Position); } var size = high - low; const float Parting = .024f; int first = strands.Count;
        foreach (var root in HairStrands.Scatter(skin, 9500, 5, v => Smooth((1 - v.Color.W) * 1.6f)))
        {
            var p = root.Position; float r = root.Random, q = Part(r * 91.7f), z = Part(r * 37.3f), y = Part(r * 13.9f), up = (p.Y - low.Y) / size.Y, ahead = (p.Z - low.Z) / size.Z; var stray = new Vector3(q - .5f, z - .5f, y - .5f); float top = Smooth((up - .45f) / .3f); if (r < .10f && ahead > .9f) continue;
            float length = float.Lerp(.024f + .018f * up, .070f, top) * (.65f + .5f * q); const int Joints = 6; var points = new Vector3[Joints + 1]; var at = p; int v = near.At(p); points[0] = p - root.Normal * .001f; float side = Math.Clamp((p.X - Parting) / .012f, -1, 1), lift = (.005f + .010f * top * (.4f + q) + .006f * top * Smooth((ahead - .7f) / .25f));
            for (int k = 1; k <= Joints; k++)
            {
                float t = k / (float)Joints; var n = skin.Vertices[v].Normal; var way = new Vector3(side * (.62f * top + .10f), -.85f * (1 - top) - .25f * t, -1f + .25f * (1 - top)) + stray * .55f + new Vector3(Sin(t * 4 + p.X * 160), 0, Cos(t * 3 + p.Z * 130)) * .16f; way = Vector3.Normalize(way - n * Vector3.Dot(way, n)); at += way * (length / Joints);
                v = near.At(at); var on = skin.Vertices[v]; at -= on.Normal * Vector3.Dot(at - on.Position, on.Normal); points[k] = at + on.Normal * (lift * Sin(Math.Min(1, t * 1.25f) * PI * .62f) + .0008f + .004f * z * t);
            }
            strands.Add(new(points, .00026f * (.75f + .6f * z)) { Root = new(r, .02f, .05f), Tip = new(r, .15f, .05f) }); of.Add(near.At(p)); if (of.Count % 1000 == 0) yield return 0;
        }
        Clump(strands[first..], .010f, .72f);
    }
    // Hair hangs together in locks: towards its tip each strand leans to the first one of its neighbourhood.
    private static void Clump(List<HairStrand> strands, float size, float strength)
    {
        var lead = new Dictionary<(int, int, int), Vector3[]>(Same.Keys);
        foreach (var strand in strands)
        {
            var own = strand.Points; var c = own[0] / size; var key = ((int)Floor(c.X), (int)Floor(c.Y), (int)Floor(c.Z)); if (!lead.TryGetValue(key, out var first)) { lead[key] = [.. own]; continue; } var apart = own[0] - first[0]; if (Part(strand.Root.X * 211.3f) < .10f) continue;
            for (int k = 1; k < own.Length; k++) { float t = k / (own.Length - 1f); int j = Math.Min(first.Length - 1, (int)Round(t * (first.Length - 1))); own[k] = Vector3.Lerp(own[k], first[j] + apart * (1 - .72f * t), strength * t); }
        }
    }
    // Brows out of single hairs: up at the nose, outward along the bone, and a few that go their own way.
    private static IEnumerable<int> Bristle(List<HairStrand> strands, List<int> of, Mesh skin, Mesh brows)
    {
        var near = new Near(skin.Vertices); yield return 0; var line = new Near(brows.Vertices); int tried = 0; float tall = brows.Vertices.Average(v => v.Position.Y); bool On(Vector3 p) { var b = brows.Vertices[line.At(p)].Position; return Abs(p.X) > .010f && (b - p).LengthSquared() < .0036f * .0036f; }
        foreach (var root in HairStrands.Scatter(skin, 7000, 11, v => v.Position.Z > .10f && Abs(v.Position.Y - tall) < .02f && Abs(v.Position.X) < .07f ? 1 : 0))
        {
            if (tried++ % 2000 == 0) yield return 0; var p = root.Position; if (!On(p)) continue; var n = root.Normal; float r = root.Random, q = Part(r * 91.7f), z = Part(r * 37.3f), y = Part(r * 13.9f), side = Math.Sign(p.X), outer = Math.Clamp((Abs(p.X) - .012f) / .042f, 0, 1); var stray = new Vector3(q - .5f, z - .5f, y - .5f);
            var way = Vector3.Normalize(new Vector3(side * (.35f + .8f * outer), .85f - 1.25f * outer, 0) + stray * .8f); way = Vector3.Normalize(way - n * (Vector3.Dot(way, n) - (.22f + .25f * z) * (1 - .75f * outer))); float length = (.0085f + .004f * q) * (q > .93f ? 1.4f : 1) * (1 - .42f * outer); var points = new Vector3[4];
            for (int k = 0; k < 4; k++) { float t = k / 3f; points[k] = p - n * .0004f + way * (length * t) + new Vector3(side * .3f, -.35f, -.1f) * (length * t * t * .5f); } strands.Add(new(points, .00019f * (.75f + .6f * z)) { Root = new(r, .02f, .03f), Tip = new(r, .10f, .03f) }); of.Add(near.At(p));
        }
    }
    // Lashes stand on the rim of the lids: the points of the skin that come closest to the middle of an eye, looked at from the front.
    private static void Fringe(List<HairStrand> strands, List<int> of, Mesh skin, Mesh eyes)
    {
        const int N = 40; var near = new Near(skin.Vertices);
        foreach (int side in (int[])[-1, 1])
        {
            Vector3 low = new(9), high = new(-9); foreach (var v in eyes.Vertices) if (v.Position.X * side > 0) { low = Vector3.Min(low, v.Position); high = Vector3.Max(high, v.Position); }
            float ball = (high.Y - low.Y) / 2; var c = ((low + high) / 2) with { Z = high.Z - ball }; var rim = new Vector2[N]; Array.Fill(rim, new(9, 0));
            foreach (var v in skin.Vertices) { var d = v.Position - c; float off = new Vector2(d.X, d.Y).Length(); if (d.Z < ball * .35f || off > .021f || d.Length() < ball * .97f) continue; int k = (int)Floor((MathF.Atan2(d.Y, d.X * side) / MathF.Tau + 1) % 1 * N); if (off < rim[k].X) rim[k] = new(off, d.Z); }
            for (int k = 0; k < N; k++) if (rim[k].X > 1) { int a = k, b = k; while (rim[a].X > 1) a = (a + N - 1) % N; while (rim[b].X > 1) b = (b + 1) % N; rim[k] = (rim[a] + rim[b]) / 2; }
            var even = new Vector2[N]; for (int k = 0; k < N; k++) even[k] = (rim[(k + N - 1) % N] + rim[k] * 2 + rim[(k + 1) % N]) / 4;
            for (int i = 0; i < 230; i++)
            {
                bool upper = i < 160; float r = Part(i * 91.7f + side), q = Part(i * 37.3f + side), z = Part(i * 13.9f + side), t = upper ? (i + r) / 160 : (i - 160 + r) / 70, angle = (upper ? .03f + .44f * t : .54f + .42f * t) * MathF.Tau; float at = angle / MathF.Tau * N - .5f; int k = (int)Floor(at); var edge = Vector2.Lerp(even[(k + N) % N], even[(k + 1) % N], at - k);
                var (sin, cos) = Math.SinCos(angle) is var pair ? ((float)pair.Sin, (float)pair.Cos) : default; var root = c + new Vector3(cos * side * edge.X, sin * edge.X, edge.Y); float outer = .5f + .5f * cos, length = (upper ? .0062f + .0032f * outer : .0036f + .0014f * outer) * (.65f + .5f * q);
                var way = Vector3.Normalize(new Vector3(cos * side * .55f + (z - .5f) * .25f, sin * (upper ? .15f : .45f), 1)); var bend = new Vector3(cos * side * .25f, upper ? .75f : -.35f, -.15f); var points = new Vector3[4]; for (int j = 0; j < 4; j++) { float u = j / 3f; points[j] = root + way * (length * u) + bend * (length * u * u); }
                strands.Add(new(points, .00011f) { Root = new(r, .02f, 0), Tip = new(r, .12f, 0) }); of.Add(near.At(root));
            }
        }
    }
    private static float Smooth(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    // Where hair grows on the head, the colour of the skin has no alpha. The skin paints the short hair there.
    private static IEnumerable<int> Hairy(Vertex[] all, bool[] on, SkinnedModel head)
    {
        var points = head.Parts.First(p => p.Name == "scalp").Mesh.Vertices; var scalp = new Near(points);
        for (int i = 0; i < all.Length; i++) { if (i % 4000 == 0) yield return 0; float d = Vector3.Distance(points[scalp.At(all[i].Position)].Position, all[i].Position); on[i] = d < .011f; float hair = Math.Clamp((.016f - d) / .013f, 0, 1); all[i] = all[i] with { Color = all[i].Color with { W = 1 - hair } }; }
    }

    private static IEnumerable<int> Comb(Mesh skin, Beard style, List<HairStrand> strands, List<int> of)
    {
        if (style is Beard.None or Beard.Stubble) yield break; var near = new Near(skin.Vertices);
        var nose = skin.Vertices.MaxBy(v => v.Position.Z).Position; float lip = nose.Y - .036f; bool full = style == Beard.Full, brush = style is Beard.Moustache or Beard.Walrus;
        foreach (var root in HairStrands.Scatter(skin, style switch { Beard.Full => 11000, Beard.Short => 6000, Beard.Walrus => 1500, _ => 1100 }, 3, v => { if (v.Color.Z < .25f) return 0; bool upper = v.Position.Y > lip && Abs(v.Position.X) < .037f && v.Position.Z > nose.Z - .055f; return brush ? upper ? 1 : 0 : v.Color.Z * (upper ? 1 : .85f); }))
        {
            var p = root.Position; var n = root.Normal; float r = root.Random, q = Part(r * 91.7f), z = Part(r * 37.3f), y = Part(r * 13.9f), side = Math.Sign(p.X); var stray = new Vector3(q - .5f, z - .5f, y - .5f); bool upper = p.Y > lip && Abs(p.X) < .037f;
            float chin = Math.Clamp((lip + .005f - p.Y) / .05f, 0, 1), length; Vector3 way, fall;
            if (upper) { length = (style switch { Beard.Walrus => .024f, Beard.Full => .017f, Beard.Moustache => .0095f, _ => .007f }) * (.6f + .7f * q); way = Vector3.Normalize(n * .55f + new Vector3(side * (.35f + 9 * Abs(p.X)), -.75f, .1f) + stray * .35f); fall = new(side * .35f, -.55f, -.25f); }
            else { length = (full ? .022f + .060f * chin : .0085f + .005f * chin) * (.55f + .75f * q); way = Vector3.Normalize(n * (full ? .75f : .6f) + new Vector3(side * .10f, -.85f, .15f) + stray * (full ? .55f : .45f)); fall = new Vector3(-side * .18f * chin, -.35f, -.05f) + stray * .5f; }
            int joints = full && !upper ? 6 : style == Beard.Walrus ? 4 : 3; var points = new Vector3[joints + 1]; for (int k = 0; k <= joints; k++) { float t = k / (float)joints; points[k] = p - n * .0006f + way * (length * t) + fall * (length * t * t * .8f) + new Vector3(Sin(t * 5 + r * 40), 0, Cos(t * 6 + r * 23)) * (length * (.15f) * t); }
            strands.Add(new(points, (full ? .00027f : .00028f) * (.75f + .6f * z)) { Root = new(r, .2f, full ? .5f : .15f), Tip = new(r, 1, full ? .5f : .15f) }); of.Add(near.At(p)); if (of.Count % 1500 == 0) yield return 0;
        }
    }

    // How the normals of a skin turn when its points move. Points at one place that look one way are one point, split for the texture.
    private static Func<Vector3[], Vector3[]> Turning(Mesh mesh)
    {
        var points = mesh.Vertices; var order = mesh.Indices!; var first = Same.First(points, ways: true); var of = new int[points.Length]; int count = 0; for (int i = 0; i < of.Length; i++) of[i] = first[i] == i ? count++ : of[first[i]];
        Vector3[] Look(Vector3[]? moves) { var all = new Vector3[count]; Vector3 P(uint i) => moves == null ? points[i].Position : points[i].Position + moves[i]; for (int i = 0; i < order.Length; i += 3) { var (a, b, c) = (P(order[i]), P(order[i + 1]), P(order[i + 2])); var n = Vector3.Cross(b - a, c - a); all[of[order[i]]] += n; all[of[order[i + 1]]] += n; all[of[order[i + 2]]] += n; } for (int i = 0; i < all.Length; i++) all[i] = all[i].LengthSquared() > 0 ? Vector3.Normalize(all[i]) : default; return all; }
        var rest = Look(null); return moves => { var now = Look(moves); var turned = new Vector3[points.Length]; for (int i = 0; i < turned.Length; i++) { var d = now[of[i]] - rest[of[i]]; turned[i] = d.LengthSquared() < 1e-5f ? default : d; } return turned; };
    }

    // A little light goes through the fibres. Without it the low sun drew each triangle of a fold.
    private static ShaderMaterial Dress(Outfit man) => Stock.Core.Surface("people_cloth").CreateMaterial(new PbrMaterial(Vector4.One, 0, .85f) { Scatter = new(.12f), ScatterDepth = .0015f }, new MaterialState { Blend = MaterialBlend.Opaque }).With("coat", new Vector4(man.Coat, man.Worn)).With("legs", new Vector4(man.Legs, man.Dark)).With("wool", new Vector4(man.Wool, 0)).With("pelt", new Vector4(man.Pelt, 0)).With("weaves", Looks["weaves"].BaseColor!).With("reliefs", Looks["weaves"].MetallicRoughness!);
    private static ShaderMaterial Pelt(Outfit man) => Stock.Core.Surface("people_strands").CreateMaterial(new PbrMaterial(Vector4.One, 0, .45f) { Hair = new HairShading(Depth: .010f, Backlight: .8f - .6f * man.Dark) }, new MaterialState { Blend = MaterialBlend.Opaque }).With("tone", new Vector4(man.Pelt * 1.5f, .5f)).With("tips", new Vector4(new Vector3(.46f, .37f, .27f) * (1 - .9f * man.Dark), (man.Head == "hood" ? .75f : .5f) * (1 - man.Dark)));

    /// <summary>How closely a man is seen at most. A page has 2 GB for everything, and the single hairs of five men would take a quarter of that.</summary>
    public static readonly int Closest = MantisProject.Work.Light ? 1 : 0;

    /// <summary>A man's model near (0), across a table (1), from some metres away (2) and far away (3). It is made at once, which takes a while.</summary>
    public static SkinnedModel Cut(string id, int hairs)
    {
        if (Kept(Heads, (id, hairs)) is { } known) return known; var parts = new List<SkinPart>(); foreach (int _ in Sew(Outfit.Of(id), hairs, parts, Twin(id, hairs))) { } return Done(id, hairs, parts);
    }

    /// <summary>Dress everybody whom the chapter begins with as he looks from some metres away, and the player himself, while the chapter loads. Who comes close is made then, see <see cref="Ask"/>.</summary>
    public static IEnumerable<float> Load(World world)
    {
        // Who begins the same chapter once more, after a fall or from the title, finds the men dressed.
        if (_for != world.Chapter.Number) { (_for, _dressed, _close) = (world.Chapter.Number, [], false); Stays.Clear(); lock (Closely) Closely.Clear(); } string self = Voices.Self(world); var men = world.Beings.OfType<Person>().Select(p => p.Dress(world)).ToHashSet(); if (self != "elder") men.Add(self); if (world.Chapter.Number is 3 or 5 or 7 or 14) men.Add(world.Chapter.Number == 5 ? "mctighe" : "danforth");
        var all = men.SelectMany(m => new[] { (Man: m, Level: 2), (Man: m, Level: 3) }).Append((Man: self, Level: Self)).Where(m => m.Man != "elder").ToArray(); var made = new SkinnedModel[all.Length];
        if (!MantisProject.Work.Alone) foreach (float done in MantisProject.Work.Steps(all, m => m.Level == Self ? Below(m.Man) : Cut(m.Man, m.Level), made)) yield return done;
        else for (int i = 0; i < all.Length; i++) { var (id, level) = all[i]; if (Kept(Heads, (id, level)) is { } known) { made[i] = known; continue; } while (!Here(id)) yield return (float)i / all.Length; if (level == Self) made[i] = Below(id); else { var parts = new List<SkinPart>(); foreach (int _ in Sew(Outfit.Of(id), level, parts, null)) yield return (float)i / all.Length; made[i] = Done(id, level, parts); } yield return (i + 1f) / all.Length; }
        _dressed = made;
    }
    // Whom the chapter began with. They stay until the next one.
    private static SkinnedModel[] _dressed = []; private static int _for;
    // Whether somebody was seen from near behind the page.
    private static bool _close;
    /// <summary>One man from near, for a chapter whose beats all begin with everybody some steps away. See <see cref="Place.Every"/>.</summary>
    public static void Every(Scene scene, World world, Vector3? at = null) { if (!_close && world.Beings.OfType<Person>().FirstOrDefault() is { } man && man.Dress(world) is var id && Here(id)) Cut(id, 1).CreatePose(SkinningMode.Gpu).AddTo(scene, Matrix4x4.CreateTranslation(at ?? man.Feet), Vector4.One); }

    /// <summary>The same model if it is there. If not, it is made meanwhile: beside the game, or in a browser a few steps for every picture.</summary>
    public static SkinnedModel? Ask(string id, int hairs)
    {
        if (Kept(Heads, (id, hairs)) is { } known) return known; if (!Here(id)) return null; if (!Making.Any(m => m.Id == id && m.Hairs == hairs)) { var parts = new List<SkinPart>(); var order = new Order(id, hairs, parts, Sew(Outfit.Of(id), hairs, parts, Twin(id, hairs)).GetEnumerator()); Making.Add(order); Stock.Passing(() => { order.Gone = true; order.Run?.Wait(); Making.Remove(order); }); /* Nobody of the last chapter is finished in the next one, where his head is not loaded. */ }
        var first = Making[0]; if (MantisProject.Work.Alone) { if (!MantisProject.Work.Little(first.Steps.MoveNext)) return null; } else { first.Run ??= Task.Run(() => { while (!first.Gone && first.Steps.MoveNext()) { } }); if (!first.Run.IsCompleted) return null; first.Run.GetAwaiter().GetResult(); }
        Making.RemoveAt(0); var made = Done(first.Id, first.Hairs, first.Parts); return first.Id == id && first.Hairs == hairs ? made : null;
    }
    private sealed record Order(string Id, int Hairs, List<SkinPart> Parts, IEnumerator<int> Steps) { public Task? Run; public volatile bool Gone; }
    private static readonly List<Order> Making = [];
    private static SkinnedModel Done(string id, int hairs, List<SkinPart> parts)
    {
        if (Kept(Heads, (id, hairs)) is { } known) return known; var made = new SkinnedModel([.. parts], Rest, []).Drawn(); Heads[(id, hairs)] = new(made); Stay(made, hairs is 0 or 1); if (hairs < 2) _close |= Early;
        if (Environment.GetEnvironmentVariable("MAD_CUT") != null) foreach (var q in parts) Console.Error.WriteLine($"CUT {id} {hairs} {q.Name} {q.Mesh.IndexCount / 3} triangles, {q.Mesh.VertexCount} x {q.Morphs.Count}: {string.Join(" ", q.Morphs)}"); return made;
    }

    // Near and across a table he differs only in the number of his hairs. Whoever is made second takes the rest from the other.
    private static SkinnedModel? Twin(string id, int hairs) => hairs < 2 ? Kept(Heads, (id, 1 - hairs)) : null;
    // Each step makes a piece.
    private static IEnumerable<int> Sew(Outfit man, int hairs, List<SkinPart> parts, SkinnedModel? twin)
    {
        int level = Math.Max(0, hairs - 1); var core = Stock.Core; var opaque = new MaterialState { Blend = MaterialBlend.Opaque };
        var cloth = Dress(man); SkinPart? Same(string name) => twin?.Parts.FirstOrDefault(p => p.Name == name); var sewn = new List<SkinPart>(); if (Same("cloth") == null) foreach (int step in Cloth(man, level, sewn)) yield return step; var fabric = sewn.FirstOrDefault(); yield return 0; var furs = new List<SkinPart>(); if (man.Head != "table") foreach (int step in Fur(man, hairs, furs)) yield return step;
        var head = Skull(man.Face); var hair = man.Hair; float shade = man.Beard switch { Beard.None => .06f, Beard.Stubble => .34f, Beard.Moustache => .28f, Beard.Walrus => .34f, _ => .75f };
        // Snow lights a face from below, also in a hood. The picture only knows the light from above, so the skin there is a little lighter.
        var skin = core.Surface("people_face").CreateMaterial(new PbrMaterial(Vector4.One, 0, .5f) { Scatter = new(.17f, .14f, .125f), ScatterDepth = .0024f }, opaque).With("look", new Vector4(man.Skin * (man.Head == "hood" ? 1.6f : 1), 1)).With("beard", new Vector4(hair * .7f, shade)).With("portrait", Portrait(man.Face).BaseColor!).With("relief", Portrait(man.Face).MetallicRoughness!);
        SkinPart Of(string name) => Join(name, (head, name)); parts.Add(Same("cloth") ?? With(level == 0 ? Around(fabric!, Of("skin").Mesh) : fabric!, cloth)); yield return 0;
        {
            bool away = level == 2; var face = Of("skin"); yield return 0; var tinted = (Vertex[])face.Mesh.Vertices.Clone(); var scalp = new bool[tinted.Length]; foreach (int step in Hairy(tinted, scalp, head)) yield return step; var painted = new Mesh(tinted, face.Mesh.Indices); yield return 0; var fit = away ? [] : Fit(face.Mesh); yield return 0; var shapes = level == 0 ? fit : [.. fit.Where(s => s.Name is "jawOpen" or "eyeBlinkLeft" or "eyeBlinkRight" or "mouthPucker" or "mouthFunnel")]; int[] bones = [.. face.Palette]; Matrix4x4[] undo = [.. bones.Select(b => Undo(Bind[b]))];
            string? hat = man.Head is "cap" or "helmet" ? man.Head : null;
            if (away) { var far = Join("skin", (head, "far")); parts.Add(new("skin", With(Under(far.Mesh, hat), skin), [.. far.Palette], [.. far.Palette.Select(b => Undo(Bind[b]))], [.. far.Influences])); }
            else if (Same("skin") is { } whole) parts.Add(whole);
            else { var turn = Turning(painted); yield return 0; var targets = new List<MorphTarget>(); foreach (var (name, moves) in shapes) { targets.Add(new(name, moves, turn(moves))); if (targets.Count % 4 == 0) yield return 0; } yield return 0; parts.Add(new("skin", With(Under(painted, hat), skin), bones, undo, [.. face.Influences], [.. targets])); }
            yield return 0;
            var eye = core.Surface("people_eyes").CreateMaterial(new PbrMaterial(Vector4.One, 0, .06f), opaque).With("ball", Looks["eyes_" + man.Eyes].BaseColor!);
            // Everybody's eyes turn around their own middle.
            var eyes = head.Parts.First(p => p.Name == "eyes"); var own = Worlds([.. head.Bones]); if (Same("eyes") is { } balls) parts.Add(balls); else if (!away) parts.Add(new("eyes", With(Own(eyes.Mesh), eye), [.. eyes.Palette.Select(b => Bone(head.Bones[b].Name))], [.. eyes.Palette.Select(b => Undo(own[b]))], [.. eyes.Influences]));
            yield return 0; var strands = core.Surface("people_strands"); Vector4 tone = new(hair * .78f, .62f);
            if (man.Pack is { } pack) parts.Add(Same("pack") ?? Burden(level, cloth.With("coat", new Vector4(pack.Canvas, .7f)).With("wool", new Vector4(pack.Blanket, 0)).With("legs", new Vector4(0, 0, 0, .35f))));
            if (furs.Count > 0) parts.Add(With(furs[0], Pelt(man)));
            else
            {
                var bare = Join("arms", (Table(level), "arms")); var flesh = core.Surface("people_face").CreateMaterial(new PbrMaterial(Vector4.One, 0, .5f) { Scatter = new(.17f, .14f, .125f), ScatterDepth = .0024f }, opaque).With("look", new Vector4(.95f, .95f, .95f, 1)).With("beard", new Vector4(hair, 0)).With("sheet", new Vector4(.3600f, .7083f, .4044f, .2817f)).With("portrait", Portrait("table").BaseColor!).With("relief", Portrait("table").MetallicRoughness!);
                parts.Add(With(bare, flesh)); parts.Add(With(Join("tools", (Work, "tools")), cloth)); parts.Add(With(Join("frame", (Table(level), "frame")), cloth)); var glass = Join("lenses", (Table(level), "lenses")); parts.Add(new("lenses", new Mesh(glass.Mesh.Vertices, glass.Mesh.Indices) { Material = new(new(.5f, .55f, .53f, .035f), 0, .02f), Uv1 = Array.ConvertAll(glass.Mesh.Vertices, v => v.UV), Maps = new(new TextureMap(Atlas.White), Alpha: AlphaMode.Blend, DoubleSided: true) }, [.. glass.Palette], [.. glass.Palette.Select(b => Undo(Bind[b]))], [.. glass.Influences]));
                var ground = new Near(bare.Mesh.Vertices); var roots = new List<int>(); var down = new List<HairStrand>(); foreach (var root in HairStrands.Scatter(bare.Mesh, 2600, 17, v => v.Color.Z)) { var n = root.Normal; float r = root.Random, q = Part(r * 91.7f), z = Part(r * 37.3f), side = Math.Sign(root.Position.X); var way = Vector3.Normalize(new Vector3(side * .45f, -.85f, .25f + .7f * (q - .5f)) + n * .35f + new Vector3(z - .5f, q - .5f, r - .5f) * .7f); float l = .009f + .010f * z; var points = new Vector3[4]; for (int k = 0; k < 4; k++) { float t = k / 3f; points[k] = root.Position - n * .0004f + way * (l * t) - n * (l * t * t * .45f); } down.Add(new(points, .00012f) { Root = new(r, .02f, .02f), Tip = new(r, .3f, .02f) }); roots.Add(ground.At(root.Position)); }
                yield return 0; if (hairs == 0) foreach (var step in Grow("down", down, roots, bare, 0, [])) { if (step != null) parts.Add(With(step, strands.CreateMaterial(new PbrMaterial(Vector4.One, 0, .4f) { Hair = new HairShading(Depth: .003f, Backlight: .8f) }, opaque).With("tone", new Vector4(hair * 1.6f, .42f)).With("tips", new Vector4(0, 0, 0, 0)).With("grey", new Vector4(.40f, .37f, .34f, man.Grey)))); yield return 0; }
            }
            yield return 0; var of = new List<int>(); var beard = new List<HairStrand>(); foreach (int step in Comb(face.Mesh, man.Beard, beard, of)) yield return step; yield return 0; var mane = new List<HairStrand>(); var under = new List<int>(); var brow = new List<HairStrand>(); var over = new List<int>(); foreach (int step in man.Head == "table" ? Groom(mane, under, painted, scalp) : Cut(mane, under, painted, scalp, man.Head == "hood" ? [] : [man.Head])) yield return step; yield return 0; Clump(beard, .013f, .62f); yield return 0; Clump(beard, .0050f, .60f); yield return 0; foreach (int step in Bristle(brow, over, painted, head.Parts.First(p => p.Name == "brows").Mesh)) yield return step;
            yield return 0; var hairy = strands.CreateMaterial(new PbrMaterial(Vector4.One, 0, .42f) { Hair = new HairShading(Depth: .004f, Backlight: .7f) }, opaque).With("tone", tone).With("tips", new Vector4(.34f, .32f, .30f, 0)).With("grey", new Vector4(.17f, .155f, .14f, man.Grey));
            if (beard.Count > 0)
            {
                // The lips move only the hair around them. What hangs from the chin follows the jaw.
                float nose = face.Mesh.Vertices.MaxBy(v => v.Position.Z).Position.Y; bool Close(int i) => beard[i].Points[0] is var p && Abs(p.X) < .042f && p.Y > nose - .066f; foreach (bool lips in (bool[])[true, false])
                {
                    int[] some = [.. Enumerable.Range(0, beard.Count).Where(i => Close(i) == lips)]; if (some.Length == 0) continue;
                    foreach (var step in Hair(lips ? "whiskers" : "beard", [.. some.Select(i => beard[i])], [.. some.Select(i => of[i])], face, hairs, lips ? .0035f : .0075f, [.. shapes.Where(s => s.Name is "jawOpen" or "jawLeft" or "jawRight" || lips && (s.Name.StartsWith("jaw") || s.Name.StartsWith("mouth") && !s.Name.StartsWith("mouthPress") && !s.Name.StartsWith("mouthDimple")))])) { if (step != null) parts.Add(With(step, hairy)); yield return 0; }
                }
            }
            if (brow.Count > 0) foreach (var step in Hair("bristles", brow, over, face, hairs, 0, [.. shapes.Where(s => s.Name.StartsWith("brow"))])) { if (step != null) parts.Add(With(step, hairy)); yield return 0; } if (mane.Count > 0) foreach (var step in Hair("mane", mane, under, face, hairs, .006f)) { if (step != null) parts.Add(With(step, hairy)); yield return 0; }
            // Single hairs would throw a shadow of grains. A few broad locks throw it for them, in one soft shape.
            if (hairs < 3 && beard.Count > 0) foreach (var step in Hair("shade", beard, of, face, 3, .016f, [.. shapes.Where(s => s.Name == "jawOpen")])) { if (step != null) parts.Add(step); yield return 0; }
            yield return 0; if (Same("lashes") is { } fringe) { parts.Add(fringe); parts.Add(Same("teeth")!); }
            else if (level == 0)
            {
                var lashes = new List<HairStrand>(); var lids = new List<int>(); Fringe(lashes, lids, painted, eyes.Mesh);
                yield return 0; var fine = strands.CreateMaterial(new PbrMaterial(Vector4.One, 0, .5f) { Hair = new HairShading(Depth: .001f, Backlight: .4f) }, opaque).With("tone", new Vector4(hair * .35f + new Vector3(.006f), .6f)).With("tips", new Vector4(0, 0, 0, 0)).With("grey", new Vector4(.17f, .155f, .14f, 0)); foreach (var step in Hair("lashes", lashes, lids, face, 0, 0, [.. shapes.Where(s => s.Name.StartsWith("eye"))])) { if (step != null) parts.Add(With(step, fine)); yield return 0; }
                var teeth = head.Parts.First(p => p.Name == "teeth"); parts.Add(Remapped(teeth, head, new Mesh([.. teeth.Mesh.Vertices], [.. teeth.Mesh.Indices!]) { Material = new(Vector4.One, 0, .28f), Uv1 = Array.ConvertAll(teeth.Mesh.Vertices, v => v.UV), Maps = new(Looks["teeth"].BaseColor!) }));
            }
        }
        // What the first picture of him would have to do, or the first shadow.
        foreach (var part in parts) if (!part.Mesh.CpuCopyDropped) { if (!MantisProject.Work.Alone) { part.Mesh.Prepare(); yield return 0; } else foreach (bool _ in part.Mesh.PrepareSteps()) yield return 0; }
    }
    // Wool around a neck gives way to his jaw, which is broader on one man than on another.
    private static SkinPart Around(SkinPart cloth, Mesh face)
    {
        var points = (Vertex[])cloth.Mesh.Vertices.Clone(); var outer = face.Vertices.Where(v => v.UV.X > .5f).ToArray() /* without the inside of his mouth */; var near = new Near(outer); float nose = face.Vertices.MaxBy(v => v.Position.Z).Position.Y;
        for (int i = 0; i < points.Length; i++)
        {
            var p = points[i].Position; if (p.Y > nose - .005f || p.Y < nose - .15f || Abs(p.X) > .12f || near.At(p) is not (>= 0 and var k)) continue; var skin = outer[k];
            float off = Vector3.Dot(p - skin.Position, skin.Normal); if ((p - skin.Position).LengthSquared() < .0016f && off < .005f) points[i] = points[i] with { Position = p + skin.Normal * ((.005f - off) * Smooth((off + .014f) / .008f)) }; // What lies deep in the jaw stays there, where nobody sees it.
        }
        return new(cloth.Name, new Mesh(points, MantisProject.Work.Light ? [.. cloth.Mesh.Indices!] : cloth.Mesh.Indices) /* the next man reads these, and what is let go of takes its arrays along */, [.. cloth.Palette], [.. cloth.Palette.Select(j => Undo(Bind[j]))], [.. cloth.Influences]);
    }
    private static SkinPart Remapped(SkinPart part, SkinnedModel of, Mesh mesh)
    {
        int[] to = [.. part.Palette.Select(b => Bone(of.Bones[b].Name))]; var own = Worlds([.. of.Bones]); int index = 0; while (of.Parts[index] != part) index++;
        return new(part.Name, mesh, to, [.. part.Palette.Select(b => Undo(own[b]))], [.. part.Influences], Read(of, index));
    }
    private static MorphTarget[] Read(SkinnedModel model, int index)
    {
        var part = model.Parts[index]; var pose = model.CreatePose(); var weights = new float[model.Morphs.Count]; var all = new List<MorphTarget>(); if (weights.Length == 0) return [];
        foreach (string name in part.Morphs) { Array.Clear(weights); weights[model.FindMorph(name)] = 1; pose.SetMorphs(weights); var moved = pose.Meshes[index].Vertices; all.Add(new(name, [.. moved.Select((v, i) => v.Position - part.Mesh.Vertices[i].Position)], new Vector3[moved.Length])); }
        return [.. all];
    }
}
