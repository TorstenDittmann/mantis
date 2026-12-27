using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Mountain;

/// <summary>
/// The sign over the teacher's hut. As soon as the last night is due, thin smoke stands over the roof all day, taller than any hearth makes it, and after dark lights rise in it one after another.
/// It is seen from the coast, from the roads and from the ridge, and it goes out with all other lights on the mountain when the last stroke is cut.
/// It is painted from <see cref="Skies.Heaven"/>, which knows how bright the sky behind it is. Fact "hermit.sign" puts it up for a picture.
/// </summary>
internal static class Sign
{
    private const int Puffs = 46, Lamps = 9; private const float Tall = 175, Round_ = 74; // Seconds from the roof to the top.
    internal static Vector3 Foot => Hermit.Home.On(.4f, 6.1f, 0);
    /// <summary>How much of it there is, from 0 to 1.</summary>
    internal static float Share(ProjectGame w)
    {
        if (w.Fact("hermit.sign") != "" || Tale.Eve.Called(w)) return 1;
        // The lights on the mountain go out one after another, the highest first.
        return Tale.Eve.Cut(w) && w.Fact("parade.end") == "" ? Math.Clamp(1 - Tale.Eve.Since(w) / 420f, 0, 1) : 0;
    }

    private static readonly Mesh Dab = new([new(new(-1, -1, 0), Vector3.UnitZ, new(1), new(-1, -1)), new(new(1, -1, 0), Vector3.UnitZ, new(1), new(1, -1)), new(new(1, 1, 0), Vector3.UnitZ, new(1), new(1, 1)), new(new(-1, 1, 0), Vector3.UnitZ, new(1), new(-1, 1))], [0, 1, 2, 0, 2, 3])
    { Shading = Mantis.Game.Assets.Load(typeof(Sign).Assembly).Surface("sky_sign").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Mix, Cull = MaterialCull.None, Fog = false }) };
    private static readonly DynamicInstances All = new([.. Enumerable.Repeat(new Instance(Matrix4x4.CreateScale(1e-5f), default), Puffs + Lamps)]);
    private static float D(int k) => SeededNoise.At(k, 0, 7793);
    private static float Smooth(float a, float b, float x) => Easing.Smooth(Math.Clamp((x - a) / (b - a), 0, 1));

    /// <param name="light">How bright the sky is behind it.</param>
    /// <param name="night">From 0 by day to 1.</param>
    internal static void Draw(Scene scene, Vector3 eye, float seconds, float share, float light, float night, Vector2 wind)
    {
        var foot = Foot; float far = Vector3.Distance(eye, foot); if (share <= 0 || far > 1500) return; var lean = wind.Length() > 3 ? wind * (3 / wind.Length()) : wind;
        // The way of the smoke: straight at first, then the wind has it, and it swings like a rope that somebody holds below.
        Vector3 Way(float p) => foot + new Vector3(lean.X * 11 * p * p + 5 * p * Sin(p * 7 - seconds * .16f), Tall * (1 - (1 - p) * (1 - p) * .35f - .65f * (1 - p)), lean.Y * 11 * p * p + 5 * p * Sin(p * 6 - seconds * .13f + 2));
        for (int i = 0; i < Puffs + Lamps; i++)
        {
            bool lamp = i >= Puffs; int n = lamp ? i - Puffs : i; float turn = (n + .6f * D(i)) / (lamp ? Lamps : Puffs) + seconds / (lamp ? Round_ * 1.25f : Round_), p = turn - Floor(turn); int age = (int)Floor(turn) * 97 + i;
            var at = Way(p); float size, along, much;
            if (lamp)
            {
                at += new Vector3(D(age + 7) - .5f, 0, D(age + 9) - .5f) * (2 + 13 * p);
                // From far away each is still as large as a bright star, or nobody would find them.
                size = along = Max(.8f, Vector3.Distance(eye, at) * .0105f); much = night * Smooth(0, .05f, p) * Smooth(1, .8f, p) * Smooth(p - .12f, p, share * 1.12f);
            }
            else { size = (1.2f + Min(1, far / 300) * .9f + 14 * Pow(p, .8f)) * (.75f + .5f * D(age + 3)); along = size * (1.5f + .7f * D(age + 5)); much = Smooth(0, .06f, p) * Smooth(1, .6f, p) * Smooth(0, .3f, share); }
            if (much < .01f) { All[i] = new(Matrix4x4.CreateScale(1e-5f) * Matrix4x4.CreateTranslation(at), default); continue; }
            var to = Vector3.Normalize(eye - at); var up = lamp ? Vector3.UnitY : Vector3.Normalize(Way(p + .02f) - Way(p - .02f)); var side = Vector3.Normalize(Vector3.Cross(up, to)); up = Vector3.Cross(to, side); side *= size; up *= along;
            All[i] = new(new Matrix4x4(side.X, side.Y, side.Z, 0, up.X, up.Y, up.Z, 0, to.X, to.Y, to.Z, 0, at.X, at.Y, at.Z, 1), new(much, light, (lamp ? 2 : 0) + .98f * D(age + 11), Min(.98f, p) + (night > .5f ? 1 : 0)));
        }
        scene.Batches.Add(All.Bind(Dab, RenderPass.Transparent) with { Id = "sign" });
    }
}
