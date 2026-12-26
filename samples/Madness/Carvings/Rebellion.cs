using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The rebellion of the shoggoths, in tunnels under the sea. The weapon cannot kill them. It drives them, always away from the one who fires, so where
/// you stand decides where they go. Flesh swallows a shot. An eye does not, and a shoggoth has to look before it strikes. Halfway they learn to call.
/// What the player learns here holds in chapter 13: it follows voices, it looks before it strikes, an eye that is blinded stops it, and stone can hold it.
/// </summary>
internal sealed class Rebellion(Vector3 origin) : History(origin)
{
    // ---- The place. North is -Z, and the floor is at zero.

    /// <summary>Where the middle of a shoggoth can be: X from, X to, Z from, Z to.</summary>
    private readonly record struct Room(float West, float East, float North, float South) { public bool Holds(float x, float z) => x >= West && x <= East && z >= North && z <= South; }
    private static readonly Room[][] Floors =
    [
        [new(-6.4f, 6.4f, -15.4f, -2.6f), new(-26, -6.4f, -10, -8)], [new(-.35f, .35f, -64, -20)],
        [new(-11.4f, 11.4f, -83.4f, -60.6f), new(-31, -11.4f, -73, -71), new(11.4f, 31, -73, -71)], [new(-13.4f, 13.4f, -122.4f, -95.6f)], [new(-13.4f, 13.4f, -122.4f, -95.6f)],
    ];
    private static readonly Dictionary<string, (Vector3 Low, Vector3 High)> Doors = new()
    {
        ["den"] = (new(-9.6f, 0, -11.6f), new(-9, 5, -6.4f)), ["north"] = (new(-2.6f, 0, -18.6f), new(2.6f, 5, -18)), ["back"] = (new(-2.6f, 0, -19.6f), new(2.6f, 5, -19)), ["end"] = (new(-2.6f, 0, -58), new(2.6f, 5, -57.4f)),
        ["west"] = (new(-14.6f, 0, -74.6f), new(-14, 5, -69.4f)), ["east"] = (new(14, 0, -74.6f), new(14.6f, 5, -69.4f)), ["last"] = (new(-2.6f, 0, -86.6f), new(2.6f, 5, -86)), ["shut"] = (new(-2.6f, 0, -92.6f), new(2.6f, 5, -92)),
    };
    private static readonly Vector3 Pit = new(0, 0, -109); private const float Rim = 5;
    /// <summary>Cracked stones in the roof, by stage. The weapon brings them down.</summary>
    private static readonly Vector3[][] Loose = [[], [new(0, 5, -32), new(0, 5, -45)], [new(-8, 7, -66), new(8, 7, -78)], [new(-9, 8, -100), new(9, 8, -118), new(9, 8, -100), new(-9, 8, -118)], []];
    private static readonly Vector3 WheelWest = new(-12.8f, 1.3f, -76.6f), WheelEast = new(12.8f, 1.3f, -67.4f);

    private static readonly (float X, float Z)[] Piers = [(-17, -98), (-17, -109), (-17, -120), (17, -98), (17, -109), (17, -120), (-9, -126), (0, -126), (9, -126)];
    private static readonly List<(Vector3 Low, Vector3 High)> _blocks = []; private static (Vertex[], uint[])? _built;

    public static void Lay(Level level, Vector3 o)
    {
        _blocks.Clear(); _built = null; void B(float x0, float y0, float z0, float x1, float y1, float z1) { var (low, high) = (new Vector3(x0, y0, z0), new Vector3(x1, y1, z1)); level.Box(o + low, o + high); _blocks.Add((low, high)); }
        // A wall along Z or X with a doorway 5.2 wide and 5 high.
        void WallX(float z0, float z1, float west, float east, float high, bool door) { if (!door) { B(west, 0, z0, east, high, z1); return; } B(west, 0, z0, -2.6f, high, z1); B(2.6f, 0, z0, east, high, z1); B(-2.6f, 5, z0, 2.6f, high, z1); }
        void WallZ(float x0, float x1, float north, float south, float high, float door) { if (door == 0) { B(x0, 0, north, x1, high, south); return; } B(x0, 0, north, x1, high, door - 2.6f); B(x0, 0, door + 2.6f, x1, high, south); B(x0, 5, door - 2.6f, x1, high, door + 2.6f); }
        void Den(float from, float to, float z) { B(from, -.6f, z - 2.6f, to, 0, z + 2.6f); B(from, 5, z - 2.6f, to, 5.6f, z + 2.6f); B(from, 0, z - 3.2f, to, 5, z - 2.6f); B(from, 0, z + 2.6f, to, 5, z + 3.2f); B(MathF.Abs(from) > MathF.Abs(to) ? from - .6f : to, 0, z - 2.6f, MathF.Abs(from) > MathF.Abs(to) ? from : to + .6f, 5, z + 2.6f); }
        B(-9.6f, -.6f, -18.6f, 9.6f, 0, .6f); B(-9.6f, 8, -18.6f, 9.6f, 8.6f, .6f); WallX(0, .6f, -9.6f, 9.6f, 8, false); WallX(-18.6f, -18, -9.6f, 9.6f, 8, true); WallZ(-9.6f, -9, -18, 0, 8, -9); WallZ(9, 9.6f, -18, 0, 8, 0); Den(-28, -9.6f, -9);
        B(-3.2f, -.6f, -58, 3.2f, 0, -18.6f); B(-3.2f, 5, -58, 3.2f, 5.6f, -18.6f); B(-3.2f, 0, -58, -2.6f, 5, -18.6f); B(2.6f, 0, -58, 3.2f, 5, -18.6f);
        B(-14.6f, -.6f, -86.6f, 14.6f, 0, -58); B(-14.6f, 8, -86.6f, 14.6f, 8.6f, -58); WallX(-58.6f, -58, -14.6f, 14.6f, 8, true); WallX(-86.6f, -86, -14.6f, 14.6f, 8, true); WallZ(-14.6f, -14, -86, -58, 8, -72); WallZ(14, 14.6f, -86, -58, 8, -72); Den(-33, -14.6f, -72); Den(14.6f, 33, -72);
        B(-3.2f, -.6f, -92, 3.2f, 0, -86.6f); B(-3.2f, 5, -92, 3.2f, 5.6f, -86.6f); B(-3.2f, 0, -92, -2.6f, 5, -86.6f); B(2.6f, 0, -92, 3.2f, 5, -86.6f);
        WallX(-92.6f, -92, -17, 17, 9, true); WallX(-126.6f, -126, -17, 17, 9, false); WallZ(-17.6f, -17, -126, -92, 9, 0); WallZ(17, 17.6f, -126, -92, 9, 0); B(-17.6f, 9, -126.6f, 17.6f, 9.6f, -92);
        // The floor of the last hall runs round the well. A low rim keeps an Old One out of it, but not a shoggoth.
        B(-17.6f, -.6f, -104.4f, 17.6f, 0, -92); B(-17.6f, -.6f, -126.6f, 17.6f, 0, -113.6f); B(-17.6f, -.6f, -113.6f, -4.6f, 0, -104.4f); B(4.6f, -.6f, -113.6f, 17.6f, 0, -104.4f); B(-5, 0, -104.6f, 5, .9f, -104.2f); B(-5, 0, -113.8f, 5, .9f, -113.4f); B(-5, 0, -113.4f, -4.6f, .9f, -104.6f); B(4.6f, 0, -113.4f, 5, .9f, -104.6f);
        // A floor of the well, so that nobody falls for ever, and pillars to put between oneself and them.
        B(-5, -12, -114, 5, -11.4f, -104); foreach (float x in (float[])[-5.4f, 5.4f]) foreach (float z in (float[])[-65, -79]) B(x - .7f, 0, z - .7f, x + .7f, 8, z + .7f);
        // Half pillars in the last hall carry the ribs of its roof.
        foreach (var (x, z) in Piers) if (MathF.Abs(x) > 16) B(MathF.Min(x, x - MathF.Sign(x) * .55f), 0, z - .55f, MathF.Max(x, x - MathF.Sign(x) * .55f), 9, z + .55f); else B(x - .55f, 0, z, x + .55f, 9, z + .55f);
        level.Zones.Add(new("rebellion", o + new Vector3(-40, -14, -130), o + new Vector3(40, 12, 4), "sea") { Shelter = 1 });
    }

    // ---- Who is there

    private enum Mood { Work, Come, Rear, Lash, Reel, Held, Lure, Tame, Gone }
    private struct Eye { public float Side, High, Size; public int Age, Lasts; public readonly bool Open => Age > 16 && Age < Lasts; }
    private sealed class Mass(Vector3 at, float size, float yaw)
    {
        public Vector3 At = at, Before = at, Push, Lash; public float Size = size, Yaw = yaw, Tall = size * 1.5f; public float YawBefore = yaw, TallBefore = size * 1.5f; public Mood Mood = Mood.Come; public int Since, Wait = 80, Chain, Last = -999, Called, Seed; public readonly List<Eye> Eyes = [];
        public Vector3 Of(in Eye eye) { var (s, c) = SinCos(Yaw + eye.Side); return At + new Vector3(s * Size * .9f, eye.High * Tall, -c * Size * .9f); }
        public void Be(Mood mood) => (Mood, Since) = (mood, 0);
        /// <summary>How far it has grown, as in <see cref="Growth"/>, how long it has lived, how far it is a block, and all that one tick before. Only the picture reads it.</summary>
        public (float Stage, float Lived, float Block) Form = (-1, 0, 0), FormBefore;
    }
    private sealed class Friend(string id, Vector3 at, float yaw) { public string Id = id; public Vector3 At = at; public float Yaw = yaw; public bool Dead; public int Held; }

