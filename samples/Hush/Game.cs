using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

internal enum Phase { Title, Play, Dead, Dawn, Over }

/// <summary>
/// Hush. Men with lanterns break into a dark house, and the player is what lives there. It climbs every wall and ceiling,
/// light burns it, and it can only take somebody who does not see it coming.
/// </summary>
public sealed partial class ProjectGame : CommandGame
{
    internal const float Dt = 1f / TicksPerSecond;
    private const float Creep = 3.3f, Rush = 6.4f, Laden = 2.5f, Leap = 11.5f;

    private readonly AudioEnvironment _acoustics;
    private readonly HashSet<string> _seenHints = [];
    private readonly Shell _shell = new();
    private Random _dice = new(1);
    private RigidWorld _world = null!;
    private Phase _phase;
    private int _since, _runTicks, _snuffed, _thrown, _deaths, _burnt, _first;
    private double _yaw, _pitch;
    private float _health, _exposure, _noise, _far, _stride, _beam;
    private Vector3 _focus, _way, _asked;
    private int _quiet;

    internal Door[] Doors = [];
    internal Lamp[] Lamps = [];
    internal Item[] Items = [];
    internal Storm Storm = null!;
    internal Climber You = null!;
    internal Creature Creature = new();
    internal Item? Held;
    internal Chandelier Chandelier = new();
    /// <summary>Where the picture is taken from, now and one tick ago.</summary>
    internal (Vector3 Eye, Vector3 Way, float Fov) Camera, CameraBefore;

    public ProjectGame() => _acoustics = MakeAcoustics();

    public override string Title => "Hush";
    public override bool SupportsViewSwitch => false;
    public override string ActionLabel => "Use";
    /// <summary>The morning goes on until someone asks for another night, so the game itself never stops.</summary>
    public override bool IsComplete => false;
    public override bool Succeeded => _phase == Phase.Over;
    internal bool Ended => _phase == Phase.Over && PhaseTicks > 240;
    public override Replay<PlayerCommand> CommandReplay => Pilot.Recorded;

    internal Phase Phase => _phase;
    internal int PhaseTicks => Tick - _since;
    internal double Yaw => _yaw;
    internal double Pitch => _pitch;
    /// <summary>How brightly the creature is lit, from 0 to 1.</summary>
    internal float Exposure => _exposure;
    /// <summary>How much of a lantern falls on it now.</summary>
    internal float Beam => _beam;
    /// <summary>From 1 to 0. Light takes it, darkness and blood give it back.</summary>
    internal float Health => _health;
    /// <summary>How far its last sound carried, in meters. It fades.</summary>
    internal float Noise => _noise;
    internal Random Dice => _dice;
    internal int PlayTicks => _runTicks;
    internal int Snuffed => _snuffed;
    internal int Throws => _thrown;
    internal int Deaths => _deaths;
    internal bool Hunting => _phase == Phase.Play;
    internal AudioEnvironment Acoustics => _acoustics;
    /// <summary>The ears are where the head is, and turn with the picture.</summary>
    internal Vector3 Ear => _phase == Phase.Title || Morning >= 0 ? new(0, 1.7f, 5.6f) : Lerp(You.At, Camera.Eye, .35f);
    private Vector3 Sideways => Direction(_yaw + Math.PI / 2, 0);

    protected override void OnReset()
    {
        _dice = new(7);
        _seenHints.Clear();
        _escaped.Clear();
        _done.Clear();
        _back = [];
        _mercy = 1;
        _runTicks = _snuffed = _thrown = _deaths = _burnt = _first = Seen = 0;
        (_line, _lineAt) = ("", -9999);
        (_caption, _speaker, _captionAt) = ("", "", -9999);
        Furnish();
        Enter(Phase.Title);
        You.Put(new(.5f, 6.3f, House.North + .1f), Vector3.UnitZ, new(-.25f, -1, 0));
        foreach (var lamp in Lamps) lamp.Lit = lamp.Plan.Name is "landing" or "gallery" or "hall-west" or "hall-east" or "fire";
        Listen();
    }

