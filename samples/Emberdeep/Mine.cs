using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>A place that Tiled holds, such as a brazier or a cinder, and whether the keeper has lit or taken it.</summary>
public sealed class Spot(Vector2 at)
{
    public Vector2 At { get; } = at;
    /// <summary>The tick in which it was lit or taken, or -1.</summary>
    public int Since { get; set; } = -1;
}

/// <summary>A shade that keeps away from light and creeps toward whoever has too little of it.</summary>
public sealed class Gloom(Vector2 home)
{
    public Vector2 Home { get; } = home;
    public Vector2 At = home, Before = home, Velocity;
    public int Scared;
}

/// <summary>A platform on rails between two places.</summary>
public sealed class Lift(int body, Vector2 start, Vector2 way, int ticks)
{
    private readonly Vector2 _start = start;
    public int Body { get; } = body;
    public Vector2 At = start, Before = start;

    /// <summary>It waits at both ends for a tenth of the round.</summary>
    public Vector2 AtTick(int tick)
    {
        float t = tick % ticks / (float)ticks;
        float s = t < .1f ? 0 : t < .5f ? (t - .1f) / .4f : t < .6f ? 1 : (1 - t) / .4f;
        return _start + way * (s * s * (3 - 2 * s));
    }
}

/// <summary>A glowing speck or a puff of dust.</summary>
public struct Mote
{
    public Vector2 At, Before, Velocity;
    public int Age, Life;
    public bool Dust;
}

/// <summary>The rules of the mine: the keeper, the flame, the gloom and everything that moves.</summary>
public sealed class Mine
{
    /// <summary>Ticks for which a full flame burns.</summary>
    public const int Burn = 26 * 60;
    public const int FlareTicks = 36, DeathTicks = 48;
    public const float FlarePrice = .18f;

    private readonly World2D _world = new();
    private readonly TileLayer _ground;
    private readonly int _crate, _gate;
    private readonly Vector2 _crateHome, _gateHome;
    private readonly List<string> _said = [];
    private readonly List<Mote> _motes = [];
    private uint _random = 2463534242;
    private float _gateUp;
    private bool _upHeld;
    private Spot? _camp;
    private readonly Vector2 _start;

    public Mine(TileArt art, SpriteSheet keeper)
    {
        Art = art;
        _ground = art.Map.Tiles("ground");
        Solid = art.Map.Collider(_ground);
        _world.AddTiles(Solid);
        _start = art.Map.Object("start").Position;
        Keeper = new CharacterMotor2D(_start, 8, 16);
        KeeperBefore = _start;
        Sprite = keeper.Player("idle");
        Braziers = [.. art.Map.ObjectsOf("brazier").Select(o => new Spot(o.Position))];
        Embers = [.. art.Map.ObjectsOf("cinder").Select(o => new Spot(o.Position))];
        Glooms = [.. art.Map.ObjectsOf("gloom").Select(o => new Gloom(o.Position + new Vector2(0, -8)))];
        Door = art.Map.Object("door").Position;
        Plate = art.Map.Object("plate").Position;
        _crateHome = art.Map.ObjectsOf("crate").Single().Position + new Vector2(0, -7);
        _crate = _world.Add(RigidMotion.Dynamic, Shape2D.Box(7, 7), _crateHome);
        _gateHome = art.Map.Object("gate").Position + new Vector2(0, -24);
        _gate = _world.Add(RigidMotion.Kinematic, Shape2D.Box(7, 24), _gateHome);
        Lifts = [.. art.Map.ObjectsOf("lift").Select(o =>
        {
            var at = o.Position + new Vector2(0, -3.5f);
            return new Lift(_world.Add(RigidMotion.Kinematic, Shape2D.Box(24, 3.5f), at), at,
                new(o.Properties.Number("dx"), o.Properties.Number("dy")), (int)(o.Properties.Number("seconds") * 60));
        })];
        Crate = CrateBefore = _world[_crate];
        Gate = GateBefore = _gateHome;
    }

