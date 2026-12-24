using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>What was pressed into the snow. A line from A to B on X and Z, in metres.</summary>
/// <param name="Born">How much snow had blown over the land when it was made, or below 0 for a print that stays, such as an old one frozen hard.</param>
/// <param name="Shape">Boot (heel to toe), Paw, Star (an Old One's foot), Runner, Body, or Blood.</param>
internal readonly record struct Press(Vector2 A, Vector2 B, float Width, float Depth, Press.Kind Shape, float Own = 0, float Born = -1)
{
    public enum Kind { Boot, Paw, Star, Runner, Body, Blood, Ichor }
}

/// <summary>
/// Everything that boots, paws, runners, bodies and blood leave in the snow of a chapter. A picture of the ground around the eye holds it in squares:
/// depth in R, what was pushed aside in G and blood in B. The snow surface reads it, see Art/sky/snow.lib.glsl.
/// </summary>
internal sealed class Tracks
{
    public const int Size = 2048, Square = 64, Side = Size / Square; public const float Texel = .0125f, Span = Size * Texel, Patch = Square * Texel;
    private Atlas Picture => field ??= new(Size, Size, new byte[Size * Size * 4]);
    private readonly Dictionary<(int, int), List<Press>> _presses = [];
    private readonly (int X, int Z)[] _shown = new (int, int)[Side * Side]; private readonly bool[] _marked = new bool[Side * Side];
    private readonly HashSet<(int, int)> _changed = [];
    private readonly Dictionary<string, (Vector3 At, float Stride, bool Left)> _walkers = [];
    public TextureMap Map => field ??= new(Picture);
    public Tracks() => Array.Fill(_shown, (int.MinValue, 0));

    public void Clear() { _presses.Clear(); _walkers.Clear(); _blown = 0; Array.Fill(_shown, (int.MinValue, 0)); }

    public void Add(in Press press)
    {
        float reach = press.Width * 1.6f + .06f; var low = Vector2.Min(press.A, press.B) - new Vector2(reach); var high = Vector2.Max(press.A, press.B) + new Vector2(reach);
        for (int z = (int)Floor(low.Y / Patch); z <= (int)Floor(high.Y / Patch); z++) for (int x = (int)Floor(low.X / Patch); x <= (int)Floor(high.X / Patch); x++)
        {
            if (!_presses.TryGetValue((x, z), out var list)) _presses[(x, z)] = list = []; list.Add(press); _changed.Add((x, z));
        }
    }

    // How much snow has blown over the land since the chapter began. Prints go with it, one square after another.
    private float _blown; private int _turn; private readonly List<(int, int)> _living = [];
    private void Add(in Press press, bool fades) => Add(fades ? press with { Born = _blown } : press);
    private void Fade()
    {
        if (_turn >= _living.Count) { _turn = 0; _living.Clear(); _living.AddRange(_presses.Keys); if (_living.Count == 0) return; }
        for (int k = 0; k < 2 && _turn < _living.Count; k++)
        {
            var key = _living[_turn++]; if (!_presses.TryGetValue(key, out var list) || !list.Exists(p => p.Born >= 0)) continue; list.RemoveAll(p => p.Born >= 0 && _blown - p.Born >= 1); _changed.Add(key);
        }
    }

