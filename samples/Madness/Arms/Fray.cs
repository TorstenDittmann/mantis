using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>Something that flies or lies there until it does its work: a flare, dynamite, a bottle, a block of ice.</summary>
internal sealed class Missile(string kind, Vector3 at, Vector3 speed, string by, int fuse)
{
    public string Kind { get; } = kind;
    public string By { get; } = by;
    public Vector3 At { get; set; } = at;
    public Vector3 Before { get; set; } = at;
    public Vector3 Speed { get; set; } = speed;
    /// <summary>Ticks that are left. A flare burns for that long after it has landed.</summary>
    public int Left { get; set; } = fuse;
    public int Age { get; set; }
    public bool Lies { get; set; }
    /// <summary>How it is turned, and how far it has toppled on its side, now and a tick ago. Only for the picture, see <see cref="Charge.Tumble"/>.</summary>
    public Quaternion Turned { get; set; } = Quaternion.Identity; public Quaternion WasTurned { get; set; } = Quaternion.Identity; public float Flat { get; set; } public float WasFlat { get; set; }
    /// <summary>The body it sticks in, and where, seen from its feet.</summary>
    public Being? In { get; set; }
    public Vector3 Off { get; set; }
}

/// <summary>A place that burns.</summary>
internal sealed class Flame(int id, Vector3 at, float wide, int until, int since)
{
    public int Id { get; } = id;
    public Vector3 At { get; } = at;
    /// <summary>Radius in metres.</summary>
    public float Wide { get; } = wide;
    public int Since { get; } = since;
    public int Until { get; set; } = until;
}

/// <summary>Something that can catch fire: a tent, a sledge, a can of petrol.</summary>
/// <param name="Seconds">How long it burns.</param>
/// <param name="Burns">What happens once it has caught fire.</param>
internal sealed record Tinder(string Id, Vector3 At, float Wide, float Seconds, Action<World>? Burns = null) { public bool Lit { get; set; } public int Heat { get; set; } }

/// <summary>A place to jump down from, such as the edge of a roof, and where that ends.</summary>
internal readonly record struct Perch(Vector3 At, Vector3 Below);

/// <summary>A wall of canvas between two points on the ground. Foes cut it open, and then <paramref name="Opens"/> removes the wall from the level.</summary>
internal sealed record Hanging(string Id, Vector3 A, Vector3 B, float High, Action<World>? Opens = null)
{
    public bool Torn { get; set; }
    /// <summary>Where it was cut.</summary>
    public Vector3 Cut { get; set; }
    /// <summary>The point of the sheet that is closest to another one, away from its edges.</summary>
    public Vector3 Closest(Vector3 to) { var way = B - A; float n = MathF.Max(1e-4f, way.X * way.X + way.Z * way.Z), t = ((to.X - A.X) * way.X + (to.Z - A.Z) * way.Z) / n; return A + Scale(way, Math.Clamp(t, .2f, .8f)); }
    /// <summary>How far along a way over the ground it stands in between, or null.</summary>
    public float? Cross(Vector3 from, Vector3 to)
    {
        float ax = B.X - A.X, az = B.Z - A.Z, bx = to.X - from.X, bz = to.Z - from.Z, d = bx * az - bz * ax; if (MathF.Abs(d) < 1e-6f) return null; float x = A.X - from.X, z = A.Z - from.Z, t = (x * az - z * ax) / d, u = (x * bz - z * bx) / d; return t is >= 0 and <= 1 && u is >= -.02f and <= 1.02f ? t : null;
    }
}

