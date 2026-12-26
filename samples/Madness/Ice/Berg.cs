using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// A berg as flat as a table that has run aground before the beach of chapter 1. The way in goes along its foot. The swell draws a boat toward it, and what
/// the summer has loosened comes down from its rim, always close to the wall.
/// </summary>
internal sealed class Berg(Sea sea) : Place
{
    public const float High = 23, North = 8, SouthEnd = 58;
    /// <summary>About where its long face stands, on X.</summary>
    public const float Face = -30;
    /// <summary>Whether its foot stands there, with room for whatever swims along it.</summary>
    public static bool Stands(float x, float z) => z is > 3 and < 68 && x < -28;
    /// <summary>Whether pieces come down beside a boat that passes.</summary>
    public bool Loose { get; set; }
    private readonly record struct Lump(Vector3 At, float Size, int Began, int Kind) { public const float Warn = 1.15f; }
    private readonly List<Lump> _lumps = []; private readonly List<Mesh> _wall = []; private Mesh? _top; private Mesh[] _ice = []; private int _next; private readonly List<(Vector3 At, int Tick)> _hits = []; private readonly List<ParticleEmitter> _spray = [];

    // ---- Its outline, west to east along the south, then north along the face, then back

    private const float Shift = 1312; private static (Vector2 At, Vector2 Out, float Along)[]? s_line;
    private static (Vector2 At, Vector2 Out, float Along)[] Line => s_line ??= Trace();
    private static (Vector2, Vector2, float)[] Trace()
    {
        Vector2[] corners = [new(-78, 66), new(-48, 63), new(-37, SouthEnd), new(-33, 47), new(-33.5f, 30), new(-32.5f, 18), new(-38, North + 1), new(-52, 3), new(-80, 9)]; var points = new List<Vector2>();
        for (int i = 0; i + 1 < corners.Length; i++) { var way = corners[i + 1] - corners[i]; float long_ = MathF.Sqrt(way.X * way.X + way.Y * way.Y), step = i is 0 or 7 ? 1.2f : .45f; for (float t = 0; t < long_; t += step) points.Add(corners[i] + way * (t / long_)); }
        for (int pass = 0; pass < 60; pass++) { var old = points.ToArray(); for (int i = 1; i < old.Length - 1; i++) points[i] = old[i] * .5f + (old[i - 1] + old[i + 1]) * .25f; }
        var line = new (Vector2, Vector2, float)[points.Count]; float along = Shift; for (int i = 0; i < points.Count; i++) { var d = points[Math.Min(points.Count - 1, i + 2)] - points[Math.Max(0, i - 2)]; float l = MathF.Sqrt(d.X * d.X + d.Y * d.Y); if (i > 0) { var s = points[i] - points[i - 1]; along += MathF.Sqrt(s.X * s.X + s.Y * s.Y); } line[i] = (points[i], new(-d.Y / l, d.X / l), along); } return line;
    }
    private const float Foot = -3;
    private static float Stands(float along, float y, bool fine, out WallShape.Place here)
    {
        // The same ice as the barrier, but this piece has swum for years: the sea has cut a notch into it, and below the notch a foot stands out.
        here = WallShape.At(along, MathF.Max(0, y) * 2.4f, fine); float notch = 1.1f * MathF.Exp(-(y - .55f) * (y - .55f) / .55f), foot = 1.5f * South.Smooth(-.1f, -1.4f, y); return (here.Out - 5) * .42f - notch + foot;
    }

    public override void Lay(World world, Level level)
    {
        _lumps.Clear(); _hits.Clear(); _next = 0; Loose = false; var line = Line;
        for (int i = 0; i + 4 < line.Length; i += 4)
        {
            var (a, o, along) = line[i]; var b = line[i + 4].At; float most = -9; for (int k = 0; k <= 4; k++) for (float y = -.4f; y < 3; y += .7f) most = MathF.Max(most, Stands(line[i + k].Along, y, true, out _)); var way = b - a; float long_ = MathF.Sqrt(way.X * way.X + way.Y * way.Y), yaw = MathF.Atan2(way.X, way.Y); var middle = (a + b) / 2 + o * (most - 1.5f);
            level.Solid([RigidShape.Box(new(1.5f, 4, long_ / 2 + .2f))], new(middle.X, 2, middle.Y), Turn(Vector3.UnitY, yaw), Stuff.Ice);
        }
    }

