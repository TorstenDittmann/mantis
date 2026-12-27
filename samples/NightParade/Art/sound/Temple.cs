using static System.Math;
using static Tapes;

/// <summary>The temple that drowned. Some twenty people hum one note under the water and take turns to breathe, and below a bronze bell something breathes that is as large as the bell.</summary>
static class Temple
{
    private static double[] T(int id, double from = 0, double length = 1e6) => Mono(id, from, length);
    /// <summary>The note: a low A, which stands in the scale of all the music here.</summary>
    private const double Note = 110;
    // Where somebody holds one note in the tape, how long, and which.
    private static readonly (int Id, double At, double Long, double Its)[] Held =
    [
        (439504, 40.2, 3.0, 223.9), (439504, 44.6, 2.8, 222.6), (439504, 50.9, 3.1, 222.6), (439504, 120.3, 3.0, 223.9), (439504, 124.7, 4.6, 222.6), (439504, 130.9, 3.2, 222.6),
        (439504, 1.6, 4.0, 263.2), (439504, 7.3, 4.7, 263.2), (439504, 81.7, 4.0, 263.2), (439504, 24.6, 4.6, 297.2), (439504, 30.8, 3.4, 297.2), (439504, 104.7, 4.5, 297.2),
        (82655, .1, 4.0, 150.3), (82655, 3.6, 4.3, 150.3), (533204, 1.2, 5.6, 84.9), (533204, 5.4, 6.0, 84.9),
    ];
    /// <summary>One of them, brought to the note. Up is 1 for a man and 2 for a woman.</summary>
    private static double[] Hum(int i, double up, double cents) { var h = Held[i % Held.Length]; return T(h.Id, h.At, h.Long).Speed(Note * up / h.Its * Pow(2, cents / 1200)).High(70).Even(); }

