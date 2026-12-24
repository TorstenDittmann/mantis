namespace MantisProject;

/// <summary>One shot: a piece of the town, the storm that crosses it, the camera and the lamps.</summary>
public abstract class Set
{
    public readonly Works Works; public readonly Props Props; public readonly Look Look;
    public readonly Storm Storm = new(); public readonly List<Rope> Ropes = []; public readonly Puffs Puffs; public Sky.Weather Weather = new();
    protected readonly List<Batch> Ground = [];
    protected readonly List<(Pieces.Body Body, (int, int)[] Copy, Matrix4x4 Offset)> Carried = [];
    protected Dice Dice;
    /// <summary>Ticks since the simulation of this set began, and the second that this is on the shot's own clock.</summary>
    public int Tick; public readonly int Before; public float Now(float blend) => (Tick - 1 + blend - Before) / 60f;
    public float Power = 1; public Vector4 Bolt;
    /// <summary>The town beyond the pieces that can break.</summary>
    protected readonly Backdrop Far;

    protected Set(uint seed, int before)
    {
        Before = before; Dice = new(seed * 7 + 1); Look = new(); Works = new(Look, seed); Props = new(Look); Puffs = new(Look, seed); Far = new(Look, seed, Clear);
    }

    protected Pieces Pieces => Works.Pieces;

    protected void Ready()
    {
        // Country as far as the horizon, below everything a set lays out itself.
        var far = Look.Land("grass", 40, new(.42f, .52f, .34f), "mud", 60, new(.6f, .55f, .48f), new(3, 0, .3f, 0)); Land(-4500, -4500, 4500, 4500, 500, far, static (_, _) => -.35f, static (x, z) => new(Forms.Noise(x * .003f, z * .003f, 9), 0, 0, 0));
        Works.Ready(); Puffs.Ready(); Ground.AddRange(Far.Batches());
        var moving = Carried.SelectMany(c => c.Copy).Select(c => c.Item1).ToHashSet(); Props.Freeze(moving.Contains);
    }

    public void Step()
    {
        float t = (Tick - Before) / 60f;
        Act(t);
        Works.Pieces.Step(Storm, Tick - Before);
        // Large pieces on their way into the lens get a nudge early on, so that they shoot past it.
        if (t >= -1)
        {
            var (eye, aim, _) = Camera(t); var right = Vector3.Normalize(Vector3.Cross(aim - eye, Vector3.UnitY));
            for (int i = 0; i < Pieces.Count; i++)
            {
                ref var p = ref Pieces.All[i]; if (p.State != Pieces.Mode.Free) continue; float wide = Max(p.Half.X, Max(p.Half.Y, p.Half.Z)); if (wide < .12f) continue;
                var d = p.At - eye; float when = -Vector3.Dot(d, p.Speed) / Max(p.Speed.LengthSquared(), 1); if (when is <= .02f or > .7f) continue;
                var pass = d + p.Speed * when; float miss = 1.1f + 3 * wide, gap = pass.Length(); if (gap >= miss) continue;
                var side = right * (Vector3.Dot(pass, right) < 0 ? -1 : 1) + new Vector3(0, .35f, 0); p.Speed += Vector3.Normalize(side) * Min((miss - gap) / when, 9);
            }
        }
        foreach (var r in Ropes) r.Step(Storm, t);
        foreach (var (at, speed, size, look) in Pieces.Breaks) if (Dice.Next() < .5f) Puffs.Dust(at, speed, Clamp(size * 1.6f, .5f, 2.6f), (Stuff)look);
        Puffs.Step(Storm, t, Pieces.Ground);
        Tick++;
    }
    protected virtual void Act(float t) { }
    public abstract (Vector3 Eye, Vector3 Aim, float Fov) Camera(float t);
    public virtual void Extra(Scene scene, float t) { }
    protected virtual void Lamps(float t, List<LocalLight> lights) { }

