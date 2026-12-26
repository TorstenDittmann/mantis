using System.Numerics;
using Mantis.Core;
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

    public override void Lay(World world, Level level) { (Prowls, Herd) = (null, null); CrackedRoof.Lay(level); }
    public override void Tick(World world)
    {
        for (int i = 0; i < world.Beings.Count; i++)
        {
            if (world.Beings[i] is Shoggoth { Foe: true } it) it.Scent(Middle(world.Hero.Feet));
            else if (world.Beings[i] is Reach { Age: < 0 } arm) { var to = Exact.Lerp(arm.Hole, arm.End, .5f) - world.Hero.Feet; if (MathF.Abs(to.Y) < 3 && to.X * to.X + to.Z * to.Z < Early * Early) arm.Wake(world); }
        }
        if (_taken != null && world.Role != _taken) world.Be(_taken); Charges(world); if (Prowls != null) Prowl(world, Prowls);
    }

    // ---- Whoever it catches

    private Taken? _taken;
    /// <summary>It has the player. From now on nothing else happens until the light goes out.</summary>
    public void Take(World world, Shoggoth it) { if (_taken == null) world.Be(_taken = new Taken(it)); }

    // ---- Arms

    /// <summary>From how far away they notice somebody.</summary>
    public float Early { get; set; } = 13;
    /// <summary>Put an arm across a path: "low" to jump over, "high" to slide under, "left" and "right" for the half that it bars, "gap" for two that leave a slit.</summary>
    public static void Bar(World world, Path path, float s, string kind)
    {
        var (at, right) = (path.At(s), path.Right(s)); float high = kind switch { "low" => Reach.Low, "high" => Reach.High, _ => Reach.Half }, side = kind == "right" ? 1 : kind == "left" ? -1 : ((int)s & 1) * 2 - 1;
        world.Bring(new Reach($"arm-{path.Length:0}-{s:0}", at + Scale(right, side * 2.25f) + new Vector3(0, high, 0), at + Scale(right, kind is "low" or "high" or "gap" ? -side * 2.15f : side * .15f) + new Vector3(0, high, 0), kind) { Slit = ((int)s & 2) == 0 ? .38f : .62f });
    }

    // ---- The roof

    private readonly int[] _fuse = [-1, -1, -1]; public readonly int[] Fell = [-1, -1, -1];
    /// <summary>Seconds until a charge goes off. Whoever was buried or caught here gets a longer one.</summary>
    public float Fuse { get; private set; } = 2.8f;
    public static Vector3 Arch(int i) => Burrows.Out.At(Burrows.Arches[i]);
    /// <summary>The number of the arch that shut the tunnel behind the player, or -1.</summary>
    public int Shut { get; set; } = -1;
    public void Offer(World world)
    {
        Fuse = 2.8f + .4f * Math.Min(world.Again, 4);
        for (int k = 0; k < 3; k++) { int i = k; world.Level.Add(new($"arch-{i}", Arch(i) + Scale(Burrows.Out.Right(Burrows.Arches[i]), 1.9f) + new Vector3(0, 1.4f, 0), "Push dynamite into the crack", w => { _fuse[i] = (int)(Fuse * 60); w.Say("fuse", Arch(i), who: $"arch-{i}"); }) { Hold = .6f, Grip = "strike", Reach = 2.6f }); }
    }
    private void Charges(World world)
    {
        for (int i = 0; i < 3; i++) if (_fuse[i] > 0 && --_fuse[i] == 0) world.Blast(world.Level.Handle($"arch-{i}")?.At ?? Arch(i), 4.5f, 5, "charge");
        if (Shut >= 0) foreach (float push in CrackedRoof.Pushes) if (world.Tick - Down[Shut] == (int)(push * 60)) world.Say("shove", Arch(Shut), Vector3.UnitY, 1.5f, $"arch-{Shut}");
        for (int c = 0; c < world.Cues.Count; c++) if (world.Cues[c].Name == "blast") for (int i = 0; i < 3; i++) if (Down[i] < 0 && Length(world.Cues[c].At - Arch(i) - new Vector3(0, 2, 0)) < 5) Fall(world, i);
    }
    private void Fall(World world, int i)
    {
        Fell[i] = world.Time; Down[i] = world.Tick; var at = Arch(i); float s = Burrows.Arches[i], me = Burrows.Out.Near(world.Hero.Feet).S; world.Say("collapse", at, Vector3.UnitY, 3, $"arch-{i}"); if (MathF.Abs(me - s) < 3) world.Lose("buried");
        foreach (var being in world.Beings.ToArray()) if (being is Shoggoth it && it.Foe) { float there = Burrows.Out.Near(it.Feet).S; if (there < s + 3.5f && me > s) { it.Hold(world, 60, "rock"); Shut = i; } else it.Hold(world, 1.5f, "rock"); }
        // As deep as its stones lie, and a hand more for the pushes: nobody gets his eye into one of them.
        _heap = world.Level.Solid([RigidShape.Box(new(2.6f, 2.65f, 2.9f))], at + new Vector3(0, 2.25f, 0), Quaternion.Identity, Stuff.Rock);
    }
    private int _heap = -1;
    /// <summary>The same moments as <see cref="Fell"/> for the rules. Only the picture may use a clock that goes on in menus.</summary>
    public readonly int[] Down = [-1, -1, -1];
    /// <summary>Whether a fuse burns at an arch.</summary>
    public bool Burns(int i) => _fuse[i] > 0;
    /// <summary>The <see cref="World.Time"/> in which it throws the stones of the last arch out of its way, or less than 0.</summary>
    public int Broke { get; private set; } = -1;
    /// <summary>It comes through the stones of the last arch. They fly toward whoever stands on the other side.</summary>
    public void Break(World world)
    {
        if (_heap < 0 || Down[2] < 0) return; Broke = world.Time; Shut = -1; world.Level.Rigid.Remove(_heap); _heap = -1; world.Say("collapse", Arch(2), Burrows.Out.Way(Burrows.Arches[2]), 3, "arch-2"); world.Say("shove", Arch(2), Vector3.UnitY, 3, "arch-2");
    }

    // ---- Blind man's buff in the cave

    /// <summary>The one that looks for the two in the cave, or null.</summary>
    public Shoggoth? Prowls { get; set; }
    /// <summary>The birds that hide whoever stands among them.</summary>
    public Flock? Herd { get; set; }
    private Vector3 _aim; private int _sure, _bait, _long, _corner; private static readonly Vector3 P = BlindBirds.Polished;
    private static readonly Vector3[] Corners = [P + new Vector3(-3.4f, 0, 3), P + new Vector3(-4, 0, -6), P + new Vector3(3, 0, -4), P + new Vector3(4, 0, 5)];
    // First it goes past the birds and lies down before the way out, as if it knew.
    private static readonly Vector3[] First = [P + new Vector3(-1.4f, 0, -4.6f), P + new Vector3(-3.2f, 0, .5f), P + new Vector3(.4f, 0, 6.8f)];
    private int _rest;
    /// <summary>How many places it has looked at. After <see cref="Barred"/> it leaves the way out.</summary>
    public int Looked => _corner;
    public const int Barred = 3;
    /// <summary>How sure it is of the player, from 0 to 1.</summary>
    public float Sure => Math.Clamp(_sure / 90f, 0, 1);
    private void Prowl(World world, Shoggoth it)
    {
        var hero = world.Hero; float far = Length(hero.Feet - it.Feet); _long++; if (_bait > 0) _bait--;
        // It hears steps, sees light, and feels warmth that is close. A louder noise somewhere else draws it away.
        for (int i = 0; i < world.Cues.Count; i++) { var cue = world.Cues[i]; float loud = cue.Name switch { "squawk" => cue.Strength > .7f ? 14 : 0, "blast" => 60, "impact" => cue.What == "fire" ? 40 : 16, "shot" => 30, _ => 0 }; if (loud > Length(cue.At - it.Feet) && (cue.Name != "shot" || _bait == 0)) { _aim = Middle(cue.At); _bait = cue.Name == "impact" ? 420 : 200; if (cue.Name != "shot") _sure = 0; } }
        // Whoever was found here again and again is found a little later.
        float hides = Herd?.Cover ?? 0, dull = 1 - .12f * Math.Min(world.Again, 4); bool feels = far < (2.9f - 1.4f * hides) * dull || hero.Noise * (1 - .6f * hides) * dull > far || hero.Lit && _bait == 0 && far < 16 && world.Level.Sees(it.Feet + new Vector3(0, 2, 0), hero.Eye); if (_bait > 0 && far > 3 - 1.4f * hides) feels = false; _sure = Math.Clamp(_sure + (feels ? 3 : -1), 0, 150);
        // The mist does not last.
        if (_long > 60 * 55) _sure = 150; if (_sure > 60) { _aim = hero.Feet; _bait = 0; }
        else if (_bait == 0 && it.Arrived && ++_rest > (_corner == Barred ? 320 : _corner > Barred ? 100 : 0)) { _rest = 0; _aim = _corner < First.Length ? First[_corner] : Corners[(_corner - First.Length) % Corners.Length]; _corner++; }
        it.Act(_sure > 60 ? "hunt" : "search"); it.Go(_sure > 60 ? 3.1f : _bait > 0 ? 3.6f : _corner <= Barred ? 2.8f : 1.5f, _aim); if (_sure > 60 && far < 2.4f) { Prowls = null; Take(world, it); }
    }

    // ---- The picture: signs at the forks, stones that fall

    private static readonly Mesh Slab = Slate();
    /// <summary>A slab a metre and a half high, whose edges are broken off. UV is in metres from its middle, and green in the vertex colour marks its face.</summary>
    private static Mesh Slate()
    {
        const int n = 14; var v = new List<Vertex>(); var o = new List<uint>(); static float Rag(float t, int side) => .035f * MathF.Sin(t * 9 + side * 2.1f) + .02f * MathF.Sin(t * 23 + side * 5);
        // The outline, then the face, a bevel round it and the sides back into the rock.
        var rim = new List<Vector2>(); for (int side = 0; side < 4; side++) for (int k = 0; k < n; k++) { float t = k / (float)n * 2 - 1, r = Rag(t, side) * (1 - t * t); rim.Add(side switch { 0 => new(-.74f - r, t * .8f), 1 => new(t * .74f, .8f + r), 2 => new(.74f + r, -t * .8f), _ => new(-t * .74f, -.8f - r) }); }
        void Ring(Func<Vector2, Vector3> a, Func<Vector2, Vector3> b, bool face) { for (int i = 0; i < rim.Count; i++) { var (p, q) = (rim[i], rim[(i + 1) % rim.Count]); Vector3 A = a(p), B = a(q), C = b(q), D = b(p); var normal = face ? Vector3.UnitZ : Vector3.Normalize(Vector3.Cross(B - A, D - A)); if (Vector3.Dot(normal, new(A.X, A.Y, 1)) < 0) normal = -normal; uint at = (uint)v.Count; foreach (var x in new[] { A, B, C, D }) v.Add(new(x, normal, new(.5f, face ? 1 : 0, 0, 1), new(x.X, x.Y))); bool turn = Vector3.Dot(Vector3.Cross(C - A, D - A), normal) < 0; o.AddRange(turn ? [at, at + 2, at + 1, at, at + 3, at + 2] : [at, at + 1, at + 2, at, at + 2, at + 3]); } }
        Ring(_ => default, p => new(p * .955f, 0), true); Ring(p => new(p * .955f, 0), p => new(p, -.05f), false); Ring(p => new(p, -.05f), p => new(p, -.75f), false); return new([.. v], [.. o]);
    }
    private Instance[]? _signs; private readonly CrackedRoof _roof = new();
    private static Instance Sign(Path path, float s, float side, int points) { var (at, right, way) = (path.At(s), path.Right(s), path.Way(s)); var face = Vector3.Normalize(-way * .55f - right * side); var x = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, face)); var p = at + right * side * 2.0f + new Vector3(0, 1.85f, 0) + face * .10f; const float big = 1.25f; return new(new(x.X * big, x.Y * big, x.Z * big, 0, 0, big, 0, 0, face.X, face.Y, face.Z, 0, p.X, p.Y, p.Z, 1), new(points, s % 7 + side, 0, 1)); }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        // In the cave its light lies on the roof first, long before the thing itself is there.
        if (world.Find<Shoggoth>("it") is { Lantern: > 0 } it) { float near = Math.Clamp(1.25f - Length(it.Feet - P) / 34, .12f, 1), beat = .8f + .2f * MathF.Sin(sight.Seconds * 1.1f); var to = it.Feet - P; float far = MathF.Max(1, Length(to)); foreach (float share in (float[])[.75f, .1f, -.6f]) sight.Lights.Add(LocalLight.Point(P + Scale(to, share * 8 / far) with { Y = 0 } + new Vector3(0, 4.9f, 0), new Vector3(.34f, .72f, .32f) * (it.Lantern * near * near * beat * (90 + 60 * share)), 15) with { Specular = .25f, Scatter = 0 }); }
        _signs ??= [.. Burrows.Forks.SelectMany(f => { float s = Burrows.Home.Near(f).S + 5.6f; return new[] { Sign(Burrows.Home, s, 1, 5), Sign(Burrows.Home, s, -1, 5) }; }), .. Burrows.Wrong.SelectMany((path, i) => new[] { Sign(path, 5.6f, 1, i == 1 ? 6 : 4), Sign(path, 5.6f, -1, i == 1 ? 6 : 4) })];
        // A torch that comes from the side draws every edge of what is cut into them.
        if (world.Hero.Lit) foreach (var sign in _signs) { var at = sign.Model.Translation; var to = at - sight.Eye; float far = to.Length(); if (far > 17 || Vector3.Dot(to, sight.Forward) < 0 && !Swatches.Whole) continue; Vector3 x = Vector3.Normalize(new(sign.Model.M11, sign.Model.M12, sign.Model.M13)), face = new(sign.Model.M31, sign.Model.M32, sign.Model.M33); if (Vector3.Dot(face, to) > 0) continue; sight.Lights.Add(LocalLight.Point(at + x * (Vector3.Dot(x, to) > 0 ? -1.25f : 1.25f) + face * .42f + new Vector3(0, .9f, 0), new Vector3(1, .82f, .60f) * (1.5f * Math.Clamp((17 - far) / 4, 0, 1)), 3.2f) with { Scatter = 0, Specular = .4f }); }
        scene.Batches.Add(new(new Mesh(Slab.Vertices, Slab.Indices) { Shading = Burrows.Rock }, _signs) { Data = [.. _signs.Select(_ => new Vector4(1, 0, 0, 0))], Id = "sign" });
        _roof.Draw(scene, sight, Fell, _fuse, Shut, Fuse, Broke);
    }
}