    public static void Make(Book book)
    {
        // Twenty throats in a ring of 26 seconds. Each one swells, holds and gives out in its own time, so that somebody always breathes and it never stops. Water over it takes away the mouths and leaves the chests.
        book.Wide("bed_temple_choir", d =>
        {
            var y = new Stereo(26 + 14.0); double[] at = new double[20];
            for (int who = 0; who < 20; who++)
            {
                bool man = who % 3 != 2; double t = who * 1.3 % 6.5, pan = -.85 + 1.7 * (who * 7 % 20) / 19.0, off = d.Between(-14, 14);
                for (int turn = 0; t < 26; turn++)
                {
                    var x = Hum(man ? new[] { 12, 14, 0, 13, 15, 6, 4, 8 }[(who + turn * 3) % 8] : (who + turn * 5) % 6, man ? 1 : 2, off + d.Between(-4, 4)); double s = (double)x.Length / Dsp.Rate;
                    y.Add(x.Swell(Min(1.1, s * .35), Min(1.4, s * .4)), t, (man ? 1 : .42) * d.Between(.7, 1), pan); t += Max(1.6, s * d.Between(.80, 1.02));
                }
            }
            return y.Each(c => c.High(80).Bell(110, .7, -7).Bell(420, .7, 6).Low(1100).Low(2200)).Loop(26);
        }, -20, 3);
        // One of them alone, when the water no longer lies on them. It is in the middle of the note, and then it is not there any more.
        int[] alone = [14, 4, 13, 1]; double[] ends = [2.9, 3.4, 2.3, 2.6]; book.Takes("temple_voice", 4, (k, d) =>
        {
            var x = Hum(alone[k], k % 2 == 0 ? 1 : 2, d.Between(-10, 10)); x = Slice(x, 0, ends[k]).Fade(.7, .035).Low(2600).Even();
            return Dsp.New(ends[k] + .9).Mix(x, 0, 1).Mix(T(585259, new[] { 25.2, 48.0, 87.0, 97.0 }[k], .5).Speed(.8).Low(1400).Fade(.03, .3).Even(), ends[k] + .04, .16);
        }, -20, 4);
        // Below the bell. In, then eight seconds in which one hopes that it was the water, and out again. The bronze hums along.
        double[] ins = [8.25, 2.75, 5.35], outs = [14.35, 21.6, 2.75]; book.Takes("temple_breath", 3, (k, d) =>
        {
            double Long(double[] x) => (double)x.Length / Dsp.Rate; double slow = .34 + .03 * k;
            var into = T(361869, ins[k], .92).Speed(slow).High(45).Low(1500).Bell(190, 1.4, 6).Swell(.9, .5).Even(); var under = T(275388, 1.70, .19).Speed(.10).High(40).Low(420).Swell(.8, .6).Even();
            var out_ = T(516172, outs[k], 2.0).Speed(slow * 1.35).High(38).Low(1100).Bell(130, 1.2, 6).Swell(.8, 2.2).Even(); double turn = Long(into) + 8;
            var ring = T(375539, .3, 2.2).Speed(.36).High(50).Low(620).Swell(1.4, 2.6).Even(); var bubbles = T(585259, 64.5, 5.5).Speed(.55).Low(700).Swell(1, 3).Even();
            return Dsp.New(turn + Long(out_) + 2.5).Mix(into, 0, .62).Mix(under, .1, .4).Mix(out_, turn, 1).Mix(ring, turn + .2, .30).Mix(Slice(ring, .8, 1.9).Swell(1.0, .8).Even(), .5, .16).Mix(bubbles, turn + .4, .32);
        }, -17, 3);
        // The wooden fish: a hollow block with a slit, struck softly with a wrapped stick. Dry in the air, and round and far under water.
        double[] Fish(int k, Dice d) => Dsp.New(.6).Mix(T(k % 2 == 0 ? 219159 : 219160, 0, .28).Speed((k < 2 ? .43 : .455) * d.Between(.985, 1.015)).High(120).Low(1900).Fade(.0015, .22).Even(), 0, 1).Mix(T(104002, new[] { .0, .02, .04, .06 }[k], .16).Speed(.8).Low(700).Fade(.002, .12).Even(), 0, .25);
        book.Takes("temple_drum", 4, (k, d) => Fish(k, d), -18); book.Takes("temple_drum_under", 4, (k, d) => { var x = Fish(k, d).Speed(.88).Low(620).Low(900); return Dsp.New(1.5).Mix(x, 0, 1).Mix(((double[])x.Clone()).Low(400), .055, .45).Mix(((double[])x.Clone()).Low(320), .13, .28).Mix(((double[])x.Clone()).Low(260), .27, .14).Fade(0, .7); }, -19);
        // The bell is lifted a hand's breadth by a rope and set down again: the rope takes the weight, bronze leaves the boards, and after half a second it is back on them. It comes every two or three seconds, so nothing in it is loud.
        double[] ropes = [5.95, 9.33, 11.80, 14.36, 17.33]; book.Takes("temple_lift", 5, (k, d) => Dsp.New(1.5)
            .Mix(T(574153, new[] { 1.9, 2.8, 3.15, 4.6, 5.0 }[k], .55).Speed(d.Between(.74, .86)).High(110).Low(2200).Swell(.22, .22).Even(), 0, .8).Mix(T(137711, ropes[k], .3).Speed(d.Between(.62, .72)).High(80).Low(1600).Fade(.004, .22).Even(), .30, .5)
            .Mix(T(375539, .25, .5).Speed(.52).High(70).Low(900).Swell(.12, .5).Even(), .42, .22)
            .Mix(T(104002, .0, .16).Speed(.45 + .02 * k).High(45).Low(520).Fade(.003, .2).Even(), .95, 1).Mix(T(375539, .02, .3).Speed(.5).High(60).Low(500).Fade(.004, .35).Even(), .955, .3), -21);
        // Fifty metres of water that want to go through one hole in the stone: the mass of it, and the throat that swallows air.
        book.Wide("bed_temple_pours", d => { var y = new Stereo(17.5); y.Add(T(345926, 2, 17.5).Speed(.8).Low(1800).Even(), 0, .55, -.5).Add(T(345926, 8, 17.5).Speed(.77).Low(1800).Even(), 0, .55, .5); for (int i = 0; i < 9; i++) y.Add(T(i % 3 == 0 ? 510813 : 585259, i % 3 == 0 ? 8.6 : new[] { 64.4, 73.6, 85.0 }[i % 3], i % 3 == 0 ? 2.4 : 3.2).Speed(.42 + .05 * (i % 4)).High(60).Low(1100).Swell(.8, 1.1).Even(), .2 + 1.5 * i, i % 3 == 0 ? .42 : .55, d.Between(-.3, .3)); return y.Weave(2); }, -19, 3);
        // And it comes back, from below, without falling anywhere: it wells up, and gulps where it finds the last air.
        book.Wide("bed_temple_fills", d => { var y = new Stereo(17.5); y.Add(T(564708, 14, 17.5).Low(1300).Even(), 0, .5, -.4).Add(T(564708, 45, 17.5).Low(1300).Even(), 0, .5, .4); double[] gulps = [25.0, 30.5, 48.2, 66, 86, 96.5, 107]; for (int i = 0; i < 12; i++) y.Add(T(585259, gulps[i % 7], 1.8).Speed(d.Between(.45, .7)).High(50).Low(900).Fade(.02, .5).Even(), .2 + 1.2 * i + d.Between(0, .4), .6, d.Between(-.6, .6)); return y.Weave(2); }, -21, 3);
        // Rain on oiled paper, a hand above one's head: each drop is a small drum. Two stretches of the same rain, one for each ear.
        book.Wide("bed_umbrella", d => { double[] Side(double from) => T(534929, from, 15.5).Speed(.93).High(330).Low(6500).Bell(1100, .8, 5).Even(-7).Drive(1.2); return new Stereo(Side(1), Side(37)).Weave(1.5); }, -20, 3);
    }
}
