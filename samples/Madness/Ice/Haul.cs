using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The loads that the first boats left on the ice at the edge of the beach, on the day when that ice breaks off. They lie on floes that drift out.
/// Carry them, or throw them to somebody who catches. What falls into the water is gone for the rest of the story.
/// </summary>
internal sealed class Cargo(Sea sea) : Place
{
    internal enum State { Ice, Hands, Air, Beach, Saved, Sunk }
    internal sealed class Piece(string name, float heavy) { public string Name { get; } = name; /// <summary>How much slower its carrier is, from 0 to 1.</summary>
        public float Heavy { get; } = heavy; public State Now { get; set; } public Floe? On { get; set; } public Vector3 Local { get; set; } public Vector3 At { get; set; } public Vector3 Move { get; set; } public float Turn { get; set; } /// <summary>How fast it slides over the ice.</summary>
        public float Slide { get; set; } /// <summary>Who caught it, and for how many ticks it has been safe.</summary>
        public string? Keeper { get; set; } public int Safe { get; set; } public Vector3 Was { get; set; }
        /// <summary>From where the rules have it to where one saw it leave the arms. It fades while it flies, and only the picture knows it.</summary>
        public Vector3 Off, WasOff; }
    public List<Piece> Loads { get; } = [];
    public List<Floe> Shelf { get; } = [];
    /// <summary>What lies on the ice still, and whoever catches while the player holds something.</summary>
    public IEnumerable<Vector3> Marks(World world) => Loads.Exists(l => l.Now == State.Hands) ? world.Beings.Where(b => Catchers.Contains(b.Id)).Select(b => b.Head + new Vector3(0, .4f, 0)) : Loads.Where(l => l.Now == State.Ice).Select(l => l.At + new Vector3(0, .8f, 0));
    public bool Drifts { get; set; }
    private int _since;
    /// <summary>Who catches on the beach.</summary>
    public string[] Catchers { get; init; } = ["gedney", "lake"];
    public static readonly (string Name, float Heavy, int Floe, Vector2 Off)[] Plan = [("dynamite", .45f, 5, new(.4f, .6f)), ("fuel", .40f, 4, new(.5f, 0)), ("rifle", .2f, 2, new(-.3f, .2f)), ("food", .30f, 3, new(.2f, -.4f)), ("rope", .15f, 1, new(.4f, .1f))];
    // One sheet of ice that broke: the pieces fit together, and each has a shape and a size of its own.
    private static readonly (Vector2 Middle, Vector2 Half, float Turn)[] Broken = [(new(-14.9f, -27.3f), new(3.9f, 1.9f), .10f), (new(-8.4f, -27.7f), new(2.3f, 2.5f), -.35f), (new(-18.2f, -22.6f), new(2.2f, 2.9f), .30f), (new(-13.3f, -22.2f), new(1.75f, 3.1f), -.12f), (new(-7.5f, -22.3f), new(3.6f, 2.8f), .22f), (new(-11.6f, -16.8f), new(3.0f, 2.1f), -.45f)]; private readonly List<Vector2> _from = [];
    // How wide the water is between two floes, or between a floe and the beach.
    private static float Water(Floe a, Floe? b)
    {
        float best = 99; for (int i = 0; i < a.Rim.Length; i++) for (int k = 0; k < 3; k++)
        {
            var on = a.Rim[i] + (a.Rim[(i + 1) % a.Rim.Length] - a.Rim[i]) * (k / 3f); var p = a.Out(new(on.X, 0, on.Y)); if (b != null) { best = MathF.Min(best, Sea.Gap(b, p)); continue; }
            for (float f = 0; f < 4 && f < best; f += .3f) if (South.Height(p.X, p.Z - f) > -.3f) best = f;
        }
        return best;
    }
    /// <summary>
    /// The way over the ice from one place to another: the next floe to jump to, or nothing for the beach. No answer means that the water is too wide somewhere.
    /// </summary>
    /// <param name="jump">How many metres of water somebody dares to jump over.</param>
    public (bool Is, Floe? Next) Way(Vector3 from, Vector3 to, float jump)
    {
        var all = new List<Floe?> { null }; foreach (var floe in sea.Floes) if (!floe.Gone && MathF.Abs(floe.At.X + 12) < 24 && floe.At.Z is > -36 and < 2) all.Add(floe);
        int start = Math.Max(0, all.IndexOf(sea.Under(from, .2f))), goal = Math.Max(0, all.IndexOf(sea.Under(to, .2f))); if (start == goal) return (true, all[goal]);
        // Backwards from the goal, so the first step is known as soon as the start is found.
        var next = new int[all.Count]; Array.Fill(next, -1); next[goal] = goal; var line = new Queue<int>([goal]);
        while (line.TryDequeue(out int at)) for (int i = 0; i < all.Count; i++) if (next[i] < 0 && Width(all[i], all[at]) < jump) { next[i] = at; if (i == start) return (true, all[at]); line.Enqueue(i); }
        return (false, null);
        static float Width(Floe? a, Floe? b) => a == null ? Water(b!, null) : b != null && Length(a.At - b.At) - a.Radius - b.Radius > 4 ? 99 : Water(a, b);
    }
    /// <summary>Whether anything is left that somebody can still save from the beach.</summary>
    public bool Open() { foreach (var load in Loads) if (load.Now is State.Hands or State.Air or State.Beach || load.Now == State.Ice && Way(new(load.At.X, 0, -40), load.At, 2.6f).Is) return true; return false; }
    /// <summary>Put the broken ice together again. The boat and the surf have pushed the pieces about, and then no way led to most of the loads.</summary>
    public void Gather(World world) { for (int i = 0; i < Shelf.Count; i++) { var rigid = world.Level.Rigid; int body = Shelf[i].Body; rigid.SetPose(body, new(_from[i].X, rigid[body].Position.Y, _from[i].Y), Quaternion.Identity); rigid.SetVelocity(body, default); } }
    /// <summary>The nearest dry place on the beach.</summary>
    public static Vector3 Shore(Vector3 at) => new(Math.Clamp(at.X, -18, -3), 0, -33.5f);

