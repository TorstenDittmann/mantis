using static System.Math;

/// <summary>
/// The music. One theme carries it: the oath, FIDEM SERVABO VSQVE AD MORTEM, a line that can be sung on its words. It climbs
/// D E F A G and falls back, and its last word never comes to rest. Every form of it in the game stops on the open fifth
/// degree, because the oath cannot end. Only the two endings resolve it.
/// </summary>
static class Score
{
    // Sixteen beats each. The first asks, the second climbs higher and asks again.
    const string OathA = "D4:2=fi E4:1=dem F4:1=ser | A4:3=va G4:1=bo | F4:1.5=us E4:.5=que D4:1=ad Bb3:1=a | A3:2=mor E4:2=tem";
    const string OathB = "D4:2=fi E4:1=dem F4:1=ser | C5:3=va Bb4:1=bo | A4:1.5=us G4:.5=que F4:1=ad G4:1=a | E4:2=mor E4:2=tem";
    // In the light, and at last with an end.
    const string DawnA = "D4:2=fi E4:1=dem F#4:1=ser | A4:3=va G4:1=bo | F#4:1.5=us E4:.5=que D4:1=ad B3:1=a | A3:2=mor E4:2=tem";
    const string DawnB = "D4:2=fi E4:1=dem F#4:1=ser | D5:3=va B4:1=bo | A4:1.5=us G4:.5=que F#4:1=ad E4:1=a | E4:2=mor D4:2=tem";

    static Func<Dice, Stereo> Loop(double beat, double beats, Action<Stage> play, double hall = 3.4, double wet = .8, double dark = 4600) => dice => { var s = new Stage(beat * beats + 3, beat, dice); play(s); return s.Finish(beat * beats, hall, wet, dark); };
    static Func<Dice, Stereo> Once(double beat, double seconds, Action<Stage> play, double hall = 4.2, double wet = .85, double dark = 4600) => dice => { var s = new Stage(seconds, beat, dice); play(s); return s.Finish(0, hall, wet, dark).Each(c => c.Fade(.002, 1.5)); };
    static List<Note> N(string text, double at = 0, double shift = 0) => Sheet.Read(text, shift, at);
    static List<Note> Beat(this List<Note> notes, params double[] accents) => [.. notes.Select(n => n with { Loud = Min(1, n.Loud * accents[(int)Round(n.At) % accents.Length]) })];
    static List<Note> Stretch(this List<Note> notes, double by) => [.. notes.Select(n => n with { At = n.At * by, Length = n.Length * by })];
    static string Bars(string order, Dictionary<string, string> bars) => string.Join(" ", order.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(b => bars[b]));

    public static void Write(Book book)
    {
        Title(book); Pass(book); Elegy(book); Duel(book); Walls(book); Crypt(book); Chapel(book); Courteous(book); House(book); Burning(book); Dawn(book); Scenes(book); Strokes(book);
    }

    // A cello alone in the snow says the oath. Voices behind it hum along, and forget how it ends.
    static void Title(Book book) => book.Layers("music_title", -20, 3, ("", Loop(1, 64, s =>
    {
        s.Strings(Bowed.Basses, N("p D2:16 | Bb1:8 G1:4 A1:4 | D2:12 F2:4 | Bb1:8 Eb2:4 A1:4"), .34, .25, .5);
        s.Wheel([38, 45], [], .045, -.5, .6);
        s.Strings(Bowed.Cello, [.. N("mp " + OathA, 8, -12), .. N("mf " + OathB, 32, -12), .. N("p A3:3 G3:1 | F3:1.5 E3:.5 D3:2", 50)], .62, -.12, .25, glide: .11);
        s.Strings(Bowed.Violas, N("r:8 pp D3+F3:4 F3+Bb3:3 D3+Bb3:1 | D3+F3:2 Eb3+G3:2 E3+A3:4 | r:8 | p F3+A3:4 | A3+C4:3 Bb3+D4:1 | A3+D4:2 G3+Bb3:2 | E3+A3:2 E3+C#4:2 | pp Eb3+A3:8 D3+A3:8"), .36, .3, .6);
        s.Strings(Bowed.Violins, N("r:24 ppp A5+E6:8 | r:16 pp A5+Eb6:8 | ppp A5+D6:8"), .28, -.4, .8, Bow.Glass);
        s.Choir(0, N("ppp D3:8 | Bb2:4 Eb3:2 A2:2", 48), .5, -.3, .9, "m"); s.Choir(1, N("pp D3:2=fi E3:1=dem F3:1=ser | A3:3=va G3:1=bo | F3:4=u | E3:4=m", 48), .55, .25, .9);
        s.Cimbalom([.. Orchestra.Roll(N("pp A4:3", 25), 9), .. N("p F4:.33 E4:.33 D4:.34 mp A3:4", 28), .. N("pp D5:2 A4:2 F4:4", 2), .. Orchestra.Roll(N("ppp E5:4", 58), 10)], .30, .45, .55, .3);
        s.Bells(N("p D3:16 r:32 pp A3:4"), .34, 12, .3, -.2, .95);
    }, 4.6, .95)));

    // The road in winter. Open fifths that drift like cloud, a horn that nobody answers. Underneath, when something moves
    // among the trees, a heart.
    static void Pass(Book book) => book.Layers("music_pass", -20, 3,
        ("a", Loop(1, 48, s =>
        {
            s.Strings(Bowed.Cellos, N("pp D3+A3:8 | C3+G3:8 | Bb2+F3:8 | G2+D3:8 | Bb2+F3:8 | A2+E3:8"), .5, -.25, .6); s.Strings(Bowed.Violas, N("pp E4:4 F4:4 | D4:8 | C4:4 D4:4 | A3:8 | D4:4 F4:4 | D4:4 E4:4"), .42, .3, .65);
            s.Strings(Bowed.Basses, N("ppp D2:8 | C2:8 | Bb1:8 | G1:8 | Bb1:8 | A1:8"), .4, .2, .6); s.Strings(Bowed.Violins, N("r:16 ppp C6:8 A5:8 | r:4 F5+Bb5:8 E5+A5:4"), .24, -.45, .85, Bow.Glass);
            s.Brass(N("p D3:2 E3:1 F3:1 | A3:5 r:9 | pp A3:2 G3:1 F3:1 | E3:6", 9), .5, .5, 1, 1, .6);
            s.Cimbalom(N("r:3 p D5:.5 E5:.5 F5:.5 A5:3.5 | r:12 pp C5:.5 D5:.5 G4:3 | r:8 p Bb4:.33 A4:.33 F4:.34 D4:3 | r:3 pp E5:1 A4:4"), .34, .4, .5, .35, 1.2);
        }, 4.2, .95)),
        ("b", Loop(1, 48, s =>
        {
            s.Pluck(N("mf D2:1.5 p D2:.5 r:1 mp A1:1 | mf D2:1.5 p Eb2:.5 r:1 mp D2:1").Again(6, 8), .6); s.Drums(N("mf D2:.33 p D2:1.17 r:.5 pp D2:1 p D2:1").Again(12, 4), 58, .8, .42, .1, .6);
            s.Strings(Bowed.Violins, N("pp D5+Eb5:8 | p C5+D5:8 | mp Bb4+Eb5:8 | p A4+Bb4:8 | mp D5+Eb5:8 | mf C#5+D5:4 E5+F5:4"), .36, -.35, .5, Bow.Shiver);
            s.Strings(Bowed.Cellos, N("r:6 p D3:.5 Eb3:.5 D3:1 | r:6 C#3:.5 D3:.5 A2:1").Again(3, 16), .42, -.2, .35, Bow.Bite);
        })));