    private readonly List<Mass> _masses = []; private readonly List<Friend> _friends = []; private readonly Dictionary<string, int> _shut = []; private readonly bool[] _fallen = new bool[4]; private readonly List<(Vector3 At, int Since)> _rubble = [];
    private bool _split, _turned, _out, _loose; private int? _stone; private int _again; private int _done, _tame; private float _west, _westBefore, _east, _eastBefore, _raise, _raised, _still, _age, _aged; private int _kin = 3;
    protected override int Stages => 5;
    /// <summary>How many of the player's own kind live through it.</summary>
    public int Spared => _kin;

    private void Close(World world, string door) { if (_shut.ContainsKey(door)) return; var (low, high) = Doors[door]; _shut[door] = world.Level.Box(O + low, O + high); world.Say("gate", O + (low + high) / 2, Vector3.UnitY, 1, door); }
    private void Lift(World world, string door) { if (_shut.Remove(door, out int body)) { world.Level.Rigid.Remove(body); var (low, high) = Doors[door]; world.Say("gate", O + (low + high) / 2, Vector3.UnitY, .6f, door); } }

    protected override void Set(World world, int stage)
    {
        _again = 0; _loose = false; Gone(world); _masses.Clear(); _friends.Clear(); _rubble.Clear(); Array.Clear(_fallen); (_split, _turned, _out, _done, _tame, _west, _east, _raise, _raised, _still) = (false, false, false, 0, 0, 0, 0, 0, 0, 0); foreach (string door in Doors.Keys) if (_shut.Remove(door, out int body)) world.Level.Rigid.Remove(body);
        switch (stage)
        {
            // Your servant is lifting stones for an overseer. Then it stops.
            case 0: Close(world, "north"); if (Falls == 0) Stand(world, new(4.6f, 0, -4), -.75); else Stand(world, new(6, 0, -9), -Math.PI / 2); _masses.Add(new(new(-2, 0, -11), 2.1f, 2.4f) { Mood = Falls == 0 ? Mood.Work : Mood.Come }); _friends.Add(new("overseer", new(-2.7f, 0, -7), .85f) { Dead = Falls > 0 }); if (Falls == 0) { world.Aim("Look how your servant works"); world.Play("elder", .3f); } else { world.Aim("Drive it back into its den"); world.Play("danger", .7f); } break;
            // One fills the whole passage. Nobody can get past, and behind you the gate is down.
            case 1: Close(world, "back"); Stand(world, new(0, 0, -21.4f), 0); _masses.Add(new(new(0, 0, -40), 2.4f, MathF.PI)); world.Aim("Force it back through the passage"); world.Play("danger", .8f); break;
            // Two of them, two gates, two friends at the wheels.
            case 2: Close(world, "end"); Close(world, "last"); Stand(world, new(0, 0, -60.5f), 0); _masses.Add(new(new(-6, 0, -76), 2.2f, MathF.PI)); _masses.Add(new(new(24, 0, -72), 2.2f, -MathF.PI / 2) { Mood = Mood.Work }); _friends.Add(new("west", WheelWest with { Y = 0, X = -12 }, -1.57f)); _friends.Add(new("east", WheelEast with { Y = 0, X = 12 }, 1.57f)); world.Aim("Drive them behind the gates, before they reach your friends"); world.Play("danger", .6f); break;
            // The great one, and the well. When it falls in the first time, it divides.
            case 3: Close(world, "shut"); Stand(world, new(0, 0, -94.4f), 0); _masses.Add(new(new(0, 0, -119), 3.2f, MathF.PI)); world.Aim("Drive it into the well"); world.Play("shoggoth", 1); break;
            case 4: Close(world, "shut"); Stand(world, new(0, 0, -100), 0); _masses.Add(new(new(0, 0, -119), 2.6f, MathF.PI) { Mood = Mood.Tame }); world.Aim("Speak to it"); world.Play("", 0); break;
        }
    }

    // From gate to gate it goes on where the player is.
    protected override bool Leaps(int stage) => stage == 4;

    // ---- The rules

    protected override void Play(World world)
    {
        (_aged, _westBefore, _eastBefore) = (_age, _west, _east); _age += 1 - _still; var hero = world.Hero.Feet - O; Voices(world, hero);
        foreach (var friend in _friends) Help(world, friend);
        for (int i = _masses.Count - 1; i >= 0; i--) { Live(world, _masses[i], hero); if (_masses[i].Mood == Mood.Gone) _masses.RemoveAt(i); }
        switch (Stage)
        {
            case 0:
                // It flows over the stone that it was told to carry, and then there is no stone.
                if (_stone != null && _masses.Any(m => m.Mood != Mood.Work && Length(m.At - Laid) < m.Size * .8f)) { Gone(world); world.Say("swallow", O + Laid, default, 1, "shoggoth"); }
                if (_masses.Count == 0) { if (_done++ == 0) { world.Play("", 0); Close(world, "den"); Lift(world, "north"); world.Aim("Go on to the north gate", O + new Vector3(0, 0, -20)); } if (hero.Z < -19.8f) Next(world); } break;
            case 1: if (_masses.Count == 0) { _done++; if (_done == 1) world.Play("", 0); if (_done == 1) world.Aim("Go on into the hall", O + new Vector3(0, 0, -60)); if (hero.Z < -59.2f) Next(world); } break;
            case 2:
                Turned(world); if (_shut.ContainsKey("west") && _shut.ContainsKey("east") && Again(world)) { if (_done++ == 0) { world.Play("", 0); Lift(world, "last"); _kin = 1 + _friends.Count(f => !f.Dead); world.Aim("Go on to the well", O + new Vector3(0, 0, -94)); } if (hero.Z < -93.4f) Next(world); } break;
            case 3: if (_masses.Count == 0 && _done == 0) world.Play("", 0); if (_masses.Count == 0 && ++_done > 150) Next(world); break;
            case 4: Tame(world, hero); break;
        }
    }

    // Both gates are down and it is quiet. Then the west gate goes up again, from below, and what comes out is larger than what went in.
    private bool Again(World world)
    {
        if (_again > Up) return true; _again++; var gate = O + new Vector3(-14.3f, 0, -72); if (_again == 1) { world.Rest(); world.Play("", 0); _masses.Add(new(new(-18.4f, 0, -72), 2.6f, MathF.PI / 2) { Mood = Mood.Work, Seed = 41 }); }
        if (_again == 70) world.Say("dread", gate, default, 1, "west"); if (_again > 100 && _again % 60 == 0) world.Say("gate", gate, Vector3.UnitY, .5f, "west"); if (_again < Up) return false;
        _again++; Lift(world, "west"); _west = 0; var mass = _masses[^1]; mass.Be(Mood.Lash); mass.Lash = Vector3.UnitX; world.Say("lash", gate, Vector3.UnitX, 1.4f, "shoggoth"); world.Play("danger", 1); world.Aim("Take the west gate again"); return false;
    }
    private const int Up = 380;
    // How far it has the gate up: it heaves, and the gate slips back a little each time.
    private float Heaved(float blend) { if (_again == 0 || _again > Up) return 0; float t = Math.Clamp((_again - 1 + blend - 110) / (Up - 110), 0, 1); return t <= 0 ? 0 : 4.8f * Math.Clamp(t + .035f * MathF.Sin(t * 31) * (1 - t), 0, 1); }

    // Whoever calls draws them. It is the only way to get one off a friend.
    private void Voices(World world, Vector3 hero) { if (!Calls || Stage == 4) return; foreach (var mass in _masses) if (mass.Mood is Mood.Come or Mood.Rear && Length(mass.At - hero) < 30) mass.Called = 150; }

    // The second one has listened. It hangs a likeness of an Old One in its door, and the likeness calls with your friend's voice.
    private void Turned(World world)
    {
        if (_turned || _masses.All(m => m.Mood != Mood.Work) || !_shut.ContainsKey("west")) return; _turned = true; var mass = _masses.First(m => m.Mood == Mood.Work); mass.At = mass.Before = new(17.6f, 0, -72); mass.Be(Mood.Lure); world.Aim("Somebody calls at the east gate", O + new Vector3(9, 0, -72));
    }
    private static Vector3 Likeness(Mass mass) => mass.At + new Vector3(-mass.Size - 1.6f, 0, 0);

    private void Help(World world, Friend friend)
    {
        if (friend.Dead) return; foreach (var mass in _masses) if (Stage > 0 && mass.Mood is Mood.Come or Mood.Rear && Length(mass.At - friend.At) < mass.Size + 1.3f) { if (++friend.Held > 100) { friend.Dead = true; world.Say("headless", O + friend.At + new Vector3(0, 2, 0), Vector3.UnitY, 1, friend.Id); mass.Called = 0; mass.Wait = 60; } else if (friend.Held % 40 == 1) world.Say("call", O + friend.At + new Vector3(0, 2, 0), default, 1, friend.Id); return; }
        friend.Held = Math.Max(0, friend.Held - 1);
    }

