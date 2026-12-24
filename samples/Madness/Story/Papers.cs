using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>What a loose sheet is made of. The paper shader draws each differently.</summary>
internal enum Leaves { Squared, Ruled, Plain }

/// <summary>A sheet that somebody left lying. The player takes it, reads it in the light of the place, and says something about it.</summary>
/// <param name="Text">The prompt, such as "Read Lake's list".</param>
/// <param name="Wide">Its width in metres. It is half as high again.</param>
/// <param name="After">What the player says when it goes down again.</param>
internal sealed record Paper(string Id, string Text, float Wide, Leaves Stock, float Damp, Action<Sheet> Write, Line? After = null)
{
    public float Tall => Wide * 1.5f;

    /// <summary>Lake keeps the fourteen in order. He has looked in on them during the night, and somebody has been there before him.</summary>
    public static readonly Paper List = new("list", "Read Lake's list", .150f, Leaves.Plain, .8f, sheet =>
    {
        const float x = 120, size = 47; var hand = Pages.Hand; float y = 120; void Row(string number, string what, string? last = null, Ink ink = Ink.Pencil) { sheet.Write(number, hand, x, y, size, 130, pace: 0, line: 1.2f); sheet.Write(what, hand, x + 120, y, size, 840, pace: 0, line: 1.2f, slope: -.004f); if (last != null) sheet.Write(last, hand, x + 640, y, size, 420, ink, pace: 0, line: 1.2f, slope: -.004f); y += 82; }
        sheet.Write("Specimens, 24 January", hand, x, y, 66, 960, strong: 1.1f, pace: 0, line: 1.2f, slope: -.008f); sheet.Line([new(x, y + 112), new(620, y + 104), new(1080, y + 106)], 4.5f, pace: 0); y += 170;
        sheet.Write("1 to 6", hand, x, y, size, 220, pace: 0, line: 1.2f); sheet.Write("broken. No. 4 is on the table.", hand, x + 210, y, size, 800, pace: 0, line: 1.2f, slope: -.004f); y += 112;
        Row("7", "8 ft 0, whole"); Row("8", "7 ft 10, whole"); Row("9", "8 ft 1, whole"); Row("10", "8 ft 0, whole"); float at = y; Row("11", "8 ft 1, wings folded", "wings open"); Row("12", "7 ft 11, whole"); Row("13", "8 ft 0, whole"); Row("14", "8 ft 2, whole. The best."); 
        // Only "wings folded" is crossed out, twice and hard.
        float from = x + 120 + Sheet.Width("8 ft 1, ", hand, size) + 4, to = x + 120 + Sheet.Width("8 ft 1, wings folded", hand, size) + 6; sheet.Line([new(from, at + 42), new((from + to) / 2, at + 34), new(to, at + 36)], 7, strong: 1, pace: 0); sheet.Line([new(from + 6, at + 50), new(to - 10, at + 41)], 6, strong: 1, pace: 0);
        sheet.Line([new(x, y + 24), new(560, y + 20), new(1080, y + 25)], 3.5f, pace: 0); y += 60;
        foreach (string line in (string[])["All eight under one sheet, 2.45.", "Three. Quiet.", "Twenty past three. Quiet."]) { sheet.Write(line, hand, x, y, size, 980, pace: 0, line: 1.2f, slope: -.006f); y += 78; }
        sheet.Write("Who has touched No. 11?", hand, x, y + 40, 70, 1000, Ink.Red, 1.15f, 0, line: 1.2f, slope: -.03f); sheet.Line([new(x + 10, y + 142), new(500, y + 124), new(900, y + 108)], 8, Ink.Red, 1, 0);
    }, Lines04.List);

    /// <summary>The dog book is Carroll's. Juno has a page of her own.</summary>
    public static readonly Paper Dogs = new("dogs", "Read the dog book", .118f, Leaves.Ruled, .3f, sheet =>
    {
        const float x = 130, size = 62; var hand = Pages.Quick; float y = 128; void Say(string text, float gap = 22, float strong = 1) => y = sheet.Write(text, hand, x, y, size, 960, strong: strong, pace: 0, line: 1.07f, slope: -.003f) + gap;
        sheet.Write("JUNO", Pages.Typed, x, y, 74, 500, Ink.Print, 1.2f, 0, line: 1.2f); sheet.Write("Gedney's", hand, x, y + 6, 58, 950, pace: 0, align: TextAlign.Right, line: 1.1f); y += 150;
        Say("21 Jan.  Ate. Pulled well. Sleeps on G.'s feet."); Say("22 Jan.  Ate hers and Boris's."); Say("23 Jan.  Ate."); Say("24 Jan., 2 am.  Would not go near the sledges. None of them would. Snapped at G. when he brought the last one in. Never did that before.", 30);
        Say("3.00.  Has not eaten. Nobody has eaten.", 30); Say("3.20.  They have stopped barking. I thought that was good.", 30); Say("They sit in a row, all facing Lake's tent. I turned Boris around. He turned back.", 34); Say("3.45.  Juno has chewed through her trace. She did not run away. She went and lay down across the door of G.'s tent, looking out.", 0, 1.1f);
    }, Lines04.DogBook);

