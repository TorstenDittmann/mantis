using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>What lies on the trail of the ape.</summary>
internal static class Signs
{
    public static void Draw(Canvas canvas, ProjectGame game)
    {
        if (game.Chapter > Chapter.Clearing) Marks.Of(game.Trail).Draw(canvas);
        if (game.Chapter < Chapter.Trail) return;
        foreach (var s in game.Trail.Signs)
        {
            if (Far(s.At, game.Hunter.Feet) > 45) continue;
            var p = s.At; Vector3 U(float x, float y, float z) => Ground.On(p + new Vector3(x, 0, z), y);
            switch (s.Look)
            {
                case "branch": canvas.Limb(U(0, 2.4f, 0), U(1.3f, .1f, .5f), .1f, Canvas.Wood); canvas.Limb(U(-.9f, 3, .1f), U(0, 2.4f, 0), .12f, Canvas.Wood); canvas.Limb(U(-.9f, 0, .1f), U(-.9f, 5, .1f), .16f, Canvas.Wood); break;
                case "stones": for (int i = 0; i < 5; i++) canvas.Ball(Matrix4x4.CreateScale(.32f, .2f, .28f) * Matrix4x4.CreateTranslation(U(-1.6f + i * .8f, .06f, (i % 2) * .5f)), new(.11f, .115f, .125f, 1)); break;
                case "jar": canvas.Limb(U(0, .22f, 0), U(0, .34f, 0), .22f, Canvas.Pale); canvas.Limb(U(0, .5f, 0), U(0, .62f, 0), .08f, Canvas.Pale); canvas.Box(new(.6f, .06f, .6f), U(0, .02f, 0), Canvas.Wood); break;
                case "camp": for (int i = 0; i < 3; i++) canvas.Lit(Matrix4x4.CreateScale(.1f, .012f, .3f) * Matrix4x4.CreateRotationY(.3f * i) * Matrix4x4.CreateTranslation(Ground.On(Valley.Camp + new Vector3(-.65f + i * .2f, 0, -.4f), .45f))); break;
                case "Hihi0": canvas.Limb(U(0, 0, 0), U(0, 1.6f, 0), .05f, Canvas.Wood); canvas.Limb(U(0, 1.3f, 0), U(0, 1.55f, 0), .16f, Canvas.Paper); canvas.Limb(U(-.35f, 1.35f, 0), U(.35f, 1.35f, 0), .06f, Canvas.Paper); canvas.Ball(U(0, 1.85f, 0), .17f, Canvas.Paper); break;
                case "Hihi1": canvas.Limb(U(0, 0, 0), U(0, 6, 0), .3f, Canvas.Wood); for (int i = 0; i < 6; i++) canvas.Box(new(.05f, .32f, .05f), U(-.2f + .08f * i, 2.35f - .03f * (i % 3), .3f), Canvas.Paper); break;
                case "Hihi2": canvas.Box(new(.7f, .06f, .7f), U(0, .06f, 0), Canvas.Paper); canvas.Limb(U(0, .1f, 0), U(0, .22f, 0), .16f, Canvas.Paper); break;
                case "Hihi3": canvas.Limb(U(0, 0, 0), U(0, 1.5f, 0), .06f, Canvas.Wood); canvas.Box(new(.34f, .46f, .06f), U(0, 1.6f, .06f), Canvas.Paper, 0, .1f); canvas.Box(new(.2f, .07f, .02f), U(0, 1.47f, .11f), Canvas.Red, 0, .1f); foreach (int k in (int[])[-1, 1]) canvas.Box(new(.08f, .04f, .02f), U(.08f * k, 1.68f, .11f), Canvas.Dim); break;
                case "Satori0": for (int i = 0; i < 5; i++) { float x = -1.6f + .8f * i; canvas.Limb(U(x, 0, 0), U(x + .1f, .5f, 0), .025f, Canvas.Wood); canvas.Limb(U(x + .1f, .5f, 0), U(x + .45f, .04f, 0), .012f, Canvas.Paper); } break;
                case "Satori2": canvas.Box(new(1.6f, .03f, 1.6f), U(0, .03f, 0), Canvas.Wood, .2f); break;
                case "Satori3": for (int i = 0; i < 9; i++) canvas.Box(new(.1f, .03f, .06f), U(.25f * MathF.Sin(i * 2f), .03f, .25f * MathF.Cos(i * 1.7f)), Canvas.Wood, i); break;
                case "Sarugami0": canvas.Limb(U(-.6f, .05f, 0), U(.5f, .06f, .3f), .05f, Canvas.Paper); canvas.Limb(U(.5f, .06f, .3f), U(.7f, .05f, -.3f), .05f, Canvas.Paper); for (int i = 0; i < 14; i++) canvas.Box(new(.03f, .02f, .05f), U(.5f * MathF.Sin(i * 2.4f), .02f, .5f * MathF.Cos(i * 1.9f)), Canvas.Paper, i); break;
                case "Sarugami1": canvas.Limb(U(0, 0, 0), U(0, .55f, 0), .22f, Canvas.Pale); canvas.Box(new(.8f, .1f, .8f), U(0, .04f, 0), Canvas.Pale); break;
                case "Sarugami2": canvas.Limb(U(-1.2f, .1f, 0), U(1.2f, .14f, .2f), .14f, Canvas.Wood); for (int i = 0; i < 7; i++) canvas.Box(new(.16f, .1f, .03f), U(-.9f + .3f * i, .3f, .03f * i), new(.6f, .05f, .04f, 1)); break;
            }
        }
    }
}