    /// <summary>Put everything where it is when a visit begins.</summary>
    private void Furnish()
    {
        _world = new RigidWorld { AngularDamping = .6f, SleepVelocity = .05f };
        Ground(_world);
        Doors = Door.All(_world);
        _front = Array.FindIndex(Doors, d => d.Front);
        Lamps = [.. Furnishing.Lamps.Select(p => new Lamp(p) { Lit = p.Name is "fire" or "landing" or "kitchen" or "bedroom", Glow = p.Name is "fire" or "landing" or "kitchen" or "bedroom" ? 1 : 0 })];
        Items = [.. Furnishing.Items.Select((p, i) => new Item(p, i, _world))];
        Men = [.. Person.All.Select((p, i) => new Man(this, p, i))];
        (Chandelier, Storm, Creature, Heart, Held, Stolen, _deed, _carried, _flung, _prey) = (new(), new(), new(), new(), null, null, Deed.None, null, null, null);
        (_feastAt, _jarAt, _hurtAt, _called) = (-9999, -9999, -9999, -9999);
        _heard.Clear();
        _takes.Reset();
        _script.Clear();
        _beat = _tense = _hunt = _roam = _fear = 0;
        (_health, _exposure, _noise, _beam, _far, _stride, _rest, _quiet) = (1, 0, 0, 0, 3, 0, 0, 0);
        _signs = (new(0, 0, 0, 0, 0, 1), new(0, 0, 0, 0, 0, 1));
        You = new(_shell);
        Gather();
        You.Put(new(.6f, House.Roof, -.5f), -Vector3.UnitY, new(0, 0, 1));
        (_yaw, _pitch) = (Math.PI, -.42);
        (_way, _asked) = (default, default);
        _focus = Focus;
        See(true);
    }

    /// <summary>The house as something that falling things land on.</summary>
    internal static void Ground(RigidWorld world)
    {
        foreach (var box in (ReadOnlySpan<PhysicsBox>)[.. House.Masonry, .. House.Panes, .. House.Slabs, .. House.Rails, .. Furnishing.Solids]) world.Add(RigidMotion.Static, [RigidShape.Box(box.HalfSize)], box.Center, friction: .7f);
        foreach (ref readonly var ramp in House.Ramps.AsSpan())
        {
            float run = ramp.Max.Y - ramp.Min.Y, slope = ramp.Gradient.Y, length = run * MathF.Sqrt(1 + slope * slope) / 2;
            var middle = new Vector3((ramp.Min.X + ramp.Max.X) / 2, ramp.BaseHeight + run / 2 * slope, (ramp.Min.Y + ramp.Max.Y) / 2);
            world.Add(RigidMotion.Static, [RigidShape.Box(new((ramp.Max.X - ramp.Min.X) / 2, .1f, length))], middle - ramp.Normal * .1f, Arc(Vector3.UnitY, ramp.Normal, Vector3.UnitX), friction: .9f);
        }
    }

    private void Enter(Phase phase) => (_phase, _since) = (phase, Tick);

    /// <summary>For the checks in Art/rules.cs: cling somewhere, look somewhere.</summary>
    internal void Put(Vector3 at, Vector3 up, double yaw, double pitch = 0)
    {
        if (_phase != Phase.Play) { Enter(Phase.Play); _runTicks = 5000; }
        You.Put(at, up, Direction(yaw, 0));
        (_yaw, _pitch, _way, _asked) = (yaw, pitch, default, default);
        _focus = Focus;
        See(true);
    }