    /// <summary>Follow everybody who walked in this tick, and what the cues tell.</summary>
    public void Tick(World world)
    {
        if (world.Level.Ground == null) return; _blown += Gale.Fill(world.Air) * World.Dt; Fade();
        if (world.Role is Walk or Elder && world.Hero.Grounded) Walked("hero", world.Hero.Feet, world.Hero.Yaw, world.Role is Elder ? 3 : 0, world);
        foreach (var being in world.Beings) if (!being.Dead) Walked(being.Id, being.Feet, being.Yaw, being switch { Dog => 1, Penguin => 2, OldOne => 3, Seal => 4, Shed or Shoggoth => 4, _ => 0 }, world);
        foreach (var cue in world.Cues)
        {
            var at = new Vector2(cue.At.X, cue.At.Z); float own = world.Tick * .137f % 1; if (!Lies(world, cue.At, 2.6f)) continue;
            if (cue.Name is "hurt" or "dies" or "wound") { var way = new Vector2(cue.Direction.X, cue.Direction.Z); if (way.LengthSquared() > 1e-4f) way = Vector2.Normalize(way); Add(new(at + way * .3f, at + way * (.9f + .8f * own), cue.Name == "dies" ? .55f : .28f, .9f, cue.Who is { } bled && world.Find<OldOne>(bled) != null ? Press.Kind.Ichor : Press.Kind.Blood, own), true); }
            else if (cue.Name is "smear") { var way = new Vector2(cue.Direction.X, cue.Direction.Z); Add(new(at - way * .3f, at + way * .1f, .20f, .75f, Press.Kind.Ichor, own), true); }
            else if (cue.Name is "land") Add(new(at, at + new Vector2(.05f, 0), .32f, .5f, Press.Kind.Body, own), true);
            else if (cue.Name is "blast") Add(new(at, at + new Vector2(.05f, 0), 1.6f, 1, Press.Kind.Body, own), true);
            else if (cue.Name is "impact" && cue.What is "snow" or "packed") Add(new(at, at + new Vector2(.02f, 0), .07f, .8f, Press.Kind.Body, own), true);
            if (cue.Name == "dies" && cue.Who is { } id && world.Find<Being>(id) is { } fallen) { var along = new Vector2(Sin(fallen.Yaw), -Cos(fallen.Yaw)) * fallen.Tall * .5f; Add(new(at - along, at + along, fallen.Girth * 1.1f + .1f, .7f, Press.Kind.Body, own), true); }
        }
    }
    private static bool Lies(World world, Vector3 at, float near) => Abs(at.Y - world.Level.Ground!.Height(at.X, at.Z)) < near;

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
    public void Update(Vector3 eye)
    {
        int cx = (int)Round(eye.X / Patch), cz = (int)Round(eye.Z / Patch);
        for (int z = cz - Side / 2; z < cz + Side / 2; z++) for (int x = cx - Side / 2; x < cx + Side / 2; x++)
        {
            int slot = (z & Side - 1) * Side + (x & Side - 1); bool same = _shown[slot] == (x, z); if (same && !_changed.Contains((x, z))) continue;
            _shown[slot] = (x, z); bool any = _presses.TryGetValue((x, z), out var list); if (!any && !_marked[slot]) continue; Paint(x, z, slot, any ? CollectionsMarshal.AsSpan(list) : default, _blown); _marked[slot] = any;
        }
        _changed.Clear();
    }

