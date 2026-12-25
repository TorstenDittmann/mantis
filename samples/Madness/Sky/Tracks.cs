using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>What was pressed into the snow. A line from A to B on X and Z, in metres.</summary>
/// <param name="Born">How much snow had blown over the land when it was made, or below 0 for a print that stays, such as an old one frozen hard.</param>
/// <param name="Shape">Boot (heel to toe), Paw, Star (an Old One's foot), Runner, Body, Blood where it was shed, Drag where something bleeding was pulled along, Drop, or Ichor, Trail and Bead, the same three from an Old One.</param>
/// <param name="Snowed">How much of a Drag or a Drop lies under new snow, from 0 to 1.</param>
internal readonly record struct Press(Vector2 A, Vector2 B, float Width, float Depth, Press.Kind Shape, float Own = 0, float Born = -1, float Snowed = 0)
{
    public enum Kind { Boot, Paw, Star, Runner, Body, Blood, Ichor, Drag, Drop, Trail, Bead }
    /// <summary>It wets the snow.</summary>
    public bool Wet => Shape is Kind.Blood or Kind.Ichor or Kind.Drag or Kind.Drop or Kind.Trail or Kind.Bead;
}

/// <summary>
/// Everything that boots, paws, runners, bodies and blood leave in the snow of a chapter. A picture of the ground around the eye holds it in squares:
/// depth in R, what was pushed aside in G, blood in B, and in A how much of that is ichor. The snow surface reads it, see Art/sky/snow.lib.glsl.
/// </summary>
internal sealed class Tracks
{
    // On a page the pictures are half as fine, which saves 50 MB of its memory.
    public const int Side = 32; public static readonly int Size = MantisProject.Work.Light ? 2048 : 4096, Square = Size / Side; public const float Patch = .8f, Span = Side * Patch; public static readonly float Texel = Span / Size;
    private Atlas Picture => field ??= new(Size, Size, new byte[Size * Size * 4]);
    private readonly Dictionary<(int, int), Plot> _plots = [];
    private readonly (int X, int Z)[] _shown = new (int, int)[Side * Side]; private readonly bool[] _marked = new bool[Side * Side];
    private readonly HashSet<(int, int)> _changed = []; private readonly List<(int, int)> _open = []; private bool _fresh = true;

    // A press as one square sees it, with the box of texels that it reaches. What it does to them does not change while snow fills it, so it is worked
    // out once: how deep, how much of it lies inside the print, and what was pushed aside. For blood it is how wet, and where the drops lie.
    private sealed class Mark(Press press, int left, int top, int right, int bottom)
    {
        public readonly Press Press = press; public readonly int Left = left, Top = top, Wide = right - left, Tall = bottom - top; public byte[]? Stamp;
    }
    // The marks of a square, how many of them the picture shows, and how much snow had blown when it was painted from the ground up.
    private sealed class Plot { public readonly List<Mark> Marks = []; public int Drawn; public float Blown; }
    private const float Rims = 1.2f; private const int Most = 48 << 20; private int _held;
    private readonly Dictionary<string, (Vector3 At, float Stride, bool Left)> _walkers = []; private readonly Dictionary<string, (Vector2 At, int Tick)> _bled = [];
    public TextureMap Map => field ??= new(Picture);
    public Tracks() => Array.Fill(_shown, (int.MinValue, 0));

    public void Clear() { _plots.Clear(); _changed.Clear(); _walkers.Clear(); _bled.Clear(); Boots.Clear(); _blown = 0; _held = 0; _fresh = true; Array.Fill(_shown, (int.MinValue, 0)); }

