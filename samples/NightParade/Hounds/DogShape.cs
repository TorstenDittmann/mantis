using System.Numerics;

namespace MantisProject.Hounds;

/// <summary>Draws the hunter's dog, and puts it on the turntable: show:dog, or an act such as show:dog-track.</summary>
internal static class DogShape
{
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<DogMotion, DogSight> Sights = [];

    public static void Draw(Canvas canvas, Dog dog)
    {
        if (!canvas.Sees(dog.Feet, 1, 160)) return;
        // In the crown of the cedar the moon shines straight on it. Its coat is a little damp from the mist, or it would be white like a toy.
        var sight = Sights.GetValue(dog.Motion, m => new(m)); sight.Wet = dog.Mood == Dogs.Taken ? .15f : 0; sight.Draw(canvas.Scene, canvas.Eye, canvas.Blend);
    }

    public static void Shows()
    {
        Marks.Shows(); Finds.Shows(); Crow.Shows(); Add("dog", null, 0); Add("dog-walk", null, 1.1f); Add("dog-trot", null, 2.6f); Add("dog-run", null, 8);
        foreach (string act in (string[])["track", "point", "lost", "wait", "petted", "stroked", "bark", "growl", "hang", "hurt", "lick", "sit", "lie", "sleep", "shake", "listen", "howl", "taken", "harks", "tree"]) Add("dog-" + act, act, act == "track" ? 1.6f : 0);
        foreach (var act in Enum.GetValues<OtterAct>()) Otter(act);

        HindMotion? hind = null; HindSight? she = null; int steps = 0;
        Show.Add("hind", canvas => { hind ??= new(); she ??= new(hind); for (; steps <= canvas.Time * 60; steps++) hind.Tick(new(default, 0, 0, 1, 0, null), p => p with { Y = 0 }); she.Draw(canvas.Scene, canvas.Eye, 1); });
        static void Otter(OtterAct act)
        {
            OtterMotion? motion = null; OtterSight? sight = null; int done = 0; float pace = act == OtterAct.Runs ? 4.4f : act == OtterAct.Leads ? 1.9f : 0;
            Show.Add("otter-" + act.ToString().ToLowerInvariant(), canvas =>
            {
                motion ??= new(); sight ??= new(motion);
                for (; done <= canvas.Time * 60; done++) { float turn = pace * done / 60 / 1.2f; motion.Tick(pace == 0 ? default : new Vector3(-MathF.Cos(turn), 0, -MathF.Sin(turn)) * 1.2f, new(MathF.Sin(turn), 0, -MathF.Cos(turn)), act, done, p => p with { Y = 0 }); }
                sight.Draw(canvas.Scene, canvas.Eye, 1); if (act is OtterAct.Eats or OtterAct.Seen) Tale.Kawauso.End.Draw(canvas, motion.Food(1, Tale.Kawauso.Piece, .8f));
            });
        }
        static void Add(string name, string? act, float pace)
        {
            DogMotion? motion = null; DogSight? sight = null; int done = 0;
            Show.Add(name, canvas =>
            {
                motion ??= new(3); sight ??= new(motion);
                // It walks in a circle, so that it stays on the table.
                for (; done <= canvas.Time * 60; done++) { float turn = pace * done / 60 / 1.6f; motion.Tick(new(pace == 0 ? default : new Vector3(-MathF.Cos(turn), 0, -MathF.Sin(turn)) * 1.6f, turn, act, done), p => p with { Y = 0 }); }
                sight.Draw(canvas.Scene, canvas.Eye, 1);
            });
        }
    }
}
