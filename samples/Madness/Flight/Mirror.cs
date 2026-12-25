using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// A round mirror, as large as a hand, that somebody has screwed to the post beside the pilot. It shows what lies behind the plane: the sky, the teeth of the
/// mountains and the mist. In the last chapter something stands in that mist. It is never clear, nobody speaks of it, and whoever turns his head finds it gone.
/// The picture in it is made by Art/flight/mirror.glsl alone, so it costs no second look at the world.
/// </summary>
internal sealed class Mirror
{
    /// <summary>The middle of the glass, from the middle of the plane's weight. It hangs beside the left post and looks past the pilot.</summary>
    public static readonly Vector3 Middle = new(-.850f, .790f, -4.800f); private const float Size = .068f;
    /// <summary>How much mist lies behind the plane, from 0 to 1.</summary>
    public float Mist { get; set; }
    /// <summary>How strongly something may show itself in it, from 0 for not at all to 1, and how green it glows.</summary>
    public float Stands { get; set; } public float Green { get; set; }
    /// <summary>Something that really is behind the plane, seen from it, or null for what stands in the mist.</summary>
    public Vector3? Real { get; set; }
    /// <summary>Where it hangs for the eyes of the pilot, in radians to the side and up, and whether somebody who looks into it now sees something.</summary>
    public const float Aside = -.42f, Above = .235f; public bool Beckons => Real == null && Stands > .5f && _shy == 0 && _tick / 60f % 23 is > 3 and < 8.5f;
    private float _mist, _there, _was, _side = .12f, _wasSide = .12f, _tall = .3f; private int _shy, _tick;

    public void Tick(Fly fly)
    {
        _tick++; (_was, _wasSide) = (_there, _side); _mist += (Mist - _mist) * .03f; float want;
        if (Real is { } real)
        {
            var back = Exact.Scale(fly.Plane.Ahead, -1); float far = MathF.Max(3, Exact.Length(real)), side = (back.X * real.Z - back.Z * real.X) / far; _side += (Math.Clamp(-side, -.9f, .9f) - _side) * .2f; _tall = Math.Clamp(7 / far, .06f, .6f); want = Exact.Dot(back, real) > 0 ? 1 : 0;
        }
        else
        {
            // It stands there for some seconds, and then the mist has closed over it. Whoever looks round has a long quiet mirror afterwards.
            if (MathF.Abs(fly.Turned) > 1.15f) _shy = 420; else if (_shy > 0) _shy--; float turn = _tick / 60f % 11.5f; want = _shy > 0 ? 0 : Stands * Range.Smooth(1.5f, 4.5f, turn) * Range.Smooth(10.5f, 8, turn);
            _side = .16f + .10f * Aloft.Noise(_tick * .0021f, 71, 0); _tall = .46f + .18f * Stands;
        }
        _there += (want - _there) * (_shy > 400 ? .3f : .05f);
    }

