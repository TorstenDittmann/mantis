using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>The paper on the ape, and the brides it has kept.</summary>
internal static class ApeShape
{
    /// <summary>The paper with its name, on its breast.</summary>
    public static void Charm(Canvas canvas, Ape ape)
    {
        var a = canvas.Between(ape.Before[(int)Part.Chest].A, ape.Heart); var up = Vector3.Normalize(a - ape.Body[(int)Part.Belly].A);
        canvas.Lit(Matrix4x4.CreateScale(.16f, .42f, .02f) * Canvas.Upright(up) * Matrix4x4.CreateTranslation(a - up * .16f + ape.Ahead * .40f));
    }

    public static void Brides(Canvas canvas, ProjectGame game)
    {
        // As many as the autumns it has had. They stand and do not come closer.
        float t = game.Chapter == Chapter.Judge ? Easing.Smooth(game.Since / 170f) : 1;
        for (int i = 0; i < 4; i++)
        {
            var back = game.KneltTo; float side = (i % 2 * 2 - 1) * (1.9f + i / 2 * .8f);
            var at = Ground.On(Ground.Walk(game.Knelt + back * (1.2f + 6 * (1 - t)), Right(back) * side - back * (.9f + i / 2 * .5f), .3f));
            var way = Unit(Flat(game.Hunter.Feet - at));
            var c = new Vector4(.78f, .77f, .74f, 1);
            canvas.Pole(Matrix4x4.CreateScale(.24f, 1.2f, .2f) * Matrix4x4.CreateTranslation(at + new Vector3(0, .6f, 0)), c);
            canvas.Person(at, way, 0, c);
        }
    }
}
