using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject.Blade;

/// <summary>
/// The weight of a hit, for every foe in the same way: a body gives way to where the steel went, and swings back. What is soft gives way slowly and far, what is hard only trembles, and a heavy cut moves it more than twice as far.
/// Only the picture knows it: it leans everything that a foe has just drawn, about its feet. A foe that already bends by itself says so with <see cref="Foe.Recoils"/>.
/// </summary>
internal static class Give
{
    /// <summary>For how many ticks a blow is still seen in the body.</summary>
    public const float Lasts = 44;

    /// <summary>How far it has given way after so many ticks, from 0 to 1 and a little back over the middle.</summary>
    public static float Way(float age, bool hard)
    {
        if (age is < 0 or >= Lasts) return 0; float end = Math.Clamp((Lasts - age) / 10, 0, 1);
        return hard ? MathF.Exp(-age / 5f) * MathF.Cos(age * 1.25f) * end : Easing.OutQuad(MathF.Min(1, (age + .6f) / 5)) * MathF.Exp(-MathF.Max(0, age - 5) / 9) * MathF.Cos(MathF.Max(0, age - 5) * .13f) * end;
    }

    /// <summary>A long leaf, sharp at both ends and not quite even, one wide and one long.</summary>
    internal static readonly Mesh Gash = Torn();
    private static Mesh Torn()
    {
        const int Many = 12; var v = new List<Vertex>(); var f = new List<uint>();
        for (int i = 0; i <= Many; i++)
        {
            float t = i / (float)Many, broad = MathF.Pow(MathF.Sin(t * MathF.PI), .8f) * (.42f + .10f * MathF.Sin(i * 2.3f)), bend = .30f * (t - .5f) * (t - .5f);
            foreach (float x in new[] { -1f, 1f }) v.Add(new(new(bend + x * broad, t - .5f, 0), Vector3.UnitZ, Vector4.One, default));
            if (i > 0) { uint a = (uint)i * 2 - 2; f.AddRange([a, a + 1, a + 2, a + 2, a + 1, a + 3]); }
        }
        return new([.. v], [.. f]) { Material = new(Vector4.One, 0, 1, default(Vector3)) };
    }

    /// <summary>What the steel meets there, as the name of a sound: met-flesh, met-bone, or one for each <see cref="Coat"/> such as met-ice. A light cut is .7 strong and a heavy one 1.5.</summary>
    public static string Meets(Foe foe, int part) => foe.Wears(part) switch { Coat.None => foe.Hard(part) ? "met-bone" : "met-flesh", Coat.Mane => "met-hair", var coat => "met-" + coat.ToString().ToLowerInvariant() };