    public override void Lay(World world, Level level)
    {
        Shelf.Clear(); Loads.Clear(); _from.Clear(); (Drifts, _since, _packed, _wood) = (false, 0, false, -1); if (Waits is { } sledge) _wood = level.Solid([RigidShape.Box(new(.30f, .13f, 1.2f))], sledge.At + new Vector3(0, .45f, .05f), null, Stuff.Wood); for (int i = 0; i < Broken.Length; i++)
        {
            var (middle, half, turn) = Broken[i]; var (s, c) = SinCos(turn); var rim = new List<Vector2> { new(-9, -9), new(9, -9), new(9, 9), new(-9, 9) }; for (int k = 0; k < Broken.Length; k++) if (k != i) { var to = Broken[k].Middle - middle; float far = MathF.Sqrt(to.X * to.X + to.Y * to.Y); Sea.Cut(rim, to / far, far / 2 - .16f); }
            // Two long sides and two short ones, then corners that were ground off, one of them deep.
            Sea.Cut(rim, new(c, s), half.X); Sea.Cut(rim, new(-c, -s), half.X); Sea.Cut(rim, new(-s, c), half.Y); Sea.Cut(rim, new(s, -c), half.Y); for (int k = 0; k < 4; k++) { var (b, a) = SinCos(turn + .5f + k * MathF.Tau / 4 + .7f * SeededNoise.At(i, k, 0, 19)); float reach = rim.Max(p => p.X * a + p.Y * b); Sea.Cut(rim, new(a, b), reach - (k == i % 4 ? 1.1f : .35f)); }
            Shelf.Add(sea.Set(rim, middle, i < 2 ? .5f : .95f, (uint)(300 + i))); _from.Add(Shelf[i].Home);
        }
        foreach (var (name, heavy, floe, off) in Plan) Loads.Add(new(name, heavy) { On = Shelf[floe], Local = new(off.X, Shelf[floe].Thick / 2, off.Y), Turn = off.X * 3 }); foreach (var load in Loads) load.At = load.On!.Out(load.Local);
    }

