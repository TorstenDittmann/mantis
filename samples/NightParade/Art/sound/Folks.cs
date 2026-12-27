using static System.Math;
using static Tapes;

/// <summary>People at a long table, late. One never understands a word, only how much they have drunk.</summary>
static class Folks
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);

    public static void Make(Book book)
    {
        // Each side of the table is its own crowd: several stretches of murmur over each other, so that no language is left of them, and on top what stands out.
        for (int side = 0; side < 2; side++)
        {
            int s = side; book.Bed(s == 0 ? "wake_left" : "wake_right", 1, d =>
            {
                const double Long = 22; var y = Dsp.New(Long + 6); void Put(double[] x, double at, double gain) => y.Mix(x.Even(0, 1), at, gain);
                for (double t = 0; t < Long; t += 6.4) { Put(T(591579, d.Between(0, 26), 9).High(160).Low(2600).Speed(d.Between(.84, .94)).Fade(1.4, 1.6), t, .4); Put(T(591579, d.Between(0, 26), 9).High(160).Low(2600).Speed(d.Between(.78, .9)).Fade(1.4, 1.6), t + 2.7, .22); }
                for (double t = .8; t < Long; t += 7.3) Put(T(333415, .4, 8).High(140).Low(3000).Speed(d.Between(.82, .95)).Fade(1, 1.2), t, .55);
                // Somebody tells a story, and those next to him have heard it before.
                Put(T(477404, .1, 5.6).High(150).Low(3400).Speed(s == 0 ? .9 : .82).Fade(.2, 1), s == 0 ? 4.5 : 14, .65); Put(T(403058, .2, 4.2).High(170).Low(3200).Speed(.86).Fade(.2, 1), s == 0 ? 16.5 : 6.4, .45);
                for (int i = 0; i < 7; i++) y.Mix(Cup(d.Pick(6), d), 1 + i * 3 + d.Between(-.8, .8), d.Between(.25, .5));
                return new Stereo(y, (double[])y.Clone()).Loop(Long).L;
            }, -20, 3);
        }
        book.Bed("wake_snore", 1, d => { var x = T(413721, 21.95, 9.9).High(70).Low(4200); return new Stereo(x, (double[])x.Clone()).Weave(.3).L; }, -23, 3);
        book.Takes("cup", 6, (k, d) => Cup(k, d), -20);
        // An old woman who has not laughed for years: it begins with breath, comes slower than it used to, and runs out.
        book.Takes("old_laugh", 2, (k, d) => (k == 0 ? T(235103, .02, 1.95) : T(235101, .04, 2.35)).High(150).Low(5200).Speed(.77 - .03 * k).Even().Fade(.02, .2), -18);
        // A chest of drawers in the next room. It runs on wood and stops against wood.
        book.Takes("drawer", 4, (k, d) => T(134893, new[] { .25, 3.55, 7.25, 11.25 }[k], new[] { 1.4, 2.2, 2.5, 1.9 }[k]).High(90).Low(6000).Speed(d.Between(.86, .94)).Even().Fade(.03, .3), -20);
        // A door of wood and paper in its groove: the long run, and the post at the end of it.
        book.Takes("door", 4, (k, d) => T(134893, new[] { .25, 3.55, 7.25, 11.25 }[k], new[] { 1.4, 2.2, 2.5, 1.9 }[k]).Low(4200).Speed(d.Between(.6, .68)).High(70).Even().Fade(.03, .4), -16);
        // One leaf of an account book, turned back.
        book.Takes("page", 5, (k, d) => (k < 4 ? T(390927, new[] { 1.62, 3.6, 5.72, 7.85 }[k], new[] { 1.05, 1.15, 1.15, 1.25 }[k]) : T(43668, .5, 1.1)).High(200).Low(9000).Even().Fade(.02, .15), -20);

        // A town by day. All of it is heard over roofs, so the walls of the street are in the sound.
        var street = new Hall(1.1, 1.1, 3000, 1.05, .015); double[] Out(double[] x, double wet, double dry = 1) { var y = street.Around(new(x, (double[])x.Clone()), wet, 1.2, dry); var m = new double[y.L.Length]; for (int i = 0; i < m.Length; i++) m[i] = .5 * (y.L[i] + y.R[i]); return m; }
        var iron = Hits(609757, 12, 5, 18, .5, .56); book.Takes("anvil", 6, (k, d) => Out(iron[k * 2 % iron.Length].High(500).Low(7000).Speed(d.Between(.8, .84)).Shape(t => Exp(-3 * t)).Even(), .5), -20);
        // One drop out of wet straw, into a small bowl that is full to the edge. No splash: the skin of the water gives, and closes.
        (int Tape, double At)[] drops = [(391113, .92), (496303, 69.38), (391113, 7.12), (496303, 30.67), (496303, 57.98), (391113, 21.74)]; book.Takes("drip", 6, (k, d) => Dsp.New(.8).Mix(T(drops[k].Tape, drops[k].At - .012, .30).Speed(d.Between(.80, .92)).High(420).Low(6500).Fade(.002, .16).Even(), 0, 1).Walls(d, .10, .006, .03, 6, 2600), -22);
        book.Takes("broom", 6, (k, d) => T(490877, new[] { 6.0, 7.1, 8.3, 9.4, 13.5, 14.7 }[k], .95).High(500).Low(9000).Fade(.12, .25), -20);
        book.Takes("chop", 5, (k, d) => Out((k % 2 == 0 ? T(593860) : T(593858)).High(120).Speed(d.Between(.86, 1.02)).Even(), .3), -20);
        book.Takes("hen", 5, (k, d) => { var (from, length) = new[] { (0.0, .8), (1.1, 1.4), (9.0, .7), (10.8, .7), (13.3, 1.0) }[k]; return Out(T(609832, from, length).High(250).Fade(.02, .08), .3); }, -24);
        book.Takes("cock", 2, (k, d) => Out(T(21711).Speed(k == 0 ? .97 : .9).High(300).Low(3800), .9, .5), -24);
        book.Bed("bed_children", 1, d => { var x = T(35237, .5, 34).High(350).Low(2600); return new Stereo(x, (double[])x.Clone()).Weave(3).L; }, -28, 2);

        // A lantern that lives: a paper fan that somebody beats, paper that unfolds, and a candle that cannot decide.
        book.Takes("ring_flap", 7, (k, d) => T(508674, new[] { 4.35, 4.9, 5.5, 8.7, 9.6, 10.9, 12.4 }[k], .34).Speed(d.Between(.72, .84)).High(140).Fade(.01, .16).Even(), -21);
        book.Takes("ring_stretch", 5, (k, d) => T(344369, new[] { 1.6, 10.2, 18.6, 26, 34.6 }[k], 1.3).Speed(d.Between(.6, .7)).High(110).Fade(.06, .4).Even(), -20);
        book.Takes("ring_laugh", 3, (k, d) => { double beat = 7.5; return Stack((T(508674, new[] { 7.2, 9.2, 11.2 }[k], 1.9).Speed(.86).High(130).Shape(t => (.35 + .65 * Pow(Abs(Sin(PI * beat * t * (1 - .12 * t))), 3)) * (1 - Dsp.Ease((t - 1.5) / .7))).Even(), 1, 0), (T(344369, 19.4, 1.2).Speed(.55).Low(2600).Even(), .5, .05)); }, -18);
        book.Takes("ring_snap", 4, (k, d) => Stack((T(13843, 5.3, .5).Speed(d.Between(.62, .75)).Even(), 1, .04), (T(508674, 4.4 + .3 * k, .4).Speed(.6).Fade(.02, .1).Even(), .8, 0)), -15);
        book.Takes("ring_fall", 2, (k, d) => Stack((T(13852, k == 0 ? 3.4 : 1.8, 2).Speed(.7).Fade(.02, .6).Even(), 1, 0), (T(13843, 5.3, .5).Speed(.5).Low(1800).Even(), .7, .05)), -18);
        // A fire as high as a man, on an open hill: the air that it draws, and big wood that bursts in it.
        book.Bed("bed_bonfire", 1, d =>
        {
            Stereo Turn(int id, double from, double low, double high) { var x = T(id, from, 17).High(high).Low(low); return new Stereo(x, (double[])x.Clone()).Loop(15); }
            var y = Dsp.New(15).Mix(Turn(186316, 26, 6500, 55).L.Even(0, .3).Drive(1.2), 0, .8).Mix(Turn(513280, 58, 9000, 220).L.Even().Drive(1.8), 0, .55); var roar = Dsp.New(20); for (int i = 0; i < 2; i++) roar.Mix(T(234548, 1.4, 11).Speed(.95 + .04 * i).High(45).Low(1500).Fade(1.6, 1.6).Even(0, .3), i * 8.6); return y.Mix(new Stereo(roar, (double[])roar.Clone()).Loop(15).L, 0, .5);
        }, -18, 2);
        book.Bed("bed_flame", 1, d => { var x = Dsp.New(17).Mix(T(185418, 14.3, 5.4).High(70).Low(3200).Fade(1, 1.2)).Mix(T(185418, 24.4, 5.6).High(70).Low(3200).Fade(1, 1.2), 4.6).Mix(T(185418, 5, 5).High(70).Low(3200).Fade(1, 1.2), 9.4); return new Stereo(x, (double[])x.Clone()).Loop(13.4).L; }, -24, 2);
    }

    /// <summary>A small cup of fired clay, put down on a board.</summary>
    private static double[] Cup(int k, Dice d) => Rows(.7, (T(k % 2 == 0 ? 426364 : 368614).Strike(.2).Speed(d.Between(.95, 1.2)).High(180).Even(), 1, 0), (T(325252, new[] { 1.38, 3.98, 6.22, 8.68 }[k % 4], .4).Speed(d.Between(.62, .8)).Even(), .14, .01));
}