    private static Mesh? _glass, _rim; private static ShaderMaterial? _look;
    // The glass bulges, so that a small one sees much.
    private static Mesh Glass()
    {
        const int Rings = 8, Round = 40; var points = new List<Vertex>(); var order = new List<uint>();
        for (int i = 0; i <= Rings; i++) for (int k = 0; k <= Round; k++) { var (s, c) = MathF.SinCos(k * MathF.Tau / Round); float r = i / (float)Rings; points.Add(new(new(s * r * Size, c * r * Size, .012f * (1 - r * r)), Vector3.Normalize(new(s * r * .30f, c * r * .30f, 1)), Vector4.One, new(s * r, c * r))); if (i < Rings && k < Round) { uint a = (uint)(i * (Round + 1) + k), b = a + Round + 1; order.AddRange([a, b, a + 1, a + 1, b, b + 1]); } }
        return new([.. points], [.. order]);
    }
    /// <summary>Its frame, its arm and its glass, under the transform of the plane.</summary>
    public void Draw(Scene scene, Matrix4x4 at, Plane plane, in Sight sight)
    {
        _look ??= Stock.Core.Surface("flight_mirror").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.None, Fog = false }); _glass ??= Glass();
        _rim ??= Planes.Part("mirror", s =>
        {
            s.Lathe(Metal.Iron, new(0, 0, -.014f), Vector3.UnitZ, [new(0, 0), new(Size * .7f, .002f), new(Size * 1.04f, .010f), new(Size * 1.10f, .016f), new(Size * 1.08f, .024f), new(Size * 1.00f, .024f), new(Size * .98f, .014f)], 40, .75f);
            s.Pipe(Metal.Iron, [new(0, 0, -.012f), new(-.02f, .004f, -.035f), new(-.055f, .006f, -.055f), new(-.095f, 0, -.070f)], .0065f, 10, .7f); s.Lathe(Metal.Brass, new(-.022f, .004f, -.036f), Vector3.UnitY, [new(.012f, -.012f), new(.012f, .012f), new(.006f, .016f), new(0, .016f)], 14, .8f); s.Slab(Metal.Iron, new(-.097f, 0, -.070f), new(.020f, .060f, .022f), Quaternion.Identity, .003f, .8f);
        }, Planes.Skin(new(.05f, 0, 0, .35f), new(.3f, .95f, 0, 0)));
        // It trembles with the engines. What stands in it seems to tremble too.
        float t = sight.Seconds * 60, shiver = .0035f * plane.Give + .02f * plane.Shudder; var hung = Matrix4x4.CreateRotationX(.10f + shiver * MathF.Sin(t * 1.9f)) * Matrix4x4.CreateRotationY(.10f + shiver * MathF.Sin(t * 2.3f)) * Matrix4x4.CreateTranslation(Middle) * at; var back = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitZ, at) with { Y = 0 });
        scene.Batches.Add(new(_rim, [new(hung, Vector4.One)]) { Id = "mirror" }); float there = _was + (_there - _was) * sight.Blend, side = _wasSide + (_side - _wasSide) * sight.Blend;
        scene.Batches.Add(new(new Mesh(_glass.Vertices, _glass.Indices) { Shading = _look.With("hind", new Vector4(back.X, back.Z, _mist, Real != null ? 1 : 0)).With("stand", new Vector4(side, there, _tall, Green)) }, [new(hung, Vector4.One)]) { Passes = RenderPass.Color, Id = "mirror" });
    }

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Shows()
    {
        // As the pilot sees it, one after the other: a clear evening, a little of it, all of it, and what comes over the snow.
        var all = new Mirror[4]; Show.Add("mirror", (scene, tick) =>
        {
            int i = (int)tick % 4; var plane = new Plane(new(60), new(0)); var m = all[i] ??= new(); m._tick = (int)tick; (m._mist, m._there, m._side, m._tall) = (i == 0 ? .1f : i == 3 ? .6f : .9f, i == 0 ? 0 : i == 1 ? .5f : 1, .16f, i == 3 ? .25f : .56f); (m._was, m._wasSide, m.Real, m.Green) = (m._there, m._side, i == 3 ? Vector3.One : null, i == 3 ? 1 : 0);
            var up = new Vector3(0, 3, 0); scene.ViewProjection = new CameraPose(Fly.Seat + up, Middle + up, .24f).ViewProjection(16 / 9f, .05f, 100); if (scene.Lighting is { } light) scene.Lighting = light with { EyeTime = new(Fly.Seat + up, tick / 60) }; m.Draw(scene, Matrix4x4.CreateTranslation(up), plane, new Sight(Fly.Seat + up, Vector3.Normalize(Middle - Fly.Seat), tick, 1, []));
        }, 7);
    }
}

/// <summary>The mist that comes after the plane, close behind its tail and beside it, and never as far as the wings. Whoever turns round sees only this.</summary>
internal sealed class Pursuit
{
    private const int Balls = 70; private readonly PuffField _puffs = new(Balls, new() { Erosion = .5f, Translucency = .7f, Billows = 2 });
    /// <summary>How thick it is, from 0 to 1.</summary>
    public float Thick { get; set; } = 1;
    public void Draw(Scene scene, Fly fly, in Sight sight)
    {
        var at = fly.Frame(sight.Blend); var back = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitZ, at) with { Y = 0 }); var side = new Vector3(back.Z, 0, -back.X); if (Vector3.Dot(sight.Forward, back) < -.25f) return; _puffs.Clear(); float t = sight.Seconds;
        for (int i = 0; i < Balls; i++)
        {
            float H(int n) => Masonry.Hash(i, n, 414); float turn = (t * (.05f + .05f * H(0)) + H(1)) % 1, across = (H(2) * 2 - 1) * 78, off = MathF.Abs(across), behind = 26 + 34 * H(3) + 10 * MathF.Sin(turn * MathF.PI) - .22f * off, high = -16 + 30 * H(4) + 7 * MathF.Sin(turn * MathF.Tau), wide = 17 + 12 * H(5);
            _puffs.Add(new(at.Translation + back * behind + side * across + new Vector3(0, high, 0), wide, Vector3.Lerp(new(.62f, .72f, .66f), new(.86f, .90f, .86f), H(6)), Thick * .92f * MathF.Min(1, MathF.Min(turn, 1 - turn) * 6), H(7), Wear: .05f + .4f * turn, Height: wide * .8f));
        }
        _puffs.Draw(scene);
    }
}
