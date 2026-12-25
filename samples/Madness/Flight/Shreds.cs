using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>What flies when a wing meets rock: strips of its skin, chips of stone, sparks and the snow it knocks off the wall. Only a picture.</summary>
internal sealed class Shreds
{
    private struct Bit { public Vector3 At, Was, Way, Axis; public float Age, Life, Size, Spin; public int Kind; }
    private const int Most = 260; private const float Drag = 2.6f;
    private readonly Bit[] _bits = new Bit[Most]; private readonly PuffField _snow = new(90, new() { Erosion = .8f, Translucency = .6f, Billows = 3 }); private int _next, _seed, _shown;

    private float Roll() { uint h = (uint)(++_seed * 374761393 + 668265263); h = (h ^ h >> 13) * 1274126177; return (h ^ h >> 16) / 4294967295f; }
    private Vector3 Ball() => new(Roll() * 2 - 1, Roll() * 2 - 1, Roll() * 2 - 1);

    /// <summary>One tick of a wing on rock.</summary>
    /// <param name="way">How fast the wing goes, in metres per second.</param>
    /// <param name="off">Away from the rock.</param>
    public void Strike(Vector3 tip, Vector3 way, Vector3 off)
    {
        void Throw(int kind, int count, float keeps, float wild, float life, float size)
        {
            for (int k = 0; k < count; k++)
            {
                var at = tip + Ball() * .5f + way * World.Dt * Roll();
                _bits[_next] = new() { Kind = kind, At = at, Was = at, Way = way * (keeps * (.7f + .5f * Roll())) + off * (wild * Roll()) + Ball() * (wild * .6f), Axis = Vector3.Normalize(Ball() + new Vector3(0, .01f, 0)), Life = life * (.6f + .8f * Roll()), Size = size * (.5f + Roll()), Spin = 8 + 26 * Roll() }; _next = (_next + 1) % Most;
            }
        }
        Throw(0, 1, .92f, 5, 1.6f, .34f); Throw(1, 4, .80f, 7, 1.5f, .11f); Throw(2, 6, .88f, 9, .35f, .5f); Throw(3, 2, .84f, 4, 1.3f, 1.5f);
    }

    /// <summary>Ice that lets go of the nose and the wings: plates of it fly past the glass, and dust behind them.</summary>
    /// <param name="much">How much of all that the wings can carry.</param>
    public void Break(Plane plane, float much)
    {
        Vector3 On(Vector3 v) => Exact.Rotate(v, plane.Turn); int count = 10 + (int)(much * 90); for (int k = 0; k < count; k++)
        {
            bool nose = k % 3 == 0; float side = Roll() * 2 - 1; var from = nose ? new Vector3(side * .75f, .35f + .3f * Roll(), -6.9f) : new Vector3(MathF.CopySign(1.6f + 10 * Roll(), side), 1.5f, -2.6f); var at = plane.At + On(from);
            _bits[_next] = new() { Kind = k % 7 == 6 ? 3 : 4, At = at, Was = at, Way = plane.Velocity * (.86f + .1f * Roll()) + On(new Vector3(side * 3, nose ? 3.5f + 3 * Roll() : 1.5f, 0)) + Ball() * 1.5f, Axis = Vector3.Normalize(Ball() + new Vector3(0, .01f, 0)), Life = 1.1f + Roll(), Size = nose ? .08f + .16f * Roll() : .12f + .34f * Roll(), Spin = 5 + 15 * Roll() }; _next = (_next + 1) % Most;
        }
    }

    public void Tick()
    {
        for (int i = 0; i < Most; i++)
        {
            ref var b = ref _bits[i]; if (b.Age >= b.Life) continue; b.Age += World.Dt; b.Was = b.At;
            float slows = b.Kind is 1 or 4 ? .5f : b.Kind == 2 ? .8f : Drag; b.Way *= MathF.Max(0, 1 - slows * World.Dt); b.Way.Y -= (b.Kind switch { 1 or 4 => 9.8f, 0 => 4, 2 => 6, _ => 1 }) * World.Dt; b.At += b.Way * World.Dt;
        }
    }

