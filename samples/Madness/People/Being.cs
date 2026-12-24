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
    public bool Arrived => _way.Count == 0;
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
    private int _blow;

    private readonly Queue<Vector3> _way = new(); private float _pace = 1.7f, _apart; private Func<Vector3>? _follow; private Func<Vector3>? _face; private Vector3 _before = feet;

    // ---- Orders

    /// <summary>Walk there, past the points before it.</summary>
    public Being Go(float pace, params ReadOnlySpan<Vector3> way) { _way.Clear(); (_pace, _follow) = (pace, null); foreach (var at in way) _way.Enqueue(at); return this; }
    /// <summary>Stay within some metres of somebody who moves.</summary>
    public Being Follow(Func<Vector3> whom, float apart = 2.2f, float pace = 4.4f) { _way.Clear(); (_follow, _apart, _pace) = (whom, apart, pace); return this; }
    public Being Stop() { _way.Clear(); _follow = null; return this; }
    /// <summary>Look at something while standing, or null to look ahead.</summary>
    public Being Face(Func<Vector3>? what) { _face = what; return this; }
    public Being Act(string? what) { if (Doing != what) (Doing, Since) = (what, 0); return this; }
    public void Put(Vector3 feet, float yaw) => (Feet, _before, Yaw) = (feet, feet, yaw);

    public virtual void Tick(World world)
    {
        Since++; _before = Feet; if (Dead) return; if (Foe) { Hunt(world); return; }
        Vector3? to = _way.Count > 0 ? _way.Peek() : _follow != null && world.Hero is not null && Apart(_follow()) > _apart ? _follow() : null; Speed = 0;
        if (to is { } at)
        {
            var way = at - Feet; way.Y = 0; float far = Length(way), pace = _follow != null ? MathF.Min(_pace, .6f + (far - _apart) * 1.6f) : _pace, step = MathF.Max(0, pace) * World.Dt;
            if (far <= step + .05f) { if (_way.Count > 0) _way.Dequeue(); }
            else { Feet = Settle(world, Feet + Scale(way, step / far)); Speed = pace; Turn(way); }
        }
        else if (_face != null) Turn(_face() - Feet);
    }

    /// <summary>How it attacks. Whoever builds the creature overrides this with a mind.</summary>
    protected virtual void Hunt(World world)
    {
        var way = world.Hero.Feet - Feet; way.Y = 0; float far = Length(way), near = Girth + 1.2f; Turn(way); Speed = 0; if (_blow > 0) _blow--;
        if (far > near) { Feet = Settle(world, Feet + Scale(way, Fierce.Pace * World.Dt / far)); Speed = Fierce.Pace; }
        else if (_blow == 0) { _blow = 75; world.Say("claw", Head, way, 1, Id); world.Wound(Fierce.Blow, Head); }
    }
    /// <summary>Something hit it. Returns how much it felt it, from 0 for not at all.</summary>
    public virtual float Hurt(World world, in Hit hit)
    {
        if (Dead) return 0; Life -= hit.Harm; world.Say(Dead ? "dies" : "hurt", hit.At, hit.Way, hit.Harm, Id, hit.Kind); if (Dead) { Foe = false; Stop(); Act("dead"); } return hit.Harm;
    }

    /// <summary>Bring it to the floor. Whoever flies or swims overrides this.</summary>
    protected virtual Vector3 Settle(World world, Vector3 at) => world.Level.Floor(at);
    private float Apart(Vector3 at) { at.Y = Feet.Y; return Length(at - Feet); }
    protected void Turn(Vector3 way) { if (way.X * way.X + way.Z * way.Z < 1e-4f) return; double turn = Math.Atan2(way.X, -way.Z) - Yaw; turn -= Math.Round(turn / Math.Tau) * Math.Tau; Yaw += (float)Math.Round(turn * .12, 5); }

    /// <summary>Between the last two ticks.</summary>
    protected Vector3 At(float blend) => Vector3.Lerp(_before, Feet, blend);
    protected virtual (float Wide, Vector3 Colour) Grey => (.5f, new(.30f, .22f, .15f));
    public virtual void Draw(Scene scene, World world, in Sight sight)
    {
        var (wide, colour) = Grey; var at = At(sight.Blend); var turn = (Dead ? Matrix4x4.CreateRotationX(-1.5f) : Matrix4x4.Identity) * Matrix4x4.CreateRotationY(-Yaw); if (Foe) colour += new Vector3(.12f, 0, 0);
        scene.Batches.Add(new(Block, [new(Matrix4x4.CreateScale(wide, Tall * .8f, wide * .6f) * turn * Matrix4x4.CreateTranslation(at + new Vector3(0, Tall * .4f, 0)), new(colour, 1)), new(Matrix4x4.CreateScale(wide * .5f, Tall * .17f, wide * .6f) * Matrix4x4.CreateTranslation(0, 0, -wide * .1f) * turn * Matrix4x4.CreateTranslation(Vector3.Lerp(at, at + (Head - Feet), 1)), new(colour * 1.4f, 1))]) { Id = Id });
    }
    protected static readonly Mesh Block = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, 0, .8f) };
}
