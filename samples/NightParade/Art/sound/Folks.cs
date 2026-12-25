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
        book.Takes("broom", 6, (k, d) => T(490877, new[] { 6.0, 7.1, 8.3, 9.4, 13.5, 14.7 }[k], .95).High(500).Low(9000).Fade(.12, .25), -26);
        book.Takes("chop", 5, (k, d) => Out((k % 2 == 0 ? T(593860) : T(593858)).High(120).Speed(d.Between(.86, 1.02)).Even(), .3), -20);
        book.Takes("hen", 5, (k, d) => { var (from, length) = new[] { (0.0, .8), (1.1, 1.4), (9.0, .7), (10.8, .7), (13.3, 1.0) }[k]; return Out(T(609832, from, length).High(250).Fade(.02, .08), .3); }, -24);
        book.Takes("cock", 2, (k, d) => Out(T(21711).Speed(k == 0 ? .97 : .9).High(300).Low(3800), .9, .5), -24);
        book.Bed("bed_children", 1, d => { var x = T(35237, .5, 34).High(350).Low(2600); return new Stereo(x, (double[])x.Clone()).Weave(3).L; }, -28, 2);
    }

    /// <summary>A small cup of fired clay, put down on a board.</summary>
    private static double[] Cup(int k, Dice d) => Rows(.7, (T(k % 2 == 0 ? 426364 : 368614).Strike(.2).Speed(d.Between(.95, 1.2)).High(180).Even(), 1, 0), (T(325252, new[] { 1.38, 3.98, 6.22, 8.68 }[k % 4], .4).Speed(d.Between(.62, .8)).Even(), .14, .01));
}