    /// <summary>The latest boots, for the lumps that they break loose.</summary>
    public List<(Press Print, int Tick)> Boots { get; } = [];
    /// <summary>How many boots have come down so far.</summary>
    public int Steps { get; private set; }
    /// <summary>What is left of a print, from 1 to 0.</summary>
    public float Left(in Press press) => press.Born < 0 ? 1 : Math.Clamp(1 - (_blown - press.Born), 0, 1);
    public void Add(in Press press)
    {
        if (press.Shape is Press.Kind.Boot or Press.Kind.Star) { if (Boots.Count >= 240) Boots.RemoveAt(0); Boots.Add((press, _tick)); Steps++; }
        float reach = press.Width * 1.6f + .06f; var low = Vector2.Min(press.A, press.B) - new Vector2(reach); var high = Vector2.Max(press.A, press.B) + new Vector2(reach);
        for (int z = (int)Floor(low.Y / Patch); z <= (int)Floor(high.Y / Patch); z++) for (int x = (int)Floor(low.X / Patch); x <= (int)Floor(high.X / Patch); x++)
        {
            // The box is a little wider than the print, for the lumps around it.
            var near = (low - new Vector2(x, z) * Patch) / Texel; var far = (high - new Vector2(x, z) * Patch) / Texel; int left = Math.Max(0, (int)near.X), top = Math.Max(0, (int)near.Y), right = Math.Min(Square, (int)far.X + 1), bottom = Math.Min(Square, (int)far.Y + 1); if (left >= right || top >= bottom) continue;
            if (!_plots.TryGetValue((x, z), out var plot)) _plots[(x, z)] = plot = new(); plot.Marks.Add(new(press, left, top, right, bottom)); _changed.Add((x, z));
        }
    }

    // How much snow has blown over the land since the chapter began. Prints go with it, one square after another.
    private float _blown; private int _turn, _tick; private readonly List<(int, int)> _living = [];
    private void Add(in Press press, bool fades) => Add(fades ? press with { Born = _blown } : press);
    private void Fade()
    {
        if (_turn >= _living.Count) { _turn = 0; _living.Clear(); _living.AddRange(_plots.Keys); if (_living.Count == 0) return; }
        // Look at a few squares, and paint at most two of them again. Nobody sees a print that has lost less than a thirtieth of its depth.
        for (int k = 0, again = 0; k < 24 && again < 2 && _turn < _living.Count; k++)
        {
            var key = _living[_turn++]; if (!_plots.TryGetValue(key, out var plot) || _blown - plot.Blown < 1 / 30f || !plot.Marks.Exists(m => m.Press.Born >= 0)) continue;
            plot.Marks.RemoveAll(m => { bool gone = m.Press.Born >= 0 && _blown - m.Press.Born >= 1; if (gone) Drop(m); return gone; }); plot.Drawn = -1; plot.Blown = _blown; _changed.Add(key); again++;
        }
    }
    private void Drop(Mark mark) { _held -= mark.Stamp?.Length ?? 0; mark.Stamp = null; }

