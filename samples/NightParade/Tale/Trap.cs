using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Exact;
using static System.MathF;

namespace MantisProject.Tale;

/// <summary>
/// Halfway along the dike somebody has laid a trap for eels into the ditch, and there is one in it. The otter stops, and it does not take its eyes off it. The eel beats
/// about and lies still, by turns: whoever grabs while it beats about has nothing, and the otter has an eel. Whoever waits has one, and may keep it or give it away.
/// </summary>
internal sealed class Trap
{
    private static readonly ConditionalWeakTable<ProjectGame, Trap> Games = [];
    /// <summary>A new game begins, and nothing of the last one may be left.</summary>
    internal static void Forget(ProjectGame w) { Games.Remove(w); }
    public static Trap Of(ProjectGame w) => Games.GetValue(w, _ => new());

    // ---------------------------------------------------------------- the place

    /// <summary>The point of the way at which it lies.</summary>
    public const int Point = 13;
    /// <summary>In the ditch beside the dike, on the side of the lower field.</summary>
    public static readonly Lazy<(Vector3 At, Vector3 On)> Place = new(() =>
    {
        var way = Bed.Way.Value; var at = way[Point]; var on = Unit(Flat(way[Point + 1] - way[Point - 1])); var side = Right(on); float Wet(int s) { float all = 0; for (float d = .8f; d < 2.4f; d += .2f) all += Fields.In(at.X + side.X * d * s, at.Z + side.Z * d * s); return all; }
        return (Ground.On(at + Scale(side, Wet(1) >= Wet(-1) ? 1.15f : -1.15f)), on);
    });

    /// <summary>Where the otter stops, behind it, and where there is room for you, before it.</summary>
    private static Vector3 Its => Ground.On(Bed.Way.Value[Point] + Scale(Place.Value.On, 1.05f));
    private static Vector3 Yours => Ground.On(Bed.Way.Value[Point] - Scale(Place.Value.On, .55f));

    // ---------------------------------------------------------------- the rules

    // So long it beats about, and so long it lies still.
    private const int Beats = 88, Turn = 152;
    private int _ticks, _walks, _waits, _gone = -1, _eats = -1; private bool _done;
    private static bool Full(ProjectGame w) => w.Fact("trap.eel") == "";
    private bool Wild => _ticks % Turn < Beats;
    /// <summary>Whether somebody who waits for the right moment should take hold now.</summary>
    public bool Calm => _ticks % Turn is > Beats + 8 and < Turn - 14;

