using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>The plane that has come down too hard: the ski that breaks off and slides on ahead of it, and then the plane as it lies, on one ski and one wing.</summary>
internal sealed class Downed : Place
{
    private static readonly Vector3 Hub = new(2.1f, -2.2f, -1.6f); private Vector3 _at, _was, _way, _spin; private Quaternion _turn, _before; private bool _flies; private Matrix4x4? _lies;
    public static Downed Of(World world) => (Downed)world.Level.Places.First(p => p is Downed);
    /// <summary>Clear the field for the next day.</summary>
    public void Clear() { (_flies, _lies, _plane) = (false, null, null); _spray.Clear(); }
    // The snow that the leg and the belly throw up. The plane flies through it.
    private struct Clod { public Vector3 At, Was, Way; public float Size, Seed; public int Age; }
    private readonly List<Clod> _spray = []; private Plane? _plane; private int _thrown; private readonly PuffField _puffs = new(90, new() { Erosion = .9f, Translucency = .7f, Billows = 3 });
    private static float H(int i, int k) => Masonry.Hash(i, k, 3300);
    private void Plough()
    {
        for (int i = _spray.Count - 1; i >= 0; i--) { var c = _spray[i]; if (++c.Age > 85) { _spray.RemoveAt(i); continue; } c.Was = c.At; c.Way = c.Way * .975f - new Vector3(0, 9.8f * World.Dt * .7f, 0); c.At += c.Way * World.Dt; c.Size += 1.6f * World.Dt; _spray[i] = c; }
        if (_plane is not { } plane || !plane.Grounded) return; float fast = plane.Velocity.Length(); if (fast < 5) return;
        for (int k = 0; k < (fast > 25 ? 2 : 1) && _spray.Count < 90; k++) { int n = ++_thrown; float right = H(n, 1) < .7f ? 1.2f + 2.2f * H(n, 2) : -1.5f + 2 * H(n, 2); var at = plane.At + Exact.Rotate(new Vector3(right, -2.0f, -3.5f - 5 * H(n, 3)), plane.Turn); _spray.Add(new() { At = at, Was = at, Way = plane.Velocity * (.80f + .35f * H(n, 4)) + new Vector3((H(n, 5) - .5f) * 4, (2.5f + 5.5f * H(n, 6)) * MathF.Min(1, fast / 35), 0), Size = .5f + 1.1f * H(n, 7), Seed = H(n, 8) }); }
    }
    public override void Lay(World world, Level level) => Clear();
    public override IEnumerable<float> Load(World world) { Ski(); yield return 1; }

    /// <summary>The right ski breaks off now. It jumps up beside the window and is faster than the plane from then on.</summary>
    public void Snap(World world, Plane plane)
    {
        plane.Gone = 1; _flies = true; _plane = plane; _at = _was = plane.At + Exact.Rotate(Hub, plane.Turn); _turn = _before = plane.Turn; _way = plane.Velocity * 1.06f + Exact.Rotate(new Vector3(1.2f, 0, 0), plane.Turn) + new Vector3(0, 7.2f - MathF.Min(0, plane.Velocity.Y), 0); _spin = new(5.5f, 1.4f, 2.2f); world.Say("crash", _at, Vector3.UnitY, 1.1f, "plane");
    }
    /// <summary>It lies where it has stopped.</summary>
    public void Rest(Fly fly) => _lies = fly.Frame(1);
    public override void Tick(World world)
    {
        if (!_flies) return; Plough(); (_was, _before) = (_at, _turn); _way.Y -= 9.8f * World.Dt; _at += _way * World.Dt; float snow = (world.Level.Ground?.Height(_at.X, _at.Z) ?? 0) + .12f;
        // It jumps twice and then skims over the snow like a sledge that nobody holds.
        if (_at.Y < snow && _way.Y <= 0) { _at.Y = snow; _way = new(_way.X * .985f, _way.Y < -1.5f ? -_way.Y * .38f : 0, _way.Z * .985f); _spin *= .86f; if (_was.Y > snow + .1f) world.Say("touch", _at, Vector3.UnitY, .5f, "plane"); }
        float fast = _spin.Length(); if (fast > .02f) _turn = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(_spin / fast, fast * World.Dt) * _turn); if (_at.Y <= snow + .01f) _turn = Quaternion.Slerp(_turn, Quaternion.CreateFromAxisAngle(Vector3.UnitY, .5f), .06f);
    }
    private static Mesh Ski() => Planes.Part("lost-ski", s => { s.At = Matrix4x4.CreateTranslation(-Hub); Airframe.Leg(s, 1); s.At = Matrix4x4.Identity; }, Planes.Skin(new(.35f, .35f, .15f, 0), new(.3f, .954f, .45f, 0)));
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_flies) scene.Batches.Add(new(Ski(), [new(Matrix4x4.CreateFromQuaternion(Quaternion.Slerp(_before, _turn, sight.Blend)) * Matrix4x4.CreateTranslation(Vector3.Lerp(_was, _at, sight.Blend)), Vector4.One)]) { Id = "lost ski" });
        if (_spray.Count > 0 && scene.Lighting is { } light) { _puffs.Clear(); foreach (var c in _spray) { var at = Vector3.Lerp(c.Was, c.At, sight.Blend); float near = Vector3.Distance(at, sight.Eye), age = c.Age / 85f; _puffs.Add(new(at, c.Size * 2, new(.93f, .95f, 1), .85f * MathF.Min(1, (1 - age) * 2) * Math.Clamp((near - .8f) / 1.2f, 0, 1), c.Seed, Wear: .15f + .75f * age, Start: light.EyeTime.W - age - 5 * c.Seed)); } _puffs.Draw(scene); }
        if (_lies is { } lies && world.Role is not Fly) Planes.Draw(scene, lies, PlaneLook.Whole, [.1, .23, .36], eye: sight.Eye);
    }
}