    /// <summary>Follow everybody who walked in this tick, and what the cues tell.</summary>
    public void Tick(World world)
    {
        _tick = world.Tick; foreach (var old in world.Level.Pressed) Add(old); world.Level.Pressed.Clear(); if (world.Level.Ground == null && world.Level.Snowy == null) return; _blown += Gale.Fill(world.Air) * World.Dt; Fade();
        if (world.Role is Walk or Elder && world.Hero.Grounded) Walked("hero", world.Hero.Feet, world.Hero.Yaw, world.Role is Elder ? 3 : 0, world);
        foreach (var being in world.Beings) if (!being.Dead) Walked(being.Id, being.Feet, being.Yaw, being switch { Dog => 1, Penguin => 2, OldOne => 3, Seal => 4, Shed or Shoggoth => 4, _ => 0 }, world);
        foreach (var cue in world.Cues)
        {
            var at = new Vector2(cue.At.X, cue.At.Z); float own = world.Tick * .137f % 1; if (!Lies(world, cue.At, 2.6f)) continue;
            if (cue.Name is "hurt" or "dies" or "wound") { var way = new Vector2(cue.Direction.X, cue.Direction.Z); if (way.LengthSquared() > 1e-4f) way = Vector2.Normalize(way); Add(new(at + way * .3f, at + way * (.9f + .8f * own), cue.Name == "dies" ? .55f : .28f, .9f, world.Beings.Exists(b => b.Id == cue.Who && b is OldOne or Shed or Shoggoth) ? Press.Kind.Ichor : Press.Kind.Blood, own), true); }
            else if (cue.Name is "smear") { var way = new Vector2(cue.Direction.X, cue.Direction.Z); bool red = cue.What == "blood"; float much = MathF.Min(1, .1f + cue.Strength); var from = at - way * .42f; var to = at + way * .12f;
                // Whoever crawls on leaves one trail and not a row of strokes.
                if (cue.Who is { } bleeds) { if (_bled.TryGetValue(bleeds, out var last) && world.Tick - last.Tick < 200 && Vector2.DistanceSquared(last.At, at) is > .003f and < 6) (from, to) = (last.At, at); _bled[bleeds] = (at, world.Tick); }
                Add(new(from, to, .20f * much, .85f, red ? Press.Kind.Drag : Press.Kind.Trail, own), true); for (int k = 0; k < 4; k++) { float a = (own * 17.3f + k * 2.4f) % 6.28f; var drop = at + new Vector2(Sin(a), Cos(a)) * (.12f + .30f * ((own * 7 + k * .37f) % 1)); Add(new(drop, drop, .006f + .010f * ((own * 3 + k * .61f) % 1), 1, red ? Press.Kind.Drop : Press.Kind.Bead, own), true); } }
            // A runner of a sledge: from the place of the cue as far as its direction goes.
            else if (cue.Name is "print" && cue.What == "runner") Add(new(at, at + new Vector2(cue.Direction.X, cue.Direction.Z), .036f, .55f, Press.Kind.Runner, own), true);
            else if (cue.Name is "print" && cue.What == "pit") Add(new(at, at + new Vector2(.05f, 0), .40f, 1, Press.Kind.Body, own), true);
            else if (cue.Name is "print") Add(new(at, at + new Vector2(cue.Direction.X, cue.Direction.Z) * .1f, cue.What == "paw" ? .038f : .27f, cue.What == "paw" ? .6f : .95f, cue.What switch { "star" => Press.Kind.Star, "paw" => Press.Kind.Paw, _ => Press.Kind.Boot }, own));
            else if (cue.Name is "land") Add(new(at, at + new Vector2(.05f, 0), .32f, .5f, Press.Kind.Body, own), true);
            else if (cue.Name is "blast") Add(new(at, at + new Vector2(.05f, 0), 1.6f, 1, Press.Kind.Body, own), true);
            else if (cue.Name is "impact" && cue.What is "snow" or "packed") Add(new(at, at + new Vector2(.02f, 0), .07f, .8f, Press.Kind.Body, own), true);
            if (cue.Name == "dies" && cue.Who is { } id && world.Find<Being>(id) is { } fallen) { var along = new Vector2(Sin(fallen.Yaw), -Cos(fallen.Yaw)) * fallen.Tall * .5f; Add(new(at - along, at + along, fallen.Girth * 1.1f + .1f, .7f, Press.Kind.Body, own), true); }
        }
    }
    private static bool Lies(World world, Vector3 at, float near) => Abs(at.Y - (world.Level.Snowy?.Invoke(at.X, at.Z) ?? world.Level.Ground!.Height(at.X, at.Z))) < near;