    protected override void OnCommand(PlayerCommand command)
    {
        bool looks = _phase is Phase.Play;
        double turned = command.AbsoluteLook ? command.LookX - _yaw : command.LookX;
        if (looks)
        {
            _yaw += turned;
            _pitch = Math.Clamp(command.AbsoluteLook ? command.LookY : _pitch + command.LookY, -1.25, 1.15);
            _quiet = Math.Abs(turned) > .0005 ? 0 : _quiet + 1;
        }
        _heard.Clear();
        foreach (var item in Items) item.Before = item.Now;
        foreach (var door in Doors) door.Before = door.Open;
        Chandelier.Before = Chandelier.Y;
        CameraBefore = Camera;

        Storm.Step(this);
        switch (_phase)
        {
            case Phase.Title:
                if ((command.Pressed & (PlayerButtons.Fire | PlayerButtons.Interact | PlayerButtons.Jump)) != 0) Begin();
                break;
            case Phase.Play:
                _runTicks++;
                Live(command, looks ? turned : 0);
                if (_phase != Phase.Play) break;
                foreach (var man in Men) man.Step();
                Burn();
                Direct();
                break;
            case Phase.Dead:
                foreach (var man in Men) man.Remember();
                if (PhaseTicks > 100 && (command.Pressed & (PlayerButtons.Fire | PlayerButtons.Interact | PlayerButtons.Jump)) != 0 || PhaseTicks > 900) Again();
                break;
            case Phase.Dawn:
                foreach (var man in Men) man.Remember();
                // The picture goes dark, and comes back in the hall, where it sits on the window again.
                if (PhaseTicks == Night) { You.Put(new(.5f, 6.3f, House.North + .1f), Vector3.UnitZ, new(-.25f, -1, 0)); foreach (var lamp in Lamps) lamp.Lit = false; }
                You.Step(default, 18);
                if (Morning > 440) { Enter(Phase.Over); Emit(new("complete", "house")); }
                break;
            default:
                foreach (var man in Men) man.Remember();
                if (Ended && (command.Pressed & (PlayerButtons.Fire | PlayerButtons.Interact | PlayerButtons.Jump)) != 0) OnReset();
                break;
        }
        // Behind the title it sits on the big window and waits.
        if (_phase == Phase.Title) You.Step(PhaseTicks % 900 is > 520 and < 610 ? new(0, PhaseTicks % 1800 < 900 ? -.8f : .8f, 0) : default, 12);
        Creature.Tick(this);
        Carry();
        _world.Step();
        Follow();
        Bodies();
        foreach (var door in Doors) Swing(door);
        Fall();
        foreach (var lamp in Lamps) lamp.Step(Tick);
        Feel();
        See(false);
        Teach();
        Ease();
        Listen();
        Watch();
    }

    private void Begin()
    {
        // The moment of the first press decides what the night is like, so a replay finds it again.
        _dice = new(Tick * 7919 + 13);
        Furnish();
        Enter(Phase.Play);
        Storm.Call(Tick + 250, 1);
        Visit(0);
    }

    /// <summary>After the light has won, the same visit begins again, without those that it took and those that ran.</summary>
    private void Again()
    {
        string[] dead = [.. Men.Where(m => m.Mode == Mode.Dead).Select(m => m.Who.Name)];
        Furnish();
        Enter(Phase.Play);
        foreach (var man in Men)
            if (dead.Contains(man.Who.Name)) man.Turn(Mode.Dead);
            else if (_escaped.Contains(man.Who.Name)) man.Turn(Mode.Gone);
        // The later ones look up as soon as they are in the hall. It waits upstairs.
        if (Wave > 0) { You.Put(new(-8.6f, House.Attic, .2f), -Vector3.UnitY, new(1, 0, 0)); (_yaw, _pitch) = (Math.PI / 2, -.3); _focus = Focus; See(true); }
        Visit(Wave);
    }

    internal void Perish()
    {
        if (_phase != Phase.Play) return;
        _deaths++;
        // The same visit gets a little easier every time.
        _mercy = MathF.Max(.4f, _mercy - .12f);
        _burnt = Heart.Burned >= 1 ? 1 : 0;
        _health = 0;
        Release();
        Enter(Phase.Dead);
        Say("perish", "creature", You.At);
    }
    internal bool HeartBurned => _burnt == 1;

    /// <summary>How long the night still lasts after the last man, and how long it has been morning, in ticks.</summary>
    internal const int Night = 110;
    internal int Morning => _phase == Phase.Over ? 440 + PhaseTicks : _phase == Phase.Dawn ? PhaseTicks - Night : -1;

    internal void Finish()
    {
        Release();
        Enter(Phase.Dawn);
        Say("dawn", "sky", new(0, 6, -6.5f));
    }

    // ---- The body

    private void Live(PlayerCommand command, double turned)
    {
        if (_deed != Deed.None) { Act(); return; }
        bool rush = (command.Held & PlayerButtons.Sprint) != 0;
        float speed = _carried != null ? Laden : rush ? Rush : Creep;
        if (You.Flies) { You.Step(default, 0); if (You.Landed > 0) Lands(); }
        else
        {
            var wish = Heading(command, turned, speed);
            // The low light of the hall shows little of a body that hardly moves.
            You.Step(wish, rush ? 34 : 26);
            Strides(You.Speed);
            Nudge(wish);
            if ((command.Pressed & PlayerButtons.Jump) != 0) Spring();
        }
        Aimed = Aim();
        Prey = Choose();
        if ((command.Pressed & PlayerButtons.Interact) != 0) Interact(Aimed);
        else if ((command.Pressed & PlayerButtons.Reload) != 0) Whisper();
        else if ((command.Pressed & PlayerButtons.Fire) != 0) Strike();
    }