    // For the brothers. The oath in three, as a lament, the way one hums at a bedside.
    static void Elegy(Book book) => book.Layers("music_elegy", -21, 3, ("", Loop(1, 42, s =>
    {
        s.Strings(Bowed.Violins, N("mp D4:2 E4:1 | F4:2 A4:1 | A4:2 G4:1 | F4:1.5 E4:.5 D4:1 | Bb3:2 A3:1 | E4:3 | r:3 | mf D4:2 E4:1 | F4:2 C5:1 | C5:2 Bb4:1 | A4:1.5 G4:.5 F4:1 | mp G4:2 F4:1 | E4:3 | r:3"), .5, -.35, .5);
        s.Strings(Bowed.Viola, N("mp D4:2 E4:1 | F4:2 A4:1 | A4:2 G4:1 | F4:1.5 E4:.5 D4:1 | Bb3:2 A3:1 | E4:3 | p E4:1 F4:1 C#4:1"), .32, .1, .3);
        s.Strings(Bowed.Violas, N("p F3+A3:3 | A3+C4:3 | Bb3+D4:3 | F3+Bb3:3 | Eb3+G3:2 E3+G3:1 | E3+A3:2 G3+C#4:1 | E3+A3:3 | mp F3+A3:3 | A3+C4:3 | Bb3+D4:2 G3+D4:1 | A3+D4:3 | G3+Bb3:3 | p A3+D4:1 G3+C#4:2 | E3+A3:3"), .42, .3, .5);
        s.Strings(Bowed.Cellos, N("p D3:3 | F2:3 | G2:3 | Bb2:3 | G2:2 A2:1 | A2:3 | A2:1 B2:1 C#3:1 | mp D3:3 | F2:3 | G2:3 | F2:3 | E2:3 | A2:3 | A2:1 B2:1 C#3:1"), .5, .1, .45); s.Strings(Bowed.Basses, N("pp D2:3 | F1:3 | G1:3 | Bb1:3 | G1:2 A1:1 | A1:6 | p D2:3 | F1:3 | G1:3 | F1:3 | E1:3 | A1:6"), .4, .3, .5);
        s.Choir(2, N("pp A3:3 | C4:3 | D4:3 | D4:3 | D4:3 | C#4:3", 21), .42, -.1, .95, "u"); s.Choir(1, N("pp F3:3 | A3:3 | Bb3:3 | A3:3 | Bb3:3 | A3:3", 21), .34, .2, .95, "u");
        s.Cimbalom(N("pp D3:.5 A3 F4 r:1.5 | F3:.5 C4 A4 r:1.5 | G3:.5 D4 Bb4 r:1.5 | Bb2:.5 F3 D4 r:1.5 | G2:.5 D3 Bb3 r:.5 A2:.5 E3 | A3:3 | r:3").Again(2, 21), .24, .5, .5, .25, 1.1);
    }, 4.2, .9)));

    // Steel. Seven beats to the bar, two and two and three, the limping dances of the Carpathians. The cimbalom never stops.
    static void Duel(Book book)
    {
        const double Beat = .3; const string Order = "d1 d2 eb a7 d1 bb gm ab d1 d2 eb cs bb gm a7 ab";
        var run = new Dictionary<string, string> { ["d1"] = "D3:1 A3 D4 A3 F4 E4 D4", ["d2"] = "D3:1 A3 F4 D4 A4:.5 G#4 A4:1 F4", ["eb"] = "Eb3:1 Bb3 Eb4 Bb3 G4 F4 Eb4", ["a7"] = "A2:1 E3 C#4 E3 G4:.5 F4 E4:1 C#4", ["bb"] = "Bb2:1 F3 D4 F3 Bb4 A4 F4", ["gm"] = "G2:1 D3 Bb3 D3 G4 A4 Bb4", ["cs"] = "C#3:1 G3 Bb3 G3 E4 F4 G4", ["ab"] = "A2:1 E3 C#4 E3 Bb4:.5 A4 G4 F4 E4 C#4" };
        var low = new Dictionary<string, string> { ["d1"] = "D2:2 A2:2 D2:3", ["d2"] = "D2:2 D3:2 A2:3", ["eb"] = "Eb2:2 Bb2:2 Eb2:3", ["a7"] = "A1:2 E2:2 A1:3", ["bb"] = "Bb1:2 F2:2 Bb1:3", ["gm"] = "G1:2 D2:2 G2:3", ["cs"] = "C#2:2 G2:2 C#2:3", ["ab"] = "A1:2 E2:2 C#2:3" };
        var bow = new Dictionary<string, string> { ["d1"] = "D3:.5 D3 D3 D3 F3 E3 D3 D3 A3 A3 F3 E3 D3 C#3", ["d2"] = "D3:.5 D3 D3 D3 A3 G#3 A3 D3 F3 F3 E3 E3 D3 D3", ["eb"] = "Eb3:.5 Eb3 Eb3 Eb3 G3 F3 Eb3 Eb3 Bb3 Bb3 G3 F3 Eb3 D3", ["a7"] = "A2:.5 A2 A2 A2 E3 F3 E3 C#3 G3 G3 F3 F3 E3 C#3", ["bb"] = "Bb2:.5 Bb2 Bb2 Bb2 D3 C3 Bb2 Bb2 F3 F3 D3 C3 Bb2 A2", ["gm"] = "G2:.5 G2 G2 G2 Bb2 A2 G2 G2 D3 D3 Bb2 A2 G2 F2", ["cs"] = "C#3:.5 C#3 C#3 C#3 E3 G3 E3 C#3 Bb3 Bb3 G3 G3 E3 E3", ["ab"] = "A2:.5 A2 A2 A2 C#3 E3 C#3 A2 Bb2 Bb2 C#3 C#3 E3 G3" };
        double[] limp = [1, .62, .88, .6, 1, .66, .74]; const double End = 112;
        book.Layers("music_duel", -16, 3.5,
            ("a", Loop(Beat, End, s =>
            {
                s.Cimbalom(N("mf " + Bars(Order, run)).Beat(limp), .46, .32, .42, .42, .8); s.Pluck(N("f " + Bars(Order, low)).Beat(1, 1, .8, 1, .95), .62, -.15); s.Strings(Bowed.Basses, N("mf " + Bars(Order, low)), .34, .3, .45, Bow.Short);
                s.Drums(N("f D2:2 mp D2:1 p D2:1 mf D2:1 p D2:1 mp D2:1 | f D2:2 mp D2:1.5 pp D2:.5 mf D2:1 mp D2:.5 p D2:.5 mp D2:1").Again(8, 14), 104, .5, .5, .25, .5);
                s.Strings(Bowed.Violas, N("mp A3+D4:14 | A3+Eb4:7 A3+C#4:7 | A3+D4:7 F3+D4:7 | G3+D4:7 G3+C#4:7 | A3+D4:14 | Bb3+Eb4:7 Bb3+E4:7 | F3+D4:7 G3+D4:7 | G3+C#4:14"), .34, .1, .5, Bow.Shiver);
            }, 3, .75)),
            ("b", Loop(Beat, End, s =>
            {
                s.Strings(Bowed.Cellos, N("f " + Bars(Order, bow)).Beat(limp), .78, -.3, .3, Bow.Short); s.Strings(Bowed.Basses, N("f " + Bars(Order, low)), .66, .3, .35, Bow.Bite);
                s.Strings(Bowed.Violas, N("r:1 mf A3+D4:1 r:1 A3+D4:1 r:1 A3+D4:1 A3+D4:1").Again(16, 7).Select(n => n with { Pitch = n.Pitch + Shift(Order, n.At) }).ToList(), .4, .25, .35, Bow.Short);
                s.Drums(N("ff D2:4 f D2:3 | ff D2:4 mf D2:1 f D2:2 | ff D2:4 f D2:3 | ff D2:2 f D2:2 f D2:1 f D2:1 ff D2:1").Again(4, 28), 46, 1.5, 1.05, 0, .55); s.Drums(N("r:2 mf D2:2 mp D2:1 mp D2:1 mf D2:1").Again(16, 7), 74, .8, .5, -.4, .5);
                // Violins that scrape against each other at the end of every second bar.
                s.Strings(Bowed.Violins, N("r:10 mf D5:.5 Eb5 D5 C#5 f D5 A4 Bb4 A4").Again(8, 14).Select(n => n with { Pitch = n.Pitch + Shift(Order, n.At) }).ToList(), .42, -.4, .5, Bow.Short);
            }, 3, .75)),
            ("c", Loop(Beat, End, s =>
            {
                const string Line = "D4:7 | E4:4 F4:3 | A4:7 | A4:4 G4:3 | F4:7 | F4:4 D4:3 | D4:4 Bb3:3 | A3:4 C#4:3 | D4:7 | E4:4 F4:3 | Bb4:7 | Bb4:4 G4:3 | A4:4 F4:3 | G4:4 F4:3 | E4:7 | E4:4 C#4:3";
                s.Brass(N("mf " + Line, 0, -12), .8, .35, .5, 4); s.Strings(Bowed.Violins, N("f " + Line, 0, 12), .55, -.4, .45); s.Strings(Bowed.Violins, N("mf " + Line), .4, -.2, .45, Bow.Shiver);
                s.Choir(0, N("f D3:7=a | D3:7=a | Eb3:7=a | C#3:7=a | D3:7=o | D3:7=o | Bb2:7=o | A2:7=o | D3:14=a | Eb3:7=a | E3:7=a | D3:7=o | D3:7=o | C#3:14=o"), .5, -.1, .75); s.Choir(1, N("f A3:7=a | A3:7=a | Bb3:7=a | G3:7=a | A3:7=o | F3:7=o | G3:7=o | G3:7=o | A3:14=a | Bb3:7=a | Bb3:7=a | A3:7=o | Bb3:7=o | A3:14=o"), .44, .15, .75);
                s.Timpani(N("f D2:7 | r:4 mf D2:3 | f Bb1:7 | f A1:4 mf A1:1 A1:1 A1:1 | f D2:7 | Bb1:7 | G1:7 | f A1:4 mf A1:1 A1:1 A1:1 | f D2:14 | Bb1:7 | r:7 | f Bb1:7 | G1:7 | A1:7 | mf A1:.5 A1 A1 A1 f A1 A1 A1 A1 ff A1 A1 A1 A1 A1 A1"), .6);
            }, 2.8, .7)));
        static double Shift(string order, double at) => order.Split(' ')[(int)(at / 7) % 16] switch { "eb" => 1, "bb" => -4, "gm" => -5, "cs" => 1.0, "a7" or "ab" => -1, _ => 0 };
    }