    private void Walked(string id, Vector3 feet, double yaw, int kind, World world)
    {
        if (!_walkers.TryGetValue(id, out var w) || Vector3.DistanceSquared(w.At, feet) > 4) { _walkers[id] = (feet, 0, false); return; }
        var way = new Vector2(feet.X - w.At.X, feet.Z - w.At.Z); float far = way.Length(), step = kind switch { 1 => .26f, 2 => .14f, 3 => 1.0f, 4 => .2f, _ => .72f }; w.Stride += far; w.At = feet;
        if (w.Stride >= step && far > 1e-5f)
        {
            w.Stride %= step; w.Left = !w.Left; if (Lies(world, feet, .25f))
            {
                way /= far; var side = new Vector2(-way.Y, way.X) * (w.Left ? -1 : 1); var at = new Vector2(feet.X, feet.Z); float own = (feet.X * 7.13f + feet.Z * 3.77f) % 1; var toe = new Vector2(Sin((float)yaw), -Cos((float)yaw)); toe = Vector2.Normalize(toe + side * .12f);
                switch (kind)
                {
                    case 0: at += side * .105f; Add(new(at - toe * .15f, at + toe * .15f, .055f, .62f + .2f * Abs(own), Press.Kind.Boot, own), true); break;
                    case 1: Add(new(at + side * .08f + way * .12f, at + side * .08f + way * .17f, .035f, .45f, Press.Kind.Paw, own), true); Add(new(at - side * .07f - way * .2f, at - side * .07f - way * .15f, .035f, .45f, Press.Kind.Paw, own), true); break;
                    case 2: at += side * .05f; Add(new(at, at + way * .06f, .03f, .25f, Press.Kind.Paw, own), true); break;
                    case 3: at += side * .28f; Add(new(at, at + toe * .1f, .27f, .95f, Press.Kind.Star, own), true); break;
                    case 4: Add(new(at - way * step, at, .32f, .5f, Press.Kind.Body, own), true); break;
                }
            }
        }
        _walkers[id] = w;
    }

    /// <summary>Bring the squares around the eye up to date.</summary>
    /// <param name="whole">Finish every print now. A player gets the newest ones over a few frames instead of a frame that stops for them.</param>
    public void Update(Vector3 eye, bool whole)
    {
        int cx = (int)Round(eye.X / Patch), cz = (int)Round(eye.Z / Patch); whole |= _fresh; _fresh = false;
        for (int z = cz - Side / 2; z < cz + Side / 2; z++) for (int x = cx - Side / 2; x < cx + Side / 2; x++)
        {
            int slot = Slot(x, z); if (_shown[slot] == (x, z)) continue;
            // Another place comes into this part of the picture.
            if (_plots.TryGetValue(_shown[slot], out var left)) foreach (var mark in left.Marks) Drop(mark);
            _shown[slot] = (x, z); if (_marked[slot]) Wipe(slot); if (_plots.TryGetValue((x, z), out var plot)) { (plot.Drawn, plot.Blown) = (0, _blown); _changed.Add((x, z)); }
        }
        if (_changed.Count == 0) return; int work = whole ? int.MaxValue : 9000; _open.Clear(); _open.AddRange(_changed); _open.Sort((a, b) => Far(a).CompareTo(Far(b)));
        foreach (var key in _open)
        {
            // Nearest first. What nobody sees waits until the eye comes near it.
            if (_shown[Slot(key.Item1, key.Item2)] != key || !_plots.TryGetValue(key, out var plot)) { _changed.Remove(key); continue; }
            if (Paint(key, plot, ref work)) _changed.Remove(key); if (work <= 0) break;
        }
        int Far((int X, int Z) key) => Math.Max(Math.Abs(key.X - cx), Math.Abs(key.Z - cz));
    }
    private static int Slot(int x, int z) => (z & Side - 1) * Side + (x & Side - 1);
    private void Wipe(int slot, bool tell = true)
    {
        int left = slot % Side * Square, top = slot / Side * Square; for (int j = 0; j < Square; j++) Picture.Pixels.AsSpan(((top + j) * Size + left) * 4, Square * 4).Clear();
        _marked[slot] = false; if (tell) Picture.MarkPixelsChanged(new ImageRegion(left, top, Square, Square));
    }

