using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Skies;

namespace MantisProject.Blade;

/// <summary>What belongs to the three besides their bodies: roots over the road, a lantern, blades, and a cloth with four balls of rice on it.</summary>
internal static partial class AskersShape
{
    private static float Dice(int k, uint s = 0) => Maker.Dice(k, 2800 + s);
    private static readonly Look Bark = new("cedar", new Wear(.5f, .3f, .25f) { Uneven = 1, Relief = 2.6f, Tint = new(.30f, .24f, .19f, .8f) }), Grain = new("lime", new Wear(0, 0) { Uneven = .3f, Relief = 2.2f, Tint = new(1.12f, 1.10f, 1.04f, .25f) }, .06f), Weed = new("washi", new Wear(0, 0) { Tint = new(.030f, .042f, .026f, .95f) }), Sheath = new("bamboo", new Wear(.3f, 0) { Uneven = .7f, Tint = new(.62f, .50f, .34f, .7f) });
    /// <summary>It comes out of the ground on one side of the road, goes over it with two arms, and is polished where wheels have gone.</summary>
    private static readonly House Root = new("ask-root", (m, fine, _) =>
    {
        float Lie(float t, float s) => .030f + .022f * MathF.Sin(t * 9 + s) - .16f * MathF.Pow(MathF.Abs(2 * t - 1), 3.5f); Vector3 At(float t, float s, float off) => new(-2.3f + 4.6f * t, Lie(t, s), off + .11f * MathF.Sin(t * 5.2f + s) + .05f * MathF.Sin(t * 13 + 2 * s));
        Vector3[] Way(float s, float off, float from, float to) => [.. Enumerable.Range(0, 27).Select(i => At(float.Lerp(from, to, i / 26f), s, off * (i / 26f)))];
        m.Tube(Bark, Way(.3f, 0, 0, 1), t => .075f - .034f * t + .008f * MathF.Sin(t * 31), null, 9, null, 0, true); m.Tube(Bark, Way(.3f, .42f, .22f, .86f), t => .046f - .030f * t + .005f * MathF.Sin(t * 27), null, 7, null, 0, true); m.Tube(Bark, Way(.3f, -.36f, .45f, .97f), t => .034f - .024f * t, null, 7, null, 0, true);
        for (int i = 0; i < 9; i++) { float t = .12f + .76f * Dice(i), side = Dice(i, 1) < .5f ? -1 : 1; var a = At(t, .3f, 0); fine.Tube(Bark, [a, a + new Vector3(.06f, -.005f, side * .08f), a + new Vector3(.10f + .05f * Dice(i, 2), -.05f, side * (.16f + .08f * Dice(i, 3)))], u => .013f * (1 - .7f * u), null, 5, null, 0, true); }
    }, 2.6f) { Plain = 30 };
    /// <summary>Three make one into four: balls of rice with a strip of weed, on the skin of a bamboo shoot.</summary>
    private static readonly House[] Meal = [.. Enumerable.Range(3, 2).Select(many => new House("ask-meal" + many, (m, fine, _) =>
    {
        m.Sheet(Looks.Linen, (u, v) => { float x = (u - .5f) * .52f, z = (v - .5f) * .46f; return new(x, .012f + .010f * Maker.Wave(x * 11, z * 11, 2811) + .012f * MathF.Pow(MathF.Max(MathF.Abs(u - .5f), MathF.Abs(v - .5f)) * 2, 6), z); }, 22, 20, Vector3.UnitY, (u, v) => new(u * .52f, v * .46f));
        m.Sheet(Sheath, (u, v) => { float x = (u - .5f) * .34f, z = (v - .5f) * .17f * (1 - .5f * MathF.Pow(MathF.Abs(2 * u - 1), 3)); return new(x, .024f + .9f * z * z + .02f * MathF.Pow(MathF.Abs(2 * u - 1), 4), z); }, 18, 8, Vector3.UnitY, (u, v) => new(u * .34f, v * .17f));
        for (int i = 0; i < many; i++) { var at = new Vector3(-.108f + .072f * i, .054f, .006f * (i % 2 * 2 - 1)); m.Stone(Grain, at, new(.064f, .062f, .050f), .3f * Dice(i, 5), .28f, null, 14); fine.Sheet(Weed, (u, v) => at + new Vector3((v - .5f) * .024f, -.004f + .034f * MathF.Cos((u - .5f) * 3.6f), .031f * MathF.Sin((u - .5f) * 3.6f)), 10, 1, Vector3.UnitY, (u, v) => new(u * .08f, v * .02f)); }
    }, .4f))];
   

