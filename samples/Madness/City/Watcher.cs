using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// What follows over the roofs. It stands still like a carved pillar as long as somebody looks at it, and comes nearer when nobody does. Danforth and the
/// player take turns: one stares, the other goes on. A shot drives it off for a while, and a storm that hides it helps it.
/// </summary>
internal sealed class Watcher(World world, OldOne body, Vector3 home) : Place
{
    public const float Pace = 2.6f; private const int Stare = 390, Walks = 270; private int _tick, _away, _seen, _turn; private float _life = 99; private Vector3 _lair = home;
    /// <summary>It moves only while this is set.</summary>
    public bool Awake { get; set; }
    /// <summary>Danforth is looking at it now, so that the player can go on.</summary>
    public bool Held { get; private set; }
    /// <summary>Danforth has gone on ahead and no longer helps.</summary>
    public bool Alone { get; set; }
    /// <summary>Snow in the air hides it at times.</summary>
    public bool Gusts { get; set; }
    public bool Blind { get; private set; }
    /// <summary>What it does now, for Creatures and Sound: "watch", "stalk", "strike" or "away".</summary>
    public string Doing { get; private set; } = "watch";
    /// <summary>How often Danforth can still turn round in time when it is close behind him.</summary>
    public int Nerve { get; private set; } = 3;
    public event Action<string>? Says;

    public override void Lay(World world, Level level) { }
    /// <summary>The player sees it: it is in the picture and nothing stands between.</summary>
    public bool Seen()
    {
        var eye = world.Hero.Eye; var way = body.Head - eye; float far = Length(way); if (Dot(way, world.Hero.Forward) < far * .62f) return false;
        return world.Level.Sees(eye, body.Head) || world.Level.Sees(eye, body.Feet + new Vector3(0, 1.2f, 0));
    }
    public override void Tick(World world)
    {
        if (!Awake || body.Dead) return; var friend = world.Find<Person>("danforth"); _tick++; int turn = _turn++ % (Stare + Walks);
        if (_tick == 1) _life = body.Life; Blind = Gusts && _tick % 560 is > 400 and < 540; if (Gusts && _tick % 560 == 400) world.Blow(world.Coming with { Snow = .9f, Drift = 1, Wind = new(13, 4) }, .8f); if (Gusts && _tick % 560 == 540) world.Blow(world.Coming with { Snow = 0, Drift = .3f, Wind = new(5, 3) }, 1.2f);
        if (friend != null && !Alone)
        {
            bool stare = turn < Stare; if (stare && !Held) { friend.Stop().Face(() => body.Feet); Says?.Invoke("held"); } if (!stare && Held) { friend.Face(null).Follow(() => world.Hero.Feet, 1.6f, 4.6f); Says?.Invoke("run"); } Held = stare;
        }
        else Held = false;
        if (body.Life < _life) { _life = body.Life = MathF.Max(body.Life, 2); _away = 480; world.Say("piping", body.Head, Vector3.UnitY, 1, body.Id); Flee(world); }
        if (_away > 0) { _away--; Doing = "away"; return; }
        bool seen = Seen() && !Blind; if (seen) { if (_seen++ == 0) world.Say("stare", body.Head, default, 1, body.Id); } else _seen = 0;
        var prey = world.Hero.Feet; if (friend != null && !Alone && !Held && Flat(friend.Feet) < Flat(prey)) prey = friend.Feet; float far = Flat(prey); body.Yaw = MathF.Atan2(prey.X - body.Feet.X, -(prey.Z - body.Feet.Z));
        if (seen || Held && !Blind) { Doing = "watch"; body.Act("stand"); return; }
        // It is close behind Danforth, and he feels it.
        if (far < 5 && prey != world.Hero.Feet && Nerve > 0) { Nerve--; _turn = 0; Says?.Invoke("close"); world.Say("gasp", friend!.Head, default, 1, "danforth"); return; }
        if (far < 1.9f)
        {
            Doing = "strike"; world.Say("claw", body.Head, prey - body.Feet, 1, body.Id); if (prey == world.Hero.Feet) world.Wound(.5f, body.Head); else { world.Say("wound", friend!.Head, default, 1, "danforth"); world.Lose("danforth"); return; }
            _away = 300; Flee(world); return;
        }
        Doing = "stalk"; body.Act("walk"); var way = prey - body.Feet; way.Y = 0; var to = body.Feet + Scale(way, Pace * World.Dt / far); var floor = world.Level.Floor(to + new Vector3(0, 6, 0), 0, 14); to.Y = body.Feet.Y + Math.Clamp(floor.Y - body.Feet.Y, -.12f, .12f); body.Put(to, body.Yaw, world);
        if (_tick % 38 == 0) world.Say("scrape", body.Feet, way, 1 - MathF.Min(.8f, far / 40), body.Id, "stone");
    }
    // It lets itself fall behind the roofs and comes up again farther away.
    private void Flee(World world) { var away = _lair; if (Flat(away) < 18) { var way = body.Feet - world.Hero.Feet; way.Y = 0; away = body.Feet + Scale(way, 22 / MathF.Max(1, Length(way))); } body.Put(world.Level.Floor(away + new Vector3(0, 14, 0), 0, 30), body.Yaw, world); }
    private float Flat(Vector3 at) { float x = at.X - body.Feet.X, z = at.Z - body.Feet.Z; return MathF.Sqrt(x * x + z * z); }
}

