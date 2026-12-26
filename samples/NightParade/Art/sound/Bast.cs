using static System.Math;
using static Tapes;

/// <summary>The rope of bast, for whoever has got it from the old woman in the hall of roots: ropes that people pulled at and tied down, and old floors for the trunk that it lies over.</summary>
static class Bast
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);

    public static void Make(Book book)
    {
        // It is thrown: the coil opens in the air, turn after turn.
        book.Takes("bast_throw", 3, (k, d) => { var x = Dsp.New(1.3).Mix(T(422512).Speed(new[] { .72, .80, .66 }[k]).High(90).Low(5200).Even(), .02, .9); for (int i = 0; i < 5; i++) x.Mix(T(100413, .05 + .11 * (i + k), .22).Speed(1.2 + .1 * i).High(300).Fade(.01, .12).Even(), .08 + .085 * i, .42 - .06 * i); return x.Fade(.004, .3); }, -19);
        // It lies down over the beam, and its end strikes against the wood.
        book.Takes("bast_lands", 3, (k, d) => Dsp.New(1.1).Mix(T(391946, new[] { 1.96, 2.22, 2.72 }[k], .30).Speed(.86).High(120).Fade(.002, .16).Even(), 0, 1).Mix(T(391946, .10, .34).Speed(1.1).High(200).Fade(.004, .18).Even(), .17 + .03 * k, .45).Mix(T(164510).Speed(.55).High(70).Low(1500).Fade(.002, .2).Even(), .01, .35), -18);
        // The weight comes on it. The three strands lie down into each other, and the trunk gives a little.
        double[] at = [4.05, 11.0, 12.1, 13.4, 5.3]; book.Takes("bast_taut", 3, (k, d) => Dsp.New(1.7).Mix(T(596513, at[k], 1.0).Speed(.84).High(80).Fade(.003, .5).Even(), 0, 1).Mix(T(391946, 2.70, .3).Speed(.7).High(60).Fade(.002, .16).Even(), 0, .7).Mix(T(164520).Speed(.52 + .05 * k).High(60).Low(1900).Fade(.02, .6).Even(), .12, .6), -17);
        // Where a swing turns round it creaks, long and dry.
        book.Takes("bast_creak", 5, (k, d) => Dsp.New(1.9).Mix(T(596513, at[k] + .35, 1.1).Speed(.66 + .04 * k).High(110).Low(4600).Swell(.35, .8).Even(), 0, .9).Mix(T(new[] { 164500, 164520, 164508, 164513, 164504 }[k]).Speed(.46 + .03 * k).High(70).Low(1700).Swell(.1, .5).Even(), .22, .42), -22);
        // One hand takes hold.
        double[] hold = [.12, .95, 1.40, 2.00, 2.72]; book.Takes("bast_grip", 5, (k, d) => Dsp.New(.55).Mix(T(391946, hold[k], .24).Speed(d.Between(.92, 1.06)).High(180).Fade(.004, .12).Even(), 0, .8).Mix(T(596513, 7.4 + .3 * k, .4).High(400).Fade(.02, .2).Even(), .04, .35), -23);
        // It runs through both hands.
        book.Takes("bast_slides", 3, (k, d) => Dsp.New(1.0).Mix(T(596513, 14.2 + .8 * k, 1.3).Speed(1.5).High(500).Low(7800).Swell(.25, .4).Even(), 0, .9).Mix(T(100413, .1 + .2 * k, .7).Speed(1.4).High(700).Swell(.2, .3).Even(), .06, .5), -22);
    }
}
