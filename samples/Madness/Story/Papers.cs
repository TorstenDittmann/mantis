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
/// <param name="Ripped">It was torn out of a book, along its left side.</param>
internal sealed record Paper(string Id, string Text, float Wide, Leaves Stock, float Damp, Action<Sheet> Write, Line? After = null, bool Ripped = false)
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

    /// <summary>
    /// The page after chapter 4, before the one of chapter 5. Lake breaks off in the middle of a word, and somebody else goes on with his pencil. Whoever that
    /// is draws a man as they are made themselves, with five ends, and counts them in dots. No hand shakes there.
    /// </summary>
    public static readonly Paper Torn = new("torn", "", .112f, Leaves.Squared, .7f, sheet =>
    {
        const float x = 150, size = 52; var hand = Pages.Hand; float y = 96; void Say(string text) => y = sheet.Write(text, hand, x, y, size, 940, pace: 0, line: 1.42f, slope: -.005f) + 6;
        Say("No. 4, contd.  3.50 a.m."); Say("Five lobes. A nerve to everything."); Say("No blood. It will not set."); Say("G. says that it is warm."); Say("That is the sto"); float end = x + Sheet.Width("That is the sto", hand, size);
        sheet.Line([new(end - 6, y - 32), new(end + 60, y - 26), new(end + 190, y + 6), new(end + 330, y + 74), new(end + 420, y + 150)], 6, strong: 1, pace: 0, shake: 5);
        // The other one. First where the man ends, then the five lines, then the cut, then the count.
        const float left = 225, top = 700, wide = 790; if (Drawing.Of("man") is { } man) sheet.Sketch(man, left, top, wide, 6.5f, 2.2f);
        Vector2 middle = new(left + wide * .5f, top + wide * .485f); Vector2 To(Vector2 from, float r, int k) { var (s, c) = SinCos(k * Tau / 5); return from + new Vector2(s, -c) * r; }
        for (int k = 0; k < 5; k++) sheet.Line([To(middle, wide * .545f, k), To(middle, wide * .545f, k + 1)], 2.4f, strong: .75f, pace: .28f, shake: 0);
        sheet.Line([middle + new Vector2(0, -150), middle + new Vector2(0, 62)], 4.5f, strong: 1, pace: .5f, shake: 0); for (int k = 0; k < 5; k++) { float at = -128 + k * 42; sheet.Line([middle + new Vector2(-21, at), middle + new Vector2(21, at)], 3, strong: 1, pace: .07f, shake: 0); }
        void Dot(Vector2 at) => sheet.Line([at, at + new Vector2(1.5f, 0)], 13, strong: 1, pace: .11f, shake: 0);
        for (int k = 0; k < 5; k++) { var at = To(middle, wide * .625f, k); var (s, c) = SinCos(k * Tau / 5); for (int n = 0; n <= k; n++) Dot(at + new Vector2(c, s) * (n - k * .5f) * 25); }
        // Beside him, smaller, how it ought to be.
        var own = new Vector2(1045, 1650); var star = new Vector2[11]; for (int k = 0; k < 11; k++) star[k] = To(own, 0, 0) + (k % 2 == 0 ? To(default, 80, k / 2) : new Vector2(SinCos((k / 2 + .5f) * Tau / 5).Sin, -SinCos((k / 2 + .5f) * Tau / 5).Cos) * 29); sheet.Line(star, 4.5f, strong: 1, pace: 1.1f, shake: 0); Dot(own);
    }, Ripped: true);

    /// <summary>
    /// Lake's list once more, as it lies in the city in chapter 12. One of those that it counts has read it. The numbers are crossed out, and in their place stands
    /// what each of them is called. Below the question who touched No. 11, No. 11 has signed.
    /// </summary>
    public static readonly Paper Names = new("names", "Read what lies there", .150f, Leaves.Plain, 1, sheet =>
    {
        List!.Write(sheet); const float x = 120; void Dot(float px, float py, float wide) => sheet.Line([new(px, py), new(px + 1.5f, py)], wide, strong: 1, pace: 0, shake: 0);
        // A name is three to five signs, and each sign one to five dots around a middle. The same number always gives the same name.
        void Name(int who, float px, float py, float size = 1) { int signs = 3 + who * 7 % 3; for (int s = 0; s < signs; s++) { int dots = 1 + (who * who * 3 + s * s * 2 + who * s * 7 + s + 2) % 5; for (int d = 0; d < dots; d++) { var (sin, cos) = SinCos(d * Tau / 5); float r = dots == 1 ? 0 : 15 * size; Dot(px + s * 50 * size + sin * r, py - cos * r, 12 * size); } } }
        void Out(float px, float py, float wide) => sheet.Line([new(px, py), new(px + wide, py)], 4.5f, strong: 1, pace: 0, shake: 0);
        Out(x - 8, 322, 150); for (int k = 0; k < 8; k++) { float y = 402 + k * 82 + 36; Out(x - 8, y, 62); Name(k + 7, k == 4 ? 1012 : 860, y, k == 4 ? .60f : 1); }
        // The six that were broken stand together, below a star. That is how one buries them.
        var star = new Vector2[11]; for (int k = 0; k < 11; k++) { var (sin, cos) = SinCos(k * PI / 5); star[k] = new Vector2(970, 1118) + new Vector2(sin, -cos) * (k % 2 == 0 ? 26 : 10); } sheet.Line(star, 3.5f, strong: 1, pace: 0, shake: 0); for (int k = 0; k < 6; k++) Name(k + 1, 820 + k % 2 * 185, 1185 + k / 2 * 62, .72f);
        Name(11, x + 20, 1590, 1.15f);
    }, Lines12.Names);

    /// <summary>
    /// The way to the round tower, in chapter 10. Carroll has listed stores on it, and somebody who does not need his list has drawn over it: the five-sided house
    /// below, the choked way, the room, and above them the tower with its ramp, each with its number in dots. Whoever did it has never lifted the pencil twice.
    /// </summary>
    public static readonly Paper Way = new("way", "Unfold the paper", .150f, Leaves.Squared, .55f, sheet =>
    {
        const float x = 120; var hand = Pages.Quick; float y = 110; sheet.Write("Stores, 22 January", hand, x, y, 60, 960, strong: .55f, pace: 0, line: 1.2f); y += 130;
        foreach (string line in (string[])["petrol, 9 cans", "matches, 4 doz.", "pemmican, 60 tins", "rope", "tarpaulins, 3", "sledges, 3"]) { sheet.Write(line, hand, x, y, 52, 900, strong: .42f, pace: 0, line: 1.2f); y += 92; }
        void Draw(Vector2[] line, float thick = 4, float strong = 1) => sheet.Line(line, thick, strong: strong, pace: 0, shake: 0); void Dot(Vector2 at) => sheet.Line([at, at + new Vector2(1.5f, 0)], 13, strong: 1, pace: 0, shake: 0);
        Vector2 Ring(Vector2 middle, float r, float turn) { var (s, c) = SinCos(turn); return middle + new Vector2(s, -c) * r; }
        void Number(Vector2 at, int n) { if (n == 1) Dot(at); else for (int k = 0; k < n; k++) Dot(Ring(at, 19, k * Tau / n)); }
        // The tower: its wall in two lines with the joints between them, and the ramp that winds inward and up.
        var tower = new Vector2(690, 610); foreach (float r in (float[])[372, 340]) Draw([.. Enumerable.Range(0, 97).Select(k => Ring(tower, r, k * Tau / 96))], r > 350 ? 6 : 3.5f); for (int k = 0; k < 40; k++) Draw([Ring(tower, 343, k * Tau / 40), Ring(tower, 369, k * Tau / 40)], 2.2f, .8f);
        Vector2 Ramp(float share, float wide) => Ring(tower, 322 - 232 * share - wide * (1 - .45f * share), 3.4f + share * 2.6f * Tau); foreach (float wide in (float[])[0, 46]) Draw([.. Enumerable.Range(0, 181).Select(k => Ramp(k / 180f, wide))], 3.6f); // Light falls into it from one side, as it does at noon. The way down lies in shadow where the wall stands before it, so one sees how deep it is.
        for (int k = 0; k < 620; k++) { float share = k / 620f, dark = .5f - .5f * Cos(3.4f + share * 2.6f * Tau - .7f), deep = dark * (.55f + .45f * share); if (deep < .10f + .16f * (k % 3)) continue; Draw([Ramp(share, 46), Ramp(share + .0016f, 46 - 43 * Min(1, deep * 1.15f))], 1.9f, .35f + .6f * deep); }
        for (int k = 0; k < 150; k++) { float turn = k * Tau / 150, dark = .5f + .5f * Cos(turn - .7f); if (dark > .35f) Draw([Ring(tower, 88, turn), Ring(tower, 88 - 40 * dark, turn + .10f)], 1.8f, .85f * dark); }
        // Reliefs go around the wall, a star and a coil by turns, each no larger than a grain of rice.
        for (int k = 0; k < 30; k++) { float turn = (k + .5f) * Tau / 30; var at = Ring(tower, 396, turn); if (at.X < 480 && at.Y < 860) continue; if (k % 2 == 0) Draw([.. Enumerable.Range(0, 6).Select(j => Ring(at, 13, turn + j * 2 * Tau / 5))], 2); else Draw([.. Enumerable.Range(0, 26).Select(j => Ring(at, 1.5f + j * .46f, turn + j * .52f))], 2); }
        for (int k = 0; k < 5; k++) Draw([Ring(tower, 62, k * Tau / 5), Ring(tower, 62, (k + 2) * Tau / 5)], 2.6f);
        // Three sledges stand at the wall, each as two runners.
        for (int k = 0; k < 3; k++) { var at = new Vector2(486 + k * 62, 868 + k * 19); foreach (float side in (float[])[-9, 9]) Draw([at + new Vector2(side, -30), at + new Vector2(side, 24), at + new Vector2(side * .5f, 34)], 4); }
        // The way: two walls with a hall, a room and a turn, and the place where the roof has come down.
        void Walls(Vector2 a, Vector2 b, float half = 17) { var way = Vector2.Normalize(b - a); var side = new Vector2(-way.Y, way.X) * half; Draw([a + side, b + side], 4.2f); Draw([a - side, b - side], 4.2f); }
        Walls(new(690, 988), new(690, 1150)); Draw([new(630, 1150), new(750, 1150), new(750, 1270), new(630, 1270), new(630, 1150)], 5); Walls(new(752, 1210), new(1000, 1210)); Walls(new(1019, 1229), new(1019, 1420)); Walls(new(1019, 1190), new(1019, 1120));
        for (int k = 0; k < 7; k++) Draw([new(992 + k * 9, 1112 - k % 3 * 16), new(1010 + k * 9, 1086 - k % 2 * 20)], 5);
        void Shade(Vector2 from, Vector2 along, Vector2 stroke, int n) { for (int k = 0; k < n; k++) Draw([from + along * (k / (float)n), from + along * (k / (float)n) + stroke * (.75f + .25f * Sin(k * 1.7f))], 1.8f, .6f); }
        Shade(new(632, 1152), new(0, 116), new(30, 9), 22); Shade(new(632, 1153), new(116, 0), new(8, 22), 22); Shade(new(675, 990), new(0, 158), new(13, 5), 30); Shade(new(754, 1194), new(244, 0), new(5, 13), 46); Shade(new(1004, 1230), new(0, 190), new(13, 5), 36);
        // The five-sided house, seen from above, and the black mouth in it, filled with one line that goes to and fro.
        var house = new Vector2(1019, 1555); foreach (float r in (float[])[134, 112]) Draw([.. Enumerable.Range(0, 6).Select(k => Ring(house, r, k * Tau / 5))], r > 120 ? 6 : 3); for (int k = 0; k < 5; k++) for (int j = 0; j < 16; j++) { float dark = .5f + .5f * Cos((k + .5f) * Tau / 5 - .7f + PI), t = j / 16f; if (dark > .3f) Draw([Vector2.Lerp(Ring(house, 132, k * Tau / 5), Ring(house, 132, (k + 1) * Tau / 5), t), Vector2.Lerp(Ring(house, 114, k * Tau / 5), Ring(house, 114, (k + 1) * Tau / 5), t)], 2, dark); } for (int k = 0; k < 5; k++) Draw([Ring(house, 110, k * Tau / 5), Ring(house, 46, k * Tau / 5)], 2.4f, .8f); Draw([.. Enumerable.Range(0, 34).Select(k => house + new Vector2((k % 2 * 2 - 1) * 34 * Sqrt(Max(0, 1 - Pow(k / 16.5f - 1, 2))), -34 + k * 2.1f))], 5);
        Number(new(1128, 400), 1); Number(new(570, 1210), 2); Number(new(880, 1155), 3); Number(new(930, 1330), 4); Number(new(835, 1560), 5);
        // Below lies a hand's breadth of the pattern they have on every wall, because there was room for it.
        for (int row = 0; row < 3; row++) Draw([.. Enumerable.Range(0, 121).Select(k => { float a = k / 120f; return new Vector2(130 + a * 560, 1590 + row * 14 + 34 * Sin(a * Tau * 5 + row * Tau / 3)); })], 3.2f, .9f);
    }, Lines10.Sketch);

    public static readonly Paper[] All = [List, Dogs, Wind, Torn, Names, Way];
    public static Paper Of(string id) => All.First(p => p.Id == id);
}

