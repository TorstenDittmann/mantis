using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The picture that is being made. Finished things add their own batches to <see cref="Scene"/> and their lamps to
/// <see cref="Lights"/>. The grey shapes are for whatever is not finished.
/// </summary>
internal sealed class Canvas(Scene scene)
{
    public static readonly Vector4 Skin = new(.33f, .34f, .37f, 1), Pale = new(.62f, .63f, .66f, 1), Dim = new(.2f, .21f, .23f, 1), Steel = new(.86f, .89f, .95f, 1), Red = new(.42f, .02f, .015f, 1), Paper = new(.86f, .82f, .7f, 1), Wood = new(.3f, .27f, .24f, 1);
    private static readonly PbrMaterial Plain = new(Vector4.One, 0, .85f), Shiny = new(Vector4.One, .7f, .28f), Ember = new(new(0, 0, 0, 1), 0, 1, new(1.1f, .55f, .15f)), Bright = new(Vector4.One, 0, 1, new(.6f, .45f, .25f));
    private readonly Mesh _pole = Solid.Cylinder(1, 1, 14).With(Plain), _ball = Solid.Sphere(1, 18, 10).With(Plain), _box = Solid.Box(new(1)).With(Plain), _blade = Solid.Box(new(1)).With(Shiny), _glow = Solid.Sphere(1, 12, 8).With(Ember), _lit = Solid.Box(new(1)).With(Bright);
    private readonly List<Instance> _poles = [], _balls = [], _boxes = [], _glows = [], _lits = [];

    public Scene Scene => scene;
    public List<LocalLight> Lights { get; } = [];
    public Vector3 Eye { get; private set; }
    public Vector3 Front { get; private set; }
    /// <summary>How far the picture is between two ticks, and seconds for things that only sway.</summary>
    public float Blend { get => Still ? 1 : field; private set; }
    /// <summary>Somebody holds what is drawn now: it has no way from one tick to the next.</summary>
    public bool Still { get; set; }
    public float Time { get; private set; }
    /// <summary>The same for whatever counts from <c>Tick</c>. It goes on while a hit holds the world, and Blend then stays at 1.</summary>
    public float Turns { get; private set; }

    public void Begin(Vector3 eye, Vector3 front, float blend, float time, float turns)
    {
        (Eye, Front, Blend, Time, Turns) = (eye, front, blend, time, turns);
        foreach (var list in new[] { _poles, _balls, _boxes, _glows, _lits }) list.Clear();
        Lights.Clear();
    }
    private int _burnt;
    /// <summary>The flames that somebody has added after <see cref="End"/>.</summary>
    public void Late() { if (_glows.Count > _burnt) scene.Batches.Add(new(_glow, [.. _glows.Skip(_burnt)])); _burnt = _glows.Count; }
    public void End()
    {
        _burnt = _glows.Count;
        foreach (var (mesh, all) in new[] { (_pole, _poles), (_ball, _balls), (_box, _boxes), (_glow, _glows), (_lit, _lits) }) if (all.Count > 0) scene.Batches.Add(new(mesh, [.. all]));
        scene.LocalLights = [.. Lights];
    }
    /// <summary>Whether something this large can be seen from here at all.</summary>
    public bool Sees(Vector3 at, float radius, float far) { var to = at - Eye; float l = to.Length(); return l < far + radius && (l < radius + 4 || Vector3.Dot(to / l, Front) > .1f - radius / l); }
    public Vector3 Between(Vector3 a, Vector3 b) => Vector3.Lerp(a, b, Blend);

    public void Limb(Vector3 a, Vector3 b, float r, Vector4 color, float thin = 1)
    {
        var way = b - a; float l = way.Length();
        if (l > .001f) _poles.Add(new(Matrix4x4.CreateScale(r * thin, l, r * thin) * Upright(way / l) * Matrix4x4.CreateTranslation((a + b) / 2), color));
        _balls.Add(new(Matrix4x4.CreateScale(r) * Matrix4x4.CreateTranslation(a), color)); _balls.Add(new(Matrix4x4.CreateScale(r * thin) * Matrix4x4.CreateTranslation(b), color));
    }
    public void Pole(Matrix4x4 at, Vector4 color) => _poles.Add(new(at, color));
    public void Ball(Matrix4x4 at, Vector4 color) => _balls.Add(new(at, color));
    public void Ball(Vector3 at, float r, Vector4 color) => _balls.Add(new(Matrix4x4.CreateScale(r) * Matrix4x4.CreateTranslation(at), color));
    public void Glow(Matrix4x4 at) => _glows.Add(new(at, Vector4.One));
    public void Glow(Vector3 at, float r) => Glow(Matrix4x4.CreateScale(r) * Matrix4x4.CreateTranslation(at));
    public void Lit(Matrix4x4 at) => _lits.Add(new(at, Vector4.One));
    public void Box(Vector3 size, Vector3 at, Vector4 color, float turn = 0, float tilt = 0) =>
        _boxes.Add(new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationZ(tilt) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at), color));
    /// <summary>In front of everything, for hands and what they hold.</summary>
    public void Close(List<Instance> poles, List<Instance> steel) { scene.Batches.Add(new(_pole, [.. poles]) { FirstPerson = true }); scene.Batches.Add(new(_blade, [.. steel]) { FirstPerson = true }); }

    public void Person(Vector3 at, Vector3 way, float run, Vector4 c, float lean = 0)
    {
        var side = Exact.Right(way); Vector3 P(float x, float y, float z) => at + side * x + way * z + new Vector3(0, y, 0);
        Limb(P(0, .95f, 0), P(0, 1.35f, lean * .6f), .17f, c); Ball(P(0, 1.66f, lean), .13f, Pale);
        foreach (int s in (int[])[-1, 1]) { Limb(P(.1f * s, .9f, 0), P(.1f * s, .06f, run * .4f * s), .085f, c); Limb(P(.22f * s, 1.38f, lean * .6f), P(.27f * s, .95f, -run * .35f * s + lean), .06f, c); }
    }

    /// <summary>A turn that brings the Y axis to a direction.</summary>
    public static Matrix4x4 Upright(Vector3 up)
    {
        var side = Vector3.Normalize(Vector3.Cross(MathF.Abs(up.Z) > .9f ? Vector3.UnitX : Vector3.UnitZ, up)); var front = Vector3.Cross(side, up);
        return new(side.X, side.Y, side.Z, 0, up.X, up.Y, up.Z, 0, front.X, front.Y, front.Z, 0, 0, 0, 0, 1);
    }
}