    public TileArt Art { get; }
    public TileCollider Solid { get; }
    public CharacterMotor2D Keeper { get; }
    public SpritePlayer Sprite { get; }
    public IReadOnlyList<Spot> Braziers { get; }
    public IReadOnlyList<Spot> Embers { get; }
    public IReadOnlyList<Gloom> Glooms { get; }
    public IReadOnlyList<Lift> Lifts { get; }
    public IReadOnlyList<Mote> Motes => _motes;
    /// <summary>What happened in this tick, for sounds and the log.</summary>
    public IReadOnlyList<string> Said => _said;
    public Vector2 Door { get; }
    public Vector2 Plate { get; }
    public Vector2 KeeperBefore { get; private set; }
    public Vector2 Gate { get; private set; }
    public Vector2 GateBefore { get; private set; }
    public Body2DState Crate { get; private set; }
    public Body2DState CrateBefore { get; private set; }
    public bool FacesLeft { get; private set; }
    /// <summary>What is left of the torch, from 1 to 0.</summary>
    public float Flame { get; private set; } = 1;
    /// <summary>Ticks that the present flare goes on.</summary>
    public int Flare { get; private set; }
    public int Tick { get; private set; }
    /// <summary>Ticks since the first key. The torch waits for it.</summary>
    public int Played { get; private set; }
    public int Deaths { get; private set; }
    /// <summary>Ticks since the keeper fell, or 0.</summary>
    public int Dying { get; private set; }
    /// <summary>Ticks since the keeper went through the door, or 0.</summary>
    public int Left { get; private set; }
    /// <summary>The keeper came back at a brazier in this tick.</summary>
    public bool Returned { get; private set; }
    public bool PlateDown { get; private set; }
    public bool GateOpen => _gateUp >= 1;
    public int Lit => Braziers.Count(b => b.Since >= 0);
    public int Cinders => Embers.Count(b => b.Since >= 0);
    public bool DoorOpen => Lit == Braziers.Count;

    /// <summary>How far the torch shines, in pixels.</summary>
    public float Reach => (Flame > 0 ? 38 + 72 * Flame : 12) + 70 * Flare / FlareTicks;

    public void Step(PlayerCommand input)
    {
        Tick++;
        _said.Clear();
        Returned = false;
        KeeperBefore = Keeper.DrawnFeet;
        CrateBefore = Crate;
        GateBefore = Gate;
        foreach (var lift in Lifts) (lift.Before, lift.At) = (lift.At, lift.AtTick(Tick));
        foreach (var lift in Lifts) _world.MoveTo(lift.Body, lift.At);
        MoveGate();
        _world.Step();
        Crate = _world[_crate];

        if (Left > 0) Left++;
        else if (Dying > 0) Fall();
        else Walk(input);

        Haunt();
        Drift();
    }

    private void Walk(PlayerCommand input)
    {
        // Up jumps too. Only the press counts, so holding it does not hop.
        bool up = input.MoveY > .5, held = up || input.Held.HasFlag(PlayerButtons.Jump);
        bool jump = up && !_upHeld || input.Pressed.HasFlag(PlayerButtons.Jump);
        _upHeld = up;
        Keeper.Step(_world, new Walk2D((float)input.MoveX * 98, jump, held, Drop: input.MoveY < -.5));

        if (input.MoveX != 0) FacesLeft = input.MoveX < 0;
        if (Keeper.Jumped)
        {
            Say("jump");
            Puff(Keeper.Feet, 4);
        }
        if (Keeper.Landed > 120)
        {
            Say("land");
            Puff(Keeper.Feet, Keeper.Landed > 260 ? 10 : 5);
        }
        if (Keeper.Landed > 200) Sprite.Play("land", restart: true);
        else if (!Keeper.Grounded) Sprite.Play(Keeper.Velocity.Y < 0 ? "jump" : "fall");
        else if (input.MoveX != 0) Sprite.Play("run");
        else if (Sprite.Clip?.Name != "land" || Sprite.Finished) Sprite.Play("idle");
        Sprite.Step();
        if (Sprite.Happened("step")) Say("step");

        if (Played > 0 || input != default) Played++;
        if (Played > 0) Flame = MathF.Max(0, Flame - 1f / Burn);
        if (Flare > 0) Flare--;
        else if ((input.Pressed & (PlayerButtons.Interact | PlayerButtons.Use)) != 0 && Flame > .02f)
        {
            Flare = FlareTicks;
            Flame = MathF.Max(0, Flame - FlarePrice);
            Say("flare");
            Burst(Torch, 26, 90);
            foreach (var gloom in Glooms)
                if (Vector2.Distance(gloom.At, Keeper.Center) < 150) gloom.Scared = 170;
        }

        foreach (var brazier in Braziers)
        {
            var way = brazier.At - Keeper.Feet;
            if (MathF.Abs(way.X) > 13 || way.Y is < -8 or > 30) continue;
            Flame = 1;
            _camp = brazier;
            if (brazier.Since >= 0) continue;
            brazier.Since = Tick;
            Say(DoorOpen ? "door" : "kindle");
            Burst(brazier.At + new Vector2(0, -20), 40, 80);
        }
        foreach (var ember in Embers)
        {
            if (ember.Since >= 0 || Vector2.DistanceSquared(ember.At + new Vector2(0, -7), Keeper.Center) > 13 * 13) continue;
            ember.Since = Tick;
            Flame = MathF.Min(1, Flame + .12f);
            Say("cinder");
            Burst(ember.At + new Vector2(0, -7), 12, 50);
        }

        if (OnSpikes() || Keeper.Crushed || Glooms.Any(g => Vector2.DistanceSquared(g.At, Keeper.Center) < 12 * 12)) Die();
        else if (DoorOpen && Keeper.Grounded && Vector2.Distance(Door, Keeper.Feet) < 9)
        {
            Left = 1;
            Say("home");
        }
    }

