using static System.Math;
using static Tapes;

/// <summary>What is left when somebody is struck who was only an armour: iron, lacquer and a long piece of wood, each of which falls by itself.</summary>
static class Pieces
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);

    public static void Make(Book book)
    {
        // A hat of iron comes down on its rim on a road of earth, turns round itself a few times, flatter and flatter, and lies. Earth swallows the ring of it, not the rattle.
        (int Id, double From)[] turns = [(405762, .60), (405761, 1.04), (405763, 1.18), (405764, 1.90)];
        double[] Turns(int k, double speed) => T(turns[k].Id, turns[k].From, 1.02).Speed(speed).High(170).Low(3400).Bell(2300, 1.2, -7).Swell(.05, .25).Even().Shape(t => Exp(-1.15 * t));
        book.Takes("hat_rolls", 4, (k, d) => Rows(1.75, (T(478379, k % 2 == 0 ? .425 : 3.665, .22).Speed(d.Between(.82, .92)).High(90).Low(5200).Fade(.002, .12).Even(), 1, 0), (T(turns[k].Id, turns[k].From, .12).Speed(.85).High(500).Low(5000).Fade(.002, .09).Even(), .35, .004),
            (Turns(k, .80), .55, .24), (T(273085, 1.30 + 1.5 * k, .9).Speed(.8).High(400).Low(3800).Swell(.1, .4).Even(), .10, .25)), -21, 4);

        // The breast of the armour: many plates on cords, all at once and not quite.
        double[] plates = [3.75, 6.95, 9.60, 13.38], small = [5.62, 11.10, 12.40, 14.44];
        book.Takes("plates_fall", 4, (k, d) => Rows(1.2, (T(506148, plates[k], .5).Speed(d.Between(.66, .76)).High(110).Low(5200).Fade(.004, .25).Even(), 1, 0), (T(569723, 0, .3).Speed(.55).High(70).Low(900).Fade(.002, .16).Even(), .6, .01), (T(506148, small[k], .3).Speed(.8).High(300).Low(5000).Fade(.004, .15).Even(), .35, .24)), -20, 4);
        book.Takes("sleeve_falls", 4, (k, d) => Rows(.7, (T(506148, small[k], .36).Speed(d.Between(.86, .98)).High(260).Low(6500).Fade(.004, .2).Even(), 1, 0), (T(330638, 2.44 + 2 * k, .25).Speed(.8).High(120).Low(1500).Swell(.02, .15).Even(), .4, .01)), -24, 4);

        // Four metres of ash wood: one end first, then all of it, and once more a little.
        var ends = Hits(463653, 8, 7, 60, .5, .30);
        book.Takes("spear_falls", 4, (k, d) => Rows(1.5, (ends[k].Speed(d.Between(.90, 1.05)).High(160).Low(3000).Fade(.002, .16).Even(), .45, 0), (T(577454, .104, .5).Speed(new[] { .70, .76, .66, .82 }[k]).High(90).Low(3600).Fade(.002, .3).Even(), 1, new[] { .17, .21, .15, .19 }[k]), (ends[k + 4].Speed(.8).High(100).Low(2000).Fade(.002, .2).Even(), .30, new[] { .58, .52, .66, .55 }[k])), -21, 4);

        // Thin iron: the edge takes the hat off a head that is not there, and then the hat lies on the water with its open side down.
        book.Takes("hat_struck", 4, (k, d) => Rows(.9, (T(turns[k].Id, turns[k].From, .5).Speed(1.12 + .04 * k).High(500).Low(9000).Shape(t => Exp(-7 * t)).Fade(.001, .2).Even(), 1, 0), (T(478379, k % 2 == 0 ? .425 : 3.665, .15).Speed(1.3).High(300).Fade(.001, .08).Even(), .7, 0)), -20, 4);
        double[] slaps = [1.670, 3.654, 6.086, 7.460];
        book.Takes("hat_water", 4, (k, d) => Rows(1.1, (T(545595, slaps[k], .5).Speed(d.Between(.95, 1.1)).High(180).Low(7000).Fade(.001, .3).Even().Shape(t => Exp(-4 * t)), 1, 0), (T(478379, k % 2 == 0 ? .425 : 3.665, .12).Speed(1.1).High(200).Low(4000).Fade(.001, .08).Even(), .8, 0), (T(turns[k].Id, turns[k].From, .3).Speed(.95).High(500).Low(4000).Shape(t => Exp(-10 * t)).Fade(.001, .15).Even(), .5, 0), (T(545823, .5, .8).Speed(1.25).High(400).Low(4200).Swell(.04, .5).Even(), .20, .06)), -22, 4);
    }
}
