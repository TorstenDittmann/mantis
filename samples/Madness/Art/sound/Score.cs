using static System.Math;
using static Orchestra;

/// <summary>
/// The music. It is thin and wide, and it stops when something matters. Everything grows out of four notes: the tune of the expedition begins with them,
/// as Gedney whistles them, and nobody notices. The city has five equal steps to the octave, so its pipes rub against the strings of men. Only in
/// chapter 11, when one is an Old One, do the strings play in that tuning too, and then it was never wrong.
/// Each piece is a set of layers of the same length: 0 always plays, 1 comes with the press of <c>World.Score</c>, and 2 only at its height.
/// </summary>
static class Score
{
    private const double D = 62;
    /// <summary>The nearest step of the scale of five.</summary>
    private static double Five(double n) => D + Round((n - D) / 2.4) * 2.4;
    private static double Swell(double u) => .55 + .45 * Sin(PI * u);

    private static Stereo In(Sheet s, Hall hall, double wet, double dry = 1) { var x = s.Sound; int n = x.L.Length; var y = hall.Of(x, 6); var z = new Stereo(s.Seconds); for (int i = 0; i < y.L.Length; i++) { z.L[i % n] += wet * y.L[i]; z.R[i % n] += wet * y.R[i]; } return z.Add(x, 0, dry); }
    private static readonly Hall Wide = new(3.4, 1.5, 4200, 1.2, .035), Stone = new(6.5, 2.3, 2300, 1.35, .07, 9), Ice = new(4.8, 2, 6500, 1.05, .05, 11);
    private static Func<Dice, Stereo> Of(double beat, double beats, Hall hall, double wet, Action<Sheet> write, double dry = 1) => d => { var s = new Sheet(beat, beats, d); write(s); return In(s, hall, wet, dry); };

    /// <summary>The whole of it breathes: so many seconds from one breath to the next, and how much is left between them. Without it a slow piece in a large hall is a wall.</summary>
    private static Func<Dice, Stereo> Breathe(double seconds, double least, Func<Dice, Stereo> play) => d => play(d).Each(x => x.Shape(t => least + (1 - least) * Pow(Sin(PI * Pow((t / seconds) % 1, .8)), 1.4)));

    private const string Out = "D4:.5 A4:.5 G4:1.6 D4:1.4 E4:1 F4:1 G4:2 A4:.5 D5:.5 C5:1.6 A4:1.4 G4:3 -:1 F4:.5 C5:.5 A4:1.6 F4:1.4 G4:1 A4:1 B4:2 A4:1 G4:1 E4:1 C4:1 D4:3.4 -:.6";
    private const string Over = "D5:1.5 C5:.5 A4:2 B4:1 G4:1 A4:2 F4:1.5 G4:.5 A4:1 C5:1 G4:3 -:1 D4:.5 A4:.5 G4:1.6 D4:1.4 F4:1 E4:1 C4:2 D4:.5 A3:.5 C4:1 E4:2 D4:3.4 -:.6";
    private static readonly (string Low, string High)[] Way = [("D2 D3", "A3 F4"), ("C2 C3", "G3 E4"), ("A2 A2", "A3 E4"), ("G2 D3", "B3 D4"), ("F2 F3", "A3 C4"), ("G2 D3", "B3 G4"), ("A2 E3", "C4 E4"), ("D2 A2", "A3 D4"), ("D2 F3", "A3 F4"), ("G2 D3", "B3 G4"), ("F2 C3", "A3 F4"), ("C2 G2", "G3 E4"), ("D2 D3", "A3 F4"), ("F2 C3", "G3 E4"), ("A2 E3", "A3 C4"), ("D2 A2", "A3 D4")];

