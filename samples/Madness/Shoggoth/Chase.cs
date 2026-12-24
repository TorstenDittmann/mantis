using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>What happens in the tunnels of chapter 13 beside the story: the trail that it follows, arms out of the walls, signs at the forks, roofs that fall, and how it looks for the two in the cave.</summary>
internal sealed class Chase : Place
{
    public static Chase Of(World world) { foreach (var place in world.Level.Places) if (place is Chase chase) return chase; throw new InvalidOperationException("Only chapter 13 has a chase."); }

    // ---- The trail

    /// <summary>The middle of the tunnel that a point is in, on its floor.</summary>
    public static Vector3 Middle(Vector3 at) { float best = 1e9f; var middle = at; foreach (var path in Burrows.All) { var (s, off) = path.Near(at); if (off < best) (best, middle) = (off, path.At(s)); } return best < 4 ? middle : at; }
    /// <summary>Points along a path, a few metres apart.</summary>
    public static Vector3[] Along(Path path, float from, float to, float step = 4) { int n = Math.Max(1, (int)(MathF.Abs(to - from) / step)); return [.. Enumerable.Range(1, n).Select(i => path.At(from + (to - from) * i / n))]; }

    public override void Lay(World world, Level level) { }
    public override void Tick(World world)
    {
        for (int i = 0; i < world.Beings.Count; i++)
        {
            if (world.Beings[i] is Shoggoth { Foe: true } it) it.Scent(Middle(world.Hero.Feet));
            else if (world.Beings[i] is Reach { Age: < 0 } arm) { var to = Exact.Lerp(arm.Hole, arm.End, .5f) - world.Hero.Feet; if (MathF.Abs(to.Y) < 3 && to.X * to.X + to.Z * to.Z < Early * Early) arm.Wake(world); }
        }
        Charges(world); if (Prowls != null) Prowl(world, Prowls);
    }

    // ---- Arms

    /// <summary>From how far away they notice somebody.</summary>
    public float Early { get; set; } = 8.5f;
    /// <summary>Put an arm across a path: "low" to jump over, "high" to slide under, "left" and "right" for the half that it bars.</summary>
    public static void Bar(World world, Path path, float s, string kind)
    {
        var (at, right) = (path.At(s), path.Right(s)); float high = kind switch { "low" => .24f, "high" => 1.42f, _ => 1.05f }, side = kind == "right" ? 1 : kind == "left" ? -1 : ((int)s & 1) * 2 - 1;
        world.Bring(new Reach($"arm-{path.Length:0}-{s:0}", at + Scale(right, side * 2.25f) + new Vector3(0, high, 0), at + Scale(right, kind is "low" or "high" ? -side * 2.15f : side * .15f) + new Vector3(0, high, 0), kind));
    }

    // ---- The roof

    private readonly int[] _fuse = [-1, -1, -1]; public readonly int[] Fell = [-1, -1, -1];
    public const float Fuse = 2.4f;
    public static Vector3 Arch(int i) => Burrows.Out.At(Burrows.Arches[i]);
    /// <summary>The number of the arch that shut the tunnel behind the player, or -1.</summary>
    public int Shut { get; private set; } = -1;
    public void Offer(World world)
    {
        for (int k = 0; k < 3; k++) { int i = k; world.Level.Add(new($"arch-{i}", Arch(i) + Scale(Burrows.Out.Right(Burrows.Arches[i]), 1.9f) + new Vector3(0, 1.4f, 0), "Push dynamite into the crack", w => { _fuse[i] = (int)(Fuse * 60); w.Say("fuse", Arch(i), who: $"arch-{i}"); }) { Hold = .6f, Grip = "strike", Reach = 2.6f }); }
    }
    private void Charges(World world)
    {
        for (int i = 0; i < 3; i++) if (_fuse[i] > 0 && --_fuse[i] == 0) world.Blast(world.Level.Handle($"arch-{i}")?.At ?? Arch(i), 4.5f, 5, "charge");
        for (int c = 0; c < world.Cues.Count; c++) if (world.Cues[c].Name == "blast") for (int i = 0; i < 3; i++) if (Fell[i] < 0 && Length(world.Cues[c].At - Arch(i) - new Vector3(0, 2, 0)) < 5) Fall(world, i);
    }
    private void Fall(World world, int i)
    {
        Fell[i] = world.Time; var at = Arch(i); float s = Burrows.Arches[i], me = Burrows.Out.Near(world.Hero.Feet).S; world.Say("collapse", at, Vector3.UnitY, 3, $"arch-{i}"); if (MathF.Abs(me - s) < 3) world.Lose("buried");
        foreach (var being in world.Beings.ToArray()) if (being is Shoggoth it && it.Foe) { float there = Burrows.Out.Near(it.Feet).S; if (there < s + 3.5f && me > s) { it.Hold(world, 60, "rock"); Shut = i; } else it.Hold(world, 1.5f, "rock"); }
        world.Level.Stub(at + new Vector3(-2.6f, -.4f, -1.6f), at + new Vector3(2.6f, 4.9f, 1.6f), Stuff.Rock);
    }

