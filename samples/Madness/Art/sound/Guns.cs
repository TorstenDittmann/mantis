/// <summary>The weapons. A shot is four things: the crack in the first instant, the body, the push that is felt more than heard, and what the place sends back, which is a sound of its own.</summary>
static class Guns
{
    public static void Make(Book book)
    {
        static double[] Mechanics(int id, double from, double length) => Tapes.Mono(id, from, length).High(140);
        book.Takes("shot_revolver", 6, (k, d) =>
        {
            var crack = Tapes.Mono(542549, 0, .45).Speed(d.Between(.94, 1.05)); var body = Tapes.Mono(522533, 0, .9).Speed(d.Between(.80, .88)); var deep = Tapes.Mono(163460, 0, .6).Speed(d.Between(.62, .7)).Low(240);
            return Tapes.Stack((crack.Even(), 1, 0), (body.Even(), .8, .001), (deep.Even(), .95, .002)).Drive(.9);
        }, -7, 5);
        book.Takes("shot_rifle", 6, (k, d) =>
        {
            var crack = Tapes.Mono(371575, 0, .8).Speed(d.Between(.95, 1.04)); var body = Tapes.Mono(184360, new[] { 1.0, 2.0, 3.0, 4.0, 12.0, 15.0 }[k], .62).Speed(.85); var deep = Tapes.Mono(163460, 0, .6).Speed(d.Between(.5, .56)).Low(200);
            return Tapes.Stack((crack.Even(), 1, 0), (body.Even(), .6, 0), (deep.Even(), 1.1, .003)).Drive(.9);
        }, -6, 5);
        book.Takes("shot_flare", 5, (k, d) => Tapes.Stack((Tapes.Mono(450837, .02, 1.5).Speed(d.Between(.86, .96)).Even(), 1, 0), (Tapes.Mono(450835, .6, 4.6).Speed(d.Between(.92, 1.03)).Even(), .5, .02)), -9, 5);
        // What comes back over an open plain, and between walls.
        book.Takes("tail_open", 5, (k, d) => { int[] at = [1, 3, 5, 8, 11]; double[] from = [1.32, 3.6, 6.2, 8.85, 11.5]; return Tapes.Mono(438570, from[k], 1.65).High(90).Speed(d.Between(.82, .9)).Fade(.05, .6); }, -15);
        book.Takes("tail_far", 5, (k, d) => Tapes.Mono(522361, .25, 3.6).Speed(d.Between(.66, .84)).Low(1500).Fade(.12, 1.2), -17);
        book.Takes("tail_hall", 4, (k, d) => Tapes.Mono(343435, .16, 3.4).High(45).Speed(d.Between(.74, .92)).Fade(.03, 1.2), -13);
        book.Takes("tail_room", 4, (k, d) => Tapes.Mono(343435, .12, 1.3).High(60).Speed(d.Between(.95, 1.15)).Fade(.02, .8), -14);
        // The hammer, the drum and the rounds.
        book.Takes("empty_revolver", 5, (k, d) => Mechanics(540066, 0, 1).Speed(d.Between(.95, 1.06)), -18);
        // Out swings the drum, the cases fall, six rounds go in, and it snaps shut. It is as long as loading takes in Arms.
        book.Takes("load_revolver", 3, (k, d) =>
        {
            var parts = new List<(double[], double, double)> { (Mechanics(508744, 1.85, .7).Even(), .8, 0), (Mechanics(508744, 2.75, .5).Even(), .55, .3) }; double[] rounds = [8.95, 10.75, 12.65, 14.5, 16.25, 18.15];
            for (int i = 0; i < 6; i++) parts.Add((Mechanics(508744, rounds[(i + k) % 6] - .08, .3).Even(), .32 + .1 * d.Unit(), .72 + i * .225 + d.Between(-.02, .02))); parts.Add((Mechanics(508744, 19.05, .55).Even(), 1, 2.18)); return Tapes.Stack([.. parts]);
        }, -19);
        book.Takes("drum", 3, (k, d) => Mechanics(501560, new[] { 4.6, 5.4, 6.3 }[k], .8), -19);
        book.Takes("bolt", 6, (k, d) => Mechanics(370345, new[] { .02, 1.8, 3.6, 5.6, 7.5, 9.25 }[k], 1.45).Speed(d.Between(.94, 1)), -17);
        book.Takes("load_rifle", 3, (k, d) =>
        {
            double at = new[] { .02, 3.6, 5.6 }[k]; var cycle = Mechanics(370345, at, 1.45); var parts = new List<(double[], double, double)> { (Tapes.Slice(cycle, 0, .62).Fade(.002, .05).Even(), .9, 0), (Tapes.Slice(cycle, .62, .83).Fade(.01, .05).Even(), 1, 2.45) }; double[] rounds = [7.9, 9.0, 11.0, 14.6, 15.9];
            for (int i = 0; i < 4; i++) parts.Add((Mechanics(508747, rounds[(i + k) % 5], .42).Fade(.02, .1).Even(), .42, .68 + i * .42 + d.Between(-.03, .03))); return Tapes.Stack([.. parts]);
        }, -19);
        book.Takes("draw", 4, (k, d) => Tapes.Mono(501012, 0, 1.2).Speed(d.Between(.9, 1.2)).High(120), -23);
    }
}
