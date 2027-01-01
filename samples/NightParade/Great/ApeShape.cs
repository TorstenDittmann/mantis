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

    private static readonly string[] Names = ["bride-first", "bride-second", "bride-third", "bride-fourth"];
    private static bool _asked;
    /// <summary>While the hunter is still in the den somebody else dresses them, so that they are there when it kneels.</summary>
    public static void Dress() { if (_asked || OperatingSystem.IsBrowser()) return; _asked = true; Backstage.Run(() => { foreach (var piece in Folk.People.Ahead([.. Names.Select(n => (n, Folk.Likeness.Kind.Out, false))])) piece(); }); }

    /// <summary>As many as the autumns it has had. They come past you out of the dark, turn round beside it and do not come closer. The oldest speaks.</summary>
    public static void Brides(Canvas canvas, ProjectGame game)
    {
        var back = game.KneltTo; var eyes = canvas.Eye; string? says = game.VoiceTicks > 0 && game.Voice.Contains("says the oldest bride") ? game.Voice : null;
        for (int i = 0; i < 4; i++)
        {
            float since = game.Chapter == Chapter.Judge ? game.Since + canvas.Blend + 40 - 14 * i : 1e4f, t = Easing.Smooth(since / 200f), side = (i % 2 * 2 - 1) * (1.9f + i / 2 * 1.05f);
            Vector3 At(float k) => Ground.On(Ground.Walk(game.Knelt + back * (1.2f + 6 * (1 - k)), Right(back) * (side * (1 + .25f * (1 - k))) - back * (.9f + i / 2 * .5f), .3f));
            var at = At(t); var goes = Flat(At(Easing.Smooth((since + 4) / 200f)) - at); bool there = since > 186 || Length(goes) < .004f;
            Folk.People.Draw(canvas, new(Names[i], at, there ? Unit(Flat(eyes - at)) : Unit(goes), since > 120 ? eyes : null, Says: i == 0 ? says : null, Since: (520 - game.VoiceTicks) / 60f, Still: .6f, Bow: .05f));
        }
    }
}