    /// <summary>A place as the bone sees it: to the right, up, and ahead of its beginning.</summary>
    public static Vector3 On(Foe foe, int part, Vector3 at) { var d = at - foe.Body[part].A; var ahead = Exact.Unit(Exact.Flat(foe.Ahead)); return new(Exact.Dot(d, Exact.Right(ahead)), d.Y, Exact.Dot(d, ahead)); }
    /// <summary>For how many ticks one sees where the blade went in.</summary>
    private const float Stays = 150;
    // The cut itself: one dark stroke in the colour of what runs out, along the way of the steel. It moves with the bone that was hit and closes slowly.
    private static void Mark(Canvas canvas, ProjectGame game, Foe foe)
    {
        var tilt = Tilt(canvas, game, foe);
        foreach (var b in game.Hunter.Blows)
        {
            if (b.Who != foe || b.Part < 0 || b.Part >= foe.Body.Length || !foe.Scars(b.Part)) continue; float age = game.Tick - b.Tick + canvas.Turns; if (age is < 0 or >= Stays) continue;
            // Whoever kneels down folds up, and a cut in a fold is not seen any more.
            float left = foe.Health > 0 ? 1 : 1 - age / 12; if (left <= 0) continue;
            var ahead = Vector3.Normalize(foe.Ahead with { Y = 0 }); var bone = foe.Body[b.Part].A; if (b.Part < foe.Before.Length) bone = canvas.Between(foe.Before[b.Part].A, bone); var at = bone + (Exact.Right(ahead) * b.On.X + ahead * b.On.Z) * .8f + new Vector3(0, b.On.Y, 0); if (tilt is { } gives) at = Vector3.Transform(at, gives);
            var seen = canvas.Eye - at; float far = seen.Length(); if (far is < .2f or > 12) continue; seen /= far; float closes = MathF.Sqrt(1 - age / Stays) * left, long_ = (b.Heavy ? .46f : .27f) * (b.Hard ? .55f : 1), wide = (b.Heavy ? .080f : .048f) * closes;
            // A torn edge, pale like bare canvas, and what is behind it. Without the edge a red cut is lost on a red robe.
            at += seen * MathF.Min(.35f, far * .20f); float fits = Math.Clamp((foe.Head.Y - foe.Feet.Y) / 3.2f, .42f, 1), slant = MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(Vector3.Dot(b.Way, seen), 2)));
            // On a man it is a slit and on a giant a gash, and where the point went straight in it is short.
            wide *= MathF.Max(.40f, fits * fits); float high = long_ * (.55f + .45f * closes) * fits * (.35f + .65f * slant); var edge = b.Ink * .20f + new Vector3(.40f, .33f, .26f);
            canvas.Scene.Batches.Add(new(Gash, [new(Paint.Facing(at, seen, b.Way, wide * 1.45f, high * 1.12f), new(edge, 1)), new(Paint.Facing(at + seen * .012f, seen, b.Way, wide, high), new(b.Ink * .22f, 1))]) { Id = "cut", Passes = RenderPass.Color });
        }
    }

    /// <summary>Call it right after a foe was drawn.</summary>
    /// <param name="first">The first of the batches that it is made of.</param>
    public static void Lean(Canvas canvas, ProjectGame game, Foe foe, int first)
    {
        if (foe != game.Ape) Mark(canvas, game, foe); Sway(canvas, game, foe, first);
    }

    /// <summary>How far and where a foe gives way just now, level with the ground. Nothing for most of the time.</summary>
    public static Vector3 Push(Canvas canvas, ProjectGame game, Foe foe)
    {
        if (foe.Recoils <= 0) return default; var push = Raised.Leans(canvas, game, foe);
        foreach (var b in game.Hunter.Felt)
        {
            if (b.Who != foe) continue; float age = game.Tick - b.Tick + canvas.Turns; if (age is < 0 or >= Lasts) continue;
            // It goes with the steel, and away from whoever struck.
            var away = b.At - game.Hunter.Eyes; var way = b.Way with { Y = 0 } * 1.0f + Vector3.Normalize(away with { Y = 0 } + new Vector3(0, 0, .001f)) * (b.By == Tool.Blade ? .75f : 0); if (way.LengthSquared() < .01f) continue;
            push += Vector3.Normalize(way) * (Way(age, b.Hard) * (b.Hard ? .30f : 1) * (b.Heavy ? 1 : .55f));
        }
        float much = push.Length(); return much < .002f ? default : push * (MathF.Min(much, 1.3f) / much * foe.Recoils);
    }

    /// <summary>The same as a matrix, for everything that the foe is made of.</summary>
    public static Matrix4x4? Tilt(Canvas canvas, ProjectGame game, Foe foe)
    {
        var push = Push(canvas, game, foe); float much = push.Length(); if (much < .001f) return null; push /= much;
        // Who stands leans about their feet. What lies long on the ground is only pushed aside, or its far end would leave the ground.
        float tall = MathF.Max(.4f, foe.Head.Y - foe.Feet.Y); bool stands = tall > .9f; var lean = stands ? Matrix4x4.CreateTranslation(-foe.Feet) * Matrix4x4.CreateFromAxisAngle(Vector3.Cross(Vector3.UnitY, push), .27f * much) * Matrix4x4.CreateTranslation(foe.Feet) : Matrix4x4.Identity;
        lean *= Matrix4x4.CreateTranslation(push * ((stands ? .10f : .16f) * much));
        return lean;
    }

    /// <summary>Only the giving way, for whoever is drawn with the rest of their contract and not by <see cref="Foe.Draw"/>.</summary>
    public static void Sway(Canvas canvas, ProjectGame game, Foe foe, int first)
    {
        if (Tilt(canvas, game, foe) is not { } lean) return;
        for (int i = first; i < canvas.Scene.Batches.Count; i++) { var batch = canvas.Scene.Batches[i]; if (batch.FirstPerson) continue; canvas.Scene.Batches[i] = batch with { Instances = [.. batch.Instances.Select(o => o with { Model = o.Model * lean })] }; }
    }
}