    public override void Tick(World world)
    {
        // What was saved goes up to the sledge while nobody is near either of them.
        if (!_packed && Waits is { } to && Loads.All(l => l.Now is State.Saved or State.Sunk || !Drifts) && world.Role is not Haul && world.Hero.Feet.Z < -48) _packed = true;
        if (Drifts) { _since++; for (int i = 0; i < Shelf.Count; i++) { var floe = Shelf[i]; float far = (_from[i].Y + 31) / 10, t = _since / 60f; floe.Home = _from[i] + new Vector2((_from[i].X + 12) * .012f * t, far * (.028f * t + .0011f * t * t)); } }
        foreach (var load in Loads) load.Was = load.At;
        foreach (var load in Loads) switch (load.Now)
        {
            case State.Ice:
                if (load.On!.Gone) { var next = sea.Under(load.At, .1f); if (next == null) { Sink(world, load); break; } load.On = next; load.Local = next.In(load.At) with { Y = next.Thick / 2 }; }
                load.At = load.On.Out(load.Local);
                // On ice that leans a load slides, slowly at first. It stops when somebody stands on the other side.
                var up = Rotate(Vector3.UnitY, load.On.Turn); var down = load.On.In(load.On.At + new Vector3(up.X, 0, up.Z)); float lean = MathF.Sqrt(up.X * up.X + up.Z * up.Z); float holds = !Drifts ? 9 : sea.Under(world.Hero.Feet) == load.On ? .062f : .12f; load.Slide = Math.Clamp(load.Slide + (lean > holds ? (lean - .05f) * .07f : -.012f), 0, 1.6f); if (load.Slide > 0 && lean > .01f) load.Local += new Vector3(down.X, 0, down.Z) * (load.Slide * World.Dt / lean); if (!Sea.Inside(load.On, load.At, .1f)) Sink(world, load); break;
            // Whoever caught it holds it for a moment, so that one sees it, and puts it down beside him.
            case State.Saved when load.Keeper is { } who && load.Safe < 130 && world.Find<Person>(who) is { } keeper:
                load.Safe++; (load.WasOff, load.Off) = (load.Off, load.Off * .7f); var front = Direction(keeper.Yaw, 0); if (load.Safe == 1) keeper.Act("fold"); if (load.Safe == 96) keeper.Act("stand"); int before = Loads.Count(l => l.Now == State.Saved && l.Keeper == who && l.Safe > load.Safe);
                var held = keeper.Feet + Scale(front, .42f) + new Vector3(0, 1.02f, 0); var spot = keeper.Feet + Scale(front, .55f) + new Vector3(.75f + .55f * before, 0, 0); spot.Y = MathF.Max(0, South.Height(spot.X, spot.Z)); float down01 = Math.Clamp((load.Safe - 90) / 24f, 0, 1); down01 *= down01 * (3 - 2 * down01);
                var goal = Vector3.Lerp(held, spot, down01); load.At += Scale(goal - load.At, load.Safe > 90 ? .5f : .3f); break;
            case State.Air:
                (load.WasOff, load.Off) = (load.Off, load.Off * .84f); load.Move += new Vector3(0, -9.81f * World.Dt, 0); load.At += Scale(load.Move, World.Dt); load.Turn += .04f;
                foreach (string who in Catchers) if (world.Find<Person>(who) is { } man) { float x = man.Feet.X - load.At.X, z = man.Feet.Z - load.At.Z; if (x * x + z * z < 1.7f * 1.7f && load.At.Y > man.Feet.Y - .2f && load.At.Y < man.Feet.Y + 2.5f) { Save(world, load, who); break; } } if (load.Now != State.Air) break;
                if (sea.Under(load.At) is { } floe && load.At.Y < floe.Out(new(0, floe.Thick / 2, 0)).Y + .05f && load.Move.Y < 0) { (load.Now, load.On, load.Local) = (State.Ice, floe, floe.In(load.At) with { Y = floe.Thick / 2 }); world.Say("drop", load.At, who: "ice", what: load.Name); break; }
                float ground = South.Height(load.At.X, load.At.Z); if (load.At.Y < MathF.Max(ground, 0)) { if (ground > -.15f) { load.Now = State.Beach; load.At = load.At with { Y = MathF.Max(0, ground) }; world.Say("drop", load.At, who: "beach", what: load.Name); } else Sink(world, load); } break;
        }
    }
    private static void Sink(World world, Piece load) { load.Now = State.Sunk; world.Say("splash", load.At, Vector3.UnitY, .8f, load.Name); world.Know($"sunk.{load.Name}"); }
    public static void Save(World world, Piece load, string who) { (load.Now, load.Keeper, load.Safe) = (State.Saved, who, 0); world.Say("catch", load.At, who: who, what: load.Name); world.Know($"load.{load.Name}"); }