    private static float _last = -1; private static ParticleEmitter? _fire;
    /// <summary>A blade with its grip in this place. Whoever has the short one has two thirds of it.</summary>
    internal static void Steel(Canvas canvas, in Matrix4x4 at, string id, bool bare = true, bool sheath = false, float large = 1, bool grip = true)
    {
        var place = Matrix4x4.CreateScale(1, large, 1) * at; Instance[] one = [new(place, Vector4.Zero)]; if (sheath) foreach (var (name, mesh) in Kit.Scabbard) canvas.Scene.Batches.Add(new(mesh, one) { Id = id + "-sheath-" + name });
        if (grip) foreach (var (name, mesh) in Kit.Katana) if (bare || name != "steel") canvas.Scene.Batches.Add(new(mesh, one) { Id = id + "-" + name });
    }
    /// <summary>The place of a grip, from where it is, where the blade points and where its edge is.</summary>
    internal static Matrix4x4 Grip(Vector3 at, Vector3 point, Vector3 edge) { point = Vector3.Normalize(point); edge = Vector3.Normalize(edge - point * Vector3.Dot(edge, point)); var side = Vector3.Cross(point, edge); return new(side.X, side.Y, side.Z, 0, point.X, point.Y, point.Z, 0, edge.X, edge.Y, edge.Z, 0, at.X, at.Y, at.Z, 1); }

    public static void Draw(Canvas canvas, ProjectGame w, Askers t)
    {
        if (t.Mood == Asks.Away) return; float time = canvas.Time, turn = MathF.Atan2(t.Across.X, t.Across.Z) - MathF.PI / 2;
        foreach (var root in t.Roots) if (Vector3.Distance(canvas.Eye, root) < 70) Root.Draw(canvas, Matrix4x4.CreateRotationY(turn) * Leans(root, t.Across));
        var denji = t.Men[1]; var p = ManPose.Between(denji.Was, denji.Pose, canvas.Blend);
        // The light: in his hand, beside the dead, or on the ground, where it burns up and goes out.
        if (t.Lit && !t.Set) { var hand = p.World(new(-.26f, .99f + .30f * p.Hands - .4f * p.Low, .284f)); Folk.Winter.Lamp(canvas, Matrix4x4.CreateRotationY(MathF.Atan2(p.Ahead.X, p.Ahead.Z)) * Matrix4x4.CreateTranslation(hand)); }
        else if (t.Fell_.Age > -9000)
        {
            float since = (t.Age - t.Fell_.Age + canvas.Blend) / 60; if (t.Set) Tale.Kawauso.Lamp(canvas, t.Fell_.At);
            else { float drop = MathF.Max(0, 1 - since / .32f), burns = since < 2.6f ? 1.5f * MathF.Min(1, .35f + since * 2) * (1 - Easing.Smooth(Math.Clamp((since - 1.6f) / 1.0f, 0, 1))) : 0; var at = t.Fell_.At + new Vector3(0, .85f * drop * (2 - drop), 0); Tale.Kawauso.Lamp(canvas, at, burns > .02f, burns); if (_fire == null || time < _last || time > _last + .5f || Vector3.Distance(_fire.Position, at) > 3) _fire = new(EffectLibrary.Flames(.20f) with { HeatColor = new(1.8f) }, 2830, at, time); _last = time; _fire.Position = at; _fire.Advance(time); if (since is > .3f and < 2.4f) _fire.Draw(canvas.Scene); }
        }
        // The blade that was beaten out of his hand turns twice in the air, and then it lies on the road.
        if (t.Thrown.Age > -9000)
        {
            float u = Math.Clamp((t.Age - t.Thrown.Age + canvas.Blend) / 34, 0, 1), spin = u * 11.2f; var at = Vector3.Lerp(t.Thrown.From, t.Thrown.To + new Vector3(0, .035f, 0), u) + new Vector3(0, 2.6f * u * (1 - u), 0); var lie = Vector3.Normalize(t.Across + new Vector3(.2f, 0, .3f)); var point = Vector3.Transform(lie, Quaternion.CreateFromAxisAngle(Vector3.Normalize(Vector3.Cross(lie, Vector3.UnitY)), spin * (u < 1 ? 1 : 0))); Steel(canvas, Grip(at, point, Vector3.Cross(point, Vector3.UnitY) + new Vector3(1e-3f, 0, 0)), "ask-flung");
        }
        if (t.Mood == Asks.Shares && t.Ticks > 70) Meal[w.Fact("road.fourth") == "" ? 1 : 0].Draw(canvas, Matrix4x4.CreateRotationY(MathF.Atan2(t.Men[0].Ahead.X, t.Men[0].Ahead.Z)) * Leans(t.Cloth, t.Across));
        foreach (var man in t.Men) { int first = canvas.Scene.Batches.Count; Man(canvas, w, t, man); Give.Sway(canvas, w, man, first); Paint.Outline(canvas, w, man, first); }
    }
    /// <summary>A place on the road, tilted as the road is.</summary>
    private static Matrix4x4 Leans(Vector3 at, Vector3 across) { float H(float x, float z) => Ground.Height(at.X + x, at.Z + z); var up = Vector3.Normalize(new(H(-.6f, 0) - H(.6f, 0), 1.2f, H(0, -.6f) - H(0, .6f))); return Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(new(Vector3.Cross(Vector3.UnitY, up), 1 + up.Y))) * Matrix4x4.CreateTranslation(at with { Y = H(0, 0) }); }
}