    /// <summary>
    /// Where the player wants to go, along the surface. Forward on a wall in front of the eyes is up. Once a held key has
    /// carried the body around an edge, the same key keeps it going the same way, until the eyes or the key change.
    /// </summary>
    private Vector3 Heading(PlayerCommand command, double turned, float speed)
    {
        float x = (float)command.MoveX, y = (float)command.MoveY, much = MathF.Sqrt(x * x + y * y);
        if (much < .08f) { _way = _asked = default; return default; }
        var asked = new Vector3(x / much, 0, y / much);
        var (s, c) = SinCos(_yaw);
        var flat = new Vector3(s * asked.Z + c * asked.X, 0, -c * asked.Z + s * asked.X);
        var up = You.Up;
        Vector3 way;
        if (up.Y < -.6f) way = Along(flat, up);
        else
        {
            way = Rotate(flat, Arc(Vector3.UnitY, up, new(c, 0, s)));
            // With the wall behind the eyes, forward follows them up or down.
            if (up.Y < .5f && Dot(flat, up) > .3f && _pitch > .12) way = Scale(way, -1);
        }
        way = Unit(way, You.Ahead);
        if (_way != default && Dot(asked, _asked) > .9f)
        {
            // Carry the old way along with the surface and with the eyes.
            var old = Unit(Along(_way, up), way);
            if (turned != 0) old = Rotate(old, Turn(up, up.Y < -.3f ? turned : -turned));
            float agree = Dot(old, way);
            way = agree > .45f ? Unit(Lerp(old, way, .2f), way) : old;
            // The eyes come after it when nobody moves them.
            if (agree < .45f && _quiet > 18 && Length(Flat(way)) > .5f)
            {
                double goal = Exact.Atan2(way.X, -way.Z), off = Math.IEEERemainder(goal - _yaw, Math.Tau);
                _yaw += Math.Clamp(Math.Round(off, 6) * .06, -.05, .05);
            }
        }
        (_way, _asked) = (way, asked);
        return Scale(way, speed * MathF.Min(1, much));
    }

    /// <summary>Claws on boards. They make hardly a sound until it runs.</summary>
    private void Strides(float speed)
    {
        if (speed < .3f) return;
        float last = _stride;
        _stride += speed * Dt / (speed > 4.4f ? 1.25f : .62f);
        if ((int)_stride == (int)last) return;
        string on = Under;
        float loud = (speed > 4.4f ? 8.5f : 1.9f) * (on == "carpet" ? .45f : 1);
        Sound(You.At, loud, "claws");
        _noise = MathF.Max(_noise, loud);
        Say(speed > 4.4f ? "gallop" : "claw", "creature", You.Ground, on);
    }

    /// <summary>For the picture: the closest surface to a hand or a foot.</summary>
    internal float Near(Vector3 at, out Vector3 normal) => _shell.Near(at, out normal, 1.2f);

    /// <summary>What the claws are on.</summary>
    internal string Under => You.Up.Y < -.5f ? "ceiling" : You.Up.Y < .5f ? "wall" : Carpets.On(You.Ground) ? "carpet" : House.At(You.At) is Zone.Kitchen || House.At(You.At) == Zone.Hall && You.Ground.Y < .1f ? "stone" : "wood";

    private void Lands()
    {
        bool hard = You.Landed > 5;
        Sound(You.At, hard ? 6.5f : 4, "claws");
        _noise = MathF.Max(_noise, hard ? 6.5f : 4);
        Say("land", "creature", You.Ground, hard ? "hard" : "soft");
        (_way, _asked) = (default, default);
    }