/// <summary>
/// Everything of a fight that belongs to no single body: who may attack now, what flies, what burns, and how far one can see.
/// </summary>
internal sealed class Fray
{
    public SeededRandom Dice { get; private set; } = new(1);
    /// <summary>Another run of the same fight, for measuring.</summary>
    public int Seed { get; set; }
    public List<Missile> Missiles { get; } = [];
    public List<Flame> Flames { get; } = [];
    public List<Tinder> Tinders { get; } = [];
    public List<Perch> Perches { get; } = [];
    public List<Hanging> Sheets { get; } = [];
    /// <summary>Who holds the player, or null, and how much of the grip is left.</summary>
    public Fighter? Held { get; private set; }
    public float Grip { get; private set; }
    /// <summary>The last things that happened, with their ticks, for whoever draws traces and smoke.</summary>
    public List<(int Tick, Cue Cue)> Log { get; } = [];
    /// <summary>The signal star that hangs in the sky, or null, how bright it is from 0 to 1, and how many there were in this fight.</summary>
    public Missile? Star { get; private set; }
    /// <summary>How many explosions there were. Before the first one nobody down here knows what a hissing stick is.</summary>
    public int Blasts { get; private set; }
    /// <summary>Until when none of them picks up another stick.</summary>
    public long Returned { get; set; }
    public float Lit { get; private set; }
    public int Stars { get; private set; }
    /// <summary>Seconds that a star burns.</summary>
    public const float StarSeconds = 8;
    /// <summary>Lit tents and lamps that a chapter names. Whoever fights a duel walks past them, so that one sees its shape against the light.</summary>
    public List<Vector3> Glows { get; } = [];
    /// <summary>The night ends the same way whether the player lives or not: being struck down is no defeat, and the chapter goes on.</summary>
    public bool Doomed { get; set; }
    /// <summary>The lamps of a siege. Each throws a circle of light on the snow around its tent.</summary>
    public List<Beacon> Beacons { get; } = [];
    /// <summary>Ticks since the last foe fell or fled. It is too quiet then.</summary>
    public int Quiet { get; private set; }

    // ---- Turns
    private readonly List<Fighter> _turn = []; private int _next, _id; private World _world = null!;

    public void Reset(World world)
    {
        _world = world; Dice = new(world.Chapter.Number * 977 + Seed, 3); Missiles.Clear(); Flames.Clear(); Tinders.Clear(); Perches.Clear(); Sheets.Clear(); Glows.Clear(); _turn.Clear(); Log.Clear(); Returned = 0; (Star, Lit, Stars, Blasts) = (null, 0, 0, 0); Doomed = false; Beacons.Clear(); (Held, Grip, _next, _id, Quiet) = (null, 0, 0, 0, 0);
    }

    /// <summary>0 for the story, 1 for a fight, 2 for despair. The player chooses in the notebook, and a chapter can set "gentle" or "cruel" among the facts.</summary>
    public int Step => _world.Facts.Contains("gentle") ? 0 : _world.Facts.Contains("cruel") ? 2 : Math.Clamp(_world.Settings.Hard, 0, 2);
    public float Harm => Step switch { 0 => .55f, 1 => 1, _ => 1.45f };
    /// <summary>How long foes take to strike, compared with a normal fight.</summary>
    public float Patience => Step switch { 0 => 1.3f, 1 => 1, _ => .85f };

    /// <summary>A foe asks whether it may attack. Few get a turn at once, and there is a breath between two of them.</summary>
    public bool Ask(Fighter who)
    {
        if (_turn.Contains(who)) return true; _turn.RemoveAll(f => f.Me.Dead || !f.Me.Foe); // Friends draw more of them in, and those never come from the same side as the first.
        int friends = 0; foreach (var being in _world.Beings) if (being.Ally != null && !being.Dead) friends++; int most = (Step == 2 || who.Style.Small ? 2 : 1) + (friends + 1) / 3; if (_turn.Count > 0 && !who.Style.Small) { var a = _turn[0].Me.Feet - _world.Hero.Feet; var b = who.Me.Feet - _world.Hero.Feet; a.Y = b.Y = 0; if (Dot(a, b) > .5f * Length(a) * Length(b)) return false; }
       
         if (_turn.Count >= most || _turn.Count == 0 && _world.Tick < _next || Held != null) return false; _turn.Add(who); return true;
    }
    public void Done(Fighter who, float pause) { if (_turn.Remove(who)) _next = Math.Max(_next, _world.Tick + (int)(pause * 60 * Patience)); }
    public bool Turn(Fighter who) => _turn.Contains(who);
    /// <summary>Nobody begins an attack for a while, for example because the player was just hit.</summary>
    public void Breathe(float seconds) => _next = Math.Max(_next, _world.Tick + (int)(seconds * 60));

    // ---- What one can see and who is there

    /// <summary>How far a man can see through the snow and the mist.</summary>
    public float View { get { var air = _world.Air; float thick = Math.Clamp(MathF.Max(air.Snow, air.Mist * 1.4f) * .75f + air.Drift * .3f, 0, 1); return (60 + (8.5f - 60) * MathF.Sqrt(thick)) * (1 - .6f * Gale.Within(_world, _world.Tick / 60.0, _world.Hero.Feet)); } }
    public bool Close(float reach) { foreach (var being in _world.Beings) if (being.Foe && !being.Dead && !being.Fight.Hides && _world.Hero.Flat(being.Feet) < reach) return true; return false; }
    /// <summary>Whether the player looks toward a point.</summary>
    public bool Faces(Vector3 at, float cosine = .55f) { var way = at - _world.Hero.Eye; way.Y = 0; float far = Length(way); return far < .1f || Dot(way, Direction(_world.Hero.Yaw, 0)) > cosine * far; }
    /// <summary>Whether a point is close to the line along which the player aims.</summary>
    public bool Aimed(Vector3 at, float cosine) { var way = at - _world.Hero.Eye; return _world.Arms.Aiming && Dot(way, _world.Hero.Forward) > cosine * Length(way); }