    /// <summary>The otter at the trap. True as long as it does not go on.</summary>
    public bool Tick(ProjectGame w, Kawauso lead)
    {
        var (at, on) = Place.Value; var h = w.Hunter; _ticks++;
        if (Full(w) && Far(h.Feet, at) < 26) { int beat = _ticks % Turn; if (beat < Beats && beat % 22 == 3) w.Cue("splash", at, .10f + .10f * Maker.Dice(_ticks, 791)); }
        if (_done) return false;
        if (_gone >= 0)
        {
            // It is in the ditch before you have shut your hand.
            _gone++; var there = Ground.On(at + Scale(on, .85f));
            if (_gone < 70) { lead.Lead(w, there, 4.6f); if (_gone == 26) w.Cue("splash", there, .7f); if (_gone == 48) w.Cue("splash", there, .4f); return true; }
            if (_gone == 70) Eats(w, lead);
        }
        if (_eats >= 0)
        {
            lead.Chews = ++_eats < 210; if (_eats is 30 or 74 or 118 or 160) w.Cue("chew", lead.Feet, .5f);
            if (lead.Chews) { lead.Stand(h.Feet); return true; }
            _done = true; return false;
        }
        if (Far(lead.Feet, Its) > .15f && ++_walks < 240) { lead.Lead(w, Its, 2); return true; }
        // It waits for you, and then a while longer. With the eel in your hand it is not looking at the trap any more.
        bool near = Far(h.Feet, lead.Feet) < 7; _waits += near || _waits > 0 ? 1 : 0; lead.Stand(Full(w) ? at : h.Feet);
        if (_waits > (Full(w) ? 700 : 460)) _done = true; return true;
    }
    /// <summary>Whether there is something to look at.</summary>
    public bool Shown => !_done && (_gone >= 0 || _eats >= 0);
    /// <summary>What happens at it, in a word, for the log.</summary>
    public string State => $"{(_done ? "done" : _eats >= 0 ? "eats" : _gone >= 0 ? "dives" : _waits > 0 ? "waits" : _walks > 0 ? "stops" : "")}";
    private void Eats(ProjectGame w, Kawauso lead) { _eats = 0; lead.Sets(); w.Cue("wood", lead.Feet, .15f); }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!WayBack.Dark(w) || WayBack.LightAt(w) is not { } light) yield break; var n = Of(w); var (at, _) = Place.Value; if (Far(w.Hunter.Feet, at) > 9) yield break;
        if (Full(w)) yield return new("eel.take", at + new Vector3(0, .12f, 0), "Take the eel", g => n.Take(g)) { Reach = 3.1f };
        else if (w.Fact("trap.eel") == "mine" && n is { _done: false, _eats: < 0 }) yield return new("eel.give", light + new Vector3(0, .5f, 0), "Hold it out", g => n.Give(g)) { Reach = 3.4f };
    }
    private void Take(ProjectGame w)
    {
        var at = Place.Value.At; w.Cue("splash", at, .6f);
        if (!Wild) { w.Facts["trap.eel"] = "mine"; _waits = 1; w.Cue("cloth", w.Hunter.Eyes, .5f); w.Tell("It lives on in your sleeve.", 190); return; }
        w.Facts["trap.eel"] = "gone"; if (!_done) _gone = 0;
    }
    private void Give(ProjectGame w)
    {
        // It pays its debts, on the stone at the border.
        w.Facts["trap.eel"] = "given"; w.Facts["otter"] = "fed"; w.Hush(); if (WayBack.Leader(w) is { } lead) Eats(w, lead);
    }

    /// <summary>What a curious player does here: the handle, where one stands for it, where one looks, and whether now is the moment.</summary>
    public static (string Id, Vector3 Stand, Vector3 Look, bool Now)? Next(ProjectGame w, bool waits, bool gives)
    {
        if (!WayBack.Dark(w) || WayBack.LightAt(w) is not { } light) return null; var n = Of(w); var (at, _) = Place.Value; if (n._done || n._waits == 0 || n._gone >= 0 || n._eats >= 0) return null;
        if (Full(w)) return ("eel.take", Yours, at + new Vector3(0, .12f, 0), n._waits > 110 && (!waits || n.Calm));
        return gives && w.Fact("trap.eel") == "mine" ? ("eel.give", light + Scale(Unit(Flat(w.Hunter.Feet - light)), 1.5f), light + new Vector3(0, .5f, 0), true) : null;
    }

    // ---------------------------------------------------------------- the picture

    // Water that stands between clods is brown, and an eel is olive with a pale belly.
    private static readonly Look Murk = new("ash", default) { Plain = new(new(.048f, .035f, .024f, 1), 0, .10f, default) }, Skin = new("ash", default) { Plain = new(new(.21f, .185f, .085f, 1), 0, .17f, default) }, Belly = new("ash", default) { Plain = new(new(.52f, .43f, .24f, 1), 0, .24f, default) };
    private const float Long = .78f, Wide = .105f; private static float Round(float t) => Wide * (t < .12f ? .78f + 1.8f * t : 1 - .72f * Pow(Max(0, t - .45f) / .55f, 1.6f));
    private static readonly House Cage = new("eel-trap", (m, fine, _) =>
    {
        // Split bamboo round four hoops. It is wide where they go in, and tied at the other end.
        for (int i = 0; i < 15; i++) { float a = i * Tau / 15, off = .10f * (Maker.Dice(i, 792) - .5f); var rib = new Vector3[9]; for (int k = 0; k < 9; k++) { float t = k / 8f; rib[k] = new(Cos(a + off * t) * Round(t), Wide + Sin(a + off * t) * Round(t), (t - .5f) * Long); } m.Tube(Looks.Bamboo, rib, _ => .0048f, Vector3.One * (.55f + .3f * Maker.Dice(i, 793)), 6, null, 0, true, .05f); }
        foreach (float t in (float[])[.03f, .30f, .58f, .84f]) for (int k = 0; k < 2; k++) { var ring = new Vector3[37]; for (int i = 0; i <= 36; i++) { float a = i * Tau / 36; ring[i] = new(Cos(a) * (Round(t) + .006f), Wide + Sin(a) * (Round(t) + .006f), (t - .5f) * Long + (k - .5f) * .008f + .002f * Sin(a * 11 + k * PI)); } m.Tube(Looks.Straw, ring, _ => .0042f, new(.6f, .5f, .4f), 6); }
        // The throat: one gets in, and not out.
        for (int i = 0; i < 14; i++) { float a = i * Tau / 14; fine.Tube(Looks.Bamboo, [new(Cos(a) * Wide * .78f, Wide + Sin(a) * Wide * .78f, -.5f * Long), new(Cos(a + .2f) * .030f, Wide + Sin(a + .2f) * .030f, -.26f * Long)], t => .0036f - .0018f * t, new(.6f, .55f, .45f), 5); }
        m.Lash(Looks.Straw, new(0, Wide, .47f * Long), Vector3.UnitZ, .034f, .006f, 5);
        // A stake with a cord, that it does not float away.
        m.Tube(Looks.Bamboo, [new(.20f, -.12f, .30f), new(.24f, .46f, .33f)], _ => .011f, new(.8f, .8f, .8f), 9, null, 0, true); m.Cord(Looks.Straw, .0040f, new Vector3(.225f, .25f, .318f), new Vector3(.12f, .08f, .36f), new Vector3(.02f, Wide, .37f));
    }, .6f);
    private static readonly House Ditch = new("eel-ditch", (m, _, _) =>
    {
        var (at, on) = Place.Value; float turn = Atan2(on.X, on.Z); float G(float x, float z) => Ground.Height(at.X + x * Cos(turn) + z * Sin(turn), at.Z - x * Sin(turn) + z * Cos(turn)) - at.Y;
        m.Sheet(Murk, (u, v) => { float a = u * Tau, r = v * (1 + .10f * Sin(a * 3 + 1) + .06f * Sin(a * 7)); float x = Cos(a) * .36f * r, z = Sin(a) * 1.15f * r; return new(x, .035f - .05f * v * v * v + .0035f * (Maker.Wave(x * 9, z * 9, 797) - .5f), z); }, 90, 24, Vector3.UnitY, (u, v) => new(u, v), (_, _) => Vector4.One);
        for (int i = 0; i < 26; i++) { float a = i * Tau / 26 + .1f * Maker.Dice(i, 794), x = Cos(a) * .40f, z = Sin(a) * 1.22f, size = .035f + .06f * Maker.Dice(i, 795); m.Stone(Looks.Field, new(x, G(x, z) + size * .15f, z), new(size * 1.4f, size, size * 1.2f), i, .5f, new Vector3(.5f, .5f, .44f) * (.7f + .5f * Maker.Dice(i, 796)), 9); }
    }, 1);
    // Eight moments of its winding, that it does not have to be made anew in every picture.
    private const int Poses = 8;
    private static readonly House[] Eel = [.. Enumerable.Range(0, Poses).Select(k => new House("eel" + k, (m, _, _) =>
    {
        float p = k * Tau / Poses; var line = new Vector3[15]; for (int i = 0; i < 15; i++) { float t = i / 14f; line[i] = new(.052f * Sin(t * 8.5f - p) * (.35f + .65f * t), .092f + .022f * Sin(t * 6 + p), (.5f - t) * .52f); }
        float Thick(float t) => .031f * Sqrt(Math.Clamp(t * 14, .12f, 1)) * (1 - .80f * Pow(t, 2.2f)); m.Tube(Skin, line, Thick, null, 12, null, 0, true);
        m.Tube(Belly, [.. line.Select((q, i) => q + new Vector3(.008f * Cos(i * .9f - p), -.011f, 0))], t => Thick(t) * .84f, null, 10, null, 0, true);
    }, .3f))];
    private static readonly House Ring = new("eel-ring", (m, _, _) => m.Sheet(Murk, (u, v) => { float a = u * Tau, r = .94f + .12f * v; return new(Cos(a) * r * .30f, .037f + .007f * Sin(v * PI), Sin(a) * r); }, 64, 6, Vector3.UnitY, (u, v) => new(u, v), (_, _) => Vector4.One), 1);
    /// <summary>What is left of it between two paws.</summary>
    public static readonly House Rest = new("eel-rest", (m, _, _) => m.Tube(Skin, [new(0, -.05f, .05f), new(0, .004f, .03f), new(0, 0, -.03f), new(.01f, -.03f, -.09f), new(.02f, -.10f, -.11f)], t => .017f - .011f * t, null, 10, null, 0, true), .3f);

    public static void Draw(ProjectGame w, Canvas canvas)
    {
        var (at, on) = Place.Value; if (!canvas.Sees(at, 2, 60)) return; var n = Of(w); bool full = Full(w), wild = full && n.Wild && WayBack.Dark(w); float t = n._ticks + canvas.Blend;
        var set = Matrix4x4.CreateRotationY(Atan2(on.X, on.Z)) * Matrix4x4.CreateTranslation(at); Ditch.Draw(canvas, set); var shake = wild ? Matrix4x4.CreateRotationZ(.10f * Sin(t * .62f)) * Matrix4x4.CreateRotationY(.05f * Sin(t * .47f)) : Matrix4x4.Identity;
        var lies = Matrix4x4.CreateRotationX(-.07f) * shake * Matrix4x4.CreateTranslation(0, -.010f, 0) * set; Cage.Draw(canvas, lies);
        if (wild) for (int i = 0; i < 3; i++) { float grows = (t / 66 + i / 3f) % 1; Ring.Draw(canvas, Matrix4x4.CreateScale(.35f + .65f * grows, 1 - .012f * i - .10f * grows, .35f + .65f * grows) * set); }
        if (full) Eel[(int)(t * (wild ? .55f : .025f)) % Poses].Draw(canvas, Matrix4x4.CreateTranslation(0, wild ? .012f * Sin(t * .8f) : 0, .03f) * lies);
    }
}