/// <summary>Papers that lie about in a place until somebody reads them. Add it to the places of a chapter.</summary>
internal sealed class Papers(params Papers.Left[] lies) : Place
{
    /// <summary>What lies where: about how high, how it is turned, and the fact that must be known before it is there, or null.</summary>
    /// <param name="Or">Where it lies while there is nothing at its first spot to lie on.</param>
    internal readonly record struct Left(Paper Paper, Vector3 At, float Turn, string? Since = null, Vector3? Or = null);
    private readonly Leaflet[] _leaves = [.. lies.Select(l => new Leaflet(l.Paper))]; private Vector3[] _spots = []; private bool _shown;

    public override void Lay(World world, Level level)
    {
        _spots = [.. lies.Select(l => { var spot = Top(l.At); return l.Or is { } or && spot.Y < level.On(spot.X, spot.Z).Y + l.At.Y * .5f ? Top(or) : spot; })]; // Some places lay their floors later. Then it lies as high as it was told.
        Vector3 Top(Vector3 at) { var from = level.On(at.X, at.Z) + new Vector3(0, at.Y + .3f, 0); var top = level.Floor(from, .2f); return top == from ? from - new Vector3(0, .3f, 0) : top; }
        for (int i = 0; i < lies.Length; i++) { var (paper, since) = (lies[i].Paper, lies[i].Since); level.Add(new("paper-" + paper.Id, _spots[i], paper.Text, w => w.Say("read", w.Hero.Eye, who: paper.Id)) { Stays = true, Again = true, Grip = "take", Reach = lies[i].At.Y < .3f ? 2.4f : 1.9f, When = since == null ? null : w => w.Facts.Contains(since) }); }
    }
    public override IEnumerable<float> Load(World world) { for (int i = 0; i < _leaves.Length; i++) { while (!_leaves[i].Ready) yield return i / (float)_leaves.Length; _leaves[i].Keep(); } yield return 1; }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        // Once, far too small to be seen: so its shader is there before somebody comes near.
        if (!_shown && _leaves.All(l => l.Ready)) { _shown = true; foreach (var leaf in _leaves) leaf.Lie(scene, Matrix4x4.CreateScale(1e-4f) * Matrix4x4.CreateTranslation(sight.Eye - new Vector3(0, .5f, 0))); }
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
    private const int Across = 24, Along = 120; private readonly Paper _paper; private readonly Task<Sheet> _sheet; private ShaderMaterial? _look; private Mesh? _flat; private readonly Vertex[] _air = new Vertex[(Across + 1) * (Along + 1)]; private static readonly uint[] Faces = Weave();
    public Leaflet(Paper paper) { _paper = paper; Sheet Do() { var sheet = new Sheet(); paper.Write(sheet); return sheet.Finish(); } _sheet = OperatingSystem.IsBrowser() ? Task.FromResult(Do()) : Task.Run(Do); }
    public bool Ready => _sheet.IsCompleted;
    private static readonly Dictionary<string, Leaflet> Kept = Stock.Passing(new Dictionary<string, Leaflet>());
    /// <summary>The sheet that is held before the eyes.</summary>
    public static Leaflet Of(string id) => Kept.TryGetValue(id, out var leaf) ? leaf : Kept[id] = new(Paper.Of(id));
    /// <summary>One that lies in this chapter is the one that is held later, so nobody waits for its writing.</summary>
    public void Keep() => Kept[_paper.Id] = this;