    // ---- The sledge that waits behind the dogs until somebody drives it
    /// <summary>Where it stands, and what lies on it.</summary>
    public (Vector3 At, Func<World, string[]> Load)? Waits { get; set; }
    // Only its deck is solid. The wind blows through between the runners, so no snow piles up there.
    private int _wood = -1; private bool _packed;
    /// <summary>The driver takes over, so nothing stands in his way any more.</summary>
    public void Leave(World world) { if (_wood >= 0) world.Level.Rigid.Remove(_wood); _wood = -1; }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_wood >= 0 && Waits is { } sledge && Vector3.DistanceSquared(sledge.At, sight.Eye) < 160 * 160)
        {
            var pose = Matrix4x4.CreateTranslation(sledge.At); SledgeLook.Still(scene, pose, _packed ? sledge.Load(world) : ["tents", "wireless"]);
            SledgeLook.Traces(scene, pose, p => South.Height(p.X, p.Z), world.Level.Handle("juno")?.Used == true, world.Level.Handle("team")?.Used == true);
        }
        foreach (var load in Loads) if ((load.Now is State.Ice or State.Air or State.Beach || load.Now == State.Saved && !_packed && world.Beat.Name == "beach") && Vector3.DistanceSquared(load.At, sight.Eye) < 120 * 120) SledgeLook.Good(scene, load.Name, Matrix4x4.CreateRotationY(load.Turn - (load.Now == State.Air ? .04f * (1 - sight.Blend) : 0)) * (load is { Now: State.Ice, On: { } floe } ? Matrix4x4.CreateTranslation(load.Local) * floe.Pose(sight.Blend) : Matrix4x4.CreateTranslation(Vector3.Lerp(load.Was, load.At, sight.Blend) + Vector3.Lerp(load.WasOff, load.Off, sight.Blend))));
    }
}

/// <summary>On foot with a load in the arms. A heavy one slows down. Hold the fire button and let go to throw it.</summary>
internal sealed class Haul(Cargo cargo, Sea sea) : Role
{
    public override bool Stands => true;
    private readonly Walk _walk = new(); private readonly Porter _arms = new(); private float _swing; private int _wet, _air;
    public Cargo.Piece? Carried { get; private set; }
    public float Swing => _swing;
    public override void Begin(World world) => _walk.Begin(world);
    public override void End(World world) { world.Hero.Held = null; _walk.End(world); }