    // The gate comes down behind a shoggoth when somebody turns the wheel: a friend at once, or the player, who has to stand there.
    private bool Wheel(World world, string gate, Vector3 wheel, ref float turned, Vector3 hero)
    {
        var friend = _friends.FirstOrDefault(f => f.Id == gate); bool mine = Length((hero - wheel) with { Y = 0 }) < 2.2f; turned += friend is { Dead: false } ? .028f : mine ? .017f : -.004f; turned = Math.Clamp(turned, 0, 1); if (turned < 1) return false; Close(world, gate); return true;
    }

    private void Live(World world, Mass mass, Vector3 hero)
    {
        mass.Since++; mass.Before = mass.At; (mass.YawBefore, mass.TallBefore) = (mass.Yaw, mass.Tall); Grow(mass); if (mass.Called > 0) mass.Called--; if (mass.Wait > 0) mass.Wait--; var way = hero - mass.At; way.Y = 0; float far = Length(way);
        for (int i = mass.Eyes.Count - 1; i >= 0; i--) { var eye = mass.Eyes[i]; if (++eye.Age > eye.Lasts + 10) mass.Eyes.RemoveAt(i); else mass.Eyes[i] = eye; }
        if (Length(mass.Push) > .2f) { Shift(mass, Scale(mass.Push, World.Dt)); mass.Push = Scale(mass.Push, .93f); }
        switch (mass.Mood)
        {
            case Mood.Work: if (Stage == 0) Turn(world, mass, hero); return;
            case Mood.Lure:
                if (mass.Since % 110 == 20) world.Say("call", O + Likeness(mass) + new Vector3(0, 2, 0), default, 1, "likeness"); if (Length(hero - Likeness(mass)) < 5) { mass.Be(Mood.Lash); mass.Lash = Scale(way, 1 / MathF.Max(.1f, far)); world.Say("lash", O + mass.At, way, 1.4f, "shoggoth"); } return;
            case Mood.Come:
                var (to, prey) = Prey(mass, hero); way = to - mass.At; way.Y = 0; far = Length(way); Face(mass, way, .05f); float pace = (mass.Called > 0 ? 3.1f : 1.9f) * (mass.Wait > 0 ? .4f : 1), near = mass.Size + (prey ? .4f : 4.2f); if (far > near) Shift(mass, Scale(Round(mass, way), pace * World.Dt / MathF.Max(.1f, far)));
                // One eye after another comes up out of the foam and looks around.
                if (mass.Eyes.Count(e => e.Age < e.Lasts) < (Stage == 3 && !_split ? 2 : 1) && mass.Since % 34 == 0) Open(world, mass, (Chance(mass) - .5f) * 1.7f, .3f + Chance(mass) * .5f, .30f, 105, .4f);
                if (!prey && far < mass.Size + 5.5f && mass.Wait == 0) { mass.Be(Mood.Rear); mass.Eyes.Clear(); Open(world, mass, 0, .72f, .52f, 70); world.Say("rear", O + mass.At + new Vector3(0, mass.Tall, 0), way, 1, "shoggoth"); }
                break;
            // It has to look before it strikes. Blind it now.
            case Mood.Rear: Face(mass, way, .08f); mass.Tall += (mass.Size * 2.1f - mass.Tall) * .08f; if (mass.Since >= 62) { mass.Be(Mood.Lash); mass.Lash = Scale(way, 1 / MathF.Max(.1f, far)); world.Say("lash", O + mass.At, way, 1, "shoggoth"); } break;
            case Mood.Lash:
                if (mass.Since < 26) Shift(mass, Scale(mass.Lash, 10.5f * World.Dt)); if (mass.Since < 30 && far < mass.Size + 1.15f) { Harm(world, .36f, O + mass.At, 12); mass.Since = 30; mass.Wait = 160; } if (mass.Since > 60) { mass.Be(Mood.Come); mass.Wait = Math.Max(mass.Wait, 100); } break;
            case Mood.Reel: if (mass.Since > (mass.Chain >= 3 ? 130 : 55)) { mass.Be(Mood.Come); mass.Wait = Math.Max(mass.Wait, 50); } break;
            case Mood.Held: if (mass.Since % 22 == 0 && mass.Eyes.Count < 5) Open(world, mass, (Chance(mass) - .5f) * 1.9f, .25f + Chance(mass) * .4f, .36f, 120); if (mass.Since > 260) mass.Be(Mood.Come); break;
            case Mood.Tame: return;
        }
        if (mass.Mood != Mood.Rear) mass.Tall += (mass.Size * 1.5f - mass.Tall) * .06f;
        if (far < mass.Size + .2f && mass.Mood is Mood.Come or Mood.Rear) { Harm(world, .2f, O + mass.At, 11); mass.Be(Mood.Come); mass.Wait = 130; mass.Push = Scale(way, -3 / MathF.Max(.1f, far)); }
        Banish(world, mass, hero);
    }

    // The first minute: it lifts a stone and puts it down as the overseer tells it. It lifts it again, and puts it down though nobody has told it to. It looks,
    // and then there is no head. Half of this is seen while the wall still opens.
    private const int Serves = 410; private static readonly Vector3 Laid = new(-2 + 2.5f * .6755f, .4f, -11 + 2.5f * .7374f);
    private void Gone(World world) { if (_stone is { } body) world.Level.Rigid.Remove(body); _stone = null; }
    private static float Lifted(float t) => t < 340 ? Even((t - 100) / 90) * (1 - Even((t - 255) / 70)) : Even((t - 385) / 60) * (1 - Even((t - Serves - 60) / 60));
    // It takes the shape of what it is told to make before it makes it: first it is a block itself, and then it lays one. The last time nobody has told it.
    private static float Shaped(float t) => t < 340 ? Even((t - 14) / 62) * (1 - .8f * Even((t - 120) / 60)) * (1 - Even((t - 262) / 60)) : .8f * Even((t - 345) / 40) * (1 - Even((t - Serves - 10) / 50));
    private void Grow(Mass mass)
    {
        float obeys = Math.Clamp(_done / 100f, 0, 1), raised = Even(_raise * 2.2f), to = Stage switch { 0 => mass.Mood == Mood.Work ? 1.7f * Even((mass.Since - Serves - 55) / 120f) : 2.1f, 1 => 2.3f, 2 => _again > 0 ? 3.2f : mass.Mood is Mood.Work or Mood.Lure || _turned ? 2.8f : 2.4f, 3 => _split ? 3.3f : 4, _ => 2.8f - 2.7f * obeys };
        // Light that cuts it takes some of its shape away.
        if (mass.Mood is Mood.Reel or Mood.Held) to -= .9f; var form = mass.Form; if (form.Stage < 0) form.Stage = to; mass.FormBefore = form; form.Stage += Math.Clamp(to - form.Stage, -.03f, .02f); form.Lived += (1 - _still) * World.Dt * Growth.Pace(form.Stage) * (mass.Mood is Mood.Rear or Mood.Lash ? 2.2f : 1);
        form.Block += Math.Clamp((Stage == 0 && mass.Mood == Mood.Work ? Shaped(mass.Since) : Stage == 4 && form.Stage < .15f ? raised : 0) - form.Block, -.03f, .03f); mass.Form = form;
    }
    private static float Even(float x) { x = Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }
    private void Turn(World world, Mass mass, Vector3 hero)
    {
        var friend = _friends[0]; int since = mass.Since - Serves; if (mass.Since is 12 or 248 or 355) world.Say("call", O + friend.At + new Vector3(0, 2, 0), default, .8f, friend.Id); if (mass.Since == 325 || since == 118) world.Say("impact", O + mass.At, Vector3.UnitY, .5f, "stone", "stone"); if (since == 90) { Open(world, mass, 0, .6f, .5f, 90); world.Say("burst-open", O + mass.At, default, 1, "shoggoth"); } if (since == 40) world.Play("", 0); if (since == 230) { world.Play("danger", .7f); world.Aim("Drive it back into its den"); } if (since == 170) { friend.Dead = true; world.Say("headless", O + friend.At + new Vector3(0, 2, 0), Vector3.UnitY, 1, friend.Id); } if (since > 170) Face(mass, hero - mass.At, .06f); if (since == 118) _stone = world.Level.Box(O + Laid - new Vector3(.7f, .4f, .7f), O + Laid + new Vector3(.7f, .4f, .7f)); if (since > 240) { mass.Be(Mood.Come); mass.Wait = 90; }
    }