    private void Paint(int x, int z, int slot, ReadOnlySpan<Press> presses, float blown)
    {
        int left = slot % Side * Square, top = slot / Side * Square; Span<float> deep = stackalloc float[Square * Square], rim = stackalloc float[Square * Square], blood = stackalloc float[Square * Square], green = stackalloc float[Square * Square]; deep.Clear(); rim.Clear(); blood.Clear(); green.Clear();
        foreach (ref readonly var made in presses)
        {
            var p = made.Born < 0 ? made : made with { Depth = made.Depth * Math.Clamp(1 - (blown - made.Born), 0, 1) }; if (p.Depth <= .01f) continue;
            var way = p.B - p.A; float length = way.Length(), wide = p.Width, reach = wide * 1.6f + .05f; way = length > 1e-5f ? way / length : new(0, 1); var side = new Vector2(-way.Y, way.X); var low = (Vector2.Min(p.A, p.B) - new Vector2(reach)) / Texel - new Vector2(x, z) * Square; var high = (Vector2.Max(p.A, p.B) + new Vector2(reach)) / Texel - new Vector2(x, z) * Square;
            for (int j = Math.Max(0, (int)low.Y); j <= Math.Min(Square - 1, (int)high.Y); j++) for (int i = Math.Max(0, (int)low.X); i <= Math.Min(Square - 1, (int)high.X); i++)
            {
                var at = new Vector2((x * Square + i + .5f) * Texel, (z * Square + j + .5f) * Texel); var q = at - p.A; float u = Vector2.Dot(q, side), v = Vector2.Dot(q, way); int k = j * Square + i;
                float rough = Noise(at * 34 + new Vector2(p.Own * 17)), d;
                switch (p.Shape)
                {
                    case Press.Kind.Boot:
                    {
                        // Ball and heel with a narrow arch between them.
                        float y = v / Max(length, .01f), w = wide * (y < .36f ? .74f : y < .5f ? .66f : 1) * (1 - .25f * Smooth(.8f, 1, y)); float c = Math.Clamp(v, w * .75f, length - w * .75f); d = Sqrt(u * u + (v - c) * (v - c)) - w; break;
                    }
                    case Press.Kind.Star: { float r = Sqrt(u * u + v * v), a = Atan2(u, v); d = r - wide * (.42f + .58f * Pow(.5f + .5f * Cos(5 * a), 1.6f)); break; }
                    case Press.Kind.Runner: { float c = Math.Clamp(v, 0, length); d = Sqrt(u * u + (v - c) * (v - c)) - wide; break; }
                    default: { float c = Math.Clamp(v, 0, length); d = Sqrt(u * u + (v - c) * (v - c)) - wide * (.75f + .5f * Noise(at * 7 + new Vector2(p.Own * 31))); break; }
                }
                if (p.Shape is Press.Kind.Blood or Press.Kind.Ichor)
                {
                    // Large drops where it hit, and smaller ones on the way.
                    float spots = Noise(at * 21 + new Vector2(p.Own * 53)) * .6f + rough * .4f, fall = Smooth(wide * .7f, -wide * .9f, d); blood[k] = Max(blood[k], Math.Clamp((fall * 1.5f + spots * 1.1f - 1.15f) * 3.2f, 0, 1) * p.Depth); deep[k] = Max(deep[k], blood[k] * .10f); if (p.Shape == Press.Kind.Ichor && fall > 0) green[k] = 1; continue;
                }
                float soft = p.Shape == Press.Kind.Body ? wide * .45f + .02f : .012f; d += (rough - .5f) * .016f; float inside = Smooth(soft, -soft, d); deep[k] = Max(deep[k], inside * p.Depth * (.93f + .07f * rough));
                float edge = (d - soft - .012f) / (.018f + wide * .16f); rim[k] = Max(rim[k] * (1 - inside), Exp(-edge * edge) * p.Depth * (.35f + .9f * Noise(at * 26 + new Vector2(p.Own * 9))) * (1 - inside));
            }
        }
        var pixels = Picture.Pixels; for (int j = 0; j < Square; j++) for (int i = 0; i < Square; i++) { int k = j * Square + i, o = ((top + j) * Size + left + i) * 4; pixels[o] = Pack(deep[k]); pixels[o + 1] = Pack(rim[k]); pixels[o + 2] = Pack(blood[k]); pixels[o + 3] = (byte)(255 - Pack(green[k])); }
        Picture.MarkPixelsChanged(new ImageRegion(left, top, Square, Square));
    }
    private static byte Pack(float x) => (byte)Math.Clamp((int)(x * 255 + .5f), 0, 255);
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    private static float Noise(Vector2 p)
    {
        int i = (int)Floor(p.X), j = (int)Floor(p.Y); float u = p.X - i, v = p.Y - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); float a = Hash(i, j), b = Hash(i + 1, j), c = Hash(i, j + 1), d = Hash(i + 1, j + 1); return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
        static float Hash(int x, int y) { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ h >> 13) * 1274126177; return (h ^ h >> 16) / 4294967295f; }
    }
}