    public override void Tick(World world, in PlayerCommand command)
    {
        var hero = world.Hero; var c = command; if (Carried is { } load) { float slow = 1 - load.Heavy; c = c with { MoveX = c.MoveX * slow, MoveY = c.MoveY * slow, Held = load.Heavy > .35f ? c.Held & ~PlayerButtons.Sprint : c.Held }; } _walk.Tick(world, c with { Pressed = c.Pressed & ~(PlayerButtons.Fire | PlayerButtons.Interact), Held = c.Held & ~PlayerButtons.Interact });
        bool landed = hero.Grounded && _air > 14; _air = hero.Grounded ? 0 : _air + 1;
        if (sea.Under(hero.Feet) is { } floe && hero.Feet.Y > -.5f) { if (hero.Grounded) sea.Tread(world, floe, hero.Feet, 1 + (Carried?.Heavy ?? 0), landed); }
        else if (hero.Feet.Y < -1.15f && ++_wet > 24) { _wet = 0; if (Carried != null) { _arms.Lose(0); Carried.At = hero.Eye; Carried.Off = Carried.WasOff = _arms.At - hero.Eye; Carried.Move = default; Carried.Now = Cargo.State.Air; Carried = null; } world.Say("splash", hero.Eye, Vector3.UnitY, 1.2f, "hero"); world.Wound(.30f / (1 + .4f * world.Again), hero.Eye); world.Needs.Warmth -= .3f; hero.Place(world, Cargo.Shore(hero.Feet) with { Y = 1.5f }, hero.Yaw); _walk.Begin(world); return; }
        if (Carried is { } held)
        {
            held.At = hero.Eye + hero.Forward * .55f - new Vector3(0, .45f, 0); held.Turn = -(float)hero.Yaw; if ((c.Held & PlayerButtons.Fire) != 0) _swing = MathF.Min(1, _swing + World.Dt / .7f);
            else if (_swing > 0) { float hard = 3.4f + 5.4f * _swing * (1 - held.Heavy * .45f); held.Move = Direction(hero.Yaw, Math.Clamp(hero.Pitch, -.3, .9) + .42) * hard; held.Now = Cargo.State.Air; held.Off = held.WasOff = _arms.At - held.At; world.Say("throw", held.At, held.Move, _swing, "hero", held.Name); _arms.Lose(.35f + .65f * _swing); Carried = null; _swing = 0; hero.Held = null; }
            if (Carried != null) foreach (string who in cargo.Catchers) if (world.Find<Person>(who) is { } man && hero.Flat(man.Feet) < 1.9f) { Cargo.Save(world, held, who); _arms.Lose(0); Carried = null; _swing = 0; hero.Held = null; break; }
        }
        else if ((c.Pressed & PlayerButtons.Interact) != 0 && Near(world) is { } take) { _arms.Take(take.Name, take.At, take.Turn); take.Now = Cargo.State.Hands; Carried = take; hero.Held = take.Name; world.Say("use", take.At, who: take.Name, what: "take"); }
        _arms.Tick(world, Carried?.Heavy ?? 0, _swing); hero.Eye -= new Vector3(0, _arms.Dip, 0);
    }
    private Cargo.Piece? Near(World world) { var hero = world.Hero; Cargo.Piece? best = null; float most = .6f; foreach (var load in cargo.Loads) { if (load.Now is not (Cargo.State.Ice or Cargo.State.Beach)) continue; var way = load.At + new Vector3(0, .2f, 0) - hero.Eye; float far = Length(way); if (far > 2.5f) continue; float fit = Dot(way, hero.Forward) / far; if (fit > most) (most, best) = (fit, load); } return best; }

