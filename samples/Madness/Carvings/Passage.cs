using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The way into a carving. Two places are far from each other in the world, and one rigid step carries the eye from the hall into the history. While the wall
/// opens, the picture of the history is drawn with the same eye taken over there, and Art/carvings/passage.glsl shows it where the wall has given way.
/// Whoever moves during that time sees both places move together, so nothing has to be cut.
/// </summary>
internal readonly record struct Passage(Vector3 Here, Vector3 There, double Turn)
{
    /// <summary>From one eye that looks along a yaw to another eye with its own.</summary>
    public static Passage Between(Vector3 here, double yaw, Vector3 there, double other) => new(here, there, Math.Round(other - yaw, 6));
    private static Vector3 Round(Vector3 v, double turn) { var (s, c) = SinCos(turn); return new(v.X * c - v.Z * s, v.Y, v.X * s + v.Z * c); }
    public Vector3 Over(Vector3 at) => Round(at - Here, Turn) + There;
    public Vector3 Back(Vector3 at) => Round(at - There, -Turn) + Here;

    private static readonly RenderTexture Past = new(1920, 1080); private static ScreenEffect? _effect; private static bool _none;
    private static ScreenEffect? Effect { get { if (_none) return null; if (_effect != null) return _effect; var assets = Stock.Of("carvings"); if (!assets.Metadata.Any(a => a.Id == "carving_passage")) { _none = true; return null; } return _effect = assets.Screen("carving_passage").CreateEffect().With("past", new TextureMap(Past.Image)); } }

    /// <summary>The picture inside a history: a little like something cut into stone.</summary>
    public static void Finish(Scene scene, in Sight sight, float cut) { if (Effect is { } effect) scene.Lens = new Lens { Screen = effect.With("finish", new Vector4(.03f, .42f, cut, 0)).With("aside", new Vector4(1, 0, 0, sight.Seconds)) }; }

    /// <summary>Show the other place through the wall.</summary>
    /// <param name="wall">A point on the wall where it opens.</param>
    /// <param name="normal">Out of the wall, into the hall.</param>
    /// <param name="open">How far it is open, in metres.</param>
    /// <param name="cut">How much of the look of a carving stays inside, from 0 to 1.</param>
    /// <param name="seen">How much of the other place is seen at all, for the last blend.</param>
    public void Show(Scene scene, in Sight sight, Vector4 clear, Vector3 wall, Vector3 normal, float open, float cut, float seen = 1)
    {
        if (Effect is not { } effect || !Matrix4x4.Invert(scene.ViewProjection, out var back)) return; var eye = sight.Eye;
        Vector3 Ray(float x, float y) { var p = Vector4.Transform(new Vector4(x, y, .5f, 1), back); return new Vector3(p.X, p.Y, p.Z) / p.W - eye; }
        var ahead = Ray(0, 0); float size = 1 / ahead.Length(); var aside = (Ray(1, 0) - ahead) * size; var above = (Ray(0, 1) - ahead) * size; ahead *= size;
        float before = Vector3.Dot(wall - eye, normal); if (MathF.Abs(before) < .05f) before = -.05f; var side = Vector3.Normalize(new Vector3(normal.Z, 0, -normal.X)); var to = wall - eye;
        // The other place, seen by the same eye: move the world there back in front of the wall here.
        var step = Matrix4x4.CreateTranslation(-There) * Matrix4x4.CreateRotationY((float)Turn) * Matrix4x4.CreateTranslation(Here);
        scene.Views.Add(new CameraView(Past, step * scene.ViewProjection, Over(eye)) { ClearColor = clear });
        scene.Lens = new Lens { Screen = effect.With("ahead", new Vector4(ahead, open)).With("aside", new Vector4(aside, sight.Seconds)).With("above", new Vector4(above, 0)).With("plane", new Vector4(normal, before)).With("spot", new Vector4(Vector3.Dot(to, side), to.Y, 0, cut)).With("finish", new Vector4(.03f, .42f, 0, seen)) };
    }
}
