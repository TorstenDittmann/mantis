/// <summary>Boots on everything that <see cref="Stuff"/> knows. Each is a walk that somebody recorded, cut into steps.</summary>
static class Ground
{
    public static void Make(Book book)
    {
        Walk("snow", 12, () => Tapes.Hits(451984, 12, 1, 60, .42, .55), -22);
        Walk("packed", 11, () => Tapes.Hits(613849, 11, 0, 11.2, .5, .5), -22, x => x.Bell(2600, .8, 3));
        Walk("ice", 12, () => Tapes.Hits(454859, 12, 1, 58, .4, .45), -21, x => x.High(90).Bell(3400, .8, 3));
        Walk("rock", 12, () => Tapes.Hits(558812, 12, 0, 18.2, .5, .5), -20.5);
        Walk("gravel", 10, () => Tapes.Hits(558812, 10, 62.5, 80.8, .5, .6), -20.5);
        Walk("wood", 12, () => Tapes.Hits(463668, 12, 9, 39, .4, .42), -20, x => x.High(55).Bell(170, .9, 4));
        Walk("metal", 12, () => Tapes.Hits(455053, 12, 0, 28, .28, .4), -20.5);
        Walk("stone", 12, () => Tapes.Hits(476697, 12, 13, 28, .3, .32), -20.5, x => x.Bell(220, .8, 4));
        // On the polished floor of the deep the same boot has no grit under it, only a heel that slips a little.
        Walk("polished", 12, () => Tapes.Hits(476697, 12, 0, 9.4, .3, .3), -21.5, x => x.Low(3800).Bell(420, 1.2, 4));
        Walk("water", 8, () => Tapes.Hits(624168, 8, 0, 7.3, .55, .6), -20.5);
        Walk("cloth", 8, () => Tapes.Hits(613849, 8, 0, 11.2, .5, .3), -26, x => x.Low(1100));
        Walk("slime", 8, () => Tapes.Hits(624168, 8, 0, 7.3, .55, .6), -20.5, x => x.Speed(.72).Low(2400).Bell(300, 1, 5));

        // The whole weight comes down: the step itself, deeper, and the knees and the pack a moment later.
        void Walk(string name, int count, Func<double[][]> tape, double loudness, Func<double[], double[]>? tone = null)
        {
            var cut = new Lazy<double[][]>(tape);
            book.Takes($"step_{name}", count, (k, d) => { var x = (double[])cut.Value[k % cut.Value.Length].Clone(); return tone == null ? x : tone(x); }, loudness);
            book.Takes($"land_{name}", 5, (k, d) =>
            {
                var a = (double[])cut.Value[(2 * k + 1) % cut.Value.Length].Clone(); var b = (double[])cut.Value[(2 * k + 2) % cut.Value.Length].Clone(); if (tone != null) (a, b) = (tone(a), tone(b));
                var thud = ((double[])a.Clone()).Speed(.5).Low(190);
                return Tapes.Stack((a.Speed(.86).Even(), 1, 0), (b.Even(), .55, d.Between(.035, .06)), (thud.Even(), .9, 0));
            }, loudness + 5);
        }
    }
}