    public override void Tick(World world)
    {
        foreach (var lump in _lumps) Come(world, lump); _lumps.RemoveAll(l => (world.Tick - l.Began) / 60f > 14); if (!Loose) return;
        foreach (var boat in sea.Boats)
        {
            // The swell runs in under the wall and draws whatever swims there after it.
            float off = boat.At.X - Face; if (boat.At.Z is < North or > SouthEnd || off is < 0 or > 15) continue; float swell = SinCos(world.Tick / 60f / 5.5f * MathF.Tau).Sin; boat.Shove(new(-1, 0, 0), World.Dt * (.10f + .30f * MathF.Max(0, swell)) * South.Smooth(15, 5, off));
        }
        if (sea.Boats.Count == 0 || world.Tick < _next || sea.Boats[0] is not { } ours || ours.At.Z is < North + 4 or > SouthEnd + 4 || ours.At.X - Face > 17) return;
        float R(int k) => SeededNoise.At(world.Tick, k, 0, 655); _next = world.Tick + 130 + (int)(110 * R(1)); float z = Math.Clamp(ours.At.Z - 7 - 9 * R(2), North + 2, SouthEnd - 2); var skin = Skin(z, High - 2); _lumps.Add(new(skin + new Vector3(.8f + 3.2f * R(3), 1.5f, 0), .8f + 1.3f * R(4) * R(4), world.Tick, (int)(R(5) * 4) % 4)); world.Say("strain", skin, Vector3.UnitX, .9f, "berg");
    }
    /// <summary>A place on the long face, so high above the sea.</summary>
    public static Vector3 Skin(float z, float y) { var line = Line; int best = 0; float near = 99; for (int i = 0; i < line.Length; i++) if (line[i].Out.X > .5f && MathF.Abs(line[i].At.Y - z) < near) (near, best) = (MathF.Abs(line[i].At.Y - z), i); var (p, o, along) = line[best]; float r = Stands(along, y, true, out _); return new(p.X + o.X * r, y, p.Y + o.Y * r); }
    // Where a lump is: first it only leans, then it falls, then it comes up again and swims.
    private static (Vector3 At, bool Wet) Falls(in Lump lump, float t)
    {
        t -= Lump.Warn; if (t <= 0) return (lump.At - new Vector3(.8f * (1 - South.Smooth(-.6f, 0, t)), 0, 0), false); float down = MathF.Sqrt(2 * (lump.At.Y + .3f) / 9.81f); if (t < down) return (lump.At - new Vector3(0, 4.905f * t * t, 0), false);
        float wet = t - down; return (lump.At with { Y = -.10f * lump.Size - 2.6f * MathF.Exp(-wet * 1.1f) * MathF.Sin(MathF.Min(wet * 2.4f, 9.42f)) }, true);
    }
    private void Come(World world, in Lump lump)
    {
        float t = (world.Tick - lump.Began) / 60f; var (was, dry) = Falls(lump, t - World.Dt); var (at, wet) = Falls(lump, t); if (dry || !wet) return; sea.Water.Ripples!.Splash(new(at.X, at.Z), 1.2f + lump.Size, 1.1f * lump.Size); world.Say("splash", at, Vector3.UnitY, 1 + lump.Size, "berg"); world.Say("shatter", at, Vector3.UnitY, .7f, "berg"); _hits.Add((at, world.Tick));
        foreach (var boat in sea.Boats) { var local = boat.In(at with { Y = boat.At.Y }); float beam = Whaleboat.Wide / 2 + lump.Size * .5f; if (MathF.Abs(local.Z) < Whaleboat.Long / 2 && MathF.Abs(local.X) < beam) boat.Slam(world, boat.Out(new(local.X, .3f, local.Z)), Vector3.Normalize(new(.3f, -1, 0)), .8f + lump.Size); else if (Length(at - boat.At) < 6) boat.Shove(Vector3.Normalize((boat.At - at) with { Y = 0 }), .35f * lump.Size); }
    }

    // ---- How it looks