    // ---- Canvas and roofs

    /// <summary>The first whole sheet between two places, and where the way meets it.</summary>
    public (Hanging Hanging, Vector3 At)? Between(Vector3 from, Vector3 to) { (Hanging, Vector3)? best = null; float near = 2; foreach (var sheet in Sheets) if (!sheet.Torn && sheet.Cross(from, to) is { } t && t < near) (near, best) = (t, (sheet, from + Scale(to - from, t))); return best; }
    public void Rip(World world, Hanging sheet, Vector3 at, Vector3 way, string by) { if (sheet.Torn) return; (sheet.Torn, sheet.Cut) = (true, at); world.Say("tear", at, way, 1, by, sheet.Id); sheet.Opens?.Invoke(world); }
    /// <summary>Whether another foe is on this roof or on its way there.</summary>
    public bool Taken(Fighter who, in Perch perch) { foreach (var being in _world.Beings) if (being.Foe && !being.Dead && being.Fight != who && being.Fight.Uses(perch)) return true; return false; }

    // ---- Holding

    public void Grab(Fighter who) { (Held, Grip) = (who, 1); _world.Say("grab", _world.Hero.Eye, who: who.Me.Id); }
    public void Loosen(float much) { if (Held == null) return; Grip -= much; if (Grip <= 0) Free(); }
    public void Free() { if (Held is not { } who) return; Held = null; who.Lost(); _world.Say("free", _world.Hero.Eye, who: "hero"); }

    // ---- What flies

    public void Send(string kind, Vector3 at, Vector3 speed, string by, int fuse) => Missiles.Add(new(kind, at, speed, by, kind == "flare" ? 60 * 25 : kind == "dynamite" ? fuse : 600));

    /// <summary>A flare that is shot up into the open: it climbs, bursts into a red star and sinks slowly with the wind. Under a roof it is a flare like any other.</summary>
    public void Shoot(Vector3 at, Vector3 way, string by)
    {
        bool up = way.Y > .42f && _world.Air.Deep < .5f && !_world.Level.Rigid.CastRay(at, at + Scale(way, 16), out _, Still);
        if (up) Missiles.Add(new("star", at, Scale(way, 34), by, (int)(StarSeconds * 60))); else Send("flare", at, Scale(way, 46), by, 0);
    }
    private void Hang(World world)
    {
        Star = null; Lit = 0;
        for (int i = Missiles.Count - 1; i >= 0; i--)
        {
            var it = Missiles[i]; if (it.Kind != "star") continue; it.Before = it.At; it.Age++;
            if (!it.Lies)
            {
                // It climbs for a good second. Where it can go no higher it opens.
                it.Speed -= new Vector3(0, 23 * World.Dt, 0); it.At += Scale(it.Speed, World.Dt); if (it.Speed.Y > 1.5f) continue;
                it.Lies = true; it.Age = 0; Stars++; Breathe(Math.Max(1.2f, 6 - 2 * Stars)); world.Say("star", it.At, Vector3.UnitY, 1, it.By, "flare"); foreach (var being in world.Beings) if (being.Foe && !being.Dead) being.Fight.Stare(world, Stars);
            }
            var wind = world.Air.Wind; it.Speed = new(wind.X * .13f, -2.3f, wind.Y * .13f); it.At += Scale(it.Speed, World.Dt);
            if (--it.Left <= 0 || it.At.Y < world.Level.Floor(it.At, 1, 40).Y + .4f) { Missiles.RemoveAt(i); world.Say("fizzle", it.At); continue; }
            float bright = MathF.Min(1, it.Age / 12f) * MathF.Min(1, it.Left / 80f); if (bright >= Lit) (Star, Lit) = (it, bright);
        }
    }

    /// <summary>What it does at the end: an explosion, a pool of fire, splinters.</summary>
    public void Burst(World world, string kind, Vector3 at, string by)
    {
        if (kind == "dynamite") { Blasts++; world.Blast(at, 7, 5.5f, by); }
        else if (kind is "bottle" or "lamp") { world.Say("shatter", at, Vector3.UnitY, 1, by, "glass"); Burn(at, 1.9f, 13); foreach (var being in world.Beings) if (!being.Dead && Length(being.Feet - at) < 2.4f + being.Girth) being.Ignite(world, 5, by); }
    }