    /// <summary>A leap to the place that the player looks at.</summary>
    private void Spring()
    {
        var way = Camera.Way;
        // Look past the own body.
        float skip = MathF.Max(0, Dot(You.At - Camera.Eye, way)) + .5f;
        var from = Camera.Eye + Scale(way, skip);
        float far = _shell.Cast(from, way, 9, .05f);
        var to = from + Scale(way, far);
        _shell.Near(to, out var land, .4f);
        to += Scale(land, Climber.Size);
        var line = to - You.At;
        float length = Length(line);
        if (far >= 9 || length > 9.5f || length < .9f)
        {
            var out2 = Unit(way + Scale(You.Up, .45f), way);
            You.Let(Scale(out2, Leap * .75f));
        }
        else
        {
            float t = MathF.Max(.16f, length / Leap);
            // Away from the surface at first, or it would scrape along it.
            You.Let(Scale(line, 1 / t) + new Vector3(0, .5f * Climber.Gravity * t, 0), land);
        }
        You.At += Scale(You.Up, .06f);
        Say("leap", "creature", You.At);
        Sound(You.At, 2.5f, "claws");
    }

    /// <summary>Doors give way to a shoulder, without a sound worth hearing.</summary>
    private void Nudge(Vector3 wish)
    {
        if (Length(wish) < .5f) return;
        foreach (var door in Doors)
        {
            if (door.Front || !door.Blocks || door.Goal > .5f) continue;
            var box = door.Closed;
            var q = Vector3.Clamp(You.At, box.Min, box.Max) - You.At;
            if (Length(q) > .62f || Dot(Unit(q, wish), Unit(wish, q)) < .35f) continue;
            Push(door, true, .06f, "ease");
        }
    }

    // ---- The picture's place

    private Vector3 Focus => You.At + Scale(You.Up, .16f) + new Vector3(0, .1f, 0);

    /// <summary>
    /// The camera goes behind the body and slides along whatever is in its way. Under a ceiling it hangs a little lower, so
    /// that the room below is in the picture. The horizon always stays level.
    /// </summary>
    private void See(bool cut)
    {
        var way = Direction(_yaw, _pitch);
        var right = Direction(_yaw + Math.PI / 2, 0);
        // Under a ceiling, looking down: over the shoulder, or its own back would be all there is to see.
        float down = Smooth(((float)-_pitch - .2f) / .5f) * Clamp(-You.Up.Y * 1.5f - .3f);
        if (_deed is Deed.Haul or Deed.Bite) down = 0;
        _down = cut ? down : _down + (down - _down) * .1f;
        var goal = Focus + Scale(right, .62f * _down) - new Vector3(0, .42f * _down, 0);
        float quick = Length(goal - _focus);
        _focus = cut || quick > 3 ? goal : Lerp(_focus, goal, .30f);
        float want = 2.9f + .55f * Clamp(-You.Up.Y) * (1 - _down) - 2.0f * _down + (You.Flies ? .35f : 0);
        _far = cut ? want : _far + (want - _far) * .09f;
        const float ball = .24f;
        var eye = _shell.Free(_focus, ball);
        const int steps = 10;
        for (int i = 0; i < steps; i++) eye = _shell.Free(eye - Scale(way, _far / steps), ball);
        eye = Clear(_focus, eye);
        // What it does to a man is seen from the side.
        bool shows = _deed is Deed.Haul or Deed.Bite;
        _stage = cut ? 0 : _stage + ((shows ? 1 : 0) - _stage) * (shows ? .11f : .08f);
        if (shows && _prey is { } prey)
        {
            var middle = _deed == Deed.Haul ? Lerp(You.At, prey.Chest, .45f) : You.At - new Vector3(0, .15f, 0);
            if (DeedTicks == 1) { _spot = middle; _side = Best(middle); }
            _spot = Lerp(_spot, middle, .2f);
        }
        if (_stage > .01f)
        {
            var stand = Clear(_spot, _shell.Free(_spot + Scale(_side, 2.7f), ball));
            float s = Smooth(_stage);
            eye = Lerp(eye, stand, s);
            way = Unit(Lerp(way, Unit(_spot - eye, way), s), way);
        }
        // It looks past the body, not at it.
        float fov = 1.12f + .10f * Clamp((You.Speed - 4) / 3) - .14f * _stage;
        fov = cut ? 1.12f : Camera.Fov + (fov - Camera.Fov) * .08f;
        Camera = (cut ? eye : Lerp(Camera.Eye, eye, .55f), way, fov);
        if (cut) CameraBefore = Camera;

        // From the side with the most room, and rather from where the eyes already are.
        Vector3 Best(Vector3 at)
        {
            var best = right;
            float most = -1;
            var ahead = Unit(Flat(way), You.Ahead);
            foreach (float lift in (float[])[.12f, .42f])
            foreach (var (x, z) in ((float, float)[])[(.8f, -.75f), (-.8f, -.75f), (1, -.1f), (-1, -.1f), (.7f, .8f), (-.7f, .8f), (.1f, -1)])
            {
                var along = Unit(Scale(right, x) + Scale(ahead, z) + new Vector3(0, lift, 0), right);
                var stand = Clear(at, _shell.Free(at + Scale(along, 2.7f), ball));
                var back = at - stand;
                float room = Length(back);
                // A cupboard next to it would be all there is to see.
                if (room > .1f && (!House.Clear(stand, at, Furnishing.Shades) || _shell.Cast(stand, Scale(back, 1 / room), room, .08f) < room - .3f)) room *= .3f;
                room -= .25f * z + .4f * lift;
                if (room > most + .01f) (best, most) = (along, room);
            }
            return best;
        }
        // Never through a wall or a floor.
        Vector3 Clear(Vector3 start, Vector3 end)
        {
            var line = end - start;
            float far = Length(line);
            return far > .1f && _shell.Cast(start, Scale(line, 1 / far), far, .08f) is var free && free < far - .1f ? start + Scale(line, MathF.Max(0, free - .05f) / far) : end;
        }
    }
    private float _down, _stage;
    private Vector3 _spot, _side = new(1, 0, 0);

