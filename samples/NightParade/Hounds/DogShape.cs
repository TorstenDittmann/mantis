using System.Numerics;

namespace MantisProject.Hounds;

/// <summary>Draws the hunter's dog, and puts it on the turntable: show:dog, or an act such as show:dog-track.</summary>
internal static class DogShape
{
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<DogMotion, DogSight> Sights = [];

    public static void Draw(Canvas canvas, Dog dog)
    {
        if (canvas.Sees(dog.Feet, 1, 160)) Sights.GetValue(dog.Motion, m => new(m)).Draw(canvas.Scene, canvas.Eye, canvas.Blend);
    }

    public static void Shows()
    {
        Marks.Shows(); Finds.Shows(); Crow.Shows(); Add("dog", null, 0); Add("dog-walk", null, 1.1f); Add("dog-trot", null, 2.6f); Add("dog-run", null, 8);
        foreach (string act in (string[])["track", "point", "lost", "wait", "petted", "stroked", "bark", "growl", "hang", "hurt", "lick", "sit", "lie", "sleep", "shake", "listen", "howl", "caught"]) Add("dog-" + act, act, act == "track" ? 1.6f : 0);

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
