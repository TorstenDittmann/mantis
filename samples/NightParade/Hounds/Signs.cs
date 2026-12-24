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
        foreach (var (at, size) in game.Trail.Blood)
            if (Far(at, game.Hunter.Feet) < 34 && game.Chapter > Chapter.Clearing) canvas.Box(new(size * 1.6f, .012f, size), at + new Vector3(0, .012f, 0), Canvas.Red, at.X * 7);
        if (game.Chapter < Chapter.Trail) return;
        foreach (var s in game.Trail.Signs)
        {
            if (Far(s.At, game.Hunter.Feet) > 45) continue;
            var p = s.At; Vector3 U(float x, float y, float z) => Ground.On(p + new Vector3(x, 0, z), y);
            void Print(float x, float z, float turn) { var q = U(x, .015f, z); canvas.Box(new(.2f, .015f, .4f), q, Canvas.Dim, turn); foreach (int k in (int[])[-1, 0, 1]) canvas.Box(new(.06f, .015f, .14f), q + Vector3.Transform(new(.08f * k, .002f, -.26f), Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn)), Canvas.Dim, turn); }
            switch (s.Look)
            {
                case "blood": for (int i = 0; i < 9; i++) canvas.Box(new(.3f + .2f * SeededNoise.At(i, 1), .015f, .26f), U(.5f * MathF.Sin(i * 2.4f) * i / 9, .014f + .0004f * i, .5f * MathF.Cos(i * 2.4f) * i / 9), Canvas.Red, i); Print(.6f, -.4f, .3f); break;
                case "branch": canvas.Limb(U(0, 2.4f, 0), U(1.3f, .1f, .5f), .1f, Canvas.Wood); canvas.Limb(U(-.9f, 3, .1f), U(0, 2.4f, 0), .12f, Canvas.Wood); canvas.Limb(U(-.9f, 0, .1f), U(-.9f, 5, .1f), .16f, Canvas.Wood); break;
                case "ford": Print(0, .2f, 0); Print(.4f, -.7f, 0); break;
                case "stones": for (int i = 0; i < 5; i++) canvas.Ball(Matrix4x4.CreateScale(.32f, .2f, .28f) * Matrix4x4.CreateTranslation(U(-1.6f + i * .8f, .06f, (i % 2) * .5f)), new(.11f, .115f, .125f, 1)); break;
                case "jar": canvas.Limb(U(0, .22f, 0), U(0, .34f, 0), .22f, Canvas.Pale); canvas.Limb(U(0, .5f, 0), U(0, .62f, 0), .08f, Canvas.Pale); canvas.Box(new(.6f, .06f, .6f), U(0, .02f, 0), Canvas.Wood); break;
                case "back": for (int i = 0; i < 4; i++) { Print(1 + i * .8f, .3f + .25f * (i % 2), 1.4f); Print(1.4f + i * .8f, .5f + .25f * (i % 2), 1.4f + MathF.PI); } break;
                case "camp": for (int i = 0; i < 3; i++) canvas.Lit(Matrix4x4.CreateScale(.1f, .012f, .3f) * Matrix4x4.CreateRotationY(.3f * i) * Matrix4x4.CreateTranslation(Ground.On(Valley.Camp + new Vector3(-.65f + i * .2f, 0, -.4f), .45f))); break;
                case "Hihi0": canvas.Limb(U(0, 0, 0), U(0, 1.6f, 0), .05f, Canvas.Wood); canvas.Limb(U(0, 1.3f, 0), U(0, 1.55f, 0), .16f, Canvas.Paper); canvas.Limb(U(-.35f, 1.35f, 0), U(.35f, 1.35f, 0), .06f, Canvas.Paper); canvas.Ball(U(0, 1.85f, 0), .17f, Canvas.Paper); Print(0, 1.6f, 0); Print(.4f, 1.7f, 0); break;
                case "Hihi1": canvas.Limb(U(0, 0, 0), U(0, 6, 0), .3f, Canvas.Wood); for (int i = 0; i < 6; i++) canvas.Box(new(.05f, .32f, .05f), U(-.2f + .08f * i, 2.35f - .03f * (i % 3), .3f), Canvas.Paper); break;
                case "Hihi2": for (int i = 0; i < 9; i++) Print(1.2f * MathF.Sin(i * .7f), 1.2f * MathF.Cos(i * .7f), i * .7f + 1.57f); canvas.Box(new(.7f, .06f, .7f), U(0, .06f, 0), Canvas.Paper); canvas.Limb(U(0, .1f, 0), U(0, .22f, 0), .16f, Canvas.Paper); break;
                case "Hihi3": canvas.Limb(U(0, 0, 0), U(0, 1.5f, 0), .06f, Canvas.Wood); canvas.Box(new(.34f, .46f, .06f), U(0, 1.6f, .06f), Canvas.Paper, 0, .1f); canvas.Box(new(.2f, .07f, .02f), U(0, 1.47f, .11f), Canvas.Red, 0, .1f); foreach (int k in (int[])[-1, 1]) canvas.Box(new(.08f, .04f, .02f), U(.08f * k, 1.68f, .11f), Canvas.Dim); break;
                case "Satori0": for (int i = 0; i < 5; i++) { float x = -1.6f + .8f * i; canvas.Limb(U(x, 0, 0), U(x + .1f, .5f, 0), .025f, Canvas.Wood); canvas.Limb(U(x + .1f, .5f, 0), U(x + .45f, .04f, 0), .012f, Canvas.Paper); Print(x + .3f, .8f - (i % 2) * 1.5f, 1.57f); } break;
                case "Satori1": Print(-.25f, 0, 3.14f); Print(.25f, .05f, 3.14f); break;
                case "Satori2": canvas.Box(new(1.6f, .03f, 1.6f), U(0, .03f, 0), Canvas.Wood, .2f); for (int i = 0; i < 7; i++) Print(1.3f * MathF.Sin(i * .5f), 1.3f * MathF.Cos(i * .5f), i * .5f + 1.57f); break;
                case "Satori3": for (int i = 0; i < 9; i++) canvas.Box(new(.1f, .03f, .06f), U(.25f * MathF.Sin(i * 2f), .03f, .25f * MathF.Cos(i * 1.7f)), Canvas.Wood, i); Print(0, 0, .2f); Print(.3f, .5f, 1); break;
                case "Sarugami0": canvas.Limb(U(-.6f, .05f, 0), U(.5f, .06f, .3f), .05f, Canvas.Paper); canvas.Limb(U(.5f, .06f, .3f), U(.7f, .05f, -.3f), .05f, Canvas.Paper); for (int i = 0; i < 14; i++) canvas.Box(new(.03f, .02f, .05f), U(.5f * MathF.Sin(i * 2.4f), .02f, .5f * MathF.Cos(i * 1.9f)), Canvas.Paper, i); Print(.1f, -.5f, .4f); break;
                case "Sarugami1": canvas.Limb(U(0, 0, 0), U(0, .55f, 0), .22f, Canvas.Pale); canvas.Box(new(.8f, .1f, .8f), U(0, .04f, 0), Canvas.Pale); for (int i = 0; i < 8; i++) Print(3.4f * MathF.Sin(i * .5f + 1), 3.4f * MathF.Cos(i * .5f + 1), i * .5f + 2.57f); break;
                case "Sarugami2": canvas.Limb(U(-1.2f, .1f, 0), U(1.2f, .14f, .2f), .14f, Canvas.Wood); for (int i = 0; i < 7; i++) canvas.Box(new(.16f, .1f, .03f), U(-.9f + .3f * i, .3f, .03f * i), new(.6f, .05f, .04f, 1)); break;
                case "Sarugami3": for (int i = 0; i < 3; i++) { Print(-2.4f + i * .5f, .3f * (i % 2), 1.57f); Print(1.2f + i * .5f, -1.4f + .3f * (i % 2), 1.57f); } break;
            }
        }
    }
}