    // ---- What light does

    private void Feel()
    {
        _noise *= .955f;
        float light = Clamp(LightAt(You.At));
        _exposure += (light - _exposure) * (light > _exposure ? .3f : .14f);
    }

    /// <summary>Lanterns burn it. In the dark it heals.</summary>
    private void Burn()
    {
        float sum = 0;
        foreach (var man in Men)
            if (man.Lit && man.Alive) sum += BeamAt(man, You.At, true);
        _beam += (MathF.Min(sum, 2) - _beam) * .3f;
        if (_beam > .22f)
        {
            _health -= MathF.Min(.34f, .22f * _beam) * (_deed == Deed.None ? 1 : .35f) * _mercy * Dt;
            if (Tick % 26 == 0) Say("sear", "creature", You.At);
            if (Tick % 170 == 5) Say("shriek", "creature", You.At, "burn");
            _hurtAt = Tick;
        }
        else if (Tick - _hurtAt > 150) _health = MathF.Min(1, _health + (_exposure < .2f ? .045f : .015f) * Dt);
        if (_health <= 0) Perish();
    }
    private int _hurtAt = -9999;
    private float _mercy = 1;
    /// <summary>Falls each time the light wins the same visit. They then see less, fear more and burn less.</summary>
    internal float Mercy => _mercy;
    internal int HurtAt => _hurtAt;

    /// <summary>A blow or a shot meets it. It loses its hold.</summary>
    internal void Struck(Man man, float much, string how)
    {
        if (_phase != Phase.Play) return;
        _health -= much;
        _hurtAt = Tick;
        Say(how == "shot" ? "shot" : "struck", "creature", You.At);
        if (_deed != Deed.None && _prey is { } prey) { _deed = Deed.None; prey.Turn(Mode.Stagger); _prey = null; }
        Release();
        var away = Unit(Flat(You.At - man.Feet), Scale(You.Ahead, -1));
        You.Let(Scale(away, 4.5f) + new Vector3(0, 1.5f, 0));
        if (_health <= 0) Perish();
    }

    /// <summary>What a lantern gives at a place, about 1 three meters before it.</summary>
    internal float BeamAt(Man man, Vector3 at, bool blocked)
    {
        var way = at - man.Lamp;
        float far = Length(way);
        if (far > 13 || far < .05f) return 0;
        float cos = Dot(way, man.Look) / far, share = Smooth((cos - .84f) / .1f) * man.Who.Lamp * 1.9f / (1 + far * far * .06f);
        return share > .02f && (!blocked || Sees(at, man.Lamp)) ? share : 0;
    }