    // ---- Blind man's buff in the cave

    /// <summary>The one that looks for the two in the cave, or null.</summary>
    public Shoggoth? Prowls { get; set; }
    private Vector3 _aim; private int _sure, _bait, _long, _corner; private static readonly Vector3 P = BlindBirds.Polished;
    private static readonly Vector3[] Corners = [P + new Vector3(3, 0, -4), P + new Vector3(-4, 0, -6), P + new Vector3(-3, 0, 3), P + new Vector3(4, 0, 5), P + new Vector3(0, 0, -1)];
    /// <summary>How sure it is of the player, from 0 to 1.</summary>
    public float Sure => Math.Clamp(_sure / 90f, 0, 1);
    private void Prowl(World world, Shoggoth it)
    {
        var hero = world.Hero; float far = Length(hero.Feet - it.Feet); _long++; if (_bait > 0) _bait--;
        // It hears steps, sees light, and feels warmth that is close. A louder noise somewhere else draws it away.
        for (int i = 0; i < world.Cues.Count; i++) { var cue = world.Cues[i]; float loud = cue.Name switch { "squawk" => 14, "blast" => 60, "impact" => cue.What == "fire" ? 40 : 16, "shot" => 30, _ => 0 }; if (loud > Length(cue.At - it.Feet) && (cue.Name != "shot" || _bait == 0)) { _aim = Middle(cue.At); _bait = cue.Name == "impact" ? 420 : 200; if (cue.Name != "shot") _sure = 0; } }
        bool feels = far < 2.9f || hero.Noise > far || hero.Lit && _bait == 0 && far < 16 && world.Level.Sees(it.Feet + new Vector3(0, 2, 0), hero.Eye); if (_bait > 0 && far > 3) feels = false; _sure = Math.Clamp(_sure + (feels ? 3 : -1), 0, 150);
        // The mist does not last.
        if (_long > 60 * 55) _sure = 150; if (_sure > 60) { _aim = hero.Feet; _bait = 0; }
        else if (_bait == 0 && it.Arrived) { _corner++; _aim = Corners[_corner % Corners.Length]; }
        it.Act(_sure > 60 ? "hunt" : "search"); it.Go(_sure > 60 ? 3.1f : _bait > 0 ? 3.6f : 1.5f, _aim); if (_sure > 60 && far < 2.4f) world.Lose("caught");
    }

    // ---- The picture: signs at the forks, stones that fall

    private static readonly PbrMaterial Chalk = new(new(.42f, .43f, .40f, 1), 0, .8f), Stone = new(new(.12f, .12f, .125f, 1), 0, .8f);
    private static readonly Mesh Five = Star(5), Four = Star(4), Six = Star(6), Boulder = Lump();
    private static Mesh Star(int points)
    {
        var v = new List<Vertex>(); var o = new List<uint>();
        for (int i = 0; i < points * 2; i++) { Vector3 P(int k, float r) { var (s, c) = MathF.SinCos(k * MathF.PI / points); float far = (k % 2 == 0 ? 1 : .42f) * r; return new(s * far, c * far, 0); } uint n = (uint)v.Count; foreach (var p in new[] { P(i, .55f), P(i + 1, .55f), P(i + 1, .40f), P(i, .40f) }) v.Add(new(p, Vector3.UnitZ, Vector4.One, default)); o.AddRange([n, n + 1, n + 2, n, n + 2, n + 3]); }
        for (int i = 0; i < points; i++) { var (s, c) = MathF.SinCos(i * MathF.Tau / points); uint n = (uint)v.Count; foreach (var (x, y) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) }) v.Add(new(new(s * .72f + x * .05f, c * .72f + y * .05f, 0), Vector3.UnitZ, Vector4.One, default)); o.AddRange([n, n + 1, n + 2, n, n + 2, n + 3]); }
        return new([.. v], [.. o]) { Material = Chalk };
    }
    private static Mesh Lump()
    {
        var ball = Geometry.Cube; return new([.. ball.Vertices.Select(v => v with { Position = v.Position * (.9f + .25f * MathF.Sin(v.Position.X * 9 + v.Position.Y * 5 + v.Position.Z * 7)) })], ball.Indices) { Material = Stone };
    }
    private static Instance Sign(Path path, float s, float side) { var (at, right, way) = (path.At(s), path.Right(s), path.Way(s)); var face = Vector3.Normalize(-way * .55f - right * side); var x = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, face)); var p = at + right * side * 2.12f + new Vector3(0, 2.1f, 0) + face * .10f; return new(new(x.X, x.Y, x.Z, 0, 0, 1, 0, 0, face.X, face.Y, face.Z, 0, p.X, p.Y, p.Z, 1), Vector4.One); }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        var home = Burrows.Home; scene.Batches.Add(new(Five, [.. Burrows.Forks.SelectMany(f => { float s = home.Near(f).S + 5.6f; return new[] { Sign(home, s, 1), Sign(home, s, -1) }; })]) { Id = "sign" });
        for (int i = 0; i < Burrows.Wrong.Length; i++) scene.Batches.Add(new(i == 1 ? Six : Four, [Sign(Burrows.Wrong[i], 5.6f, 1), Sign(Burrows.Wrong[i], 5.6f, -1)]) { Id = "sign" });
        for (int i = 0; i < 3; i++) if (Fell[i] >= 0)
        {
            var at = Arch(i); float age = MathF.Max(0, sight.Tick - Fell[i]) / 60; scene.Batches.Add(new(Boulder, [.. Enumerable.Range(0, 34).Select(k => { float a = k * 2.399f, y = MathF.Max(k / 34f * 4.4f, 5 + k * .12f - 4.9f * age * age); return new Instance(Matrix4x4.CreateScale(.8f + k * 7 % 5 * .2f) * Matrix4x4.CreateFromYawPitchRoll(a * 3 + (y > k / 34f * 4.4f ? age * 3 : 0), a, a * 2) * Matrix4x4.CreateTranslation(at + new Vector3(MathF.Sin(a) * 1.9f, y, MathF.Cos(a) * 1.2f)), Vector4.One); })]) { Id = "rubble" });
        }
    }
}