    // High up, with nothing but wind around. The violins hold their breath and a bell half remembers the theme.
    static void Walls(Book book) => book.Layers("music_walls", -20, 3,
        ("a", Loop(.75, 48, s =>
        {
            s.Strings(Bowed.Violins, N("pp A5+Bb5:8 | p G#5+A5:8 | mp A5+D6:8 | Bb5+Eb6:8 | p A5+Bb5:8 | pp G#5+C#6:8"), .32, -.35, .6, Bow.Shiver); s.Strings(Bowed.Cellos, N("p D3+A3:16 | Bb2+F3:8 Eb3+Bb3:8 | D3+A3:8 A2+E3:8"), .5, .2, .55); s.Strings(Bowed.Basses, N("pp D2:16 | Bb1:8 Eb2:8 | D2:8 A1:8"), .42, .3, .5);
            s.Strings(Bowed.Violas, N("r:8 mp D4:1 E4:.5 F4:.5 A4:5 G4:1 | r:8 mf D4:1 E4:.5 F4:.5 C5:5 Bb4:1 | mp A4:3 G4:1 E4:4"), .46, .3, .45); s.Bells(N("r:4 p A4:4 r:12 G4:4 r:8 pp A4:2 G4:6 E4:4"), .2, 7, .5, .4, .9);
        }, 3.2, .7)),
        ("b", Loop(.75, 48, s =>
        {
            s.Strings(Bowed.Violas, N("mf D4:.25 D4 F4 D4 E4 D4 C#4 D4 D4 D4 A4 D4 G4 F4 E4 D4").Again(12, 4).Select(n => n with { Pitch = n.Pitch + new[] { 0.0, 0, 0, 0, -4, -4, 1, 1, 0, 0, -5, -5 }[(int)(n.At / 4) % 12] }).ToList(), .5, .2, .35, Bow.Short);
            s.Drums(N("f D2:1.5 mf D2:.5 mf D2:1 p D2:.5 mp D2:.5").Again(12, 4), 56, .9, .7, 0, .5); s.Strings(Bowed.Basses, N("f D2:2 mf D2:2 | f D2:2 mf A1:2").Again(6, 8), .55, .3, .4, Bow.Bite);
        }, 2.8, .6)));

    // They sleep. Nothing here has a pulse of its own. If they stir, everything has.
    static void Crypt(Book book) => book.Layers("music_crypt", -20.5, 3,
        ("a", Loop(1, 48, s =>
        {
            s.Organ(N("mp D3:24 | C#3:12 D3:12"), "b", .96, .8); s.Strings(Bowed.Violins, N("pp E5+F5+B5:12 | Eb5+F5+A5:12 | D5+Eb5+G#5:12 | E5+F5+Bb5:12"), .36, -.3, .85, Bow.Glass, .6);
            s.Choir(0, N("pp D3+Eb3:10 r:2 | C#3+D3:10 r:2 | D3+Eb3:10 r:2 | C3+Eb3:10 r:2"), .5, -.4, .95, "m", breath: .16); s.Choir(1, N("r:6 ppp A3+Bb3:9 r:3 | G#3+A3:9 r:3 | r:6 G3+Bb3:9 r:3"), .4, .4, .95, "m", breath: .2);
            s.Drums(N("p D2:.34 pp D2:5.66").Again(8, 6), 44, 1.3, .5, 0, .7); s.Cimbalom(N("r:5 pp B5:.4 F5:4.6 | r:9 E5:.3 Bb5:5.7 | r:8 G#5:.4 D5:3.6 | r:7 p F4:.5 E4:.5 D4:4"), .26, .5, .7, .2, 1.3);
            s.Put(Orchestra.Gong(41, 14, 1.6), .16, .8, .2, 18);
        }, 5, 1, 3600)),
        ("b", Loop(1, 48, s =>
        {
            s.Strings(Bowed.Cellos, N("pp D3+Eb3:3 mf D3+Eb3:1 r:1 p C#3+D3:2 f C#3+D3:1").Again(6, 8), .5, -.2, .4, Bow.Shiver); s.Strings(Bowed.Violins, N("r:2 mf F5+B5:.25 E5+Bb5:.25 r:3.5 f F5+B5:.25 E5+Bb5:.25 Eb5+A5:.25 r:1.25").Again(6, 8), .4, -.4, .45, Bow.Short);
            s.Drums(N("f D2:.33 mf D2:1.67 mf D2:.33 p D2:1.67").Again(12, 4), 47, 1, .8, 0, .5); s.Strings(Bowed.Basses, N("mf D2:1 r:3 Eb2:1 r:1 D2:1 r:1").Again(6, 8), .6, .25, .4, Bow.Bite);
        }, 3.6, .8, 3800)));