    /// <summary>How brightly lamps, lanterns, the moon and lightning light a place, about 1 next to a lamp.</summary>
    internal float LightAt(Vector3 at)
    {
        float sum = .02f;
        foreach (var lamp in Lamps)
        {
            if (lamp.Glow < .05f) continue;
            var way = lamp.Flame - at;
            float far = Length(way);
            if (far >= lamp.Plan.Reach) continue;
            float edge = 1 - far / lamp.Plan.Reach, share = lamp.Plan.Power * lamp.Glow * edge * edge * 2.6f / (.5f + far * far * .45f);
            if (share > .01f && Sees(at, lamp.Flame + Scale(way, -.15f / MathF.Max(.3f, far)))) sum += share;
        }
        foreach (var man in Men)
        {
            if (!man.Lit) continue;
            float glow = 1 - Length(man.Lamp - at) / 3.2f;
            float share = BeamAt(man, at, false) + (glow > 0 ? .4f * glow * glow : 0);
            if (share > .01f && Sees(at, man.Lamp)) sum += share;
        }
        float moon = Storm.Flash > 0 ? 1.2f * Storm.Flash : .3f;
        if (Sees(at, at + Scale(Storm.Light, 40))) sum += moon;
        else if (Storm.Flash > .3f && Lit(at)) sum += .45f * Storm.Flash;
        return sum;
    }

    /// <summary>Rooms with a window are bright for the moment of a lightning.</summary>
    private static bool Lit(Vector3 at) => House.At(at) is not (Zone.Outside or Zone.Kitchen);

    /// <summary>Whether light can pass between two points: past walls, large furniture and closed doors.</summary>
    internal bool Sees(Vector3 from, Vector3 to)
    {
        if (!House.Clear(from, to, House.Masonry) || !House.Clear(from, to, House.Slabs) || !House.Clear(from, to, Furnishing.Shades)) return false;
        foreach (var door in Doors)
            if (door.Open < .35f && House.Ray(from, to - from, door.Closed.Min, door.Closed.Max) < 1) return false;
        return true;
    }

    /// <summary>Something made a noise that carries this many meters through open air.</summary>
    internal void Sound(Vector3 at, float carries, string kind, Man? from = null)
    {
        // Thunder covers everything but the loudest.
        float masked = carries * (1 - .85f * Storm.Rumble);
        if (_phase != Phase.Play) return;
        foreach (var man in Men) if (man != from) man.Hear(at, masked, kind);
    }

    // ---- State

    private static double Q(float v) => Math.Round(v, 3);
    private static JsonArray P(Vector3 v) => new(Q(v.X), Q(v.Y), Q(v.Z));

    public override JsonObject State => new()
    {
        ["phase"] = _phase.ToString().ToLowerInvariant(),
        ["creature"] = new JsonObject
        {
            ["at"] = P(You.At), ["up"] = P(You.Up), ["on"] = You.Flies ? "air" : Under, ["yaw"] = Math.Round(_yaw, 3), ["pitch"] = Math.Round(_pitch, 3), ["room"] = House.Title(House.At(You.At)),
            ["health"] = Q(_health), ["exposure"] = Q(_exposure), ["beam"] = Q(_beam), ["noise"] = Q(_noise), ["holds"] = _carried?.Who.Name ?? Held?.Name ?? "nothing", ["aims"] = Aimed.ToString(), ["prey"] = Prey?.Who.Name ?? "nobody", ["does"] = _deed.ToString().ToLowerInvariant()
        },
        ["visit"] = Wave, ["next"] = _rest / TicksPerSecond,
        ["men"] = new JsonArray([.. Men.Where(m => m.Mode != Mode.Away).Select(m => (JsonNode)m.State)]),
        ["heart"] = new JsonObject { ["at"] = P(Heart.At), ["carrier"] = Heart.Carrier?.Who.Name ?? "nobody", ["burned"] = Q(Heart.Burned), ["taken"] = Heart.Taken },
        ["doors"] = new JsonObject(Doors.Select(d => KeyValuePair.Create(d.Name, (JsonNode?)(d.Open > .5f ? "open" : "closed")))),
        ["lamps"] = new JsonObject(Lamps.Select(l => KeyValuePair.Create(l.Plan.Name, (JsonNode?)(l.Broken ? "broken" : l.Lit ? "lit" : "out")))),
        ["storm"] = new JsonObject { ["flash"] = Q(Storm.Flash), ["rumble"] = Q(Storm.Rumble) },
        ["taken"] = Taken, ["escaped"] = Escaped, ["deaths"] = _deaths, ["seen"] = Seen, ["seconds"] = Math.Round(_runTicks / 60.0, 1), ["bodies"] = _world.Digest().ToString("x16")
    };
}
