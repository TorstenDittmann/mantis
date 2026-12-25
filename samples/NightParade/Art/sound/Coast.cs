using static System.Math;
using static Tapes;

/// <summary>Amagaura: what knocks out on the water when it is still, and the noise that a village makes so that nobody has to hear it.</summary>
static class Coast
{
    public static void Make(Book book)
    {
        var knock = Hits(554732, 16, 1, 50, .5, .45); var drum = Hits(371857, 10, 0, 29.4, 1.5, 2.2); var iron = Hits(609757, 12, 5, 18, .5, .56);
        // A hull is a box with air in it. It answers low and hollow, and the hills on both sides say it once more.
        book.Takes("hull_knock", 6, (k, d) =>
        {
            var wood = ((double[])knock[(k * 3 + 1) % knock.Length].Clone()).Speed(d.Between(.50, .54)).High(75).Low(1900).Shape(t => Exp(-9 * t)).Even(); var hold = ((double[])drum[k % drum.Length].Clone()).Strike(.12).Speed(.92).High(60).Low(420).Shape(t => Exp(-9 * t)).Even();
            return Rows(2.6, (wood, 1, 0), (hold, .55, .004), (((double[])wood.Clone()).Low(900), .13, .41), (((double[])wood.Clone()).Low(600), .07, .78));
        }, -16, 5);
        // Pots and lids, beaten with whatever lay next to them.
        book.Takes("coast_pot", 8, (k, d) => Rows(1.1, (((double[])iron[(k * 5 + 2) % iron.Length].Clone()).Speed(d.Between(.95, 1.5)).High(420).Low(5200).Shape(t => Exp(-9 * t)).Even(), 1, 0), (((double[])knock[(k * 2) % knock.Length].Clone()).Speed(1.25).High(200).Low(3500).Shape(t => Exp(-16 * t)).Even(), .5, 0)), -20);
        // The drum of the shrine, with an old skin.
        book.Takes("coast_drum", 5, (k, d) => Rows(1.8, (((double[])drum[(k * 2 + 1) % drum.Length].Clone()).Strike(.12).Speed(d.Between(.76, .80)).High(45).Low(1500).Shape(t => Exp(-3.6 * t)).Even(), 1, 0), (((double[])knock[(k + 5) % knock.Length].Clone()).Speed(.8).Low(2400).Shape(t => Exp(-22 * t)).Even(), .22, 0)), -17);
    }
}
