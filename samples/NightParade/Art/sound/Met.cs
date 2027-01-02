using static System.Math;
using static Tapes;

/// <summary>What a blade meets when it is not flesh. Each of these is one short beat with a grain of its own; the weight behind it is added in the game, and more of it for a heavy cut.</summary>
static class Met
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);
    private static double[] One(int id, double from, double length, double speed, double low, double fall, double after = .006) => T(id, Max(0, from - after), length).Speed(speed).High(110).Low(low).Fade(.001, length * .5).Even().Shape(t => Exp(-fall * t));

    public static void Make(Book book)
    {
        // A bundle bound with rope: many dry stalks go through at once, and the rest of them rustle after it.
        (int Id, double At)[] stalks = [(545600, 7.55), (466094, 8.16), (545599, 4.90), (466094, 9.04), (545600, 16.66)]; double[] mats = [2.54, 3.80, 7.88, 9.54, 10.15];
        book.Takes("met_straw", 5, (k, d) => Rows(.65, (One(stalks[k].Id, stalks[k].At, .25, d.Between(.62, .74), 5200, 9), 1, 0), (One(580555, mats[k], .45, d.Between(.72, .84), 6000, 7), .75, .004), (T(118975, 1.4 + .9 * k, .4).Speed(1.1).High(300).Low(6000).Swell(.03, .3).Even(), .4, .05)), -15, 5);

        // Dry timber: the edge bites and stays for a moment, and a splinter lifts.
        (int Id, double At)[] chops = [(537435, .28), (386222, 8.93), (583272, .06), (386222, 12.03), (386222, 15.00)]; double[] chips = [.40, 6.62, .40, 6.62, .40];
        book.Takes("met_wood", 5, (k, d) => Rows(.6, (One(chops[k].Id, chops[k].At, .16, d.Between(.74, .86), 6000, 8), 1, 0), (One(521466, .03, .25, d.Between(.66, .78), 3000, 12), .7, 0), (One(386222, chips[k], .22, 1.1, 8000, 12), .22, .07)), -15, 5);

        // Old ice: a high crack that is over at once, and crumbs of it that jump away.
        (int Id, double At)[] ice = [(422624, .97), (267573, .56), (422624, 1.78), (422620, .59), (267573, 13.96)]; double[] crumbs = [5.54, 9.44, 5.54, 9.44, 5.54];
        book.Takes("met_ice", 5, (k, d) => Rows(.7, (One(ice[k].Id, ice[k].At, .3, d.Between(.76, .90), 9000, 9), 1, 0), (One(406220, 0, .3, d.Between(.7, .8), 4500, 12, 0), .6, 0), (T(267573, crumbs[k], .4).Speed(1.15).High(1200).Fade(.004, .3).Even(), .25, .06)), -15, 5);

        // A body that is water: the flat of it slaps, closes again, and runs down.
        double[] slaps = [2.54, 4.31, 6.31, 8.29, 10.22], runs = [1.88, 4.83, 3.84, 5.73, 7.66];
        book.Takes("met_water", 5, (k, d) => Rows(.9, (One(545593, slaps[k], .4, d.Between(.62, .74), 7000, 7), 1, 0), (One(545595, runs[k], .5, d.Between(.7, .85), 4000, 5), .7, .02), (One(465407, .42 + .97 * k, .2, .7, 1800, 14), .5, 0)), -15, 5);

        // A thick shell: it does not open. It cracks, and the hollow under it answers.
        double[] nuts = [5.92, 10.42, 5.33, 10.15, 11.33], hollow = [.78, 2.83, 7.72, .78, 2.83];
        book.Takes("met_shell", 5, (k, d) => Rows(.6, (One(546821, nuts[k], .2, d.Between(.60, .72), 5500, 14), 1, 0), (One(546821, hollow[k], .2, d.Between(.46, .56), 2200, 11), .8, .002), (One(512049, k % 2 == 0 ? .48 : 2.27, .2, .8, 7000, 14), .4, .012)), -15, 5);

        // A thick sleeve under tension: one short rip, and the cloth falls back.
        (int Id, double At)[] rips = [(172622, .23), (172629, .23), (172625, 1.00), (172626, .32), (172628, .31)];
        book.Takes("met_cloth", 5, (k, d) => Rows(.5, (One(rips[k].Id, rips[k].At, .2, d.Between(.74, .88), 7000, 11, .02), 1, 0), (T(100413, 2.4 + 1.6 * k, .4).Speed(.8).Low(3000).Fade(.01, .25).Even(), .35, .03)), -15, 5);

        // Oiled paper over thin ribs of bamboo: it bursts, then a rib gives.
        double[] sheets = [3.01, 4.06, 4.29, 1.46, 2.27];
        book.Takes("met_paper", 5, (k, d) => Rows(.5, (One(140457, 0, .3, d.Between(.7, .84), 6500, 10, 0), 1, 0), (One(508401, sheets[k], .3, d.Between(.8, .95), 8000, 8), .7, .01), (One(545599, k % 2 == 0 ? 16.74 : 4.90, .12, .9, 7000, 24), .5, .03)), -15, 5);

        // Feathers in many layers: a soft blow into something thick, and wings that answer.
        double[] beaten = [2.97, 3.83, 7.23, 7.85, 9.96], beats = [.15, .89, 1.55, 2.33, 3.18];
        book.Takes("met_feather", 5, (k, d) => Rows(.7, (One(367757, beaten[k], .25, d.Between(.72, .84), 3200, 10), 1, 0), (One(388035, .29, .25, .8, 1600, 12), .5, 0), (T(572216, beats[k], .45).Speed(.95).High(250).Low(6000).Swell(.03, .3).Even(), .4, .04)), -15, 5);

        // Lacquered scales on cords: iron that is held and cannot ring, and the row next to it that rattles.
        double[] scales = [1.01, 7.18, 12.51, 9.81, 8.37], rattles = [1.22, 11.18, 2.35, 13.45, 5.68];
        book.Takes("met_plate", 5, (k, d) => Rows(.55, (One(506148, scales[k], .25, d.Between(.62, .74), 6500, 11), 1, 0), (One(478379, k % 2 == 0 ? .425 : 3.665, .15, .7, 3500, 16), .7, 0), (One(506148, rattles[k], .3, .95, 7500, 9), .35, .05)), -15, 5);
    }
}