    private static uint[] Weave() { var ids = new List<uint>(); for (uint j = 0; j < Along; j++) for (uint i = 0; i < Across; i++) { uint a = j * (Across + 1) + i, b = a + 1, c = a + Across + 1, d = c + 1; ids.AddRange([a, c, b, b, c, d, a, b, c, b, d, c]); } return [.. ids]; }

    private ShaderMaterial Look(in Quaternion turn, float damp, float frost, float snow, float seconds, float written = 1e6f)
    {
        if (_look == null) { var marks = _sheet.GetAwaiter().GetResult().Marks; _look = Stock.Core.Surface("story_paper").CreateMaterial(new PbrMaterial(Vector4.One, 0, .85f)).With("marks", new TextureMap(marks, WrapS: 33071, WrapT: 33071, Anisotropy: 8)); }
        var q = turn.W < 0 ? -turn : turn; return _look.With("leaf", new Vector4(11 + _paper.Id.GetHashCodeStable() % 80 + 1000 * (1 + (int)_paper.Stock), Math.Clamp(damp, 0, .99f) + Floor(Math.Clamp(snow, 0, 1) * 10), frost, 1)).With("written", written > 1e5f ? new Vector4(1.1f, 1, 0, 0) : Progress(written)).With("pick", default(Vector4)).With("lies", new Vector4(q.X, q.Y, q.Z, seconds % 600));
    }

