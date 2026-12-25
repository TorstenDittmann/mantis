using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Doors that water has frozen shut, long after everybody was gone: a curtain of ice from the lintel to the floor. An axe opens it, and what falls lies there and stays.</summary>
/// <param name="doors">For each: the middle of its sill, the way across it, how wide and how high it is.</param>
internal sealed class IceCurtain(params (Vector3 At, Vector3 Across, float Wide, float High)[] doors) : Place
{
    private readonly int[] _bodies = new int[doors.Length], _broke = new int[doors.Length]; private readonly Mesh?[] _whole = new Mesh?[doors.Length], _stumps = new Mesh?[doors.Length]; private readonly ParticleEmitter?[] _shards = new ParticleEmitter?[doors.Length];
    private static ShaderMaterial Look() => Matter.Round("glacier", new Wear(.35f, .1f, .25f) { Tint = new(.34f, .45f, .52f, .22f) }, .4f);
    public bool Open(int door) => _bodies[door] < 0;

    public override void Lay(World world, Level level)
    {
        for (int i = 0; i < doors.Length; i++) { var (at, across, wide, high) = doors[i]; _broke[i] = -1; _shards[i] = null; _bodies[i] = level.Solid([RigidShape.Box(new(wide / 2, high / 2, .2f))], at + new Vector3(0, high / 2, 0), Exact.Turn(Vector3.UnitY, -MathF.Atan2(across.Z, across.X)), Stuff.Ice); }
    }
    /// <summary>It was opened before this moment.</summary>
    public void Clear(World world, int door) { if (_bodies[door] < 0) return; world.Level.Rigid.Remove(_bodies[door]); _bodies[door] = -1; }
    /// <summary>What hands can do at a door: strike until it comes down.</summary>
    public Handle Hack(int door) => new($"ice-{door}", doors[door].At + new Vector3(0, 1.4f, 0), "Break the ice with the axe", w => Break(w, door)) { Hold = 1.8f, Reach = 2.6f, Grip = "strike" };
    private void Break(World world, int door)
    {
        if (Open(door)) return; Clear(world, door); _broke[door] = world.Tick; var at = doors[door].At + new Vector3(0, 1.6f, 0); world.Say("collapse", at, -Vector3.UnitY, .8f, $"ice-{door}", "ice"); world.Hero.Shake = MathF.Max(world.Hero.Shake, .12f);
    }

    public override IEnumerable<float> Load(World world)
    {
        for (int i = 0; i < doors.Length; i++)
        {
            // Many thin ones side by side that have grown into each other, and a few in front that never reached the floor.
            var (at, across, wide, high) = doors[i]; var random = new Mason(900 + i); var points = new List<Vertex>(); var order = new List<uint>(); var out_ = Vector3.Cross(across, Vector3.UnitY); int n = (int)(wide / .19f); float Slope(float x) => high + .06f - 1.1f * MathF.Abs(x);
            for (int k = 0; k <= n; k++) { float x = (k / (float)n - .5f) * (wide - .1f), top = Slope(x); Marks.Icicle(points, order, at + across * x + out_ * (.10f * (random.Next() - .5f)) + new Vector3(0, top, 0), top + .02f, .10f + .05f * random.Next(), .11f + .06f * random.Next(), random); if (k % 4 == 3) yield return (i + .5f * k / n) / doors.Length; }
            for (int k = 0; k < 22; k++) { float x = (random.Next() - .5f) * wide; Marks.Icicle(points, order, at + across * x + out_ * ((k % 2 * 2 - 1) * (.16f + .16f * random.Next())) + new Vector3(0, Slope(x), 0), .25f + 1.7f * random.Next() * random.Next(), .035f + .05f * random.Next(), 0, random); }
            _whole[i] = new Mesh([.. points], [.. order]) { Shading = Look() }.Drawn(); yield return (i + .7f) / doors.Length; points = []; order = [];
            // What is left hangs along the two slopes of the lintel.
            for (int k = 0; k < 34; k++) { float x = (k / 33f - .5f) * wide; Marks.Icicle(points, order, at + across * x + out_ * (.30f * (random.Next() - .5f)) + new Vector3(0, Slope(x), 0), .22f + .85f * random.Next() * random.Next(), .07f + .07f * random.Next(), 0, random); }
            _stumps[i] = new Mesh([.. points], [.. order]) { Shading = Look() }.Drawn(); yield return (i + 1f) / doors.Length;
        }
    }

    private static readonly ParticleEffect Splinters = new() { Capacity = 160, Bursts = [new(0, 150)], Lifetime = new(.7f, 1.6f), Shape = ParticleShape.Box, ShapeSize = new(1.1f, 1.5f, 1.1f), Direction = -Vector3.UnitY, Spread = 1.4f, Speed = new(.4f, 3.2f), Gravity = new(0, -9.8f, 0), Size = new(.012f, .06f), Opacity = new(1, 1, 1, 0), StartColor = new(.70f, .80f, .88f), EndColor = new(.70f, .80f, .88f), Look = ParticleLook.Lit };
    private static ShaderMaterial? s_lumps;
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        for (int i = 0; i < doors.Length; i++)
        {
            var (at, across, wide, _) = doors[i]; if (Vector3.Distance(at, sight.Eye) > 40) continue; if ((Open(i) ? _stumps[i] : _whole[i]) is { } mesh) scene.Batches.Add(new(mesh, [new(Matrix4x4.Identity, Vector4.One)]) { Id = $"ice-curtain-{i}" }); if (!Open(i)) continue;
            // Lumps on both sides of the sill, and the way between them is free.
            float age = _broke[i] < 0 ? 9 : (world.Tick - _broke[i] + sight.Blend) / 60, down = MathF.Min(1, age * age * 2.6f); var out_ = Vector3.Cross(across, Vector3.UnitY); var random = new Mason(950 + i); var lumps = new Instance[64];
            for (int k = 0; k < lumps.Length; k++) { float side = k % 2 * 2 - 1, size = .07f + .24f * random.Next() * random.Next(), x = side * (wide / 2 - .55f * random.Next() * random.Next()), z = (random.Next() - .5f) * 1.5f, y = float.Lerp(.6f + 2.2f * random.Next(), size * .35f, down); lumps[k] = new(Matrix4x4.CreateScale(size, size * .7f, size * 1.4f) * Matrix4x4.CreateFromYawPitchRoll(random.Next() * 6, random.Next() * .5f + (1 - down) * 3, random.Next() * .5f) * Matrix4x4.CreateTranslation(at + across * x + out_ * z + new Vector3(0, y, 0)), Vector4.One); }
            scene.Batches.Add(new(Rubble.Bare(1, s_lumps ??= Look()), lumps) { Id = "ice-curtain-lumps" });
            if (_broke[i] >= 0 && age < 4) { _shards[i] ??= new(Splinters, (uint)(40 + i), at + new Vector3(0, 1.9f, 0), sight.Seconds); _shards[i]!.Advance(sight.Seconds); _shards[i]!.Draw(scene); }
        }
    }
}
