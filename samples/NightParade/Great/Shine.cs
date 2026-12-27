using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;
using S = MantisProject.Great.SatoriBones;

namespace MantisProject.Great;

/// <summary>The light that eyes give back in the dark: two small points, seen only by whoever holds the lamp and looks into them. So one sees thirty monkeys in black grass before one sees a single one.</summary>
internal static class Shine
{
    private static readonly Mesh Point = Solid.Sphere(1, 8, 6).With(new PbrMaterial(new(0, 0, 0, 1), 0, 1, new(.95f, .62f, .20f)));

    /// <summary>Add two eyes for everybody in the list, all of whom hold their head as the bones say.</summary>
    /// <param name="much">How strongly, from 0 to 1. A lantern beside your eye does more than the moon.</param>
    public static void Add(Canvas canvas, List<Instance> eyes, IReadOnlyList<Instance> all, ReadOnlySpan<Mantis.Rendering.Bone> bones, float much)
    {
        if (much < .02f) return; var skull = bones[S.Skull].Rotation; var front = Vector3.Transform(-Vector3.UnitZ, skull);
        foreach (var one in all)
        {
            var place = one.Model; float size = new Vector3(place.M11, place.M12, place.M13).Length(); var ahead = Vector3.TransformNormal(front, place) / size; var head = Vector3.Transform(bones[S.Skull].Translation, place); var to = canvas.Eye - head; float far = to.Length(); if (far is < 1.6f or > 60) continue; to /= far;
            // They blink one after another, never all at once.
            int who = (int)(Abs(place.M41 * 13.7f + place.M43 * 7.3f)); float beat = canvas.Time * .21f + Maker.Dice(who, 881); beat -= Floor(beat); float lids = beat < .035f ? Abs(beat - .0175f) / .0175f : 1; float sees = Math.Clamp((Vector3.Dot(ahead, to) - .30f) / .45f, 0, 1) * much * lids * Math.Clamp((far - 1.6f) / 1.5f, 0, 1); if (sees < .05f) continue;
            for (int s = 0; s < 2; s++) { var at = Vector3.Transform(bones[S.Eye + s].Translation, place) + to * (.017f * size); eyes.Add(new(Matrix4x4.CreateScale((.0042f * size + .00115f * far) * (.45f + .55f * sees)) * Matrix4x4.CreateTranslation(at), Vector4.One)); }
        }
    }
    public static void Draw(Canvas canvas, List<Instance> eyes) { if (eyes.Count > 0) canvas.Scene.Batches.Add(new(Point, [.. eyes]) { Passes = RenderPass.Color }); }
}