    // Folded across and along: each quarter bows a little, and the corners stand up.
    private void Shape(Vertex[] v, float curl, float wind, float seconds, Func<Vector2, float>? ground = null)
    {
        // A torn edge wanders, in long bites and in short ones.
        float Tear(float b) => _paper.Ripped ? .012f + .050f * Sheet.Noise(b * 5.1f, 3) + .022f * Sheet.Noise(b * 19, 7) + .009f * Sheet.Noise(b * 61, 11) : 0;
        float w = _paper.Wide, t = _paper.Tall; Vector3 Point(float a, float b)
        {
            float x = a - .5f, z = b - .5f, fold = -.0016f * (Exp(-Abs(x) * 26) + .7f * Exp(-Abs(z) * 30)), bow = .0022f * Sin(Abs(x) * 2 * PI) + .0016f * Sin(Abs(z) * 2 * PI), corner = Pow(Abs(x) * 2, 4) * Pow(Abs(z) * 2, 4) * .006f;
            float free = z < 0 ? Pow(-z * 2, 1.6f) : Pow(z * 2, 3) * .25f, beat = .5f + .5f * Sin(seconds * 21 + x * 5) * Sin(seconds * 6.7f); return new(x * w, fold + bow + corner + curl * x * x * w + wind * free * (.004f + .012f * beat) + (ground?.Invoke(new(x * w, z * t)) ?? 0), z * t);
        }
        for (int j = 0; j <= Along; j++) for (int i = 0; i <= Across; i++)
        {
            float b = j / (float)Along, a = Tear(b); a += (1 - a) * i / Across; const float e = .01f; var normal = Vector3.Normalize(Vector3.Cross(Point(a, b + e) - Point(a, b - e), Point(a + e, b) - Point(a - e, b))); v[j * (Across + 1) + i] = new(Point(a, b), normal, Vector4.One, new(a, b));
        }
    }

