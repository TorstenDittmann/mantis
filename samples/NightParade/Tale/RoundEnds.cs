using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Tale;

/// <summary>
/// How those fall who come out of the dark in the last fight, each in its own way, as things do that were alive only for a night. Under a basket was nobody: the clothes drop empty, and the basket hangs in the air a moment longer
/// before it notices. Whoever came from the pond runs out into a puddle. A doll rocks and looks at you once more. An umbrella shuts its eye, jumps a last time, closes, and tips over backwards. All of it stays where it fell.
/// </summary>
internal static class RoundEnds
{
    /// <summary>In how many ticks. Until then <see cref="Parade.Walker.Fell"/> is only the time that has passed.</summary>
    public const int Takes = 64;
    /// <summary>Whether this kind has an end of its own. The others simply go over.</summary>
    public static bool Own(Parade.Kind kind) => kind is Parade.Kind.Person or Parade.Kind.Wet or Parade.Kind.Doll or Parade.Kind.Kasa;
    /// <summary>What one hears, at which tick.</summary>
    public static (string Cue, float Loud) Heard(Parade.Kind kind, int tick) => (kind, tick) switch
    {
        (Parade.Kind.Person, 20) or (Parade.Kind.Wet, 24) => ("cloth", .8f), (Parade.Kind.Person, 45) => ("wood", .55f), (Parade.Kind.Person, 57) => ("wood", .25f),
        (Parade.Kind.Wet, 18) => ("wade", 1), (Parade.Kind.Doll, 15) => ("cloth", .4f), (Parade.Kind.Doll, 44) => ("cloth", 1),
        (Parade.Kind.Kasa, 32) => ("geta", .8f), (Parade.Kind.Kasa, 36) => ("paper", .8f), (Parade.Kind.Kasa, 52) => ("wood", 1), (Parade.Kind.Kasa, 59) => ("wood", .35f), _ => ("", 0)
    };

    private static float Part(float t, float from, float to) => Math.Clamp((t - from) / (to - from), 0, 1);
    private static float Over(float t, float from, float hits, float back) { float k = Part(t, from, hits), b = Part(t, hits, Takes); return k * k - back * 4 * b * (1 - b) * (1 - b); }

    /// <summary>How far the body has dropped out of its clothes, 1 all the way.</summary>
    public static float Drops(float fell) { float k = Part(fell * Takes, 4, 22); return k * k; }
    /// <summary>The basket over nobody: how high it is of all it was, how far it has tipped, and how far it has rolled.</summary>
    public static (float High, float Tips, float Rolls) Basket(float fell)
    {
        float t = fell * Takes; if (t < 16) return (1, 0, 0); float falls = Part(t, 16, 45), jumps = Part(t, 45, 57); return (1 - falls * falls + .07f * 4 * jumps * (1 - jumps), Easing.Smooth(Part(t, 43, 62)), Easing.OutQuad(Part(t, 45, 64)));
    }
    /// <summary>A doll has no feet: it rocks once to each side before it stays down. And how much of its face is still yours.</summary>
    public static (float Leans, float Looks) Doll(float fell) { float t = fell * Takes; if (t <= 0) return default; return (.55f * Sin(Part(t, 0, 30) * Tau) * (1 - .3f * Part(t, 0, 30)) + 1.45f * Over(t, 28, 44, .14f), Part(t, 2, 10) * (1 - Part(t, 50, 63))); }
    /// <summary>The umbrella: how high its last jump is, how wide open it still is, how far it lies.</summary>
    public static (float Lifts, float Open, float Lies) Kasa(float fell) { float t = fell * Takes, j = Part(t, 14, 32); return (.34f * 4 * j * (1 - j), 1 - .42f * Easing.Smooth(Part(t, 30, 42)), Over(t, 36, 52, .10f)); }