    // The office is still said. The bellows leak, one pipe has slipped out of tune, and the hymn is the oath.
    static void Chapel(Book book) => book.Layers("music_chapel", -22, 3, ("", Loop(1, 48, s =>
    {
        s.Organ([.. N("mf " + OathA), .. N("mf " + OathB, 16)], "FO", .64, .75, .1); s.Organ(N("mp D3+A3:4 | Bb2+F3:3 G2+D3:1 | Bb2+F3:2 Eb3+G3:2 | A2+E3:4 | D3+A3:4 | F2+C4:3 G2+D4:1 | F2+D4:2 G2+Bb3:2 | A2+C#4:4"), "F", .70, .8, -.1); s.Organ(N("p D3:4 | Bb2:3 G2:1 | Bb2:2 Eb3:2 | A2:4 | D3:4 | F3:3 G3:1 | F3:2 E3:2 | A2:4 | D3:12"), "B", .64, .8);
        s.Organ(N("p E5:5", 33.5, -.28), "F", .51, .7, .5); s.Organ(N("pp E5:3", 41, -.3), "F", .51, .7, .5);
        s.Choir(2, N("p A3:2=fi A3:1=dem A3:1=ser | D4:3=va D4:1=bo | C#4:4=u | r:4", 32), .5, -.25, .95); s.Choir(3, N("p D4:2=fi E4:1=dem F4:1=ser | A4:3=va G4:1=bo | E4:5=u", 32), .5, .2, .95); s.Choir(1, N("pp F3:4=m | F3:3 G3:1 | A3:5", 32), .4, 0, .95, "u");
        s.Strings(Bowed.Basses, N("ppp D2:4 | Bb1:3 G1:1 | Bb1:2 Eb2:2 | A1:4 | D2:4 | F1:3 G1:1 | F1:2 E1:2 | A1:4 | D2:16"), .34, .2, .7);
    }, 5.2, 1, 4200)));

    // Radu, one: he was a good dancer. A waltz with perfect manners, and under it, three times as slow, the oath.
    static void Courteous(Book book)
    {
        const string Chords = "d d bb g bb eb a a d d f g d e a a d eb d eb g d a a"; const double Beat = .45;
        var after = new Dictionary<string, string> { ["d"] = "F3+A3+D4", ["bb"] = "F3+Bb3+D4", ["g"] = "G3+Bb3+D4", ["eb"] = "G3+Bb3+Eb4", ["a"] = "G3+A3+C#4", ["f"] = "F3+A3+C4", ["e"] = "G3+Bb3+E4" };
        var root = new Dictionary<string, string> { ["d"] = "D2", ["bb"] = "Bb1", ["g"] = "G1", ["eb"] = "Eb2", ["a"] = "A1", ["f"] = "F2", ["e"] = "E2" };
        string turn = Bars(Chords, after.ToDictionary(p => p.Key, p => $"r:1 mf {p.Value}:1 mp {p.Value}:1")), bass = Bars(Chords, root.ToDictionary(p => p.Key, p => $"f {p.Value}:3"));
        const string Melody = "A4:2 G#4:1 | A4:2 D5:1 | F5:2 D5:1 | Bb4:1 C5:1 D5:1 | D5:2 Bb4:1 | Eb5:2 Bb4:1 | A4:1 C#5:1 E5:1 | G5:2 E5:1 | F5:2 E5:1 | D5:1 C#5:1 D5:1 | C5:2 A4:1 | Bb4:1 A4:1 G4:1 | A4:2 D5:1 | E5:1 D5:1 Bb4:1 | A4:3 | C#5:1 E5:1 G5:1 | F5:3 | Eb5:2 G5:1 | F5:2 D5:1 | Bb4:3 | G4:1 Bb4:1 D5:1 | F5:2 D5:1 | C#5:3 | A4:1 r:2";
        book.Layers("music_courteous", -17, 3.5,
            ("a", Loop(Beat, 72, s => { s.Cimbalom(N(turn), .5, .35, .3, .6, .5, .010); s.Pluck(N(bass), .85, -.2, .35); s.Cimbalom(N(bass, 0, 12).Move(loud: .8), .4, .1, .3, .6, .6); s.Strings(Bowed.Violas, N(Bars(Chords, after.ToDictionary(p => p.Key, p => $"p {p.Value}:3"))), .30, .25, .5); }, 3.4, .7)),
            ("b", Loop(Beat, 72, s => { s.Strings(Bowed.Violins, N("f " + Melody), .72, -.35, .4, glide: .1); s.Strings(Bowed.Viola, N("f " + Melody, 0, -12), .34, .15, .3, glide: .12); s.Strings(Bowed.Cellos, N(turn, 0, -12), .4, -.1, .4, Bow.Short); s.Strings(Bowed.Basses, N(bass), .55, .3, .4, Bow.Bite); s.Drums(N("mf D2:3 p D2:1 r:1 pp D2:1").Again(12, 6), 64, .8, .45, 0, .5); }, 3.4, .7)),
            ("c", Loop(Beat, 72, s =>
            {
                var oath = (List<Note>)[.. N("f " + OathA).Stretch(1.5), .. N("f " + OathB, 16).Stretch(1.5), .. N("f D4:6=u | F4:6=o | D4:6=u | E4:6=o", 48)]; s.Brass(oath.Move(pitch: -12), .62, .35, .6, 3); s.Choir(0, oath.Move(pitch: -12), .62, -.2, .7); s.Choir(1, oath.Move(), .46, .2, .7);
                s.Organ(N(Bars(Chords, after.ToDictionary(p => p.Key, p => $"mf {p.Value}:3"))), "PO", .32, .8); s.Organ(N(bass, 0, 12), "B", .70, .8); s.Timpani(N("f D2:3 | mf D2:2 mp D2:1 | f Bb1:3 | G1:3 | Bb1:3 | r:3 | f A1:3 | mf A1:1 A1:1 A1:1").Again(3, 24), .55);
            }, 3.8, .8)));
    }

