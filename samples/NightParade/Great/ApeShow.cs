using System.Numerics;
using Mantis.Rendering;

namespace MantisProject.Great;

/// <summary>
/// The ape on the turntable: "ape" alone, and "ape-NAME" as a strip of moments in one move, from right to left as it looks at you.
/// </summary>
internal static class ApeShow
{
    private static readonly Dictionary<string, (Mood Mood, Blow? Blow, int Until, int[] At)> Moves = new()
    {
        ["laugh"] = (Mood.Laugh, null, 105, [2, 12, 20, 30, 45, 60, 92, 104]), ["hook"] = (Mood.Attack, Blow.HookRight, 0, [4, 14, 26, 34, 38, 42, 46, 60]), ["slam"] = (Mood.Attack, Blow.Slam, 0, [6, 20, 40, 49, 53, 57, 66, 95]),
        ["grab"] = (Mood.Attack, Blow.Grab, 0, [6, 18, 34, 41, 45, 50, 58, 80]), ["leap"] = (Mood.Attack, Blow.Leap, 0, [10, 28, 36, 42, 50, 60, 68, 82]), ["throw"] = (Mood.Attack, Blow.Throw, 0, [8, 17, 30, 44, 49, 54, 60, 76]),
        ["whole"] = (Mood.Attack, Ape.WholeRight, 0, [8, 20, 32, 46, 55, 59, 66, 92]), ["ends"] = (Mood.Fall, null, 9999, [3, 10, 20, 30, 42, 54, 66, 79]), ["calm"] = (Mood.Stalk, null, 0, [44, 50, 56, 62, 70, 78, 86, 100]),
        ["stalk"] = (Mood.Stalk, null, 0, [4, 9, 14, 19, 24, 29, 34, 39]), ["run"] = (Mood.Approach, null, 0, [20, 24, 28, 32, 36, 40, 44, 48]), ["reel"] = (Mood.Reel, null, 64, [2, 5, 9, 14, 22, 34, 48, 62]),
        ["fall"] = (Mood.Fall, null, 120, [3, 8, 14, 22, 40, 80, 110, 119]), ["kneel"] = (Mood.Kneel, null, 0, [3, 10, 20, 32, 46, 62, 90, 130]), ["dead"] = (Mood.Dead, null, 0, [3, 10, 18, 26, 36, 50, 80, 130]), ["perch"] = (Mood.Perch, null, 0, [4, 16, 30, 46, 60, 66, 74, 88]), ["rest"] = (Mood.Rest, null, 0, [40, 60, 80, 100, 120, 140, 160, 180]), ["harried"] = (Mood.Harried, null, 130, [4, 12, 20, 30, 45, 60, 75, 90]), ["stuck"] = (Mood.Stuck, null, 230, [3, 10, 20, 32, 46, 60, 90, 130])
    };

    public static void Show()
    {
        MantisProject.Show.Add("ape-count", _ => { Console.Error.WriteLine(ApeLook.Count()); throw new OperationCanceledException("counted"); });
        MantisProject.Show.Add("ape", canvas => Strip(canvas, (Mood.Stalk, null, 0, [60]), 0, new(0, 0, 1)));
        // Each of the three models, to compare them where one takes over from the other.
        for (int i = 0; i < 3; i++) { int level = i; MantisProject.Show.Add("ape-level" + i, canvas => Strip(canvas, (Mood.Stalk, null, 0, [60]), level, new(0, 0, 1))); }
        // As the hunter sees it, with the lantern in the left hand.
        foreach (var (name, move) in Moves) { var m = move; MantisProject.Show.Add("ape-lamp-" + name, canvas => { Lantern(canvas); Strip(canvas, m with { At = [m.At[int.TryParse(Environment.GetEnvironmentVariable("NIGHT_MOMENT"), out int n) ? n : 3]] }, 0, new(0, 0, 1)); }); }
        // From the side, and with "+" from the front.
        foreach (var (name, move) in Moves) { var m = move; MantisProject.Show.Add("ape-" + name, canvas => Strip(canvas, m, 1, new(1, 0, 0))); MantisProject.Show.Add("ape-" + name + "+", canvas => Strip(canvas, m, 1, new(0, 0, 1))); }
    }

    private static void Lantern(Canvas canvas)
    {
        var right = Vector3.Normalize(Vector3.Cross(canvas.Front, Vector3.UnitY)); canvas.Lights.Add(LocalLight.Point(canvas.Eye - right * .62f + new Vector3(0, -.65f, 0) + canvas.Front * .1f, new Vector3(1, .62f, .3f) * .42f, 12, shadows: true) with { Scatter = .5f });
    }

    private static (Ape Ape, SkinPose?[] Poses)[]? _strip;
    private static void Strip(Canvas canvas, (Mood Mood, Blow? Blow, int Until, int[] At) move, int level, Vector3 facing)
    {
        // Each moment is an ape of its own that has lived so many ticks. They stand on the same spot of the valley and are drawn apart, four in a row.
        _strip ??= [.. move.At.Select(ticks =>
        {
            var game = new ProjectGame(); game.Reset(); game.Hour = 21; var ape = game.Ape; var at = Ground.On(Valley.Den); game.Hunter.Feet = Ground.On(at + facing * 3.2f); ape.Place(at, facing, Mood.Stalk);
            for (int i = 0; i < 40; i++) ape.Study(Mood.Stalk, null, i, 0);
            ape.Place(at, facing, Mood.Stalk); for (int i = 0; i < 20; i++) ape.Study(Mood.Rest == move.Mood ? Mood.Rest : Mood.Perch, null, 70, 0);
            if (move.Until == 9999) ape.Pretend(3, true); else if (move.At[0] == 44) ape.Pretend(0, false);
            for (int i = 1; i <= ticks; i++) ape.Study(move.Mood, move.Blow, i, move.Until); return (ape, new SkinPose?[3]);
        })];
        var ground = Ground.On(Valley.Den);
        for (int i = 0; i < _strip.Length; i++)
        {
            var (ape, poses) = _strip[i]; bool one = _strip.Length == 1; var place = one ? Ground.On(Valley.Den) - ape.Feet : new Vector3((i % 4 - 1.5f) * 3.7f - (facing.X > 0 ? 1 : 0), i < 4 ? 3.3f : 0, 0);
            if (!one && i % 4 == 0 && i < 4) canvas.Box(new(16, .06f, 3), new(0, place.Y - .03f, 0), Canvas.Dim); ApeLook.Draw(canvas, ape, poses, level, place - ground);
        }
    }
}
