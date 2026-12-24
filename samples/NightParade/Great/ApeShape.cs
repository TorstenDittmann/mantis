using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>The grey ape, and the brides it has kept.</summary>
internal static class ApeShape
{
    public static void Draw(Canvas canvas, Ape ape)
    {
        Bone At(Part p) => new(canvas.Between(ape.Before[(int)p].A, ape.Body[(int)p].A), canvas.Between(ape.Before[(int)p].B, ape.Body[(int)p].B), ape.Body[(int)p].Radius);
        // Not a grey giant with a number over its head: what is cut turns red.
        Vector4 Color(Part p, Vector4 c) => Vector4.Lerp(c, Canvas.Red, Math.Clamp(ape.Hurt[(int)p] / 80, 0, .8f));
        foreach (Part p in Enum.GetValues<Part>())
        {
            if (p == Part.Head) continue;
            var b = At(p);
            canvas.Limb(b.A, b.B, b.Radius, Color(p, Canvas.Skin), p is Part.ForeL or Part.ForeR ? 1.12f : 1);
        }
        var head = At(Part.Head);
        var face = Vector3.Normalize(head.B - head.A); var side = Vector3.Normalize(Vector3.Cross(face, Vector3.UnitY)); var top = Vector3.Cross(side, face);
        canvas.Limb(head.A, head.B, .24f, Color(Part.Head, Canvas.Skin)); canvas.Limb(head.B - top * .08f, head.B + face * .16f - top * .1f, .15f, Color(Part.Head, Canvas.Pale));
        float laugh = ape.Mood == Mood.Laugh ? 1 : 0, open = ape.Mood is Mood.Laugh or Mood.Hold || ape.Threat is > .1f and < .6f ? .1f : 0;
        canvas.Limb(head.B + face * .03f - top * (.2f + open), head.B + face * .17f - top * (.2f + open), .1f, Canvas.Dim);
        if (laugh > 0) canvas.Limb(head.B + face * .2f + top * .02f, head.B + face * .13f + top * .19f, .13f, Canvas.Pale);
        else if (ape.Mood is not (Mood.Dead or Mood.Rest))
            foreach (int s in (int[])[-1, 1]) canvas.Glow(Matrix4x4.CreateScale(ape.Mood is Mood.Kneel or Mood.Dead ? .02f : ape.Fury > 0 || ape.Rage ? .05f : .036f) * Matrix4x4.CreateTranslation(head.B + face * .19f + top * .075f + side * .095f * s));
        if (ape.Mood == Mood.Stuck) canvas.Lit(Matrix4x4.CreateScale(.16f, .42f, .02f) * Canvas.Upright(top) * Matrix4x4.CreateTranslation(ape.Heart + ape.Ahead * .5f + new Vector3(0, .1f, 0)));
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
