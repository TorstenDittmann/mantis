using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Anybody who is not the player: a man, a dog, a penguin, an Old One, the shoggoth. Chapters give orders, and the being knows how to carry them out.
/// This plain version slides over the floor in a straight line, or along points that it is given.
/// </summary>
internal class Being(string id, Vector3 feet, float yaw = 0)
{
    public string Id { get; } = id;
    public Vector3 Feet { get; set; } = feet;
    /// <summary>Radians to the right of north (-Z).</summary>
    public float Yaw { get; set; } = yaw;
    public float Speed { get; protected set; }
    /// <summary>What it does besides walking, such as "kneel", "point", "fly", or null. Each kind lists what it can do.</summary>
    public string? Doing { get; private set; }
    /// <summary>Ticks since that began.</summary>
    public int Since { get; private set; }
    public bool Arrived => Way.Count == 0;
    /// <summary>Where it ends, for eyes to meet and lamps to hang.</summary>
    public virtual float Tall => 1.8f;
    public Vector3 Head => Feet + new Vector3(0, Tall * .92f, 0);

    /// <summary>What is left of its life. A man has 1.</summary>
    public float Life { get; set; } = 1;
    public bool Dead => Life <= 0;
    /// <summary>It is out to kill the player. The mind below is a stand-in: straight at the player, and strike.</summary>
    public bool Foe { get; set; }
    /// <summary>Metres per second when it attacks, and how much of the player's life one blow takes.</summary>
    public (float Pace, float Blow) Fierce { get; set; } = (3, .22f);
    /// <summary>Half as wide as it is, for shots.</summary>
    public virtual float Girth => Grey.Wide * .5f;
    // ---- Fighting, see Arms

    /// <summary>Its mind while it attacks.</summary>
    public Fighter Fight => _fight ??= new(this, Style);
    private Fighter? _fight;
    /// <summary>How its kind fights.</summary>
    public virtual Style Style => Style.Man;
    /// <summary>What a friend fights with, or null for a man who does not fight.</summary>
    public Ally? Ally { get; private set; }
    /// <summary>A foe may go for him: he fights, stands on his feet, and nobody has him yet.</summary>
    public virtual bool Fair => Ally is { Held: null } && !Dead;
    /// <summary>He fights beside the player from now on.</summary>
    public Being Arm(Weapon weapon, int rounds) { Ally = new(this, weapon, rounds); return this; }
    public void Disarm() => Ally = null;
    /// <summary>The harm that each part of the body has taken, by its name.</summary>
    public Dictionary<string, float> Harms { get; } = new(StringComparer.Ordinal);
    /// <summary>An arm that has taken this much is gone.</summary>
    public const float ArmLife = .6f;
    /// <summary>The life it had when it was whole.</summary>
    public float Whole { get => MathF.Max(_whole, Life); set => _whole = value; }
    private float _whole = 1;
    /// <summary>Ticks for which it goes on burning, and who lit it.</summary>
    public int Burning { get; private set; }
    private string _lit = "fire";
    public void Ignite(World world, float seconds, string by) { if (Dead) return; if (Burning == 0) world.Say("alight", Feet, Vector3.UnitY, 1, Id); (Burning, _lit) = (Math.Max(Burning, (int)(seconds * 60)), by); }

    /// <summary>Whether a straight line meets this body before <paramref name="far"/>, how far along, and which part. A blade is as wide as given.</summary>
    public virtual bool Meets(Vector3 from, Vector3 way, float far, float wide, out float along, out string part) => Bodies.Meets(this, from, way, far, wide, out along, out part);

    // What a mind in Arms moves its body with.
    public void Halt() => _before = Feet;
    public void Step(Vector3 feet, float speed) => (Feet, Speed) = (feet, speed);
    public void Look(Vector3 way, double quick = .12) { if (way.X * way.X + way.Z * way.Z > 1e-4f) Yaw += (float)Math.Round(Fray.Turns(Yaw, way) * quick, 5); }

    // What it was told: points to pass and how fast, whom to stay with, and what to look at while it stands.
    protected readonly Queue<Vector3> Way = new(); protected float Pace { get; private set; } = 1.7f; protected float Keep { get; private set; } protected Func<Vector3>? Whom { get; private set; } public Func<Vector3>? Facing { get; private set; } private Vector3 _before = feet; private float _yaw = yaw;

    // ---- Orders

    /// <summary>Walk there, past the points before it.</summary>
    public Being Go(float pace, params ReadOnlySpan<Vector3> way) { Way.Clear(); (Pace, Whom) = (pace, null); foreach (var at in way) Way.Enqueue(at); return this; }
    /// <summary>Stay within some metres of somebody who moves.</summary>
    public Being Follow(Func<Vector3> whom, float apart = 2.2f, float pace = 4.4f) { Way.Clear(); (Whom, Keep, Pace) = (whom, apart, pace); return this; }
    /// <summary>It walks backwards, with its eyes on what lies behind.</summary>
    public bool Backs { get; set; }
    public Being Stop() { Way.Clear(); Whom = null; return this; }
    /// <summary>Look at something while standing, or null to look ahead.</summary>
    public Being Face(Func<Vector3>? what) { Facing = what; return this; }
    public Being Act(string? what) { if (Doing != what) (Doing, Since) = (what, 0); return this; }
    /// <summary>Set it down somewhere. Whoever is carried, such as a man in a boat, is put a little farther every tick, before beings tick, and glides.</summary>
    /// <param name="world">Needed by whoever moves it every tick and may come after it in <see cref="World.Beings"/>. Without it the picture starts one step too far back then.</param>
    public virtual void Put(Vector3 feet, float yaw, World? world = null) { if (world == null || Ticked != world.Tick) _held ??= (Feet, Yaw); if (Length(feet - Feet) > .8f) (_held, _before, _yaw) = (null, feet, yaw); (Feet, Yaw) = (feet, yaw); }
    private (Vector3, float)? _held;
    /// <summary>The last tick in which it had its turn.</summary>
    public int Ticked { get; set; } = -1;
    /// <summary>Remember where it was, so that the picture can move between two ticks. Whoever overrides <see cref="Tick"/> calls it first.</summary>
    protected void Mark() { Since++; (_before, _yaw) = _held ?? (Feet, Yaw); _held = null; }

