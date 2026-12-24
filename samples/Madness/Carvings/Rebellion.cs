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

    public static void Lay(Level level, Vector3 o)
    {
        void B(float x0, float y0, float z0, float x1, float y1, float z1) => level.Stub(o + new Vector3(x0, y0, z0), o + new Vector3(x1, y1, z1));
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
        level.Zones.Add(new("rebellion", o + new Vector3(-40, -14, -130), o + new Vector3(40, 12, 4), "sea") { Shelter = 1 });
    }

    // ---- Who is there

    private enum Mood { Work, Come, Rear, Lash, Reel, Held, Lure, Tame, Gone }
    private struct Eye { public float Side, High, Size; public int Age, Lasts; public readonly bool Open => Age > 16 && Age < Lasts; }
    private sealed class Mass(Vector3 at, float size, float yaw)
    {
        public Vector3 At = at, Before = at, Push, Lash; public float Size = size, Yaw = yaw, Tall = size * 1.5f; public Mood Mood = Mood.Come; public int Since, Wait = 80, Chain, Last = -999, Called, Seed; public readonly List<Eye> Eyes = [];
        public Vector3 Of(in Eye eye) { var (s, c) = SinCos(Yaw + eye.Side); return At + new Vector3(s * Size * .9f, eye.High * Tall, -c * Size * .9f); }
        public void Be(Mood mood) => (Mood, Since) = (mood, 0);
    }
    private sealed class Friend(string id, Vector3 at, float yaw) { public string Id = id; public Vector3 At = at; public float Yaw = yaw; public bool Dead; public int Held; }

    private readonly List<Mass> _masses = []; private readonly List<Friend> _friends = []; private readonly Dictionary<string, int> _shut = []; private readonly bool[] _fallen = new bool[4]; private readonly List<(Vector3 At, int Since)> _rubble = [];
    private bool _split, _turned, _out; private int _done, _tame; private float _west, _east; private int _kin = 3;
    protected override int Stages => 5;
    /// <summary>How many of the player's own kind live through it.</summary>
    public int Spared => _kin;

    private void Close(World world, string door) { if (_shut.ContainsKey(door)) return; var (low, high) = Doors[door]; _shut[door] = world.Level.Box(O + low, O + high); world.Say("gate", O + (low + high) / 2, Vector3.UnitY, 1, door); }
    private void Lift(World world, string door) { if (_shut.Remove(door, out int body)) { world.Level.Rigid.Remove(body); var (low, high) = Doors[door]; world.Say("gate", O + (low + high) / 2, Vector3.UnitY, .6f, door); } }

    protected override void Set(World world, int stage)
    {
        _masses.Clear(); _friends.Clear(); _rubble.Clear(); Array.Clear(_fallen); (_split, _turned, _out, _done, _tame, _west, _east) = (false, false, false, 0, 0, 0, 0); foreach (string door in Doors.Keys) if (_shut.Remove(door, out int body)) world.Level.Rigid.Remove(body);
        switch (stage)
        {
            // Your servant is lifting stones for an overseer. Then it stops.
            case 0: Close(world, "north"); if (Falls == 0) Stand(world, new(6, 0, -2.4f), -.5); else Stand(world, new(6, 0, -9), -Math.PI / 2); _masses.Add(new(new(-2, 0, -11), 2.1f, 2.4f) { Mood = Falls == 0 ? Mood.Work : Mood.Come }); _friends.Add(new("overseer", new(.9f, 0, -8), -.9f) { Dead = Falls > 0 }); world.Aim("Drive it back into its den"); break;
            // One fills the whole passage. Nobody can get past, and behind you the gate is down.
            case 1: Close(world, "back"); Stand(world, new(0, 0, -21.4f), 0); _masses.Add(new(new(0, 0, -40), 2.4f, MathF.PI)); world.Aim("Force it back through the passage"); break;
            // Two of them, two gates, two friends at the wheels.
            case 2: Close(world, "end"); Close(world, "last"); Stand(world, new(0, 0, -60.5f), 0); _masses.Add(new(new(-6, 0, -76), 2.2f, MathF.PI)); _masses.Add(new(new(24, 0, -72), 2.2f, -MathF.PI / 2) { Mood = Mood.Work }); _friends.Add(new("west", WheelWest with { Y = 0, X = -12 }, -1.57f)); _friends.Add(new("east", WheelEast with { Y = 0, X = 12 }, 1.57f)); world.Aim("Drive them behind the gates, before they reach your friends"); break;
            // The great one, and the well. When it falls in the first time, it divides.
            case 3: Close(world, "shut"); Stand(world, new(0, 0, -94.4f), 0); _masses.Add(new(new(0, 0, -119), 3.2f, MathF.PI)); world.Aim("Drive it into the well"); break;
            case 4: Close(world, "shut"); Stand(world, new(0, 0, -100), 0); _masses.Add(new(new(0, 0, -119), 2.6f, MathF.PI) { Mood = Mood.Tame }); world.Aim("Speak to it"); break;
        }
    }

    // ---- The rules

    protected override void Play(World world)
    {
        var hero = world.Hero.Feet - O; Voices(world, hero);
        foreach (var friend in _friends) Help(world, friend);
        for (int i = _masses.Count - 1; i >= 0; i--) { Live(world, _masses[i], hero); if (_masses[i].Mood == Mood.Gone) _masses.RemoveAt(i); }
        switch (Stage)
        {
            case 0: if (_masses.Count == 0) { if (_done++ == 0) { Close(world, "den"); Lift(world, "north"); world.Aim("Go on to the north gate", O + new Vector3(0, 0, -20)); } if (hero.Z < -19.8f) Next(world); } break;
            case 1: if (_masses.Count == 0) { _done++; if (_done == 1) world.Aim("Go on into the hall", O + new Vector3(0, 0, -60)); if (hero.Z < -59.2f) Next(world); } break;
            case 2:
                Turned(world); if (_shut.ContainsKey("west") && _shut.ContainsKey("east")) { if (_done++ == 0) { Lift(world, "last"); _kin = 1 + _friends.Count(f => !f.Dead); world.Aim("Go on to the well", O + new Vector3(0, 0, -94)); } if (hero.Z < -93.4f) Next(world); } break;
            case 3: if (_masses.Count == 0 && ++_done > 150) Next(world); break;
            case 4: Tame(world, hero); break;
        }
    }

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
        mass.Since++; mass.Before = mass.At; if (mass.Called > 0) mass.Called--; if (mass.Wait > 0) mass.Wait--; var way = hero - mass.At; way.Y = 0; float far = Length(way);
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
                if (mass.Eyes.Count(e => e.Age < e.Lasts) < (Stage == 3 && !_split ? 2 : 1) && mass.Since % 34 == 0) Open(world, mass, (Chance(mass) - .5f) * 1.7f, .3f + Chance(mass) * .5f, .30f, 105);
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

    // The first minute: it holds a stone for the overseer, puts it down, looks, and then there is no head.
    private void Turn(World world, Mass mass, Vector3 hero)
    {
        var friend = _friends[0]; if (mass.Since == 90) { Open(world, mass, 0, .6f, .5f, 90); world.Say("burst-open", O + mass.At, default, 1, "shoggoth"); } if (mass.Since == 170) { friend.Dead = true; world.Say("headless", O + friend.At + new Vector3(0, 2, 0), Vector3.UnitY, 1, friend.Id); } if (mass.Since > 170) Face(mass, hero - mass.At, .06f); if (mass.Since > 240) { mass.Be(Mood.Come); mass.Wait = 90; }
    }

    private void Banish(World world, Mass mass, Vector3 hero)
    {
        switch (Stage)
        {
            case 0: if (mass.At.X < -12.4f) Away(world, mass); break;
            case 1: if (mass.At.Z < -60.5f) Away(world, mass); break;
            case 2:
                if (mass.At.X < -16.6f && !_shut.ContainsKey("west")) { if (Wheel(world, "west", WheelWest, ref _west, hero)) Away(world, mass); }
                else if (mass.At.X < 13.6f) _out |= _turned; else if (mass.At.X > 16.6f && _out && !_shut.ContainsKey("east") && Wheel(world, "east", WheelEast, ref _east, hero)) Away(world, mass); break;
            case 3:
                if (MathF.Abs(mass.At.X - Pit.X) > Rim - .6f || MathF.Abs(mass.At.Z - Pit.Z) > Rim - .6f) break; world.Say("drown", O + Pit, -Vector3.UnitY, mass.Size / 3, "shoggoth"); mass.Be(Mood.Gone); if (_split) break;
                // It learns, even now: two climb out where one fell in.
                _split = true; foreach (int side in (int[])[-1, 1]) _masses.Add(new(new(side * 11, 0, -109 - side * 6), 2.1f, 0) { Wait = 150, Seed = side * 7 + 20 }); world.Say("divide", O + Pit, Vector3.UnitY, 1, "shoggoth"); world.Aim("There are two of them now. Drive both into the well"); break;
        }
    }
    private void Away(World world, Mass mass) { world.Say("banish", O + mass.At, default, 1, "shoggoth"); mass.Be(Mood.Gone); }

    private void Tame(World world, Vector3 hero)
    {
        var mass = _masses[0]; var way = hero - mass.At; way.Y = 0; float far = Length(way); Face(mass, way, .05f); if (Calls) _tame++; else if (_tame > 0 && far > 5) _tame--;
        if (Calls && far > mass.Size + 1.6f) Shift(mass, Scale(Round(mass, way), 2.3f * World.Dt / far)); if (Calls && Clock % 16 == 0 && mass.Eyes.Count < 9) Open(world, mass, (Chance(mass) - .5f) * 1.8f, .2f + Chance(mass) * .7f, .22f + Chance(mass) * .2f, 600);
        if (far < mass.Size + 1.8f && Calls && ++_done == 150) world.Say("obey", O + mass.At, default, 1, "shoggoth"); if (_done > 260) Next(world);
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
    private void Open(World world, Mass mass, float side, float high, float size, int lasts) { mass.Eyes.Add(new() { Side = side, High = high, Size = size, Lasts = lasts }); world.Say("eye", O + mass.Of(mass.Eyes[^1]), default, size, "shoggoth"); }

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
        var back = way with { Y = 0 }; back = Scale(back, 1 / MathF.Max(.05f, Length(back))); if (body.Mood == Mood.Tame) { _tame = 0; body.Eyes.Clear(); Shift(body, Scale(back, 2)); world.Say("whimper", at, back, 1, "shoggoth"); return at; }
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
        if (Stage == 4) return [("aim", "Speak to it")]; if (Stage == 2 && _friends.Any(f => f.Held > 10 && !f.Dead)) return [("aim", "Call it to you")]; return [];
    }

    // ---- The one who plays by itself

    protected override PlayerCommand Think(World world)
    {
        var hero = world.Hero.Feet - O; var eye = world.Hero.Eye; if (Stage == 4) return Steer(world, O + _masses[0].At + new Vector3(0, 2, 0), default) with { Held = PlayerButtons.Aim };
        Mass? mass = null; float near = 99; foreach (var m in _masses) if (m.Mood != Mood.Work) { float d = Length(m.At - hero); if (d < near) (mass, near) = (m, d); }
        if (mass == null) { var way = Stage switch { 0 => new Vector3(0, 0, hero.Z > -16 && MathF.Abs(hero.X) > 1 ? -15.5f : -21), 1 => new(0, 0, -61), 2 => hero.Z > -84 && MathF.Abs(hero.X) > 1 ? new(0, 0, -84) : new(0, 0, -95), _ => hero } - hero; return Steer(world, eye + (Length(way) > .3f ? way : world.Hero.Forward), way); }
        var exit = Stage switch { 0 => new Vector3(-14, 0, -9), 1 => new(0, 0, -62), 2 => _shut.ContainsKey("west") || _turned ? new(18, 0, -72) : new(-18, 0, -72), _ => Pit }; bool inside = Stage == 0 && mass.At.X < -7 || Stage == 2 && MathF.Abs(mass.At.X) > 12;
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

    // ---- The picture, plain

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        var flesh = new List<Instance>(); var eyes = new List<Instance>(); var red = new List<Instance>(); var kin = new List<Instance>(); var stones = new List<Instance>(); var beams = new List<Instance>(); float time = Clock - 1 + sight.Blend;
        foreach (var mass in _masses)
        {
            var at = O + Vector3.Lerp(mass.Before, mass.At, sight.Blend); var skin = new Vector4(.045f, .06f, .05f, 1);
            for (int i = 0; i < 46; i++) { float a = i * 2.399963f, up = (i + .5f) / 46, wide = MathF.Sqrt(1 - up * up * .85f), beat = .5f + .5f * MathF.Sin(time * .05f + i * 1.9f), size = mass.Size * (.55f + .28f * beat); flesh.Add(new(Set(at + new Vector3(MathF.Cos(a + time * .004f) * wide * mass.Size * .72f, up * mass.Tall * .86f, MathF.Sin(a + time * .004f) * wide * mass.Size * .72f), new(size)), skin)); }
            foreach (var eye in mass.Eyes) { float open = Math.Clamp(eye.Age / 16f, 0, 1) * Math.Clamp((eye.Lasts + 10 - eye.Age) / 10f, 0, 1); eyes.Add(new(Set(at + (mass.Of(eye) - mass.At), new(eye.Size * 2 * open)), new(.55f, 1, .35f, 1))); }
            if (mass.Mood == Mood.Lure) Kin(kin, red, O + Likeness(mass), 1.57f, time, points: 6); sight.Lights.Add(LocalLight.Point(at + new Vector3(0, mass.Tall + .6f, 0), new Vector3(.25f, .6f, .3f) * 14, 11));
        }
        foreach (var friend in _friends) Kin(kin, red, O + friend.At, friend.Yaw, time, !friend.Dead, lies: friend.Dead);
        for (int i = 0; i < Loose[Stage].Length; i++) if (!_fallen[i]) { stones.Add(new(Set(O + Loose[Stage][i], new(1.7f, 1.1f, 1.7f), .3f), new(.42f, .40f, .34f, 1))); sight.Lights.Add(LocalLight.Point(O + Loose[Stage][i] - new Vector3(0, 1.2f, 0), new Vector3(.9f, .7f, .4f) * 7, 7)); }
        foreach (var (at, since) in _rubble) for (int k = 0; k < 7; k++) { float a = k * 2.4f, drop = MathF.Min(1, (time - since) / 14); stones.Add(new(Set(O + at + new Vector3(MathF.Cos(a) * k * .28f, .4f + 5 * (1 - drop * drop), MathF.Sin(a) * k * .28f), new(1.2f - k * .08f), a), new(.36f, .35f, .32f, 1))); }
        foreach (string door in _shut.Keys) { var (low, high) = Doors[door]; stones.Add(new(Set(O + (low + high) / 2, high - low), new(.20f, .23f, .22f, 1))); }
        if (Stage == 2) foreach (var (wheel, turned) in ((Vector3, float)[])[(WheelWest, _west), (WheelEast, _east)]) for (int k = 0; k < 5; k++) { var (s, c) = SinCos(turned * 6 + k * Math.Tau / 5); stones.Add(new(Rod(O + wheel + new Vector3(wheel.X > 0 ? .9f : -.9f, 0, 0), O + wheel + new Vector3(wheel.X > 0 ? .9f : -.9f, s * .9f, c * .9f), .16f), new(.5f, .46f, .36f, 1))); }
        foreach (var (from, to, at) in Rays) { float age = (time - at) / 24; if (age is < 0 or > 1 || Vector3.DistanceSquared(from, to) < .04f) continue; beams.Add(new(Rod(from, to, .07f * (1 - age)), Vector4.One)); sight.Lights.Add(LocalLight.Point(to, new Vector3(.5f, .9f, 1) * 40 * (1 - age), 9)); }
        // The weapon: five points that light up one after another.
        var hero = world.Hero; var right = Vector3.Normalize(Vector3.Cross(sight.Forward, Vector3.UnitY)); var top = Vector3.Cross(right, sight.Forward); float kick = Rays.Count > 0 ? MathF.Max(0, 1 - (time - Rays[^1].At) / 10) : 0; var hand = sight.Eye + sight.Forward * (.95f - kick * .15f) + right * .34f - top * .36f; stones.Add(new(Rod(sight.Eye + right * .55f - top * .75f, hand, .07f), new(.30f, .36f, .33f, 1)));
        for (int i = 0; i < 5; i++) { var (s, c) = SinCos(i * Math.Tau / 5 + time * .01); var tip = hand + right * (s * .11f) + top * (c * .11f); stones.Add(new(Rod(hand, tip, .025f), new(.3f, .36f, .33f, 1))); if (Charge > i + .99f) beams.Add(new(Set(tip, new(.035f)), Vector4.One)); }
        // Light from things that live on the walls.
        foreach (var lamp in (Vector3[])[new(6, 6, -3), new(-6, 6, -15), new(0, 4.5f, -26), new(0, 4.5f, -52), new(-10, 6.6f, -62), new(10, 6.6f, -82), new(11, 6.6f, -61), new(-11, 6.6f, -83), new(-13, 7, -96), new(13, 7, -122), new(13, 7, -97), new(-13, 7, -121)]) if ((lamp.Z - (hero.Feet - O).Z) is > -45 and < 25) { eyes.Add(new(Set(O + lamp, new(.3f)), new(.4f, .8f, .9f, 1))); sight.Lights.Add(LocalLight.Point(O + lamp, new Vector3(.35f, .72f, .8f) * 34, 20)); }
        void Add(Mesh mesh, List<Instance> parts, string id) { if (parts.Count > 0) scene.Batches.Add(new(mesh, [.. parts]) { Id = id }); }
        Add(Ball, flesh, "rebellion-flesh"); Add(Glow, eyes, "rebellion-eyes"); Add(Ball, red, "rebellion-red"); Add(Block, kin, "rebellion-kin"); Add(Block, stones, "rebellion-stones"); Add(Beam, beams, "rebellion-beams");
    }
}