    public void Draw(Scene scene, in Sight sight)
    {
        if (scene.Lighting is not { } light) return; float now = light.EyeTime.W; List<Instance> skin = [], stone = [], ice = [], sparks = []; _snow.Clear();
        // What a touch needs is made ready with the first picture of the flight, a grain of each far below, so that the first touch does not stop the picture.
        if (_shown < 3) { _shown++; var grain = new Instance(Matrix4x4.CreateScale(.001f) * Matrix4x4.CreateTranslation(sight.Eye - Vector3.UnitY * 40), Vector4.One); skin.Add(grain); stone.Add(grain); ice.Add(grain); sparks.Add(grain); _snow.Add(new(sight.Eye - Vector3.UnitY * 40, .01f, Vector3.One, .02f)); }
        foreach (var b in _bits)
        {
            if (b.Life <= 0 || b.Age >= b.Life) continue; var at = Vector3.Lerp(b.Was, b.At, sight.Blend); float age = MathF.Max(0, b.Age - (1 - sight.Blend) * World.Dt), left = 1 - age / b.Life, small = b.Size * MathF.Min(1, left * 4);
            var turn = Matrix4x4.CreateFromAxisAngle(b.Axis, b.Spin * age);
            if (b.Kind == 0) skin.Add(new(Matrix4x4.CreateScale(small * 2.2f, small * .9f, small) * turn * Matrix4x4.CreateTranslation(at), Vector4.One));
            else if (b.Kind == 1) stone.Add(new(Matrix4x4.CreateScale(small, small * .7f, small * 1.2f) * turn * Matrix4x4.CreateTranslation(at), Vector4.One));
            else if (b.Kind == 4) ice.Add(new(Matrix4x4.CreateScale(small * 1.5f, small * .32f, small) * turn * Matrix4x4.CreateTranslation(at), Vector4.One));
            else if (b.Kind == 2)
            {
                // A spark is a line as long as its way in a sixtieth of a second, seen from the plane that flies along.
                var z = Vector3.Normalize(b.Way + b.Axis * 6); var x = Vector3.Normalize(Vector3.Cross(MathF.Abs(z.Y) > .9f ? Vector3.UnitX : Vector3.UnitY, z)); var y = Vector3.Cross(z, x); float thin = .020f * left, runs = small * (.4f + .6f * left);
                sparks.Add(new(new Matrix4x4(x.X * thin, x.Y * thin, x.Z * thin, 0, y.X * thin, y.Y * thin, y.Z * thin, 0, z.X * runs, z.Y * runs, z.Z * runs, 0, at.X, at.Y, at.Z, 1), Vector4.One));
            }
            else { float grown = b.Size * (1 + 3.5f * (1 - left)); _snow.Add(new(at, grown, new(.84f, .88f, .95f), .42f * left * MathF.Min(1, age * 14), b.Spin / 34, Wear: .3f + .5f * (1 - left), Start: now - age - b.Spin, Height: grown * .8f)); }
        }
        if (skin.Count > 0) scene.Batches.Add(new(Strip, [.. skin]) { Id = "shreds" }); if (stone.Count > 0) scene.Batches.Add(new(Chip, [.. stone]) { Id = "shreds" }); if (ice.Count > 0) scene.Batches.Add(new(Plate, [.. ice]) { Id = "shreds" }); if (sparks.Count > 0) scene.Batches.Add(new(Spark, [.. sparks]) { Id = "shreds", Passes = RenderPass.Color }); if (_snow.Count > 0) _snow.Draw(scene);
    }

    /// <summary>A strip of sheet metal, bent and torn at its ends, seen from both sides.</summary>
    private static Mesh Bent()
    {
        var v = new List<Vertex>(); var n = new List<uint>(); float Edge(int i, int s) => s * (.5f - .16f * ((i * 7 + s * 3) % 5 / 4f)); Vector3 At(int i, int s) { float u = i / 6f; return new(u - .5f, .22f * MathF.Sin(u * 5) + .10f * s * u, Edge(i, s)); }
        for (int side = 0; side < 2; side++) for (int i = 0; i < 6; i++)
        {
            var (a, b, c, d) = (At(i, -1), At(i, 1), At(i + 1, 1), At(i + 1, -1)); if (side == 1) (b, d) = (d, b); var up = Vector3.Normalize(Vector3.Cross(b - a, c - a)); uint first = (uint)v.Count;
            foreach (var p in (Vector3[])[a, b, c, d]) v.Add(new(p, up, Vector4.One, new(p.X, p.Z))); n.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
        }
        return new([.. v], [.. n]) { Material = new PbrMaterial(new(.50f, .52f, .54f, 1), .85f, .42f) };
    }
    private static readonly Mesh Strip = Bent(), Chip = Geometry.Hull(ConvexHull.FromPoints([new(-.6f, 0, -.2f), new(.1f, .5f, -.4f), new(.6f, .1f, .1f), new(0, -.5f, .1f), new(-.2f, .2f, .6f), new(.3f, -.2f, -.6f), new(.2f, .3f, .4f)]), new PbrMaterial(new(.09f, .09f, .10f, 1), 0, .9f)),
        Plate = Geometry.Hull(ConvexHull.FromPoints([new(-.6f, 0, -.3f), new(.2f, .4f, -.5f), new(.6f, .1f, .2f), new(0, -.4f, .1f), new(-.3f, .2f, .6f), new(.4f, -.3f, -.5f), new(.3f, .3f, .5f), new(-.4f, -.3f, .3f)]), new PbrMaterial(new(.78f, .86f, .93f, 1), 0, .22f)),
        Spark = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(1, .6f, .25f, 1), 0, 1, Emissive: new(20, 7, 1.1f)) };
}
