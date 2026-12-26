using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Coast;

/// <summary>
/// What stands on the boat that is yours: a mast with one small sail of three strips that are laced together, and a paper lantern at the bow. Nobody has to trim anything.
/// The sail looks for the wind that blows over the land, and all one decides is whether it is up. Across the wind it is fast, before the wind lazy, and against it it only flaps.
/// </summary>
internal sealed class Rig
{
    private const float Foot = .52f, Side = .17f, Top = 4.02f, High = 1.62f, Half = .80f; private const int Hoists = 80;
    /// <summary>Whether it should be up, how far it is, how the yard is turned, and how full the cloth is, from -1 to 1.</summary>
    public bool Up { get; private set; } private float _h, _hWas, _turn, _turnWas, _full, _fullWas; private int _time;
    public void Reset() { Up = false; _h = _hWas = _turn = _turnWas = _full = _fullWas = 0; }
    /// <summary>For pictures: it is up already.</summary>
    internal void Stands() { Up = true; _h = _hWas = 1; }
    public void Set(ProjectGame w, bool up, Vector3 at) { if (Up == up) return; Up = up; w.Cue("rope-down", at, .5f); w.Cue("cloth", at, .8f); if (up) w.Once("The sail turns by itself. Lean on the oar to steer.", 280); }

    /// <summary>One step. Gives how hard the wind pushes the boat along, and how much to its right.</summary>
    /// <param name="ahead">Where the bow looks.</param><param name="wind">Where the air goes, in metres in a second.</param>
    public (float Along, float Aside) Step(ProjectGame w, Vector3 ahead, Vector2 wind, Vector3 at)
    {
        (_hWas, _turnWas, _fullWas) = (_h, _turn, _full); _time++; _h = Math.Clamp(_h + (Up ? 1f : -1.4f) / Hoists, 0, 1); if (_h <= 0) { _turn *= .95f; _full *= .9f; return default; }
        float blows = wind.Length(), a = blows < .05f ? 0 : IEEERemainder(Atan2(wind.X, wind.Y) - Atan2(ahead.X, ahead.Z), Tau), off = Abs(a);
        // The yard turns half the way to the wind, as far as the ropes let it.
        _turn += (Math.Clamp(a * .5f, -1.05f, 1.05f) - _turn) * .04f; float takes = Cos(a / 2) * Cos(a / 2) * (.80f + 1.30f * Sin(a) * Sin(a)) * (1 - Easing.Smooth((off - 1.95f) / .55f)), gust = 1 + .22f * Sin(_time * .013f) * Sin(_time * .0047f + 1);
        float flaps = Easing.Smooth((off - 1.95f) / .55f); _full += ((1 - flaps) * MathF.Min(1, .45f + .28f * blows) * gust + flaps * .32f * Sin(_time * .31f) * Sin(_time * .083f) - _full) * .10f;
        if (flaps > .5f && _h > .9f && _time % 47 == 0) w.Cue("cloth", at, .45f);
        float strong = Easing.Smooth((_h - .3f) / .7f) * MathF.Min(2.2f, 1.15f * blows) * gust; return (strong * (takes - .10f * flaps), strong * .28f * Sin(a) * (1 - flaps));
    }

    // ---------------------------------------------------------------- what it is made of