/// <summary>The end of somebody who was too slow. It is over him before he has turned round, waits for a breath with all of its eyes on him, and closes.</summary>
internal sealed class Taken(Shoggoth it) : Role
{
    public const int Turned = 16, Looks = 62, Over = 88; private int _age; private Vector3 _from, _eye;
    public override void Begin(World world) { if (_age > 0) return; _from = it.Feet; _eye = world.Hero.Eye; it.Rest(); it.Act("hunt"); it.Eyes = .62f; if (world.Find<Person>("danforth") is { } friend && world.Hero.Flat(friend.Feet) < 4) { var back = Direction(it.Yaw, 0); var side = new Vector3(-back.Z, 0, back.X); var hero = world.Hero.Feet; if (Vector3.Dot(friend.Feet - hero, side) < 0) side = -side; /* He stumbles round us, so that nobody stands before it. */ if (Vector3.Dot(friend.Feet - hero, back) > .8f) friend.Go(4.2f, hero + Scale(back, 1.6f)); else friend.Go(4.2f, hero + Scale(side, 1.2f), hero + Scale(back, 1.6f)); } world.Say("catch", it.Head, world.Hero.Eye - it.Head, 2, it.Id); world.Say("stumble", world.Hero.Feet, Vector3.UnitY, 1, "hero"); }
    public override void Tick(World world, in PlayerCommand command)
    {
        var hero = world.Hero; _age++; var way = _eye - _from; way.Y = 0; float far = MathF.Max(.1f, Length(way)); way = Scale(way, 1 / far);
        // Its front is a metre and a half before its feet.
        float gap = _age < Looks ? 4.6f : 4.6f - 4.1f * MathF.Min(1, (_age - Looks) / 20f), t = Math.Clamp(_age / 14f, 0, 1); t = t * t * (3 - 2 * t); var at = _eye - Scale(way, _age < Looks ? far + (gap - far) * t : gap); it.Slide(new(at.X, _from.Y, at.Z)); it.Glare = Math.Clamp((_age - 20) / 40f, 0, .9f);
        // He falls backward and looks up at it.
        var to = Exact.Lerp(it.Feet, it.Head, .52f) - hero.Eye; double yaw = Math.Atan2(to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)), turn = yaw - hero.Yaw; turn -= Math.Round(turn / Math.Tau) * Math.Tau; double pull = _age < Turned ? .2 : .12;
        hero.Yaw += turn * pull; hero.Pitch += (pitch - hero.Pitch) * pull; float down = Math.Clamp(_age / 26f, 0, 1); down *= down; var (shake, _) = SinCos(_age * .9); hero.Eye = _eye - new Vector3(0, .78f * down, 0) + new Vector3(shake * .012f, 0, 0); hero.Roll = .14f * down; hero.Speed = 0;
        if (_age == Looks) world.Say("engulf", hero.Eye, default, 3, it.Id); if (_age >= Over) world.Lose("caught");
    }
    // Its light flares up in his face.
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        var to = Vector3.Normalize(it.Feet + new Vector3(0, 2.3f, 0) - sight.Eye); float flare = Math.Clamp(_age / 30f, 0, 1) * (1 - Math.Clamp((_age - Looks) / 22f, 0, 1)); var side = Vector3.Normalize(Vector3.Cross(to, Vector3.UnitY));
        sight.Lights.Add(LocalLight.Point(sight.Eye + side * .8f + new Vector3(0, .7f, 0), new Vector3(.75f, .9f, .5f) * 34 * flare, 9) with { Scatter = 0 }); sight.Lights.Add(LocalLight.Point(sight.Eye - side * 1.1f - new Vector3(0, .3f, 0), new Vector3(.3f, .66f, .3f) * 11 * flare, 9) with { Scatter = 0 });
    }
}

