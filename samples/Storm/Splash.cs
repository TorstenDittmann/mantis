using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// Water that breaks on the ship. Art/splash.cpp computed how a wave hits her side and how her bow falls into a crest, and
/// Art/splash.py wrote the paths of 24,576 pieces of that water into a picture. Art/spray.glsl moves them on the GPU, so
/// a splash costs one draw and never repeats a frame.
/// </summary>
internal sealed class Splash
{
    public const int Keys = 46;
    private const int Pieces = 24576, Wide = 2048, Blocks = Pieces / Wide, Ways = 8;
    /// <summary>Seconds until the last of the water has come down.</summary>
    public const float Lasts = (Keys - 1.1f) / 10;
    private readonly ShaderMaterial _look;
    private readonly Vertex[] _all, _some;
    private readonly Vector3[] _middle = new Vector3[Pieces];
    private readonly Mesh?[] _order = new Mesh?[Ways * 2];

    public Splash(string picture)
    {
        using var stream = Models.Open(picture, "splash");
        var paths = Assets.ReadPng(stream);
        _look = Models.Assets.Surface("splash").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new() { Blend = MaterialBlend.Premultiplied, DepthWrite = false, Cull = MaterialCull.None, Fog = false })
            .With("paths", new TextureMap(paths, WrapS: 33071, WrapT: 33071, MinFilter: 9728, MagFilter: 9728)).With("clumps", Clumps);
        // Where each piece is in the middle of its flight, to draw the far ones first.
        for (int n = 0; n < Pieces; n++)
        {
            const int Key = 14;
            int at = (n / Wide * Keys + Key) * Wide + n % Wide, low = at + Blocks * Keys * Wide;
            var p = paths.Pixels;
            _middle[n] = new Vector3(p[at * 4] * 256 + p[low * 4], p[at * 4 + 1] * 256 + p[low * 4 + 1], p[at * 4 + 2] * 256 + p[low * 4 + 2]) / 512 - new Vector3(64, 20, 64);
        }
        (_all, _some) = (Corners(1), Corners(3));
    }

    private static TextureMap? _clumps;
    private static TextureMap Clumps
    {
        get
        {
            if (_clumps is not null) return _clumps;
            using var stream = Models.Open("clumps.png", "splash");
            return _clumps = new(Assets.ReadPng(stream), WrapS: 33071, WrapT: 33071, Anisotropy: 4);
        }
    }

    /// <summary>A square for every piece, or for one of a few.</summary>
    private static Vertex[] Corners(int step)
    {
        var corners = new Vertex[Pieces / step * 4];
        for (int n = 0; n < Pieces / step; n++)
            for (int c = 0; c < 4; c++)
            {
                float x = c is 1 or 2 ? .5f : -.5f, y = c >= 2 ? .5f : -.5f;
                corners[n * 4 + c] = new(new(x, y, n * step), Vector3.UnitZ, Vector4.One, new(x + .5f, .5f - y));
            }
        return corners;
    }

    /// <summary>The pieces in the order that suits an eye in one of eight directions.</summary>
    private Mesh Ordered(int way, bool all)
    {
        ref var mesh = ref _order[way * 2 + (all ? 0 : 1)];
        if (mesh is not null) return mesh;
        int step = all ? 1 : 3, count = Pieces / step;
        float a = way * 2 * PI / Ways;
        var to = new Vector3(Cos(a), .15f, Sin(a));
        var order = new int[count];
        var depth = new float[count];
        for (int n = 0; n < count; n++) (order[n], depth[n]) = (n, Vector3.Dot(_middle[n * step], to));
        Array.Sort(depth, order);
        var indices = new uint[count * 6];
        for (int i = 0; i < count; i++)
        {
            uint v = (uint)order[i] * 4;
            (indices[i * 6], indices[i * 6 + 1], indices[i * 6 + 2], indices[i * 6 + 3], indices[i * 6 + 4], indices[i * 6 + 5]) = (v, v + 1, v + 2, v, v + 2, v + 3);
        }
        return mesh = new(all ? _all : _some, indices) { Shading = _look };
    }

    /// <summary>Draws a splash of the given age. The matrix puts the simulated water into the world and may mirror it.</summary>
    public void Draw(Scene scene, in Matrix4x4 at, float age, float seed, float strength, Vector3 eye)
    {
        if (age is < 0 or > Lasts || !Matrix4x4.Invert(at, out var back)) return;
        var here = Vector3.Transform(new Vector3(0, 6, 0), at);
        float far = Vector3.Distance(here, eye), size = new Vector3(at.M21, at.M22, at.M23).Length();
        if (far > 1400) return;
        var from = Vector3.Transform(eye, back) - new Vector3(0, 6, 0);
        int way = ((int)Round(Atan2(from.Z, from.X) / (2 * PI) * Ways) + Ways) % Ways;
        bool all = far < 120 * size;
        float left = strength * Sea.Smooth(Lasts, Lasts - 1.1f, age);
        var reach = new Vector3(62, 60, 62) * size;
        scene.Batches.Add(new(Ordered(way, all), [new(at, new(age, all ? 1 : 1.62f, seed, left))]) { Passes = RenderPass.Transparent, Bounds = new(here - reach, here + reach) });
    }
}
