using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// A member of the expedition. The names are "dyer", "danforth", "lake", "gedney", "pabodie", "atwood", "carroll", "ropes", "sherman", "mctighe",
/// "larsen", "moulton", "fowler", "mills", "boudreau", "orrendorf", "watkins", "douglas" and "thorfinnssen", and "sailor-0" to "sailor-5".
/// <para>
/// He finds his own way over any ground, gets out of the player's way, looks at what happens, and keeps off whatever attacks. With a gun he fights:
/// see <see cref="Armed"/>. A man who is hurt too much goes down, and the player can pull him up. What happens to him if nobody does is his <see cref="Fate"/>.
/// </para>
/// <para>
/// Acts: "row", "drill", "haul", "saw", "lift", "pass", "cut", "hold", "point", "kneel", "warm", "talk", "fold", "sit", "lie", "cover", "brace", "shout", "crawl",
/// "grabbed", "overboard", "aim", "shoot", "load", "hurt", "dead", "photograph", "write", "drink", "smoke", "pray", "wave". Lake: "dissect" plays his whole work at the table, or one of "lake-cut", "lake-lamp",
/// "lake-tug", "lake-marvel", "lake-look", "lake-wipe", "lake-still". Anything else, or null, is standing.
/// </para>
/// </summary>
internal sealed partial class Person : Being
{
    /// <summary>His torch is burning. It shines where the player looks.</summary>
    public bool Lit { get; set; }
    /// <summary>Through one pull of an oar from 0 to 1, for whoever rows. The oar is in the water from 0 to .45.</summary>
    public float Stroke { get; set; }
    /// <summary>How well he holds together, from 1 for calm to 0 for a man who shakes, whispers and misses. It comes back slowly to <see cref="Calm"/>.</summary>
    public float Nerve { get; set; } = 1;
    /// <summary>What his nerve comes back to. Danforth's falls with every chapter.</summary>
    public float Calm { get; set; } = 1;
    /// <summary>What becomes of him when he lies there and nobody comes.</summary>
    public Fate Fate { get; set; } = Fate.Rises;
    /// <summary>Foes may choose him instead of the player.</summary>
    public bool Bait { get; set; } = true;
    /// <summary>He keeps to his place and his act, whatever happens around him. For whoever a chapter leads by hand.</summary>
    public bool Led { get; set; }
    /// <summary>The player has him by the arm. He goes where he is pulled and does not fight.</summary>
    public bool Pulled { get; set; }

    public override bool Fair => base.Fair && Up && Bait;
    /// <summary>He is on his feet.</summary>
    public bool Up => !Dead && !Down;
    /// <summary>He lies there and needs help.</summary>
    public bool Down { get; private set; }
    /// <summary>Ticks until it is over with him, while he is down.</summary>
    public int Left { get; private set; }
    /// <summary>What he looks at now, or null for straight ahead.</summary>
    public Vector3? Gaze { get; private set; }

    /// <summary>How long a man lies there before his fate comes, in seconds, and how long it takes to pull him up.</summary>
    public const float Lies = 40, Pull = 1.6f;

    public Person(string id, Vector3 feet, float yaw = 0) : base(id, feet, yaw)
    {
        _seed = 0; foreach (char c in id) _seed = _seed * 31 + c & 0xffff;
        if (id == "danforth") Fate = Fate.Loses;
    }
    private readonly int _seed;
    /// <summary>A number from 0 to 1 that is his own for each <paramref name="k"/>, always the same.</summary>
    private float Own(int k) { uint h = (uint)(_seed * 73856093 ^ k * 19349663); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; return (h & 0xffff) / 65535f; }