    private void Banish(World world, Mass mass, Vector3 hero)
    {
        switch (Stage)
        {
            case 0: if (mass.At.X < -12.4f) Away(world, mass); break;
            case 1: if (mass.At.Z < -60.5f) Away(world, mass); break;
            case 2:
                _loose |= _again > Up && (mass.At.X > -14 || mass.Mood != Mood.Lash); if (mass.At.X < -16.6f && !_shut.ContainsKey("west") && (_again == 0 || _loose)) { if (Wheel(world, "west", WheelWest, ref _west, hero)) Away(world, mass); }
                else if (mass.At.X < 13.6f) _out |= _turned; else if (mass.At.X > 16.6f && _out && !_shut.ContainsKey("east") && Wheel(world, "east", WheelEast, ref _east, hero)) Away(world, mass); break;
            case 3:
                if (MathF.Abs(mass.At.X - Pit.X) > Rim - .6f || MathF.Abs(mass.At.Z - Pit.Z) > Rim - .6f) break; world.Say("drown", O + Pit, -Vector3.UnitY, mass.Size / 3, "shoggoth"); mass.Be(Mood.Gone); if (_split) break;
                // It learns, even now: two climb out where one fell in.
                _split = true; foreach (int side in (int[])[-1, 1]) _masses.Add(new(new(side * 11, 0, -109 - side * 6), 2.1f, 0) { Wait = 150, Seed = side * 7 + 20 }); world.Say("divide", O + Pit, Vector3.UnitY, 1, "shoggoth"); world.Aim("There are two of them now. Drive both into the well"); break;
        }
    }
    private void Away(World world, Mass mass) { world.Say("banish", O + mass.At, default, 1, "shoggoth"); mass.Be(Mood.Gone); }

    // It comes to whoever speaks to it, and opens its eyes. Speak on, and it raises the stone of the city, and lets it sink when you stop. When the stone is
    // up, everybody stands still, the colors leave, and it is the carving on the wall.
    private void Tame(World world, Vector3 hero)
    {
        var mass = _masses[0]; var way = hero - mass.At; way.Y = 0; float far = Length(way); _raised = _raise; Face(mass, way, _raise > .1f ? .012f : .05f); if (Calls) _tame++; else if (_tame > 0 && far > 5) _tame--;
        if (_raise >= 1) { _still = MathF.Min(1, _still + 1 / 150f); if (_still >= 1 && ++_done > 1070) Next(world); return; }
        if (Calls && _raise == 0 && far > mass.Size + 4.1f) Shift(mass, Scale(Round(mass, way), 2.3f * World.Dt / far)); if (Calls && Clock % 16 == 0 && mass.Eyes.Count < 9) Open(world, mass, (Chance(mass) - .5f) * 1.8f, .2f + Chance(mass) * .7f, .22f + Chance(mass) * .2f, 600);
        if (Calls && far < mass.Size + 4.9f && _done < 100 && ++_done == 100) { world.Say("obey", O + mass.At, default, 1, "shoggoth"); world.Aim("Have it raise the stone"); }
        if (_done >= 100) { _raise = Math.Clamp(_raise + (Calls ? 1 / 260f : -1 / 340f), 0, 1); if (_raise >= 1) { _done = 1000; world.Play("grief", .5f); world.Say("raised", O + Stone(mass, 1).At, Vector3.UnitY, 1, "shoggoth"); } }
    }
    /// <summary>Where it holds the stone: before its feet, or high over itself. Also the way that the stone looks.</summary>
    private static (Vector3 At, Vector3 Way) Stone(Mass mass, float raised, float? turned = null)
    {
        float up = raised * raised * (3 - 2 * raised); var (s, c) = SinCos(turned ?? mass.Yaw); var ahead = new Vector3(s, 0, -c); return (mass.At + Scale(ahead, mass.Size + .95f - 1.35f * up + .5f * SinCos(up * Math.PI).Sin) + new Vector3(0, .72f + (mass.Size * 1.5f + .55f) * up, 0), Vector3.Normalize(ahead + new Vector3(0, .62f - .80f * up, 0)));
    }

    private (Vector3 At, bool Friend) Prey(Mass mass, Vector3 hero)
    {
        if (mass.Called > 0) return (hero, false); var best = hero; float near = Length(hero - mass.At) * .72f; bool friend = false; foreach (var f in _friends) if (!f.Dead && Stage > 0) { float far = Length(f.At - mass.At); if (far < near) (best, near, friend) = (f.At, far, true); } return (best, friend);
    }
    // Go around the well.
    private Vector3 Round(Mass mass, Vector3 way)
    {
        if (Stage < 3) return way; var to = Pit - mass.At; float far = Length(to); if (far > Rim + mass.Size + 1.6f || Dot(to, way) < 0) return way; float side = to.X * way.Z - to.Z * way.X > 0 ? 1 : -1, long_ = Length(way); return Scale(new Vector3(-to.Z * side, 0, to.X * side) - Scale(to, far < Rim + mass.Size ? .7f : .1f), long_ / far);
    }
    private static void Face(Mass mass, Vector3 way, float share) { double turn = Math.Atan2(way.X, -way.Z) - mass.Yaw; turn -= Math.Round(turn / Math.Tau) * Math.Tau; mass.Yaw += (float)Math.Round(turn * share, 5); }
    private void Shift(Mass mass, Vector3 step)
    {
        bool In(float x, float z) { foreach (var room in Floors[Stage]) if (room.Holds(x, z)) return true; return false; }
        float x = mass.At.X + step.X, z = mass.At.Z + step.Z; if (In(x, z)) { mass.At = new(x, 0, z); return; }
        // Pressed against a wall beside a doorway it runs into the doorway like water.
        if (In(x, mass.At.Z)) mass.At.X = x; else if (In(mass.At.X, z)) mass.At.Z = z; if (Stage is 0 or 2 && !In(x, mass.At.Z)) { float door = Stage == 0 ? -9 : -72, off = door - mass.At.Z, slide = Math.Clamp(off, -MathF.Abs(step.X), MathF.Abs(step.X)); if (MathF.Abs(off) < 5 && In(mass.At.X, mass.At.Z + slide)) mass.At.Z += slide; }
    }
    private static float Chance(Mass mass) { mass.Seed = (mass.Seed * 1103 + 12345) & 0x7fff; return mass.Seed / 32768f; }
    // One that only looks around is heard a little. One that looks before a blow, or in pain, is heard well.
    private void Open(World world, Mass mass, float side, float high, float size, int lasts, float loud = 1) { mass.Eyes.Add(new() { Side = side, High = high, Size = size, Lasts = lasts }); world.Say("eye", O + mass.Of(mass.Eyes[^1]), default, size * loud, "shoggoth"); }

    protected override Vector3 Disturb(World world, Vector3 from, Vector3 way)
    {
        var eye = from - O; float far = world.Level.Rigid.CastRay(from, from + Scale(way, 60), out var wall, new RigidFilter { Dynamic = false }) ? wall.Fraction * 60 : 60; Mass? body = null; int which = -1, stone = -1;
        for (int i = 0; i < Loose[Stage].Length; i++) if (!_fallen[i] && Meets(eye, way, Loose[Stage][i], .95f) is >= 0 and var t && t < far + 1) (far, stone) = (t, i);
        foreach (var mass in _masses)
        {
            float t = Meets(eye, way, mass.At + new Vector3(0, mass.Tall * .5f, 0), MathF.Max(mass.Size * .95f, mass.Tall * .5f)); if (mass.Mood == Mood.Lure && Meets(eye, way, Likeness(mass) + new Vector3(0, 1.2f, 0), 1.2f) is >= 0 and var l && l < far) t = l; if (t >= 0 && t < far) (far, body, which, stone) = (t, mass, -1, -1);
            for (int i = 0; i < mass.Eyes.Count; i++) if (mass.Eyes[i].Open && Meets(eye, way, mass.Of(mass.Eyes[i]), mass.Eyes[i].Size + .12f) is >= 0 and var e && e < far + mass.Size * .5f) (far, body, which, stone) = (MathF.Min(e, far), mass, i, -1);
        }
        var at = from + Scale(way, far); if (stone >= 0) { Fall(world, stone); return at; } if (body == null) { world.Say("impact", at, -way, .5f, "hero", "stone"); return at; }
        var back = way with { Y = 0 }; back = Scale(back, 1 / MathF.Max(.05f, Length(back))); if (body.Mood == Mood.Tame) { if (_raise >= 1) return at; _tame = 0; _raise = 0; _done = 0; body.Eyes.Clear(); Shift(body, Scale(back, 2)); world.Say("whimper", at, back, 1, "shoggoth"); return at; }
        if (body.Mood == Mood.Lure) { body.Be(Mood.Lash); body.Lash = Scale(back, -1); body.Called = 200; body.Chain = 0; world.Say("burst", at, back, 1, "shoggoth", "likeness"); world.Aim("Drive it behind the east gate"); return at; }
        if (which < 0) { body.Push += Scale(back, .8f); world.Say("swallow", at, back, .5f, "shoggoth"); return at; }
        // Eye after eye without a pause hurts it more and more.
        body.Chain = Clock - body.Last < 130 ? body.Chain + 1 : 1; body.Last = Clock; bool struck = body.Mood == Mood.Rear; body.Eyes.RemoveAt(which); float force = (struck ? 7.4f : 4.3f) * (1 + .25f * Math.Min(3, body.Chain - 1)) * (2.2f / body.Size) * (body.Mood == Mood.Held ? 1.3f : 1);
        body.Push = Scale(back, force); world.Say("burst", at, back, struck ? 1.4f : 1, "shoggoth", $"{body.Chain}"); if (body.Mood != Mood.Held) { body.Be(Mood.Reel); if (body.Chain >= 2) Open(world, body, (Chance(body) - .5f) * 1.2f, .4f + Chance(body) * .3f, .36f, 70); } return at;
    }

