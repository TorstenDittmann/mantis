using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>The grey dog.</summary>
internal static class DogShape
{
    public static void Draw(Canvas canvas, Dog dog)
    {
        var at = canvas.Between(dog.Before, dog.Feet); var way = Vector3.Normalize(Vector3.Lerp(dog.AheadBefore == default ? dog.Ahead : dog.AheadBefore, dog.Ahead, canvas.Blend)); var side = Right(way);
        bool sit = dog.Mood is Dogs.Sit or Dogs.Point;
        float gait = dog.Gait * 5.5f; var c = Canvas.Pale * 1.05f; c.W = 1;
        Vector3 P(float x, float y, float z) => at + side * x + way * z + new Vector3(0, y, 0);
        float hip = sit ? .3f : .52f;
        canvas.Limb(P(0, hip, -.3f), P(0, .56f, .26f), .15f, c);
        canvas.Limb(P(0, .62f, .3f), P(0, .78f - .5f * dog.Low, .46f), .1f, c);
        var skull = P(0, .84f - .62f * dog.Low, .52f);
        canvas.Limb(skull, skull + way * .2f - new Vector3(0, .05f, 0), .09f, c, .6f);
        foreach (int s in (int[])[-1, 1]) canvas.Box(new(.05f, .12f, .03f), skull + side * .07f * s + new Vector3(0, .12f, -.0f), c);
        canvas.Limb(P(0, hip + .08f, -.42f), P(.06f * MathF.Sin(canvas.Time * 9), hip + .34f, -.58f), .045f, c);
        for (int i = 0; i < 4; i++)
        {
            float z = i < 2 ? .22f : -.28f, x = i % 2 == 0 ? .09f : -.09f, swing = MathF.Sin(gait + (i is 0 or 3 ? 0 : MathF.PI)) * .16f * Math.Clamp(Far(dog.Before, dog.Feet) * 30, 0, 1);
            canvas.Limb(P(x, i < 2 ? .5f : hip, z), P(x, .05f + MathF.Max(0, swing) * .4f, z + swing + (sit && i > 1 ? .12f : 0)), .05f, dog.Mood == Dogs.Hurt && i == 0 ? Canvas.Red : c, .8f);
        }
    }
}