    /// <summary>Atwood measures the wind. Then he hears something in it.</summary>
    public static readonly Paper Wind = new("wind", "Read Atwood's page", .160f, Leaves.Squared, .5f, sheet =>
    {
        const float x = 110, size = 50; var hand = Pages.Hand; float y = 150; Pages.Head(sheet, true); sheet.Write("Wind at the mast, m.p.h.", hand, x, y, 58, 980, strong: 1.05f, pace: 0, line: 1.2f); y += 130;
        foreach (var (hour, much, note) in ((string, string, string)[])[("12", "9", "SW"), ("1 am", "14", "SW"), ("2", "22", "off the mountains"), ("3", "38", "gusts 50"), ("3.30", "61", "")]) { sheet.Write(hour, hand, x, y, size, 220, pace: 0, line: 1.2f); sheet.Write(much, hand, x + 250, y, size, 160, pace: 0, line: 1.2f); sheet.Write(note, hand, x + 400, y, size, 600, pace: 0, line: 1.2f); y += 84; }
        sheet.Line([new(x, y + 20), new(600, y + 15), new(1090, y + 22)], 3.5f, pace: 0); y += 62;
        float Say(string text, float s = size, Ink ink = Ink.Pencil) => y = sheet.Write(text, hand, x, y, s, 985, ink, pace: 0, line: 1.42f, slope: -.004f) + 26;
        Say("There is a note in it. Four tones, up and down, always the same four. The caves up there would do that, like blowing across a bottle."); Say("3.40.  Wind dropped to nothing. One minute by the watch."); y += 8; Say("The note did not stop.", 66);
    }, Lines04.WindPage);

    public static readonly Paper[] All = [List, Dogs, Wind];
    public static Paper Of(string id) => All.First(p => p.Id == id);
}

/// <summary>Papers that lie about in a place until somebody reads them. Add it to the places of a chapter.</summary>
internal sealed class Papers(params Papers.Left[] lies) : Place
{
    /// <summary>What lies where: about how high, how it is turned, and the fact that must be known before it is there, or null.</summary>
    /// <param name="Or">Where it lies while there is nothing at its first spot to lie on.</param>
    internal readonly record struct Left(Paper Paper, Vector3 At, float Turn, string? Since = null, Vector3? Or = null);
    private readonly Leaflet[] _leaves = [.. lies.Select(l => new Leaflet(l.Paper))]; private Vector3[] _spots = [];

    public override void Lay(World world, Level level)
    {
        _spots = [.. lies.Select(l => { var spot = Top(l.At); return l.Or is { } or && spot.Y < level.On(spot.X, spot.Z).Y + l.At.Y * .5f ? Top(or) : spot; })]; Vector3 Top(Vector3 at) => level.Floor(level.On(at.X, at.Z) + new Vector3(0, at.Y + .3f, 0), .2f);
        for (int i = 0; i < lies.Length; i++) { var (paper, since) = (lies[i].Paper, lies[i].Since); level.Add(new("paper-" + paper.Id, _spots[i], paper.Text, w => w.Say("read", w.Hero.Eye, who: paper.Id)) { Stays = true, Again = true, Grip = "take", Reach = 1.9f, When = since == null ? null : w => w.Facts.Contains(since) }); }
    }
    public override IEnumerable<float> Load(World world) { for (int i = 0; i < _leaves.Length; i++) { while (!_leaves[i].Ready) yield return i / (float)_leaves.Length; } yield return 1; }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        for (int i = 0; i < lies.Length; i++)
        {
            if (lies[i].Since is { } since && !world.Facts.Contains(since) || Vector3.DistanceSquared(sight.Eye, _spots[i]) > 400) continue;
            _leaves[i].Lie(scene, Matrix4x4.CreateRotationY(lies[i].Turn) * Matrix4x4.CreateTranslation(_spots[i] + new Vector3(0, .004f, 0)));
        }
    }
}