    public virtual void Tick(World world)
    {
        Mark(); if (Burning > 0) Burn(world); if (Dead) return; Whole = MathF.Max(Whole, Life); if (Foe) { Hunt(world); return; } if (Ally != null && Ally.Tick(world)) return;
        Vector3? to = Way.Count > 0 ? Way.Peek() : Whom != null && world.Hero is not null && Apart(Whom()) > Keep ? Whom() : null; Speed = 0;
        if (to is { } at)
        {
            var way = at - Feet; way.Y = 0; float far = Length(way), pace = Whom != null ? MathF.Min(Pace, .6f + (far - Keep) * 1.6f) : Pace, step = MathF.Max(0, pace) * World.Dt;
            if (far <= step + .05f) { if (Way.Count > 0) Way.Dequeue(); }
            else { Feet = Settle(world, Feet + Scale(way, step / far)); Speed = pace; Turn(Backs ? -way : way); }
        }
        else if (Facing != null) Turn(Facing() - Feet);
    }

    /// <summary>How it attacks. See <see cref="Fighter"/>.</summary>
    protected virtual void Hunt(World world) => Fight.Tick(world);
    protected void Burn(World world)
    {
        Burning--; if (Burning % 30 != 0) return; bool fears = Style == Style.Shed; Hurt(world, new(Feet, Vector3.UnitY, fears ? .3f : Style == Style.Elder ? .1f : .08f, "burn", _lit) { At = Feet + new Vector3(0, Tall * .5f, 0) });
    }
    /// <summary>Something hit it. Returns how much it felt it, from 0 for not at all.</summary>
    public virtual float Hurt(World world, in Hit hit)
    {
        if (Dead) return 0; float harm = Bodies.Harm(this, hit); if (Foe) harm = Fight.Spare(harm, hit.Kind); Life -= harm; Harms[hit.Part] = Harms.GetValueOrDefault(hit.Part) + harm; world.Say(Dead ? "dies" : "hurt", hit.At, hit.Way, harm, Id, hit.Kind + " " + hit.Part);
        if (Dead) { if (Foe) world.Fray.Done(Fight, 1.5f); if (world.Fray.Held == Fight) world.Fray.Free(); Foe = false; Stop(); Act("dead"); } else if (Foe && hit.Kind != "burn") Fight.Felt(world, hit, harm); return harm;
    }

    /// <summary>Bring it to the floor. Whoever flies or swims overrides this.</summary>
    protected virtual Vector3 Settle(World world, Vector3 at) => world.Level.Floor(at);
    protected float Apart(Vector3 at) { at.Y = Feet.Y; return Length(at - Feet); }
    protected void Turn(Vector3 way) { if (way.X * way.X + way.Z * way.Z < 1e-4f) return; double turn = Math.Atan2(way.X, -way.Z) - Yaw; turn -= Math.Round(turn / Math.Tau) * Math.Tau; Yaw += (float)Math.Round(turn * .12, 5); }

    /// <summary>Between the last two ticks.</summary>
    protected internal Vector3 At(float blend) => Vector3.Lerp(_before, Feet, blend);
    protected internal float Heading(float blend) { double turn = Yaw - _yaw; turn -= Math.Round(turn / Math.Tau) * Math.Tau; return _yaw + (float)turn * blend; }
    protected virtual (float Wide, Vector3 Colour) Grey => (.5f, new(.30f, .22f, .15f));
    public virtual void Draw(Scene scene, World world, in Sight sight)
    {
        var (wide, colour) = Grey; var at = At(sight.Blend); var turn = (Dead ? Matrix4x4.CreateRotationX(-1.5f) : Matrix4x4.Identity) * Matrix4x4.CreateRotationY(-Yaw); if (Foe) colour += new Vector3(.12f, 0, 0);
        scene.Batches.Add(new(Block, [new(Matrix4x4.CreateScale(wide, Tall * .8f, wide * .6f) * turn * Matrix4x4.CreateTranslation(at + new Vector3(0, Tall * .4f, 0)), new(colour, 1)), new(Matrix4x4.CreateScale(wide * .5f, Tall * .17f, wide * .6f) * Matrix4x4.CreateTranslation(0, 0, -wide * .1f) * turn * Matrix4x4.CreateTranslation(Vector3.Lerp(at, at + (Head - Feet), 1)), new(colour * 1.4f, 1))]) { Id = Id });
    }
    protected static readonly Mesh Block = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, 0, .8f) };
}