    public override void Tick(World world) { Think(world); Embody(world); }
    private void Think(World world)
    {
        Mark(); if (_first) { _first = false; Begin(world); } if (Burning > 0) Burn(world); if (Dead) return; if (Down) { Lie(world); return; } if (_dazed > 0) _dazed--; Nerve += Math.Clamp(Calm - Nerve, -.0004f, .0004f); Watch(world);
        if (Ally is { Held: not null } ally) { Speed = 0; _foe = ally.Held.Me; Gaze = _foe.Head; Nerve = MathF.Max(0, Nerve - .002f); Act("grabbed"); ally.Tick(world); if (ally.Held == null) Act(null); return; }
        if (Led) { Speed = 0; return; }
        if (Pulled || !Battle(world)) Wander(world); Shine(world);
    }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (Studio.Grey) base.Draw(scene, world, sight); else Show(scene, world, sight); if (!Lit || !_shone || !Up) return; var at = At(sight.Blend) + new Vector3(0, 1.25f, 0); var to = Vector3.Lerp(_beamWas, _beam, sight.Blend); var way = Vector3.Normalize(to - at); var eye = sight.Eye - at; float along = Vector3.Dot(eye, way), wide = (eye - way * along).Length(), burns = along > -.2f ? Math.Clamp(1.4f - wide / (.6f + .5f * MathF.Max(0, along)), 0, 1) * Math.Clamp((4.5f - along) / 3, 0, 1) : 0; // Whoever stands right in the beam is not to have white hands.
        sight.Lights.Add(LocalLight.Spot(at + way * .35f, new Vector3(1, .84f, .62f) * (45 * (1 - .88f * burns)), 36, way, .14f, .50f, shadows: true));
    }

    // ---- His body, which only the picture needs

    // Lake stands at his table in chapter 4, and below the ice Danforth carries a pack.
    internal string Dress(World world) { if (_wears == null) Wears = (Id, world.Chapter.Number) switch { ("lake", 4) => "lake-table", ("danforth", >= 8 and <= 13) => "danforth-pack", _ => Id }; return Wears; }
    /// <summary>Whose clothes he has on, by the names of <see cref="Outfit"/>. At his table Lake wears "lake-table".</summary>
    public string Wears { get => _wears ?? Id; set { if (Wears != value) (_wears, _body) = (value, null); } }
    /// <summary>The colour of the tarpaulin that somebody has laid over him, or null. He must lie, and he does not get up again.</summary>
    public Vector3? Covered { get; set; }
    private Shroud? _shroud;
    /// <summary>Somebody whom they find dead, stiff as the cold left him: "still", "stiff-sit", "stiff-cover", "stiff-crawl" or "stiff-lie".</summary>
    public Person Lay(string act, Vector3? cover = null) { (Life, Covered) = (0, cover); Act(act); return this; }
    private string? _wears; private Body? _body; private Vector3 _breeze; private float _frost;
    // Snow lies on the shoulders and the caps of men who move. It covers only those who do not.
    private float Rime => Dead ? 1 : .5f;
    private Line? _says;
    /// <summary>Where his right or left hand is, for whatever he holds, or null as long as nobody has seen him.</summary>
    /// <summary>His upper arm in the world, for whoever takes hold of him.</summary>
    public (Vector3 Shoulder, Vector3 Elbow)? Arm(float blend, bool right) { if (_body == null) return null; _body.Solve(blend); var (a, b) = _body.Arm(right); var place = _body.Place(At(blend), Heading(blend), Vector3.Lerp(_leant, _lean, blend)); return (Vector3.Transform(a, place), Vector3.Transform(b, place)); }
    public Matrix4x4? Hand(float blend, bool right = true) { if (_body == null) return null; _body.Solve(blend); return _body.Hand(right) * _body.Place(At(blend), Heading(blend), Vector3.Lerp(_leant, _lean, blend)); }
    /// <summary>Keep both hands on something that moves, such as an oar. Say it every tick that he does. The function finds the left and the right place in the world between two ticks.</summary>
    public void Hold(World world, Func<float, (Vector3 Left, Vector3 Right)> places) => (_places, _held) = (places, world.Tick);
    private Func<float, (Vector3 Left, Vector3 Right)>? _places; private int _held;
    /// <summary>Which way he throws his weight, level, and how far in radians. His feet stay. He comes back up when it is <c>default</c>.</summary>
    public Vector3 Lean { get; set; }
    private Vector3 _lean, _leant;
    private void Embody(World world)
    {
        _leant = _lean; _lean = Lean; if (Covered is { } cloth && _shroud == null) { _breeze = Gale.Wind(world, Feet); _body ??= new(Wears); _body.Tick(Now(world)); _shroud = new(Id, _body.Limbs(_body.Place(Feet, Yaw)), Feet, cloth); }
        if (_body == null) return; if (world.Talk.Now is { } line && line.Who == Id) _says = line; else _says = null;
        if ((world.Tick + _seed) % 12 == 0) { _breeze = Gale.Wind(world, Feet); float lee = Gale.Lee(world, Feet), cold = Math.Clamp((-world.Air.Cold - 8) / 22, 0, 1) * (1 - world.Air.Deep * .6f); _frost += Math.Clamp(Rime * cold * (1 - lee) - _frost, -.004f, .004f); }
        _body.Backs = Backs; _body.Tick(Now(world)); if (Length(world.Hero.Feet - Feet) < 25) _shroud?.Tick(_breeze, world.Tick);
    }
    private Bearing Now(World world)
    {
        var (act, since) = Doing == "dissect" ? LakeTable.Work(Since) : (Doing, Since); bool fights = Gun != null && _foe != null && Up; bool cold = _frost > .3f * Rime && !fights && Speed < .3f;
        return new(Feet, Yaw, Speed, Lit && _shone && act == null && !fights ? "torch" : act, since, Gaze, _breeze, Nerve, Stroke, fights ? Gun!.Id : null, Kick, Loads, _says, _says == null ? 0 : world.Talk.Since, _frost, cold);
    }
    private void Show(Scene scene, World world, in Sight sight)
    {
        var at = At(sight.Blend); var way = at + new Vector3(0, 1, 0) - sight.Eye; float far = Length(way); if (far > 900 || far > 12 && Dot(way, sight.Forward) < 0 && !Swatches.Whole) return;
        if (_body == null) { _breeze = Gale.Wind(world, Feet); _frost = Rime * Math.Clamp((-world.Air.Cold - 8) / 22, 0, 1) * (1 - Gale.Lee(world, Feet)); _body = new(Wears); _body.Tick(Now(world)); _body.Tick(Now(world)); }
        _shroud?.Draw(scene, sight.Blend, _frost, Id);
        _body.Grips = _places != null && world.Tick - _held is >= 0 and < 3 && Up ? _places(sight.Blend) : null; _body.Draw(scene, _body.Place(at, Heading(sight.Blend), Vector3.Lerp(_leant, _lean, sight.Blend)) is var place && Covered != null ? Matrix4x4.CreateScale(1, .92f, 1) * place : place, sight.Blend, Covered != null ? MathF.Max(far, 5) : far, Id);
    }

    private bool _first = true;
    // Danforth has a revolver as soon as the player has something to fight with, and every chapter leaves less of him.
    private void Begin(World world)
    {
        Dress(world); if (Id != "danforth") return; if (Calm == 1) Nerve = Calm = world.Chapter.Number switch { <= 5 => 1, 6 => .85f, 7 => .8f, 8 => .7f, 9 => .6f, 10 => .5f, 12 => .4f, 13 => .15f, _ => .1f }; if (Gun == null && world.Arms.Has.Count > 0) Armed(Weapon.Revolver, 18);
    }

    // ---- Hurt, down and up again

    private int _dazed;
    public override float Hurt(World world, in Hit hit)
    {
        if (!Up || hit.Harm <= 0) return 0; float harm = Bodies.Harm(this, hit); Life -= harm; Harms[hit.Part] = Harms.GetValueOrDefault(hit.Part) + harm; Nerve = MathF.Max(0, Nerve - .25f); _dazed = 28; world.Say("hurt", hit.At, hit.Way, harm, Id, hit.Kind + " " + hit.Part); if (Life > 0) return harm; Ally?.Drop(world);
        (Life, Down, Left) = (.01f, true, (int)(Lies * 60)); Stop(); Act("hurt"); world.Say("down", Head, hit.Way, 1, Id); Call(world, "help", true);
        world.Level.Add(new Handle($"help-{Id}", Feet + new Vector3(0, .5f, 0), $"Pull {Name(Id)} up", Raise) { Hold = Pull, Grip = "take", Reach = 2.6f, Stays = true, Again = true, When = _ => Down }); return harm;
    }
    private void Lie(World world)
    {
        Speed = 0; Feet = Settle(world, Feet); if (world.Level.Handle($"help-{Id}") is { } handle) handle.At = Feet + new Vector3(0, .5f, 0); if (Left % 420 == 200) Call(world, "help", true);
        // Nobody bleeds to death while somebody already has him by the arm.
        if (world.Role is Walk { Aimed.Id: var aimed, Share: > 0 } && aimed == $"help-{Id}") return; if (--Left > 0) return;
        if (Fate == Fate.Rises) { Raise(world); Life = .4f; } else if (Fate == Fate.Loses) { world.Lose($"lost {Id}"); Left = 600; } else Die(world);
    }
    private void Raise(World world) { if (!Down) return; (Down, Life, _dazed) = (false, .6f, 50); Act(null); world.Level.Handles.RemoveAll(h => h.Id == $"help-{Id}"); world.Say("raised", Head, Vector3.UnitY, 1, Id); Call(world, "thanks", true); }
    /// <summary>He dies here, and stays dead for the rest of the game.</summary>
    public void Die(World world)
    {
        if (Dead) return; (Life, Down) = (0, false); Stop(); Act("dead"); world.Level.Handles.RemoveAll(h => h.Id == $"help-{Id}"); world.Say("dies", Head, Vector3.UnitY, 1, Id); world.Know($"lost.{Id}");
        foreach (var being in world.Beings) if (being is Person { Up: true } man && Length(man.Feet - Feet) < 25) { man.Nerve = MathF.Max(0, man.Nerve - .3f); man.Notice(Head, 4); }
    }
    /// <summary>For whoever plays by itself: go to a man who is down, when nothing is too close, and pull him up.</summary>
    public static PlayerCommand? Help(World world)
    {
        foreach (var being in world.Beings)
        {
            if (being is not Person { Down: true } man || world.Hero.Flat(man.Feet) > 45) continue; foreach (var foe in world.Beings) if (foe.Foe && !foe.Dead && Length(foe.Feet - world.Hero.Feet) < 6) return null;
            var at = man.Feet + new Vector3(0, .5f, 0); var command = Walk.Toward(world, at); return Length(at - world.Hero.Eye) > 1.9f ? command with { MoveY = Math.Abs(command.LookX) > .08 ? .3 : 1 } : command with { Held = PlayerButtons.Interact };
        }
        return null;
    }
    public static string Name(string id) => id switch { "mctighe" => "McTighe", "thorfinnssen" => "Thorfinnssen", _ when id.StartsWith("sailor") => "the sailor", _ => char.ToUpperInvariant(id[0]) + id[1..] };
}

/// <summary>What becomes of a man who is down when nobody helps him.</summary>
internal enum Fate
{
    /// <summary>After a while he gets up by himself, weak. The story still needs him.</summary>
    Rises,
    /// <summary>He dies, and stays dead in all later chapters: the fact "lost.NAME" is known.</summary>
    Dies,
    /// <summary>The player fails without him.</summary>
    Loses,
}