    // Radu, two: it is only a house. The manners are gone. What is left has the weight of masonry.
    static void House(Book book)
    {
        const double Beat = 2.0 / 3; const string Chords = "d d bb g bb eb a a d d f g d e a a d d eb eb d d a a";
        string Saw(string r, string t, string u) => $"{r}:.5 {r} {t} {r}"; _ = Saw("", "", "");
        var grind = new Dictionary<string, string> { ["d"] = "D2:.5 D2 F2 E2", ["bb"] = "Bb1:.5 Bb1 D2 C2", ["g"] = "G1:.5 G1 Bb1 A1", ["eb"] = "Eb2:.5 Eb2 G2 F2", ["a"] = "A1:.5 A1 C#2 E2", ["f"] = "F1:.5 F1 A1 C2", ["e"] = "E2:.5 E2 G2 Bb2" };
        var hold = new Dictionary<string, string> { ["d"] = "D3+A3+D4+F4:2", ["bb"] = "Bb2+F3+D4+F4:2", ["g"] = "G2+D3+Bb3+G4:2", ["eb"] = "Eb3+Bb3+Eb4+G4:2", ["a"] = "A2+E3+C#4+G4:2", ["f"] = "F2+C4+F4+A4:2", ["e"] = "E3+Bb3+D4+G4:2" };
        var oath = (List<Note>)[.. N("ff " + OathA), .. N("ff " + OathB, 16), .. N("ff D4:3=us F4:1=que | Eb4:4=ad | A4:3=mor G4:1=o | E4:4=tem", 32)];
        book.Layers("music_house", -14, 3.5,
            ("a", Loop(Beat, 48, s =>
            {
                s.Strings(Bowed.Basses, N("ff " + Bars(Chords, grind)), .9, .3, .35, Bow.Bite); s.Strings(Bowed.Cellos, N("ff " + Bars(Chords, grind), 0, 12), .85, -.25, .35, Bow.Bite); s.Strings(Bowed.Violas, N("f " + Bars(Chords, grind), 0, 24), .4, .2, .4, Bow.Short);
                s.Drums(N("fff D2:1.5 f D2:.5 ff D2:1 mf D2:.5 f D2:.5 | fff D2:1 f D2:.5 f D2:.5 ff D2:.75 mf D2:.25 f D2:.5 f D2:.5").Again(6, 8), 44, 1.5, 1.05, 0, .45); s.Drums(N("r:1 ff D2:1 r:.5 mf D2:.5 ff D2:1").Again(12, 4), 72, .7, .6, -.4, .5); s.Timpani(N("ff D2:4 | Bb1:4 | Bb1:2 Eb2:2 | A1:2 f A1:.5 A1 A1 A1").Again(3, 16), .55);
            }, 3, .65)),
            ("b", Loop(Beat, 48, s => { s.Choir(0, oath.Move(pitch: -12), .75, -.35, .55, singers: 12); s.Choir(1, oath.Move(), .7, .3, .55, singers: 12); s.Choir(3, oath.Move(pitch: 12), .42, .1, .7); s.Choir(2, N("f A3:4=a | D4:3=a D4:1=o | D4:2=u Bb3:2=a | C#4:4=o | A3:4=a | F4:3=a D4:1=o | D4:2=u D4:2=a | C#4:4=o | A3:4=a | Bb3:4=a | D4:4=o | C#4:4=o"), .5, -.1, .65); s.Brass(oath.Move(pitch: -12), .95, .35, .45, 4, 1.2); }, 4, .8)),
            ("c", Loop(Beat, 48, s =>
            {
                s.Organ(N("f " + Bars(Chords, hold)), "PORM", .48, .75); s.Organ(N("f " + Bars(Chords, hold.ToDictionary(p => p.Key, p => p.Value.Split('+')[0] + ":2"))), "BR", .70, .75);
                s.Strings(Bowed.Violins, N("f D5:.25 E5 F5 E5 D5 E5 F5 A5 G#5 A5 F5 E5 D5 C#5 D5 A4").Again(12, 4).Select(n => n with { Pitch = n.Pitch + new[] { 0.0, -4, -4, -1, 0, 3, 0, -1, 0, 1, 0, -1 }[(int)(n.At / 4) % 12] }).ToList(), .5, -.35, .4, Bow.Short);
                foreach (int bar in new[] { 1, 3, 5, 7, 9, 11 }) s.Put(Steel.Clash(new(bar), 1, false), .28, .7, .4, (bar * 4 + 3) * Beat); s.Put(Orchestra.Gong(46, 7, .25), .3, .7, -.2);
            }, 4, .75)));
    }

    // Radu, three: the morning. The same oath in the major. He burns, and it is beautiful, and both are true.
    static void Burning(Book book)
    {
        const double Beat = 2.0 / 3; const string Chords = "d d bb gm d g a a d d f gm d e a a b b g g bb gm a a";
        var wave = new Dictionary<string, string> { ["d"] = "D4:.25 A4 D5 F#5 E5 D5 A4 F#4", ["bb"] = "Bb3:.25 F4 Bb4 D5 C5 Bb4 F4 D4", ["gm"] = "G3:.25 D4 G4 Bb4 A4 G4 D4 Bb3", ["g"] = "G3:.25 D4 G4 B4 A4 G4 D4 B3", ["a"] = "A3:.25 E4 A4 C#5 B4 A4 E4 C#4", ["f"] = "F3:.25 C4 F4 A4 G4 F4 C4 A3", ["e"] = "E3:.25 B3 E4 G4 F#4 E4 B3 G3", ["b"] = "B3:.25 F#4 B4 D5 C#5 B4 F#4 D4" };
        var root = new Dictionary<string, string> { ["d"] = "D2:2", ["bb"] = "Bb1:2", ["gm"] = "G1:2", ["g"] = "G1:2", ["a"] = "A1:2", ["f"] = "F1:2", ["e"] = "E2:2", ["b"] = "B1:2" };
        var oath = (List<Note>)[.. N("ff D4:2=fi E4:1=dem F#4:1=ser | A4:3=va G4:1=bo | F#4:1.5=us E4:.5=que D4:1=ad B3:1=a | A3:2=mor E4:2=tem"), .. N("ff D4:2=fi E4:1=dem F#4:1=ser | C5:3=va Bb4:1=bo | A4:1.5=us G4:.5=que F#4:1=ad G4:1=a | E4:4=tem", 16), .. N("fff D5:3=us C#5:1=que | B4:4=ad | D5:2=mor Bb4:2=o | A4:4=tem", 32)];
        book.Layers("music_burning", -15, 3.5,
            ("a", Loop(Beat, 48, s =>
            {
                s.Strings(Bowed.Violins, N("mf " + Bars(Chords, wave), 0, 12), .42, -.4, .45, Bow.Short); s.Strings(Bowed.Violas, N("f " + Bars(Chords, wave)), .5, .3, .4, Bow.Short); s.Cimbalom(N("mf " + Bars(Chords, wave)), .34, .4, .4, .6, .7); s.Strings(Bowed.Cellos, N("f " + Bars(Chords, root), 0, 12), .6, -.1, .45); s.Strings(Bowed.Basses, N("f " + Bars(Chords, root)), .6, .3, .45);
                s.Timpani(N("ff D2:4 | Bb1:2 G1:2 | D2:4 | mf A1:.5 A1 A1 A1 f A1 A1 A1 A1 | ff D2:4 | F2:2 G1:2 | D2:4 | mf A1:.5 A1 A1 A1 f A1 A1 A1 A1 | ff B1:4 | G1:4 | Bb1:2 G1:2 | mf A1:.25 A1 A1 A1 A1 A1 A1 A1 f A1 A1 A1 A1 ff A1 A1 A1 A1"), .6); s.Drums(N("ff D2:2 f D2:1.5 mf D2:.5").Again(12, 4), 46, 1.5, .7, 0, .5);
            }, 3.6, .75)),
            ("b", Loop(Beat, 48, s => { s.Choir(3, oath.Move(pitch: 12).Select(n => n.Pitch > 82 ? n with { Pitch = n.Pitch - 12 } : n).ToList(), .55, .15, .65, singers: 11); s.Choir(1, oath.Move(), .6, .3, .6); s.Choir(0, oath.Move(pitch: -12), .6, -.3, .6); s.Brass(oath.Move(pitch: -12, loud: .9), .75, .35, .5, 4); s.Strings(Bowed.Violins, oath.Move(pitch: 12), .5, -.3, .45); s.Organ(N("f D3+A3+D4+F#4:4 | Bb2+F3+D4:2 G2+D3+Bb3:2 | D3+A3+F#4:2 G2+D3+B3:2 | A2+E3+C#4:4 | D3+A3+F#4:4 | F2+C4+A4:2 G2+D4+Bb4:2 | D3+A3+F#4:2 E3+B3+G4:2 | A2+E3+C#4:4 | B2+F#3+D4+B4:4 | G2+D3+B3+G4:4 | Bb2+F3+D4:2 G2+D3+Bb3:2 | A2+E3+A3+C#4:4"), "POSB", .42, .8); }, 4.4, .85)));
    }

