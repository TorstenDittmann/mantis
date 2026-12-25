namespace MantisProject.Hounds;

/// <summary>What lies on the trail of the ape.</summary>
internal static class Signs
{
    public static void Draw(Canvas canvas, ProjectGame game)
    {
        game.Trail.Hind.Draw(canvas); if (game.Chapter == Chapter.Free && Tale.Bride.Waits(game)) return;
        if (game.Chapter > Chapter.Clearing) Marks.Of(game.Trail).Draw(canvas);
        if (game.Chapter < Chapter.Trail) return;
        game.Trail.Lies.Draw(canvas); game.Trail.Crows.Draw(canvas, game);
        foreach (var s in game.Trail.Signs) Finds.Draw(canvas, s);
        Finds.Along(canvas);
    }
}