    public override IEnumerable<float> Load(World world)
    {
        if (_wall.Count > 0) yield break; foreach (float part in Looks.Prepare()) yield return part * .2f; var line = Line; const int Part = 48;
        for (int start = 0; start < line.Length - 1; start += Part)
        {
            int count = Math.Min(Part, line.Length - 1 - start), first = start; bool front = line[first + count / 2].Out.X > .4f; int up = front ? 84 : 40; var at = new Vector3[count + 1, up + 2]; var tone = new Vector4[count + 1, up + 2]; var uv = new Vector2[count + 1, up + 2];
            Parallel.For(0, count + 1, i =>
            {
                var (p, o, along) = line[first + i]; for (int j = 0; j <= up + 1; j++)
                {
                    // The rows lie closer near the water, where one sees them from a boat.
                    float v = MathF.Min(1, j / (float)up), y = Foot + (Top(p) - Foot) * MathF.Pow(v, 1.35f), r = Stands(along, y, front, out var here); if (j > up) { r -= 2.2f; y += .2f; } at[i, j] = new(p.X + o.X * r, y, p.Y + o.Y * r);
                    tone[i, j] = new(j >= up ? 1 : MathF.Max(.8f * South.Smooth(.95f, 1, v), .5f * here.Ledge * South.Smooth(.4f, .8f, v)), MathF.Max(here.Blue, .85f * South.Smooth(1.6f, .3f, y)), 0, j > up ? 1 : here.Shade * (.55f + .45f * South.Smooth(.2f, 1.5f, y))); uv[i, j] = new(along, y);
                }
            }); yield return .2f + .55f * (start + Part / 2) / line.Length;
            var points = new Vertex[(count + 1) * (up + 2)]; var corners = new List<uint>(count * up * 6); for (int i = 0; i <= count; i++) for (int j = 0; j <= up + 1; j++) { var n = Vector3.Cross(at[Math.Min(count, i + 1), j] - at[Math.Max(0, i - 1), j], at[i, Math.Min(up + 1, j + 1)] - at[i, Math.Max(0, j - 1)]); points[i * (up + 2) + j] = new(at[i, j], n.LengthSquared() > 1e-9f ? Vector3.Normalize(n) : Vector3.UnitY, tone[i, j], uv[i, j]); }
            for (int i = 0; i < count; i++) for (int j = 0; j <= up; j++) { uint a = (uint)(i * (up + 2) + j), b = a + (uint)up + 2; corners.AddRange([a, b, b + 1, a, b + 1, a + 1]); } _wall.Add(new Mesh(points, [.. corners]) { Shading = Looks.Cliff }.Drawn()); yield return .2f + .55f * (start + Part) / line.Length;
        }
        var lid = new Shape(); var middle = new Vector2(-62, 34); int all = line.Length - 1; lid.Sheet((u, v) => { var (p, o, along) = line[(int)MathF.Round(u * all)]; float r = Stands(along, Top(p), false, out _) - 2; var q = p + o * r; q = Vector2.Lerp(q, middle, v); return new(q.X, Top(q) + .2f + 1.6f * South.Smooth(0, .6f, v), q.Y); }, 150, 12, (u, v) => new(u * 60, v * 20), (_, _) => new(1, .1f, 0, 1)); _top = lid.Build(Looks.Cliff).Drawn(); yield return .85f;
        _ice = new Mesh[4]; for (int k = 0; k < 4; k++) { var one = new Shape(); FloeShape.Chunk(one, new(.5f, .36f, .42f), (uint)k * 41 + 19, 2, new(k == 0 ? .1f : .4f, k == 1 ? .6f : .25f, .3f, 1)); _ice[k] = one.Build(Looks.Floe).Drawn(); } yield return 1;
    }
    private static float Top(Vector2 p) => High + 1.8f * SeededNoise.Fractal(p / 21, 3, 657);

    private static readonly ParticleEffect Splash = new() { Capacity = 90, Bursts = [new(0, 46), new(.08f, 26)], Lifetime = new(.7f, 1.7f), Shape = ParticleShape.Sphere, ShapeSize = new(.5f), Direction = Vector3.UnitY, Spread = .42f, Speed = new(3, 9.5f), Gravity = new(0, -9.5f, 0), Drag = .5f, Size = new(.10f, .55f), SizeCurve = new(.5f, 1, 1.5f, 2), Opacity = new(.8f, .6f, .3f, 0), StartColor = new(.80f, .86f, .90f), EndColor = new(.80f, .86f, .90f), Look = ParticleLook.Puff };
    private static readonly ParticleEffect Dust = new() { Capacity = 60, Rate = 26, Duration = 1.2f, Lifetime = new(1.4f, 2.8f), Shape = ParticleShape.Box, ShapeSize = new(.5f, .2f, .8f), Direction = -Vector3.UnitY, Spread = .2f, Speed = new(.3f, 1.5f), Gravity = new(.2f, -4.5f, 0), Drag = .8f, Size = new(.10f, .5f), SizeCurve = new(.4f, 1, 1.6f, 2.2f), Opacity = new(.7f, .5f, .25f, 0), StartColor = new(.84f, .88f, .92f), EndColor = new(.88f, .91f, .94f), Look = ParticleLook.Puff };
    private readonly HashSet<int> _dusted = [];
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_top == null) return; var here = new[] { new Instance(Matrix4x4.Identity, Vector4.One) }; foreach (var wall in _wall) scene.Batches.Add(new(wall, here) { StaticTransforms = true, Id = "berg" }); scene.Batches.Add(new(_top, here) { StaticTransforms = true, Id = "berg_top" });
        foreach (var lump in _lumps) { float t = (world.Tick - 1 + sight.Blend - lump.Began) / 60f; var (at, wet) = Falls(lump, t); float turn = MathF.Max(0, t - Lump.Warn) * (wet ? 0 : 2.2f) + lump.Began; scene.Batches.Add(new(_ice[lump.Kind], [new(Matrix4x4.CreateScale(lump.Size) * Matrix4x4.CreateRotationX(turn) * Matrix4x4.CreateRotationY(lump.Began) * Matrix4x4.CreateTranslation(at), new(1, 0, 0, 1))]) { Id = "berg_lump" }); if (_dusted.Add(lump.Began)) _spray.Add(new(Dust, (uint)lump.Began, lump.At, sight.Seconds - t)); }
        foreach (var (at, tick) in _hits) _spray.Add(new(Splash, (uint)tick, at with { Y = .1f }, sight.Seconds - (world.Tick - 1 + sight.Blend - tick) / 60f)); _hits.Clear(); if (_spray.Count > 12) _spray.RemoveRange(0, _spray.Count - 12); foreach (var emitter in _spray) { emitter.Advance(sight.Seconds); emitter.Draw(scene); }
    }
}