    // After. One voice, and this time it knows the last word.
    static void Dawn(Book book) => book.Layers("music_dawn", -20, 3, ("", Loop(1, 64, s =>
    {
        s.Choir(3, [.. N("mp " + DawnA, 8), .. N("mf " + DawnB, 24)], .85, 0, .6, singers: 1, breath: .09); s.Strings(Bowed.Cello, N("mp D3:4=a | F#3:2 A3:2 | B3:3 A3:1 | F#3:4 | E3:2 F#3:1 G3:1 | A3:4 | mp D4:3 C#4:1 | B3:2 A3:2 | F#3:4 | r:4", 40), .55, -.2, .35, glide: .12);
        s.Strings(Bowed.Violins, N("r:4 ppp A4+D5:4 | pp A4+D5:4 | A4+D5:3 B4+D5:1 | A4+D5:2 G4+B4:2 | A4+C#5:4 | p A4+D5:4 | B4+F#5:4 | A4+D5:2 G4+C#5:2 | F#4+D5:8 | pp F#4+D5:4 | G4+D5:4 | F#4+A4:4 | G4+C#5:4 | A4+D5:4 | A4+D5:4"), .36, -.4, .6);
        s.Strings(Bowed.Violas, N("ppp D3+A3:8 | pp F#3+A3:4 | F#3+D4:3 G3+D4:1 | F#3+A3:2 G3+B3:2 | E3+A3:4 | p F#3+A3:4 | F#3+B3:4 | F#3+A3:2 E3+G3:2 | F#3+A3:8 | F#3+A3:4 | G3+B3:4 | D3+F#3:4 | E3+A3:4 | F#3+A3:4 | F#3+A3:4"), .4, .3, .55);
        s.Strings(Bowed.Cellos, N("pp D3:8 | D3:4 | D3:3 G2:1 | D3:2 G2:2 | A2:4 | p D3:4 | B2:3 G2:1 | A2:4 | D3:8 | pp D2:4 | G2:4 | B2:4 | A2:4 | D3:8"), .45, .1, .5); s.Strings(Bowed.Basses, N("ppp D2:8 | pp D2:4 | D2:3 G1:1 | D2:2 G1:2 | A1:4 | D2:4 | B1:3 G1:1 | A1:4 | D2:8 | D2:4 | G1:4 | B1:4 | A1:4 | D2:8"), .4, .3, .55);
        s.Cimbalom(N("pp D4:.5 A4 F#5 D5 A4 F#4 D4 r | D4:.5 A4 F#5 D5 A4 F#4 r r | D4:.5 F#4 A4 D5 r:2 | r:4 | E4:.5 A4 C#5 E5 r:2", 40), .24, .45, .55, .2, 1.2); s.Organ(N("p D3+A3+F#4:8", 56), "F", .32, .9); s.Bells(N("r:40 pp D4:24"), .22, 12, .3, .3, .95);
    }, 4.8, .95, 5400)));

