using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The page with the men who went with Lake. In chapter 6 the player crosses the dead out himself, a press for each name, in whatever order he likes. One stays
/// open: nobody has found Gedney. In chapter 10 the player finds him, and crosses out the last one. Facts such as "men.3" say who is crossed out.
/// </summary>
internal static class Crew
{
    /// <summary>Twelve men on eleven lines, because Dyer had never asked what the two mechanics were called.</summary>
    public static readonly string[] Men = ["Lake", "Atwood", "Carroll", "Moulton", "Gedney", "Fowler", "Mills", "Boudreau", "Orrendorf", "Watkins", "Two mechanics"];
    public const int Gedney = 4; public const string Counted = "men.counted", Found = "men.4";
    /// <summary>The page exists from the graves on, wherever Dyer has the book.</summary>
    public static bool Known(World world) => world.Chapter.Number is 7 or 8 or 9 or 10 or 12 || world.Chapter.Number == 6 && world.Facts.Contains(Counted);
    public static bool Out(World world, int man) => world.Facts.Contains($"men.{man}") || (man == Gedney ? world.Chapter.Number > 10 : world.Chapter.Number > 6);
    /// <summary>All that can be crossed out now is crossed out.</summary>
    public static bool Done(World world, bool gedney) => gedney ? Out(world, Gedney) : Enumerable.Range(0, Men.Length).All(i => i == Gedney || Out(world, i));

    /// <summary>Write the page. A hand crosses out <paramref name="fresh"/>, everything else is there already.</summary>
    public static Action<Sheet> Page(World world, int fresh)
    {
        bool[] gone = [.. Men.Select((_, i) => Out(world, i))]; bool all = Done(world, false); return sheet =>
        {
            Pages.Head(sheet, false); sheet.Write("With Lake", Pages.Hand, 96, 180, 84, 1000, strong: 1.1f, pace: 0, slope: -.012f);
            for (int i = 0; i < Men.Length; i++) sheet.Write(Men[i], Pages.Hand, 106, Notebook.First + i * Notebook.Step, Notebook.Size, 1080, pace: 0, line: 1.2f);
            sheet.Write("I had to ask what they were called.", Pages.Hand, 150, Notebook.First + Men.Length * Notebook.Step - 14, 44, 470, strong: .85f, pace: 0, line: 1.1f);
            for (int i = 0; i < Men.Length; i++) if (gone[i] && i != fresh) Cross(sheet, i, 0); if (fresh >= 0 && gone[fresh]) Cross(sheet, fresh, .5f);
            float y = Notebook.First + Gedney * Notebook.Step, x = 136 + Pages.Width(Men[Gedney]);
            if (gone[Gedney]) { if (fresh == Gedney) sheet.Wait(.8f); sheet.Write("and Juno", Pages.Hand, x, y, Notebook.Size, 700, pace: fresh == Gedney ? .07f : 0, line: 1.2f); }
            else if (all) { if (fresh >= 0) sheet.Wait(.9f); sheet.Write("?", Pages.Hand, x, y, Notebook.Size, 200, strong: 1.1f, pace: fresh >= 0 ? .5f : 0, line: 1.2f); }
        };
    }
    // No two of them are alike: a slow line, a little lower or steeper each time.
    private static void Cross(Sheet sheet, int man, float pace)
    {
        float y = Notebook.First + man * Notebook.Step + 40, wide = Pages.Width(Men[man]), lean = Sheet.Noise(man * 3.7f, 2) * 16 - 8; sheet.Line([new(92, y + lean), new(106 + wide * .5f, y - lean * .3f + 3), new(124 + wide, y - lean)], 6, strong: 1.05f, pace: pace, shake: 3);
    }
}