/// <summary>Both torches full on it. The player steps back and keeps the beam on the knot of eyes that wanders over its front. Held long enough, they all burst at once.</summary>
/// <param name="friend">Who holds the second torch, or null.</param>
internal sealed class Dazzle(Shoggoth it, Being? friend) : Role
{
    private readonly Walk _legs = new(); private int _age, _aim = -1; private readonly Shoggoth.Stare[] _eyes = it.Stares = [new(), new(), new()];
    /// <summary>How blind it is, from 0 to 1.</summary>
    public float Blind => (_eyes[0].Blind + _eyes[1].Blind + _eyes[2].Blind) / 3;
    public bool On { get; private set; }
    /// <summary>The eye that the beam is on, or the next one that is still open.</summary>
    public Vector3 Knot => Eye(Math.Max(0, _aim));
    private Vector3 Eye(int k) { var spot = ShoggothFlesh.Spot(k, it.Phase); var ahead = Direction(it.Yaw, 0); return it.Feet + Scale(ahead, .55f) + Scale(new Vector3(-ahead.Z, 0, ahead.X), spot.X) + new Vector3(0, 2.3f + spot.Y, 0); }
    public override void Begin(World world) { it.Phase = it.Flow; _legs.Begin(world); }
    public override void End(World world) => _legs.End(world);
    public override void Tick(World world, in PlayerCommand command)
    {
        _age++; _legs.Tick(world, command with { Held = command.Held & ~PlayerButtons.Sprint, Pressed = command.Pressed & ~PlayerButtons.Crouch }); var hero = world.Hero; it.Phase += 2.2f * World.Dt;
        // The beam is on whichever open eye is nearest to its middle. One that it finds starts, burns, and shuts for good. One that it leaves recovers.
        int found = -1, next = -1; float best = 1e9f, nearest = 1e9f;
        for (int k = 0; k < 3; k++)
        {
            if (_eyes[k].Shut) continue; var to = Eye(k) - hero.Eye; float far = Length(to), along = Dot(to, hero.Forward), off = along > 0 ? Length(to - Scale(hero.Forward, along)) : 99 + far; if (off < nearest) (next, nearest) = (k, off);
            if (hero.Lit && Length(it.Feet - hero.Feet) < 11 && off < .42f + far * .04f && off < best) (found, best) = (k, off);
        }
        // It keeps to one eye for as long as it can.
        if (_aim >= 0 && !_eyes[_aim].Shut && found >= 0 && found != _aim) { var to = Eye(_aim) - hero.Eye; float along = Dot(to, hero.Forward); if (along > 0 && Length(to - Scale(hero.Forward, along)) < .42f + Length(to) * .04f) found = _aim; }
        On = found >= 0; _aim = On ? found : _aim < 0 || _eyes[_aim].Shut || !hero.Lit ? next : _aim;
        for (int k = 0; k < 3; k++)
        {
            var eye = _eyes[k]; bool lit = k == found; eye.Bare += ((lit ? 1 : eye.Shut ? .45f : 0) - eye.Bare) * .07f; if (eye.Shut) continue; if (!lit) { eye.Lit = 0; eye.Blind = MathF.Max(0, eye.Blind - World.Dt / 7); continue; }
            if (++eye.Lit == 1) world.Say("flinch", Eye(k), default, 1, it.Id); if (eye.Lit > 30) eye.Blind = MathF.Min(1, eye.Blind + World.Dt * (friend != null ? 1 / 1.7f : 1 / 2.9f)); if (eye.Lit % 20 == 0) world.Say("sear", Eye(k), default, eye.Blind, it.Id); if (eye.Shut) { eye.Lit = 0; world.Say("shut", Eye(k), default, 1, it.Id); }
        }
        it.Glare = Blind;
        // It shrinks from the light and comes on without it.
        var way = it.Feet - hero.Feet; way.Y = 0; float gap = Length(way); it.Act(On && gap < 7.5f ? "recoil" : "hunt"); if (!On || gap < 4.6f || gap > 5.4f) { float step = (On ? gap < 5 ? .9f : -MathF.Min(4.5f, gap - 5) : -(1.7f + .8f * (1 - Blind))) * World.Dt; var s = Burrows.Out.Near(it.Feet).S; it.Slide(Burrows.Out.At(s - step)); }
        if (gap < 3.5f) Chase.Of(world).Take(world, it);
        // The free hand goes up between his face and it, and sinks when it shrinks from the light.
        float fears = Math.Clamp((8.5f - gap) / 2.5f, 0, 1) * (1 - .55f * Blind); if (fears > .05f) { float quiver = .004f + .007f * fears; hero.Limbs.Reach(false, new(.30f - .07f * fears + quiver * SinCos(_age * .83).Sin, -.46f + .36f * fears + quiver * SinCos(_age * 1.13).Cos, -.44f), new(-.32f, .92f, -.12f), new(.30f, .12f, 1), "open", 1.8f); }
    }
    public override CameraPose Eyes(World world) => _legs.Eyes(world);
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        _legs.Draw(scene, world, sight); if (friend == null) return; var from = friend.Feet + new Vector3(0, 1.35f, 0); sight.Lights.Add(LocalLight.Spot(from, new Vector3(1, .86f, .66f) * 70, 45, Vector3.Normalize(Knot - from), .16f, .5f));
    }
    public override PlayerCommand Guide(World world) { var look = Walk.Toward(world, Knot); return look with { LookX = look.LookX * 1.6, LookY = look.LookY * 1.6, MoveY = Length(it.Feet - world.Hero.Feet) < 5 ? -1 : 0 }; }
}