    // False when the work ran out before the last mark.
    private bool Paint((int X, int Z) key, Plot plot, ref int work)
    {
        int slot = Slot(key.X, key.Z), left = slot % Side * Square, top = slot / Side * Square; bool again = plot.Drawn < 0; var marks = CollectionsMarshal.AsSpan(plot.Marks);
        // The old marks lie in the picture until all of the new ones can take their place.
        for (int k = Math.Max(0, plot.Drawn); k < marks.Length && again; k++) { if (work <= 0) return false; Ready(marks[k], key, ref work, true); }
        if (again) { Wipe(slot); plot.Drawn = 0; }
        while (plot.Drawn < marks.Length)
        {
            var mark = marks[plot.Drawn]; if (work <= 0) return false; Lay(mark, Ready(mark, key, ref work, false), left + mark.Left, top + mark.Top); plot.Drawn++; _marked[slot] = true;
            if (!again) Picture.MarkPixelsChanged(new ImageRegion(left + mark.Left, top + mark.Top, mark.Wide, mark.Tall));
        }
        return true;
    }
    private byte[] Ready(Mark mark, (int X, int Z) key, ref int work, bool ahead)
    {
        if (mark.Stamp is { } ready) return ready; if (ahead && _held > Most) return []; var stamp = new byte[mark.Wide * mark.Tall * 3]; Work(mark, key.X, key.Z, stamp); work -= mark.Wide * mark.Tall; if (_held <= Most) { mark.Stamp = stamp; _held += stamp.Length; } return stamp;
    }

    // Put a print into the picture, as deep as the snow has left it.
    private void Lay(Mark mark, ReadOnlySpan<byte> stamp, int left, int top)
    {
        var press = mark.Press; float depth = press.Depth * Left(press); if (depth <= .01f) return; bool wet = press.Wet; byte own = press.Shape is Press.Kind.Ichor or Press.Kind.Trail or Press.Kind.Bead ? (byte)255 : (byte)0;
        for (int j = 0; j < mark.Tall; j++)
        {
            var row = Picture.Pixels.AsSpan(((top + j) * Size + left) * 4, mark.Wide * 4); var from = stamp.Slice(j * mark.Wide * 3, mark.Wide * 3);
            for (int i = 0, o = 0, k = 0; i < mark.Wide; i++, o += 4, k += 3)
            {
                byte a = from[k], b = from[k + 1], c = from[k + 2]; if ((a | b | c) == 0) continue;
                if (wet) { byte drop = Whole(a * depth); if (drop > row[o + 2] || b != 0 && row[o + 2] == 0) row[o + 3] = own; if (drop > row[o + 2]) row[o + 2] = drop; byte under = Whole(c * depth); if (under > row[o]) row[o] = under; continue; }
                byte deep = Whole(a * depth), rim = Whole(c * depth * Rims); if (deep > row[o]) row[o] = deep; row[o + 1] = Math.Max((byte)(row[o + 1] * (255 - b) / 255), rim);
            }
        }
    }
    private static byte Whole(float x) => (byte)Math.Min((int)(x + .5f), 255);

