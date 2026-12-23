using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>
/// The stream: running water in the pools, sheets that fall from one to the next, and the foam and spray where they
/// land. The pools are a <see cref="River"/> drawn by <see cref="WaterGeometry"/>. The spray is particles.
/// </summary>
internal sealed class Brook
{
    private const float Gravity = 9.81f;
    private readonly WaterGeometry _pools = new(new Water(null, null, null, Hill.Stream)) { Rivers = new(new(.62f, .17f, .15f), new(.016f, .062f, .058f), .1f, .5f, .8f) };
    private readonly List<Batch> _sheets = [];
    private readonly List<(Vector3 Foot, Vector2 Way, float Drop)> _feet = [];
    private readonly List<ParticleEmitter> _spray = [];

    private static readonly ParticleEffect Mist = new()
    {
        Capacity = 40, Rate = 15, Lifetime = new(1.1f, 2), Shape = ParticleShape.Box, ShapeSize = new(.9f, .08f, .25f), Spread = .8f, Speed = new(.3f, .9f), Gravity = new(0, -.25f, 0), Drag = 1.2f,
        Size = new(.3f, .6f), SizeCurve = ParticleCurve.Line(.6f, 2.1f), Opacity = new(0, .16f, .09f, 0), StartColor = new(.86f, .9f, .93f), EndColor = new(.86f, .9f, .93f), Look = ParticleLook.Lit
    };
    private static readonly ParticleEffect Drops = new()
    {
        Capacity = 90, Rate = 85, Lifetime = new(.35f, .75f), Shape = ParticleShape.Box, ShapeSize = new(1, .03f, .2f), Spread = .75f, Speed = new(1.3f, 3), Gravity = new(0, -Gravity, 0),
        Size = new(.025f, .06f), Opacity = new(.9f, .85f, .7f, 0), StartColor = new(.88f, .93f, .96f), EndColor = new(.88f, .93f, .96f), Look = ParticleLook.Lit, Stretch = .035f
    };

    public Brook(SurfaceShader fall, SurfaceShader foam)
    {
        ShaderMaterial Look(SurfaceShader shader, int order) => shader.CreateMaterial(new PbrMaterial(Vector4.One, 0, .4f), new MaterialState { Blend = MaterialBlend.Mix, Order = order });
        var (sheet, froth) = (Look(fall, -7), Look(foam, -8));
        foreach (var f in Hill.Falls)
        {
            var side = new Vector2(-f.Way.Y, f.Way.X);
            // Drops leave the lip at the speed of the stream and fall freely.
            float speed = f.Drop > 4 ? 2.1f : 1.45f, time = Sqrt(2 * f.Drop / Gravity);
            const int wide = 12, tall = 18;
            var vertices = new Vertex[(wide + 1) * (tall + 1)];
            for (int row = 0; row <= tall; row++)
                for (int column = 0; column <= wide; column++)
                {
                    // The first two rows lie on the pool above.
                    float t = row < 2 ? (row - 2) * .28f : time * (row - 2) / (tall - 2), down = Max(t, 0), across = 2f * column / wide - 1;
                    // The middle has more water and leaps farther.
                    float ahead = speed * t * (1.12f - .3f * across * across) + .06f, x = across * f.Half * (1 + .1f * down / time);
                    var at = new Vector2(f.Lip.X, f.Lip.Z) + f.Way * ahead + side * x;
                    float y = f.Lip.Y + .035f - Gravity * down * down / 2;
                    var normal = Vector3.Normalize(new Vector3(f.Way.X, 0, f.Way.Y) * (Gravity * down + .1f) + new Vector3(0, speed, 0) + new Vector3(side.X, 0, side.Y) * across * .5f);
                    vertices[row * (wide + 1) + column] = new(new(at.X, y, at.Y), normal, new(Abs(across), down / time, f.Drop, 1), new(x, t + .56f));
                }
            _sheets.Add(new(new Mesh(vertices, View.Weave(wide, tall)) { Shading = sheet }, [new(Identity, Vector4.One)]) { Passes = RenderPass.Transparent, StaticTransforms = true });

            var foot = new Vector2(f.Lip.X, f.Lip.Z) + f.Way * (speed * time);
            float level = f.Lip.Y - f.Drop;
            _feet.Add((new(foot.X, level, foot.Y), f.Way, f.Drop));
            var pool = new Vertex[(wide + 1) * (tall + 1)];
            for (int row = 0; row <= tall; row++)
                for (int column = 0; column <= wide; column++)
                {
                    float x = (2f * column / wide - 1) * 1.75f, z = -.9f + 5.4f * row / tall;
                    // Down the stream the foam keeps to its middle.
                    float middle = foot.Y + f.Way.Y * z;
                    var at = new Vector2(float.Lerp(foot.X + f.Way.X * z, Hill.StreamX(middle), Math.Clamp(z / 2, 0, 1)), middle) + side * x;
                    float rim = 1 - Smooth((Abs(x) - 1.25f) / .5f);
                    float tilt = Hill.Stream.Sample(at.X, at.Y, out float height, out _, out _) && Abs(height - level) < .3f ? height : level;
                    pool[row * (wide + 1) + column] = new(new(at.X, tilt + .025f, at.Y), Vector3.UnitY, new(1, 1, 1, rim), new(x, z));
                }
            _sheets.Add(new(new Mesh(pool, View.Weave(wide, tall)) { Shading = froth }, [new(Identity, Vector4.One)]) { Passes = RenderPass.Transparent, StaticTransforms = true });
        }
    }

    private static float Smooth(float t) => (t = Math.Clamp(t, 0, 1)) * t * (3 - 2 * t);

    public void Draw(Scene scene, Vector3 eye, float blend, float time)
    {
        _pools.Append(scene, blend);
        scene.Batches.AddRange(_sheets);
        // A replay can jump back or far ahead.
        if (_spray.Count > 0 && (_spray[0].Time > time + .1f || _spray[0].Time < time - 4)) _spray.Clear();
        if (_spray.Count == 0)
            for (int i = 0; i < _feet.Count; i++)
            {
                var (foot, _, drop) = _feet[i];
                float start = Max(0, Floor(time) - 3), more = drop > 4 ? 2.2f : 1;
                _spray.Add(new(more > 1 ? Mist with { Size = new(.8f, 1.6f), Speed = new(.6f, 2.2f), Lifetime = new(2, 3.6f), Capacity = 80, Rate = 22, ShapeSize = new(1.4f, .2f, .5f) } : Mist, (uint)(300 + i), foot + new Vector3(0, .1f, 0), start));
                _spray.Add(new(Drops, (uint)(340 + i), foot + new Vector3(0, .05f, 0), start));
            }
        for (int i = 0; i < _spray.Count; i++)
        {
            var spray = _spray[i];
            var way = _feet[i / 2].Way;
            spray.Wind = new(way.X * .5f + .3f, 0, way.Y * .5f);
            spray.Advance(time);
            if (Vector3.DistanceSquared(eye, spray.Position) < 75 * 75) spray.Draw(scene);
        }
    }
}