    private bool OnSpikes()
    {
        foreach (float side in stackalloc[] { -3f, 3f })
        {
            var (x, y) = _ground.CellAt(Keeper.Feet + new Vector2(side, -2));
            var tile = _ground[x, y];
            if (!tile.IsEmpty && Art.Map.SetOf(tile.Id) is { } set && set.ClassOf(tile.Id - set.First) == "spikes"
                && Keeper.Feet.Y > y * _ground.TileHeight + 7) return true;
        }
        return false;
    }

    private void Die()
    {
        Dying = 1;
        Deaths++;
        Flare = 0;
        Say("hurt");
        Burst(Keeper.Center, 24, 70);
    }

    private void Fall()
    {
        if (++Dying < DeathTicks) return;
        Dying = 0;
        Returned = true;
        Flame = 1;
        Keeper.Place(_camp?.At ?? _start);
        KeeperBefore = Keeper.Feet;
        foreach (var gloom in Glooms) (gloom.At, gloom.Before, gloom.Velocity, gloom.Scared) = (gloom.Home, gloom.Home, default, 0);
        if (!PlateDown) HomeCrate();
        Say("back");
    }

    private void HomeCrate()
    {
        _world.SetPose(_crate, _crateHome);
        _world.SetVelocity(_crate, default);
        Crate = CrateBefore = _world[_crate];
    }

    private void MoveGate()
    {
        bool down = MathF.Abs(Crate.Position.X - Plate.X) < 14 && MathF.Abs(Crate.Position.Y + 7 - Plate.Y) < 6
            || MathF.Abs(Keeper.Feet.X - Plate.X) < 11 && MathF.Abs(Keeper.Feet.Y - Plate.Y) < 3;
        if (down != PlateDown) Say(down ? "press" : "release");
        PlateDown = down;
        // It does not come down on the keeper.
        bool under = MathF.Abs(Keeper.Feet.X - _gateHome.X) < 16 && MathF.Abs(Keeper.Center.Y - _gateHome.Y) < 40;
        _gateUp = Math.Clamp(_gateUp + (down ? 1 / 50f : under ? 0 : -1 / 70f), 0, 1);
        Gate = _gateHome - new Vector2(0, 46 * _gateUp);
        _world.MoveTo(_gate, Gate);
        // A crate in a corner is of no use to anyone, so it finds its way back while nobody looks.
        if (!down && Vector2.Distance(Crate.Position, _crateHome) > 4 && Vector2.Distance(Crate.Position, Keeper.Center) > 260) HomeCrate();
    }