    readonly List<(Batch Batch, float At)> _strikes = [];
    /// <summary>A lightning channel from the cloud to the ground: a jagged path with side branches that thin out.</summary>
    protected void Strike(Vector3 foot, float height, float at)
    {
        var list = new List<Instance>();
        void Path(Vector3 a, Vector3 b, float wide, int depth)
        {
            int n = depth == 0 ? 42 : 14; var p = a; var drift = Vector3.Zero;
            for (int i = 1; i <= n; i++)
            {
                drift = drift * .6f + Dice.Ball() * Vector3.Distance(a, b) * (depth == 0 ? .028f : .05f); var q = Vector3.Lerp(a, b, i / (float)n) + (i < n ? drift : Vector3.Zero); var tail = p - q; float w = wide * (depth == 0 ? 1 : 1.1f - i / (float)n);
                list.Add(new(new(w, 0, 0, 0, tail.X, tail.Y, tail.Z, 0, 0, 0, w, 0, q.X, q.Y, q.Z, 1), new(w / wide * (depth == 0 ? 1 : .35f), 0, 0, 1)));
                if (depth == 0 && Dice.Next() < .16f || depth == 1 && Dice.Next() < .06f) Path(q, q + new Vector3(Dice.In(-1, 1), Dice.In(-.9f, -.2f), Dice.In(-1, 1)) * height * (depth == 0 ? .28f : .1f), wide * .4f, depth + 1);
                p = q;
            }
        }
        Score.Add(("thunder", foot + new Vector3(0, 200, 0), 1, at + .22f)); Path(foot + new Vector3(Dice.In(-.15f, .15f), 1, 0) * height, foot, 1.5f, 0);
        _strikes.Add((new(Puffs.Arc, [.. list]) { Passes = RenderPass.Transparent, Bounds = new(new(-9000), new(9000)) }, at));
    }

    public readonly List<(string Kind, Vector3 At, float Loud)> Cues = []; readonly Dictionary<string, int> _quiet = []; public Vector3? Hums, Rings;
    protected readonly List<(string Kind, Vector3 At, float Loud, float When)> Score = [];

    /// <summary>What the last tick sounded like: the largest breaks of each material, pieces that pass the lens, and what the set wrote down.</summary>
    public void Listen(Vector3 ear)
    {
        Cues.Clear(); float t = (Tick - 1 - Before) / 60f;
        void Cue(string kind, Vector3 at, float loud, int pause) { if (_quiet.GetValueOrDefault(kind) > Tick || !(loud >= .04f)) return; _quiet[kind] = Tick + pause; Cues.Add((kind, at, Min(loud, 1))); }
        foreach (var s in Score) if (Abs(t - s.When) < .5f / 60) Cues.Add((s.Kind, s.At, s.Loud));
        // Whole walls, roofs and towers first. A few big sounds tell more than many small ones.
        foreach (var kind in Pieces.Great.GroupBy(g => g.Kind switch { Pieces.Frame.Masonry => "wall", Pieces.Frame.Tower => "groan", Pieces.Frame.Shell => "tin", _ => "house" }))
        {
            var (_, at, force) = kind.MaxBy(g => g.Force / (1 + Vector3.Distance(g.At, ear) * .02f)); force *= 1 / (1 + Vector3.Distance(at, ear) * .004f);
            // One in a while is meant to be heard on its own. The others are a crowd behind it.
            if (kind.Key is "house" or "wall" && (force < .5f || _quiet.GetValueOrDefault("hero") > Tick)) Cue(kind.Key == "house" ? "wood" : "rubble", at, force * .45f, 12); else { if (kind.Key != "groan") _quiet["hero"] = Tick + 46; Cue(kind.Key, at, force, kind.Key == "groan" ? 90 : 13); }
        }
        foreach (var group in Pieces.Breaks.GroupBy(b => (Stuff)b.Look switch { Stuff.Brick or Stuff.Buff or Stuff.PaintedBrick or Stuff.Concrete => "rubble", Stuff.Glass or Stuff.Shop or Stuff.Clear => "glass", Stuff.Corrugated or Stuff.Steel or Stuff.Tank or Stuff.Car => "tin", _ => "wood" }))
        {
            float sum = 0; Vector3 at = default; foreach (var b in group) { float w = b.Size / (1 + Vector3.Distance(b.At, ear) * .06f); sum += w; at += b.At * w; }
            Cue(group.Key, at / sum, Min(.10f + .15f * Sqrt(sum), .5f), group.Key switch { "tin" => 19, "rubble" => 26, "glass" => 17, _ => 11 });
        }
        foreach (var b in Pieces.Bodies) if (b.Hit > 3 && b.Kind == null) Cue(b.Mass > 200000 ? "wall" : b.Mass > 900 ? "crash" : "tin", b.At, b.Hit * .075f, 40);
        for (int i = 0; i < Pieces.Count; i++)
        {
            ref var p = ref Pieces.All[i]; if (p.State != Pieces.Mode.Free) continue; float d = Vector3.DistanceSquared(p.At, ear);
            if (d < 20 && p.Speed.LengthSquared() > 150) { Cue("whoosh", p.At, .35f + p.Half.X * .5f, 8); if (_quiet["whoosh"] > Tick) break; }
        }
    }