    private static readonly Look Sail = new("canvas", new Wear(.35f, .25f) { Both = true, Uneven = .9f, Tint = new(.60f, .52f, .39f, .5f), Thin = new(.50f, .37f, .20f) });
    private static readonly Look Gold = new("washi", new Wear(0, 0) { Both = true, Glow = 1, Tint = new(1, .52f, .16f, 1) });
    private static float Belly(float u, float v) { float x = 2 * u - 1; return .42f * Sin(PI * Pow(v, .85f)) * (1 - .55f * x * x) + .16f * v * (1 - x * x); }
    /// <summary>Three strips with a hand of air between them and a cord that goes to and fro. It hangs from its yard at 0 and blows out along Z.</summary>
    private static readonly House Cloth = new("coast-sail", (m, fine, _) =>
    {
        Vector3 At(float x, float v) => new(x, -High * v + .05f * v * x * x, Belly(x / Half * .5f + .5f, v)); const float wide = .50f, gap = .05f;
        for (int k = 0; k < 3; k++)
        {
            float mid = (k - 1) * (wide + gap); int strip = k; var tone = Vector3.One * (.86f + .20f * Maker.Dice(k, 1701));
            m.Sheet(Sail, (u, v) => { float x = mid + (u - .5f) * wide; var p = At(x, v); return p + new Vector3(0, 0, .018f * Sin(u * PI) + .010f * Maker.Wave(u * 3 + strip * 7, v * 9, 1702)); }, 8, 18, Vector3.UnitZ, (u, v) => new(u * wide * 1.6f + strip * .37f, v * High * 1.6f), (u, v) => new(tone * (.92f + .16f * Maker.Wave(u * 2 + strip, v * 6, 1703)) * (1 - .30f * Pow(v, 6)), 1));
            // A patch of another cloth. Everybody here can sew.
            if (k == 1) m.Sheet(Sail, (u, v) => At(mid - .06f + u * .24f, .60f + v * .16f) + new Vector3(0, 0, .030f), 4, 4, Vector3.UnitZ, (u, v) => new(u * .4f + 3, v * .4f), (_, _) => new(.52f, .60f, .78f, 1));
            foreach (int s in (int[])[-1, 1]) { float x = mid + s * (wide / 2 - .004f); var hem = new Vector3[13]; for (int i = 0; i <= 12; i++) hem[i] = At(x, i / 12f); m.Tube(Looks.Rope, hem, _ => .008f, null, 6); }
        }
        foreach (int s in (int[])[-1, 1])
        {
            var lace = new Vector3[29]; float mid = s * (wide + gap) / 2; for (int i = 0; i < lace.Length; i++) lace[i] = At(mid + (i % 2 == 0 ? -1 : 1) * (gap / 2 + .012f), .015f + .97f * i / (lace.Length - 1)) + new Vector3(0, 0, .012f); fine.Tube(Looks.Rope, lace, _ => .0045f, null, 5);
        }
        var foot = new Vector3[25]; for (int i = 0; i <= 24; i++) foot[i] = At((i / 12f - 1) * Half, 1); m.Tube(Looks.Rope, foot, _ => .011f, null, 6);
    }, 2) { Plain = 60 };
    private static readonly House Yard = new("coast-yard", (m, fine, _) =>
    {
        m.Tube(Boat.Inside, [new(-Half - .13f, -.015f, 0), new(-.3f, .012f, 0), new(.3f, .012f, 0), new(Half + .13f, -.015f, 0)], t => .026f - .012f * Abs(2 * t - 1), new(1.2f, 1.08f, .92f), 9, null, 0, true);
        m.Lash(Looks.Rope, new(0, .01f, -.01f), Vector3.UnitX, .040f, .010f, 6); for (int i = 0; i < 11; i++) fine.Lash(Looks.Rope, new((i - 5) * .155f, 0, 0), Vector3.UnitX, .029f, .006f, 2, false);
    }, 1.2f) { Plain = 60 };
    /// <summary>The mast stands in a block on the bottom and leans on the beam. At the bow a bent cane holds the lantern.</summary>
    private static readonly House Mast = new("coast-mast", (m, fine, _) =>
    {
        m.Tube(Boat.Inside, [new(Side, .06f, Foot), new(Side, 1.6f, Foot), new(Side, 3.0f, Foot), new(Side, Top + .14f, Foot)], t => .046f - .016f * t, new(1.15f, 1.04f, .90f), 11, null, 0, true); m.Box(Boat.Tarred, new(.26f, .14f, .30f), new Vector3(Side, .12f, Foot), null, .012f);
        m.Lash(Looks.Rope, new(Side, .60f, Foot), Vector3.UnitY, .050f, .011f, 5); m.Lash(Looks.Rope, new(Side, Top + .02f, Foot), Vector3.UnitY, .036f, .009f, 4);
        // It stands a hand beside the middle, so that whoever sculls sees the dog and the lantern. One stay goes to the bow, and the rope that lifts the yard comes down beside the mast.
        m.Tube(Looks.Rope, [new(Side + .02f, Top - .02f, Foot - .04f), new(Side + .055f, 1.9f, Foot - .07f), new(Side + .055f, .98f, Foot - .05f)], _ => .008f, null, 6); m.Lash(Looks.Rope, new(Side, .98f, Foot), Vector3.UnitY, .046f, .010f, 7);
    }, 4.4f) { Plain = 90 };
    private static readonly House Stay = new("coast-stay", (m, _, _) => m.Tube(Looks.Rope, [new(Side, Top, Foot), new(.02f, 1.12f, 3.38f)], _ => .008f, null, 6), 4.4f) { Plain = 90 }, Cane = new("coast-cane", (m, _, _) =>
    {
        m.Tube(Boat.Inside, [new(0, .85f, 2.95f), new(0, 1.55f, 3.12f), new(0, 1.86f, 3.36f), new(0, 1.90f, 3.62f)], t => .019f - .009f * t, new(.8f, .74f, .66f), 8, null, 0, true); foreach (float y in (float[])[.98f, 1.10f]) m.Lash(Looks.Rope, new(0, y, 2.98f), Vector3.UnitY, .024f, .008f, 4);
    }, 4.4f) { Plain = 90 };
    /// <summary>One bright line on a ripple.</summary>
    private static readonly House Glint = new("coast-glint", (m, _, _) => m.Sheet(Gold, (u, v) => new(2 * u - 1, 0, (2 * v - 1) * (1 - (2 * u - 1) * (2 * u - 1))), 8, 2, Vector3.UnitY, (u, v) => new(u, v)), 1); private readonly Instance[] _path = new Instance[170];
    /// <summary>One metre of rope along Z.</summary>
    internal static readonly House Line = new("coast-line", (m, _, _) => m.Tube(Looks.Rope, [default, new(0, 0, .5f), new(0, 0, 1)], _ => .007f, null, 6), 1) { Plain = 40 };
    internal static readonly Vector3 Lamp = new(0, 1.68f, 3.60f);
    /// <summary>Where the hands loosen the rope.</summary>
    internal static readonly Vector3 Cleat = new(Side, .98f, Foot);
    internal static IEnumerable<Action> Parts() { foreach (var house in (House[])[Mast, Stay, Cane, Yard, Cloth, Line, Glint]) yield return () => { while (house.Ahead()) { } }; }

