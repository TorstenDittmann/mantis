using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// OATH_STAGE=yard: a plain court in even light to practise and to judge movement in. The slabs are one metre wide, so a foot
/// that slides is seen at once. Along the north side stand blocks to climb, at the heights that the castle uses.
/// </summary>
internal sealed class Yard : Place
{
    public static bool Chosen => Studio.Stage == "yard";
    /// <summary>The heights of the climbing blocks from west to east, in metres.</summary>
    public static readonly float[] Ledges = [.5f, 1.1f, 1.7f, 2.9f, 5.6f, 8];
    private static readonly Mesh Slab = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(.20f, .19f, .18f, 1), 0, .85f) };
    private static EnvironmentMap? _sky;

    public override void Lay(Level level)
    {
        level.Box(-20, 20, -1, 0, -20, 20);
        level.Box(-13, -12, 0, 5, -13, 13); level.Box(12, 13, 0, 5, -13, 13); level.Box(-13, 13, 0, 5, 12, 13);
        for (int i = 0; i < Ledges.Length; i++) level.Box(-12 + i * 4, -8 + i * 4, 0, Ledges[i], -13, -9);
        level.Box(-6, -5, 0, 4, -1, 0); level.Box(5, 6, 0, 4, 2, 3);
        for (int i = 0; i < 8; i++) level.Box(8, 12, 0, .18f * (i + 1), 2 + i * .32f, 2 + (i + 1) * .32f);
        level.Box(8, 12, 0, 1.44f, 4.56f, 8);
    }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        var hero = world.Hero.PlacementAt(sight.Blend).Translation; var sun = Vector3.Normalize(new(-.55f, .75f, -.45f));
        scene.Add(Slab, [.. world.Level.Solids.Skip(1).Select(b => new Instance(Matrix4x4.CreateScale(b.HalfSize * 2) * Matrix4x4.CreateTranslation(b.Center), new(.9f, .92f, 1, 1)))]);
        var slabs = new List<Instance>(); for (int x = -13; x < 13; x++) for (int z = -13; z < 13; z++) { float shade = ((x + z) & 1) == 0 ? 1 : .82f; slabs.Add(new(Matrix4x4.CreateScale(.985f, .2f, .985f) * Matrix4x4.CreateTranslation(x + .5f, -.1f, z + .5f), new(shade, shade, shade, 1))); }
        scene.Add(Slab, [.. slabs]);
        scene.ReflectionProbes.Clear(); scene.ClearColor = new(.30f, .34f, .40f, 1); scene.HdrExposure = .8f; scene.Environment = new EnvironmentLighting(_sky ??= Armoury.Room(), 0, .8f);
        scene.Lighting = new(Lighting.DirectionalShadow(hero, sun, 9), new(sight.Eye, sight.Seconds), new(sun, 1), default, default); scene.SunLight = new(1.0f, .94f, .84f);
    }
}