    private static readonly RigidFilter Still = new() { Dynamic = false };
    private void Fly(World world)
    {
        for (int i = Missiles.Count - 1; i >= 0; i--)
        {
            var it = Missiles[i]; if (it.Kind == "star") continue; it.Before = it.At; it.Age++; if (it.Kind == "dynamite") Charge.Tumble(it); if (it.Kind != "flare" || it.Lies || it.In != null || it.Age > 200) it.Left--;
            if (it.In != null) { it.At = it.In.Feet + it.Off; if (it.In.Dead && it.In.Since > 60 || it.Left < 60 * 7) it.In = null; }
            if (it.Left <= 0) { Missiles.RemoveAt(i); if (it.Kind != "flare") Burst(world, it.Kind, it.At, it.By); else world.Say("fizzle", it.At); continue; }
            if (it.Kind == "dynamite" && it.Age % 12 == 0) world.Say("fizz", it.At, Vector3.UnitY, 1 - it.Left / (float)Arms.Fuse, it.By, it.Kind);
            if (it.Lies || it.In != null) { if (it.Kind == "flare" && it.Left % 20 == 0) Kindle(world, it.At, 1); continue; }
            it.Speed += new Vector3(0, -9.81f * (it.Kind == "flare" ? .35f : 1) * World.Dt, 0); var way = Scale(it.Speed, World.Dt); float far = Length(way); if (far < 1e-5f) { it.Lies = true; continue; }
            var along = Scale(way, 1 / far); bool wall = world.Level.Rigid.CastRay(it.At, it.At + way, out var hit, Still); if (wall) far *= hit.Fraction;
            Being? met = null; string part = "body"; if (it.Kind != "dynamite") foreach (var being in world.Beings) if (!being.Dead && being.Id != it.By && (it.By != "hero" || being.Foe) && being.Meets(it.At, along, far, .12f, out float at, out string where)) (far, met, part) = (at, being, where);
            // A block that a foe has thrown can hit the player.
            if (it.By != "hero" && it.Kind is "block" && !world.Arms.Slips && Near(world.Hero.Eye - new Vector3(0, .5f, 0), it.At, it.At + way) < .62f) { Missiles.RemoveAt(i); world.Say("shatter", it.At, along, 1, it.By, "ice"); world.Wound(.2f * Harm, it.At - along, 5); continue; }
            it.At += Scale(along, far);
            if (met != null)
            {
                if (it.Kind == "flare") { met.Hurt(world, new(it.At, along, Weapon.Flare.Harm, "fire", it.By) { At = it.At, Part = part, Weight = .6f }); met.Ignite(world, 5, it.By); (it.In, it.Off, it.Left) = (met, it.At - met.Feet, 60 * 9); if (it.By == "hero") world.Arms.Tally = world.Arms.Tally with { Hits = world.Arms.Tally.Hits + 1 }; }
                else { Missiles.RemoveAt(i); if (it.Kind is "bottle" or "lamp") Burst(world, it.Kind, it.At, it.By); else { met.Hurt(world, new(it.At, along, .6f, "block", it.By) { At = it.At, Part = part, Weight = .8f }); world.Say("shatter", it.At, along, 1, it.By, "ice"); } }
            }
            else if (wall)
            {
                string stuff = world.Level.Of(hit.Body, it.At).ToString().ToLowerInvariant();
                if (it.Kind is "bottle" or "lamp") { Missiles.RemoveAt(i); Burst(world, it.Kind, it.At + Scale(hit.Normal, .1f), it.By); continue; }
                if (it.Kind == "block") { Missiles.RemoveAt(i); world.Say("shatter", it.At, hit.Normal, 1, it.By, "ice"); continue; }
                // It bounces and comes to rest.
                it.At += Scale(hit.Normal, .03f); float into = Dot(it.Speed, hit.Normal); bool soft = stuff is "snow" or "packed" or "cloth"; it.Speed = Scale(it.Speed - Scale(hit.Normal, into * (soft ? 1.15f : 1.4f)), soft ? .35f : .62f); if (-into > .8f) world.Say("bounce", it.At, hit.Normal, MathF.Min(1, -into / 9), it.Kind, stuff);
                if (Length(it.Speed) < .7f && hit.Normal.Y > .5f) { it.Lies = true; if (it.Kind == "flare") world.Say("land-flare", it.At); }
            }
        }
    }
    /// <summary>How close a point comes to a stretch.</summary>
    public static float Near(Vector3 at, Vector3 a, Vector3 b) { var way = b - a; float t = Dot(way, way) is var n && n < 1e-9f ? 0 : Math.Clamp(Dot(at - a, way) / n, 0, 1); return Length(a + Scale(way, t) - at); }