    // Clothes without anybody: low, in long soft folds from where the belt was, and a sleeve to each side.
    private static House Heap(string id, Look look, Vector3 paint) => new(id, (m, _, _) => m.Sheet(look, (u, v) =>
    {
        float a = u * Tau; float sleeve(float to, float narrow) { float off = IEEERemainder(a - to, Tau) / narrow; return Exp(-off * off); }
        float wide = .33f + .03f * Sin(a * 3 + .7f) + .014f * Sin(a * 7) + .30f * sleeve(.25f, .26f) + .27f * sleeve(PI + .5f, .28f) + .20f * sleeve(-PI / 2, .62f), folds = .024f * Sin(a * 9 + 5 * v) + .016f * Sin(a * 17 - 7 * v + 1);
        float up = .15f * Pow(1 - v, 1.3f) * (1 + .35f * Sin(a * 2 + 1)) + (folds + .040f) * Sin(PI * Min(1, v * 1.04f)) + .012f * (1 - v); return new(Cos(a) * wide * v, up, Sin(a) * wide * v);
    }, 72, 14, Vector3.UnitY, (u, v) => new(u * 1.6f, v * .5f), (u, v) => new(paint * (.72f + .45f * Maker.Dice((int)(u * 14), 4431)) * (1 - .35f * (1 - v)), 1)), .8f);
    private static readonly House Robe = Heap("round-robe", Looks.Hemp, new(.62f, .52f, .44f)), Soaked = Heap("round-soaked", Looks.Indigo, new(.95f, 1.2f, 1.25f));
    /// <summary>Has them made beside the game, as soon as the fight begins.</summary>
    public static void Ready() { Robe.Beside(); Soaked.Beside(); }

    // A flat run of water with a few tongues, thin at its rim. One wide in all.
    private static readonly Mesh Water = Puddle();
    private static Mesh Puddle()
    {
        const int Round = 48; var v = new List<Vertex> { new(Vector3.Zero, Vector3.UnitY, Vector4.One, default) }; var f = new List<uint>();
        for (int i = 0; i < Round; i++) { float a = i * Tau / Round, r = .42f + .06f * Sin(a * 2 + 1) + .022f * Sin(a * 5) + .010f * Sin(a * 9 + 2); v.Add(new(new(Cos(a) * r, 0, Sin(a) * r), Vector3.UnitY, Vector4.One, default)); f.AddRange([0, (uint)((i + 1) % Round) + 1, (uint)i + 1]); }
        return new([.. v], [.. f]) { Material = new(new(.030f, .046f, .070f, 1), 0, .24f) };
    }

    // It lies on the ground as the ground is there.
    private static Matrix4x4 Lies(Vector3 at, float turn, Vector3 size, float above)
    {
        const float d = .45f; at = Ground.On(at); float x = (Ground.Height(at.X + d, at.Z) - Ground.Height(at.X - d, at.Z)) / (2 * d), z = (Ground.Height(at.X, at.Z + d) - Ground.Height(at.X, at.Z - d)) / (2 * d); var up = Vector3.Normalize(new(-x, 1, -z)); var ahead = Vector3.Normalize(Vector3.Cross(Vector3.UnitX, up)); var side = Vector3.Cross(up, ahead); var on = at + up * above;
        return Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(turn) * new Matrix4x4(side.X, side.Y, side.Z, 0, up.X, up.Y, up.Z, 0, ahead.X, ahead.Y, ahead.Z, 0, on.X, on.Y, on.Z, 1);
    }
    /// <summary>What is left of somebody: the clothes, and water under those from the pond.</summary>
    public static void Left(Canvas canvas, Parade.Walker a, Vector3 feet, float fell)
    {
        float t = fell * Takes, grown = Easing.OutQuad(Part(t, 9, 24)); if (grown <= 0) return; bool wet = a.Kind == Parade.Kind.Wet; float turn = a.Seed * 2.4f, falls = 1 + .9f * (1 - Part(t, 16, 34));
        if (wet) { float runs = Easing.OutQuad(Part(t, 14, Takes)); canvas.Scene.Batches.Add(new(Water, [new(Lies(feet, turn, new(.4f + 1.05f * runs), .012f), Vector4.One)]) { Passes = RenderPass.Color, Id = "round-water" }); }
        (wet ? Soaked : Robe).Draw(canvas, Lies(feet, turn, new(.35f + .65f * grown, grown * falls, .35f + .65f * grown), .004f), moves: true, copy: a.Seed);
    }
}