    // Work out what a print does to the texels of its box in the square at X and Z.
    private static void Work(Mark mark, int x, int z, Span<byte> stamp)
    {
        var p = mark.Press; float wide = p.Width;
        var way = p.B - p.A; float length = way.Length(); way = length > 1e-5f ? way / length : new(0, 1); var side = new Vector2(-way.Y, way.X);
        for (int j = 0, k = 0; j < mark.Tall; j++) for (int i = 0; i < mark.Wide; i++, k += 3)
        {
            var at = new Vector2((x * Square + mark.Left + i + .5f) * Texel, (z * Square + mark.Top + j + .5f) * Texel); var q = at - p.A; float u = Vector2.Dot(q, side), v = Vector2.Dot(q, way);
            float foot = 1, d;
            switch (p.Shape)
            {
                case Press.Kind.Boot:
                {
                    // A nailed boot: a round sole and a heel block, with the arch between them barely touching. The toe goes deepest.
                    float y = v / Max(length, .01f), sole = wide * (.80f + .20f * Smooth(.42f, .68f, y)) * (1 - .10f * Smooth(.8f, 1.1f, y)), lean = u + .010f * Sin(y * 3.1f); float ball = Sqrt(lean * lean + Sq(v - Math.Clamp(v, length * .50f, length - sole * .55f)));
                    float arch = Max(Abs(lean) - wide * .60f, Abs(v - length * .36f) - length * .20f); ball -= sole; float heel = Rounded(u, v - length * .10f, wide * .70f, .036f, .022f);
                    d = Min(Min(ball, heel), arch + .004f); float nails = 0;
                    // Nails in a row along the welt and a few in the middle, and three in the heel. Snow has filled some of them.
                    if (d < -.004f && arch > -.006f) { float welt = Smooth(.0075f, .0045f, Abs(d + .012f)), run = (v + (u > 0 ? .006f : 0)) / .021f, nu = u / .034f, nv = v / .036f + (((int)Floor(nu + .5f) & 1) == 0 ? .5f : 0); float a1 = Abs(run - Floor(run) - .5f), a2 = Sqrt(Sq(nu - Floor(nu + .5f)) + Sq(nv - Floor(nv + .5f))); nails = Max(welt * Smooth(.30f, .16f, a1), d < -.022f ? Smooth(.19f, .11f, a2) : 0) * Smooth(.15f, .4f, Noise(at * 40 + new Vector2(p.Own * 3))); }
                    foot = .80f + .16f * Smooth(.2f, 1, y) - (arch < 0 && ball > -.006f && heel > -.006f ? .30f * Smooth(0, -.012f, arch) : 0) + .085f * nails - .10f * Smooth(.55f, .85f, Noise(at * 26 + new Vector2(p.Own * 23))); break;
                }
                case Press.Kind.Paw when wide > .032f:
                {
                    // A dog: a pad with three lobes, four toes before it, and a claw in front of each. In deep snow the foot drags a little.
                    float big = wide / .038f, pu = u / big, pv = v / big, a = Atan2(pu, pv + .012f); d = Sqrt(Sq(pu) + Sq((pv + .012f) * 1.15f)) - .024f * (1 + .16f * Cos(3 * a + PI)); foreach (var (tu, tv) in Toes) { d = Min(d, Sqrt(Sq((pu - tu) * 1.35f) + Sq(pv - tv)) - .0135f); d = Min(d, Sqrt(Sq((pu - tu * 1.05f) * 2.2f) + Sq(pv - tv - .017f)) - .006f); } d *= big; break;
                }
                case Press.Kind.Drop or Press.Kind.Bead: d = q.Length() - wide * (.75f + .5f * Noise(at * 70 + new Vector2(p.Own * 31))); break;
                case Press.Kind.Star: { float r = Sqrt(u * u + v * v), a = Atan2(u, v); d = r - wide * (.42f + .58f * Pow(.5f + .5f * Cos(5 * a), 1.6f)); break; }
                case Press.Kind.Runner: { float c = Math.Clamp(v, 0, length); d = Sqrt(u * u + (v - c) * (v - c)) - wide; break; }
                default: { float c = Math.Clamp(v, 0, length); d = Sqrt(u * u + (v - c) * (v - c)) - wide * (.75f + .5f * Noise(at * 7 + new Vector2(p.Own * 31))); break; }
            }
            // Most of a box lies beyond the print. The noise below is for the rest.
            float soft = p.Shape == Press.Kind.Body ? wide * .45f + .02f : .007f; if (d - soft > .055f + wide * .3f) continue; float rough = Noise(at * 34 + new Vector2(p.Own * 17));
            if (p.Shape is Press.Kind.Drag or Press.Kind.Drop or Press.Kind.Trail or Press.Kind.Bead)
            {
                // Warm, it melts its way down, and the snow around it draws the thin of it a hand's width to the side.
                float ragged = d + (rough - .5f) * .022f + (Noise(at * 13 + new Vector2(p.Own * 41)) - .5f) * .045f, core, halo;
                bool round = p.Shape is Press.Kind.Drop or Press.Kind.Bead; if (round) (core, halo) = (Smooth(.004f, -.006f, d), .30f * Smooth(.022f, -.002f, d + (rough - .5f) * .012f));
                else { float hair = Noise(new Vector2(u * 95 + p.Own * 19, v * 3.2f)) * .6f + Noise(new Vector2(u * 38, v * 1.7f + p.Own * 7)) * .4f; core = Smooth(.10f * wide, -.85f * wide, ragged) * (.40f + 1.0f * hair); halo = .36f * Sq(Smooth(.085f, -.02f, ragged)) * (.45f + .9f * Noise(at * 9 + new Vector2(p.Own * 11))); }
                float open = 1; if (p.Snowed > 0) { float drift = Noise(new Vector2(at.X * 1.9f + at.Y * .5f, at.Y * 6.5f - at.X * 1.6f)) * .62f + Noise(at * 17) * .24f + rough * .14f; open = Smooth(p.Snowed - .07f, p.Snowed + .09f, drift); }
                stamp[k] = Pack(Max(core, halo) * open); stamp[k + 1] = 255; stamp[k + 2] = Pack(core * (round ? .24f : .17f) * (.3f + .7f * open)); continue;
            }
            if (p.Shape is Press.Kind.Blood or Press.Kind.Ichor)
            {
                // It spatters: dark where most of it fell, and thin and pink around that and between.
                float drops = Noise(at * 21 + new Vector2(p.Own * 53)) * .6f + rough * .4f, near = Smooth(wide * .8f, -wide * .9f, d), soaked = Math.Clamp((near * 1.5f + drops * 1.1f - .98f) * 1.35f, 0, 1) * Smooth(.05f + wide * .3f, wide * .1f, d); stamp[k] = Pack(soaked); stamp[k + 1] = near > 0 ? (byte)255 : (byte)0; stamp[k + 2] = Pack(.16f * soaked * soaked); continue;
            }
            // The wall follows the sole at its foot and is torn at its top. Around it the crust has broken into lumps that lean outward.
            float torn = (rough - .5f) * .012f + (Noise(at * 90 + new Vector2(p.Own * 5)) - .5f) * .006f; float inside = Smooth(soft, -soft, d + torn);
            stamp[k] = Pack(inside * foot * (.96f + .04f * Noise(at * 160))); stamp[k + 1] = Pack(inside);
            float away = d - soft; if (inside > .996f || away > .055f + wide * .3f) continue; var (lump, edge) = Lumps((at + new Vector2(Noise(at * 60), Noise(at * 60 + new Vector2(9))) * .010f) / .029f + new Vector2(p.Own * 7)); float spread = Exp(-Sq((away - .010f) / (.016f + wide * .16f)));
            stamp[k + 2] = Pack(spread * (.30f + .80f * lump * Smooth(.0f, .30f, edge)) * (1 - inside) / Rims);
        }
    }
    private static readonly (float U, float V)[] Toes = [(-.030f, .018f), (-.012f, .040f), (.012f, .040f), (.030f, .018f)];
    private static float Sq(float x) => x * x;
    private static float Rounded(float x, float y, float wide, float tall, float round) { float a = Max(Abs(x) - wide + round, 0), b = Max(Abs(y) - tall + round, 0); return Sqrt(a * a + b * b) - round; }
    // Lumps of all shapes side by side: a number of its own for each, and how far it is to the next one.
    private static (float Own, float Edge) Lumps(Vector2 p)
    {
        int i = (int)Floor(p.X), j = (int)Floor(p.Y); float first = 9, second = 9, own = 0;
        for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) { uint h = (uint)((i + a) * 374761393 + (j + b) * 668265263); h = (h ^ h >> 13) * 1274126177; h ^= h >> 16; float x = i + a + (h & 1023) / 1023f - p.X, y = j + b + (h >> 10 & 1023) / 1023f - p.Y, d = Sqrt(x * x + y * y); if (d < first) { second = first; first = d; own = (h >> 20) / 4095f; } else if (d < second) second = d; }
        return (own, second - first);
    }
    private static byte Pack(float x) => (byte)Math.Clamp((int)(x * 255 + .5f), 0, 255);
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    private static float Noise(Vector2 p)
    {
        int i = (int)Floor(p.X), j = (int)Floor(p.Y); float u = p.X - i, v = p.Y - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); float a = Hash(i, j), b = Hash(i + 1, j), c = Hash(i, j + 1), d = Hash(i + 1, j + 1); return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
        static float Hash(int x, int y) { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ h >> 13) * 1274126177; return (h ^ h >> 16) / 4294967295f; }
    }
}