    public override CameraPose Eyes(World world) => _walk.Eyes(world);
    public override IEnumerable<(string, string)> Prompts(World world) { if (Carried != null) yield return ("fire", _swing > 0 ? "Let go" : "Hold to throw it"); else if (Near(world) is { } load) yield return ("interact", $"Lift the {Word(load.Name)}"); }
    public static string Word(string load) => load switch { "fuel" => "petrol", "rifle" => "rifle case", "food" => "dogs' food", "rope" => "ropes", _ => load };
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_arms.Busy) _arms.Draw(scene, world, sight); else _walk.Draw(scene, world, sight);
    }

    // Where to leave the ice or the beach: not straight at the goal, but where the water in between is narrowest.
    private Vector3 _aim; private Vector3 Crossing(Vector3 from, Vector3 to)
    {
        var own = sea.Under(from); bool land = own == null && South.Height(from.X, from.Z) > -.4f; if (own == null && !land) return _aim; if (sea.Under(to, .2f) == own) return _aim = to; var (is_, next) = cargo.Way(from, to, Dares); if (!is_) return _aim = to;
        var mid = next?.At ?? Cargo.Shore(from); var way = mid - from; float whole = MathF.Atan2(way.X, -way.Z), best = 99; _aim = mid;
        for (int i = -8; i <= 8; i++)
        {
            var d = Direction(whole + i * .15f, 0); float left = 0, found = 0; for (float f = .2f; f < 14 && found == 0; f += .2f) { var p = from + d * f; if (own != null ? Sea.Gap(own, p) < 0 : South.Height(p.X, p.Z) > -.3f) left = f; if (next != null ? Sea.Gap(next, p) < -.2f : South.Height(p.X, p.Z) > -.3f) found = f; }
            float cost = MathF.Max(0, found - left) + .1f * Math.Abs(i) + .05f * left; if (found > 0 && cost < best) (best, _aim) = (cost, from + d * (found + 1));
        }
        return _aim;
    }
    private const float Dares = 1.9f;

    public override PlayerCommand Guide(World world)
    {
        var hero = world.Hero; Vector3 to; if (Carried != null)
        {
            Person? man = null; foreach (string who in cargo.Catchers) if (world.Find<Person>(who) is { } p && (man == null || hero.Flat(p.Feet) < hero.Flat(man.Feet))) man = p; to = man?.Feet ?? Cargo.Shore(hero.Feet); float far = hero.Flat(to);
            if (man != null && far < 6.5f) { var aim = Walk.Toward(world, to with { Y = hero.Eye.Y }); float need = Math.Clamp((MathF.Sqrt(far * 9.81f / .75f) - 3.4f) / (5.4f * (1 - Carried.Heavy * .45f)), .05f, 1); return Math.Abs(aim.LookX) < .01 ? aim with { Held = _swing < need ? PlayerButtons.Fire : 0 } : aim with { Held = _swing > 0 ? PlayerButtons.Fire : 0 }; }
        }
        else { Cargo.Piece? next = null; foreach (var load in cargo.Loads) if (load.Now is Cargo.State.Ice or Cargo.State.Beach && (next == null || hero.Flat(load.At) < hero.Flat(next.At)) && cargo.Way(hero.Feet, load.At, Dares).Is) next = load; if (next == null) { if (sea.Under(hero.Feet) == null && hero.Feet.Z < -30) return default; to = Cargo.Shore(hero.Feet); } else to = next.At; if (next != null && Length(next.At - hero.Eye) < 2.2f) { var look = Walk.Toward(world, next.At + new Vector3(0, .2f, 0)); return look with { Pressed = Near(world) == next && world.Tick % 10 == 0 ? PlayerButtons.Interact : 0 }; } }
        to = Crossing(hero.Feet, to); var go = Walk.Toward(world, to with { Y = hero.Eye.Y - .3f }); var way = to - hero.Feet; way.Y = 0; way /= MathF.Max(.1f, Length(way)); var ahead = hero.Feet + way * .5f; bool on = sea.Under(hero.Feet, .2f) != null && hero.Feet.Y > -.3f, over = sea.Under(ahead) != null, gap = on ? !over && South.Height(ahead.X, ahead.Z) < -.5f : over && hero.Feet.Y < .1f; return go with { MoveY = Math.Abs(go.LookX) > .06 ? .1 : 1, Held = PlayerButtons.Sprint | (hero.Grounded ? 0 : PlayerButtons.Jump), Pressed = gap && world.Tick % 2 == 0 ? PlayerButtons.Jump : 0 };
    }
}

