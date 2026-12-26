using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Snow in the air: flakes around the eye, dust in the light of a torch, and the snow that the wind drives over the ground in streams.</summary>
internal sealed class Flurry
{
    private const int Flakes = 6000, Across = 128; private const float Cell = 1.5f;
    private readonly Vertex[] _vertices = new Vertex[Flakes * 4]; private readonly uint[] _indices = new uint[Flakes * 6];
    private readonly ShaderMaterial _flake, _stream;
    private readonly Atlas _heights = new(Across, Across, new byte[Across * Across * 4]); private Terrain? _land; private Vector4 _plot; private float _low, _range = 1;

    public Flurry()
    {
        var random = new Random(4); float R() => random.NextSingle();
        for (int i = 0; i < Flakes; i++)
        {
            var at = new Vector3(R(), R(), R()); var kind = new Vector4(R(), R(), (i + .5f) / Flakes, R()); for (int c = 0; c < 4; c++) _vertices[i * 4 + c] = new(at, Vector3.UnitY, kind, new(c is 0 or 3 ? -1 : 1, c < 2 ? -1 : 1));
            uint o = (uint)i * 4; (_indices[i * 6], _indices[i * 6 + 1], _indices[i * 6 + 2], _indices[i * 6 + 3], _indices[i * 6 + 4], _indices[i * 6 + 5]) = (o, o + 1, o + 2, o, o + 2, o + 3);
        }
        _flake = Stock.Core.Surface("sky_flake").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Mix, Order = 5 });
        _stream = Stock.Core.Surface("sky_stream").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Premultiplied, DepthTest = false, Cull = MaterialCull.Front, Fog = false, Order = -5 }).With("heights", new TextureMap(_heights, WrapS: 33071, WrapT: 33071));
    }

    /// <summary>One batch of each kind, for <see cref="Heaven.Every"/>.</summary>
    public void Every(Scene scene) { foreach (var look in (ShaderMaterial[])[_flake, _stream]) scene.Batches.Add(new(new Mesh(_vertices[..4], _indices[..6]) { Shading = look }, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Transparent }); }

    /// <param name="gone">How far the wind has carried the air, in metres.</param>
    /// <param name="shine">How much brighter a flake is than snow, against what the smoothing over several pictures takes from it.</param>
    /// <param name="amount">How many of the flakes fly, from 0 to 1.</param>
    /// <param name="free">How many metres around the eye stay without snow, as in a cabin.</param>
    public void Snow(Scene scene, in Sight sight, Vector3 wind, Vector3 gone, float amount, float light, float free = 0, float shine = 1)
    {
        if (amount <= .01f) return; var eye = sight.Eye; Vector3 near = new(9, 7, 9), far = new(34, 18, 34), wide = new(70, 26, 70); Instance A(Vector3 size, float large) => new(Matrix4x4.CreateScale(size), new(large, 0, 0, 0));
        var look = _flake.With("carry", new Vector4(gone, 1.15f)).With("gust", new Vector4(wind, MathF.Min(amount, 1))).With("gaze", new Vector4(sight.Forward, light)).With("mote", new Vector4(0, free, shine, 0));
        scene.Batches.Add(new(new Mesh(_vertices, _indices) { Shading = look }, amount > .35f ? [A(near, 1), A(near * 1.6f, 1.2f), A(far, 1.9f), A(wide, 3.4f)] : [A(near, 1), A(far, 1.8f)]) { Passes = RenderPass.Transparent, Bounds = new(eye - wide, eye + wide), Id = "flakes" });
    }
    /// <summary>Motes that hang in still air and show where a lamp shines through it.</summary>
    /// <param name="beam">From 0 to 1: below the ground nothing but the torch lights them, and outside its beam there are none.</param>
    public void Dust(Scene scene, in Sight sight, float amount, float beam = 0)
    {
        if (amount <= .01f) return; var size = new Vector3(9, 6, 9); float t = sight.Seconds;
        var look = _flake.With("carry", new Vector4(t * .035f, t * .012f, t * .021f, .02f)).With("gust", new Vector4(.03f, .01f, .02f, MathF.Min(amount, 1))).With("gaze", new Vector4(sight.Forward, 0)).With("mote", new Vector4(1, 0, 1, beam));
        scene.Batches.Add(new(new Mesh(_vertices, _indices) { Shading = look }, [new(Matrix4x4.CreateScale(size), new(.36f, 0, 0, 0))]) { Passes = RenderPass.Transparent, Bounds = new(sight.Eye - size, sight.Eye + size), Id = "motes" });
    }

    /// <summary>Snow that streams over the ground. The picture of the land below it follows the eye.</summary>
    /// <summary>How much of the falling snow in a storm Stream draws, in curtains. The even fog of the engine keeps the rest.</summary>
    public const float Share = .96f;
    /// <summary>How much of it is left where the eye is: 1 outside, little under a roof.</summary>
    public float Open { get; set; } = 1;
    public static bool Storm(World world, Vector3 eye) => world.Air.Snow > .12f && world.Level.Ground is { } land && eye.Y > land.Height(eye.X, eye.Z) - 1;
    public void Stream(Scene scene, World world, in Sight sight, float seconds)
    {
        var air = world.Air; float drift = air.Drift * (1 - air.Deep); var eye = sight.Eye; float fog = Storm(world, eye) ? Gale.Thick(air, 1) * Share * Open : 0; if ((drift <= .02f && fog <= 0) || world.Level.Ground is not { } land || (Gale.Speed(air) < .5f && fog <= 0)) return;
        if (land != _land || MathF.Abs(eye.X - _plot.X) > 14 || MathF.Abs(eye.Z - _plot.Y) > 14) Survey(land, eye);
        float under = land.Height(eye.X, eye.Z); if (fog <= 0 && (eye.Y - under > 40 || eye.Y < under - 1)) return;
        var way = Gale.Speed(air) > .01f ? Vector2.Normalize(air.Wind) : Vector2.UnitX; float G(float far) => Gale.Gust(air, seconds, eye + new Vector3(way.X, 0, way.Y) * far); var squall = world.Squall is { } q ? new Vector2(q.Front(seconds) - q.Along(eye), MathF.Max(1, MathF.Round(q.Deep * q.Strong)) + Math.Clamp(MathF.Atan2(q.Way.Y, q.Way.X) / MathF.Tau + .5f, 0, .999f)) : default;
        var look = _stream.With("plot", _plot with { W = fog }).With("span", new Vector4(_low, _range, drift, (Heaven.Still ? 56 : 16) + Math.Clamp(air.Dark, 0, .95f))).With("waves", new Vector4(G(-60), G(40), squall.X, squall.Y));
        var size = new Vector3(260, 120, 260); scene.Batches.Add(new(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Shading = look }, [new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(eye), Vector4.One)]) { Passes = RenderPass.Transparent, Id = "stream" });
    }
    private void Survey(Terrain land, Vector3 eye)
    {
        float x0 = MathF.Round(eye.X / Cell) * Cell, z0 = MathF.Round(eye.Z / Cell) * Cell, half = Across * Cell / 2; var high = new float[Across * Across]; (_land, _plot) = (land, new(x0, z0, Across * Cell, 0));
        for (int j = 0; j < Across; j++) for (int i = 0; i < Across; i++) high[j * Across + i] = land.Height(x0 - half + (i + .5f) * Cell, z0 - half + (j + .5f) * Cell);
        _low = high.Min(); _range = MathF.Max(1, high.Max() - _low); for (int i = 0; i < high.Length; i++) { int code = (int)((high[i] - _low) / _range * 65535); (_heights.Pixels[i * 4], _heights.Pixels[i * 4 + 1], _heights.Pixels[i * 4 + 3]) = ((byte)(code >> 8), (byte)code, 255); }
        _heights.MarkPixelsChanged();
    }
}