    public static void Make(Book book)
    {
        void Piece(string name, double loud, params Func<Dice, Stereo>[] layers) => book.Layers("music_" + name, loud, 3, [.. layers.Select((l, i) => ($"{i}", l))]);

        // Twenty men go south. A tune that one could sing on deck, over open fifths.
        Piece("departure", -25, Of(.92, 64, Wide, .35, s =>
            { for (int i = 0; i < 16; i++) { s.Chord(Cellos, i * 4, Way[i].Low, 4.3, .34, .9, 1.3).Chord(Bass, i * 4, Way[i].Low.Split(' ')[0], 4.2, .3, .8, 1.2); if (i % 2 == 0) s.Chord(Violas, i * 4, Way[i].High.Split(' ')[0], 8.2, .22, 2, 2); } }),
            Of(.92, 64, Wide, .4, s => { s.Tune(Clarinet, 0, Out, .5).Tune(Horn, 32, Over, .42, 0, over: .12); for (int i = 0; i < 16; i++) s.Chord(Violas, i * 4, Way[i].High, 4.2, .26, 1.1, 1.4); }),
            Of(.92, 64, Wide, .45, s => { s.Tune(Violins, 0, Out, .5, 0, over: .2, release: .8).Tune(Violins, 32, Over, .62, 0, over: .2, release: .8).Tune(Cellos, 32, Over, .55, -12, over: .2, release: .8); for (int i = 8; i < 16; i++) s.Put(Hit("VSCO 1 Percussion/drums/bass/bdrum_mp_1", 1, -20), i * 4, .7); }));

        // The same tune when most of them are dead. It cannot get past its first notes.
        Piece("grief", -27, Of(1.5, 40, Wide, .6, s =>
            { s.Chord(Cellos, 0, "D2 A2", 12, .2, 4, 5).Chord(Bass, 11, "C2", 9, .2, 4, 4).Chord(Cellos, 20, "F2 C3", 9, .2, 4, 4).Chord(Bass, 30, "D2", 9.5, .22, 4, 5); foreach (var (at, n) in new[] { (1.0, "D4"), (1.5, "A4"), (13, "D4"), (13.5, "A4"), (14, "G4"), (26, "D4"), (26.5, "A4"), (34, "D3") }) s.Note(Piano, at, Sheet.Name(n), 3, .22, 0, 2.5); }),
            Of(1.5, 40, Wide, .7, s => { s.Tune(Fiddle, 4, "D4:.6 A4:.6 G4:3.4 -:1.4 E4:1 F4:1 E4:3", .36, 0, over: .15, release: 1).Tune(Fiddle, 22, "D4:.6 A4:.6 G4:2.4 F4:2 E4:1.4 C4:1.6 A3:4", .4, 0, over: .15, release: 1.4).Chord(Violas, 4, "F3 A3", 10, .16, 3, 4).Chord(Violas, 22, "E3 G3", 12, .18, 3, 4); }));

        // Something too large to be looked at. Fifths that open, and a very slow breath.
        Piece("awe", -25, Breathe(15, .22, Of(1.25, 48, Ice, .7, s =>
            { foreach (var (at, c) in new[] { (0.0, "D2 A2 D3"), (12, "C2 G2 D3"), (24, "A#1 F2 D3"), (36, "G1 D2 D3") }) s.Chord(Cellos, at, c.Replace("A#1", "A#2").Replace("G1", "G2"), 13, .32, 4.5, 5).Chord(Bass, at, c.Split(' ')[0], 13, .34, 4.5, 5); s.Put(Hit("VSCO 1 Percussion/varMetal/Gong/gong_hit_pp", .5, -30), 0, .8).Put(Hit("VSCO 1 Percussion/varMetal/Gong/gong_hit_p_2", .6, -32), 24, .8); })),
            Breathe(15, .22, Of(1.25, 48, Ice, .8, s => { s.Tune(Horn, 2, "D4:1.5 A4:4.5 -:6 D4:1.5 G4:4.5 -:6 D4:1.5 A#4:4.5 -:6 D4:1.5 A4:1.5 G4:3 D4:4", .34, 0, over: .3, release: 1.6, attack: .3); foreach (var (at, c) in new[] { (0.0, "A4 D5"), (12, "G4 D5"), (24, "F4 D5"), (36, "G4 B4") }) s.Chord(Violins, at, c, 13, .2, 5, 5); })),
            Breathe(15, .22, Of(1.25, 48, Ice, .8, s => { foreach (var (at, c) in new[] { (4.0, "D6 A6"), (16, "D6 G6"), (28, "D6 F6"), (40, "B5 D6") }) s.Chord(Fiddle, at, c, 8, .16, 3, 5); s.Chord(Trombone, 8, "D3 A3", 5, .34, 2, 3).Chord(Trombone, 32, "A#2 F3", 5, .36, 2, 3).Chord(Tuba, 32, "A#1", 5, .3, 2, 3); })));

        // To hold a thing in the hand that no man has held. Flute and harp, with one note that belongs to the other scale.
        Piece("wonder", -27, Of(1.1, 48, Ice, .6, s => { for (int i = 0; i < 6; i++) { double at = i * 8; string[] n = i % 3 == 0 ? ["D3", "A3", "E4", "F#4"] : i % 3 == 1 ? ["C3", "G3", "D4", "E4"] : ["B2", "F#3", "D4", "A4"]; for (int k = 0; k < 4; k++) s.Note(Harp, at + k * .75, Sheet.Name(n[k]), 4, .4, 0, 2); s.Chord(Violas, at, n[1] + " " + n[2], 8.3, .16, 2.5, 3); } }),
            Of(1.1, 48, Ice, .7, s => s.Tune(Flute, 3, "A4:1 D5:1 F#5:3 -:3 E5:1 G5:1 D5:4 -:2 A4:1 D5:1 E5:3 -:5 F#5:1 E5:1 B4:4 -:4 A4:4", .36, 0, over: .1, release: .8).Note(Flute, 38, D + 21.6, 4, .22, .6, 2)));

        // The city. Its pipes keep to their five steps; the strings of men hold a fifth that does not fit them, and the air between them beats.
        var tones = new[] { Pipes.Jar, Pipes.Bamboo, Pipes.Jar2, Pipes.Bamboo2 };
        Sheet Pipe(Sheet s, double at, double step, double length, double gain, double pan, double attack = 1.6)
        {
            double note = D + 2.4 * step, seconds = length * s.Beat + 2; var tone = note < 60 ? s.Dice.Unit() < .5 ? Pipes.Jar : Pipes.Jar2 : s.Dice.Unit() < .5 ? Pipes.Bamboo : Pipes.Bamboo2; double off = s.Dice.Between(-.05, .05);
            var x = Pipes.Play(tone.Read().High(90), tone.Note, seconds, t => note + off + .05 * Sin(Tau * 4.3 * t) - .5 * Exp(-t * 3), s.Dice.Unit()).Even(-22, .4).Low(note < 60 ? 900 : 2600); double end = seconds; x.Shape(t => Dsp.Ease(t / attack) * Dsp.Ease((end - t) / 2)); return s.Put(new Stereo(s.Seconds > seconds ? seconds : s.Seconds).Add(x, 0, gain, pan), at);
        }
        int[] city = [5, 4, 3, 4, 2, 3, 1, 0]; double[] when = [0, 5, 9, 14, 18, 24, 29, 34];
        Piece("city", -26, Breathe(30.8, .25, Of(1.4, 44, Stone, .9, s => { for (int i = 0; i < 8; i++) Pipe(s, when[i], city[i], (i < 7 ? when[i + 1] - when[i] : 9) * .95, .9, i % 2 == 0 ? -.5 : .5); Pipe(s, 0, -5, 20, .8, 0, 5); Pipe(s, 22, -5, 20, .8, 0, 5); }, .4)),
            Breathe(30.8, .25, Of(1.4, 44, Stone, .8, s => { s.Chord(Cellos, 0, "D2 A2", 21, .22, 6, 6).Chord(Cellos, 22, "D2 A2", 21, .22, 6, 6).Chord(Violins, 11, "A4 D5", 12, .12, 6, 6).Chord(Violins, 33, "A4 D5", 10, .12, 6, 6); })),
            Breathe(30.8, .25, Of(1.4, 44, Stone, 1, s => { for (int i = 0; i < 8; i++) { Pipe(s, when[i] + .5, city[i] + 5, 3, .42, i % 2 == 0 ? .8 : -.8); Pipe(s, when[i], city[i] - 3, 4, .6, 0); } s.Put(Hit("VSCO 1 Percussion/varMetal/Gong/gong_hit_mp", .42, -24), 0).Put(Hit("VSCO 1 Percussion/varMetal/Gong/gong_hit_p", .45, -26), 22); }, .4)));

        // The same music, understood: every string is tuned as they tune, the call opens it, and it is not strange at all. It is home.
        string call = "D4:.8 A4:.8 G4:2.4 D4:4", rest = "G4:1.5 A4:1.5 C5:3 A4:2 D5:2 C5:1 A4:1 G4:4 F4:1 G4:1 A4:4 G4:1 E4:1 D4:4";
        Piece("elder", -24, Breathe(13.8, .5, Of(1.15, 48, Stone, .7, s => { foreach (var (at, c) in new (double, double[])[] { (0, [-10, -7, -5]), (12, [-12, -8, -5]), (24, [-11, -8, -6]), (36, [-10, -7, -5]) }) foreach (double k in c) { s.Note(k < -8 ? Bass : Cellos, at, D + 2.4 * k + (k < -8 ? 0 : 0), 12.4, .32, 2.5, 3); Pipe(s, at, k + 5, 11, .35, k < -8 ? 0 : .4, 3); } }, .7)),
            Breathe(13.8, .5, Of(1.15, 48, Stone, .7, s => { s.Tune(Violas, 0, call, .5, 0, over: .3, release: 1.2, tune: Five).Tune(Violins, 8, rest, .46, 0, over: .3, release: 1.2, tune: Five).Tune(Cellos, 36, call, .5, -12, over: .3, release: 1.4, tune: Five); foreach (int i in new[] { 0, 2, 4, 6 }) Pipe(s, when[i], city[i], 4, .4, -.5); }, .8)),
            Breathe(13.8, .5, Of(1.15, 48, Stone, .8, s => { s.Tune(Violins, 0, call, .4, 12, over: .3, release: 1.5, tune: Five).Tune(Horn, 8, rest, .42, 0, over: .2, release: 1, tune: Five).Tune(Flute, 36, call, .4, 12, over: .2, release: 1, tune: Five); for (int i = 0; i < 24; i++) s.Note(Harp, i * 2, D + 2.4 * new[] { -5, -2, 0, 2, 3, 0 }[i % 6], 3, .34, 0, 2); }, .8)));

        // Almost nothing. A bow that hardly touches the string, and wood that gives.
        Piece("dread", -30, Of(1, 56, Stone, .8, s => { s.Note(Bass, 0, 26, 27, .16, 9, 9).Note(Bass, 28, 27.4, 27, .16, 9, 9); foreach (double at in new[] { 9.0, 10.1, 31, 32.05, 47 }) s.Put(Hit("VSCO 1 Percussion/drums/bass/bdrum_muted_ppp_1", .7, -30), at, .9); }, .7),
            Of(1, 56, Stone, 1, s => { s.Note(ViolinsShake, 6, 63, 9, .1, 4, 4).Note(ViolinsShake, 7, 64, 9, .1, 4, 4).Note(CellosShake, 26, 38, 11, .14, 5, 5).Note(CellosShake, 27, 39, 11, .12, 5, 5).Note(Fiddle, 42, 88, 9, .1, 4, 4, t => -.25 * t).Put(Hit("VSCO 1 Percussion/varMetal/Cymbals/susp/susp_FX_scrape_continuous", .5, -34), 16).Put(Hit("VSCO 1 Percussion/varMetal/Gong/gong_scrape_2", .6, -33), 38); }, .6),
            Of(1, 56, Stone, .9, s => { for (int k = 0; k < 5; k++) s.Note(ViolinsShake, 2 + k * .7, 74 + k * 1.1, 14, .15, 6, 6, t => .1 * t).Note(ViolinsShake, 30 + k * .6, 80 - k * .9, 14, .16, 6, 6, t => -.12 * t); s.Note(Tuba, 14, 26, 6, .2, 3, 3).Note(Tuba, 44, 27, 6, .22, 3, 3); }, .6));

        // It ought to be right, and it is not. The tune of the expedition with its notes a little beside themselves.
        Piece("wrong", -28, Of(1.3, 44, Stone, .7, s => { s.Note(Violas, 0, 50.0, 22, .18, 6, 6, t => .012 * t).Note(Violas, 0, 57.35, 22, .18, 6, 6, t => -.015 * t).Note(Cellos, 21, 38.3, 23, .2, 6, 6).Note(Violas, 21, 56.6, 23, .16, 6, 6, t => .02 * t); }),
            Of(1.3, 44, Stone, .9, s => { Func<double, double> beside = n => n + (n % 3 == 0 ? .42 : -.3); s.Tune(Clarinet, 5, "D4:.6 A4:.6 G4:2 D4:3", .26, 0, tune: beside, release: .8).Tune(HornMute, 20, "D4:.7 A4:.7 G4:2.4 C#4:4", .3, 0, tune: beside, release: .8).Tune(Fiddle, 32, "A4:.6 D5:.6 C5:2.4 G#4:4", .26, 0, tune: beside, release: 1); }, .7),
            Of(1.3, 44, Stone, .9, s => { for (int k = 0; k < 4; k++) s.Note(Fiddle, 3 + 10 * k, 86 + k, 7, .14, 3, 3, t => (k % 2 == 0 ? .6 : -.6) * t); s.Put(Hit("Miscellania Raw/Misc 1/alien4", .6, -32), 12).Put(Hit("Miscellania Raw/Misc 1/cymbgong_weird", .6, -31), 34); }, .7));

        // It is out there. Five beats, so that one foot always comes too early.
        Piece("danger", -23, Of(.29, 80, Wide, .3, s => { for (int i = 0; i < 80; i++) { int b = i % 5; if (b is 0 or 3) s.Note(BassShort, i, i / 20 % 2 == 0 ? 38 : 37, .8, b == 0 ? .6 : .42, 0, .2); if (b == 0) s.Put(Hit("VSCO 1 Percussion/drums/bass/bdrum_muted_mp_1", 1, -20), i, .9); } s.Note(Bass, 0, 26, 40, .25, 4, 4).Note(Bass, 40, 25, 40, .25, 4, 4); }),
            Of(.29, 80, Wide, .35, s => { int[] run = [0, 0, 1, 0, 7]; for (int i = 0; i < 80; i++) s.Note(CellosShort, i, (i / 20 % 2 == 0 ? 50 : 49) + run[i % 5], .7, i % 5 == 0 ? .62 : .4, 0, .15); }),
            Of(.29, 80, Wide, .4, s => { s.Note(ViolinsShake, 0, 74, 38, .4, 5, 2).Note(ViolinsShake, 0, 75, 38, .34, 7, 2).Note(ViolinsShake, 40, 76, 38, .44, 5, 2).Note(ViolinsShake, 40, 73, 38, .38, 7, 2); foreach (int at in new[] { 15, 35, 55, 75 }) s.Note(Horn, at, at < 40 ? 50 : 51, 4, .6, .05, .6).Note(Trombone, at, at < 40 ? 44 : 45, 4, .55, .05, .6); }));

        // It is here. The beat is that of a blow that is drawn back and falls.
        Piece("fight", -18, Of(.225, 160, Wide, .28, s =>
            {
                for (int bar = 0; bar < 16; bar++) { int a = bar * 10, low = new[] { 38, 38, 41, 37 }[bar / 4]; foreach (var (b, f) in new[] { (0, .9), (3, .7), (6, .8), (8, .6) }) { s.Note(BassShort, a + b, low, .8, f, 0, .2).Note(CellosShort, a + b, low + 12, .8, f, 0, .2); s.Put(Hit(f > .75 ? "VSCO 1 Percussion/drums/other/ethnic/giant/mallet/EthnicLargeMallet_hit_f_1" : "VSCO 1 Percussion/drums/other/ethnic/giant/mallet/EthnicLargeMallet_hit_mf_1", .8, f > .75 ? -14 : -18), a + b, .9); } }
            }, 1.1),
            Of(.225, 160, Wide, .3, s =>
            {
                int[] run = [0, 1, 0, 7, 6, 0, 1, 0, 8, 7]; for (int i = 0; i < 160; i++) { int low = new[] { 50, 50, 53, 49 }[i / 40]; s.Note(ViolasShort, i, low + 12 + run[i % 10], .6, i % 10 is 0 or 3 or 6 ? .75 : .5, 0, .12); if (i % 2 == 0) s.Note(CellosShort, i, low + run[i % 10], .6, .55, 0, .12); }
                for (int bar = 0; bar < 16; bar += 2) s.Put(Hit("VSCO 1 Percussion/drums/bass/bdrum_ff_1", 1, -14), bar * 10, .9);
            }),
            Of(.225, 160, Wide, .4, s =>
            {
                for (int k = 0; k < 4; k++) { int a = k * 40, low = new[] { 38, 38, 41, 37 }[k]; s.Note(Trombone, a, low + 6, 9, .85, .04, .5).Note(Horn, a, low + 13, 9, .85, .04, .5).Note(Tuba, a, low, 9, .85, .04, .5).Note(Trombone, a + 20, low + 7, 5, .9, .04, .4).Note(Horn, a + 20, low + 14, 5, .9, .04, .4).Note(Tuba, a + 20, low - 1, 5, .9, .04, .4); for (int i = 0; i < 10; i++) s.Note(ViolinsShort, a + 30 + i, 74 + i % 3 + i * .5, .6, .5 + .05 * i, 0, .1); s.Note(ViolinsShake, a, low + 37, 28, .55, 2, 1).Note(ViolinsShake, a, low + 38, 28, .5, 2, 1); }
            }));

        // The thing from below. Brass that slides, and the call in a throat that is too large for it.
        Piece("shoggoth", -18, Of(.31, 112, Stone, .3, s =>
            {
                // No drum: the arms of the thing itself strike the time, and the music keeps out of their way. One low stroke of the bows in four bars says that it goes on.
                for (int bar = 0; bar < 16; bar += 4) s.Note(Bass, bar * 7, 26 + bar / 8, 26, .4, 4, 5);
                for (int k = 0; k < 4; k++) s.Note(Tuba, k * 28, 26, 27, .6, 3, 3, t => .16 * t).Note(Bass, k * 28, 26, 27, .5, 3, 3, t => .16 * t);
            }, 1),
            Of(.31, 112, Stone, .4, s => { for (int k = 0; k < 4; k++) for (int j = 0; j < 4; j++) s.Note(Trombone, k * 28 + j * .4, 44 + j * 1.1, 24, .6, 1.5, 2, t => .18 * t + .25 * Sin(1.7 * t + j)).Note(CellosShake, k * 28 + j * .5, 38 + j, 25, .5, 2, 2, t => .18 * t); }),
            Of(.31, 112, Stone, .5, s =>
            {
                foreach (int at in new[] { 6, 34, 62, 90 }) { var d = s.Dice; s.Put(Pipes.Throat(d, Pipes.Home - 12, 1.8, .7).Scale(.12), at, 1); double t0 = at; foreach (var (n, l) in new[] { (0.0, 1.0), (7.2, 1.2), (4.8, 3), (-1.5, 5) }) { s.Note(Horn, t0, 50 + n, l, .85, .08, .5, t => -.6 * Exp(-t * 6)).Note(Trombone, t0, 38 + n, l, .85, .08, .5, t => -.8 * Exp(-t * 5)); t0 += l; } }
                for (int k = 0; k < 4; k++) s.Note(ViolinsShake, k * 28 + 14, 80, 13, .6, 3, .6, t => .9 * t).Note(ViolinsShake, k * 28 + 14, 81.3, 13, .6, 3, .6, t => .9 * t);
            }));
    }
}