/// <summary>
/// Several men on one rope. Somebody calls, and who pulls with the call gets it up. Pull at the wrong time and it slips.
/// </summary>
/// <param name="done">Called with the share that is done, from 0 to 1, on each tick.</param>
/// <param name="rig">What hangs on the rope, if the player's hands should be on it.</param>
internal sealed class Heave(string text, Vector3 at, int pulls, float every = 1.7f, Action<World, float>? done = null, Aerial? rig = null) : Role
{
    public override bool Stands => true;
    public float Share { get; private set; }
    private float _shown; private int _beat, _since = 999; private bool _good; private float Turn_ => _beat / (every * 60);
    /// <summary>From 0 to 1 through one call. The right moment is around .75.</summary>
    public float Phase => Turn_;
    private bool Now => Turn_ is > .62f and < .92f; private int _still;
    /// <summary>Everybody stands still with the rope in his hands, and nobody calls. What is up stays up.</summary>
    public void Hush(int ticks) => (_still, _beat, _good) = (ticks, 0, false);
    public override void Tick(World world, in PlayerCommand command)
    {
        Turn(world, command); _since++; if (_still > 0) _still--; else if (++_beat >= every * 60) { _beat = 0; if (!_good && Share > 0) Share = MathF.Max(0, Share - .25f / pulls); _good = false; } if (_beat == (int)(every * 60 * .62f)) world.Say("heave", at, Vector3.UnitY, 1, "men");
        if ((command.Pressed & (PlayerButtons.Interact | PlayerButtons.Fire)) != 0 && _since > 20 && _still == 0) { _since = 0; if (Now && !_good) { _good = true; Share = MathF.Min(1, Share + 1f / pulls); world.Say("haul", at, Vector3.UnitY, Share, "hero"); } else { Share = MathF.Max(0, Share - .6f / pulls); world.Say("slip", at, -Vector3.UnitY, .6f, "hero"); } }
        _shown += (Share - _shown) * .09f; done?.Invoke(world, _shown); if (Share >= 1 && _shown > .985f) { done?.Invoke(world, 1); world.Be(new Walk()); }
        if (rig != null) Hands(world, rig);
    }

