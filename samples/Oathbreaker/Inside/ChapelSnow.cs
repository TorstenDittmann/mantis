using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Snow that has fallen through the hole in the chapel's roof and lies on the floor below it, against the beam that came down first.</summary>
internal static class ChapelSnow
{
    /// <summary>The middle of the snow, a little west of the hole because the wind comes over the eastern wall, and how far it reaches to both sides, as stone.glsl and fitting.glsl have it for the little snow that lies around the drift.</summary>
    public static readonly Vector4 Reach = new(2.6f, -24, 5.4f, 5.2f);
    // It fell tonight, so it is whiter than the snow outside.
    private static readonly ShaderMaterial Fresh = StoneLook.Ground.With("white", new Vector4(.98f, 1.03f, 1.10f, 1));
    private static readonly Vector2 BeamFrom = new(2.2f, -26), BeamTo = new(5.9f, -23.6f);

    /// <summary>How high the snow lies above the floor. It never lies deeper than a body's solids may differ from the picture.</summary>
    private static float Deep(float x, float z)
    {
        float away = new Vector2((x - Reach.X) / (Reach.Z - .5f), (z - Reach.Y) / (Reach.W - .5f)).Length(), cloud = Relief.Cloud(new(x * .55f, 3, z * .55f), 3, 41), fine = Relief.Cloud(new(x * 2.6f, 8, z * 2.6f), 3, 43);
        var way = BeamTo - BeamFrom; var at = new Vector2(x, z); float beam = Vector2.Distance(at, BeamFrom + way * Math.Clamp(Vector2.Dot(at - BeamFrom, way) / way.LengthSquared(), 0, 1));
        float body = 1 - away + 1.1f * (cloud - .5f) + .42f * (fine - .5f) + .30f * Exp(-Pow(beam / .45f, 2)); return .052f * (1 - Exp(-3.2f * Max(0, body))) + .05f * Min(0, body) - .004f + .010f * (fine - .5f);
    }
    /// <summary>Whether somebody who stands here stands in the snow, and leaves prints.</summary>
    public static bool Lies(Vector3 at) => at.Y is > -.2f and < .3f && Abs(at.X - Reach.X) < Reach.Z && Abs(at.Z - Reach.Y) < Reach.W && Deep(at.X, at.Z) > .01f;
    public static Batch Build()
    {
        var shape = new Shape(); float west = Reach.X - Reach.Z - .8f, east = Min(ChapelPlan.ArcadeX + .3f, Reach.X + Reach.Z + .8f), north = Reach.Y - Reach.W - .8f, south = Reach.Y + Reach.W + .8f;
        Kit.Floor(shape, west, east, north, south, .07f, Deep, (x, z) => new(.92f, 1, 0, 1), (x, z) => Deep(x, z) < -.012f || x > 5.6f && z < CryptStones.ShaftSouth + .3f);
        // Three pairs of boots have gone from the crypt's stairs to the southern door.
        for (int i = 0; i < shape.Vertices.Count; i++) { var v = shape.Vertices[i]; shape.Vertices[i] = v with { UV = new(v.Position.X - .7f - .10f * (v.Position.Z + 24) - .35f * Sin(v.Position.Z * .5f), v.Position.Z + 60) }; }
        return new(shape.Finish(Fresh), [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color };
    }
}