/// <summary>Both torches full on it. The player steps back and keeps the beam on the knot of eyes that wanders over its front. Held long enough, they all burst at once.</summary>
/// <param name="friend">Who holds the second torch, or null.</param>
internal sealed class Dazzle(Shoggoth it, Being? friend) : Role
{
    private readonly Walk _legs = new(); private int _age;
    /// <summary>How blind it is, from 0 to 1.</summary>
    public float Blind { get; private set; }
    public bool On { get; private set; }
    public Vector3 Knot { get { var (s, c) = SinCos(_age / 60.0 * 1.15); var (u, _) = SinCos(_age / 60.0 * 1.9 + 1); var ahead = Direction(it.Yaw, 0); return it.Feet + Scale(ahead, .8f) + Scale(new Vector3(-ahead.Z, 0, ahead.X), s * 1.35f) + new Vector3(0, 2.2f + u * 1.1f + c * .2f, 0); } }
    public override void Begin(World world) => _legs.Begin(world);
    public override void End(World world) => _legs.End(world);
    public override void Tick(World world, in PlayerCommand command)
    {
        _age++; _legs.Tick(world, command with { Held = command.Held & ~PlayerButtons.Sprint, Pressed = command.Pressed & ~PlayerButtons.Crouch }); var hero = world.Hero; var to = Knot - hero.Eye; float far = Length(to), along = Dot(to, hero.Forward);
        On = hero.Lit && Length(it.Feet - hero.Feet) < 11 && along > 0 && Length(to - Scale(hero.Forward, along)) < .55f + far * .045f; Blind = Math.Clamp(Blind + World.Dt * (On ? friend != null ? 1 / 5.5f : 1 / 9f : -1 / 10f), 0, 1); it.Glare = Blind; if (On && _age % 20 == 0) world.Say("sear", Knot, default, Blind, it.Id);
        // It shrinks from the light and comes on without it.
        var way = it.Feet - hero.Feet; way.Y = 0; float gap = Length(way); it.Act(On && gap < 7.5f ? "recoil" : "hunt"); if (!On || gap < 4.6f || gap > 5.4f) { float step = (On ? gap < 5 ? .9f : -MathF.Min(4.5f, gap - 5) : -(1.7f + .8f * (1 - Blind))) * World.Dt; var s = Burrows.Out.Near(it.Feet).S; it.Slide(Burrows.Out.At(s - step)); }
        if (gap < 2.5f) world.Lose("caught");
    }
    public override CameraPose Eyes(World world) => _legs.Eyes(world);
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        _legs.Draw(scene, world, sight); if (friend == null) return; var from = friend.Feet + new Vector3(0, 1.35f, 0); sight.Lights.Add(LocalLight.Spot(from, new Vector3(1, .86f, .66f) * 70, 45, Vector3.Normalize(Knot - from), .16f, .5f));
    }
    public override PlayerCommand Guide(World world) { var look = Walk.Toward(world, Knot); return look with { LookX = look.LookX * 1.6, LookY = look.LookY * 1.6, MoveY = Length(it.Feet - world.Hero.Feet) < 5 ? -1 : 0 }; }
}