    public Vector3 Eye;
    readonly List<LocalLight> _lights = [];
    public void Draw(Scene scene, float blend)
    {
        float t = Now(blend);
        Works.Pose(blend, Tick);
        foreach (var r in Ropes) r.Pose(blend, Eye);
        foreach (var (body, copy, offset) in Carried) Props.Set(copy, offset * body.Pose(blend));
        scene.Batches.AddRange(Ground); Works.Stock.Draw(scene); Props.Draw(scene); Puffs.Draw(scene, blend, Eye);
        foreach (var (batch, at) in _strikes) if (t > at && t < at + .5f && Flash(t, at) > .12f) scene.Batches.Add(batch);
        Extra(scene, t); _lights.Clear(); Lamps(t, _lights); scene.LocalLights = [.. _lights];
    }

    public static float Flash(float t, float at) { t -= at; return t < 0 ? 0 : (Exp(-t * 16) + (t > .11f ? .8f * Exp(-(t - .11f) * 11) : 0) + (t > .3f ? .35f * Exp(-(t - .3f) * 7) : 0)) * 1.1f; }

    protected static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
    protected static float Smooth(float a, float b, float v) { v = Clamp((v - a) / (b - a), 0, 1); return v * v * (3 - 2 * v); }

    /// <summary>A patch of ground from a height function. Colour: mix of the second scan, crossing marks, lane marks, place for puddles.</summary>
    protected Mesh Land(float x0, float z0, float x1, float z1, float step, ShaderMaterial shading, Func<float, float, float> height, Func<float, float, Vector4> color, Func<float, float, Vector2>? uv = null)
    {
        int nx = Math.Max(1, (int)Ceiling((x1 - x0) / step)), nz = Math.Max(1, (int)Ceiling((z1 - z0) / step)); var v = new Vertex[(nx + 1) * (nz + 1)]; var ids = new uint[nx * nz * 6]; int k = 0;
        for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++)
        {
            float x = x0 + (x1 - x0) * i / nx, z = z0 + (z1 - z0) * j / nz; const float e = .2f;
            var n = Vector3.Normalize(new(height(x - e, z) - height(x + e, z), 2 * e, height(x, z - e) - height(x, z + e)));
            v[j * (nx + 1) + i] = new(new(x, height(x, z), z), n, color(x, z), uv?.Invoke(x, z) ?? new(x, z));
        }
        for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++)
        {
            uint a = (uint)(j * (nx + 1) + i), b = a + 1, c = a + (uint)nx + 1, d = c + 1;
            ids[k++] = a; ids[k++] = c; ids[k++] = b; ids[k++] = b; ids[k++] = c; ids[k++] = d;
        }
        var mesh = new Mesh(v, ids) { Shading = shading }; Ground.Add(new(mesh, [new(Matrix4x4.Identity, Vector4.One)]) { StaticTransforms = true }); return mesh;
    }

    protected ShaderMaterial Asphalt(float puddles = .8f) => Look.Land("asphalt", 3, new(.62f, .64f, .68f), "debris", 2, new(.5f, .46f, .42f), new(1, puddles, 1, 0));
    protected ShaderMaterial Pavement(float puddles = .5f) => Look.Land("walk", 1.8f, new(.82f, .85f, .88f), "mud", 1.3f, new(.7f, .7f, .7f), new(2, puddles, 1, 0));
    protected ShaderMaterial Lawn(float puddles = .5f) => Look.Land("grass", 2, new(.50f, .66f, .40f), "mud", 1.3f, new(.8f, .72f, .62f), new(3, puddles, 1.2f, 0));
    protected ShaderMaterial Gravel(float puddles = .4f) => Look.Land("gravel", 2, new(1.1f, 1.05f, 1), "mud", 1.3f, new(.9f, .82f, .7f), new(4, puddles, 1.4f, 0));

    /// <summary>A utility pole with cross arm and insulators. Returns where the wires are tied.</summary>
    protected Vector3[] UtilityPole(Vector3 at, Vector3 along, float height = 10.5f)
    {
        along = Vector3.Normalize(along); var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, along)); var top = at + new Vector3(Dice.In(-.12f, .12f), height, Dice.In(-.12f, .12f));
        Works.Pole(at - Vector3.UnitY, top, .30f, Stuff.Timber, Works.Never);
        var arm = top - new Vector3(0, .7f, 0); Works.Beam(arm - side * 1.25f + along * .17f, arm + side * 1.25f + along * .17f, .11f, .09f, Stuff.Timber, Works.Never, -1, Vector3.UnitY, null, false);
        for (int s = -1; s <= 1; s += 2) Works.Beam(arm + side * (.75f * s) + along * .2f, arm - new Vector3(0, .75f, 0) + along * .17f, .04f, .02f, Stuff.Steel, Works.Never, -1, Vector3.UnitY, null, false);
        var ties = new Vector3[4];
        for (int i = 0; i < 4; i++)
        {
            var p = arm + side * (i < 2 ? -1.15f + i * .65f : .5f + (i - 2) * .65f) + along * .17f + new Vector3(0, .06f, 0);
            for (int k = 0; k < 3; k++) Works.Pole(p + new Vector3(0, k * .06f, 0), p + new Vector3(0, k * .06f + .045f, 0), .09f - k * .012f, Stuff.Trim, Works.Never, -1, new(.42f, .30f, .24f, 1));
            ties[i] = p + new Vector3(0, .2f, 0);
        }
        return ties;
    }

    protected void Wires(Vector3[] a, Vector3[] b, int links = 16, float slack = .006f) { for (int i = 0; i < a.Length; i++) Ropes.Add(new(Works, a[i], b[i], slack + Dice.In(0, .003f), links, .022f)); }

    /// <summary>Metres between a place and the edge of the core at its closest, from the first tick to the end of the shot.</summary>
    float Clear(float x, float z)
    {
        float best = 1e9f; for (int i = 0; i <= 24; i++) { float t = -Before / 60f + (Before / 60f + 6) * i / 24; var p = Storm.Axis(4, t); best = Min(best, Sqrt((p.X - x) * (p.X - x) + (p.Y - z) * (p.Y - z))); }
        return best - Storm.Core * 1.05f;
    }

    /// <summary>Whether a spot is free for the background town.</summary>
    protected Func<float, float, bool> Free = static (_, _) => true;

    /// <summary>
    /// Blocks of homes between two depths, with streets, pavements, trees and parked cars. Avenues run along z,
    /// streets along x every so many metres, and two rows of houses stand back to back between them.
    /// </summary>
    protected void Homes(float x0, float x1, float near, float far, float[] avenues, float pitch = 74, float dense = .92f)
    {
        var road = Asphalt(.6f); const float W = 4.2f;
        bool Avenue(float x, float gap) => avenues.Any(a => Abs(x - a) < gap);
        void Garden(float x, float z, float size)
        {
            if (!Free(x, z) || Avenue(x, W + 3) || Clear(x, z) < 0) return; bool deep = z < near - 90 || Abs(x) > 130; string kind = Dice.Next() < .3f ? "plane-tree" : "sugar-maple";
            Tree(kind + (deep ? ".far" : ".2"), new(x, 0, z), size, new Vector3(.52f, .64f, .42f) * Dice.In(.7f, 1.12f));
        }
        for (float z = near; z > far; z -= pitch)
        {
            // The street, then the row that faces it from behind and the row that faces the next one.
            Land(x0, z - W, x1, z + W, 7, road, (_, _) => .12f, (x, q) => new(0, 0, Avenue(x, 6) ? 0 : 1, .3f), (x, q) => new(q - z, x));
            foreach (float s in (float[])[-1, 1]) Far.Box(new((x0 + x1) * .5f, -.1f, z + s * (W + 2)), new(x1 - x0, .56f, 1.5f), Quaternion.Identity, Stuff.Concrete, Vector3.One);
            for (int row = 0; row < 2; row++)
            {
                float line = row == 0 ? z - W - 14 : z - pitch + W + 14; float x = x0 + Dice.In(4, 12);
                for (; x < x1 - 8; x += Dice.In(18.5f, 23))
                {
                    if (Avenue(x, 14)) { x += 9; continue; }
                    if (!Free(x, line)) continue;
                    if (Dice.Next() < dense) Far.House(new(x, .05f, line + Dice.In(-1.5f, 1.5f)), row == 0 ? 0 : PI); else for (int i = 0; i < 3; i++) Garden(x + Dice.In(-7, 7), line + Dice.In(-7, 7), Dice.In(.7f, 1.1f));
                    float back = row == 0 ? -1 : 1;
                    Garden(x + Dice.In(-9, 9), line + back * Dice.In(8, 14), Dice.In(.6f, 1.05f)); if (Dice.Next() < .75f) Garden(x + 10 + Dice.In(-1, 1), line - back * Dice.In(4, 8), Dice.In(.45f, .85f));
                    if (Dice.Next() < .3f && Clear(x, line) > 25) Props.Add(Dice.Pick(4) switch { 0 => "sedan-1988.2", 1 => "van-1992.2", 2 => "wagon-1984.2", _ => "pickup-1989.2" }, Turned(new(x + Dice.In(-5, 5), .13f, row == 0 ? z - 2.9f : z - pitch + 2.9f), PI / 2 * (row == 0 ? 1 : -1)), Paint(), .7f);
                }
            }
            for (float x = x0; x < x1; x += 38) if (Free(x, z) && Clear(x, z) > 6) Far.Mast(new(x, 0, z + W + 3.2f), Vector3.UnitX, 38);
        }
        foreach (float a in avenues)
        {
            Land(a - W, far, a + W, near + W, 7, road, (_, _) => .14f, (_, _) => new(0, 0, 1, .3f), (x, z) => new(x - a, z));
            foreach (float s in (float[])[-1, 1]) Far.Box(new(a + s * (W + 2), -.1f, (near + far) * .5f), new(1.5f, .58f, near - far), Quaternion.Identity, Stuff.Concrete, Vector3.One);
        }
    }
    protected Vector3 Paint() => Dice.Pick(6) switch { 0 => new(.36f, .02f, .015f), 1 => new(.55f, .56f, .56f), 2 => new(.03f, .035f, .04f), 3 => new(.06f, .09f, .15f), 4 => new(.62f, .60f, .55f), _ => new(.10f, .13f, .10f) };

    /// <summary>A belt of trees across the view, several deep. It closes the horizon.</summary>
    protected void Woods(float x0, float x1, float z, float deep, int count)
    {
        for (int i = 0; i < count; i++) Tree(i % 3 == 0 ? "plane-tree.far" : "sugar-maple.far", new(Dice.In(x0, x1), 0, z - deep * Dice.Next()), Dice.In(.9f, 1.6f), new Vector3(.46f, .58f, .42f) * Dice.In(.7f, 1.05f));
    }

    /// <summary>The old centre in the distance: brick blocks around a church, a water tower and the silos by the railway.</summary>
    protected void Centre(Vector3 at, int blocks, float spread)
    {
        Stuff[] bricks = [Stuff.Brick, Stuff.Buff, Stuff.PaintedBrick]; Vector3[] trims = [new(.8f, .78f, .7f), new(.3f, .36f, .32f), new(.24f, .2f, .16f)];
        for (int i = 0; i < blocks; i++) { float x = at.X + ((i + .5f) / blocks - .5f) * spread, z = at.Z + (i % 3) * -17 + Dice.In(-3, 3); if (Free(x, z)) Far.Block(new(x, .05f, z), 0, Dice.In(11, 17), Dice.In(12, 16), 2 + Dice.Pick(3), bricks[Dice.Pick(3)], trims[Dice.Pick(3)]); }
    }

    protected Matrix4x4 Turned(Vector3 at, float yaw, float scale = 1) => Matrix4x4.CreateScale(scale) * Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(at);

    protected void Tree(string name, Vector3 at, float scale, Vector3 tint)
    {
        float h = Props.Size(name).Max.Y; bool shrub = name.StartsWith("hazel");
        Props.Add(name, Turned(at, Dice.In(0, 6), scale), tint, 0, "", 0, m => !m.Contains("autumn"), shrub ? new(h * scale, .00022f, .8f, .05f) : new(h * scale, .00011f, .62f, .07f));
    }
}