    private Vector4 Progress(float seconds) => new(Math.Clamp(seconds / Max(.1f, _sheet.GetAwaiter().GetResult().Seconds), 0, 1) * 1.02f, 0, 0, 0);

    /// <summary>It lies on something.</summary>
    /// <param name="written">Seconds since somebody began to write on it.</param>
    /// <param name="ground">How high it lies there at a place of the sheet, if that is not flat.</param>
    public void Lie(Scene scene, in Matrix4x4 at, float written = 1e6f, Func<Vector2, float>? ground = null)
    {
        if (!Ready && ground == null) return; if (_flat == null) { var v = new Vertex[_air.Length]; Shape(v, 0, 0, 0, ground); _flat = new Mesh(v, Faces); }
        scene.Add(new Mesh(_flat.Vertices, Faces) { Shading = Look(Quaternion.CreateFromRotationMatrix(at), _paper.Damp, 0, 0, 0, written) }, [new Instance(at, Vector4.One)]);
    }
    /// <summary>Somebody holds it before the eyes. Its lower edge is in the hands, the upper one belongs to the wind.</summary>
    public void Rise(Scene scene, in Matrix4x4 at, float wind, float frost, float snow, float seconds, float tone)
    {
        int first = scene.Batches.Count; Shape(_air, .22f, wind, seconds); scene.Add(new Mesh(_air, Faces) { Shading = Look(Quaternion.CreateFromRotationMatrix(at), _paper.Damp, frost, snow, seconds) }, [new Instance(at, new Vector4(tone, tone, tone, 1))]); scene.Batches[first] = scene.Batches[first] with { Passes = RenderPass.Color };
    }
    public float Tall => _paper.Tall;
}