    private void Haunt()
    {
        foreach (var gloom in Glooms)
        {
            gloom.Before = gloom.At;
            var way = Keeper.Center - gloom.At;
            float far = way.Length();
            var toward = far > .01f ? way / far : new(0, -1);
            var want = Vector2.Zero;
            if (gloom.Scared > 0)
            {
                gloom.Scared--;
                want = toward * -75;
            }
            // Without a flame they come from everywhere.
            else if (Dying == 0 && Left == 0 && (far < 190 || Flame <= 0))
            {
                float edge = Reach * .72f;
                want = far < edge - 4 ? toward * -(30 + 130 * (1 - far / edge)) : far > edge + 4 ? toward * (28 + 26 * (1 - Flame) + (Flame <= 0 ? 40 : 0)) : default;
            }
            else
            {
                var home = gloom.Home - gloom.At;
                if (home.Length() > 3) want = home / home.Length() * 30;
            }
            foreach (var brazier in Braziers)
            {
                var from = gloom.At - (brazier.At - new Vector2(0, 20));
                float d = from.Length();
                if (brazier.Since >= 0 && d is < 78 and > .01f) want += from / d * (90 * (1 - d / 78) + 30);
            }
            gloom.Velocity += (want - gloom.Velocity) * .07f;
            gloom.At += gloom.Velocity / 60;
        }
    }

    /// <summary>The tip of the torch.</summary>
    public Vector2 Torch => Keeper.Feet + new Vector2(FacesLeft ? -7 : 7, -17);

    private float Random()
    {
        _random ^= _random << 13;
        _random ^= _random >> 17;
        _random ^= _random << 5;
        return (_random >> 8) / 16777216f;
    }

    private void Drift()
    {
        for (int i = _motes.Count - 1; i >= 0; i--)
        {
            var mote = _motes[i];
            if (++mote.Age >= mote.Life)
            {
                _motes.RemoveAt(i);
                continue;
            }
            mote.Before = mote.At;
            mote.Velocity *= mote.Dust ? .9f : .95f;
            if (!mote.Dust) mote.Velocity += new Vector2((Random() - .5f) * 6, -1.1f);
            mote.At += mote.Velocity / 60;
            _motes[i] = mote;
        }
        if (Tick % 9 == 0 && Flame > 0 && Dying == 0 && Left == 0) Spark(Torch, new((Random() - .5f) * 14, -22), 40);
        for (int i = 0; i < Braziers.Count; i++)
            if (Braziers[i].Since >= 0 && (Tick + i * 3) % 11 == 0)
                Spark(Braziers[i].At + new Vector2((Random() - .5f) * 10, -24), new((Random() - .5f) * 16, -30 - 14 * Random()), 70);
    }

    private void Spark(Vector2 at, Vector2 velocity, int life)
    {
        if (_motes.Count < 220) _motes.Add(new() { At = at, Before = at, Velocity = velocity, Life = life });
    }

    private void Burst(Vector2 at, int count, float speed)
    {
        for (int i = 0; i < count; i++)
        {
            // Points in a circle, without angles, so every machine draws the same ones.
            Vector2 way;
            do way = new(Random() * 2 - 1, Random() * 2 - 1); while (way.LengthSquared() > 1);
            Spark(at, way * speed, 24 + (int)(Random() * 30));
        }
    }

    private void Puff(Vector2 at, int count)
    {
        for (int i = 0; i < count && _motes.Count < 220; i++)
            _motes.Add(new() { At = at, Before = at, Velocity = new((Random() - .5f) * 90, -Random() * 22), Life = 14 + (int)(Random() * 12), Dust = true });
    }

    private void Say(string what) => _said.Add(what);

    /// <summary>One number for the whole state.</summary>
    public ulong Digest()
    {
        ulong sum = _world.Digest();
        void Mix(float value) => sum = (sum ^ BitConverter.SingleToUInt32Bits(value)) * 1099511628211;
        void Both(Vector2 value)
        {
            Mix(value.X);
            Mix(value.Y);
        }
        Both(Keeper.Feet);
        Both(Keeper.Velocity);
        Mix(Flame);
        foreach (var gloom in Glooms) Both(gloom.At);
        foreach (var mote in _motes) Both(mote.At);
        return sum;
    }
}