/// <summary>One loose sheet as a shape and a picture. It has been folded twice, so it never lies quite flat.</summary>
internal sealed class Leaflet
{
    private const int Across = 24, Along = 36; private readonly Paper _paper; private readonly Task<Sheet> _sheet; private ShaderMaterial? _look; private Mesh? _flat; private readonly Vertex[] _air = new Vertex[(Across + 1) * (Along + 1)]; private static readonly uint[] Faces = Weave();
    public Leaflet(Paper paper) { _paper = paper; Sheet Do() { var sheet = new Sheet(); paper.Write(sheet); return sheet.Finish(); } _sheet = OperatingSystem.IsBrowser() ? Task.FromResult(Do()) : Task.Run(Do); }
    public bool Ready => _sheet.IsCompleted;
    private static readonly Dictionary<string, Leaflet> Kept = [];
    /// <summary>The sheet that is held before the eyes.</summary>
    public static Leaflet Of(string id) => Kept.TryGetValue(id, out var leaf) ? leaf : Kept[id] = new(Paper.Of(id));

    private static uint[] Weave() { var ids = new List<uint>(); for (uint j = 0; j < Along; j++) for (uint i = 0; i < Across; i++) { uint a = j * (Across + 1) + i, b = a + 1, c = a + Across + 1, d = c + 1; ids.AddRange([a, c, b, b, c, d, a, b, c, b, d, c]); } return [.. ids]; }

    private ShaderMaterial Look(in Quaternion turn, float damp, float frost, float snow, float seconds)
    {
        if (_look == null) { var marks = new Atlas(Sheet.Wide, Sheet.Tall, new byte[Sheet.Wide * Sheet.Tall * 4]); _sheet.GetAwaiter().GetResult().Pixels.CopyTo(marks.Pixels, 0); marks.MarkPixelsChanged(); _look = Stock.Core.Surface("story_paper").CreateMaterial(new PbrMaterial(Vector4.One, 0, .85f)).With("marks", new TextureMap(marks, WrapS: 33071, WrapT: 33071, Anisotropy: 8)); }
        var q = turn.W < 0 ? -turn : turn; return _look.With("leaf", new Vector4(11 + _paper.Id.GetHashCodeStable() % 80 + 1000 * (1 + (int)_paper.Stock), Math.Clamp(damp, 0, .99f) + Floor(Math.Clamp(snow, 0, 1) * 10), frost, 1)).With("written", new Vector4(1.1f, 1, 0, 0)).With("pick", default(Vector4)).With("lies", new Vector4(q.X, q.Y, q.Z, seconds % 600));
    }

    // Folded across and along: each quarter bows a little, and the corners stand up.
    private void Shape(Vertex[] v, float curl, float wind, float seconds)
    {
        float w = _paper.Wide, t = _paper.Tall; Vector3 Point(float a, float b)
        {
            float x = a - .5f, z = b - .5f, fold = -.0016f * (Exp(-Abs(x) * 26) + .7f * Exp(-Abs(z) * 30)), bow = .0022f * Sin(Abs(x) * 2 * PI) + .0016f * Sin(Abs(z) * 2 * PI), corner = Pow(Abs(x) * 2, 4) * Pow(Abs(z) * 2, 4) * .006f;
            float free = z < 0 ? Pow(-z * 2, 1.6f) : Pow(z * 2, 3) * .25f, beat = .5f + .5f * Sin(seconds * 21 + x * 5) * Sin(seconds * 6.7f); return new(x * w, fold + bow + corner + curl * x * x * w + wind * free * (.004f + .012f * beat), z * t);
        }
        for (int j = 0; j <= Along; j++) for (int i = 0; i <= Across; i++)
        {
            float a = i / (float)Across, b = j / (float)Along; const float e = .01f; var normal = Vector3.Normalize(Vector3.Cross(Point(a, b + e) - Point(a, b - e), Point(a + e, b) - Point(a - e, b))); v[j * (Across + 1) + i] = new(Point(a, b), normal, Vector4.One, new(a, b));
        }
    }

    /// <summary>It lies on something.</summary>
    public void Lie(Scene scene, in Matrix4x4 at)
    {
        if (!Ready) return; if (_flat == null) { var v = new Vertex[_air.Length]; Shape(v, 0, 0, 0); _flat = new Mesh(v, Faces); }
        scene.Add(new Mesh(_flat.Vertices, Faces) { Shading = Look(Quaternion.CreateFromRotationMatrix(at), _paper.Damp, 0, 0, 0) }, [new Instance(at, Vector4.One)]);
    }
    /// <summary>Somebody holds it before the eyes. Its lower edge is in the hands, the upper one belongs to the wind.</summary>
    public void Rise(Scene scene, in Matrix4x4 at, float wind, float frost, float snow, float seconds, float tone)
    {
        int first = scene.Batches.Count; Shape(_air, .22f, wind, seconds); scene.Add(new Mesh(_air, Faces) { Shading = Look(Quaternion.CreateFromRotationMatrix(at), _paper.Damp, frost, snow, seconds) }, [new Instance(at, new Vector4(tone, tone, tone, 1))]); scene.Batches[first] = scene.Batches[first] with { Passes = RenderPass.Color };
    }
    public float Tall => _paper.Tall;
}