    // Both hands on the rope. With the call the whole body goes back and down, and then one hand after the other goes forward for the next pull.
    // The eyes go down to the hands and the rope. Later the mast is worth a look.
    private const double Low = -.46; private int _age;
    private Vector3? _stand; private readonly float[] _drawn = new float[2]; private readonly Vector3[] _grip = new Vector3[2], _wasGrip = new Vector3[2]; private float _back;
    private void Hands(World world, Aerial rig)
    {
        var hero = world.Hero; var stand = _stand ??= hero.Eye; if (_age++ < 45) hero.Pitch += (Low - hero.Pitch) * .08; var from = stand - new Vector3(0, .45f, 0); var next = Crew(world).LastOrDefault() is { } man ? Mark(man) : rig.Last(_shown); var flat = Unit((next - from) with { Y = 0 }); var right = new Vector3(-flat.Z, 0, flat.X); from += Scale(right, .34f); var line = Unit(next - from); // He stands beside the rope, so that it goes past his right hip.
        bool pulls = _good && _since < 34, slips = !_good && _since < 24;
        _back += ((pulls ? 1 : slips ? -.55f : 0) - _back) * (pulls ? .17f : slips ? .3f : .08f); float strain = pulls ? .006f * SinCos(world.Tick * 1.4).Sin : 0; hero.Eye = stand - Scale(flat, .34f * _back) - new Vector3(0, .17f * MathF.Abs(_back) + strain, 0); hero.Roll = -.035f * _back;
        for (int i = 0; i < 2; i++)
        {
            // The right hand lets go first, and the left one waits until it holds again.
            bool goes = !pulls && (i == 1 || _drawn[1] < .12f); _drawn[i] += ((pulls ? 1 : slips ? -.4f : goes ? 0 : _drawn[i]) - _drawn[i]) * (pulls ? .17f : slips ? .3f : .13f); _wasGrip[i] = _grip[i]; float over = goes && _drawn[i] is > .08f and < .9f ? .05f * MathF.Sin(_drawn[i] * MathF.PI) : 0;
            _grip[i] = from + Scale(line, i == 0 ? .66f : .44f) + Scale(right, 0) - Scale(line, .24f * _drawn[i]) - new Vector3(0, .05f * MathF.Max(0, _drawn[i]), 0); if (_wasGrip[i] == default) _wasGrip[i] = _grip[i];
            hero.Limbs.GripWorld(world, i == 0, _grip[i] + new Vector3(0, over, 0), line, new Vector3(0, .85f, 0) + Scale(right, i == 0 ? -.55f : .55f), "stick", pulls || slips ? 4 : 2.2f);
        }
        // The others go with the call: they reach along the rope, and then all their weight goes away from the mast.
        (_wasDrawn, _drawnMen) = (_drawnMen, _drawnMen + ((pulls ? 1 : 0) - _drawnMen) * (pulls ? .15f : .06f));
        foreach (var m in Crew(world)) { _stood.TryAdd(m.Id, m.Yaw); if (m.Facing == null) m.Put(m.Feet, m.Yaw + (_stood[m.Id] - m.Yaw) * .08f, world); m.Lean = new(0, 0, .10f + .30f * _drawnMen + (pulls ? .012f * SinCos(world.Tick * 1.1 + m.Feet.Z).Sin : 0)); m.Hold(world, blend => Fists(m, blend)); }
        rig.Hands = blend => Rope(world, blend); rig.Runs = -.36f * _drawnMen;
    }
    private float _drawnMen, _wasDrawn;
    private IEnumerable<Person> Crew(World world) { foreach (string who in (string[])["lake", "gedney"]) if (world.Find<Person>(who) is { } man && Length(man.Feet - at) < 14) yield return man; }
    /// <summary>Where a man beside the rope has it in front of him.</summary>
    private static Vector3 Mark(Person man, float blend = 1) { var (s, c) = SinCos(man.Heading(blend)); return man.At(blend) + new Vector3((float)s * .33f, 1.18f, -(float)c * .33f); }
    // How each man stood when the work began. Whoever has turned to listen turns back to the rope, and the rope stays on his side.
    private readonly Dictionary<string, float> _stood = [];
    private bool Leads(Person man) => _stood.GetValueOrDefault(man.Id, man.Yaw) > 0;
    private (Vector3 Left, Vector3 Right) Fists(Person man, float blend)
    {
        // The hand on the side of the mast goes ahead. While he takes new rope, one hand follows the other.
        float drawn = _wasDrawn + (_drawnMen - _wasDrawn) * blend; var mark = Mark(man, blend); Vector3 Fist(float ahead, float late) { float t = Math.Clamp(drawn * 1.25f - late, 0, 1); return mark + new Vector3(0, -.12f * t, -ahead + .52f * t); }
        var lead = Fist(.34f, 0); var rear = Fist(.04f, .25f); return Leads(man) ? (lead, rear) : (rear, lead);
    }
    private static Vector3 Unit(Vector3 way) => Scale(way, 1 / MathF.Max(.001f, Length(way)));
    private IEnumerable<Vector3> Rope(World world, float blend)
    {
        // Through the hands of each man to the next one.
        foreach (var man in Crew(world)) { var (left, right) = Fists(man, blend); yield return Leads(man) ? left : right; yield return Leads(man) ? right : left; }
        for (int i = 0; i < 2; i++) yield return Vector3.Lerp(_wasGrip[i], _grip[i], blend);
    }
    public override void End(World world) { if (rig == null) return; rig.Hands = null; foreach (var man in Crew(world)) man.Lean = default; world.Hero.Roll = 0; if (_stand is { } eye) world.Hero.Eye = eye; }
    public override void Draw(Scene scene, World world, in Sight sight) => world.Hero.Limbs.Draw(scene, world, sight);
    public override IEnumerable<(string, string)> Prompts(World world) => _still > 0 ? [] : [("interact", Now ? $"{text}: now!" : $"{text}, with the call")];
    public override PlayerCommand Guide(World world) => (rig == null ? Walk.Toward(world, at) : Walk.Look(world, Math.Atan2(at.X - world.Hero.Eye.X, world.Hero.Eye.Z - at.Z), Low + .40 * Share)) with { Pressed = Turn_ > .72f && !_good && _since > 30 ? PlayerButtons.Interact : 0 };
}