    private void Fall(World world, int stone)
    {
        _fallen[stone] = true; var at = Loose[Stage][stone] with { Y = 0 }; _rubble.Add((at, Clock)); world.Say("keystone", O + at, Vector3.UnitY, 1, "stone"); if (Length((world.Hero.Feet - O - at) with { Y = 0 }) < 1.8f) Harm(world, .5f, O + at);
        foreach (var mass in _masses) if (Length((mass.At - at) with { Y = 0 }) < mass.Size + 1.4f && mass.Mood != Mood.Lure) { mass.Be(Mood.Held); mass.Eyes.Clear(); mass.Push = default; world.Say("crush", O + mass.At, Vector3.UnitY, 1, "shoggoth"); }
    }

    public override IEnumerable<(string, string)> Prompts(World world)
    {
        if (Stage == 4) return _raise > .15f ? [] : [("aim", "Speak to it")]; if (Stage == 2 && _friends.Any(f => f.Held > 10 && !f.Dead)) return [("aim", "Call it to you")]; return [];
    }

    // ---- The one who plays by itself

    // Where it has to go. Before it turns, and when it obeys, the thing itself.
    public override IEnumerable<Vector3> Marks(World world)
    {
        if (_masses.Count == 0) return []; if (Stage == 4 || Stage == 0 && _masses.Any(m => m.Mood == Mood.Work)) return [O + _masses[0].At + new Vector3(0, _masses[0].Tall + .8f, 0)];
        return [O + Stage switch { 0 => new Vector3(-10.5f, 2.6f, -9), 1 => new(0, 2.6f, -58), 2 => _again == 0 && (_shut.ContainsKey("west") || _turned) ? new(15, 2.6f, -72) : new(-15, 2.6f, -72), _ => Pit + new Vector3(0, 1.4f, 0) }];
    }
    protected override PlayerCommand Think(World world)
    {
        var hero = world.Hero.Feet - O; var eye = world.Hero.Eye; if (Stage == 4) return Steer(world, O + Exact.Lerp(_masses[0].At + new Vector3(0, 2, 0), Stone(_masses[0], _raise).At, _raise * .7f), default) with { Held = PlayerButtons.Aim };
        if (Stage == 2 && _again is > 0 and <= Up) { var back = new Vector3(-3, 0, -71) - hero; return Steer(world, O + new Vector3(-14, 2, -72), Length(back) > .6f ? back : default); }
        if (Stage == 0 && _masses.Any(m => m.Mood == Mood.Work)) return Steer(world, O + _masses[0].At + new Vector3(0, 2, 0), default);
        Mass? mass = null; float near = 99; foreach (var m in _masses) if (m.Mood != Mood.Work) { float d = Length(m.At - hero); if (d < near) (mass, near) = (m, d); }
        if (mass == null) { var way = Stage switch { 0 => new Vector3(0, 0, hero.Z > -16 && MathF.Abs(hero.X) > 1 ? -15.5f : -21), 1 => new(0, 0, -61), 2 => hero.Z > -84 && MathF.Abs(hero.X) > 1 ? new(0, 0, -84) : new(0, 0, -95), _ => hero } - hero; return Steer(world, eye + (Length(way) > .3f ? way : world.Hero.Forward), way); }
        var exit = Stage switch { 0 => new Vector3(-14, 0, -9), 1 => new(0, 0, -62), 2 => _again == 0 && (_shut.ContainsKey("west") || _turned) ? new(18, 0, -72) : new(-18, 0, -72), _ => Pit }; bool inside = Stage == 0 && mass.At.X < -7 || Stage == 2 && MathF.Abs(mass.At.X) > 12;
        // Stand so that it is between you and the place where it has to go.
        var from = mass.At - exit; from.Y = 0; if (inside) from = new(-exit.X, 0, 0); var stand = mass.At + Scale(from, (mass.Size + 5.4f) / MathF.Max(.5f, Length(from))); stand.X = Math.Clamp(stand.X, Floors[Stage][0].West - 1, Floors[Stage][0].East + 1); stand.Z = Math.Clamp(stand.Z, Floors[Stage][0].North - 1, Floors[Stage][0].South + 1); if (Stage == 3 && mass.Mood == Mood.Held) stand = mass.At + Scale(from, (mass.Size + 3) / MathF.Max(.5f, Length(from)));
        if (Stage == 2 && inside && _friends.Any(f => f.Dead && f.Id == (exit.X < 0 ? "west" : "east"))) stand = (exit.X < 0 ? WheelWest : WheelEast) with { Y = 0 };
        var go = stand - hero; var round = hero - mass.At; round.Y = 0; var goal = stand - mass.At; goal.Y = 0; float cos = Dot(round, goal) / MathF.Max(.1f, Length(round) * Length(goal));
        // Around it, not through it.
        if (cos < .75f && !inside && Stage != 1) { float turn = round.X * goal.Z - round.Z * goal.X > 0 ? 1 : -1, want = mass.Size + 5.2f; go = Scale(new Vector3(-round.Z, 0, round.X), turn / Length(round)) + Scale(round, (want - Length(round)) * .35f / Length(round)); }
        if (Stage == 3 && Length(Pit - hero) < Rim + 2.5f) { var out_ = hero - Pit; go = Scale(new Vector3(-out_.Z, 0, out_.X), out_.X * go.Z - out_.Z * go.X > 0 ? 1 : -1) + Scale(out_, .3f); }
        if (mass.Mood == Mood.Lure) { if (near > 14) return Steer(world, O + Likeness(mass) + new Vector3(0, 1.2f, 0), Likeness(mass) - hero); return Steer(world, O + Likeness(mass) + new Vector3(0, 1.2f, 0), default) is var c && Math.Abs(c.LookX) < .006 && Ready ? c with { Pressed = PlayerButtons.Fire } : Steer(world, O + Likeness(mass) + new Vector3(0, 1.2f, 0), default); }
        Vector3? aim = null; foreach (var m in _masses) if (Length(m.At - hero) < 24) foreach (var e in m.Eyes) if (e.Age > 6 && e.Age < e.Lasts - 8 && (aim == null || e.Size > .5f)) aim = O + m.Of(e); bool eyeing = aim != null;
        for (int i = 0; i < Loose[Stage].Length; i++) if (!_fallen[i]) foreach (var m in _masses) if (m.Mood is Mood.Come && Length(m.At - Loose[Stage][i] with { Y = 0 }) < m.Size + .6f && Length(hero - Loose[Stage][i] with { Y = 0 }) > 3) aim = O + Loose[Stage][i];
        var command = Steer(world, aim ?? O + mass.At + new Vector3(0, mass.Tall * .6f, 0), go); bool on = aim is { } point && Math.Abs(Math.Atan2(point.X - eye.X, eye.Z - point.Z) - world.Hero.Yaw is var off ? off - Math.Round(off / Math.Tau) * Math.Tau : 0) < .02 && Math.Abs(command.LookY) < .005;
        if (on && Ready) command = command with { Pressed = PlayerButtons.Fire }; if (mass.Mood == Mood.Lash && mass.Since < 6 && near < mass.Size + 6 && Swoops) command = command with { MoveX = 1, MoveY = -.4, Pressed = PlayerButtons.Jump }; if (_friends.Any(f => f.Held > 20 && !f.Dead)) command = command with { Held = PlayerButtons.Aim }; return command;
    }

    public override string Where(World world) => $"{base.Where(world)}  {string.Join("  ", _masses.Select(m => $"{m.Mood} {m.At:0.0} called {m.Called} eyes {m.Eyes.Count}"))}";

    // ---- The picture

    private readonly Dictionary<string, Living.Figure> _figures = []; private readonly Living.Flesh _flesh = new(); private readonly Dictionary<Mass, int> _numbers = [];
    private Living.Figure Figure(string id) { if (!_figures.TryGetValue(id, out var figure)) _figures[id] = figure = new(_figures.Count + 3); return figure; }