    // ---- What burns

    public void Burn(Vector3 at, float wide, float seconds) { if (Flames.Count > 40) Flames.RemoveAt(0); Flames.Add(new(_id++, _world.Level.Floor(at, .5f, 4), wide, _world.Tick + (int)(seconds * 60), _world.Tick)); _world.Say("ignite", at, Vector3.UnitY, wide); }
    /// <summary>Heat at a place. What can burn there catches fire after a while.</summary>
    public void Kindle(World world, Vector3 at, float reach)
    {
        foreach (var it in Tinders.ToArray())
        {
            if (it.Lit) continue; var way = it.At - at; way.Y *= .5f; if (Length(way) > it.Wide + reach) continue; if (++it.Heat < 3) continue;
            it.Lit = true; Burn(it.At, it.Wide, it.Seconds); it.Burns?.Invoke(world);
        }
    }
    /// <summary>The closest fire or burning flare, seen from a place, or null.</summary>
    public (Vector3 At, float Wide)? Fire(Vector3 from, float reach)
    {
        (Vector3, float)? best = null; void Try(Vector3 at, float wide) { var way = at - from; way.Y = 0; float far = Length(way) - wide; if (far < reach) (reach, best) = (far, (at, wide)); }
        foreach (var flame in Flames) Try(flame.At, flame.Wide); foreach (var it in Missiles) if (it.Kind == "flare" && it.Lies) Try(it.At, .6f); return best;
    }
    private void Blaze(World world)
    {
        for (int i = Flames.Count - 1; i >= 0; i--)
        {
            var flame = Flames[i]; if (world.Tick >= flame.Until) { Flames.RemoveAt(i); continue; } if (world.Tick % 20 != flame.Id % 20) continue; Kindle(world, flame.At, flame.Wide + .5f);
            foreach (var being in world.Beings) if (!being.Dead && Length(being.Feet - flame.At) < flame.Wide + being.Girth * .6f) being.Ignite(world, 3, "fire");
            float near = world.Hero.Flat(flame.At); if (MathF.Abs(world.Hero.Feet.Y - flame.At.Y) < 2) { if (near < flame.Wide * .85f) world.Wound(.05f, flame.At, 2); else if (near < flame.Wide + 3) world.Needs.Warmth = MathF.Min(1, world.Needs.Warmth + .01f); }
        }
    }

    // ---- Every tick

    public void Tick(World world)
    {
        Hang(world); Fly(world); Blaze(world); var hero = world.Hero;
        // Nobody stands inside anybody.
        foreach (var being in world.Beings)
        {
            if (!being.Foe || being.Dead || being.Fight.Move is "rush" or "leap" or "climb" or "lurk") continue; var way = hero.Feet - being.Feet; if (MathF.Abs(way.Y) > being.Tall) continue; way.Y = 0; float far = Length(way), room = being.Girth * .7f + .3f; if (far < room && far > .01f && Held == null) world.Arms.Push(Scale(way, (room - far) * 8 / far));
        }
        if (Held is { } holder) { Grip = MathF.Min(1, Grip + .0035f + .0015f * Step); if (holder.Me.Dead) Free(); else hero.Yaw += Turns(hero.Yaw, holder.Me.Head - hero.Eye) * .08; }
        bool any = false; foreach (var being in world.Beings) any |= being.Foe && !being.Dead; Quiet = any ? 0 : Quiet + 1;
        foreach (var cue in world.Cues) if (cue.Name is "shot" or "sift" or "impact" or "hurt" or "dies" or "blast" or "shatter" or "eject" or "case" or "swing" or "parry" or "wound" or "tear" or "slam" or "drip" or "ignite" or "bounce" or "star" or "fizzle" or "sever" or "match") Log.Add((world.Time, cue));
        if (Log.Count > 160) Log.RemoveRange(0, Log.Count - 128);
    }
    public static double Turns(double yaw, Vector3 way) { double turn = Math.Atan2(way.X, -way.Z) - yaw; return Math.Round(turn - Math.Round(turn / Math.Tau) * Math.Tau, 5); }
}
