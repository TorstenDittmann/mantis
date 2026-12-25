using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>What looks through a gap: wet flesh that presses against it from behind, one big eye and some small ones, and their green light on the edges.</summary>
internal static class Peep
{
    private static readonly ShoggothFlesh Flesh = new() { Shape = new(1, 1, 2, 0) };

    /// <param name="at">The middle of the gap, on the side of whoever is looked at.</param>
    /// <param name="way">Out of the gap, toward him.</param>
    /// <param name="open">How far it has come to the gap, from 0 for not at all to 1.</param>
    /// <param name="gaze">What it looks for.</param>
    public static void Draw(Scene scene, in Sight sight, Vector3 at, Vector3 way, float wide, float high, float open, Vector3 gaze)
    {
        if (open <= .01f) return; way = Vector3.Normalize(way); var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); var up = Vector3.Cross(side, way); float seconds = sight.Seconds, soft = open * open * (3 - 2 * open);
        Flesh.Begin(); Flesh.Gaze = new(gaze, soft); Flesh.Look = new(.45f, 1.3f); Flesh.Slip = side * .15f * MathF.Sin(seconds * 1.3f);
        // Rolls of flesh slide across the gap, one over the other, and push forward as it opens.
        var behind = at - way * (.62f - .30f * soft);
        for (int i = -1; i <= 1; i++)
        {
            // One piece each, so that no seam shows, and bent forward in the middle. The upper and the lower one frame the eye like lids.
            float heave = .03f * MathF.Sin(seconds * 2.3f + i * 1.9f), thick = high * .30f; var middle = behind + up * (i * high * .52f + heave) + way * (i == 0 ? -.10f : .06f); var from = middle - side * wide * .8f - way * .22f; var to = middle + side * wide * .8f - way * .22f;
            Flesh.Limb(ShoggothFlesh.Arc(from, side + way * .55f, to, thick, thick * .92f, out _), false, .30f, seconds * .25f + i * 3);
        }
        // The big one comes last. It searches, finds him, and narrows.
        float found = Math.Clamp(open * 3 - 2, 0, 1); var front = behind + way * high * .52f; Put(side * wide * .06f * (1 - found) + up * high * .02f, high * .37f, Math.Clamp(open * 2 - .6f, 0, 1) * (1 - .3f * found));
        Put(-side * wide * .33f + up * high * .20f, high * .13f, Math.Clamp(open * 3 - 1, 0, 1)); Put(side * wide * .35f - up * high * .16f, high * .16f, Math.Clamp(open * 3 - 1.4f, 0, 1)); Put(side * wide * .30f + up * high * .26f, high * .09f, Math.Clamp(open * 3 - 1.8f, 0, 1));
        void Put(Vector3 off, float size, float lids) { var eye = front + off; Flesh.Eye(eye - way * size * .45f, Vector3.Normalize(gaze - eye), size, lids); }
        Flesh.Draw(scene, "peep"); sight.Lights.Add(LocalLight.Point(at + way * .25f + up * high * .3f, new Vector3(.27f, .7f, .24f) * 1.6f * soft, 4) with { Specular = .6f, Scatter = .3f });
    }

    [ModuleInitializer]
    internal static void Add() => Show.Add("peep", (scene, tick) =>
    {
        // Four slabs leave a gap, and the camera stands where the player would.
        float open = Math.Clamp(tick % 240 / 60, 0, 1); var eye = new Vector3(.4f, 1.66f, 3.2f); var at = new Vector3(0, 2.3f, 0); scene.ViewProjection = (Studio.Eye ?? new CameraPose(eye, at, .8f)).ViewProjection(16 / 9f, .05f, 100);
        scene.Lighting = new(Lighting.DirectionalShadow(eye, Vector3.UnitY, 60), new(eye, tick / 60), new(0, 1, 0, 1), default, default); scene.SunLight = default; scene.SunShadows = null; scene.ClearColor = new(0, 0, 0, 1);
        Instance Slab(Vector3 p, Vector3 size) => new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(p), Vector4.One); scene.Batches.Add(new(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Shading = Burrows.Rock }, [Slab(at + new Vector3(0, 1.25f, 0), new(4, 2, .5f)), Slab(at - new Vector3(0, 1.25f, 0), new(4, 2, .5f)), Slab(at + new Vector3(1.2f, 0, 0), new(1.5f, .6f, .5f)), Slab(at - new Vector3(1.2f, 0, 0), new(1.5f, .6f, .5f))]) { Id = "slabs" });
        var lights = new List<LocalLight> { LocalLight.Spot(eye + new Vector3(-.2f, -.2f, 0), new Vector3(1, .86f, .66f) * 45, 45, Vector3.Normalize(at - eye), .2f, .6f) }; var sight = new Sight(eye, Vector3.Normalize(at - eye), tick, 0, lights); Draw(scene, sight, at + new Vector3(0, 0, .2f), Vector3.UnitZ, .9f, .5f, open, eye); scene.LocalLights = [.. lights];
    }, 6);
}

/// <summary>A crumb of its flesh under the floor, always there and always moving. A chapter where the thing comes late has its shaders from the start this way, and no picture stops for them.</summary>
internal sealed class Speck : Place
{
    private readonly ShoggothFlesh _flesh = new() { Shape = new(1, 1, 2, 0) };
    public override void Lay(World world, Level level) { }
    public override void Draw(Scene scene, World world, in Sight sight) { var at = sight.Eye + sight.Forward - new Vector3(0, 3 + .01f * MathF.Sin(sight.Seconds * 5), 0); _flesh.Begin(); _flesh.Limb(new(at, Vector3.UnitY, default, .002f, .001f, .001f), true, .001f); _flesh.Draw(scene, "speck"); }
}