    // The cutscenes, one second to the beat, with every stroke on its cut.
    static void Scenes(Book book)
    {
        // Three blows of a chisel, the oath in the dark, and the road. The knight tells all of it, so the music leaves the middle free. The castle
        // is first seen after 22 seconds. He looks up at it, and then the road is the player's.
        const double road = 22.17, look = 34.5, behind = 40.33;
        book.Layers("scene_opening", -18, 3, ("", Once(1, 48, s =>
        {
            s.Strings(Bowed.Basses, N("r:2 ppp D2:5.2 | pp D2:4.6 | Bb1:5 | G1:3 A1:2.3 | mf D2:9 | p G1:3.4 | Bb1:5.8 | A1:7"), .5, .2, .5); s.Strings(Bowed.Cello, N("mp D3:1.6 E3:.8 F3:.8 | A3:2.4 G3:.8 | mp F3:1.2 E3:.4 D3:.9 Bb2:.8 | A2:1.2", 11.8), .75, -.1, .25, glide: .12);
            s.Choir(0, N("ppp D3:2.6 F3:2.5", 2.2), .4, -.3, .95, "m"); s.Strings(Bowed.Cellos, N("ppp D3+A3:2.2 pp F3+A3:2.2", 7.4), .45, -.2, .6);
            s.Choir(0, N("p D3:1.1 D3:1.1 | Bb2:2", road - 3.3), .5, -.3, .9, "m"); s.Put(Orchestra.Gong(48, 9, 1.2).Backwards(2.6), .22, .6, 0, road - 2.65);
            s.Organ(N("f D2+D3+A3:5.5", road), "bBP", .64, .85); s.Choir(0, N("ff D3:5 | mp D3:3.5 | p Bb2:3.2", road), .8, -.3, .75, "a"); s.Choir(1, N("ff A3:2.5 Bb3:2.5 | mp A3:3.5 | p G3:3.2", road), .7, .3, .75, "a"); s.Choir(2, N("f D4:2.5 Eb4:2.5 | mp D4:3.5", road), .5, 0, .8, "a"); s.Put(Orchestra.Gong(44, 12, .15), .6, .6, 0, road); s.Bells(N("f D3:8", road), .4, 12, .6, .2, .9); s.Timpani(N("ff D2:3", road), .7); s.Brass(N("f D2+A2:3.5 mp D2+A2:2", road), .5, .3, .6);
            s.Strings(Bowed.Violins, N("mf D5+A5:2.5 D5+Bb5:2.5 | p D5+A5:4 | pp D5+G5:3.2 | r:.3 ppp A5+E6:5.6", road), .4, -.4, .6, Bow.Shiver);
            s.Cimbalom([.. N("p A4:.5 F4 E4 D4:2.5", look + .2), .. N("pp D4:.5 E4 F4 A4:3", behind)], .45, .4, .5, .35, 1.2); s.Strings(Bowed.Cellos, N("p D3+A3:5.8 | pp D3+A3:3 mp D3+F3:4", look), .5, -.2, .5); s.Pluck(N("mp D2:1 r:1 D2:1 mf A1:1 mf D2:1 r:1 mf D2:1", behind), .6);
        }, 5)));
        // The figure on the throne of rock. He speaks at one second, so the blow comes first and then makes room.
        book.Layers("scene_castle", -15, 3, ("", Once(1, 10, s =>
        {
            s.Put(Orchestra.Gong(42, 10, .1), .7, .6, 0); s.Organ(N("ff D2+D3+A3+D4:.9 pp D2+D3:6"), "bBPO", .64, .85); s.Choir(0, N("ff D3:.9 ppp D3:6"), .9, -.3, .75); s.Choir(1, N("ff A3:.9 ppp Bb3:3 A3:3"), .8, .3, .75); s.Choir(3, N("f D5:.9 r:2.6 ppp A4:4"), .45, 0, .85); s.Bells(N("ff D3:8"), .5, 12, .7, -.2, .9); s.Timpani(N("fff D2:3"), .9);
            s.Brass(N("ff D2+A2+D3:.8"), .8, .3, .6); s.Strings(Bowed.Basses, N("ff D2:.9 pp D2:6"), .7, .2, .5); s.Strings(Bowed.Violins, N("ff D5+Eb5:.8 ppp D6+Eb6:6"), .35, -.4, .6, Bow.Shiver);
        }, 5.5, 1)));
        // Ilie asks for the word. He knows the answer. The swords are drawn at 10.2 seconds.
        book.Layers("scene_ilie", -20, 3, ("", Once(1, 17, s =>
        {
            s.Strings(Bowed.Violas, N("ppp A3+D4:3.3 | pp A3+Eb4:2.9 | A3+D4:4 | p Bb3+D4:4.8"), .5, .3, .6); s.Strings(Bowed.Cello, N("r:3.4 p D3:.9 E3:.5 F3:.5 A3:2.2 r:2 mp G3:1 F3:.5 E3:2.6"), .7, -.1, .3, glide: .12); s.Strings(Bowed.Basses, N("ppp D2:6.2 | Bb1:4 | p A1:4.9"), .5, .2, .5); s.Bells(N("pp A3:8 | r:1.3 p A3:4"), .3, 9, .4, .3, .95);
            s.Drums(N("r:10.25 f D2:1.7 mf D2:1.1 mp D2:.5 mf D2:.5 f D2:.4 f D2:.3 ff D2:.2"), 52, 1.2, .8); s.Strings(Bowed.Violins, N("r:10.3 pp D5+Eb5:2.2 mp D5+Eb5:1.5 f C#5+E5:1"), .4, -.4, .5, Bow.Shiver);
        })));
        // The doors of the hall swing open at one second and a half.
        book.Layers("scene_doors", -17, 3, ("", Once(1, 8.5, s =>
        {
            s.Put(Orchestra.Gong(46, 8, .8).Backwards(1.5), .3, .6, 0); s.Organ(N("f D2+A2+D3+F3:1.6 Eb2+Bb2+Eb3+G3:1.6 | ff D2+A2+D3+F#3:2.3", 1.5), "BPOQSM", .51, .85); s.Choir(0, N("f D3:1.6=a Eb3:1.6=a D3:2.4=a", 1.5), .7, -.3, .8); s.Choir(1, N("f A3:1.6=a Bb3:1.6=a A3:2.4=a", 1.5), .65, .3, .8); s.Choir(3, N("f F4:1.6=a G4:1.6=a F#4:2.4=a", 1.5), .5, 0, .8); s.Timpani(N("f D2:1.6 Eb2:1.6 D2:2", 1.5), .6); s.Strings(Bowed.Basses, N("pp A1:1.5 f D2:1.6 Eb2:1.6 D2:2.4"), .6, .2, .5);
        }, 5.5, 1)));
        // He sits. At seven seconds his shadow already stands. At fourteen, so does he. The knight answers at eighteen, and at twenty the wings open.
        book.Layers("scene_throne", -18, 3, ("", Once(1, 27.5, s =>
        {
            s.Organ(N("mp D3:5.5 | Bb2:3.8 | mf A2:3.3 | f D3:5.4 | p D3:2.6 | f G2:2.4 A2:2.6"), "bB", .96, .85); s.Strings(Bowed.Cellos, N("pp D3+F3:5.5 | p D3+F3:3.8 | mp C#3+E3:3.3 | mf D3+A3:5.4 | p D3+F3:2.6 | f D3+G3:2.4 E3+C#4:2.6"), .5, -.2, .55); s.Strings(Bowed.Violins, N("r:5.5 ppp F5+E6:1.6 mf F5+B5:2.2 | p E5+Bb5:3.3 | mf A5+D6:5.4 | r:2.6 | f Bb5+D6:2.4 A5+C#6:2.8"), .36, -.4, .6, Bow.Shiver);
            s.Cimbalom([.. N("p A4:.6 G#4:.3 A4:.9 D5:1.6 | F5:.6 E5:.3 D5:1", 1.2), .. N("mp D3:.3 A3 F4 D5:3", 9.4)], .4, .4, .5, .4, 1.1); s.Put(Orchestra.Gong(40, 9, .9), .4, .7, 0, 7.17); s.Choir(0, N("p D3:2.1 | mp C#3:3.3 | f D3:5.3=fi | r:2.7 | f G2:2.4=ser A2:2.8=bo", 7.2), .75, -.3, .8, "o"); s.Choir(1, N("p F3:2.1 | mp E3:3.3 | f A3:5.3=fi | r:2.7 | f Bb3:2.4=ser G3:2.8=bo", 7.2), .65, .3, .8, "o"); s.Timpani(N("mf D2:4 | r:2.25 f Bb1:.5 A1:3.8 | mf A1:.25 A1 A1 A1 f A1 A1 A1 ff A1", 14.33), .7); s.Brass(N("f D3:1.2 E3:.8 F3:.8 A3:1.6 | r:1.85 ff G3:2.4 E3:2.4", 14.33), .7, .35, .55);
        }, 5, 1)));
        // The roof is gone. Dust, and then gold: at 3.8 seconds the light reaches him.
        book.Layers("scene_dawn", -16, 3, ("", Once(1, 13, s =>
        {
            s.Put(Orchestra.Gong(38, 11, .1), .6, .6, 0); s.Drums(N("fff D2:2"), 40, 2.4, 1, 0, .5); s.Strings(Bowed.Violins, N("ppp D5+A5:1.8 pp D5+A5:2 mf D5+A5:2.5 f F#5+D6:3"), .55, -.4, .55); s.Strings(Bowed.Violas, N("r:3.8 mp F#4+A4:2.5 mf A4+D5:3"), .5, .3, .5); s.Strings(Bowed.Cellos, N("pp D3:3.8 mf D3+A3:2.5 f G2+D3:1.5 A2+E3:1.5"), .5, 0, .5); s.Choir(3, N("r:3.8 p A4:1.2=a B4:.6=a C#5:.7=a mf D5:3.2=a"), .6, .1, .75); s.Choir(2, N("r:3.8 p F#4:2.5=a mf G4:1.5=a A4:1.7=a"), .5, -.1, .8); s.Cimbalom(N("p D4:.2 F#4 A4 D5 F#5 A5 D6:2", 3.8), .4, .4, .5, .4); s.Organ(N("pp D3+A3+F#4:2.5 mp G2+D4+B4:1.5 A2+E4+C#5:1.8", 3.8), "FO", .51, .9);
        }, 5.5, 1, 6000)));
        // The blow falls at 5.3 seconds. Then nothing. Then the last words, on the card at 12.7, and they come to rest.
        book.Layers("scene_mercy", -19, 3, ("", Once(1, 26, s =>
        {
            s.Strings(Bowed.Cello, N("p D3:1 E3:.6 F#3:.6 A3:2.2"), .6, -.1, .4, glide: .12); s.Strings(Bowed.Violas, N("ppp D3+A3:4.7"), .5, .3, .6); s.Bells(N("p D3:10", 6.4), .4, 13, .3, 0, .95);
            s.Choir(3, N("mp F#4:1.4=us E4:.6=que D4:1=ad B3:1=a | mf A3:2=mor D4:5=tem", 12.67), .9, .05, .7); s.Choir(2, N("mp D4:2=us B3:2=a | A3:1=mor G3:1=o A3:5=tem", 12.67), .65, -.25, .8); s.Choir(1, N("mp A3:2=us G3:2=a | F#3:1=mor E3:1=o F#3:5=tem", 12.67), .6, .25, .8); s.Choir(0, N("mp D3:2=us G2:2=a | A2:2=mor D3:5=tem", 12.67), .7, 0, .8);
            s.Strings(Bowed.Violins, N("ppp A4+D5:4 | pp D5+F#5:2 mp F#5+A5:6", 14.6), .45, -.4, .6); s.Strings(Bowed.Cellos, N("pp D3:2 G2:2 | mp A2:2 D3+A3:6", 12.67), .5, .1, .5); s.Strings(Bowed.Basses, N("pp D2:2 G1:2 | mp A1:2 D2:6", 12.67), .5, .3, .5); s.Organ(N("p D3+A3+D4+F#4:6", 18.67), "FB", .45, .9); s.Cimbalom(N("p D4:.4 A4 D5 F#5 A5:4", 18.9), .3, .4, .5, .25, 1.2);
        }, 5.6, 1, 5400)));
        // They watch it rise. It takes him at 11.7 seconds, and the choir sings the oath in the past tense.
        book.Layers("scene_sun", -19, 3, ("", Once(1, 28, s =>
        {
            s.Strings(Bowed.Violins, N("ppp A4+D5:5 pp A4+F#5:4 p B4+G5:2.7 | r:2 pp A4+D5:4 mp F#5+A5:7"), .45, -.4, .6); s.Strings(Bowed.Violas, N("ppp F#3+A3:5 pp F#3+D4:4 p G3+D4:2.7 | r:3 pp F#3+A3:4 mp F#3+D4:6"), .45, .3, .55); s.Strings(Bowed.Cello, N("r:1 p A3:2 F#3:1 G3:1 A3:2 D4:3 B3:1.7"), .55, -.1, .35, glide: .12); s.Strings(Bowed.Basses, N("ppp D2:9 G1:2.7 | r:3.3 pp D2:4 mp D2:7"), .5, .2, .5); s.Bells(N("pp D3:12", 11.7), .4, 13, .3, 0, .95);
            s.Choir(3, N("mp D4:1.6=fi E4:.9=dem F#4:.9=ser | mf A4:2.6=va D4:5=vi", 15), .9, .05, .7); s.Choir(2, N("mp A3:3.4=fi | G3:1.3=va A3:1.3=a A3:5=vi", 15), .6, -.25, .8); s.Choir(1, N("mp F#3:3.4=fi | E3:2.6=va F#3:5=vi", 15), .55, .25, .8); s.Choir(0, N("mp D3:3.4=fi | A2:2.6=va D3:5=vi", 15), .7, 0, .8); s.Organ(N("p D3+A3+D4+F#4:6", 21), "FB", .45, .9); s.Cimbalom(N("p D4:.4 A4 D5 F#5 A5:4", 21.2), .3, .4, .5, .25, 1.2);
        }, 5.6, 1, 5400)));
    }