    public void Draw(Canvas canvas, ProjectGame w, Matrix4x4 boat)
    {
        float h = float.Lerp(_hWas, _h, canvas.Blend), turn = float.Lerp(_turnWas, _turn, canvas.Blend), full = float.Lerp(_fullWas, _full, canvas.Blend), up = Easing.Smooth(h), lifts = Easing.Smooth(h / .35f), opens = Easing.Smooth((h - .12f) / .88f);
        // Before a low roof the mast is laid down along the boat, over the shoulder of whoever lies there.
        float laid = Cave.Of(w).Laid(canvas.Blend); var foot = new Vector3(0, .62f, Foot); Mast.Draw(canvas, laid > 0 ? Matrix4x4.CreateTranslation(-foot) * Matrix4x4.CreateRotationZ(-.06f * laid) * Matrix4x4.CreateRotationX(-1.50f * laid) * Matrix4x4.CreateTranslation(foot + new Vector3(.40f * laid, .10f * laid, 0)) * boat : boat, moves: true); if (laid <= 0) Stay.Draw(canvas, boat, moves: true);
        var cane = laid > 0 ? Matrix4x4.CreateTranslation(0, -.85f, -2.95f) * Matrix4x4.CreateRotationX(1.25f * laid) * Matrix4x4.CreateTranslation(0, .85f, 2.95f) * boat : boat; Cane.Draw(canvas, cane, moves: true);
        // When it is down it lies along the boat beside the mast, folded.
        var at = Matrix4x4.CreateRotationY(float.Lerp(PI / 2, turn, lifts)) * Matrix4x4.CreateTranslation(Vector3.Lerp(new(.44f, .74f, Foot + .15f), new(Side, float.Lerp(.80f, Top - .10f, up), Foot + .075f), lifts)) * boat; Yard.Draw(canvas, at, moves: true);
        Cloth.Draw(canvas, Matrix4x4.CreateScale(1, float.Lerp(.055f, 1, opens), float.Lerp(.16f, full is > -.06f and < .06f ? .06f : full, opens)) * at, Skies.Air.Dark(w) ? RenderPass.Color : RenderPass.Both, moves: true); // The lamp in the hand is so close that thin cloth would throw stripes on itself.
        if (h > .8f) foreach (int s in (int[])[-1, 1])
        {
            Matrix4x4.Invert(boat, out var back); var from = Vector3.Transform(Vector3.Transform(new Vector3(s * Half, -High + .05f * Half * Half, Belly(s * .5f + .5f, 1) * full), at), back); var to = new Vector3(s * .77f, .66f, -.95f); var way = to - from; float far = way.Length(); way /= far;
            Line.Draw(canvas, Matrix4x4.CreateScale(1, 1, far) * Matrix4x4.CreateWorld(from, -way, Vector3.UnitY) * boat, moves: true, copy: s + 1);
        }
        // The lantern hangs still while the boat moves under it.
        bool lit = w.Hour is > 17.6f or < 5.8f; float t = canvas.Time; var hangs = Vector3.Transform(Lamp, cane); var lamp = Matrix4x4.CreateScale(.8f) * Matrix4x4.CreateRotationX(.05f * Sin(t * 1.7f)) * Matrix4x4.CreateRotationZ(.07f * Sin(t * 1.3f + 1)) * Matrix4x4.CreateTranslation(hangs); float flicker = 1 + .05f * Sin(t * 6.7f) + .04f * Sin(t * 15.3f);
        Shed.Paper.Draw(canvas, lamp, RenderPass.Color, light: lit ? Homestead.Glow(canvas) * flicker : .03f); if (lit) canvas.Lights.Add(LocalLight.Point(hangs - new Vector3(0, .05f, 0), new Vector3(1, .56f, .24f) * .20f * flicker, 10, Vector3.Distance(canvas.Eye, hangs) < 24) with { Scatter = .25f, Falloff = 1.2f, Specular = 1 });
        // The light runs ahead of the boat over the water, broken by every ripple.
        if (!lit) return; var bow = Vector3.TransformNormal(Vector3.UnitZ, boat); bow = Vector3.Normalize(bow with { Y = 0 }); var aside = new Vector3(bow.Z, 0, -bow.X); float level = Tides.Level(w), looks = Atan2(bow.X, bow.Z), swell = Tides.Swell(hangs); var waves = Tides.Waves(swell); double time = (w.Tick - 1 + canvas.Blend) / 60.0;
        for (int i = 0; i < _path.Length; i++)
        {
            float a = Maker.Dice(i, 1711), b = Maker.Dice(i, 1712), out_ = -1.5f + 30 * a * a + 2 * b, own = t * (.55f + .5f * b) + 9 * Maker.Dice(i, 1713), on = own - Floor(own); int again = (int)Floor(own); float to = (Maker.Dice(i * 31 + again, 1714) + Maker.Dice(i * 31 + again, 1715) - 1) * (1.1f + .055f * out_), shines = Pow(Sin(PI * on), 2) * Exp(-out_ * .045f) * flicker;
            var at_ = hangs + bow * out_ + aside * to; at_.Y = level + .045f; if (swell > .03f) { waves.Sample(at_.X, at_.Z, time, out float rides, out _, out _); at_.Y += rides + .03f; } _path[i] = new(Matrix4x4.CreateScale((.10f + .022f * out_) * (.5f + b) * (.4f + .6f * shines), 1, (.018f + .007f * out_) * (.4f + .6f * shines)) * Matrix4x4.CreateRotationY(looks + .3f * (b - .5f)) * Matrix4x4.CreateTranslation(at_), new(new Vector3(1, .80f, .62f) * (.75f * shines), 1));
        }
        Glint.Many(canvas, _path, "path");
    }
}