    private static readonly (Vertex[], uint[]) Slab = new Living.Shape().Plate(Living.Shape.Box(new(-1.75f, -.62f), new(1.75f, .62f)), default, -.20f, .16f, .05f, Living.Bare).Plate(Living.Shape.Box(new(-1.62f, -.50f), new(1.62f, .50f)), default, .1f, .19f, .02f, Living.Bare).Plate(Living.Shape.Star(default, .46f, .20f), default, .19f, .30f, .45f, Living.Ochre).Turned(Matrix4x4.CreateRotationY(MathF.PI) * Matrix4x4.CreateTranslation(0, 0, -.04f), s => s.Plate(Living.Shape.Box(new(-1.75f, -.62f), new(1.75f, .62f)), default, 0, .16f, .05f, Living.Bare))
        .Turned(Matrix4x4.Identity, s => { foreach (var (x, y) in ((float, float)[])[(-1.30f, .28f), (-1.05f, .28f), (-1.30f, 0), (-1.05f, -.28f), (-.80f, 0), (1.05f, .28f), (1.30f, .28f), (.80f, 0), (1.05f, 0), (1.30f, -.28f)]) s.Plate([.. Enumerable.Range(0, 12).Select(i => new Vector2(x, y) + .075f * new Vector2(MathF.Cos(i * MathF.Tau / 12), MathF.Sin(i * MathF.Tau / 12)))], new(x, y), .19f, .235f, .5f, Living.Ochre); }).Done();
    // A lamp: a cup of stone on the wall with a light in it, and the ribs of the roof with the star that they carry over the well.
    private static readonly (Vertex[], uint[]) Cup = new Living.Shape().Rod([new(0, -.42f, 0), new(0, -.34f, 0), new(0, -.20f, 0), new(0, -.02f, 0), new(0, .06f, 0), new(0, .07f, 0), new(0, -.05f, 0)], [.03f, .09f, .11f, .24f, .30f, .26f, .20f], 20, Living.Bare).Done();
    private static readonly (Vertex[], uint[]) Roof = new Living.Shape().Turned(Matrix4x4.Identity, s =>
    {
        var middle = new Vector3(Pit.X, 8.35f, Pit.Z); foreach (var (x, z) in Piers) { var foot = new Vector3(x - (MathF.Abs(x) > 16 ? MathF.Sign(x) * .3f : 0), 6.2f, z + (MathF.Abs(x) > 16 ? 0 : .3f)); var way = Vector3.Normalize((middle - foot) with { Y = 0 }); var end = middle - way * 4.4f; s.Rod([.. Enumerable.Range(0, 25).Select(i => Living.Bend(foot, new(foot.X + way.X * 1.2f, 8.55f, foot.Z + way.Z * 1.2f), end, i / 24f))], [.. Enumerable.Repeat(.34f, 25)], 10, Living.Bare); }
        s.Rod([.. Enumerable.Range(0, 49).Select(i => middle + 4.4f * new Vector3(MathF.Cos(i * MathF.Tau / 48), 0, MathF.Sin(i * MathF.Tau / 48)))], [.. Enumerable.Repeat(.42f, 49)], 10, Living.Green); s.Turned(Matrix4x4.CreateRotationX(MathF.PI / 2) * Matrix4x4.CreateTranslation(Pit with { Y = 9 }), star => star.Plate(Living.Shape.Star(default, 4.1f, 1.75f), default, 0, .55f, .28f, Living.Ochre));
    }).Done();
    private static readonly Mesh Water = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(.010f, .030f, .030f, 1), 0, .06f) };

    // Every wall of a hall carries two courses that tell of the rebellion, between two of ornament.
    private static Batch[]? _bands;
    private static Batch[] Bands(Vector3 o)
    {
        var all = new List<Batch>(); int seed = 0;
        void Run(float ax, float az, float bx, float bz)
        {
            float metres = MathF.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az)), yaw = MathF.Atan2(bz - az, bx - ax); var (s, c) = MathF.SinCos(yaw); seed += 2;
            for (int i = 0; i < 4; i++) if (Relief.Band(i is 0 or 3 ? "ornament" : "story", seed + i * 2, metres, i is 0 or 3 ? null : "rebellion") is { } band) all.Add(new(Relief.Panel(metres, Relief.Course, band), [new(Matrix4x4.CreateRotationY(-yaw) * Matrix4x4.CreateTranslation(o + new Vector3(ax - s * .012f, .62f + i * Relief.Course, az + c * .012f)), Vector4.One)]) { Id = "relief", Passes = RenderPass.Color });
        }
        void Hall(float x, float north, float south, bool doorNorth, bool doorSouth, float west, float east)
        {
            if (doorNorth) { Run(-x, north, -2.6f, north); Run(2.6f, north, x, north); } else Run(-x, north, x, north); if (doorSouth) { Run(x, south, 2.6f, south); Run(-2.6f, south, -x, south); } else Run(x, south, -x, south);
            if (east != 0) { Run(x, north, x, east - 2.6f); Run(x, east + 2.6f, x, south); } else Run(x, north, x, south); if (west != 0) { Run(-x, south, -x, west + 2.6f); Run(-x, west - 2.6f, -x, north); } else Run(-x, south, -x, north);
        }
        Hall(9, -18, 0, true, false, -9, 0); Run(2.6f, -57.4f, 2.6f, -18.6f); Run(-2.6f, -18.6f, -2.6f, -57.4f); Hall(14, -86, -58, true, true, -72, -72); Hall(17, -126, -92, false, true, 0, 0); return [.. all];
    }
    // Where the lamps hang, and which way their wall looks.
    private static readonly (Vector3 At, Vector3 Out)[] Lamps = [(new(9, 4.9f, -3), -Vector3.UnitX), (new(-9, 4.9f, -15), Vector3.UnitX), (new(2.6f, 4.0f, -26), -Vector3.UnitX), (new(-2.6f, 4.0f, -39), Vector3.UnitX), (new(2.6f, 4.0f, -52), -Vector3.UnitX), (new(-14, 5.0f, -62), Vector3.UnitX), (new(14, 5.0f, -82), -Vector3.UnitX), (new(14, 5.0f, -61), -Vector3.UnitX), (new(-14, 5.0f, -83), Vector3.UnitX), (new(-17, 5.2f, -103.5f), Vector3.UnitX), (new(17, 5.2f, -114.5f), -Vector3.UnitX), (new(17, 5.2f, -103.5f), -Vector3.UnitX), (new(-17, 5.2f, -114.5f), Vector3.UnitX), (new(-4.5f, 5.2f, -126), Vector3.UnitZ), (new(4.5f, 5.2f, -126), Vector3.UnitZ), (new(-10.5f, 5.2f, -92), -Vector3.UnitZ), (new(10.5f, 5.2f, -92), -Vector3.UnitZ)];

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        var red = new List<Instance>(); var stones = new List<Instance>(); var cups = new List<Instance>(); var glows = new List<Instance>(); float blend = sight.Blend, time = Clock - 1 + blend, live = (_aged + (_age - _aged) * blend) / 60, alive = 1 - _still, raised = _raised + (_raise - _raised) * blend; var hero = world.Hero; int age = (int)_age;
        var whole = Matrix4x4.CreateTranslation(O); _built ??= Living.Blocks(_blocks); scene.Batches.Add(Living.Thing(_built.Value, [new(whole, Vector4.One)], alive, "rebellion-hall")); foreach (var band in _bands ??= Bands(O)) scene.Batches.Add(band);
        // The carved wall nearest to the player is awake too.
        Relief.Stirs = new(Nearest(hero.Eye - O) + O, .75f * alive); Relief.Swing = new(MathF.Sin(live * .9f) * .5f, MathF.Sin(live * .63f + 1) * .3f, 0, live);
        foreach (var mass in _masses)
        {
            if (!_numbers.TryGetValue(mass, out int number)) _numbers[mass] = number = _numbers.Count + 1; var at = O + Vector3.Lerp(mass.Before, mass.At, blend); float yaw = float.Lerp(mass.YawBefore, mass.Yaw, blend), high2 = float.Lerp(mass.TallBefore, mass.Tall, blend), since = mass.Since - 1 + blend; var (s, c) = MathF.SinCos(yaw); Vector3 ahead = new(s, 0, -c), side = new(c, 0, s), up = Vector3.UnitY; float w = mass.Size; bool rears = mass.Mood is Mood.Rear or Mood.Lash;
            var form = Vector3.Lerp(new(mass.FormBefore.Stage, mass.FormBefore.Lived, mass.FormBefore.Block), new(mass.Form.Stage, mass.Form.Lived, mass.Form.Block), blend); if (mass.Form.Stage < 0) form = default; var (wide, tall) = Growth.Size(form.X); Growth.Draw(_flesh, form.X, at, yaw, w * .92f / wide, high2 / tall, form.Y / Growth.Pace(form.X), number, hero.Eye, false, form.Z);
            foreach (var eye in mass.Eyes) { float aged = eye.Age - 1 + blend, open = Math.Clamp(aged / 16f, 0, 1) * Math.Clamp((eye.Lasts + 10 - aged) / 10f, 0, 1), up2 = MathF.Min(eye.High, .92f), shut = MathF.Sqrt(1 - up2 * up2); var (es, ec) = MathF.SinCos(yaw + eye.Side); var way = new Vector3(es, 0, -ec); var spot = at + up * eye.High * high2 + way * w * .9f * (float.Lerp(MathF.Max(.62f, shut), .94f * MathF.Pow(MathF.Pow(MathF.Abs(MathF.Sin(eye.Side)), 9) + MathF.Pow(MathF.Abs(MathF.Cos(eye.Side)), 9), -1 / 9f), form.Z)); _flesh.Eye(spot, Vector3.Normalize(Vector3.Lerp(way, Vector3.Normalize(hero.Eye - spot), .6f)), eye.Size * (.55f + .45f * open), open, 1, eye.Side * 9 + number, alive); }
            if (mass.Mood == Mood.Tame)
            {
                var (hold, look) = Stone(mass, raised, yaw); hold += O + at - O - mass.At; var x = Vector3.Normalize(Vector3.Cross(up, look)); var y = Vector3.Cross(look, x); var turn = new Matrix4x4(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, look.X, look.Y, look.Z, 0, hold.X, hold.Y, hold.Z, 1); scene.Batches.Add(Living.Thing(Slab, [new(turn, Vector4.One)], alive, "rebellion-stone") with { Passes = RenderPass.Color });
                foreach (int k in (int[])[-1, 1])
                {
                    var end = hold + x * k * 1.62f; var root = at + x * k * w * .62f + up * high2 * .42f - ahead * .1f; _flesh.Reach(root, root + x * k * (1.1f + .5f * raised) + up * .4f, end + x * k * (.95f - .1f * raised) - up * .2f - ahead * .1f, end - look * .30f - y * .05f, .50f, .17f, live, number + 10 + k); _flesh.Reach(end + x * k * .35f - look * .25f - y * .5f, end + x * k * .55f + look * .35f - y * .2f, end + look * .75f + y * .1f, end - x * k * .42f + look * .22f + y * .12f, .20f, .10f, live, number + 20 + k);
                }
                // From below one more pushes, and the others only wave.
                var under = hold - y * .55f; _flesh.Reach(at + up * high2 * .7f + ahead * .3f, at + up * (high2 + .2f) + ahead * .9f, under - up * .5f + ahead * .3f, under + ahead * .05f, .42f, .22f, live, number + 30);
                foreach (int k in (int[])[-1, 1]) { float wave = MathF.Sin(live * .8f + k); var root = at + x * k * w * .8f + up * .5f; _flesh.Reach(root, root + x * k * 1.2f + up * .2f, root + x * k * 1.7f + up * (1.2f + .3f * wave), root + x * k * (1.2f + .25f * wave) + up * (1.9f + .2f * wave) + ahead * .4f, .30f, .06f, live, number + 40 + k); }
            }
            else if (rears) for (int k = -1; k <= 1; k++) { float reach = mass.Mood == Mood.Lash ? 1 : Math.Clamp(since / 62f, 0, 1); var root = at + side * k * w * .55f + up * high2 * .6f; _flesh.Reach(root, root + up * 1.6f * reach + side * k * .8f, root + up * (2.2f - 1.4f * (mass.Mood == Mood.Lash ? 1 : 0)) * reach + ahead * 1.4f * reach + side * k, root + ahead * (1.2f + (mass.Mood == Mood.Lash ? 1.6f : .2f)) * reach + up * (1.4f - (mass.Mood == Mood.Lash ? 1.6f : 0)) * reach, .42f, .10f, live * 2, number + 10 + k); }
            if (_stone != null && mass == _masses[0]) stones.Add(new(Matrix4x4.CreateScale(1.5f, .8f, 1) * Matrix4x4.CreateRotationY(-2.4f) * Matrix4x4.CreateTranslation(O + Laid), Vector4.One));
            if (mass.Mood == Mood.Work && Stage == 0 && mass.Since < Serves + 118) { float high = .4f + 1.8f * Lifted(mass.Since - 1 + blend); stones.Add(new(Matrix4x4.CreateScale(1.5f, .8f, 1) * Matrix4x4.CreateRotationY(-yaw) * Matrix4x4.CreateTranslation(at + ahead * (w + .4f) + up * high), Vector4.One)); foreach (int k in (int[])[-1, 1]) _flesh.Reach(at + side * k * w * .6f + up * high2 * .5f, at + side * k * w * 1.3f + up * high2 * .7f, at + side * k * 1.5f + ahead * (w + .4f) + up * (high + .4f), at + side * k * .72f + ahead * (w + .4f) + up * high, .4f, .16f, live, number + 10 + k); }
            // What it takes for an Old One: a stem, arms that are too thick, and a star with one point too many.
            if (mass.Mood == Mood.Lure) { var foot = O + Likeness(mass); _flesh.Add(foot, 0, .42f, 2.0f, .5f, 0, live, number + 50); for (int k = 0; k < 6; k++) { var (es, ec) = MathF.SinCos(k * MathF.Tau / 6 + .3f); var way = new Vector3(es, 0, ec); var crown = foot + up * 1.95f; _flesh.Reach(crown, crown + way * .2f + up * .1f, crown + way * .4f + up * .12f, crown + way * .55f + up * (.02f + .05f * MathF.Sin(live * 3 + k)), .15f, .08f, live, number + 60 + k); if (k < 5) { var arm = foot + up * 1.1f + way * .25f; _flesh.Reach(arm, arm + way * .5f + up * .3f, arm + way * .8f - up * .2f, arm + way * .9f + up * (.3f + .2f * MathF.Sin(live * 2 + k * 1.7f)), .17f, .06f, live, number + 70 + k); } } }
            // It holds the gate from below.
            if (mass.Mood == Mood.Work && Stage == 2 && _again > 0) { float high = Heaved(blend), t = Math.Clamp((_again - 81 + blend) / 50f, 0, 1); if (t > 0) for (int k = -2; k <= 2; k++) { var root = at + ahead * w * .6f + side * k * .55f + up * (.3f + high * .3f); var grip = new Vector3(O.X - 14.0f, O.Y + high + .05f, O.Z - 72 + k * .95f); _flesh.Reach(root, Vector3.Lerp(root, grip + ahead * .3f - up * .2f, t), Vector3.Lerp(root, grip + ahead * .75f + up * .1f, t), Vector3.Lerp(root, grip + ahead * .22f + up * (.75f + .2f * MathF.Sin(k * 2 + live)), t), .30f, .09f, live * 1.5f, number + 80 + k); } }
            // Where the light cuts it, it is stone again for a moment.
            float grey = mass.Mood is Mood.Reel or Mood.Held ? Math.Clamp(((mass.Mood == Mood.Held ? 260 : mass.Chain >= 3 ? 130 : 55) - mass.Since - blend) / 22, 0, 1) : 0; _flesh.Draw(scene, alive * (1 - grey), $"rebellion-mass{number}");
            sight.Lights.Add(LocalLight.Point(at + new Vector3(0, high2 * .6f, 0) + ahead * (w + 1.2f), new Vector3(.80f, .55f, .22f) * .7f * mass.Eyes.Count(e => e.Open) * alive * (mass.Mood == Mood.Tame ? 0 : 1), 7) with { Specular = .2f });
        }
        foreach (var friend in _friends) { var figure = Figure(friend.Id); figure.Headless = friend.Dead; figure.Move(age, O + friend.At, friend.Yaw, friend.Dead ? "headless" : friend.Held > 10 || friend.Id == "west" && _again > 110 && !_loose ? "recoil" : Stage == 0 ? "pipe" : "examine", O + (friend.Id == "west" ? WheelWest : friend.Id == "east" ? WheelEast : friend.At + new Vector3(-1, 1.5f, -1)), hero.Eye); figure.Draw(scene, sight.Eye, blend, alive, "rebellion-kin"); }
        // Those who live see how it obeys.
        if (Stage == 4) for (int i = 0; i < Math.Max(2, _kin); i++) { var spot = ((Vector3[])[new(-7.4f, 0, -104.2f), new(8.2f, 0, -106.5f), new(-9.6f, 0, -112.5f)])[i]; var mass = _masses[0]; var (ms, mc) = MathF.SinCos(mass.Yaw); float near = Math.Clamp((_raise - .05f) * 1.6f, 0, 1); near *= near * (3 - 2 * near); var beside = mass.At + new Vector3(mc, 0, ms) * (i == 0 ? 4.3f : i == 1 ? -4.4f : 6.4f) + new Vector3(ms, 0, -mc) * (i == 0 ? .8f : .2f); var out_ = beside - Pit; if (MathF.Max(MathF.Abs(out_.X), MathF.Abs(out_.Z)) < 6.4f) beside = MathF.Abs(out_.X) > MathF.Abs(out_.Z) ? beside with { X = Pit.X + MathF.Sign(out_.X) * 6.4f } : beside with { Z = Pit.Z + MathF.Sign(out_.Z) * 6.4f }; spot = Vector3.Lerp(spot, new(Math.Clamp(beside.X, -15.5f, 15.5f), 0, Math.Clamp(beside.Z, -124.5f, -93.5f)), near); var figure = Figure($"witness{i}"); figure.Move(age, O + spot, i * 1.9f, _raise > .3f ? "pipe" : "listen", null, O + _masses[0].At + new Vector3(0, 3, 0)); figure.Draw(scene, sight.Eye, _still >= 1 ? 1 : blend, alive, "rebellion-kin"); }
        for (int i = 0; i < Loose[Stage].Length; i++) if (!_fallen[i]) { stones.Add(new(Set(O + Loose[Stage][i], new(1.7f, 1.1f, 1.7f), .3f), Vector4.One)); sight.Lights.Add(LocalLight.Point(O + Loose[Stage][i] - new Vector3(0, 1.2f, 0), new Vector3(.9f, .7f, .4f) * 7, 7)); }
        foreach (var (at, since) in _rubble) for (int k = 0; k < 7; k++) { float a = k * 2.4f, drop = MathF.Min(1, (time - since) / 14); stones.Add(new(Set(O + at + new Vector3(MathF.Cos(a) * k * .28f, .4f + 5 * (1 - drop * drop), MathF.Sin(a) * k * .28f), new(1.2f - k * .08f), a), Vector4.One)); }
        var leaves = new List<Instance>(); foreach (string door in _shut.Keys) { var (low, high) = Doors[door]; var size = high - low; bool across = size.X < size.Z; leaves.Add(new(Matrix4x4.CreateScale(across ? size.Z : size.X, size.Y, across ? size.X : size.Z) * Matrix4x4.CreateRotationY(across ? MathF.PI / 2 : 0) * Matrix4x4.CreateTranslation(O + (low + high) / 2 + new Vector3(0, door == "west" ? Heaved(blend) : 0, 0)), Vector4.One)); }
        if (leaves.Count > 0) scene.Batches.Add(Living.Thing(Leaf, [.. leaves], alive, "rebellion-gates"));
        if (Stage == 2) scene.Batches.Add(Living.Thing(Turner, [.. (((Vector3 At, float Turned)[])[(WheelWest, float.Lerp(_westBefore, _west, blend)), (WheelEast, float.Lerp(_eastBefore, _east, blend))]).Select(w => new Instance(Matrix4x4.CreateRotationZ(w.Turned * 6) * Matrix4x4.CreateRotationY(w.At.X > 0 ? -MathF.PI / 2 : MathF.PI / 2) * Matrix4x4.CreateTranslation(O + w.At + new Vector3(w.At.X > 0 ? .9f : -.9f, 0, 0)), Vector4.One))], alive, "rebellion-wheels"));
        foreach (var (from, to, at) in Rays) { float gone = (time - at) / 24; if (gone is < 0 or > 1 || Vector3.DistanceSquared(from, to) < .04f) continue; sight.Lights.Add(LocalLight.Point(Vector3.Lerp(from, to, Math.Clamp(gone * 5, .3f, .96f)), new Vector3(1, .66f, .24f) * 40 * (1 - gone), 9)); } Living.Cuts(scene, Rays, time, _ => O.Y);
        var right = Vector3.Normalize(Vector3.Cross(sight.Forward, Vector3.UnitY)); Living.Hold(scene, sight, Rays.Count > 0 ? MathF.Max(0, 1 - (time - Rays[^1].At) / 10) : 0, time, MathF.Max(Voice(blend), Math.Clamp(_still * 8, 0, 1)), Charge, alive);
        // Warm lamps on the walls, so that everything throws a shadow aside as a torch would make it. The nearest one that shines on what the player sees has a shadow.
        var here = hero.Feet - O; int shadows = 0; var front = here + Vector3.Normalize(sight.Forward with { Y = 0 }) * 7; foreach (var (at, out_) in Lamps.OrderBy(l => Vector3.DistanceSquared(l.At, front)))
        {
            if (Vector3.Distance(at, here) > 34) continue; var bowl = at + out_ * .32f; cups.Add(new(Matrix4x4.CreateTranslation(O + bowl), Vector4.One)); glows.Add(new(Set(O + bowl + new Vector3(0, .02f, 0), new(.36f, .16f, .36f)), Vector4.One)); bool near = shadows < (Stage == 4 ? 1 : 2); shadows++; float flicker = .94f + .06f * MathF.Sin(live * 7 + at.Z) * MathF.Sin(live * 11.3f + at.X);
            sight.Lights.Add(LocalLight.Point(O + bowl + new Vector3(0, .35f, 0) + out_ * .25f, new Vector3(1, .70f, .40f) * (near ? 62 : 40) * flicker, 26, near) with { Scatter = .5f });
        }
        // The light that a carver would choose: low, from the left behind the player, so that the raised stone and its shadow stand against the wall.
        if (Stage == 4) { var mass = _masses[0]; var (s, c) = MathF.SinCos(mass.Yaw); var from = mass.At + new Vector3(s, 0, -c) * 8.5f + new Vector3(c, 0, s) * 7.5f + new Vector3(0, 4.4f, 0); from.X = Math.Clamp(from.X, -15.5f, 15.5f); from.Z = Math.Clamp(from.Z, -124.5f, -93.5f); var to = Stone(mass, raised).At - new Vector3(0, .8f, 0); sight.Lights.Add(LocalLight.Spot(O + from, new Vector3(1, .74f, .46f) * 520, 42, Vector3.Normalize(to - from), .20f, .56f, shadows: true) with { Scatter = .35f, Near = .6f }); }
        // In a fight it goes with the player, as the torch does in the hall: from the left, so that what comes is never flat and never dark.
        else { var from = sight.Eye - right * 1.5f + Vector3.UnitY * .9f; if (world.Level.Rigid.CastRay(sight.Eye, from, out var wall)) from = Vector3.Lerp(sight.Eye, wall.Point, .7f); sight.Lights.Add(LocalLight.Spot(from, new Vector3(1, .76f, .50f) * 34, 34, Vector3.Normalize(sight.Forward + right * .10f - Vector3.UnitY * .06f), .30f, .78f, shadows: true) with { Falloff = 1, Scatter = .1f, Near = .5f }); }
        if (Stage >= 3)
        {
            scene.Batches.Add(Living.Thing(Roof, [new(whole, Vector4.One)], alive, "rebellion-roof")); scene.Batches.Add(new(Water, [new(Set(O + Pit - new Vector3(0, 1.4f, 0), new(9.2f, .02f, 9.2f)), Vector4.One)]) { Id = "rebellion-water" });
            // The sea shines up through the well.
            sight.Lights.Add(LocalLight.Point(O + Pit - new Vector3(0, .7f, 0), new Vector3(.16f, .62f, .60f) * 46 * (.25f + .75f * alive), 18)); sight.Lights.Add(LocalLight.Spot(O + Pit + new Vector3(0, 8.3f, 0), new Vector3(.45f, .75f, .72f) * 90 * alive, 16, -Vector3.UnitY, .30f, .62f) with { Scatter = 1.4f });
        }
        void Add(Mesh mesh, List<Instance> parts, string id) { if (parts.Count > 0) scene.Batches.Add(new(mesh, [.. parts]) { Id = id, Passes = RenderPass.Color }); }
        if (stones.Count > 0) scene.Batches.Add(Living.Thing(Brick, [.. stones], alive, "rebellion-stones")); if (cups.Count > 0) scene.Batches.Add(Living.Thing(Cup, [.. cups], alive, "rebellion-cups") with { Passes = RenderPass.Color }); Add(Ember, glows, "rebellion-lamps");
    }
    // A gate, one unit in every direction: a frame, and the star of the city cut into both faces.
    private static readonly (Vertex[], uint[]) Leaf = new Living.Shape().Turned(Matrix4x4.Identity, s => { foreach (int k in (int[])[0, 1]) s.Turned(Matrix4x4.CreateRotationY(k * MathF.PI), t => { t.Plate(Living.Shape.Box(new(-.5f, -.5f), new(.5f, .5f)), default, -.3f, .32f, .02f, Living.Bare); t.Plate(Living.Shape.Box(new(-.46f, -.46f), new(.46f, .46f)), default, .3f, .40f, .04f, Living.Ochre * new Vector4(.6f, .6f, .6f, 1)); t.Plate(Living.Shape.Star(default, .40f, .17f), default, .38f, .5f, .25f, Living.Ochre); }); }).Done();
    // The wheel that lets it down: a ring with five arms that end in grips, on an axle in the wall. It looks along +Z.
    private static readonly (Vertex[], uint[]) Turner = new Living.Shape().Turned(Matrix4x4.Identity, s =>
    {
        s.Rod([.. Enumerable.Range(0, 41).Select(i => new Vector3(MathF.Cos(i * MathF.Tau / 40), MathF.Sin(i * MathF.Tau / 40), 0) * .72f)], [.. Enumerable.Range(0, 41).Select(i => i % 4 == 0 ? .095f : .078f)], 9, Living.Ochre); s.Rod([new(0, 0, -1.1f), new(0, 0, -.12f), new(0, 0, .10f), new(0, 0, .2f)], [.14f, .16f, .24f, .02f], 10, Living.Bare); s.Plate(Living.Shape.Star(default, .34f, .15f), default, .08f, .24f, .3f, Living.Ochre);
        for (int k = 0; k < 5; k++) { var (sin, cos) = MathF.SinCos(k * MathF.Tau / 5); var way = new Vector3(sin, cos, 0); s.Rod([.. Enumerable.Range(0, 15).Select(i => way * (.12f + i * .062f))], [.. Enumerable.Range(0, 15).Select(i => i > 12 ? .085f - (i - 13) * .05f : i > 10 ? .085f : .055f - .012f * MathF.Sin(i * .3f))], 8, Living.Bare); s.Rod([way * .93f, way * .93f + new Vector3(0, 0, .12f), way * .93f + new Vector3(0, 0, .26f), way * .93f + new Vector3(0, 0, .28f)], [.045f, .04f, .055f, .01f], 8, Living.Green); }
    }).Done();
    private static readonly (Vertex[], uint[]) Brick = Living.Blocks([(new(-.5f), new(.5f))]);
    private static readonly Mesh Ember = new(Ball.Vertices, Ball.Indices) { Material = new PbrMaterial(Vector4.One, 0, .4f, new(5.5f, 3.2f, 1.3f)) };
    // The nearest place on the walls of the halls, at the height of the pictures.
    private static Vector3 Nearest(Vector3 eye)
    {
        var (x, north, south) = eye.Z > -18.3f ? (9f, -18f, 0f) : eye.Z > -58 ? (2.6f, -57f, -19f) : eye.Z > -86.3f ? (14f, -86f, -58f) : (17f, -126f, -92f); float high = 2.0f, toX = x - MathF.Abs(eye.X), toZ = MathF.Min(eye.Z - north, south - eye.Z); if (toX < toZ) return new(MathF.Sign(eye.X) * x, high, eye.Z); return new(eye.X, high, eye.Z - north < south - eye.Z ? north : south);
    }
}