    // Short strokes on what happens in play.
    static void Strokes(Book book)
    {
        // A brother falls. His oath is over.
        book.Layers("stroke_victory", -17, 3, ("", Once(1, 7, s => { s.Bells(N("mf D3:7"), .5, 11, .5, 0, .9); s.Strings(Bowed.Cellos, N("f D3+A3:1.2 mp C3+G3:1.2 p Bb2+F3:3"), .6, -.2, .5); s.Strings(Bowed.Violins, N("mf F4+D5:1.2 mp E4+C5:1.2 p D4+A4:3"), .5, -.3, .55); s.Choir(0, N("mf D3:1.2=a C3:1.2=a Bb2:3=m"), .6, 0, .85); s.Timpani(N("f D2:3"), .7); s.Strings(Bowed.Basses, N("f D2:1.2 mp C2:1.2 p Bb1:3"), .6, .2, .5); }, 5)));
        // The oath holds. You do not get to die either.
        book.Layers("stroke_died", -16, 3, ("", Once(1, 8, s => { s.Choir(0, N("f D3:1=us C3:.6=que Bb2:1=ad | f A2:4=mo"), .9, -.2, .75, singers: 12); s.Choir(1, N("f D3:1=us C3:.6=que Bb2:1=ad | f A2:4=mo", 0, 0), .5, .3, .8); s.Bells(N("f A2:8"), .6, 13, .5, 0, .9); s.Put(Orchestra.Gong(40, 8, .4), .4, .7, 0); s.Strings(Bowed.Basses, N("f D2:1.6 Bb1:1 A1:4"), .7, .2, .5); s.Drums(N("ff D2:3"), 42, 2, .9); }, 5.5, 1)));
        // A fire, a place to rest, and for a moment the oath sounds like a promise.
        book.Layers("stroke_rest", -20, 3, ("", Once(1, 7, s => { s.Cimbalom(N("mp D4:.25 A4 D5 E5 F5 A5:4"), .5, .3, .5, .3, 1.2); s.Strings(Bowed.Violas, N("pp F3+A3:2.5 p F3+C4:3"), .5, .2, .6); s.Strings(Bowed.Cellos, N("pp D3:2.5 p Bb2:3"), .5, -.2, .5); s.Choir(2, N("r:.4 pp A3:2.1 C4:3"), .5, 0, .9, "u"); }, 4.5, .9)));
        // Something written. Two notes on a cimbalom, wrapped in cotton.
        book.Layers("stroke_page", -23, 3, ("", Once(1, 4.5, s => { s.Cimbalom(N("p E5:.4 A4:.4 F4:3"), .5, .3, .6, .1, 1.2); s.Strings(Bowed.Violins, N("ppp A5+E6:2.5"), .3, -.3, .8, Bow.Glass); }, 4, .9)));
        // Something wakes, or steps out. A short breath of strings.
        book.Layers("stroke_alarm", -16, 3, ("", Once(1, 4, s => { s.Strings(Bowed.Violins, N("pp Eb5+A5:.25 f Eb5+A5+D6:.7 mp Eb5+A5:.8"), .6, -.3, .4, Bow.Shiver); s.Strings(Bowed.Cellos, N("r:.2 ff D3+Eb3:.4"), .8, -.1, .4, Bow.Bite); s.Drums(N("r:.2 ff D2:1.5"), 50, 1.4, .9); s.Cimbalom(N("r:.2 f D3+Eb4+A4:2"), .5, .3, .4, .9); }, 3.4, .7)));
        // The next pillar, the next phase. Low brass, a gong and the whole choir on one breath.
        book.Layers("stroke_turn", -13, 3, ("", Once(1, 7, s => { s.Put(Orchestra.Gong(42, 7, .12), .7, .6, 0); s.Brass(N("fff D2+A2+D3+Eb3:1.6 mf D2+A2:1.2"), .9, .2, .5, 4, 1.3); s.Choir(0, N("fff D3:2=a"), .9, -.3, .7); s.Choir(1, N("fff Bb3:2=a"), .8, .3, .7); s.Timpani(N("fff D2:3"), .9); s.Drums(N("fff D2:3"), 40, 2.2, 1); s.Organ(N("f D2+Eb3+A3:1.8"), "BR", .64, .8); }, 5, .9)));
    }
}