/// <summary>Stones and ice that hold until something breaks them, and then fall and hurt whoever is below. Drawn in grey for now.</summary>
internal sealed class Loose : Place
{
    internal sealed class Piece { public required string Name; public required Vector3 At, Half; public Stuff Stuff = Stuff.Stone; public int Body = -1; public float Turn, Strength = 1; public bool Falls, Hit; public (Vector3 At, Quaternion Turn) Last; }
    public List<Piece> Pieces { get; } = []; private Level? _level;
    public Piece Add(string name, Vector3 low, Vector3 high, Stuff stuff = Stuff.Stone, float strength = 1) { var piece = new Piece { Name = name, At = (low + high) / 2, Half = Vector3.Abs(high - low) / 2, Stuff = stuff, Strength = strength }; Pieces.Add(piece); if (_level != null) Fix(piece); return piece; }
    private void Fix(Piece p) { p.Body = _level!.Solid([RigidShape.Box(p.Half)], p.At, null, p.Stuff); p.Last = (p.At, Quaternion.Identity); }
    public override void Lay(World world, Level level) { _level = level; foreach (var piece in Pieces) Fix(piece); }
    /// <summary>Let everything go whose name begins like this.</summary>
    public bool Drop(World world, string name, Vector3 push = default)
    {
        bool any = false; int n = 0; foreach (var p in Pieces) if (!p.Falls && p.Name.StartsWith(name, StringComparison.Ordinal))
            {
                p.Falls = any = true; world.Level.Rigid.Remove(p.Body); if (p.Stuff == Stuff.Ice && p.Half.Y < .2f) p.Hit = true; p.Body = world.Level.Rigid.Add(RigidMotion.Dynamic, [RigidShape.Box(p.Half * .96f)], p.At, friction: .7f); world.Level.Made(p.Body, p.Stuff); world.Level.Rigid.SetVelocity(p.Body, push, new(.3f * (n % 3 - 1), .1f, .4f * (n++ % 2 == 0 ? 1 : -1)));
            }
        return any;
    }
    public bool Holds(string name) { foreach (var p in Pieces) if (p.Name == name) return !p.Falls; return false; }
    public override void Tick(World world)
    {
        foreach (var p in Pieces)
        {
            if (p.Body < 0) continue; var body = world.Level.Rigid[p.Body]; p.Last = (body.Position, body.Orientation); if (!p.Falls || p.Hit) continue; float fast = Length(body.Velocity); var at = body.Position; if (fast < 3) { if (at.Y < p.At.Y - 1 && fast < 1.5f) { p.Hit = true; world.Say("impact", at, Vector3.UnitY, 3, p.Name, "stone"); } continue; }
            bool Under(Vector3 feet, float tall) => MathF.Abs(feet.X - at.X) < p.Half.X + .4f && MathF.Abs(feet.Z - at.Z) < p.Half.Z + .4f && at.Y - p.Half.Y < feet.Y + tall && at.Y + p.Half.Y > feet.Y;
            if (Under(world.Hero.Feet, 1.8f)) { p.Hit = true; world.Wound(.75f, at); } foreach (var being in world.Beings) if (being.Foe && Under(being.Feet, being.Tall)) { p.Hit = true; being.Hurt(world, new(at, -Vector3.UnitY, 3.2f, "crush", "hero") { At = being.Head }); }
        }
    }
    // Stone, white ice that holds, and clear ice that does not: a box each, with worn edges.
    private ShaderMaterial[]? _of; private readonly Dictionary<(Vector3, int), Mesh> _cut = []; private static readonly Vector4[] Tones = [new(.6f, .61f, .63f, 1), Vector4.One, new(.75f, .85f, .9f, 1)];
    private static Mesh Cut(Vector3 half, ShaderMaterial look) => Matter.Dress(Mantis.Rendering.Solid.RoundedBox(half * 2, MathF.Min(.06f, half.Y * .5f)).Mesh, look);
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (!Stock.Core.Groups.Contains(Matter.Pack("clearice"))) return; float t = sight.Blend; _of ??= [Matter.Of("sandstone", new(.5f, .6f, .3f) { Snow = .8f }), Matter.Of("glacier", new(0, 0, .3f)), Matter.Of("clearice", new(0, 0))];
        foreach (var p in Pieces)
        {
            if (p.Body < 0) continue; var now = world.Level.Rigid[p.Body]; int look = p.Stuff == Stuff.Ice ? p.Strength > 1 ? 1 : 2 : 0; if (!_cut.TryGetValue((p.Half, look), out var mesh)) _cut[(p.Half, look)] = mesh = Cut(p.Half, _of[look]);
            scene.Batches.Add(new(mesh, [new(Matrix4x4.CreateFromQuaternion(p.Falls ? now.Orientation : p.Last.Turn) * Matrix4x4.CreateTranslation(p.Falls ? now.Position - now.Velocity * World.Dt * (1 - t) : p.At), Tones[look])]) { Id = "loose" });
        }
    }
}
